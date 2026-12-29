using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Kit.EditorTools
{
    /// <summary>Players from the command line. Use tools/build.sh, which picks the right copy of the project, the lock and the keys. Output goes to KIT_OUT, or build/out next to the project.</summary>
    public static class Build
    {
        static string Out => Environment.GetEnvironmentVariable("KIT_OUT") is string s && s.Length > 0 ? s : Path.GetFullPath(KitConfig.Root + "/../build/out");
        static bool Quick => Array.IndexOf(Environment.GetCommandLineArgs(), "-quick") >= 0;

        static bool Go(KitConfig c, BuildTarget t, string path, BuildOptions o)
        {
            // Version and name always come from kit.json, also when nobody ran Setup since the last change.
            PlayerSettings.productName = c.product; PlayerSettings.bundleVersion = c.version; PlayerSettings.Android.bundleVersionCode = c.Code;
            string full = Path.Combine(Out, path); Directory.CreateDirectory(Path.GetDirectoryName(full)); var scenes = c.SceneList(); if (scenes.Length == 0) { Debug.LogError("BUILD no scenes: put one in Assets/Scenes"); EditorApplication.Exit(4); return false; }
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, target = t, targetGroup = BuildPipeline.GetBuildTargetGroup(t), locationPathName = full, options = o });
            foreach (var m in r.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Select(m => m.content).Distinct().Take(12)) Debug.Log("BUILD error: " + m.Split('\n')[0]);
            Debug.Log($"BUILD {t} {r.summary.result} {r.summary.totalSize / 1048576} MB {r.summary.totalTime.TotalSeconds:0} s errors {r.summary.totalErrors} scenes {string.Join(" ", scenes.Select(Path.GetFileNameWithoutExtension))}");
            if (r.summary.result == BuildResult.Succeeded) return true; EditorApplication.Exit(3); return false;
        }

        /// <summary>Setup and then the build named in KIT_BUILD, in one editor start.</summary>
        public static void With() { Setup.Run(); var n = Environment.GetEnvironmentVariable("KIT_BUILD"); var m = typeof(Build).GetMethod(n ?? ""); if (m == null) { Debug.LogError("BUILD unknown target " + n); EditorApplication.Exit(4); return; } m.Invoke(null, null); }

        static void Fresh(string dir) { string d = Path.Combine(Out, dir); if (Directory.Exists(d)) Directory.Delete(d, true); }
        static void Core() => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.CoreCLR);
        static BuildOptions Pack => Quick ? BuildOptions.CompressWithLz4 : BuildOptions.CompressWithLz4HC;

        /// <summary>Unpacked player for tests, for the computer the editor runs on (Linux, or a Mac): seconds instead of minutes once the project is warm.</summary>
        public static void Dev() { var c = KitConfig.Load(); bool mac = Application.platform == RuntimePlatform.OSXEditor; Core(); Fresh("dev"); Go(c, mac ? BuildTarget.StandaloneOSX : BuildTarget.StandaloneLinux64, mac ? $"dev/{c.Safe}.app" : $"dev/{c.Exe}.x86_64", BuildOptions.Development); }
        public static void Linux() { var c = KitConfig.Load(); Core(); Fresh("linux"); Go(c, BuildTarget.StandaloneLinux64, $"linux/{c.Exe}.x86_64", Pack); }
        public static void Windows() { var c = KitConfig.Load(); Core(); Fresh("windows"); Go(c, BuildTarget.StandaloneWindows64, $"windows/{c.Exe}.exe", Pack); }
        public static void Mac() { var c = KitConfig.Load(); Core(); Fresh("mac"); Go(c, BuildTarget.StandaloneOSX, $"mac/{c.Safe}.app", Pack); }

        /// <summary>One installable file. The key comes from outside (tools/android.sh): updates install over each other only while they are all signed with the same one.</summary>
        public static void Android()
        {
            var c = KitConfig.Load(); string key = Environment.GetEnvironmentVariable("KIT_KEYSTORE"), pass = Environment.GetEnvironmentVariable("KIT_KEYPASS"); bool own = !string.IsNullOrEmpty(key) && File.Exists(key);
            PlayerSettings.Android.useCustomKeystore = own; if (own) { PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = pass; PlayerSettings.Android.keyaliasName = "release"; } else Debug.Log("BUILD android: no key given, signed with the debug key of this machine");
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Quick ? Il2CppCompilerConfiguration.Debug : Il2CppCompilerConfiguration.Release); EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; Fresh("android");
            bool ok = false; try { ok = Go(c, BuildTarget.Android, $"android/{c.slug}.apk", BuildOptions.CompressWithLz4); }
            finally { PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keyaliasName = ""; AssetDatabase.SaveAssets(); }      // no folder names of this computer in ProjectSettings
        }

        /// <summary>
        /// Twice from the same code: computers read DXT, phones read ASTC, and either would unpack the other's textures to four bytes a pixel and run out of memory. The page picks.
        /// -quick skips the phone half and most of the optimising.
        /// </summary>
        public static void Web()
        {
            var c = KitConfig.Load(); PlayerSettings.WebGL.template = "PROJECT:Kit"; Fresh("web"); Fresh("web-phone");
            CodeOptimization(Quick ? "BuildTimes" : "RuntimeSpeedLTO"); PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Quick ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
            if (!Quick) { Textures(true); if (!Go(c, BuildTarget.WebGL, "web-phone", BuildOptions.None)) return; }
            Textures(false); if (!Go(c, BuildTarget.WebGL, "web", BuildOptions.None)) return; WebPack.Run(c, Out + "/web", Quick ? null : Out + "/web-phone");
        }
        // By name, because the class lives in the web module and this file must also compile on a machine without it.
        static void CodeOptimization(string v)
        {
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.WebGL.UserBuildSettings")).FirstOrDefault(x => x != null); var p = t?.GetProperty("codeOptimization"); if (p == null) { Debug.LogWarning("BUILD no codeOptimization setting"); return; }
            p.SetValue(null, Enum.Parse(p.PropertyType, v));
        }
        static readonly Dictionary<string, TextureImporterPlatformSettings> before = new();
        /// <summary>BuildPlayer goes back to its own subtarget, whatever webGLBuildSubtarget says: textures left on Automatic stayed DXT, and phones unpacked them to four bytes a pixel. So every compressed texture gets its ASTC format by name for the phone half, and its own setting back for the other.</summary>
        static void Textures(bool phone)
        {
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.DXT; var list = phone ? AssetDatabase.FindAssets("t:Texture", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray() : before.Keys.ToArray(); if (phone) before.Clear(); var change = new List<string>();
            foreach (var path in list)
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter i)) continue;
                if (!phone) { i.SetPlatformTextureSettings(before[path]); AssetDatabase.WriteImportSettingsIfDirty(path); change.Add(path); continue; }
                var s = i.GetPlatformTextureSettings("WebGL"); before[path] = i.GetPlatformTextureSettings("WebGL"); if (!s.overridden) { s.overridden = true; s.maxTextureSize = i.maxTextureSize; s.textureCompression = i.textureCompression; s.format = TextureImporterFormat.Automatic; }
                string f = s.format.ToString(); if ((int)s.format == -1 ? s.textureCompression == TextureImporterCompression.Uncompressed : !(f.StartsWith("DXT") || f.StartsWith("BC"))) { before.Remove(path); continue; }
                s.format = s.textureCompression == TextureImporterCompression.CompressedHQ ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; i.SetPlatformTextureSettings(s); AssetDatabase.WriteImportSettingsIfDirty(path); change.Add(path);
            }
            AssetDatabase.StartAssetEditing(); try { foreach (var p in change) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); } finally { AssetDatabase.StopAssetEditing(); }
            if (!phone) before.Clear(); int astc = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }).Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).Count(t => t && t.format.ToString().StartsWith("ASTC"));
            Debug.Log($"BUILD web textures for {(phone ? "phones" : "computers")}: {change.Count} read again, {astc} are ASTC now"); if (phone && change.Count > 0 && astc == 0) { Debug.LogError("BUILD no texture is ASTC"); EditorApplication.Exit(5); }
        }
    }
}
