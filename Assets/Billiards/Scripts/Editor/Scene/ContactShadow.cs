using Billiards.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The dark spot under a ball or a fingertip. Shadow maps are too coarse for the last few millimetres around the contact
    /// point, so this is a flat picture of how much light a sphere takes away from the cloth it stands on.
    /// </summary>
    internal static class ContactShadow
    {
        private const int TextureSize = 128;
        private const float SizeInRadii = 2.4f; // from the centre to the edge of the picture
        private const float Strength = 0.92f;
        private const float HeightAboveCloth = 0.0012f;

        public static GameObject AddTo(GameObject ball)
        {
            GameObject quad = Create(ball.transform, Table.Spec.BallRadius);
            quad.transform.localPosition = Vector3.down * (Table.Spec.BallRadius - HeightAboveCloth);
            return quad;
        }

        /// <param name="radius">Of the round thing that touches the table.</param>
        public static GameObject Create(Transform parent, float radius)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Contact Shadow";
            quad.transform.SetParent(parent);
            quad.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            quad.transform.localScale = Vector3.one * (2f * SizeInRadii * radius);

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = LoadMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad;
        }

        private static Material LoadMaterial()
        {
            return GameAssets.LoadOrCreate($"{GameAssets.SettingsFolder}/ContactShadow.mat", () =>
            {
                Texture2D picture = ArtAssets.SaveTexture("ContactShadow", TextureSize, Paint());
                return new Material(Shader.Find("Sprites/Default")) { mainTexture = picture };
            });
        }

        private static Color[] Paint()
        {
            var pixels = new Color[TextureSize * TextureSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                var point = new Vector2(i % TextureSize + 0.5f, i / TextureSize + 0.5f) / TextureSize;
                float distance = (point - Vector2.one * 0.5f).magnitude * 2f; // 0 = centre, 1 = edge
                pixels[i] = new Color(0f, 0f, 0f, Strength * Occlusion(distance * SizeInRadii) * Mathf.Clamp01((1f - distance) * 4f));
            }
            return pixels;
        }

        /// <summary>Share of the light from above that a sphere hides from a point this many radii from its foot.</summary>
        private static float Occlusion(float radii)
        {
            return Mathf.Pow(1f + radii * radii, -1.5f);
        }
    }
}
