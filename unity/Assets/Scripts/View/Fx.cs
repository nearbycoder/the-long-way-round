using System; using LongWay.Core; using UnityEngine; using Random = UnityEngine.Random;
namespace LongWay {
/// Everything that happens for a moment. Listens to the game, never changes it. Small things are small: size comes from how much and how many, and the largest are rare.
[DefaultExecutionOrder(40)]
public sealed class Fx : MonoBehaviour {
  public static Fx I;
  enum T { Glow = 0, Spark = 1, Glint = 2, Steam = 3, Shard = 4, Flare = 5, Ring = 10, Pool = 11, Dot = 12, Tick = 13, Run = 15, Arc = 16, Caus = 17 }
  struct P { public T type; public Vector3 p, v; public float size, grow, life, age, rot, spin, drag, k, seed, k2, pull, wait; public Color c; public Vector3 to; public int follow; public byte fade; }
  const int Cap = 2600; readonly P[] ps = new P[Cap]; int n; QuadBatch quads; Transform root; Popups pops; public RibbonBatch Trails;
  float rate, beatFlash; int tick;                                       // rate: homecomings a second lately. Many at once: each one is smaller
  float Flash => Game.Opt.flashes; bool Calm => Game.Opt.reducedMotion; float Z => Bits.Zoom; static Vector2 Home => new Vector2(0, -10);

  void Awake() { I = this; root = new GameObject("fx").transform; root.SetParent(transform, false); quads = new QuadBatch("sparks", root, "Spark", Cap, 3100); Trails = new RibbonBatch("trails", root, "Tail", 3000, 3090); pops = new Popups(root); flies = new Flies(root); }
  void OnEnable() { Game.OnEvent += On; Game.OnNewSim += Clear; } void OnDisable() { Game.OnEvent -= On; Game.OnNewSim -= Clear; }
  void OnDestroy() { quads.Free(); Trails.Free(); pops.Free(); flies.Free(); if (I == this) I = null; }
  void Clear() { n = 0; pops.Clear(); guestOn = false; }
  static void Shake(float t) { if (CameraRig.I) CameraRig.I.Trauma(t); }

