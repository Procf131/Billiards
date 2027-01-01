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
        private SnookerRow snookerRow;
        private Label statusLabel;
        private string modeName;

        private void OnEnable()
        {
            topBar = document.rootVisualElement.Q<VisualElement>("topBar");
            players[0] = new PlayerPanel(topBar.Q<VisualElement>("playerOne"));
            players[1] = new PlayerPanel(topBar.Q<VisualElement>("playerTwo"));
            nineBallRow = new NineBallRow(topBar.Q<VisualElement>("nineBallRow"));
            snookerRow = new SnookerRow(topBar.Q<VisualElement>("snookerRow"));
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
            modeName = MenuText.ModeName(settings);
            bool isAlone = settings.Mode == GameMode.Challenge || settings.Mode == GameMode.Sandbox; // have panels of their own
            for (int player = 0; player < players.Length; player++)
            {
                players[player].SetVisible(!isAlone);
                if (!isAlone) ShowPlayer(player, match, settings);
            }

            bool isNineBall = settings.Mode == GameMode.NineBall;
            nineBallRow.SetVisible(isNineBall);
            if (isNineBall) nineBallRow.Show(match);

            bool isSnooker = settings.Mode == GameMode.Snooker;
            snookerRow.SetVisible(isSnooker);
            if (isSnooker) snookerRow.Show(match);

            statusLabel.text = HudText.Status(game.Stage, match, PlayerLines.SeatsOf(game));
            statusLabel.EnableInClassList("status--warning", IsLastWarning(match));
            statusLabel.EnableInClassList("hidden", statusLabel.text.Length == 0);
        }

        private bool IsLastWarning(MatchSnapshot match)
        {
            bool aboutToPlay = game.Stage == TurnStage.PlacingCueBall || game.Stage == TurnStage.Aiming;
            return aboutToPlay && HudText.IsOnTwoFouls(match, match.CurrentPlayer);
        }

        private void ShowPlayer(int player, MatchSnapshot match, MatchSettings settings)
        {
            bool rackRunning = game.Stage != TurnStage.RackOver && game.Stage != TurnStage.MatchOver;
            string playerName = PlayerLines.Of(player, PlayerLines.SeatsOf(game)).Name;

            PlayerPanel panel = players[player];
            bool isActive = rackRunning && match.CurrentPlayer == player;
            panel.ShowTurn(playerName, isActive);
            panel.ShowRacks(game.RacksWon(player), settings.RaceTo);

            bool seesLines = isActive && settings.AimAid != AimAid.Off && game.AimLinesVisible;
            panel.ShowLines(modeName, seesLines);
            panel.ShowTricks(player, game.Perks);

            switch (settings.Mode)
            {
                case GameMode.EightBall: panel.ShowEightBall(player, match); break;
                case GameMode.NineBall: panel.ShowNineBall(player, match); break;
                case GameMode.Snooker: panel.ShowSnooker(player, match); break;
            }
        }
    }
}
