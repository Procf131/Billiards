using System;
using System.Collections;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Answers the game when a player has bought the trick shot help: runs a <see cref="TrickSpotter"/> on the
    /// current table over several frames. Needs a component to run on, because only those have coroutines.
    /// </summary>
    internal sealed class TrickCoach : ITrickSpotter
    {
        private const float MillisecondsPerFrame = 6f;
        private const float MaxSeconds = 1.5f;

        private readonly GameController controller;
        private readonly MonoBehaviour host;
        private Coroutine search;

        public TrickCoach(GameController controller, MonoBehaviour host)
        {
            this.controller = controller;
            this.host = host;
        }

        public void FindTrickShots(Action<SuggestedShot> found)
        {
            if (search != null) host.StopCoroutine(search);
            search = host.StartCoroutine(Search(found));
        }

        private IEnumerator Search(Action<SuggestedShot> found)
        {
            var balls = new BallState[BallSet.Count];
            for (int id = 0; id < balls.Length; id++) balls[id] = controller.GetBall(id);

            var spotter = new TrickSpotter(ComputerPlayer.LookAt(controller, balls, false));
            IEnumerator work = spotter.Search();
            bool isWorking = true;
            int reported = 0;
            for (float elapsed = 0f; isWorking && elapsed < MaxSeconds; elapsed += Time.deltaTime)
            {
                isWorking = FrameBudget.Run(work, MillisecondsPerFrame);

                // One by one as they turn up, so that the player doesn't have to wait for all of them.
                while (reported < spotter.Found.Count) found(ToSuggestion(spotter.Found[reported++]));
                yield return null;
            }
        }

        private SuggestedShot ToSuggestion(TrickShot trick)
        {
            ShotCandidate shot = trick.Shot;
            return new SuggestedShot
            {
                Name = trick.Name,
                BallId = shot.Call.BallId,
                PocketIndex = shot.Call.PocketIndex,
                Stars = trick.Stars,
                Points = trick.Points,
                Strike = new CueStrike
                {
                    Direction = shot.Direction,
                    Speed = controller.SpeedForPower(shot.Power01),
                    TipOffset = shot.TipOffset,
                    Elevation = shot.StrikeElevation
                },
                Call = shot.Call,
                Power01 = shot.Power01,
                PowerTolerance = trick.PowerTolerance,
                AimTolerance = trick.AimTolerance
            };
        }
    }
}
