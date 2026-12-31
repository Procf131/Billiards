using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>
    /// Reads the player's call. The pocket keys start at the pocket the aim points at and then go round. The
    /// right mouse button calls the pocket under the mouse, or in the sights view the one in front of the player.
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

        public void Tick(TableSimulation simulation, AimPrediction aim, Vector2 aimDirection, CameraView view, bool pointerBlocked)
        {
            if (KeyBindings.WasPressed(GameAction.Safety)) call.ToggleSafety();
            if (KeyBindings.WasPressed(GameAction.PushOut)) call.TogglePushOut();

            int step = KeyBindings.PocketStep;
            if (step != 0) call.StepPocket(step, TableQueries.PocketAimedAt(simulation, aim, aimDirection));

            Mouse mouse = Mouse.current;
            if (mouse == null || pointerBlocked || !mouse.rightButton.wasPressedThisFrame) return;

            int pocket = view == CameraView.Sights
                ? TableQueries.PocketAlong(simulation.GetBall(BallSet.Cue).Position, aimDirection)
                : PocketUnderMouse(mouse);
            if (pocket >= 0) call.TogglePocket(pocket);
        }

        private int PocketUnderMouse(Mouse mouse)
        {
            return cameraRig.IsTopDownReady ? TableQueries.PocketAt(cameraRig.ScreenToTable(mouse.position.ReadValue())) : -1;
        }
    }
}
