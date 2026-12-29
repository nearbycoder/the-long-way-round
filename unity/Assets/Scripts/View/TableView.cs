using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace LongWay {
/// Turned, cut and bent metal made from numbers: true solids with bevels, so rings of any size are crisp and wheels really mesh. Heights are above the plane of play (that is, -z).
public sealed class Geo {
  readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector4> t = new List<Vector4>(); readonly List<Vector2> u = new List<Vector2>(), u2 = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> ix = new List<int>();
  public Matrix4x4 M = Matrix4x4.identity; public Color Paint = new Color(1, 0, 0, 1);              // r AO, g glow, b enamel, a brushing
  static Vector3 W(Vector3 p) => new Vector3(p.x, p.y, -p.z);
  int V(Vector3 p, Vector3 nr, Vector3 tn, Vector2 uv, Vector2 uv2, float ao = 1) { v.Add(W(M.MultiplyPoint3x4(p))); n.Add(W(M.MultiplyVector(nr)).normalized); var q = W(M.MultiplyVector(tn)).normalized; t.Add(new Vector4(q.x, q.y, q.z, 1)); u.Add(uv); u2.Add(uv2); var k = Paint; k.r *= ao; c.Add(k); return v.Count - 1; }
  void Q(int a, int b, int d, int e) { ix.Add(a); ix.Add(b); ix.Add(d); ix.Add(a); ix.Add(d); ix.Add(e); }
  public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 nr, Vector3 tn, float ao0 = 1, float ao1 = 1, bool top = false) { var bt = Vector3.Cross(nr, tn).normalized; Vector2 K(Vector3 p) => new Vector2(Vector3.Dot(p, tn), Vector3.Dot(p, bt)); float y = top ? 0 : -1; Q(V(a, nr, tn, new Vector2(0, y), K(a), ao0), V(b, nr, tn, new Vector2(1, y), K(b), ao0), V(d, nr, tn, new Vector2(1, top ? 1 : y), K(d), ao1), V(e, nr, tn, new Vector2(0, top ? 1 : y), K(e), ao1)); }
  /// Turn a profile (radius, height) round an upright axis. Go up the outside, inwards over the top, down the inside. smooth joins the facets
  public void Lathe(Vector2[] p, int seg, Vector3 at = default, bool smooth = false, float aoLow = .55f, float a0 = 0, float a1 = Mathf.PI * 2) {
    float hmin = 1e9f, hmax = -1e9f; foreach (var q in p) { hmin = Mathf.Min(hmin, q.y); hmax = Mathf.Max(hmax, q.y); } Vector2 N(int k) { var d = p[k + 1] - p[k]; return new Vector2(d.y, -d.x).normalized; }
    float along = 0; for (int k = 0; k < p.Length - 1; k++) {
      var a = p[k]; var b = p[k + 1]; Vector2 na = N(k), nb = na; if (smooth) { if (k > 0) na = (na + N(k - 1)).normalized; if (k < p.Length - 2) nb = (N(k) + N(k + 1)).normalized; } bool flat = !smooth && N(k).y > .99f; float len = (b - a).magnitude; int s0 = v.Count;
      for (int j = 0; j <= seg; j++) { float f = (float)j / seg, g = Mathf.Lerp(a0, a1, f); Vector3 e = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0), tn = new Vector3(-e.y, e.x, 0); float rm = Mathf.Max(a.x, b.x), arc = g * rm;
        V(at + e * a.x + Vector3.forward * a.y, e * na.x + Vector3.forward * na.y, tn, new Vector2(f, flat ? (a.x >= b.x ? 1 : 0) : -1), new Vector2(arc, along), Mathf.Lerp(aoLow, 1, Mathf.InverseLerp(hmin, hmax, a.y))); V(at + e * b.x + Vector3.forward * b.y, e * nb.x + Vector3.forward * nb.y, tn, new Vector2(f, flat ? (a.x >= b.x ? 0 : 1) : -1), new Vector2(arc, along + len), Mathf.Lerp(aoLow, 1, Mathf.InverseLerp(hmin, hmax, b.y))); }
      for (int j = 0; j < seg; j++) { int q = s0 + j * 2; Q(q, q + 1, q + 3, q + 2); } along += len;
    }
  }
  public void Ring(float r, float w, float h0, float h1, float bev, int seg, Vector3 at = default) { float o = r + w, i = r - w; Lathe(new[] { new Vector2(o, h0), new Vector2(o, h1 - bev), new Vector2(o - bev, h1), new Vector2(i + bev, h1), new Vector2(i, h1 - bev), new Vector2(i, h0), new Vector2(o, h0) }, seg, at); }
  /// A ring seen from far away: a round back with smooth normals, so that its light is one broad line and never breaks into dashes
  public void Track(float r, float w, float h0, float h1, int seg) { var p = new Vector2[9]; for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 8; p[i] = new Vector2(r + Mathf.Cos(a) * w, h0 + Mathf.Sin(a) * (h1 - h0)); } Lathe(p, seg, default, true, .7f); }
  public void Ball(Vector3 at, float r, int seg = 18) { int k = Mathf.Max(6, seg / 2); var p = new Vector2[k + 1]; for (int i = 0; i <= k; i++) { float a = Mathf.Lerp(-Mathf.PI / 2, Mathf.PI / 2, (float)i / k); p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); } Lathe(p, seg, at, true, .7f); }
  public void Post(Vector3 at, float r, float h0, float h1, int seg = 14) => Lathe(new[] { new Vector2(r * 1.7f, h0), new Vector2(r * 1.7f, h0 + r * .5f), new Vector2(r, h0 + r * .9f), new Vector2(r, h1 - r * .5f), new Vector2(r * 1.5f, h1 - r * .2f), new Vector2(r * 1.5f, h1), new Vector2(0, h1 + r * .3f) }, seg, at);
  /// Slotted screw head
  public void Screw(Vector3 at, float r, float h) { Lathe(new[] { new Vector2(r, 0), new Vector2(r, h * .6f), new Vector2(r * .75f, h), new Vector2(0, h) }, 16, at); var k = Paint; Paint = new Color(.25f, 0, 0, 0); float a = at.x * 7 + at.y * 3; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * r * .72f; var s = new Vector3(-d.y, d.x) * .16f; var z = at + Vector3.forward * (h + .004f); Quad(z - d - s, z + d - s, z + d + s, z - d + s, Vector3.forward, d.normalized); Paint = k; }
  /// A bar that may taper, with a bevel round its top
  public void Bar(Vector3 a, Vector3 b, float wa, float wb, float h0, float h1, float bev) {
    a.z = b.z = 0; Vector3 d = (b - a).normalized, s = new Vector3(-d.y, d.x), z = Vector3.forward; Vector3 A0 = a - s * wa, A1 = a + s * wa, B0 = b - s * wb, B1 = b + s * wb; Vector3 i0 = a + d * bev - s * (wa - bev), i1 = a + d * bev + s * (wa - bev), j0 = b - d * bev - s * (wb - bev), j1 = b - d * bev + s * (wb - bev); float hb = h1 - bev;
    Quad(i0 + z * h1, j0 + z * h1, j1 + z * h1, i1 + z * h1, z, d, 1, 1, true); Quad(A0 + z * hb, B0 + z * hb, j0 + z * h1, i0 + z * h1, (z - s).normalized, d); Quad(A1 + z * hb, B1 + z * hb, j1 + z * h1, i1 + z * h1, (z + s).normalized, d); Quad(A0 + z * hb, A1 + z * hb, i1 + z * h1, i0 + z * h1, (z - d).normalized, s); Quad(B0 + z * hb, B1 + z * hb, j1 + z * h1, j0 + z * h1, (z + d).normalized, s);
    Quad(A0 + z * h0, B0 + z * h0, B0 + z * hb, A0 + z * hb, -s, d, .5f, 1); Quad(A1 + z * h0, B1 + z * h0, B1 + z * hb, A1 + z * hb, s, d, .5f, 1); Quad(A0 + z * h0, A1 + z * h0, A1 + z * hb, A0 + z * hb, -d, s, .5f, 1); Quad(B0 + z * h0, B1 + z * h0, B1 + z * hb, B0 + z * hb, d, s, .5f, 1);
  }
  /// Round wire along points
  public void Wire(Vector3[] p, float r, int seg = 8, bool closed = false) {
    int m = p.Length, s0 = v.Count; float along = 0; Vector3 up = Vector3.forward; for (int i = 0; i < m; i++) { Vector3 a = p[closed ? (i - 1 + m) % m : Mathf.Max(0, i - 1)], b = p[closed ? (i + 1) % m : Mathf.Min(m - 1, i + 1)], d = (b - a).normalized; var x = Vector3.Cross(d, up); if (x.sqrMagnitude < 1e-4f) x = Vector3.Cross(d, Vector3.right); x.Normalize(); var y = Vector3.Cross(x, d); up = y; if (i > 0) along += (p[i] - p[i - 1]).magnitude; for (int j = 0; j <= seg; j++) { float g = j * Mathf.PI * 2 / seg; var e = x * Mathf.Cos(g) + y * Mathf.Sin(g); V(p[i] + e * r, e, d, new Vector2(0, -1), new Vector2(along, g * r)); } }
    int S = seg + 1, rows = closed ? m : m - 1; for (int i = 0; i < rows; i++) for (int j = 0; j < seg; j++) { int a = s0 + i * S + j, b = s0 + (i + 1) % m * S + j; Q(a, b, b + 1, a + 1); }
  }
  public void Hoop(Vector3 at, Vector3 x, Vector3 y, float R, float r, int seg = 64) { var p = new Vector3[seg]; for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2 / seg; p[i] = at + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * R; } Wire(p, r, 8, true); }
  /// A real wheel: teeth of module m, a rim, spokes and a boss
  public void Gear(int teeth, float m, float bore, float h0, float h1, int spokes, float inner = 0) {
    float rp = teeth * m * .5f, ra = rp + m * .92f, rf = rp - m * 1.12f, bev = Mathf.Min(.022f, m * .2f); bool open = rp > .95f && spokes > 0; if (inner > 0) open = false; float ri = inner > 0 ? rf * inner : open ? rf - Mathf.Max(.16f, rp * .13f) : bore; int P = teeth * 6; var o = new Vector3[P]; float[] fa = { -.36f, -.25f, -.13f, .13f, .25f, .36f }, fr = { rf, rp, ra, ra, rp, rf };
    for (int i = 0; i < P; i++) { float a = (i / 6 + fa[i % 6]) * Mathf.PI * 2 / teeth, r = fr[i % 6]; o[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); } var z = Vector3.forward; int s0 = v.Count;
    for (int i = 0; i <= P; i++) { var p = o[i % P]; float r = p.magnitude; var e = p / r; var tn = new Vector3(-e.y, e.x); var q = e * (r - bev); float g = (float)i / P * Mathf.PI * 2; V(q + z * h1, z, tn, new Vector2((float)i / P, -1), new Vector2(g * rp, r), .96f); V(e * (ri + bev) + z * h1, z, tn, new Vector2((float)i / P, -1), new Vector2(g * rp, ri)); }
    for (int i = 0; i < P; i++) { int q = s0 + i * 2; Q(q, q + 2, q + 3, q + 1); }
    for (int i = 0; i < P; i++) { Vector3 a = o[i], b = o[(i + 1) % P], d = (b - a).normalized, nr = new Vector3(d.y, -d.x), a1 = a * (1 - bev / a.magnitude), b1 = b * (1 - bev / b.magnitude); Quad(a + z * (h1 - bev), b + z * (h1 - bev), b1 + z * h1, a1 + z * h1, (nr + z).normalized, d); Quad(a + z * h0, b + z * h0, b + z * (h1 - bev), a + z * (h1 - bev), nr, d, .4f, .9f); }
    Lathe(new[] { new Vector2(ri + bev, h1), new Vector2(ri, h1 - bev), new Vector2(ri, h0) }, 64);
    if (open) { float hb = Mathf.Max(bore + .16f, rp * .2f); for (int i = 0; i < spokes; i++) { float a = i * Mathf.PI * 2 / spokes; var e = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); Bar(e * (hb - .04f), e * (ri + .05f), rp * .075f, rp * .045f, h0 + .02f, h1 - .015f, .015f); } Ring((hb + bore) * .5f, (hb - bore) * .5f, h0, h1 + .02f, bev, 40); }
    if (inner > 0) return; var k = Paint; Paint = new Color(k.r * .8f, 0, 0, 1); Lathe(new[] { new Vector2(ri + (rf - ri) * .62f, h1 + .003f), new Vector2(ri + (rf - ri) * .62f - .02f, h1 + .003f) }, 64); Paint = k;
  }
  public Mesh Make(string name) { var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetTangents(t); m.SetUVs(0, u); m.SetUVs(1, u2); m.SetColors(c); m.SetTriangles(ix, 0); m.RecalculateBounds(); m.UploadMeshData(true); return m; }

  /// A flat ring that carries a tiling strip: u runs clockwise, v outwards
  public static Mesh Strip(float R, float w, float h, int tiles) { int n = tiles * 6; var m = new Mesh { name = "strip" }; var p = new Vector3[(n + 1) * 2]; var nr = new Vector3[p.Length]; var tn = new Vector4[p.Length]; var uv = new Vector2[p.Length]; var ix = new int[n * 6]; for (int i = 0; i <= n; i++) { float a = -(float)i / n * Mathf.PI * 2; var e = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); for (int k = 0; k < 2; k++) { int q = i * 2 + k; p[q] = e * (R + (k == 0 ? -w : w)) + Vector3.back * h; nr[q] = Vector3.back; tn[q] = new Vector4(e.y, -e.x, 0, 1); uv[q] = new Vector2((float)i / 6, k); } if (i < n) { int o = i * 6, b = i * 2; ix[o] = b; ix[o + 1] = b + 1; ix[o + 2] = b + 3; ix[o + 3] = b; ix[o + 4] = b + 3; ix[o + 5] = b + 2; } } m.vertices = p; m.normals = nr; m.tangents = tn; m.uv = uv; m.triangles = ix; m.RecalculateBounds(); m.UploadMeshData(true); return m; }
  /// A flat piece from the workshop with its maps, or null when the picture is not there
  public static MeshRenderer Piece(string art, Transform parent, float half, float h, int queue = 2990) { var a = Art.Tex(art + "_a"); if (!a) return null; var m = Look.Mat("Machine"); Maps(m, art); var r = Put(art, parent, Board, m, queue); r.transform.localPosition = new Vector3(0, 0, -h); r.transform.localScale = Vector3.one * half * 2; return r; }
  /// A round piece laid on something solid: only the inside of the picture up to clip (share of its half width) is kept. A second, darker copy underneath gives the spokes their thickness
  public static MeshRenderer Face(string art, Transform parent, float half, float h, float clip, int queue, float thick = .07f, float turn = 0) {
    var r = Piece(art, parent, half, h, queue); if (!r) return null; r.sharedMaterial.SetFloat("_Clip", clip); r.transform.localRotation = Quaternion.Euler(0, 0, turn);
    if (thick > 0) for (int k = 1; k < 3; k++) { var m = new Material(r.sharedMaterial); m.SetColor("_Color", new Color(.42f, .34f, .28f, 1)); m.SetFloat("_NK", .2f); m.SetColor("_Glow", Color.clear); var u = Put(art + " side", parent, Board, m, queue - 1); u.transform.localPosition = new Vector3(0, 0, -(h - thick * k * .5f)); u.transform.localScale = r.transform.localScale; u.transform.localRotation = r.transform.localRotation; } return r;
  }
  public static bool Maps(Material m, string art) { var a = Art.Tex(art + "_a"); if (!a) return false; m.SetTexture("_MainTex", a); var n = Art.Tex(art + "_n"); if (n) m.SetTexture("_MapN", n); var k = Art.Tex(art + "_m"); if (k) m.SetTexture("_MapM", k); return true; }

  static Mesh board; public static Mesh Board { get { if (!board) { board = new Mesh { name = "board" }; board.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }; board.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; board.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; board.tangents = new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) }; board.triangles = new[] { 0, 1, 2, 0, 2, 3 }; board.bounds = new Bounds(Vector3.zero, Vector3.one * 4); } return board; } }
  public static MeshRenderer Put(string name, Transform parent, Mesh m, Material mat, int queue = -1) { var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; if (queue > 0) mat.renderQueue = queue; return r; }
  public static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
}

