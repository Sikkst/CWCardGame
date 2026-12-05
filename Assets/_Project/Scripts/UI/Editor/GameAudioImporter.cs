#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Imports only this stage's original WAVs; preserves PCM loop boundaries and streams long themes.</summary>
    public sealed class GameAudioImporter : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Project/Resources/Presentation/Audio/") || !assetPath.EndsWith(".wav")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.loadType = Path.GetFileNameWithoutExtension(assetPath).EndsWith("Theme")
                ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.forceToMono = false; importer.defaultSampleSettings = settings;
        }
    }
}
#endif
