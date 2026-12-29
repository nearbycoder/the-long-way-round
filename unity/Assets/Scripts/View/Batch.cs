using Unity.Collections; using UnityEngine; using UnityEngine.Rendering;
namespace LongWay {
/// Many little lit quads in one mesh, one draw call, no garbage. The shader turns them to the camera or lays them on the glass.
public sealed class QuadBatch {
  struct Vtx { public Vector3 p; public Vector4 a, b; public Vector3 ax; public Vector4 c; }
  NativeArray<Vtx> v; readonly Mesh mesh; public readonly MeshRenderer R; public readonly Material M; public int N; readonly int cap;
  public QuadBatch(string name, Transform parent, string shader, int cap, int queue) {
    this.cap = cap; v = new NativeArray<Vtx>(cap * 4, Allocator.Persistent); mesh = new Mesh { name = name }; mesh.MarkDynamic();
    mesh.SetVertexBufferParams(cap * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4));
    var ix = new ushort[cap * 6]; for (int i = 0; i < cap; i++) { int o = i * 6; ushort q = (ushort)(i * 4); ix[o] = q; ix[o + 1] = (ushort)(q + 1); ix[o + 2] = (ushort)(q + 2); ix[o + 3] = q; ix[o + 4] = (ushort)(q + 2); ix[o + 5] = (ushort)(q + 3); }
    mesh.SetIndexBufferParams(cap * 6, IndexFormat.UInt16); mesh.SetIndexBufferData(ix, 0, 0, ix.Length); mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), Flags); mesh.bounds = Bits.Everywhere;
    M = Bits.Mat(shader, queue); R = Bits.Go(name, parent, mesh, M);
  }
  const MeshUpdateFlags Flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
  public void Begin() => N = 0;
  /// p place, hx hy half sizes, rot radians, type picks the drawing in the shader, k and seed are free numbers, axis stretches it along a line (a velocity)
  public void Add(Vector3 p, float hx, float hy, float rot, int type, float k, float seed, float k2, Vector3 axis, Color c) {
    if (N >= cap) return; int o = N++ * 4; var q = new Vtx { p = p, b = new Vector4(type, k, seed, k2), ax = axis, c = c };
    q.a = new Vector4(-1, -1, hx, 0); float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
    for (int i = 0; i < 4; i++) { float x = i == 0 || i == 3 ? -1 : 1, y = i < 2 ? -1 : 1; q.a = new Vector4((x * hx * cs - y * hy * sn), (x * hx * sn + y * hy * cs), x, y); v[o + i] = q; }
  }
  /// One letter facing the camera: half sizes and the corners of its picture
  public void Glyph(Vector3 p, float hx, float hy, bool drawn, Rect uv, Color c) {
    if (N >= cap) return; int o = N++ * 4; for (int i = 0; i < 4; i++) { float x = i == 0 || i == 3 ? -1 : 1, y = i < 2 ? -1 : 1; v[o + i] = new Vtx { p = p, a = new Vector4(x * hx, y * hy, x, y), b = new Vector4(drawn ? 1 : 0, x < 0 ? uv.xMin : uv.xMax, y < 0 ? uv.yMin : uv.yMax, 0), c = c }; }
  }
  /// A dark plate behind words
  public void Plate(Vector3 p, float hx, float hy, Color c) { if (N >= cap) return; int o = N++ * 4; for (int i = 0; i < 4; i++) { float x = i == 0 || i == 3 ? -1 : 1, y = i < 2 ? -1 : 1; v[o + i] = new Vtx { p = p, a = new Vector4(x * hx, y * hy, x, y), b = new Vector4(2, x * hx / hy, y, hx / hy), c = c }; } }
  public void End() { if (N > 0) mesh.SetVertexBufferData(v, 0, 0, N * 4, 0, Flags); mesh.SetSubMesh(0, new SubMeshDescriptor(0, N * 6), Flags); R.enabled = N > 0; }
  public void Free() { if (v.IsCreated) v.Dispose(); Object.Destroy(mesh); Object.Destroy(M); }
}

