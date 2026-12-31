using System;
using Billiards.Core;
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
        private readonly CallAssist callAssist = new CallAssist();
        private MatchScore score = new MatchScore(1, 0);
        private IPoolRules rules = new EightBallRules(0, true);
        private TableSimulation simulation = new TableSimulation(PhysicsParams.Default);

        private ShotRunner shotRunner;
        private CallControls callControls;

        private Vector2 aimDirection = Vector2.right;
        private float aimPower;
        private Vector2 spin;
        private CameraView view = CameraView.TopDown;
        private bool aimLinesVisible = true;
        private bool paused;

        public event Action StateChanged;
        public event Action<TurnResult> TurnResolved;
        public event Action<SimEvent> SimulationEvent;
        public event Action<float> CueStruck;

        public TurnStage Stage { get; private set; }
        public MatchSettings Settings { get; private set; } = MatchSettings.Default;
        public MatchSnapshot Match => rules.Snapshot;
        public int ShotNumber { get; private set; }
        public ShotCall Call => callAssist.Current;
        public PhysicsParams Physics => physics.Parameters;
        public bool PointerBlocked { get; set; }

        /// <summary>While true, Escape cancels the shot and must not pause the game.</summary>
        public bool IsCharging => shotInput.IsCharging;

        /// <summary>Unit direction the cue points in.</summary>
        public Vector2 AimDirection => aimDirection;

        /// <summary>0 when not charging or previewing a shot.</summary>
        public float Power01 => Stage == TurnStage.Aiming ? aimPower : 0f;

        /// <summary>The computer has to choose, place or shoot.</summary>
        public bool IsComputerTurn => Settings.ComputerPlaysPlayer2
            && (Stage == TurnStage.Choosing || Stage == TurnStage.PlacingCueBall || Stage == TurnStage.Aiming)
            && Match.CurrentPlayer == ComputerPlayer;

        public Vector2 Spin
        {
            get => spin;
            set
            {
                Vector2 clamped = Vector2.ClampMagnitude(value, 1f);
                if (clamped == spin) return;
                spin = clamped;
                NotifyStateChanged();
            }
        }

        public CameraView View
        {
            get => view;
            set
            {
                if (value == view) return;
                view = value;
                shotInput.StopCharging(); // the two views measure the pull differently
                NotifyStateChanged();
            }
        }

        public bool AimLinesVisible
        {
            get => aimLinesVisible;
            set
            {
                if (value == aimLinesVisible) return;
                aimLinesVisible = value;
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

        private void Awake()
        {
            callControls = new CallControls(callAssist, cameraRig);
            shotRunner = new ShotRunner(physics, cueView, ballViews, cameraRig);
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
            cameraRig.Tick(ChooseCameraMode(), CueBallPosition, aimDirection, deltaTime);
        }

        // --- Match flow ---

        public void ReturnToMenu()
        {
            Paused = false;
            score = new MatchScore(1, 0);
            SetUpRack();
            EnterStage(TurnStage.Menu);
        }

        public void StartMatch(MatchSettings settings)
        {
            Paused = false;
            Settings = settings;
            int firstBreaker = useFixedSeed ? 0 : UnityEngine.Random.Range(0, 2);
            score = new MatchScore(settings.RaceTo, firstBreaker);
            SetUpRack();
            BeginTurn();
        }

        /// <summary>Only valid in RackOver. The players take turns breaking.</summary>
        public void StartNextRack()
        {
            if (Stage != TurnStage.RackOver) return;
            score.AlternateBreak();
            SetUpRack();
            BeginTurn();
        }

        /// <summary>Only valid in Choosing, with one of the offered choices.</summary>
        public void Choose(TurnChoice choice)
        {
            if (Stage != TurnStage.Choosing || Array.IndexOf(Match.Choices, choice) < 0) return;
            if (rules.Choose(choice)) RackBalls();
            BeginTurn();
        }

        public int RacksWon(int player)
        {
            return score.RacksWon(player);
        }

        private void SetUpRack()
        {
            rules = RackSetup.CreateRules(Settings, score.BreakingPlayer);
            RackBalls();
        }

        private void RackBalls()
        {
            int seed = useFixedSeed ? fixedSeed : UnityEngine.Random.Range(0, int.MaxValue);
            simulation = RackSetup.CreateRack(physics.Parameters, Settings.Mode, seed);
            ballViews.RandomizeOrientations();
            ShotNumber = 0;
        }

        private void BeginTurn()
        {
            MatchSnapshot match = Match;
            callAssist.BeginTurn(match, Settings.CallShots);
            spin = Vector2.zero;
            EnterStage(FirstStage(match));
        }

        private TurnStage FirstStage(MatchSnapshot match)
        {
            if (match.Phase == MatchPhase.RackOver) return score.IsDecided ? TurnStage.MatchOver : TurnStage.RackOver;
            if (match.HasChoices) return TurnStage.Choosing;

            // For the break the cue ball already waits on its spot; the breaker may click it to move it.
            bool mustPlace = match.BallInHand != BallInHand.None && match.Phase != MatchPhase.Break;
            return mustPlace ? TurnStage.PlacingCueBall : TurnStage.Aiming;
        }

        // Hides everything first; the update of each stage shows what it needs.
        private void EnterStage(TurnStage stage)
        {
            Stage = stage;
            aimPower = 0f;
            cueBallPlacement.Hide();
            cueView.Hide();
            aimGuide.Hide();
            shotInput.StopCharging();

            if (stage == TurnStage.Aiming)
            {
                aimDirection = TableQueries.DirectionToNearestLegalBall(simulation, rules);
                shotInput.BeginAiming(aimDirection);
            }
            NotifyStateChanged();
        }

        private void UpdateStage(float deltaTime)
        {
            switch (Stage)
            {
                case TurnStage.PlacingCueBall:
                    UpdatePlacing();
                    break;
                case TurnStage.Aiming:
                    UpdateAiming(deltaTime);
                    break;
                case TurnStage.Simulating:
                    if (shotRunner.Tick(deltaTime)) ResolveTurn();
                    break;
            }
        }

        // --- Placing and aiming ---

        /// <summary>Manual override until the shot is played.</summary>
        public void SetCall(ShotCall call)
        {
            if (Stage != TurnStage.Aiming && Stage != TurnStage.PlacingCueBall) return;
            callAssist.Override(call);
            PredictAim();
        }

        private void UpdatePlacing()
        {
            if (IsComputerTurn) return;
            if (cueBallPlacement.Tick(simulation, Match.BallInHand, PointerBlocked)) EnterStage(TurnStage.Aiming);
        }

        private void UpdateAiming(float deltaTime)
        {
            if (!IsComputerTurn)
            {
                ReadShooter(deltaTime);
                if (Stage != TurnStage.Aiming) return;
            }

            AimPrediction aim = PredictAim();
            cueView.Aim(CueBallPosition, aimDirection, spin, aimPower);
            if (aimLinesVisible) aimGuide.Show(simulation, aim, IsLegalAim(aim));
            else aimGuide.Hide();
        }

        private void ReadShooter(float deltaTime)
        {
            bool canClickTable = view == CameraView.TopDown && cameraRig.IsTopDownReady && !PointerBlocked;
            bool ballInHand = Match.BallInHand != BallInHand.None;
            if (ballInHand && canClickTable && cueBallPlacement.IsPickedUp(CueBallPosition))
            {
                EnterStage(TurnStage.PlacingCueBall);
                return;
            }

            // RMB cancels while charging, otherwise it calls.
            if (!IsCharging) callControls.Tick(simulation, rules, canClickTable);
            Spin = shotInput.NudgeSpin(spin, deltaTime);

            bool released = shotInput.Tick(CueBallPosition, view, PointerBlocked, out float shotPower);
            aimDirection = shotInput.Direction;
            aimPower = shotInput.Power01;
            if (released) Shoot(shotPower);
        }

        private AimPrediction PredictAim()
        {
            AimPrediction aim = AimPredictor.Predict(simulation, aimDirection);
            if (callAssist.Refresh(aim, simulation, rules)) NotifyStateChanged();
            return aim;
        }

        private bool IsLegalAim(AimPrediction aim)
        {
            if (aim.Hit == AimHit.Pocket) return false; // straight into a pocket is always a scratch
            return aim.Hit != AimHit.Ball || Call.PushOut || rules.IsLegalFirstContact(aim.BallId);
        }

        // --- The shot ---

        private void Shoot(float power01)
        {
            PredictAim(); // the automatic call has to match the final direction
            var strike = new CueStrike
            {
                Direction = aimDirection,
                Speed = SpeedForPower(power01),
                TipOffset = spin
            };

            ShotNumber++;
            EnterStage(TurnStage.Simulating); // hides the cue, so the runner has to come after it
            shotRunner.Begin(simulation, strike, power01, Call);
        }

        private void OnCueStruck(float power01)
        {
            CueStruck?.Invoke(power01);
            Spin = Vector2.zero;
        }

        private void ResolveTurn()
        {
            TurnResult result = rules.Resolve(shotRunner.Finish());
            if (result.RespotBall >= 0) simulation.PlaceBall(result.RespotBall, RackSetup.FindSpot(simulation));
            if (result.Winner >= 0) score.AddRack(result.Winner);

            TurnResolved?.Invoke(result);
            BeginTurn();
        }

        // --- View ---

        private void ReadViewKeys()
        {
            if (Stage == TurnStage.Menu) return;
            if (KeyBindings.SwitchView) View = view == CameraView.TopDown ? CameraView.Sights : CameraView.TopDown;
            if (KeyBindings.ToggleAimLines) AimLinesVisible = !aimLinesVisible;
        }

        private CameraMode ChooseCameraMode()
        {
            if (Stage == TurnStage.Menu) return CameraMode.Menu;

            bool needsOverview = Stage == TurnStage.Choosing || Stage == TurnStage.PlacingCueBall;
            if (view == CameraView.TopDown || needsOverview || KeyBindings.Peek) return CameraMode.TopDown;

            bool isBehindCueBall = Stage == TurnStage.Aiming || (Stage == TurnStage.Simulating && shotRunner.IsWaitingForTip);
            return isBehindCueBall ? CameraMode.Sights : CameraMode.Watch;
        }

        private bool ShouldLockCursor()
        {
            return view == CameraView.Sights && Stage == TurnStage.Aiming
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
            aimDirection = direction.normalized;
            aimPower = Mathf.Clamp01(power01);
        }

        /// <summary>Shoots with the current Spin and Call. False if this is not the moment to shoot.</summary>
        public bool TryShoot(Vector2 direction, float power01)
        {
            if (Stage != TurnStage.Aiming || direction == Vector2.zero || power01 <= 0f) return false;
            aimDirection = direction.normalized;
            Shoot(Mathf.Clamp01(power01));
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
