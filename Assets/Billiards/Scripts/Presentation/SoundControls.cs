using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The Sound row in the pause menu and the M key. The choice is remembered between sessions.</summary>
    public sealed class SoundControls : MonoBehaviour
    {
        private const string SaveKey = "SoundLevel";

        // Off, Low, Full: in the order of the buttons in Hud.uxml.
        private static readonly float[] Volumes = { 0f, 0.35f, 1f };
        private const int Off = 0;
        private const int Full = 2;

        [SerializeField] private UIDocument document;
        [SerializeField] private ToastView toast;

        private OptionRow levels;
        private int lastAudible = Full;

        private void OnEnable()
        {
            levels = new OptionRow(document.rootVisualElement.Q<VisualElement>("soundOptions"));
            levels.Changed += Apply;
            levels.Select(PlayerPrefs.GetInt(SaveKey, Full));
            Apply();
        }

        private void OnDisable()
        {
            levels.Changed -= Apply;
            levels.Unbind();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame) ToggleMute();
        }

        private void ToggleMute()
        {
            bool wasMuted = levels.Selected == Off;
            levels.Select(wasMuted ? lastAudible : Off);
            Apply();
            toast.Show(wasMuted ? "Sound on" : "Sound off");
        }

        // The listener hears everything, so one number covers every sound in the game.
        private void Apply()
        {
            if (levels.Selected != Off) lastAudible = levels.Selected;
            AudioListener.volume = Volumes[levels.Selected];
            PlayerPrefs.SetInt(SaveKey, levels.Selected);
        }
    }
}
