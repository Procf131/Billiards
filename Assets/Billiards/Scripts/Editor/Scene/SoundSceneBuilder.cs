using System.Collections.Generic;
using System.IO;
using Billiards.Game;
using Billiards.Presentation;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>The Sound object: hits, rolling, room tone and the echo of the room.</summary>
    internal static class SoundSceneBuilder
    {
        // Serialized field on SoundPlayer, file name without strength and number of the take.
        private static readonly (string field, string file)[] Layered =
        {
            ("ballHit", "ball_hit")
        };

        private static readonly (string field, string file)[] Hits = { ("cueStrike", "cue_strike"), ("cushion", "cushion") };

        /// <summary>Folders with their own hits, in the order of the buttons in Settings.uxml. The last one is the ordinary folder.</summary>
        private static readonly string[] HitSets = { "Soft/", "Crisp/", "" };

        /// <summary>In the order of the buttons in Settings.uxml.</summary>
        private static readonly string[] Miscues = { "Miscue/hollow", "Miscue/wood", "Miscue/sharp" };

        private static readonly (string field, string file)[] Takes =
        {
            ("pocketEmpty", "pocket_empty"), ("pocketFull", "pocket_full"), ("ballLand", "ball_land"),
            ("ballOffTable", "ball_off_table"), ("doubleHit", "double_hit"),
            ("blast", "blast")
        };

        private static readonly (string field, string file)[] Single =
        {
            ("uiClick", "ui_click"), ("win", "win"), ("foul", "foul"),
            ("perk", "perk"), ("trick", "trick"), ("streak", "streak")
        };

        private static readonly string[] Strengths = { "soft", "medium", "hard" };

        public static SoundPlayer Build(GameController game, Camera view)
        {
            var root = new GameObject("Sound");
            AddRoomEcho(root);

            var rolling = root.AddComponent<RollingSound>();
            Wiring.Set(rolling, "game", game);
            Wiring.Set(rolling, "roll", Clip("roll_loop"));

            Wiring.Set(root.AddComponent<Ambience>(), "roomTone", Clip("room_tone_loop"));
            return BuildPlayer(root, game, view);
        }

        private static SoundPlayer BuildPlayer(GameObject root, GameController game, Camera view)
        {
            var player = root.AddComponent<SoundPlayer>();
            Wiring.Set(player, "game", game);
            Wiring.Set(player, "view", view);

            foreach ((string field, string file) in Layered)
            {
                foreach (string strength in Strengths)
                {
                    Wiring.SetArray(player, $"{field}.{strength}.clips", AllTakes($"{file}_{strength}"));
                }
            }
            Wiring.SetSize(player, "hitSounds", HitSets.Length);
            for (int i = 0; i < HitSets.Length; i++)
            {
                foreach ((string field, string file) in Hits)
                {
                    foreach (string strength in Strengths)
                    {
                        Wiring.SetArray(player, $"hitSounds.Array.data[{i}].{field}.{strength}.clips", AllTakes($"{HitSets[i]}{file}_{strength}"));
                    }
                }
            }
            Wiring.SetSize(player, "miscues", Miscues.Length);
            for (int i = 0; i < Miscues.Length; i++) Wiring.SetArray(player, $"miscues.Array.data[{i}].clips", AllTakes(Miscues[i]));
            foreach ((string field, string file) in Takes) Wiring.SetArray(player, $"{field}.clips", AllTakes(file));
            foreach ((string field, string file) in Single) Wiring.Set(player, field, Clip(file));
            return player;
        }

        /// <summary>
        /// A small room with carpet, barely noticeable. Levels are in hundredths of a decibel. The echo starts late and quiet enough to leave
        /// the click itself dry. One zone covers the whole room, so it works in every camera view.
        /// </summary>
        private static void AddRoomEcho(GameObject root)
        {
            var zone = root.AddComponent<AudioReverbZone>();
            zone.minDistance = 30f;
            zone.maxDistance = 40f;
            zone.reverbPreset = AudioReverbPreset.User;
            zone.room = -2300;
            zone.roomHF = -600; // carpet and cloth swallow the high part
            zone.decayTime = 0.45f;
            zone.decayHFRatio = 0.6f;
            zone.reflections = -2200;
            zone.reflectionsDelay = 0.008f;
            zone.reverb = -200;
            zone.reverbDelay = 0.015f;
        }

        /// <summary>name_1, name_2 and so on, as many as there are. Recordings replace all generated takes at once.</summary>
        private static List<AudioClip> AllTakes(string name)
        {
            string folder = File.Exists(PathOf(SoundBuilder.RecordedFolder, name + "_1"))
                ? SoundBuilder.RecordedFolder
                : SoundBuilder.Folder;

            var clips = new List<AudioClip> { Load(folder, name + "_1") };
            while (File.Exists(PathOf(folder, $"{name}_{clips.Count + 1}"))) clips.Add(Load(folder, $"{name}_{clips.Count + 1}"));
            return clips;
        }

        private static AudioClip Clip(string name)
        {
            bool isRecorded = File.Exists(PathOf(SoundBuilder.RecordedFolder, name));
            return Load(isRecorded ? SoundBuilder.RecordedFolder : SoundBuilder.Folder, name);
        }

        private static AudioClip Load(string folder, string name)
        {
            return GameAssets.Load<AudioClip>(PathOf(folder, name));
        }

        private static string PathOf(string folder, string name)
        {
            return $"{folder}/{name}.wav";
        }
    }
}
