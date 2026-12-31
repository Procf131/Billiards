using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    internal enum HitKind
    {
        None,
        Ball,
        Cushion,
        Pocket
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
            Vector2 offset = a.Position - b.Position;
            Vector2 velocity = a.Velocity - b.Velocity;
            if (!Sweep.ToCircle(offset, velocity, Table.Spec.BallDiameter, out float time)) return;
            if (time >= earliest.Time) return;

            earliest = new Hit
            {
                Kind = HitKind.Ball,
                Time = time,
                BallId = Mathf.Min(a.Id, b.Id),
                OtherId = Mathf.Max(a.Id, b.Id)
            };
        }

        public static void CheckTable(in BallState ball, ref Hit earliest)
        {
            if (StaysInTheOpen(ball, earliest.Time)) return;

            CheckPockets(ball, ref earliest);
            CheckCushions(ball, ref earliest);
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
            Pocket[] pockets = Table.Geometry.Pockets;
            for (int i = 0; i < pockets.Length; i++)
            {
                Vector2 offset = ball.Position - pockets[i].Center;
                if (!Sweep.ToCircle(offset, ball.Velocity, pockets[i].Radius, out float time)) continue;
                if (time >= earliest.Time) continue;

                earliest = new Hit { Kind = HitKind.Pocket, Time = time, BallId = ball.Id, OtherId = i };
            }
        }

        private static void CheckCushions(in BallState ball, ref Hit earliest)
        {
            foreach (CushionSegment face in Table.Geometry.Segments)
            {
                if (!Sweep.ToFace(ball.Position, ball.Velocity, face, out float time)) continue;
                if (time >= earliest.Time) continue;

                earliest = CushionHit(ball.Id, time, face.Normal);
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
            if (time >= earliest.Time) return;

            earliest = CushionHit(ball.Id, time, (offset + ball.Velocity * time).normalized);
        }

        private static Hit CushionHit(int ballId, float time, Vector2 normal)
        {
            return new Hit { Kind = HitKind.Cushion, Time = time, BallId = ballId, OtherId = -1, Normal = normal };
        }
    }
}
