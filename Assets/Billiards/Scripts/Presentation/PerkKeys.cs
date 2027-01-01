using System;
using Billiards.Game;
using Billiards.Progress;

namespace Billiards.Presentation
{
    /// <summary>The hotkeys Perk1, Perk2... belong to the kinds of help in the order of the enum.</summary>
    public static class PerkKeys
    {
        private const string Prefix = "Perk";

        public static GameAction ActionOf(Perk perk)
        {
            return Enum.TryParse(Prefix + ((int)perk + 1), out GameAction action) ? action : GameAction.Perk1;
        }

        /// <summary>False if the action has nothing to do with bought help.</summary>
        public static bool TryGetPerk(GameAction action, out Perk perk)
        {
            string name = action.ToString();
            perk = default;
            if (!name.StartsWith(Prefix) || !int.TryParse(name.Substring(Prefix.Length), out int number)) return false;

            perk = (Perk)(number - 1);
            return true;
        }
    }
}
