using System;
using UnityEngine;

namespace Billiards.Core
{
    /// <summary>How the front hand holds the cue.</summary>
    public enum Bridge
    {
        /// <summary>Low and open: the tip gets down for draw.</summary>
        Open,

        /// <summary>Open on raised fingers: the tip gets up for follow, and the cue clears a ball in the way.</summary>
        HighOpen,

        /// <summary>Finger looped around the cue: steadiest for hard and long shots, but hides fine spin.</summary>
        Closed,

        /// <summary>Hand on the wooden rail. The only choice when the cue ball is close to a cushion.</summary>
        Rail,

        /// <summary>Mechanical bridge (the rest) for balls out of reach.</summary>
        Rest
    }

    /// <summary>What makes a shot awkward. Several can apply at once.</summary>
    [Flags]
    public enum StanceProblem
    {
        None = 0,

        /// <summary>A ball sits under the cue, so the butt has to come up.</summary>
        OverBall = 1,
        OverRail = 2,
        LongReach = 4,

        /// <summary>The table is in the way for this player's stronger hand.</summary>
        WrongHand = 8,

        /// <summary>Too far even with a stretched arm: only the rest gets there.</summary>
        OutOfReach = 16
    }

    /// <summary>What a player can physically do with the cue from one position. A new one for every aim direction.</summary>
    public struct Stance
    {
        public Bridge Bridge;

        /// <summary>Bit n is set when bridge n can be used here.</summary>
        public int AvailableBridges;

        /// <summary>Lowest angle of the cue that clears balls and rail, in degrees.</summary>
        public float MinElevation;

        /// <summary>Ball that forces the cue up, or -1.</summary>
        public int BallInTheWay;

        /// <summary>1 = rock steady, 0 = hardly playable.</summary>
        public float Steadiness;

        /// <summary>Hardest shot possible from here, 0..1 of full power.</summary>
        public float MaxPower;

        /// <summary>
        /// How far off centre this hand can place the tip well, in units of CueStrike.TipOffset. With realistic
        /// cueing the tip may go further, but there it slips. See GripTowards.
        /// </summary>
        public float MaxFollow;
        public float MaxDraw;
        public float MaxSide;

        public StanceProblem Problems;

        public bool IsAvailable(Bridge bridge)
        {
            return (AvailableBridges & (1 << (int)bridge)) != 0;
        }

        /// <summary>
        /// How far off centre the tip holds in the direction of this one: half ellipses up and down, and never
        /// further than 1, where every tip slips.
        /// </summary>
        public float GripTowards(Vector2 tip)
        {
            float length = tip.magnitude;
            if (length == 0f) return 1f;

            float maxUp = tip.y >= 0f ? MaxFollow : MaxDraw;
            float share = new Vector2(tip.x / MaxSide, tip.y / maxUp).magnitude;
            return Mathf.Min(1f, length / share);
        }

        /// <summary>No limits at all, for when nothing about the stance matters.</summary>
        public static Stance Free => new Stance
        {
            AvailableBridges = ~0,
            BallInTheWay = -1,
            Steadiness = 1f,
            MaxPower = 1f,
            MaxFollow = 1f,
            MaxDraw = 1f,
            MaxSide = 1f
        };
    }
}
