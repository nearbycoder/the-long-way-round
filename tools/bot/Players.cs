using System; using System.Collections.Generic; using System.Linq; using System.Text; using LongWay.Core;

/// Plays the whole game through the public doors. Careful aims and saves up, Sloppy throws anywhere and buys anything, Idle looks in four times a day.
sealed class Player {
  public string Kind; public Sim s; public readonly List<(double t, string what)> Log = new List<(double, string)>(); public double T, Days, LongGap; public string GapAt = ""; double lastNew; public bool Done; public string Fail; Random r; public List<string> RunNotes = new List<string>();
  public Dictionary<string, double> Plan; public double PlanScale = 1; double nextThrow, windAt, gapGoal; public double[] ActAt = new double[7]; double run30; double windT = -1; int maxWires, maxComets; public int MaxWires => maxWires; public int MaxComets => maxComets; public double FirstHome = -1, FirstBuy = -1; public double FoundTime;
  public Player(string kind, ulong seed) { Kind = kind; s = Sim.New(seed); r = new Random((int)seed); ActAt[1] = 1e-9; }
  bool Careful => Kind == "careful"; bool Sloppy => Kind == "sloppy"; bool Idle => Kind == "idle";
  void Note(string w, bool big) { Log.Add((T, w)); if (!big) return; double g = T - lastNew; if (g > LongGap && !Idle) { LongGap = g; GapAt = w; } lastNew = T; }
  void Step(double dt) { s.Step(dt); T += dt; foreach (var e in s.Events) { if (double.IsNaN(e.amount) || double.IsInfinity(e.amount)) Fail = "not a number in " + e.kind; if (e.kind == EvKind.Home && FirstHome < 0) FirstHome = T; if (e.kind == EvKind.Found) Note("found " + Catalog.World(e.key).name, true); if (e.kind == EvKind.Act) { ActAt[e.m] = T; Note("ACT " + e.m, true); } } s.Events.Clear(); if (double.IsNaN(s.Glint) || double.IsInfinity(s.Glint)) Fail = "glint is not a number"; maxWires = Math.Max(maxWires, s.S.wires); maxComets = Math.Max(maxComets, s.S.comets.Count); if (windT >= 0 && T - windT >= 30) { double p = s.PerSecond; RunNotes.Add($"wind {s.S.winds}: {Fmt.Num(p)} a second after 30 s, the last run had {Fmt.Num(run30)}" + (p > run30 ? "" : "  SLOWER")); run30 = p; windT = -1; } if (s.S.winds == 0 && run30 == 0 && T > 30) run30 = s.PerSecond; }
  // --- the tuner: a part costs whatever the careful player has at the moment it is due
  public List<(string id, double min)> Due; int due; double dueAt = -1; public Dictionary<string, double> Costs = new Dictionary<string, double>(); public double[] Keys = new double[7]; public Dictionary<string, double> Belief; double atWind;
  static double Round2(double v) { if (v < 10) return Math.Max(5, Math.Floor(v)); double p = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); return Math.Floor(v / p) * p; }
  void Tune() { // the shopping below goes by what he believes a thing costs (the prices of the round before), so a few rounds settle
    if (due >= Due.Count) return; if (due == 0 && dueAt < 0) { foreach (var q in Catalog.Parts) q.cost = 1e290; for (int i = 0; i < 7; i++) Catalog.KeyTargets[i] = 1e290; }
    if (dueAt < 0) dueAt = T + Due[due].min * 60 * PlanScale; var (id, _) = Due[due]; bool now = T >= dueAt;
    if (id == "wind") { if (!now) return; Keys[s.S.winds] = Catalog.KeyTargets[s.S.winds] = Round2(s.S.runGlint); atWind = s.Glint; due++; dueAt = -1; return; }
    var p = Catalog.Part(id); double floor = atWind * 1.05; foreach (var c in Costs) if (Catalog.Part(c.Key).tray == p.tray) floor = Math.Max(floor, c.Value * 1.1); if (due > 1 && Due[due - 1].id == "wind" && p.id != Catalog.Parts.First(q => q.tray == p.tray).id) { } else if (due > 1) floor = p.id == Catalog.Parts.First(q => q.tray == p.tray).id ? 0 : floor;
    if (!s.S.seen.Contains(id) && s.State(id) == PartState.Shape && id != "oldice") { s.S.seen.Add(id); if (p.pair != null) s.S.seen.Add(p.pair); }
    if (!now || s.State(id) != PartState.Priced || s.Glint < floor) return;
    p.cost = Costs[id] = Round2(s.Glint * .97); if (p.pair != null) Catalog.Part(p.pair).cost = Costs[p.pair] = p.cost; due++; dueAt = -1;
  }
  double Cheap(double open) { if (Due == null) return open; for (int i = due; i < Due.Count; i++) if (Due[i].id != "wind") return Belief[Due[i].id]; return open; }
  // --- shopping
  static readonly string[] KeyOrder = { "again", "wire1", "memory", "wire2", "tempo", "again2", "swap", "hands", "open", "again3", "stories", "night" };
  void Shop() {
    if (s.CanWind && windAt < 0) windAt = T + (Careful ? 5 : Sloppy ? 45 : 5);
    if (s.CanWind && T >= windAt) { windAt = -1; string[] want = { "fair", "winter", "winter", "lantern", "morning", "lantern", "morning" }; s.Wind(Careful ? want[Math.Min(6, s.S.winds)] : s.ModesOpen[r.Next(s.ModesOpen.Count)].id); Note($"wind {s.S.winds} ({s.S.mode}, {s.S.turns} turns, {s.S.shelf[s.S.shelf.Count - 1].pins.Count} pins, pay x{s.S.shelf[s.S.shelf.Count - 1].pay})", true); windT = T; foreach (var k in Careful ? KeyOrder : Catalog.Keys.Select(k => k.id).OrderBy(_ => r.Next()).ToArray()) if (s.BuyKey(k)) Note("key " + Catalog.Key(k).name, true); T += Careful ? 45 : 30; lastNew = T; windT = T; return; }
    var open = Catalog.Parts.Where(p => s.State(p.id) == PartState.Priced && (p.id != "oldice" || s.S.found.Count == 7)).OrderBy(p => p.cost).ToList(); double cheap = Cheap(open.Count > 0 ? open[0].cost : 1e300);
    if (Sloppy && open.Count > 0) { var can = open.Where(p => p.cost <= s.Glint).ToList(); if (can.Count > 0 && r.NextDouble() < .25) Buy(can[r.Next(can.Count)]); } else if (open.Count > 0 && open[0].cost <= s.Glint) Buy(open[0]);
    int busy = s.UsedWires + s.Flying; double share = Careful ? .3 : Sloppy ? .6 : 1; if (s.WireCost <= s.Glint && s.WireCost < cheap * share && (busy >= s.S.wires - 1 || Sloppy) && s.S.wires < 120) { s.BuyWire(); if (FirstBuy < 0) FirstBuy = T; Log.Add((T, "")); }
  }
  void Buy(Part p) { if (!s.Buy(p.id)) return; if (FirstBuy < 0) FirstBuy = T; Note(p.name + " (" + Fmt.Num(p.cost) + ")", true); if (Careful) { if (p.id == "felt" || p.id == "steel") s.Use("steel"); if (p.id == "long" || p.id == "short") s.Use("long"); if (p.id == "chorus" || p.id == "solo") s.Use("solo"); } }
  // --- throwing
  void Throw() {
    if (T < nextThrow || s.ThrowReady < 1) return; bool dark = s.S.act >= 5 && s.S.found.Count < 7; nextThrow = T + (Careful ? 4 + 2 * r.NextDouble() : Sloppy ? 3 + 5 * r.NextDouble() : 8 + 6 * r.NextDouble());
    if (s.S.lastReady) { s.Throw(1.2, 1); return; }
    if (dark && !Idle && (Careful || r.NextDouble() < .5)) { ByEar(); return; }
    if (!Careful) { double a = r.NextDouble() * 2 * Math.PI, p = r.NextDouble() < .3 ? 1 : .3 + .7 * r.NextDouble(); s.Throw(a, s.Snap(a, p)); return; }
    int[] good = s.Has("tune") ? s.Has("ember") ? new[] { 36, 48, 72, 54, 60 } : s.Has("sling2") ? new[] { 36, 54, 72, 24, 27 } : new[] { 24, 18, 27, 12 } : new[] { 15, 14, 13, 12, 28, 26, 24, 30, 20 };
    var fit = good.Where(g => s.PowerFor(g) <= 1).ToArray(); int want = fit[r.Next(Math.Min(fit.Length, 5))]; if (s.FreeWires < 1) { Comet w = null; foreach (var c in s.S.comets) if (c.state == CometState.Wired && c.train == 0 && (w == null || c.teeth < w.teeth)) w = c; if (w != null && w.teeth < want * .6 && s.S.wires > 3 && s.Flying == 0) s.LetGo(w.id); else if (r.NextDouble() < .5) return; }
    if (!s.BestAim(want, out var A, out var P)) { A = r.NextDouble() < .5 ? .2 : Math.PI - .2; } double wob = s.Has("detent") ? 0 : .012 * (r.NextDouble() - .5); s.Throw(A + .02 * (r.NextDouble() - .5), Math.Min(1, P + wob));
  }
  void ByEar() { // only what a player can hear: turn until it is loud, then lean into it. About six to ten seconds of real time
    double ba = 0, bp = 0; float bh = -1; double Loud(double a, double p) { var x = s.Aim(a, p); float h = 0; foreach (var q in x.hum) if (q > h) h = q; return x.fate == "sun" || x.fate == "away" ? h * .8 : h; }
    int tries = Careful ? 14 : 5; for (int i = 0; i < tries; i++) { double a = r.NextDouble() * 1.8 - .5, p = .8 + .2 * r.NextDouble(); if (r.NextDouble() < .5) a = Math.PI - a; float h = (float)Loud(a, p); if (h > bh) { bh = h; ba = a; bp = p; } }
    double st = .1; for (int i = 0; i < (Careful ? 20 : 5); i++) { double a = ba + st * (r.NextDouble() - .5) * 2, p = Math.Min(1, Math.Max(.3, bp + st * .4 * (r.NextDouble() - .5) * 2)); float h = (float)Loud(a, p); if (h > bh) { bh = h; ba = a; bp = p; } else st *= .9; }
    s.Throw(ba, bp); nextThrow = T + (Careful ? 8 + 4 * r.NextDouble() : 7 + 6 * r.NextDouble());
  }
  public bool Trace; public void Play(double limit) {
    double session = 0, said = 0; windAt = -1; while (T < limit && Fail == null) {
      if (T > said + 1200) { said = T; Console.Error.WriteLine($"{Kind} {s.S.seed} {Clock(T)} act {s.S.act} winds {s.S.winds} wires {s.UsedWires}/{s.S.wires} comets {s.S.comets.Count} glint {Fmt.Num(s.Glint)} +{Fmt.Num(s.PerSecond)}/s key {s.KeyFill:0.00} found {s.S.found.Count} parts {s.S.parts.Count} days {Days} cpu {Environment.TickCount64 / 1000 % 10000}"); } if (Idle && session >= 600) { session = 0; Days += .25; if (Days > 60) break; double off = 6 * 3600 - 600; string save = s.Save(); s = Sim.Load(save); s.Away(off); s.TakeAwayGift(0); }
      if (Due != null) Tune(); if (Trace && s.S.parts.Contains("oldice") && (int)(T * 4) % 40 == 0 && T < 9999 * 9) Console.WriteLine($"{T} gather {s.Gathering} ready {s.S.lastReady} comets {s.S.comets.Count} flying {s.Flying} rested {s.Rested.Count}"); Throw(); Shop(); double dt = Idle ? .5 : .25; Step(dt); session += dt;
      if (s.S.lastThrown && !s.S.finished) { Note("THE LAST THROW", true); ActAt[6] = T; for (int i = 0; i < 90; i++) Step(1); s.Ending(); Step(1); Done = s.S.finished && s.S.comets.Count > 0; for (int i = 0; i < 300; i++) Step(1); return; }
    }
    if (Fail == null) Fail = "ran out of time in act " + s.S.act + " with " + s.S.found.Count + " worlds found, " + Fmt.Num(s.Glint) + " glint";
  }
  public static string Clock(double t) => $"{(int)(t / 3600)}:{(int)(t / 60) % 60:00}:{(int)t % 60:00}";
}
