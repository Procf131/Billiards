using System;
using System.Collections;
using System.Diagnostics;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Plays player 2 through the same public calls a human's input ends up in. One endless loop looks at the
    /// table every frame and takes a turn when it is the computer's. A turn that gets interrupted just ends;
    /// the loop then starts over from whatever the table looks like, so nothing can leave the match stuck.
    /// </summary>
    public sealed class ComputerPlayer : MonoBehaviour
    {
        [SerializeField] private GameController controller;
        [SerializeField] private ComputerDifficulty difficulty = ComputerDifficulty.Default;
        [Tooltip("Same seed = same series of mistakes. 0 = different every game.")]
        [SerializeField] private int mistakeSeed;

        [Header("Thinking")]
        [SerializeField] private float thinkMillisecondsPerFrame = 3f;
        [Tooltip("After this long it plays the best shot found so far.")]
        [SerializeField] private float maxThinkSeconds = 3f;

        [Header("Acting")]
        [SerializeField] private float choiceSeconds = 0.8f;
        [SerializeField] private float aimSeconds = 0.8f;
        [SerializeField] private float pullBackSeconds = 0.5f;

        private readonly BallState[] table = new BallState[BallSet.Count];
        private System.Random random;

        private void Awake()
        {
            random = new System.Random(mistakeSeed != 0 ? mistakeSeed : Environment.TickCount);
        }

        private void OnEnable()
        {
            StartCoroutine(PlayTurns());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
        }

        private IEnumerator PlayTurns()
        {
            while (true)
            {
                if (controller.IsComputerTurn && !controller.Paused)
                {
                    RememberTable();
                    if (controller.Stage == TurnStage.Choosing) yield return AnswerChoice();
                    else if (controller.Stage == TurnStage.PlacingCueBall) yield return TakeShot(true);
                    else if (controller.Stage == TurnStage.Aiming) yield return TakeShot(false);
                }
                yield return null;
            }
        }

        private IEnumerator AnswerChoice()
        {
            yield return Animate(choiceSeconds, progress => { });
            if (IsInterrupted() || controller.Stage != TurnStage.Choosing) yield break;

            controller.Choose(ShotPlanner.Choose(controller.CloneRules(), table, difficulty.AimErrorDegrees));
        }

        private IEnumerator TakeShot(bool ballInHand)
        {
            var situation = new Situation(table, controller.CloneRules(), controller.Physics,
                controller.SpeedForPower, ballInHand, controller.Settings.RealisticCue);
            var planner = new ShotPlanner(situation, difficulty);
            yield return Think(planner.Think());
            if (IsInterrupted()) yield break;

            ShotCandidate shot = planner.Best;
            if (ballInHand)
            {
                if (!controller.TryPlaceCueBall(shot.CuePosition))
                {
                    // Placed somewhere else, so the plan is void; the next turn plans from there.
                    PlaceAnywhere();
                    yield break;
                }
            }

            shot = difficulty.AddError(shot, random);
            controller.SetCall(shot.Call);
            controller.Bridge = shot.Stance.Bridge;
            controller.Spin = shot.TipOffset;
            yield return Aim(shot);
            if (IsInterrupted()) yield break;

            // If this is refused the loop simply plans again.
            controller.TryShoot(shot.Direction, shot.Power01);
        }

        private IEnumerator Think(IEnumerator thinking)
        {
            float elapsed = 0f;
            while (elapsed < maxThinkSeconds && !IsInterrupted())
            {
                if (!controller.Paused)
                {
                    if (!RunFor(thinking, thinkMillisecondsPerFrame)) yield break;
                    elapsed += Time.deltaTime;
                }
                yield return null;
            }
        }

        /// <summary>Returns false once the work is finished.</summary>
        private static bool RunFor(IEnumerator work, float milliseconds)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.Elapsed.TotalMilliseconds < milliseconds)
            {
                if (!work.MoveNext()) return false;
            }
            return true;
        }

        private IEnumerator Aim(ShotCandidate shot)
        {
            Vector2 from = controller.AimDirection;
            float turn = Vector2.SignedAngle(from, shot.Direction);

            yield return Animate(aimSeconds, progress =>
            {
                float turned = turn * Mathf.SmoothStep(0f, 1f, progress);
                controller.PreviewAim(ShotGeometry.Rotate(from, turned), 0f);
            });
            yield return Animate(pullBackSeconds, progress => controller.PreviewAim(shot.Direction, shot.Power01 * progress));
        }

        /// <summary>Calls the action every frame with 0..1. Waits while paused, ends early when interrupted.</summary>
        private IEnumerator Animate(float seconds, Action<float> showProgress)
        {
            float elapsed = 0f;
            while (elapsed < seconds && !IsInterrupted())
            {
                if (!controller.Paused)
                {
                    elapsed += Time.deltaTime;
                    showProgress(Mathf.Clamp01(elapsed / seconds));
                }
                yield return null;
            }
        }

        private void PlaceAnywhere()
        {
            foreach (Vector2 spot in CueSpots.Grid(controller.Match.BallInHand))
            {
                if (controller.TryPlaceCueBall(spot)) return;
            }
        }

        private void RememberTable()
        {
            for (int id = 0; id < table.Length; id++) table[id] = controller.GetBall(id);
        }

        /// <summary>
        /// True when the turn is no longer ours or the object balls are not the ones we planned for,
        /// for example after a restart or a return to the menu.
        /// </summary>
        private bool IsInterrupted()
        {
            if (!controller.IsComputerTurn) return true;
            for (int id = 1; id < table.Length; id++)
            {
                BallState ball = controller.GetBall(id);
                if (ball.InPlay != table[id].InPlay || ball.Position != table[id].Position) return true;
            }
            return false;
        }
    }
}
