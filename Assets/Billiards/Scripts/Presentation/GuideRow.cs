using Billiards.Core;
using Billiards.Game;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>One line of the guide: keys, a hand or a colour on the left, the words next to it.</summary>
    internal static class GuideRow
    {
        public static VisualElement Build(GuideEntry entry)
        {
            var row = new VisualElement();
            row.AddToClassList("guide-line");

            var sign = new VisualElement();
            sign.AddToClassList("guide-line__sign");
            AddSign(sign, entry);
            row.Add(sign);

            var words = new VisualElement();
            words.AddToClassList("guide-line__words");
            words.Add(Label(entry.Name, "guide-row__name"));
            words.Add(Label(entry.Text, "guide-row__text"));
            row.Add(words);
            return row;
        }

        public static Label Label(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }

        private static void AddSign(VisualElement sign, GuideEntry entry)
        {
            foreach (GameAction key in entry.Keys) sign.Add(Label(KeyMap.LabelOf(key), "key"));
            if (entry.FixedKey != null) sign.Add(Label(entry.FixedKey, "key"));
            if (entry.Bridge.HasValue) sign.Add(new BridgeIcon(entry.Bridge.Value));
            if (!entry.Kind.HasValue) return;

            var dot = new VisualElement();
            dot.AddToClassList("wild-dot");
            dot.style.borderTopColor = dot.style.borderRightColor = Palette.WildColor(entry.Kind.Value);
            dot.style.borderBottomColor = dot.style.borderLeftColor = Palette.WildColor(entry.Kind.Value);
            sign.Add(dot);
        }
    }
}
