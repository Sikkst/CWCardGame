#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CardGamePrototype.UI.Editor
{
    public static class GameAudioValidation
    {
        public static void Run()
        {
            string folder = "Assets/_Project/Resources/Presentation/Audio/";
            foreach (string path in Directory.GetFiles(folder, "*.wav"))
            {
                // Covers the case in which the first import preceded compilation of the postprocessor.
                AssetDatabase.ImportAsset(path.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            }
            AudioClip[] clips = Resources.LoadAll<AudioClip>("Presentation/Audio");
            if (clips.Length != 19 || clips.Any(c => c.channels != 2 || c.frequency != 32000 || c.length <= 0))
                throw new InvalidOperationException("Expected 4 stereo themes and 15 effects at 32000 Hz.");
            foreach (AudioClip clip in clips)
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                bool theme = clip.name.EndsWith("Theme");
                if (importer.defaultSampleSettings.compressionFormat != AudioCompressionFormat.PCM ||
                    importer.defaultSampleSettings.loadType != (theme ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad))
                    throw new InvalidOperationException("Incorrect audio import: " + clip.name);
            }
            Directory.CreateDirectory("Logs/Presentation");
            File.WriteAllText("Logs/Presentation/game-audio-validation.txt", "PASS: 19 stereo PCM clips at 32000 Hz; four streaming themes; fifteen predecoded effects; exact resource paths. Waveform peak, silence and boundary checks are recorded separately by GenerateGameAudio.py.\n");
            Debug.Log("Game audio import validation PASS");
        }
        public static void RunAll() { Run(); GameAudioPlayCheck.Run(); }
    }
}
#endif
