using System;
using System.Collections;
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
        [SerializeField] private ComputerDifficulty poolDifficulty = ComputerDifficulty.Default;
        [SerializeField] private ComputerDifficulty snookerDifficulty = ComputerDifficulty.Snooker;
        [Tooltip("Same seed = same series of mistakes. 0 = different every game.")]
        [SerializeField] private int mistakeSeed;

        [Tooltip("In seconds. After this long it plays the best shot found so far.")]
        [SerializeField] private float maxThinkSeconds = 3f;

        [Header("Acting")]
        [SerializeField] private float choiceSeconds = 0.8f;
        [SerializeField] private float aimSeconds = 0.8f;
        [SerializeField] private float pullBackSeconds = 0.5f;

        private readonly BallState[] table = new BallState[BallSet.Count];
        private System.Random random;

        private ComputerDifficulty Difficulty =>
            controller.Settings.Mode == GameMode.Snooker ? snookerDifficulty : poolDifficulty;

        /// <summary>Share of the normal time the computer takes for everything, so that fast matches stay fast.</summary>
        private float Pace
        {
            get
            {
                switch (controller.Settings.Speed)
                {
                    case GameSpeed.Fast: return 0.5f;
                    case GameSpeed.Blitz: return 0.2f;
                    default: return 1f;
                }
            }
        }

        private void Awake()
        {
            random = new System.Random(mistakeSeed != 0 ? mistakeSeed : Environment.TickCount);
            controller.TrickSpotter = new TrickCoach(controller, this);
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
            yield return Animate(choiceSeconds * Pace, progress => { });
            if (IsInterrupted() || controller.Stage != TurnStage.Choosing) yield break;

            controller.Choose(ShotPlanner.Choose(controller.CloneRules(), table, Difficulty.AimErrorDegrees));
        }

        private IEnumerator TakeShot(bool ballInHand)
        {
            var planner = new ShotPlanner(LookAt(controller, table, ballInHand), Difficulty);
            yield return Think(planner);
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

            shot = Difficulty.AddError(shot, random);
            controller.SetCall(shot.Call);
            controller.Bridge = shot.Stance.Bridge;
            yield return Aim(shot);
            if (IsInterrupted()) yield break;

            // If this is refused the loop simply plans again.
            controller.TryShoot(shot.Direction, shot.Power01);
        }

        private IEnumerator Think(ShotPlanner planner)
        {
            var thinking = new BackgroundWork(planner.Think());
            float elapsed = 0f;
            while (!thinking.IsDone && elapsed < maxThinkSeconds * Pace && !IsInterrupted())
            {
                if (!controller.Paused) elapsed += Time.deltaTime;
                yield return null;
            }

            thinking.Stop();
            while (!thinking.IsDone) yield return null;
            if (thinking.Error != null) Debug.LogException(thinking.Error, this); // there still is a shot to play
        }

        private IEnumerator Aim(ShotCandidate shot)
        {
            Vector2 from = controller.AimDirection;
            float turn = Vector2.SignedAngle(from, shot.Direction);

            yield return Animate(aimSeconds * Pace, progress =>
            {
                float turned = turn * Mathf.SmoothStep(0f, 1f, progress);
                controller.PreviewAim(ShotGeometry.Rotate(from, turned), 0f);
            });

            // Not earlier: the game trims the spin to what is possible in the direction the cue points in.
            controller.Spin = shot.TipOffset;
            yield return Animate(pullBackSeconds * Pace, progress => controller.PreviewAim(shot.Direction, shot.Power01 * progress));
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

        internal static Situation LookAt(GameController controller, BallState[] balls, bool ballInHand)
        {
            // The game judges every stance with the hand picked in the options, so plan with the same one.
            return new Situation(balls, controller.CloneRules(), controller.Physics, controller.SpeedForPower,
                ballInHand, controller.Settings.RealisticCue, !PlayerOptions.LeftHanded);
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
