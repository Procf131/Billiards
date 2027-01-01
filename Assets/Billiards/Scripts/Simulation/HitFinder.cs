using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    internal enum HitKind
    {
        None,
        Ball,
        Cushion,
        Pocket,
        Cloth,
        CueTip
    }

    /// <summary>The earliest contact found so far. Start with Time = how far ahead to look.</summary>
    internal struct Hit
    {
        public HitKind Kind;
        public float Time;

        /// <summary>In a ball-ball hit, the lower of the two ids.</summary>
        public int BallId;

        /// <summary>The other ball or the pocket index; -1 for cushions.</summary>
        public int OtherId;

        /// <summary>Cushions only: points from the contact towards the ball.</summary>
        public Vector2 Normal;
    }

    /// <summary>Each check replaces <c>earliest</c> only if it finds something sooner.</summary>
    internal static class HitFinder
    {
        public static void CheckBalls(in BallState a, in BallState b, ref Hit earliest)
        {
            // Nearly all pairs lie on the cloth, where the cheaper flat test is exact.
            bool isFlat = a.Height == 0f && b.Height == 0f && a.RiseSpeed == 0f && b.RiseSpeed == 0f;
            float time;
            bool meet = isFlat
                ? Sweep.ToCircle(a.Position - b.Position, a.Velocity - b.Velocity, Table.Spec.BallDiameter, out time)
                : Sweep.ToSphere(BallFlight.Centre(a) - BallFlight.Centre(b),
                    BallFlight.Velocity(a) - BallFlight.Velocity(b), Table.Spec.BallDiameter, out time);
            if (!meet || time >= earliest.Time) return;

            earliest = new Hit
            {
                Kind = HitKind.Ball,
                Time = time,
                BallId = Mathf.Min(a.Id, b.Id),
                OtherId = Mathf.Max(a.Id, b.Id)
            };
        }

        /// <summary>Everything that stands still: cloth, pockets and cushions.</summary>
        public static void CheckTable(in BallState ball, ref Hit earliest)
        {
            if (ball.RiseSpeed < 0f) CheckCloth(ball, ref earliest);
            if (StaysInTheOpen(ball, earliest.Time)) return;

            CheckPockets(ball, ref earliest);
            CheckCushions(ball, ref earliest);
        }

        private static void CheckCloth(in BallState ball, ref Hit earliest)
        {
            if (!BallFlight.ToCloth(ball, out float time) || time >= earliest.Time) return;
            earliest = new Hit { Kind = HitKind.Cloth, Time = time, BallId = ball.Id, OtherId = -1 };
        }

        // Most balls are nowhere near a rail, so this skips nearly all cushion and pocket tests.
        private static bool StaysInTheOpen(in BallState ball, float time)
        {
            Vector2 end = ball.Position + ball.Velocity * time;
            float x = Mathf.Max(Mathf.Abs(ball.Position.x), Mathf.Abs(end.x));
            float y = Mathf.Max(Mathf.Abs(ball.Position.y), Mathf.Abs(end.y));
            return x < Table.Spec.HalfLength - Table.Spec.BallRadius && y < Table.Spec.HalfWidth - Table.Spec.BallRadius;
        }

        private static void CheckPockets(in BallState ball, ref Hit earliest)
        {
            bool fliesOver = ball.Height > Table.Spec.BallRadius;
            Pocket[] pockets = Table.Geometry.Pockets;
            for (int i = 0; i < pockets.Length; i++)
            {
                if (fliesOver && !TableArea.HitsTheBackOf(pockets[i], ball)) continue;

                Vector2 offset = ball.Position - pockets[i].Center;
                float radius = pockets[i].Radius;

                // A jumping ball can come down inside the circle; all others have to cross its edge first.
                bool isAbove = BallFlight.IsAirborne(ball)
                    && (offset.sqrMagnitude < radius * radius || TableArea.HitsTheBackOf(pockets[i], ball));
                float time = 0f;
                if (!isAbove && !Sweep.ToCircle(offset, ball.Velocity, radius, out time)) continue;
                if (time >= earliest.Time) continue;

                earliest = new Hit { Kind = HitKind.Pocket, Time = time, BallId = ball.Id, OtherId = i };
            }
        }

        private static void CheckCushions(in BallState ball, ref Hit earliest)
        {
            bool fliesOver = ball.Height >= Table.Spec.CushionHeight;
            if (fliesOver) return;

            foreach (CushionSegment face in Table.Geometry.Segments)
            {
                if (!Sweep.ToFace(ball.Position, ball.Velocity, face, out float time)) continue;
                if (time < earliest.Time) TakeCushion(ball, time, face.Normal, ref earliest);
            }

            // Only the nose corners can be reached: the back corners lie inside the pocket circles.
            foreach (CushionShape cushion in Table.Geometry.Cushions)
            {
                CheckTip(ball, cushion.NoseStart, ref earliest);
                CheckTip(ball, cushion.NoseEnd, ref earliest);
            }
        }

        private static void CheckTip(in BallState ball, Vector2 tip, ref Hit earliest)
        {
            Vector2 offset = ball.Position - tip;
            if (!Sweep.ToCircle(offset, ball.Velocity, Table.Spec.BallRadius, out float time)) return;
            if (time < earliest.Time) TakeCushion(ball, time, (offset + ball.Velocity * time).normalized, ref earliest);
        }

        private static void TakeCushion(in BallState ball, float time, Vector2 normal, ref Hit earliest)
        {
            if (BallFlight.IsAirborne(ball) && !CushionCollision.Presses(ball, normal)) return;
            earliest = new Hit { Kind = HitKind.Cushion, Time = time, BallId = ball.Id, OtherId = -1, Normal = normal };
        }
    }
}
