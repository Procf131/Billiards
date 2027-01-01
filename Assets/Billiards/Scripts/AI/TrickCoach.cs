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
        private const float MillisecondsPerFrame = 4f;
        private const float MaxSeconds = 3f;

        private readonly GameController controller;
        private readonly MonoBehaviour host;
        private Coroutine search;

        public TrickCoach(GameController controller, MonoBehaviour host)
        {
            this.controller = controller;
            this.host = host;
        }

        public void FindTrickShot(Action<SuggestedShot> found)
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
            for (float elapsed = 0f; elapsed < MaxSeconds; elapsed += Time.deltaTime)
            {
                if (!FrameBudget.Run(work, MillisecondsPerFrame)) break;
                yield return null;
            }
            if (spotter.Found.HasValue) found(ToSuggestion(spotter.Found.Value.Shot));
        }

        private SuggestedShot ToSuggestion(ShotCandidate shot)
        {
            return new SuggestedShot
            {
                Strike = new CueStrike
                {
                    Direction = shot.Direction,
                    Speed = controller.SpeedForPower(shot.Power01),
                    TipOffset = shot.TipOffset,
                    Elevation = shot.Elevation
                },
                Power01 = shot.Power01,
                Call = shot.Call
            };
        }
    }
}
