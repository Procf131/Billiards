using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Frame of the settings: three tabs and the way back. What is on the pages belongs to KeySettings,
    /// PlaySettings, SoundControls and LookSettings. Opens from the main menu and from the pause menu.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        private const int KeysTab = 0;

        [SerializeField] private UIDocument document;
        [SerializeField] private KeySettings keySettings;

        private Dialog dialog;
        private OptionRow tabs;
        private List<VisualElement> pages;
        private Button backButton;
        private Button resetKeysButton;
        private int closedFrame = -1;

        /// <summary>True while Escape means "leave the settings", up to the end of the frame that closed them.</summary>
        public bool UsesEscape => dialog.IsOpen || closedFrame == Time.frameCount;

        private void OnEnable()
        {
            VisualElement panel = document.rootVisualElement.Q<VisualElement>("settingsPanel");
            dialog = new Dialog(panel);
            pages = panel.Q<VisualElement>("settingsPages").Children().ToList();
            backButton = panel.Q<Button>("settingsBackButton");
            resetKeysButton = panel.Q<Button>("resetKeysButton");

            tabs = new OptionRow(panel.Q<VisualElement>("settingsTabs"));
            tabs.Changed += ShowPage;
            backButton.clicked += Close;
            ShowPage();
        }

        private void OnDisable()
        {
            tabs.Changed -= ShowPage;
            tabs.Unbind();
            backButton.clicked -= Close;
        }

        private void Update()
        {
            if (!dialog.IsOpen || keySettings.UsesKeyboard) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        /// <param name="opener">Gets the keyboard focus back when the settings close.</param>
        public void Open(Button opener)
        {
            dialog.Open(backButton, opener);
        }

        private void Close()
        {
            closedFrame = Time.frameCount;
            PlayerPrefs.Save();
            dialog.Close();
        }

        private void ShowPage()
        {
            for (int i = 0; i < pages.Count; i++) pages[i].EnableInClassList("hidden", i != tabs.Selected);
            resetKeysButton.EnableInClassList("invisible", tabs.Selected != KeysTab);
        }
    }
}
