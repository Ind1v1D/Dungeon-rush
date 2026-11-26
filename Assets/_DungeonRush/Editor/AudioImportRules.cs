using UnityEditor;
using UnityEngine;

namespace DungeonRush.EditorTools
{
    /// <summary>
    /// Import rules for Resources/Audio: music streams from disk (Vorbis), short sound effects are
    /// decompressed on load so they play with no delay.
    /// </summary>
    public class AudioImportRules : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var importer = (AudioImporter)assetImporter;
            bool music = System.IO.Path.GetFileName(assetPath).StartsWith("Music_");
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.75f;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = !music;
            importer.defaultSampleSettings = s;
            importer.forceToMono = !music;
            importer.loadInBackground = music;
        }
    }
}
