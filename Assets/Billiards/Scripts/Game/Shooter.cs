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
        private readonly CueView cueView;
        private readonly AimGuide aimGuide;
        private readonly CallControls callControls;
        private readonly Func<float, float> speedForPower;
        private readonly Func<int, bool> isLegalTarget;
        private readonly PocketCall pocketCall = new PocketCall();
        private readonly StrokeSetup stroke = new StrokeSetup();
        private readonly CueSway sway = new CueSway();

        // Each player decides for their own turns.
        private readonly bool[] linesHidden = new bool[2];
        private readonly Bridge[] bridges = { Bridge.Open, Bridge.Open };

        private MatchSession match;

        public Shooter(ShotInput input, CameraRig cameraRig, CueView cueView, AimGuide aimGuide, Func<float, float> speedForPower)
        {
            this.input = input;
            this.cueView = cueView;
            this.aimGuide = aimGuide;
            this.speedForPower = speedForPower;
            callControls = new CallControls(pocketCall, cameraRig);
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

        /// <summary>A shot somebody recommends, or null.</summary>
        public SuggestedShot? Suggestion { get; private set; }

        /// <summary>0 = this tip position is safe, 1 = the tip will slip, in between it depends on the moment of release.</summary>
        public float MiscueRisk
        {
            get
            {
                if (!match.Settings.RealisticCue || match.Has(Perk.SteadyHand)) return 0f;
                float wander = Mathf.Max(0.001f, CueSway.WanderOf(stroke.Stance.Steadiness));
                return Mathf.InverseLerp(1f - wander, 1f + wander, stroke.Tip.magnitude);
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
                bridges[Player] = value;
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

        private AimAid ShownAid
        {
            get
            {
                if (!LinesVisible) return AimAid.Off;
                return match.Has(Perk.LongLines) ? AimAid.Long : match.Settings.AimAid;
            }
        }

        // --- Turn ---

        public void BeginTurn(MatchSession session)
        {
            match = session;
            pocketCall.BeginTurn(match.Snapshot, match.Settings.Calls);
            stroke.Reset();
            stroke.Bridge = bridges[Player];
        }

        public void BeginAiming()
        {
            AimAt(TableQueries.DirectionToNearestLegalBall(match.Balls, match.Rules));
            LookDirection = stroke.Direction;
            input.BeginAiming(stroke.Direction);
        }

        /// <summary>Puts cue and lines away. The call stays, because the pocket is marked until the shot is over.</summary>
        public void Stop()
        {
            stroke.Power = 0f;
            stroke.TipWander = Vector2.zero;
            sway.Reset();
            input.StopCharging();
            Suggestion = null;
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
            if (!input.IsCharging) ReadCall(view, pointerBlocked); // while charging, RMB cancels instead
            ReadCueKeys(deltaTime);
            if (!pocketCall.IsMissing || !input.IsStartingShot(pointerBlocked)) return ReadAim(view, pointerBlocked, deltaTime);

            Refused?.Invoke(ShotRefusal.PocketNotCalled);
            return false;
        }

        private void ReadCall(CameraView view, bool pointerBlocked)
        {
            ShotCall before = Call;
            AimPrediction aim = AimPredictor.Predict(match.Balls, stroke.Direction);
            callControls.Tick(match.Balls, aim, stroke.Direction, view, pointerBlocked);

            bool changed = Call.PocketIndex != before.PocketIndex || Call.Safety != before.Safety || Call.PushOut != before.PushOut;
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
            bool isReleased = input.Tick(CueBall, view, pointerBlocked, out float power);
            stroke.NeverSlips = match.Has(Perk.SteadyHand);
            if (input.IsPulling) sway.Tick(stroke.NeverSlips ? 1f : stroke.Stance.Steadiness, deltaTime);
            else if (!isReleased) sway.Reset(); // a released shot goes exactly where the cue was last seen
            stroke.TipWander = sway.TipWander;

            LookDirection = input.Direction;
            AimAt(sway.Apply(input.Direction));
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

        public void SetCall(ShotCall call)
        {
            pocketCall.Set(call);
            Changed?.Invoke();
        }

        /// <summary>Shows a recommended shot next to the player's own lines, and calls its pocket if a call is needed.</summary>
        public void Suggest(SuggestedShot shot)
        {
            Suggestion = shot;
            if (pocketCall.IsMissing) pocketCall.Set(new ShotCall { PocketIndex = shot.PocketIndex }); // can still be changed
            Changed?.Invoke();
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
            return new PlayedShot
            {
                Strike = stroke.ToStrike(speedForPower(stroke.Power)),
                Call = Call,
                Power01 = stroke.Power,
                CueElevation = stroke.Elevation
            };
        }

        public void Show()
        {
            cueView.Aim(CueBall, stroke.ToStrike(0f), stroke.Elevation, stroke.Power);

            float power = stroke.Power > 0f ? stroke.Power : Mathf.Min(PreviewPower, stroke.Stance.MaxPower);
            aimGuide.Show(match.Balls, stroke.ToStrike(speedForPower(power)), ShownAid, isLegalTarget);
            if (Suggestion.HasValue) aimGuide.ShowSuggestion(match.Balls, Suggestion.Value.Strike);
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
