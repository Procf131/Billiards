using Billiards.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billiards.Game
{
    /// <summary>
    /// A small target on a cushion, always turned to the camera. The dots in it tell the order, like on dice:
    /// one dot is the first cushion, two dots the second.
    /// </summary>
    internal sealed class CushionMark
    {
        public const int MaxDots = 3;

        private const float MinRadiusInPixels = 15f;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int DotsId = Shader.PropertyToID("_Dots");

        private readonly CameraRig cameraRig;
        private readonly Renderer picture;
        private readonly MaterialPropertyBlock look = new MaterialPropertyBlock();

        public CushionMark(Transform parent, string name, Material material, CameraRig cameraRig)
        {
            this.cameraRig = cameraRig;
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            quad.name = name;
            quad.transform.SetParent(parent, false);

            picture = quad.GetComponent<Renderer>();
            picture.sharedMaterial = material;
            picture.shadowCastingMode = ShadowCastingMode.Off;
            picture.receiveShadows = false;
        }

        /// <param name="number">1 = first cushion.</param>
        public void Draw(Vector2 spot, int number, Color color)
        {
            Vector3 centre = TableSpace.ToWorld(spot, Table.Spec.CushionHeight);
            float radius = Mathf.Max(Table.Spec.BallRadius, cameraRig.GuideWidth(centre, MinRadiusInPixels));
            picture.transform.SetPositionAndRotation(centre, cameraRig.Rotation);
            picture.transform.localScale = Vector3.one * (2f * radius);

            look.SetColor(ColorId, color);
            look.SetFloat(DotsId, number);
            picture.SetPropertyBlock(look);
            picture.enabled = true;
        }

        public void Hide()
        {
            picture.enabled = false;
        }
    }
}
