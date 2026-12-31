using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billiards.EditorTools
{
    public enum TextureKind
    {
        Color,
        NormalMap,

        /// <summary>Tiny and uncompressed, without mipmaps because those would mix the bands.</summary>
        TrimSheet
    }

    /// <summary>
    /// Writes generated art to disk. Existing assets are changed in place, never deleted and recreated,
    /// so their GUIDs and every reference from scenes survive a rebuild.
    /// </summary>
    public static class ArtAssets
    {
        private const string Root = "Assets/Billiards/Art/Generated";

        public static void CreateFolders()
        {
            foreach (string folder in new[] { "Meshes", "Textures", "Materials", "Prefabs" })
            {
                Directory.CreateDirectory($"{Root}/{folder}");
            }
            AssetDatabase.Refresh();
        }

        /// <param name="hasTangents">Needed only by meshes whose material has a normal map.</param>
        public static Mesh SaveMesh(string name, Action<MeshBuilder> build, bool hasTangents = false)
        {
            var builder = new MeshBuilder();
            build(builder);

            Mesh mesh = LoadOrCreate($"{Root}/Meshes/{name}.asset", () => new Mesh());
            builder.WriteTo(mesh);
            if (hasTangents) mesh.RecalculateTangents();
            MeshUtility.Optimize(mesh);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Texture2D SaveTexture(string name, int width, Color[] pixels, TextureKind kind = TextureKind.Color)
        {
            string path = $"{Root}/Textures/{name}.png";
            byte[] png = EncodePng(width, pixels);
            bool isUpToDate = File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(png);
            if (!isUpToDate)
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool isTrimSheet = kind == TextureKind.TrimSheet;
            importer.textureType = kind == TextureKind.NormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.mipmapEnabled = !isTrimSheet;
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter; // keeps small ball numbers sharp
            importer.anisoLevel = isTrimSheet ? 1 : 8;
            importer.textureCompression = isTrimSheet
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.CompressedHQ;
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Material SaveMaterial(string name, Texture2D texture, Action<Material> configure)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material = LoadOrCreate($"{Root}/Materials/{name}.mat", () => new Material(shader));
            material.shader = shader;
            material.mainTexture = texture;
            configure(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Opens the prefab (or starts a new one), lets the caller edit it and saves it.</summary>
        public static GameObject SavePrefab(string name, Action<GameObject> edit)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            bool exists = File.Exists(path);
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
            edit(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);

            if (exists) PrefabUtility.UnloadPrefabContents(root);
            else UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        public static void SetModel(GameObject target, Mesh mesh, ShadowCastingMode shadows, params Material[] materials)
        {
            GetOrAdd<MeshFilter>(target).sharedMesh = mesh;
            var renderer = GetOrAdd<MeshRenderer>(target);
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = shadows;
        }

        /// <summary>Reuses the child with this name, so scene references to it stay valid.</summary>
        public static GameObject GetOrAddChild(GameObject parent, string name)
        {
            Transform child = parent.transform.Find(name);
            if (child != null) return child.gameObject;

            var created = new GameObject(name);
            created.transform.SetParent(parent.transform, false);
            return created;
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            return target.TryGetComponent(out T component) ? component : target.AddComponent<T>();
        }

        private static T LoadOrCreate<T>(string path, Func<T> create) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static byte[] EncodePng(int width, Color[] pixels)
        {
            var texture = new Texture2D(width, pixels.Length / width, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            return png;
        }
    }
}
