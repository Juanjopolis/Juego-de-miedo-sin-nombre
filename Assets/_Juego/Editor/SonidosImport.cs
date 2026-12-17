using UnityEditor;
using UnityEngine;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Los sonidos largos quedan comprimidos en memoria; los cortos, listos para sonar sin demora.</summary>
    class SonidosImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Sonidos/")) return;
            var imp = (AudioImporter)assetImporter;
            bool big = new System.IO.FileInfo(assetPath).Length > 60000;
            var s = imp.defaultSampleSettings;
            s.loadType = big ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.75f;
            s.preloadAudioData = true;
            imp.defaultSampleSettings = s;
            imp.loadInBackground = false;
        }
    }
}
