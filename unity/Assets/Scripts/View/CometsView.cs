using System; using System.Collections.Generic; using LongWay.Core; using UnityEngine; using UnityEngine.Rendering;
namespace LongWay {
/// Every comet, its tails, and the wire each settled loop is bent into. The whole table is four kinds of draw: all comets, all tails, and wires sixty-four at a time.
/// The shaders read one small table of numbers (a texture, one column a comet); the paths are written once, when a loop settles.
[DefaultExecutionOrder(30)]
public sealed class CometsView : MonoBehaviour {
  public static CometsView I;
  const int Cap = 512, Rows = 6, Page = 64, Pts = 256;
  sealed class Slot { public int id = -1; public bool wired, dying, own; public float draw, spring, lit, hum, humK, pluck, pluckAt, born, hold, die, seed, spark; public double off; public Vector2 pos, vel; public float[] pts; public Color tint; public float gift; }
  readonly Slot[] slots = new Slot[Cap]; readonly Dictionary<int, int> of = new Dictionary<int, int>(Cap); readonly Stack<int> free = new Stack<int>(Cap); int top;
  readonly Color[] data = new Color[Cap * Rows]; Texture2D table; Material mComet, mTail; Transform root; Mesh wireMesh; MeshRenderer rComet, rTail;
  sealed class Pg { public Texture2D tex; public Color[] px; public Material wire, halo; public MeshRenderer rw, rh; public bool dirty; } readonly List<Pg> pages = new List<Pg>();
  readonly int[] seenAt = new int[Cap]; int frame; float crowd = 1, press = 1, quiet = 1; Sim sim; int hover = -1; float everyone;
  public RibbonBatch Flown; public Vector2 LastPos, LastVel; public bool LastFlying; float lastT; int lastId = -1; readonly Vector2[] lastTrail = new Vector2[400]; int lastN; float lastAdd;
  Vector2 loadAt; float loadR; const int LoadSlot = Cap - 1;
  /// The ice waiting in the sling's cup: a place and a size (0 for none)
  public void Load(Vector2 at, float size) { loadAt = at; loadR = size; }
  static readonly int iPage = Shader.PropertyToID("_Page"), iScale = Shader.PropertyToID("_Scale"), iCrowd = Shader.PropertyToID("_Crowd"), iPress = Shader.PropertyToID("_Press"), iSafe = Shader.PropertyToID("_Safe"), iLamp = Shader.PropertyToID("_Lamp");

