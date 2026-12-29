using System; using System.Collections.Generic; using System.IO; using System.Reflection; using LongWay.Core; using UnityEditor; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace LongWay.EditorTools {
/// Makes the render pipeline and base materials, and photographs the table without pressing play.
/// LookLab.MakePipeline  once per project.   LookLab.Shot  pictures to $LAB_OUT (default ../build/look), chosen with $LAB, for example "1 3p 4 tech7".
public static class LookLab {
  public static readonly string[] Shaders = { "Glass", "World", "WorldRing", "Brass", "Machine", "Sun", "Haze", "Lens" };
  [MenuItem("Long Way/Make pipeline")] public static void MakePipeline() {
    Directory.CreateDirectory("Assets/Settings"); Directory.CreateDirectory("Assets/Resources/mats"); const string rp = "Assets/Settings/LongWayRenderer.asset", ap = "Assets/Settings/LongWayURP.asset";
    var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp); if (!rd) { rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, rp); }
    var pp = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); if (!pp) Debug.LogError("SETUP no post process data"); rd.postProcessData = pp; rd.renderingMode = RenderingMode.Forward; EditorUtility.SetDirty(rd);
    var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ap); if (!a) { a = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(a, ap); }
    a.supportsHDR = true; a.msaaSampleCount = 4; a.renderScale = 1; a.supportsCameraDepthTexture = false; a.supportsCameraOpaqueTexture = false; a.shadowDistance = 0; a.maxAdditionalLightsCount = 0; a.useSRPBatcher = true; a.hdrColorBufferPrecision = HDRColorBufferPrecision._32Bits; a.colorGradingMode = ColorGradingMode.HighDynamicRange; a.colorGradingLutSize = 32;
    var so = new SerializedObject(a); void B(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; } void I(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; } B("m_MainLightShadowsSupported", false); B("m_AdditionalLightShadowsSupported", false); B("m_SoftShadowsSupported", false); I("m_MainLightRenderingMode", 0); I("m_AdditionalLightsRenderingMode", 0); B("m_SupportsTerrainHoles", false); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a);
    GraphicsSettings.defaultRenderPipeline = a; int q0 = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = a; QualitySettings.antiAliasing = 0; } QualitySettings.SetQualityLevel(q0, false);
    MakeMats(); AssetDatabase.SaveAssets(); Debug.Log("SETUP pipeline ok");
  }
  /// One material for each of our shaders in Resources, so a build always carries them
  public static void MakeMats() {
    Directory.CreateDirectory("Assets/Resources/mats"); foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shaders" })) { var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g)); if (!s.name.StartsWith("LongWay/")) continue; string n = s.name.Substring(8), p = "Assets/Resources/mats/" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) AssetDatabase.CreateAsset(new Material(s), p); else if (m.shader != s) { m.shader = s; EditorUtility.SetDirty(m); } }
  }

  static readonly List<MonoBehaviour> live = new List<MonoBehaviour>(); const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
  static void Call(MonoBehaviour b, string m) { var f = b.GetType().GetMethod(m, F, null, Type.EmptyTypes, null); if (f == null) return; try { f.Invoke(b, null); } catch (Exception e) { Debug.LogWarning("LAB " + b.GetType().Name + "." + m + ": " + (e.InnerException ?? e).ToString().Split('\n')[0] + " " + ((e.InnerException ?? e).StackTrace ?? "").Split('\n')[0]); } }
  static MonoBehaviour Add(string type) { var t = typeof(Game).Assembly.GetType("LongWay." + type); if (t == null) return null; var o = new GameObject(type); return (MonoBehaviour)o.AddComponent(t); }
  /// A machine as it may look in act n
  public static Sim Fake(int act, int comets) {
    var s = Sim.New(77); var tr = new[] { 0, 1, 2, 3, 4, 5 }; s.S.act = act; s.S.winds = Mathf.Max(0, act - 1); foreach (var p in Catalog.Parts) if (p.tray < act || (p.tray == act && act < 5 && p.world != null) || (act == 1 && p.id == "moon")) s.S.parts.Add(p.id); foreach (var p in Catalog.Parts) if (p.pair != null && s.S.parts.Contains(p.id) && !s.S.off.Contains(p.pair)) s.S.off.Add(p.id);
    if (act == 5) { int k = 0; foreach (var w in Catalog.Worlds) if (w.kind == WorldKind.Lost && k++ < 3) s.S.found.Add(w.id); } s.S.wires = comets + 2; s.S.time = 40; s = Sim.Load(s.Save()); var r = new System.Random(5);
    for (int i = 0; i < comets; i++) { s.Throw(Math.PI * .5 + (r.NextDouble() - .5) * 2.3, .25 + r.NextDouble() * .75); for (int k = 0; k < 60; k++) s.Step(.05); } for (int k = 0; k < 900; k++) s.Step(.05); s.Throw(1.9, .7); for (int k = 0; k < 20; k++) s.Step(.05); s.Events.Clear(); return s;
  }
  public static void Shot() {
    var asset = GraphicsSettings.defaultRenderPipeline; if (!asset) MakePipeline(); else MakeMats(); string o = Environment.GetEnvironmentVariable("LAB_OUT") ?? Path.GetFullPath("../build/look"); Directory.CreateDirectory(o); var list = (Environment.GetEnvironmentVariable("LAB") ?? "1 2 3 4 5 1p 4p").Split(' '); int tier = int.Parse(Environment.GetEnvironmentVariable("LAB_TIER") ?? "3");
    foreach (var it in list) { try { One(it, o, tier); } catch (Exception e) { Debug.LogException(e); } }
  }
  static void One(string it, string dir, int tier) {
    UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); live.Clear(); int tech = 0; string name = it; if (it.StartsWith("tech")) tech = int.Parse(it.Substring(4)); bool port = it.EndsWith("p"), close = it.EndsWith("c"); int act = tech > 0 ? (tech == 6 || tech == 8 ? 4 : 3) : int.Parse(it.Substring(0, 1)); if (tech > 0) close = tech == 2 || tech == 3 || tech == 4 || tech == 6 || tech == 9;
    var game = (Game)Add("Game"); Game.I = game; game.NoSave = true; Game.Opt = new Options { quality = tier, reducedMotion = true }; game.Sim = Fake(act, act == 1 ? 3 : act == 2 ? 7 : act == 5 ? 9 : 14); var cg = new GameObject("Camera") { tag = "MainCamera" }; var cam = cg.AddComponent<Camera>(); int w = port ? 720 : 1920, h = port ? 1280 : 1080; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; cam.aspect = (float)w / h;
    var rig = cg.AddComponent<CameraRig>(); Call(rig, "Awake"); live.Add(rig); foreach (var n in new[] { "WorldsView", "TableView", "CometsView", "AimView", "Fx", "Look" }) { var b = Add(n); if (b) live.Add(b); } foreach (var b in live) if (b != rig) { Call(b, "Awake"); Call(b, "OnEnable"); } foreach (var b in live) Call(b, "Start"); rig.Snap();
    if (it.Contains("a")) { }
    for (int i = 0; i < 26; i++) { game.Sim.Step(.033); game.Sim.Events.Clear(); if (i == 0) rig.Snap(); foreach (var b in live) { if (b is Look l) l.Tick(.1f); else if (b is WorldsView v) v.Tick(.033f); else if (b is TableView tv) tv.Tick(.033f); else { Call(b, "Update"); Call(b, "LateUpdate"); } } if (close) Close(cam, it, act, tech); }
    var look = (Look)live[live.Count - 1]; look.Tick(.03f); if (tech > 0) { Snap(cam, rt, look, Path.Combine(dir, $"tech{tech:00}-on.png")); look.Tech[tech] = 0; look.Tick(.03f); Snap(cam, rt, look, Path.Combine(dir, $"tech{tech:00}-off.png")); } else Snap(cam, rt, look, Path.Combine(dir, "act" + name + ".png"));
    foreach (var b in live) if (b) { Call(b, "OnDisable"); Call(b, "OnDestroy"); }
  }
  static void Close(Camera c, string it, int act, int tech) { // the camera steps up to the table
    Vector3 at = new Vector3(0, -4.4f, 0); float half = 7.4f; if (tech == 6 || tech == 9) { at = new Vector3(0, -10, 0); half = 5; } if (tech == 6) { var s = Game.I.Sim; for (int i = 0; i < s.Worlds.Count; i++) if (s.Worlds[i].id == "hush") { var p = s.WorldPos(i, s.Now); at = new Vector3((float)p.x, (float)p.y, 0); } half = 5; }
    var e = Environment.GetEnvironmentVariable("LAB_AT"); if (e != null) { var q = e.Split(','); at = new Vector3(float.Parse(q[0]), float.Parse(q[1]), 0); half = float.Parse(q[2]); } float d = half / Mathf.Tan(14 * Mathf.Deg2Rad), l = 20 * Mathf.Deg2Rad; var pos = at + new Vector3(0, -Mathf.Sin(l) * d, -Mathf.Cos(l) * d); c.fieldOfView = 28; c.transform.position = pos; c.transform.rotation = Quaternion.LookRotation(at - pos, Vector3.up);
  }
  static void Snap(Camera cam, RenderTexture rt, Look look, string path) {
    var mir = look.transform.Find("mirror"); for (int k = 0; k < 2; k++) { if (mir && look.Tech[7] > .5f) mir.GetComponent<Camera>().Render(); cam.Render(); } var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = old; File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); Debug.Log("SHOT " + Path.GetFileName(path));
  }
}
}
