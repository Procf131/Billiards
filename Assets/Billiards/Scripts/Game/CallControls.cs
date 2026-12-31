using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>
    /// Lets the shooter change the call: Q/E pocket, F safety, P push-out, RMB on a pocket or ball.
    /// RMB anywhere else goes back to the automatic call.
    /// </summary>
    internal sealed class CallControls
    {
        private readonly CallAssist callAssist;
        private readonly CameraRig cameraRig;

        public CallControls(CallAssist callAssist, CameraRig cameraRig)
        {
            this.callAssist = callAssist;
            this.cameraRig = cameraRig;
        }

        public void Tick(TableSimulation simulation, IPoolRules rules, bool canClickTable)
        {
            if (KeyBindings.ToggleSafety) callAssist.ToggleSafety();
            if (KeyBindings.TogglePushOut) callAssist.TogglePushOut();

            int step = KeyBindings.CyclePocket;
            if (step != 0) callAssist.CyclePocket(step);

            Mouse mouse = Mouse.current;
            if (canClickTable && mouse != null && mouse.rightButton.wasPressedThisFrame)
                CallAt(cameraRig.ScreenToTable(mouse.position.ReadValue()), simulation, rules);
        }

        private void CallAt(Vector2 point, TableSimulation simulation, IPoolRules rules)
        {
            int ball = TableQueries.LegalBallAt(simulation, rules, point);
            int pocket = TableQueries.PocketAt(point);

            if (ball >= 0) callAssist.SetBall(ball);
            else if (pocket >= 0) callAssist.SetPocket(pocket);
            else callAssist.ClearTarget();
        }
    }
}
