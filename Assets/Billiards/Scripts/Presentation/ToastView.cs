using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Short messages that fade out by themselves, mostly about what the last shot changed. The fade is a
    /// USS transition.
    /// </summary>
    public sealed class ToastView : MonoBehaviour
    {
        private const long VisibleMilliseconds = 5000;
        private const float MagnetNearby = 0.35f; // metres from the pocket: about as far as a magnet ball pulls

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement toast;
        private VisualElement balls;
        private Label label;
        private IVisualElementScheduledItem hideTimer;
        private bool hasSlipped;
        private readonly List<(int ball, bool byMagnet)> potted = new List<(int, bool)>();

        private void OnEnable()
        {
            toast = document.rootVisualElement.Q<VisualElement>("toast");
            balls = toast.Q<VisualElement>("toastBalls");
            label = toast.Q<Label>("toastLabel");
            hideTimer = toast.schedule.Execute(Hide);
            hideTimer.Pause();
            game.TurnResolved += OnTurnResolved;
            game.SimulationEvent += OnSimulationEvent;
            game.ShotRefused += OnShotRefused;
            game.Miscued += OnMiscued;
            game.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            hideTimer.Pause();
            game.TurnResolved -= OnTurnResolved;
            game.SimulationEvent -= OnSimulationEvent;
            game.ShotRefused -= OnShotRefused;
            game.Miscued -= OnMiscued;
            game.StateChanged -= OnStateChanged;
        }

        private void OnTurnResolved(TurnResult result)
        {
            bool wasMiscue = hasSlipped;
            hasSlipped = false;
            (int, bool)[] dropped = potted.ToArray();
            potted.Clear();

            // The result panel or the question at the bottom tells that story.
            if (result.Winner >= 0 || game.Match.HasChoices) return;

            string message = HudText.Announcement(result, game.Match, PlayerLines.SeatsOf(game));
            if (wasMiscue) message = "Miscue! " + message;
            if (message.Length > 0 || dropped.Length > 0) Show(message, result.Foul != Foul.None, dropped);
        }

        // Nobody should have to count the balls to know what has just dropped.
        private void OnSimulationEvent(SimEvent simEvent)
        {
            if (simEvent.Type != SimEventType.BallPocketed || simEvent.BallId == BallSet.Cue) return;
            potted.Add((simEvent.BallId, IsNearMagnet(simEvent)));
            Show("", false, potted);
        }

        // The picture to recognise a ball at a glance, and its name for those that look alike.
        private void ShowBalls(IReadOnlyList<(int ball, bool byMagnet)> dropped)
        {
            balls.Clear();
            balls.EnableInClassList("hidden", dropped == null || dropped.Count == 0);
            if (dropped == null || dropped.Count == 0) return;

            balls.Add(MakeText("Potted"));
            foreach ((int ball, bool byMagnet) in dropped)
            {
                var pip = new BallPip();
                pip.ShowBall(game.Settings.Mode, ball, true);
                balls.Add(pip);
                string name = game.Settings.Mode == GameMode.Snooker ? BallNames.Of(ball, GameMode.Snooker) : ball.ToString();
                balls.Add(MakeText(byMagnet ? name + " (magnet)" : name));
            }
        }

        private static Label MakeText(string text)
        {
            var part = new Label(text) { pickingMode = PickingMode.Ignore };
            part.AddToClassList("toast__text");
            return part;
        }

        private bool IsNearMagnet(SimEvent pot)
        {
            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = game.GetBall(id);
                bool isMagnet = ball.InPlay && ball.Kind == BallKind.Magnet && id != pot.BallId;
                if (isMagnet && Vector2.Distance(ball.Position, pot.Position) < MagnetNearby) return true;
            }
            return false;
        }

        private void OnShotRefused(ShotRefusal refusal)
        {
            Show(HudText.DescribeRefusal(refusal), true);
        }

        // Otherwise the weak shot that follows looks like a mistake of the game.
        private void OnMiscued()
        {
            hasSlipped = true;
            Show("Miscue! The tip slipped off the ball");
        }

        private void OnStateChanged()
        {
            bool stale = game.Stage == TurnStage.Menu || game.Stage == TurnStage.RackOver || game.Stage == TurnStage.MatchOver;
            if (stale) Hide();
        }

        public void Show(string message, bool isFoul = false)
        {
            Show(message, isFoul, null);
        }

        private void Show(string message, bool isFoul, IReadOnlyList<(int ball, bool byMagnet)> dropped)
        {
            ShowBalls(dropped);
            label.text = message;
            toast.EnableInClassList("toast--foul", isFoul);
            toast.AddToClassList("toast--visible");
            hideTimer.ExecuteLater(VisibleMilliseconds);
        }

        private void Hide()
        {
            toast.RemoveFromClassList("toast--visible");
        }
    }
}
