using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Trick points of both players, below their panels. Only in matches that are played with them.</summary>
    public sealed class TrickPanel : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private readonly PlayerTricks[] players = new PlayerTricks[2];
        private int lastShooter;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            players[0] = new PlayerTricks(root.Q<VisualElement>("tricksOne"), Buy);
            players[1] = new PlayerTricks(root.Q<VisualElement>("tricksTwo"), Buy);
            game.StateChanged += Refresh;
            game.TurnResolved += OnTurnResolved;
            game.TricksScored += OnTricksScored;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            game.TurnResolved -= OnTurnResolved;
            game.TricksScored -= OnTricksScored;
        }

        private void Refresh()
        {
            bool isVisible = game.Stage != TurnStage.Menu && game.Perks != null;
            bool canBuyNow = game.Stage == TurnStage.Aiming || game.Stage == TurnStage.PlacingCueBall;
            for (int player = 0; player < players.Length; player++)
            {
                players[player].SetVisible(isVisible);
                if (!isVisible) continue;

                bool mayBuy = canBuyNow && !game.IsComputerTurn && game.Match.CurrentPlayer == player;
                players[player].Show(game.Perks, player, mayBuy);
            }
        }

        private void Buy(Perk perk)
        {
            game.BuyPerk(perk);
        }

        // Comes just before TricksScored, which doesn't say whose shot it was.
        private void OnTurnResolved(TurnResult result)
        {
            lastShooter = result.Shooter;
        }

        private void OnTricksScored(int points, IReadOnlyList<TrickAward> awards)
        {
            players[lastShooter].ShowAwards(points, awards);
        }
    }
}
