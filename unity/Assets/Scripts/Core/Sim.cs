using System;
using System.Collections.Generic;

// The Long Way Round: throws, homecomings and everything they pay. Deterministic. Partial class: Flight.cs has the physics.
namespace LongWay.Core {

public struct GuestInfo { public string id; public V2 pos, vel; public double radius, t0, t1; }

public sealed partial class Sim {
  public GameState S = new GameState(); public readonly List<Ev> Events = new List<Ev>(256); public readonly List<World> Worlds = new List<World>();
  public double Now => S.time; public double Glint => S.glint; public double PerSecond { get; private set; }
  /// How fast the machine runs: Step(dt) takes real seconds and advances Now by dt * Tempo.
  public double Tempo => keyTempo ? 1.25 : 1;
  public double PorchRadius => porch; public double MaxSpeed => vmax;
  readonly Dictionary<string, Comet> byId = new Dictionary<string, Comet>(); ulong rng; long tick, gridDone; double secAt;
  const double Tick = K.Grid / 4; const int MaxComets = 400;
  // cached switches, so the inner loops never look at strings
  bool pPolish1, pPolish2, pPolish3, pMoon, pTune, pGems, pSkip, pFelt, pSteel, pTrip, pHeavy, pTrain, pPorch2, pLong, pShort, pEight, pLens, pAway, pSplit, pChorus, pSolo, pTail, pBell, pPair, pEvery, pRings, pEcho, pLamp, pGuest, pArm, pArm2, keyTempo, hasTrumpet, hasPatience;
  int iMoon = -1, iBellows = -1, iHush = -1, iEmber = -1, iMarl = -1; double porch = 1.7, vmax = 11.3, vmin = 3.2, maxFlight = 110, reachAdd = 1.3, cylMul = 1, homeMul = 1; int glass, foundN;
  Mode mode;

  // ---------------------------------------------------------------- making, saving
  public static Sim New(ulong seed) { var s = new Sim(); s.S.seed = seed == 0 ? 0x9E3779B97F4A7C15UL : seed; s.S.stats["rng"] = 0; s.S.stats["fresh"] = 0; s.rng = s.S.seed; s.Rebuild(); s.Reveal(false); return s; }
  public static Sim Load(string text) { var s = new Sim(); s.S = SaveText.Read(text); s.Sanitize(); s.rng = s.S.seed ^ (ulong)(s.S.time * 1000) * 0x2545F4914F6CDD1DUL | 1; s.Rebuild(); s.Reveal(false); s.Resume(); if (s.S.stats.TryGetValue("awaydue", out var due)) { s.S.stats.Remove("awaydue"); s.Pay(due); } return s; }
  public string Save() { int n = S.comets.Count; S.comets.AddRange(Rested); try { return SaveText.Write(S); } finally { S.comets.RemoveRange(n, S.comets.Count - n); } }
  void Sanitize() {
    if (!(S.time >= 0) || S.time > 1e10) S.time = 0; S.glint = Fin(S.glint); S.runGlint = Fin(S.runGlint); S.allGlint = Fin(S.allGlint); if (S.wires < 3) S.wires = 3; S.act = Math.Max(1, Math.Min(5, S.act)); S.winds = Math.Max(0, S.winds); S.turns = Math.Max(0, S.turns); S.wiresBought = Math.Max(0, S.wiresBought); if (!S.stats.TryGetValue("fresh", out var fr) || !(fr <= S.totalPlayed) || fr < 0) Fresh();
    if (Catalog.Mode(S.mode) == null) S.mode = "fair"; S.parts.RemoveAll(p => Catalog.Part(p) == null); S.keys.RemoveAll(k => Catalog.Key(k) == null); S.found.RemoveAll(f => Catalog.World(f) == null);
    S.comets.RemoveAll(c => c.path == null || c.path.Length != K.PathPoints * 2 || c.state == CometState.Gone || c.state == CometState.Leaving || (c.state == CometState.Wired && c.teeth < 3) || (c.state == CometState.Flying && !(c.dur > 0)));
    foreach (var c in S.comets) { if (c.id >= S.nextId) S.nextId = c.id + 1; if (c.state == CometState.Wired) c.due = NextDue(c); else c.due = GridOf(c.born + c.dur); }
  }
  void Resume() { // a save made during the ending: a last throw nobody saw to its end can be thrown again
    if (S.finished) { S.lastThrown = S.lastReady = false; return; } if (S.lastThrown) { S.lastThrown = false; S.lastReady = true; } S.comets.RemoveAll(c => c.fate == "last"); if (!S.parts.Contains("oldice") && !S.lastReady) return; if (S.lastReady) { foreach (var c in S.comets) if (c.state == CometState.Wired) { c.state = CometState.Gone; Rested.Add(c); } S.comets.RemoveAll(c => c.state == CometState.Gone || (c.state == CometState.Flying)); } else gather = 0;
  }
  static double Fin(double v) => double.IsNaN(v) || v < 0 ? 0 : v > 1e200 ? 1e200 : v;
  double Rnd() { rng ^= rng << 13; rng ^= rng >> 7; rng ^= rng << 17; return (rng >> 11) * (1.0 / 9007199254740992.0); }
  static long GridOf(double t) => (long)Math.Ceiling(t / K.Grid - 1e-6);
  long NextDue(Comet c) { long g0 = (long)Math.Round(c.phase0 / K.Grid), p = c.teeth * 4, now = Math.Max(gridDone, (long)Math.Floor(S.time / K.Grid)); if (g0 > now) return g0; return g0 + ((now - g0) / p + 1) * p; }