  // --- pieces
  ref P New(T type, Vector3 p, float size, float life, Color c) { int i = n < Cap ? n++ : Random.Range(0, Cap); ps[i] = new P { type = type, p = p, size = size, life = life, c = c, seed = Random.value * 10, grow = 1, k2 = .04f, follow = -1 }; return ref ps[i]; }
  static Vector3 V(Vector2 p, float h = .1f) => new Vector3(p.x, p.y, -h);
  static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)); static Vector2 Any => Dir(Random.value * 6.2832f);
  public void Ring(Vector2 p, float r, float life, Color c, float thick = .035f, float fill = .5f, float wait = 0) { ref var q = ref New(T.Ring, V(p, .02f), r, life, c.Glow(1)); q.grow = 0; q.k = fill; q.k2 = thick; q.wait = wait; }
  void Pool(Vector2 p, float r, float life, Color c) { ref var q = ref New(T.Pool, V(p, .01f), r, life, c); q.fade = 1; }
  void Glow(Vector2 p, float r, float life, Color c, int follow = -1) { ref var q = ref New(T.Glow, V(p, .5f), r, life, c); q.follow = follow; q.fade = 1; }
  void Sparks(Vector2 p, int num, float speed, float life, Color c, float size = .05f, Vector2 dir = default, float spread = 3.1416f, float up = 2) {
    if (Calm) num = (num + 2) / 3; float a0 = Mathf.Atan2(dir.y, dir.x); for (int i = 0; i < num; i++) { float a = dir == default ? Random.value * 6.2832f : a0 + (Random.value - Random.value) * spread, s = speed * (.35f + Random.value * .9f); ref var q = ref New(T.Spark, V(p, .15f), size * (.6f + Random.value * .8f) * Z, life * (.5f + Random.value * .8f), c.Glow(.8f + Random.value * .8f)); q.v = new Vector3(Mathf.Cos(a) * s, Mathf.Sin(a) * s, -Random.value * up); q.drag = 2.2f; q.pull = 5; }
  }
  void Glints(Vector2 p, int num, float r, Color c, float size = .3f, float life = .7f) { for (int i = 0; i < num; i++) { ref var q = ref New(T.Glint, V(p + Any * r * Mathf.Sqrt(Random.value), .3f), size * (.5f + Random.value) * Z, life * (.6f + Random.value * .7f), c); q.wait = Random.value * .18f; q.spin = (Random.value - .5f) * 2; q.v = new Vector3(0, .5f, -.6f); q.fade = 2; } }
  public void BendSpark(Vector2 p, Vector2 d) { if (Calm && Random.value < .7f) return; float s = 3 + Random.value * 6; var side = new Vector2(-d.y, d.x) * (Random.value - .5f) * 1.5f; ref var q = ref New(T.Spark, V(p, .05f), .035f * Z, .2f + Random.value * .45f, new Color(1.8f, .85f, .28f)); q.v = new Vector3((-d.x * .4f + side.x) * s, (-d.y * .4f + side.y) * s, -Random.value * 4); q.drag = 2; q.pull = 14; if (Random.value < .06f) Glow(p, .7f * Z, .16f, new Color(1, .6f, .2f, .5f)); }
  void Fly(Vector2 from, int id, Color c, float life = .38f) { ref var q = ref New(T.Glint, V(from, .4f), .42f * Z, life, c.Glow(1.5f)); q.follow = id; q.to = V(from, .4f); q.fade = 3; q.v = (Vector3)(Any * 3.4f * Z); }     // a gift hops into a comet

  // --- what the game says
  World Wd(int i) { var s = Game.I.Sim; return i >= 0 && i < s.Worlds.Count ? s.Worlds[i] : null; }
  Vector2 Of(int world) { var p = Game.I.Sim.WorldPos(world, Game.I.ViewTime); return new Vector2((float)p.x, (float)p.y); }
  static Vector2 F(V2 p) => new Vector2((float)p.x, (float)p.y);
  Vector2 At(in Ev e) { if (e.pos.Len2 > 1e-4) return F(e.pos); return CometsView.I && CometsView.I.Where(e.id, out var p) ? p : Home; }

  void On(Ev e) {
    if ((Game.I.Phase == Phase.Ending || Game.I.Phase == Phase.Credits) && (e.kind == EvKind.Home || e.kind == EvKind.Visit || e.kind == EvKind.Pass || e.kind == EvKind.Ring)) return;      // the last one goes in peace: no money, no rings
    var w = Wd(e.world); var col = Bits.Of(w); float few = 1 / (1 + rate * .16f); Vector2 at;
    switch (e.kind) {
      case EvKind.Throw: at = Home; Ring(at, 2.6f, .5f, Bits.Ice.A(.5f), .05f, .3f); Sparks(at, 10, 6, .4f, Bits.Ice, .04f, CometsView.I ? CometsView.I.VelOf(e.id).normalized * -1 : default, .6f); Pool(at, 2.5f, .3f, Bits.Ice.A(.35f * Flash)); Shake(.07f); break;
      case EvKind.Home: case EvKind.Visit: Homecoming(e, few); break;
      case EvKind.Settle: at = Home; Ring(at, 3.4f, .8f, Bits.Gold.A(.9f), .03f, .3f); Glints(at, 6, 1.4f, Bits.Gold, .3f); if (e.m >= 0 && Wd(e.m) is World tw) { var tc = Bits.Of(tw); Ring(Of(e.m), (float)tw.radius + 2.2f * Z, .9f, tc.A(.9f), .03f, .3f); Ring(at, 5, 1.1f, tc.A(.8f), .02f, .2f, .12f); } Shake(.05f); break;
      case EvKind.Swap: Ring(Home, 3, .6f, Bits.Ice.A(.6f)); break;
      case EvKind.Pass: { if (w == null) break; var wp = Of(e.world); float r = (float)w.radius; float k = e.n == 1 ? 1.35f : 1; Ring(wp, (r + 1.5f * Z * k), .55f, col.A((.35f + .5f * e.vel) * few * k), .05f, .25f); Pool(wp, r + 1.2f * Z, .35f, col.A(.3f * few)); if (e.n == 1) Glints(wp, 2, r + .5f, col, .3f); at = At(e); Glow(at, .8f * Z, .25f, col.A(.7f * few)); if (e.amount > 0) { Fly(wp, e.id, col); if (Game.I.Sim.Has("felt")) pops.Add(100 + e.world, wp + Vector2.up * (r + .8f * Z), e.amount, col, .75f); } break; }
      case EvKind.Lost: Lost(e); break;
      case EvKind.Skip: at = At(e); { var o = at.normalized; Sparks(at, 34, 15, .7f, new Color(1.6f, .8f, .25f), .06f, o, 1f); Ring(at, 3.6f, .5f, new Color(1, .7f, .3f, .9f), .05f); Glow(at, 2.4f, .22f, new Color(1, .75f, .4f, .9f * Flash)); Steam(at, 5, .6f, o * 2); Shake(.16f); if (CometsView.I) CometsView.I.Hold(e.id, .08f); } break;
      case EvKind.Gems: Gems(e, col); break;
      case EvKind.Ring: if (w != null) { var wp = Of(e.world); float r = (float)w.radius * (1.45f + .22f * (e.n % 6)); ref var q = ref New(T.Run, V(wp, .06f), r, .75f, col.A(1.1f)); at = At(e); var d = at - wp; q.rot = 0; q.seed = Mathf.Atan2(d.x, d.y) / 6.2832f + .5f; q.k = 5; q.k2 = .02f; q.spin = 1.5f; Glints(wp + d.normalized * r, 2, .3f, Color.Lerp(col, Color.white, .4f), .3f, .4f); if (e.amount > 0) pops.Add(100 + e.world, wp + Vector2.up * ((float)w.radius + .8f * Z), e.amount, col, .8f); } break;
      case EvKind.RoundTrip: if (w != null) { var wp = Of(e.world); float r = (float)w.radius; for (int i = 0; i < 2; i++) { ref var q = ref New(T.Run, V(wp, .08f), r + .9f * Z + i * .5f, 1.1f, Color.Lerp(col, Bits.Gold, .5f).A(1.4f)); q.k = 3; q.k2 = .035f; q.spin = 1.1f + i * .3f; } Glints(wp, 8, r + 1.4f, Bits.Gold, .4f); Word(wp + Vector2.up * (r + 1.3f * Z), "x3", Bits.Gold, .9f); } break;
      case EvKind.Eight: at = At(e); Glints(at, 14, 2, Bits.Gold, .5f, 1); Ring(at, 7, 1, Bits.Gold.A(1), .03f); Word(at, "x8", Bits.Gold, 1.4f); Shake(.18f); if (CometsView.I) CometsView.I.Light(e.id, 2); break;
      case EvKind.Split: at = At(e); Sparks(at, 24, 10, .6f, Bits.Ice.Glow(1.4f), .06f); Ring(at, 3, .45f, Bits.Ice.A(.9f), .05f); for (int i = 0; i < 6; i++) Shard(at, 4, .3f, Bits.Ice); Glow(at, 2, .18f, Bits.Ice.A(.9f * Flash)); Shake(.12f); break;
      case EvKind.Tail: at = At(e); Glints(at, 3, .5f, Bits.Ice, .34f, .5f); Sparks(at, 5, 4, .4f, Bits.Ice, .04f); if (e.amount > 0) pops.Add(300, at, e.amount, Bits.Ice, .7f); break;
      case EvKind.Bell: { at = Home; for (int i = 0; i < 3; i++) Ring(at, 4 + i * 3.2f, .9f + i * .2f, Bits.Gold.A(1 - i * .22f), .03f, .3f, i * .11f); Glints(at, 12, 2.4f, Bits.Gold, .5f, 1); Pool(at, 7, .7f, Bits.Gold.A(.5f * Flash)); if (e.amount > 0) pops.Add(1, Home + new Vector2(0, 1.7f * Z), e.amount, Bits.Gold, 1.5f); Shake(.14f); break; }
      case EvKind.Wire: Ring(Home, 2.4f, .6f, Bits.Gold.A(.8f), .04f); Glints(Home, 5, 1.2f, Bits.Gold, .3f); break;
      case EvKind.Buy: BuyFx(e.key); break;
      case EvKind.GuestIn: guestOn = true; guestId = e.key; guestAge = 0; at = At(e); Glints(at, 10, 2, Bits.Warm, .5f, 1); break;
      case EvKind.GuestCaught: at = At(e); Ring(at, 6, .8f, Bits.Warm.A(1), .03f); Ring(at, 9, 1.1f, Bits.Gold.A(.6f), .02f, .2f, .1f); Glints(at, 22, 2.4f, Bits.Gold, .5f, 1.1f); Sparks(at, 30, 9, .8f, Bits.Warm, .06f); if (e.amount > 0) pops.Add(400, at + Vector2.up, e.amount, Bits.Gold, 1.6f); flies.Leave(); Shake(.2f); break;
      case EvKind.GuestGone: flies.Leave(); break;
      case EvKind.Ping: if (w != null) Sonar(Of(e.world), e, col); break;
      case EvKind.Found: Bloom(Of(e.world), w, col); break;
      case EvKind.Everyone: All(e); break;
      case EvKind.KeyReady: Ring(Home, 8, 1.4f, Bits.Gold.A(.8f), .02f); Glints(Home, 10, 3, Bits.Gold, .4f, 1.2f); break;
      case EvKind.Act: for (int i = 0; i < 5; i++) Ring(Vector2.zero, (12 + i * 12), 2.2f + i * .5f, Color.Lerp(Bits.Gold, Bits.Ice, i / 5f).A(.8f - i * .12f), .012f, .12f, i * .2f); Shake(.3f); break;
      case EvKind.LastReady: for (int i = 0; i < 4; i++) Ring(Home, 5 + i * 5, 2 + i * .4f, Bits.Ice.A(.7f), .02f, .2f, i * .25f); Glints(Home, 24, 4, Bits.Ice, .5f, 2); break;
      case EvKind.LastThrow: LastGo(); break;
    }
  }

  // Someone comes home. One: the porch light and a quiet ring. Three on one tick: a chord. Eight: the table answers.
  int chordTick; float chordAt = -9, clock; static readonly Color Honey = new Color(1.15f, .84f, .46f);
  void Homecoming(Ev e, float few) {
    rate += .5f; Vector2 at = e.pos.Len2 > 1e-4 && (F(e.pos) - Home).magnitude > 3 ? F(e.pos) : Home; bool tune = e.m == 1; int c = Mathf.Max(1, e.n); Color col = tune ? Color.Lerp(Bits.Gold, Bits.Of(Wd(e.world)), e.world >= 0 ? .35f : 0) : Honey; float big = Mathf.Min(3, 1 + Mathf.Log(c, 2) * .45f);
    bool lead = clock - chordAt > .06f || c > chordTick; if (lead) { chordAt = clock; chordTick = c; }                                  // a chord is one event for the eye: the first of it draws the rings
    pops.Add(at == Home ? 1 : 2, at + new Vector2(0, at == Home && Z > 1.25f ? -3.6f * Z : 1.7f * Z), e.amount, tune ? Bits.Gold : new Color(1, .9f, .7f), (.85f + .12f * Mathf.Min(6, c - 1)) * (tune ? 1.12f : 1));
    if (!lead) { Glints(at, 1, 1.2f * big, col, .28f); return; }
    Glow(at, 1.7f * big * Mathf.Sqrt(Z), .42f, new Color(1, .74f, .4f, (.5f + .25f * big) * Mathf.Lerp(.1f, 1, few))); Pool(at, 3 * big * Mathf.Sqrt(Z), .55f, new Color(1, .7f, .34f, .32f * Mathf.Lerp(.08f, 1, few)));
    Ring(at, (2.6f + 1.8f * big) * Mathf.Sqrt(Z), .55f + .16f * big, col.A((.8f + .2f * big) * Mathf.Lerp(.18f, 1, few)), .035f, .5f);
    int sp = Mathf.CeilToInt((8 + 5 * c) * few); Sparks(at, Mathf.Min(sp, 60), 5 + big * 2, .6f, new Color(1.9f, 1.05f, .4f), .062f, Vector2.up, 1.3f, 3); Glints(at, Mathf.Min(2 + c, 9), 1.1f * big, col, .42f, .6f); { ref var q = ref New(T.Glint, V(at, .6f), 1.5f * Mathf.Sqrt(big * Z), .5f, new Color(1.3f, .95f, .55f, .9f * Mathf.Lerp(.3f, 1, few))); q.fade = 1; q.spin = .5f; } if (tune) Ring(at, 2.2f * Z, .4f, col.A(.8f), .06f, 0, .05f);
    if (c >= 3) { for (int i = 1; i < Mathf.Min(4, c / 2 + 1); i++) Ring(at, (3 + 2.6f * big) * (1 + i * .5f), .75f + i * .16f, Color.Lerp(col, Bits.Ice, i * .2f).A(.62f / i), .022f, .15f, i * .08f); Shake(Mathf.Min(.28f, .03f * c) * few); }
    if (c >= 8) { ref var q = ref New(T.Flare, V(at, .6f), 9 * Mathf.Sqrt(Z), .5f, Bits.Gold.A(.55f * Flash)); q.fade = 1; Ring(at, 24 * Mathf.Sqrt(Z), 1.3f, Bits.Gold.A(.5f), .012f, .12f, .05f); if (CometsView.I) CometsView.I.Flare(Mathf.Min(1, c * .05f)); }
  }
  // It went into the sun, or it left. Sad, small, and a little funny.
  void Lost(Ev e) {
    Vector2 at = At(e); float r = at.magnitude; if (r < 4) { var o = at.normalized; Steam(at, 9, .8f, o * 1.5f); Sparks(at, 16, 7, .6f, new Color(1.6f, .6f, .18f), .05f, o, 1.2f); Glow(at, 1.6f, .3f, new Color(1, .5f, .2f, .8f)); Shake(.08f); for (int i = 0; i < 3; i++) { ref var q = ref New(T.Steam, V(at + o * (.6f + i * .35f), .4f + i * .3f), .3f + .12f * i, 1.1f + i * .25f, new Color(.7f, .75f, .85f, .5f)); q.wait = .22f + i * .16f; q.v = new Vector3(o.x, o.y, 0) * 1.1f + Vector3.up * .6f; q.grow = 2; q.k = .6f; q.k2 = .4f; } }
    else { Glints(at, 5, .8f * Z, Bits.Cold, .4f, 1); Ring(at, 2.4f * Z, .9f, Bits.Cold.A(.55f), .03f); }
    if (e.amount > 0) pops.Add(500, at + Vector2.up * 1.2f * Z, e.amount, new Color(.8f, .86f, 1), .8f);
  }
  void Steam(Vector2 at, int num, float size, Vector2 v) { for (int i = 0; i < num; i++) { ref var q = ref New(T.Steam, V(at + Any * size * .5f, .3f), size * (.7f + Random.value * .7f), .8f + Random.value * .9f, new Color(.72f, .76f, .84f, .4f)); q.v = (Vector3)(v * (.5f + Random.value) + Any * .8f); q.grow = 2.4f; q.k = .55f; q.k2 = .35f; q.drag = 1.4f; } }
  void Shard(Vector2 at, float speed, float size, Color c, int follow = -2) { ref var q = ref New(T.Shard, V(at, .3f), size * (.6f + Random.value * .8f) * Mathf.Sqrt(Z), .9f + Random.value * .7f, Color.white); var d = Any * speed * (.3f + Random.value); q.v = new Vector3(d.x, d.y, -1.5f - Random.value * 3); q.drag = 1.1f; q.pull = 5; q.spin = 1; q.follow = -1; q.fade = 4; }
  void Gems(Ev e, Color col) { Vector2 at = At(e); int num = Mathf.Clamp(5 + e.n, 6, 12); for (int i = 0; i < num; i++) Shard(at, 6, .26f, col); ref var q = ref New(T.Caus, V(at, .01f), 2.6f * Z, .9f, new Color(.6f, .85f, 1, .8f)); q.fade = 1; Glints(at, 6, 1.2f, Color.Lerp(Bits.Ice, col, .3f), .36f, .8f); Ring(at, 1.9f * Z, .4f, Bits.Ice.A(.6f), .06f); if (e.amount > 0) pops.Add(600 + e.world, at + Vector2.up * Z, e.amount, new Color(.75f, .93f, 1), .85f); Shake(.05f); }
  void Sonar(Vector2 wp, Ev e, Color c) { float k = Mathf.Clamp01(e.vel); for (int i = 0; i < 3; i++) Ring(wp, (2.5f + 5 * k) * (1 + i * .55f) * Mathf.Sqrt(Z), 1.3f + i * .25f, c.A((.3f + .6f * k) / (1 + i * .6f)), .02f, .1f, i * .2f); ref var q = ref New(T.Arc, V(wp, .05f), 1.8f * Z, 2.6f, c.A(.9f)); q.k = e.m > 0 ? Mathf.Clamp01((float)e.n / e.m) : 0; q.k2 = .05f; q.fade = 1; q.grow = 1; Glow(wp, 1.2f * Z, 1.2f, c.A(.35f + .5f * k)); if (e.m > 0) Word(wp + Vector2.up * 2.4f * Z, e.n + " / " + e.m, c, .8f); }
  void Bloom(Vector2 wp, World w, Color c) { for (int i = 0; i < 5; i++) Ring(wp, (5 + i * 6) * Mathf.Sqrt(Z), 1.4f + i * .35f, Color.Lerp(c, Bits.Warm, i * .15f).A(1 - i * .15f), .018f, .2f, i * .16f); Glow(wp, 9 * Mathf.Sqrt(Z), 2.4f, c.A(.8f * Mathf.Lerp(.5f, 1, Flash))); Pool(wp, 14 * Mathf.Sqrt(Z), 3, c.A(.5f)); Glints(wp, 40, 6 * Z, Color.Lerp(c, Color.white, .3f), .55f, 2); ref var q = ref New(T.Flare, V(wp, .7f), 14 * Mathf.Sqrt(Z), 1.4f, c.A(.7f * Flash)); q.fade = 1; Shake(.35f); }
  void All(Ev e) { float s = Mathf.Sqrt(Z); for (int i = 0; i < 6; i++) Ring(Home, (8 + i * 9) * s, 1.1f + i * .28f, Color.Lerp(Bits.Gold, Bits.Ice, i / 8f).A(1.1f - i * .14f), .014f, .16f, i * .11f); Glow(Home, 8 * s, 1, new Color(1, .75f, .4f, .9f * Mathf.Lerp(.5f, 1, Flash))); Pool(Home, 26 * s, 1.6f, new Color(1, .68f, .3f, .5f * Flash)); ref var q = ref New(T.Flare, V(Home, .8f), 22 * s, .9f, Bits.Gold.A(.8f * Flash)); q.fade = 1; Sparks(Home, 120, 20 * s, 1.5f, new Color(1.7f, 1.1f, .5f), .07f, Vector2.up, 1.5f, 6); Glints(Home, 40, 8 * s, Bits.Gold, .7f, 1.6f); if (e.amount > 0) pops.Add(1, Home + new Vector2(0, 2.6f * Z), e.amount, Bits.Gold, 2.4f); Shake(.6f); }
  void LastGo() { for (int i = 0; i < 8; i++) Ring(Home, 10 + i * 14, 3 + i * .7f, Color.Lerp(Bits.Ice, Bits.Warm, i / 8f).A(.9f - i * .08f), .012f, .12f, i * .3f); Glow(Home, 14, 2.5f, Bits.Ice.A(.9f * Mathf.Lerp(.5f, 1, Flash))); Pool(Home, 40, 4, Bits.Ice.A(.5f)); Sparks(Home, 160, 18, 2.6f, Bits.Ice.Glow(1.5f), .07f, Vector2.up, .9f, 6); Glints(Home, 50, 9, Bits.Ice, .8f, 2.5f); Shake(1); if (CometsView.I) CometsView.I.Flare(2); shudder = 4; }
  float shudder, wake; public void LastWake(Vector2 p, Vector2 v, float dt, float t) { wake += dt * 26; while (wake > 1) { wake -= 1; var o = p.normalized; ref var q = ref New(T.Glint, V(p + Any * .5f * Z, .1f), (.18f + Random.value * .3f) * Z, 2 + Random.value * 3, Color.Lerp(Bits.Ice, Bits.Warm, Random.value)); q.v = (Vector3)(o * (1 + Random.value * 2) + Any * .5f); q.fade = 2; q.drag = .3f; } }

  // --- buying: the part leaves the drawer, crosses the table with a trail, and lands where it will live
  Flies flies; public void PartFlight(Texture2D icon, Vector3 fromWorld, Vector3 to, Action done) => flies.Go(icon, fromWorld, to, done, Calm);
  void BuyFx(string id) { World w = null; int wi = -1; var ws = Game.I.Sim.Worlds; for (int i = 0; i < ws.Count; i++) if (ws[i].id == id) { w = ws[i]; wi = i; } if (w == null) { Ring(Home, 3, .7f, Bits.Gold.A(.6f), .03f); return; } var p = Of(wi); var c = Bits.Of(w); float r = (float)w.radius; for (int i = 0; i < 3; i++) Ring(p, (r + 2.5f + i * 3) * Mathf.Sqrt(Z), 1 + i * .3f, c.A(.9f - i * .25f), .025f, .25f, i * .14f); Glints(p, 18, r + 2, Color.Lerp(c, Color.white, .3f), .5f, 1.4f); Glow(p, r * 3 + 1, 1, c.A(.7f)); Shake(.15f); }
  public void Landed(Vector3 p) { Ring(p, 2.4f, .5f, Bits.Gold.A(1), .05f); Sparks(p, 26, 7, .6f, new Color(1.6f, 1, .4f), .05f); Glints(p, 7, 1.2f, Bits.Gold, .4f); Glow(p, 2, .25f, Bits.Gold.A(.8f * Flash)); Shake(.12f); }
  /// Any short word or number at a place on the table
  public void Word(Vector2 p, string s, Color c, float size = 1) => pops.Word(p, s, c, size);
  public void Number(int place, Vector2 p, double amount, Color c, float size = 1) => pops.Add(place, p, amount, c, size);

  bool guestOn; string guestId; float guestAge, trailAdd; float gemT;
  void LateUpdate() {
    if (Game.I == null || Game.I.Sim == null) return; float dt = Mathf.Min(Game.Dt, .1f); Draw(dt);
  }
  public void Draw(float dt) {
    clock += dt; rate = Mathf.Max(0, rate - dt * (.6f + rate)); if (shudder > 0) { shudder -= dt; Shake(dt * 1.5f); }
    quads.Begin(); for (int i = 0; i < n; i++) {
      ref var q = ref ps[i]; if (q.wait > 0) { q.wait -= dt; continue; } q.age += dt; float u = q.age / q.life; if (u >= 1) { ps[i] = ps[--n]; i--; continue; }
      if (q.drag > 0) q.v *= Mathf.Exp(-q.drag * dt); if (q.pull > 0) q.v.z += q.pull * dt; q.p += q.v * dt; if (q.p.z > 1.55f) { q.p.z = 1.55f; q.v.z *= -.45f; q.v.x *= .7f; q.v.y *= .7f; } q.rot += q.spin * dt;
      float a = q.c.a, s = q.size, k = q.k, seed = q.seed, k2 = q.k2; Vector3 ax = default, p = q.p;
      switch (q.type) {
        case T.Ring: { float e = 1 - (1 - u) * (1 - u) * (1 - u); s *= Mathf.Lerp(.12f, 1, e); a *= (1 - u) * (1 - u); k2 = q.k2 * Mathf.Lerp(2.2f, .7f, e); break; }
        case T.Spark: ax = q.v * .055f; a *= 1 - u * u; break;
        case T.Steam: s *= Mathf.Lerp(.5f, q.grow, Mathf.Sqrt(u)); a *= Mathf.Min(1, u * 6) * (1 - u); break;
        case T.Run: seed += u * q.spin; a *= (1 - u); break;
        case T.Shard: k = q.age; seed = q.seed; a *= Mathf.Min(1, (1 - u) * 3); break;
        case T.Arc: a *= Mathf.Min(1, (1 - u) * 2.5f); break;
        default: if (q.fade == 2) { float f = Mathf.Sin(Mathf.Min(1, u * 1.3f) * 3.1416f); s *= .35f + f; a *= f * (.75f + .25f * Mathf.Sin(q.age * 30 + q.seed * 9)); } else if (q.fade == 1) { s *= .8f + .3f * u; a *= (1 - u) * (1 - u); } break;
      }
      if (q.fade == 3) { Vector2 d = q.to; if (CometsView.I && CometsView.I.Where(q.follow, out var cp)) d = cp; float e = u * u * (3 - 2 * u); var b = q.to + (Vector3)((Vector2)q.v) * .32f; p = Vector3.Lerp(Vector3.Lerp(q.to, b, e), Vector3.Lerp(b, V(d, .4f), e), e); s *= 1.15f - .5f * u; a *= Mathf.Min(1, u * 8); q.p = p - q.v * dt; }
      else if (q.follow >= 0 && CometsView.I && CometsView.I.Where(q.follow, out var fp)) p = V(fp, .4f);
      if (a > .003f) quads.Add(p, s, s, q.type >= T.Ring ? 0 : q.rot, (int)q.type, k, seed, k2, ax, q.c.A(a));
    }
    Trails.Begin(); Guest(dt); flies.Draw(this, dt); Trails.End(); quads.End(); pops.Draw(dt);
  }
  readonly Vector2[] gt = new Vector2[48]; int gn; float gAdd;
  void Guest(float dt) {
    var g = Game.I.Sim.Guest; if (g == null) { guestOn = false; gn = 0; flies.Leave(); return; } var gi = g.Value; var p = F(gi.pos); var v = F(gi.vel); guestAge += dt; if (!guestOn || guestId != gi.id) { guestOn = true; guestId = gi.id; guestAge = 0; gn = 0; }
    float r = Mathf.Max((float)gi.radius, .9f * Z); flies.Guest(gi.id, p, v, r, guestAge, Calm); if ((gAdd += dt) > .05f) { gAdd = 0; int m = Mathf.Min(gn, gt.Length - 1); for (int i = m; i > 0; i--) gt[i] = gt[i - 1]; gt[0] = p; gn = m + 1; if (Random.value < .5f) { ref var q = ref New(T.Glint, V(p + Any * r * .6f - v.normalized * r * .6f, .2f), .2f * Z, 1.2f, Bits.Warm); q.fade = 2; } }
    if (gn > 2) { Trails.Start(); Trails.Point(V(p, .1f), r * .5f, 0, 0, Bits.Warm.A(.5f)); for (int i = 1; i < gn; i++) { float u = (float)i / (gn - 1); Trails.Point(V(gt[i], .1f), r * (.5f - .38f * u), u, 0, Color.Lerp(Bits.Warm, Bits.Hot, u).A(.5f * (1 - u))); } Trails.Finish(); }
  }

  /// Textured things in the air: visitors, and parts on their way out of the drawer.
  sealed class Flies {
    sealed class Fl { public Transform t; public MeshRenderer r; public MaterialPropertyBlock b = new MaterialPropertyBlock(); public bool on; public float age, life; public Vector3 a, c; public Action done; public readonly Vector3[] tr = new Vector3[28]; public int tn; public float add; }
    readonly Fl[] f = new Fl[5]; readonly Mesh quad; readonly Material m; float leaving; static readonly int iTex = Shader.PropertyToID("_MainTex"), iA = Shader.PropertyToID("_Alpha"), iG = Shader.PropertyToID("_Warm"); string shown; Texture2D gtex; Vector2 gp, gv; float gr, gage;
    public Flies(Transform root) { quad = new Mesh { vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, bounds = Bits.Everywhere }; m = Bits.Mat("Fly", 3095); for (int i = 0; i < f.Length; i++) { var r = Bits.Go("fly " + i, root, quad, m); r.enabled = false; f[i] = new Fl { r = r, t = r.transform }; } }
    public void Free() { UnityEngine.Object.Destroy(quad); UnityEngine.Object.Destroy(m); }
    public void Go(Texture2D tex, Vector3 a, Vector3 b, Action done, bool calm) { Fl q = null; for (int i = 1; i < f.Length; i++) if (!f[i].on) { q = f[i]; break; } if (q == null || tex == null) { done?.Invoke(); return; } q.on = true; q.age = 0; q.life = calm ? .45f : .85f; q.a = a; q.c = b; q.done = done; q.tn = 0; q.b.SetTexture(iTex, tex); }
    public void Guest(string id, Vector2 p, Vector2 v, float r, float age, bool calm) { if (shown != id) { shown = id; gtex = Art.Tex("guest_" + id); if (gtex) f[0].b.SetTexture(iTex, gtex); } gp = p; gv = v; gr = r; gage = age; leaving = 0; f[0].on = gtex != null; }
    public void Leave() { if (f[0].on && leaving <= 0) leaving = .5f; }
    public void Draw(Fx fx, float dt) {
      var g = f[0]; if (g.on) { float k = Mathf.Min(1, gage * 1.5f); if (leaving > 0) { leaving -= dt; k = leaving * 2; gp += gv * dt; if (leaving <= 0) g.on = false; } var cam = CameraRig.I ? CameraRig.I.transform.rotation : Quaternion.identity; g.t.SetPositionAndRotation(V(gp, .8f), cam * Quaternion.Euler(0, 0, Mathf.Sin(gage * 1.7f) * 7)); g.t.localScale = Vector3.one * gr * 1.5f * (1 + .04f * Mathf.Sin(gage * 2.3f)) * (.6f + .4f * k); g.b.SetFloat(iA, k); g.b.SetFloat(iG, .25f); g.r.SetPropertyBlock(g.b); } g.r.enabled = g.on;
      for (int i = 1; i < f.Length; i++) { var q = f[i]; if (!q.on) { q.r.enabled = false; continue; } q.age += dt; float u = Mathf.Min(1, q.age / q.life), e = u < .25f ? 2.2f * u * u : Mathf.Lerp(.1375f, 1, 1 - Mathf.Pow(1 - (u - .25f) / .75f, 2.4f)); var mid = (q.a + q.c) * .5f + new Vector3((q.c.x - q.a.x) * .15f + 1.5f, 2.2f, -4); var p = Vector3.Lerp(Vector3.Lerp(q.a, mid, e), Vector3.Lerp(mid, q.c, e), e); float s = Mathf.Lerp(1.9f, .8f, e) * Mathf.Sqrt(Bits.Zoom) * (1 + .25f * Mathf.Sin(u * 3.14f));
        q.t.SetPositionAndRotation(p, (CameraRig.I ? CameraRig.I.transform.rotation : Quaternion.identity) * Quaternion.Euler(0, 0, Mathf.Sin(u * 9) * 14 * (1 - u))); q.t.localScale = Vector3.one * s; q.b.SetFloat(iA, Mathf.Min(1, u * 9)); q.b.SetFloat(iG, .2f + u * u * 1.2f); q.r.SetPropertyBlock(q.b); q.r.enabled = true;
        if ((q.add += dt) > .016f) { q.add = 0; int m0 = Mathf.Min(q.tn, q.tr.Length - 1); for (int j = m0; j > 0; j--) q.tr[j] = q.tr[j - 1]; q.tr[0] = p; q.tn = m0 + 1; ref var sp = ref fx.New(T.Spark, p, .045f * Bits.Zoom, .3f + Random.value * .5f, new Color(1.6f, 1, .4f)); sp.v = (Vector3)(Any * 2.4f); sp.pull = 6; sp.drag = 1; }
        if (q.tn > 2) { fx.Trails.Start(); for (int j = 0; j < q.tn; j++) { float w = (float)j / (q.tn - 1); fx.Trails.Point(q.tr[j], s * .3f * (1 - w), w, 0, Bits.Gold.A(.9f * (1 - w))); } fx.Trails.Finish(); }
        if (u >= 1) { q.on = false; q.r.enabled = false; fx.Landed(q.c); var d = q.done; q.done = null; d?.Invoke(); } }
    }
  }
}

