using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The stroke that is being prepared: direction, tip position, power, bridge hand and cue angle. Whatever
    /// the player asks for, the values that come out are possible with the stance from here. Only the tip may go
    /// too far with realistic cueing, and then it slips.
    /// </summary>
    internal sealed class StrokeSetup
    {
        private const float MaxElevation = 80f;

        private const float FurthestTip = 1.5f; // nearly the edge of the ball
        private const float SlippingTip = 1.01f; // the physics only knows that every tip slips beyond 1
        private const float RoundingError = 0.002f;

        private Vector2 wantedTip;
        private float wantedPower;
        private bool isRealistic;
        private Bridge? chosenBridge;

        public Vector2 Direction { get; set; } = Vector2.right;

        /// <summary>
        /// The player's choice for this shot, and until there is one the hand that suits the spin. Stance.Bridge is the
        /// one really used.
        /// </summary>
        public Bridge Bridge
        {
            get => chosenBridge ?? StanceJudge.BridgeFor(Tip);
            set => chosenBridge = value;
        }

        public Stance Stance { get; private set; } = Stance.Free;

        /// <summary>Degrees the player adds to the angle the stance needs.</summary>
        public float RaisedBy { get; set; }

        /// <summary>Degrees above level: what the stance needs plus what the player adds.</summary>
        public float Elevation => Mathf.Min(Stance.MinElevation + RaisedBy, MaxElevation);

        /// <summary>
        /// Tip position. In relaxed play it stays where it is safe, and remembers what the player wanted while
        /// the aim passes a spot where less is possible.
        /// </summary>
        public Vector2 Tip
        {
            get => LimitTip(wantedTip);
            set => wantedTip = LimitTip(value);
        }

        /// <summary>
        /// How far off centre the tip holds right now. Near the centre that is always far enough: a tip that
        /// wanders a little never slips there, even if this hand can hardly get low.
        /// </summary>
        public float SlipLimit
        {
            get
            {
                float grip = Stance.GripTowards(Tip);
                return Mathf.Lerp(1f, grip, Tip.magnitude / grip);
            }
        }

        /// <summary>False if the tip is so far out that even a steady hand slips.</summary>
        public bool TipHolds => Tip.magnitude <= SlipLimit + RoundingError;

        public float Power
        {
            get => Mathf.Min(wantedPower, Stance.MaxPower);
            set => wantedPower = Mathf.Clamp01(value);
        }

        /// <summary>How far the tip is off the wanted position right now, because the hand is not steady.</summary>
        public Vector2 TipWander { get; set; }

        /// <summary>Bought help: the tip holds wherever it hits.</summary>
        public bool NeverSlips { get; set; }

        /// <summary>For a new turn.</summary>
        public void Reset()
        {
            chosenBridge = null;
            wantedTip = Vector2.zero;
            wantedPower = 0f;
            RaisedBy = 0f;
            TipWander = Vector2.zero;
            NeverSlips = false;
        }

        public void Raise(float degrees)
        {
            RaisedBy = Mathf.Clamp(RaisedBy + degrees, 0f, Mathf.Max(0f, MaxElevation - Stance.MinElevation));
        }

        /// <summary>Raises the cue so far that the strike gets this angle.</summary>
        public void RaiseTo(float strikeElevation)
        {
            RaisedBy = Mathf.Max(0f, strikeElevation - Stance.MinElevation);
        }

        /// <summary>Works out what is possible from here. Call after every change of position, direction or bridge.</summary>
        public void Judge(TableSimulation table, bool realistic, bool rightHanded)
        {
            isRealistic = realistic;
            float raisedTo = RaisedBy > 0f ? Elevation : 0f;
            Stance stance = StanceJudge.Judge(table, Direction, Bridge, rightHanded, isRealistic, Tip, raisedTo);
            if (!isRealistic) stance.MaxPower = RelaxedStroke.MaxPower(stance.MinElevation + RaisedBy);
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
            if (NeverSlips) tip = Vector2.ClampMagnitude(tip, SlipLimit);
            else if (isRealistic && tip.magnitude > SlipLimit + RoundingError) tip = tip.normalized * Mathf.Max(tip.magnitude, SlippingTip);

            float strikeElevation = isRealistic ? Elevation : RelaxedStroke.StrikeElevation(Stance.MinElevation, RaisedBy);
            return new CueStrike { Direction = Direction, Speed = speed, TipOffset = tip, Elevation = strikeElevation };
        }

        private Vector2 LimitTip(Vector2 tip)
        {
            return Vector2.ClampMagnitude(tip, isRealistic ? FurthestTip : Stance.GripTowards(tip));
        }
    }
}
