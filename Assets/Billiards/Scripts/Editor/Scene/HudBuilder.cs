using System.Linq;
using Billiards.Game;
using Billiards.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.EditorTools
{
    /// <summary>The HUD object with all its screens. It also builds the sound, which the HUD needs for its clicks.</summary>
    internal static class HudBuilder
    {
        private const string FontFolder = "Assets/Billiards/UI/Fonts";

        // One entry per lettering in Settings.uxml: Clean, Sporty, Poster, Comic.
        private static readonly string[] TextFonts = { "Inter-Regular", "Inter-Regular", "Inter-Regular", "Inter-Regular" };
        private static readonly string[] HeadingFonts = { "Inter-SemiBold", "Oswald-Bold", "Anton-Regular", "Bangers-Regular" };

        public static void Build(GameController game)
        {
            var hud = new GameObject("HUD");
            var document = hud.AddComponent<UIDocument>();
            document.panelSettings = GameAssets.Panel();
            document.visualTreeAsset = GameAssets.Hud();

            BuildMatchScreens(hud, document, game);
            BuildMenus(hud, document, game);

            var buttonSounds = Add<ButtonSounds>(hud, document);
            Wiring.Set(buttonSounds, "sounds", SoundSceneBuilder.Build(game, Camera.main));
        }

        private static void BuildMatchScreens(GameObject hud, UIDocument document, GameController game)
        {
            Add<MatchHud>(hud, document, game);
            Add<Prompts>(hud, document, game);
            Add<ShotControls>(hud, document, game);
            Add<SpinControl>(hud, document, game);
            Add<BridgePicker>(hud, document, game);
            Wiring.Set(Add<TrickBanner>(hud, document, game), "view", Camera.main);
            Add<ChoicePanel>(hud, document, game);
            Add<HudPointer>(hud, document, game);
            Add<KeyCaps>(hud, document);
        }

        private static void BuildMenus(GameObject hud, UIDocument document, GameController game)
        {
            var keeper = hud.AddComponent<RecordKeeper>();
            Wiring.Set(keeper, "game", game);
            Wiring.Set(Add<ResultPanel>(hud, document, game), "keeper", keeper);
            var records = Add<RecordsPanel>(hud, document);
            Wiring.Set(records, "keeper", keeper);

            var toast = Add<ToastView>(hud, document, game);
            Wiring.Set(Add<PerkBar>(hud, document, game), "toast", toast);
            SettingsPanel settings = BuildSettings(hud, document, toast);
            Wiring.Set(Add<PauseMenu>(hud, document, game), "settings", settings);
            var menu = Add<MainMenu>(hud, document, game);
            Wiring.Set(menu, "settings", settings);
            Wiring.Set(menu, "records", records);
        }

        private static SettingsPanel BuildSettings(GameObject hud, UIDocument document, ToastView toast)
        {
            var keys = Add<KeySettings>(hud, document);
            Add<PlaySettings>(hud, document);

            var look = Add<LookSettings>(hud, document);
            Wiring.SetArray(look, "textFonts", TextFonts.Select(LoadFont).ToArray());
            Wiring.SetArray(look, "headingFonts", HeadingFonts.Select(LoadFont).ToArray());

            var sound = Add<SoundControls>(hud, document);
            Wiring.Set(sound, "toast", toast);
            Wiring.Set(sound, "keySettings", keys);

            var panel = Add<SettingsPanel>(hud, document);
            Wiring.Set(panel, "keySettings", keys);
            return panel;
        }

        private static T Add<T>(GameObject hud, UIDocument document) where T : MonoBehaviour
        {
            var screen = hud.AddComponent<T>();
            Wiring.Set(screen, "document", document);
            return screen;
        }

        private static T Add<T>(GameObject hud, UIDocument document, GameController game) where T : MonoBehaviour
        {
            T screen = Add<T>(hud, document);
            Wiring.Set(screen, "game", game);
            return screen;
        }

        private static Font LoadFont(string name)
        {
            return GameAssets.Load<Font>($"{FontFolder}/{name}.ttf");
        }
    }
}
