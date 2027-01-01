using System;
using Billiards.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Bakes one reflection probe over the table while the lamp is visible. The balls therefore mirror the
    /// lamp in every view, including top-down, where the lamp itself is switched off.
    /// </summary>
    internal static class ReflectionBuilder
    {
        // From the cloth up to the lamp shades. Box projection treats everything in the picture as if it sat on
        // the sides of this box, so it has to end where the reflections that matter are: at the lamp.
        private const float BoxHeight = 0.84f;
        private const float BoxMiddle = 0.38f;
        private const float BeyondNose = 0.135f; // up to the middle of the rail

        // Just above the rails: from higher up it would look down on the cloth and turn polished wood teal.
        private static readonly Vector3 ProbePosition = new Vector3(0f, 0.09f, 0f);

        /// <summary>Only this table set may be visible, everything in view ends up in the picture.</summary>
        public static void AddTo(GameObject tableSet, TableSpec table)
        {
            string path = $"{GameAssets.SettingsFolder}/Reflections_{tableSet.name}.exr";
            var probe = new GameObject("Table Reflections").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(tableSet.transform);
            probe.transform.position = ProbePosition;
            probe.mode = ReflectionProbeMode.Baked;
            probe.resolution = 256;
            probe.hdr = true;
            probe.boxProjection = true;
            probe.size = new Vector3(
                2f * (table.HalfLength + BeyondNose), BoxHeight, 2f * (table.HalfWidth + BeyondNose));
            probe.center = Vector3.up * BoxMiddle - ProbePosition;
            probe.blendDistance = 0f;
            probe.nearClipPlane = 0.05f;
            probe.farClipPlane = 12f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = Color.black;

            if (!Lightmapping.BakeReflectionProbe(probe, path))
                throw new InvalidOperationException("Baking the table reflection probe failed.");

            // A custom texture is a plain reference in the scene; a baked one would need a lighting data asset.
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = GameAssets.Load<Texture>(path);
        }
    }
}
