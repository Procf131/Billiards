using System;
using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// What the sandbox can do besides playing: add balls and take them away, and go back to the position before the
    /// last shot. GameController says when that is allowed: see CanEditTable.
    /// </summary>
    public sealed class Sandbox
    {
        private const float WideStep = 0.13f; // new balls don't touch each other, as long as there is room
        private const float NarrowStep = 0.03f;

        private readonly TableSimulation beforeShot = new TableSimulation(PhysicsParams.Default);
        private TableSimulation table = new TableSimulation(PhysicsParams.Default);

        /// <summary>Balls were added, taken away or moved.</summary>
        public event Action Changed;

        /// <summary>What the last shot did, in numbers.</summary>
        public ShotMeter Meter { get; } = new ShotMeter();

        /// <summary>The shot that can be repeated, or null.</summary>
        public PlayedShot? LastShot { get; private set; }

        public bool IsOnTable(int ballId)
        {
            return table.GetBall(ballId).InPlay;
        }

        /// <summary>Takes this ball off the table, or puts it on a free spot.</summary>
        public void Toggle(int ballId)
        {
            if (IsOnTable(ballId)) table.RemoveBall(ballId);
            else if (TryFindSpot(WideStep, out Vector2 spot) || TryFindSpot(NarrowStep, out spot)) table.PlaceBall(ballId, spot);
            Changed?.Invoke();
        }

        /// <summary>
        /// Puts this ball on the table as what the player picked. One that lies there already changes into it, and one
        /// that is exactly that already goes away.
        /// </summary>
        public void Use(int ballId, BallKind kind)
        {
            bool isThere = IsOnTable(ballId);
            bool isTheSame = table.GetBall(ballId).Kind == kind;
            table.SetKind(ballId, kind);
            if (!isThere || isTheSame) Toggle(ballId);
            else Changed?.Invoke();
        }

        public BallKind KindOf(int ballId) => table.GetBall(ballId).Kind;

        /// <summary>Every ball on the table becomes something by chance. About every second one stays normal.</summary>
        public void Mix(int seed)
        {
            var random = new System.Random(seed);
            var kinds = (BallKind[])System.Enum.GetValues(typeof(BallKind));
            for (int id = BallSet.Cue + 1; id < BallSet.Count; id++)
            {
                bool isWild = IsOnTable(id) && random.Next(2) == 0;
                table.SetKind(id, isWild ? kinds[random.Next(1, kinds.Length)] : BallKind.Normal);
            }
            Changed?.Invoke();
        }

        /// <summary>Only the white stays.</summary>
        public void Clear()
        {
            for (int id = BallSet.Cue + 1; id < BallSet.Count; id++) table.RemoveBall(id);
            Changed?.Invoke();
        }

        /// <summary>A fresh triangle, and the white where the break is played from.</summary>
        public void Rack(int seed)
        {
            Clear();
            Vector2[] spots = RackBuilder.Build(GameMode.EightBall, seed, Table.Spec);
            for (int id = 0; id < spots.Length; id++) table.PlaceBall(id, spots[id]);
            Changed?.Invoke();
        }

        internal void Open(TableSimulation newTable)
        {
            table = newTable;
            LastShot = null;
            Meter.Reset();
        }

        internal void Remember(PlayedShot shot)
        {
            beforeShot.CopyFrom(table);
            LastShot = shot;
            Meter.Begin(shot);
        }

        internal void Restore()
        {
            table.CopyFrom(beforeShot);
            Changed?.Invoke();
        }

        // Outwards from the middle of the table, row by row.
        private bool TryFindSpot(float step, out Vector2 spot)
        {
            TableSpec spec = Table.Spec;
            for (float x = 0f; x < spec.HalfLength; x += step)
            {
                for (float y = 0f; y < spec.HalfWidth; y += step)
                {
                    spot = spec.ClampToArea(new Vector2(x, y), BallInHand.Anywhere);
                    if (table.IsFree(spot)) return true;
                }
            }
            spot = default;
            return false;
        }
    }
}
