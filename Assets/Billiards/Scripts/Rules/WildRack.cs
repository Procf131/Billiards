using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>
    /// Decides which balls of a rack are wild. Three kinds per rack, two balls of each, so every rack plays
    /// differently but stays readable. In 8-ball each player gets the same kinds.
    /// </summary>
    public static class WildRack
    {
        private const int KindsPerRack = 3;

        /// <summary>Indexed by ball id. The same seed always gives the same kinds.</summary>
        /// <param name="positions">The rack, as RackBuilder made it.</param>
        public static BallKind[] Choose(GameMode mode, Vector2[] positions, int seed)
        {
            var random = new System.Random(seed);
            var kinds = new BallKind[BallSet.Count];
            List<int> first = Candidates(mode, positions, 0);
            List<int> second = Candidates(mode, positions, 1);

            foreach (BallKind kind in PickKinds(random))
            {
                kinds[Take(first, second, random)] = kind;
                kinds[Take(second, first, random)] = kind;
            }
            return kinds;
        }

        private static List<BallKind> PickKinds(System.Random random)
        {
            var kinds = new List<BallKind> { BallKind.Bomb, BallKind.Iron, BallKind.Magnet, BallKind.Ghost, BallKind.Rubber };
            while (kinds.Count > KindsPerRack) kinds.RemoveAt(random.Next(kinds.Count));
            return kinds;
        }

        // The ball may stand in both lists; it can be wild only once.
        private static int Take(List<int> from, List<int> other, System.Random random)
        {
            int ball = from[random.Next(from.Count)];
            from.Remove(ball);
            other.Remove(ball);
            return ball;
        }

        /// <summary>
        /// 8-ball: the group of that player. Otherwise all balls that both players shoot at. Never the ball that
        /// decides the rack, and never the front ball: the break would use up a bomb before anybody has aimed at it.
        /// </summary>
        private static List<int> Candidates(GameMode mode, Vector2[] positions, int player)
        {
            var balls = new List<int>();
            int front = FrontBall(positions);
            int last = mode == GameMode.NineBall ? BallSet.Nine - 1 : 15; // snooker: the reds
            for (int id = 1; id <= last; id++)
            {
                if (id == front) continue;
                if (mode == GameMode.EightBall && BallSet.GroupOf(id) != (player == 0 ? BallGroup.Solids : BallGroup.Stripes)) continue;
                balls.Add(id);
            }
            return balls;
        }

        private static int FrontBall(Vector2[] positions)
        {
            int front = 1;
            int last = Mathf.Min(positions.Length - 1, 15);
            for (int id = 2; id <= last; id++)
            {
                if (positions[id].x < positions[front].x) front = id;
            }
            return front;
        }
    }
}
