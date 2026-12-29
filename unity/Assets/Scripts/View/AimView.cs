using System; using LongWay.Core; using UnityEngine;
namespace LongWay {
/// The pull: two bands and a cup, the way ahead engraved on the glass as far as your glasses let you see, a tick every tooth, and round Home the teeth it will take and the note it will sing.
[DefaultExecutionOrder(25)]
public sealed class AimView : MonoBehaviour {
  public static AimView I; QuadBatch marks, text; RibbonBatch bands, thread; Transform root; float show, tuneK, homeK, burnK, loose = 9, looseP; Vector2 dir = Vector2.up; float power, clickK; int lastTeeth; Color col = Bits.Warm; readonly char[] buf = new char[16]; readonly float[] hum = new float[7];
  static readonly Color[] lost = new Color[7]; static readonly string[] Names = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
  void Awake() { I = this; root = new GameObject("aim").transform; root.SetParent(transform, false); marks = new QuadBatch("engraving", root, "Spark", 2400, 3070); thread = new RibbonBatch("thread", root, "Tail", 1600, 3068); bands = new RibbonBatch("bands", root, "Tail", 200, 3080); text = new QuadBatch("aim text", root, "Popup", 60, 3205); text.M.SetTexture("_MainTex", Need()); text.R.gameObject.layer = 8; for (int i = 0; i < 7; i++) lost[i] = Bits.Of(new World { id = "lost_" + (i + 1), kind = WorldKind.Lost }); }
  static Texture Need() { Glyphs.Need(); return Glyphs.Tex; }
  void OnDestroy() { marks.Free(); text.Free(); bands.Free(); thread.Free(); if (I == this) I = null; }
  void LateUpdate() {
    var g = Game.I; if (g == null || g.Sim == null) return; float dt = Mathf.Min(Game.Dt, .1f); bool fresh = !g.Aiming && g.Sim.S.nextId <= 1 && (g.Phase == Phase.Title || g.Phase == Phase.Play) && !g.Paused;
    // Nobody has thrown yet: after a moment the sling shows by itself how it goes, again and again, until the first touch
    ghost = 0; if (!fresh) showT = -1.6f; else { showT += dt; if (showT > 4.6f) showT = 0; if (showT > 0 && showT < 3.1f) ghost = 1; }
    if (ghost > 0) { float u = Ez(Mathf.Clamp01(showT / 1.7f)); var a = g.Sim.Aim(Mathf.Lerp(74, 57, u) * Mathf.Deg2Rad, .06 + .52 * u); Draw(g.Sim, true, a, dt); } else Draw(g.Sim, g.Aiming, g.AimNow, dt);
  }
  float ghost, showT = -1.6f;

  static Vector3 G(Vector2 p, float h = .03f) => new Vector3(p.x, p.y, -h);
  static float Ez(float x) => x * x * (3 - 2 * x);
  public void Draw(Sim s, bool on, in AimInfo a, float dt) {
    float k = 1 - Mathf.Exp(-dt * 14), Z = Bits.Zoom, q = Mathf.Sqrt(Z), t = Time.unscaledTime; bool calm = Game.Opt.reducedMotion; Vector2 home = new Vector2(0, -10);
    if (on) { show = Mathf.Lerp(show, 1, k); dir = new Vector2(Mathf.Cos((float)a.angle), Mathf.Sin((float)a.angle)); power = Mathf.Lerp(power, (float)a.power, 1 - Mathf.Exp(-dt * 30)); loose = 0; looseP = power; } else { show = Mathf.Lerp(show, 0, 1 - Mathf.Exp(-dt * 22)); loose += dt; }
    if (show < .004f && loose > 1) { show = 0; marks.Begin(); marks.End(); text.Begin(); text.End(); bands.Begin(); bands.End(); thread.Begin(); thread.End(); if (CometsView.I) CometsView.I.Load(default, 0); return; }
    marks.Begin(); text.Begin(); bands.Begin(); thread.Begin(); bool dark = s.S.act >= 5 && !s.S.finished && a.shown < 20;
    tuneK = Mathf.Lerp(tuneK, on && a.inTune ? 1 : 0, k); homeK = Mathf.Lerp(homeK, on && a.comesHome ? 1 : 0, k); burnK = Mathf.Lerp(burnK, on && a.fate == "sun" ? 1 : 0, k); clickK = Mathf.Max(0, clickK - dt * 6); if (on && a.teeth != lastTeeth) { lastTeeth = a.teeth; if (a.teeth > 0) clickK = 1; }
    World tw = on && a.inTune && a.tuneWorld >= 0 && a.tuneWorld < s.Worlds.Count ? s.Worlds[a.tuneWorld] : null; Color want = !on ? col : a.fate == "sun" ? Bits.Hot : a.inTune ? new Color(1.25f, .84f, .34f) : a.comesHome ? new Color(1f, .9f, .7f) : a.fate == "away" ? Bits.Cold.Glow(1.4f) : new Color(.72f, .8f, .92f); col = Color.Lerp(col, want, k);
    if (on || show > .02f) { if (a.path != null) Way(s, a, Z, q, t, calm, home); if (!dark) { if (s.S.nextId > 1) Says(s, a, q, home); if (s.S.nextId > 3) Counter(s, a, tw, q, t, home); } else Ear(a, q, t, home, dt); }
    Sling(home, q, calm, on); marks.End(); text.End(); bands.End(); thread.End();
  }

