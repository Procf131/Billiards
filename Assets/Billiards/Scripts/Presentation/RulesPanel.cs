using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Extras and house rules of a running match, opened from the pause menu. Every click counts at once.</summary>
    public sealed class RulesPanel : MonoBehaviour
    {
        private const int On = 1;

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement panel;
        private Dialog dialog;
        private Label explanation;
        private Button backButton;
        private OptionRow calls;
        private OptionRow trickPoints;
        private OptionRow wildBalls;
        private OptionRow views;
        private OptionRow moveBalls;
        private OptionRow afterShot;
        private OptionRow aimAid;
        private OptionRow cueing;
        private OptionRow speed;
        private OptionRow[] all;
        private int closedFrame = -1;

        /// <summary>Open, or closed by the Escape of this frame. Then that key belongs to this panel alone.</summary>
        public bool UsesEscape => dialog.IsOpen || closedFrame == Time.frameCount;

        private void OnEnable()
        {
            panel = document.rootVisualElement.Q<VisualElement>("rulesPanel");
            dialog = new Dialog(panel);
            explanation = panel.Q<Label>("rulesExplanation");
            backButton = panel.Q<Button>("rulesBackButton");
            panel.Q<Label>("rulesNote").text = "They count for both players from the next shot on. New wild balls come with the next rack. House rules can only change in Custom.";

            calls = Row("callOptions");
            trickPoints = Row("trickOptions");
            wildBalls = Row("wildOptions");
            moveBalls = Row("moveOptions");
            afterShot = Row("afterShotOptions");
            views = Row("viewOptions");
            aimAid = Row("aimAidOptions");
            cueing = Row("cueingOptions");
            speed = Row("speedOptions");
            all = new[] { calls, trickPoints, wildBalls, moveBalls, afterShot, views, aimAid, cueing, speed };
            foreach (OptionRow row in all) row.Changed += Apply;

            backButton.clicked += Close;
            panel.RegisterCallback<PointerOverEvent>(OnPointerOver);
            panel.RegisterCallback<FocusInEvent>(OnFocusIn);
        }

        private void OnDisable()
        {
            foreach (OptionRow row in all)
            {
                row.Changed -= Apply;
                row.Unbind();
            }
            backButton.clicked -= Close;
            panel.UnregisterCallback<PointerOverEvent>(OnPointerOver);
            panel.UnregisterCallback<FocusInEvent>(OnFocusIn);
        }

        private void Update()
        {
            if (!dialog.IsOpen || Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        public void Open(Button opener)
        {
            MatchSettings settings = game.Settings;
            calls.Select((int)settings.Calls);
            trickPoints.Select(settings.TrickPoints ? On : 0);
            wildBalls.Select(settings.WildBalls ? On : 0);
            moveBalls.Select(settings.MoveBalls || game.IsSandbox ? On : 0);
            afterShot.Select(settings.WalkToShots ? On : 0);
            views.Select((int)settings.Views);
            aimAid.Select((int)settings.AimAid);
            cueing.Select(settings.RealisticCue ? On : 0);
            speed.Select((int)settings.Speed);

            // The sandbox has no rules to call by, and it needs the top view to move balls.
            bool ownRules = game.CanChangeHouseRules; // the other modes stand for fixed ones
            panel.Q<VisualElement>("callGroup").SetEnabled(ownRules && settings.Mode == GameMode.EightBall);
            panel.Q<VisualElement>("customGroup").SetEnabled(ownRules);
            panel.Q<VisualElement>("wildGroup").SetEnabled(!game.IsSandbox); // the sandbox has buttons for both
            panel.Q<VisualElement>("moveGroup").SetEnabled(!game.IsSandbox);
            panel.Q<VisualElement>("viewOptions").parent.SetEnabled(!game.IsSandbox);
            explanation.text = "";
            dialog.Open(backButton, opener);
        }

        private void Apply()
        {
            MatchSettings settings = game.Settings;
            settings.Calls = (CallRule)calls.Selected;
            settings.TrickPoints = trickPoints.Selected == On;
            settings.WildBalls = wildBalls.Selected == On;
            settings.MoveBalls = moveBalls.Selected == On;
            settings.WalkToShots = afterShot.Selected == On;
            settings.Views = (ViewRule)views.Selected;
            settings.AimAid = (AimAid)aimAid.Selected;
            settings.RealisticCue = cueing.Selected == On;
            settings.Speed = (GameSpeed)speed.Selected;
            game.ChangeRules(settings);
        }

        private void Close()
        {
            closedFrame = Time.frameCount;
            dialog.Close();
        }

        private OptionRow Row(string name)
        {
            return new OptionRow(panel.Q<VisualElement>(name));
        }

        private void OnPointerOver(PointerOverEvent evt) => Explain(evt.target as VisualElement);

        private void OnFocusIn(FocusInEvent evt) => Explain(evt.target as VisualElement);

        private void Explain(VisualElement element)
        {
            if (!string.IsNullOrEmpty(element?.tooltip)) explanation.text = element.tooltip;
        }
    }
}
