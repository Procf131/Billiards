using System.IO;
using System.Linq;
using Billiards.AI;
using Billiards.Core;
using Billiards.Game;
using Billiards.Online;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Builds the whole game scene from code and wires it up. Useful after changing the art or adding a
    /// component. It replaces the scene file, so changes made by hand in the scene are lost.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Billiards/Scenes/Billiards.unity";

        [MenuItem("Billiards/Rebuild Scene")]
        private static void AskAndBuild()
        {
            bool confirmed = EditorUtility.DisplayDialog("Rebuild scene",
                "This replaces the Billiards scene. Changes made by hand in it are lost.", "Rebuild", "Cancel");
            if (confirmed && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildAll();
        }

        /// <summary>No questions asked, for scripts. The generated art and sounds have to exist already.</summary>
        public static void BuildAll()
        {
            GameAssets.CreateFolders();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LightingBuilder.Build();
            CameraRig cameraRig = BuildCamera(TableSetBuilder.BuildAll());
            GameController game = BuildGame(cameraRig);
            HudBuilder.Build(game);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        private static CameraRig BuildCamera(GameObject[] overhead)
        {
            var holder = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = holder.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.farClipPlane = 20f;
            UniversalAdditionalCameraData picture = camera.GetUniversalAdditionalCameraData();
            picture.renderPostProcessing = true;
            // On top of MSAA, which can't smooth highlights that are much brighter than the screen: they sparkled on the balls.
            picture.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            picture.antialiasingQuality = AntialiasingQuality.High;
            holder.AddComponent<AudioListener>();

            var rig = holder.AddComponent<CameraRig>();
            Wiring.Set(rig, "view", camera);
            Wiring.SetArray(rig, "hiddenFromTopDown", overhead);
            rig.FrameTopDown();
            return rig;
        }

        private static GameController BuildGame(CameraRig cameraRig)
        {
            Material lines = GameAssets.LineMaterial();
            var root = new GameObject("Game");

            var input = root.AddComponent<ShotInput>();
            Wiring.Set(input, "cameraRig", cameraRig);

            var placement = Child<CueBallPlacement>(root, "Cue Ball Placement");
            Wiring.Set(placement, "cameraRig", cameraRig);
            Wiring.Set(placement, "ringMaterial", lines);

            var balls = Child<BallViews>(root, "Balls");
            Wiring.Set(balls, "ballPrefab", GameAssets.BallPrefab());
            Wiring.SetArray(balls, "materials", GameAssets.BallMaterials());
            Wiring.SetArray(balls, "snookerMaterials", GameAssets.SnookerMaterials());

            var aimGuide = Child<AimGuide>(root, "Aim Guide");
            Wiring.Set(aimGuide, "cameraRig", cameraRig);
            Wiring.Set(aimGuide, "lineMaterial", lines);
            Wiring.Set(aimGuide, "markMaterial", GameAssets.LoadOrCreate($"{GameAssets.SettingsFolder}/CushionMark.mat",
                () => new Material(Shader.Find("Billiards/Cushion Mark"))));

            var callMarker = Child<CallMarker>(root, "Call Marker");
            Wiring.Set(callMarker, "cameraRig", cameraRig);
            Wiring.Set(callMarker, "ringMaterial", lines);

            GameObject cue = GameAssets.SpawnArt("Cue");
            cue.transform.SetParent(root.transform);
            var cueView = cue.AddComponent<CueView>();
            Wiring.Set(cueView, "fadedMaterial", GameAssets.FadedCue());

            var game = root.AddComponent<GameController>();
            Wiring.Set(game, "physics", GameAssets.Physics());
            Wiring.Set(game, "cameraRig", cameraRig);
            Wiring.Set(game, "shotInput", input);
            Wiring.Set(game, "cueBallPlacement", placement);
            Wiring.Set(game, "ballViews", balls);
            Wiring.Set(game, "cueView", cueView);
            Wiring.Set(game, "aimGuide", aimGuide);
            Wiring.Set(game, "callMarker", callMarker);

            Wiring.Set(Child<ComputerPlayer>(root, "Computer Player"), "controller", game);
            BuildHand(game, cueView);

            var online = Child<OnlineMatch>(root, "Online Match");
            Wiring.Set(online, "game", game);
            Wiring.Set(online.gameObject.AddComponent<LaunchOptions>(), "online", online);

            BuildWildEffects(game, cameraRig, root, lines);

            var goal = Child<GoalMarker>(root, "Challenge Goal");
            Wiring.Set(goal, "game", game);
            Wiring.Set(goal, "cameraRig", cameraRig);
            Wiring.Set(goal, "ringMaterial", lines);
            return game;
        }

        private static void BuildWildEffects(GameController game, CameraRig cameraRig, GameObject root, Material lines)
        {
            var effects = Child<WildBallEffects>(root, "Wild Ball Effects");
            Wiring.Set(effects, "game", game);
            Wiring.Set(effects, "cameraRig", cameraRig);
            Wiring.Set(effects, "ringMaterial", lines);

            var flash = Child<Light>(effects.gameObject, "Flash");
            flash.type = LightType.Point;
            flash.color = Palette.WildColor(BallKind.Bomb);
            flash.range = 1.5f;
            flash.enabled = false;
            Wiring.Set(effects, "flash", flash);
        }

        private const float FingertipRadius = 0.0068f;

        private static void BuildHand(GameController game, CueView cue)
        {
            GameObject hand = GameAssets.SpawnArt("BridgeHand");
            hand.transform.SetParent(game.transform);
            var view = hand.AddComponent<BridgeHandView>();
            Wiring.Set(view, "game", game);
            Wiring.Set(view, "cue", cue);
            Wiring.Set(view, "steepPose", hand.transform.Find(ArtBuilder.SteepHand).gameObject);
            Wiring.Set(view, "airPose", hand.transform.Find(ArtBuilder.AirHand).gameObject);
            Wiring.SetArray(view, "tipShadows", Enumerable.Range(0, 4).Select(_ => ContactShadow.Create(hand.transform, FingertipRadius).transform).ToArray());
            Wiring.SetArray(view, "poses", System.Enum.GetNames(typeof(Bridge)).Select(pose => hand.transform.Find(pose).gameObject).ToArray());
        }

        private static T Child<T>(GameObject parent, string name) where T : Component
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform);
            return child.AddComponent<T>();
        }
    }
}
