using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Thin rings around the called pocket and ball, and a glow in every pocket that catches balls like a magnet.</summary>
    public sealed class CallMarker : MonoBehaviour
    {
        private const int MaxPockets = 6;

        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Must use vertex colours, for example Sprites/Default.")]
        [SerializeField] private Material ringMaterial;
        [SerializeField, Range(0.5f, 8f)] private float widthInPixels = 3f;
        [Tooltip("Above the cloth, in metres. Has to clear the pocket rims or they cover part of the ring.")]
        [SerializeField, Min(0f)] private float height = 0.055f;

        [Header("Magnet pocket")]
        [Tooltip("As a share of the pocket radius.")]
        [SerializeField, Range(0.1f, 1f)] private float glowWidth = 0.35f;
        [SerializeField, Range(0f, 1f)] private float glowOpacity = 0.45f;

        private readonly GuideRing[] glows = new GuideRing[MaxPockets];
        private GuideRing ring;
        private GuideRing ballRing;

        private void Awake()
        {
            ring = new GuideRing(transform, "Called Pocket", ringMaterial, cameraRig);
            ballRing = new GuideRing(transform, "Called Ball", ringMaterial, cameraRig);
            for (int i = 0; i < glows.Length; i++) glows[i] = new GuideRing(transform, "Magnet " + i, ringMaterial, cameraRig);
        }

        /// <param name="calledPocket">-1 = none.</param>
        /// <param name="isMagnetic">The called pocket, or without a call every pocket, helps the balls in.</param>
        public void Show(int calledPocket, bool isMagnetic)
        {
            Pocket[] pockets = Table.Geometry.Pockets;
            if (calledPocket >= 0) ring.Draw(CentreOf(pockets[calledPocket]), pockets[calledPocket].Radius, widthInPixels, Palette.Brass);
            else ring.Hide();

            for (int i = 0; i < glows.Length; i++)
            {
                if (isMagnetic && (calledPocket < 0 || calledPocket == i)) Glow(glows[i], pockets[i]);
                else glows[i].Hide();
            }
        }

        public void ShowBall(Vector2 ball)
        {
            float radius = Table.Spec.BallRadius;
            ballRing.Draw(TableSpace.ToWorld(ball, radius), radius * 1.5f, widthInPixels, Palette.Brass);
        }

        public void HideBall()
        {
            ballRing.Hide();
        }

        private void Glow(GuideRing glow, Pocket pocket)
        {
            Color color = Palette.Brass;
            color.a = glowOpacity;
            float width = pocket.Radius * glowWidth;
            glow.DrawBand(CentreOf(pocket), pocket.Radius - width * 0.5f, width, color);
        }

        private Vector3 CentreOf(Pocket pocket)
        {
            return TableSpace.ToWorld(pocket.Center, height);
        }
    }
}
