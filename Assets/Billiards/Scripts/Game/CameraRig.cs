using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Moves the one camera between its modes and keeps the table framed at any aspect ratio.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        private const float NearPlane = 0.05f; // in Sights the cue passes close below the camera
        private const float KickMinPower = 0.5f; // softer shots do not kick the camera at all
        private const float ClothGuideHeight = 0.003f;
        private const float ReferenceScreenHeight = 1080f;

        [SerializeField] private Camera view;

        [Header("Top-down")]
        [Tooltip("Narrow keeps balls near the edge from being seen from the side.")]
        [SerializeField, Range(5f, 60f)] private float topDownFieldOfView = 22f;
        [SerializeField] private TableFraming framing = new TableFraming();

        [Header("Sights")]
        [SerializeField, Range(20f, 90f)] private float sightsFieldOfView = 40f;
        [SerializeField] private SightsFraming sights = new SightsFraming();

        [Header("While the balls run")]
        [SerializeField] private ShotFraming shots = new ShotFraming();
        [Tooltip("Where the camera may be, as half of the room's length and width, in metres.")]
        [SerializeField] private Vector2 roomHalfSize = new Vector2(4.4f, 2.55f);

        [Header("Main menu")]
        [SerializeField] private MenuFraming menu = new MenuFraming();

        [Header("Transitions, in seconds")]
        [SerializeField, Min(0.01f)] private float switchDuration = 0.35f;
        [Tooltip("Rising to watch the shot and coming back down behind the cue ball.")]
        [SerializeField, Min(0.01f)] private float liftDuration = 0.7f;

        [Header("Kick on hard shots")]
        [Tooltip("Camera shift at full power, in metres. 0 turns it off.")]
        [SerializeField, Min(0f)] private float kickStrength = 0.012f;
        [SerializeField, Min(1f)] private float kickDamping = 12f;

        [Header("Room")]
        [Tooltip("Lamp and ceiling: anything that blocks the view of a camera above it.")]
        [SerializeField] private GameObject[] hiddenFromTopDown = new GameObject[0];
        [Tooltip("They are switched off while the camera is above this height, in metres. Just below the lamp.")]
        [SerializeField, Min(0f)] private float hideAboveHeight = 0.75f;

        private CameraMode mode = CameraMode.Menu;
        private CameraPose current;
        private CameraPose blendStart;
        private float blend = 1f;
        private float blendDuration = 1f;
        private Vector2 kick;
        private bool roomHidden;

        private CameraPose TopDownPose => framing.Fit(0f, 90f, topDownFieldOfView, view.aspect);
        private Vector3 Forward => view.transform.rotation * Vector3.forward;

        /// <summary>True once the camera hangs still above the table, so screen points can be mapped to it.</summary>
        public bool IsTopDownReady => mode == CameraMode.TopDown && blend >= 1f;

        /// <summary>How quickly the camera moves between two places. 1 = normal.</summary>
        public float Pace { get; set; } = 1f;

        /// <summary>Behind the cue ball, or on the way there.</summary>
        public bool IsLow => mode == CameraMode.Sights;

        /// <summary>For pictures that always face the viewer.</summary>
        public Quaternion Rotation => view.transform.rotation;

        /// <summary>1 when looking straight down, 0 in all lower views, in between only while blending.</summary>
        public float FromAbove => Mathf.InverseLerp(0.9f, 1f, -Forward.y);

        /// <summary>
        /// Height for lines and rings. In the low view they lie on the cloth. From above they sit at the height
        /// of the ball centres: with perspective, a ghost ring on the cloth would look shifted against the
        /// ball it touches.
        /// </summary>
        public float GuideHeight => Mathf.Lerp(ClothGuideHeight, Table.Spec.BallRadius, FromAbove);

        /// <summary>How much of the cue to show, 0..1. It fades when it would cover the picture.</summary>
        public float CueVisibility(float cueElevation)
        {
            return mode == CameraMode.Sights ? sights.CueVisibility(cueElevation) : 1f;
        }

        public void Tick(CameraMode newMode, CameraSubject subject, float deltaTime)
        {
            if (newMode != mode) StartBlend(newMode, subject);
            if (mode == CameraMode.Watch) shots.Track(subject.CueBall, subject.Action, subject.BallTime);

            kick *= Mathf.Exp(-kickDamping * deltaTime);
            blend = Mathf.MoveTowards(blend, 1f, deltaTime * Pace / blendDuration);
            current = TargetPose(subject);
            if (blend < 1f) current = CameraPose.Lerp(blendStart, current, Mathf.SmoothStep(0f, 1f, blend));
            Apply(current);
            HideRoomFromAbove();
        }

        public void Kick(Vector2 direction, float power01)
        {
            kick = direction * (kickStrength * Mathf.InverseLerp(KickMinPower, 1f, power01));
        }

        /// <summary>Changes the height of the low view for good.</summary>
        public void TiltSights(float degrees)
        {
            if (mode == CameraMode.Sights) sights.Tilt(degrees); // not blindly while peeking from above
        }

        /// <summary>Turns the low view away from the aim, for looking only.</summary>
        public void LookAround(Vector2 degrees)
        {
            if (mode == CameraMode.Sights) sights.LookAround(degrees);
        }

        /// <summary>Lets the low view swing back to the aim.</summary>
        public void StopLooking(float deltaTime)
        {
            sights.SwingBack(deltaTime);
        }

        /// <summary>
        /// Table point under a screen point in top-down view, at the height of the ball centres. Using the
        /// cloth instead would shift the result sideways near the edges of the screen.
        /// </summary>
        public Vector2 ScreenToTable(Vector2 screenPoint)
        {
            Ray ray = view.ScreenPointToRay(screenPoint);
            float distance = (Table.Spec.BallRadius - ray.origin.y) / ray.direction.y;
            return TableSpace.ToTable(ray.GetPoint(distance));
        }

        /// <summary>World width at a point that covers this many pixels on a 1080p screen.</summary>
        public float GuideWidth(Vector3 point, float pixels)
        {
            float depth = Mathf.Max(NearPlane, Vector3.Dot(point - view.transform.position, Forward));
            float visibleHeight = 2f * depth * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return visibleHeight * pixels / ReferenceScreenHeight;
        }

        /// <summary>
        /// How far a guide line that starts under a ball stays hidden behind it, or would show beside its lower
        /// half: the distance to the point on the cloth that the camera sees right behind the ball's centre.
        /// </summary>
        public float HiddenLength(Vector2 ball, Vector2 direction)
        {
            Vector3 centre = TableSpace.ToWorld(ball, Table.Spec.BallRadius);
            Vector3 eye = view.transform.position;
            float toGuides = (eye.y - GuideHeight) / (eye.y - centre.y);
            Vector2 behind = TableSpace.ToTable(eye + (centre - eye) * toGuides);
            return Mathf.Max(0f, Vector2.Dot(behind - ball, direction));
        }

        /// <summary>For the scene builder: frames the table in edit mode.</summary>
        public void FrameTopDown()
        {
            Apply(TopDownPose);
        }

        private void StartBlend(CameraMode newMode, CameraSubject subject)
        {
            bool involvesTopDown = mode == CameraMode.TopDown || newMode == CameraMode.TopDown;
            blendDuration = involvesTopDown ? switchDuration : liftDuration;
            blendStart = current;
            blend = 0f;
            mode = newMode;
            if (mode == CameraMode.Watch) shots.Begin(current, subject.CueBall, subject.LookDirection);
        }

        private CameraPose TargetPose(CameraSubject subject)
        {
            switch (mode)
            {
                case CameraMode.Sights:
                    return sights.Around(subject.CueBall, subject.LookDirection, sightsFieldOfView, roomHalfSize);
                case CameraMode.Watch:
                    ShotCamera choice = PlayerOptions.ShotCamera;
                    return choice == ShotCamera.Above ? TopDownPose : shots.Pose(choice, framing, view.aspect, roomHalfSize);
                case CameraMode.Menu:
                    return menu.At(Time.unscaledTime);
                case CameraMode.Walk:
                    return subject.Walker;
                default:
                    return TopDownPose;
            }
        }

        private void Apply(CameraPose pose)
        {
            view.nearClipPlane = NearPlane;
            view.fieldOfView = pose.FieldOfView;
            view.transform.SetPositionAndRotation(pose.Position + TableSpace.ToWorld(kick), pose.Rotation);
        }

        private void HideRoomFromAbove()
        {
            bool hide = current.Position.y > hideAboveHeight;
            if (hide == roomHidden) return;

            roomHidden = hide;
            foreach (GameObject item in hiddenFromTopDown) item.SetActive(!hide);
        }
    }
}
