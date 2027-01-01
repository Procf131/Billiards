using System.Linq;
using Billiards.Game;
using Billiards.Online;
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

            SoundPlayer sounds = SoundSceneBuilder.Build(game, Camera.main);
            BuildMatchScreens(hud, document, game);
            BuildTrickHelp(hud, document, game, sounds, BuildMenus(hud, document, game, sounds));

            Wiring.Set(Add<ButtonSounds>(hud, document), "sounds", sounds);
        }

        private static void BuildMatchScreens(GameObject hud, UIDocument document, GameController game)
        {
            Add<MatchHud>(hud, document, game);
            Add<Prompts>(hud, document, game);
            Add<ShotControls>(hud, document, game);
            Add<SpinControl>(hud, document, game);
            Add<BridgePicker>(hud, document, game);
            Add<SandboxPanel>(hud, document, game);
            Add<ChoicePanel>(hud, document, game);
            Add<HudPointer>(hud, document, game);
            Add<KeyCaps>(hud, document);
        }

        private static void BuildTrickHelp(
            GameObject hud, UIDocument document, GameController game, SoundPlayer sounds, ToastView toast)
        {
            Add<TrickCard>(hud, document, game);

            var perks = Add<PerkBar>(hud, document, game);
            Wiring.Set(perks, "toast", toast);
            Wiring.Set(perks, "sounds", sounds);

            var banner = Add<TrickBanner>(hud, document, game);
            Wiring.Set(banner, "view", Camera.main);
            Wiring.Set(banner, "sounds", sounds);
        }

        private static ToastView BuildMenus(GameObject hud, UIDocument document, GameController game, SoundPlayer sounds)
        {
            var keeper = hud.AddComponent<RecordKeeper>();
            Wiring.Set(keeper, "game", game);
            Wiring.Set(Add<ResultPanel>(hud, document, game), "keeper", keeper);
            var records = Add<RecordsPanel>(hud, document);
            Wiring.Set(records, "keeper", keeper);

            var toast = Add<ToastView>(hud, document, game);
            SettingsPanel settings = BuildSettings(hud, document, toast, sounds);
            var guide = Add<GuidePanel>(hud, document);
            Add<CueAngleHint>(hud, document, game);
            var pause = Add<PauseMenu>(hud, document, game);
            Wiring.Set(pause, "settings", settings);
            Wiring.Set(pause, "guide", guide);
            Wiring.Set(pause, "rules", Add<RulesPanel>(hud, document, game));
            var menu = Add<MainMenu>(hud, document, game);
            Wiring.Set(menu, "settings", settings);
            Wiring.Set(menu, "records", records);
            Wiring.Set(menu, "challenges", BuildChallenges(hud, document, game, sounds));

            var online = Add<OnlinePanel>(hud, document);
            Wiring.Set(online, "online", Object.FindFirstObjectByType<OnlineMatch>());
            Wiring.Set(menu, "online", online);
            Wiring.Set(Add<FrameStats>(hud, document, game), "online", Object.FindFirstObjectByType<OnlineMatch>());
            Wiring.Set(menu, "guide", guide);
            return toast;
        }

        private static ChallengeMenu BuildChallenges(
            GameObject hud, UIDocument document, GameController game, SoundPlayer sounds)
        {
            var keeper = hud.AddComponent<ChallengeKeeper>();
            Wiring.Set(keeper, "game", game);
            var menu = Add<ChallengeMenu>(hud, document, game);
            Wiring.Set(menu, "keeper", keeper);

            var challengeHud = Add<ChallengeHud>(hud, document, game);
            Wiring.Set(challengeHud, "keeper", keeper);
            Wiring.Set(challengeHud, "menu", menu);
            Wiring.Set(challengeHud, "sounds", sounds);
            return menu;
        }

        private static SettingsPanel BuildSettings(GameObject hud, UIDocument document, ToastView toast, SoundPlayer sounds)
        {
            var keys = Add<KeySettings>(hud, document);
            Add<PlaySettings>(hud, document);

            var look = Add<LookSettings>(hud, document);
            Wiring.SetArray(look, "textFonts", TextFonts.Select(LoadFont).ToArray());
            Wiring.SetArray(look, "headingFonts", HeadingFonts.Select(LoadFont).ToArray());

            var sound = Add<SoundControls>(hud, document);
            Wiring.Set(sound, "toast", toast);
            Wiring.Set(sound, "keySettings", keys);
            Wiring.Set(sound, "player", sounds);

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
