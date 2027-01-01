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
        private const int LeftOption = 1;
        private const int HideOption = 1;

        [SerializeField] private UIDocument document;

        private OptionRow hand;
        private OptionRow showHand;
        private OptionRow miscueZone;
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
            showHand = Row(root, "showHandOptions", PlayerOptions.ShowHand ? 0 : HideOption);
            miscueZone = Row(root, "miscueZoneOptions", PlayerOptions.ShowMiscueZone ? 0 : HideOption);
            sensitivity = Row(root, "sensitivityOptions", NearestIndex(Sensitivities, PlayerOptions.Sensitivity));
            shotCamera = Row(root, "shotCameraOptions", (int)PlayerOptions.ShotCamera);
            distance = Row(root, "distanceOptions", NearestIndex(Distances, PlayerOptions.ShotCameraDistance));

            hand.Changed += ApplyHand;
            showHand.Changed += ApplyShowHand;
            miscueZone.Changed += ApplyMiscueZone;
            sensitivity.Changed += ApplySensitivity;
            shotCamera.Changed += ApplyShotCamera;
            distance.Changed += ApplyDistance;
            ExplainCamera();
        }

        private void OnDisable()
        {
            hand.Changed -= ApplyHand;
            showHand.Changed -= ApplyShowHand;
            miscueZone.Changed -= ApplyMiscueZone;
            sensitivity.Changed -= ApplySensitivity;
            shotCamera.Changed -= ApplyShotCamera;
            distance.Changed -= ApplyDistance;
            hand.Unbind();
            showHand.Unbind();
            miscueZone.Unbind();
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
            PlayerOptions.ShowHand = showHand.Selected != HideOption;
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
