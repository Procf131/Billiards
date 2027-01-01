using UnityEngine;

namespace Billiards.Core
{
    /// <summary>
    /// Art bible. Style: clean semi-realistic late-night pool hall, one lamp over the table.
    /// Mood: warm lamp from above, cool dark room around it.
    /// Every colour in the project comes from here (or from the matching USS variables).
    /// </summary>
    public static class Palette
    {
        public static readonly Color Cloth = Hex(0x23727F);
        public static readonly Color ClothLine = Hex(0x4C97A1);
        public static readonly Color Cushion = Hex(0x1B5C68);
        public static readonly Color SnookerCloth = Hex(0x1F7A3D);
        public static readonly Color SnookerCushion = Hex(0x186131);
        public static readonly Color Wood = Hex(0x5A3522);
        public static readonly Color WoodDark = Hex(0x351E14);
        public static readonly Color Brass = Hex(0xC9A24B);
        public static readonly Color PocketBlack = Hex(0x0E0C0B);
        public static readonly Color Room = Hex(0x15181D);
        public static readonly Color Ivory = Hex(0xF2E8D5);
        public static readonly Color Ink = Hex(0x141414);
        public static readonly Color LampLight = Hex(0xFFEBCB);
        public static readonly Color Danger = Hex(0xD9503F);

        private static readonly Color[] BallColors =
        {
            Hex(0xF2E8D5), // cue
            Hex(0xF2B90F), // 1, 9  yellow
            Hex(0x1B3FAE), // 2, 10 blue
            Hex(0xD22630), // 3, 11 red
            Hex(0x5B2A86), // 4, 12 purple
            Hex(0xF26B1D), // 5, 13 orange
            Hex(0x0E7A3E), // 6, 14 green
            Hex(0x7A1F2B), // 7, 15 maroon
            Hex(0x141414)  // 8
        };

        private static readonly Color SnookerRed = Hex(0xB3161F);

        // From yellow up, in the order of SnookerSet.
        private static readonly Color[] SnookerColours =
        {
            Hex(0xF2C318), Hex(0x0F6B45), Hex(0x6B3A1E), Hex(0x1D5FC4), Hex(0xEE8FA8), Hex(0x141414)
        };

        /// <summary>Body colour of a ball in the given game.</summary>
        public static Color BallColor(GameMode mode, int ballId)
        {
            if (mode != GameMode.Snooker || ballId == BallSet.Cue) return BallColor(ballId);
            return SnookerSet.IsRed(ballId) ? SnookerRed : SnookerColours[ballId - SnookerSet.Yellow];
        }

        /// <summary>Body colour of a pool ball; stripes share the colour of the solid eight lower.</summary>
        public static Color BallColor(int ballId)
        {
            return BallColors[ballId > BallSet.Eight ? ballId - BallSet.Eight : ballId];
        }

        /// <summary>The glow that marks a special ball. None of them is the colour of a pool ball.</summary>
        public static Color WildColor(BallKind kind)
        {
            switch (kind)
            {
                case BallKind.Bomb: return Hex(0xFF4A1C);
                case BallKind.Iron: return Hex(0xC4D2E0);
                case BallKind.Magnet: return Hex(0x2FB4FF);
                case BallKind.Ghost: return Hex(0xE6FFF4);
                case BallKind.Rubber: return Hex(0xFF4FD8);
                default: return Color.clear;
            }
        }

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
        }
    }
}
