using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Kit.EditorTools
{
    /// <summary>
    /// Everything about the project that is not a file somebody wrote: four render pipelines, quality levels, player settings, icons, shaders to include, a first scene.
    /// Safe to run again at any time: tools/unity.sh Kit.EditorTools.Setup.Run
    /// </summary>
    public static class Setup
    {
        public static readonly string[] Tiers = { "Low", "Medium", "High", "Ultra" };
        const string Dir = "Assets/Settings/Kit";

        [MenuItem("Kit/Set up project")]
        public static void Run()
        {
            var c = KitConfig.Load(); Directory.CreateDirectory(Dir); Directory.CreateDirectory("Assets/Scenes"); AssetDatabase.Refresh();
            var pipes = Tiers.Select((n, i) => Pipeline(n, i)).ToArray(); Quality(pipes); Player(c); Icons(); Shaders(c); Scenes(c);
            foreach (var m in TypeCache.GetMethodsWithAttribute<SetupStepAttribute>().OrderBy(m => ((SetupStepAttribute)Attribute.GetCustomAttribute(m, typeof(SetupStepAttribute))).Order).ThenBy(m => m.DeclaringType.FullName + m.Name, StringComparer.Ordinal))
                try { m.Invoke(null, null); Debug.Log("SETUP step " + m.DeclaringType.Name + "." + m.Name); } catch (Exception e) { Debug.LogError("SETUP step " + m.DeclaringType.Name + "." + m.Name + " failed: " + (e.InnerException ?? e)); }
            AssetDatabase.SaveAssets(); Debug.Log($"SETUP ok: {c.product} {c.version} ({c.id})");
        }

        // ---------------------------------------------------------------- helpers
        public static T Asset<T>(string path, Func<T> make) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = make(); AssetDatabase.CreateAsset(a, path); } return a; }
        public static void Set(SerializedObject o, string n, object v)
        {
            var p = o.FindProperty(n); if (p == null) { Debug.LogWarning("SETUP no property " + n + " on " + o.targetObject.GetType().Name); return; }
            switch (v) { case bool b: p.boolValue = b; break; case int i: p.intValue = i; break; case float f: p.floatValue = f; break; case Vector3 q: p.vector3Value = q; break; case Object x: p.objectReferenceValue = x; break; }
        }

        // ---------------------------------------------------------------- pipelines
        static UniversalRenderPipelineAsset Pipeline(string name, int t)
        {
            var rd = Asset($"{Dir}/{name}Renderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); rd.renderingMode = RenderingMode.Forward;
            { var ro = new SerializedObject(rd); Set(ro, "m_IntermediateTextureMode", 0); ro.ApplyModifiedPropertiesWithoutUndo(); }

            var ao = Feature(rd, typeof(ScreenSpaceAmbientOcclusion)); ao.SetActive(t > 0); { var s = new SerializedObject(ao); Set(s, "m_Settings.Intensity", 1.4f); Set(s, "m_Settings.Radius", .45f); Set(s, "m_Settings.DirectLightingStrength", .3f); Set(s, "m_Settings.Falloff", 120f); Set(s, "m_Settings.Downsample", t < 3); s.ApplyModifiedPropertiesWithoutUndo(); }
            // Every renderer feature in the namespace Kit is added to all four tiers. A feature may have "public void OnKitSetup(string tier)" to set itself up (shaders, quality, SetActive).
            foreach (var ty in TypeCache.GetTypesDerivedFrom<ScriptableRendererFeature>().Where(x => !x.IsAbstract && (x.Namespace ?? "").StartsWith("Kit", StringComparison.Ordinal)).OrderBy(x => x.Name, StringComparer.Ordinal))
            { var f = Feature(rd, ty); var m = ty.GetMethod("OnKitSetup", new[] { typeof(string) }); if (m != null) m.Invoke(f, new object[] { name }); EditorUtility.SetDirty(f); }
            EditorUtility.SetDirty(rd);

            // A second, plain renderer for mirror and minimap cameras: no features, so a reflection never pays for ambient occlusion or fog passes.
            var pm = Asset($"{Dir}/MirrorRenderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>()); pm.postProcessData = rd.postProcessData; pm.renderingMode = RenderingMode.Forward; EditorUtility.SetDirty(pm);

            var a = Asset($"{Dir}/{name}.asset", () => UniversalRenderPipelineAsset.Create(rd)); var o = new SerializedObject(a);
            { var l = o.FindProperty("m_RendererDataList"); l.arraySize = 2; l.GetArrayElementAtIndex(0).objectReferenceValue = rd; l.GetArrayElementAtIndex(1).objectReferenceValue = pm; }
            Set(o, "m_RequireDepthTexture", true); Set(o, "m_RequireOpaqueTexture", t > 0); Set(o, "m_SupportsHDR", true); Set(o, "m_MSAA", new[] { 1, 2, 4, 4 }[t]); Set(o, "m_RenderScale", new[] { .8f, 1f, 1f, 1f }[t]);
            Set(o, "m_MainLightRenderingMode", 1); Set(o, "m_MainLightShadowsSupported", true); Set(o, "m_MainLightShadowmapResolution", new[] { 1024, 2048, 4096, 4096 }[t]);
            Set(o, "m_AdditionalLightsRenderingMode", 1); Set(o, "m_AdditionalLightsPerObjectLimit", new[] { 4, 6, 8, 8 }[t]); Set(o, "m_AdditionalLightShadowsSupported", t > 0); Set(o, "m_AdditionalLightsShadowmapResolution", new[] { 512, 1024, 2048, 4096 }[t]);
            Set(o, "m_ShadowDepthBias", 1f); Set(o, "m_ShadowNormalBias", .6f);
            Set(o, "m_SoftShadowsSupported", true); Set(o, "m_SoftShadowQuality", new[] { 1, 2, 3, 3 }[t]); Set(o, "m_ColorGradingMode", 1); Set(o, "m_ColorGradingLutSize", 32); Set(o, "m_UseSRPBatcher", true); Set(o, "m_SupportsDynamicBatching", false);
            o.ApplyModifiedPropertiesWithoutUndo();
            // Unity 7 keeps shadow distance and cascades in a volume component, not in the pipeline asset. Each tier has its own default volume; a Volume in your scene wins over it.
            var vp = Asset($"{Dir}/{name}Volume.asset", () => ScriptableObject.CreateInstance<VolumeProfile>()); if (!vp.TryGet<ShadowsVolumeOverride>(out var sv)) { sv = vp.Add<ShadowsVolumeOverride>(false); sv.name = "Shadows"; AssetDatabase.AddObjectToAsset(sv, vp); }
            sv.maxShadowDistance.Override(new[] { 35f, 50f, 70f, 90f }[t]); sv.cascadeCount.Override(new[] { 2, 2, 4, 4 }[t]); sv.cascadeSplit0.Override(new[] { .25f, .25f, .07f, .07f }[t]); sv.cascadeSplit1.Override(.2f); sv.cascadeSplit2.Override(.47f); sv.lastCascadeBorder.Override(.2f); EditorUtility.SetDirty(sv); EditorUtility.SetDirty(vp);
            a.volumeProfile = vp; EditorUtility.SetDirty(a); return a;
        }

        static ScriptableRendererFeature Feature(UniversalRendererData rd, Type ty)
        {
            var f = rd.rendererFeatures.FirstOrDefault(x => x && x.GetType() == ty); if (f) return f;
            f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ty); f.name = ty.Name; AssetDatabase.AddObjectToAsset(f, rd); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
            var o = new SerializedObject(rd); var l = o.FindProperty("m_RendererFeatures"); var map = o.FindProperty("m_RendererFeatureMap"); l.arraySize++; l.GetArrayElementAtIndex(l.arraySize - 1).objectReferenceValue = f;
            if (map != null) { map.arraySize = l.arraySize; map.GetArrayElementAtIndex(l.arraySize - 1).longValue = id; }
            o.ApplyModifiedPropertiesWithoutUndo(); return f;
        }

        // ---------------------------------------------------------------- quality levels: 0 Low, 1 Medium, 2 High, 3 Ultra
        static void Quality(RenderPipelineAsset[] pipes)
        {
            GraphicsSettings.defaultRenderPipeline = pipes[2]; var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var l = q.FindProperty("m_QualitySettings"); l.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var e = l.GetArrayElementAtIndex(i); void I(string n, int v) { var p = e.FindPropertyRelative(n); if (p != null) p.intValue = v; } void F(string n, float v) { var p = e.FindPropertyRelative(n); if (p != null) p.floatValue = v; }
                e.FindPropertyRelative("name").stringValue = Tiers[i]; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipes[i]; I("vSyncCount", 1); I("anisotropicTextures", i == 0 ? 0 : 1); I("globalTextureMipmapLimit", 0); I("skinWeights", i == 0 ? 2 : 4); F("lodBias", new[] { .8f, 1.2f, 2f, 3f }[i]);
                e.FindPropertyRelative("excludedTargetPlatforms")?.ClearArray();
            }
            q.FindProperty("m_CurrentQuality").intValue = 2; var per = q.FindProperty("m_PerPlatformDefaultQuality"); per.ClearArray(); int k = 0;
            foreach (var (n, v) in new[] { ("Android", 1), ("iPhone", 1), ("Standalone", 2), ("WebGL", 1) }) { per.InsertArrayElementAtIndex(k); var e = per.GetArrayElementAtIndex(k++); e.FindPropertyRelative("first").stringValue = n; e.FindPropertyRelative("second").intValue = v; }
            q.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- player
        static void Player(KitConfig c)
        {
            PlayerSettings.companyName = c.company; PlayerSettings.productName = c.product; PlayerSettings.bundleVersion = c.version; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.gcIncremental = true;
            PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = Color.black;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true;
            bool land = c.orientation != "portrait", port = c.orientation != "landscape"; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = port; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = land; PlayerSettings.statusBarHidden = true;

            foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android }) PlayerSettings.SetApplicationIdentifier(t, c.id);
            // Desktop is CoreCLR (the only desktop runtime of Unity 7 that builds across systems), Web and Android are IL2CPP.
            Try("CoreCLR", () => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.CoreCLR));
            Try("Android IL2CPP", () => { PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium); PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSpeed); });
            // One graphics interface per desktop system: every extra one compiles all shaders again. Vulkan runs on anything Linux drives today, D3D11 on every Windows 10 PC. Android keeps OpenGL ES for phones with poor Vulkan drivers.
            Api(BuildTarget.StandaloneLinux64, GraphicsDeviceType.Vulkan); Api(BuildTarget.StandaloneWindows64, GraphicsDeviceType.Direct3D11); Api(BuildTarget.StandaloneOSX, GraphicsDeviceType.Metal); Api(BuildTarget.Android, GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3); Api(BuildTarget.WebGL, GraphicsDeviceType.OpenGLES3);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.bundleVersionCode = c.Code; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.Android.useCustomKeystore = false;

            PlayerSettings.WebGL.template = "PROJECT:Kit"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.dataCaching = false; PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.initialMemorySize = Mathf.Clamp(c.web.memory, 64, 1024); PlayerSettings.WebGL.maximumMemorySize = 2048; PlayerSettings.WebGL.threadsSupport = false; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.WebGL.showDiagnostics = false; PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off; PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); Set(ps, "activeInputHandler", 1); ps.ApplyModifiedPropertiesWithoutUndo(); EditorSettings.serializationMode = SerializationMode.ForceText;
        }
        static void Api(BuildTarget t, params GraphicsDeviceType[] l) => Try("graphics API " + t, () => { if (PlayerSettings.GetUseDefaultGraphicsAPIs(t)) PlayerSettings.SetUseDefaultGraphicsAPIs(t, false); if (!PlayerSettings.GetGraphicsAPIs(t).SequenceEqual(l)) PlayerSettings.SetGraphicsAPIs(t, l); });
        static void Try(string what, Action a) { try { a(); } catch (Exception e) { Debug.LogWarning("SETUP " + what + " skipped: " + e.Message); } }

        // ---------------------------------------------------------------- icons: Assets/Icon/icon.png, plus icon-adaptive.png and icon-mono.png for Android. tools/icons.sh makes all of them from one picture.
        static void Icons()
        {
            Texture2D Pic(string n)
            {
                string p = $"Assets/Icon/{n}.png"; if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) return null;
                if (ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed || !ti.alphaIsTransparency) { ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            var icon = Pic("icon"); if (!icon) { Debug.LogWarning("SETUP no Assets/Icon/icon.png: run tools/icons.sh <picture>"); return; } var ad = Pic("icon-adaptive") ?? icon; var mono = Pic("icon-mono") ?? ad;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length).ToArray(), IconKind.Application);
            Try("Android icons", () =>
            {
                foreach (var k in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
                {
                    var l = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, k);
                    foreach (var i in l) if (i.maxLayerCount > 2) i.SetTextures(ad, ad, mono); else if (i.maxLayerCount > 1) i.SetTextures(ad, ad); else i.SetTexture(icon);
                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, k, l);
                }
            });
        }

        // ---------------------------------------------------------------- shaders that only code asks for (Shader.Find) are left out of builds unless they are listed
        static void Shaders(KitConfig c)
        {
            var dirs = new[] { "Assets/Kit/Shaders", "Assets/Shaders" }.Concat(c.alwaysInclude ?? new string[0]).Where(AssetDatabase.IsValidFolder).Distinct().ToArray(); if (dirs.Length == 0) return;
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var inc = gs.FindProperty("m_AlwaysIncludedShaders");
            for (int i = inc.arraySize - 1; i >= 0; i--) if (!inc.GetArrayElementAtIndex(i).objectReferenceValue) { inc.DeleteArrayElementAtIndex(i); }
            foreach (var g in AssetDatabase.FindAssets("t:Shader", dirs))
            {
                var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g)); if (!s) continue; bool have = false; for (int i = 0; i < inc.arraySize; i++) have |= inc.GetArrayElementAtIndex(i).objectReferenceValue == s;
                if (!have) { inc.InsertArrayElementAtIndex(inc.arraySize); inc.GetArrayElementAtIndex(inc.arraySize - 1).objectReferenceValue = s; }
            }
            gs.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- scenes
        static void Scenes(KitConfig c)
        {
            if (c.SceneList().Length == 0)
            {
                var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single); EditorSceneManager.SaveScene(s, "Assets/Scenes/Main.unity"); Debug.Log("SETUP made Assets/Scenes/Main.unity");
            }
            EditorBuildSettings.scenes = c.SceneList().Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        }
    }
}
