using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Every material except the balls, saved together with its textures. All of them are plain URP Lit.
    /// Only the balls fully mirror their surroundings. On everything else that would mostly be the bright cloth,
    /// seen as a teal film on dark wood and as bright dots along edges at a flat angle.
    /// </summary>
    public sealed class ArtMaterials
    {
        private const float GlowIntensity = 6f;

        /// <summary>Turns the brown wood texture into a darker red one.</summary>
        private static readonly Color MahoganyTint = new Color(1f, 0.5f, 0.52f);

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
        public readonly Material Panelling;
        public readonly Material Floor;
        public readonly Material Glove;
        public readonly Material Skin;
        public readonly Material RackedCue;
        public readonly Material SnookerCloth;
        public readonly Material SnookerCushion;
        public readonly Material Mahogany;
        public readonly Material SideMahogany;
        public readonly Material Net;

        private readonly Texture2D clothTexture;
        private readonly Texture2D weave;
        private readonly Texture2D weaveShade;

        public ArtMaterials()
        {
            clothTexture = ArtAssets.SaveTexture("Cloth", SurfaceTextures.ClothSize, SurfaceTextures.PaintCloth());
            weave = ArtAssets.SaveTexture("ClothWeave", SurfaceTextures.WeaveSize, SurfaceTextures.PaintWeaveNormals(), TextureKind.NormalMap);
            weaveShade = ArtAssets.SaveTexture("ClothWeaveShade", SurfaceTextures.WeaveSize, SurfaceTextures.PaintWeaveShade());
            Cloth = SaveCloth("Cloth", Palette.Cloth);
            Cushion = SaveCloth("Cushion", Palette.Cushion);
            SnookerCloth = SaveCloth("SnookerCloth", Palette.SnookerCloth);
            SnookerCushion = SaveCloth("SnookerCushion", Palette.SnookerCushion);

            Texture2D black = ArtAssets.SaveTexture("Black", 4, new Color[16]);
            Texture2D woodTexture = ArtAssets.SaveTexture("Wood", SurfaceTextures.WoodWidth, SurfaceTextures.PaintWood());
            Wood = ArtAssets.SaveMaterial("Wood", woodTexture, material => MakePolished(material, black));
            SideWood = ArtAssets.SaveMaterial("SideWood", woodTexture, material => MakeDullWood(material, Color.white * 0.8f));
            Mahogany = ArtAssets.SaveMaterial("Mahogany", woodTexture, material =>
            {
                MakePolished(material, black, 0.99f); // cool reflections would turn the red wood purple
                material.color = MahoganyTint;
            });
            SideMahogany = ArtAssets.SaveMaterial("SideMahogany", woodTexture, material => MakeDullWood(material, MahoganyTint * 0.8f));
            DarkWood = ArtAssets.SaveMaterial("DarkWood", woodTexture, material => MakeDullWood(material, Color.white * 0.45f));

            Texture2D trimTexture = ArtAssets.SaveTexture("Trim", TrimSheet.Width, TrimSheet.Paint(), TextureKind.TrimSheet);
            Trim = ArtAssets.SaveMaterial("Trim", trimTexture, material => MakePolished(material, black));
            Matte = ArtAssets.SaveMaterial("Matte", trimTexture, RemoveGloss);
            Glow = ArtAssets.SaveMaterial("Glow", trimTexture, material => MakeEmissive(material, Color.black, trimTexture, GlowIntensity));

            Texture2D net = ArtAssets.SaveTexture("Net", SurfaceTextures.NetSize, SurfaceTextures.PaintNet());
            Net = ArtAssets.SaveMaterial("Net", net, RemoveGloss);

            Glove = ArtAssets.SaveMaterial("Glove", weaveShade, material =>
            {
                MakeFabric(material, Palette.Room * 3.4f, weave);
                material.SetFloat("_Smoothness", 0.38f); // stretch fabric has a soft sheen
            });
            Skin = ArtAssets.SaveMaterial("Skin", null, material =>
            {
                material.color = Color.Lerp(Color.Lerp(Palette.Ivory, Palette.Wood, 0.38f), Palette.Danger, 0.15f);
                material.SetFloat("_Smoothness", 0.35f);
                material.SetFloat("_EnvironmentReflections", 0f);
                material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            });

            Texture2D cueTexture = ArtAssets.SaveTexture("Cue", CueArt.TextureWidth, CueArt.Paint());
            Cue = ArtAssets.SaveMaterial("Cue", cueTexture, material => MakePolished(material, black, 0.7f));

            // What the wall lamps would light glows a little in its own colours instead; the floor least of all.
            RackedCue = ArtAssets.SaveMaterial("RackedCue", cueTexture, material => MakeEmissive(material, Color.white * 0.5f, cueTexture, 0.12f));
            Panelling = ArtAssets.SaveMaterial("Panelling", woodTexture, material => MakeEmissive(material, Color.white * 0.45f, woodTexture, 0.17f));
            Floor = ArtAssets.SaveMaterial("Floor", woodTexture, material => MakeEmissive(material, Color.white * 0.8f, woodTexture, 0.05f));

            Texture2D light = ArtAssets.SaveTexture("WallLight", WallTextures.LightWidth, WallTextures.PaintLight());
            Wall = ArtAssets.SaveMaterial("Wall", null, material => MakeEmissive(material, Palette.Cushion * 0.45f, light, 1f));
            Texture2D prints = ArtAssets.SaveTexture("Prints", WallTextures.PrintsWidth, WallTextures.PaintPrints());
            Prints = ArtAssets.SaveMaterial("Prints", prints, material => MakeEmissive(material, Color.black, prints, 0.17f));
        }

        /// <summary>In the order of the submeshes in TableArt.</summary>
        public Material[] ForTable => new[] { Cloth, Cushion, Wood, Trim, SideWood, Matte };

        public Material[] ForSnookerTable => new[] { SnookerCloth, SnookerCushion, Mahogany, Trim, SideMahogany, Matte, Net };

        /// <summary>The same table in the background, without anything that mirrors.</summary>
        public Material[] ForDistantTable => new[] { Cloth, Cushion, SideWood, Matte, SideWood, Matte };

        /// <summary>In the order of the submeshes in RoomParts.</summary>
        public Material[] ForRoom => new[] { DarkWood, Matte, Glow, Wall, Prints, Panelling, Floor };

        /// <summary>In the order of the submeshes in HandArt.</summary>
        public Material[] ForHand => new[] { Glove, Skin, Matte };

        /// <summary>In the order of the overhead submeshes in LampArt.</summary>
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
        /// <remarks>
        /// The textures are colourless, so the base colour of the material is all it takes to change the cloth.
        /// Cushions look right at about 80% of the brightness of the bed.
        /// </remarks>
        private Material SaveCloth(string name, Color tint)
        {
            return ArtAssets.SaveMaterial(name, clothTexture, material =>
            {
                material.color = tint;
                material.SetTexture("_DetailNormalMap", weave);
                material.SetFloat("_DetailNormalMapScale", 0.5f);
                material.SetTexture("_DetailAlbedoMap", weaveShade);
                material.SetTextureScale("_DetailAlbedoMap", Vector2.one * SurfaceTextures.WeaveRepeats); // tiles both detail maps
                material.EnableKeyword("_DETAIL_MULX2");
                RemoveGloss(material);
            });
        }

        /// <summary>The weave of the cloth in miniature, for models mapped in metres.</summary>
        private static void MakeFabric(Material material, Color tint, Texture2D weave)
        {
            const float tile = 0.035f;
            material.color = tint;
            material.mainTextureScale = Vector2.one / tile;
            material.SetTexture("_BumpMap", weave);
            material.SetFloat("_BumpScale", 0.6f);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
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

        /// <summary>
        /// Smoothness comes from the alpha of the texture. The lamps give full highlights, but surrounding light
        /// and reflections are mostly held back; "occlusion" is the setting in URP that dims just those two.
        /// </summary>
        /// <param name="held">How much of the surrounding light is held back, 0..1.</param>
        private static void MakePolished(Material material, Texture2D black, float held = 0.95f)
        {
            material.SetTexture("_OcclusionMap", black);
            material.SetFloat("_OcclusionStrength", held);
            material.EnableKeyword("_OCCLUSIONMAP");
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
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }
    }
}
