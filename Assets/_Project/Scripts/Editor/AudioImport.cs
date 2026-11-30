using UnityEditor;
using UnityEngine;

namespace Gladiator.EditorTools
{
    /// <summary>
    /// Import settings for the recorded audio (Assets/Resources/Audio): the music streams from disk (a minute and a
    /// half of stereo would take megabytes of memory each), the long ambiences stay compressed in memory, the short
    /// sounds are decompressed when loaded (they play many at once and are read for the level report), all mono but the music.
    /// </summary>
    public class AudioImport : AssetPostprocessor
    {
        const string Music = "Assets/Resources/Audio/Music/";
        const string Sfx = "Assets/Resources/Audio/Sfx/";
        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            bool music = assetPath.StartsWith(Music), sfx = assetPath.StartsWith(Sfx);
            if (!music && !sfx) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            if (music)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.quality = 0.6f;
                ai.forceToMono = false;
            }
            else
            {
                bool loop = assetPath.Contains("_loop_");
                s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.quality = 0.7f;
                ai.forceToMono = !loop;
            }
            ai.defaultSampleSettings = s;
            ai.loadInBackground = music;
        }
    }
}
