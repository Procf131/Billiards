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

        // Has to reach the cloth from the top-down camera, which hangs 7 m above the snooker table.
        private const float ShadowDistance = 10f;

        // Just below the undersides of the lamps that LampArt builds.
        private const float LampHeight = 0.78f;

        /// <summary>Everything that is the same for every table.</summary>
        public static void Build()
        {
            SetAmbient();
            BuildVolume();
            TuneRenderPipeline();
        }

        /// <summary>
        /// One spot per position along the table. Overlapping lights soften the line between the lit and the dark
        /// side of a ball, brighten the middle of the table and give everything the multiple shadows of a real one.
        /// </summary>
        public static void AddLamp(GameObject tableSet, float[] positions, float intensity)
        {
            var lamp = new GameObject("Table Lamp");
            lamp.transform.SetParent(tableSet.transform);
            foreach (float x in positions)
            {
                Light light = AddSpot(lamp, new Vector3(x, LampHeight, 0f), intensity);
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.9f;
                light.shadowNearPlane = 0.05f;
            }
        }

        /// <summary>A weak light over a table in the background, without shadows.</summary>
        public static void AddDistantLamp(GameObject tableSet, Vector3 table)
        {
            AddSpot(tableSet, table + Vector3.up * LampHeight, 0.45f).name = "Second Table Lamp";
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
            RenderSettings.ambientGroundColor = new Color(0.62f, 0.74f, 0.72f);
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

        // The template's radius of 30 cm suits a street, not a table. And it must stay weak: the lower half of every
        // ball is close to the cloth and would turn dark and blotchy. Balls have their own contact shadow.
        private static void TuneAmbientOcclusion(ScriptableRendererFeature feature)
        {
            var settings = new SerializedObject(feature);
            settings.FindProperty("m_Settings.Radius").floatValue = 0.05f;
            settings.FindProperty("m_Settings.Intensity").floatValue = 0.6f;
            settings.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.2f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
