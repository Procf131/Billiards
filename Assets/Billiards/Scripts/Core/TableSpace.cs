using UnityEngine;

namespace Billiards.Core
{
    /// <summary>Converts between 2D table space and the 3D world. The cloth surface is world y = 0.</summary>
    public static class TableSpace
    {
        public static Vector3 ToWorld(Vector2 tablePoint, float height = 0f)
        {
            return new Vector3(tablePoint.x, height, tablePoint.y);
        }

        public static Vector2 ToTable(Vector3 worldPoint)
        {
            return new Vector2(worldPoint.x, worldPoint.z);
        }
    }
}
