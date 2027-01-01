using Billiards.Game;
using Billiards.Presentation;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>The Sound object: hits, rolling, room tone and the echo of the room.</summary>
    internal static class SoundSceneBuilder
    {
        // Serialized field on SoundPlayer, file name in the generated sounds.
        private static readonly (string field, string file)[] Clips =
        {
            ("ballHit", "ball_hit"),
            ("cushion", "cushion"),
            ("cueStrike", "cue_strike"),
            ("pocketDrop", "pocket_drop"),
            ("miscue", "miscue"),
            ("uiClick", "ui_click"),
            ("win", "win"),
            ("foul", "foul")
        };

        public static SoundPlayer Build(GameController game, Camera view)
        {
            var root = new GameObject("Sound");
            AddRoomEcho(root);

            var rolling = root.AddComponent<RollingSound>();
            Wiring.Set(rolling, "game", game);
            Wiring.Set(rolling, "roll", Clip("roll_loop"));

            Wiring.Set(root.AddComponent<Ambience>(), "roomTone", Clip("room_tone_loop"));

            var player = root.AddComponent<SoundPlayer>();
            Wiring.Set(player, "game", game);
            Wiring.Set(player, "view", view);
            foreach ((string field, string file) in Clips) Wiring.Set(player, field, Clip(file));
            return player;
        }

        /// <summary>
        /// A small hall. Levels are in hundredths of a decibel. The echo starts late and quiet enough to leave
        /// the click itself dry. One zone covers the whole room, so it works in every camera view.
        /// </summary>
        private static void AddRoomEcho(GameObject root)
        {
            var zone = root.AddComponent<AudioReverbZone>();
            zone.minDistance = 30f;
            zone.maxDistance = 40f;
            zone.reverbPreset = AudioReverbPreset.User;
            zone.room = -1300;
            zone.roomHF = -600; // carpet and cloth swallow the high part
            zone.decayTime = 0.75f;
            zone.decayHFRatio = 0.6f;
            zone.reflections = -1400;
            zone.reflectionsDelay = 0.008f;
            zone.reverb = -200;
            zone.reverbDelay = 0.015f;
        }

        private static AudioClip Clip(string file)
        {
            return GameAssets.Load<AudioClip>($"{SoundBuilder.Folder}/{file}.wav");
        }
    }
}