  // ---------------------------------------------------------------- the machine as it stands
  public bool Has(string id) => S.parts.Contains(id) && !S.off.Contains(id);
  public bool HasKey(string id) => S.keys.Contains(id);
  void Rebuild() {
    pPolish1 = Has("polish1"); pPolish2 = Has("polish2"); pPolish3 = Has("polish3"); pMoon = Has("moon"); pTune = Has("tune"); pGems = Has("gems"); pSkip = Has("skip"); pFelt = Has("felt"); pSteel = Has("steel"); pTrip = Has("trip"); pHeavy = Has("heavy"); pTrain = Has("train");
    pPorch2 = Has("porch2"); pLong = Has("long"); pShort = Has("short"); pEight = Has("eight"); pLens = Has("lens"); pAway = Has("away"); pSplit = Has("split"); pChorus = Has("chorus"); pSolo = Has("solo"); pTail = Has("tail"); pBell = Has("bell"); pPair = Has("pair"); pEvery = Has("everyone"); pRings = Has("rings");
    pEcho = Has("echo"); pLamp = Has("lamp"); pGuest = Has("guest"); pArm = Has("arm"); pArm2 = Has("arm2"); keyTempo = HasKey("tempo"); hasTrumpet = Has("trumpet"); hasPatience = Has("patience");
    vmax = Has("sling3") ? 14.25 : Has("sling2") ? 13.75 : Has("sling1") ? 12.7 : 11.3; porch = (Has("porch1") ? 2.7 : 1.7) + (pPorch2 ? .4 : 0); maxFlight = Has("patience") ? 220 : 110; glass = Has("glass3") ? 3 : Has("glass2") ? 2 : Has("glass1") ? 1 : 0; reachAdd = 1.3 + (pHeavy ? .9 : 0);
    mode = Catalog.Mode(S.mode); foundN = S.found.Count;
    Worlds.Clear(); iMoon = iBellows = iHush = iEmber = iMarl = -1;
    foreach (var w in Catalog.Worlds) {
      bool on = w.kind == WorldKind.Sun || w.kind == WorldKind.Home || (w.kind == WorldKind.Lost ? S.act >= 5 || S.found.Contains(w.id) : Has(w.kind == WorldKind.Child ? "moons" : w.id));
      if (!on) continue; int i = Worlds.Count;
      Worlds.Add(new World { id = w.id, name = w.name, kind = w.kind, teeth = w.teeth, orbit = w.orbit, radius = w.radius, mass = w.mass, phase = w.phase, degree = w.degree, voice = w.voice, gift = w.gift, dark = w.kind == WorldKind.Lost && !S.found.Contains(w.id), parent = w.kind == WorldKind.Moon ? 1 : w.kind == WorldKind.Child ? iBellows : -1 });
      if (w.id == "moon") iMoon = i; else if (w.id == "bellows") iBellows = i; else if (w.id == "hush") iHush = i; else if (w.id == "ember") iEmber = i; else if (w.id == "marl") iMarl = i;
    }
    double memory = HasKey("memory") ? 1.5 : 1; cylMul = 1; foreach (var c in S.shelf) cylMul *= 1 + Math.Max(0, c.pay - 1) * memory;
    homeMul = (pPolish1 ? 2 : 1) * (pPolish2 ? 5.0 : 1) * (pPolish3 ? 10.0 : 1) * (pSteel ? 3 : 1) * (pHeavy ? 1.5 : 1) * cylMul * Math.Pow(1.5, foundN) * (S.mode == "morning" ? 1.5 : 1);
    SetupFlight();
    foreach (var c in S.comets) { c.inside = c.fired = 0; c.sweep = null; if (c.state == CometState.Wired) { Tune(c); c.note = NoteOf(c.teeth); } if (pHeavy) c.size = 1; }
    Estimate();
  }
  /// The best in-step world for a loop of so many teeth, or -1.
  public int TuneOf(int teeth, out int p, out int q) {
    int best = -1, bs = 99; p = q = 0;
    for (int i = 2; i < Worlds.Count; i++) { var w = Worlds[i]; if (w.kind == WorldKind.Moon || w.kind == WorldKind.Child || w.dark) continue; int a = teeth, b = (int)w.teeth; while (b != 0) { int r = a % b; a = b; b = r; } int pp = teeth / a, qq = (int)w.teeth / a; if (pp > 4 || qq > 4) continue; if (pp + qq < bs) { bs = pp + qq; best = i; p = pp; q = qq; } }
    return best;
  }
  void Tune(Comet c) { c.tuneWorld = pTune ? TuneOf(c.teeth, out c.tuneP, out c.tuneQ) : -1; }
  static double TuneMul(int p, int q) { int s = p + q; return s <= 2 ? 4 : s == 3 ? 3 : s == 4 ? 2.6 : s == 5 ? 2.3 : 2; }
  public int NoteOf(double teeth) { double h = 1 - Math.Log(Math.Max(3, teeth) / 3) / Math.Log(70); int n = mode.scale.Length; return DegreeNote((int)Math.Round(Math.Max(0, Math.Min(1, h)) * 3.6 * n)); }
  public int DegreeNote(int d) { int n = mode.scale.Length; int m = mode.root + mode.scale[((d % n) + n) % n] + 12 * (int)Math.Floor(d / (double)n); while (m > 96) m -= 12; while (m < 45) m += 12; return m; }
  int WorldNote(World w) => DegreeNote(w.degree >= 0 ? w.degree / 5 * mode.scale.Length + w.degree % 5 : 0);

  // ---------------------------------------------------------------- time
  public void Step(double dt) {
    if (!(dt > 0)) return; if (dt > 3600) dt = 3600; dt *= Tempo; S.played += dt / Tempo; S.totalPlayed += dt / Tempo;
    double end = S.time + dt; if (tick == 0 || Math.Abs(tick * Tick - S.time) > 1) { tick = (long)Math.Floor(S.time / Tick); gridDone = (long)Math.Floor(S.time / K.Grid); }
    while ((tick + 1) * Tick <= end) {
      tick++; S.time = tick * Tick; Passes();
      while (gridDone * K.Grid < S.time + K.Grid * .99) { gridDone++; OnGrid(gridDone); }
      if (S.time >= secAt) { secAt = S.time + 1; Second(); }
    }
    S.time = end;
  }
  void Second() {
    Estimate(); Reveal(true); Guests(); Say("welcome"); if (nextPart != null && MarkDown < 1) Say("sale");
    if (!S.marks.Contains("key" + S.winds) && KeyFill >= 1 && S.act < 5) { S.marks.Add("key" + S.winds); Emit(EvKind.KeyReady, S.time); Say("keyready"); }
    for (int i = S.comets.Count - 1; i >= 0; i--) { var c = S.comets[i]; if (c.state == CometState.Leaving && S.time > c.born + 3) { c.state = CometState.Gone; S.comets.RemoveAt(i); } }
  }
  void Estimate() { double r = 0; foreach (var c in S.comets) if (c.state == CometState.Wired) r += c.lastPay / (c.teeth * K.Tooth); PerSecond = Fin(r) * Tempo; }
  void Emit(EvKind k, double t, int id = 0, int world = -1, int n = 0, int m = 0, int midi = 0, double vel = .7, double amount = 0, V2 pos = default, string key = null) { if (Events.Count < 4096) Events.Add(new Ev { kind = k, t = t, id = id, world = world, n = n, m = m, midi = midi, vel = (float)vel, amount = amount, pos = pos, key = key }); }
  void Pay(double a) { if (double.IsNaN(a) || a <= 0) return; if (a > 1e180) a = 1e180; S.glint = Fin(S.glint + a); S.runGlint = Fin(S.runGlint + a); S.allGlint = Fin(S.allGlint + a); }
  void Stat(string k, double v = 1) { S.stats.TryGetValue(k, out var o); S.stats[k] = o + v; }
  public double Stats(string k) { S.stats.TryGetValue(k, out var o); return o; }
  void Say(string id) { if (S.letters.Contains(id) || Catalog.Letter(id) == null) return; S.letters.Add(id); Emit(EvKind.Milestone, S.time, key: id); }

