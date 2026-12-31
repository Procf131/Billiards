using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Every material except the balls, saved together with its textures. All of them are plain URP Lit.
    /// Only surfaces next to the cloth mirror their surroundings: anywhere else the reflections would show
    /// the wrong picture, as teal sides and as bright dots along edges seen at a flat angle.
    /// </summary>
    public sealed class ArtMaterials
    {
        private const float GlowIntensity = 6f;

        public readonly Material Cloth;
        public readonly Material Cushion;
        public readonly Material Wood;
        public readonly Material SideWood;
        public readonly Material DarkWood;
        public readonly Material Trim;
        public readonly Material Matte;
        public readonly Material Glow;
        public readonly Material Cue;
        public readonly Material Wall;
        public readonly Material Prints;

        public ArtMaterials()
        {
            Texture2D clothTexture = ArtAssets.SaveTexture("Cloth", SurfaceTextures.ClothSize, SurfaceTextures.PaintCloth());
            Texture2D weave = ArtAssets.SaveTexture("ClothWeave", SurfaceTextures.WeaveSize, SurfaceTextures.PaintWeaveNormals(), TextureKind.NormalMap);
            Texture2D weaveShade = ArtAssets.SaveTexture("ClothWeaveShade", SurfaceTextures.WeaveSize, SurfaceTextures.PaintWeaveShade());
            Cloth = ArtAssets.SaveMaterial("Cloth", clothTexture, material => MakeCloth(material, Palette.Cloth, weave, weaveShade));
            Cushion = ArtAssets.SaveMaterial("Cushion", clothTexture, material => MakeCloth(material, Palette.Cushion, weave, weaveShade));

            Texture2D woodTexture = ArtAssets.SaveTexture("Wood", SurfaceTextures.WoodWidth, SurfaceTextures.PaintWood());
            Wood = ArtAssets.SaveMaterial("Wood", woodTexture, UseSmoothnessFromAlpha);
            SideWood = ArtAssets.SaveMaterial("SideWood", woodTexture, material => MakeDullWood(material, Color.white * 0.8f));
            DarkWood = ArtAssets.SaveMaterial("DarkWood", woodTexture, material => MakeDullWood(material, Color.white * 0.45f));

            Texture2D trimTexture = ArtAssets.SaveTexture("Trim", TrimSheet.Width, TrimSheet.Paint(), TextureKind.TrimSheet);
            Trim = ArtAssets.SaveMaterial("Trim", trimTexture, UseSmoothnessFromAlpha);
            Matte = ArtAssets.SaveMaterial("Matte", trimTexture, RemoveGloss);
            Glow = ArtAssets.SaveMaterial("Glow", trimTexture, material => MakeEmissive(material, Color.black, trimTexture, GlowIntensity));

            Texture2D cueTexture = ArtAssets.SaveTexture("Cue", CueArt.TextureWidth, CueArt.Paint());
            Cue = ArtAssets.SaveMaterial("Cue", cueTexture, material =>
            {
                UseSmoothnessFromAlpha(material);
                RemoveReflections(material);
            });

            Texture2D light = ArtAssets.SaveTexture("WallLight", WallTextures.LightWidth, WallTextures.PaintLight());
            Wall = ArtAssets.SaveMaterial("Wall", null, material => MakeEmissive(material, Palette.Cushion * 0.45f, light, 1f));
            Texture2D prints = ArtAssets.SaveTexture("Prints", WallTextures.PrintsWidth, WallTextures.PaintPrints());
            Prints = ArtAssets.SaveMaterial("Prints", prints, material => MakeEmissive(material, Color.black, prints, 0.17f));
        }

        /// <summary>In the order of the submeshes in TableArt.</summary>
        public Material[] ForTable => new[] { Cloth, Cushion, Wood, Trim, SideWood, Matte };

        /// <summary>The same table in the background, without anything that mirrors.</summary>
        public Material[] ForDistantTable => new[] { Cloth, Cushion, SideWood, Matte, SideWood, Matte };

        /// <summary>In the order of the submeshes in RoomParts.</summary>
        public Material[] ForRoom => new[] { DarkWood, Matte, Glow, Wall, Prints };

        /// <summary>In the order of the overhead submeshes in RoomArt.</summary>
        public Material[] ForOverhead => new[] { Matte, Glow };

        /// <summary>Balls are the glossiest things on the table; everything that moves on it mirrors the lamp.</summary>
        public static void MakeBall(Material material)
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
            RemoveGloss(material);
        }

        private static void MakeDullWood(Material material, Color tint)
        {
            material.color = tint;
            RemoveGloss(material);
        }

        private static void MakeEmissive(Material material, Color surface, Texture2D emission, float intensity)
        {
            material.color = surface;
            material.SetTexture("_EmissionMap", emission);
            material.SetColor("_EmissionColor", Color.white * intensity);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // URP switches emission off without a GI flag
            material.EnableKeyword("_EMISSION");
            RemoveGloss(material);
        }

        private static void UseSmoothnessFromAlpha(Material material)
        {
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 1f);
            material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        }

        /// <summary>
        /// Zero smoothness matters even with reflections off: URP then adds the ambient light at flat angles
        /// instead, which turns dark wood grey and draws bright dots along its edges.
        /// </summary>
        private static void RemoveGloss(Material material)
        {
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            RemoveReflections(material);
        }

        private static void RemoveReflections(Material material)
        {
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }
    }
}
