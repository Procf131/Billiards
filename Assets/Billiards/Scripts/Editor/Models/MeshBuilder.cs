using System;
using System.Collections.Generic;
using UnityEngine;

namespace Billiards.EditorTools
{
    public readonly struct MeshVertex
    {
        public readonly Vector3 Position;
        public readonly Vector3 Normal;
        public readonly Vector2 Uv;

        public MeshVertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            Position = position;
            Normal = normal.normalized;
            Uv = uv;
        }
    }

    /// <summary>
    /// Collects vertices and triangles for one mesh. Triangle winding is derived from the vertex
    /// normals, so callers only decide which way a surface faces and can't produce flipped faces.
    /// </summary>
    public sealed class MeshBuilder
    {
        private const float MinTriangleArea = 1e-10f;

        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<List<int>> submeshes = new List<List<int>>();
        private List<int> triangles;

        /// <summary>Clockwise 90 degree turns (seen from above) applied to everything added next.</summary>
        public int QuarterTurns { get; set; }

        public MeshBuilder()
        {
            UseSubmesh(0);
        }

        /// <summary>Everything added next uses the material at this index.</summary>
        public void UseSubmesh(int index)
        {
            while (submeshes.Count <= index) submeshes.Add(new List<int>());
            triangles = submeshes[index];
        }

        /// <summary>Adds a rows x columns sheet of quads; spheres, lathes, bevels and tubes are all grids.</summary>
        public void AddGrid(int rows, int columns, Func<int, int, MeshVertex> vertexAt)
        {
            int first = positions.Count;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++) AddVertex(vertexAt(row, column));
            }

            for (int row = 0; row < rows - 1; row++)
            {
                for (int column = 0; column < columns - 1; column++)
                {
                    int corner = first + row * columns + column;
                    AddTriangle(corner, corner + 1, corner + columns);
                    AddTriangle(corner + 1, corner + columns + 1, corner + columns);
                }
            }
        }

        /// <summary>Adds a flat polygon, convex or not. All vertices must share one normal.</summary>
        public void AddPolygon(params MeshVertex[] outline)
        {
            Quaternion toPlane = Quaternion.FromToRotation(outline[0].Normal, Vector3.forward);
            var flat = new Vector2[outline.Length];
            int first = positions.Count;
            for (int i = 0; i < outline.Length; i++)
            {
                flat[i] = toPlane * outline[i].Position;
                AddVertex(outline[i]);
            }

            List<int> indices = EarClipper.Triangulate(flat);
            for (int i = 0; i < indices.Count; i += 3)
            {
                AddTriangle(first + indices[i], first + indices[i + 1], first + indices[i + 2]);
            }
        }

        /// <summary>Adds quads that share their vertices.</summary>
        /// <param name="corners">Four vertex indices per quad, in order around it.</param>
        public void AddQuads(IReadOnlyList<MeshVertex> vertices, IReadOnlyList<int> corners)
        {
            int first = positions.Count;
            foreach (MeshVertex vertex in vertices) AddVertex(vertex);
            for (int i = 0; i < corners.Count; i += 4)
            {
                AddTriangle(first + corners[i], first + corners[i + 1], first + corners[i + 2]);
                AddTriangle(first + corners[i], first + corners[i + 2], first + corners[i + 3]);
            }
        }

        public void WriteTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = submeshes.Count;
            for (int i = 0; i < submeshes.Count; i++) mesh.SetTriangles(submeshes[i], i);
            mesh.RecalculateBounds();
        }

        private void AddVertex(MeshVertex vertex)
        {
            positions.Add(Turn(vertex.Position));
            normals.Add(Turn(vertex.Normal));
            uvs.Add(vertex.Uv);
        }

        private void AddTriangle(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
            if (face.magnitude < MinTriangleArea) return; // collapsed quads at sphere poles and lathe tips

            bool facesAway = Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0f;
            triangles.Add(a);
            triangles.Add(facesAway ? c : b);
            triangles.Add(facesAway ? b : c);
        }

        // Swapping components instead of using a Quaternion keeps the seams between turned parts exact.
        private Vector3 Turn(Vector3 v)
        {
            for (int i = 0; i < QuarterTurns; i++) v = new Vector3(v.z, v.y, -v.x);
            return v;
        }
    }
}
