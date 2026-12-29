using System; using LongWay.Core; using UnityEngine; using UnityEngine.Experimental.Rendering; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace LongWay {
/// How everything is lit. Sets every shared shader number once a frame, holds the colour of each act, the mirrored camera, the lens effects and the quality tier.
[DefaultExecutionOrder(40)]
public sealed class Look : MonoBehaviour {
  public static Look I;
  /// The twelve techniques, 1..12, each 0 or 1. The graphics lab in the settings flips these.
  public readonly float[] Tech = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
  public static readonly string[] TechNames = { "", "Procedural noise", "Normal maps", "Roughness maps", "Ambient occlusion", "Soft shadows", "Light through ice and enamel", "Planar reflection", "Caustics", "Fresnel rim light", "Volumetric haze", "Emissive bloom", "ACES film curve" };
  /// Layer for things the black glass must not mirror (the glass itself, haze, text).
  public const int NoMirror = 8;
  public int Tier { get; private set; } = 3; public float T { get; private set; } 
  /// A fresh material for one of our shaders. The base ones live in Resources/mats so that builds carry the shaders
  public static Material Mat(string shader) { var b = Resources.Load<Material>("mats/" + shader); if (b) return new Material(b); var s = Shader.Find("LongWay/" + shader); if (!s) { Debug.LogError("SHADER missing LongWay/" + shader); s = Shader.Find("Sprites/Default"); } return new Material(s); }
  public static Material Brass(string col, float rough, string enamel = "0C2A30", float patina = .25f) { var m = Mat("Brass"); m.SetColor("_Color", Hex(col)); m.SetColor("_Enamel", Hex(enamel)); m.SetFloat("_Rough", rough); m.SetFloat("_Patina", patina); return m; }
  public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
  public float Dark => dark; public Color SunTint => cur.sun; public float SunBeat;

  public struct Pal { public Color sun, key, fill, rim, fogA, fogB, ca, cb, cc, sky; public float sunK, ev, sat, con, haze, env, bloom; }
  static Color C(string h, float k = 1) { ColorUtility.TryParseHtmlString("#" + h, out var c); c = c.linear * k; c.a = 1; return c; }
  static Pal P(Color sun, float sunK, Color key, Color fill, Color rim, Color fa, Color fb, Color ca, Color cb, Color cc, Color sky, float ev, float sat, float con, float haze, float env, float bloom) => new Pal { sun = sun, sunK = sunK, key = key, fill = fill, rim = rim, fogA = fa, fogB = fb, ca = ca, cb = cb, cc = cc, sky = sky, ev = ev, sat = sat, con = con, haze = haze, env = env, bloom = bloom };
  static readonly Pal[] Acts = {
    default,
    // I lamp gold on blue-black, teal cloud
    P(C("FFDDAA"), 4.4f, C("FFE6C4"), C("5C86B8"), C("7FC4E8"), C("FFD8A0"), C("16324A"), C("0C3A4A"), C("1F7F86"), C("C98A4A"), C("02050C"), .10f, 6, 10, 1.0f, 1.0f, .62f),
    // II verdigris and coral
    P(C("FFD3AC"), 4.5f, C("FFE0C0"), C("4C9A90"), C("8CF0CF"), C("FFCDB0"), C("123C3C"), C("0B4A44"), C("2F9C7E"), C("E0644A"), C("020B0C"), .10f, 8, 10, 1.05f, 1.0f, .62f),
    // III amber and cream with violet
    P(C("FFE0B4"), 4.9f, C("FFF0D0"), C("8A74C8"), C("C6A8FF"), C("FFE2B8"), C("2C2050"), C("2A1C5C"), C("6A44A8"), C("F0A04A"), C("06040F"), .12f, 6, 10, 1.1f, 1.05f, .6f),
    // IV two suns: gold and ember
    P(C("FFDAA4"), 4.6f, C("FFD8A8"), C("B85A50"), C("FF9A7A"), C("FFD0A0"), C("3A1622"), C("3C1024"), C("9A2C3C"), C("F0903A"), C("0A0306"), .10f, 8, 12, 1.15f, 1.0f, .64f),
    // V ink: only what the comets bring
    P(C("FF6A2A"), .55f, C("9FB4D8"), C("30456A"), C("86A8E0"), C("8FA8D8"), C("070D1C"), C("050B1C"), C("122A4C"), C("3A5A86"), C("010207"), .18f, -18, 12, .7f, .34f, .85f),
    // the end: first light
    P(C("FFF2DA"), 8.0f, C("FFFFFF"), C("C8D8F0"), C("FFFFFF"), C("FFF4E4"), C("8FA8C8"), C("7C94B8"), C("E8C8B0"), C("FFF0D8"), C("38445C"), .35f, 0, 4, 1.5f, 1.5f, .7f),
  };
  static Pal Mix(in Pal a, in Pal b, float t) { Pal r; r.sun = Color.Lerp(a.sun, b.sun, t); r.key = Color.Lerp(a.key, b.key, t); r.fill = Color.Lerp(a.fill, b.fill, t); r.rim = Color.Lerp(a.rim, b.rim, t); r.fogA = Color.Lerp(a.fogA, b.fogA, t); r.fogB = Color.Lerp(a.fogB, b.fogB, t); r.ca = Color.Lerp(a.ca, b.ca, t); r.cb = Color.Lerp(a.cb, b.cb, t); r.cc = Color.Lerp(a.cc, b.cc, t); r.sky = Color.Lerp(a.sky, b.sky, t); r.sunK = Mathf.Lerp(a.sunK, b.sunK, t); r.ev = Mathf.Lerp(a.ev, b.ev, t); r.sat = Mathf.Lerp(a.sat, b.sat, t); r.con = Mathf.Lerp(a.con, b.con, t); r.haze = Mathf.Lerp(a.haze, b.haze, t); r.env = Mathf.Lerp(a.env, b.env, t); r.bloom = Mathf.Lerp(a.bloom, b.bloom, t); return r; }

  Pal cur = Acts[1]; float dark, dawn, reach = 11, tableR = 14; bool ready, first = true; Camera mirror; RenderTexture refl; Texture2D noise, caus, env; Color envKey, envFill, envRim; Volume vol; Bloom bloom; Tonemapping tone; Vignette vig; FilmGrain grain; ChromaticAberration ca; ColorAdjustments adj;
  static readonly int[] iT = new int[13]; static int S(string s) => Shader.PropertyToID(s);
  static readonly int iSunPos = S("_SunPos"), iSunCol = S("_SunCol"), iSunRad = S("_SunRad"), iSun2Pos = S("_Sun2Pos"), iSun2Col = S("_Sun2Col"), iSun2Rad = S("_Sun2Rad"), iKey = S("_TintKey"), iFill = S("_TintFill"), iRim = S("_TintRim"), iFA = S("_TintFogA"), iFB = S("_TintFogB"), iCA = S("_TintCloudA"), iCB = S("_TintCloudB"), iCC = S("_TintCloudC"), iSky = S("_TintSky"), iFogR = S("_FogR"), iDark = S("_Dark"), iTime = S("_GameTime"), iTier = S("_Tier"), iEnvG = S("_EnvGain"), iRefl = S("_ReflTex"), iAim = S("_Aim"),
    iOcc = S("_Occ"), iOccN = S("_OccN"), iGl = S("_Glass"), iGlN = S("_GlassN"), iGlT = S("_GlassTint"), iRg = S("_Rings"), iRgN = S("_RingN"), iAr = S("_Arms"), iArN = S("_ArmN");
  // filled by WorldsView and TableView each frame, before Look runs
  public readonly Vector4[] Occ = new Vector4[24], Glass = new Vector4[8], GlassTint = new Vector4[8], Rings = new Vector4[12], Arms = new Vector4[12]; public int OccN, GlassN, RingN, ArmN; public Vector3 Sun2; public float Sun2K, TableR = 14;

  void Awake() => Init();
  public void Init() {
    if (ready) return; ready = true; I = this; for (int i = 1; i < 13; i++) iT[i] = S("_T" + i.ToString("00"));
    noise = MakeNoise(); caus = MakeCaustics(); Shader.SetGlobalTexture("_NoiseTex", noise); Shader.SetGlobalTexture("_CausTex", caus); BuildEnv(cur); Shader.SetGlobalTexture("_ReflTex", Texture2D.blackTexture); var room = Art.Tex("env"); Shader.SetGlobalTexture("_RoomTex", room ? room : Texture2D.blackTexture);
    var g = new GameObject("lens"); g.transform.SetParent(transform, false); vol = g.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; var p = ScriptableObject.CreateInstance<VolumeProfile>(); vol.sharedProfile = p;
    bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.05f; bloom.scatter.value = .68f; bloom.clamp.value = 40; bloom.highQualityFiltering.value = true; tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES;
    vig = p.Add<Vignette>(true); vig.intensity.value = .27f; vig.smoothness.value = .55f; vig.color.value = new Color(0, .003f, .012f); grain = p.Add<FilmGrain>(true); grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = .16f; grain.response.value = .75f; ca = p.Add<ChromaticAberration>(true); ca.intensity.value = .05f; adj = p.Add<ColorAdjustments>(true);
    RenderPipelineManager.beginCameraRendering += Begin; SetTier(Game.Opt.quality < 0 ? Guess() : Game.Opt.quality);
  }
  void OnDestroy() { RenderPipelineManager.beginCameraRendering -= Begin; if (refl) refl.Release(); if (I == this) I = null; }
  static int Guess() { if (Application.isMobilePlatform) return 0; if (Application.platform == RuntimePlatform.WebGLPlayer) return 1; return SystemInfo.graphicsMemorySize > 3500 ? 3 : 2; }

  // ---------- quality
  float ftime, fcount, settle = 4; int asked = -99;
  public void SetTier(int t) {
    Tier = Mathf.Clamp(t, 0, 3); settle = 4; ftime = fcount = 0; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { a.msaaSampleCount = new[] { 1, 2, 4, 4 }[Tier]; a.renderScale = Tier == 0 ? .8f : 1; a.supportsHDR = true; }
    if (bloom != null) { bloom.highQualityFiltering.value = Tier > 1; bloom.maxIterations.value = Tier > 0 ? 7 : 5; } if (refl) { refl.Release(); Kill(refl); refl = null; }
  }
  void Adapt(float dt) {
    if (Game.Opt.quality != asked) { asked = Game.Opt.quality; if (asked >= 0) SetTier(asked); else SetTier(Guess()); } if (asked >= 0 || !Application.isPlaying) return;
    if ((settle -= dt) > 0) return; ftime += dt; fcount++; if (ftime < 3) return; float ms = ftime / fcount * 1000; ftime = fcount = 0; if (ms > 23 && Tier > 0) SetTier(Tier - 1);
  }
  static void Kill(UnityEngine.Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

  // ---------- every frame
  void LateUpdate() => Tick(Game.Dt);
  public void Tick(float dt) {
    if (!ready) Init(); var s = Game.I ? Game.I.Sim : null; T += Mathf.Min(dt, .1f); int act = s != null ? Mathf.Clamp(s.S.act, 1, 5) : 1; bool end = Game.I && (Game.I.Phase == Phase.Ending || Game.I.Phase == Phase.Credits), lit = s != null && s.S.finished;
    var want = Acts[lit && act == 5 ? 3 : act]; dawn = Mathf.MoveTowards(dawn, end ? 1 : 0, dt / (end ? 40 : 4)); if (dawn > 0) want = Mix(want, Acts[6], Mathf.SmoothStep(0, 1, dawn) * .8f);
    float k = first ? 1 : 1 - Mathf.Exp(-dt * .55f); cur = Mix(cur, want, k); dark = Mathf.Lerp(dark, act == 5 && !lit && !end ? 1 : 0, first ? 1 : 1 - Mathf.Exp(-dt * .5f)); tableR = Mathf.Lerp(tableR, TableR, first ? 1 : 1 - Mathf.Exp(-dt * 1.2f)); reach = Mathf.Lerp(8.5f, 17, Mathf.InverseLerp(13, 36, tableR)); SunBeat = Mathf.MoveTowards(SunBeat, 0, dt * 2.5f);
    if (first || Diff(envKey, cur.key) + Diff(envFill, cur.fill) + Diff(envRim, cur.rim) > .12f) BuildEnv(cur); first = false; if (Game.I) Adapt(dt);
    float breathe = 1 + .03f * Mathf.Sin(T * 1.3f) + .02f * Mathf.Sin(T * 3.1f); for (int i = 1; i < 13; i++) Shader.SetGlobalFloat(iT[i], Tech[i]);
    Shader.SetGlobalVector(iSunPos, new Vector4(0, 0, -2.5f, reach)); Shader.SetGlobalVector(iSunCol, (Vector4)(cur.sun * (cur.sunK * breathe * (1 + SunBeat * .25f)))); Shader.SetGlobalFloat(iSunRad, 1.35f);
    Shader.SetGlobalVector(iSun2Pos, new Vector4(Sun2.x, Sun2.y, -2.2f, reach * .62f)); Shader.SetGlobalVector(iSun2Col, (Vector4)(C("FF5A2C") * (4.6f * Sun2K * (1 - .8f * dark)))); Shader.SetGlobalFloat(iSun2Rad, 1.1f);
    Shader.SetGlobalVector(iKey, cur.key); Shader.SetGlobalVector(iFill, cur.fill); Shader.SetGlobalVector(iRim, cur.rim); Shader.SetGlobalVector(iFA, cur.fogA); Shader.SetGlobalVector(iFB, cur.fogB); Shader.SetGlobalVector(iCA, cur.ca); Shader.SetGlobalVector(iCB, cur.cb); Shader.SetGlobalVector(iCC, cur.cc); Shader.SetGlobalVector(iSky, cur.sky);
    Shader.SetGlobalVector(iFogR, new Vector4(tableR * 1.12f, .045f * 14 / tableR, cur.haze, tableR)); Shader.SetGlobalFloat(iDark, dark); Shader.SetGlobalFloat(iTime, T); Shader.SetGlobalFloat(iTier, Tier); Shader.SetGlobalFloat(iEnvG, cur.env); Shader.SetGlobalFloat(iAim, Game.I && Game.I.Aiming ? 1 : 0);
    Shader.SetGlobalVectorArray(iOcc, Occ); Shader.SetGlobalFloat(iOccN, OccN); Shader.SetGlobalVectorArray(iGl, Glass); Shader.SetGlobalVectorArray(iGlT, GlassTint); Shader.SetGlobalFloat(iGlN, GlassN); Shader.SetGlobalVectorArray(iRg, Rings); Shader.SetGlobalFloat(iRgN, RingN); Shader.SetGlobalVectorArray(iAr, Arms); Shader.SetGlobalFloat(iArN, ArmN);
    bloom.active = Tech[11] > .5f; bloom.intensity.value = cur.bloom; tone.active = Tech[12] > .5f; adj.postExposure.value = cur.ev; adj.saturation.value = cur.sat; adj.contrast.value = cur.con; ca.active = Tier > 0; grain.active = Tier > 0;
    Mirror();
  }
  static float Diff(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

  // ---------- 07: the same machine once more, seen from under the glass
  public Camera MainCam; const float Z = 1.6f;
  void Mirror() {
    var c = MainCam ? MainCam : Camera.main; if (!c) return; var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.renderShadows = false; c.allowHDR = true; d.stopNaN = Tier > 0;   // one bad pixel at an antialiased edge must never bloom
    if (Tech[7] < .5f) { if (mirror) mirror.enabled = false; return; }
    if (!mirror) { var g = new GameObject("mirror"); g.transform.SetParent(transform, false); mirror = g.AddComponent<Camera>(); mirror.depth = -10; mirror.clearFlags = CameraClearFlags.SolidColor; mirror.backgroundColor = Color.clear; var m = mirror.GetUniversalAdditionalCameraData(); m.renderPostProcessing = false; m.renderShadows = false; m.requiresColorOption = CameraOverrideOption.Off; m.requiresDepthOption = CameraOverrideOption.Off; mirror.allowMSAA = false; }
    mirror.enabled = true; mirror.cullingMask = c.cullingMask & ~((1 << NoMirror) | (1 << 5)); int h = new[] { 288, 400, 640, 900 }[Tier], w = Mathf.Max(64, Mathf.RoundToInt(h * c.aspect));
    if (!refl || refl.width != w || refl.height != h) { if (refl) { mirror.targetTexture = null; refl.Release(); Kill(refl); } refl = new RenderTexture(w, h, 24, SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Render) ? GraphicsFormat.B10G11R11_UFloatPack32 : GraphicsFormat.R16G16B16A16_SFloat) { name = "mirror", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; refl.Create(); mirror.targetTexture = refl; Shader.SetGlobalTexture(iRefl, refl); }
    var r = Matrix4x4.identity; r.m22 = -1; r.m23 = 2 * Z; var p = c.transform.position; p.z = 2 * Z - p.z; mirror.transform.position = p; var f = c.transform.forward; f.z = -f.z; var u = c.transform.up; u.z = -u.z; mirror.transform.rotation = Quaternion.LookRotation(f, u);
    mirror.nearClipPlane = c.nearClipPlane; mirror.farClipPlane = c.farClipPlane; mirror.worldToCameraMatrix = c.worldToCameraMatrix * r; mirror.projectionMatrix = c.projectionMatrix; mirror.cullingMatrix = c.projectionMatrix * c.worldToCameraMatrix * r;
  }
  void Begin(ScriptableRenderContext ctx, Camera c) { if (c != mirror && refl && refl.IsCreated() && c == (MainCam ? MainCam : Camera.main)) refl.GenerateMips(); }

  // ---------- textures made at the start: noise that tiles, light through water, and a studio for the brass to mirror
  static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2246822519); h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; return (h & 0xffffff) / 16777215f; } }
  static float Per(float x, float y, int p, int s) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; float G(int a, int b) { float an = H(((i + a) % p + p) % p, ((j + b) % p + p) % p, s) * 6.2831853f; return Mathf.Cos(an) * (u - a) + Mathf.Sin(an) * (v - b); } float a0 = u * u * u * (u * (u * 6 - 15) + 10), b0 = v * v * v * (v * (v * 6 - 15) + 10); return Mathf.Lerp(Mathf.Lerp(G(0, 0), G(1, 0), a0), Mathf.Lerp(G(0, 1), G(1, 1), a0), b0); }
  static Texture2D MakeNoise() {
    const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBAHalf, true, true) { name = "noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; var px = new Color[N * N]; var cells = new Vector2[256]; const int Q = 12; for (int i = 0; i < Q * Q; i++) cells[i] = new Vector2(H(i, 1, 5), H(i, 2, 5));
    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
      float u = x / (float)N, v = y / (float)N, a = 0, b = 0, w = .5f; int p = 4; for (int o = 0; o < 5; o++) { a += Per(u * p, v * p, p, o) * w; b += Per(u * p, v * p, p, o + 40) * w; w *= .5f; p *= 2; }
      float cx = u * Q, cy = v * Q, d1 = 9, d2 = 9; int ci = (int)cx, cj = (int)cy; for (int j = -1; j < 2; j++) for (int i = -1; i < 2; i++) { var c = cells[((cj + j + Q) % Q) * Q + (ci + i + Q) % Q]; float dx = ci + i + c.x - cx, dy = cj + j + c.y - cy, d = Mathf.Sqrt(dx * dx + dy * dy); if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d; }
      px[y * N + x] = new Color(Mathf.Clamp01(a * 1.05f + .5f), Mathf.Clamp01(b * 1.05f + .5f), Mathf.Clamp01((d2 - d1) * 1.25f), H(x, y, 77));
    }
    t.SetPixels(px); t.Apply(true, true); return t;
  }
  static Texture2D MakeCaustics() {
    const int N = 192; var t = new Texture2D(N, N, TextureFormat.RHalf, true, true) { name = "caustics", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear }; var px = new Color[N * N]; const float TAU = 6.28318530718f;
    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float px0 = x / (float)N * TAU - 250, py0 = y / (float)N * TAU - 250, ix = px0, iy = py0, c = 1; for (int n = 0; n < 5; n++) { float q = 1.7f * (1 - 3.5f / (n + 1)); float nx = px0 + Mathf.Cos(q - ix) + Mathf.Sin(q + iy), ny = py0 + Mathf.Sin(q - iy) + Mathf.Cos(q + ix); ix = nx; iy = ny; float lx = px0 / (Mathf.Sin(ix + q) / .005f), ly = py0 / (Mathf.Cos(iy + q) / .005f); c += 1 / Mathf.Sqrt(lx * lx + ly * ly + 1e-9f); } c /= 5; c = 1.17f - Mathf.Pow(c, 1.4f); float v = Mathf.Pow(Mathf.Abs(c), 8); px[y * N + x] = new Color(Mathf.Clamp(v, 0, 1.6f), 0, 0, 1); }
    t.SetPixels(px); t.Apply(true, true); return t;
  }
  static float Box(Vector3 d, Vector3 c, Vector3 up, float w, float h, float soft) { c.Normalize(); float f = Vector3.Dot(d, c); if (f < .05f) return 0; var x = Vector3.Cross(up, c).normalized; var y = Vector3.Cross(c, x); float a = Mathf.Abs(Vector3.Dot(d, x) / f) - w, b = Mathf.Abs(Vector3.Dot(d, y) / f) - h; float e = Mathf.Max(a, b); return Mathf.SmoothStep(1, 0, Mathf.Clamp01(e / soft + .5f)); }
  void BuildEnv(in Pal p) {
    envKey = p.key; envFill = p.fill; envRim = p.rim; const int W = 192, Ht = 96; if (!env) env = new Texture2D(W, Ht, TextureFormat.RGBAHalf, true, true) { name = "studio", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; var px = new Color[W * Ht];
    for (int y = 0; y < Ht; y++) { float el = ((y + .5f) / Ht - .5f) * Mathf.PI, ce = Mathf.Cos(el), up = Mathf.Sin(el); for (int x = 0; x < W; x++) {
        float az = ((x + .5f) / W - .5f) * 2 * Mathf.PI; var d = new Vector3(Mathf.Cos(az) * ce, Mathf.Sin(az) * ce, up);   // here z is up, away from the glass
        Color c = p.fill * (.030f + .075f * Mathf.Clamp01(up)) + p.ca * (up < 0 ? .25f * -up : 0) + p.fogB * (.22f * Mathf.Exp(-Mathf.Abs(up) * 6));
        c += p.key * (2.7f * Box(d, new Vector3(-.42f, .62f, .80f), Vector3.right, .34f, .20f, .10f));                       // the big window, up and to the left
        c += p.key * (.75f * Box(d, new Vector3(.10f, -.12f, 1f), new Vector3(.6f, 1, 0), .16f, .62f, .30f));                // a long soft panel just over the table
        c += p.rim * (1.7f * Box(d, new Vector3(.92f, .18f, .42f), Vector3.forward, .55f, .07f, .06f));                      // cold strip on the right
        c += p.key * (1.1f * Box(d, new Vector3(-.95f, -.35f, .35f), Vector3.forward, .30f, .10f, .08f)) + p.fill * (.6f * Box(d, new Vector3(.1f, -1, .5f), Vector3.forward, .9f, .09f, .1f));
        c.a = 1; px[y * W + x] = c; } }
    env.SetPixels(px); env.Apply(true, false); Shader.SetGlobalTexture("_EnvTex", env);
  }
}
}
