using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// A row of buttons of which exactly one is selected, such as "Race to 1 / 3 / 5". With a save key the
    /// choice is remembered between sessions.
    /// </summary>
    public sealed class OptionRow
    {
        private readonly List<Button> buttons;
        private readonly string saveKey;

        public OptionRow(VisualElement row, string saveKey = null, int defaultIndex = 0)
        {
            this.saveKey = saveKey;
            buttons = row.Query<Button>().ToList();
            foreach (Button button in buttons) button.clickable.clickedWithEventInfo += OnClicked;

            int saved = saveKey == null ? defaultIndex : PlayerPrefs.GetInt(saveKey, defaultIndex);
            Select(Mathf.Clamp(saved, 0, buttons.Count - 1));
        }

        /// <summary>The player picked an option. Not raised by Select.</summary>
        public event Action Changed;

        /// <summary>Index of the selected button, counted from the left.</summary>
        public int Selected { get; private set; }

        public Button SelectedButton => buttons[Selected];

        public void Select(int index)
        {
            Selected = index;
            for (int i = 0; i < buttons.Count; i++) buttons[i].EnableInClassList("option--on", i == index);
            if (saveKey != null) PlayerPrefs.SetInt(saveKey, index);
        }

        public void Unbind()
        {
            foreach (Button button in buttons) button.clickable.clickedWithEventInfo -= OnClicked;
        }

        private void OnClicked(EventBase evt)
        {
            var button = (Button)evt.currentTarget;
            Select(buttons.IndexOf(button));
            if (evt is IPointerEvent) button.Blur(); // the mark of the keyboard focus would stay behind on it
            Changed?.Invoke();
        }
    }
}
