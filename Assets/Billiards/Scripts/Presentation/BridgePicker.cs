using System;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Realistic cueing only: the five bridge hands, the ones that are impossible from here greyed out, and
    /// the name of the current one with the angle of the cue.
    /// </summary>
    public sealed class BridgePicker : MonoBehaviour
    {
        private static readonly Bridge[] Bridges = (Bridge[])Enum.GetValues(typeof(Bridge));

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private readonly Button[] buttons = new Button[Bridges.Length];
        private readonly BridgeIcon[] icons = new BridgeIcon[Bridges.Length];
        private VisualElement picker;
        private Label nameLabel;
        private Label angleLabel;
        private int shownBridge = -1;
        private int shownAngle = -1;

        private void OnEnable()
        {
            picker = document.rootVisualElement.Q<VisualElement>("bridgePicker");
            nameLabel = picker.Q<Label>("bridgeLabel");
            angleLabel = picker.Q<Label>("elevationLabel");
            BuildButtons(picker.Q<VisualElement>("bridgeButtons"));
        }

        // Polled, because the stance changes with every aim direction.
        private void Update()
        {
            bool isVisible = game.Stage != TurnStage.Menu && game.Settings.RealisticCue;
            picker.EnableInClassList("hidden", !isVisible);
            if (!isVisible) return;

            Stance stance = game.Stance;
            for (int i = 0; i < Bridges.Length; i++) buttons[i].SetEnabled(stance.IsAvailable(Bridges[i]));
            ShowSelected((int)stance.Bridge);
            ShowAngle(Mathf.RoundToInt(game.CueElevation));
        }

        private void BuildButtons(VisualElement row)
        {
            row.Clear();
            shownBridge = -1;
            for (int i = 0; i < Bridges.Length; i++)
            {
                Bridge bridge = Bridges[i];
                icons[i] = new BridgeIcon(bridge);
                buttons[i] = new Button(() => game.Bridge = bridge) { focusable = false };
                buttons[i].AddToClassList("bridge");
                buttons[i].Add(icons[i]);
                row.Add(buttons[i]);
            }
        }

        private void ShowSelected(int index)
        {
            if (index == shownBridge) return;

            shownBridge = index;
            nameLabel.text = NameOf(Bridges[index]);
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].EnableInClassList("bridge--on", i == index);
                icons[i].MarkDirtyRepaint(); // a new colour alone does not repaint
            }
        }

        private void ShowAngle(int degrees)
        {
            if (degrees == shownAngle) return;

            shownAngle = degrees;
            angleLabel.text = degrees + "\u00B0";
        }

        private static string NameOf(Bridge bridge)
        {
            switch (bridge)
            {
                case Bridge.Open: return "Open bridge";
                case Bridge.HighOpen: return "High bridge";
                case Bridge.Closed: return "Closed bridge";
                case Bridge.Rail: return "Rail bridge";
                default: return "The rest";
            }
        }
    }
}
