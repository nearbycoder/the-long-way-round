using System; using LongWay.Core; using UnityEngine;
namespace LongWay {
/// A player who never sleeps: plays the real game through the same doors as you, as fast as it can.
public sealed class Auto : MonoBehaviour {
  public string Until = "end"; public bool Finished; double think, thrown; System.Random r = new System.Random(3); float wall; int wasWinds; public float Budget = 1f / 30;
  void Update() {
    var g = Game.I; var s = g.Sim; if (Finished) return; if (g.Phase == Phase.Title) g.SetPhase(Phase.Play);
    if (g.Phase == Phase.Credits || s.S.finished) { g.TimeScale = 1; if (g.Phase == Phase.Credits || g.Phase == Phase.Play) { Finished = true; return; } }
    if (g.Phase == Phase.Ending) { g.TimeScale = 6; if ((wall += Time.unscaledDeltaTime) > 60) { Finished = true; } return; }
    if (int.TryParse(Until, out int a) && s.S.act >= a) { Finished = true; g.TimeScale = 1; return; }
    if (g.TimeScale < 2) g.TimeScale = 40; float dt = Time.unscaledDeltaTime; g.TimeScale = Mathf.Clamp(g.TimeScale * (dt > Budget ? .93f : 1.04f), 4, 400);
    if (s.Now < think) { if (s.Now < think - 100) think = s.Now; return; } think = s.Now + 1.5; Think(s, g);
  }
  void Think(Sim s, Game g) {
    if (s.S.lastReady && !s.S.lastThrown) { if (s.ThrowReady >= 1) s.Throw(Math.PI * .5, 1); return; }
    if (s.CanWind && Until != "never") { var m = s.ModesOpen; g.WindNow(m[s.S.winds % m.Count].id); foreach (var k in Catalog.Keys) s.BuyKey(k.id); think = s.Now; return; }
    for (int i = 0; i < 4; i++) { string best = null; double c = double.MaxValue; foreach (var p in Catalog.Parts) if (s.State(p.id) == PartState.Priced) { double q = s.Cost(p.id); if (q < c) { c = q; best = p.id; } } if (best != null && c <= s.Glint) s.Buy(best); else break; }
    if (s.FreeWires < 1 && s.WireCost <= s.Glint * .5) s.BuyWire(); if (s.ThrowReady < 1 || s.Now - thrown < 3 && s.Now > thrown) return; thrown = s.Now;
    if (s.S.act >= 5 && s.S.found.Count < 7) { double ba = 0, bp = 0; float bh = 0; for (int i = 0; i < 60; i++) { double an = Math.PI * (.15 + .7 * r.NextDouble()), pw = .35 + .65 * r.NextDouble(); var info = s.Aim(an, pw); float h = 0; if (info.hum != null) foreach (var x in info.hum) h = Math.Max(h, x); if (info.comesHome) h *= 1.3f; if (h > bh) { bh = h; ba = an; bp = pw; } } if (bh > 0) { s.Throw(ba, bp); return; } }
    int want = 6 + r.Next(s.S.act <= 1 ? 14 : 30); if (s.BestAim(want, out double A, out double P)) s.Throw(A + (r.NextDouble() - .5) * .3, P); else s.Throw(Math.PI * (.2 + .6 * r.NextDouble()), .4 + .5 * r.NextDouble());
  }
}
}
