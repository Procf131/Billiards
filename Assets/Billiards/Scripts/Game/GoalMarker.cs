using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Shows on the table what a challenge asks for: rings around the balls that have to drop, around the pocket
    /// they have to go into, and around the spot where the cue ball has to stop.
    /// </summary>
    public sealed class GoalMarker : MonoBehaviour
    {
        private const float AboveCloth = 0.003f;
        private const float AboveRail = 0.055f;
        private const float BallRingSize = 1.45f; // in ball radii

        [SerializeField] private GameController game;
        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Must use vertex colours, for example Sprites/Default.")]
        [SerializeField] private Material ringMaterial;
        [SerializeField, Range(0.5f, 8f)] private float widthInPixels = 3f;

        private readonly List<GuideRing> ballRings = new List<GuideRing>();
        private GuideRing pocketRing;
        private GuideRing stopRing;

        private void Awake()
        {
            pocketRing = new GuideRing(transform, "Goal Pocket", ringMaterial, cameraRig);
            stopRing = new GuideRing(transform, "Goal Cue Ball", ringMaterial, cameraRig);
        }

        private void LateUpdate()
        {
            ChallengeLevel level = game.Stage == TurnStage.Menu ? null : RackSetup.LevelOf(game.Settings);
            ShowPocket(level);
            ShowStop(level);
            ShowTargets(level);
        }

        private void ShowPocket(ChallengeLevel level)
        {
            if (level == null || level.Pocket < 0)
            {
                pocketRing.Hide();
                return;
            }
            Pocket pocket = Table.Geometry.Pockets[level.Pocket];
            pocketRing.Draw(TableSpace.ToWorld(pocket.Center, AboveRail), pocket.Radius, widthInPixels, Palette.Brass);
        }

        private void ShowStop(ChallengeLevel level)
        {
            if (level?.CueBallGoal == null) stopRing.Hide();
            else stopRing.Draw(TableSpace.ToWorld(level.CueBallGoal.Value, AboveCloth), level.CueBallGoalRadius, widthInPixels, Palette.Ivory);
        }

        // Only while aiming: a ring that follows a rolling ball is a distraction.
        private void ShowTargets(ChallengeLevel level)
        {
            int count = level != null && game.Stage == TurnStage.Aiming ? level.Targets.Length : 0;
            while (ballRings.Count < count) ballRings.Add(new GuideRing(transform, "Goal Ball", ringMaterial, cameraRig));

            for (int i = 0; i < ballRings.Count; i++)
            {
                BallState ball = i < count ? game.GetBall(level.Targets[i]) : default;
                if (!ball.InPlay) ballRings[i].Hide();
                else ballRings[i].Draw(TableSpace.ToWorld(ball.Position, cameraRig.GuideHeight), BallRingSize * Table.Spec.BallRadius, widthInPixels, Palette.Brass);
            }
        }
    }
}
