using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Marks a special ball: a glowing skin around it and a coloured glow on the cloth below. A bomb pulses.</summary>
    public sealed class WildBallLook : MonoBehaviour
    {
        private const float PulsesPerSecond = 1.3f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FillId = Shader.PropertyToID("_Fill");

        [SerializeField] private Renderer skin;
        [SerializeField] private Renderer clothGlow;
        [SerializeField, Range(0f, 1f)] private float skinOpacity = 0.95f;
        [SerializeField, Range(0f, 1f)] private float clothOpacity = 0.75f;
        [Tooltip("A ghost is milky all over, not only at its edge.")]
        [SerializeField, Range(0f, 1f)] private float ghostFill = 0.55f;

        private MaterialPropertyBlock colors;
        private BallKind kind;

        /// <summary>Call every frame while the ball is on the table.</summary>
        public void Show(BallKind newKind)
        {
            bool hasChanged = newKind != kind || colors == null;
            kind = newKind;
            bool isWild = kind != BallKind.Normal;
            if (gameObject.activeSelf != isWild) gameObject.SetActive(isWild);
            if (isWild && (hasChanged || kind == BallKind.Bomb)) Paint();
        }

        private void Paint()
        {
            colors ??= new MaterialPropertyBlock();
            float pulse = kind == BallKind.Bomb ? 0.65f + 0.35f * Mathf.Sin(Time.time * PulsesPerSecond * 2f * Mathf.PI) : 1f;
            Color color = Palette.WildColor(kind);

            color.a = skinOpacity * pulse;
            colors.SetColor(ColorId, color);
            colors.SetFloat(FillId, kind == BallKind.Ghost ? ghostFill : 0f);
            skin.SetPropertyBlock(colors);

            color.a = clothOpacity * pulse;
            colors.SetColor(ColorId, color);
            clothGlow.SetPropertyBlock(colors);
        }
    }
}
