using System;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Backs a camera off until the whole table fits the part of the screen the HUD leaves free.</summary>
    [Serializable]
    internal sealed class TableFraming
    {
        [Tooltip("Free space around the wooden rails, in metres.")]
        [SerializeField, Min(0f)] private float margin = 0.04f;
        [Tooltip("Share of the screen height covered by the HUD.")]
        [SerializeField, Range(0f, 0.4f)] private float topBar = 0.11f;
        [SerializeField, Range(0f, 0.4f)] private float bottomBar = 0.09f;

        public CameraPose Fit(float yaw, float pitch, float fieldOfView, float aspect)
        {
            var pose = new CameraPose { Yaw = yaw, Pitch = pitch, FieldOfView = fieldOfView };
            Quaternion rotation = pose.Rotation;
            float tanVertical = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            float distance = FitDistance(rotation, tanVertical * aspect, tanVertical * (1f - topBar - bottomBar));

            // Unequal bars move the middle of the free area away from the middle of the screen.
            Vector3 shift = rotation * Vector3.up * ((topBar - bottomBar) * distance * tanVertical);
            Vector3 centre = Vector3.up * TableSpec.CushionHeight;
            pose.Position = centre - rotation * Vector3.forward * distance + shift;
            return pose;
        }

        // A corner is visible when its sideways offset is at most its depth times the tangent of half the view angle.
        private float FitDistance(Quaternion rotation, float tanSide, float tanUp)
        {
            const float border = TableSpec.CushionDepth + TableSpec.RailWidth;
            float halfLength = TableSpec.HalfLength + border + margin;
            float halfWidth = TableSpec.HalfWidth + border + margin;

            float distance = 0f;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3(i < 2 ? halfLength : -halfLength, 0f, i % 2 == 0 ? halfWidth : -halfWidth);
                float side = Mathf.Abs(Vector3.Dot(corner, rotation * Vector3.right));
                float up = Mathf.Abs(Vector3.Dot(corner, rotation * Vector3.up));
                float depth = Vector3.Dot(corner, rotation * Vector3.forward);
                distance = Mathf.Max(distance, Mathf.Max(side / tanSide, up / tanUp) - depth);
            }
            return distance;
        }
    }
}
