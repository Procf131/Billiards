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
        private const int MostAtOnce = 4;
        private const int ShotsToLearn = 3;
        private const int ShotsWithFasterHint = 6;

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement place;
        private VisualElement call;
        private VisualElement move;
        private VisualElement stance;
        private VisualElement wild;
        private VisualElement cancel;
        private VisualElement shoot;
        private VisualElement look;
        private VisualElement fromAbove;
        private VisualElement walk;
        private VisualElement bend;
        private VisualElement aimThere;
        private VisualElement walkDot;
        private VisualElement fineAim;
        private VisualElement flipCards;
        private VisualElement takeCard;
        private VisualElement closeCards;
        private VisualElement faster;
        private VisualElement spin;
        private Label callLabel;
        private VisualElement callBall;
        private Label callBallLabel;
        private Label stanceLabel;
        private Label wildLabel;

        private StanceProblem shownProblems;
        private int shownBallInTheWay = -1;
        private bool shownSlip;
        private bool shownSureSlip;
        private bool shownDoubleHit;
        private int shownCloseBall;
        private BallKind shownKind;
        private int shown;

        private int shots;
        private bool shotFromAbove;
        private bool shotFromSights;
        private bool humanAimed;

        private Label moveLabel;

        private bool HasLearned => shots >= ShotsToLearn || (shotFromAbove && shotFromSights);

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            place = root.Q<VisualElement>("placePrompt");
            call = root.Q<VisualElement>("callPrompt");
            move = root.Q<VisualElement>("movePrompt");
            moveLabel = root.Q<Label>("moveLabel");
            stance = root.Q<VisualElement>("stancePrompt");
            cancel = root.Q<VisualElement>("cancelPrompt");
            shoot = root.Q<VisualElement>("shootPrompt");
            look = root.Q<VisualElement>("lookPrompt");
            fromAbove = root.Q<VisualElement>("fromAbovePrompt");
            walk = root.Q<VisualElement>("walkPrompt");
            bend = root.Q<VisualElement>("bendPrompt");
            aimThere = root.Q<VisualElement>("aimTherePrompt");
            walkDot = root.Q<VisualElement>("walkDot");
            fineAim = root.Q<VisualElement>("fineAimPrompt");
            flipCards = root.Q<VisualElement>("flipPrompt");
            takeCard = root.Q<VisualElement>("takePrompt");
            closeCards = root.Q<VisualElement>("closePrompt");
            faster = root.Q<VisualElement>("fasterPrompt");
            spin = root.Q<VisualElement>("spinHint");
            callLabel = root.Q<Label>("callLabel");
            callBall = root.Q<VisualElement>("callBall");
            callBallLabel = root.Q<Label>("callBallLabel");
            stanceLabel = root.Q<Label>("stanceLabel");
            wild = root.Q<VisualElement>("wildPrompt");
            wildLabel = root.Q<Label>("wildLabel");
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

            bool human = !game.IsWatching;
            bool walking = game.IsWalking;
            bool aiming = game.Stage == TurnStage.Aiming && human && !walking;
            walkDot.EnableInClassList("hidden", !walking);
            bool cardsOpen = aiming && game.Tricks.Stage == TrickStage.Choosing;
            bool charging = aiming && game.IsCharging;
            bool choosing = aiming && !charging && !cardsOpen;
            bool teaching = choosing && !HasLearned;
            if (game.Stage == TurnStage.Aiming) humanAimed = human;

            // Most important first: only the first few that apply are shown.
            shown = 0;
            Show(walk, walking);
            Show(bend, walking);
            Show(aimThere, walking && human && game.Stage == TurnStage.Aiming && !game.IsCarrying);
            Show(flipCards, cardsOpen && game.Tricks.Offers.Count > 1);
            Show(takeCard, cardsOpen);
            Show(closeCards, cardsOpen);
            Show(faster, game.Stage == TurnStage.Simulating && shots <= ShotsWithFasterHint);
            Show(place, human && (game.Stage == TurnStage.PlacingCueBall || game.IsCarrying));
            Show(cancel, charging);
            Show(call, WantsCall() && !cardsOpen);
            bool canMoveAny = walking && game.CanMoveBalls;
            moveLabel.text = canMoveAny ? "Take a ball" : "Take the white";
            Show(move, (choosing || walking) && !game.IsCarrying && (game.CanMoveCueBall || game.CanMoveBalls));
            Show(stance, RefreshStance(aiming && !cardsOpen));
            Show(wild, RefreshWildBall(choosing));
            Show(shoot, teaching);
            bool mayStudyTable = game.Stage == TurnStage.Choosing && human;
            bool canLookAround = game.View == CameraView.Sights;
            Show(look, canLookAround && (teaching || mayStudyTable));
            Show(fromAbove, canLookAround && mayStudyTable);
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
            bool isAsking = game.Stage == TurnStage.Aiming && game.Match.MustCallPocket && !game.IsWatching;
            bool isPending = game.Stage == TurnStage.Aiming || game.Stage == TurnStage.Simulating;

            callLabel.text = HudText.DescribeCall(game.Call);
            callBallLabel.text = game.Call.BallId < 0 ? "any of your balls" : "only " + BallNames.Of(game.Call.BallId, game.Settings.Mode);
            callBall.EnableInClassList("hidden", !game.Match.MustCallPocket || game.Call.Safety || game.Call.PocketIndex < 0);
            call.EnableInClassList("prompt--important", isAsking && !hasCall);
            return isAsking || (isPending && hasCall);
        }

        private bool RefreshStance(bool aiming)
        {
            if (!aiming) return false;

            Stance current = game.Stance;
            bool mightSlip = PlayerOptions.ShowMiscueZone && game.MiscueRisk > 0f;
            bool willSlip = mightSlip && game.MiscueRisk >= 1f;
            bool isSame = mightSlip == shownSlip && willSlip == shownSureSlip
                && game.RisksDoubleHit == shownDoubleHit && game.DoubleHitBall == shownCloseBall
                && current.Problems == shownProblems && current.BallInTheWay == shownBallInTheWay;
            if (!isSame)
            {
                shownDoubleHit = game.RisksDoubleHit;
                shownCloseBall = game.DoubleHitBall;
                shownProblems = current.Problems;
                shownBallInTheWay = current.BallInTheWay;
                shownSlip = mightSlip;
                shownSureSlip = willSlip;
                stanceLabel.text = DescribeTrouble();
                stance.EnableInClassList("prompt--danger", shownDoubleHit || shownSureSlip);
            }
            return shownDoubleHit || shownSlip || shownProblems != StanceProblem.None;
        }

        // Explains the special ball the cue points at. Without aim lines the player has to know what is hit.
        private bool RefreshWildBall(bool choosing)
        {
            bool isWanted = choosing && (game.Settings.WildBalls || game.IsSandbox) && game.Settings.AimAid != AimAid.Off && game.AimedBall > 0;
            BallKind kind = isWanted ? game.GetBall(game.AimedBall).Kind : BallKind.Normal;
            if (kind != shownKind)
            {
                shownKind = kind;
                if (kind != BallKind.Normal) wildLabel.text = $"{kind} ball. {WildText.ExplanationOf(kind)}";
            }
            return kind != BallKind.Normal;
        }

        // A foul that is about to happen matters more than a shot that is only difficult.
        private string DescribeTrouble()
        {
            if (shownDoubleHit) return StanceText.DoubleHitWarning(shownCloseBall, game.Settings.Mode);
            if (shownSlip) return shownSureSlip ? StanceText.TipWillSlip : StanceText.TipMightSlip;
            return StanceText.Describe(shownProblems, shownBallInTheWay, game.Settings.Mode);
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
