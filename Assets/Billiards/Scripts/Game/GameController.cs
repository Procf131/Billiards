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
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        private const int ComputerPlayer = 1;
        private const float RaiseSpeed = 35f; // degrees per second

        // Long lines need some speed to show anything. This one is used until the player builds up power.
        private const float PreviewPower = 0.45f;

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

        // These exist before Awake, so other scripts can read the state in any order.
        private readonly StrokeSetup stroke = new StrokeSetup();
        private readonly CueSway sway = new CueSway();
        private readonly PocketCall pocketCall = new PocketCall();
        private readonly ViewChoice viewChoice = new ViewChoice();
        private readonly bool[] linesHidden = new bool[2]; // each player decides for their own turns
        private readonly Bridge[] bridges = { Bridge.Open, Bridge.Open };
        private MatchScore score = new MatchScore(1, 0);
        private PerkDesk perks = new PerkDesk(false);
        private IPoolRules rules = new EightBallRules(0, CallRule.Off);
        private TableSimulation simulation = new TableSimulation(PhysicsParams.Default);

        private ShotRunner shotRunner;
        private CallControls callControls;
        private Func<int, bool> isLegalTarget;
        private Vector2 lookDirection = Vector2.right;
        private bool paused;

        public event Action StateChanged;
        public event Action<TurnResult> TurnResolved;
        public event Action<SimEvent> SimulationEvent;
        public event Action<float> CueStruck;

        /// <summary>The tip slipped off the ball. Raised right after CueStruck.</summary>
        public event Action Miscued;

        /// <summary>The player tried to shoot but may not yet.</summary>
        public event Action<ShotRefusal> ShotRefused;

        /// <summary>What the last shot earned. Raised after TurnResolved, only in matches with trick points.</summary>
        public event Action<int, IReadOnlyList<TrickAward>> TricksScored;

        // --- State of the match ---

        public TurnStage Stage { get; private set; }
        public MatchSettings Settings { get; private set; } = MatchSettings.Default;
        public MatchSnapshot Match => rules.Snapshot;
        public int ShotNumber { get; private set; }
        public PhysicsParams Physics => physics.ParametersFor(Settings.RealisticCue);

        /// <summary>Points and bought help in this match. Null when the match is played without them. Buy with BuyPerk.</summary>
        public PerkBank Perks => perks.Bank;

        /// <summary>The computer has to choose, place or shoot.</summary>
        public bool IsComputerTurn => Settings.ComputerPlaysPlayer2 && IsShooterActing && Match.CurrentPlayer == ComputerPlayer;

        // --- The stroke being prepared ---

        public ShotCall Call => pocketCall.Current;

        /// <summary>Unit direction the cue points in.</summary>
        public Vector2 AimDirection => stroke.Direction;

        /// <summary>0 when not charging or previewing a shot.</summary>
        public float Power01 => Stage == TurnStage.Aiming ? stroke.Power : 0f;

        /// <summary>While true, Escape cancels the shot and must not pause the game.</summary>
        public bool IsCharging => shotInput.IsCharging;

        /// <summary>What the cue can do from here. Changes with every aim direction.</summary>
        public Stance Stance => stroke.Stance;

        /// <summary>Angle of the cue in degrees: what the stance needs plus what the player adds.</summary>
        public float CueElevation => stroke.Elevation;

        /// <summary>0 = this tip position is safe, 1 = the tip will slip, in between it depends on the moment of release.</summary>
        public float MiscueRisk
        {
            get
            {
                if (!Settings.RealisticCue || IsPerkActive(Perk.SteadyHand)) return 0f;
                float wander = Mathf.Max(0.001f, CueSway.WanderOf(stroke.Stance.Steadiness));
                return Mathf.InverseLerp(1f - wander, 1f + wander, stroke.Tip.magnitude);
            }
        }

        /// <summary>The shot that was found for the player who bought that help, or null.</summary>
        public SuggestedShot? Suggestion { get; private set; }

        /// <summary>Whoever can find trick shots registers here. Without one, that help is not for sale.</summary>
        public ITrickSpotter TrickSpotter { private get; set; }

        public bool PointerBlocked { get; set; }

        /// <summary>The cue ball may still be moved before this shot (break, or ball in hand).</summary>
        public bool CanMoveCueBall => Stage == TurnStage.Aiming && Match.BallInHand != BallInHand.None && !IsComputerTurn;

        /// <summary>CueStrike.TipOffset, limited to what the stance allows. Zero after each shot.</summary>
        public Vector2 Spin
        {
            get => stroke.Tip;
            set
            {
                Vector2 before = stroke.Tip;
                stroke.Tip = value;
                if (stroke.Tip != before) NotifyStateChanged();
            }
        }

        /// <summary>Bridge the player picked. Stance.Bridge is the one really used, which can differ close to a cushion.</summary>
        public Bridge Bridge
        {
            get => stroke.Bridge;
            set
            {
                stroke.Bridge = value;
                bridges[Match.CurrentPlayer] = value;
                JudgeStance();
                NotifyStateChanged();
            }
        }

        // --- Player settings during the match ---

        /// <summary>Only changes if the match allows both views.</summary>
        public CameraView View
        {
            get => viewChoice.Current;
            set
            {
                if (!viewChoice.Choose(value)) return;
                shotInput.StopCharging(); // the two views measure the pull differently
                NotifyStateChanged();
            }
        }

        /// <summary>Whether the current player sees the aim lines this match allows.</summary>
        public bool AimLinesVisible
        {
            get => !linesHidden[Match.CurrentPlayer];
            set
            {
                if (value == AimLinesVisible) return;
                linesHidden[Match.CurrentPlayer] = !value;
                NotifyStateChanged();
            }
        }

        /// <summary>Freezes simulation, animation and input.</summary>
        public bool Paused
        {
            get => paused;
            set
            {
                if (value == paused) return;
                paused = value;
                shotInput.StopCharging();
                NotifyStateChanged();
            }
        }

        private Vector2 CueBallPosition => simulation.GetBall(BallSet.Cue).Position;

        private bool IsShooterActing => Stage == TurnStage.Choosing || Stage == TurnStage.PlacingCueBall || Stage == TurnStage.Aiming;

        /// <summary>In a match without the top view, peeking is for looking only.</summary>
        private bool IsOnlyLooking => Settings.Views == ViewRule.SightsOnly && KeyBindings.IsHeld(GameAction.Peek);

        private AimAid ShownAid
        {
            get
            {
                if (!AimLinesVisible) return AimAid.Off;
                return IsPerkActive(Perk.LongLines) ? AimAid.Long : Settings.AimAid;
            }
        }

        private void Awake()
        {
            callControls = new CallControls(pocketCall, cameraRig);
            isLegalTarget = ballId => Call.PushOut || rules.IsLegalFirstContact(ballId);
            shotRunner = new ShotRunner(cueView, ballViews, cameraRig);
            shotRunner.SimulationEvent += simEvent => SimulationEvent?.Invoke(simEvent);
            shotRunner.CueStruck += OnCueStruck;
        }

        private void Start()
        {
            ReturnToMenu();
        }

        private void Update()
        {
            float deltaTime = paused ? 0f : Time.deltaTime;
            if (!paused)
            {
                ReadViewKeys();
                UpdateStage(deltaTime);
            }

            shotInput.SetCursorLocked(ShouldLockCursor());
            callMarker.Show(Stage == TurnStage.Aiming || Stage == TurnStage.Simulating ? Call.PocketIndex : -1);
            ballViews.Tick(simulation, deltaTime);

            // Last, because in Sights the camera follows the aim of this frame.
            cameraRig.Tick(ChooseCameraMode(), CueBallPosition, lookDirection, stroke.Elevation, deltaTime);
        }

        // --- Match flow ---

        public void ReturnToMenu()
        {
            Paused = false;
            perks = new PerkDesk(false);
            score = new MatchScore(1, 0);
            SetUpRack(GameMode.EightBall); // the menu picture is composed for the pool table
            EnterStage(TurnStage.Menu);
        }

        public void StartMatch(MatchSettings settings)
        {
            Paused = false;
            Settings = settings;
            viewChoice.Rule = settings.Views;
            perks = new PerkDesk(settings.TrickPoints);
            int firstBreaker = useFixedSeed ? 0 : UnityEngine.Random.Range(0, 2);
            score = new MatchScore(settings.RaceTo, firstBreaker);
            SetUpRack(settings.Mode);
            BeginTurn();
        }

        /// <summary>Only valid in RackOver. The players take turns breaking.</summary>
        public void StartNextRack()
        {
            if (Stage != TurnStage.RackOver) return;
            score.AlternateBreak();
            SetUpRack(Settings.Mode);
            BeginTurn();
        }

        /// <summary>Only valid in Choosing, with one of the offered choices.</summary>
        public void Choose(TurnChoice choice)
        {
            if (Stage != TurnStage.Choosing || Array.IndexOf(Match.Choices, choice) < 0) return;
            if (rules.Choose(choice)) RackBalls(Settings.Mode);
            BeginTurn();
        }

        public int RacksWon(int player)
        {
            return score.RacksWon(player);
        }

        private void SetUpRack(GameMode mode)
        {
            Table.Use(TableSpec.For(mode));
            rules = RackSetup.CreateRules(mode, Settings.Calls, score.BreakingPlayer);
            RackBalls(mode);
        }

        private void RackBalls(GameMode mode)
        {
            int seed = useFixedSeed ? fixedSeed : UnityEngine.Random.Range(0, int.MaxValue);
            simulation = RackSetup.CreateRack(Physics, mode, seed);
            ballViews.DressFor(mode);
            ballViews.RandomizeOrientations();
            ShotNumber = 0;
        }

        private void BeginTurn()
        {
            MatchSnapshot match = Match;
            pocketCall.BeginTurn(match, Settings.Calls);
            stroke.Reset();
            stroke.Bridge = bridges[match.CurrentPlayer];
            EnterStage(FirstStage(match));
        }

        private TurnStage FirstStage(MatchSnapshot match)
        {
            if (match.Phase == MatchPhase.RackOver) return score.IsDecided ? TurnStage.MatchOver : TurnStage.RackOver;
            if (match.HasChoices) return TurnStage.Choosing;
            return match.BallInHand != BallInHand.None ? TurnStage.PlacingCueBall : TurnStage.Aiming;
        }

        // Hides everything first; the update of each stage shows what it needs.
        private void EnterStage(TurnStage stage)
        {
            Stage = stage;
            stroke.Power = 0f;
            Suggestion = null;
            sway.Reset();
            cueBallPlacement.Hide();
            cueView.Hide();
            aimGuide.Hide();
            shotInput.StopCharging();

            if (stage == TurnStage.PlacingCueBall) cueBallPlacement.Begin();
            if (stage == TurnStage.Aiming) BeginAiming();
            NotifyStateChanged();
        }

        private void BeginAiming()
        {
            AimAt(TableQueries.DirectionToNearestLegalBall(simulation, rules));
            lookDirection = stroke.Direction;
            shotInput.BeginAiming(stroke.Direction);
            if (IsPerkActive(Perk.TrickSpotter)) AskForTrickShot();
        }

        private void UpdateStage(float deltaTime)
        {
            simulation.Parameters = Physics; // tunable while the game runs
            switch (Stage)
            {
                case TurnStage.PlacingCueBall:
                    UpdatePlacing(deltaTime);
                    break;
                case TurnStage.Aiming:
                    UpdateAiming(deltaTime);
                    break;
                case TurnStage.Simulating:
                    if (shotRunner.Tick(deltaTime)) ResolveTurn();
                    break;
            }
        }

        // --- Placing the cue ball ---

        /// <summary>Picks the cue ball up again. Works in both views.</summary>
        public void MoveCueBall()
        {
            if (CanMoveCueBall) EnterStage(TurnStage.PlacingCueBall);
        }

        private void UpdatePlacing(float deltaTime)
        {
            if (IsComputerTurn) return;
            bool isDone = cueBallPlacement.Tick(simulation, Match.BallInHand, PointerBlocked, deltaTime);
            if (isDone) EnterStage(TurnStage.Aiming);
        }

        // --- Aiming ---

        /// <summary>Stands until the shot is played. Parts that are not allowed right now are dropped.</summary>
        public void SetCall(ShotCall call)
        {
            if (Stage != TurnStage.Aiming && Stage != TurnStage.PlacingCueBall) return;
            pocketCall.Set(call);
            NotifyStateChanged();
        }

        private void UpdateAiming(float deltaTime)
        {
            if (IsComputerTurn) lookDirection = stroke.Direction;
            else if (IsOnlyLooking) shotInput.StopCharging();
            else ReadShooter(deltaTime);

            if (Stage == TurnStage.Aiming) ShowStroke();
        }

        private void ShowStroke()
        {
            cueView.Aim(CueBallPosition, stroke.ToStrike(0f), stroke.Elevation, stroke.Power);

            float power = stroke.Power > 0f ? stroke.Power : Mathf.Min(PreviewPower, stroke.Stance.MaxPower);
            aimGuide.Show(simulation, stroke.ToStrike(SpeedForPower(power)), ShownAid, isLegalTarget);
            if (Suggestion.HasValue) aimGuide.ShowSuggestion(simulation, Suggestion.Value.Strike);
        }

        private void ReadShooter(float deltaTime)
        {
            if (WantsToMoveCueBall())
            {
                MoveCueBall();
                return;
            }

            if (!IsCharging) ReadCall(); // while charging, RMB cancels instead
            ReadCueKeys(deltaTime);
            if (pocketCall.IsMissing && shotInput.IsStartingShot(PointerBlocked)) ShotRefused?.Invoke(ShotRefusal.PocketNotCalled);
            else ReadAim(deltaTime);
        }

        private bool WantsToMoveCueBall()
        {
            if (!CanMoveCueBall) return false;
            if (KeyBindings.WasPressed(GameAction.MoveCueBall)) return true;

            bool canClickTable = View == CameraView.TopDown && cameraRig.IsTopDownReady && !PointerBlocked;
            return canClickTable && cueBallPlacement.IsPickedUp(CueBallPosition);
        }

        private void ReadCall()
        {
            ShotCall before = Call;
            AimPrediction aim = AimPredictor.Predict(simulation, stroke.Direction);
            callControls.Tick(simulation, aim, stroke.Direction, View, PointerBlocked);

            bool changed = Call.PocketIndex != before.PocketIndex || Call.Safety != before.Safety || Call.PushOut != before.PushOut;
            if (changed) NotifyStateChanged();
        }

        private void ReadCueKeys(float deltaTime)
        {
            Spin = shotInput.NudgeSpin(Spin, deltaTime);
            stroke.Raise(KeyBindings.Axis(GameAction.LowerCue, GameAction.RaiseCue) * RaiseSpeed * deltaTime);
            if (KeyBindings.WasPressed(GameAction.NextBridge))
            {
                stroke.NextBridge();
                Bridge = stroke.Bridge;
            }

            if (KeyBindings.WasPressed(GameAction.Perk1)) BuyPerk(Perk.LongLines);
            if (KeyBindings.WasPressed(GameAction.Perk2)) BuyPerk(Perk.TrickSpotter);
            if (KeyBindings.WasPressed(GameAction.Perk3)) BuyPerk(Perk.SteadyHand);
        }

        private void ReadAim(float deltaTime)
        {
            bool isReleased = shotInput.Tick(CueBallPosition, View, PointerBlocked, out float power);
            stroke.NeverSlips = IsPerkActive(Perk.SteadyHand);
            if (shotInput.IsPulling) sway.Tick(stroke.NeverSlips ? 1f : stroke.Stance.Steadiness, deltaTime);
            else if (!isReleased) sway.Reset(); // a released shot goes exactly where the cue was last seen
            stroke.TipWander = sway.TipWander;

            lookDirection = shotInput.Direction; // the camera stays calm while the cue sways
            AimAt(sway.Apply(shotInput.Direction));
            stroke.Power = isReleased ? power : shotInput.Power01;
            if (isReleased) Shoot();
        }

        private void AimAt(Vector2 direction)
        {
            stroke.Direction = direction;
            JudgeStance();
        }

        private void JudgeStance()
        {
            stroke.Judge(simulation, Settings.RealisticCue, !PlayerOptions.LeftHanded);
        }

        // --- The shot ---

        private void Shoot()
        {
            float power = stroke.Power;
            CueStrike strike = stroke.ToStrike(SpeedForPower(power));

            ShotNumber++;
            EnterStage(TurnStage.Simulating); // hides the cue, so the runner has to come after it
            shotRunner.Begin(simulation, strike, stroke.Elevation, power, Call);
        }

        private void OnCueStruck(float power01, bool tipSlipped)
        {
            CueStruck?.Invoke(power01);
            if (tipSlipped) Miscued?.Invoke();
            Spin = Vector2.zero;
        }

        private void ResolveTurn()
        {
            ShotReport report = shotRunner.Finish();
            TurnResult result = rules.Resolve(report);
            RackSetup.Respot(simulation, Settings.Mode, result.Respots, Match.BallInHand != BallInHand.None);
            if (result.Winner >= 0) score.AddRack(result.Winner);
            TurnResolved?.Invoke(result);

            if (Perks != null)
            {
                int points = perks.EndShot(shotRunner, report, result, out IReadOnlyList<TrickAward> awards);
                if (awards.Count > 0) TricksScored?.Invoke(points, awards);
            }
            BeginTurn();
        }

        // --- Bought help ---

        /// <summary>For the current player and the coming shot. False if that is not possible right now.</summary>
        public bool BuyPerk(Perk perk)
        {
            if (Stage != TurnStage.Aiming && Stage != TurnStage.PlacingCueBall) return false;
            if (perk == Perk.TrickSpotter && TrickSpotter == null) return false;
            if (!perks.Buy(Match.CurrentPlayer, perk)) return false;

            if (perk == Perk.TrickSpotter && Stage == TurnStage.Aiming) AskForTrickShot();
            NotifyStateChanged();
            return true;
        }

        private bool IsPerkActive(Perk perk)
        {
            return perks.IsActive(Match.CurrentPlayer, perk);
        }

        private void AskForTrickShot()
        {
            int askedAt = ShotNumber;
            Vector2 cueBall = CueBallPosition;
            TrickSpotter?.FindTrickShot(shot =>
            {
                // The answer can take a while. It is worthless once the shot was played or the cue ball moved.
                if (Stage != TurnStage.Aiming || ShotNumber != askedAt || CueBallPosition != cueBall) return;
                Suggestion = shot;
                NotifyStateChanged();
            });
        }

        // --- View ---

        private void ReadViewKeys()
        {
            if (Stage == TurnStage.Menu) return;
            if (KeyBindings.WasPressed(GameAction.SwitchView))
                View = View == CameraView.TopDown ? CameraView.Sights : CameraView.TopDown;
            if (KeyBindings.WasPressed(GameAction.AimLines)) AimLinesVisible = !AimLinesVisible;
        }

        private CameraMode ChooseCameraMode()
        {
            if (Stage == TurnStage.Menu) return CameraMode.Menu;

            bool needsOverview = Stage == TurnStage.Choosing || Stage == TurnStage.PlacingCueBall;
            if (View == CameraView.TopDown || needsOverview || KeyBindings.IsHeld(GameAction.Peek)) return CameraMode.TopDown;

            bool isBehindCueBall = Stage == TurnStage.Aiming || (Stage == TurnStage.Simulating && shotRunner.IsWaitingForTip);
            return isBehindCueBall ? CameraMode.Sights : CameraMode.Watch;
        }

        private bool ShouldLockCursor()
        {
            return View == CameraView.Sights && Stage == TurnStage.Aiming
                && !paused && !PointerBlocked && !IsComputerTurn;
        }

        // --- Computer opponent and playtest scripts ---

        public BallState GetBall(int ballId)
        {
            return simulation.GetBall(ballId);
        }

        public IPoolRules CloneRules()
        {
            return rules.Clone();
        }

        public float SpeedForPower(float power01)
        {
            return physics.ShotSpeed(power01);
        }

        /// <summary>Shows cue and guide without shooting. In a human turn the mouse takes over again on the next frame.</summary>
        public void PreviewAim(Vector2 direction, float power01)
        {
            if (Stage != TurnStage.Aiming || direction == Vector2.zero) return;
            AimAt(direction.normalized);
            stroke.Power = power01;
        }

        /// <summary>
        /// Shoots with the current Spin and Call, as hard as the stance allows. False if this is not the moment
        /// to shoot or a call is missing.
        /// </summary>
        public bool TryShoot(Vector2 direction, float power01)
        {
            if (Stage != TurnStage.Aiming || direction == Vector2.zero || power01 <= 0f) return false;
            if (pocketCall.IsMissing)
            {
                ShotRefused?.Invoke(ShotRefusal.PocketNotCalled);
                return false;
            }

            AimAt(direction.normalized);
            stroke.Power = power01;
            Shoot();
            return true;
        }

        /// <summary>False if the spot is illegal or no ball is in hand.</summary>
        public bool TryPlaceCueBall(Vector2 position)
        {
            if (Stage != TurnStage.PlacingCueBall) return false;
            if (!cueBallPlacement.TryPlace(simulation, Match.BallInHand, position)) return false;
            EnterStage(TurnStage.Aiming);
            return true;
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }
    }
}
