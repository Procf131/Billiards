using Billiards.Core;

namespace Billiards.Presentation
{
    /// <summary>Questions the rules ask, in words for people who have never played the game before.</summary>
    public static class ChoiceText
    {
        /// <summary>Why the current player has to choose something before the next shot.</summary>
        public static (string title, string explanation) Reason(MatchSnapshot match, TurnResult last, bool versusComputer)
        {
            if (match.Mode == GameMode.Snooker)
            {
                string points = $"{PlayerLines.Of(1 - last.Shooter, versusComputer).GetsPoints} {last.PenaltyPoints} points.";
                string freeBall = match.FreeBall ? " Free ball: you may hit any ball." : "";
                return (HudText.DescribeFoul(last.Foul), $"{points}{freeBall} Who plays the next shot?");
            }
            if (last.WasPushOut)
            {
                return (PlayerLines.Of(last.Shooter, versusComputer).PushedOut, "Who plays from here?");
            }
            if (last.WasWeakBreak) return ("Weak break", "Fewer than three balls crossed the line.");
            if (last.Foul == Foul.IllegalBreak)
            {
                return ("Illegal break", "Fewer than four balls reached a cushion.");
            }
            string scratch = last.Foul == Foul.Scratch ? " The cue ball dropped too, so it is yours to place." : "";
            return ("Eight ball on the break", "The eight is back on its spot." + scratch);
        }

        public static string NameOf(TurnChoice choice)
        {
            switch (choice)
            {
                case TurnChoice.PlayOn: return "I play";
                case TurnChoice.PassBack: return "They play";
                case TurnChoice.OffenderPlaysAgain: return "They play again";
                case TurnChoice.RerackAndBreak: return "New rack, I break";
                default: return "New rack, they break";
            }
        }

        public static string MeaningOf(TurnChoice choice)
        {
            switch (choice)
            {
                case TurnChoice.PlayOn: return "You shoot with the balls as they lie";
                case TurnChoice.PassBack: return "Your opponent has to shoot from here";
                case TurnChoice.OffenderPlaysAgain: return "Good when you have no easy shot";
                case TurnChoice.RerackAndBreak: return "All balls back, your break";
                default: return "All balls back, they try again";
            }
        }
    }
}