  // The two bands, the cup, and the ice in it. Let go and they snap past and shiver.
  void Sling(Vector2 home, float q, bool calm, bool on) {
    float pull = on ? power : loose < .9f ? looseP * Mathf.Cos(loose * 42) * Mathf.Exp(-loose * 7.5f) * (calm ? .2f : .5f) * (loose < .037f ? 2 : 1) : 0; var side = new Vector2(-dir.y, dir.x); float reach = (.35f + 2.5f * Mathf.Abs(pull)) * q * Mathf.Sign(pull == 0 ? 1 : pull); if (!on) reach = 2.6f * pull * q;
    var cup = home - dir * reach; float a = on ? show : Mathf.Clamp01(1.4f - loose * 1.6f); if (a <= 0) { if (CometsView.I) CometsView.I.Load(default, 0); return; }
    float th = Mathf.Lerp(.15f, .075f, Mathf.Abs(pull)) * q; Color hide = Color.Lerp(new Color(.34f, .13f, .055f), new Color(.6f, .2f, .06f), Mathf.Abs(pull));
    for (int e = -1; e <= 1; e += 2) { var p0 = home + dir * .5f * q + side * e * .82f * q; var p1 = cup + side * e * .24f * q; bands.Start(); float buzz = on ? 0 : Mathf.Sin(loose * 90) * .16f * Mathf.Exp(-loose * 6); for (int i = 0; i <= 12; i++) { float u = i / 12f; var p = Vector2.Lerp(p0, p1, u) + side * e * (Mathf.Sin(u * 3.14f) * (.05f * (1 - Mathf.Abs(pull)) + buzz)) * q; bands.Point(new Vector3(p.x, p.y, -.55f), th * (1 - .35f * Mathf.Sin(u * 3.14f) * Mathf.Abs(pull)), u * (.4f + Mathf.Abs(reach) * .3f), 1, hide.A(a)); } bands.Finish(); }
    bands.Start(); for (int i = 0; i <= 8; i++) { float u = i / 8f - .5f; var p = cup + side * u * .62f * q - dir * (.2f - u * u * .8f) * q; bands.Point(new Vector3(p.x, p.y, -.5f), .17f * q * (1 - Mathf.Abs(u) * .9f), u, 1, new Color(.3f, .11f, .05f, a)); } bands.Finish();
    if (CometsView.I) { float r = Game.I != null && Game.I.Sim.ThrowReady < 1 ? .4f + .6f * (float)Game.I.Sim.ThrowReady : 1; CometsView.I.Load(on ? cup + dir * .12f * q : default, on ? (Game.I != null && Game.I.Sim.S.lastReady ? .62f : Game.I != null && Game.I.Sim.Has("heavy") ? .46f : .34f) * show * r : 0); }
    if (ghost > 0) { float b = 1 + .12f * Mathf.Sin(Time.unscaledTime * 5); marks.Add(G(cup, .15f), 1.15f * q * b, 1.15f * q * b, 0, 10, 0, 0, .07f, default, new Color(1.2f, 1.05f, .8f, .9f * show)); marks.Add(G(cup, .15f), .8f * q, .8f * q, 0, 11, 0, 0, 0, default, new Color(1, .9f, .7f, .25f * show)); }
    if (on && power > .02f) { marks.Add(G(cup, .1f), 1.3f * q, 1.3f * q, 0, 0, 0, 0, 0, default, new Color(.22f, .55f, 1.1f, .5f * power * show)); if (power > .985f) marks.Add(G(cup, .1f), 1.1f * q, 1.1f * q, 0, 10, 0, 0, .06f, default, col.A(.5f + .3f * Mathf.Sin(Time.unscaledTime * 18))); }
  }

