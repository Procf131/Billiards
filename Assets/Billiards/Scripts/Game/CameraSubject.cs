using UnityEngine;

namespace Billiards.Game
{
    /// <summary>What there is to look at, in table space.</summary>
    public struct CameraSubject
    {
        public Vector2 CueBall;

        /// <summary>Unit direction the shooter looks in.</summary>
        public Vector2 LookDirection;

        /// <summary>Middle of the moving balls.</summary>
        public Vector2 Action;

        /// <summary>Time that passed for the balls in this frame. Differs from real time at other game speeds.</summary>
        public float BallTime;

        /// <summary>What the walking player sees.</summary>
        internal CameraPose Walker;
    }
}
