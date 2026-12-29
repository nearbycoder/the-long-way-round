using System;
using System.Collections.Generic;
using Kit;

/// <summary>A whole small incremental game in forty lines, and the bot that plays it. Copy the shape, not the numbers.</summary>
public class LemonRules {
    public double Money, Total; public int[] Own = new int[6]; public int Act = 1; public bool Done; public double Mult = 1;
    public static readonly string[] Names = { "bigger hands", "jug", "stall", "cart", "orchard", "bottling line" };
    public static readonly Cost[] Prices = { new(8, 1.17), new(70, 1.17), new(900, 1.17), new(14000, 1.17), new(260000, 1.17), new(5.2e6, 1.17) }; static readonly double[] Each = { 0, 1.2, 9, 80, 850, 9500 };
    public double PerSecond { get { double s = 0; for (int i = 1; i < 6; i++) s += Own[i] * Each[i]; return Big.Mul(s, Mult); } }
    public double Squeeze => (1 + Own[0]) * Mult + PerSecond * .15;
    public void Step(double dt, double verb) { double e = (PerSecond + Squeeze * 2 * verb) * dt; Money = Big.Add(Money, e); Total = Big.Add(Total, e); }
    public double ActPrice => 2000 * Math.Pow(9, Act - 1);
    public void NextAct() { if (Money < ActPrice) return; Money -= ActPrice; Mult *= 1.5; if (++Act > 6) Done = true; } } public class LemonBot : BotGame {
    LemonRules g; public override void New(ulong seed) => g = new LemonRules(); public override void Step(double dt, double verb) => g.Step(dt, verb); public override bool Ended => g.Done; public override double Progress => g.Act; public override double Income => g.PerSecond + g.Squeeze * 2;
    public override IEnumerable<(string, double)> Numbers() { yield return ("money", g.Money); yield return ("income", g.PerSecond); }
    public override IEnumerable<BotBuy> Shop()
    {
        yield return new BotBuy("act " + (g.Act + 1), g.ActPrice, g.Money >= g.ActPrice, g.NextAct, 0, true);
        for (int i = 0; i < 6; i++) { int k = i; if (i > g.Act) break; double p = LemonRules.Prices[i].At(g.Own[i]); double was = g.PerSecond + g.Squeeze; g.Own[i]++; double gain = g.PerSecond + g.Squeeze - was; g.Own[i]--; yield return new BotBuy(LemonRules.Names[i], p, g.Money >= p, () => LemonRules.Prices[k].Buy(ref g.Own[k], ref g.Money), gain); }
    }
    public override string Say() => $"act {g.Act}, {Big.Text(g.Money)} in hand, {Big.Text(g.PerSecond)} a second"; }
