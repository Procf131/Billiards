using System;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// The help the current player can pay for right now, above the power bar. What is too expensive does not
    /// take up space. Every kind of help introduces itself once, and explains itself under the mouse.
    /// </summary>
    public sealed class PerkBar : MonoBehaviour
    {
        private const string SeenPrefix = "SeenPerk.";
        private static readonly Perk[] Perks = (Perk[])Enum.GetValues(typeof(Perk));

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private ToastView toast;

        private readonly Button[] buttons = new Button[Perks.Length];
        private VisualElement row;

        private void OnEnable()
        {
            row = document.rootVisualElement.Q<VisualElement>("perkRow");
            row.Clear();
            for (int i = 0; i < Perks.Length; i++)
            {
                buttons[i] = BuildButton(Perks[i]);
                row.Add(buttons[i]);
            }
            game.StateChanged += Refresh;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
        }

        private void Refresh()
        {
            bool canShop = game.Stage == TurnStage.Aiming || game.Stage == TurnStage.PlacingCueBall;
            bool isVisible = game.Perks != null && canShop && !game.IsComputerTurn;
            row.EnableInClassList("hidden", !isVisible);
            if (!isVisible) return;

            int player = game.Match.CurrentPlayer;
            for (int i = 0; i < Perks.Length; i++) RefreshButton(buttons[i], Perks[i], player);
        }

        private void RefreshButton(Button button, Perk perk, int player)
        {
            bool isBought = game.Perks.IsActive(player, perk);
            bool isOffered = isBought || (DoesSomething(perk) && game.Perks.CanBuy(player, perk));
            button.EnableInClassList("hidden", !isOffered);
            button.EnableInClassList("perk--bought", isBought);
            if (isOffered && !isBought) IntroduceOnce(perk);
        }

        private bool DoesSomething(Perk perk)
        {
            return perk != Perk.SteadyHand || game.Settings.RealisticCue;
        }

        private void IntroduceOnce(Perk perk)
        {
            if (PlayerPrefs.GetInt(SeenPrefix + perk, 0) == 1) return;

            PlayerPrefs.SetInt(SeenPrefix + perk, 1);
            Explain(perk);
        }

        private void Explain(Perk perk)
        {
            toast.Show($"{TrickText.NameOf(perk)}: {TrickText.ExplanationOf(perk)}");
        }

        private Button BuildButton(Perk perk)
        {
            var button = new Button(() => game.BuyPerk(perk)) { focusable = false };
            button.AddToClassList("perk");
            button.RegisterCallback<PointerEnterEvent>(evt => Explain(perk));

            button.Add(MakeLabel("", "key", KeyCaps.NameFor(PerkKeys.ActionOf(perk))));
            button.Add(MakeLabel(TrickText.NameOf(perk), "perk__name", null));
            button.Add(MakeLabel(PerkBank.PriceOf(perk).ToString(), "perk__price", null));
            return button;
        }

        private static Label MakeLabel(string text, string className, string name)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }
    }
}
