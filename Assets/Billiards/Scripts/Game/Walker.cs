using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// A player who walks around the table to look at it: eyes that move, turn and bend down. Who bends down leans
    /// forward, and then in over the table. Nobody stands in the table, in the other table or in a wall. Knows no input.
    /// </summary>
    internal sealed class Walker
    {
        private const float BentDown = 0.1f; // eyes above the cloth, in metres; standing is PlayerOptions.EyeHeight
        private const float Speed = 1.4f;
        private const float BendSpeed = 0.9f;

        private const float MostLean = 0.34f; // forward, when bent down all the way
        private const float Body = 0.1f; // the eyes of somebody who stands at the table are this far from its edge
        private const float MaxPitch = 80f;
        private const float FirstPitch = 16f; // ahead and a little down, as people walk
        private const float FieldOfView = 60f; // a narrow one makes the room small and the player a giant
        private const float SearchStep = 0.05f;
        private const float LooksAtWhite = 30f; // degrees beside it
        private const float FirstStep = 0.5f; // at least this far behind the white

        // Inside the walls, and around the second table that stands in the pool room. World x and z.
        private static readonly Vector2 RoomHalfSize = new Vector2(4.35f, 2.5f);
        private static readonly Rect SecondTable = Rect.MinMaxRect(2.5f, -1.5f, 3.9f, 0.8f);

        private Vector2 position;
        private float standing = 0.5f;
        private float bent; // 0 = upright, 1 = all the way down
        private float yaw;
        private Vector2 firstPosition;
        private float firstYaw;
        private float pitch;

        public Vector2 Position => position;
        public float Height => Mathf.Lerp(standing, BentDown, bent);

        private float Lean => MostLean * bent;

        public CameraPose Pose => new CameraPose
        {
            Position = TableSpace.ToWorld(position, Height), Yaw = yaw, Pitch = pitch, FieldOfView = FieldOfView
        };

        /// <summary>Direction on the table the player looks in.</summary>
        public Vector2 Facing => Ahead;

        /// <summary>The player has hardly moved or turned since Begin.</summary>
        public bool IsWhereItBegan => Vector2.Distance(position, firstPosition) < 0.05f && Mathf.Abs(Mathf.DeltaAngle(yaw, firstYaw)) < 4f;

        /// <summary>
        /// How the cue lies when the player goes down to the white from here: along the eyes. Who looks somewhere else goes
        /// straight to it. Either way nobody finds themselves on another side of the table.
        /// </summary>
        public Vector2 AimAt(Vector2 cueBall)
        {
            Vector2 toWhite = (cueBall - position).normalized;
            return Vector2.Angle(toWhite, Ahead) < LooksAtWhite ? Ahead : toWhite;
        }

        private Vector2 Ahead => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        /// <summary>Takes a step back from the shot, in line with it, and looks along it.</summary>
        public void Begin(Vector2 cueBall, Vector2 aim, float eyeHeight)
        {
            standing = eyeHeight;
            bent = 0f;
            position = cueBall - aim * FirstStep;
            for (float back = FirstStep; back < 2f * RoomHalfSize.x && !CanStandAt(position); back += SearchStep) position = cueBall - aim * back;
            if (!CanStandAt(position)) position = new Vector2(-RoomHalfSize.x, 0f);

            yaw = CameraPose.YawOf(cueBall - position);
            firstPosition = position;
            firstYaw = yaw;
            pitch = Mathf.Min(FirstPitch, Mathf.Atan2(Height, (cueBall - position).magnitude) * Mathf.Rad2Deg);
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
            float before = Lean;
            bent = Mathf.Clamp01(bent - up * BendSpeed * deltaTime / (standing - BentDown));
            Vector2 leant = position + Ahead * (Lean - before);
            if (CanStandAt(leant)) position = leant;
            LeaveTable(); // who stands up can't stay over it
        }

        /// <summary>The point on the table the player looks at, at the height of the balls. False if they look over it.</summary>
        public bool TryGetTarget(out Vector2 target)
        {
            target = default;
            if (pitch < 1f) return false;

            float distance = (Height - Table.Spec.BallRadius) / Mathf.Tan(pitch * Mathf.Deg2Rad);
            target = position + Ahead * distance;
            return Mathf.Abs(target.x) < Table.Spec.HalfLength + Table.Spec.CushionDepth
                && Mathf.Abs(target.y) < Table.Spec.HalfWidth + Table.Spec.CushionDepth;
        }

        private void LeaveTable()
        {
            Vector2 half = TableHalf(Lean);
            var inside = new Vector2(half.x - Mathf.Abs(position.x), half.y - Mathf.Abs(position.y));
            if (inside.x <= 0f || inside.y <= 0f) return;
            if (inside.x < inside.y) position.x = Mathf.Sign(position.x) * (half.x + 0.001f);
            else position.y = Mathf.Sign(position.y) * (half.y + 0.001f);
        }

        private bool CanStandAt(Vector2 spot) => CanStandAt(spot, Lean);

        /// <summary>The part of the floor plan that belongs to the table, as half of its length and width.</summary>
        private static Vector2 TableHalf(float lean)
        {
            float frame = Table.Spec.CushionDepth + Table.Spec.RailWidth + Body - lean;
            return new Vector2(Table.Spec.HalfLength + frame, Table.Spec.HalfWidth + frame);
        }

        internal static bool CanStandAt(Vector2 spot, float lean)
        {
            if (Mathf.Abs(spot.x) > RoomHalfSize.x || Mathf.Abs(spot.y) > RoomHalfSize.y) return false;

            Vector2 table = TableHalf(lean);
            bool isOverTable = Mathf.Abs(spot.x) < table.x && Mathf.Abs(spot.y) < table.y;
            bool hasSecondTable = Table.Spec != TableSpec.Snooker; // that one needs the whole room
            return !isOverTable && !(hasSecondTable && SecondTable.Contains(spot));
        }
    }
}
