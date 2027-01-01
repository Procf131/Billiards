using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Progress
{
    /// <summary>How one ball got into its pocket, pieced together from the events of a shot.</summary>
    internal sealed class BallPath
    {
        // A ball rattling in the pocket jaws also touches cushions. That close to the hole it is no bank shot.
        private const float JawReach = 3f; // in ball diameters

        // A ball running along a rail may brush it. Only a real change of direction is a bank.
        private const float MinBankTurn = 25f;

        private readonly List<Vector2> cushionHits = new List<Vector2>();
        private readonly Vector2 pocket;

        public BallPath(IReadOnlyList<SimEvent> events, int ballId, int pocketIndex)
        {
            pocket = Table.Geometry.Pockets[pocketIndex].Center;

            bool isMoving = false;
            foreach (SimEvent simEvent in events)
            {
                bool isBallHit = simEvent.Type == SimEventType.BallHitBall;
                if (isBallHit && (simEvent.BallId == ballId || simEvent.OtherId == ballId))
                {
                    if (!isMoving) Start = simEvent.Position;
                    isMoving = true;
                    if (simEvent.BallId == BallSet.Cue || simEvent.OtherId == BallSet.Cue) WasHitByCueBall = true;
                }
                else if (simEvent.Type == SimEventType.BallHitCushion && simEvent.BallId == ballId)
                {
                    cushionHits.Add(simEvent.Position);
                }
                else if (simEvent.Type == SimEventType.BallPocketed && simEvent.BallId == ballId)
                {
                    break;
                }
            }
        }

        /// <summary>Where the ball was first hit.</summary>
        public Vector2 Start { get; private set; }

        public bool WasHitByCueBall { get; private set; }

        public float Distance => Vector2.Distance(Start, pocket);

        /// <summary>Unit direction the ball left in after the first hit.</summary>
        public Vector2 FirstDirection => ((cushionHits.Count > 0 ? cushionHits[0] : pocket) - Start).normalized;

        public int CountBanks()
        {
            int banks = 0;
            Vector2 previous = Start;
            for (int i = 0; i < cushionHits.Count; i++)
            {
                Vector2 hit = cushionHits[i];
                Vector2 next = i + 1 < cushionHits.Count ? cushionHits[i + 1] : pocket;
                bool isInTheJaws = Vector2.Distance(hit, pocket) < JawReach * Table.Spec.BallDiameter;
                if (!isInTheJaws && Vector2.Angle(hit - previous, next - hit) >= MinBankTurn) banks++;
                previous = hit;
            }
            return banks;
        }

        /// <summary>True if the ball started next to a cushion and followed it into the corner.</summary>
        public bool RanAlongRail(float maxDistanceFromRail, float minDistance)
        {
            TableSpec table = Table.Spec;
            bool besideLongRail = table.HalfWidth - Start.y * Mathf.Sign(pocket.y) <= maxDistanceFromRail;
            bool besideShortRail = table.HalfLength - Start.x * Mathf.Sign(pocket.x) <= maxDistanceFromRail;
            bool isCorner = Mathf.Abs(pocket.x) > table.HalfLength * 0.5f;
            return isCorner && (besideLongRail || besideShortRail) && Distance >= minDistance && CountBanks() == 0;
        }
    }
}
