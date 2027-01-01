using UnityEngine;

namespace Billiards.Core
{
    /// <summary>
    /// Dimensions of one kind of table and its balls, in metres. Table space is 2D: origin at the table centre,
    /// +x along the length, +y along the width. A new table is a new instance here; its cushions and pockets,
    /// the collisions and the 3D model all follow from it.
    /// </summary>
    public sealed class TableSpec
    {
        /// <summary>7-foot "bar box" with 2 1/4" balls. The challenges are laid out for this size.</summary>
        public static readonly TableSpec Pool = new TableSpec
        {
            BallRadius = 0.028575f,
            HalfLength = 0.965f,
            HalfWidth = 0.4825f,
            CushionDepth = 0.05f,
            CushionHeight = 0.036f,
            RailWidth = 0.09f,
            CornerMouth = 0.120f,
            SideMouth = 0.135f,
            CornerFacingAngle = 142f,
            SideFacingAngle = 104f,
            CornerPocketRadius = 0.060f,
            CornerPocketOffset = 0.025f,
            SidePocketRadius = 0.058f,
            SidePocketOffset = 0.052f,
            HeadStringX = -0.965f * 0.5f,
            CueSpot = new Vector2(-0.965f * 0.5f, 0f),
            FootSpot = new Vector2(0.965f * 0.5f, 0f)
        }.Finish();

        /// <summary>9-foot tournament table: the same balls, cushions and pockets, and a third more room.</summary>
        public static readonly TableSpec BigPool = new TableSpec
        {
            BallRadius = 0.028575f,
            HalfLength = 1.27f,
            HalfWidth = 0.635f,
            CushionDepth = 0.05f,
            CushionHeight = 0.036f,
            RailWidth = 0.1f,
            CornerMouth = 0.120f,
            SideMouth = 0.135f,
            CornerFacingAngle = 142f,
            SideFacingAngle = 104f,
            CornerPocketRadius = 0.060f,
            CornerPocketOffset = 0.025f,
            SidePocketRadius = 0.058f,
            SidePocketOffset = 0.052f,
            HeadStringX = -1.27f * 0.5f,
            CueSpot = new Vector2(-1.27f * 0.5f, 0f),
            FootSpot = new Vector2(1.27f * 0.5f, 0f)
        }.Finish();

        /// <summary>
        /// Full-size 12-foot snooker table with 52.5 mm balls. Playing area, baulk line, D and spots follow the
        /// WPBSA rules; the pockets there are defined by templates, so their sizes are approximations.
        /// </summary>
        public static readonly TableSpec Snooker = new TableSpec
        {
            BallRadius = 0.02625f,
            HalfLength = 1.7845f,
            HalfWidth = 0.889f,
            CushionDepth = 0.05f,
            CushionHeight = 0.0325f,
            RailWidth = 0.11f,
            CornerMouth = 0.098f,
            SideMouth = 0.106f,
            CornerFacingAngle = 142f,
            SideFacingAngle = 108f,
            CornerPocketRadius = 0.054f,
            CornerPocketOffset = 0.022f,
            SidePocketRadius = 0.052f,
            SidePocketOffset = 0.048f,
            HeadStringX = -1.7845f + 0.737f,
            DRadius = 0.292f,
            CueSpot = new Vector2(-1.7845f + 0.737f, 0.12f),
            FootSpot = new Vector2(1.7845f * 0.5f, 0f)
        }.Finish();

        private TableSpec() { }

        public float BallRadius { get; private set; }
        public float BallDiameter { get; private set; }

        /// <summary>Half of the playing area, measured to the cushion noses.</summary>
        public float HalfLength { get; private set; }
        public float HalfWidth { get; private set; }

        /// <summary>Distance from the cushion nose back to the wooden rail.</summary>
        public float CushionDepth { get; private set; }

        /// <summary>Height of the cushion nose above the cloth.</summary>
        public float CushionHeight { get; private set; }

        /// <summary>Width of the wooden rail behind the cushions.</summary>
        public float RailWidth { get; private set; }

        /// <summary>Nose-to-nose opening of the pockets.</summary>
        public float CornerMouth { get; private set; }
        public float SideMouth { get; private set; }

        /// <summary>Interior angle between the cushion nose and the pocket facing, in degrees.</summary>
        public float CornerFacingAngle { get; private set; }
        public float SideFacingAngle { get; private set; }

        /// <summary>Hole radius, and how far the hole centre sits outside the playing area.</summary>
        public float CornerPocketRadius { get; private set; }
        public float CornerPocketOffset { get; private set; }
        public float SidePocketRadius { get; private set; }
        public float SidePocketOffset { get; private set; }

        /// <summary>Pool: the break is shot from behind this line (smaller x). Snooker: the baulk line.</summary>
        public float HeadStringX { get; private set; }

        /// <summary>Snooker: radius of the half circle behind the baulk line. 0 on a pool table.</summary>
        public float DRadius { get; private set; }

        /// <summary>Where the cue ball waits for the break.</summary>
        public Vector2 CueSpot { get; private set; }

        /// <summary>Pool: the front ball of the rack; the rack extends towards +x. Snooker: the pink spot.</summary>
        public Vector2 FootSpot { get; private set; }

        /// <summary>Cushions, collision edges and pockets that follow from the numbers above.</summary>
        public TableGeometry Geometry { get; private set; }

        /// <param name="bigPool">9 feet instead of 7 for pool. Snooker has only one size.</param>
        public static TableSpec For(GameMode mode, bool bigPool = false)
        {
            if (mode == GameMode.Snooker) return Snooker;
            return bigPool ? BigPool : Pool;
        }

        /// <summary>
        /// Closest spot to the wanted one where a player with this right may put the cue ball down.
        /// Ignores other balls. BallInHand.None allows no spot, so the wanted one comes back unchanged.
        /// </summary>
        public Vector2 ClampToArea(Vector2 wanted, BallInHand right, float inset = 0f)
        {
            if (right == BallInHand.None) return wanted;

            float maxX = HalfLength - BallRadius - inset;
            float maxY = HalfWidth - BallRadius - inset;
            float lineX = right == BallInHand.Anywhere ? maxX : HeadStringX;
            var spot = new Vector2(Mathf.Clamp(wanted.x, -maxX, lineX), Mathf.Clamp(wanted.y, -maxY, maxY));
            if (right != BallInHand.InTheD) return spot;

            var centre = new Vector2(HeadStringX, 0f);
            return centre + Vector2.ClampMagnitude(spot - centre, DRadius);
        }

        private TableSpec Finish()
        {
            BallDiameter = BallRadius * 2f;
            Geometry = new TableGeometry(this);
            return this;
        }
    }
}
