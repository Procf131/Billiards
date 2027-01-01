using System;
using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>Seen from above: drags any ball with the mouse. In the sandbox the right button takes one away.</summary>
    internal sealed class TableEditor
    {
        private const float EdgeInset = 0.0005f; // rounding must not put a ball into the cushion
        private const int Nothing = -1;

        private readonly CameraRig cameraRig;
        private readonly Action<int, Vector2> onDropped;
        private readonly Action<int> onRemoved;
        private int held = Nothing;
        private Vector2 origin;
        private Vector2 grip; // from the mouse to the middle of the ball

        public TableEditor(CameraRig cameraRig, Action<int, Vector2> onDropped, Action<int> onRemoved)
        {
            this.cameraRig = cameraRig;
            this.onDropped = onDropped;
            this.onRemoved = onRemoved;
        }

        /// <summary>While this returns true the mouse belongs to a ball and must not aim or shoot.</summary>
        public bool Tick(TableSimulation table, bool pointerBlocked, bool mayRemove)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !cameraRig.IsTopDownReady)
            {
                PutBack(table);
                return false;
            }

            Vector2 pointer = cameraRig.ScreenToTable(mouse.position.ReadValue());
            if (held == Nothing) return !pointerBlocked && TryGrab(table, mouse, pointer, mayRemove);

            Vector2 spot = Table.Spec.ClampToArea(pointer + grip, BallInHand.Anywhere, EdgeInset);
            if (table.IsFree(spot, held)) table.PlaceBall(held, spot); // otherwise it waits beside the other ball
            if (!mouse.leftButton.isPressed)
            {
                int dropped = held;
                held = Nothing;
                onDropped(dropped, table.GetBall(dropped).Position);
            }
            return true;
        }

        /// <summary>For a player who is interrupted: nobody else knows yet that the ball was moving.</summary>
        public void PutBack(TableSimulation table)
        {
            if (held != Nothing) table.PlaceBall(held, origin);
            LetGo();
        }

        public void LetGo()
        {
            held = Nothing;
        }

        private bool TryGrab(TableSimulation table, Mouse mouse, Vector2 pointer, bool mayRemove)
        {
            bool takes = mouse.leftButton.wasPressedThisFrame;
            bool removes = mayRemove && mouse.rightButton.wasPressedThisFrame;
            if (!takes && !removes) return false;

            int ball = TableQueries.BallAt(table, pointer, _ => true, includeWhite: takes);
            if (ball == Nothing) return false;
            if (removes)
            {
                onRemoved(ball);
                return true;
            }
            held = ball;
            origin = table.GetBall(ball).Position;
            grip = origin - pointer;
            return true;
        }
    }
}
