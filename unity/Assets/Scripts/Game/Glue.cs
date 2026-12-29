using UnityEngine;
namespace LongWay {
/// The few places where two halves of the game have to be introduced to each other.
public sealed class Glue : MonoBehaviour {
  float[] none = new float[7]; bool hummed;
  void Awake() { ThrowInput.OnPull = (p, click) => { if (Conductor.I) Conductor.I.Pull(p, click); if (click && p > 0 && Game.I.Sim.Has("detent")) Web.Buzz(8); }; Tester.TechSet = (i, on) => { if (Look.I) Look.I.Tech[i] = on ? 1 : 0; }; }
  void LateUpdate() {
    var g = Game.I; if (!g || g.Sim == null || !Conductor.I) return; bool on = g.Aiming && g.Sim.S.act >= 5 && g.AimNow.hum != null;
    if (on) { Conductor.I.Hum(g.AimNow.hum, g.AimNow.pan); hummed = true; } else if (hummed) { Conductor.I.Hum(none, none); hummed = false; }
  }
}
}
