using System;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Realistic cueing only: the five bridge hands, the ones that are impossible from here greyed out, the name of
    /// the current one, and what it allows from here.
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
        private Label traitsLabel;
        private int shownBridge = -1;

        private void OnEnable()
        {
            picker = document.rootVisualElement.Q<VisualElement>("bridgePicker");
            nameLabel = picker.Q<Label>("bridgeLabel");
            traitsLabel = picker.Q<Label>("bridgeTraits");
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
            string traits = BridgeTraits.Describe(stance);
            if (traitsLabel.text != traits) traitsLabel.text = traits;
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

        private static string NameOf(Bridge bridge)
        {
            switch (bridge)
            {
                case Bridge.Open: return "Open";
                case Bridge.HighOpen: return "High";
                case Bridge.Closed: return "Closed";
                case Bridge.Rail: return "Rail";
                default: return "Rest";
            }
        }
    }
}
