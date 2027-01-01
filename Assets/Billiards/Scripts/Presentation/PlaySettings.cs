using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Stronger hand, mouse and the camera after a shot. PlayerOptions stores them and tells the game.</summary>
    public sealed class PlaySettings : MonoBehaviour
    {
        // All in the order of the buttons in Settings.uxml.
        private static readonly float[] Sensitivities = { 0.5f, 0.75f, 1f, 1.5f, 2f };
        private static readonly float[] Distances = { 0.6f, 0.8f, 1f, 1.2f, 1.4f };
        private static readonly float[] Shakings = { 0f, 0.35f, 1f };
        private static readonly float[] EyeHeights = { 0.36f, 0.5f, 0.66f };
        private const int BareOption = 1;
        private const int HideHandOption = 2;
        private const int LeftOption = 1;
        private const int ShowOption = 1;
        private const int HideOption = 1;

        [SerializeField] private UIDocument document;

        private OptionRow hand;
        private OptionRow showHand;
        private OptionRow placing;
        private OptionRow eyeHeight;
        private OptionRow miscueZone;
        private OptionRow shaking;
        private OptionRow stats;
        private OptionRow sensitivity;
        private OptionRow shotCamera;
        private OptionRow distance;
        private VisualElement distanceGroup;
        private Label cameraExplanation;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            distanceGroup = root.Q<VisualElement>("distanceGroup");
            cameraExplanation = root.Q<Label>("cameraExplanation");
            hand = Row(root, "handOptions", PlayerOptions.LeftHanded ? LeftOption : 0);
            showHand = Row(root, "showHandOptions", !PlayerOptions.ShowHand ? HideHandOption : PlayerOptions.BareHand ? BareOption : 0);
            placing = Row(root, "placeOptions", PlayerOptions.PlaceByHand ? 0 : 1);
            eyeHeight = Row(root, "eyeHeightOptions", NearestIndex(EyeHeights, PlayerOptions.EyeHeight));
            miscueZone = Row(root, "miscueZoneOptions", PlayerOptions.ShowMiscueZone ? 0 : HideOption);
            shaking = Row(root, "shakingOptions", NearestIndex(Shakings, PlayerOptions.Shaking));
            stats = Row(root, "statsOptions", PlayerOptions.ShowStats ? ShowOption : 0);
            sensitivity = Row(root, "sensitivityOptions", NearestIndex(Sensitivities, PlayerOptions.Sensitivity));
            shotCamera = Row(root, "shotCameraOptions", (int)PlayerOptions.ShotCamera);
            distance = Row(root, "distanceOptions", NearestIndex(Distances, PlayerOptions.ShotCameraDistance));

            hand.Changed += ApplyHand;
            showHand.Changed += ApplyShowHand;
            placing.Changed += ApplyPlacing;
            eyeHeight.Changed += ApplyEyeHeight;
            miscueZone.Changed += ApplyMiscueZone;
            shaking.Changed += ApplyShaking;
            stats.Changed += ApplyStats;
            sensitivity.Changed += ApplySensitivity;
            shotCamera.Changed += ApplyShotCamera;
            distance.Changed += ApplyDistance;
            ExplainCamera();
        }

        private void OnDisable()
        {
            hand.Changed -= ApplyHand;
            showHand.Changed -= ApplyShowHand;
            placing.Changed -= ApplyPlacing;
            eyeHeight.Changed -= ApplyEyeHeight;
            miscueZone.Changed -= ApplyMiscueZone;
            shaking.Changed -= ApplyShaking;
            stats.Changed -= ApplyStats;
            sensitivity.Changed -= ApplySensitivity;
            shotCamera.Changed -= ApplyShotCamera;
            distance.Changed -= ApplyDistance;
            hand.Unbind();
            showHand.Unbind();
            placing.Unbind();
            eyeHeight.Unbind();
            miscueZone.Unbind();
            shaking.Unbind();
            stats.Unbind();
            sensitivity.Unbind();
            shotCamera.Unbind();
            distance.Unbind();
        }

        private static OptionRow Row(VisualElement root, string name, int selected)
        {
            return new OptionRow(root.Q<VisualElement>(name), null, selected);
        }

        private static int NearestIndex(float[] values, float wanted)
        {
            int nearest = 0;
            for (int i = 1; i < values.Length; i++)
            {
                if (Mathf.Abs(values[i] - wanted) < Mathf.Abs(values[nearest] - wanted)) nearest = i;
            }
            return nearest;
        }

        private void ApplyHand()
        {
            PlayerOptions.LeftHanded = hand.Selected == LeftOption;
        }

        private void ApplyShowHand()
        {
            PlayerOptions.BareHand = showHand.Selected == BareOption;
            PlayerOptions.ShowHand = showHand.Selected != HideHandOption;
        }

        private void ApplyPlacing()
        {
            PlayerOptions.PlaceByHand = placing.Selected == 0;
        }

        private void ApplyEyeHeight()
        {
            PlayerOptions.EyeHeight = EyeHeights[eyeHeight.Selected];
        }

        private void ApplyShaking()
        {
            PlayerOptions.Shaking = Shakings[shaking.Selected];
        }

        private void ApplyStats()
        {
            PlayerOptions.ShowStats = stats.Selected == ShowOption;
        }

        private void ApplyMiscueZone()
        {
            PlayerOptions.ShowMiscueZone = miscueZone.Selected != HideOption;
        }

        private void ApplySensitivity()
        {
            PlayerOptions.Sensitivity = Sensitivities[sensitivity.Selected];
        }

        private void ApplyShotCamera()
        {
            PlayerOptions.ShotCamera = (ShotCamera)shotCamera.Selected;
            ExplainCamera();
        }

        private void ApplyDistance()
        {
            PlayerOptions.ShotCameraDistance = Distances[distance.Selected];
        }

        // A camera that doesn't move has no distance.
        private void ExplainCamera()
        {
            cameraExplanation.text = shotCamera.SelectedButton.tooltip;
            distanceGroup.SetEnabled(shotCamera.Selected != (int)ShotCamera.Stay);
        }
    }
}
