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
        [SerializeField] private Material markMaterial;
        [SerializeField] private GuideLook look = new GuideLook();

        private ShortGuide shortGuide;
        private PathGuide longGuide;
        private PathGuide suggestionGuide;
        private CushionGuide cushionGuide;
        private CushionGuide suggestedCushions;

        private void Awake()
        {
            shortGuide = new ShortGuide(transform, lineMaterial, cameraRig, look);
            longGuide = new PathGuide(transform, "Long Lines", lineMaterial, cameraRig);
            suggestionGuide = new PathGuide(transform, "Suggested Shot", lineMaterial, cameraRig);
            cushionGuide = new CushionGuide(transform, "Cushion Marks", lineMaterial, markMaterial, cameraRig);
            suggestedCushions = new CushionGuide(transform, "Suggested Cushions", lineMaterial, markMaterial, cameraRig);
        }

        /// <param name="isLegalTarget">May this ball be hit first?</param>
        public void Show(TableSimulation simulation, CueStrike strike, AimAid aid, Func<int, bool> isLegalTarget)
        {
            if (aid == AimAid.Short) ShowShort(simulation, strike.Direction, isLegalTarget);
            else shortGuide.Hide();

            if (aid == AimAid.Long) ShowLong(simulation, strike, isLegalTarget);
            else longGuide.Hide();

            if (aid == AimAid.Cushions) ShowCushions(simulation, strike, isLegalTarget);
            else cushionGuide.Hide();
        }

        /// <summary>A shot somebody recommends, next to the player's own lines.</summary>
        /// <param name="withLines">False: marks to aim at instead of the complete paths.</param>
        public void ShowSuggestion(TableSimulation simulation, SuggestedShot shot, bool withLines)
        {
            Color color = look.Fade(Palette.Brass, 1f);
            if (withLines)
            {
                suggestedCushions.Hide();
                suggestionGuide.Play(simulation, shot.Strike);
                suggestionGuide.Draw(look.AccentWidthInPixels, color, color);
            }
            else
            {
                suggestionGuide.Hide();
                suggestedCushions.Play(simulation, shot.Strike);
                suggestedCushions.DrawWithTarget(shot.PocketIndex, look.AccentWidthInPixels, color);
            }
        }

        public void HideSuggestion()
        {
            suggestionGuide.Hide();
            suggestedCushions.Hide();
        }

        public void Hide()
        {
            shortGuide.Hide();
            longGuide.Hide();
            cushionGuide.Hide();
            HideSuggestion();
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

        private void ShowCushions(TableSimulation simulation, CueStrike strike, Func<int, bool> isLegalTarget)
        {
            ShotPreview shot = cushionGuide.Play(simulation, strike);
            bool hitsWrongBall = shot.ObjectBallId >= 0 && !isLegalTarget(shot.ObjectBallId);
            Color cueColor = hitsWrongBall ? Palette.Danger : Palette.Ivory;
            Color objectColor = hitsWrongBall || shot.ObjectBallId < 0 ? Palette.Danger : GuideLook.LineColorOf(shot.ObjectBallId);
            cushionGuide.Draw(look.Fade(cueColor, 1f), look.Fade(objectColor, 1f));
        }
    }
}