/// The black glass, the air above it, and the engraved frame that holds it. The frame moves outwards when the machine grows.
[DefaultExecutionOrder(20)]
public sealed class TableView : MonoBehaviour {
  public static TableView I; Transform rim; MeshRenderer glass, haze; float built, shown; bool ready; Material mFrame, mSteel;
  void Awake() => Init(); void LateUpdate() => Tick(Game.Dt);
  public void Init() {
    if (ready) return; ready = true; I = this; var gm = Look.Mat("Glass"); var sm = Art.Tex("glass_smudge"); if (sm) { gm.SetTexture("_SmudgeTex", sm); gm.SetFloat("_HasMaps", 1); }
    glass = Geo.Put("glass", transform, Geo.Board, gm); glass.transform.localPosition = new Vector3(0, 0, 1.6f); glass.transform.localScale = new Vector3(1400, 1400, 1); glass.gameObject.layer = Look.NoMirror; haze = Geo.Put("haze", transform, Geo.Board, Look.Mat("Haze"), 3040); haze.transform.localScale = new Vector3(1400, 1400, 1); haze.gameObject.layer = Look.NoMirror;
    mFrame = Look.Brass("B9803C", .30f, "0C2A30", .45f); mSteel = Look.Brass("8E8A84", .28f, "101418", .15f);
  }
  /// Radius of the frame for the worlds the player has
  public static float Want() { float r = 14.2f; if (WorldsView.I) r = Mathf.Max(r, WorldsView.I.FarOrbit + 3.4f); return r; }
  void Build(float R) {
    if (rim) Geo.Kill(rim.gameObject); built = R; rim = new GameObject("frame").transform; rim.SetParent(transform, false); float w = R * .034f + .28f, H = .34f + R * .006f, b = -1.6f; int seg = 360, ticks = R < 20 ? 192 : 384;
    var g = new Geo(); float o = R + w, i = R - w; g.Lathe(new[] { new Vector2(o + w * .55f, b), new Vector2(o + w * .5f, b + H * .35f), new Vector2(o + w * .1f, b + H * .55f), new Vector2(o + .02f, b + H * .92f), new Vector2(o - .06f, b + H) }, seg, default, false); g.Lathe(new[] { new Vector2(o - .06f, b + H), new Vector2(i + .06f, b + H) }, seg); g.Lathe(new[] { new Vector2(i + .06f, b + H), new Vector2(i, b + H * .85f), new Vector2(i - .10f, b + H * .5f), new Vector2(i - .16f, b + H * .42f), new Vector2(i - .20f, b) }, seg);
    var m = new Material(mFrame); m.SetFloat("_Ticks", ticks); m.SetFloat("_Major", 8); m.SetFloat("_Scale", R * 6.2832f); m.SetFloat("_Inlay", .10f); Geo.Put("ring", rim, g.Make("frame"), m);
    var sm = Look.Mat("Machine"); if (Geo.Maps(sm, "rim_segment")) Geo.Put("band", rim, Geo.Strip(R, w * .97f, b + H + .006f, Mathf.RoundToInt(R * Mathf.PI / w)), sm, 2980);
    // the toothed inner ring and the bolts
    g = new Geo(); float r2 = i - .62f; float big = Mathf.Clamp(R / 16, 1, 2.4f); g.Track(r2, .10f * big, b, b + .20f, 360); int nt = Mathf.RoundToInt(R * 12 / big); for (int k = 0; k < nt; k++) { float a = k * Mathf.PI * 2 / nt; var e = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); g.Bar(e * (r2 - .1f * big - .14f), e * (r2 - .08f), .045f * big, .075f * big, b + .03f, b + .17f, .012f * big); } m = new Material(mFrame); m.SetFloat("_Rough", .30f); Geo.Put("rack", rim, g.Make("rack"), m);
    g = new Geo { Paint = new Color(1, 0, 0, .7f) }; int nb = Art.Has("rim_segment_a") ? 0 : R < 20 ? 12 : 24; for (int k = 0; k < nb; k++) { float a = (k + .5f) * Mathf.PI * 2 / nb; var e = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); g.Screw(e * (R + w * .38f) + Vector3.forward * (b + H - .01f), w * .20f, .09f); } if (nb > 0) Geo.Put("bolts", rim, g.Make("bolts"), new Material(mSteel));
    g = new Geo { Paint = new Color(1, 0, 0, .5f) }; for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3 + Mathf.PI / 6; var e = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * (o + w * .9f); g.Lathe(new[] { new Vector2(w * .62f, b), new Vector2(w * .62f, b + .16f), new Vector2(w * .42f, b + .3f), new Vector2(w * .36f, b + .42f), new Vector2(w * .5f, b + .52f), new Vector2(w * .5f, b + .6f), new Vector2(w * .3f, b + .68f) }, 28, e); g.Ball(e + Vector3.forward * (b + .68f + w * .34f), w * .42f, 24); } Geo.Put("finials", rim, g.Make("finials"), new Material(mFrame));
    // her name on it, screwed to the frame under Home
    var pl = Geo.Face("plate_name", rim, w * 2.95f, b + H + .10f, 0, 2984, .09f); if (pl) foreach (Transform q in rim) if (q.name.StartsWith("plate_name")) q.localPosition = new Vector3(0, -R, q.localPosition.z);
    void On(string art, float half, float deg, float turn, float lift) { var f = Geo.Face(art, rim, half, b + H + lift, 0, 2986, lift * .85f, turn); if (f) foreach (Transform q in rim) if (q.name.StartsWith(art) && q.localPosition.x == 0 && q.localPosition.y == 0) q.localPosition = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * R, Mathf.Sin(deg * Mathf.Deg2Rad) * R, q.localPosition.z); }
    On("key_hole", w * 1.05f, -62, 28, .10f); On("winding_key", w * 1.75f, -119, 58, .22f); foreach (int k in new[] { 25, 65, 115, 155, -22, -158 }) On("screw", w * .26f, k, k * 3, .07f);
  }
  public void Tick(float dt) {
    if (!ready) Init(); float w = Want(); if (built <= 0) { Build(w); shown = w; } else if (Mathf.Abs(w - built) > .05f) { float s = shown; Build(w); shown = s; } shown = Application.isPlaying ? Mathf.Lerp(shown, built, 1 - Mathf.Exp(-dt * 1.3f)) : built; if (Mathf.Abs(shown - built) < .002f) shown = built; float k = shown / built; rim.localScale = new Vector3(k, k, 1); rim.localRotation = Quaternion.Euler(0, 0, (built - shown) * 6);
    if (Look.I) { Look.I.TableR = shown; }
  }
}
}
