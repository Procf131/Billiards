using System;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// How everything works. From the menus it shows all pages. Before a match it only opens with the pages that
    /// belong to its rules and that the player has not put away yet.
    /// </summary>
    public sealed class GuidePanel : MonoBehaviour
    {
        private const string HiddenKey = "Guide.Hidden.";

        [SerializeField] private UIDocument document;

        private Dialog dialog;
        private Label title;
        private VisualElement tabs;
        private ScrollView page;
        private Toggle hideToggle;
        private Button closeButton;

        private readonly List<GuideTopic> topics = new List<GuideTopic>();
        private int shown;
        private Action afterwards;
        private Action whenClosed;
        private int closedFrame = -1;

        /// <summary>Open, or closed by the Escape of this frame. Then that key belongs to the guide alone.</summary>
        public bool UsesEscape => dialog.IsOpen || closedFrame == Time.frameCount;

        private void OnEnable()
        {
            VisualElement panel = document.rootVisualElement.Q<VisualElement>("guidePanel");
            dialog = new Dialog(panel);
            title = panel.Q<Label>("guideTitle");
            tabs = panel.Q<VisualElement>("guideTabs");
            page = panel.Q<ScrollView>("guidePage");
            hideToggle = panel.Q<Toggle>("guideHideToggle");
            closeButton = panel.Q<Button>("guideCloseButton");
            closeButton.clicked += NextOrClose;
        }

        private void OnDisable()
        {
            closeButton.clicked -= NextOrClose;
        }

        private void Update()
        {
            if (!dialog.IsOpen || Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        /// <summary>All pages, starting with the ones for the present match.</summary>
        public void Open(MatchSettings match, Button opener, Action whenClosed = null)
        {
            this.whenClosed = whenClosed;
            topics.Clear();
            foreach (GuideTopic topic in GuideTopic.All) topics.Insert(topic.IsNeeded(match) ? CountNeeded(match) : topics.Count, topic);
            Show("How to play", null, opener);
        }

        /// <summary>Explains what the players don't know yet, and starts the match after that.</summary>
        public void ExplainBefore(MatchSettings match, Action start, Button opener)
        {
            topics.Clear();
            foreach (GuideTopic topic in GuideTopic.All)
            {
                if (topic.IsNeeded(match) && PlayerPrefs.GetInt(HiddenKey + topic.Id, 0) == 0) topics.Add(topic);
            }
            if (topics.Count == 0) start();
            else Show("Before you start", start, opener);
        }

        private int CountNeeded(MatchSettings match)
        {
            return topics.FindAll(topic => topic.IsNeeded(match)).Count;
        }

        private void Show(string heading, Action afterClosing, Button opener)
        {
            afterwards = afterClosing;
            title.text = heading;
            hideToggle.EnableInClassList("hidden", afterwards == null);
            hideToggle.value = false;
            BuildTabs();
            Turn(0);
            dialog.Open(closeButton, opener);
        }

        private void BuildTabs()
        {
            tabs.Clear();
            for (int i = 0; i < topics.Count; i++)
            {
                int index = i;
                var tab = new Button(() => Turn(index)) { text = topics[i].Title, focusable = false };
                tab.RemoveFromClassList(Button.ussClassName);
                tab.AddToClassList("option");
                tabs.Add(tab);
            }
        }

        private void Turn(int index)
        {
            shown = index;
            for (int i = 0; i < tabs.childCount; i++) tabs[i].EnableInClassList("option--on", i == index);

            page.Clear();
            page.scrollOffset = Vector2.zero;
            page.Add(GuideRow.Label(topics[index].Intro, "guide-page__intro"));
            foreach (GuideEntry entry in topics[index].Entries) page.Add(GuideRow.Build(entry));

            bool isLast = index == topics.Count - 1;
            closeButton.text = afterwards == null ? "Close" : isLast ? "Start" : "Next";
        }

        private void NextOrClose()
        {
            if (afterwards != null && shown < topics.Count - 1)
            {
                Turn(shown + 1);
                return;
            }

            Action start = afterwards;
            if (start != null && hideToggle.value)
            {
                foreach (GuideTopic topic in topics) PlayerPrefs.SetInt(HiddenKey + topic.Id, 1);
            }
            Close();
            start?.Invoke();
        }

        private void Close()
        {
            afterwards = null;
            closedFrame = Time.frameCount;
            dialog.Close();
            Action closed = whenClosed;
            whenClosed = null;
            closed?.Invoke();
        }
    }
}
