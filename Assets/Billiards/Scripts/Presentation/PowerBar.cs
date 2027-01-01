using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Shot power as a number and a bar that changes colour in two steps. The colours are in Hud.uss.</summary>
    public sealed class PowerBar
    {
        private const float MediumPower = 0.35f;
        private const float HighPower = 0.75f;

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
            fill.EnableInClassList("power__fill--medium", power >= MediumPower);
            fill.EnableInClassList("power__fill--high", power >= HighPower);
            label.text = power > 0f ? Percentages[Mathf.RoundToInt(power * 100f)] : "Power";
        }

        private static string[] BuildPercentages()
        {
            var texts = new string[101];
            for (int i = 0; i < texts.Length; i++) texts[i] = i + "%";
            return texts;
        }
    }
}
