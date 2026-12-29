using System.IO; using Kit.EditorTools; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace LongWay.EditorTools {
/// What this game wants done to the project, on top of the kit's own setup. Run by tools/unity.sh Kit.EditorTools.Setup.Run
public static class Project {
  [SetupStep(10)] static void Scene() { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; EditorSceneManager.SaveScene(s, "Assets/Scenes/Main.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) }; }
  // The table has no depth-buffer surfaces to shade, no shadow maps to fill: its shade and shadows are worked out in the shaders.
  [SetupStep(20)] static void Lean() {
    foreach (var n in Setup.Tiers) {
      var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>($"Assets/Settings/Kit/{n}Renderer.asset"); if (rd) { foreach (var f in rd.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion) f.SetActive(false); EditorUtility.SetDirty(rd); }
      var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/Kit/{n}.asset"); if (a) { var o = new SerializedObject(a); Setup.Set(o, "m_RequireDepthTexture", false); Setup.Set(o, "m_RequireOpaqueTexture", false); Setup.Set(o, "m_MainLightShadowsSupported", false); Setup.Set(o, "m_AdditionalLightShadowsSupported", false); o.ApplyModifiedPropertiesWithoutUndo(); }
    }
  }
}
/// How each picture is imported is decided by its name, so nobody has to click.
sealed class ArtImport : AssetPostprocessor {
  void OnPreprocessTexture() {
    var p = assetPath; if (!p.Contains("/Resources/art/") ) return; var i = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(p); bool nor = n.EndsWith("_n"), mask = n.EndsWith("_m"), icon = n.StartsWith("part_") || n.StartsWith("keypart_") || n.StartsWith("guest_") || n.StartsWith("ui_");
    bool data = nor || mask || n == "noise" || n == "caustic" || n.StartsWith("glass_smudge"); i.sRGBTexture = !data; i.textureType = TextureImporterType.Default; i.mipmapEnabled = true; i.alphaIsTransparency = !data && !icon ? n.EndsWith("_a") : icon; i.wrapMode = icon || n.StartsWith("gear") || n.StartsWith("arm") || n.StartsWith("home_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
    i.anisoLevel = 4; i.maxTextureSize = 2048; i.textureCompression = nor ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed; i.npotScale = TextureImporterNPOTScale.None; i.streamingMipmaps = false;
  }
  void OnPreprocessAudio() {
    if (!assetPath.Contains("/Resources/audio/")) return; var i = (AudioImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath); bool bed = n.StartsWith("bed"); i.loadInBackground = bed; i.forceToMono = !bed && !n.StartsWith("sfx_last");
    var s = i.defaultSampleSettings; s.loadType = bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = bed ? .55f : .6f; s.preloadAudioData = !bed; i.defaultSampleSettings = s;
  }
}
}
