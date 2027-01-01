using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// The angle of the cue with the keys that change it, always in view while aiming. Once the player raises the
    /// cue it also says what that is good for, because nobody finds jump and curve shots by themselves.
    /// </summary>
    public sealed class CueAngleHint : MonoBehaviour
    {
        private const float RaisedEnough = 5f;  // degrees added by the player
        private const float JumpAngle = 30f;
        private const float MiddleOfTheBall = 0.3f; // in units of CueStrike.TipOffset

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement hint;
        private Label angleLabel;
        private VisualElement raised;
        private Label raisedLabel;
        private int shownAngle = -1;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            hint = root.Q<VisualElement>("angleHint");
            angleLabel = root.Q<Label>("angleLabel");
            raised = root.Q<VisualElement>("raisedPrompt");
            raisedLabel = root.Q<Label>("raisedLabel");
        }

        // Polled, because the angle also changes with every aim direction.
        private void Update()
        {
            bool isAiming = game.Stage == TurnStage.Aiming && !game.IsWatching;
            hint.EnableInClassList("hidden", !isAiming);
            bool isRaised = isAiming && game.Aim.RaisedBy > RaisedEnough;
            raised.EnableInClassList("hidden", !isRaised);
            if (!isAiming) return;

            int degrees = Mathf.RoundToInt(game.CueElevation);
            if (degrees != shownAngle) angleLabel.text = $"Cue angle {degrees}\u00B0";
            shownAngle = degrees;
            if (isRaised) raisedLabel.text = Advice();
        }

        private string Advice()
        {
            bool isInTheMiddle = game.Spin.magnitude < MiddleOfTheBall;
            if (!isInTheMiddle && Mathf.Abs(game.Spin.x) >= MiddleOfTheBall) return "Raised with side spin: the white curves to that side";
            if (!isInTheMiddle) return "For a jump, hit the white in the middle";
            return game.CueElevation >= JumpAngle ? "Pull all the way: the white jumps" : "Raise it further to jump, or add side spin to curve";
        }
    }
}