/// Glowing or solid ribbons of any length in one mesh: flown paths, the sling's bands, trails of guests and parts.
public sealed class RibbonBatch {
  struct Vtx { public Vector3 p, t; public Vector4 a, c; }
  NativeArray<Vtx> v; NativeArray<ushort> ix; readonly Mesh mesh; public readonly MeshRenderer R; public readonly Material M; int n, ni, start; readonly int cap;
  public RibbonBatch(string name, Transform parent, string shader, int points, int queue) {
    cap = points; v = new NativeArray<Vtx>(cap * 2, Allocator.Persistent); ix = new NativeArray<ushort>(cap * 6, Allocator.Persistent); mesh = new Mesh { name = name }; mesh.MarkDynamic();
    mesh.SetVertexBufferParams(cap * 2, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4));
    mesh.SetIndexBufferParams(cap * 6, IndexFormat.UInt16); mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), Flags); mesh.bounds = Bits.Everywhere; M = Bits.Mat(shader, queue); R = Bits.Go(name, parent, mesh, M);
  }
  const MeshUpdateFlags Flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
  public void Begin() { n = ni = start = 0; }
  public void Start() => start = n;
  /// u runs along the ribbon 0 (head) to 1 (tail). style 0 glow, 1 solid band, 2 dashes
  public void Point(Vector3 p, float half, float u, int style, Color c) { if (n + 2 > cap * 2) return; var q = new Vtx { p = p, c = c, a = new Vector4(-1, half, u, style) }; v[n++] = q; q.a.x = 1; v[n++] = q; }
  public void Finish() {
    int k = (n - start) / 2; if (k < 2) { n = start; return; }
    for (int i = 0; i < k; i++) { Vector3 a = v[start + Mathf.Max(0, i - 1) * 2].p, b = v[start + Mathf.Min(k - 1, i + 1) * 2].p; var t = b - a; for (int s = 0; s < 2; s++) { var q = v[start + i * 2 + s]; q.t = t; v[start + i * 2 + s] = q; } }
    for (int i = 0; i < k - 1; i++) { int o = start + i * 2; ix[ni++] = (ushort)o; ix[ni++] = (ushort)(o + 1); ix[ni++] = (ushort)(o + 3); ix[ni++] = (ushort)o; ix[ni++] = (ushort)(o + 3); ix[ni++] = (ushort)(o + 2); }
    start = n;
  }
  public void End() { if (n > 0) { mesh.SetVertexBufferData(v, 0, 0, n, 0, Flags); mesh.SetIndexBufferData(ix, 0, 0, ni, Flags); } mesh.SetSubMesh(0, new SubMeshDescriptor(0, ni), Flags); R.enabled = ni > 0; }
  public void Free() { if (v.IsCreated) v.Dispose(); if (ix.IsCreated) ix.Dispose(); Object.Destroy(mesh); Object.Destroy(M); }
}

public static class Bits {
  public static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 4000);
  public static Material Mat(string shader, int queue) { var s = Shader.Find("LongWay/" + shader) ?? Resources.Load<Shader>("shaders/" + shader); if (s == null) { Debug.LogError("SHADER missing LongWay/" + shader); s = Shader.Find("Sprites/Default"); } return new Material(s) { renderQueue = queue, hideFlags = HideFlags.DontSave }; }
  public static MeshRenderer Go(string name, Transform parent, Mesh mesh, Material m) {
    var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; return r;
  }
  public static Vector3 V3(Core.V2 p, float h = 0) => new Vector3((float)p.x, (float)p.y, -h);
  /// How far the camera is pulled back: things that must stay readable grow by this
  public static float Zoom => CameraRig.I ? Mathf.Max(1, Mathf.Pow(CameraRig.I.HalfHeight / 14f, .72f)) : 1;
  public static float Half => CameraRig.I ? CameraRig.I.HalfHeight : 14;
  public static float Frac(double x) => (float)(x - System.Math.Floor(x));
  public static Color Glow(this Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
  public static Color A(this Color c, float a) => new Color(c.r, c.g, c.b, a);
  public static readonly Color Gold = new Color(1f, .72f, .3f), Warm = new Color(1f, .86f, .62f), Ice = new Color(.55f, .82f, 1f), Hot = new Color(1f, .36f, .12f), Cold = new Color(.3f, .42f, .75f);
  /// Every world has one colour, on the machine, in its rings and in the gifts it gives
  public static Color Of(Core.World w) {
    if (w == null) return Warm;
    switch (w.id) { case "sun": return new Color(1f, .8f, .45f); case "home": return new Color(1f, .78f, .45f); case "moon": return new Color(.86f, .88f, .95f); case "cinder": return new Color(1f, .42f, .16f); case "verdigris": return new Color(.25f, .92f, .68f); case "marl": return new Color(.22f, .55f, 1f); case "bellows": return new Color(1f, .7f, .36f); case "hush": return new Color(.62f, .92f, 1f); case "ember": return new Color(1f, .28f, .14f); }
    if (w.kind == Core.WorldKind.Child) return new Color(.88f, .72f, 1f);
    if (w.kind == Core.WorldKind.Lost) { int h = 0; foreach (char ch in w.id) h = h * 31 + ch; return Color.HSVToRGB(Mathf.Repeat(h * .137f, 1), .45f, 1f); } return Warm;
  }
}
}