  // ---------------------------------------------------------------- the grid: homecomings, chords, everyone at once
  readonly List<Comet> homes = new List<Comet>(256), landing = new List<Comet>(32);
  void OnGrid(long g) {
    double t = g * K.Grid;
    if (pEvery && !S.lastReady && S.act >= 5) EveryoneGrid(g, t);
    homes.Clear(); landing.Clear(); var cs = S.comets;
    for (int i = 0; i < cs.Count; i++) { var c = cs[i]; if (c.due > g || c.due < 0) continue; if (c.state == CometState.Flying) landing.Add(c); else if (c.state == CometState.Wired) homes.Add(c); }
    for (int i = 0; i < landing.Count; i++) { var c = landing[i]; if (c.fate == "home") Land(c, g, t); else Lose(c, t); }
    if (homes.Count > 0) Homecoming(homes, g, t, false);
    for (int i = cs.Count - 1; i >= 0; i--) if (cs[i].state == CometState.Gone) cs.RemoveAt(i);
    for (int i = 0; i < cs.Count; i++) { var c = cs[i]; if (c.state == CometState.Flying && c.splitAt > 0 && c.born + c.splitAt <= t) { c.splitAt = 0; if (cs.Count < MaxComets) CrackInTwo(c, t); } }
    if (gather >= 0 && (g & 1) == 0) Gather(g, t);
    if ((g & 3) == 0) { Arms(t); }
  }
  double BasePay(int teeth) => 3 * Math.Pow(teeth / 12.0, 1.5);
  /// A basket heaped higher than twelve still pays more, but slowly: one lucky wire must not be the whole machine.
  static double Heap(double b) => b <= 12 ? b : 12 * (1 + Math.Log(b / 12));
  double CometPay(Comet c, int chord) {
    double b = Heap(c.basket), p = BasePay(c.teeth) * homeMul * (1 + b);
    if (c.brushed) p *= 2; if (c.lensed) p *= (1 + 2 * b) / (1 + b); if (c.tripped) p *= 3; if (c.eighted) p *= 8;
    if (c.tuneWorld >= 0) p *= TuneMul(c.tuneP, c.tuneQ) * (S.mode == "lantern" ? 1.5 : 1);
    if (pLong && c.teeth > 32) p *= 5; if (pShort && c.teeth < 16) p *= 6; if (S.mode == "winter" && c.teeth >= 24) p *= 1.7;
    p *= ChordMul(chord); if (blessUntil > S.time) p *= 2; return Fin(p);
  }
  /// What a throw in the hand would pay each time it comes home, alone and with an empty basket
  public double AimPay(in AimInfo a) { var c = new Comet { teeth = a.teeth }; Tune(c); return CometPay(c, 1); }
  double ChordMul(int n) => n <= 1 ? (pSolo ? 4 : 1) : Math.Pow(Math.Min(n, 60), pChorus ? 1.15 : .6) * (pChorus ? 1.6 : 1) * (S.mode == "harbour" ? 1.5 : 1);
  void Homecoming(List<Comet> hs, long g, double t, bool everyone) {
    int n = hs.Count; double fold = 0; int shown = 0;
    for (int i = 0; i < n; i++) {
      var c = hs[i]; double a = CometPay(c, n); S.stats.TryGetValue("homes", out var h); S.stats["homes"] = h + 1; Pay(a); c.lastPay = Fin(c.lastPay <= 0 ? a : c.lastPay + (a - c.lastPay) * .5); c.homes++; c.lit = t; c.basket = 0; c.brushed = c.lensed = c.tripped = c.eighted = false; c.sweep = null; c.due = g + c.teeth * 4;
      if (shown < 10) { shown++; Emit(EvKind.Home, t, c.id, -1, n, c.tuneWorld >= 0 ? 1 : 0, c.note, Math.Min(1, .5 + .1 * Math.Min(5, n) + (c.tuneWorld >= 0 ? .1 : 0)), a, K.Home); Record(t, c.note, .8, 0); } else fold += a;
      if (h == 0) Say("firsthome");
      if (pBell && ((long)h + 1) % 8 == 0 && !everyone) { double b = a * 7; Pay(b); Emit(EvKind.Bell, t, c.id, -1, 0, 0, DegreeNote(12), .9, b, K.Home); }
    }
    if (fold > 0) for (int i = Events.Count - 1; i >= 0; i--) if (Events[i].kind == EvKind.Home) { var e = Events[i]; e.amount += fold; Events[i] = e; break; }
    if (n > Stats("bestchord")) S.stats["bestchord"] = n;
  }
  public int UsedWires { get { int n = 0; foreach (var c in S.comets) if (c.state == CometState.Wired && c.train == 0) n++; return n; } }
  public double FreeWires => Math.Max(0, S.wires - UsedWires);
  void Land(Comet c, long g, double t) {
    c.note = NoteOf(c.teeth); Tune(c); c.p = K.Home;
    if (!S.lastReady && gather < 0 && FreeWires >= 1 && S.comets.Count < MaxComets + 100) { Settle(c, g, t); return; }
    if (HasKey("swap") && gather < 0) { // Fair Swap: the worst wire makes room for a better loop
      Comet w = null; double wv = 1e300; foreach (var o in S.comets) if (o.state == CometState.Wired && o.train == 0) { double v = Worth(o); if (v < wv) { wv = v; w = o; } }
      if (w != null && Worth(c) > wv * 1.05) { int old = w.id; Drop(w); homes.RemoveAll(x => x.state == CometState.Leaving); Settle(c, g, t); Emit(EvKind.Swap, t, c.id, -1, old, 0, c.note, .6, 0, K.Home); return; }
    }
    double a = CometPay(c, 1); Pay(a); Stat("visits"); if (Stats("visits") == 1) Say("nowire"); Emit(EvKind.Visit, t, c.id, -1, 1, 0, c.note, .6, a, K.Home); Record(t, c.note, .6, 0); Leave(c, t);
  }
  double Worth(Comet c) { double p = BasePay(c.teeth) / c.teeth; if (c.tuneWorld >= 0) p *= TuneMul(c.tuneP, c.tuneQ); if (pLong && c.teeth > 32) p *= 5; if (pShort && c.teeth < 16) p *= 6; return p; }
  void Settle(Comet c, long g, double t) {
    c.state = CometState.Wired; c.phase0 = t; c.lead = c.id; c.train = 0; c.due = g; c.trail.Clear(); homes.Add(c); Stat("settled"); if (c.teeth > Stats("longest")) S.stats["longest"] = c.teeth;
    Emit(EvKind.Settle, t, c.id, -1, c.teeth, c.tuneWorld, c.note, .8, 0, K.Home); Train(c, g, t);
  }
  void Train(Comet c, long g, double t) { if (pTrain) for (int k = 1; k < 3 && S.comets.Count < MaxComets + 100; k++) { long off = (long)Math.Round(c.teeth * 4 * k / 3.0); S.comets.Add(new Comet { id = S.nextId++, state = CometState.Wired, size = c.size, byArm = c.byArm, born = t, teeth = c.teeth, phase0 = t + off * K.Grid, path = c.path, note = c.note, tuneWorld = c.tuneWorld, tuneP = c.tuneP, tuneQ = c.tuneQ, train = k, lead = c.id, due = g + off + c.teeth * 4, lastPay = CometPay(c, 1), angle = c.angle, power = c.power }); } }
  void Leave(Comet c, double t) { var p = c.state == CometState.Wired ? CometPos(c, t) : K.Home; c.v = c.state == CometState.Wired ? CometVel(c, t) : PathVel(c, 0, c.dur); c.p = p; c.born = t; c.state = CometState.Leaving; }
  void Drop(Comet lead) { foreach (var o in S.comets) if (o.state == CometState.Wired && o.lead == lead.lead) Leave(o, S.time); }
  public void LetGo(int id) {
    if (gather >= 0) return; Comet c = null; foreach (var o in S.comets) if (o.id == id) c = o; if (c == null || c.state != CometState.Wired) return;
    double a = c.lastPay * 2; Pay(a); var p = CometPos(c, S.time); foreach (var o in S.comets) if (o.lead == c.lead && o.train == 0) c = o; Drop(c); Stat("letgo"); Emit(EvKind.Visit, GridOf(S.time) * K.Grid, c.id, -1, 1, 0, c.note, .5, a, p); Estimate();
  }
  void Lose(Comet c, double t) {
    string kind = c.fate; if (kind == "world") kind = c.fateWorld >= 0 && c.fateWorld < Worlds.Count ? Worlds[c.fateWorld].kind == WorldKind.Child ? "child" : Worlds[c.fateWorld].id : "away";
    Story st = null; int k = 0; foreach (var s in Catalog.Stories) if (s.id.StartsWith(kind, StringComparison.Ordinal)) { k++; if (st == null && !S.stories.Contains(s.id)) st = s; }
    bool fresh = st != null; if (st == null) { int pick = (int)(Rnd() * k); foreach (var s in Catalog.Stories) if (s.id.StartsWith(kind, StringComparison.Ordinal) && pick-- == 0) st = s; }
    double a = fresh ? Math.Max(4 * homeMul, PerSecond * 12) : 0; if (HasKey("stories")) a = fresh ? a * 10 : PerSecond * 3; if (fresh && st != null) S.stories.Add(st.id);
    Pay(a); Stat("lost"); Emit(EvKind.Lost, t, c.id, c.fateWorld, fresh ? 1 : 0, 0, DegreeNote(1), .6, a, c.fate == "sun" ? CometPos(c, t) * .95 : CometPos(c, t), st != null ? st.id : "away1"); if (Stats("lost") == 1) Say("firstlost"); c.state = CometState.Gone;
  }
  // Everyone at Once: for the last sixteen teeth before the bell every comet is geared up so that all of them arrive together
  const long EveryG = 256, WarpG = 64; double everyT = -1;
  void EveryoneGrid(long g, double t) {
    long r = g % EveryG;
    if (r == EveryG - WarpG) { everyT = t + WarpG * K.Grid; foreach (var c in S.comets) if (c.state == CometState.Wired) { c.warpA = Phase(c, t); c.warpB = Math.Floor(c.warpA + Math.Max(.35, WarpG / (c.teeth * 4.0))) + 1; if (c.warpA < 0) c.warpB = Math.Max(0, c.warpB); c.wrap = true; c.due = -1; } }
    else if (r == 0 && everyT > 0) {
      everyT = -1; homes.Clear(); foreach (var c in S.comets) if (c.wrap) { if (c.state == CometState.Wired) homes.Add(c); else c.wrap = false; } if (homes.Count == 0) return;
      foreach (var c in homes) { c.wrap = false; long off = c.train * (long)Math.Round(c.teeth * 4 / 3.0); c.phase0 = t + off * K.Grid; }
      double before = S.glint; Emit(EvKind.Everyone, t, 0, -1, homes.Count, 0, DegreeNote(0), 1, 0, K.Home); int at = Events.Count - 1; Homecoming(homes, g, t, true);
      foreach (var c in homes) c.due = g + (long)Math.Round((c.phase0 - t) / K.Grid) + c.teeth * 4; if (at >= 0 && at < Events.Count) { var e = Events[at]; e.amount = S.glint - before; Events[at] = e; } Stat("everyone");
    }
  }
  public double EveryoneIn => pEvery && S.act >= 5 ? (EveryG - (gridDone % EveryG)) * K.Grid : -1;

