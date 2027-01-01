using System;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Where the camera goes while the balls run, for every choice in the settings.</summary>
    [Serializable]
    internal sealed class ShotFraming
    {
        private const float FollowRate = 4f; // smooth enough that hits don't shake the picture
        private const float MinLookAhead = 0.6f; // the view never swings round when a ball comes back past the camera

        [SerializeField, Range(20f, 90f)] private float fieldOfView = 45f;

        [Header("Follow: low behind the cue ball, in metres")]
        [SerializeField, Min(0.2f)] private float followDistance = 1f;
        [SerializeField, Min(0.1f)] private float followHeight = 0.42f;

        [Header("Close: raised a little behind the start")]
        [SerializeField, Min(0.2f)] private float closeDistance = 1.15f;
        [SerializeField, Range(5f, 80f)] private float closeElevation = 27f;
        [Tooltip("The camera looks at a point this far ahead of the cue ball's start.")]
        [SerializeField, Min(0f)] private float closeLookAhead = 0.6f;

        [Header("Wide: the whole table")]
        [Tooltip("How steeply it looks down, in degrees. Steeper if the camera would end up behind a wall.")]
        [SerializeField, Range(10f, 85f)] private float widePitch = 25f;

        private CameraPose before;
        private Vector2 direction;
        private Vector2 start;
        private Vector2 cueBall;
        private Vector2 action;

        /// <summary>A shot begins. Everything is seen from the shooter's side.</summary>
        public void Begin(CameraPose pose, Vector2 cueBallStart, Vector2 aimDirection)
        {
            before = pose;
            direction = aimDirection;
            start = cueBall = action = cueBallStart;
        }

        /// <param name="centreOfAction">Middle of the moving balls.</param>
        public void Track(Vector2 cueBallPosition, Vector2 centreOfAction, float deltaTime)
        {
            float share = 1f - Mathf.Exp(-FollowRate * deltaTime);
            cueBall = Vector2.Lerp(cueBall, cueBallPosition, share);
            action = Vector2.Lerp(action, centreOfAction, share);
        }

        public CameraPose Pose(ShotCamera choice, TableFraming table, float aspect, Vector2 roomHalfSize)
        {
            switch (choice)
            {
                case ShotCamera.Stay: return before;
                case ShotCamera.Follow: return FollowPose(roomHalfSize);
                case ShotCamera.Close: return ClosePose(roomHalfSize);
                default: return WidePose(table, aspect, roomHalfSize);
            }
        }

        private CameraPose FollowPose(Vector2 roomHalfSize)
        {
            float distance = followDistance * PlayerOptions.ShotCameraDistance;
            Vector2 ground = cueBall - direction * distance;
            Vector2 toAction = action - ground;
            float ahead = Mathf.Max(MinLookAhead, Vector2.Dot(toAction, direction));
            Vector2 sideways = toAction - direction * Vector2.Dot(toAction, direction);

            Vector3 position = TableSpace.ToWorld(ground, followHeight * PlayerOptions.ShotCameraDistance);
            return LookInside(position, TableSpace.ToWorld(ground + direction * ahead + sideways), roomHalfSize);
        }

        private CameraPose ClosePose(Vector2 roomHalfSize)
        {
            float distance = closeDistance * PlayerOptions.ShotCameraDistance;
            float radians = closeElevation * Mathf.Deg2Rad;
            Vector2 ground = start - direction * (distance * Mathf.Cos(radians));
            Vector3 position = TableSpace.ToWorld(ground, distance * Mathf.Sin(radians));
            return LookInside(position, TableSpace.ToWorld(start + direction * closeLookAhead), roomHalfSize);
        }

        private CameraPose LookInside(Vector3 position, Vector3 target, Vector2 roomHalfSize)
        {
            position.x = Mathf.Clamp(position.x, -roomHalfSize.x, roomHalfSize.x);
            position.z = Mathf.Clamp(position.z, -roomHalfSize.y, roomHalfSize.y);
            return CameraPose.LookingAt(position, target, fieldOfView);
        }

        // The big table needs more distance than the room has on its long side, so the camera goes higher there.
        private CameraPose WidePose(TableFraming table, float aspect, Vector2 roomHalfSize)
        {
            float yaw = CameraPose.YawOf(direction);
            CameraPose pose = table.Fit(yaw, widePitch, fieldOfView, aspect);
            for (float pitch = widePitch + 1f; !IsInRoom(pose.Position, roomHalfSize) && pitch < 85f; pitch++)
            {
                pose = table.Fit(yaw, pitch, fieldOfView, aspect);
            }

            Vector3 closer = pose.Position * PlayerOptions.ShotCameraDistance;
            if (IsInRoom(closer, roomHalfSize)) pose.Position = closer;
            return pose;
        }

        private static bool IsInRoom(Vector3 position, Vector2 roomHalfSize)
        {
            return Mathf.Abs(position.x) <= roomHalfSize.x && Mathf.Abs(position.z) <= roomHalfSize.y;
        }
    }
}