  void Awake() {
    I = this; root = new GameObject("comets").transform; root.SetParent(transform, false); for (int i = Cap - 1; i >= 0; i--) { slots[i] = new Slot(); if (i != LoadSlot) free.Push(i); }
    table = new Texture2D(Cap, Rows, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "comet table" };
    var m = new Mesh { name = "comets", indexFormat = IndexFormat.UInt16 }; var v = new Vector3[Cap * 4]; var uv = new Vector2[Cap * 4]; var ix = new int[Cap * 6];
    for (int i = 0; i < Cap; i++) for (int k = 0; k < 4; k++) { v[i * 4 + k] = new Vector3(i, 0, 0); uv[i * 4 + k] = new Vector2(k == 0 || k == 3 ? -1 : 1, k < 2 ? -1 : 1); if (k == 0) { int o = i * 6, q = i * 4; ix[o] = q; ix[o + 1] = q + 1; ix[o + 2] = q + 2; ix[o + 3] = q; ix[o + 4] = q + 2; ix[o + 5] = q + 3; } }
    m.vertices = v; m.uv = uv; m.triangles = ix; m.bounds = Bits.Everywhere; m.UploadMeshData(true); mComet = Bits.Mat("Comet", 3060); mComet.SetTexture("_Comets", table); rComet = Bits.Go("ice", root, m, mComet);
    const int S = 13; m = new Mesh { name = "tails", indexFormat = IndexFormat.UInt16 }; int T = Mathf.Min(Cap, 65000 / (S * 4)); v = new Vector3[Cap * S * 4]; var u3 = new Vector3[Cap * S * 4]; ix = new int[Cap * (S - 1) * 12]; int vi = 0, ii = 0;
    for (int i = 0; i < Cap; i++) for (int w = 0; w < 2; w++) { for (int k = 0; k < S; k++) { float a = (float)k / (S - 1); a *= .35f + .65f * a; for (int e = -1; e <= 1; e += 2) { v[vi] = new Vector3(i, 0, 0); u3[vi++] = new Vector3(e, a, w); } if (k > 0) { int q = vi - 4; ix[ii++] = q; ix[ii++] = q + 1; ix[ii++] = q + 3; ix[ii++] = q; ix[ii++] = q + 3; ix[ii++] = q + 2; } } }
    m.vertices = v; m.SetUVs(0, u3); m.SetTriangles(ix, 0); m.bounds = Bits.Everywhere; m.UploadMeshData(true); mTail = Bits.Mat("CometTail", 3055); mTail.SetTexture("_Comets", table); rTail = Bits.Go("tails", root, m, mTail); rTail.gameObject.layer = Look.NoMirror;
    wireMesh = new Mesh { name = "wires", indexFormat = IndexFormat.UInt16 }; v = new Vector3[Page * (Pts + 1) * 2]; ix = new int[Page * Pts * 6]; vi = ii = 0;
    for (int r = 0; r < Page; r++) for (int k = 0; k <= Pts; k++) { v[vi++] = new Vector3(k, -1, r); v[vi++] = new Vector3(k, 1, r); if (k > 0) { int q = vi - 4; ix[ii++] = q; ix[ii++] = q + 1; ix[ii++] = q + 3; ix[ii++] = q; ix[ii++] = q + 3; ix[ii++] = q + 2; } }
    wireMesh.vertices = v; wireMesh.triangles = ix; wireMesh.bounds = Bits.Everywhere; wireMesh.UploadMeshData(true);
    Flown = new RibbonBatch("flown", root, "Tail", 6000, 3050);
  }
  void OnEnable() { Game.OnEvent += On; Game.OnNewSim += Clear; } void OnDisable() { Game.OnEvent -= On; Game.OnNewSim -= Clear; }
  void OnDestroy() { Flown?.Free(); if (I == this) I = null; }
  void Clear() { for (int i = 0; i < Cap; i++) if (slots[i].id != -1) Drop(i); of.Clear(); lastId = -1; LastFlying = false; lastN = 0; }
  void Drop(int i) { var s = slots[i]; of.Remove(s.id); s.id = -1; s.dying = s.wired = false; for (int r = 0; r < Rows; r++) data[r * Cap + i] = default; free.Push(i); }

  // --- what other views may ask
  public bool Where(int id, out Vector2 p) { if (of.TryGetValue(id, out int i)) { p = slots[i].pos; return true; } p = default; return false; }
  public Vector2 VelOf(int id) => of.TryGetValue(id, out int i) ? slots[i].vel : default;
  public void Hold(int id, float sec) { if (Game.Opt.reducedMotion) return; if (of.TryGetValue(id, out int i)) slots[i].hold = Mathf.Max(slots[i].hold, sec); }     // hit-stop for one comet: it hangs, then catches up
  public void Light(int id, float k) { if (of.TryGetValue(id, out int i)) slots[i].lit = Mathf.Max(slots[i].lit, k); }
  public void Hum(int id, float k) { if (of.TryGetValue(id, out int i)) { var s = slots[i]; s.hum = Mathf.Max(s.hum, k); } }
  public void Pluck(int id, float k, Vector2 at) { if (!of.TryGetValue(id, out int i)) return; var s = slots[i]; if (!s.wired || s.pts == null) return; s.pluck = Mathf.Max(s.pluck, k); float best = 1e9f; for (int q = 0; q < Pts; q += 2) { float dx = s.pts[q * 4] - at.x, dy = s.pts[q * 4 + 1] - at.y, d = dx * dx + dy * dy; if (d < best) { best = d; s.pluckAt = s.pts[q * 4 + 3]; } } }
  public void Gift(int id, Color c) { if (of.TryGetValue(id, out int i)) { var s = slots[i]; s.tint = Color.Lerp(c, s.tint, s.gift * .35f); s.gift = 1; } }
  public void Hover(int id) => hover = id;                              // light the wire that would be chosen
  public void Flare(float k) { everyone = Mathf.Max(everyone, k); }    // every wire at once
  /// The wire nearest to a place on the table, or -1
  public int Pick(Vector2 at, float within) { int id = -1; float best = within * within; for (int i = 0; i < top; i++) { var s = slots[i]; if (s.id < 0 || !s.wired || s.dying || s.pts == null) continue; for (int q = 0; q < Pts; q++) { float dx = s.pts[q * 4] - at.x, dy = s.pts[q * 4 + 1] - at.y, d = dx * dx + dy * dy; if (d < best) { best = d; id = s.id; } } } return id; }

