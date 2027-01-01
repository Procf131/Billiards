using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>Sandbox, seen from above: drags any ball with the mouse and takes one away with the right button.</summary>
    internal sealed class TableEditor
    {
        private const float EdgeInset = 0.0005f; // rounding must not put a ball into the cushion
        private const int Nothing = -1;

        private readonly CameraRig cameraRig;
        private readonly Sandbox sandbox;
        private int held = Nothing;
        private Vector2 grip; // from the mouse to the middle of the ball

        public TableEditor(CameraRig cameraRig, Sandbox sandbox)
        {
            this.cameraRig = cameraRig;
            this.sandbox = sandbox;
        }

        /// <summary>While this returns true the mouse belongs to a ball and must not aim or shoot.</summary>
        public bool Tick(TableSimulation table, bool pointerBlocked)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !cameraRig.IsTopDownReady)
            {
                held = Nothing;
                return false;
            }

            Vector2 pointer = cameraRig.ScreenToTable(mouse.position.ReadValue());
            if (held == Nothing) return !pointerBlocked && TryGrab(table, mouse, pointer);

            Vector2 spot = Table.Spec.ClampToArea(pointer + grip, BallInHand.Anywhere, EdgeInset);
            if (table.IsFree(spot, held)) sandbox.Move(held, spot); // otherwise it waits beside the other ball
            if (!mouse.leftButton.isPressed) held = Nothing;
            return true;
        }

        private bool TryGrab(TableSimulation table, Mouse mouse, Vector2 pointer)
        {
            bool takes = mouse.leftButton.wasPressedThisFrame;
            bool removes = mouse.rightButton.wasPressedThisFrame;
            if (!takes && !removes) return false;

            int ball = TableQueries.BallAt(table, pointer, _ => true, includeWhite: takes);
            if (ball == Nothing) return false;
            if (removes)
            {
                sandbox.Toggle(ball);
                return true;
            }
            held = ball;
            grip = table.GetBall(ball).Position - pointer;
            return true;
        }
    }
}
