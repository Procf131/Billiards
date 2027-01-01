using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The stroke that is being prepared: direction, tip position, power, bridge hand and cue angle. Whatever
    /// the player asks for, the values that come out are possible with the stance from here.
    /// </summary>
    internal sealed class StrokeSetup
    {
        private const float MaxElevation = 80f;

        // A raised cue can't be swung as freely. With realistic cueing StanceJudge has its own, stricter limits.
        private const float FreeSwingElevation = 10f;
        private const float SteepElevation = 50f;
        private const float SteepMaxPower = 0.45f;

        private const float SafeTipOffset = 1f; // further out the tip slips

        private Vector2 wantedTip;
        private float wantedPower;
        private float raisedBy;
        private bool isRealistic;

        public Vector2 Direction { get; set; } = Vector2.right;

        /// <summary>The player's choice. Stance.Bridge is the one really used.</summary>
        public Bridge Bridge { get; set; } = Bridge.Open;

        public Stance Stance { get; private set; } = Stance.Free;

        /// <summary>Degrees above level: what the stance needs plus what the player adds.</summary>
        public float Elevation => Mathf.Min(Stance.MinElevation + raisedBy, MaxElevation);

        /// <summary>Tip position. Remembers what the player wanted while the aim passes a spot where less is possible.</summary>
        public Vector2 Tip
        {
            get => LimitTip(wantedTip);
            set => wantedTip = LimitTip(value);
        }

        public float Power
        {
            get => Mathf.Min(wantedPower, Stance.MaxPower);
            set => wantedPower = Mathf.Clamp01(value);
        }

        /// <summary>How far the tip is off the wanted position right now, because the hand is not steady.</summary>
        public Vector2 TipWander { get; set; }

        /// <summary>Bought help: the tip holds wherever it hits.</summary>
        public bool NeverSlips { get; set; }

        /// <summary>For a new turn. The bridge stays: it is a habit, not part of one shot.</summary>
        public void Reset()
        {
            wantedTip = Vector2.zero;
            wantedPower = 0f;
            raisedBy = 0f;
            TipWander = Vector2.zero;
            NeverSlips = false;
        }

        public void Raise(float degrees)
        {
            raisedBy = Mathf.Clamp(raisedBy + degrees, 0f, Mathf.Max(0f, MaxElevation - Stance.MinElevation));
        }

        /// <summary>Works out what is possible from here. Call after every change of position, direction or bridge.</summary>
        public void Judge(TableSimulation table, bool realistic, bool rightHanded)
        {
            isRealistic = realistic;
            float raisedTo = raisedBy > 0f ? Elevation : 0f;
            Stance stance = StanceJudge.Judge(table, Direction, Bridge, rightHanded, isRealistic, Tip, raisedTo);
            if (!isRealistic)
            {
                float steepness = Mathf.InverseLerp(FreeSwingElevation, SteepElevation, stance.MinElevation + raisedBy);
                stance.MaxPower = Mathf.Lerp(1f, SteepMaxPower, steepness);
            }
            Stance = stance;
        }

        public void NextBridge()
        {
            int count = System.Enum.GetValues(typeof(Bridge)).Length;
            for (int step = 1; step < count; step++)
            {
                var candidate = (Bridge)(((int)Stance.Bridge + step) % count);
                if (!Stance.IsAvailable(candidate)) continue;
                Bridge = candidate;
                return;
            }
        }

        public CueStrike ToStrike(float speed)
        {
            Vector2 tip = Tip + TipWander;
            if (NeverSlips) tip = Vector2.ClampMagnitude(tip, SafeTipOffset);

            // In relaxed play side spin must not bend a shot only because the cue has to clear the rail.
            float bendingElevation = isRealistic ? Elevation : raisedBy;
            return new CueStrike { Direction = Direction, Speed = speed, TipOffset = tip, Elevation = bendingElevation };
        }

        // The reachable part of the ball is an ellipse with a different height above and below the centre.
        private Vector2 LimitTip(Vector2 tip)
        {
            float maxUp = tip.y >= 0f ? Stance.MaxFollow : Stance.MaxDraw;
            var share = new Vector2(ShareOf(tip.x, Stance.MaxSide), ShareOf(tip.y, maxUp));
            share = Vector2.ClampMagnitude(share, 1f);
            return new Vector2(share.x * Stance.MaxSide, share.y * maxUp);
        }

        private static float ShareOf(float value, float max)
        {
            return max > 0f ? value / max : 0f;
        }
    }
}
