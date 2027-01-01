using Billiards.Core;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Explains the special balls next to the house rules: every kind with the colour it glows in.</summary>
    internal static class WildGuide
    {
        public static void Build(VisualElement list)
        {
            list.Clear();
            foreach (BallKind kind in WildText.Kinds) list.Add(BuildRow(kind));
        }

        private static VisualElement BuildRow(BallKind kind)
        {
            var row = new VisualElement();
            row.AddToClassList("guide-row");

            var dot = new VisualElement();
            dot.AddToClassList("wild-dot");
            dot.style.borderTopColor = dot.style.borderRightColor = Palette.WildColor(kind);
            dot.style.borderBottomColor = dot.style.borderLeftColor = Palette.WildColor(kind);
            row.Add(dot);

            var words = new VisualElement();
            words.AddToClassList("guide-row__words");
            words.Add(MakeLabel(kind.ToString(), "guide-row__name"));
            words.Add(MakeLabel(WildText.ExplanationOf(kind), "guide-row__text"));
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
