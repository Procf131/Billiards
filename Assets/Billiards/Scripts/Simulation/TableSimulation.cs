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

        // Reached only when balls are wedged together, for example two in one pocket jaw. The balls then
        // stand still for the rest of the step instead of moving into each other.
        private const int MaxHitsPerStep = 256;

        private readonly BallState[] balls = new BallState[BallSet.Count];
        private readonly ClusterCollision cluster = new ClusterCollision();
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

        /// <summary>Puts a ball in play, at rest.</summary>
        public void PlaceBall(int ballId, Vector2 position)
        {
            balls[ballId] = new BallState { Id = ballId, Position = position, InPlay = true };
        }

        /// <summary>Takes a ball off the table. It keeps its last position.</summary>
        public void RemoveBall(int ballId)
        {
            balls[ballId] = new BallState { Id = ballId, Position = balls[ballId].Position };
        }

        /// <summary>
        /// True if a ball centred here lies inside the cushion noses, clear of the pocket holes,
        /// and touches no ball in play except <paramref name="ignoreBallId"/>.
        /// </summary>
        public bool IsFree(Vector2 position, int ignoreBallId = -1)
        {
            if (Mathf.Abs(position.x) > Table.Spec.HalfLength - Table.Spec.BallRadius) return false;
            if (Mathf.Abs(position.y) > Table.Spec.HalfWidth - Table.Spec.BallRadius) return false;

            foreach (Pocket pocket in Table.Geometry.Pockets)
            {
                if (IsWithin(position, pocket.Center, pocket.Radius + Table.Spec.BallRadius)) return false;
            }

            foreach (BallState ball in balls)
            {
                if (!ball.InPlay || ball.Id == ignoreBallId) continue;
                if (IsWithin(position, ball.Position, Table.Spec.BallDiameter)) return false;
            }
            return true;
        }

        /// <summary>Hits the cue ball.</summary>
        public void Strike(CueStrike strike)
        {
            CueImpact.Strike(ref balls[BallSet.Cue], strike, Parameters);
            cueBallHasNotHitYet = true;
        }

        /// <summary>Runs as many whole steps as fit in the elapsed time and appends what happened, in time order.</summary>
        public void Advance(float deltaSeconds, List<SimEvent> events)
        {
            pendingSeconds += Mathf.Clamp(deltaSeconds, 0f, MaxAdvanceSeconds);
            while (pendingSeconds >= StepSeconds)
            {
                pendingSeconds -= StepSeconds;
                if (AnyMoving) Step(events);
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
                if (balls[id].InPlay && BallMotion.IsMoving(balls[id]))
                    BallMotion.ApplyCloth(ref balls[id], parameters, StepSeconds);
            }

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
            for (int a = 0; a < balls.Length; a++)
            {
                if (!Travels(a)) continue;

                HitFinder.CheckTable(balls[a], ref earliest);
                for (int b = 0; b < balls.Length; b++)
                {
                    bool isAlreadyChecked = b < a && Travels(b);
                    if (b != a && balls[b].InPlay && !isAlreadyChecked)
                        HitFinder.CheckBalls(balls[a], balls[b], ref earliest);
                }
            }
            return earliest;
        }

        private bool Travels(int id)
        {
            return balls[id].InPlay && balls[id].Velocity.sqrMagnitude > 0f;
        }

        private void MoveBalls(float seconds, List<SimEvent> events)
        {
            for (int id = 0; id < balls.Length; id++)
            {
                if (!Travels(id)) continue;

                ref BallState ball = ref balls[id];
                bool wasBehindLine = ball.Position.x < Table.Spec.HeadStringX;
                ball.Position += ball.Velocity * seconds;

                bool isBehindLine = ball.Position.x < Table.Spec.HeadStringX;
                if (isBehindLine != wasBehindLine)
                    Report(SimEventType.BallCrossedHeadString, id, -1, ball.Position, ball.Velocity.magnitude, events);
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
            // The referee needs the cue ball's first contact however soft it is. Pairs are found
            // lower id first, so the cue ball (0) is always idA.
            bool isFirstContact = idA == BallSet.Cue && cueBallHasNotHitYet;
            if (isFirstContact) cueBallHasNotHitYet = false;
            if (speed < SoftHitSpeed && !isFirstContact) return;

            Vector2 contact = (balls[idA].Position + balls[idB].Position) * 0.5f;
            Report(SimEventType.BallHitBall, idA, idB, contact, speed, events);
        }

        private void HitCushion(int ballId, Vector2 normal, in PhysicsParams parameters, List<SimEvent> events)
        {
            ref BallState ball = ref balls[ballId];
            float speed = CushionCollision.Resolve(ref ball, normal, parameters);
            if (speed < SoftHitSpeed) return;

            Vector2 contact = ball.Position - normal * Table.Spec.BallRadius;
            Report(SimEventType.BallHitCushion, ballId, -1, contact, speed, events);
        }

        private void Drop(int ballId, int pocketIndex, List<SimEvent> events)
        {
            float speed = balls[ballId].Velocity.magnitude;
            RemoveBall(ballId);
            Vector2 pocketCenter = Table.Geometry.Pockets[pocketIndex].Center;
            Report(SimEventType.BallPocketed, ballId, pocketIndex, pocketCenter, speed, events);
        }

        // Should never trigger, but a lost ball would leave the match stuck, so it counts as pocketed.
        private void RescueLostBalls(List<SimEvent> events)
        {
            for (int id = 0; id < balls.Length; id++)
            {
                if (!balls[id].InPlay || IsSane(balls[id])) continue;

                balls[id].Velocity = Vector2.zero;
                Drop(id, NearestPocket(balls[id].Position), events);
            }
        }

        // Every comparison with NaN is false, so broken numbers count as lost too.
        private static bool IsSane(in BallState ball)
        {
            return Mathf.Abs(ball.Position.x) <= Table.Spec.HalfLength + Table.Spec.CushionDepth
                && Mathf.Abs(ball.Position.y) <= Table.Spec.HalfWidth + Table.Spec.CushionDepth
                && ball.Velocity.sqrMagnitude < float.MaxValue
                && ball.AngularVelocity.sqrMagnitude < float.MaxValue;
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

        private static int NearestPocket(Vector2 position)
        {
            Pocket[] pockets = Table.Geometry.Pockets;
            int nearest = 0;
            for (int i = 1; i < pockets.Length; i++)
            {
                float distance = (pockets[i].Center - position).sqrMagnitude;
                if (distance < (pockets[nearest].Center - position).sqrMagnitude) nearest = i;
            }
            return nearest;
        }

        private static bool IsWithin(Vector2 a, Vector2 b, float distance)
        {
            return (a - b).sqrMagnitude <= distance * distance;
        }
    }
}
