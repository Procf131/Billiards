using Billiards.Core;
using Billiards.Progress;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The table of all-time records, one page per game. Opens from the main menu.</summary>
    public sealed class RecordsPanel : MonoBehaviour
    {
        // The entries of PlayerRecords, in its order.
        private static readonly string[] Columns = { "Player 1", "Player 2", "Computer" };

        [SerializeField] private UIDocument document;
        [SerializeField] private RecordKeeper keeper;

        private Dialog dialog;
        private OptionRow tabs;
        private VisualElement table;
        private Button backButton;
        private Button deleteButton;
        private bool deleteAsked;

        private GameMode Mode => (GameMode)tabs.Selected;

        private void OnEnable()
        {
            VisualElement panel = document.rootVisualElement.Q<VisualElement>("recordsPanel");
            dialog = new Dialog(panel);
            table = panel.Q<VisualElement>("recordTable");
            backButton = panel.Q<Button>("recordsBackButton");
            deleteButton = panel.Q<Button>("resetRecordsButton");
            tabs = new OptionRow(panel.Q<VisualElement>("recordTabs"));

            tabs.Changed += Refresh;
            backButton.clicked += Close;
            deleteButton.clicked += AskOrDelete;
        }

        private void OnDisable()
        {
            tabs.Changed -= Refresh;
            tabs.Unbind();
            backButton.clicked -= Close;
            deleteButton.clicked -= AskOrDelete;
        }

        private void Update()
        {
            if (!dialog.IsOpen || Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        /// <param name="opener">Gets the keyboard focus back when the records close.</param>
        public void Open(Button opener)
        {
            Refresh();
            dialog.Open(backButton, opener);
        }

        private void Close()
        {
            dialog.Close();
        }

        private void Refresh()
        {
            SetDeleteAsked(false);
            table.Clear();
            AddRow("", Columns).AddToClassList("record-row--header");

            AddRow("Matches won", record => record.MatchesWon);
            AddRow("Matches played", record => record.MatchesPlayed);
            AddRow(Mode == GameMode.Snooker ? "Frames won" : "Racks won", record => record.RacksWon);
            AddRow("Balls potted", record => record.BallsPotted);
            AddRow("Fouls", record => record.Fouls);
            AddRow(Mode == GameMode.Snooker ? "Highest break" : "Most balls in one visit", record => record.BestRun);
            AddRow("Best trick shot", record => record.BestTrickPoints);
        }

        private void AddRow(string label, System.Func<ModeRecord, int> valueOf)
        {
            var values = new string[Columns.Length];
            for (int entry = 0; entry < values.Length; entry++)
            {
                values[entry] = valueOf(keeper.Records.Of(entry, Mode)).ToString();
            }
            AddRow(label, values);
        }

        private VisualElement AddRow(string label, string[] values)
        {
            var row = new VisualElement();
            row.AddToClassList("record-row");
            row.Add(MakeLabel(label, "record-row__label"));
            foreach (string value in values) row.Add(MakeLabel(value, "record-row__value"));
            table.Add(row);
            return row;
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }

        // The first click only changes the button, the second one deletes. Any other action takes it back.
        private void AskOrDelete()
        {
            if (!deleteAsked)
            {
                SetDeleteAsked(true);
                return;
            }

            keeper.DeleteAll();
            Refresh();
        }

        private void SetDeleteAsked(bool asked)
        {
            deleteAsked = asked;
            deleteButton.text = asked ? "Really delete them?" : "Delete all records";
            deleteButton.EnableInClassList("action--danger", asked);
        }
    }
}
