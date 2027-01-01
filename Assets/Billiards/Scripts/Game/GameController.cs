using System;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Progress;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Runs the match: decides which stage the turn is in and ticks the other components in a fixed order.
    /// None of them has its own Update. This is the only class the HUD, the sound and the computer talk to.
    /// Everything that changes the match goes through a Decision, so that a game on another computer can follow.
    /// MatchSession holds the match itself, Shooter everything about aiming.
    /// Wakes up first, because the others subscribe to it in OnEnable.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameController : MonoBehaviour
    {
        private const int ComputerPlayer = 1;
        private const int PerkCount = 5;
        private const float BendPerWheelStep = 8f; // one step counts like a key that is held for a few frames

        [SerializeField] private PhysicsConfig physics;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private ShotInput shotInput;
        [SerializeField] private CueBallPlacement cueBallPlacement;
        [SerializeField] private BallViews ballViews;
        [SerializeField] private CueView cueView;
        [SerializeField] private AimGuide aimGuide;
        [SerializeField] private CallMarker callMarker;

        [Header("Debug")]
        [Tooltip("Same rack every time, and player 1 always breaks first.")]
        [SerializeField] private bool useFixedSeed;
        [SerializeField] private int fixedSeed = 1;

        // Exists before Awake, so other scripts can read the state in any order.
        private readonly ViewControl viewControl = new ViewControl();
        private readonly Walker walker = new Walker();
        private MatchSession session = new MatchSession(MatchSettings.Default, PhysicsParams.Default, 0);
        private MatchSettings menuMatch = MatchSettings.Default; // what the picture behind the menu shows
        private int menuSeed;
        private bool hasStarted;

        private Shooter shooter;
        private TableEditor tableEditor;
        private BallCarrier carrier;
        private bool keepsAim; // nothing has happened since the player stood up from the cue
        private bool stoodBefore; // the player was walking when they switched to the view from above
        private ShotRunner shotRunner;
        private bool paused;
        private bool isLooking;
        private bool isShotOver;
        private MatchSettings? wantedRules;

        public event Action StateChanged;
        public event Action<TurnResult> TurnResolved;
        public event Action<SimEvent> SimulationEvent;
        public event Action<float> CueStruck;

        /// <summary>The tip slipped off the ball. Raised right before CueStruck.</summary>
        public event Action Miscued;

        /// <summary>The player tried to shoot but may not yet.</summary>
        public event Action<ShotRefusal> ShotRefused;

        /// <summary>What the last shot earned. Raised after TurnResolved, only in matches with trick points.</summary>
        public event Action<int, IReadOnlyList<TrickAward>> TricksScored;

        /// <summary>A trick shot from the cards has just worked. Time for a big banner.</summary>
        public event Action<SuggestedShot> TrickSucceeded;

        /// <summary>The shooter won help with a streak. It is active for their next shot.</summary>
        public event Action<Perk> PerkWon;

        /// <summary>The last shot was taken back. Raised instead of TurnResolved.</summary>
        public event Action SecondChanceUsed;

        /// <summary>
        /// Raised for everything that is decided here, just before it happens. Another game stays the same if it
        /// gets these in the same order through Receive.
        /// </summary>
        public event Action<Decision> Decided;

        // --- State of the match ---

        public TurnStage Stage { get; private set; }
        public MatchSettings Settings => session.Settings;
        public MatchSnapshot Match => session.Snapshot;
        public int ShotNumber => session.ShotNumber;
        public PhysicsParams Physics => ParametersFor(Settings);

        /// <summary>Points and bought help in this match. Null when the match is played without them. Buy with BuyPerk.</summary>
        public PerkBank Perks => session.Perks;

        /// <summary>The computer has to choose, place or shoot.</summary>
        public bool IsComputerTurn => Settings.ComputerPlaysPlayer2 && IsShooterActing && Match.CurrentPlayer == ComputerPlayer;

        /// <summary>The player who sits at another computer, or -1. Their decisions come in through Receive.</summary>
        public int RemotePlayer { get; set; } = -1;

        /// <summary>The other computer is the host: it deals the racks.</summary>
        public bool IsGuest { get; set; }

        /// <summary>The player at the other computer has to choose, place or shoot.</summary>
        public bool IsRemoteTurn => RemotePlayer >= 0 && IsShooterActing && Match.CurrentPlayer == RemotePlayer;

        /// <summary>Somebody has to act, but nobody at this computer.</summary>
        public bool IsWatching => IsComputerTurn || IsRemoteTurn;

        /// <summary>How far the last remote shot ended from where this computer had it, in metres.</summary>
        public float LastCorrection { get; private set; }

        /// <summary>How fast the balls run right now: 1 = real time, less in slow motion.</summary>
        public float TimeFactor => Stage == TurnStage.Simulating ? shotRunner.TimeFactor : 1f;

        // --- The stroke being prepared ---

        public ShotCall Call => shooter.Call;

        /// <summary>All of it, for somebody who watches from another computer.</summary>
        public AimState Aim => shooter.Aim;

        /// <summary>Unit direction the cue points in.</summary>
        public Vector2 AimDirection => shooter.Direction;

        /// <summary>0 when not charging or previewing a shot.</summary>
        public float Power01 => Stage == TurnStage.Aiming ? shooter.Power : 0f;

        /// <summary>While true, Escape cancels the shot and must not pause the game.</summary>
        public bool IsCharging => shotInput.IsCharging;

        /// <summary>What the cue can do from here. Changes with every aim direction.</summary>
        public Stance Stance => shooter.Stance;

        /// <summary>Where the hand of this stance stands.</summary>
        public HandPlace PlaceForHand(float heightAtBall, float slope)
        {
            return HandPlacement.Find(session.Balls, AimDirection, heightAtBall, slope, Stance.Bridge, !PlayerOptions.LeftHanded);
        }

        /// <summary>Angle of the cue in degrees: what the stance needs plus what the player adds.</summary>
        public float CueElevation => shooter.Elevation;

        /// <summary>1 = solid, 0 = faded, because it would cover the picture.</summary>
        public float CueVisibility => cameraRig.CueVisibility(shooter.Elevation);

        /// <summary>0 = this tip position is safe, 1 = the tip will slip, in between it depends on the moment of release.</summary>
        public float MiscueRisk => shooter.MiscueRisk;

        /// <summary>The cue ball is held up so close that the tip can hit it twice. DoubleHitBall does it; -1 = a cushion.</summary>
        public bool RisksDoubleHit => shooter.RisksDoubleHit;
        public int DoubleHitBall => shooter.DoubleHitBall;

        /// <summary>The ball a human shooter would hit first, or -1.</summary>
        public int AimedBall => shooter.AimedBall;

        /// <summary>Cards with trick shots for the player who bought that help.</summary>
        public TrickPlay Tricks => shooter.Tricks;

        /// <summary>The trick on the top card or ready to be played, or null.</summary>
        public SuggestedShot? Suggestion => Tricks.Current;

        /// <summary>CueStrike.TipOffset, limited to what the stance allows. Zero after each shot.</summary>
        public Vector2 Spin
        {
            get => shooter.Tip;
            set => shooter.Tip = value;
        }

        /// <summary>Bridge the player picked. Stance.Bridge is the one really used, which can differ close to a cushion.</summary>
        public Bridge Bridge
        {
            get => shooter.Bridge;
            set => shooter.Bridge = value;
        }

        /// <summary>The cue ball may still be moved before this shot (break, or ball in hand).</summary>
        public bool CanMoveCueBall => Stage == TurnStage.Aiming && Match.BallInHand != BallInHand.None && !IsWatching;

        /// <summary>The current player may put any ball somewhere else: always in the sandbox, in a match only with that extra.</summary>
        public bool CanMoveBalls => Stage == TurnStage.Aiming && !IsWatching && !IsCharging && (IsSandbox || Settings.MoveBalls);

        /// <summary>False once balls could be moved in this match.</summary>
        public bool CountsForRecords => session.CountsForRecords;

        /// <summary>The player walks around with a ball in the hand, be it the white or another one.</summary>
        public bool IsCarrying => carrier.IsHolding || IsWalking && Stage == TurnStage.PlacingCueBall && !IsWatching;

        /// <summary>Free play with its own tools. Only has an effect while IsSandbox is true.</summary>
        public Sandbox Sandbox { get; } = new Sandbox();

        public bool IsSandbox => Settings.Mode == GameMode.Sandbox && Stage != TurnStage.Menu;

        /// <summary>Balls can be moved, added and taken away right now.</summary>
        public bool CanEditTable => IsSandbox && (Stage == TurnStage.Aiming || Stage == TurnStage.PlacingCueBall) && !IsCharging;

        // --- Settings during the match ---

        /// <summary>HUD: true while the pointer is over a control or a panel is open.</summary>
        public bool PointerBlocked { get; set; }

        /// <summary>Whoever can find trick shots registers here. Without one, that help is not for sale.</summary>
        public ITrickSpotter TrickSpotter { private get; set; }

        /// <summary>Whether the current player sees the aim lines this match allows.</summary>
        public bool AimLinesVisible
        {
            get => shooter.LinesVisible;
            set => shooter.LinesVisible = value;
        }

        /// <summary>Only changes if the match allows both views.</summary>
        public CameraView View
        {
            get => viewControl.Current;
            set
            {
                if (!viewControl.Choose(value)) return;
                shooter.CancelShot(); // the two views measure the pull differently
                NotifyStateChanged();
            }
        }

        /// <summary>What the player sees right now. Putting down the cue ball has a view of its own.</summary>
        public CameraView ShownView => Stage == TurnStage.PlacingCueBall ? viewControl.ForPlacing : View;

        public bool CanSwitchView => Stage == TurnStage.PlacingCueBall ? Settings.Views != ViewRule.TopDownOnly : Settings.Views == ViewRule.Both;

        public void SwitchView()
        {
            if (Stage != TurnStage.PlacingCueBall)
            {
                View = viewControl.Other;
                return;
            }
            if (IsWatching || Settings.Views == ViewRule.TopDownOnly) return;
            bool byHand = !IsWalking;
            PlayerOptions.PlaceByHand = byHand;
            if (byHand) BeginWalk();
            viewControl.IsWalking = byHand;
            NotifyStateChanged();
        }

        /// <summary>The player has left the cue and walks around the table to look at it.</summary>
        public bool IsWalking => viewControl.IsWalking;

        public bool CanWalk => Stage != TurnStage.Menu && Settings.Views != ViewRule.TopDownOnly && !IsCharging;

        /// <summary>Leaves the cue, or goes back to it.</summary>
        public void ToggleWalk()
        {
            if (!IsWalking && !CanWalk) return;
            if (Stage == TurnStage.PlacingCueBall && !IsWatching)
            {
                SwitchView(); // with the white in the hand, walking and looking from above are the two ways to place it
                return;
            }
            if (!IsWalking) StandUp();
            else if (Stage != TurnStage.Simulating) GoToCue(false);
            else WantsToCue = !WantsToCue; // where the white will come to rest, nobody knows yet
            NotifyStateChanged();
        }

        /// <summary>During a shot: the player goes to the cue as soon as the balls rest.</summary>
        public bool WantsToCue { get; private set; }

        private void StandUp()
        {
            BeginWalk();
            viewControl.IsWalking = true;
            keepsAim = Stage == TurnStage.Aiming;
            if (Stage != TurnStage.Simulating && !IsWatching) shooter.Stop(); // nobody holds the cue now
        }

        /// <summary>With WalkToShots the game never moves the player: they stand where they played from until they walk.</summary>
        private void StandBesideTable()
        {
            if (Settings.WalkToShots && !IsWatching && !IsWalking && View == CameraView.Sights) StandUp();
        }

        /// <param name="isAimed">The player has already picked a target.</param>
        private void GoToCue(bool isAimed)
        {
            bool isOwnShot = Stage == TurnStage.Aiming && !IsWatching;
            if (isOwnShot && keepsAim && walker.IsWhereItBegan) shotInput.TakeAim(AimDirection); // only looked up for a moment
            else if (isOwnShot && !isAimed) shooter.AimAtPoint(CueBallPosition + walker.AimAt(CueBallPosition));
            viewControl.IsWalking = false;
            viewControl.Choose(CameraView.Sights); // who stands at the table goes down to the cue, not up to the lamp
            WantsToCue = stoodBefore = false;
        }

        private void LookFromAbove()
        {
            if (Settings.Views != ViewRule.Both)
            {
                ToggleWalk();
                return;
            }
            stoodBefore = true;
            viewControl.IsWalking = false;
            if (Stage == TurnStage.Aiming && !IsWatching) shotInput.TakeAim(AimDirection);
            View = CameraView.TopDown;
            NotifyStateChanged();
        }

        private void StandAgain()
        {
            stoodBefore = false;
            viewControl.IsWalking = true;
            if (Stage == TurnStage.Aiming && !IsWatching) shooter.Stop();
            NotifyStateChanged();
        }

        /// <summary>Freezes simulation, animation and input.</summary>
        public bool Paused
        {
            get => paused;
            set
            {
                if (value == paused) return;
                paused = value;
                shooter.CancelShot();
                NotifyStateChanged();
            }
        }

        private bool IsShooterActing => Stage == TurnStage.Choosing || Stage == TurnStage.PlacingCueBall || Stage == TurnStage.Aiming;
        private Vector2 CueBallPosition => session.Balls.GetBall(BallSet.Cue).Position;

        private void Awake()
        {
            shooter = new Shooter(shotInput, cameraRig, cueView, aimGuide, SpeedForPower);
            shooter.BeginTurn(session);
            shooter.Changed += NotifyStateChanged;
            tableEditor = new TableEditor(cameraRig, MoveBall, Sandbox.Toggle);
            carrier = new BallCarrier(cueBallPlacement);
            Sandbox.Changed += OnTableEdited;
            shooter.Refused += reason => ShotRefused?.Invoke(reason);
            Tricks.FoundNothing += () =>
            {
                if (Perks != null) Decide(new Decision { Kind = DecisionKind.RefundPerk, Perk = Perk.TrickPlay });
            };

            shotRunner = new ShotRunner(cueView, ballViews, cameraRig);
            shotRunner.SimulationEvent += simEvent => SimulationEvent?.Invoke(simEvent);
            shotRunner.SimulationEvent += Sandbox.Meter.Record;
            shotRunner.CueStruck += OnCueStruck;
        }

        private void Start()
        {
            hasStarted = true;
            ReturnToMenu();
        }

        private void Update()
        {
            float deltaTime = paused ? 0f : Time.deltaTime;
            ChangeRulesBetweenShots(); // also while the pause menu is open
            if (!paused)
            {
                ReadViewKeys();
                if (!IsWalking || !CanMoveBalls) carrier.PutBack(session.Balls);
                if (IsWalking || !CanMoveBalls || View != CameraView.TopDown) tableEditor.PutBack(session.Balls);
                UpdateStage(deltaTime);
            }

            shotInput.SetCursorLocked(ShouldLockCursor());
            MarkPockets();
            ballViews.Tick(session.Balls, deltaTime * TimeFactor);

            // Last, because in Sights the camera follows the aim of this frame.
            CameraMode mode = viewControl.ModeFor(Stage, !shotRunner.IsWaitingForTip);
            var subject = new CameraSubject
            {
                CueBall = Stage == TurnStage.Simulating ? CueBallPosition : TableQueries.CueBallOrSpot(session.Balls),
                LookDirection = shooter.LookDirection,
                Action = TableQueries.CentreOfAction(session.Balls),
                BallTime = deltaTime * TimeFactor,
                Walker = walker.Pose
            };
            cameraRig.Tick(mode, subject, deltaTime);
        }

        private void MarkPockets()
        {
            bool isShot = Stage == TurnStage.Aiming || Stage == TurnStage.Simulating;
            callMarker.Show(isShot ? Call.PocketIndex : -1, isShot && session.Has(Perk.MagnetPocket));
            if (Stage == TurnStage.Aiming && Call.BallId >= 0) callMarker.ShowBall(GetBall(Call.BallId).Position);
            else callMarker.HideBall();
        }

        // --- Match flow ---

        public void ReturnToMenu()
        {
            Paused = false;
            carrier.LetGo();
            tableEditor.LetGo();
            viewControl.IsWalking = false;
            menuSeed = NextSeed();
            SetUpMenuTable(menuMatch);
            EnterStage(TurnStage.Menu);
        }

        /// <summary>The table behind the main menu shows the game that is picked there.</summary>
        public void ShowInMenu(MatchSettings settings)
        {
            bool looksTheSame = settings.Mode == menuMatch.Mode && settings.BigTable == menuMatch.BigTable && settings.WildBalls == menuMatch.WildBalls;
            menuMatch = settings;
            // Before Start nothing is there to show it with. Start then shows what was picked last.
            if (hasStarted && Stage == TurnStage.Menu && !looksTheSame) SetUpMenuTable(settings);
        }

        private void SetUpMenuTable(MatchSettings settings)
        {
            settings.ComputerPlaysPlayer2 = false;
            session = new MatchSession(settings, Physics, 0);
            session.RackBalls(menuSeed); // the same rack for every option, or the balls would jump around
            DressBalls();
            shooter.BeginTurn(session);
        }

        public void StartMatch(MatchSettings settings)
        {
            int firstBreaker = useFixedSeed ? 0 : UnityEngine.Random.Range(0, 2);
            Decide(new Decision { Kind = DecisionKind.StartMatch, Settings = settings, FirstBreaker = firstBreaker, Seed = NextSeed() });
        }

        /// <summary>Only valid in RackOver. The players take turns breaking.</summary>
        public void StartNextRack()
        {
            if (Stage == TurnStage.RackOver) Decide(new Decision { Kind = DecisionKind.NextRack, Seed = NextSeed() });
        }

        /// <summary>Extras can change in every match, by the computer that deals the racks. Challenges are always the same.</summary>
        public bool CanChangeRules => Stage != TurnStage.Menu && !IsGuest && Settings.Mode != GameMode.Challenge;

        /// <summary>House rules only where the players made up their own.</summary>
        public bool CanChangeHouseRules => CanChangeRules && (Settings.IsCustom || IsSandbox);

        /// <summary>Takes over all house rules from these settings, as soon as no ball is running.</summary>
        public void ChangeRules(MatchSettings settings)
        {
            if (CanChangeRules) wantedRules = settings;
        }

        private void ChangeRulesBetweenShots()
        {
            if (!wantedRules.HasValue || Stage == TurnStage.Simulating) return;
            MatchSettings rules = wantedRules.Value;
            wantedRules = null;
            if (CanChangeRules) Decide(new Decision { Kind = DecisionKind.ChangeRules, Settings = rules });
        }

        /// <summary>After a rack the next one, after a match another one.</summary>
        public void Continue()
        {
            if (IsGuest) Decided?.Invoke(new Decision { Kind = DecisionKind.AskToContinue });
            else if (Stage == TurnStage.MatchOver) StartMatch(Settings);
            else StartNextRack();
        }

        /// <summary>Only valid in Choosing, with one of the offered choices.</summary>
        public void Choose(TurnChoice choice)
        {
            if (Stage != TurnStage.Choosing || Array.IndexOf(Match.Choices, choice) < 0) return;
            Decide(new Decision { Kind = DecisionKind.Choose, Choice = choice, Seed = NextSeed() });
        }

        // --- Decisions ---

        private void Decide(Decision decision)
        {
            Decided?.Invoke(decision); // first, because carrying it out can lead to the next one
            CarryOut(decision);
        }

        /// <summary>False as long as this game has not caught up with the one the decision comes from.</summary>
        public bool CanReceive(Decision decision)
        {
            switch (decision.Kind)
            {
                case DecisionKind.NextRack: return Stage == TurnStage.RackOver;
                case DecisionKind.PlaceCueBall: return Stage == TurnStage.PlacingCueBall;
                case DecisionKind.LiftCueBall:
                case DecisionKind.MoveBall:
                case DecisionKind.Shoot: return Stage == TurnStage.Aiming;
                case DecisionKind.BuyPerk:
                case DecisionKind.RefundPerk: return Stage == TurnStage.Aiming || Stage == TurnStage.PlacingCueBall;
                case DecisionKind.FinishShot: return Stage == TurnStage.Simulating && isShotOver;
                case DecisionKind.Choose: return Stage == TurnStage.Choosing;
                case DecisionKind.ChangeRules: return Stage != TurnStage.Simulating;
                default: return true;
            }
        }

        /// <summary>Carries out what was decided at another computer.</summary>
        public void Receive(Decision decision)
        {
            CarryOut(decision);
        }

        private void CarryOut(Decision decision)
        {
            switch (decision.Kind)
            {
                case DecisionKind.StartMatch:
                    BeginMatch(decision);
                    break;
                case DecisionKind.ChangeRules:
                    session.ChangeRules(decision.Settings, ParametersFor(decision.Settings));
                    viewControl.Rule = Settings.Views;
                    if (Settings.Views == ViewRule.TopDownOnly) viewControl.IsWalking = false;
                    cameraRig.Pace = ShotClock.CameraPace(Settings.Speed);
                    shooter.AdaptToRules();
                    NotifyStateChanged();
                    break;
                case DecisionKind.NextRack:
                    session.StartNextRack(decision.Seed);
                    DressBalls();
                    BeginTurn();
                    break;
                case DecisionKind.Choose:
                    session.Choose(decision.Choice, decision.Seed);
                    BeginTurn();
                    break;
                case DecisionKind.PlaceCueBall:
                    session.Balls.PlaceBall(BallSet.Cue, decision.Position);
                    EnterStage(TurnStage.Aiming);
                    break;
                case DecisionKind.LiftCueBall:
                    EnterStage(TurnStage.PlacingCueBall);
                    break;
                case DecisionKind.MoveBall:
                    session.Balls.PlaceBall(decision.Ball, decision.Position);
                    OnTableEdited();
                    if (session.Has(Perk.TrickPlay)) SearchTricks();
                    break;
                case DecisionKind.BuyPerk:
                    Perks.Buy(Match.CurrentPlayer, decision.Perk);
                    if (decision.Perk == Perk.TrickPlay && Stage == TurnStage.Aiming) SearchTricks();
                    NotifyStateChanged();
                    break;
                case DecisionKind.RefundPerk:
                    Perks.Refund(Match.CurrentPlayer, decision.Perk);
                    NotifyStateChanged();
                    break;
                case DecisionKind.Shoot:
                    Play(decision.Shot);
                    break;
                case DecisionKind.FinishShot:
                    FinishShot(decision.Outcome);
                    break;
                case DecisionKind.AskToContinue:
                    if (Stage == TurnStage.RackOver || Stage == TurnStage.MatchOver) Continue();
                    break;
            }
        }

        private void BeginMatch(Decision start)
        {
            Paused = false;
            wantedRules = null;
            viewControl.Rule = start.Settings.Views;
            viewControl.IsWalking = false;
            WantsToCue = stoodBefore = false;
            if (start.Settings.WalkToShots) viewControl.Choose(CameraView.Sights);
            cameraRig.Pace = ShotClock.CameraPace(start.Settings.Speed);
            carrier.LetGo();
            tableEditor.LetGo();
            session = new MatchSession(start.Settings, ParametersFor(start.Settings), start.FirstBreaker);
            session.RackBalls(start.Seed);
            Sandbox.Open(session.Balls);
            DressBalls();
            BeginTurn();
        }

        public int RacksWon(int player)
        {
            return session.RacksWon(player);
        }

        private void DressBalls()
        {
            ballViews.DressFor(Settings.Mode);
            ballViews.RandomizeOrientations();
        }

        private int NextSeed()
        {
            return useFixedSeed ? fixedSeed : UnityEngine.Random.Range(0, int.MaxValue);
        }

        private void BeginTurn()
        {
            bool isOnTheWay = WantsToCue;
            shooter.BeginTurn(session);
            EnterStage(session.FirstStage);
            if (Stage == TurnStage.Aiming && !isOnTheWay) StandBesideTable();
        }

        // Hides everything first; the update of each stage shows what it needs.
        private void EnterStage(TurnStage stage)
        {
            bool wasAiming = Stage == TurnStage.Aiming;
            Stage = stage;
            keepsAim = false;
            shooter.Stop();
            cueBallPlacement.Hide();

            if (stage == TurnStage.Choosing || (stage == TurnStage.PlacingCueBall && !wasAiming)) shooter.FaceTheShot();
            if (stage == TurnStage.PlacingCueBall)
            {
                cueBallPlacement.Begin();
                if (!IsWatching) TakeWhiteInHand();
            }
            if (stage == TurnStage.PlacingCueBall) Tricks.Stop(); // they were found for the old position
            if (stage == TurnStage.Aiming)
            {
                shooter.BeginAiming();
                if (session.Has(Perk.TrickPlay)) SearchTricks();
            }
            if (WantsToCue && IsWalking && stage == TurnStage.Aiming && !IsWatching) GoToCue(false);
            if (stage != TurnStage.Simulating && !IsWatching) WantsToCue = false;
            NotifyStateChanged();
        }

        private void UpdateStage(float deltaTime)
        {
            session.Balls.Parameters = Physics; // tunable while the game runs
            if (IsWalking)
            {
                bool hasPickedUp = Walk(deltaTime);
                if (hasPickedUp) return; // the same key puts it down, but not in the same frame
                if (Stage != TurnStage.Simulating)
                {
                    if (Stage == TurnStage.Aiming && IsWatching) shooter.Show(); // the other player is at the table
                    if (Stage == TurnStage.PlacingCueBall) UpdatePlacing(deltaTime);
                    return;
                }
            }
            switch (Stage)
            {
                case TurnStage.Choosing:
                    isLooking = shotInput.TickLook(true, deltaTime);
                    break;
                case TurnStage.PlacingCueBall:
                    UpdatePlacing(deltaTime);
                    break;
                case TurnStage.Aiming:
                    UpdateAiming(deltaTime);
                    break;
                case TurnStage.Simulating:
                    bool isHurried = shotInput.IsHurrying(PointerBlocked);
                    bool isGreatMoment = Tricks.IsAboutToDrop(session.Balls);
                    isShotOver = shotRunner.Tick(Settings.Speed, isHurried, isGreatMoment, deltaTime);
                    Sandbox.Meter.Tick(session.Balls);

                    // The end of a remote shot comes from the computer it was played at.
                    if (isShotOver && Match.CurrentPlayer != RemotePlayer) EndShot();
                    break;
            }
        }

        private void BeginWalk()
        {
            walker.Begin(TableQueries.CueBallOrSpot(session.Balls), shooter.LookDirection, PlayerOptions.EyeHeight);
        }

        // Ball in hand: who walks or plays down the cue carries the white around, otherwise it is placed from above.
        private void TakeWhiteInHand()
        {
            bool byHand = IsWalking || viewControl.ForPlacing == CameraView.Sights;
            if (byHand && !IsWalking) BeginWalk();
            viewControl.IsWalking = byHand;
        }

        // The keys for spin and cue angle are free as long as nobody holds the cue.
        /// <summary>Returns true when the player has just picked up a ball.</summary>
        private bool Walk(float deltaTime)
        {
            if (ShouldLockCursor()) walker.Turn(shotInput.HeadTurn); // otherwise the mouse is on its way to a button
            walker.Move(KeyBindings.SpinNudge, deltaTime);
            walker.Bend(KeyBindings.Axis(GameAction.LowerCue, GameAction.RaiseCue) + shotInput.WheelStep * BendPerWheelStep, deltaTime);

            if (carrier.IsHolding)
            {
                if (!carrier.Tick(session.Balls, walker, PointerBlocked)) return false;
                int ball = carrier.Ball;
                carrier.LetGo();
                MoveBall(ball, GetBall(ball).Position);
                return false;
            }
            if (KeyBindings.WasPressed(GameAction.MoveCueBall) && TryPickUp()) return true;

            bool isOwnShot = Stage == TurnStage.Aiming && !IsWatching;
            if (!isOwnShot || !shotInput.IsStartingShot(PointerBlocked) || !walker.TryGetTarget(out Vector2 target)) return false;
            shooter.AimAtPoint(target);
            GoToCue(true);
            NotifyStateChanged();
            return false;
        }

        // The ball the player looks at, if it may be moved, and otherwise the white.
        private bool TryPickUp()
        {
            int ball = BallSet.Cue;
            if (CanMoveBalls && walker.TryGetTarget(out Vector2 target))
            {
                ball = Mathf.Max(ball, TableQueries.BallAt(session.Balls, target, _ => true, includeWhite: true));
            }

            if (ball == BallSet.Cue && CanMoveCueBall) MoveCueBall();
            else if (CanMoveBalls) carrier.Take(session.Balls, ball);
            else return false;
            return true;
        }

        private void MoveBall(int ball, Vector2 position)
        {
            Decide(new Decision { Kind = DecisionKind.MoveBall, Ball = ball, Position = position });
        }

        /// <summary>Shows what the player at the other computer is doing right now.</summary>
        public void Mirror(AimState aim)
        {
            if (!IsRemoteTurn) return;
            if (Stage == TurnStage.PlacingCueBall) session.Balls.PlaceBall(BallSet.Cue, aim.CueBall);
            if (Stage == TurnStage.Aiming) shooter.Mirror(aim);
        }

        // --- Placing the cue ball ---

        /// <summary>Picks the cue ball up again. Works in both views.</summary>
        public void MoveCueBall()
        {
            if (CanMoveCueBall) Decide(new Decision { Kind = DecisionKind.LiftCueBall });
        }

        /// <summary>False if the spot is illegal or no ball is in hand.</summary>
        public bool TryPlaceCueBall(Vector2 position)
        {
            if (Stage != TurnStage.PlacingCueBall) return false;
            if (!cueBallPlacement.TryPlace(session.Balls, Match.BallInHand, position)) return false;
            PutCueBallDown();
            return true;
        }

        private void PutCueBallDown()
        {
            Decide(new Decision { Kind = DecisionKind.PlaceCueBall, Position = CueBallPosition });
        }

        private void UpdatePlacing(float deltaTime)
        {
            if (IsWatching) return;
            bool isDone;
            if (!IsWalking) isDone = cueBallPlacement.Tick(session.Balls, Match.BallInHand, PointerBlocked, deltaTime);
            else
            {
                Vector2 lookedAt = walker.TryGetTarget(out Vector2 target) ? target : TableQueries.CueBallOrSpot(session.Balls);
                isDone = cueBallPlacement.TickByHand(session.Balls, BallSet.Cue, Match.BallInHand, lookedAt, PointerBlocked);
            }
            if (isDone) PutCueBallDown();
        }

        private bool WantsToMoveCueBall()
        {
            if (!CanMoveCueBall) return false;
            if (KeyBindings.WasPressed(GameAction.MoveCueBall)) return true;

            bool canClickTable = View == CameraView.TopDown && cameraRig.IsTopDownReady && !PointerBlocked;
            return canClickTable && cueBallPlacement.IsPickedUp(CueBallPosition);
        }

        // --- Aiming and shooting ---

        private void UpdateAiming(float deltaTime)
        {
            if (!IsWatching)
            {
                if (CanMoveBalls && View == CameraView.TopDown && tableEditor.Tick(session.Balls, PointerBlocked, IsSandbox))
                {
                    shooter.Show();
                    return;
                }

                if (WantsToMoveCueBall())
                {
                    MoveCueBall();
                    return;
                }

                if (CanMoveBalls && View == CameraView.Sights && KeyBindings.WasPressed(GameAction.MoveCueBall))
                {
                    ToggleWalk();
                    if (IsWalking) carrier.Take(session.Balls, BallSet.Cue);
                    return;
                }

                ReadPerkKeys();
                if (viewControl.IsOnlyLooking) shooter.CancelShot();
                else if (shooter.Read(View, PointerBlocked, deltaTime))
                {
                    Shoot();
                    return;
                }
            }
            shooter.Show();
        }

        /// <summary>Stands until the shot is played. Parts that are not allowed right now are dropped.</summary>
        public void SetCall(ShotCall call)
        {
            if (Stage == TurnStage.Aiming || Stage == TurnStage.PlacingCueBall) shooter.SetCall(call);
        }

        /// <summary>Shows cue and guide without shooting. In a human turn the mouse takes over again on the next frame.</summary>
        public void PreviewAim(Vector2 direction, float power01)
        {
            if (Stage == TurnStage.Aiming && direction != Vector2.zero) shooter.Preview(direction, power01);
        }

        /// <summary>
        /// Shoots with the current Spin and Call, as hard as the stance allows. False if this is not the moment
        /// to shoot or a call is missing.
        /// </summary>
        public bool TryShoot(Vector2 direction, float power01)
        {
            if (Stage != TurnStage.Aiming || direction == Vector2.zero || power01 <= 0f || !shooter.MayShoot()) return false;
            shooter.Preview(direction, power01);
            Shoot();
            return true;
        }

        private void Shoot()
        {
            Decide(new Decision { Kind = DecisionKind.Shoot, Shot = shooter.ToShot() });
        }

        private void Play(PlayedShot shot)
        {
            isShotOver = false;
            if (IsSandbox) Sandbox.Remember(shot);
            session.BeginShot(shot.Call);
            EnterStage(TurnStage.Simulating); // hides the cue, so the runner has to come after it
            shotRunner.Begin(session.Balls, shot);
        }

        /// <summary>Sandbox: back to the position before the last shot, with the same aim, spin and cue angle. Works while the balls run, too.</summary>
        public void RepeatShot()
        {
            bool isPossible = CanEditTable || Stage == TurnStage.Simulating;
            if (!IsSandbox || !isPossible || !Sandbox.LastShot.HasValue) return;

            Sandbox.Restore();
            EnterStage(TurnStage.Aiming);
            shooter.Repeat(Sandbox.LastShot.Value);
            NotifyStateChanged();
        }

        private void OnTableEdited()
        {
            Tricks.Stop(); // they were found for the old position
            NotifyStateChanged();
        }

        /// <summary>Sandbox: looks for trick shots with the ball the cue points at, or with any ball.</summary>
        public void FindTrick()
        {
            if (!CanEditTable || Stage != TurnStage.Aiming || TrickSpotter == null) return;
            Tricks.Search(TrickSpotter, AimedBall);
            NotifyStateChanged();
        }

        private void OnCueStruck(float power01, bool tipSlipped)
        {
            if (tipSlipped) Miscued?.Invoke();
            CueStruck?.Invoke(power01);
            Spin = Vector2.zero;
            stoodBefore = false;
            StandBesideTable(); // and watch from there
        }

        private void EndShot()
        {
            Decide(new Decision { Kind = DecisionKind.FinishShot, Outcome = ShotOutcome.Of(shotRunner.Finish(), session.Balls) });
        }

        private void FinishShot(ShotOutcome outcome)
        {
            if (Match.CurrentPlayer == RemotePlayer) LastCorrection = outcome.ApplyTo(session.Balls);

            ShotReport report = outcome.Report;
            ShotVerdict verdict = session.EndShot(report);
            if (verdict.IsUndone)
            {
                SecondChanceUsed?.Invoke();
                shooter.BeginTurn(session);
                EnterStage(TurnStage.Aiming);
                return;
            }

            TurnResolved?.Invoke(verdict.Result);
            SuggestedShot? trick = Tricks.Succeeded(report, verdict.Result);
            if (trick.HasValue) TrickSucceeded?.Invoke(trick.Value);
            if (verdict.Awards.Count > 0) TricksScored?.Invoke(verdict.Earnings.Points, verdict.Awards);
            if (verdict.Earnings.FreePerk.HasValue) PerkWon?.Invoke(verdict.Earnings.FreePerk.Value);
            BeginTurn();
        }

        // --- Bought help ---

        /// <summary>For the current player and the coming shot. False if that is not possible right now.</summary>
        public bool BuyPerk(Perk perk)
        {
            if (Stage != TurnStage.Aiming && Stage != TurnStage.PlacingCueBall) return false;
            if (perk == Perk.TrickPlay && TrickSpotter == null) return false;
            if (IsRemoteTurn || Perks == null || !Perks.CanBuy(Match.CurrentPlayer, perk)) return false;

            Decide(new Decision { Kind = DecisionKind.BuyPerk, Perk = perk });
            return true;
        }

        // Only where the player sits. The other computer just sees what comes of it.
        private void SearchTricks()
        {
            // A ball that was called is the one the player wants to see a trick with.
            if (TrickSpotter != null && !IsRemoteTurn) Tricks.Search(TrickSpotter, Call.BallId, Call.BallId >= 0 ? Call.PocketIndex : -1);
        }

        // One key per perk, in the order of the enum. The key of a trick that is already bought brings the cards back.
        private void ReadPerkKeys()
        {
            for (int i = 0; i < PerkCount; i++)
            {
                if (!KeyBindings.WasPressed(GameAction.Perk1 + i)) continue;
                var perk = (Perk)i;
                if (perk == Perk.TrickPlay && session.Has(perk)) Tricks.Reopen();
                else BuyPerk(perk);
            }
        }

        // --- View ---

        private void ReadViewKeys()
        {
            if (Stage == TurnStage.Menu) return;
            if (KeyBindings.WasPressed(GameAction.Walk)) ToggleWalk();
            if (KeyBindings.WasPressed(GameAction.SwitchView))
            {
                bool mayStand = Stage != TurnStage.PlacingCueBall;
                if (IsWalking && mayStand) LookFromAbove();
                else if (stoodBefore && mayStand && View == CameraView.TopDown) StandAgain();
                else SwitchView();
            }
            if (KeyBindings.WasPressed(GameAction.AimLines)) AimLinesVisible = !AimLinesVisible;
        }

        private bool ShouldLockCursor()
        {
            if (paused) return false;
            if (IsWalking) return !PointerBlocked && Stage != TurnStage.Choosing && Stage != TurnStage.RackOver && Stage != TurnStage.MatchOver;
            if (ShownView != CameraView.Sights) return false;
            if (Stage == TurnStage.Choosing) return isLooking; // otherwise the mouse is needed for the buttons
            return (Stage == TurnStage.Aiming || Stage == TurnStage.PlacingCueBall) && !PointerBlocked && !IsWatching;
        }

        // --- For the computer opponent ---

        public BallState GetBall(int ballId)
        {
            return session.Balls.GetBall(ballId);
        }

        public IPoolRules CloneRules()
        {
            return session.Rules.Clone();
        }

        public float SpeedForPower(float power01)
        {
            return physics.ShotSpeed(power01);
        }

        private PhysicsParams ParametersFor(MatchSettings settings)
        {
            PhysicsParams parameters = physics.ParametersFor(settings.RealisticCue);
            parameters.FullHops |= settings.Mode == GameMode.Challenge;
            return parameters;
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }
    }
}
