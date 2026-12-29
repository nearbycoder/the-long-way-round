using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions; using System.Threading.Tasks; using LongWay.Core;
static class Program {
  // minutes after the one before. The tuner turns this rhythm into prices
  static readonly (string, double)[] Rhythm = {
    ("sling1", .38), ("glass1", .5), ("moon", .8), ("porch1", 1.0), ("polish1", 1.15), ("detent", 1.3), ("pair", 1.5), ("tail", 1.6), ("bell", 1.7), ("wind", 2.3),
    ("cinder", 2), ("verdigris", 3.2), ("tune", 3.4), ("marl", 3.6), ("arm", 3.7), ("gems", 3.8), ("wind", 3.8), ("guest", 3.6), ("glass2", 3.7), ("sling2", 3.8), ("skip", 3.8), ("felt", 3.8), ("wind", 3.8),
    ("bellows", 2), ("rings", 3.7), ("train", 3.8), ("trip", 3.8), ("porch2", 3.8), ("hush", 3.9), ("wind", 3.9), ("arm2", 3.7), ("moons", 3.8), ("heavy", 3.8), ("polish2", 3.9), ("long", 3.9), ("wind", 3.9),
    ("ember", 2), ("sling3", 3.8), ("lens", 3.8), ("eight", 3.9), ("glass3", 3.9), ("wind", 3.9), ("away", 3.7), ("split", 3.8), ("polish3", 3.9), ("chorus", 3.9), ("wind", 3.9),
    ("trumpet", 3.5), ("echo", 4.6), ("lamp", 4.8), ("patience", 4.4), ("everyone", 4), ("oldice", 4) };
  static int Main(string[] a) {
    string m = a.Length > 0 ? a[0] : "test"; if (m == "bench") { Tests.Bench(); return 0; } if (m == "test") return Tests.Run() > 0 ? 1 : 0;
    if (m == "probe") { var qs = Enumerable.Range(1, 8).Select(i => new Player("careful", (ulong)i)).ToList(); double at = double.Parse(a[1]) * 60; Parallel.ForEach(qs, x => x.Play(at)); foreach (var q in qs) { var cs = q.s.S.comets.Where(c => c.state == CometState.Wired).OrderByDescending(c => c.lastPay / c.teeth).ToList(); double all = cs.Sum(c => c.lastPay / c.teeth), run = 0; int half = 0; foreach (var c in cs) { run += c.lastPay / c.teeth; half++; if (run > all / 2) break; } Console.WriteLine($"{q.s.S.seed}: winds {q.s.S.winds} parts {q.s.S.parts.Count} {Fmt.Num(q.s.PerSecond)}/s {cs.Count} comets, half of it from {half}, biggest chord {q.s.Stats("bestchord")}; " + string.Join("; ", cs.Take(6).Select(c => $"{c.teeth}t {c.lastPay / c.teeth / all:0%} {c.tuneP}:{c.tuneQ} {(c.tuneWorld < 0 ? "" : q.s.Worlds[c.tuneWorld].id)}"))); } return 0; }
    if (m == "tune") return Tune(a.Length > 1 ? int.Parse(a[1]) : 4);
    var o9 = a.Length > 1 && a[1] == "all"; var seeds = a.Length > 2 && ulong.TryParse(a[2], out var one) ? new[] { one } : new ulong[] { 1, 2, 3 }; var ps = new List<Player>(); foreach (var k in new[] { "careful", "sloppy", "idle" }) foreach (var sd in seeds) if (a.Length < 2 || o9 || a[1] == k) ps.Add(new Player(k, sd)); Parallel.ForEach(ps, p => p.Play(p.Kind == "idle" ? 1e9 : 7 * 3600)); return Report(ps, a.Contains("-v"));
  }
  // Six careful players play with the prices as they are. Whatever came too soon gets dearer, whatever came too late gets cheaper, and again
  static int Tune(int rounds) {
    for (int round = 1; round <= rounds; round++) {
      var ps = Enumerable.Range(0, 6).Select(i => new Player("careful", (ulong)(1 + i))).ToList(); Parallel.ForEach(ps, p => p.Play(6 * 3600)); double off = 0; int n = 0, winds = 0; string before = "", tray = ""; double last = 0;
      foreach (var (what, min) in Rhythm) {
        string id = what == "wind" ? "wind" + winds : what; var got = new List<(double gap, double run, double was, double paid)>();
        foreach (var p in ps) { int k = p.Steps.FindIndex(x => x.id == id); if (k < 0) continue; string prev = k == 0 ? "" : p.Steps[k - 1].id; if (prev == before) got.Add((Math.Max(2, p.Steps[k].gap), p.Steps[k].run, k == 0 ? 0 : p.Steps[k - 1].run, p.Steps[k].paid)); }
        // what he paid, marked down or not, and how long it took say what it should have cost
        double mean = got.Count == 0 ? 0 : Math.Exp(got.Average(x => Math.Log(x.gap))), f = 1.15; if (got.Count > 0) { off += Math.Abs(Math.Log(min * 60 / mean)); n++; }
        if (what == "wind") { double was = got.Count == 0 ? 0 : got.Average(x => before.StartsWith("wind") ? 0 : x.was), v = Catalog.KeyTargets[winds]; Catalog.KeyTargets[winds] = Round2(got.Count == 0 ? v * f : was + Math.Exp(got.Average(x => Math.Log(Math.Max(v * .02, x.run - (before.StartsWith("wind") ? 0 : x.was)) * min * 60 / x.gap)))); winds++; }
        else { var q = Catalog.Part(id); double v = got.Count == 0 ? q.cost * f : Math.Pow(q.cost, .15) * Math.Pow(Math.Exp(got.Average(x => Math.Log(x.paid * min * 60 / x.gap))), .85); if (tray == q.tray + "" && v < last * 1.08) v = last * 1.08; q.cost = Round2(v); if (q.pair != null) Catalog.Part(q.pair).cost = q.cost; last = q.cost; tray = q.tray + ""; }
        before = id;
      }
      Console.WriteLine($"round {round}: off by {Math.Exp(off / Math.Max(1, n)) - 1:0%} on average, in {n} of {Rhythm.Length}; endings {string.Join(" ", ps.Select(p => p.Done ? Player.Clock(p.ActAt[6]) : p.Fail))}; longest waits {string.Join(", ", ps.Select(p => $"{p.LongGap / 60:0.0} {p.GapAt}"))}"); if (round < rounds) Write(); Console.Out.Flush();
    }
    Write(); return 0;
  }
  static double Round2(double v) { if (v < 10) return Math.Max(5, Math.Floor(v)); double p = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); return Math.Floor(v / p + 1e-6) * p; }
  static void Print(Player p, TextWriter o, bool all) { double last = 0; foreach (var (t, w) in p.Log) { if (w == "") continue; o.WriteLine($"  {Player.Clock(t),9}  +{(t - last) / 60:0.0} min  {w}"); last = t; } }
  static void Write() {
    string f = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../unity/Assets/Scripts/Core/Catalog.cs")), t = File.ReadAllText(f); foreach (var c in Catalog.Parts) t = Regex.Replace(t, "(P\\(\\d, \"" + c.id + "\", \"[^\"]*\", )[0-9.eE+]+,", m => m.Groups[1].Value + N(c.cost) + ",");
    t = Regex.Replace(t, @"KeyTargets = \{[^}]*\}", "KeyTargets = { " + string.Join(", ", Catalog.KeyTargets.Select(N)) + " }"); File.WriteAllText(f, t);
  }
  static string N(double v) => v < 1e5 ? v.ToString("0") : v.ToString("0.0e0");
  static int Report(List<Player> ps, bool verbose) {
    var o = new StringWriter(); int bad = 0; void Check(bool ok, string what) { o.WriteLine($"- {(ok ? "ok" : "**FAIL**")}: {what}"); if (!ok) bad++; }
    o.WriteLine("# Balance\n\nWritten by `tools/bot/run.sh play`: three kinds of player, three seeds each, playing the real rules without a screen. `tools/bot/run.sh tune` sets the prices: six careful players play, every wait is held against a rhythm (minutes between new things), prices move towards it, and again. When nothing new has happened for four minutes the next part is marked down until somebody takes it, so an unlucky or careless player is never left waiting.\n\n| Player | Seed | First homecoming | First purchase | Act II | Act III | Act IV | Act V | Last throw | Longest wait | Most wires | Most comets | Bought marked down |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
    foreach (var p in ps) o.WriteLine($"| {p.Kind} | {p.s.S.seed} | {p.FirstHome:0.0} s | {p.FirstBuy:0} s | {string.Join(" | ", new[] { 2, 3, 4, 5, 6 }.Select(i => p.ActAt[i] > 0 ? Player.Clock(p.ActAt[i]) : "-"))} | {(p.Kind == "idle" ? $"{p.Days:0.0} days" : $"{p.LongGap / 60:0.0} min ({p.GapAt})")} | {p.MaxWires} | {p.MaxComets} | {p.Marked} |"); o.WriteLine("\nTimes for the idle player are minutes at the table, not days.\n\n## Targets\n");
    foreach (var p in ps) { string w = $"{p.Kind} {p.s.S.seed}"; Check(p.Fail == null && p.Done, $"{w} reaches the ending" + (p.Fail != null ? " (" + p.Fail + ")" : "")); if (p.Fail != null) continue; if (p.Kind == "careful") { Check(p.FirstHome <= 6.5, $"{w}: first homecoming by 6 s"); Check(p.FirstBuy <= 30, $"{w}: first purchase by 30 s"); Check(p.ActAt[2] / 60 >= 10 && p.ActAt[2] / 60 <= 15, $"{w}: first winding at 11 to 14 min"); Check(p.ActAt[6] >= 2.25 * 3600 && p.ActAt[6] <= 4 * 3600, $"{w}: credits at {Player.Clock(p.ActAt[6])}"); Check(p.LongGap <= 5.5 * 60, $"{w}: something new at least every 5 min or so ({p.LongGap / 60:0.0})"); Check(p.RunNotes.All(r => !r.Contains("SLOWER")), $"{w}: every run starts faster than the last"); } if (p.Kind == "sloppy") { Check(p.ActAt[6] <= 6 * 3600, $"{w}: credits within 6 h"); Check(p.LongGap <= 15 * 60, $"{w}: something new at least every 15 min"); } if (p.Kind == "idle") Check(p.Days < 60, $"{w}: gets there in {p.Days:0} days"); }
    var len = ps.Where(p => p.Kind == "careful" && p.Done).Select(p => p.ActAt[6]).OrderBy(t => t).ToList(); if (len.Count > 1) Check(len[len.Count / 2] >= 2.75 * 3600 && len[0] >= 2 * 3600, $"the middle careful player needs {Player.Clock(len[len.Count / 2])}, the luckiest {Player.Clock(len[0])}. He throws every five seconds, buys the moment he can, and never reads, looks or stops for tea, so a person should take rather longer");
    var c0 = ps.FirstOrDefault(p => p.Kind == "careful"); if (c0 != null) { o.WriteLine("\n## The careful player, seed 1\n\n```"); Print(c0, o, true); o.WriteLine("```\n\n" + string.Join("\n", c0.RunNotes.Select(r => "- " + r))); } if (verbose) foreach (var p in ps.Where(p => p != c0)) { o.WriteLine("\n" + p.Kind + p.s.S.seed); Print(p, o, true); }
    string text = o.ToString(); Console.Write(text); if (ps.Count == 9) File.WriteAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../docs/BALANCE.md")), text); return bad > 0 ? 1 : 0;
  }
}
