using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Writes every sound of the game as a WAV asset. Sounds on the table come in numbered takes, those that
    /// depend on speed in three strengths: ball_hit_hard_3.wav. To replace one with a recording, put a file with
    /// the same name (and any number of takes) into the Recorded folder and rebuild the scene.
    /// </summary>
    internal static class SoundBuilder
    {
        public const string Folder = "Assets/Billiards/Audio/Generated";
        public const string RecordedFolder = "Assets/Billiards/Audio/Recorded";

        private const int TakesPerStrength = 6;

        // Speeds in m/s that the three strengths are made for. SoundPlayer blends between them.
        private static readonly (string name, float speed)[] Strengths = { ("soft", 0.4f), ("medium", 1.7f), ("hard", 6f) };

        private static readonly List<string> Written = new List<string>();

        [MenuItem("Billiards/Rebuild Sounds")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);
            Written.Clear();

            BuildStrengths("ball_hit", SoundRecipes.BallHit);
            BuildStrengths("cue_strike", SoundRecipes.CueStrike);
            BuildStrengths("cushion", SoundRecipes.Cushion);
            BuildTakes("pocket_empty", 5, random => SoundRecipes.Pocket(false, random));
            BuildTakes("pocket_full", 5, random => SoundRecipes.Pocket(true, random));
            BuildTakes("ball_land", 4, SoundRecipes.BallLand);
            BuildTakes("ball_off_table", 3, SoundRecipes.BallOffTable);
            BuildTakes("double_hit", 3, SoundRecipes.DoubleHit);
            BuildTakes("miscue", 3, SoundRecipes.Miscue);

            Build("ui_click", SoundRecipes.UiClick());
            Build("win", SoundRecipes.Win());
            Build("foul", SoundRecipes.FoulNotes());
            Build("perk", SoundRecipes.Perk());
            Build("trick", SoundRecipes.Trick());
            Build("streak", SoundRecipes.Streak());
            Build("roll_loop", SoundRecipes.RollLoop());
            Build("room_tone_loop", SoundRecipes.RoomToneLoop());
            DeleteOthers();
        }

        private static void BuildStrengths(string name, Func<float, Random, float[]> recipe)
        {
            foreach ((string strength, float speed) in Strengths)
            {
                BuildTakes($"{name}_{strength}", TakesPerStrength, random => recipe(speed, random));
            }
        }

        private static void BuildTakes(string name, int takes, Func<Random, float[]> recipe)
        {
            // The number of the take is the seed, so a rebuild gives the same files again.
            for (int take = 1; take <= takes; take++) Build($"{name}_{take}", recipe(new Random(take)));
        }

        private static void Build(string name, float[] samples)
        {
            string path = $"{Folder}/{name}.wav";
            File.WriteAllBytes(path, WavFile.Encode(samples, Synth.SampleRate));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureImport((AudioImporter)AssetImporter.GetAtPath(path));
            Written.Add(path);
        }

        // Sounds that a recipe no longer makes.
        private static void DeleteOthers()
        {
            foreach (string file in Directory.GetFiles(Folder, "*.wav"))
            {
                string path = file.Replace('\\', '/');
                if (!Written.Contains(path)) AssetDatabase.DeleteAsset(path);
            }
        }

        // Uncompressed: compression would smear the sharp attacks and could open the seams of the loops.
        // All sounds together are about 5 MB.
        private static void ConfigureImport(AudioImporter importer)
        {
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
