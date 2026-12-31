using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>Smooth random values from 0 to 1 that repeat after a whole number of cells, for tileable textures.</summary>
    public static class TileNoise
    {
        public static float Value(float x, float y, int periodX, int periodY)
        {
            int cellX = Mathf.FloorToInt(x);
            int cellY = Mathf.FloorToInt(y);
            float blendX = Mathf.SmoothStep(0f, 1f, x - cellX);
            float blendY = Mathf.SmoothStep(0f, 1f, y - cellY);

            float bottom = Mathf.Lerp(Cell(cellX, cellY), Cell(cellX + 1, cellY), blendX);
            float top = Mathf.Lerp(Cell(cellX, cellY + 1), Cell(cellX + 1, cellY + 1), blendX);
            return Mathf.Lerp(bottom, top, blendY);

            float Cell(int cx, int cy) => Hash(cx % periodX, cy % periodY);
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
