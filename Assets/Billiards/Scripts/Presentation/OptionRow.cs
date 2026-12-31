using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>A row of buttons of which exactly one is selected, such as "Race to 1 / 3 / 5".</summary>
    public sealed class OptionRow
    {
        private readonly List<Button> buttons;

        public OptionRow(VisualElement row)
        {
            buttons = row.Query<Button>().ToList();
            foreach (Button button in buttons) button.clickable.clickedWithEventInfo += OnClicked;
            Select(0);
        }

        public event Action Changed;

        /// <summary>Index of the selected button, counted from the left.</summary>
        public int Selected { get; private set; }

        /// <summary>Selects from code, without raising Changed.</summary>
        public void Select(int index)
        {
            Selected = index;
            for (int i = 0; i < buttons.Count; i++) buttons[i].EnableInClassList("toggle--on", i == index);
        }

        public void Unbind()
        {
            foreach (Button button in buttons) button.clickable.clickedWithEventInfo -= OnClicked;
        }

        private void OnClicked(EventBase evt)
        {
            Select(buttons.IndexOf((Button)evt.currentTarget));
            Changed?.Invoke();
        }
    }
}
