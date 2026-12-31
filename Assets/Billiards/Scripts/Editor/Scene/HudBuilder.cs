using Billiards.Game;
using Billiards.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.EditorTools
{
    /// <summary>The HUD object with all its screens. It also builds the sound, which the HUD needs for its clicks.</summary>
    internal static class HudBuilder
    {
        public static void Build(GameController game)
        {
            var hud = new GameObject("HUD");
            var document = hud.AddComponent<UIDocument>();
            document.panelSettings = GameAssets.Panel();
            document.visualTreeAsset = GameAssets.Hud();

            AddScreen<MainMenu>(hud, document, game);
            AddScreen<MatchHud>(hud, document, game);
            AddScreen<ShotControls>(hud, document, game);
            ToastView toast = AddScreen<ToastView>(hud, document, game);
            AddScreen<ChoicePanel>(hud, document, game);
            AddScreen<ResultPanel>(hud, document, game);
            AddScreen<PauseMenu>(hud, document, game);
            AddScreen<HudPointer>(hud, document, game);
            AddScreen<CallPanel>(hud, document, game);
            AddScreen<ShotHints>(hud, document, game);

            var soundControls = hud.AddComponent<SoundControls>();
            Wiring.Set(soundControls, "document", document);
            Wiring.Set(soundControls, "toast", toast);

            var buttonSounds = hud.AddComponent<ButtonSounds>();
            Wiring.Set(buttonSounds, "document", document);
            Wiring.Set(buttonSounds, "sounds", SoundSceneBuilder.Build(game, Camera.main));
        }

        private static T AddScreen<T>(GameObject hud, UIDocument document, GameController game) where T : MonoBehaviour
        {
            var screen = hud.AddComponent<T>();
            Wiring.Set(screen, "document", document);
            Wiring.Set(screen, "game", game);
            return screen;
        }
    }
}
