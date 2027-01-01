using System;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Stronger hand and mouse sensitivity. PlayerOptions stores them and tells the game.</summary>
    public sealed class PlaySettings : MonoBehaviour
    {
        // In the order of the buttons in Settings.uxml.
        private static readonly float[] Sensitivities = { 0.5f, 0.75f, 1f, 1.5f, 2f };
        private const int LeftOption = 1;

        [SerializeField] private UIDocument document;

        private OptionRow hand;
        private OptionRow sensitivity;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            hand = new OptionRow(root.Q<VisualElement>("handOptions"), null, PlayerOptions.LeftHanded ? LeftOption : 0);
            sensitivity = new OptionRow(root.Q<VisualElement>("sensitivityOptions"), null, IndexOfSensitivity());
            hand.Changed += ApplyHand;
            sensitivity.Changed += ApplySensitivity;
        }

        private void OnDisable()
        {
            hand.Changed -= ApplyHand;
            sensitivity.Changed -= ApplySensitivity;
            hand.Unbind();
            sensitivity.Unbind();
        }

        private static int IndexOfSensitivity()
        {
            int index = Array.FindIndex(Sensitivities, value => Mathf.Approximately(value, PlayerOptions.Sensitivity));
            return index >= 0 ? index : Array.IndexOf(Sensitivities, 1f);
        }

        private void ApplyHand()
        {
            PlayerOptions.LeftHanded = hand.Selected == LeftOption;
        }

        private void ApplySensitivity()
        {
            PlayerOptions.Sensitivity = Sensitivities[sensitivity.Selected];
        }
    }
}
