using System; using System.Collections.Generic; using System.Globalization; using LongWay.Core; using UnityEngine;
namespace LongWay {
public enum Phase { Title, Play, Winding, Ending, Credits }

[Serializable] public class Options {
  public float music = .8f, sfx = .9f, shake = 1f, flashes = 1f, textSize = 1f; public int quality = -1; public bool reducedMotion, colourSafe, notation; [NonSerialized] public bool hideUi;
}

/// Owns the rules, steps them, keeps time with the audio clock, saves, and tells everyone what happened exactly when it should be seen and heard.
[DefaultExecutionOrder(-100)]
public sealed class Game : MonoBehaviour {
  public static Game I; public static Options Opt = new Options();
  public static event Action<Ev> OnEvent; public static event Action<Ev, double> OnScheduled; public static event Action<Phase> OnPhase; public static event Action OnNewSim;
  public Sim Sim; public bool Paused; public float TimeScale = 1; public Phase Phase { get; private set; }
  public bool Aiming; public AimInfo AimNow; public Vector2 Hand; public AwayReport AwayPending; public bool FirstRun; public string Version => Application.version;
  public static float Fixed; public static float Dt => Fixed > 0 ? Fixed : Mathf.Min(Time.unscaledDeltaTime, .25f);     // real seconds this frame. While filming every frame lasts the same
  public const double Lead = 0.075;                                   // events are seen and heard this long after the rules decide them, so sound can be scheduled exactly
  public double ViewTime => Sim.Now;                                  // draw comets and worlds at this time
  public double Rate = 1;                                             // sim seconds per real second right now
  readonly List<Ev> queue = new List<Ev>(256); double saveIn = 6, dspBase; bool dspSet; float hidden; public bool NoSave; public int Exceptions; public string LastException = "";

