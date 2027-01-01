using System;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The view behind the main menu: low over the table, swaying slowly. It looks past the left side of the
    /// table, because the menu panel covers the left third of the screen.
    /// </summary>
    [Serializable]
    internal sealed class MenuFraming
    {
        [SerializeField] private Vector3 lookAt = new Vector3(0.1f, 0f, 0.28f);
        [SerializeField, Min(0.2f)] private float distance = 1.5f;
        [SerializeField, Range(5f, 80f)] private float elevation = 21f;
        [Tooltip("Compass direction the camera looks in. 90 = along the table from the head end.")]
        [SerializeField, Range(0f, 360f)] private float heading = 62f;
        [SerializeField, Range(20f, 90f)] private float fieldOfView = 40f;

        [Header("Sway")]
        [SerializeField, Range(0f, 30f)] private float swayDegrees = 7f;
        [SerializeField, Min(1f)] private float swaySeconds = 40f;

        public CameraPose At(float time)
        {
            // Further away from a bigger table, but not in proportion: the camera has to stay below the lamp.
            float scale = Mathf.Sqrt(Table.Spec.HalfLength / TableSpec.Pool.HalfLength);
            float sway = swayDegrees * Mathf.Sin(time * 2f * Mathf.PI / swaySeconds);
            var pose = new CameraPose { Yaw = heading + sway, Pitch = elevation, FieldOfView = fieldOfView };
            pose.Position = lookAt * scale + pose.Rotation * Vector3.back * (distance * scale);
            return pose;
        }
    }
}