  // ---------------------------------------------------------------- passes, every tick
  static readonly int TailN = 160; readonly int[] tailId = new int[TailN * TailN]; readonly float[] tailT = new float[TailN * TailN]; double tailPot; long tailG = -1;
  void Passes() {
    double t = S.time; var cs = S.comets; int nw = Worlds.Count; if (cs.Count == 0) return;
    if (posAt.Length < nw) { posAt = new V2[nw + 8]; velAt = new V2[nw + 8]; } for (int i = 2; i < nw; i++) posAt[i] = WorldPos(i, t);
    double home = porch + 1, g = GridOf(t) * K.Grid; if (g <= t - 1e-9) g += K.Grid; bool dark = S.act >= 5 && foundN < 7;
    for (int k = 0; k < cs.Count; k++) {
      var c = cs[k]; if (c.state != CometState.Wired && c.state != CometState.Flying) continue; if (c.state == CometState.Wired && c.phase0 > t && !c.wrap) continue;
      V2 p = CometPos(c, t); double dx, dy; c.p = p; if (c.state == CometState.Flying) { c.flown = t - c.born; c.left = true; if ((tick & 1) == 0) { if (c.trail.Count > 180) c.trail.RemoveRange(0, 60); c.trail.Add(p); } }
      for (int i = 2; i < nw; i++) {
        dx = p.x - posAt[i].x; dy = p.y - posAt[i].y; double d2 = dx * dx + dy * dy, re = reach[i]; uint bit = 1u << i;
        if (d2 > re * re) { if ((c.inside & bit) != 0) { if ((c.fired & bit) == 0) Pass(c, i, re, p, g, t); c.inside &= ~bit; c.fired &= ~bit; } continue; }
        c.inside |= bit; if ((c.fired & bit) != 0) continue; V2 q = CometPos(c, t + .008), wq = WorldPos(i, t + .008); double ex = q.x - wq.x, ey = q.y - wq.y;
        if (ex * ex + ey * ey >= d2) { c.fired |= bit; Pass(c, i, Math.Sqrt(d2), p, g, t); }
      }
      if (pTrip || pEight) { if (iBellows >= 0) Sweep(c, iBellows, 0, p, 8, g, t); if (iHush >= 0) Sweep(c, iHush, 1, p, 7, g, t); if (iEmber >= 0) Sweep(c, iEmber, 2, p, 9, g, t); }
      if (pLens && !c.lensed && p.y > 0 && InLens(p)) { c.lensed = true; }
      if (pAway && c.coolAway < t) { dx = p.x - AwayPos.x; dy = p.y - AwayPos.y; if (dx * dx + dy * dy < 12.25) { c.coolAway = t + 1.5; double a = CometPay(c, 1) * .6; Pay(a); Emit(EvKind.Home, g, c.id, -1, 1, c.tuneWorld >= 0 ? 1 : 0, c.note, .55, a, AwayPos, "away"); Record(g, c.note, .5, 0); } }
      if (pTail) { int cx = (int)(p.x + TailN / 2), cy = (int)(p.y + TailN / 2); if (cx >= 0 && cy >= 0 && cx < TailN && cy < TailN) { int cell = cy * TailN + cx; if (cell != c.cell) { c.cell = cell; dx = p.x; dy = p.y + K.HomeR; if (tailId[cell] != 0 && tailId[cell] != c.lead && t - tailT[cell] < 1.4 && t - tailT[cell] > .05 && c.coolTail < t && dx * dx + dy * dy > 9) { c.coolTail = t + 1; double a = BasePay(Math.Max(3, c.teeth)) * homeMul * .12; tailPot += a; if (tailG != (long)(g / K.Grid)) { tailG = (long)(g / K.Grid); Pay(tailPot); Emit(EvKind.Tail, g, c.id, -1, 0, 0, DegreeNote(17), .25, tailPot, p); tailPot = 0; } } } tailId[cell] = c.lead == 0 ? c.id : c.lead; tailT[cell] = (float)t; } }
      if (guestOn) { dx = p.x - guestP.x; dy = p.y - guestP.y; double gr = guest.radius + (pHeavy ? .8 : 0); if (dx * dx + dy * dy < gr * gr) CatchGuest(c, g); }
    }
    if (guestOn) guestP = GuestAt(t);
  }
  V2[] posAt = new V2[24], velAt = new V2[24];
  public static readonly V2 AwayPos = new V2(0, 22), LensPos = new V2(-11, 9);
  static bool InLens(V2 p) { double l = LensPos.Len, s = (p.x * LensPos.x + p.y * LensPos.y) / l, d = Math.Abs(p.x * LensPos.y - p.y * LensPos.x) / l; return s > l && s < l + 22 && d < 2.6 * (1 - .5 * (s - l) / 22) + .3; }
  void Sweep(Comet c, int wi, int k, V2 p, double r, double g, double t) {
    double dx = p.x - posAt[wi].x, dy = p.y - posAt[wi].y; if (dx * dx + dy * dy > r * r) { if (c.sweep != null) c.sweep[k * 2] = 0; return; }
    double a = Math.Atan2(dy, dx); if (c.sweep == null) c.sweep = new double[6]; double prev = c.sweep[k * 2 + 1]; c.sweep[k * 2 + 1] = a; if (c.sweep[k * 2] == 0) { c.sweep[k * 2] = 1e-6; return; }
    double d = a - prev; if (d > Math.PI) d -= 2 * Math.PI; else if (d < -Math.PI) d += 2 * Math.PI; c.sweep[k * 2] += d; if (Math.Abs(c.sweep[k * 2]) < 2.6) return;
    if (k == 2) { if (pEight && !c.eighted) { c.eighted = true; Emit(EvKind.Eight, g, c.id, wi, 0, 0, c.note + 12 <= 96 ? c.note + 12 : c.note, .9, 0, p); Stat("eights"); } }
    else if (pTrip && !c.tripped) { c.tripped = true; Emit(EvKind.RoundTrip, g, c.id, wi, 0, 0, WorldNote(Worlds[wi]), .8, 0, p); Stat("trips"); }
  }
  void Pass(Comet c, int i, double d, V2 p, double g, double t) {
    var w = Worlds[i]; bool tuned = c.tuneWorld == i; int note = WorldNote(w); double near = Math.Max(0, Math.Min(1, 1 - (d - w.radius) / Math.Max(.1, reach[i] - w.radius)));
    if (w.dark) { // your own throw counts once for each world it passes; comets on wires and the arms find things too, but only now and then
      if (!Sings(i) || near < .15) return; if (c.state == CometState.Wired || c.byArm) { if (near < .5 || t < deafUntil) return; deafUntil = t + 70; } else { int key = (int)Math.Round(c.born * 64) * 16 + i; foreach (var q in heard) if (q == key) return; heard[heardN++ & 63] = key; }
      Ping(c, i, near, p, g); return; }
    Stat("passes"); double gift = w.gift * (S.mode == "fair" ? 1.5 : 1) * (tuned ? 2 : 1);
    if (w.kind == WorldKind.Moon) c.brushed = true; if (i == iHush) c.basket = c.basket * 2 + gift; else c.basket += gift; if (!(c.basket <= 1e6)) c.basket = 1e6;
    double a = gift; if (pFelt) { a = gift * BasePay(Math.Max(3, c.teeth)) * homeMul * 8; Pay(a); } Flash(i);
    long gi = (long)Math.Round(g / K.Grid); var f = flash[i]; // however many comets, a world sounds once a tick: the others swell that note
    if (f.g == gi) { if (f.at < Events.Count && Events[f.at].kind == EvKind.Pass && Events[f.at].world == i) { var e = Events[f.at]; e.amount += a; e.vel = Math.Min(1, e.vel + .06f); if (tuned) e.n = 1; Events[f.at] = e; } }
    else { f.g = gi; f.at = Events.Count; flash[i] = f; Emit(EvKind.Pass, g, c.id, i, tuned ? 1 : 0, 0, note, .25 + .35 * near + (tuned ? .15 : 0), a, posAt[i]); Record(g, note, .4 + .2 * near, VoiceIx(w.voice)); }
    if (pGems && near > .45) { double gem = BasePay(Math.Max(3, c.teeth)) * homeMul * .8 * (1 + gift); Pay(gem); gemPot += gem; if (gemG != gi) { gemG = gi; Emit(EvKind.Gems, g, c.id, i, 3, 0, DegreeNote(18), .4, gemPot, p); gemPot = 0; } }
    if (i == iBellows && pRings && d < w.radius * 2.1) { double q = BasePay(Math.Max(3, c.teeth)) * homeMul * .5; Pay(q * 6); ringPot += q; if (gi >= ringG) { ringG = gi + 10; for (int s = 0; s < 6; s++) { int m = DegreeNote(4 + s * (mode.scale.Length > 5 ? 2 : 1)); Emit(EvKind.Ring, g + s * K.Grid, c.id, i, s, 6, m, .45 + .05 * s, ringPot, p); Record(g + s * K.Grid, m, .5, 4); } ringPot = 0; } }
  }
  struct Fl { public long g; public int at; } Fl[] flash = new Fl[24]; double gemPot, ringPot; long gemG, ringG; void Flash(int i) { if (i >= flash.Length) Array.Resize(ref flash, i + 8); }
  static int VoiceIx(string v) => v == "glass" ? 1 : v == "kalimba" ? 2 : v == "bell" ? 3 : v == "harp" ? 4 : v == "bowl" ? 5 : v == "choir" ? 6 : v == "musicbox" ? 7 : 0;

