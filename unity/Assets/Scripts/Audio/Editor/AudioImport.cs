#if UNITY_EDITOR
using UnityEditor; using UnityEngine;
namespace LongWay {
/// How the samples are packed: everything decoded up front except the beds and the sung loops, which load when they are wanted.
sealed class AudioImport : AssetPostprocessor {
  public override uint GetVersion() => 4; public override int GetPostprocessOrder() => 100;      // after every other rule for sounds: these are the ones that count
  void OnPreprocessAudio() {
    if (!assetPath.Contains("Resources/audio/")) return; var a = (AudioImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool bed = n.StartsWith("bed_"), hum = n.StartsWith("hum_");
    a.forceToMono = false; a.loadInBackground = bed || hum; a.ambisonic = false; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = bed ? .55f : .62f; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = !(bed || hum); a.defaultSampleSettings = s;
    if (bed) { var d = s; d.loadType = AudioClipLoadType.CompressedInMemory; a.SetOverrideSampleSettings("Standalone", d); }
    var w = s; w.compressionFormat = AudioCompressionFormat.AAC; w.quality = bed ? .5f : .6f; a.SetOverrideSampleSettings("WebGL", w);
  }
}
}
#endif