  void On(Ev e) {
    switch (e.kind) {
      case EvKind.Home: Light(e.id, 1); Hum(e.id, .5f + .5f * e.m); if (e.n > 2) Hold(e.id, .05f); if (of.TryGetValue(e.id, out int h)) slots[h].gift *= .15f; break;
      case EvKind.Pass: Pluck(e.id, e.n == 1 ? 1 : .75f, At(e)); Light(e.id, .55f); if (e.n == 1) Hum(e.id, .55f); if (World(e.world) is World w) Gift(e.id, Bits.Of(w)); Hold(e.id, .045f); break;
      case EvKind.Ring: case EvKind.Gems: case EvKind.Tail: case EvKind.Skip: Pluck(e.id, .8f, At(e)); Light(e.id, .7f); break;
      case EvKind.Everyone: Flare(1.6f); break;
      case EvKind.LastThrow: lastId = e.id; LastFlying = true; lastT = 0; lastN = 0; LastPos = new Vector2(0, -10); LastVel = e.pos.Len2 > .01 && (e.pos - K.Home).Len > 1 ? new Vector2((float)(e.pos.x), (float)(e.pos.y + 10)).normalized * 16 : new Vector2(0, 16); foreach (var c in Game.I.Sim.S.comets) if (c.id == e.id && c.v.Len > 1) LastVel = new Vector2((float)c.v.x, (float)c.v.y); break;
    }
  }
  Vector2 At(Ev e) { if (e.pos.Len2 > .0001) return new Vector2((float)e.pos.x, (float)e.pos.y); return Where(e.id, out var p) ? p : new Vector2(0, -10); }
  World World(int i) => i >= 0 && i < Game.I.Sim.Worlds.Count ? Game.I.Sim.Worlds[i] : null;

  void LateUpdate() { if (Game.I == null || Game.I.Sim == null) return; Draw(Game.I.Sim, Game.I.ViewTime, Mathf.Min(Game.Dt, .1f)); }

