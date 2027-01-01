using Billiards.Core;
using Billiards.Game;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>One table with everything that hangs on its size: room, lamp and reflections. There is one per kind of game.</summary>
    internal static class TableSetBuilder
    {
        /// <summary>Returns the lamps and ceilings of all sets, which block the view from above.</summary>
        public static GameObject[] BuildAll()
        {
            GameObject pool = Build("Pool", "Table", "Room", out GameObject poolOverhead);
            LightingBuilder.AddLamp(pool, new[] { -0.56f, 0f, 0.56f }, 0.95f);
            LightingBuilder.AddDistantLamp(pool, new Vector3(3.2f, 0f, -0.35f));
            ReflectionBuilder.AddTo(pool, TableSpec.Pool);
            pool.SetActive(false); // or it would show up in the reflections of the others

            GameObject bigPool = Build("BigPool", "Table_Big", "Room_Big", out GameObject bigPoolOverhead);
            LightingBuilder.AddLamp(bigPool, new[] { -LampArt.BigSpacing, 0f, LampArt.BigSpacing }, 1.1f);
            LightingBuilder.AddDistantLamp(bigPool, new Vector3(3.2f, 0f, -0.35f));
            ReflectionBuilder.AddTo(bigPool, TableSpec.BigPool);
            bigPool.SetActive(false);

            GameObject snooker = Build("Snooker", "Table_Snooker", "Room_Snooker", out GameObject snookerOverhead);
            LightingBuilder.AddLamp(snooker, new[] { -1.4f, -0.5f, 0.5f, 1.4f }, 1.05f);
            ReflectionBuilder.AddTo(snooker, TableSpec.Snooker);
            snooker.SetActive(false);
            pool.SetActive(true);

            var sets = new GameObject("Tables").AddComponent<TableSets>();
            Wiring.Set(sets, "pool", pool);
            Wiring.Set(sets, "bigPool", bigPool);
            Wiring.Set(sets, "snooker", snooker);
            pool.transform.SetParent(sets.transform);
            bigPool.transform.SetParent(sets.transform);
            snooker.transform.SetParent(sets.transform);
            return new[] { poolOverhead, bigPoolOverhead, snookerOverhead };
        }

        private static GameObject Build(string name, string tableArt, string roomArt, out GameObject overhead)
        {
            var set = new GameObject(name);
            GameAssets.SpawnArt(tableArt).transform.SetParent(set.transform);
            GameObject room = GameAssets.SpawnArt(roomArt);
            room.transform.SetParent(set.transform);
            overhead = room.transform.Find("HiddenFromTopDown").gameObject;
            return set;
        }
    }
}
