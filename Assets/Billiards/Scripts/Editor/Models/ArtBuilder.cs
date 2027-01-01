using System;
using Billiards.Core;
using Billiards.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billiards.EditorTools
{
    /// <summary>One command that regenerates every model, texture, material and prefab in the project.</summary>
    public static class ArtBuilder
    {
        private const string HiddenFromTopDown = "HiddenFromTopDown";

        /// <summary>The hand in the prefab that the high bridge uses for a steep cue.</summary>
        public const string SteepHand = "Steep";

        /// <summary>The one for a cue that comes almost straight down.</summary>
        public const string AirHand = "Air";

        [MenuItem("Billiards/Rebuild Art")]
        public static void BuildAll()
        {
            ArtAssets.CreateFolders();

            var materials = new ArtMaterials();
            BuildPoolBalls();
            SaveSnookerBalls();
            Mesh cue = BuildCue(materials);
            BuildBridgeHand(materials);
            BuildTable("Table", TableSpec.Pool, TableStyle.Pool, materials.ForTable);
            BuildTable("Table_Big", TableSpec.BigPool, TableStyle.Pool, materials.ForTable);
            BuildTable("Table_Snooker", TableSpec.Snooker, TableStyle.Snooker, materials.ForSnookerTable);

            Mesh room = ArtAssets.SaveMesh("Room", RoomArt.BuildRoom);
            Mesh secondTable = SaveTableMesh("SecondTable", TableSpec.Pool, TableStyle.DistantPool);
            void AddSecondTable(GameObject root) => AddPart(root, "SecondTable", RoomArt.SecondTable, secondTable, materials.ForDistantTable);
            BuildRoom("Room", room, ArtAssets.SaveMesh("RoomOverhead", RoomArt.BuildPoolOverhead), cue, materials, AddSecondTable);
            BuildRoom("Room_Big", room, ArtAssets.SaveMesh("RoomOverhead_Big", RoomArt.BuildBigPoolOverhead), cue, materials, AddSecondTable);
            BuildRoom("Room_Snooker", room, ArtAssets.SaveMesh("RoomOverhead_Snooker", RoomArt.BuildSnookerOverhead), cue, materials);

            AssetDatabase.SaveAssets();
        }

        private static void BuildPoolBalls()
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

        /// <summary>Only materials: every ball in the game is the same prefab. All fifteen reds share one.</summary>
        private static void SaveSnookerBalls()
        {
            (string name, int id)[] balls =
            {
                ("Cue", BallSet.Cue), ("Red", 1), ("Yellow", SnookerSet.Yellow), ("Green", SnookerSet.Green),
                ("Brown", SnookerSet.Brown), ("Blue", SnookerSet.Blue), ("Pink", SnookerSet.Pink), ("Black", SnookerSet.Black)
            };
            foreach ((string name, int id) in balls)
            {
                ArtAssets.SaveMaterial($"Snooker_{name}", null, material =>
                {
                    ArtMaterials.MakeBall(material);
                    material.color = Palette.BallColor(GameMode.Snooker, id);
                });
            }
        }

        private static void BuildTable(string name, TableSpec spec, TableStyle style, Material[] materials)
        {
            Mesh mesh = SaveTableMesh(name, spec, style);
            ArtAssets.SavePrefab(name, root =>
            {
                ArtAssets.SetModel(root, mesh, ShadowCastingMode.On, materials);
                MarkStatic(root);
            });
        }

        private static Mesh SaveTableMesh(string name, TableSpec spec, TableStyle style)
        {
            // The model builders read the table in play, like the rest of the game.
            TableSpec inPlay = Table.Spec;
            Table.Use(spec);
            try
            {
                return ArtAssets.SaveMesh(name, builder => TableArt.Build(builder, style), true);
            }
            finally
            {
                Table.Use(inPlay);
            }
        }

        private static Mesh BuildCue(ArtMaterials materials)
        {
            Mesh mesh = ArtAssets.SaveMesh("Cue", CueArt.Build);
            ArtAssets.SavePrefab("Cue", root => ArtAssets.SetModel(root, mesh, ShadowCastingMode.On, materials.Cue));
            return mesh;
        }

        /// <summary>One child per bridge, named like the enum, and two more for a steep cue. Only the first is switched on.</summary>
        private static void BuildBridgeHand(ArtMaterials materials)
        {
            (string name, HandPose pose)[] hands =
            {
                (nameof(Bridge.Open), HandPose.Open), (nameof(Bridge.HighOpen), HandPose.HighOpen), (nameof(Bridge.Closed), HandPose.Closed),
                (nameof(Bridge.Rail), HandPose.Rail), (SteepHand, HandPose.Steep), (AirHand, HandPose.Air)
            };
            Mesh arm = ArtAssets.SaveMesh("BridgeArm", builder => HandArt.BuildArm(builder, HandPose.Open), true);
            Mesh steepArm = ArtAssets.SaveMesh("BridgeArm_Steep", builder => HandArt.BuildArm(builder, HandPose.Steep), true);
            Mesh airArm = ArtAssets.SaveMesh("BridgeArm_Air", builder => HandArt.BuildArm(builder, HandPose.Air), true);
            ArtAssets.SavePrefab("BridgeHand", root =>
            {
                foreach ((string name, HandPose pose) in hands)
                {
                    GameObject hand = ArtAssets.GetOrAddChild(root, name);
                    ArtAssets.SetModel(hand, ArtAssets.SaveMesh($"Bridge_{name}", builder => HandArt.Build(builder, pose, false), true), ShadowCastingMode.On, materials.ForHand);
                    GameObject bare = ArtAssets.GetOrAddChild(hand, BridgeHandView.BareName);
                    ArtAssets.SetModel(bare, ArtAssets.SaveMesh($"Bridge_{name}_Bare", builder => HandArt.Build(builder, pose, true), true), ShadowCastingMode.On, materials.ForHand);
                    bare.SetActive(false);
                    hand.SetActive(pose == HandPose.Open);

                    GameObject armPart = ArtAssets.GetOrAddChild(hand, BridgeHandView.ArmName);
                    armPart.transform.localPosition = pose.Wrist;
                    hand.transform.SetLocalPositionAndRotation(pose.Place, pose.Turn);
                    ArtAssets.SetModel(armPart, pose == HandPose.Steep ? steepArm : pose == HandPose.Air ? airArm : arm, ShadowCastingMode.On, materials.Matte);
                }

                GameObject rest = ArtAssets.GetOrAddChild(root, nameof(Bridge.Rest));
                ArtAssets.SetModel(rest, ArtAssets.SaveMesh("Bridge_Rest", RestArt.Build, true), ShadowCastingMode.On, materials.Trim);
                rest.SetActive(false);
            });
        }

        /// <param name="addExtras">Anything only this room has.</param>
        private static void BuildRoom(string name, Mesh room, Mesh overhead, Mesh cue, ArtMaterials materials, Action<GameObject> addExtras = null)
        {
            ArtAssets.SavePrefab(name, root =>
            {
                ArtAssets.SetModel(root, room, ShadowCastingMode.On, materials.ForRoom);
                MarkStatic(root);

                // No shadows: the lights sit inside or above the lamp and must not be blocked by it.
                GameObject lamp = ArtAssets.GetOrAddChild(root, HiddenFromTopDown);
                ArtAssets.SetModel(lamp, overhead, ShadowCastingMode.Off, materials.ForOverhead);
                MarkStatic(lamp);

                Pose[] cues = RoomArt.RackedCues();
                for (int i = 0; i < cues.Length; i++) AddPart(root, $"RackCue{i + 1}", cues[i], cue, materials.RackedCue);
                addExtras?.Invoke(root);
            });
        }

        /// <summary>A model of its own inside the room prefab.</summary>
        private static void AddPart(GameObject parent, string name, Pose pose, Mesh mesh, params Material[] materials)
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
