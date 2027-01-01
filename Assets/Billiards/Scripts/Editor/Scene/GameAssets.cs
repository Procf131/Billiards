using System;
using System.IO;
using Billiards.Core;
using Billiards.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The hand-tunable assets next to the generated art. They are created once and then left alone,
    /// so values changed in the Inspector survive a scene rebuild.
    /// </summary>
    internal static class GameAssets
    {
        public const string SettingsFolder = "Assets/Billiards/Settings";
        private const string PrefabFolder = "Assets/Billiards/Prefabs";
        private const string ArtFolder = "Assets/Billiards/Art/Generated";
        private static readonly string[] SnookerColours = { "Yellow", "Green", "Brown", "Blue", "Pink", "Black" };
        private const string UiFolder = "Assets/Billiards/UI";

        public static void CreateFolders()
        {
            Directory.CreateDirectory(SettingsFolder);
            Directory.CreateDirectory(PrefabFolder);
            AssetDatabase.Refresh();
        }

        public static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"No {typeof(T).Name} at {path}");
            return asset;
        }

        public static GameObject SpawnArt(string name)
        {
            return (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"{ArtFolder}/Prefabs/{name}.prefab"));
        }

        public static Material[] BallMaterials()
        {
            var materials = new Material[BallSet.PoolCount];
            for (int id = 0; id < materials.Length; id++)
            {
                materials[id] = Load<Material>($"{ArtFolder}/Materials/Ball_{id:00}.mat");
            }
            return materials;
        }

        /// <summary>Indexed by the ball numbers of SnookerSet: the reds share one material.</summary>
        public static Material[] SnookerMaterials()
        {
            var materials = new Material[SnookerSet.Count];
            for (int id = 0; id < materials.Length; id++)
            {
                string name = id == BallSet.Cue ? "Cue" : SnookerSet.IsRed(id) ? "Red" : SnookerColours[id - SnookerSet.Yellow];
                materials[id] = Load<Material>($"{ArtFolder}/Materials/Snooker_{name}.mat");
            }
            return materials;
        }

        public static PhysicsConfig Physics()
        {
            return LoadOrCreate($"{SettingsFolder}/Physics.asset", ScriptableObject.CreateInstance<PhysicsConfig>);
        }

        /// <summary>Aim lines and rings: unlit, transparent, coloured per vertex.</summary>
        public static Material LineMaterial()
        {
            return LoadOrCreate($"{SettingsFolder}/Lines.mat", () => new Material(Shader.Find("Sprites/Default")));
        }

        /// <summary>The cue's own look, but see-through: for views in which the cue would cover everything.</summary>
        public static Material FadedCue()
        {
            return LoadOrCreate($"{SettingsFolder}/FadedCue.mat", () =>
            {
                var material = new Material(Load<Material>($"{ArtFolder}/Materials/Cue.mat"));
                material.SetFloat("_Surface", 1f); // transparent
                material.SetFloat("_ZWrite", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
                return material;
            });
        }

        public static VisualTreeAsset Hud()
        {
            return Load<VisualTreeAsset>($"{UiFolder}/Hud.uxml");
        }

        public static PanelSettings Panel()
        {
            return LoadOrCreate($"{SettingsFolder}/HudPanel.asset", () =>
            {
                var panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.themeStyleSheet = Load<ThemeStyleSheet>($"{UiFolder}/BilliardsTheme.tss");
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1920, 1080);
                panel.screenMatchMode = PanelScreenMatchMode.Expand; // never less than 1920x1080 units of room
                return panel;
            });
        }

        /// <summary>The generated ball model, its contact shadow and the script that moves both.</summary>
        public static BallView BallPrefab()
        {
            string path = $"{PrefabFolder}/Ball.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<BallView>(path);
            if (existing != null) return existing;

            var ball = new GameObject("Ball");
            GameObject body = SpawnArt("Ball");
            body.name = "Body";
            body.transform.SetParent(ball.transform);

            var view = ball.AddComponent<BallView>();
            Wiring.Set(view, "body", body.GetComponent<Renderer>());
            Wiring.Set(view, "contactShadow", ContactShadow.AddTo(ball));
            Wiring.Set(view, "wildLook", WildLook.AddTo(ball));
            PrefabUtility.SaveAsPrefabAsset(ball, path);
            UnityEngine.Object.DestroyImmediate(ball);
            return Load<BallView>(path);
        }

        public static T LoadOrCreate<T>(string path, Func<T> create) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
