using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Shown after every rack and after the match: who won, why, and the score.</summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private RecordKeeper keeper;

        private Dialog dialog;
        private Label winnerLabel;
        private Label reasonLabel;
        private Label firstNameLabel;
        private Label scoreLabel;
        private Label secondNameLabel;
        private Label tallyLabel;
        private Button continueButton;
        private Button mainMenuButton;

        private void OnEnable()
        {
            VisualElement panel = document.rootVisualElement.Q<VisualElement>("resultPanel");
            dialog = new Dialog(panel);
            winnerLabel = panel.Q<Label>("winnerLabel");
            reasonLabel = panel.Q<Label>("resultReasonLabel");
            firstNameLabel = panel.Q<Label>("firstNameLabel");
            scoreLabel = panel.Q<Label>("scoreLabel");
            secondNameLabel = panel.Q<Label>("secondNameLabel");
            tallyLabel = panel.Q<Label>("tallyLabel");
            continueButton = panel.Q<Button>("continueButton");
            mainMenuButton = panel.Q<Button>("resultMenuButton");

            game.StateChanged += Refresh;
            continueButton.clicked += Continue;
            mainMenuButton.clicked += game.ReturnToMenu;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            continueButton.clicked -= Continue;
            mainMenuButton.clicked -= game.ReturnToMenu;
        }

        private void Refresh()
        {
            bool matchOver = game.Stage == TurnStage.MatchOver;
            bool isOver = matchOver || game.Stage == TurnStage.RackOver;
            if (!isOver || game.Settings.Mode == GameMode.Challenge) // ChallengeHud shows its own result
            {
                dialog.Close();
                return;
            }

            ShowResult(matchOver);
            dialog.Open(continueButton);
        }

        private void ShowResult(bool matchOver)
        {
            MatchSnapshot match = game.Match;
            bool versusComputer = game.Settings.ComputerPlaysPlayer2;
            PlayerLines winner = PlayerLines.Of(match.Winner, versusComputer);

            bool isSnooker = match.Mode == GameMode.Snooker;
            string winsRack = isSnooker ? winner.WinsFrame : winner.WinsRack;

            winnerLabel.text = matchOver ? winner.WinsMatch : winsRack;
            reasonLabel.text = HudText.RackEndReason(match, versusComputer);
            firstNameLabel.text = PlayerLines.Of(0, versusComputer).Name;
            scoreLabel.text = $"{game.RacksWon(0)} : {game.RacksWon(1)}";
            secondNameLabel.text = PlayerLines.Of(1, versusComputer).Name;
            continueButton.text = matchOver ? "Play again" : isSnooker ? "Next frame" : "Next rack";
            tallyLabel.text = HudText.Tally(keeper.MatchesTonight(0), keeper.MatchesTonight(1), versusComputer);
            tallyLabel.EnableInClassList("hidden", !matchOver);
        }

        private void Continue()
        {
            if (game.Stage == TurnStage.MatchOver) game.StartMatch(game.Settings);
            else game.StartNextRack();
        }
    }
}
