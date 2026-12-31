using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The top bar: whose turn it is, the score, and which balls are left.</summary>
    public sealed class MatchHud : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private readonly PlayerPanel[] players = new PlayerPanel[2];
        private VisualElement topBar;
        private NineBallRow nineBallRow;
        private Label statusLabel;

        private void OnEnable()
        {
            topBar = document.rootVisualElement.Q<VisualElement>("topBar");
            players[0] = new PlayerPanel(topBar.Q<VisualElement>("playerOne"));
            players[1] = new PlayerPanel(topBar.Q<VisualElement>("playerTwo"));
            nineBallRow = new NineBallRow(topBar.Q<VisualElement>("nineBallRow"));
            statusLabel = topBar.Q<Label>("statusLabel");
            game.StateChanged += Refresh;
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
        }

        private void Refresh()
        {
            bool inMenu = game.Stage == TurnStage.Menu;
            topBar.EnableInClassList("hidden", inMenu);
            if (inMenu) return;

            MatchSnapshot match = game.Match;
            MatchSettings settings = game.Settings;
            for (int player = 0; player < players.Length; player++) ShowPlayer(player, match, settings);

            bool isNineBall = settings.Mode == GameMode.NineBall;
            nineBallRow.SetVisible(isNineBall);
            if (isNineBall) nineBallRow.Show(match);

            statusLabel.text = HudText.Status(game.Stage, match, settings.ComputerPlaysPlayer2);
            statusLabel.EnableInClassList("status--warning", IsLastWarning(match));
        }

        private bool IsLastWarning(MatchSnapshot match)
        {
            bool aboutToPlay = game.Stage == TurnStage.PlacingCueBall || game.Stage == TurnStage.Aiming;
            return aboutToPlay && HudText.IsOnTwoFouls(match, match.CurrentPlayer);
        }

        private void ShowPlayer(int player, MatchSnapshot match, MatchSettings settings)
        {
            bool rackRunning = game.Stage != TurnStage.RackOver && game.Stage != TurnStage.MatchOver;
            string playerName = PlayerLines.Of(player, settings.ComputerPlaysPlayer2).Name;

            PlayerPanel panel = players[player];
            panel.ShowTurn(playerName, rackRunning && match.CurrentPlayer == player);
            panel.ShowRacks(game.RacksWon(player), settings.RaceTo);

            if (settings.Mode == GameMode.NineBall) panel.ShowNineBall(player, match);
            else panel.ShowEightBall(player, match);
        }
    }
}
