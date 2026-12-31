using Billiards.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Shot power as a bar that turns from ivory through brass to the danger colour, and as a number.</summary>
    public sealed class PowerBar
    {
        // Built once: the number changes every frame while the player pulls back.
        private static readonly string[] Percentages = BuildPercentages();

        private readonly VisualElement fill;
        private readonly Label label;
        private float shownPower = -1f;

        public PowerBar(VisualElement fill, Label label)
        {
            this.fill = fill;
            this.label = label;
            Show(0f);
        }

        /// <summary>Safe to call every frame: the elements are only touched when the value changes.</summary>
        public void Show(float power)
        {
            if (power == shownPower) return;

            shownPower = power;
            fill.style.width = Length.Percent(power * 100f);
            fill.style.backgroundColor = ColorFor(power);
            label.text = power > 0f ? Percentages[Mathf.RoundToInt(power * 100f)] : "Power";
        }

        private static Color ColorFor(float power)
        {
            return power < 0.5f
                ? Color.Lerp(Palette.Ivory, Palette.Brass, power * 2f)
                : Color.Lerp(Palette.Brass, Palette.Danger, power * 2f - 1f);
        }

        private static string[] BuildPercentages()
        {
            var texts = new string[101];
            for (int i = 0; i < texts.Length; i++) texts[i] = i + "%";
            return texts;
        }
    }
}
