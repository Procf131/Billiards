using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Thin ring around the called pocket.</summary>
    public sealed class CallMarker : MonoBehaviour
    {
        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Must use vertex colours, for example Sprites/Default.")]
        [SerializeField] private Material ringMaterial;
        [SerializeField, Range(0.5f, 8f)] private float widthInPixels = 3f;
        [Tooltip("Above the cloth, in metres. Has to clear the pocket rims or they cover part of the ring.")]
        [SerializeField, Min(0f)] private float height = 0.055f;

        private GuideRing ring;

        private void Awake()
        {
            ring = new GuideRing(transform, "Called Pocket", ringMaterial, cameraRig, TableSpec.CornerPocketRadius);
        }

        /// <summary>-1 hides the ring.</summary>
        public void Show(int pocketIndex)
        {
            gameObject.SetActive(pocketIndex >= 0);
            if (pocketIndex < 0) return;

            Vector3 centre = TableSpace.ToWorld(TableGeometry.Pockets[pocketIndex].Center, height);
            ring.Draw(centre, widthInPixels, Palette.Brass);
        }
    }
}
