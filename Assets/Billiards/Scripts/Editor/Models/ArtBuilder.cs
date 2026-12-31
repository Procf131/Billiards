using Billiards.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billiards.EditorTools
{
    /// <summary>One command that regenerates every model, texture, material and prefab in the project.</summary>
    public static class ArtBuilder
    {
        private const string HiddenFromTopDown = "HiddenFromTopDown";

        [MenuItem("Billiards/Rebuild Art")]
        public static void BuildAll()
        {
            ArtAssets.CreateFolders();

            var materials = new ArtMaterials();
            BuildBalls();
            Mesh table = BuildTable(materials);
            Mesh cue = BuildCue(materials);
            BuildRoom(table, cue, materials);

            AssetDatabase.SaveAssets();
        }

        private static void BuildBalls()
        {
            Mesh mesh = ArtAssets.SaveMesh("Ball", BallArt.Build);
            var materials = new Material[BallSet.PoolCount];
            for (int id = 0; id < BallSet.PoolCount; id++)
            {
                string name = $"Ball_{id:00}";
                Texture2D texture = ArtAssets.SaveTexture(name, BallArt.TextureWidth, BallArt.Paint(id));
                materials[id] = ArtAssets.SaveMaterial(name, texture, ArtMaterials.MakeBall);
            }
            ArtAssets.SavePrefab("Ball", root => ArtAssets.SetModel(root, mesh, ShadowCastingMode.On, materials[BallSet.Cue]));
        }

        private static Mesh BuildTable(ArtMaterials materials)
        {
            Mesh mesh = ArtAssets.SaveMesh("Table", TableArt.Build, true);
            ArtAssets.SavePrefab("Table", root =>
            {
                ArtAssets.SetModel(root, mesh, ShadowCastingMode.On, materials.ForTable);
                MarkStatic(root);
            });
            return mesh;
        }

        private static Mesh BuildCue(ArtMaterials materials)
        {
            Mesh mesh = ArtAssets.SaveMesh("Cue", CueArt.Build);
            ArtAssets.SavePrefab("Cue", root => ArtAssets.SetModel(root, mesh, ShadowCastingMode.On, materials.Cue));
            return mesh;
        }

        private static void BuildRoom(Mesh table, Mesh cue, ArtMaterials materials)
        {
            Mesh roomMesh = ArtAssets.SaveMesh("Room", RoomArt.BuildRoom);
            Mesh overheadMesh = ArtAssets.SaveMesh("RoomOverhead", RoomArt.BuildOverhead);

            ArtAssets.SavePrefab("Room", root =>
            {
                ArtAssets.SetModel(root, roomMesh, ShadowCastingMode.On, materials.ForRoom);
                MarkStatic(root);

                // No shadows: the lights sit inside or above the lamp and must not be blocked by it.
                GameObject overhead = ArtAssets.GetOrAddChild(root, HiddenFromTopDown);
                ArtAssets.SetModel(overhead, overheadMesh, ShadowCastingMode.Off, materials.ForOverhead);
                MarkStatic(overhead);

                Pose[] cues = RoomArt.RackedCues();
                for (int i = 0; i < cues.Length; i++) AddCopy(root, $"RackCue{i + 1}", cues[i], cue, materials.Cue);
                AddCopy(root, "SecondTable", RoomArt.SecondTable, table, materials.ForDistantTable);
            });
        }

        /// <summary>Repeats a finished model inside the room, sharing its mesh.</summary>
        private static void AddCopy(GameObject parent, string name, Pose pose, Mesh mesh, params Material[] materials)
        {
            GameObject copy = ArtAssets.GetOrAddChild(parent, name);
            copy.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
            ArtAssets.SetModel(copy, mesh, ShadowCastingMode.On, materials);
            MarkStatic(copy);
        }

        private static void MarkStatic(GameObject target)
        {
            GameObjectUtility.SetStaticEditorFlags(target, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        }
    }
}
