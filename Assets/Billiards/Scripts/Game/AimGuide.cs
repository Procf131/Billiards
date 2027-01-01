using System;
using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The aim lines. It never marks a pocket: a highlighted pocket always means "called by the player".
    /// </summary>
    public sealed class AimGuide : MonoBehaviour
    {
        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Must use vertex colours and alpha, for example Sprites/Default.")]
        [SerializeField] private Material lineMaterial;
        [SerializeField] private GuideLook look = new GuideLook();

        private ShortGuide shortGuide;
        private PathGuide longGuide;
        private PathGuide suggestionGuide;

        private void Awake()
        {
            shortGuide = new ShortGuide(transform, lineMaterial, cameraRig, look);
            longGuide = new PathGuide(transform, "Long Lines", lineMaterial, cameraRig);
            suggestionGuide = new PathGuide(transform, "Suggested Shot", lineMaterial, cameraRig);
        }

        /// <param name="isLegalTarget">May this ball be hit first?</param>
        public void Show(TableSimulation simulation, CueStrike strike, AimAid aid, Func<int, bool> isLegalTarget)
        {
            if (aid == AimAid.Short) ShowShort(simulation, strike.Direction, isLegalTarget);
            else shortGuide.Hide();

            if (aid == AimAid.Long) ShowLong(simulation, strike, isLegalTarget);
            else longGuide.Hide();
        }

        /// <summary>A shot somebody recommends, next to the player's own lines.</summary>
        public void ShowSuggestion(TableSimulation simulation, CueStrike strike)
        {
            suggestionGuide.Play(simulation, strike);
            Color color = look.Fade(Palette.Brass, 1f);
            suggestionGuide.Draw(look.AccentWidthInPixels, color, color);
        }

        public void HideSuggestion()
        {
            suggestionGuide.Hide();
        }

        public void Hide()
        {
            shortGuide.Hide();
            longGuide.Hide();
            suggestionGuide.Hide();
        }

        private void ShowShort(TableSimulation simulation, Vector2 direction, Func<int, bool> isLegalTarget)
        {
            AimPrediction aim = AimPredictor.Predict(simulation, direction);
            bool isFoul = aim.Hit == AimHit.Pocket || (aim.Hit == AimHit.Ball && !isLegalTarget(aim.BallId));
            shortGuide.Show(simulation, aim, !isFoul);
        }

        private void ShowLong(TableSimulation simulation, CueStrike strike, Func<int, bool> isLegalTarget)
        {
            ShotPreview shot = longGuide.Play(simulation, strike);
            bool hitsWrongBall = shot.ObjectBallId >= 0 && !isLegalTarget(shot.ObjectBallId);
            Color cueColor = hitsWrongBall || shot.CueBallDrops ? Palette.Danger : Palette.Ivory;
            Color objectColor = hitsWrongBall || shot.ObjectBallId < 0 ? Palette.Danger : GuideLook.LineColorOf(shot.ObjectBallId);
            longGuide.Draw(look.WidthInPixels, look.Fade(cueColor, 1f), look.Fade(objectColor, 1f));
        }
    }
}
