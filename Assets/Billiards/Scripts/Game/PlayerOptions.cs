using System;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>What the camera does while the balls run, when the player looks down the cue.</summary>
    public enum ShotCamera
    {
        /// <summary>Doesn't move at all.</summary>
        Stay,

        /// <summary>Low behind the cue ball, looking at the action.</summary>
        Follow,

        /// <summary>Raised a little behind the place the shot was played from.</summary>
        Close,

        /// <summary>The whole table from the shooter's side.</summary>
        Wide,

        /// <summary>Straight from above.</summary>
        Above
    }

    /// <summary>Personal settings that change how the game handles. Kept between sessions. Keys are in KeyMap.</summary>
    public static class PlayerOptions
    {
        private const string LeftHandedKey = "Option.LeftHanded";
        private const string SensitivityKey = "Option.Sensitivity";
        private const string ShowHandKey = "Option.ShowHand";
        private const string BareHandKey = "Option.BareHand";
        private const string EyeHeightKey = "Option.EyeHeight";
        private const string PlaceByHandKey = "Option.PlaceByHand";
        private const string ShakingKey = "Option.Shaking";
        private const string ShowStatsKey = "Option.ShowStats";
        private const string ShowMiscueZoneKey = "Option.ShowMiscueZone";
        private const string SightsZoomKey = "Option.SightsZoom";
        private const string ShotCameraKey = "Option.ShotCamera";
        private const string ShotCameraDistanceKey = "Option.ShotCameraDistance";

        public const float MinSensitivity = 0.25f;
        public const float MaxSensitivity = 3f;
        public const float MinSightsZoom = 0.5f;
        public const float MaxSightsZoom = 2.4f;
        public const float MinShotCameraDistance = 0.6f;
        public const float MaxShotCameraDistance = 1.4f;

        private static bool leftHanded = PlayerPrefs.GetInt(LeftHandedKey, 0) == 1;
        private static bool showHand = PlayerPrefs.GetInt(ShowHandKey, 1) == 1;
        private static bool bareHand = PlayerPrefs.GetInt(BareHandKey, 0) == 1;
        private static float eyeHeight = PlayerPrefs.GetFloat(EyeHeightKey, 0.5f);
        private static bool placeByHand = PlayerPrefs.GetInt(PlaceByHandKey, 1) == 1;
        private static float shaking = PlayerPrefs.GetFloat(ShakingKey, 0.35f);
        private static bool showStats = PlayerPrefs.GetInt(ShowStatsKey, 0) == 1;
        private static bool showMiscueZone = PlayerPrefs.GetInt(ShowMiscueZoneKey, 1) == 1;
        private static float sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);
        private static float sightsZoom = PlayerPrefs.GetFloat(SightsZoomKey, 1f);
        private static ShotCamera shotCamera = (ShotCamera)PlayerPrefs.GetInt(ShotCameraKey, (int)ShotCamera.Close);
        private static float shotCameraDistance = PlayerPrefs.GetFloat(ShotCameraDistanceKey, 1f);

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

        /// <summary>The bridge hand without the glove.</summary>
        public static bool BareHand
        {
            get => bareHand;
            set
            {
                bareHand = value;
                PlayerPrefs.SetInt(BareHandKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Of a player who walks around, in metres above the cloth. The floor is 0.8 m below it.</summary>
        public static float EyeHeight
        {
            get => eyeHeight;
            set
            {
                eyeHeight = value;
                PlayerPrefs.SetFloat(EyeHeightKey, value);
                Changed?.Invoke();
            }
        }

        /// <summary>Ball in hand, for who plays down the cue: walk around with the white and put it down, or place it from above.</summary>
        public static bool PlaceByHand
        {
            get => placeByHand;
            set
            {
                placeByHand = value;
                PlayerPrefs.SetInt(PlaceByHandKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>The bridge hand under the cue in the sights view.</summary>
        public static bool ShowHand
        {
            get => showHand;
            set
            {
                showHand = value;
                PlayerPrefs.SetInt(ShowHandKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Realistic cueing: marks in red where the tip slips, and warns about it. Off: the player has to feel it.
        /// </summary>
        public static bool ShowMiscueZone
        {
            get => showMiscueZone;
            set
            {
                showMiscueZone = value;
                PlayerPrefs.SetInt(ShowMiscueZoneKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Realistic cueing: how much an unsteady hand shakes. 0 = not at all, 1 = like in real life.</summary>
        public static float Shaking
        {
            get => shaking;
            set => Save(ref shaking, Mathf.Clamp01(value), ShakingKey);
        }

        /// <summary>Frames per second, and online the delay to the other player.</summary>
        public static bool ShowStats
        {
            get => showStats;
            set
            {
                showStats = value;
                PlayerPrefs.SetInt(ShowStatsKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Multiplies mouse movement in the sights view. 1 = normal.</summary>
        public static float Sensitivity
        {
            get => sensitivity;
            set => Save(ref sensitivity, Mathf.Clamp(value, MinSensitivity, MaxSensitivity), SensitivityKey);
        }

        /// <summary>Distance of the sights view from the cue ball. 1 = normal. The mouse wheel changes it.</summary>
        public static float SightsZoom
        {
            get => sightsZoom;
            set => Save(ref sightsZoom, Mathf.Clamp(value, MinSightsZoom, MaxSightsZoom), SightsZoomKey);
        }

        public static ShotCamera ShotCamera
        {
            get => shotCamera;
            set
            {
                shotCamera = value;
                PlayerPrefs.SetInt(ShotCameraKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>How far away the moving shot cameras are. 1 = normal. Stay and Above don't use it.</summary>
        public static float ShotCameraDistance
        {
            get => shotCameraDistance;
            set => Save(ref shotCameraDistance, Mathf.Clamp(value, MinShotCameraDistance, MaxShotCameraDistance), ShotCameraDistanceKey);
        }

        private static void Save(ref float option, float value, string key)
        {
            option = value;
            PlayerPrefs.SetFloat(key, value);
            Changed?.Invoke();
        }
    }
}
