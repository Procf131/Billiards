using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Clicks for every button in the HUD from one place, so the panels know nothing about sound.
    /// Listens on the way down (TrickleDown) because buttons stop these events on the way up.
    /// </summary>
    public sealed class ButtonSounds : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private SoundPlayer sounds;

        private VisualElement root;

        private void OnEnable()
        {
            root = document.rootVisualElement;
            root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
        }

        private void OnDisable()
        {
            root.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
            root.UnregisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
        }

        private void OnClick(ClickEvent evt)
        {
            PlayIfButton(evt.target);
        }

        // Enter and Space press the focused button without sending a ClickEvent.
        private void OnSubmit(NavigationSubmitEvent evt)
        {
            PlayIfButton(evt.target);
        }

        private void PlayIfButton(IEventHandler target)
        {
            if (target is Button) sounds.PlayClick();
        }
    }
}
