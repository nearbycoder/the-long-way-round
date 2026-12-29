using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Kit.EditorTools
{
    /// <summary>kit.json at the project root: the one place for name, slug, id and version. tools/*.sh and the web page read the same file.</summary>
    [Serializable]
    public class KitConfig
    {
        public string product = "Kit Showroom", slug = "kit-showroom", id = "com.nearbycoder.kitshowroom", version = "1.0.0", company = "Nearbycoder", description = "";
        public string orientation = "any";          // any, landscape or portrait
        public string[] scenes = new string[0];     // empty: every scene in Assets/Scenes, or the kit's own when there is none
        public string[] alwaysInclude = new string[0]; // extra folders whose shaders must be in the build although only code uses them
        public string[] keepKeywords = new string[0];  // shader keywords that StripShaders.cs would drop but this game uses
        public Web web = new Web();
        [Serializable] public class Web { public string accent = "#ffd27a", background = "#0b0d12", text = "#f6f1e7", tagline = ""; public string[] lines = new string[0]; public int memory = 256; }

        public static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        public static string File => Path.Combine(Root, "kit.json");
        public static KitConfig Load()
        {
            var c = new KitConfig();
            if (System.IO.File.Exists(File)) JsonUtility.FromJsonOverwrite(System.IO.File.ReadAllText(File), c); else Debug.LogWarning("KIT no kit.json in " + Root);
            return c;
        }
        /// <summary>File name of the desktop program: the product name without spaces and signs.</summary>
        public string Exe { get { var s = Regex.Replace(string.Join("", product.Split(' ').Where(w => w.Length > 0).Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1))), "[^A-Za-z0-9]", ""); return s.Length > 0 ? s : "Game"; } }
        /// <summary>Folder-safe product name: no slash, colon and friends (the Mac app and the zip folder are called this).</summary>
        public string Safe => Regex.Replace(product, "[\\\\/:*?\"<>|]", "").Trim();
        public int Code { get { var v = new Version(version); return v.Major * 10000 + v.Minor * 100 + Math.Max(0, v.Build); } }
        public string[] SceneList()
        {
            if (scenes != null && scenes.Length > 0) return scenes;
            var l = new List<string>(); foreach (var d in new[] { "Assets/Scenes", "Assets/Kit/Scenes" })
                if (l.Count == 0 && Directory.Exists(Path.Combine(Root, d))) l.AddRange(Directory.GetFiles(Path.Combine(Root, d), "*.unity", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Root, f).Replace('\\', '/')).OrderBy(f => Path.GetFileName(f) == "Main.unity" ? 0 : 1).ThenBy(f => f, StringComparer.Ordinal));
            return l.ToArray();
        }
    }

    /// <summary>Put this on a static method without arguments and Setup.Run calls it, lowest order first, after the kit's own steps. For what your game wants done to the project.</summary>
    [AttributeUsage(AttributeTargets.Method)] public class SetupStepAttribute : Attribute { public readonly int Order; public SetupStepAttribute(int order = 0) { Order = order; } }
}
