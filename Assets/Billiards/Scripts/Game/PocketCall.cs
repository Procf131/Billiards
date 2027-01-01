using Billiards.Core;

namespace Billiards.Game
{
    /// <summary>
    /// What the shooter announces for the coming shot: a pocket, if wanted also the ball for it, a safety or a push-out. Only the player sets
    /// it. Aiming never changes it, and it is gone after the shot.
    /// </summary>
    internal sealed class PocketCall
    {
        private bool needsPocket;
        private bool maySafety;
        private bool mayPushOut;

        public ShotCall Current { get; private set; } = ShotCall.None;

        /// <summary>The shot may not be played yet.</summary>
        public bool IsMissing => needsPocket && !Current.Safety && Current.PocketIndex < 0;

        public void BeginTurn(MatchSnapshot match, CallRule rule)
        {
            needsPocket = match.MustCallPocket;
            maySafety = match.Mode == GameMode.EightBall && rule != CallRule.Off && match.Phase != MatchPhase.Break;
            mayPushOut = match.PushOutAvailable;
            Current = ShotCall.None;
        }

        /// <summary>Takes over a complete call and drops the parts that are not allowed right now.</summary>
        public void Set(ShotCall call)
        {
            if (!needsPocket)
            {
                call.PocketIndex = -1;
                call.BallId = -1;
            }
            call.Safety &= maySafety;
            call.PushOut &= mayPushOut;
            Current = call;
        }

        /// <summary>Choosing the called pocket again takes the call back.</summary>
        public void TogglePocket(int pocketIndex)
        {
            ShotCall call = Current;
            call.PocketIndex = call.PocketIndex == pocketIndex ? -1 : pocketIndex;
            Set(call);
        }

        /// <summary>
        /// Only this ball counts then, for example the second one of a combination. Without it any ball of the
        /// shooter's may drop in the pocket. Choosing the called ball again takes it back.
        /// </summary>
        public void ToggleBall(int ballId)
        {
            ShotCall call = Current;
            call.BallId = call.BallId == ballId ? -1 : ballId;
            Set(call);
        }

        /// <summary>Goes round the table from the called pocket. The first step calls the suggested one.</summary>
        public void StepPocket(int step, int suggested)
        {
            int count = Table.Geometry.Pockets.Length;
            ShotCall call = Current;
            call.PocketIndex = call.PocketIndex < 0 ? suggested : (call.PocketIndex + step + count) % count;
            Set(call);
        }

        public void ToggleSafety()
        {
            ShotCall call = Current;
            call.Safety = !call.Safety;
            Set(call);
        }

        public void TogglePushOut()
        {
            ShotCall call = Current;
            call.PushOut = !call.PushOut;
            Set(call);
        }
    }
}
