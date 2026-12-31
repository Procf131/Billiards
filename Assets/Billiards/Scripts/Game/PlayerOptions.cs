using System;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Personal settings that change how the game handles. Kept between sessions. Keys are in KeyMap.</summary>
    public static class PlayerOptions
    {
        private const string LeftHandedKey = "Option.LeftHanded";
        private const string SensitivityKey = "Option.Sensitivity";

        public const float MinSensitivity = 0.25f;
        public const float MaxSensitivity = 3f;

        private static bool leftHanded = PlayerPrefs.GetInt(LeftHandedKey, 0) == 1;
        private static float sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);

        public static event Action Changed;

        public static bool LeftHanded
        {
            get => leftHanded;
            set
            {
                leftHanded = value;
                PlayerPrefs.SetInt(LeftHandedKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Multiplies mouse movement in the sights view. 1 = normal.</summary>
        public static float Sensitivity
        {
            get => sensitivity;
            set
            {
                sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
                PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
                Changed?.Invoke();
            }
        }
    }
}