  // The way ahead. Fine dots at even distances, a tick each tooth, fading out where your sight ends
  void Way(Sim s, in AimInfo a, float Z, float q, float t, bool calm, Vector2 home) {
    int n = Mathf.Min(a.shown, a.count); if (n < 3) return; float gap = .5f * Z, next = gap * .8f, len = 0, total = 0; bool full = n >= a.count; Vector2 p0 = P(a.path[0]); for (int i = 1; i < n; i++) total += (P(a.path[i]) - P(a.path[i - 1])).magnitude; if (total < .1f) return; gap = Mathf.Max(gap, total / 700); bool pair = s.Has("pair") && a.shown > 20; float flow = calm ? 0 : t * 5; Vector2 pr = p0; int dots = 0;
    thread.Start(); for (int i = 0; i < n; i++) {
      var p = P(a.path[i]); float d = (p - pr).magnitude, tt = i / 30f; Vector2 tan = d > 1e-4f ? (p - pr) / d : dir;
      while (len + d >= next && d > 1e-5f) {
        var m = Vector2.Lerp(pr, p, (next - len) / d); float u = next / total, f = Fade(u, full); float wave = .5f + .5f * Mathf.Sin(next * .9f / Z - flow); Color c = Heat(col, m, a); float al = f * show * (.5f + .28f * wave * (homeK + tuneK)); if (tuneK > .02f && dots % 3 == 0) al += tuneK * f * .5f * Mathf.Pow(wave, 6);
        float sz = (dots % 4 == 0 ? .2f : .13f) * q * (1 + .22f * tuneK * wave); marks.Add(G(m), sz, sz, 0, 12, 0, 0, 0, default, c.A(al)); if (pair) marks.Add(G(new Vector2(-m.x, m.y)), sz * .8f, sz * .8f, 0, 12, 0, 0, 0, default, c.A(al * .35f)); next += gap; dots++;
      }
      len += d; if (i > 0 && i % 15 == 0) { float f = Fade(len / total, full) * show; bool four = i % 60 == 0; float h = (four ? .44f : .27f) * q; marks.Add(G(p), .032f * q * (four ? 1.4f : 1), h, Mathf.Atan2(tan.y, tan.x), 13, 0, 0, 0, default, Heat(col, p, a).A(f * (four ? 1 : .8f))); }
      if (i % 2 == 0 || i == n - 1) thread.Point(G(p, .02f), (.05f + .06f * tuneK) * q, len / total, 0, Heat(col, p, a).A(show * Fade(len / total, full) * (.3f + .4f * tuneK))); pr = p;
    }
    thread.Finish(); if (!full || a.fate == null) { Ghosts(s, a, n, q, t); return; }
    var end = P(a.path[n - 1]); if (a.fate == "sun") { marks.Add(G(end, .3f), 1.5f * q, 1.5f * q, 0, 0, 0, 0, 0, default, Bits.Hot.Glow(1.4f).A(.7f * show * burnK * (.8f + .2f * Mathf.Sin(t * 23)))); marks.Add(G(end, .3f), .7f * q, .7f * q, 0, 10, 0, 0, .08f, default, Bits.Hot.A(show * burnK)); } else if (a.fate == "world") marks.Add(G(end), .6f * q, .6f * q, 0, 10, 0, 0, .1f, default, Bits.Hot.A(show * .8f));
    Ghosts(s, a, n, q, t);
  }
  static float Fade(float u, bool full) => full ? 1 - .55f * u : Mathf.Pow(Mathf.Clamp01(1 - u), .8f);
  static Vector2 P(V2 p) => new Vector2((float)p.x, (float)p.y);
  static Color Heat(Color c, Vector2 p, in AimInfo a) => a.fate == "sun" ? Color.Lerp(c, new Color(1.7f, .5f, .12f), Mathf.Clamp01(1.2f - p.magnitude / 7)) : c;

