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
        private const string BoughtClass = "perk--bought";
        private static readonly Perk[] Perks = (Perk[])Enum.GetValues(typeof(Perk));

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private ToastView toast;
        [SerializeField] private SoundPlayer sounds;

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
            int player = game.Match.CurrentPlayer;
            bool isVisible = game.Perks != null && canShop && !game.IsWatching
                && !game.Perks.IsActive(player, Perk.TrickPlay); // then the trick card is in this place
            row.EnableInClassList("hidden", !isVisible);
            if (!isVisible) return;

            for (int i = 0; i < Perks.Length; i++) RefreshButton(buttons[i], Perks[i], player);
        }

        private void RefreshButton(Button button, Perk perk, int player)
        {
            bool isBought = game.Perks.IsActive(player, perk);
            bool isOffered = isBought || game.Perks.CanBuy(player, perk);
            button.EnableInClassList("hidden", !isOffered);
            if (isBought && !button.ClassListContains(BoughtClass)) sounds.PlayPerk();
            button.EnableInClassList(BoughtClass, isBought);
            button.Q(className: "perk__price").EnableInClassList("hidden", game.Perks.IsFree);
            if (isOffered && !isBought && !game.Perks.IsFree) IntroduceOnce(perk);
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
            button.Add(MakeLabel(TrickText.ShortNameOf(perk), "perk__name", null));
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
