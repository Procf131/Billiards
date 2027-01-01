using UnityEngine;

namespace Billiards.AI
{
    public enum TrickKind
    {
        /// <summary>A direct pot that is hard by itself: very thin or very long. Only if there is nothing better.</summary>
        Precision,

        /// <summary>Object ball off a cushion.</summary>
        Bank,

        /// <summary>One ball knocks another one in.</summary>
        Combination,

        /// <summary>Cue ball off a cushion first.</summary>
        Kick,

        /// <summary>Cue ball glances off one ball and pots another.</summary>
        Carom,

        /// <summary>Cue ball curves around a blocker.</summary>
        Swerve,

        /// <summary>Cue ball flies over a blocker.</summary>
        Jump
    }

    /// <summary>A spectacular shot on the current table, proven by simulation.</summary>
    public struct TrickShot
    {
        public TrickKind Kind;

        /// <summary>Cushions the potted ball touches on purpose.</summary>
        public int Banks;

        /// <summary>Carom: where the cue ball has to arrive to pot the second ball. Null for everything else.</summary>
        public Vector2? SecondContact;

        /// <summary>For the player, for example "Bank shot".</summary>
        public string Name;

        /// <summary>Everything needed to play it. The call names the ball and pocket it is all about.</summary>
        public ShotCandidate Shot;

        /// <summary>How far the aim may be off, in degrees to either side. An estimate until it is simulated.</summary>
        public float AimTolerance;

        /// <summary>How far the power may be off, as a share of the power bar to either side.</summary>
        public float PowerTolerance;

        /// <summary>What the scorer would give for it, without any multiplier.</summary>
        public int Points;

        /// <summary>1 = forgiving, 3 = needs a steady hand.</summary>
        public int Stars;
    }
}
