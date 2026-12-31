using Billiards.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Billiards.EditorTools
{
    /// <summary>One warm lamp over the table, a cool dark room around it, and light post-processing.</summary>
    internal static class LightingBuilder
    {
        private const string ProfilePath = "Assets/Billiards/Settings/TableVolume.asset";

        // Covers the table from the top-down camera, 4-5 m up, and the near part of the room in the low view.
        private const float ShadowDistance = 7f;

        // Where RoomArt hangs the three shades.
        private const float ShadeSpacing = 0.56f;
        private const float ShadeHeight = 0.78f;

        public static void Build()
        {
            BuildLamp();
            SetAmbient();
            BuildVolume();
            TuneRenderPipeline();
        }

        // One spot per shade, just below it. Three overlapping lights soften the line between the lit and the
        // dark side of a ball, brighten the middle of the table and give everything the triple shadow of a real one.
        private static void BuildLamp()
        {
            var lamp = new GameObject("Table Lamp");
            for (int i = -1; i <= 1; i++)
            {
                Light light = AddSpot(lamp, new Vector3(i * ShadeSpacing, ShadeHeight, 0f), 0.95f);
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.9f;
                light.shadowNearPlane = 0.05f;
            }

            AddSpot(new GameObject("Second Table Lamp"), new Vector3(3.2f, ShadeHeight, -0.35f), 0.45f);
        }

        private static Light AddSpot(GameObject parent, Vector3 position, float intensity)
        {
            var light = new GameObject("Shade Light").AddComponent<Light>();
            light.transform.SetParent(parent.transform);
            light.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));
            light.type = LightType.Spot;
            light.color = Palette.LampLight;
            light.intensity = intensity;
            light.range = 4f;
            light.spotAngle = 150f;
            light.innerSpotAngle = 80f;
            return light;
        }

        // Light that bounced around: cool from above, and cloth-coloured from below, which is what keeps the
        // undersides of the balls and the cushion faces from going black.
        private static void SetAmbient()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.30f, 0.32f);
            RenderSettings.ambientEquatorColor = new Color(0.33f, 0.34f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.60f, 0.58f);
            RenderSettings.fog = false;
        }

        private static void BuildVolume()
        {
            var volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = LoadOrCreateProfile();
        }

        private static VolumeProfile LoadOrCreateProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (existing != null) return existing;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);

            var bloom = Add<Bloom>(profile);
            bloom.intensity.Override(0.25f);
            bloom.threshold.Override(1.1f);

            Add<Vignette>(profile).intensity.Override(0.24f);

            var color = Add<ColorAdjustments>(profile);
            color.saturation.Override(8f);
            color.contrast.Override(6f);

            AssetDatabase.SaveAssets();
            return profile;
        }

        // Volume components are sub-assets of the profile; without AddObjectToAsset they are lost on reload.
        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static void TuneRenderPipeline()
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            pipeline.shadowDistance = ShadowDistance;
            pipeline.shadowCascadeCount = 1;
            pipeline.msaaSampleCount = 4;
            EditorUtility.SetDirty(pipeline);

            var settings = new SerializedObject(pipeline);
            settings.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
            settings.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 2048;
            settings.ApplyModifiedPropertiesWithoutUndo();

            Object renderer = settings.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
            foreach (ScriptableRendererFeature feature in ((ScriptableRendererData)renderer).rendererFeatures)
            {
                if (feature.name == "ScreenSpaceAmbientOcclusion") TuneAmbientOcclusion(feature);
            }
        }

        // The template's radius of 30 cm suits a street, not a table: it smears blotches over the balls.
        private static void TuneAmbientOcclusion(ScriptableRendererFeature feature)
        {
            var settings = new SerializedObject(feature);
            settings.FindProperty("m_Settings.Radius").floatValue = 0.05f;
            settings.FindProperty("m_Settings.Intensity").floatValue = 1.5f;
            settings.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.2f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