  public void Draw(Sim s, double now, float dt) {
    if (s != sim) { if (sim != null) Clear(); sim = s; foreach (var c in s.S.comets) if (c.state == CometState.Wired) { int k = Take(c); if (k >= 0) { slots[k].draw = 1; slots[k].born = 60; } } }
    frame++; float zoom = Bits.Zoom, half = Bits.Half; bool calm = Game.Opt.reducedMotion; everyone = Mathf.Max(0, everyone - dt * .8f); bool tails = s.Has("tail"); int wires = 0; float near = 0; { var ph = Game.I.Phase; bool end = ph == Phase.Ending || ph == Phase.Credits || s.S.lastReady || LastFlying; quiet = Mathf.MoveTowards(quiet, end ? .1f : Game.I.Aiming && of.Count > 6 ? .35f : 1, dt * (end ? .5f : 5)); }      // they step back while you aim, and for the last one
    Flown.Begin(); var list = s.S.comets;
    for (int n = 0; n < list.Count; n++) {
      var c = list[n]; if (c.state == CometState.Gone) continue; int i; if (!of.TryGetValue(c.id, out i)) { i = Take(c); if (i < 0) continue; } var q = slots[i]; seenAt[i] = frame; if (q.dying) { q.dying = false; }
      if (c.state == CometState.Wired && !q.wired) { q.wired = true; Bend(s, c, q, i); q.draw = 0; q.spring = 1; q.born = 0; q.own = c.lead == c.id || c.train == 0; }
      if (q.wired && c.state != CometState.Wired && !q.dying) { q.wired = c.path != null; }
      // hit-stop: the comet hangs for a moment, then runs to where it should be
      if (q.hold > 0) { q.hold -= dt; q.off = Math.Min(q.off + dt, .09); } else if (q.off > 0) q.off = Math.Max(0, q.off - dt * 1.4);
      double t = now - q.off; V2 p = s.CometPos(c, t), ve = s.CometVel(c, t); q.pos = new Vector2((float)p.x, (float)p.y); q.vel = new Vector2((float)ve.x, (float)ve.y); near += 1 - Mathf.SmoothStep(0, 1, (q.pos.magnitude - 9) / 14);
      q.born += dt; if (q.wired) { wires++; if (q.draw < 1) { float a = q.draw; q.draw = Mathf.Min(1, q.draw + dt / .8f); BendSparks(q, a, dt); if (q.draw >= 1) q.lit = Mathf.Max(q.lit, .8f); } else q.spring = Mathf.Max(0, q.spring - dt * 1.7f); }
      q.lit = Mathf.Max(0, q.lit - dt * (1.1f + q.lit)); q.hum = Mathf.Max(0, q.hum - dt * .75f); q.pluck = Mathf.Max(0, q.pluck - dt * 1.15f); q.gift = Mathf.Max(0, q.gift - dt * .02f);
      double per = Math.Max(1, c.teeth) * K.Tooth; float ph = q.wired && c.state == CometState.Wired ? Bits.Frac(s.Phase(c, t)) : 0; bool tune = c.tuneWorld >= 0; var tw = tune ? World(c.tuneWorld) : null; Color tint = tw != null && q.gift < .02f ? Bits.Of(tw) : q.tint; float ta = tw != null ? Mathf.Max(.35f, q.gift) : q.gift;
      float size = c.size > 0 ? .47f : .32f, age = q.wired ? Mathf.Lerp(.5f, 1, Mathf.Exp(-q.born / 40)) : 1; if (hover >= 0) age *= c.id == hover ? 1.6f : .45f; if (c.id == lastId) { size = .95f; q.lit = Mathf.Max(q.lit, .7f); }
      data[i] = new Color(q.pos.x, q.pos.y, q.vel.x, q.vel.y); data[Cap + i] = new Color(size * (1 + q.lit * .18f), q.seed, c.id == lastId ? 1.6f : quiet, q.lit * (c.id == lastId ? 1 : quiet));
      data[2 * Cap + i] = new Color(ph, q.wired ? q.draw : 0, tune ? 1 : 0, calm ? 0 : q.spring); data[3 * Cap + i] = new Color(calm ? 0 : q.hum * .11f, Mathf.Clamp(c.teeth, 2, 24), calm ? 0 : q.pluck, q.pluckAt);
      data[4 * Cap + i] = new Color(tint.r, tint.g, tint.b, ta); data[5 * Cap + i] = new Color((float)per, q.wired ? (q.own ? age : .02f) : 0, Mathf.Max(q.lit * .8f, everyone) + (c.id == hover ? .5f : 0), c.size);
      if (c.state == CometState.Flying && c.id != lastId && c.fate != "last") Path(s, c, t, q.pos, zoom);
    }
    for (int i = 0; i < top; i++) { var q = slots[i]; if (q.id < 0 || seenAt[i] == frame) continue;                     // it is gone from the rules: say goodbye to the wire, then free the place
      if (!q.dying) { q.dying = true; q.die = q.wired ? .7f : .12f; } q.die -= dt; if (q.die <= 0) { Drop(i); continue; }
      data[Cap + i].r = Mathf.Max(0, data[Cap + i].r - dt * 1.6f); q.pos += q.vel * dt; data[i].r = q.pos.x; data[i].g = q.pos.y; data[2 * Cap + i].g = Mathf.Max(0, q.die / .7f); data[2 * Cap + i].a = .5f; data[5 * Cap + i].g *= .94f; data[5 * Cap + i].b = q.die * .7f; }
    data[LoadSlot] = new Color(loadAt.x, loadAt.y, 0, .01f); data[Cap + LoadSlot] = new Color(loadR, 7.3f, .45f, 0); data[4 * Cap + LoadSlot] = new Color(.6f, .8f, 1, 0);
    if (LastFlying) Last(dt, zoom);
    Flown.End(); table.SetPixelData(Raw(), 0); table.Apply(false);
    crowd = Mathf.Lerp(crowd, wires < 9 ? 1 : Mathf.Lerp(1, .36f, Mathf.Sqrt(Mathf.InverseLerp(9, 130, wires))), .05f); float lamp = s.Has("lamp") ? 1 : 0;
    press = Mathf.Lerp(press, 1 / (1 + .24f * Mathf.Max(0, near - 2.5f)), 1 - Mathf.Exp(-dt * 3)); mComet.SetFloat(iPress, press); mTail.SetFloat(iPress, press);      // many comets close to the sun share its light, or they melt into one white patch
    float body = zoom * Mathf.Lerp(.42f, 1, press) * Mathf.Lerp(1, .8f, Mathf.InverseLerp(1.5f, 5, zoom)); mComet.SetFloat(iScale, body); mTail.SetFloat(iScale, body); mComet.SetFloat(iLamp, lamp); mComet.SetFloat(iCrowd, crowd); mTail.SetFloat(iCrowd, crowd); rComet.enabled = rTail.enabled = of.Count > 0 || loadR > 0;
    for (int k = 0; k < pages.Count; k++) { var pg = pages[k]; if (pg.dirty) { pg.tex.SetPixels(pg.px); pg.tex.Apply(false); pg.dirty = false; } bool on = k * Page < top; pg.rw.enabled = on; pg.rh.enabled = on && tails; pg.wire.SetFloat(iScale, zoom); pg.halo.SetFloat(iScale, zoom); pg.wire.SetFloat(iCrowd, crowd); pg.halo.SetFloat(iCrowd, crowd); pg.wire.SetFloat(iSafe, Game.Opt.colourSafe ? 1 : 0); }
  }
  Color[] Raw() => data;

