using System;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Camera behind the cue ball, just above the cue. Tilting swings it up around the ball, which keeps
    /// its place on the screen.
    /// </summary>
    [Serializable]
    internal sealed class SightsFraming
    {
        [Tooltip("From the cue ball to the camera, in metres. 0.65 shows the ball at about 1/8 of the screen height.")]
        [SerializeField, Min(0.2f)] private float distance = 0.65f;
        [Tooltip("0 = bottom of the screen, 0.5 = middle.")]
        [SerializeField, Range(0.2f, 0.6f)] private float cueBallScreenHeight = 0.42f;

        [Header("Angle above the cue ball, in degrees")]
        [SerializeField, Range(8f, 70f)] private float elevation = 19f;
        [Tooltip("How far the camera stays above the cue when the butt has to come up.")]
        [SerializeField, Range(4f, 30f)] private float aboveCue = 9f;
        [SerializeField, Range(8f, 70f)] private float minElevation = 12f;
        [SerializeField, Range(8f, 70f)] private float maxElevation = 50f;

        public void Tilt(float degrees)
        {
            elevation = Mathf.Clamp(elevation + degrees, minElevation, maxElevation);
        }

        public CameraPose Behind(Vector2 cueBall, Vector2 aimDirection, float cueElevation, float fieldOfView)
        {
            float angle = Mathf.Max(elevation, cueElevation + aboveCue);
            float yaw = CameraPose.YawOf(aimDirection);
            Vector3 toCamera = Quaternion.Euler(angle, yaw, 0f) * Vector3.back;

            // Looking slightly over the ball puts it below the middle of the screen.
            float halfView = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            float ballBelowCentre = Mathf.Atan((1f - 2f * cueBallScreenHeight) * halfView) * Mathf.Rad2Deg;
            return new CameraPose
            {
                Position = TableSpace.ToWorld(cueBall, Table.Spec.BallRadius) + toCamera * distance,
                Yaw = yaw,
                Pitch = angle - ballBelowCentre,
                FieldOfView = fieldOfView
            };
        }
    }
}
