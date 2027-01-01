using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Help for players without aim lines: only the spots on the cushions. Complete paths would not help them,
    /// because spin and a raised cue bend a path, and nobody can aim along a curve.
    /// </summary>
    internal sealed class CushionGuide
    {
        private const float AbovePocket = 0.055f; // clears the rim

        private readonly ShotPreview preview = new ShotPreview();
        private readonly CushionMark[] cueMarks = new CushionMark[CushionMark.MaxDots];
        private readonly CushionMark[] objectMarks = new CushionMark[CushionMark.MaxDots];
        private readonly GuideRing ghostRing;
        private readonly GuideRing pocketRing;
        private readonly GameObject root;

        public CushionGuide(Transform parent, string name, Material lineMaterial, Material markMaterial, CameraRig cameraRig)
        {
            root = new GameObject(name);
            root.transform.SetParent(parent, false);
            for (int i = 0; i < CushionMark.MaxDots; i++)
            {
                cueMarks[i] = new CushionMark(root.transform, "Cue Ball Cushion", markMaterial, cameraRig);
                objectMarks[i] = new CushionMark(root.transform, "Object Ball Cushion", markMaterial, cameraRig);
            }
            ghostRing = new GuideRing(root.transform, "Ghost Ball", lineMaterial, cameraRig);
            pocketRing = new GuideRing(root.transform, "Pocket", lineMaterial, cameraRig);
            Hide();
        }

        /// <summary>Works out the shot. Separate from drawing, because the colours depend on what gets hit.</summary>
        public ShotPreview Play(TableSimulation table, CueStrike strike)
        {
            preview.Update(table, strike);
            return preview;
        }

        public void Draw(Color cueColor, Color objectColor)
        {
            root.SetActive(true);
            DrawMarks(cueMarks, preview.CueCushions, cueColor);
            DrawMarks(objectMarks, preview.ObjectCushions, objectColor);
            ghostRing.Hide();
            pocketRing.Hide();
        }

        /// <summary>For a recommended shot: also where to hit the ball, and the pocket it goes to (-1 = none).</summary>
        public void DrawWithTarget(int pocketIndex, float pixels, Color color)
        {
            Draw(color, color);
            if (preview.ObjectBallId >= 0) ghostRing.Draw(preview.ContactPosition, Table.Spec.BallRadius, pixels, color);
            if (pocketIndex < 0) return;

            Pocket pocket = Table.Geometry.Pockets[pocketIndex];
            pocketRing.Draw(TableSpace.ToWorld(pocket.Center, AbovePocket), pocket.Radius, pixels, color);
        }

        public void Hide()
        {
            root.SetActive(false);
            preview.Clear();
        }

        private static void DrawMarks(CushionMark[] marks, CushionSpots spots, Color color)
        {
            for (int i = 0; i < marks.Length; i++)
            {
                if (i < spots.Count) marks[i].Draw(spots[i], i + 1, color);
                else marks[i].Hide();
            }
        }
    }
}