/// Numbers that rise from where they were earned. The same place within a third of a second adds up instead of piling up. At most 24 live.
public sealed class Popups {
  struct P { public bool on; public int place, len, icon; public Vector2 at; public double sum, show; public float age, since, size, kick, life, full; public Color c; public char[] txt; }
  const int Max = 24, Chars = 14; float quiet = 1;                       // while you aim, numbers step back
  readonly P[] p = new P[Max]; readonly QuadBatch q; static readonly int iMain = Shader.PropertyToID("_MainTex"); 
  public Popups(Transform root) { for (int i = 0; i < Max; i++) p[i].txt = new char[Chars]; q = new QuadBatch("numbers", root, "Popup", 520, 3200); q.R.gameObject.layer = 8; Glyphs.Need(); q.M.SetTexture(iMain, Glyphs.Tex); }
  public void Free() => q.Free(); public void Clear() { for (int i = 0; i < Max; i++) p[i].on = false; }
  int Slot() { int b = 0; float o = -1; for (int i = 0; i < Max; i++) { if (!p[i].on) return i; if (p[i].age > o) { o = p[i].age; b = i; } } return b; }
  public void Add(int place, Vector2 at, double amount, Color c, float size) {
    if (!(amount > 0)) return; c = Color.Lerp(new Color(1, .87f, .6f, c.a), c, .22f); for (int i = 0; i < Max; i++) if (p[i].on && p[i].place == place && p[i].since < .5f && p[i].full < 1.4f) { ref var o = ref p[i]; o.sum += amount; o.since = 0; o.age = Mathf.Min(o.age, .12f); o.kick = 1; o.size = Mathf.Max(o.size, size); o.c = Color.Lerp(o.c, c, .5f); return; }
    int live = 0; double top = 0; for (int i = 0; i < Max; i++) if (p[i].on && p[i].place >= 0) { live++; top = Math.Max(top, p[i].sum); } if (live >= 3 && amount < top * (live >= 5 ? 1 : .3)) return;      // never a heap of numbers: the big ones speak
    float z = Bits.Zoom; Vector2 hub = at, house = at - new Vector2(0, -10); if (place != 1 && place != 2) { if (hub.magnitude < 5.4f) at = (hub.sqrMagnitude < .01f ? Vector2.up : hub.normalized) * (5.4f + .6f * z); if (house.magnitude < 3.2f * z) at.x = (house.x < 0 ? -1 : 1) * 4.2f * z; } else if (place == 1) at = new Vector2(0, -10 - 3.4f * z);
    int k = Slot(); ref var n = ref p[k]; n.on = true; n.place = place; n.at = at; n.sum = amount; n.show = 0; n.age = n.since = n.full = 0; n.size = size; n.kick = 1; n.c = c; n.icon = 1; n.life = 1.15f; n.len = 0;
    for (int i = 0; i < Max; i++) if (i != k && p[i].on && p[i].place == place) p[i].age = Mathf.Max(p[i].age, p[i].life * .82f);                // the older one goes
  }
  public void Word(Vector2 at, string s, Color c, float size) { int k = Slot(); ref var n = ref p[k]; n.on = true; n.place = -1; n.at = at; n.sum = 0; n.age = n.since = 0; n.size = size; n.kick = 1; n.c = c; n.icon = 0; n.life = 1.5f; n.len = Mathf.Min(Chars, s.Length); for (int i = 0; i < n.len; i++) n.txt[i] = s[i]; }
  static readonly string[] Suf = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
  static int Write(double v, char[] o) {                               // like Fmt.Num, without making a string: 1,240  38.2K  4.10M
    int e = 0; while (v >= (e == 0 ? 10000 : 1000) && e < Suf.Length - 1) { v /= 1000; e++; } int dec = e == 0 ? (v < 10 && v != Math.Floor(v) ? 1 : 0) : v < 10 ? 2 : v < 100 ? 1 : 0; long mul = dec == 2 ? 100 : dec == 1 ? 10 : 1, t = (long)Math.Min(9e15, Math.Floor(v * mul + 1e-6)), w = t / mul, f = t % mul; int n = 0; o[n++] = '+'; if (w >= 1000) { n = Int(w / 1000, o, n); o[n++] = ','; long r = w % 1000; o[n++] = (char)('0' + r / 100); o[n++] = (char)('0' + r / 10 % 10); o[n++] = (char)('0' + r % 10); } else n = Int(w, o, n);
    if (dec > 0) { o[n++] = '.'; if (dec == 2) o[n++] = (char)('0' + f / 10); o[n++] = (char)('0' + f % 10); } foreach (char c in Suf[e]) if (n < o.Length) o[n++] = c; return n;
  }
  static int Int(long v, char[] o, int n) { long d = 1; while (v / d >= 10) d *= 10; for (; d > 0; d /= 10) o[n++] = (char)('0' + v / d % 10); return n; }
  public void Draw(float dt) {
    Glyphs.Need(); q.Begin(); quiet = Mathf.MoveTowards(quiet, Game.I && Game.I.Aiming ? .4f : 1, dt * 5); float unit = Bits.Half * .062f * Mathf.Clamp(Game.Opt.textSize, .8f, 1.6f); if (CameraRig.I && CameraRig.I.Cam && CameraRig.I.Cam.aspect < 1) unit *= .8f; Vector3 R = Vector3.right, U = Vector3.up; if (CameraRig.I) { R = CameraRig.I.transform.right; U = CameraRig.I.transform.up; }
    for (int i = 0; i < Max; i++) {
      ref var o = ref p[i]; if (!o.on) continue; o.age += dt; o.since += dt; o.full += dt; o.kick = Mathf.Max(0, o.kick - dt * 5); if (o.age > o.life) { o.on = false; continue; }
      if (o.icon == 1) { double want = o.sum; o.show = Math.Abs(want - o.show) < want * .02 ? want : o.show + (want - o.show) * Math.Min(1, dt * 16); o.len = Write(o.show < 1 && want >= 1 ? want : o.show, o.txt); }
      float u = o.age / o.life, pop = 1 + (Game.Opt.reducedMotion ? 0 : .32f * o.kick * o.kick) - .25f * Mathf.Exp(-o.age * 26), sz = unit * o.size * pop, a = Mathf.Min(1, (1 - u) * 3.4f) * quiet, ic = o.icon == 1 ? sz * .8f : 0, x = -(Glyphs.Width(o.txt, o.len) * sz + ic) * .5f;
      var at = new Vector3(o.at.x, o.at.y, -.9f) + U * (1 - Mathf.Exp(-o.age * 2.6f)) * unit * 1.5f; var col = new Color(o.c.r * 1.12f, o.c.g * 1.12f, o.c.b * 1.12f, a);
      if (o.icon == 1) { q.Glyph(at + R * (x + sz * .24f) + U * sz * .35f, sz * .36f, sz * .36f, true, default, col); x += ic; } Glyphs.Put(q, at + R * x, R, U, o.txt, o.len, sz, col);
    }
    q.End();
  }
}

