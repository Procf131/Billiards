using System;
using Billiards.Progress;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Explains trick points next to the house rules: every kind of help with its key and price.</summary>
    internal static class TrickGuide
    {
        public static void Build(VisualElement list)
        {
            list.Clear();
            foreach (Perk perk in (Perk[])Enum.GetValues(typeof(Perk))) list.Add(BuildRow(perk));
        }

        private static VisualElement BuildRow(Perk perk)
        {
            var row = new VisualElement();
            row.AddToClassList("guide-row");
            var cap = MakeLabel("", "key");
            cap.name = KeyCaps.NameFor(PerkKeys.ActionOf(perk));
            row.Add(cap);

            var words = new VisualElement();
            words.AddToClassList("guide-row__words");
            string onlyRealistic = perk == Perk.SteadyHand ? " (realistic cueing only)" : "";
            words.Add(MakeLabel($"{TrickText.NameOf(perk)}, {PerkBank.PriceOf(perk)} points{onlyRealistic}", "guide-row__name"));
            words.Add(MakeLabel(TrickText.ExplanationOf(perk), "guide-row__text"));
            row.Add(words);
            return row;
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }
    }
}