  // Where the worlds will be when the comet gets there (Tomorrow Glass), and which of them it will meet
  void Ghosts(Sim s, in AimInfo a, int n, float q, float t) {
    if (!s.Has("glass2")) return; double now = s.Now; int step = Mathf.Max(2, n / 160); for (int i = 2; i < s.Worlds.Count; i++) { var w = s.Worlds[i]; if (w.dark || w.kind == WorldKind.Sun || w.kind == WorldKind.Home || w.kind == WorldKind.Child) continue; float best = 1e9f; int at = 0; for (int j = 3; j < n; j += step) { var d = (s.WorldPos(i, now + j / 30.0) - a.path[j]).Len2; if (d < best) { best = (float)d; at = j; } }
      best = Mathf.Sqrt(best); float r = (float)w.radius, near = Mathf.Clamp01(1 - (best - r) / (r + 3.5f)); if (near <= .01f) continue; var g = P(s.WorldPos(i, now + at / 30.0)); var c = Bits.Of(w); float al = show * (.18f + .62f * near); marks.Add(G(g), r * 1.12f, r * 1.12f, 0, 16, 1, 0, .035f, default, c.A(al)); marks.Add(G(g), r, r, 0, 11, 0, 0, 0, default, c.A(al * .3f)); var p = P(a.path[at]); marks.Add(G(p), .3f * q, .3f * q, 0, 10, 0, 0, .16f, default, c.A(al)); var mid = g - p; float L = mid.magnitude; if (L > r + .3f) { int m = Mathf.Min(8, (int)((L - r) / (.3f * q))); for (int j = 1; j <= m; j++) marks.Add(G(p + mid * ((float)j / (m + 1) * (1 - r / L))), .05f * q, .05f * q, 0, 12, 0, 0, 0, default, c.A(al * .7f)); }
      var here = P(s.WorldPos(i, now)); int arc = Mathf.Min(14, at / 6); for (int j = 1; j < arc; j++) marks.Add(G(P(s.WorldPos(i, now + at / 30.0 * j / arc))), .05f * q, .05f * q, 0, 12, 0, 0, 0, default, c.A(al * .4f)); }
  }

  // In words, on the side away from the pull: what it pays and how often, or where it ends
  int sayTeeth = -1, sayTune = -2, sayN, sayM; string sayFate; readonly char[] big = new char[24], small = new char[24]; float sayK, side = 1;
  static int Chars(string t, char[] o) { int n = Mathf.Min(o.Length, t.Length); for (int i = 0; i < n; i++) o[i] = t[i]; return n; }
  void Says(Sim s, in AimInfo a, float q, Vector2 home) {
    int tune = a.inTune ? a.tuneWorld : -1; bool say = a.comesHome || a.fate == "sun" || a.fate == "away" || a.fate == "world";
    if (say && (a.teeth != sayTeeth || a.fate != sayFate || tune != sayTune)) { sayTeeth = a.teeth; sayFate = a.fate; sayTune = tune; if (a.comesHome) { sayN = Chars("+" + Fmt.Num(s.AimPay(a)), big); sayM = Chars("every " + (a.teeth * K.Tooth).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " s" + (Game.Opt.notation ? ", " + Names[((a.note % 12) + 12) % 12] : ""), small); } else { sayN = Chars(a.fate == "sun" ? "Into the sun" : a.fate == "away" ? "Not coming back" : "Hits a world", big); sayM = 0; } }
    sayK = Mathf.MoveTowards(sayK, say && show > .5f ? 1 : 0, Game.Dt * 6); if (sayK < .01f || sayN == 0) return; Vector3 R = Vector3.right, U = Vector3.up; if (CameraRig.I) { R = CameraRig.I.transform.right; U = CameraRig.I.transform.up; }
    float want = a.v0.x >= 0 ? 1 : -1; side = Mathf.MoveTowards(side, want, Game.Dt * 8); float sz = Bits.Half * .072f * (1 + .1f * clickK) * (a.comesHome ? 1 : .8f), s2 = Bits.Half * .046f, wd = Mathf.Max(Glyphs.Width(big, sayN) * sz, Glyphs.Width(small, sayM) * s2), off = (2.5f + Mathf.Max(0, a.teeth - 1) / 24 * .42f) * q, al = show * sayK;
    float x = home.x + (want > 0 ? off : -off - wd); if (CameraRig.I && CameraRig.I.Cam) { float half = Bits.Half * CameraRig.I.Cam.aspect * .96f, mid = CameraRig.I.Focus.x; x = Mathf.Clamp(x, mid - half, Mathf.Max(mid - half, mid + half - wd)); } var at = new Vector3(x, home.y, -.3f) - U * (.9f * q + sz * .5f);
    { float hw = wd * .5f + sz * .55f, top = sz * .86f, bot = sayM > 0 ? s2 * 1.62f : sz * .38f, hh = (top + bot) * .5f; text.Plate(at + R * wd * .5f + U * (top - bot) * .5f, hw, hh, new Color(.72f, .56f, .3f, al)); }
    var face = a.comesHome ? new Color(1.1f, .96f, .68f, al) : a.fate == "sun" ? new Color(1.1f, .6f, .32f, al) : new Color(.75f, .88f, 1.05f, al); Glyphs.Put(text, at, R, U, big, sayN, sz, face); if (sayM > 0) Glyphs.Put(text, at - U * s2 * 1.12f, R, U, small, sayM, s2, new Color(.98f, .92f, .78f, al * .92f));
  }

