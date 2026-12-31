using UnityEngine;

namespace Billiards.Core
{
    /// <summary>
    /// Real-world dimensions in metres, 7-foot "bar box" table with 2 1/4" balls.
    /// The smaller regulation table keeps ball numbers readable from a top-down camera.
    /// Table space is 2D: origin at the table centre, +x along the length, +y along the width.
    /// </summary>
    public static class TableSpec
    {
        public const float BallRadius = 0.028575f;
        public const float BallDiameter = BallRadius * 2f;

        /// <summary>Half of the playing area, measured to the cushion noses.</summary>
        public const float HalfLength = 0.965f;
        public const float HalfWidth = 0.4825f;

        /// <summary>Distance from the cushion nose back to the wooden rail.</summary>
        public const float CushionDepth = 0.05f;

        /// <summary>Height of the cushion nose above the cloth.</summary>
        public const float CushionHeight = 0.036f;

        /// <summary>Width of the wooden rail behind the cushions.</summary>
        public const float RailWidth = 0.09f;

        /// <summary>Nose-to-nose opening of the pockets.</summary>
        public const float CornerMouth = 0.120f;
        public const float SideMouth = 0.135f;

        /// <summary>Interior angle between the cushion nose and the pocket facing, in degrees.</summary>
        public const float CornerFacingAngle = 142f;
        public const float SideFacingAngle = 104f;

        /// <summary>Hole radius, and how far the hole centre sits outside the playing area.</summary>
        public const float CornerPocketRadius = 0.060f;
        public const float CornerPocketOffset = 0.025f;
        public const float SidePocketRadius = 0.058f;
        public const float SidePocketOffset = 0.052f;

        /// <summary>The break is shot from behind this line (smaller x).</summary>
        public const float HeadStringX = -HalfLength * 0.5f;

        public static readonly Vector2 CueSpot = new Vector2(HeadStringX, 0f);

        /// <summary>The front ball of the rack sits here; the rack extends towards +x.</summary>
        public static readonly Vector2 FootSpot = new Vector2(HalfLength * 0.5f, 0f);
    }
}
