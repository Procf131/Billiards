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
    /// MatchSession holds the match itself, Shooter everything about aiming.
    /// Wakes up first, because the others subscribe to it in OnEnable.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameController : MonoBehaviour
    {
        private const int ComputerPlayer = 1;
        private const int PerkCount = 5;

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
        private MatchSession session = new MatchSession(MatchSettings.Default, PhysicsParams.Default, 0);

        private Shooter shooter;
        private ShotRunner shotRunner;
        private bool paused;
        private bool isLooking;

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

        /// <summary>A trick shot from the cards has just worked. Time for a big banner.</summary>
        public event Action<SuggestedShot> TrickSucceeded;

        /// <summary>The shooter won help with a streak. It is active for their next shot.</summary>
        public event Action<Perk> PerkWon;

        /// <summary>The last shot was taken back. Raised instead of TurnResolved.</summary>
        public event Action SecondChanceUsed;

        // --- State of the match ---

        public TurnStage Stage { get; private set; }
        public MatchSettings Settings => session.Settings;
        public MatchSnapshot Match => session.Snapshot;
        public int ShotNumber => session.ShotNumber;
        public PhysicsParams Physics => physics.ParametersFor(Settings.RealisticCue);

        /// <summary>Points and bought help in this match. Null when the match is played without them. Buy with BuyPerk.</summary>
        public PerkBank Perks => session.Perks;

        /// <summary>The computer has to choose, place or shoot.</summary>
        public bool IsComputerTurn => Settings.ComputerPlaysPlayer2 && IsShooterActing && Match.CurrentPlayer == ComputerPlayer;

        /// <summary>How fast the balls run right now: 1 = real time, less in slow motion.</summary>
        public float TimeFactor => Stage == TurnStage.Simulating ? shotRunner.TimeFactor : 1f;

        // --- The stroke being prepared ---

        public ShotCall Call => shooter.Call;

        /// <summary>Unit direction the cue points in.</summary>
        public Vector2 AimDirection => shooter.Direction;

        /// <summary>0 when not charging or previewing a shot.</summary>
        public float Power01 => Stage == TurnStage.Aiming ? shooter.Power : 0f;

        /// <summary>While true, Escape cancels the shot and must not pause the game.</summary>
        public bool IsCharging => shotInput.IsCharging;

        /// <summary>What the cue can do from here. Changes with every aim direction.</summary>
        public Stance Stance => shooter.Stance;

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
        public bool CanMoveCueBall => Stage == TurnStage.Aiming && Match.BallInHand != BallInHand.None && !IsComputerTurn;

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
            shooter.Refused += reason => ShotRefused?.Invoke(reason);
            Tricks.FoundNothing += () => Perks.Refund(Match.CurrentPlayer, Perk.TrickPlay);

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
            MarkPockets();
            ballViews.Tick(session.Balls, deltaTime * TimeFactor);

            // Last, because in Sights the camera follows the aim of this frame.
            CameraMode mode = viewControl.ModeFor(Stage, !shotRunner.IsWaitingForTip);
            var subject = new CameraSubject
            {
                CueBall = Stage == TurnStage.Simulating ? CueBallPosition : TableQueries.CueBallOrSpot(session.Balls),
                LookDirection = shooter.LookDirection,
                Action = TableQueries.CentreOfAction(session.Balls),
                BallTime = deltaTime * TimeFactor
            };
            cameraRig.Tick(mode, subject, deltaTime);
        }

        private void MarkPockets()
        {
            bool isShot = Stage == TurnStage.Aiming || Stage == TurnStage.Simulating;
            callMarker.Show(isShot ? Call.PocketIndex : -1, isShot && session.Has(Perk.MagnetPocket));
        }

        // --- Match flow ---

        public void ReturnToMenu()
        {
            Paused = false;

            // The menu picture is composed for the pool table, whatever was played before.
            session = new MatchSession(MatchSettings.Default, Physics, 0);
            RackUp();
            shooter.BeginTurn(session);
            EnterStage(TurnStage.Menu);
        }

        public void StartMatch(MatchSettings settings)
        {
            Paused = false;
            viewControl.Rule = settings.Views;
            cameraRig.Pace = ShotClock.CameraPace(settings.Speed);
            int firstBreaker = useFixedSeed ? 0 : UnityEngine.Random.Range(0, 2);
            session = new MatchSession(settings, physics.ParametersFor(settings.RealisticCue), firstBreaker);
            RackUp();
            BeginTurn();
        }

        /// <summary>Only valid in RackOver. The players take turns breaking.</summary>
        public void StartNextRack()
        {
            if (Stage != TurnStage.RackOver) return;
            session.StartNextRack(NextSeed());
            DressBalls();
            BeginTurn();
        }

        /// <summary>Only valid in Choosing, with one of the offered choices.</summary>
        public void Choose(TurnChoice choice)
        {
            if (Stage != TurnStage.Choosing || Array.IndexOf(Match.Choices, choice) < 0) return;
            session.Choose(choice, NextSeed());
            BeginTurn();
        }

        public int RacksWon(int player)
        {
            return session.RacksWon(player);
        }

        private void RackUp()
        {
            session.RackBalls(NextSeed());
            DressBalls();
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
            shooter.BeginTurn(session);
            EnterStage(session.FirstStage);
        }

        // Hides everything first; the update of each stage shows what it needs.
        private void EnterStage(TurnStage stage)
        {
            Stage = stage;
            shooter.Stop();
            cueBallPlacement.Hide();

            if (stage == TurnStage.Choosing) shooter.FaceTheShot();
            if (stage == TurnStage.PlacingCueBall) cueBallPlacement.Begin();
            if (stage == TurnStage.PlacingCueBall) Tricks.Stop(); // they were found for the old position
            if (stage == TurnStage.Aiming)
            {
                shooter.BeginAiming();
                if (session.Has(Perk.TrickPlay) && TrickSpotter != null) Tricks.Search(TrickSpotter);
            }
            NotifyStateChanged();
        }

        private void UpdateStage(float deltaTime)
        {
            session.Balls.Parameters = Physics; // tunable while the game runs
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
                    if (shotRunner.Tick(Settings.Speed, isHurried, isGreatMoment, deltaTime)) EndShot();
                    break;
            }
        }

        // --- Placing the cue ball ---

        /// <summary>Picks the cue ball up again. Works in both views.</summary>
        public void MoveCueBall()
        {
            if (CanMoveCueBall) EnterStage(TurnStage.PlacingCueBall);
        }

        /// <summary>False if the spot is illegal or no ball is in hand.</summary>
        public bool TryPlaceCueBall(Vector2 position)
        {
            if (Stage != TurnStage.PlacingCueBall) return false;
            if (!cueBallPlacement.TryPlace(session.Balls, Match.BallInHand, position)) return false;
            EnterStage(TurnStage.Aiming);
            return true;
        }

        private void UpdatePlacing(float deltaTime)
        {
            if (IsComputerTurn) return;
            bool isDone = cueBallPlacement.Tick(session.Balls, Match.BallInHand, PointerBlocked, deltaTime);
            if (isDone) EnterStage(TurnStage.Aiming);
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
            if (!IsComputerTurn)
            {
                if (WantsToMoveCueBall())
                {
                    MoveCueBall();
                    return;
                }

                ReadPerkKeys();
                if (viewControl.IsOnlyLooking) shooter.CancelShot();
                else if (shooter.Read(View, PointerBlocked, deltaTime))
                {
                    Play(shooter.ToShot());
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
            Play(shooter.ToShot());
            return true;
        }

        private void Play(PlayedShot shot)
        {
            session.BeginShot(shot.Call);
            EnterStage(TurnStage.Simulating); // hides the cue, so the runner has to come after it
            shotRunner.Begin(session.Balls, shot);
        }

        private void OnCueStruck(float power01, bool tipSlipped)
        {
            CueStruck?.Invoke(power01);
            if (tipSlipped) Miscued?.Invoke();
            Spin = Vector2.zero;
        }

        private void EndShot()
        {
            ShotReport report = shotRunner.Finish();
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
            if (Perks == null || !Perks.Buy(Match.CurrentPlayer, perk)) return false;

            if (perk == Perk.TrickPlay && Stage == TurnStage.Aiming) Tricks.Search(TrickSpotter);
            NotifyStateChanged();
            return true;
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
            if (KeyBindings.WasPressed(GameAction.SwitchView)) View = viewControl.Other;
            if (KeyBindings.WasPressed(GameAction.AimLines)) AimLinesVisible = !AimLinesVisible;
        }

        private bool ShouldLockCursor()
        {
            if (View != CameraView.Sights || paused) return false;
            if (Stage == TurnStage.Choosing) return isLooking; // otherwise the mouse is needed for the buttons
            return Stage == TurnStage.Aiming && !PointerBlocked && !IsComputerTurn;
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

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }
    }
}
