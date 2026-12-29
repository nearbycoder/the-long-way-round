using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Text.RegularExpressions; using LongWay.Core;
/// Every part and every key is bought and must do something that can be measured, and none of the ways to get stuck may work.
static class Shows {
  sealed class Seen { public Dictionary<EvKind, int> n = new Dictionary<EvKind, int>(); public double earned, paid; public int away, tuned, comets; public Dictionary<string, int> passes = new Dictionary<string, int>(); public int this[EvKind k] => n.TryGetValue(k, out var v) ? v : 0; }
  static Sim At(int act, string without, string key = null) { // everything from the trays before, what the part needs, and nothing else of its own tray
    var s = Sim.New(21); s.S.act = act; s.S.winds = new[] { 0, 0, 1, 3, 5, 7 }[act]; var need = new HashSet<string>(); void Add(string id) { var p = Catalog.Part(id); if (p?.needs != null) foreach (var q in p.needs) if (need.Add(q)) Add(q); } if (without != null) Add(without);
    foreach (var p in Catalog.Parts) if (p.id != without && (without == null || p.pair != without) && (p.tray < act || need.Contains(p.id)) && !s.S.parts.Contains(p.id)) Get(s, p.id); s.S.wires = 60; if (key != null) { s.S.turns = 99; foreach (var n in Catalog.Key(key).needs ?? new string[0]) { foreach (var m in Catalog.Key(n).needs ?? new string[0]) s.BuyKey(m); s.BuyKey(n); } } s.S.glint = 0; s.S.stats["homes"] = 1; return s;
  }
  static void Get(Sim s, string id) { s.S.glint = 1e60; if (!s.S.seen.Contains(id)) s.S.seen.Add(id); if (id == "oldice") foreach (var l in Catalog.Lost) if (!s.S.found.Contains(l)) s.S.found.Add(l); if (!s.Buy(id) && !s.S.parts.Contains(id)) throw new Exception("cannot buy " + id); s.S.glint = 0; }
  static Seen Play(Sim s, int throws = 40, double after = 150, Func<int, (double a, double p)> how = null, double gap = 1.5) {
    var r = new Seen(); double g = s.S.allGlint; void Go(double sec) { for (double t = 0; t < sec; t += 1 / 20.0) { s.Step(1 / 20.0); foreach (var e in s.Events) { r.n[e.kind] = r[e.kind] + 1; if (e.key == "away") r.away++; if (e.kind == EvKind.Pass) { string w = s.Worlds[e.world].id; r.passes[w] = r.passes.TryGetValue(w, out var h) ? h + 1 : 1; } if (e.kind == EvKind.Lost) r.paid += e.amount; } s.Events.Clear(); } }
    for (int i = 0; i < throws; i++) { double u = i * .6180339887 % 1, a = u * 1.7 - .55, p = .55 + .45 * (i * .7548776662 % 1); if (i % 2 == 0) a = Math.PI - a; if (how != null) (a, p) = how(i); s.Throw(a, p); Go(gap); } Go(after);
    r.earned = s.S.allGlint - g; r.comets = s.S.comets.Count; r.tuned = s.S.comets.Count(c => c.tuneWorld >= 0); return r;
  }
  public static void Parts(Action<bool, string> ok) {
    var bad = new List<string>(); int n = 0; string Say(double a, double b) => Fmt.Num(a) + " to " + Fmt.Num(b);
    foreach (var p in Catalog.Parts) {
      string id = p.id; Sim a = At(p.tray, id), b = At(p.tray, id); if (id == "oldice") { foreach (var l in Catalog.Lost) b.S.found.Add(l); b = Sim.Load(b.Save()); } if (id == "felt" || id == "steel" || id == "gems") foreach (var w in new[] { "cinder", "verdigris", "marl" }) { Get(a, w); Get(b, w); } Get(b, id); if (p.pair != null) b.Use(id); bool good = false; string saw = ""; void Is(bool y, string w) { good = y; saw = w; } Seen x, y;
      switch (id) {
        case "sling1": case "sling2": case "sling3": Is(b.MaxSpeed > a.MaxSpeed, "speed " + Say(a.MaxSpeed, b.MaxSpeed)); break;
        case "glass1": case "glass3": { double q = a.PowerFor(24); int u = 0, v = 0; for (int i = 0; i < 20; i++) { u += a.Aim(i * .15, q).shown; v += b.Aim(i * .15, q).shown; } Is(v > u, "aim points " + Say(u, v)); break; }
        case "glass2": Is(b.Has(id) && !a.Has(id), "drawn by the aim (worlds of tomorrow)"); break;
        case "porch1": case "porch2": Is(b.PorchRadius > a.PorchRadius, "porch " + Say(a.PorchRadius, b.PorchRadius)); break;
        case "detent": Is(Math.Abs(b.Snap(.3, .6) - .6) > 1e-6 && a.Snap(.3, .6) == .6, "power clicks"); break;
        case "pair": a.Throw(.3, .8); b.Throw(.3, .8); Is(b.Flying == 2 && a.Flying == 1, "two fly"); break;
        case "moon": case "cinder": case "verdigris": case "marl": case "bellows": case "hush": case "ember": case "moons": x = Play(a); y = Play(b); { string w = id == "moons" ? "child_a" : id; int hit = y.passes.TryGetValue(w, out var h) ? h : 0; Is(b.Worlds.Count > a.Worlds.Count && hit > 0 && !x.passes.ContainsKey(w), "passed " + hit + " times, earned " + Say(x.earned, y.earned)); break; }
        case "skip": { int u = 0, v = 0; for (int i = 0; i < 60; i++) { double q = 1.45 + i * .004; if (a.Aim(q, .5).fate == "sun") u++; if (b.Aim(q, .5).fate == "sun") v++; } Is(v < u, "burnt throws " + Say(u, v)); break; }
        case "patience": { int u = 0, v = 0; for (int i = 0; i < 400; i++) { double q = i * .0157; if (a.Aim(q, .97).fate == "unknown") u++; if (b.Aim(q, .97).fate == "unknown") v++; } Is(v < u || b.Audible > a.Audible, "never came back " + Say(u, v) + ", worlds that can be heard " + Say(a.Audible, b.Audible)); break; }
        case "trumpet": { double u = 0, v = 0; for (int i = 0; i < 100; i++) { u += a.Aim(i * .03, .95).hum.Sum(); v += b.Aim(i * .03, .95).hum.Sum(); } Is(v > u * 1.2, "hum " + Say(u, v)); break; }
        case "echo": x = Play(a, 60, 60); y = Play(b, 60, 60); Is(b.Audible == a.Audible + 2, "worlds that can be heard " + Say(a.Audible, b.Audible)); break;
        case "lamp": x = Play(a, 80, 60); y = Play(b, 80, 60); Is(b.Audible == a.Audible + 1, "worlds that can be heard " + Say(a.Audible, b.Audible) + ", heard " + Say(a.S.pings.Values.Sum(), b.S.pings.Values.Sum())); break;
        case "oldice": Is(b.Gathering, "the comets come in"); break;
        case "arm": case "arm2": x = Play(a, 3, 60); y = Play(b, 3, 60); Is(y[EvKind.Throw] > x[EvKind.Throw], "throws " + Say(x[EvKind.Throw], y[EvKind.Throw])); break;
        case "tail": x = Play(a); y = Play(b); Is(y[EvKind.Tail] > 0 && y.earned > x.earned, "crossed tails " + y[EvKind.Tail]); break;
        case "bell": x = Play(a); y = Play(b); Is(y[EvKind.Bell] > 0 && y.earned > x.earned, "rings " + y[EvKind.Bell] + ", earned " + Say(x.earned, y.earned)); break;
        case "gems": x = Play(a); y = Play(b); Is(y[EvKind.Gems] > 0 && y.earned > x.earned, "ice " + y[EvKind.Gems] + ", earned " + Say(x.earned, y.earned)); break;
        case "tune": x = Play(a); y = Play(b); Is(y.tuned > 0 && x.tuned == 0 && y.earned > x.earned, "in tune " + y.tuned + ", earned " + Say(x.earned, y.earned)); break;
        case "guest": x = Play(a); y = Play(b, 40, 300); Is(y[EvKind.GuestIn] > 0 && x[EvKind.GuestIn] == 0, "visitors " + y[EvKind.GuestIn] + ", caught " + y[EvKind.GuestCaught]); break;
        case "rings": x = Play(a, 80); y = Play(b, 80); Is(y[EvKind.Ring] > 0, "strings " + y[EvKind.Ring]); break;
        case "train": x = Play(a); y = Play(b); Is(y.comets > x.comets * 2, "comets " + Say(x.comets, y.comets)); break;
        case "trip": x = Play(a, 80); y = Play(b, 80); Is(y[EvKind.RoundTrip] > 0, "round a giant " + y[EvKind.RoundTrip]); break;
        case "eight": x = Play(a, 80); y = Play(b, 80); Is(y[EvKind.Eight] > 0, "round Ember " + y[EvKind.Eight]); break;
        case "away": x = Play(a, 60); y = Play(b, 60); Is(y.away > 0 && x.away == 0, "called at Away " + y.away); break;
        case "split": x = Play(a, 40, 60, i => (1.1 + .01 * i, .45)); y = Play(b, 40, 60, i => (1.1 + .01 * i, .45)); if (y[EvKind.Split] == 0) y = Play(b, 80); Is(y[EvKind.Split] > 0, "cracked " + y[EvKind.Split]); break;
        case "everyone": x = Play(a); y = Play(b); Is(y[EvKind.Everyone] > 0, "all home together " + y[EvKind.Everyone]); break;
        case "short": x = Play(a, 30, 200, i => (.3 + .02 * i, a.PowerFor(14))); y = Play(b, 30, 200, i => (.3 + .02 * i, b.PowerFor(14))); Is(y.earned > x.earned, "earned " + Say(x.earned, y.earned)); break;
        default: x = Play(a); y = Play(b); Is(y.earned > x.earned * 1.05, "earned " + Say(x.earned, y.earned)); break;
      }
      n++; if (!good) bad.Add(id); Console.WriteLine($"    {(good ? " " : "!")} {p.name}: {saw}");
    }
    ok(bad.Count == 0, $"every part does something: {n - bad.Count} of {n}" + (bad.Count > 0 ? ", not " + string.Join(", ", bad) : ""));
  }
  public static void Keys(Action<bool, string> ok) {
    var bad = new List<string>(); foreach (var k in Catalog.Keys) {
      string id = k.id; Sim a = At(3, null, id), b = At(3, null, id); bool got = b.BuyKey(id), good = false; string saw = ""; void Is(bool y, string w) { good = y && got; saw = w; } Seen x, y; string Say(double u, double v) => Fmt.Num(u) + " to " + Fmt.Num(v);
      switch (id) {
        case "again": case "again2": case "again3": { foreach (var s in new[] { a, b }) { Play(s, 20, 60); s.S.runGlint = 1e30; s.Wind("fair"); } Is(b.UsedWires > a.UsedWires, "wires going at the start " + Say(a.UsedWires, b.UsedWires)); break; }
        case "wire1": case "wire2": Is(b.S.wires > a.S.wires, "wires " + Say(a.S.wires, b.S.wires)); break;
        case "tempo": Is(b.Tempo > a.Tempo, "tempo " + Say(a.Tempo, b.Tempo)); break;
        case "night": { Play(a, 9, 60); Play(b, 9, 60); double u = a.Away(48 * 3600).credited, v = b.Away(48 * 3600).credited; Is(u == 12 * 3600 && v == 48 * 3600, "hours away that count " + Say(u / 3600, v / 3600)); break; }
        case "memory": { foreach (var s in new[] { a, b }) for (int i = 0; i < 3; i++) s.S.shelf.Add(new Cylinder { pay = 2.5 }); a = Sim.Load(a.Save()); b = Sim.Load(b.Save()); x = Play(a); y = Play(b); Is(y.earned > x.earned * 1.5, "earned " + Say(x.earned, y.earned)); break; }
        case "swap": a.S.wires = b.S.wires = 3; x = Play(a, 40, 60, i => (.3, .4 + .015 * i), 2); y = Play(b, 40, 60, i => (.3, .4 + .015 * i), 2); Is(y[EvKind.Swap] > 0 && x[EvKind.Swap] == 0, "wires taken over " + y[EvKind.Swap]); break;
        case "stories": x = Play(a, 40, 60, i => (Math.PI / 2, .3 + .01 * i)); y = Play(b, 40, 60, i => (Math.PI / 2, .3 + .01 * i)); Is(y.paid > x.paid * 2, "stories paid " + Say(x.paid, y.paid)); break;
        case "open": x = Play(a, 5, 2400); y = Play(b, 5, 2400); Is(y[EvKind.GuestIn] > x[EvKind.GuestIn], "visitors in 40 minutes " + Say(x[EvKind.GuestIn], y[EvKind.GuestIn])); break;
        case "hands": Is(b.HasKey("hands") && !a.HasKey("hands"), "read by the throwing hand"); break;
      }
      if (!good) bad.Add(id); Console.WriteLine($"    {(good ? " " : "!")} {k.name}: {saw}");
    }
    ok(bad.Count == 0, $"every key does something: {Catalog.Keys.Count - bad.Count} of {Catalog.Keys.Count}" + (bad.Count > 0 ? ", not " + string.Join(", ", bad) : ""));
    foreach (var m in Catalog.Modes) { var s = At(4, null); s.S.winds = 9; s.S.runGlint = 1e60; s.S.finished = true; s.Wind(m.id); if (s.S.mode != m.id) ok(false, "mode " + m.id); }
  }
  static string Sealed(string json) { uint h = 2166136261; foreach (char c in json) { h ^= c; h *= 16777619; } return "LWR1." + h.ToString("x8") + "." + json; }
  public static void Saves(Action<bool, string> ok) {
    var s = At(5, "oldice"); Play(s, 20, 30); s.S.turns = 5; string t = s.Save(), j = t.Substring(14); ok(Sealed(j) == t, "the seal is what we think it is");
    string old = Regex.Replace(Regex.Replace(j, "\"(stats|pings)\":\\{[^}]*\\},", ""), "\"(wiresBought|allTurns|totalPlayed|savedAtUnix|letters)\":(\\[[^\\]]*\\]|[-0-9.eE+]+),", "").Replace("\"version\":1", "\"version\":0"); var u = Sim.Load(Sealed(old)); double g = u.Glint; var q = Play(u, 10, 60); ok(old.Length < j.Length && u.S.parts.Count == s.S.parts.Count && q.earned > 0, "a save from an older version opens and plays on"); ok(u.MarkDown == 1, "and starts with nothing marked down");
    var f = Sim.Load(Sealed("{\"future\":{\"a\":[1,2,{\"b\":null}],\"c\":true},\"version\":9," + j.Substring(1))); ok(f.S.parts.Count == s.S.parts.Count && f.S.comets.Count == s.S.comets.Count, "a save from a newer version opens: what it does not know it leaves alone");
    s.S.glint = double.NaN; s.S.runGlint = double.PositiveInfinity; s.S.time = s.S.time; u = Sim.Load(s.Save()); ok(!double.IsNaN(u.Glint) && !double.IsInfinity(u.S.runGlint), "numbers that are not numbers are left behind");
    u = Sim.Load(Sealed("{\"hello\":true}")); u.Throw(.3, .8); u.Step(20); ok(u.S.comets.Count == 1 && u.S.wires == 3, "an empty save is a new game"); u = Sim.Load(Sealed("{\"winds\":-4,\"act\":99,\"wires\":-1,\"turns\":-7,\"mode\":\"jazz\",\"parts\":[\"nonsense\",\"moon\"],\"glint\":-5}")); u.Step(3); ok(u.S.winds == 0 && u.S.act == 5 && u.S.parts.Count == 1 && u.Glint >= 0, "nonsense in a sealed save is put right");
    var a = At(3, null); Play(a, 12, 60); var b = Sim.Load(a.Save()); var c = Sim.Load(a.Save()); Play(b, 12, 60); Play(c, 12, 60); ok(b.Save() == c.Save(), "the same save, played the same, ends the same to the last letter");
    double one = a.Away(48 * 3600).glint; a.TakeAwayGift(0); a.BuyKey("night"); double back = a.Glint; var r = a.Away(-86400); a.TakeAwayGift(0); ok(one > 0 && r.glint == 0 && a.Glint == back, "48 hours away pays, a clock set back costs nothing"); a.Away(7200); back = a.Glint; b = Sim.Load(a.Save()); c = Sim.Load(b.Save()); ok(b.Glint > back && c.Glint == b.Glint, "closed before choosing what to do with the jar: the jar is kept, once");
  }
  public static void Stuck(Action<bool, string> ok) {
    var s = Sim.New(4); s.S.wires = 3; for (int i = 0; i < 6; i++) { s.Throw(.3, .7); s.Step(2); } s.Step(30); foreach (var c in s.S.comets.ToArray()) s.LetGo(c.id); s.Step(5); s.S.glint = 0; s.Throw(.3, .7); s.Step(20); ok(s.Glint > 0 && s.PerSecond > 0, "no money and no comets: the next throw earns");
    s = At(3, null); s.S.comets.Clear(); s.S.runGlint = 1e40; s.Wind("winter"); s.Throw(.3, .7); s.Step(20); ok(s.S.winds == 4 && s.Glint > 0, "wound with nothing on the table: still plays, cylinder has " + s.S.shelf[0].pins.Count + " pins");
    s = At(5, null); s.S.glint = 1e299; while (s.BuyWire()) { } int most = s.S.wires; ok(most == s.WireCap && double.IsInfinity(s.WireCost), "wires stop at " + most); for (int i = 0; i < 3000 && s.UsedWires < most; i++) { if (s.BestAim(20 + i % 50, out var a, out var p)) s.Throw(a, p); s.Step(.6); s.Events.Clear(); } s.Step(1); int id = 0; for (int i = 0; i < 20 && id == 0; i++) { s.Step(1); id = s.Throw(.4, .9); } ok(id > 0, $"a full table ({s.S.comets.Count} comets) still takes a throw"); 
    s = Sim.New(4); s.Throw(.3, .7); s.Step(20); foreach (var c in s.S.comets.ToArray()) s.LetGo(c.id); s.S.glint = 0; double c0 = s.Cost("sling1"); for (int i = 0; i < 1200; i++) s.Step(1); double c1 = s.Cost("sling1"); ok(c0 == Catalog.Part("sling1").cost && c1 < c0 * .1 && s.NextPart == "sling1", $"twenty minutes without anything new: {Fmt.Num(c0)} is marked down to {Fmt.Num(c1)}"); s.S.glint = 1e6; s.Buy("sling1"); ok(s.Cost("glass1") == Catalog.Part("glass1").cost, "and the one after it is not");
    s = At(5, "oldice"); foreach (var l in Catalog.Lost) s.S.found.Add(l); s = Sim.Load(s.Save()); Play(s, 12, 30); Get(s, "oldice"); s.Step(1); s = Sim.Load(s.Save()); for (int i = 0; i < 4000 && !s.S.lastReady; i++) s.Step(.25); ok(s.S.lastReady, "saved while they come in: the last comet still gets ready"); s = Sim.Load(s.Save()); for (int i = 0; i < 3; i++) s.Step(1); int got = s.Throw(1.2, 1); s.Step(5); ok(got > 0 && s.S.lastThrown, "saved before the last throw: it can be thrown"); int rest = s.Rested.Count;
    s = Sim.Load(s.Save()); ok(s.S.lastReady && !s.S.lastThrown && s.Rested.Count == rest, "closed during the ending: the last throw is given back"); s.Step(1); got = s.Throw(1.5, .2); for (int i = 0; i < 20; i++) s.Step(1); s.Ending(); s.Step(60); ok(got > 0 && s.S.finished && s.S.comets.Count >= rest && s.PerSecond > 0, $"after the ending {s.S.comets.Count} comets go on"); s = Sim.Load(s.Save()); s.S.runGlint = 1e60; ok(s.S.finished && s.CanWind && s.Throw(.3, .7) > 0, "and it opens again, and winds"); s.Wind("fair"); s.Throw(.3, .7); s.Step(30); ok(s.S.winds == 8 && s.Glint > 0 && s.KeyFill < 1, "an eighth winding, and a ninth to fill");
    int low = 0; s = At(5, null); s.S.parts.Remove("sling2"); s.S.parts.Remove("sling3"); s = Sim.Load(s.Save()); foreach (var p in new[] { "sling2", "sling3" }) if (s.State(p) != PartState.Hidden) low++; ok(low == 2, "a longer arm left behind in an earlier tray is still for sale in the dark");
  }
}
