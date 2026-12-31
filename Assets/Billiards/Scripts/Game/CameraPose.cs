using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Everything that differs between two camera views. Yaw and pitch are kept apart instead of a rotation:
    /// blending rotations directly would roll the horizon on the way from top-down to the low view.
    /// </summary>
    internal struct CameraPose
    {
        public Vector3 Position;
        public float Yaw;
        public float Pitch;
        public float FieldOfView;

        public Quaternion Rotation => Quaternion.Euler(Pitch, Yaw, 0f);

        public static CameraPose Lerp(CameraPose a, CameraPose b, float t)
        {
            return new CameraPose
            {
                Position = Vector3.Lerp(a.Position, b.Position, t),
                Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t),
                Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t),
                FieldOfView = Mathf.Lerp(a.FieldOfView, b.FieldOfView, t)
            };
        }

        /// <summary>Yaw that looks along a direction on the table.</summary>
        public static float YawOf(Vector2 direction)
        {
            return Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        }
    }
}
