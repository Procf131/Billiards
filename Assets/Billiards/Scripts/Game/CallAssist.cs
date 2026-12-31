using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The call for the coming shot. Ball and pocket follow the aim line until the shooter overrides them.
    /// </summary>
    internal sealed class CallAssist
    {
        // An object ball heading this close to a pocket is taken as an attempt to pot it.
        private const float MaxAngle = 15f;

        private bool callsBalls;
        private bool pushOutAllowed;

        // -1 = automatic.
        private int manualBall = -1;
        private int manualPocket = -1;
        private bool safety;
        private bool pushOut;

        public ShotCall Current { get; private set; } = ShotCall.None;

        public void BeginTurn(MatchSnapshot match, bool callShots)
        {
            callsBalls = callShots && match.Mode == GameMode.EightBall && match.Phase != MatchPhase.Break;
            pushOutAllowed = match.PushOutAvailable;
            safety = false;
            pushOut = false;
            ClearTarget();
            Current = ShotCall.None;
        }

        public void SetBall(int ballId)
        {
            manualBall = ballId;
        }

        public void SetPocket(int pocketIndex)
        {
            manualPocket = pocketIndex;
        }

        public void ClearTarget()
        {
            manualBall = -1;
            manualPocket = -1;
        }

        public void CyclePocket(int step)
        {
            int count = TableGeometry.Pockets.Length;
            int start = Current.PocketIndex;
            if (start < 0 && step < 0) start = count; // so that the first step back lands on the last pocket
            manualPocket = (start + step + count) % count;
        }

        public void ToggleSafety()
        {
            safety = !safety;
        }

        public void TogglePushOut()
        {
            pushOut = !pushOut;
        }

        /// <summary>
        /// Takes over a complete call. If only a flag differs from the current call, the target stays
        /// automatic, so the HUD can flip Safety on a copy without freezing ball and pocket.
        /// </summary>
        public void Override(ShotCall call)
        {
            bool sameTarget = call.BallId == Current.BallId && call.PocketIndex == Current.PocketIndex;
            bool sameFlags = call.Safety == Current.Safety && call.PushOut == Current.PushOut;
            if (!sameTarget || sameFlags)
            {
                manualBall = call.BallId;
                manualPocket = call.PocketIndex;
            }
            safety = call.Safety;
            pushOut = call.PushOut;
        }

        /// <summary>Updates Current for the present aim. Returns true if it changed.</summary>
        public bool Refresh(AimPrediction aim, TableSimulation simulation, IPoolRules rules)
        {
            ShotCall call = callsBalls ? FindTarget(aim, simulation, rules) : ShotCall.None;
            call.Safety = safety && callsBalls;
            call.PushOut = pushOut && pushOutAllowed;

            ShotCall previous = Current;
            Current = call;
            return call.BallId != previous.BallId || call.PocketIndex != previous.PocketIndex
                || call.Safety != previous.Safety || call.PushOut != previous.PushOut;
        }

        private ShotCall FindTarget(AimPrediction aim, TableSimulation simulation, IPoolRules rules)
        {
            ShotCall call = ShotCall.None;
            if (aim.Hit == AimHit.Ball && rules.IsLegalFirstContact(aim.BallId))
            {
                call.BallId = aim.BallId;
                call.PocketIndex = PocketAhead(simulation.GetBall(aim.BallId).Position, aim.ObjectDirection);
            }

            if (manualPocket >= 0) call.PocketIndex = manualPocket;
            if (call.PocketIndex < 0) call.BallId = -1; // a ball without a pocket is no call
            if (manualBall >= 0) call.BallId = manualBall;
            return call;
        }

        private static int PocketAhead(Vector2 ball, Vector2 direction)
        {
            int best = -1;
            float bestAngle = 90f;
            Pocket[] pockets = TableGeometry.Pockets;
            for (int i = 0; i < pockets.Length; i++)
            {
                Vector2 toPocket = pockets[i].Center - ball;
                float angle = Vector2.Angle(direction, toPocket);
                if (angle >= bestAngle) continue;

                // Right in front of a pocket even a large angle still goes in, so the hole itself counts too.
                float miss = toPocket.magnitude * Mathf.Sin(angle * Mathf.Deg2Rad);
                if (angle > MaxAngle && miss > pockets[i].Radius) continue;
                best = i;
                bestAngle = angle;
            }
            return best;
        }
    }
}