  int Take(Comet c) {
    if (free.Count == 0) return -1; int i = free.Pop(); if (i >= top) top = i + 1; var s = slots[i]; s.id = c.id; s.wired = s.dying = false; s.draw = 0; s.spring = s.lit = s.hum = s.pluck = s.hold = 0; s.off = 0; s.born = 0; s.gift = 0; s.tint = Bits.Ice; s.seed = 1 + (c.id * 7919 % 977) * .0137f; s.pts = s.pts ?? new float[Pts * 4]; of[c.id] = i;
    if (c.state == CometState.Wired) { s.wired = true; Bend(sim ?? Game.I.Sim, c, s, i); s.own = c.train == 0; } return i;
  }
  // Ask the rules where the comet will be all the way round, then put the points where the wire bends most. Each point keeps its moment, so the bead of light never leaves the comet.
  const int Fine = 1024; readonly float[] fx = new float[Fine + 1], fy = new float[Fine + 1], fw = new float[Fine + 1], fs = new float[Fine + 1];
  void Bend(Sim s, Comet c, Slot q, int slot) {
    for (int i = 0; i <= Fine; i++) { V2 p = Sim.PathAt(c, (double)(i % Fine) / Fine); fx[i] = (float)p.x; fy[i] = (float)p.y; }
    fs[0] = 0; for (int i = 1; i <= Fine; i++) fs[i] = fs[i - 1] + Mathf.Sqrt((fx[i] - fx[i - 1]) * (fx[i] - fx[i - 1]) + (fy[i] - fy[i - 1]) * (fy[i] - fy[i - 1])); float L = Mathf.Max(1e-3f, fs[Fine]), turn = 0; fw[0] = 0;
    for (int i = 1; i <= Fine; i++) { int a = i - 1, b = i % Fine; int z = a == 0 ? Fine - 1 : a - 1; float ax = fx[a] - fx[z], ay = fy[a] - fy[z], bx = fx[b] - fx[a], by = fy[b] - fy[a]; turn = Mathf.Abs(Mathf.Atan2(ax * by - ay * bx, ax * bx + ay * by)); fw[i] = fw[i - 1] + (fs[i] - fs[i - 1]) / L * .5f + Mathf.Min(turn, .3f) / 6.2832f * .5f; }
    while (pages.Count <= slot / Page) AddPage(); var pg = pages[slot / Page]; int row = (slot % Page) * Pts, j = 0; float W = fw[Fine];
    for (int i = 0; i < Pts; i++) { float w = W * i / Pts; while (j < Fine - 1 && fw[j + 1] < w) j++; float f = Mathf.InverseLerp(fw[j], fw[j + 1], w); float x = Mathf.Lerp(fx[j], fx[j + 1], f), y = Mathf.Lerp(fy[j], fy[j + 1], f), u = (j + f) / Fine, a = Mathf.Lerp(fs[j], fs[j + 1], f) / L; pg.px[row + i] = new Color(x, y, u, a); q.pts[i * 4] = x; q.pts[i * 4 + 1] = y; q.pts[i * 4 + 2] = u; q.pts[i * 4 + 3] = a; }
    pg.dirty = true;
  }
  void AddPage() {
    int k = pages.Count; var p = new Pg { px = new Color[Page * Pts], tex = new Texture2D(Pts, Page, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "wire paths " + k } };
    p.wire = Bits.Mat("Wire", 3040); p.halo = Bits.Mat("Wire", 3035); foreach (var m in new[] { p.wire, p.halo }) { m.SetTexture("_Comets", table); m.SetTexture("_Paths", p.tex); m.SetFloat(iPage, k); m.SetFloat("_Halo", m == p.halo ? 1 : 0); m.SetFloat(iCrowd, 1); }
    p.rw = Bits.Go("wires " + k, root, wireMesh, p.wire); p.rh = Bits.Go("long tails " + k, root, wireMesh, p.halo); pages.Add(p);
  }
  void BendSparks(Slot q, float a, float dt) {                          // sparks where the wire is being bent
    if (Fx.I == null || q.pts == null || !q.own) return; q.spark += dt * 90; while (q.spark > 1) { q.spark -= 1; float at = Mathf.Lerp(a, q.draw, UnityEngine.Random.value); int k = 0; while (k < Pts - 1 && q.pts[k * 4 + 3] < at) k++; int k2 = (k + 1) % Pts; var p = new Vector2(q.pts[k * 4], q.pts[k * 4 + 1]); var d = (new Vector2(q.pts[k2 * 4], q.pts[k2 * 4 + 1]) - p).normalized; Fx.I.BendSpark(p, d); }
  }
  void Path(Sim s, Comet c, double t, Vector2 head, float zoom) {      // the way it has flown so far: a thread of light on the glass
    double fl = t - c.born, dur = Math.Max(.1, c.dur), step = Math.Max(.018, dur / 420); if (fl <= .02) return; float w = .06f * Mathf.Sqrt(zoom), len = 0; Vector2 last = head; Flown.Start(); Flown.Point(head, w, 0, 0, Bits.Ice.A(.9f));
    for (double b = fl - step; ; b -= step) { bool end = b <= 0; var q = s.CometPos(c, c.born + Math.Max(0, b)); var p = new Vector2((float)q.x, (float)q.y); float d = (p - last).magnitude; if (d < .05f && !end) continue; len += d; last = p; float u = (float)((fl - Math.Max(0, b)) / fl), old = Mathf.Min(1, len / 45); Flown.Point(p, w, u, 0, Color.Lerp(Bits.Ice, Bits.Gold, old).A(Mathf.Lerp(.8f, .2f, old))); if (end) break; }
    Flown.Finish();
  }
  // The last throw. Slow, huge, and it does not come back.
  void Last(float dt, float zoom) {
    lastT += dt; bool own = true; if (of.TryGetValue(lastId, out int i)) { var s = slots[i]; if (!s.dying) { LastPos = s.pos; LastVel = s.vel; own = false; } }
    if (own) { LastPos += LastVel * dt; float sp = Mathf.Lerp(LastVel.magnitude, 9, dt * .2f); LastVel = LastVel.normalized * sp; if (LastPos.magnitude < 3) LastPos = LastPos.normalized * 3; }
    if ((lastAdd += dt) > .12f || lastN == 0) { lastAdd = 0; if (lastN < lastTrail.Length) lastTrail[lastN++] = LastPos; else { Array.Copy(lastTrail, 1, lastTrail, 0, lastTrail.Length - 1); lastTrail[lastN - 1] = LastPos; } }
    float grow = Mathf.SmoothStep(0, 1, lastT / 3); for (int k = 0; k < 3; k++) { Flown.Start(); Flown.Point(LastPos, .1f, 0, 0, Color.white.A(1.4f * grow)); float len = 0; Vector2 pr = LastPos; for (int j = lastN - 2; j >= 0; j--) { var p = lastTrail[j]; len += (p - pr).magnitude; pr = p; float u = Mathf.Min(1, len / 60); var away = p.normalized; p += away * u * u * (k == 0 ? 0 : k == 1 ? 5 : 12); Flown.Point(p, (k == 0 ? .16f : .5f + u * (k == 1 ? 2.2f : 4.2f)) * Mathf.Sqrt(zoom), u, 0, (k == 0 ? Bits.Warm : k == 1 ? new Color(.45f, .7f, 1) : new Color(.6f, .5f, .9f)).A(grow * (k == 0 ? 1.5f : .5f) * (1 - u))); if (u >= 1) break; } Flown.Finish(); }
    if (Fx.I) Fx.I.LastWake(LastPos, LastVel, dt, lastT);
  }
}
}
