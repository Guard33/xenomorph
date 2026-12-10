using UnityEditor;
using UnityEngine;

// Level music in Assets/Resources/Music streams from disk and is compressed (Vorbis),
// so a 12 MB .wav adds about 1 MB to the build and doesn't sit in memory.
public class MusicImporter : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Replace('\\', '/').StartsWith("Assets/Resources/Music/")) return;
        var ai = (AudioImporter)assetImporter;
        var s = ai.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.6f;
        ai.defaultSampleSettings = s;
        ai.forceToMono = false;
        ai.loadInBackground = true;
    }
}
