using System;
using System.Collections;
using System.Collections.Concurrent;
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
        private const float MaxSeconds = 1.5f;

        private readonly GameController controller;
        private readonly MonoBehaviour host;
        private Coroutine search;
        private BackgroundWork working;

        public TrickCoach(GameController controller, MonoBehaviour host)
        {
            this.controller = controller;
            this.host = host;
        }

        public void FindTrickShots(Action<SuggestedShot> found, int ball, int pocket)
        {
            if (search != null) host.StopCoroutine(search);
            working?.Stop();
            search = host.StartCoroutine(Search(found, ball, pocket));
        }

        private IEnumerator Search(Action<SuggestedShot> found, int ball, int pocket)
        {
            var balls = new BallState[BallSet.Count];
            for (int id = 0; id < balls.Length; id++) balls[id] = controller.GetBall(id);

            // The search runs on another core and hands over finished tricks through a queue made for that.
            Situation situation = ComputerPlayer.LookAt(controller, balls, false);
            var spotter = new TrickSpotter(situation, ball, pocket);
            var results = new ConcurrentQueue<TrickShot>();
            int passedOn = 0;
            working = new BackgroundWork(spotter.Search(), () =>
            {
                while (passedOn < spotter.Found.Count) results.Enqueue(spotter.Found[passedOn++]);
            });

            BackgroundWork mine = working;
            for (float elapsed = 0f; !mine.IsDone && elapsed < MaxSeconds; elapsed += Time.deltaTime)
            {
                yield return null;
                while (results.TryDequeue(out TrickShot trick)) found(ToSuggestion(situation, trick));
            }
            mine.Stop();
            while (results.TryDequeue(out TrickShot trick)) found(ToSuggestion(situation, trick));
            if (mine.Error != null) Debug.LogException(mine.Error, host);
            if (passedOn == 0 && ball >= 0) search = host.StartCoroutine(Search(found, -1, -1)); // then with any other ball
        }

        private static SuggestedShot ToSuggestion(Situation situation, TrickShot trick)
        {
            ShotCandidate shot = trick.Shot;
            return new SuggestedShot
            {
                Name = trick.Name,
                BallId = shot.Call.BallId,
                PocketIndex = shot.Call.PocketIndex,
                Stars = trick.Stars,
                Points = trick.Points,
                Strike = situation.StrikeFor(shot),
                Call = shot.Call,
                Power01 = shot.Power01,
                PowerTolerance = trick.PowerTolerance,
                AimTolerance = trick.AimTolerance
            };
        }
    }
}
