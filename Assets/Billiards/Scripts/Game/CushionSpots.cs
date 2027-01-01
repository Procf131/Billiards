using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The cushions one ball plays during a shot, as spots to aim at. They end at the first pocket edge the
    /// ball touches, because where it goes from there is luck.
    /// </summary>
    internal sealed class CushionSpots
    {
        private readonly List<Vector2> spots = new List<Vector2>(CushionMark.MaxDots);
        private Vector2 lastContact;
        private bool isOver;

        public int Count => spots.Count;

        public Vector2 this[int index] => spots[index];

        public void Clear()
        {
            spots.Clear();
            isOver = false;
        }

        /// <param name="contact">Where the ball touches the cushion.</param>
        /// <param name="spot">Where to draw it.</param>
        public void Add(Vector2 contact, Vector2 spot)
        {
            // A ball that runs along a cushion touches it many times.
            bool isSameCushion = spots.Count > 0 && Vector2.Distance(lastContact, contact) < Table.Spec.BallDiameter;
            lastContact = contact;
            isOver |= spots.Count == CushionMark.MaxDots || IsAtPocket(contact);
            if (!isOver && !isSameCushion) spots.Add(spot);
        }

        private static bool IsAtPocket(Vector2 contact)
        {
            foreach (Pocket pocket in Table.Geometry.Pockets)
            {
                if (Vector2.Distance(contact, pocket.Center) < pocket.Radius + Table.Spec.BallDiameter) return true;
            }
            return false;
        }
    }
}
