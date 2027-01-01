using System;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>How aim lines look and how far they reach.</summary>
    [Serializable]
    internal sealed class GuideLook
    {
        // Darker balls get a lighter line, or it would vanish on the cloth.
        private const float MinBrightness = 0.55f;

        [Tooltip("Lane and cue ball path. At 1080p; grows with the resolution.")]
        [Range(0.5f, 6f)] public float WidthInPixels = 2f;
        [Tooltip("Ghost ball and object ball path.")]
        [Range(0.5f, 8f)] public float AccentWidthInPixels = 3f;
        [Range(0f, 1f)] public float Opacity = 0.9f;
        [Tooltip("On: two lines one ball apart that show whether the cue ball fits through. Off: one centre line.")]
        public bool ShowLane = true;
        [Tooltip("Low view only: tints the lane so that it reads as lying on the cloth.")]
        [Range(0f, 0.5f)] public float LaneFillOpacity = 0.09f;

        [Header("Short lines, in metres")]
        [Tooltip("Object ball path for a full hit. Thin hits get a shorter line.")]
        [Min(0f)] public float ObjectLineLength = 0.5f;
        [Min(0f)] public float CueLineLength = 0.2f;

        public Color Fade(Color color, float amount)
        {
            color.a = Opacity * amount;
            return color;
        }

        public static Color LineColorOf(int ballId)
        {
            GameMode mode = Table.Spec == TableSpec.Snooker ? GameMode.Snooker : GameMode.EightBall; // 9-ball has the same colours
            Color color = Palette.BallColor(mode, ballId);
            float missing = Mathf.InverseLerp(color.grayscale, Palette.Ivory.grayscale, MinBrightness);
            return Color.Lerp(color, Palette.Ivory, missing);
        }
    }
}
