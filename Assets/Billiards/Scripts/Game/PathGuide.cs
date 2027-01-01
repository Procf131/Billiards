using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Draws the complete paths of the cue ball and the first ball it hits, cushions included.</summary>
    internal sealed class PathGuide
    {
        private readonly ShotPreview preview = new ShotPreview();
        private readonly CameraRig cameraRig;
        private readonly LineRenderer cueLine;
        private readonly LineRenderer objectLine;
        private readonly GuideRing ghostRing;
        private readonly GuideRing restRing;
        private readonly GameObject root;

        public PathGuide(Transform parent, string name, Material material, CameraRig cameraRig)
        {
            this.cameraRig = cameraRig;
            root = new GameObject(name);
            root.transform.SetParent(parent, false);
            cueLine = GuideLine.CreateRenderer(root.transform, "Cue Ball Path", material);
            objectLine = GuideLine.CreateRenderer(root.transform, "Object Ball Path", material);
            ghostRing = new GuideRing(root.transform, "Ghost Ball", material, cameraRig);
            restRing = new GuideRing(root.transform, "Cue Ball At Rest", material, cameraRig);
            root.SetActive(false);
        }

        /// <summary>Works out the paths. Separate from drawing, because the colours depend on what gets hit.</summary>
        public ShotPreview Play(TableSimulation table, CueStrike strike)
        {
            preview.Update(table, strike);
            return preview;
        }

        public void Draw(float pixels, Color cueColor, Color objectColor)
        {
            root.SetActive(true);
            DrawPath(cueLine, preview.CueBall, pixels, cueColor);
            DrawPath(objectLine, preview.ObjectBall, pixels, objectColor);

            if (preview.ObjectBallId >= 0) ghostRing.Draw(preview.ContactPosition, Table.Spec.BallRadius, pixels, cueColor);
            else ghostRing.Hide();

            // Without it, a short last rebound off a cushion looks like half an arrowhead.
            BallPath path = preview.CueBall;
            if (preview.IsFinished && !preview.CueBallDrops) restRing.Draw(path[path.Count - 1], Table.Spec.BallRadius, pixels, cueColor);
            else restRing.Hide();
        }

        public void Hide()
        {
            root.SetActive(false);
            preview.Clear();
        }

        private void DrawPath(LineRenderer line, BallPath path, float pixels, Color color)
        {
            line.enabled = path.Count >= 2;
            if (!line.enabled) return;

            line.positionCount = path.Count;
            for (int i = 0; i < path.Count; i++) line.SetPosition(i, WorldPoint(path, i));
            line.startWidth = cameraRig.GuideWidth(WorldPoint(path, 0), pixels);
            line.endWidth = cameraRig.GuideWidth(WorldPoint(path, path.Count - 1), pixels);
            line.startColor = line.endColor = color;
        }

        private Vector3 WorldPoint(BallPath path, int index)
        {
            return TableSpace.ToWorld(path[index], cameraRig.GuideHeight);
        }
    }
}
