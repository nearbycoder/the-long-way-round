using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Text; using LongWay.Core; using UnityEngine;
namespace LongWay {
/// Plays and photographs the real build from a script.  Desktop: -test "new; wait 2; shot a; auto 60; quit" -out <folder>   Web: ?test=...
/// Commands: ready, new, wait s, speed x, auto [until-act|end], throw angle power, act n, money n, buy id, all (every part of the trays so far), wires n, comets n, wind [mode], found n, last, shot name, size w h, tech n 0|1, quality n, hideui 0|1, cover r b, cam x y half | cam off, phase name, state, perf s, gfx prefix, save, reload, ui name, quit
public sealed class Tester : MonoBehaviour {
  public static Tester I; public static bool On; string script, outDir = "."; public static Action<string> OnUi; Auto auto; int shotW, shotH; StringBuilder rep = new StringBuilder(); float t0; List<string> notes = new List<string>();
  static void Say(string s) { Debug.Log("TEST " + s); if (Application.platform != RuntimePlatform.WebGLPlayer) Console.WriteLine("TEST " + s); }
  void Awake() {
    I = this; var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) { if (a[i] == "-test") script = a[i + 1]; if (a[i] == "-out") outDir = a[i + 1]; }
    var q = Web.Query(); if (q.StartsWith("?")) foreach (var p in q.Substring(1).Split('&')) if (p.StartsWith("test=")) script = Uri.UnescapeDataString(p.Substring(5).Replace("+", " ")); else if (p == "auto=1") script = "ready; new; auto end";
    if (!string.IsNullOrEmpty(script)) { On = true; Game.I.NoSave = !script.Contains("save"); t0 = Time.realtimeSinceStartup; StartCoroutine(Run()); }
  }
  static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  IEnumerator Run() {
    Debug.developerConsoleEnabled = false; yield return null; yield return null; bool ok = true;
    foreach (var raw in script.Split(';')) {
      var c = raw.Trim(); if (c == "") continue; var w = c.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); string A(int i) => i < w.Length ? w[i] : ""; var g = Game.I; var s = g.Sim; IEnumerator wait = null;
      try {
        switch (w[0]) {
          case "ready": break;
          case "new": Store.Clear(); g.SwapSim(Sim.New(42)); g.SetPhase(Phase.Play); CameraRig.I.Snap(); break;
          case "wait": wait = Wait(F(A(1))); break;
          case "speed": g.TimeScale = F(A(1)); break;
          case "auto": auto = auto ?? gameObject.AddComponent<Auto>(); auto.Until = A(1) == "" ? "end" : A(1); auto.enabled = true; wait = Until(() => auto.Finished, 3000); break;
          case "autobg": auto = auto ?? gameObject.AddComponent<Auto>(); auto.Until = "never"; auto.enabled = true; break;
          case "autooff": if (auto) auto.enabled = false; g.TimeScale = 1; break;
          case "throw": s.Throw(F(A(1)) * Math.PI / 180, F(A(2))); break;
          case "money": s.S.glint += F(A(1)); break;
          case "buy": s.S.glint += s.Cost(A(1)); if (!s.Buy(A(1))) Say("note could not buy " + A(1)); break;
          case "act": Act(s, int.Parse(A(1)), w.Length > 2 ? int.Parse(A(2)) : 14); CameraRig.I.Snap(); g.SetPhase(Phase.Play); break;
          case "wires": s.S.wires += int.Parse(A(1)); break;
          case "comets": Fill(s, int.Parse(A(1))); break;
          case "wind": g.WindNow(A(1) == "" ? "fair" : A(1)); break;
          case "found": { int n = int.Parse(A(1)); foreach (var x in s.Worlds) if (x.kind == WorldKind.Lost && n-- > 0 && !s.S.found.Contains(x.id)) { s.S.found.Add(x.id); x.dark = false; } g.SwapSim(Sim.Load(s.Save())); } break;
          case "last": s.S.lastReady = true; break;
          case "shot": wait = Shot(A(1)); break;
          case "size": shotW = int.Parse(A(1)); shotH = int.Parse(A(2)); Screen.SetResolution(shotW, shotH, false); wait = Wait(.5f); break;
          case "quality": Game.Opt.quality = int.Parse(A(1)); break;
          case "opt": { var f = typeof(Options).GetField(A(1)); if (f == null) Say("note no option " + A(1)); else f.SetValue(Game.Opt, f.FieldType == typeof(bool) ? (object)(A(2) == "1") : f.FieldType == typeof(int) ? (object)int.Parse(A(2)) : F(A(2))); } break;
          case "hideui": Game.Opt.hideUi = A(1) != "0"; break;
          case "aim": g.StopAllCoroutines(); if (A(1) == "off") hold = false; else { hold = true; ha = F(A(1)) * Math.PI / 180; hp = F(A(2)); } break;
          case "tech": Tech(int.Parse(A(1)), A(2) != "0"); break;
          case "gfx": wait = Gfx(A(1)); break;
          case "cover": CameraRig.I.Cover = new Vector4(0, 0, F(A(1)), F(A(2))); break;
          case "zoom": CameraRig.I.UserZoom = F(A(1)); break;
          case "cam": { var r = CameraRig.I; if (A(1) == "off") r.Manual = false; else { float x = F(A(1)), y = F(A(2)), h = F(A(3)), le = (w.Length > 4 ? F(A(4)) : r.Lean) * Mathf.Deg2Rad, d = h / Mathf.Tan(14 * Mathf.Deg2Rad); r.Manual = true; r.ManualFov = 28; r.ManualLook = new Vector3(x, y, 0); r.ManualPos = new Vector3(x, y - Mathf.Sin(le) * d, -Mathf.Cos(le) * d); } } break;
          case "phase": g.SetPhase((Phase)Enum.Parse(typeof(Phase), A(1), true)); break;
          case "film": wait = Film(A(1), F(A(2)), w.Length > 3 ? int.Parse(A(3)) : 30); break;
          case "ui": OnUi?.Invoke(c.Substring(2).Trim()); break;
          case "state": Say("state " + State()); break;
          case "perf": wait = Perf(F(A(1))); break;
          case "save": g.NoSave = false; g.Save(); break;
          case "check": if (Mathf.Abs((float)(F(A(2)) - Val(A(1)))) > 1e-6 + Mathf.Abs(F(A(2))) * .001f) { ok = false; notes.Add("check failed " + c + " is " + Val(A(1))); Say("note check failed " + c + " is " + Val(A(1))); } break;
          case "quit": Report(ok); if (Application.platform != RuntimePlatform.WebGLPlayer) Application.Quit(ok && g.Exceptions == 0 ? 0 : 1); yield break;
          default: Say("note unknown " + c); break;
        }
      } catch (Exception e) { ok = false; notes.Add(c + ": " + e.Message); Debug.LogException(e); }
      if (wait != null) yield return wait; else yield return null;
    }
    Report(ok);
  }
  bool hold; double ha, hp;
  void LateUpdate() { if (hold && Game.I.Phase == Phase.Play) { var g = Game.I; g.Aiming = true; g.AimNow = g.Sim.Aim(ha, g.Sim.Snap(ha, hp)); g.Hand = new Vector2(-(float)Math.Cos(ha), -(float)Math.Sin(ha)) * (float)hp; } }
  double Val(string k) { var s = Game.I.Sim; switch (k) { case "comets": return s.S.comets.Count; case "winds": return s.S.winds; case "act": return s.S.act; case "exceptions": return Game.I.Exceptions; case "wires": return s.S.wires; case "finished": return s.S.finished ? 1 : 0; default: return -1; } }
  void Report(bool ok) { Say("report {\"ok\":" + (ok && Game.I.Exceptions == 0 ? "true" : "false") + ",\"exceptions\":" + Game.I.Exceptions + ",\"last\":\"" + Game.I.LastException.Replace("\\", "/").Replace("\"", "'").Replace("\n", " | ").Replace("\r", "") + "\",\"state\":" + State() + ",\"notes\":\"" + string.Join(" / ", notes).Replace("\"", "'") + "\"}"); Say("done " + (ok && Game.I.Exceptions == 0 ? "0" : "1")); }
  static string N(double d) => d.ToString("0.###", CultureInfo.InvariantCulture);
  public static string State() { var s = Game.I.Sim; return "{\"act\":" + s.S.act + ",\"winds\":" + s.S.winds + ",\"glint\":" + N(s.Glint) + ",\"perSecond\":" + N(s.PerSecond) + ",\"comets\":" + s.S.comets.Count + ",\"wires\":" + s.S.wires + ",\"parts\":" + s.S.parts.Count + ",\"keys\":" + s.S.keys.Count + ",\"found\":" + s.S.found.Count + ",\"played\":" + N(s.S.totalPlayed) + ",\"phase\":\"" + Game.I.Phase + "\",\"finished\":" + (s.S.finished ? "true" : "false") + ",\"exceptions\":" + Game.I.Exceptions + "}"; }
  IEnumerator Wait(float s) { float t = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < t) yield return null; }
  IEnumerator Until(Func<bool> f, float max) { float t = Time.realtimeSinceStartup + max, say = 0; while (!f() && Time.realtimeSinceStartup < t) { if ((say -= Time.unscaledDeltaTime) < 0) { say = 5; Say("at " + State()); } yield return null; } if (!f()) notes.Add("timed out"); }
  IEnumerator Shot(string name) {
    if (Application.platform == RuntimePlatform.WebGLPlayer) { yield return null; Say("shot " + name); yield return Wait(.8f); yield break; }
    yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply(); Directory.CreateDirectory(outDir); File.WriteAllBytes(Path.Combine(outDir, name + ".png"), t.EncodeToPNG()); Destroy(t); Say("shot " + name);
  }
  /// Even frames for video however slow the machine is, and a list of every note with its time, so the sound can be mixed afterwards from the same samples.
  IEnumerator Film(string name, float sec, int fps) {
    string d = Path.Combine(outDir, name); Directory.CreateDirectory(d); var log = new StringBuilder(); double start = Game.I.Sim.Now; int f = 0; Action<Ev, double> h = (e, t) => log.Append(N((e.t - start) / Game.I.Rate + Game.Lead)).Append(' ').Append(e.kind).Append(' ').Append(e.midi).Append(' ').Append(N(e.vel)).Append(' ').Append(N(e.pos.x)).Append(' ').Append(e.world).Append(' ').Append(e.n).Append('\n');
    Game.OnScheduled += h; Game.Fixed = 1f / fps; Time.captureFramerate = fps; yield return null; start = Game.I.Sim.Now; var t2 = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
    for (; f < sec * fps; f++) { yield return new WaitForEndOfFrame(); if (t2.width != Screen.width || t2.height != Screen.height) t2 = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t2.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); File.WriteAllBytes(Path.Combine(d, f.ToString("00000") + ".jpg"), t2.EncodeToJPG(94)); yield return null; }
    Game.OnScheduled -= h; Game.Fixed = 0; Time.captureFramerate = 0; File.WriteAllText(Path.Combine(d, "notes.txt"), log.ToString()); Say("film " + name + " " + f + " frames");
  }
  IEnumerator Gfx(string prefix) { for (int i = 1; i <= 12; i++) { Tech(i, true); yield return Wait(.35f); yield return Shot(prefix + i.ToString("00") + "_on"); Tech(i, false); yield return Wait(.35f); yield return Shot(prefix + i.ToString("00") + "_off"); Tech(i, true); } }
  static void Tech(int i, bool on) { TechSet?.Invoke(i, on); } public static Action<int, bool> TechSet;
  IEnumerator Perf(float s) { float t = Time.realtimeSinceStartup + s; int n = 0; float worst = 0, a = Time.realtimeSinceStartup; long m0 = GC.GetTotalMemory(false); while (Time.realtimeSinceStartup < t) { yield return null; n++; if (n > 3) worst = Mathf.Max(worst, Time.unscaledDeltaTime); } float d = Time.realtimeSinceStartup - a; Say("perf fps " + N(n / d) + " worst " + N(worst * 1000) + " ms, managed " + (GC.GetTotalMemory(false) - m0) / 1024 + " KB grown, comets " + Game.I.Sim.S.comets.Count); }
  /// Every part of the trays before this act and some of this one, a sky with comets in it: a plausible middle of the act for pictures.
  public static void Act(Sim s, int act, int comets) {
    s.S.act = act; s.S.winds = new[] { 0, 0, 1, 3, 5, 7 }[act]; foreach (var p in Catalog.Parts) if (p.tray <= act && !s.S.parts.Contains(p.id) && p.id != "oldice") { s.S.glint += s.Cost(p.id) + 1; if (!s.Buy(p.id)) { s.S.glint += 1e30; s.Buy(p.id); s.S.glint = 0; } }
    s.S.glint = 0; s.Events.Clear(); Fill(s, comets);
  }
  public static void Fill(Sim s, int n) { s.S.wires = Math.Max(s.S.wires, n); var r = new System.Random(7); int guard = 0; while (s.S.comets.Count < n && guard++ < n * 4) { int want = s.S.act <= 1 ? 6 + r.Next(16) : s.S.act == 2 ? 6 + r.Next(30) : 8 + r.Next(50); if (s.BestAim(want, out double a, out double p)) { s.Throw(a + (r.NextDouble() - .5) * .9, p); for (int i = 0; i < 40; i++) s.Step(.5); } else for (int i = 0; i < 4; i++) s.Step(.5); } s.Events.Clear(); }
}
}
