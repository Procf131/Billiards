using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// A player who walks around the table to look at it: eyes that move, turn and bend down. They can lean in over
    /// the rail, but not stand in the table, in the other table or in a wall. Knows no input.
    /// </summary>
    internal sealed class Walker
    {
        // Heights above the cloth, in metres. Standing, the eyes stay just below the lamp.
        private const float Standing = 0.74f;
        private const float BentDown = 0.1f;
        private const float Speed = 1.4f;
        private const float BendSpeed = 0.9f;

        private const float LeanIn = 0.3f; // from the outer edge of the table
        private const float MaxPitch = 80f;
        private const float FirstPitch = 30f; // with the white close by, the rest of the table is still in view
        private const float FieldOfView = 52f;
        private const float SearchStep = 0.05f;
        private const float FirstStep = 0.5f; // at least this far behind the white

        // Inside the walls, and around the second table that stands in the pool room. World x and z.
        private static readonly Vector2 RoomHalfSize = new Vector2(4.35f, 2.5f);
        private static readonly Rect SecondTable = Rect.MinMaxRect(2.5f, -1.5f, 3.9f, 0.8f);

        private Vector2 position;
        private float height = Standing;
        private float yaw;
        private float pitch;

        public Vector2 Position => position;
        public float Height => height;

        public CameraPose Pose => new CameraPose
        {
            Position = TableSpace.ToWorld(position, height), Yaw = yaw, Pitch = pitch, FieldOfView = FieldOfView
        };

        private Vector2 Ahead => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        /// <summary>Takes a step back from the shot, in line with it, and looks along it.</summary>
        public void Begin(Vector2 cueBall, Vector2 aim)
        {
            height = Standing;
            position = cueBall - aim * FirstStep;
            for (float back = FirstStep; back < 2f * RoomHalfSize.x && !CanStandAt(position); back += SearchStep) position = cueBall - aim * back;
            if (!CanStandAt(position)) position = new Vector2(-RoomHalfSize.x, 0f);

            yaw = CameraPose.YawOf(cueBall - position);
            pitch = Mathf.Min(FirstPitch, Mathf.Atan2(height, (cueBall - position).magnitude) * Mathf.Rad2Deg);
        }

        /// <param name="degrees">x = to the right, y = up.</param>
        public void Turn(Vector2 degrees)
        {
            yaw = Mathf.Repeat(yaw + degrees.x, 360f);
            pitch = Mathf.Clamp(pitch - degrees.y, -MaxPitch, MaxPitch);
        }

        /// <param name="steps">x = to the right, y = forward, each -1 to 1.</param>
        public void Move(Vector2 steps, float deltaTime)
        {
            Vector2 forward = Ahead;
            var right = new Vector2(forward.y, -forward.x);
            Vector2 way = Vector2.ClampMagnitude(right * steps.x + forward * steps.y, 1f) * (Speed * deltaTime);

            // One axis after the other, so that walking against an edge slides along it.
            if (CanStandAt(position + Vector2.right * way.x)) position.x += way.x;
            if (CanStandAt(position + Vector2.up * way.y)) position.y += way.y;
        }

        /// <param name="up">1 = stand up, -1 = bend down.</param>
        public void Bend(float up, float deltaTime)
        {
            height = Mathf.Clamp(height + up * BendSpeed * deltaTime, BentDown, Standing);
        }

        /// <summary>The point on the table the player looks at, at the height of the balls. False if they look over it.</summary>
        public bool TryGetTarget(out Vector2 target)
        {
            target = default;
            if (pitch < 1f) return false;

            float distance = (height - Table.Spec.BallRadius) / Mathf.Tan(pitch * Mathf.Deg2Rad);
            target = position + Ahead * distance;
            return Mathf.Abs(target.x) < Table.Spec.HalfLength + Table.Spec.CushionDepth
                && Mathf.Abs(target.y) < Table.Spec.HalfWidth + Table.Spec.CushionDepth;
        }

        internal static bool CanStandAt(Vector2 spot)
        {
            if (Mathf.Abs(spot.x) > RoomHalfSize.x || Mathf.Abs(spot.y) > RoomHalfSize.y) return false;

            float frame = Table.Spec.CushionDepth + Table.Spec.RailWidth - LeanIn;
            bool isOverTable = Mathf.Abs(spot.x) < Table.Spec.HalfLength + frame && Mathf.Abs(spot.y) < Table.Spec.HalfWidth + frame;
            bool hasSecondTable = Table.Spec != TableSpec.Snooker; // that one needs the whole room
            return !isOverTable && !(hasSecondTable && SecondTable.Contains(spot));
        }
    }
}
