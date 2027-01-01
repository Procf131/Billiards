using UnityEditor;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Import settings for every sound of the game, applied while Unity imports it, so that each file is only
    /// imported once. Recordings get the same treatment.
    /// </summary>
    internal sealed class SoundImportSettings : AssetPostprocessor
    {
        // Uncompressed: compression would smear the sharp attacks and could open the seams of the loops.
        // All sounds together are about 6 MB.
        private void OnPreprocessAudio()
        {
            bool isOurs = assetPath.StartsWith(SoundBuilder.Folder) || assetPath.StartsWith(SoundBuilder.RecordedFolder);
            if (!isOurs) return;

            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
        }
    }
}
