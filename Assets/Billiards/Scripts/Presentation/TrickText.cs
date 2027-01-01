using Billiards.Game;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>Words for trick points and the help they buy.</summary>
    public static class TrickText
    {
        private static readonly string[] Suggestions = BuildSuggestions();

        public static string NameOf(Perk perk)
        {
            switch (perk)
            {
                case Perk.LongLines: return "Long lines";
                case Perk.TrickSpotter: return "Trick spot";
                default: return "Steady";
            }
        }

        /// <summary>The found shot itself is drawn on the table, only the power needs words. Never allocates.</summary>
        public static string Suggestion(SuggestedShot? shot)
        {
            return shot.HasValue ? Suggestions[Mathf.RoundToInt(shot.Value.Power01 * 10f)] : "Looking for a trick shot...";
        }

        private static string[] BuildSuggestions()
        {
            var texts = new string[11];
            for (int i = 0; i < texts.Length; i++) texts[i] = $"Trick shot: {i * 10}% power";
            return texts;
        }
    }
}