  // ---------------------------------------------------------------- the dark
  double deafUntil; readonly int[] heard = new int[64]; int heardN;
  public int LostNeed(string id) => id == "lost_1" ? 3 : id == "lost_2" ? 4 : id == "lost_7" ? 6 : 5;
  /// The two nearest lost worlds can be heard from the start. The Ear Trumpet brings in a third, Echo two more, the Lamp the sixth and Patience the last.
  public int Audible => 2 + (hasTrumpet ? 1 : 0) + (pEcho ? 2 : 0) + (pLamp ? 1 : 0) + (hasPatience ? 1 : 0);
  public bool Sings(int i) { if (i < 0 || i >= Worlds.Count || !Worlds[i].dark) return false; int n = 0; for (int k = 0; k < i; k++) if (Worlds[k].kind == WorldKind.Lost) n++; return n < Audible; }
  public int LostPings(string id) { S.pings.TryGetValue(id, out var n); return n; }
  void Ping(Comet c, int i, double near, V2 p, double g) {
    var w = Worlds[i]; int need = LostNeed(w.id), n = Math.Min(need, LostPings(w.id) + (pLamp ? 2 : 1)); S.pings[w.id] = n; double a = Math.Max(PerSecond * 2, 1); Pay(a);
    Emit(EvKind.Ping, g, c.id, i, n, need, WorldNote(w), .4 + .6 * near, a, p); if (n >= need) Find(i, g);
  }
  void Find(int i, double g) { var w = Worlds[i]; if (!w.dark) return; w.dark = false; S.found.Add(w.id); foundN = S.found.Count; double a = PerSecond * 30; Pay(a); Emit(EvKind.Found, g, 0, i, foundN, 7, WorldNote(w), 1, a, WorldPos(i, S.time), w.id); if (foundN == 1) Say("found1"); Say(w.id); Rebuild(); }

