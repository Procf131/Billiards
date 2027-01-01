using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Turns a distance function (negative inside, positive outside) into a smooth mesh, with the "surface nets"
    /// method: every grid cell that the surface passes through gets one vertex, and neighbouring vertices are
    /// joined to quads. For soft shapes like a hand, where parts have to melt into each other.
    /// </summary>
    public sealed class SurfaceMesher
    {
        private readonly Func<Vector3, float> distance;
        private readonly Vector3 origin;
        private readonly float cell;
        private readonly Vector3Int size;
        private readonly float[] samples;

        private SurfaceMesher(Func<Vector3, float> distance, Bounds bounds, float cell)
        {
            this.distance = distance;
            this.cell = cell;
            origin = bounds.min;
            size = Vector3Int.CeilToInt(bounds.size / cell) + Vector3Int.one;
            samples = new float[size.x * size.y * size.z];
            Parallel.For(0, size.z, z =>
            {
                for (int y = 0; y < size.y; y++)
                {
                    for (int x = 0; x < size.x; x++) samples[Index(x, y, z)] = distance(PointAt(x, y, z));
                }
            });
        }

        /// <param name="bounds">Has to enclose the whole surface.</param>
        /// <param name="cell">Edge length of the grid; the triangles get about this size.</param>
        public static void Add(MeshBuilder builder, Func<Vector3, float> distance, Bounds bounds, float cell, Vector2 uv)
        {
            new SurfaceMesher(distance, bounds, cell).AddTo(builder, uv);
        }

        private void AddTo(MeshBuilder builder, Vector2 uv)
        {
            var vertices = new List<MeshVertex>();
            var vertexOfCell = new Dictionary<int, int>();
            ForEachCell((x, y, z) =>
            {
                if (!TryGetSurfacePoint(x, y, z, out Vector3 point)) return;
                vertexOfCell[Index(x, y, z)] = vertices.Count;
                vertices.Add(new MeshVertex(point, NormalAt(point), uv));
            });

            var quads = new List<int>();
            ForEachCell((x, y, z) =>
            {
                // A grid edge that crosses the surface is shared by four cells; their vertices form a quad.
                AddQuad(x, y, z, 1, 0, 0);
                AddQuad(x, y, z, 0, 1, 0);
                AddQuad(x, y, z, 0, 0, 1);
            });
            builder.AddQuads(vertices, quads);

            void AddQuad(int x, int y, int z, int dx, int dy, int dz)
            {
                int start = Index(x, y, z);
                bool crosses = samples[start] < 0f != samples[Index(x + dx, y + dy, z + dz)] < 0f;
                if (!crosses) return;

                // The two directions at right angles to the edge.
                int right = Index(dy, dz, dx);
                int up = Index(dz, dx, dy);
                quads.Add(vertexOfCell[start]);
                quads.Add(vertexOfCell[start - right]);
                quads.Add(vertexOfCell[start - right - up]);
                quads.Add(vertexOfCell[start - up]);
            }
        }

        /// <summary>Average of the points where the surface cuts the twelve edges of a cell.</summary>
        private bool TryGetSurfacePoint(int x, int y, int z, out Vector3 point)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int corner = 0; corner < 8; corner++)
            {
                for (int axis = 1; axis < 8; axis <<= 1)
                {
                    if ((corner & axis) != 0) continue;
                    float a = Sample(corner);
                    float b = Sample(corner | axis);
                    if (a < 0f == b < 0f) continue;
                    sum += Vector3.Lerp(Position(corner), Position(corner | axis), a / (a - b));
                    count++;
                }
            }
            point = count > 0 ? sum / count : Vector3.zero;
            return count > 0;

            float Sample(int c) => samples[Index(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))];
            Vector3 Position(int c) => PointAt(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2));
        }

        private Vector3 NormalAt(Vector3 point)
        {
            float step = cell * 0.5f;
            return new Vector3(Slope(Vector3.right), Slope(Vector3.up), Slope(Vector3.forward));

            float Slope(Vector3 axis) => distance(point + axis * step) - distance(point - axis * step);
        }

        // The outermost samples are outside the surface, so cells there never need a neighbour that doesn't exist.
        private void ForEachCell(Action<int, int, int> visit)
        {
            for (int z = 0; z < size.z - 1; z++)
            {
                for (int y = 0; y < size.y - 1; y++)
                {
                    for (int x = 0; x < size.x - 1; x++) visit(x, y, z);
                }
            }
        }

        private int Index(int x, int y, int z) => x + size.x * (y + size.y * z);

        private Vector3 PointAt(int x, int y, int z) => origin + new Vector3(x, y, z) * cell;
    }
}
