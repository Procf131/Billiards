using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// The row under the status line: what the player can or must do right now, with the key for it. Lessons
    /// about the basic controls disappear after three shots, or one from each view.
    /// </summary>
    public sealed class Prompts : MonoBehaviour
    {
        private const int MostAtOnce = 3;
        private const int ShotsToLearn = 3;
        private const string LookingForTrick = "Looking for a trick on this table...";

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement place;
        private VisualElement call;
        private VisualElement move;
        private VisualElement trick;
        private VisualElement stance;
        private VisualElement cancel;
        private VisualElement shoot;
        private VisualElement fineAim;
        private VisualElement spin;
        private Label moveText;
        private Label callLabel;
        private Label trickLabel;
        private Label stanceLabel;

        private Vector2? shownTrick = Vector2.zero; // no real direction, so the first text always gets set
        private StanceProblem shownProblems;
        private int shownBallInTheWay = -1;
        private bool shownSlip;
        private int shown;

        private int shots;
        private bool shotFromAbove;
        private bool shotFromSights;
        private bool humanAimed;

        private bool HasLearned => shots >= ShotsToLearn || (shotFromAbove && shotFromSights);

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            place = root.Q<VisualElement>("placePrompt");
            call = root.Q<VisualElement>("callPrompt");
            move = root.Q<VisualElement>("movePrompt");
            trick = root.Q<VisualElement>("trickPrompt");
            stance = root.Q<VisualElement>("stancePrompt");
            cancel = root.Q<VisualElement>("cancelPrompt");
            shoot = root.Q<VisualElement>("shootPrompt");
            fineAim = root.Q<VisualElement>("fineAimPrompt");
            spin = root.Q<VisualElement>("spinHint");
            moveText = root.Q<Label>("moveLabel");
            callLabel = root.Q<Label>("callLabel");
            trickLabel = root.Q<Label>("trickLabel");
            stanceLabel = root.Q<Label>("stanceLabel");
            game.CueStruck += OnCueStruck;
        }

        private void OnDisable()
        {
            game.CueStruck -= OnCueStruck;
        }

        // Polled, because the stance and the pull of the cue change without a StateChanged.
        private void Update()
        {
            if (game.Stage == TurnStage.Menu) return;

            bool human = !game.IsComputerTurn;
            bool aiming = game.Stage == TurnStage.Aiming && human;
            bool charging = aiming && game.IsCharging;
            bool choosing = aiming && !charging;
            bool teaching = choosing && !HasLearned;
            if (game.Stage == TurnStage.Aiming) humanAimed = human;

            // Most important first: only the first few that apply are shown.
            shown = 0;
            Show(place, game.Stage == TurnStage.PlacingCueBall && human);
            Show(cancel, charging);
            Show(call, WantsCall());
            Show(move, choosing && game.CanMoveCueBall);
            moveText.EnableInClassList("hidden", HasLearned);
            Show(trick, RefreshTrick(aiming));
            Show(stance, RefreshStance(aiming));
            Show(shoot, teaching);
            Show(fineAim, teaching);
            spin.EnableInClassList("hidden", !teaching);
        }

        private void Show(VisualElement prompt, bool isWanted)
        {
            bool isVisible = isWanted && shown < MostAtOnce;
            prompt.EnableInClassList("hidden", !isVisible);
            if (isVisible) shown++;
        }

        // Asks for a call when one is needed, and repeats it to both players until the balls rest.
        private bool WantsCall()
        {
            bool hasCall = HudText.HasCall(game.Call);
            bool isAsking = game.Stage == TurnStage.Aiming && game.Match.MustCallPocket && !game.IsComputerTurn;
            bool isPending = game.Stage == TurnStage.Aiming || game.Stage == TurnStage.Simulating;

            callLabel.text = HudText.DescribeCall(game.Call);
            call.EnableInClassList("prompt--important", isAsking && !hasCall);
            return isAsking || (isPending && hasCall);
        }

        private bool RefreshTrick(bool aiming)
        {
            bool isBought = aiming && game.Perks != null
                && game.Perks.IsActive(game.Match.CurrentPlayer, Progress.Perk.TrickPlay);
            if (isBought && game.Suggestion?.Strike.Direction != shownTrick)
            {
                shownTrick = game.Suggestion?.Strike.Direction;
                trickLabel.text = game.Suggestion.HasValue
                    ? TrickText.Describe(game.Suggestion.Value)
                    : LookingForTrick;
            }
            return isBought;
        }

        private bool RefreshStance(bool aiming)
        {
            if (!aiming) return false;

            Stance current = game.Stance;
            bool mightSlip = game.MiscueRisk > 0f;
            if (mightSlip != shownSlip || current.Problems != shownProblems || current.BallInTheWay != shownBallInTheWay)
            {
                shownProblems = current.Problems;
                shownBallInTheWay = current.BallInTheWay;
                shownSlip = mightSlip;
                stanceLabel.text = mightSlip
                    ? StanceText.TipMightSlip
                    : StanceText.Describe(shownProblems, shownBallInTheWay, game.Settings.Mode);
            }
            return mightSlip || shownProblems != StanceProblem.None;
        }

        private void OnCueStruck(float power)
        {
            if (!humanAimed) return;

            shots++;
            if (game.View == CameraView.TopDown) shotFromAbove = true;
            else shotFromSights = true;
        }
    }
}
