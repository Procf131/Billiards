using System;
using System.Collections.Generic;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>Triangulates a simple polygon by repeatedly cutting off a corner (an "ear").</summary>
    public static class EarClipper
    {
        public static List<int> Triangulate(IReadOnlyList<Vector2> outline)
        {
            var remaining = new List<int>();
            for (int i = 0; i < outline.Count; i++) remaining.Add(i);
            if (SignedArea(outline) < 0f) remaining.Reverse();

            var triangles = new List<int>();
            while (remaining.Count >= 3)
            {
                int ear = FindBestEar(outline, remaining);
                triangles.Add(Previous(remaining, ear));
                triangles.Add(remaining[ear]);
                triangles.Add(Next(remaining, ear));
                remaining.RemoveAt(ear);
            }
            return triangles;
        }

        // Taking the ear with the shortest cut avoids long slivers, which are slow to rasterise.
        private static int FindBestEar(IReadOnlyList<Vector2> outline, List<int> remaining)
        {
            int best = -1;
            float bestLength = float.MaxValue;
            for (int i = 0; i < remaining.Count; i++)
            {
                float length = (outline[Next(remaining, i)] - outline[Previous(remaining, i)]).sqrMagnitude;
                if (length >= bestLength || !IsEar(outline, remaining, i)) continue;
                best = i;
                bestLength = length;
            }

            if (best < 0) throw new InvalidOperationException("The outline crosses itself.");
            return best;
        }

        private static bool IsEar(IReadOnlyList<Vector2> outline, List<int> remaining, int corner)
        {
            Vector2 a = outline[Previous(remaining, corner)];
            Vector2 b = outline[remaining[corner]];
            Vector2 c = outline[Next(remaining, corner)];
            if (Cross(b - a, c - b) <= 0f) return false;

            foreach (int index in remaining)
            {
                Vector2 p = outline[index];
                if (p == a || p == b || p == c) continue;
                if (Cross(b - a, p - a) >= 0f && Cross(c - b, p - b) >= 0f && Cross(a - c, p - c) >= 0f) return false;
            }
            return true;
        }

        private static float SignedArea(IReadOnlyList<Vector2> outline)
        {
            float area = 0f;
            for (int i = 0; i < outline.Count; i++) area += Cross(outline[i], outline[(i + 1) % outline.Count]);
            return area * 0.5f;
        }

        private static int Previous(List<int> loop, int i) => loop[(i + loop.Count - 1) % loop.Count];
        private static int Next(List<int> loop, int i) => loop[(i + 1) % loop.Count];
        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
