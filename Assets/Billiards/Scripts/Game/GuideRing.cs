using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>A ring on the table: thin and equally wide on screen, or a flat band of a real width.</summary>
    internal sealed class GuideRing
    {
        private const int Points = 64;

        private readonly LineRenderer line;
        private readonly CameraRig cameraRig;

        public GuideRing(Transform parent, string name, Material material, CameraRig cameraRig, float radius)
        {
            this.cameraRig = cameraRig;
            line = GuideLine.CreateRenderer(parent, name, material);
            line.useWorldSpace = false; // the points stay fixed and only the transform moves
            line.loop = true;
            line.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float angle = i * 2f * Mathf.PI / Points;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }
        }

        public void Draw(Vector2 centre, float pixels, Color color)
        {
            Draw(TableSpace.ToWorld(centre, cameraRig.GuideHeight), pixels, color);
        }

        public void Draw(Vector3 centre, float pixels, Color color)
        {
            Place(centre, cameraRig.GuideWidth(centre, pixels), color);
        }

        public void DrawBand(Vector3 centre, float width, Color color)
        {
            Place(centre, width, color);
            line.alignment = LineAlignment.TransformZ; // flat on the table instead of turned to the camera
        }

        public void Hide()
        {
            line.enabled = false;
        }

        private void Place(Vector3 centre, float width, Color color)
        {
            line.enabled = true;
            line.transform.position = centre;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
        }
    }
}
