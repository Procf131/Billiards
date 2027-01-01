using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Writes the current key on every key cap. A cap belongs to an action by its name: "key" followed by the
    /// name of the action, for example keySwitchView. Caps without a name (Esc, LMB) never change.
    /// </summary>
    public sealed class KeyCaps : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        public static string NameFor(GameAction action)
        {
            return "key" + action;
        }

        private void OnEnable()
        {
            KeyMap.Changed += Refresh;
        }

        // Not in OnEnable: other components may still add caps there.
        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            KeyMap.Changed -= Refresh;
        }

        private void Refresh()
        {
            foreach (GameAction action in KeyMap.Actions)
            {
                string label = KeyMap.LabelOf(action);
                document.rootVisualElement.Query<Label>(NameFor(action)).ForEach(cap => cap.text = label);
            }
        }
    }
}
