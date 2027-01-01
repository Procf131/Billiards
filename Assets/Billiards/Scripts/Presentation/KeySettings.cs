using System.Collections.Generic;
using Billiards.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The list of hotkeys. Clicking one waits for the next key and gives it to that action.</summary>
    public sealed class KeySettings : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        private readonly Dictionary<Button, GameAction> actions = new Dictionary<Button, GameAction>();
        private Button resetButton;
        private Dialog captureDialog;
        private Label captureLabel;
        private Button capturedRow;
        private int captureEndFrame = -1;

        /// <summary>
        /// True while the next key belongs to this list, up to the end of the frame in which it was pressed.
        /// Otherwise binding M would also mute the sound, and Escape would close the settings.
        /// </summary>
        public bool UsesKeyboard => capturedRow != null || captureEndFrame == Time.frameCount;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            captureDialog = new Dialog(root.Q<VisualElement>("keyCapture"));
            captureLabel = root.Q<Label>("keyCaptureLabel");
            BuildList(root.Q<VisualElement>("keyList"));

            resetButton = root.Q<Button>("resetKeysButton");
            resetButton.clicked += KeyMap.ResetAll;
        }

        private void OnDisable()
        {
            resetButton.clicked -= KeyMap.ResetAll;
        }

        private void Update()
        {
            if (capturedRow == null || Keyboard.current == null) return;

            foreach (KeyControl key in Keyboard.current.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame) continue;
                if (key.keyCode != Key.Escape) KeyMap.Assign(actions[capturedRow], key.keyCode);
                EndCapture();
                return;
            }
        }

        private void BuildList(VisualElement list)
        {
            list.Clear();
            actions.Clear();
            foreach (GameAction action in KeyMap.Actions)
            {
                Button row = BuildRow(action);
                actions.Add(row, action);
                list.Add(row);
            }
        }

        // The key cap gets its name from KeyCaps, like every other one on the screen.
        private Button BuildRow(GameAction action)
        {
            var row = new Button { text = "" };
            row.RemoveFromClassList(Button.ussClassName);
            row.AddToClassList("key-row");
            row.clickable.clickedWithEventInfo += BeginCapture;

            var label = new Label(KeyNames.Of(action)) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("key-row__action");
            var cap = new Label { name = KeyCaps.NameFor(action), pickingMode = PickingMode.Ignore };
            cap.AddToClassList("key");
            row.Add(label);
            row.Add(cap);
            return row;
        }

        private void BeginCapture(EventBase evt)
        {
            capturedRow = (Button)evt.currentTarget;
            captureLabel.text = KeyNames.Of(actions[capturedRow]);
            capturedRow.Blur(); // or Enter and Space would press the row again instead of becoming its key
            captureDialog.Open(null, capturedRow);
        }

        private void EndCapture()
        {
            capturedRow = null;
            captureEndFrame = Time.frameCount;
            captureDialog.Close();
        }
    }
}
