using System.IO;
using UnityEditor;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>Writes every sound of the game as a WAV asset.</summary>
    internal static class SoundBuilder
    {
        public const string Folder = "Assets/Billiards/Audio/Generated";

        [MenuItem("Billiards/Rebuild Sounds")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);
            Build("ball_hit", SoundRecipes.BallHit());
            Build("cushion", SoundRecipes.Cushion());
            Build("cue_strike", SoundRecipes.CueStrike());
            Build("pocket_drop", SoundRecipes.PocketDrop());
            Build("miscue", SoundRecipes.Miscue());
            Build("ui_click", SoundRecipes.UiClick());
            Build("win", SoundRecipes.Win());
            Build("foul", SoundRecipes.FoulNotes());
            Build("roll_loop", SoundRecipes.RollLoop());
            Build("room_tone_loop", SoundRecipes.RoomToneLoop());
        }

        private static void Build(string name, float[] samples)
        {
            string path = $"{Folder}/{name}.wav";
            File.WriteAllBytes(path, WavFile.Encode(samples, Synth.SampleRate));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureImport((AudioImporter)AssetImporter.GetAtPath(path));
        }

        // Uncompressed: compression would smear the sharp attacks and could open the seams of the loops.
        // All sounds together are about 3 MB.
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
