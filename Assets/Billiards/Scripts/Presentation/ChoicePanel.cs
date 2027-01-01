using System;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Lets the current player answer the rules, for example after an illegal break or a push-out.</summary>
    public sealed class ChoicePanel : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private Dialog dialog;
        private Label titleLabel;
        private Label explanationLabel;
        private Label deciderLabel;
        private Button playOnButton;
        private Button passBackButton;
        private Button offenderPlaysAgainButton;
        private Button rerackAndBreakButton;
        private Button rerackOpponentBreaksButton;
        private TurnResult lastResult;

        private void OnEnable()
        {
            VisualElement panel = document.rootVisualElement.Q<VisualElement>("choicePanel");
            dialog = new Dialog(panel);
            titleLabel = panel.Q<Label>("choiceTitleLabel");
            explanationLabel = panel.Q<Label>("choiceExplanationLabel");
            deciderLabel = panel.Q<Label>("deciderLabel");
            playOnButton = panel.Q<Button>("playOnButton");
            passBackButton = panel.Q<Button>("passBackButton");
            offenderPlaysAgainButton = panel.Q<Button>("offenderPlaysAgainButton");
            rerackAndBreakButton = panel.Q<Button>("rerackAndBreakButton");
            rerackOpponentBreaksButton = panel.Q<Button>("rerackOpponentBreaksButton");
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            game.StateChanged += Refresh;
            game.TurnResolved += Remember;
            playOnButton.clicked += PlayOn;
            passBackButton.clicked += PassBack;
            offenderPlaysAgainButton.clicked += OffenderPlaysAgain;
            rerackAndBreakButton.clicked += RerackAndBreak;
            rerackOpponentBreaksButton.clicked += RerackOpponentBreaks;
        }

        private void Unsubscribe()
        {
            game.StateChanged -= Refresh;
            game.TurnResolved -= Remember;
            playOnButton.clicked -= PlayOn;
            passBackButton.clicked -= PassBack;
            offenderPlaysAgainButton.clicked -= OffenderPlaysAgain;
            rerackAndBreakButton.clicked -= RerackAndBreak;
            rerackOpponentBreaksButton.clicked -= RerackOpponentBreaks;
        }

        // The snapshot says what can be chosen, only the last verdict says why.
        private void Remember(TurnResult result)
        {
            lastResult = result;
        }

        private void Refresh()
        {
            if (game.Stage != TurnStage.Choosing)
            {
                dialog.Close();
                return;
            }

            MatchSnapshot match = game.Match;
            bool versusComputer = game.Settings.ComputerPlaysPlayer2;
            (titleLabel.text, explanationLabel.text) = HudText.ChoiceReason(match, lastResult, versusComputer);
            deciderLabel.text = PlayerLines.Of(match.CurrentPlayer, versusComputer).Deciding;

            ShowButton(playOnButton, TurnChoice.PlayOn, match);
            ShowButton(passBackButton, TurnChoice.PassBack, match);
            ShowButton(offenderPlaysAgainButton, TurnChoice.OffenderPlaysAgain, match);
            ShowButton(rerackAndBreakButton, TurnChoice.RerackAndBreak, match);
            ShowButton(rerackOpponentBreaksButton, TurnChoice.RerackOpponentBreaks, match);
            dialog.Open(playOnButton);
        }

        private void ShowButton(Button button, TurnChoice choice, MatchSnapshot match)
        {
            bool offered = !game.IsComputerTurn && Array.IndexOf(match.Choices, choice) >= 0;
            button.EnableInClassList("hidden", !offered);
        }

        private void PlayOn()
        {
            game.Choose(TurnChoice.PlayOn);
        }

        private void PassBack()
        {
            game.Choose(TurnChoice.PassBack);
        }

        private void OffenderPlaysAgain()
        {
            game.Choose(TurnChoice.OffenderPlaysAgain);
        }

        private void RerackAndBreak()
        {
            game.Choose(TurnChoice.RerackAndBreak);
        }

        private void RerackOpponentBreaks()
        {
            game.Choose(TurnChoice.RerackOpponentBreaks);
        }
    }
}
