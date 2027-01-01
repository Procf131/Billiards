using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Lets the current player answer the rules, for example after an illegal break or a foul in snooker. A slim
    /// bar at the bottom, so that the table can be studied before deciding. Number keys work in every view.
    /// </summary>
    public sealed class ChoicePanel : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement bar;
        private VisualElement options;
        private Label titleLabel;
        private Label explanationLabel;
        private TurnResult lastResult;

        private bool IsAsking => game.Stage == TurnStage.Choosing && !game.IsComputerTurn;

        private void OnEnable()
        {
            bar = document.rootVisualElement.Q<VisualElement>("choiceBar");
            options = bar.Q<VisualElement>("choiceOptions");
            titleLabel = bar.Q<Label>("choiceTitleLabel");
            explanationLabel = bar.Q<Label>("choiceExplanationLabel");
            game.StateChanged += Refresh;
            game.TurnResolved += Remember;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            game.TurnResolved -= Remember;
        }

        private void Update()
        {
            if (!IsAsking || game.Paused || Keyboard.current == null) return;

            TurnChoice[] choices = game.Match.Choices;
            for (int i = 0; i < choices.Length; i++)
            {
                bool isPressed = Keyboard.current[Key.Digit1 + i].wasPressedThisFrame
                    || Keyboard.current[Key.Numpad1 + i].wasPressedThisFrame;
                if (!isPressed) continue;

                game.Choose(choices[i]);
                return;
            }
        }

        // The snapshot says what can be chosen, only the last verdict says why.
        private void Remember(TurnResult result)
        {
            lastResult = result;
        }

        private void Refresh()
        {
            bool isChoosing = game.Stage == TurnStage.Choosing;
            bar.EnableInClassList("hidden", !isChoosing);
            if (!isChoosing) return;

            MatchSnapshot match = game.Match;
            (titleLabel.text, explanationLabel.text) =
                ChoiceText.Reason(match, lastResult, game.Settings.ComputerPlaysPlayer2);

            options.Clear();
            if (!IsAsking) return; // the computer makes up its own mind

            for (int i = 0; i < match.Choices.Length; i++) options.Add(BuildOption(i + 1, match.Choices[i]));
        }

        private Button BuildOption(int number, TurnChoice choice)
        {
            var button = new Button(() => game.Choose(choice)) { focusable = false };
            button.AddToClassList("choice");
            button.Add(MakeLabel(number.ToString(), "key"));

            var words = new VisualElement { pickingMode = PickingMode.Ignore };
            words.AddToClassList("choice__words");
            words.Add(MakeLabel(ChoiceText.NameOf(choice), "choice__name"));
            words.Add(MakeLabel(ChoiceText.MeaningOf(choice), "choice__meaning"));
            button.Add(words);
            return button;
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }
    }
}
