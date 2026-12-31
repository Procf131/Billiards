using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The lane the cue ball needs, the ghost ball, and a short way on for both balls. It shows where the cue
    /// points: a shot with side spin and a raised butt bends away from it, and judging that is up to the player.
    /// </summary>
    internal sealed class ShortGuide
    {
        private const float CueBallRingSize = 1.3f; // in ball radii
        private const float GhostDotRadius = 0.003f; // in metres

        private readonly PathPredictor pathPredictor = new PathPredictor();
        private readonly CameraRig cameraRig;
        private readonly GuideLook look;
        private readonly GameObject root;
        private readonly GuideRing cueBallRing;
        private readonly GuideRing ghostRing;
        private readonly GuideRing ghostDot;
        private readonly GuideLine laneFill;
        private readonly GuideLine leftLine;
        private readonly GuideLine rightLine;
        private readonly GuideLine objectLine;
        private readonly GuideLine cueLine;

        public ShortGuide(Transform parent, Material material, CameraRig cameraRig, GuideLook look)
        {
            this.cameraRig = cameraRig;
            this.look = look;
            root = new GameObject("Short Lines");
            root.transform.SetParent(parent, false);

            laneFill = new GuideLine(root.transform, "Lane Fill", material, cameraRig);
            leftLine = new GuideLine(root.transform, "Lane Left", material, cameraRig);
            rightLine = new GuideLine(root.transform, "Lane Right", material, cameraRig);
            objectLine = new GuideLine(root.transform, "Object Ball Path", material, cameraRig);
            cueLine = new GuideLine(root.transform, "Cue Ball Path", material, cameraRig);
            cueBallRing = new GuideRing(root.transform, "Cue Ball Ring", material, cameraRig);
            ghostRing = new GuideRing(root.transform, "Ghost Ball", material, cameraRig);
            ghostDot = new GuideRing(root.transform, "Ghost Ball Centre", material, cameraRig);
            Hide();
        }

        public void Show(TableSimulation simulation, AimPrediction aim, bool isLegal)
        {
            root.SetActive(aim.Hit != AimHit.Nothing);
            if (aim.Hit == AimHit.Nothing) return;

            Vector2 cueBall = simulation.GetBall(BallSet.Cue).Position;
            Color color = isLegal ? Palette.Ivory : Palette.Danger;

            // In the low view a ring under the ball and the lane together look like a glass behind it.
            Color ringColor = look.Fade(color, 0.5f * cameraRig.FromAbove);
            cueBallRing.Draw(cueBall, CueBallRingSize * Table.Spec.BallRadius, look.WidthInPixels, ringColor);
            DrawLane(cueBall, aim.ContactPosition, color);
            DrawGhostBall(aim.ContactPosition, color);
            DrawCuePath(simulation, aim, color);
            DrawObjectPath(simulation, aim, isLegal);
        }

        public void Hide()
        {
            root.SetActive(false);
        }

        private void DrawLane(Vector2 cueBall, Vector2 ghostBall, Color color)
        {
            Vector2 along = (ghostBall - cueBall).normalized;
            float start = cameraRig.HiddenLength(cueBall, along);
            if (start >= Vector2.Distance(cueBall, ghostBall))
            {
                laneFill.Hide();
                leftLine.Hide();
                rightLine.Hide();
                return;
            }

            Vector2 from = cueBall + along * start;
            Vector2 side = look.ShowLane ? new Vector2(-along.y, along.x) * Table.Spec.BallRadius : Vector2.zero;
            DrawLaneEdge(leftLine, from + side, ghostBall + side, color);
            DrawLaneEdge(rightLine, from - side, ghostBall - side, color);

            Color fill = color;
            fill.a = look.ShowLane ? look.LaneFillOpacity * (1f - cameraRig.FromAbove) : 0f;
            laneFill.DrawBand(from, ghostBall, Table.Spec.BallDiameter, fill, Transparent(fill));
        }

        private void DrawLaneEdge(GuideLine line, Vector2 from, Vector2 to, Color color)
        {
            line.Draw(from, to, look.WidthInPixels, look.Fade(color, 1f), look.Fade(color, 0.4f));
        }

        private void DrawGhostBall(Vector2 centre, Color color)
        {
            ghostRing.Draw(centre, Table.Spec.BallRadius, look.AccentWidthInPixels, look.Fade(color, 1f));
            ghostDot.DrawBand(TableSpace.ToWorld(centre, cameraRig.GuideHeight), GhostDotRadius * 0.5f, GhostDotRadius, look.Fade(color, 1f));
        }

        private void DrawCuePath(TableSimulation simulation, AimPrediction aim, Color color)
        {
            if (aim.CueDirection == Vector2.zero)
            {
                cueLine.Hide();
                return;
            }

            // The balls leave at a right angle, so the cue ball keeps the other leg of the speed triangle.
            float keptSpeed = Mathf.Sqrt(1f - aim.HitFullness * aim.HitFullness);
            AimPrediction path = pathPredictor.Follow(simulation, aim.ContactPosition, aim.CueDirection, aim.BallId);
            float length = Mathf.Min(look.CueLineLength * keptSpeed, Vector2.Distance(aim.ContactPosition, path.ContactPosition));
            DrawPath(cueLine, aim.ContactPosition, aim.CueDirection, length, look.WidthInPixels, look.Fade(color, 0.7f));
        }

        private void DrawObjectPath(TableSimulation simulation, AimPrediction aim, bool isLegal)
        {
            objectLine.Hide();
            if (aim.Hit != AimHit.Ball) return;

            Vector2 ball = simulation.GetBall(aim.BallId).Position;
            AimPrediction path = pathPredictor.Follow(simulation, ball, aim.ObjectDirection, aim.BallId);
            float length = Mathf.Min(look.ObjectLineLength * aim.HitFullness, Vector2.Distance(ball, path.ContactPosition));
            Color color = look.Fade(isLegal ? GuideLook.LineColorOf(aim.BallId) : Palette.Danger, 1f);
            DrawPath(objectLine, ball, aim.ObjectDirection, length, look.AccentWidthInPixels, color);
        }

        // From the surface of a ball at "centre"; "length" counts from its centre, like the predictions do.
        private static void DrawPath(
            GuideLine line, Vector2 centre, Vector2 direction, float length, float pixels, Color color)
        {
            if (length <= Table.Spec.BallRadius)
            {
                line.Hide();
                return;
            }

            line.Draw(centre + direction * Table.Spec.BallRadius, centre + direction * length, pixels, color, Transparent(color));
        }

        private static Color Transparent(Color color)
        {
            color.a = 0f;
            return color;
        }
    }
}