/// The letters numbers are made of, copied once from the game's font into a picture of our own with room round each for a dark edge.
public static class Glyphs {
  const string All = "0123456789.,+x/KMBTQaiSpOcNoDdwshrABCEFGntebl#-: HILWumyvgfkc"; const int Px = 88, Pad = 11, W = 1024, H = 1024; static RenderTexture rt; static readonly Rect[] uv = new Rect[128]; static readonly Vector4[] box = new Vector4[128]; static readonly float[] adv = new float[128]; public static Texture Tex => rt;
  static Font face; public static Font Face { get { if (!face) { foreach (var f in Resources.LoadAll<Font>("ui/fonts")) if (!face || Score(f) > Score(face)) face = f; if (!face) face = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } return face; } }
  static int Score(Font f) { string n = f.name.ToLowerInvariant(); return (n.Contains("oldstandard") ? 5 : 0) + (n.Contains("semi") ? 4 : n.Contains("bold") ? 3 : n.Contains("medium") ? 2 : 0) - (n.Contains("ital") || n.Contains("hand") || n.Contains("script") ? 9 : 0); }
  public static void Need() {
    if (rt && rt.IsCreated()) return; if (!rt) rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "glyphs", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; rt.Create();
    var f = Face; f.RequestCharactersInTexture(All, Px, FontStyle.Normal); var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<Vector2>(); var ix = new System.Collections.Generic.List<int>(); int x = 2, y = 2, row = 0;
    foreach (char c in All) { if (!f.GetCharacterInfo(c, out var g, Px, FontStyle.Normal)) continue; adv[c] = (float)g.advance / Px; int w = g.maxX - g.minX, h = g.maxY - g.minY; if (w <= 0) { box[c] = default; continue; } int bw = w + Pad * 2, bh = h + Pad * 2; if (x + bw + 2 > W) { x = 2; y += row + 2; row = 0; } row = Mathf.Max(row, bh); uv[c] = new Rect((float)x / W, (float)y / H, (float)bw / W, (float)bh / H); box[c] = new Vector4((g.minX - Pad) / (float)Px, (g.minY - Pad) / (float)Px, (g.maxX + Pad) / (float)Px, (g.maxY + Pad) / (float)Px);
      int o = v.Count; float x0 = (x + Pad) * 2f / W - 1, x1 = (x + Pad + w) * 2f / W - 1, y0 = (y + Pad) * 2f / H - 1, y1 = (y + Pad + h) * 2f / H - 1; v.Add(new Vector3(x0, y0)); v.Add(new Vector3(x1, y0)); v.Add(new Vector3(x1, y1)); v.Add(new Vector3(x0, y1)); t.Add(g.uvBottomLeft); t.Add(g.uvBottomRight); t.Add(g.uvTopRight); t.Add(g.uvTopLeft); ix.Add(o); ix.Add(o + 1); ix.Add(o + 2); ix.Add(o); ix.Add(o + 2); ix.Add(o + 3); x += bw + 2; }
    var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetUVs(0, t); mesh.SetTriangles(ix, 0); var m = Bits.Mat("Popup", 3000); m.SetTexture("_MainTex", f.material.mainTexture); var cb = new UnityEngine.Rendering.CommandBuffer(); cb.SetRenderTarget(rt); cb.ClearRenderTarget(false, true, Color.clear); cb.DrawMesh(mesh, Matrix4x4.identity, m, 0, 1); cb.GenerateMips(rt); Graphics.ExecuteCommandBuffer(cb); cb.Release(); UnityEngine.Object.DestroyImmediate(m); UnityEngine.Object.DestroyImmediate(mesh);
  }
  public static float Width(char[] s, int n) { float w = 0; for (int i = 0; i < n; i++) w += s[i] < 128 ? adv[s[i]] : 0; return w; }
  /// at: where the first letter begins, on its base line. size: world units an em
  public static void Put(QuadBatch q, Vector3 at, Vector3 R, Vector3 U, char[] s, int n, float size, Color c) { float x = 0; for (int i = 0; i < n; i++) { int k = s[i]; if (k >= 128) continue; var b = box[k]; if (b.z > b.x) q.Glyph(at + R * (x + (b.x + b.z) * .5f) * size + U * (b.y + b.w) * .5f * size, (b.z - b.x) * .5f * size, (b.w - b.y) * .5f * size, false, uv[k], c); x += adv[k]; } }
}
}
