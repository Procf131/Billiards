using System;
using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>
    /// Reads the player's call. The pocket keys start at the pocket the aim points at and then go round. The ball key
    /// goes through the balls that may be called. The right mouse button calls the pocket or ball under the mouse, or
    /// in the sights view the pocket in front of the player.
    /// </summary>
    internal sealed class CallControls
    {
        private readonly PocketCall call;
        private readonly CameraRig cameraRig;

        public CallControls(PocketCall call, CameraRig cameraRig)
        {
            this.call = call;
            this.cameraRig = cameraRig;
        }

        /// <param name="mayCall">Whether the shooter may pot this ball.</param>
        public void Tick(TableSimulation simulation, AimPrediction aim, Vector2 aimDirection, CameraView view, bool pointerBlocked, Func<int, bool> mayCall)
        {
            if (KeyBindings.WasPressed(GameAction.Safety)) call.ToggleSafety();
            if (KeyBindings.WasPressed(GameAction.PushOut)) call.TogglePushOut();

            int step = KeyBindings.PocketStep;
            if (step != 0) call.StepPocket(step, TableQueries.PocketAimedAt(simulation, aim, aimDirection));

            if (KeyBindings.WasPressed(GameAction.CallBall)) call.ToggleBall(NextBall(simulation, mayCall));

            Mouse mouse = Mouse.current;
            if (mouse == null || pointerBlocked || !mouse.rightButton.wasPressedThisFrame) return;

            int ball = view == CameraView.TopDown && cameraRig.IsTopDownReady
                ? TableQueries.BallAt(simulation, cameraRig.ScreenToTable(mouse.position.ReadValue()), mayCall)
                : -1;
            if (ball >= 0)
            {
                call.ToggleBall(ball);
                return;
            }

            int pocket = view == CameraView.Sights
                ? TableQueries.PocketAlong(simulation.GetBall(BallSet.Cue).Position, aimDirection)
                : PocketUnderMouse(mouse);
            if (pocket >= 0) call.TogglePocket(pocket);
        }

        /// <summary>After the last one comes the called ball itself, which takes the call back: any ball again.</summary>
        private int NextBall(TableSimulation simulation, Func<int, bool> mayCall)
        {
            int current = call.Current.BallId;
            for (int id = Mathf.Max(current, BallSet.Cue) + 1; id < BallSet.Count; id++)
            {
                if (simulation.GetBall(id).InPlay && mayCall(id)) return id;
            }
            return current;
        }

        private int PocketUnderMouse(Mouse mouse)
        {
            return cameraRig.IsTopDownReady ? TableQueries.PocketAt(cameraRig.ScreenToTable(mouse.position.ReadValue())) : -1;
        }
    }
}
