using Billiards.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>
    /// Turns the mouse into aim and power. Holding LMB locks the aim, pulling back builds power,
    /// releasing shoots, RMB or Escape cancels.
    /// </summary>
    public sealed class ShotInput : MonoBehaviour
    {
        // Locking moves the cursor to the middle of the window, which can arrive as one huge mouse movement.
        private const int FramesIgnoredAfterLock = 2;
        private const float MetresPerPixel = 0.0009f;

        [SerializeField] private CameraRig cameraRig;

        [Header("Power")]
        [Tooltip("Pull distance for full power, as a share of the screen height.")]
        [SerializeField, Range(0.05f, 1f)] private float fullPowerPull = 0.28f;
        [Tooltip("Releasing below this power cancels the shot.")]
        [SerializeField, Range(0f, 0.5f)] private float cancelBelow = 0.03f;

        [Header("Aim")]
        [Tooltip("Aim speed while Shift is held.")]
        [SerializeField, Range(0.01f, 1f)] private float fineAimScale = 0.1f;
        [Tooltip("Top-down: mouse travel in screen heights after which the cue has mostly caught up with the mouse.")]
        [SerializeField, Range(0.01f, 1f)] private float catchUpTravel = 0.1f;
        [Tooltip("Sights: degrees per mouse count.")]
        [SerializeField, Range(0.005f, 0.5f)] private float sightsSensitivity = 0.06f;

        [Header("Looking around")]
        [Tooltip("Change of the camera distance per step of the mouse wheel.")]
        [SerializeField, Range(0.02f, 0.5f)] private float zoomStep = 0.1f;

        [Header("Spin")]
        [Tooltip("Spin change while a key is held, in tip offsets per second.")]
        [SerializeField, Min(0f)] private float spinSpeed = 1.2f;

        private const float HeadTurnScale = 1.5f; // looking around may be quicker than aiming

        private readonly AimSteering steering = new AimSteering();
        private Vector2 lastPointer;
        private Vector2 pressPoint;
        private float pull;
        private bool charging;
        private int cancelFrame = -1;
        private int lockFrame = -1;

        public Vector2 Direction => steering.Direction;

        /// <summary>0 when not charging a shot.</summary>
        public float Power01 => charging ? Mathf.Clamp01(pull / fullPowerPull) : 0f;

        /// <summary>
        /// Stays true for the rest of the frame in which Escape cancelled the shot, so that the HUD does
        /// not also open the pause menu for the same key press.
        /// </summary>
        public bool IsCharging => charging || cancelFrame == Time.frameCount;

        /// <summary>
        /// Top view: the mouse only nudges the cue and doesn't pull it over to where it points. For an aim that
        /// was set up by something else and should not be lost with the first movement.
        /// </summary>
        public bool OnlyNudges { get; set; }

        /// <summary>LMB is held and a shot is being built up.</summary>
        public bool IsPulling => charging;

        public void BeginAiming(Vector2 startDirection)
        {
            StopCharging();
            steering.Begin(startDirection);
        }

        /// <summary>Takes over an aim that didn't come from the mouse, and keeps it until the mouse moves.</summary>
        public void TakeAim(Vector2 direction)
        {
            StopCharging();
            steering.Begin(direction);
            steering.LoseMouse();
        }

        /// <summary>Steps of the mouse wheel in this frame: -1, 0 or +1.</summary>
        public int WheelStep => Mouse.current == null ? 0 : System.Math.Sign(Mouse.current.scroll.ReadValue().y);

        /// <summary>Degrees the mouse turned the head in this frame: x = right, y = up. The cursor has to be locked.</summary>
        public Vector2 HeadTurn => Mouse.current == null ? Vector2.zero : DegreesMoved(Mouse.current) * HeadTurnScale;

        /// <summary>True on the frame the player starts a shot. The caller can refuse by not calling Tick.</summary>
        public bool IsStartingShot(bool pointerBlocked)
        {
            return !charging && !pointerBlocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        }

        /// <summary>Holding the left mouse button while the balls run.</summary>
        public bool IsHurrying(bool pointerBlocked)
        {
            return !pointerBlocked && Mouse.current != null && Mouse.current.leftButton.isPressed;
        }

        /// <summary>
        /// Free look and zoom in the low view. Call it before Tick; while it returns true the mouse belongs to
        /// the camera and must not aim.
        /// </summary>
        /// <param name="rightButtonLooks">Where nothing else uses the right mouse button.</param>
        public bool TickLook(bool rightButtonLooks, float deltaTime)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;

            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f && cameraRig.IsLow) PlayerOptions.SightsZoom -= Mathf.Sign(wheel) * zoomStep;

            bool isLooking = !charging && (KeyBindings.IsHeld(GameAction.Look) || (rightButtonLooks && mouse.rightButton.isPressed));
            if (isLooking)
            {
                Vector2 degrees = DegreesMoved(mouse);
                cameraRig.LookAround(new Vector2(degrees.x, -degrees.y));
                steering.LoseMouse();
            }
            else cameraRig.StopLooking(deltaTime);
            return isLooking;
        }

        /// <summary>Right mouse button while no shot is being charged.</summary>
        public bool IsCancelling(bool pointerBlocked)
        {
            return !charging && !pointerBlocked && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        }

        /// <summary>Returns true on the frame a shot is released, with its power.</summary>
        public bool Tick(Vector2 cueBall, CameraView view, bool pointerBlocked, out float shotPower)
        {
            shotPower = 0f;
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            if (charging) return TickCharge(mouse, view, out shotPower);

            if (pointerBlocked)
            {
                steering.LoseMouse();
                return false;
            }

            if (view == CameraView.Sights) SteerInSights(DegreesMoved(mouse));
            else if (cameraRig.IsTopDownReady) SteerFromAbove(cueBall, mouse.position.ReadValue());

            if (mouse.leftButton.wasPressedThisFrame) StartCharging(mouse.position.ReadValue());
            return false;
        }

        public Vector2 NudgeSpin(Vector2 spin, float deltaTime)
        {
            if (KeyBindings.IsHeld(GameAction.NoSpin)) return Vector2.zero;
            return spin + KeyBindings.SpinNudge * (spinSpeed * deltaTime);
        }

        public void StopCharging()
        {
            charging = false;
            pull = 0f;
            steering.LoseMouse();
        }

        /// <summary>How far the mouse pushes something across the table in the low view, in metres.</summary>
        public Vector2 PushOnTable(Vector2 forward)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || Time.frameCount <= lockFrame + FramesIgnoredAfterLock) return Vector2.zero;

            Vector2 moved = mouse.delta.ReadValue() * (MetresPerPixel * PlayerOptions.Sensitivity);
            return new Vector2(forward.y, -forward.x) * moved.x + forward * moved.y;
        }

        public void SetCursorLocked(bool locked)
        {
            CursorLockMode mode = locked && Application.isFocused ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState == mode) return;

            Cursor.lockState = mode;
            lockFrame = Time.frameCount;
        }

        // Losing focus releases the mouse button, which would otherwise fire the shot.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) StopCharging();
        }

        private void OnDisable()
        {
            SetCursorLocked(false);
        }

        private void SteerFromAbove(Vector2 cueBall, Vector2 pointer)
        {
            float travel = Vector2.Distance(pointer, lastPointer) / Screen.height;
            lastPointer = pointer;

            Vector2 toMouse = cameraRig.ScreenToTable(pointer) - cueBall;
            if (toMouse.magnitude < Table.Spec.BallRadius) return; // the direction would be erratic

            if (KeyBindings.IsHeld(GameAction.FineAim)) steering.FollowMouse(toMouse, fineAimScale, 0f);
            else steering.FollowMouse(toMouse, 1f, OnlyNudges ? 0f : 1f - Mathf.Exp(-travel / catchUpTravel));
        }

        private void SteerInSights(Vector2 degrees)
        {
            float scale = KeyBindings.IsHeld(GameAction.FineAim) ? fineAimScale : 1f;
            steering.Turn(-degrees.x * scale);
            cameraRig.TiltSights(-degrees.y);
        }

        private Vector2 DegreesMoved(Mouse mouse)
        {
            if (Time.frameCount <= lockFrame + FramesIgnoredAfterLock) return Vector2.zero;
            return mouse.delta.ReadValue() * (sightsSensitivity * PlayerOptions.Sensitivity);
        }

        private void StartCharging(Vector2 pointer)
        {
            charging = true;
            pull = 0f;
            pressPoint = pointer;
        }

        private bool TickCharge(Mouse mouse, CameraView view, out float shotPower)
        {
            shotPower = 0f;
            if (KeyBindings.CancelShot || mouse.rightButton.wasPressedThisFrame)
            {
                cancelFrame = Time.frameCount;
                StopCharging();
                return false;
            }

            pull = view == CameraView.Sights ? PullWithLockedCursor(mouse) : PullAlongShotLine(mouse);
            if (mouse.leftButton.isPressed) return false;

            shotPower = Power01;
            StopCharging();
            return shotPower > cancelBelow;
        }

        // Clamped every frame, so pushing forward again reduces the power at once.
        private float PullWithLockedCursor(Mouse mouse)
        {
            return Mathf.Clamp(pull - mouse.delta.ReadValue().y / Screen.height, 0f, fullPowerPull);
        }

        // Looking straight down, a direction on the table is also a direction on the screen.
        private float PullAlongShotLine(Mouse mouse)
        {
            return Vector2.Dot(pressPoint - mouse.position.ReadValue(), Direction) / Screen.height;
        }
    }
}
