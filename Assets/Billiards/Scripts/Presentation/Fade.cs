using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// A soft shade in the text colour of the element: full at one edge of the screen, gone at the other end.
    /// Text on it is easy to read without a box around it.
    /// </summary>
    [UxmlElement]
    public sealed partial class Fade : VisualElement
    {
        public enum Edge { Top, Bottom, Left }

        private const int Steps = 16;

        public Fade()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>Where the shade is full.</summary>
        [UxmlAttribute] public Edge From { get; set; }

        /// <summary>Share of the length that stays full, 0..1.</summary>
        [UxmlAttribute] public float Full { get; set; }

        private void Draw(MeshGenerationContext context)
        {
            Rect area = contentRect;
            if (area.width <= 0f || area.height <= 0f) return;

            MeshWriteData mesh = context.Allocate((Steps + 1) * 2, Steps * 6);
            for (int i = 0; i <= Steps; i++)
            {
                float fading = i / (float)Steps;
                float along = i == 0 ? 0f : Mathf.Lerp(Full, 1f, fading);
                AddPair(mesh, area, along, 1f - Mathf.SmoothStep(0f, 1f, fading));
            }
            for (int i = 0; i < Steps; i++) AddStrip(mesh, i * 2);
        }

        private void AddPair(MeshWriteData mesh, Rect area, float along, float strength)
        {
            Color tint = resolvedStyle.color;
            tint.a *= strength;
            float x = area.width * along;
            float y = area.height * (From == Edge.Top ? along : 1f - along);
            bool isLeft = From == Edge.Left;
            Vector3 first = isLeft ? new Vector3(x, area.height, Vertex.nearZ) : new Vector3(0f, y, Vertex.nearZ);
            Vector3 second = isLeft ? new Vector3(x, 0f, Vertex.nearZ) : new Vector3(area.width, y, Vertex.nearZ);
            mesh.SetNextVertex(new Vertex { position = first, tint = tint });
            mesh.SetNextVertex(new Vertex { position = second, tint = tint });
        }

        // UI Toolkit only draws clockwise triangles. Going up the screen turns the order around.
        private void AddStrip(MeshWriteData mesh, int first)
        {
            int[] corners = From == Edge.Bottom ? new[] { 0, 2, 1, 1, 2, 3 } : new[] { 0, 1, 2, 1, 3, 2 };
            foreach (int corner in corners) mesh.SetNextIndex((ushort)(first + corner));
        }
    }
}
