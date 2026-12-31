using Billiards.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billiards.Game
{
    /// <summary>A straight line on the table: thin and equally wide on screen, or a flat band of a real width.</summary>
    internal sealed class GuideLine
    {
        private readonly LineRenderer line;
        private readonly CameraRig cameraRig;

        public GuideLine(Transform parent, string name, Material material, CameraRig cameraRig)
        {
            this.cameraRig = cameraRig;
            line = CreateRenderer(parent, name, material);
            line.positionCount = 2;
        }

        public void Draw(Vector2 from, Vector2 to, float pixels, Color startColor, Color endColor)
        {
            Vector3 start = TableSpace.ToWorld(from, cameraRig.GuideHeight);
            Vector3 end = TableSpace.ToWorld(to, cameraRig.GuideHeight);
            Place(start, end, startColor, endColor);
            line.startWidth = cameraRig.GuideWidth(start, pixels);
            line.endWidth = cameraRig.GuideWidth(end, pixels);
        }

        public void DrawBand(Vector2 from, Vector2 to, float width, Color startColor, Color endColor)
        {
            Vector3 start = TableSpace.ToWorld(from, cameraRig.GuideHeight);
            Vector3 end = TableSpace.ToWorld(to, cameraRig.GuideHeight);
            Place(start, end, startColor, endColor);
            line.startWidth = line.endWidth = width;
            line.alignment = LineAlignment.TransformZ; // flat on the table instead of turned to the camera
        }

        public void Hide()
        {
            line.enabled = false;
        }

        public static LineRenderer CreateRenderer(Transform parent, string name, Material material)
        {
            var renderer = new GameObject(name).AddComponent<LineRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // local XY is the table plane
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void Place(Vector3 start, Vector3 end, Color startColor, Color endColor)
        {
            line.enabled = true;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startColor = startColor;
            line.endColor = endColor;
        }
    }
}