  // ---------------------------------------------------------------- visitors
  GuestInfo guest; bool guestOn; V2 guestP; double guestNext = -1; double blessUntil = -1;
  public GuestInfo? Guest { get { if (!guestOn) return null; var g = guest; g.pos = GuestAt(S.time); return g; } }
  V2 GuestAt(double t) => guest.pos + guest.vel * (t - guest.t0);
  void Guests() {
    if (!pGuest) return; double wait = (70 + 60 * Rnd()) * (HasKey("open") ? .5 : 1) * (S.mode == "road" ? .6 : 1); if (guestNext < 0) guestNext = S.time + 12;
    if (guestOn) { if (S.time > guest.t1) { guestOn = false; Emit(EvKind.GuestGone, S.time, pos: GuestAt(S.time), key: guest.id); guestNext = S.time + wait; } return; }
    if (S.time < guestNext || Catalog.Guests.Count == 0) return;
    int start = (int)(Rnd() * Catalog.Guests.Count); string id = null; for (int k = 0; k < Catalog.Guests.Count; k++) { var q = Catalog.Guests[(start + k) % Catalog.Guests.Count].id; if (id == null || (!S.guests.Contains(q) && S.guests.Contains(id))) id = q; }
    double R = S.act <= 2 ? 19 : S.act == 3 ? 30 : 36, y = 4 + Rnd() * R * .3, life = 26, a = (Rnd() - .5) * .7; if (Rnd() < .5) y = -y * .6; double dir = Rnd() < .5 ? 1 : -1; var from = new V2(-dir * R, y); var vel = new V2(dir * Math.Cos(a), Math.Sin(a) * -Math.Sign(y)) * (2 * R / life);
    guest = new GuestInfo { id = id, pos = from, vel = vel, radius = 2.4, t0 = S.time, t1 = S.time + life }; guestP = from; guestOn = true; Emit(EvKind.GuestIn, S.time, pos: from, key: id, midi: DegreeNote(9)); Say("guest");
  }
  void CatchGuest(Comet c, double g) { guestOn = false; if (!S.guests.Contains(guest.id)) S.guests.Add(guest.id); double a = (PerSecond * 45 + 20 * homeMul) * (S.mode == "road" ? 1.5 : 1); Pay(a); Stat("caught"); Emit(EvKind.GuestCaught, g, c.id, -1, S.guests.Count, 12, DegreeNote(14), .9, a, guestP, guest.id); guestNext = S.time + (70 + 60 * Rnd()) * (HasKey("open") ? .5 : 1) * (S.mode == "road" ? .6 : 1); }

  // ---------------------------------------------------------------- throwing
  double readyAt; double lastAngle = 0.6, lastPower = .8; bool haveLast; double armAt, arm2At; const double Reload = .55;
  public double ThrowReady => Math.Max(0, Math.Min(1, 1 - (readyAt - S.time) / Reload));
  public int Flying { get { int n = 0; foreach (var c in S.comets) if (c.state == CometState.Flying) n++; return n; } }
  public int Throw(double angle, double power) {
    if (S.lastThrown || gather >= 0 || ThrowReady < 1 || double.IsNaN(angle) || double.IsNaN(power)) return 0; readyAt = S.time + Reload * Tempo; power = Math.Max(0, Math.Min(1, power));
    if (S.lastReady) return LastThrow(angle);
    lastAngle = angle; lastPower = power; haveLast = true; Stat("throws"); return Launch(angle, power, false, true);
  }
  int Launch(double angle, double power, bool arm, bool twin) {
    if (S.comets.Count >= MaxComets + (arm ? 0 : 100) || Flying >= (arm ? 48 : 100)) return 0; Help(ref angle, power); int n = twin && pPair ? 2 : 1; var c = Spawn(angle, power, arm); if (c == null) return 0;
    Emit(EvKind.Throw, S.time, c.id, -1, n, 0, 0, .4 + .6 * power, 0, K.Home); if (n == 2) Spawn(Math.PI - angle, power, arm); return c.id;
  }
  void Arms(double t) {
    if (S.lastReady || gather >= 0 || S.lastThrown) return;
    if (pArm && haveLast && t >= armAt && t > readyAt + 3) { armAt = t + 11; Launch(lastAngle, lastPower, true, false); }
    if (pArm2 && t >= arm2At && FreeWires > Flying) { arm2At = t + (FreeWires > 12 ? 1.25 : FreeWires > 4 ? 2 : 4); int[] good = pLong || S.act >= 4 ? GoodLong : GoodMid; int want = good[(int)(Rnd() * good.Length)]; if (BestAim(want, out var a, out var p)) Launch(a, p, true, false); }
  }
  static readonly int[] GoodMid = { 18, 24, 27, 36, 36, 12, 48 }, GoodLong = { 36, 36, 48, 54, 60, 72, 72, 45, 40 };

