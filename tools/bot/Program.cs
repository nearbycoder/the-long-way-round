using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions; using System.Threading.Tasks; using LongWay.Core;
static class Program {
  // minutes after the one before. The tuner turns this rhythm into prices
  static readonly (string, double)[] Rhythm = {
    ("sling1", .38), ("glass1", .5), ("moon", .8), ("porch1", 1.0), ("polish1", 1.15), ("detent", 1.3), ("pair", 1.5), ("tail", 1.6), ("bell", 1.7), ("wind", 2.3),
    ("cinder", 1.3), ("verdigris", 2.8), ("tune", 3), ("marl", 3.3), ("arm", 3.5), ("gems", 3.8), ("wind", 3.8), ("guest", 3), ("glass2", 3.4), ("sling2", 3.8), ("skip", 3.8), ("felt", 3.8), ("wind", 3.8),
    ("bellows", 1.3), ("rings", 3.5), ("train", 3.8), ("trip", 3.8), ("porch2", 3.8), ("hush", 3.9), ("wind", 3.9), ("arm2", 3), ("moons", 3.8), ("heavy", 3.8), ("polish2", 3.9), ("long", 3.9), ("wind", 3.9),
    ("ember", 1.3), ("sling3", 3.8), ("lens", 3.8), ("eight", 3.9), ("glass3", 3.9), ("wind", 3.9), ("away", 3), ("split", 3.8), ("polish3", 3.9), ("chorus", 3.9), ("wind", 3.9),
    ("trumpet", 3.2), ("echo", 4.5), ("lamp", 5.5), ("patience", 5), ("everyone", 4.8), ("oldice", 3.8) };
  static int Main(string[] a) {
    string m = a.Length > 0 ? a[0] : "test"; if (m == "bench") { Tests.Bench(); return 0; } if (m == "test") return Tests.Run() > 0 ? 1 : 0;
    if (m == "tune") { var p = new Player("careful", 42) { Due = Rhythm.ToList(), PlanScale = a.Length > 1 ? double.Parse(a[1]) : 1 }; p.Play(4 * 3600); Print(p, Console.Out, true); Write(p); return 0; }
    var seeds = new ulong[] { 1, 2, 3 }; var ps = new List<Player>(); foreach (var k in new[] { "careful", "sloppy", "idle" }) foreach (var sd in seeds) if (a.Length < 2 || a[1] == k) ps.Add(new Player(k, sd)); Parallel.ForEach(ps, p => p.Play(p.Kind == "idle" ? 1e9 : 12 * 3600)); return Report(ps, a.Contains("-v"));
  }
  static void Print(Player p, TextWriter o, bool all) { double last = 0; foreach (var (t, w) in p.Log) { if (w == "") continue; o.WriteLine($"  {Player.Clock(t),9}  +{(t - last) / 60:0.0} min  {w}"); last = t; } }
  static void Write(Player p) {
    string f = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../unity/Assets/Scripts/Core/Catalog.cs")), t = File.ReadAllText(f); foreach (var c in p.Costs) t = Regex.Replace(t, "(P\\(\\d, \"" + c.Key + "\", \"[^\"]*\", )[0-9.eE+]+,", m => m.Groups[1].Value + N(c.Value) + ",");
    t = Regex.Replace(t, @"KeyTargets = \{[^}]*\}", "KeyTargets = { " + string.Join(", ", p.Keys.Select(N)) + " }"); File.WriteAllText(f, t); Console.WriteLine($"wrote {p.Costs.Count} costs; {(p.Done ? "ending reached" : p.Fail)} at {Player.Clock(p.T)}; most wires {p.MaxWires}, comets {p.MaxComets}");
  }
  static string N(double v) => v < 1e5 ? v.ToString("0") : v.ToString("0.0e0");
  static int Report(List<Player> ps, bool verbose) {
    var o = new StringWriter(); int bad = 0; void Check(bool ok, string what) { o.WriteLine($"- {(ok ? "ok" : "**FAIL**")}: {what}"); if (!ok) bad++; }
    o.WriteLine("# Balance\n\nWritten by `tools/bot/run.sh play`: three kinds of player, three seeds each, playing the real rules without a screen. `tools/bot/run.sh tune` sets the prices: it plays the careful player against a rhythm (minutes between new things) and prices each part at what he has when it is due.\n\n| Player | Seed | First homecoming | First purchase | Act II | Act III | Act IV | Act V | Last throw | Longest wait | Most wires | Most comets |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
    foreach (var p in ps) o.WriteLine($"| {p.Kind} | {p.s.S.seed} | {p.FirstHome:0.0} s | {p.FirstBuy:0} s | {string.Join(" | ", new[] { 2, 3, 4, 5, 6 }.Select(i => p.ActAt[i] > 0 ? Player.Clock(p.ActAt[i]) : "-"))} | {(p.Kind == "idle" ? $"{p.Days:0.0} days" : $"{p.LongGap / 60:0.0} min ({p.GapAt})")} | {p.MaxWires} | {p.MaxComets} |"); o.WriteLine("\nTimes for the idle player are minutes at the table, not days.\n\n## Targets\n");
    foreach (var p in ps) { string w = $"{p.Kind} {p.s.S.seed}"; Check(p.Fail == null && p.Done, $"{w} reaches the ending" + (p.Fail != null ? " (" + p.Fail + ")" : "")); if (p.Fail != null) continue; if (p.Kind == "careful") { Check(p.FirstHome <= 6.5, $"{w}: first homecoming by 6 s"); Check(p.FirstBuy <= 30, $"{w}: first purchase by 30 s"); Check(p.ActAt[2] / 60 >= 10 && p.ActAt[2] / 60 <= 15, $"{w}: first winding at 11 to 14 min"); Check(p.ActAt[6] >= 2.9 * 3600 && p.ActAt[6] <= 4 * 3600, $"{w}: credits at 3 to 4 h"); Check(p.LongGap <= 4.2 * 60, $"{w}: something new at least every 4 min"); Check(p.RunNotes.All(r => !r.Contains("SLOWER")), $"{w}: every run starts faster than the last"); } if (p.Kind == "sloppy") Check(p.ActAt[6] <= 6 * 3600, $"{w}: credits within 6 h"); if (p.Kind == "idle") Check(p.Days < 60, $"{w}: gets there in {p.Days:0} days"); }
    var c0 = ps.FirstOrDefault(p => p.Kind == "careful"); if (c0 != null) { o.WriteLine("\n## The careful player, seed 1\n\n```"); Print(c0, o, true); o.WriteLine("```\n\n" + string.Join("\n", c0.RunNotes.Select(r => "- " + r))); } if (verbose) foreach (var p in ps.Where(p => p != c0)) { o.WriteLine("\n" + p.Kind + p.s.S.seed); Print(p, o, true); }
    string text = o.ToString(); Console.Write(text); if (ps.Count == 9) File.WriteAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../docs/BALANCE.md")), text); return bad > 0 ? 1 : 0;
  }
}
