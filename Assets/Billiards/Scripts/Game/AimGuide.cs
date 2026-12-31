using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Shows where the shot will go: the lane the cue ball needs, the ghost ball, where both balls leave
    /// after contact, and the pocket if the object ball drops.
    /// </summary>
    public sealed class AimGuide : MonoBehaviour
    {
        // Darker balls get a lighter line, or it would vanish on the cloth.
        private const float MinBrightness = 0.55f;
        private const float CueBallRingSize = 1.3f; // in ball radii

        // In metres.
        private const float GhostDotRadius = 0.003f;
        private const float GlowOuterRadius = 0.058f;
        private const float GlowWidth = 0.018f;
        private const float GlowHeight = 0.055f; // just above the pocket rims

        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Must use vertex colours and alpha, for example Sprites/Default.")]
        [SerializeField] private Material lineMaterial;

        [Header("Look")]
        [Tooltip("Lane and cue ball path. At 1080p; grows with the resolution.")]
        [SerializeField, Range(0.5f, 6f)] private float widthInPixels = 2f;
        [Tooltip("Ghost ball and object ball path.")]
        [SerializeField, Range(0.5f, 8f)] private float accentWidthInPixels = 3f;
        [SerializeField, Range(0f, 1f)] private float opacity = 0.9f;
        [Tooltip("On: two lines one ball apart that show whether the cue ball fits through. Off: one centre line.")]
        [SerializeField] private bool showLane = true;
        [Tooltip("Low view only: tints the lane so that it reads as lying on the cloth.")]
        [SerializeField, Range(0f, 0.5f)] private float laneFillOpacity = 0.09f;
        [Tooltip("Brass ring inside the pocket when the object ball will drop.")]
        [SerializeField, Range(0f, 1f)] private float pocketGlowOpacity = 0.4f;

        [Header("Length, in metres")]
        [Tooltip("Object ball path for a full hit. Thin hits get a shorter line, predicted drops one up to the pocket.")]
        [SerializeField, Min(0f)] private float objectLineLength = 0.5f;
        [SerializeField, Min(0f)] private float cueLineLength = 0.2f;

        private readonly PathPredictor pathPredictor = new PathPredictor();

        private GuideRing cueBallRing;
        private GuideRing ghostRing;
        private GuideRing ghostDot;
        private GuideRing pocketGlow;
        private GuideLine laneFill;
        private GuideLine leftLine;
        private GuideLine rightLine;
        private GuideLine objectLine;
        private GuideLine cueLine;

        private void Awake()
        {
            laneFill = CreateLine("Lane Fill");
            leftLine = CreateLine("Lane Left");
            rightLine = CreateLine("Lane Right");
            objectLine = CreateLine("Object Ball Path");
            cueLine = CreateLine("Cue Ball Path");
            cueBallRing = CreateRing("Cue Ball Ring", CueBallRingSize * TableSpec.BallRadius);
            ghostRing = CreateRing("Ghost Ball", TableSpec.BallRadius);
            ghostDot = CreateRing("Ghost Ball Centre", GhostDotRadius * 0.5f);
            pocketGlow = CreateRing("Predicted Drop", GlowOuterRadius - GlowWidth * 0.5f);
        }

        public void Show(TableSimulation simulation, AimPrediction aim, bool isLegal)
        {
            gameObject.SetActive(aim.Hit != AimHit.Nothing);
            if (aim.Hit == AimHit.Nothing) return;

            Vector2 cueBall = simulation.GetBall(BallSet.Cue).Position;
            Color color = isLegal ? Palette.Ivory : Palette.Danger;

            // In the low view a ring under the ball and the lane together look like a glass behind it.
            cueBallRing.Draw(cueBall, widthInPixels, Fade(color, 0.5f * cameraRig.FromAbove));
            DrawLane(cueBall, aim.ContactPosition, color);
            DrawGhostBall(aim.ContactPosition, color);
            DrawCuePath(simulation, aim, color);
            DrawObjectPath(simulation, aim, isLegal);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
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
            Vector2 side = showLane ? new Vector2(-along.y, along.x) * TableSpec.BallRadius : Vector2.zero;
            DrawLaneEdge(leftLine, from + side, ghostBall + side, color);
            DrawLaneEdge(rightLine, from - side, ghostBall - side, color);

            Color fill = color;
            fill.a = showLane ? laneFillOpacity * (1f - cameraRig.FromAbove) : 0f;
            laneFill.DrawBand(from, ghostBall, TableSpec.BallDiameter, fill, Transparent(fill));
        }

        private void DrawLaneEdge(GuideLine line, Vector2 from, Vector2 to, Color color)
        {
            line.Draw(from, to, widthInPixels, Fade(color, 1f), Fade(color, 0.4f));
        }

        private void DrawGhostBall(Vector2 centre, Color color)
        {
            ghostRing.Draw(centre, accentWidthInPixels, Fade(color, 1f));
            ghostDot.DrawBand(TableSpace.ToWorld(centre, cameraRig.GuideHeight), GhostDotRadius, Fade(color, 1f));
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
            float length = Mathf.Min(cueLineLength * keptSpeed, Vector2.Distance(aim.ContactPosition, path.ContactPosition));
            DrawPath(cueLine, aim.ContactPosition, aim.CueDirection, length, widthInPixels, Fade(color, 0.7f), 0f);
        }

        private void DrawObjectPath(TableSimulation simulation, AimPrediction aim, bool isLegal)
        {
            objectLine.Hide();
            pocketGlow.Hide();
            if (aim.Hit != AimHit.Ball) return;

            Vector2 ball = simulation.GetBall(aim.BallId).Position;
            AimPrediction path = pathPredictor.Follow(simulation, ball, aim.ObjectDirection, aim.BallId);
            float freeLength = Vector2.Distance(ball, path.ContactPosition);
            bool drops = path.Hit == AimHit.Pocket;
            float length = drops ? freeLength : Mathf.Min(freeLength, objectLineLength * aim.HitFullness);

            Color color = Fade(isLegal ? LineColorOf(aim.BallId) : Palette.Danger, 1f);
            DrawPath(objectLine, ball, aim.ObjectDirection, length, accentWidthInPixels, color, drops ? 1f : 0f);
            if (drops && isLegal) DrawPocketGlow(TableQueries.PocketAt(path.ContactPosition));
        }

        // From the surface of a ball at "centre"; "length" counts from its centre, like the predictions do.
        private static void DrawPath(
            GuideLine line, Vector2 centre, Vector2 direction, float length, float pixels, Color color, float endFade)
        {
            if (length <= TableSpec.BallRadius)
            {
                line.Hide();
                return;
            }

            Color endColor = color;
            endColor.a *= endFade;
            line.Draw(centre + direction * TableSpec.BallRadius, centre + direction * length, pixels, color, endColor);
        }

        private void DrawPocketGlow(int pocketIndex)
        {
            Color color = Palette.Brass;
            color.a = pocketGlowOpacity;
            pocketGlow.DrawBand(TableSpace.ToWorld(TableGeometry.Pockets[pocketIndex].Center, GlowHeight), GlowWidth, color);
        }

        private Color Fade(Color color, float amount)
        {
            color.a = opacity * amount;
            return color;
        }

        private static Color Transparent(Color color)
        {
            color.a = 0f;
            return color;
        }

        private static Color LineColorOf(int ballId)
        {
            Color color = Palette.BallColor(ballId);
            float missing = Mathf.InverseLerp(color.grayscale, Palette.Ivory.grayscale, MinBrightness);
            return Color.Lerp(color, Palette.Ivory, missing);
        }

        private GuideLine CreateLine(string lineName)
        {
            return new GuideLine(transform, lineName, lineMaterial, cameraRig);
        }

        private GuideRing CreateRing(string ringName, float radius)
        {
            return new GuideRing(transform, ringName, lineMaterial, cameraRig, radius);
        }
    }
}
