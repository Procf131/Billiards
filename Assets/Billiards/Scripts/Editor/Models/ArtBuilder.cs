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
        private const float GlowIntensity = 6f;

        [MenuItem("Billiards/Rebuild Art")]
        public static void BuildAll()
        {
            ArtAssets.CreateFolders();

            Texture2D trimTexture = ArtAssets.SaveTexture("Trim", TrimSheet.Width, TrimSheet.Paint(), TextureKind.TrimSheet);
            Texture2D woodTexture = ArtAssets.SaveTexture("Wood", SurfaceTextures.WoodWidth, SurfaceTextures.PaintWood());
            Material trim = ArtAssets.SaveMaterial("Trim", trimTexture, UseSmoothnessFromAlpha);
            Material glow = ArtAssets.SaveMaterial("Glow", trimTexture, material => MakeGlow(material, trimTexture));
            Material wood = ArtAssets.SaveMaterial("Wood", woodTexture, UseSmoothnessFromAlpha);
            Material darkWood = ArtAssets.SaveMaterial("DarkWood", woodTexture, material =>
            {
                UseSmoothnessFromAlpha(material);
                material.color = new Color(0.45f, 0.45f, 0.48f);
                material.SetFloat("_Smoothness", 0.55f); // scales the alpha: worn varnish
            });

            BuildBalls();
            GameObject table = BuildTable(wood, trim);
            GameObject cue = BuildCue(trim);
            BuildRoom(table, cue, darkWood, trim, glow);

            AssetDatabase.SaveAssets();
        }

        private static void BuildBalls()
        {
            Mesh mesh = ArtAssets.SaveMesh("Ball", BallArt.Build);
            var materials = new Material[BallSet.Count];
            for (int id = 0; id < BallSet.Count; id++)
            {
                string name = $"Ball_{id:00}";
                Texture2D texture = ArtAssets.SaveTexture(name, BallArt.TextureWidth, BallArt.Paint(id));
                materials[id] = ArtAssets.SaveMaterial(name, texture, MakeBall);
            }
            ArtAssets.SavePrefab("Ball", root => ArtAssets.SetModel(root, mesh, ShadowCastingMode.On, materials[BallSet.Cue]));
        }

        private static GameObject BuildTable(Material wood, Material trim)
        {
            Texture2D clothTexture = ArtAssets.SaveTexture("Cloth", SurfaceTextures.ClothSize, SurfaceTextures.PaintCloth());
            Texture2D weave = ArtAssets.SaveTexture("ClothWeave", SurfaceTextures.WeaveSize, SurfaceTextures.PaintWeaveNormals(), TextureKind.NormalMap);
            Texture2D weaveShade = ArtAssets.SaveTexture("ClothWeaveShade", SurfaceTextures.WeaveSize, SurfaceTextures.PaintWeaveShade());
            Material cloth = ArtAssets.SaveMaterial("Cloth", clothTexture, material => MakeCloth(material, Palette.Cloth, weave, weaveShade));
            Material cushion = ArtAssets.SaveMaterial("Cushion", clothTexture, material => MakeCloth(material, Palette.Cushion, weave, weaveShade));

            Mesh mesh = ArtAssets.SaveMesh("Table", TableArt.Build, true);
            return ArtAssets.SavePrefab("Table", root =>
            {
                ArtAssets.SetModel(root, mesh, ShadowCastingMode.On, cloth, cushion, wood, trim);
                MarkStatic(root);
            });
        }

        private static GameObject BuildCue(Material trim)
        {
            Mesh mesh = ArtAssets.SaveMesh("Cue", CueArt.Build);
            return ArtAssets.SavePrefab("Cue", root => ArtAssets.SetModel(root, mesh, ShadowCastingMode.On, trim));
        }

        private static void BuildRoom(GameObject table, GameObject cue, Material darkWood, Material trim, Material glow)
        {
            Mesh roomMesh = ArtAssets.SaveMesh("Room", RoomArt.BuildRoom);
            Mesh overheadMesh = ArtAssets.SaveMesh("RoomOverhead", RoomArt.BuildOverhead);

            ArtAssets.SavePrefab("Room", root =>
            {
                ArtAssets.SetModel(root, roomMesh, ShadowCastingMode.On, darkWood, trim, glow);
                MarkStatic(root);

                // No shadows: the lights sit inside or above the lamp and must not be blocked by it.
                GameObject overhead = ArtAssets.GetOrAddChild(root, HiddenFromTopDown);
                ArtAssets.SetModel(overhead, overheadMesh, ShadowCastingMode.Off, trim, glow);
                MarkStatic(overhead);

                Pose[] cues = RoomArt.RackedCues();
                for (int i = 0; i < cues.Length; i++)
                {
                    AddCopy(root, $"RackCue{i + 1}", cue, cues[i]);
                }
                AddCopy(root, "SecondTable", table, RoomArt.SecondTable);
            });
        }

        /// <summary>Repeats a finished model inside the room, sharing its mesh and materials.</summary>
        private static void AddCopy(GameObject parent, string name, GameObject model, Pose pose)
        {
            GameObject copy = ArtAssets.GetOrAddChild(parent, name);
            copy.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
            ArtAssets.SetModel(copy, model.GetComponent<MeshFilter>().sharedMesh, ShadowCastingMode.On,
                model.GetComponent<MeshRenderer>().sharedMaterials);
            MarkStatic(copy);
        }

        private static void MakeBall(Material material)
        {
            material.SetFloat("_Smoothness", 0.93f);

            // A ball is only a few shadow-map texels wide, so shadows on it turn into speckles.
            material.SetFloat("_ReceiveShadows", 0f);
            material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        }

        /// <summary>Cloth has no gloss at all, not even at the flat angles of the sights view.</summary>
        private static void MakeCloth(Material material, Color tint, Texture2D weave, Texture2D weaveShade)
        {
            material.color = tint;
            material.SetTexture("_DetailNormalMap", weave);
            material.SetFloat("_DetailNormalMapScale", 0.5f);
            material.SetTexture("_DetailAlbedoMap", weaveShade);
            material.SetTextureScale("_DetailAlbedoMap", Vector2.one * SurfaceTextures.WeaveRepeats); // tiles both detail maps
            material.EnableKeyword("_DETAIL_MULX2");

            material.SetFloat("_Smoothness", 0.05f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }

        private static void UseSmoothnessFromAlpha(Material material)
        {
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 1f);
            material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        }

        private static void MakeGlow(Material material, Texture2D colors)
        {
            material.color = Color.black;
            material.SetFloat("_Smoothness", 0f);
            material.SetTexture("_EmissionMap", colors);
            material.SetColor("_EmissionColor", Color.white * GlowIntensity);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // URP switches emission off without a GI flag
            material.EnableKeyword("_EMISSION");
        }

        private static void MarkStatic(GameObject target)
        {
            GameObjectUtility.SetStaticEditorFlags(target, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        }
    }
}
