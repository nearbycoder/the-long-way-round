using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Kit;

static class BalanceMain {
    static int Main(string[] a)
    {
        if (a.Contains("--tests")) { var w = System.Diagnostics.Stopwatch.StartNew(); var bad = CoreTests.Run(System.IO.Path.GetTempPath() + "/kit-" + Environment.ProcessId, out int n); foreach (var b in bad.Take(30)) Console.WriteLine("WRONG " + b); Console.WriteLine($"{n} checks, {bad.Count} wrong, {w.ElapsedMilliseconds} ms"); return bad.Count > 0 ? 1 : 0; }
        bool all = a.Contains("--all"); int seeds = 1; string only = null, player = null; for (int i = 0; i < a.Length - 1; i++) { if (a[i] == "--seeds") seeds = int.Parse(a[i + 1]); if (a[i] == "--game") only = a[i + 1]; if (a[i] == "--player") player = a[i + 1]; }
        var types = Assembly.GetExecutingAssembly().GetTypes().Where(t => !t.IsAbstract && typeof(BotGame).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null && (only == null || t.Name == only)).OrderBy(t => t.Name).ToArray(); if (types.Length == 0) { Console.WriteLine("No class derives from Kit.BotGame."); return 2; }
        var jobs = (from t in types from p in BotPlayer.All where player == null || p.Name == player from s in Enumerable.Range(1, seeds) select (t, p, s)).ToArray(); var r = new BotReport[jobs.Length]; var ms = new long[jobs.Length];
        Parallel.For(0, jobs.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 4) }, i => { var w = System.Diagnostics.Stopwatch.StartNew(); r[i] = Bot.Play((BotGame)Activator.CreateInstance(jobs[i].t), jobs[i].p, (ulong)jobs[i].s); ms[i] = w.ElapsedMilliseconds; });
        for (int i = 0; i < r.Length; i++) { Console.Write(r[i].Text(all)); if (seeds > 1) Console.WriteLine("   seed         " + jobs[i].s); Console.WriteLine($"   ran in       {ms[i]} ms"); } int fail = r.Count(x => !x.Good); Console.WriteLine(fail == 0 ? "BALANCE PASS" : $"BALANCE FAIL: {fail} of {r.Length} runs"); return fail == 0 ? 0 : 1;
    } }
