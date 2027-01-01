using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billiards.EditorTools
{
    /// <summary>Builds the glow around a special ball. Colours are set while playing, by WildBallLook.</summary>
    internal static class WildLook
    {
        private const int TextureSize = 128;
        private const float SkinSize = 1.1f;    // in ball radii
        private const float ClothSize = 2.3f;
        private const float HeightAboveCloth = 0.0009f;
        private const int BelowShadow = 2990; // render queue: the contact shadow has to darken the glow

        public static WildBallLook AddTo(GameObject ball)
        {
            var root = new GameObject("Wild Look");
            root.transform.SetParent(ball.transform, false);

            Renderer skin = AddPart(root, PrimitiveType.Sphere, "Skin", SkinMaterial());
            skin.transform.localScale = Vector3.one * (2f * SkinSize * Table.Spec.BallRadius);

            Renderer glow = AddPart(root, PrimitiveType.Quad, "Cloth Glow", ClothMaterial());
            glow.transform.SetLocalPositionAndRotation(
                Vector3.down * (Table.Spec.BallRadius - HeightAboveCloth), Quaternion.Euler(90f, 0f, 0f));
            glow.transform.localScale = Vector3.one * (2f * ClothSize * Table.Spec.BallRadius);

            var look = root.AddComponent<WildBallLook>();
            Wiring.Set(look, "skin", skin);
            Wiring.Set(look, "clothGlow", glow);
            root.SetActive(false);
            return look;
        }

        private static Renderer AddPart(GameObject root, PrimitiveType shape, string name, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.name = name;
            part.transform.SetParent(root.transform, false);

            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static Material SkinMaterial()
        {
            return GameAssets.LoadOrCreate($"{GameAssets.SettingsFolder}/BallGlow.mat",
                () => new Material(Shader.Find("Billiards/Ball Glow")));
        }

        private static Material ClothMaterial()
        {
            return GameAssets.LoadOrCreate($"{GameAssets.SettingsFolder}/ClothGlow.mat", () =>
            {
                Texture2D picture = ArtAssets.SaveTexture("ClothGlow", TextureSize, PaintGlow());
                return new Material(Shader.Find("Sprites/Default")) { mainTexture = picture, renderQueue = BelowShadow };
            });
        }

        private static Color[] PaintGlow()
        {
            var pixels = new Color[TextureSize * TextureSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                var point = new Vector2(i % TextureSize + 0.5f, i / TextureSize + 0.5f) / TextureSize;
                float distance = (point - Vector2.one * 0.5f).magnitude * 2f; // 0 = centre, 1 = edge
                float fade = Mathf.Clamp01(1f - distance);
                pixels[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(fade * fade * 2.6f));
            }
            return pixels;
        }
    }
}