  // Round Home: one tick a tooth, twenty-four to a ring
  void Counter(Sim s, in AimInfo a, World tw, float q, float t, Vector2 home) {
    double rd = Game.I != null ? Game.I.Sim.ThrowReady : 1; if (rd < .999) marks.Add(G(home), 1.6f * q, 1.6f * q, 0, 16, (float)rd, 0, .03f, default, Bits.Ice.A(.5f * show));
    if (!a.comesHome || a.teeth <= 0) return; int T = a.teeth; float al = show * homeK; Color c = Color.Lerp(col, tw != null ? Bits.Of(tw) : col, .35f * tuneK);
    for (int i = 0; i < T && i < 144; i++) { int lap = i / 24; float an = Mathf.PI / 2 - (i % 24) * Mathf.PI / 12, r = (1.95f + lap * .42f) * q; var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); bool last = i == T - 1; float pulse = last ? clickK : 0; marks.Add(G(home + d * r), .035f * q * (1 + pulse), ((i + 1) % 4 == 0 ? .17f : .115f) * q * (1 + pulse * .8f), an - Mathf.PI / 2, 13, 0, 0, 0, default, c.A(al * (last ? 1.2f + pulse : .5f + .35f * i / T))); }
    marks.Add(G(home), 1.75f * q, 1.75f * q, 0, 16, 1, 0, .012f, default, c.A(al * .5f)); if (tuneK > .02f) { float b = .5f + .5f * Mathf.Sin(t * 9); marks.Add(G(home), (2.3f + .12f * b + T / 24 * .42f) * q, (2.3f + .12f * b + T / 24 * .42f) * q, 0, 10, .4f, 0, .03f, default, c.A(al * tuneK * (.4f + .4f * b))); if (tw != null) { var w = P(s.WorldPos(a.tuneWorld, s.Now)); float r = (float)tw.radius + (.7f + .12f * b) * q; marks.Add(G(w), r, r, 0, 10, .3f, 0, .05f, default, Bits.Of(tw).A(al * tuneK * (.6f + .3f * b))); } }
  }

  // Act V: no line. A ring for every world still out there; it swells as the throw comes closer to passing it
  void Ear(in AimInfo a, float q, float t, Vector2 home, float dt) {
    if (a.hum == null) return; for (int i = 0; i < 7 && i < a.hum.Length; i++) { hum[i] = Mathf.Lerp(hum[i], a.hum[i], 1 - Mathf.Exp(-dt * 12)); float h = hum[i]; if (h < .01f) continue; float r = (2.2f + i * .75f + h * 1.6f) * q, beat = Mathf.Sin(t * (5 + i * .7f) * (1 + h)); Color c = lost[i]; marks.Add(G(home), r * (1 + .035f * beat * h), r * (1 + .035f * beat * h), 0, 10, h, i, .012f + .05f * h * h, default, c.A(show * (.18f + 1.1f * h * h))); float an = Mathf.PI / 2 - (a.pan != null ? a.pan[i] : 0) * 1.3f; var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); marks.Add(G(home + d * r, .2f), (.25f + .55f * h) * q, (.25f + .55f * h) * q, 0, 2, 0, 0, 0, default, c.A(show * h)); if (h > .82f) marks.Add(G(home), r * 1.5f * (1 + .1f * beat), r * 1.5f * (1 + .1f * beat), 0, 10, .5f, i, .02f, default, c.A(show * (h - .82f) * 4)); }
  }
}
}