  // ---------------------------------------------------------------- the drawer
  public PartState State(string id) { var p = Catalog.Part(id); if (p == null) return PartState.Hidden; if (S.parts.Contains(id)) return PartState.Owned; if (p.tray > S.act) return PartState.Hidden; return S.seen.Contains(id) ? PartState.Priced : PartState.Shape; }
  /// Nothing new for four minutes (a little more in the Dark, where there is listening to do): the next part is marked down every quarter of a minute, to a quarter of its price after one minute, faster after that, until somebody takes it. Nobody waits for ever.
  public double MarkDown { get { double w = S.totalPlayed - Stats("fresh") - (S.act >= 5 && foundN < 7 ? 300 : 240); if (!(w >= 15)) return 1; double x = Math.Floor(w / 15) * .25; return Math.Max(.001, Math.Pow(.5, x * (.8 + 1.2 * x))); } }
  string nextPart; public string NextPart => nextPart; void Fresh() { S.stats["fresh"] = S.totalPlayed; }
  public double Cost(string id) { var p = Catalog.Part(id); return p == null ? 0 : nextPart != null && (id == nextPart || p.pair == nextPart) ? Math.Ceiling(p.cost * MarkDown) : p.cost; }
  bool Needs(Part p) { if (p.needs != null) foreach (var n in p.needs) if (!S.parts.Contains(n)) return false; return p.id != "oldice" || foundN >= 7; }
  void Reveal(bool say) { // the three cheapest parts whose needs are met have a price on them; the rest are shapes in the felt
    int open = 0; foreach (var p in Catalog.Parts) if (p.tray <= S.act && S.seen.Contains(p.id) && !S.parts.Contains(p.id) && !SecondHalf(p)) open++;
    while (open < 3) { Part best = null; foreach (var p in Catalog.Parts) if (p.tray <= S.act && !S.seen.Contains(p.id) && !S.parts.Contains(p.id) && !SecondHalf(p) && Needs(p) && (best == null || p.cost < best.cost)) best = p; if (best == null) break; S.seen.Add(best.id); if (best.pair != null) S.seen.Add(best.pair); open++; if (say) Emit(EvKind.NewPart, S.time, key: best.id); }
    Part low = null; foreach (var p in Catalog.Parts) if (p.tray <= S.act && S.seen.Contains(p.id) && !S.parts.Contains(p.id) && !SecondHalf(p) && Needs(p) && (low == null || p.cost < low.cost)) low = p; nextPart = low?.id;
  }
  static bool SecondHalf(Part p) => p.id == "steel" || p.id == "short" || p.id == "solo";
  public bool Buy(string id) {
    var p = Catalog.Part(id); if (p == null || State(id) != PartState.Priced || !Needs(p) || S.glint < Cost(id)) return false; S.glint = Fin(S.glint - Cost(id)); Fresh(); S.parts.Add(id); if (p.pair != null) { if (!S.parts.Contains(p.pair)) S.parts.Add(p.pair); if (!S.off.Contains(p.pair)) S.off.Add(p.pair); S.off.Remove(id); }
    Rebuild(); Reveal(true); Emit(EvKind.Buy, S.time, key: id); Say(id); if (id == "oldice") { gather = 0; Say("gather"); } return true;
  }
  public void Use(string id) { var p = Catalog.Part(id); if (p == null || p.pair == null || !S.parts.Contains(id)) return; S.off.Remove(id); if (!S.off.Contains(p.pair)) S.off.Add(p.pair); Rebuild(); }
  public int WireCap => pTrain ? 132 : 300; // three comets to a wire: more would not fit on the table
  public double WireCost => S.wires >= WireCap ? double.PositiveInfinity : Math.Floor(Catalog.WireBase * Math.Pow(Catalog.WireGrowth, S.wiresBought));
  public bool BuyWire() { double c = WireCost; if (S.glint < c || S.wires >= WireCap) return false; S.glint -= c; S.wires++; S.wiresBought++; Emit(EvKind.Wire, S.time, n: S.wires); return true; }

  // ---------------------------------------------------------------- winding
  public double KeyTarget => BaseKey * (nextPart == null && (S.act < 5 || S.finished) ? MarkDown : 1);
  double BaseKey => S.winds < Catalog.KeyTargets.Length ? Catalog.KeyTargets[S.winds] : Catalog.KeyTargets[Catalog.KeyTargets.Length - 1] * Math.Pow(40, S.winds - Catalog.KeyTargets.Length + 1);
  public double KeyFill => S.act >= 5 && !S.finished ? 0 : Math.Min(1, S.runGlint / KeyTarget);
  public bool CanWind => KeyFill >= 1 && gather < 0 && !(S.lastReady && !S.finished);
  public int TurnsIfWound => KeyFill < 1 ? 0 : 3 + S.winds + Math.Min(3, (int)Math.Floor(Math.Log(Math.Max(1, S.runGlint / BaseKey)) / Math.Log(3)));
  public int KeyCost(string id) { var k = Catalog.Key(id); return k == null ? 0 : k.cost; }
  public bool BuyKey(string id) { var k = Catalog.Key(id); if (k == null || S.keys.Contains(id) || S.turns < k.cost) return false; if (k.needs != null) foreach (var n in k.needs) if (!S.keys.Contains(n)) return false; S.turns -= k.cost; S.keys.Add(id); if (id == "wire1") S.wires += 2; if (id == "wire2") S.wires += 4; Rebuild(); return true; }
  public List<Mode> ModesOpen { get { var l = new List<Mode>(); foreach (var m in Catalog.Modes) if (S.winds + 1 >= m.fromWind) l.Add(m); return l; } }
  struct Rec { public double t; public int midi; public float vel; public int voice; } readonly Rec[] rec = new Rec[1024]; int recN;
  void Record(double t, int midi, double vel, int voice) { rec[recN++ & 1023] = new Rec { t = t, midi = midi, vel = (float)vel, voice = voice }; }
  public Cylinder PreviewCylinder() {
    var c = new Cylinder { wind = S.winds, act = S.act, mode = S.mode }; double end = GridOf(S.time) * K.Grid, start = end - K.Loop * K.Tooth; var seen = new HashSet<int>(); int lo = Math.Max(0, recN - 1024);
    for (int i = lo; i < recN && c.pins.Count < 360; i++) { var r = rec[i & 1023]; if (r.t < start || r.t >= end) continue; int g = (int)Math.Round((r.t - start) / K.Grid); if (seen.Add(g * 128 + r.midi)) c.pins.Add(new PinNote { t = (float)(g * .25), midi = r.midi, vel = r.vel, voice = r.voice }); }
    if (c.pins.Count < 12) foreach (var o in S.comets) if (o.state == CometState.Wired) { long g0 = GridOf(start), d = (long)Math.Round(o.phase0 / K.Grid) - g0, per = o.teeth * 4; d = ((d % per) + per) % per; for (; d < K.Loop * 4 && c.pins.Count < 200; d += per) if (seen.Add((int)d * 128 + o.note)) c.pins.Add(new PinNote { t = d * .25f, midi = o.note, vel = .7f, voice = 0 }); }
    c.pins.Sort((a, b) => a.t != b.t ? a.t.CompareTo(b.t) : a.midi.CompareTo(b.midi)); var best = new List<Comet>(); foreach (var o in S.comets) if (o.state == CometState.Wired && o.train == 0) best.Add(o); c.comets = best.Count; best.Sort((a, b) => { int k = (b.lastPay / b.teeth).CompareTo(a.lastPay / a.teeth); return k != 0 ? k : a.id.CompareTo(b.id); });
    for (int i = 0; i < best.Count && i < 10; i++) { var b = best[i]; c.best.Add(new Comet { id = b.id, state = CometState.Wired, teeth = b.teeth, path = b.path, note = b.note, size = b.size, angle = b.angle, power = b.power, lead = b.id }); }
    c.pay = Math.Round(2 + Math.Min(1, c.pins.Count / 200.0) * .5 + Math.Min(.5, c.comets * .02), 2); return c;
  }
  public void Wind(string modeId) {
    if (!CanWind) return; int t = TurnsIfWound; var cyl = PreviewCylinder(); S.shelf.Add(cyl); if (S.shelf.Count > 12) S.shelf.RemoveAt(7); S.turns += t; S.allTurns += t; S.winds++; int act = S.winds >= 7 ? 5 : S.winds >= 5 ? 4 : S.winds >= 3 ? 3 : S.winds >= 1 ? 2 : 1; bool up = act > S.act; S.act = Math.Max(S.act, act);
    var m = Catalog.Mode(modeId); S.mode = m != null && S.winds >= m.fromWind ? modeId : "fair"; S.comets.Clear(); S.glint = 0; S.runGlint = 0; S.wiresBought = 0; S.wires = 3 + (HasKey("wire1") ? 2 : 0) + (HasKey("wire2") ? 4 : 0); S.played = 0; Fresh(); guestOn = false; everyT = -1; recN = 0; Array.Clear(tailId, 0, tailId.Length); tailG = gemG = ringG = -1; Rebuild();
    int again = HasKey("again3") ? 10 : HasKey("again2") ? 5 : HasKey("again") ? 2 : 0; S.wires += 0; long g = GridOf(S.time) + 4; gridDone = Math.Min(gridDone, g - 1);
    for (int i = 0; i < again && i < cyl.best.Count; i++) { var b = cyl.best[i]; if (UsedWires >= S.wires) S.wires++; var c = new Comet { id = S.nextId++, state = CometState.Wired, teeth = b.teeth, path = b.path, size = pHeavy ? 1 : 0, phase0 = (g + i * 2) * K.Grid, due = g + i * 2, angle = b.angle, power = b.power, born = S.time }; c.lead = c.id; c.note = NoteOf(c.teeth); Tune(c); c.lastPay = CometPay(c, 1); S.comets.Add(c); Train(c, g + i * 2, (g + i * 2) * K.Grid); }
    Emit(EvKind.Wound, S.time, 0, -1, S.winds, S.act); if (up) { Emit(EvKind.Act, S.time, m: S.act); Say("act" + S.act); } else Say("wind" + S.winds); Reveal(true); Estimate();
  }

