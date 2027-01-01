using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The tools of the sandbox: every ball as a button, the last shot again, and what it did in numbers.</summary>
    public sealed class SandboxPanel : MonoBehaviour
    {
        private const float SpinWorthNaming = 0.05f;

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private readonly BallPip[] pips = new BallPip[BallSet.PoolCount];
        private VisualElement panel;
        private VisualElement tools;
        private Label help;
        private Label report;
        private Button repeatButton;
        private Button trickButton;
        private Button rackButton;
        private Button clearButton;
        private Button randomButton;
        private OptionRow kinds;

        private void OnEnable()
        {
            panel = document.rootVisualElement.Q<VisualElement>("sandboxPanel");
            tools = panel.Q<VisualElement>("sandboxTools");
            help = panel.Q<Label>("sandboxHelp");
            report = panel.Q<Label>("sandboxReport");
            repeatButton = panel.Q<Button>("sandboxRepeatButton");
            trickButton = panel.Q<Button>("sandboxTrickButton");
            rackButton = panel.Q<Button>("sandboxRackButton");
            clearButton = panel.Q<Button>("sandboxClearButton");
            randomButton = panel.Q<Button>("sandboxRandomButton");
            kinds = new OptionRow(panel.Q<VisualElement>("sandboxKinds")); // in the order of BallKind
            BuildBalls(panel.Q<VisualElement>("sandboxBalls"));

            game.StateChanged += Refresh;
            repeatButton.clicked += game.RepeatShot;
            trickButton.clicked += game.FindTrick;
            rackButton.clicked += Rack;
            clearButton.clicked += game.Sandbox.Clear;
            randomButton.clicked += Mix;
            kinds.Changed += Refresh;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            repeatButton.clicked -= game.RepeatShot;
            trickButton.clicked -= game.FindTrick;
            rackButton.clicked -= Rack;
            clearButton.clicked -= game.Sandbox.Clear;
            randomButton.clicked -= Mix;
            kinds.Changed -= Refresh;
            kinds.Unbind();
        }

        private void Update()
        {
            if (!game.IsSandbox || game.Paused || Keyboard.current == null) return;
            if (Keyboard.current[KeyMap.KeyOf(GameAction.Restart)].wasPressedThisFrame) game.RepeatShot();
        }

        private void BuildBalls(VisualElement row)
        {
            row.Clear();
            for (int id = BallSet.Cue + 1; id < pips.Length; id++)
            {
                int ball = id;
                pips[id] = new BallPip();
                var button = new Button(() => game.Sandbox.Use(ball, PickedKind)) { focusable = false };
                button.RemoveFromClassList(Button.ussClassName);
                button.AddToClassList("sandbox__ball");
                button.Add(pips[id]);
                row.Add(button);
            }
        }

        private void Refresh()
        {
            panel.EnableInClassList("hidden", !game.IsSandbox || game.IsWalking);
            if (!game.IsSandbox) return;

            for (int id = BallSet.Cue + 1; id < pips.Length; id++)
            {
                bool isOnTable = game.Sandbox.IsOnTable(id);
                BallKind kind = game.Sandbox.KindOf(id);
                pips[id].ShowBall(GameMode.EightBall, id, isOnTable);
                pips[id].style.backgroundColor = isOnTable && kind != BallKind.Normal ? Palette.WildColor(kind) : new StyleColor(StyleKeyword.Null); // a ring
            }
            tools.SetEnabled(game.CanEditTable);
            repeatButton.SetEnabled(game.Sandbox.LastShot.HasValue);
            help.text = game.View == CameraView.TopDown
                ? PickedKind == BallKind.Normal ? "Drag a ball to move it, right-click takes it away. Click one up here to add or remove it." : $"{PickedKind}: click a ball up here and it becomes one. {WildText.ExplanationOf(PickedKind)}"
                : $"Press {KeyMap.LabelOf(GameAction.SwitchView)} for the top view to move the balls.";
            report.text = game.Stage == TurnStage.Simulating ? "" : Describe(game.Sandbox.Meter);
            if (!game.Settings.TrickPoints) return;
            int player = game.Match.CurrentPlayer; // the scoreboard with the trick points is for two players
            report.text = TrickText.Balance(game.Perks.PointsOf(player), game.Perks.MultiplierOf(player)) + "  " + TrickText.NextReward(game.Perks.StreakOf(player)) + "\n" + report.text;
        }

        private BallKind PickedKind => (BallKind)kinds.Selected;

        private void Mix()
        {
            game.Sandbox.Mix(Random.Range(0, int.MaxValue));
        }

        private void Rack()
        {
            game.Sandbox.Rack(Random.Range(0, int.MaxValue));
        }

        private static string Describe(ShotMeter shot)
        {
            if (!shot.HasShot) return "";
            CueStrike strike = shot.Shot.Strike;
            string stroke = $"Power {shot.Shot.Power01 * 100f:F0}% = {strike.Speed:F1} m/s, cue {shot.Shot.CueElevation:F0}\u00b0, {SpinOf(strike.TipOffset)}";

            var white = new List<string> { $"White: {shot.Distance:F2} m", shot.Cushions == 1 ? "1 cushion" : shot.Cushions + " cushions" };
            if (shot.Height > 0.001f) white.Add($"jumped {shot.Height * 100f:F1} cm");
            white.Add(shot.FirstBall < 0 ? "hit nothing" : "hit the " + shot.FirstBall + " first");
            return stroke + "\n" + string.Join(", ", white);
        }

        private static string SpinOf(Vector2 tip)
        {
            var parts = new List<string>();
            if (Mathf.Abs(tip.y) > SpinWorthNaming) parts.Add($"{Mathf.Abs(tip.y) * 100f:F0}% {(tip.y > 0f ? "topspin" : "backspin")}");
            if (Mathf.Abs(tip.x) > SpinWorthNaming) parts.Add($"{Mathf.Abs(tip.x) * 100f:F0}% {(tip.x > 0f ? "right spin" : "left spin")}");
            return parts.Count == 0 ? "no spin" : string.Join(", ", parts);
        }
    }
}
