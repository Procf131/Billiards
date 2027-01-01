using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// Billiards physics in fixed 1 ms steps. Inside a step the balls move in straight lines from one
    /// contact to the next, so nothing overlaps or tunnels and events come out in the order they happen.
    /// Every ball starts off the table; games place only the balls they use.
    /// </summary>
    public sealed class TableSimulation
    {
        public const float StepSeconds = 0.001f;

        /// <summary>After a long hitch the table runs in slow motion instead of freezing the game to catch up.</summary>
        private const float MaxAdvanceSeconds = 0.1f;

        /// <summary>Softer contacts neither bounce nor raise events.</summary>
        private const float SoftHitSpeed = 0.01f;

        /// <summary>Landings slower than this come from hops too small to see or hear.</summary>
        private const float SoftLanding = 0.1f;

        // Reached only when balls are wedged together, for example two in one pocket jaw. The balls then
        // stand still for the rest of the step instead of moving into each other.
        private const int MaxHitsPerStep = 256;

        private readonly BallState[] balls = new BallState[BallSet.Count];
        private readonly ClusterCollision cluster = new ClusterCollision();

        // Bit b of entry a: ball a has touched ball b since it last rolled on the cloth.
        private readonly int[] touchedInFlight = new int[BallSet.Count];
        private FollowThrough cue;
        private PocketHelp pocketHelp;
        private double pendingSeconds;
        private bool cueBallHasNotHitYet;

        public TableSimulation(PhysicsParams parameters)
        {
            Parameters = parameters;
            for (int id = 0; id < balls.Length; id++) balls[id].Id = id;
        }

        public PhysicsParams Parameters { get; set; }

        /// <summary>True while any ball in play moves or spins.</summary>
        public bool AnyMoving
        {
            get
            {
                for (int id = 0; id < balls.Length; id++)
                {
                    if (balls[id].InPlay && BallMotion.IsMoving(balls[id])) return true;
                }
                return false;
            }
        }

        public BallState GetBall(int ballId)
        {
            return balls[ballId];
        }

        /// <summary>Puts a ball in play, at rest. It stays the kind of ball it was.</summary>
        public void PlaceBall(int ballId, Vector2 position)
        {
            balls[ballId] = new BallState { Id = ballId, Position = position, InPlay = true, Kind = balls[ballId].Kind };
        }

        public void SetKind(int ballId, BallKind kind)
        {
            balls[ballId].Kind = kind;
        }

        /// <summary>Takes a ball off the table. It keeps its last position.</summary>
        public void RemoveBall(int ballId)
        {
            balls[ballId] = new BallState { Id = ballId, Position = balls[ballId].Position, Kind = balls[ballId].Kind };
        }

        /// <summary>
        /// True if a ball centred here lies inside the cushion noses, clear of the pocket holes,
        /// and touches no ball in play except <paramref name="ignoreBallId"/>.
        /// </summary>
        public bool IsFree(Vector2 position, int ignoreBallId = -1)
        {
            if (!TableArea.HasRoomForABall(position)) return false;

            foreach (BallState ball in balls)
            {
                if (!ball.InPlay || ball.Id == ignoreBallId) continue;
                if (TableArea.IsWithin(position, ball.Position, Table.Spec.BallDiameter)) return false;
            }
            return true;
        }

        /// <summary>
        /// Makes this table an exact copy of another one, moving balls included. Keep a spare table to save
        /// a position and copy it back later.
        /// </summary>
        public void CopyFrom(TableSimulation other)
        {
            other.balls.CopyTo(balls, 0);
            other.touchedInFlight.CopyTo(touchedInFlight, 0);
            Parameters = other.Parameters;
            cue = other.cue;
            pocketHelp = other.pocketHelp;
            pendingSeconds = other.pendingSeconds;
            cueBallHasNotHitYet = other.cueBallHasNotHitYet;
        }

        /// <summary>
        /// For the next shot only: this pocket (-1 = all) pulls in object balls that pass close by, as if its hole
        /// were larger by the given scale (1.6 is generous). Ends when all balls rest. Never helps the cue ball.
        /// </summary>
        public void HelpPocket(int pocket, float scale)
        {
            pocketHelp = new PocketHelp(pocket, scale);
        }

        /// <summary>Hits the cue ball.</summary>
        public void Strike(CueStrike strike)
        {
            bool isFrozen = CueImpact.IsFrozenToBallAhead(this, strike.Direction);
            cue = CueImpact.Strike(ref balls[BallSet.Cue], strike, Parameters);
            cueBallHasNotHitYet = true;

            // WPA rule 3.7 allows a normal stroke through a ball that touches the cue ball.
            if (isFrozen) cue = default;
        }

        /// <summary>Runs as many whole steps as fit in the elapsed time and appends what happened, in time order.</summary>
        public void Advance(float deltaSeconds, List<SimEvent> events)
        {
            pendingSeconds += Mathf.Clamp(deltaSeconds, 0f, MaxAdvanceSeconds);
            while (pendingSeconds >= StepSeconds)
            {
                pendingSeconds -= StepSeconds;
                if (!AnyMoving) continue;

                Step(events);
                if (!AnyMoving) pocketHelp = default;
            }
        }

        /// <summary>Restitution for a hit; soft contacts don't bounce, so touching balls settle.</summary>
        internal static float BounceFor(float closingSpeed, float restitution)
        {
            return closingSpeed < SoftHitSpeed ? 0f : restitution;
        }

        private void Step(List<SimEvent> events)
        {
            PhysicsParams parameters = Parameters;
            for (int id = 0; id < balls.Length; id++)
            {
                if (!balls[id].InPlay || !BallMotion.IsMoving(balls[id])) continue;

                if (pocketHelp.IsActive && id != BallSet.Cue) pocketHelp.Pull(ref balls[id]);
                if (BallFlight.IsAirborne(balls[id]))
                {
                    balls[id].RiseSpeed -= parameters.Gravity * StepSeconds;
                    continue;
                }
                BallMotion.ApplyCloth(ref balls[id], parameters, StepSeconds);
                SpecialBalls.Pull(ref balls[id], balls, StepSeconds);
                touchedInFlight[id] = 0;
            }
            if (cue.IsMoving) cue.Brake(StepSeconds);

            MoveFromHitToHit(parameters, events);
            RescueLostBalls(events);
        }

        private void MoveFromHitToHit(in PhysicsParams parameters, List<SimEvent> events)
        {
            float remaining = StepSeconds;
            for (int i = 0; i < MaxHitsPerStep; i++)
            {
                Hit hit = FindNextHit(remaining);
                MoveBalls(hit.Time, events);
                if (hit.Kind == HitKind.None) return;

                ResolveHit(hit, parameters, events);
                remaining -= hit.Time;
            }
        }

        private Hit FindNextHit(float withinSeconds)
        {
            var earliest = new Hit { Kind = HitKind.None, Time = withinSeconds };
            if (cue.IsMoving) cue.Check(balls[BallSet.Cue], ref earliest);
            for (int a = 0; a < balls.Length; a++)
            {
                if (!Travels(a)) continue;

                HitFinder.CheckTable(balls[a], ref earliest);
                for (int b = 0; b < balls.Length; b++)
                {
                    bool isAlreadyChecked = b < a && Travels(b);
                    if (b != a && balls[b].InPlay && !isAlreadyChecked && SpecialBalls.CanTouch(balls[a], balls[b]))
                        HitFinder.CheckBalls(balls[a], balls[b], ref earliest);
                }
            }
            return earliest;
        }

        private bool Travels(int id)
        {
            return balls[id].InPlay && (balls[id].Velocity.sqrMagnitude > 0f || BallFlight.IsAirborne(balls[id]));
        }

        private void MoveBalls(float seconds, List<SimEvent> events)
        {
            if (cue.IsMoving) cue.Move(seconds);
            for (int id = 0; id < balls.Length; id++)
            {
                if (!Travels(id)) continue;
                if (balls[id].Height > 0f) ReportBallsBelow(id, seconds, events);

                ref BallState ball = ref balls[id];
                bool wasBehindLine = ball.Position.x < Table.Spec.HeadStringX;
                ball.Position += ball.Velocity * seconds;
                if (ball.RiseSpeed != 0f) ball.Height = Mathf.Max(0f, ball.Height + ball.RiseSpeed * seconds);

                bool isBehindLine = ball.Position.x < Table.Spec.HeadStringX;
                if (isBehindLine != wasBehindLine)
                    Report(SimEventType.BallCrossedHeadString, id, -1, ball.Position, ball.Velocity.magnitude, events);
            }
        }

        private void ReportBallsBelow(int id, float withinSeconds, List<SimEvent> events)
        {
            BallState flying = balls[id];
            for (int other = 0; other < balls.Length; other++)
            {
                bool hasTouched = (touchedInFlight[id] & (1 << other)) != 0;
                if (other == id || hasTouched || !balls[other].InPlay) continue;
                if (BallFlight.PassesOver(flying, balls[other], withinSeconds))
                    Report(SimEventType.BallPassedOver, id, other, flying.Position, flying.Velocity.magnitude, events);
            }
        }

        private void ResolveHit(in Hit hit, in PhysicsParams parameters, List<SimEvent> events)
        {
            switch (hit.Kind)
            {
                case HitKind.Ball:
                    HitBalls(hit.BallId, hit.OtherId, parameters, events);
                    break;
                case HitKind.Cushion:
                    HitCushion(hit.BallId, hit.Normal, parameters, events);
                    break;
                case HitKind.Pocket:
                    Drop(hit.BallId, hit.OtherId, events);
                    break;
                case HitKind.Cloth:
                    Land(hit.BallId, parameters, events);
                    break;
                case HitKind.CueTip:
                    float speed = cue.HitAgain(ref balls[BallSet.Cue]);
                    Report(SimEventType.CueHitAgain, BallSet.Cue, -1, cue.TipPosition, speed, events);
                    break;
            }
        }

        private void HitBalls(int idA, int idB, in PhysicsParams parameters, List<SimEvent> events)
        {
            if (!ClusterCollision.IsCluster(balls, idA, idB))
            {
                float closingSpeed = BallCollision.Resolve(ref balls[idA], ref balls[idB], parameters);
                ReportBallHit(idA, idB, closingSpeed, events);
                return;
            }

            cluster.Resolve(balls, idA, idB, parameters);
            for (int i = 0; i < cluster.Count; i++)
            {
                // Report the speed at which a lone pair would have needed the same push.
                ClusterCollision.Contact contact = cluster[i];
                float closingSpeed = 2f * contact.Impulse / (1f + parameters.BallRestitution);
                if (closingSpeed > 0f) ReportBallHit(contact.A, contact.B, closingSpeed, events);
            }
        }

        private void ReportBallHit(int idA, int idB, float speed, List<SimEvent> events)
        {
            touchedInFlight[idA] |= 1 << idB;
            touchedInFlight[idB] |= 1 << idA;

            // The referee needs the cue ball's first contact however soft it is. Pairs are found
            // lower id first, so the cue ball (0) is always idA.
            bool isFirstContact = idA == BallSet.Cue && cueBallHasNotHitYet;
            if (isFirstContact) cueBallHasNotHitYet = false;
            if (speed < SoftHitSpeed && !isFirstContact) return;

            Vector2 contact = (balls[idA].Position + balls[idB].Position) * 0.5f;
            Report(SimEventType.BallHitBall, idA, idB, contact, speed, events);

            if (idA != BallSet.Cue || balls[idB].Kind != BallKind.Bomb || speed < SpecialBalls.BlastHitSpeed) return;
            SpecialBalls.Explode(balls, idB);
            Report(SimEventType.BallExploded, idB, -1, balls[idB].Position, speed, events);
        }

        private void HitCushion(int ballId, Vector2 normal, PhysicsParams parameters, List<SimEvent> events)
        {
            ref BallState ball = ref balls[ballId];
            if (ballId != BallSet.Cue && pocketHelp.IsNear(ball.Position, out _)) parameters.CushionRestitution = 0f;
            float speedBefore = ball.Velocity.magnitude;
            float speed = CushionCollision.Resolve(ref ball, normal, parameters);
            if (speed < SoftHitSpeed) return;
            if (ball.Kind == BallKind.Rubber) SpecialBalls.SpringBack(ref ball, speedBefore);

            Vector2 contact = ball.Position - normal * Table.Spec.BallRadius;
            Report(SimEventType.BallHitCushion, ballId, -1, contact, speed, events);
        }

        private void Land(int ballId, in PhysicsParams parameters, List<SimEvent> events)
        {
            ref BallState ball = ref balls[ballId];
            if (TableArea.IsPastTheNose(ball.Position))
            {
                LeaveTable(ballId, events);
                return;
            }

            float downSpeed = -ball.RiseSpeed;
            BallFlight.Bounce(ref ball, downSpeed, parameters);
            if (downSpeed > SoftLanding)
                Report(SimEventType.BallLanded, ballId, -1, ball.Position, downSpeed, events);
        }

        private void LeaveTable(int ballId, List<SimEvent> events)
        {
            BallState ball = balls[ballId];
            RemoveBall(ballId);
            Report(SimEventType.BallOffTable, ballId, -1, ball.Position, ball.Velocity.magnitude, events);
        }

        private void Drop(int ballId, int pocketIndex, List<SimEvent> events)
        {
            float speed = balls[ballId].Velocity.magnitude;
            RemoveBall(ballId);
            Vector2 pocketCenter = Table.Geometry.Pockets[pocketIndex].Center;
            Report(SimEventType.BallPocketed, ballId, pocketIndex, pocketCenter, speed, events);
        }

        // A jumping ball can fly over the rail. A ball on the cloth never gets there, but a lost one would leave
        // the match stuck, so it counts as pocketed.
        private void RescueLostBalls(List<SimEvent> events)
        {
            for (int id = 0; id < balls.Length; id++)
            {
                if (!balls[id].InPlay || TableArea.IsSane(balls[id])) continue;

                if (balls[id].Height > 0f)
                {
                    LeaveTable(id, events);
                    continue;
                }
                balls[id].Velocity = Vector2.zero;
                Drop(id, TableArea.NearestPocket(balls[id].Position), events);
            }
        }

        private static void Report(SimEventType type, int ballId, int otherId, Vector2 position, float speed,
            List<SimEvent> events)
        {
            events.Add(new SimEvent
            {
                Type = type,
                BallId = ballId,
                OtherId = otherId,
                Position = position,
                Speed = speed
            });
        }
    }
}
