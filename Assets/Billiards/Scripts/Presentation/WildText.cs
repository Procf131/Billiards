using Billiards.Core;

namespace Billiards.Presentation
{
    /// <summary>Names and one-line explanations of the special balls.</summary>
    public static class WildText
    {
        public static readonly BallKind[] Kinds =
        {
            BallKind.Bomb, BallKind.Iron, BallKind.Magnet, BallKind.Ghost, BallKind.Rubber
        };

        public static string ExplanationOf(BallKind kind)
        {
            switch (kind)
            {
                case BallKind.Bomb: return "Throws its neighbours away when the white hits it hard. Works once.";
                case BallKind.Iron: return "Three times as heavy. Hard to move, hard to stop.";
                case BallKind.Magnet: return "Bends the path of balls that roll past. The slower, the more.";
                case BallKind.Ghost: return "Only the white can touch it. All other balls go straight through.";
                case BallKind.Rubber: return "Jumps off the cushions and keeps rolling.";
                default: return "";
            }
        }
    }
}