  void Awake() {
    I = this; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception) { Exceptions++; LastException = m + "\n" + s; } };
    Application.targetFrameRate = Application.isMobilePlatform ? 60 : -1; QualitySettings.vSyncCount = Application.platform == RuntimePlatform.WebGLPlayer ? 0 : 1; Application.runInBackground = true; Screen.sleepTimeout = SleepTimeout.NeverSleep;
    CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; LoadOpt();
    string t = null; try { t = Store.Read(); } catch (Exception e) { Debug.LogWarning("SAVE unreadable: " + e.Message); }
    Sim s = null; if (!string.IsNullOrEmpty(t)) s = TryLoad(t); if (s == null) { t = Store.ReadBackup(); if (!string.IsNullOrEmpty(t)) s = TryLoad(t); }
    FirstRun = s == null; Sim = s ?? Sim.New((ulong)DateTime.UtcNow.Ticks);
    if (!FirstRun) Return();
    Phase = Phase.Title;
  }
  static Sim TryLoad(string t) { try { return Sim.Load(t); } catch (Exception e) { Debug.LogWarning("SAVE rejected: " + e.Message); return null; } }
  void Return() {                                                     // time away, credited in full up to the cap. A clock set backwards counts as no time at all
    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); double s = Sim.S.savedAtUnix > 0 ? now - Sim.S.savedAtUnix : 0; Sim.S.savedAtUnix = now;
    if (s > 90 && Sim.S.comets.Count > 0) { try { AwayPending = Sim.Away(s); } catch (Exception e) { Debug.LogException(e); } }
  }
  public void SetPhase(Phase p) { if (p == Phase) return; Phase = p; OnPhase?.Invoke(p); if (p == Phase.Play) Save(); }
  public void SwapSim(Sim s) { Sim = s; queue.Clear(); Aiming = false; AwayPending = null; OnNewSim?.Invoke(); }

  void Update() {
    float dt = Dt; if (!Paused && Phase != Phase.Winding) Advance(dt * TimeScale); else SyncClock(0);
    Dispatch(); if ((saveIn -= Dt) <= 0) { saveIn = 12; Save(); }
  }
  double lastNow;
  void Advance(double dt) {
    double a = Sim.Now; int n = Math.Max(1, (int)Math.Ceiling(dt / 0.05)); for (int i = 0; i < n; i++) Sim.Step(dt / n);
    double real = Math.Max(1e-5, Dt); Rate = (Sim.Now - a) / Math.Max(1e-6, Math.Min(real, .25)); SyncClock(Sim.Now); Drain();
  }
  // A smoothed line between the rules' clock and the audio clock: even steps, corrected slowly, jumped only after a real gap.
  void SyncClock(double now) { double want = AudioSettings.dspTime - now / Math.Max(.01, Rate); if (!dspSet || Math.Abs(want - dspBase) > .12) { dspBase = want; dspSet = true; } else dspBase += (want - dspBase) * .04; }
  public double DspOf(double simT) => dspBase + (simT + Lead) / Math.Max(.01, Rate);
  void Drain() {
    var ev = Sim.Events; for (int i = 0; i < ev.Count; i++) { var e = ev[i]; if (e.t < Sim.Now - 1 || e.t > Sim.Now + 60) e.t = Sim.Now; if (TimeScale <= 4) try { OnScheduled?.Invoke(e, DspOf(e.t)); } catch (Exception x) { Debug.LogException(x); } queue.Add(e); }
    ev.Clear();
  }
  void Dispatch() {
    int w = 0; double now = Sim.Now; for (int i = 0; i < queue.Count; i++) { var e = queue[i]; if (e.t + Lead <= now || Paused || Phase == Phase.Winding) Raise(e); else queue[w++] = e; }
    queue.RemoveRange(w, queue.Count - w);
  }
  void Raise(Ev e) {
    if (OnEvent != null) foreach (Action<Ev> h in Handlers()) try { h(e); } catch (Exception x) { Debug.LogException(x); }
    if (e.kind == EvKind.LastThrow) SetPhase(Phase.Ending);
  }
  Delegate[] hs; Action<Ev> hsOf; Delegate[] Handlers() { if (hsOf != OnEvent) { hsOf = OnEvent; hs = OnEvent.GetInvocationList(); } return hs; }

  // --- doing things
  public void WindNow(string mode) { Sim.Wind(mode); Drain(); Dispatch(); Save(); }
  public void Skip() { }
  public void Save() { if (NoSave || Sim == null) return; try { Sim.S.savedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); Store.Write(Sim.Save()); } catch (Exception e) { Debug.LogException(e); } }
  public string ExportText() => Store.Pack(Sim.Save());
  public bool ImportText(string t) { try { var s = Sim.Load(Store.Unpack(t.Trim())); SwapSim(s); Save(); SetPhase(Phase.Play); return true; } catch (Exception e) { Debug.LogWarning("IMPORT rejected: " + e.Message); return false; } }
  public void ResetAll() { Store.Clear(); FirstRun = true; SwapSim(Sim.New((ulong)DateTime.UtcNow.Ticks)); Save(); SetPhase(Phase.Title); }

  void OnApplicationPause(bool p) { if (p) { Save(); hidden = Time.realtimeSinceStartup; } }
  void OnApplicationFocus(bool f) { if (!f) Save(); }
  void OnApplicationQuit() => Save();
  /// Web page or tab hidden: the page calls this through SendMessage. Coming back credits the time.
  public void Hidden(string s) { if (s == "1") { Save(); hiddenAt = DateTime.UtcNow; } else if (hiddenAt != default) { double sec = (DateTime.UtcNow - hiddenAt).TotalSeconds; hiddenAt = default; if (sec > 90) Return(); else if (sec > 2 && !Paused && Phase == Phase.Play) { try { Sim.Away(sec); } catch (Exception e) { Debug.LogException(e); } } dspSet = false; } } DateTime hiddenAt;

  static void LoadOpt() { try { var t = PlayerPrefs.GetString("opt", ""); if (t != "") Opt = JsonUtility.FromJson<Options>(t) ?? new Options(); } catch { Opt = new Options(); } }
  public static void SaveOpt() { PlayerPrefs.SetString("opt", JsonUtility.ToJson(Opt)); PlayerPrefs.Save(); }
}
}
