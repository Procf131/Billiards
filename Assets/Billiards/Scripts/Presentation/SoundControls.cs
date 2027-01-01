using Billiards.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The sound rows in the settings and the mute key. The choices are remembered between sessions.</summary>
    public sealed class SoundControls : MonoBehaviour
    {
        private const string SaveKey = "SoundLevel";
        private const string HitSoundKey = "HitSound";

        // Off, Low, Full: in the order of the buttons in Settings.uxml.
        private static readonly float[] Volumes = { 0f, 0.35f, 1f };
        private const int Off = 0;
        private const int Full = 2;

        [SerializeField] private UIDocument document;
        [SerializeField] private ToastView toast;
        [SerializeField] private KeySettings keySettings;
        [SerializeField] private SoundPlayer player;

        private OptionRow levels;
        private OptionRow hitSounds;
        private int lastAudible = Full;

        private void OnEnable()
        {
            levels = new OptionRow(document.rootVisualElement.Q<VisualElement>("soundOptions"), SaveKey, Full);
            levels.Changed += Apply;
            Apply();

            hitSounds = new OptionRow(document.rootVisualElement.Q<VisualElement>("hitSoundOptions"), HitSoundKey);
            hitSounds.Changed += ApplyHitSound;
            player.HitSound = hitSounds.Selected;
        }

        private void OnDisable()
        {
            levels.Changed -= Apply;
            levels.Unbind();
            hitSounds.Changed -= ApplyHitSound;
            hitSounds.Unbind();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || keySettings.UsesKeyboard) return;
            if (keyboard[KeyMap.KeyOf(GameAction.Mute)].wasPressedThisFrame) ToggleMute();
        }

        private void ToggleMute()
        {
            bool wasMuted = levels.Selected == Off;
            levels.Select(wasMuted ? lastAudible : Off);
            Apply();
            toast.Show(wasMuted ? "Sound on" : "Sound off");
        }

        private void ApplyHitSound()
        {
            player.HitSound = hitSounds.Selected;
            player.PlaySample();
        }

        // The listener hears everything, so one number covers every sound in the game.
        private void Apply()
        {
            if (levels.Selected != Off) lastAudible = levels.Selected;
            AudioListener.volume = Volumes[levels.Selected];
        }
    }
}
