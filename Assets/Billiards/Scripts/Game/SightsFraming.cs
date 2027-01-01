using System;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The low view: a camera that circles the cue ball. Height and distance are the player's choice and have
    /// nothing to do with the cue. Looking around turns it away from the aim for a while.
    /// </summary>
    [Serializable]
    internal sealed class SightsFraming
    {
        private const float ReturnRate = 9f; // how quickly the view swings back to the aim

        // The camera may hang over the rail or outside the table, but not inside the wood. In metres.
        private const float MinHeightOverCloth = 0.05f;
        private const float MinHeightOverRail = 0.095f;
        private const float RailTransition = 0.06f;

        [Tooltip("From the cue ball to the camera, in metres. 0.65 shows the ball at about 1/8 of the screen height.")]
        [SerializeField, Min(0.2f)] private float distance = 0.65f;
        [Tooltip("0 = bottom of the screen, 0.5 = middle.")]
        [SerializeField, Range(0.2f, 0.6f)] private float cueBallScreenHeight = 0.42f;

        [Header("Angle above the cue ball, in degrees")]
        [SerializeField, Range(2f, 85f)] private float elevation = 19f;
        [SerializeField, Range(2f, 85f)] private float minElevation = 4f;
        [SerializeField, Range(2f, 85f)] private float maxElevation = 72f;

        private float lookYaw;
        private float lookTilt;

        private float ShownElevation => Mathf.Clamp(elevation + lookTilt, minElevation, maxElevation);

        public void Tilt(float degrees)
        {
            elevation = Mathf.Clamp(elevation + degrees, minElevation, maxElevation);
        }

        /// <summary>Turns and tilts the view away from the aim. SwingBack undoes it.</summary>
        public void LookAround(Vector2 degrees)
        {
            lookYaw = Mathf.DeltaAngle(0f, lookYaw + degrees.x);
            lookTilt = Mathf.Clamp(elevation + lookTilt + degrees.y, minElevation, maxElevation) - elevation;
        }

        public void SwingBack(float deltaTime)
        {
            float left = Mathf.Exp(-ReturnRate * deltaTime);
            lookYaw *= left;
            lookTilt *= left;
        }

        /// <summary>1 = the cue is fully visible, 0 = it lies between the camera and the table and should fade.</summary>
        public float CueVisibility(float cueElevation)
        {
            float fromAbove = Mathf.InverseLerp(2f, 8f, ShownElevation - cueElevation);
            float fromTheSide = Mathf.InverseLerp(15f, 35f, Mathf.Abs(lookYaw));
            return Mathf.Max(fromAbove, fromTheSide);
        }

        /// <param name="roomHalfSize">The camera stays inside the walls.</param>
        public CameraPose Around(Vector2 cueBall, Vector2 aimDirection, float fieldOfView, Vector2 roomHalfSize)
        {
            float yaw = CameraPose.YawOf(aimDirection) + lookYaw;
            Vector3 ball = TableSpace.ToWorld(cueBall, Table.Spec.BallRadius);
            Vector3 toCamera = Quaternion.Euler(ShownElevation, yaw, 0f) * Vector3.back;
            Vector3 position = ball + toCamera * LengthInside(ball, toCamera, roomHalfSize);
            position.y = Mathf.Max(position.y, MinHeightAt(position));

            // Looking slightly over the ball puts it below the middle of the screen.
            float halfView = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            float ballBelowCentre = Mathf.Atan((1f - 2f * cueBallScreenHeight) * halfView) * Mathf.Rad2Deg;
            CameraPose pose = CameraPose.LookingAt(position, ball, fieldOfView);
            pose.Yaw = yaw;
            pose.Pitch -= ballBelowCentre;
            return pose;
        }

        private float LengthInside(Vector3 ball, Vector3 direction, Vector2 roomHalfSize)
        {
            float length = distance * PlayerOptions.SightsZoom;
            length = Mathf.Min(length, LengthToWall(ball.x, direction.x, roomHalfSize.x));
            return Mathf.Min(length, LengthToWall(ball.z, direction.z, roomHalfSize.y));
        }

        private static float LengthToWall(float from, float direction, float wall)
        {
            if (Mathf.Abs(direction) < 0.0001f) return float.PositiveInfinity;
            return (wall - from * Mathf.Sign(direction)) / Mathf.Abs(direction);
        }

        private static float MinHeightAt(Vector3 position)
        {
            float pastNose = Mathf.Max(Mathf.Abs(position.x) - Table.Spec.HalfLength, Mathf.Abs(position.z) - Table.Spec.HalfWidth);
            float overRail = Mathf.Clamp01(1f + pastNose / RailTransition);
            return Mathf.Lerp(MinHeightOverCloth, MinHeightOverRail, overRail);
        }
    }
}
