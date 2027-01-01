using System;
using Billiards.Core;
using Billiards.Progress;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Everything between the start of aiming and the released shot: reads the player's mouse and keys, keeps
    /// the stroke and the call, and shows cue and aim lines. It never touches the match itself.
    /// </summary>
    internal sealed class Shooter
    {
        private const float RaiseSpeed = 35f; // degrees per second

        // Long lines need some speed to show anything. This one is used until the player builds up power.
        private const float PreviewPower = 0.45f;

        private readonly ShotInput input;
        private readonly CameraRig cameraRig;
        private readonly CueView cueView;
        private readonly AimGuide aimGuide;
        private readonly CallControls callControls;
        private readonly Func<float, float> speedForPower;
        private readonly Func<int, bool> isLegalTarget;
        private readonly PocketCall pocketCall = new PocketCall();
        private readonly StrokeSetup stroke = new StrokeSetup();
        private readonly CueSway sway = new CueSway();
        private readonly TrickPlay tricks = new TrickPlay();

        // Each player decides for their own turns.
        private readonly bool[] linesHidden = new bool[2];

        private MatchSession match;

        public Shooter(ShotInput input, CameraRig cameraRig, CueView cueView, AimGuide aimGuide, Func<float, float> speedForPower)
        {
            this.input = input;
            this.cameraRig = cameraRig;
            this.cueView = cueView;
            this.aimGuide = aimGuide;
            this.speedForPower = speedForPower;
            callControls = new CallControls(pocketCall, cameraRig);
            tricks.Changed += ShowTrick;
            isLegalTarget = ballId => Call.PushOut || match.Rules.IsLegalFirstContact(ballId);
        }

        /// <summary>Spin, call, bridge or the visible lines have changed.</summary>
        public event Action Changed;
        public event Action<ShotRefusal> Refused;

        public ShotCall Call => pocketCall.Current;
        public Vector2 Direction => stroke.Direction;
        public float Power => stroke.Power;
        public float Elevation => stroke.Elevation;
        public Stance Stance => stroke.Stance;

        /// <summary>Where the camera looks. It stays calm while the cue sways.</summary>
        public Vector2 LookDirection { get; private set; } = Vector2.right;

        /// <summary>Offers of trick shots for the player who bought that help.</summary>
        public TrickPlay Tricks => tricks;

        /// <summary>The cue ball is held up so close that the tip can hit it twice, and the ball that does it (-1 = a cushion).</summary>
        public bool RisksDoubleHit { get; private set; }
        public int DoubleHitBall { get; private set; } = -1;

        /// <summary>0 = this tip position is safe, 1 = the tip will slip, in between it depends on the moment of release.</summary>
        public float MiscueRisk
        {
            get
            {
                if (!match.Settings.RealisticCue || match.Has(Perk.SteadyHand)) return 0f;
                float wander = Mathf.Max(0.001f, CueSway.WanderOf(Steadiness));
                return Mathf.InverseLerp(stroke.SlipLimit - wander, stroke.SlipLimit + wander, stroke.Tip.magnitude);
            }
        }

        public Vector2 Tip
        {
            get => stroke.Tip;
            set
            {
                Vector2 before = stroke.Tip;
                stroke.Tip = value;
                if (stroke.Tip != before) Changed?.Invoke();
            }
        }

        public Bridge Bridge
        {
            get => stroke.Bridge;
            set
            {
                stroke.Bridge = value;
                JudgeStance();
                Changed?.Invoke();
            }
        }

        public bool LinesVisible
        {
            get => !linesHidden[Player];
            set
            {
                if (value == LinesVisible) return;
                linesHidden[Player] = !value;
                Changed?.Invoke();
            }
        }

        private int Player => match.Snapshot.CurrentPlayer;
        private Vector2 CueBall => match.Balls.GetBall(BallSet.Cue).Position;

        // The player decides how much of an unsteady hand they want to feel.
        private float Steadiness => Mathf.Lerp(1f, stroke.Stance.Steadiness, PlayerOptions.Shaking);

        private bool UsesLines => LinesVisible && match.Settings.AimAid != AimAid.Off;

        private AimAid ShownAid
        {
            get
            {
                if (match.Has(Perk.LongLines)) return UsesLines ? AimAid.Long : AimAid.Cushions; // bought help always shows
                return UsesLines ? match.Settings.AimAid : AimAid.Off;
            }
        }

        // --- Turn ---

        public void BeginTurn(MatchSession session)
        {
            match = session;
            tricks.Stop(); // not earlier: the trick has to be known until its shot was judged
            pocketCall.BeginTurn(match.Snapshot, match.Settings.Calls);
            stroke.Reset();
        }

        /// <summary>After a change of the house rules. Aim and spin stay as far as the new rules allow.</summary>
        public void AdaptToRules()
        {
            tricks.Stop();
            pocketCall.BeginTurn(match.Snapshot, match.Settings.Calls);
            JudgeStance();
        }

        public void BeginAiming()
        {
            FaceTheShot();
            input.BeginAiming(stroke.Direction);
        }

        /// <summary>Turns towards a sensible target, for aiming or just for looking at the table.</summary>
        public void FaceTheShot()
        {
            AimAt(TableQueries.DirectionToNearestLegalBall(match.Balls, match.Rules));
            LookDirection = stroke.Direction;
        }

        /// <summary>Puts cue and lines away. The call stays, because the pocket is marked until the shot is over.</summary>
        public void Stop()
        {
            stroke.Power = 0f;
            stroke.TipWander = Vector2.zero;
            sway.Reset();
            input.StopCharging();
            RisksDoubleHit = false;
            DoubleHitBall = -1;
            cueView.Hide();
            aimGuide.Hide();
        }

        public void CancelShot()
        {
            input.StopCharging();
        }

        // --- Input ---

        /// <summary>Reads mouse and keys. Returns true on the frame the player releases a shot.</summary>
        public bool Read(CameraView view, bool pointerBlocked, float deltaTime)
        {
            tricks.Tick(deltaTime);
            if (tricks.Stage == TrickStage.Choosing)
            {
                ReadCards(pointerBlocked);
                return false;
            }

            if (!input.IsCharging) ReadCall(view, pointerBlocked); // while charging, RMB cancels instead
            ReadCueKeys(deltaTime);
            if (!pocketCall.IsMissing || !input.IsStartingShot(pointerBlocked)) return ReadAim(view, pointerBlocked, deltaTime);

            Refused?.Invoke(ShotRefusal.PocketNotCalled);
            return false;
        }

        // While the cards are open, mouse and pocket keys belong to them.
        /// <summary>The ball a human shooter would hit first, or -1.</summary>
        public int AimedBall { get; private set; } = -1;

        private void ReadCards(bool pointerBlocked)
        {
            int step = KeyBindings.PocketStep - input.WheelStep;
            if (step != 0) tricks.Flip(step);

            bool isClicked = input.IsStartingShot(pointerBlocked);
            if (isClicked || KeyBindings.Accept) tricks.Accept();
            else if (input.IsCancelling(pointerBlocked)) tricks.Dismiss();
        }

        private void ReadCall(CameraView view, bool pointerBlocked)
        {
            ShotCall before = Call;
            AimPrediction aim = AimPredictor.Predict(match.Balls, stroke.Direction);
            AimedBall = aim.Hit == AimHit.Ball ? aim.BallId : -1;
            callControls.Tick(match.Balls, aim, stroke.Direction, view, pointerBlocked, match.Rules.IsLegalFirstContact);

            bool changed = Call.PocketIndex != before.PocketIndex || Call.BallId != before.BallId || Call.Safety != before.Safety || Call.PushOut != before.PushOut;
            if (changed) Changed?.Invoke();
        }

        private void ReadCueKeys(float deltaTime)
        {
            Tip = input.NudgeSpin(Tip, deltaTime);
            stroke.Raise(KeyBindings.Axis(GameAction.LowerCue, GameAction.RaiseCue) * RaiseSpeed * deltaTime);
            if (!KeyBindings.WasPressed(GameAction.NextBridge)) return;

            stroke.NextBridge();
            Bridge = stroke.Bridge;
        }

        private bool ReadAim(CameraView view, bool pointerBlocked, float deltaTime)
        {
            input.OnlyNudges = tricks.Stage == TrickStage.Ready;
            bool isLooking = input.TickLook(false, deltaTime);
            float power = 0f;
            bool isReleased = !isLooking && input.Tick(CueBall, view, pointerBlocked, out power);
            stroke.NeverSlips = match.Has(Perk.SteadyHand);
            if (input.IsPulling) sway.Tick(stroke.NeverSlips ? 1f : Steadiness, deltaTime);
            else if (!isReleased) sway.Reset(); // a released shot goes exactly where the cue was last seen
            stroke.TipWander = sway.TipWander;

            LookDirection = input.Direction;
            AimAt(tricks.Snap(sway.Apply(input.Direction)));
            stroke.Power = isReleased ? power : input.Power01;
            return isReleased;
        }

        // --- Input from code: computer, HUD and scripts ---

        /// <summary>Aims without the mouse. The camera follows.</summary>
        public void Preview(Vector2 direction, float power01)
        {
            AimAt(direction.normalized);
            LookDirection = stroke.Direction;
            stroke.Power = power01;
        }

        /// <summary>What the player is doing, for somebody who watches from another computer.</summary>
        public AimState Aim => new AimState
        {
            CueBall = CueBall,
            Direction = stroke.Direction,
            Tip = stroke.Tip,
            Power = stroke.Power,
            RaisedBy = stroke.RaisedBy,
            Bridge = stroke.Bridge,
            Call = Call
        };

        /// <summary>Shows what a player at another computer is doing.</summary>
        public void Mirror(AimState aim)
        {
            stroke.Bridge = aim.Bridge;
            stroke.RaisedBy = aim.RaisedBy;
            AimAt(aim.Direction);
            LookDirection = stroke.Direction;
            stroke.Tip = aim.Tip;
            stroke.Power = aim.Power;

            bool isSameCall = aim.Call.PocketIndex == Call.PocketIndex && aim.Call.Safety == Call.Safety && aim.Call.PushOut == Call.PushOut;
            if (!isSameCall) SetCall(aim.Call);
        }

        /// <summary>Points the cue at a place on the table.</summary>
        public void AimAtPoint(Vector2 point)
        {
            Vector2 direction = point - CueBall;
            if (direction.magnitude < Table.Spec.BallRadius) return;
            AimAt(direction.normalized);
            LookDirection = stroke.Direction;
            input.TakeAim(stroke.Direction);
        }

        /// <summary>Sets everything up as it was for this shot, except for the power.</summary>
        public void Repeat(PlayedShot shot)
        {
            AimAt(shot.Strike.Direction);
            LookDirection = stroke.Direction;
            input.TakeAim(stroke.Direction);
            stroke.Tip = shot.Strike.TipOffset;
            JudgeStance(); // a low tip can need a steeper cue
            stroke.RaiseTo(shot.CueElevation);
        }

        public void SetCall(ShotCall call)
        {
            pocketCall.Set(call);
            Changed?.Invoke();
        }

        // Every card turns the cue to its line. An accepted one also sets everything the player would have to set.
        private void ShowTrick()
        {
            if (tricks.Current.HasValue)
            {
                SuggestedShot trick = tricks.Current.Value;
                AimAt(trick.Strike.Direction);
                LookDirection = stroke.Direction;
                input.TakeAim(stroke.Direction);
                if (tricks.Stage == TrickStage.Ready) SetUpTrick(trick);
            }
            else aimGuide.HideSuggestion();
            Changed?.Invoke();
        }

        private void SetUpTrick(SuggestedShot trick)
        {
            pocketCall.Set(new ShotCall { BallId = -1, PocketIndex = trick.PocketIndex }); // dropped if nothing has to be called
            stroke.RaiseTo(trick.Strike.Elevation);
            foreach (Bridge bridge in Enum.GetValues(typeof(Bridge)))
            {
                if (!stroke.Stance.IsAvailable(bridge)) continue;
                stroke.Bridge = bridge;
                JudgeStance();
                stroke.Tip = trick.Strike.TipOffset;
                if (stroke.Tip == trick.Strike.TipOffset && stroke.TipHolds) return; // the right hand for it
            }
        }

        /// <summary>False, and the players are told, if something is missing before a shot may be played.</summary>
        public bool MayShoot()
        {
            if (!pocketCall.IsMissing) return true;
            Refused?.Invoke(ShotRefusal.PocketNotCalled);
            return false;
        }

        // --- Result ---

        public PlayedShot ToShot()
        {
            return tricks.Play(new PlayedShot
            {
                Strike = stroke.ToStrike(speedForPower(stroke.Power)),
                Call = Call,
                Power01 = stroke.Power,
                CueElevation = stroke.Elevation
            });
        }

        public void Show()
        {
            CueStrike shown = stroke.ToStrike(0f);
            shown.TipOffset = stroke.Tip + stroke.TipWander; // where the tip really is, also if it is going to slip
            cueView.Aim(CueBall, shown, stroke.Elevation, stroke.Power);
            cueView.SetVisibility(cameraRig.CueVisibility(stroke.Elevation));

            float power = stroke.Power > 0f ? stroke.Power : Mathf.Min(PreviewPower, stroke.Stance.MaxPower);
            aimGuide.Show(match.Balls, stroke.ToStrike(speedForPower(power)), ShownAid, isLegalTarget);
            if (tricks.Current.HasValue) aimGuide.ShowSuggestion(match.Balls, tricks.Current.Value, UsesLines && match.Settings.AimAid != AimAid.Cushions);

            CueStrike strike = stroke.ToStrike(speedForPower(power));
            RisksDoubleHit = CueImpact.RisksDoubleHit(match.Balls, strike);
            DoubleHitBall = RisksDoubleHit ? AimPredictor.Predict(match.Balls, strike.Direction).BallId : -1;
        }

        private void AimAt(Vector2 direction)
        {
            stroke.Direction = direction;
            JudgeStance();
        }

        private void JudgeStance()
        {
            stroke.Judge(match.Balls, match.Settings.RealisticCue, !PlayerOptions.LeftHanded);
        }
    }
}