  // ---------------------------------------------------------------- time away
  AwayReport away;
  public AwayReport Away(double seconds) {
    var r = new AwayReport { choices = new[] { "Everything in the jar", "Half the jar, and ten minutes of double homecomings", "Half the jar, and a visitor who waited" } }; if (double.IsNaN(seconds) || seconds < 0) seconds = 0; if (seconds > 1e9) seconds = 1e9;
    r.seconds = seconds; r.credited = Math.Min(seconds, (HasKey("night") ? 48 : 12) * 3600.0); foreach (var c in S.comets) if (c.state == CometState.Wired) { long n = (long)(r.credited / (c.teeth * K.Tooth)); r.homes += n; }
    r.glint = Fin(PerSecond * r.credited); r.line = r.homes == 0 ? "Nothing was going round. It was very quiet." : r.homes == 1 ? "One comet came home. It did not mind." : Fmt.Num(r.homes) + " homecomings. Nobody saw them, but they counted.";
    if (r.credited > 3600 && S.act >= 5 && foundN < 7) { int k = (int)(r.credited / 7200) + 1; for (int i = 2; i < Worlds.Count && k > 0; i++) if (Sings(i)) { S.pings[Worlds[i].id] = Math.Min(LostNeed(Worlds[i].id) - 1, LostPings(Worlds[i].id) + 2); k--; } }
    if (seconds < 90) Pay(r.glint); else { if (away != null) { r.glint += away.glint; r.homes += away.homes; r.seconds += away.seconds; r.credited += away.credited; } away = r; S.stats["awaydue"] = r.glint; } // a glance at another tab: no ceremony. Otherwise it is kept until somebody chooses, even if the window is closed first
    return r;
  }
  public void TakeAwayGift(int choice) { if (away == null) return; double g = away.glint; away = null; S.stats.Remove("awaydue"); if (choice == 1) { g *= .5; blessUntil = S.time + 600; } else if (choice == 2) { g *= .5; if (pGuest) guestNext = S.time + 2; } Pay(g); Stat("away"); }

  // ---------------------------------------------------------------- the end
  int gather = -1; // Old Ice fitted: every comet comes home, one after another, and gives it its light
  public bool Gathering => gather >= 0; public readonly List<Comet> Rested = new List<Comet>();
  void Gather(long g, double t) {
    Comet next = null; double bd = 1e300; foreach (var c in S.comets) if (c.state == CometState.Wired) { double ph = Phase(c, t); double left = (1 - (ph - Math.Floor(ph))) * c.teeth; if (left < bd) { bd = left; next = c; } }
    if (next == null) { bool any = false; foreach (var c in S.comets) if (c.state == CometState.Flying) any = true; if (any) return; gather = -1; S.lastReady = true; Emit(EvKind.LastReady, t, pos: K.Home); Say("last"); return; }
    gather++; next.state = CometState.Gone; Rested.Add(next); S.comets.Remove(next); Emit(EvKind.Home, t, next.id, -1, 1, 1, next.note, .8, next.lastPay, K.Home, "light"); Record(t, next.note, .8, 0);
  }
  int LastThrow(double angle) {
    double s = Math.Sin(angle), c = Math.Cos(angle); if (s > .8 && Math.Abs(c) < .62) angle = c >= 0 ? .92 : Math.PI - .92; if (s < -.2) angle = c >= 0 ? .15 : Math.PI - .15;
    var k = new Comet { id = S.nextId++, state = CometState.Flying, size = 2, born = S.time, angle = angle, power = 1, fate = "last" }; V2 p = K.Home, v = V2.Polar(angle, 17.5); k.dur = 3600; k.path = new float[K.PathPoints * 2]; for (int i = 0; i < K.PathPoints; i++) { k.path[i * 2] = (float)p.x; k.path[i * 2 + 1] = (float)p.y; for (int j = 0; j < 40; j++) { double r = p.Len, h = LastDur / K.PathPoints / 40; v = v - p * (K.GM / (r * r * r) * h); p = p + v * h; } }
    k.lead = k.id; k.due = long.MaxValue; S.comets.Add(k); S.lastReady = false; S.lastThrown = true; S.lastThrownAt = S.time; Emit(EvKind.LastThrow, S.time, k.id, -1, 0, 0, 0, 1, 0, K.Home); Emit(EvKind.Throw, S.time, k.id, -1, 1, 0, 0, 1, 0, K.Home); return k.id;
  }
  public const double LastDur = 90;
  /// Call when the credits are over: the comets go back on their wires and the machine is yours. Endless from here.
  public void Ending() {
    if (S.finished) return; S.finished = true; S.lastReady = false; S.lastThrown = true; gather = -1; S.comets.RemoveAll(c => c.fate == "last"); long g = GridOf(S.time) + 8, k = 0;
    foreach (var c in Rested) { c.state = CometState.Wired; c.wrap = false; c.phase0 = (g + k) * K.Grid; c.due = g + k; k++; S.comets.Add(c); } Rested.Clear(); S.lastThrown = false; Rebuild(); Emit(EvKind.Milestone, S.time, key: "endless");
  }
}
}
