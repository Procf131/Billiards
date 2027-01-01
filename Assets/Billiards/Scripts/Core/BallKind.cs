namespace Billiards.Core
{
    /// <summary>What a ball can do in a match with wild balls. The rules of the game treat all kinds the same.</summary>
    public enum BallKind
    {
        Normal,

        /// <summary>Throws its neighbours away when the cue ball hits it hard. Once; after that it is a normal ball.</summary>
        Bomb,

        /// <summary>Three times as heavy: hard to move, and hard to stop.</summary>
        Iron,

        /// <summary>While it lies still, it bends the path of every ball that rolls past.</summary>
        Magnet,

        /// <summary>Only the cue ball can touch it. All others go straight through.</summary>
        Ghost,

        /// <summary>Loses hardly any speed on a cushion.</summary>
        Rubber
    }
}
