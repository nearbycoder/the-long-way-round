using System; using System.Collections.Generic; using LongWay.Core; using UnityEngine; using UnityEngine.InputSystem;
namespace LongWay {
/// Plays the machine. Every note is a recorded sample, scheduled on the audio clock; every level is decided here (browsers have no mixer).
[DefaultExecutionOrder(-50), UnityEngine.Scripting.Preserve]
public sealed class Conductor : MonoBehaviour {
  public static Conductor I;
  // ---- instruments: one sample every four semitones. trim brings each voice to the same loudness
  sealed class Voice { public AudioClip[] clip; public int[] midi; public float trim; public int lo, hi, id; }
  readonly Dictionary<string, Voice> voices = new Dictionary<string, Voice>(); readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
  static readonly (string name, float trim)[] Trims = { ("celesta", .95f), ("glass", .66f), ("kalimba", 1.0f), ("bell", 1.0f), ("harp", 1.0f), ("bowl", .66f), ("choir", .8f), ("musicbox", 1.0f) };
  const int PoolN = 44, Notes = 0, Hands = 1, Shelf = 2;
  sealed class Slot { public AudioSource s, old; public float oldVol, oldStep; public double t0, t1; public float vol, first, prio, pan; public int kind, key; }
  readonly Slot[] pool = new Slot[PoolN]; readonly int[] recentKey = new int[64]; readonly double[] recentAt = new double[64]; readonly Slot[] recentSlot = new Slot[64]; int recentN;
  static readonly bool Web = Application.platform == RuntimePlatform.WebGLPlayer;
  bool open; float gestureAt = -1; double now, lastDsp; float lastReal, busy, sting, music, sfx, musicWas, sfxWas; int live; System.Random rnd = new System.Random(7);
  float Rnd(float a, float b) => a + (b - a) * (float)rnd.NextDouble();

  // ---- the player's hand
  AudioSource stretch0, stretch1; double stretchNext; float pullPower, pullLast, pullMove, stretchVol, pullAt = -9; int pullStep = -1; int ratchetN;
  // ---- the lost worlds
  const int HumN = 7; readonly AudioSource[] humA = new AudioSource[HumN], humB = new AudioSource[HumN]; readonly double[] humNext = new double[HumN]; readonly float[] humVol = new float[HumN], humPan = new float[HumN], humWant = new float[HumN]; float humAt = -9;

  public bool Unlocked => open; public int Playing { get { int n = 0; foreach (var p in pool) if (p.t1 > now && p.t0 <= now) n++; return n; } }
  public int Scheduled, Merged, Dropped, Stolen, Late;                       // for tests

  void Awake() {
    if (I != null && I != this) { Destroy(this); return; } I = this;
    foreach (var l in FindObjectsByType<AudioListener>(FindObjectsInactive.Include)) l.enabled = false;           // one pair of ears, at the origin of its own quiet room: panning never depends on the camera
    transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); gameObject.AddComponent<AudioListener>();
    foreach (var c in Resources.LoadAll<AudioClip>("audio")) clips[c.name] = c;
    foreach (var (n, trim) in Trims) {
      var v = new Voice { trim = trim }; var cl = new List<AudioClip>(); var ms = new List<int>();
      for (int m = 24; m < 110; m++) if (clips.TryGetValue("ins_" + n + "_" + m, out var c)) { cl.Add(c); ms.Add(m); }
      if (cl.Count == 0) { Debug.LogWarning("AUDIO no samples for " + n); continue; } v.clip = cl.ToArray(); v.midi = ms.ToArray(); v.lo = ms[0] - 3; v.hi = ms[ms.Count - 1] + 3; v.id = voices.Count + 1; voices[n] = v;
    }
    for (int i = 0; i < PoolN; i++) pool[i] = new Slot { s = Source("voice" + i), old = Source("voice" + i) };
    stretch0 = Source("stretch"); stretch1 = Source("stretch"); for (int i = 0; i < HumN; i++) { humA[i] = Source("hum"); humB[i] = Source("hum"); }
    dark = new Deck(this, "bed_dark");
    Game.OnScheduled += Hear; Game.OnPhase += OnPhase; Game.OnNewSim += OnNew; now = lastDsp = AudioSettings.dspTime; lastReal = Time.realtimeSinceStartup;
    if (Game.I && !Game.I.GetComponent<Ears>()) Game.I.gameObject.AddComponent<Ears>();
    if (!Web) open = true;
#if DEVELOPMENT_BUILD && !UNITY_WEBGL
    if (!string.IsNullOrEmpty(Tape.Path)) gameObject.AddComponent<Tape>();
#endif
  }
  void OnDestroy() { if (I != this) return; Game.OnScheduled -= Hear; Game.OnPhase -= OnPhase; Game.OnNewSim -= OnNew; I = null; }
  AudioSource Source(string n) {
    var o = new GameObject(n); o.transform.SetParent(transform, false); o.transform.localPosition = Vector3.forward; var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = false; s.dopplerLevel = 0; s.bypassReverbZones = true; s.priority = 64;
    s.spatialBlend = Web ? 1 : 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 500; s.maxDistance = 1000; s.spread = 0; return s;
  }
  void Pan(AudioSource s, float pan) { pan = Mathf.Clamp(pan, -.9f, .9f); if (Web) s.transform.localPosition = new Vector3(pan, 0, Mathf.Sqrt(1 - pan * pan)); else s.panStereo = pan * .85f; }      // the browser build has no stereo pan, only positions

  // ---- one sound
  Slot Take(double at, float vol, float prio, int kind) {
    Slot best = null; float low = float.MaxValue;
    for (int i = 0; i < PoolN; i++) {
      var p = pool[i]; if (p.t1 <= now) { best = p; low = -1; break; }
      float left = p.t0 > now ? 1.2f : (float)((p.t1 - now) / (p.t1 - p.t0)); float w = p.vol * left * left * (.4f + p.prio); if (w < low) { low = w; best = p; }
    }
    if (low > vol * (.4f + prio)) { Dropped++; return null; } if (low >= 0) { Stolen++; Yield(best); } return best;
  }
  /// A stolen note is not cut, it is let go: its source fades for a tenth of a second while the slot's other source takes the new note.
  void Yield(Slot p) {
    var o = p.old; if (p.oldVol > 0) o.Stop(); p.old = p.s; p.s = o; p.oldVol = 0; if (p.t0 >= now || p.old.volume <= .0005f) { p.old.Stop(); return; } p.oldVol = p.old.volume; p.oldStep = p.oldVol / .1f;
  }
  void Fades(float dt) {
    bool turned = music != musicWas || sfx != sfxWas; musicWas = music; sfxWas = sfx; live = 0;
    foreach (var p in pool) {
      if (p.oldVol > 0) { p.oldVol -= p.oldStep * dt; if (p.oldVol <= 0) { p.oldVol = 0; p.old.Stop(); } else p.old.volume = p.oldVol; }
      if (p.t1 > now) { live++; if (turned) p.s.volume = p.vol * (p.kind == Hands ? sfx : music); }                 // the sliders are heard at once, also by notes still ringing
    }
  }
  Slot Play(AudioClip c, double at, float vol, float pitch, float pan, int kind, float prio = .5f, int key = 0) {
    if (!open || c == null || vol < .004f) return null; if (Web && c.loadState != AudioDataLoadState.Loaded) { if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); return null; }      // a browser decodes sounds after the start: one that is not ready yet has no length and is left out
    if (at < now) Late++; at = Math.Max(at, now + .004); vol = Mathf.Clamp01(vol); var p = Take(at, vol, prio, kind); if (p == null) return null;
    pitch = Mathf.Clamp(pitch, .3f, 3.2f); p.t0 = at; p.t1 = at + c.length / pitch + .03; p.vol = p.first = vol; p.prio = prio; p.kind = kind; p.key = key; p.pan = pan;
    p.s.clip = c; p.s.pitch = pitch; p.s.volume = vol * (kind == Hands ? sfx : music); Pan(p.s, pan); p.s.PlayScheduled(at); Scheduled++; return p;
  }
  /// A note on an instrument. Identical notes on the same tick become one, a little louder. At most a dozen notes start together.
  public void Note(string voice, int midi, double at, float vol, float pan = 0, int kind = Notes, float prio = .5f) {
    if (!open || !voices.TryGetValue(voice ?? "glass", out var v) && !voices.TryGetValue("glass", out v)) return;
    while (midi > v.hi) midi -= 12; while (midi < v.lo) midi += 12; int key = v.id * 1000 + midi, together = 0; float crowd = 1f / Mathf.Sqrt(1 + .9f * Mathf.Max(0, busy - 3));      // measured with 400 comets: this keeps the full machine 4 dB below clipping
    for (int i = 0; i < 64; i++) if (Math.Abs(recentAt[i] - at) < .03) {
      if (recentKey[i] == key && recentSlot[i] != null && recentSlot[i].key == key) { var q = recentSlot[i]; float more = vol * v.trim * crowd; q.vol = Mathf.Min(1, Mathf.Max(q.vol, Mathf.Min(q.first * 1.25f, Mathf.Sqrt(q.vol * q.vol + more * more * .25f)))); q.s.volume = q.vol * music; busy += vol * .2f; Merged++; return; }
      if (recentKey[i] != 0) together++;
    }
    float full = Mathf.Clamp01((live - PoolN * .5f) / (PoolN * .4f)); if (together >= (kind == Shelf ? Mathf.Lerp(6, 1.5f, full) : Mathf.Lerp(12, prio >= .7f ? 4 : 2, full))) { Dropped++; return; }          // a full machine thins its chords instead of cutting its notes short
    int b = 0; for (int i = 1; i < v.midi.Length; i++) if (Mathf.Abs(v.midi[i] - midi) < Mathf.Abs(v.midi[b] - midi)) b = i;
    crowd /= 1 + .10f * together; float hum = Rnd(.92f, 1.06f);
    var s = Play(v.clip[b], at + rnd.NextDouble() * .005, vol * v.trim * crowd * hum * (kind == Shelf ? 1 : 1 - .45f * Mathf.Clamp01(sting)), Mathf.Pow(2, (midi - v.midi[b] + Rnd(-.025f, .025f)) / 12f), pan, kind, prio, key);
    if (s != null) { recentKey[recentN] = key; recentAt[recentN] = at; recentSlot[recentN] = s; recentN = (recentN + 1) & 63; busy += vol * (kind == Shelf ? .35f : 1); }
  }
  static readonly HashSet<string> Tuned = new HashSet<string> { "click", "wirebend", "lift", "wire", "key", "pins", "postcard", "doorbell", "guest", "caught", "found", "swell", "last", "ping", "ready", "eight", "act", "everyone", "bye", "swap", "throw", "throw_big", "bounce" };
  readonly Dictionary<string, double> lastSfx = new Dictionary<string, double>();
  void Sfx(string n, double at, float vol = 1, float pitch = 1, float pan = 0, float gap = .05f, float prio = .8f) {
    if (!open || !clips.TryGetValue("sfx_" + n, out var c)) return; if (lastSfx.TryGetValue(n, out var t) && Math.Abs(at - t) < gap) return; lastSfx[n] = at;
    Play(c, at, vol * .95f, pitch * (Tuned.Contains(n) ? RootPitch : Rnd(.96f, 1.04f)), pan, Hands, prio);
  }

  // ---- keys and roots
  Mode mode; string modeId; int root = 50; float RootPitch = 1;
  void FindMode() {
    var g = Game.I; if (g == null || g.Sim == null) return; var id = g.Sim.S.mode; if (id == modeId && mode != null) return; modeId = id; mode = null; foreach (var m in Catalog.Modes) if (m.id == id) mode = m;
    if (mode == null) return; int d = ((mode.root - 50) % 12 + 18) % 12 - 6; root = 50 + d; RootPitch = Mathf.Pow(2, d / 12f); shelfKey = null;
  }
  /// The nearest note that belongs to the scale being played now: old cylinders and strangers join in without a wrong note.
  int InScale(int midi) {
    if (mode == null) return midi; for (int d = 0; d < 7; d++) for (int s = -1; s <= 1; s += 2) { int m = midi + d * s, pc = ((m - mode.root) % 12 + 12) % 12; foreach (int k in mode.scale) if (((k % 12) + 12) % 12 == pc) return m; } return midi;
  }

  // ---- what the machine does, heard
  static float PanOf(V2 p) => Mathf.Clamp((float)(p.x / (Math.Abs(p.x) + 16)), -.8f, .8f);
  static float Near(V2 p) { float d = (float)p.Len; return 1 / (1 + d * d / 2600f); }                 // far things are quieter, never silent
  void Hear(Ev e, double at) {
    if (!open) return; now = AudioSettings.dspTime; FindMode(); if (double.IsNaN(at) || at < now - .5 || at > now + 6) at = now + .02; float pan = PanOf(e.pos), v = Mathf.Clamp01(e.vel);
    switch (e.kind) {
      case EvKind.Throw: { bool arm = false; var cs = Game.I.Sim.S.comets; for (int i = cs.Count - 1; i >= 0 && i > cs.Count - 9; i--) if (cs[i].id == e.id) arm = cs[i].byArm; Sfx(v > .8f ? "throw_big" : "throw", at, (arm ? .22f : .5f) + (arm ? .15f : .45f) * v, 1, Game.I.Hand.x * .02f, .09f); break; }
      case EvKind.Pass: { string vo = World(e.world)?.voice ?? "glass"; Note(vo, e.midi, at, (.16f + .5f * v) * Near(e.pos), pan, Notes, .3f); if (e.n == 1) Note("glass", e.midi + 12, at + .012, .10f * Near(e.pos), -pan, Notes, .1f); break; }
      case EvKind.Home: {
        float a = .34f + .45f * v; float p = Rnd(-.22f, .22f); if (e.key == "away") { pan = PanOf(e.pos); p = pan; a *= .6f; } if (e.key == "light") { a = .9f; Note("harp", e.midi - 12, at, .5f, -p); Note("musicbox", e.midi + 12, at + .125, .3f, p); }
        Note("celesta", e.midi, at, a, p, Notes, .9f); if (e.m == 1) Note("musicbox", e.midi + 12, at + .008, .13f, -p, Notes, .2f); if (e.n >= 3) Note("harp", e.midi - 12, at + .004, .12f + .03f * Mathf.Min(6, e.n), p * .5f, Notes, .4f); break; }
      case EvKind.Visit: Note("celesta", e.midi, at, .42f, 0, Notes, .7f); Note("glass", e.midi, at + .01, .16f, .2f, Notes, .3f); break;
      case EvKind.Settle: Sfx("wirebend", at, .62f, 1, -.1f, .2f); Note("glass", e.midi, at + .42, .45f, 0, Notes, .7f); if (e.m >= 0) Note("glass", InScale(e.midi + 7), at + .545, .34f, .2f, Notes, .6f); break;
      case EvKind.Swap: Sfx("swap", at, .6f); Note("celesta", e.midi, at + .18, .5f); break;
      case EvKind.Lost: { bool sun = e.key != null && e.key.IndexOf("sun", StringComparison.OrdinalIgnoreCase) >= 0 || e.pos.Len < 3.2; if (sun) Sfx("burn", at, e.n == 1 ? .8f : .45f, 1, pan, .15f); else if (e.world >= 0) { Note("bowl", e.midi, at, .3f, pan); Sfx("no", at, .5f, .9f, pan, .15f); } if (e.n == 1) Sfx("postcard", at + .35, .8f, 1, 0, .4f); else if (!sun) Sfx("page", at, .4f, .9f, pan, .3f); break; }
      case EvKind.Skip: Sfx("bounce", at, .7f, 1, pan); break;
      case EvKind.Gems: Sfx(rnd.Next(3) switch { 0 => "gem_1", 1 => "gem_2", _ => "gem_3" }, at + .02, .42f * Near(e.pos), RootPitch, pan, .12f, .2f); break;
      case EvKind.Ring: Note("harp", e.midi, at, .3f + .35f * v, pan + (e.n - 3) * .07f, Notes, .4f); break;
      case EvKind.RoundTrip: Note("bell", e.midi, at, .5f, pan, Notes, .6f); for (int i = 0; i < 4; i++) Note("harp", InScale(e.midi + (i * 7) / 2), at + i * .0625, .34f, pan * (1 - i * .4f), Notes, .4f); break;
      case EvKind.Eight: Sfx("eight", at, .75f, 1, 0, .3f); Note("choir", e.midi, at, .3f, 0); break;
      case EvKind.Split: Sfx("crack", at, .65f, 1, pan, .08f); break;
      case EvKind.Tail: Note("kalimba", e.midi > 0 ? e.midi : InScale(root + 24), at, .16f, pan, Notes, .1f); break;
      case EvKind.Bell: Sfx("doorbell", at, .55f, 1, .25f, .4f); break;
      case EvKind.Buy: Sfx("lift", now, .7f, 1, 0, .6f); Sfx("screw", now + .62, .85f, 1, 0, .4f); break;
      case EvKind.Wire: Sfx("wire", now, .8f, 1, 0, .06f); break;
      case EvKind.GuestIn: Sfx("guest", at, .7f, 1, pan, 1); break;
      case EvKind.GuestCaught: Sfx("caught", at, .85f, 1, pan, .3f); break;
      case EvKind.KeyReady: Sfx("ready", at, .85f, 1, 0, 1); break;
      case EvKind.Wound: Sfx("pins", now, .8f, 1, 0, 1); break;
      case EvKind.Act: Sfx("act", now + .1, 1, 1, 0, 2); sting = 1.2f; break;
      case EvKind.Ping: Sfx("ping", at, .45f + .5f * v, Mathf.Pow(2, (((e.midi - root) % 12 + 18) % 12 - 6) / 12f), pan, .1f); Note("choir", e.midi, at + .02, .25f + .5f * v, pan, Notes, .9f); break;
      case EvKind.Found: Sfx("found", at, 1, 1, pan * .4f, 1); Note("choir", e.midi, at + .5, .7f, pan, Notes, 1); Note("celesta", e.midi + 12, at + 1, .6f, 0, Notes, 1); sting = 1.5f; break;
      case EvKind.Everyone: Sfx("everyone", at, .9f, 1, 0, .5f); break;
      case EvKind.LastReady: Sfx("swell", now, .8f, 1, 0, 2); sting = .8f; break;
      case EvKind.LastThrow: Sfx("last", now, 1, 1, 0, 2); sting = 2.5f; endAt = now; break;
    }
  }
  World World(int i) { var w = Game.I.Sim.Worlds; return i >= 0 && i < w.Count ? w[i] : null; }

  // ---- called by the hand and the drawer
  static readonly Dictionary<string, string> Alias = new Dictionary<string, string> {
    {"open","drawer_open"},{"drawer","drawer_open"},{"draweropen","drawer_open"},{"close","drawer_close"},{"drawerclose","drawer_close"},{"buy","lift"},{"part","lift"},{"partlift","lift"},{"pick","lift"},{"fit","screw"},{"install","screw"},{"screwin","screw"},{"wirebuy","wire"},{"buywire","wire"},{"bend","wirebend"},
    {"press","tap"},{"button","tap"},{"toggle","tap"},{"select","tap"},{"back","tap"},{"slider","hover"},{"focus","hover"},{"tick","hover"},{"over","hover"},{"deny","no"},{"error","no"},{"cant","no"},{"locked","no"},{"poor","no"},{"tab","page"},{"tray","page"},{"letter","page"},{"note","page"},{"paper","page"},{"turnpage","page"},{"card","postcard"},{"stamp","postcard"},
    {"wind","key"},{"keyturn","key"},{"turnkey","key"},{"turn","key"},{"cylinder","pins"},{"pin","pins"},{"bell","doorbell"},{"ice","crack"},{"icecrack","crack"},{"gem","gem_1"},{"gems","gem_2"},{"letgo","bye"},{"release","bye"},{"goodbye","bye"},{"dim","lamp"},{"lampdown","lamp"},{"keyready","ready"},{"skip","bounce"},{"lost","burn"},{"whoosh","throw"},{"cancel","ratchet_3"},{"ratchet","ratchet_1"},{"lastthrow","last"},{"swapped","swap"},{"use","swap"} };
  public void Ui(string n) {
    if (string.IsNullOrEmpty(n)) return; Touch(); now = AudioSettings.dspTime; if (n.StartsWith("sfx_")) n = n.Substring(4); if (!clips.ContainsKey("sfx_" + n)) { var k = n.ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(" ", ""); if (!Alias.TryGetValue(k, out n)) n = clips.ContainsKey("sfx_" + k) ? k : "tap"; }
    FindMode(); if (n == "lift") { if (lastSfx.TryGetValue("lift", out var t) && now - t < .6) return; } Sfx(n, now + .005, n == "hover" ? .8f : .85f, 1, 0, n == "hover" ? .035f : .06f, 1);
  }
  /// Call every frame while pulling. power 0..1; click = the click wheel passed a whole tooth.
  public void Pull(float power, bool click) {
    Touch(); now = AudioSettings.dspTime; FindMode(); float d = power - pullLast; if (Time.unscaledTime - pullAt > .2f) { d = 0; pullStep = Mathf.RoundToInt(power * 26); pullMove = 0; } pullAt = Time.unscaledTime; pullLast = pullPower = power;
    pullMove = Mathf.Max(pullMove, Mathf.Min(1, Mathf.Abs(d) * 22)); int st = Mathf.RoundToInt(power * 26);
    if (click) Sfx("click", now + .004, .5f + .4f * power, .78f + .62f * power, 0, .03f, 1);
    else if (st != pullStep) Sfx(++ratchetN % 3 == 0 ? "ratchet_1" : ratchetN % 3 == 1 ? "ratchet_2" : "ratchet_3", now + .004, (st > pullStep ? .42f : .24f) + .3f * power, (st > pullStep ? .82f : .7f) + .7f * power, 0, .028f, .9f);
    pullStep = st;
  }
  /// Act V, every frame while aiming: how near this throw will pass each lost world, and on which side.
  public void Hum(float[] near, float[] pan) { if (near == null) return; humAt = Time.unscaledTime; for (int i = 0; i < HumN; i++) { float n = i < near.Length ? Mathf.Clamp01(near[i]) : 0; humWant[i] = n <= .01f ? 0 : .06f + .84f * Mathf.Pow(n, 1.7f); if (pan != null && i < pan.Length) humPan[i] = Mathf.Lerp(humPan[i], pan[i], .3f); } }
  /// The scale, up and home again.
  public void Preview(Mode m) {
    if (m == null) return; Touch(); if (!open) return; StopQueue(); int n = m.scale.Length; for (int i = 0; i <= n; i++) Queue("musicbox", m.root + 24 + (i < n ? m.scale[i] : 12), .05 + i * .14, .6f + .05f * i, -.3f + .6f * i / n);
    double e = .05 + n * .14 + .2; Queue("bell", m.root + 12, e, .5f, 0); Queue("harp", m.root + 12, e, .5f, -.2f); Queue("harp", m.root + 24, e + .05, .4f, .2f); foreach (int s in m.scale) if (s % 12 == 7 || s % 12 == 5) { Queue("glass", m.root + 24 + s, e + .1, .4f, .1f); break; }
  }
  /// A cylinder on its own, at twice the speed it was played (16 seconds). Calling again, Preview or StopCylinder ends it.
  public void PlayCylinder(Cylinder c) { if (c == null) return; Touch(); if (!open) return; StopQueue(); foreach (var p in c.pins) Queue(p.voice == 0 ? "musicbox" : p.voice == 3 ? "bell" : p.voice == 4 ? "harp" : "musicbox", p.midi < 60 && p.voice == 0 ? p.midi + 12 : p.midi, .1 + p.t * K.Tooth * .5, .22f + .4f * p.vel, ((p.midi * 7) % 11 - 5) * .08f); queue.Sort((a, b) => a.at.CompareTo(b.at)); }
  public void StopCylinder() => StopQueue();
  struct Q { public string voice; public int midi; public double at; public float vol, pan; } readonly List<Q> queue = new List<Q>(400); int queueAt;
  void Queue(string v, int m, double dt, float vol, float pan) => queue.Add(new Q { voice = v, midi = m, at = now + dt, vol = vol, pan = pan }); void StopQueue() { queue.Clear(); queueAt = 0; foreach (var p in pool) if (p.t0 > now && p.kind != Hands) { p.s.Stop(); p.t1 = 0; } }

  // ---- beds: each file is one 32 second circle and a little more, faded at both ends. The next copy starts one circle later, so the seam is exact and nothing depends on the browser looping cleanly
  sealed class Deck {
    readonly Conductor c; public string name; public int root; public float vol, want; AudioSource[] s = new AudioSource[2]; double next; int turn; AudioClip clip; bool loaded;
    public Deck(Conductor c, string name) { this.c = c; this.name = name; s[0] = c.Source(name); s[1] = c.Source(name); foreach (var a in s) { a.spatialBlend = 0; a.priority = 0; } c.clips.TryGetValue(name, out clip); root = c.root; }
    public void Tick(float dt, float level, float speed) {
      vol = Mathf.MoveTowards(vol, want, dt * speed); if (clip == null) return;
      if (vol <= 0 && want <= 0) { if (loaded) { s[0].Stop(); s[1].Stop(); if (!clip.preloadAudioData) clip.UnloadAudioData(); loaded = false; next = 0; } return; }
      if (!loaded) { clip.LoadAudioData(); loaded = true; } if (clip.loadState != AudioDataLoadState.Loaded) return;
      float p = Mathf.Pow(2, (root - 50) / 12f); if (next < c.now - .25) next = c.now + .05;                     // first copy, or the machine slept
      if (next < c.now + 1.2) { var a = s[turn ^= 1]; a.Stop(); a.clip = clip; a.pitch = p; a.PlayScheduled(next); next += 32 / p; }
      s[0].volume = s[1].volume = vol * vol * level;
    }
    public void Kill() { foreach (var a in s) { a.Stop(); Destroy(a.gameObject); } if (loaded && clip && !clip.preloadAudioData) clip.UnloadAudioData(); }
    public void Resync() { next = 0; s[0].Stop(); s[1].Stop(); }
  }
  Deck bed, dark; readonly List<Deck> leaving = new List<Deck>(); double endAt = -1; float bedLevel = .5f, shelfLevel = 1;
  void Beds(float dt) {
    var g = Game.I; if (g == null || g.Sim == null) return; int act = Mathf.Clamp(g.Sim.S.act, 1, 5); bool end = Ending(out float et); string want = end ? (et < 62 ? "bed_end" : "bed_1") : "bed_" + act; float dk = Mathf.Clamp01(Shader.GetGlobalFloat("_Dark"));
    if (bed == null || bed.name != want || bed.root != root) { if (bed != null) { bed.want = 0; leaving.Add(bed); } bed = new Deck(this, want); }
    bool aimDark = act == 5 && g.Aiming && Time.unscaledTime - humAt < .3f; bed.want = g.Phase == Phase.Winding ? .62f : g.Paused ? .6f : 1; if (aimDark) bed.want = .5f; dark.want = dk * (end ? 0 : 1);
    float duck = 1 - .34f * Mathf.Clamp01((busy - 1) / 8) - .4f * Mathf.Clamp01(sting) * (end ? 0 : 1); bedLevel = Mathf.Lerp(bedLevel, .9f * duck * (end ? 1.1f : 1), 1 - Mathf.Exp(-dt * (duck < bedLevel ? 5 : 1.2f)));
    float sp = end ? .3f : aimDark ? 1.6f : .33f; bed.Tick(dt, bedLevel * music, sp); dark.root = root; dark.Tick(dt, .8f * music, .4f);
    for (int i = leaving.Count - 1; i >= 0; i--) { leaving[i].Tick(dt, bedLevel * music, .28f); if (leaving[i].vol <= 0) { leaving[i].Kill(); leaving.RemoveAt(i); } }
  }
  bool Ending(out float t) { var p = Game.I.Phase; bool e = p == Phase.Ending || p == Phase.Credits; if (e && endAt < 0) endAt = now; if (!e && endAt >= 0 && now - endAt > 2) endAt = -1; t = e ? (float)(now - endAt) : 0; return e; }

  // ---- the shelf: every cylinder you ever wound goes on playing, quietly, in the scale of today
  sealed class Barrel { public double[] t; public int[] midi; public float[] vel; public int at; public double turn; } readonly List<Barrel> shelf = new List<Barrel>(); object shelfKey; int shelfCount = -1; double shelfTo;
  void ShelfTick() {
    var g = Game.I; if (g == null || g.Sim == null || g.Phase == Phase.Winding || g.Paused || g.TimeScale > 4) return; var list = g.Sim.S.shelf; double sim = g.Sim.Now, len = K.Loop * K.Tooth;
    if (!ReferenceEquals(shelfKey, list) || shelfCount != list.Count) {
      shelfKey = list; shelfCount = list.Count; shelf.Clear(); foreach (var c in list) {
        var ps = new List<PinNote>(c.pins); ps.Sort((a, b) => a.t.CompareTo(b.t)); var b = new Barrel { t = new double[ps.Count], midi = new int[ps.Count], vel = new float[ps.Count], turn = Math.Floor(sim / len) }; int from = 50; foreach (var m in Catalog.Modes) if (m.id == c.mode) from = m.root; int mv = mode != null ? ((mode.root - from) % 12 + 18) % 12 - 6 : 0;
        for (int i = 0; i < ps.Count; i++) { int m = InScale(ps[i].midi + mv); while (m < 66) m += 12; while (m > 98) m -= 12; b.t[i] = ps[i].t * K.Tooth; b.midi[i] = m; b.vel[i] = ps[i].vel; } shelf.Add(b); }
      shelfTo = sim;
    }
    if (shelf.Count == 0) return; bool end = Ending(out float et); double ahead = .25 * Math.Max(.5, g.Rate); if (shelfTo < sim - .5 || shelfTo > sim + 2) shelfTo = sim; double a0 = shelfTo, a1 = sim + ahead; if (a1 <= a0) return; shelfTo = a1;
    int N = shelf.Count, solo = (int)(sim / len) % N;
    for (int k = 0; k < N; k++) {
      var b = shelf[k]; float lv; if (!end) lv = k == solo ? .17f : k == (solo + 1) % N && N > 2 ? .11f : N > 4 ? .035f : .06f; else { float rise = Mathf.Clamp01((et - 3 - k * 4.2f) / 5), fall = k == 0 ? 1 : 1 - Mathf.Clamp01((et - 50 - (N - k) * 1.1f) / 4); lv = (.16f + .3f * Mathf.Clamp01(et / 44) * (et < 56 ? 1 : .7f)) * rise * fall; if (et > 84) lv *= Mathf.Clamp01(1 - (et - 84) / 14); }
      if (lv < .01f || b.t.Length == 0) continue; float pan = N == 1 ? .3f : -.7f + 1.4f * k / (N - 1);
      double c0 = Math.Floor(a0 / len) * len; for (double c = c0; c < a1; c += len) for (int i = Lower(b.t, a0 - c); i < b.t.Length && b.t[i] + c < a1; i++) { if (!end && lv < .1f && (b.midi[i] + i) % 3 != 0) continue; Note("musicbox", b.midi[i], g.DspOf(b.t[i] + c), lv * (.5f + .6f * b.vel[i]), pan, Shelf, end ? .5f : .05f); }
    }
  }
  static int Lower(double[] a, double v) { int lo = 0, hi = a.Length; while (lo < hi) { int m = (lo + hi) >> 1; if (a[m] < v) lo = m + 1; else hi = m; } return lo; }

  // ---- sustained voices
  void Sustain(AudioSource a, AudioSource b, ref double next, AudioClip c, float vol, float pitch, float pan, double circle) {
    if (c == null) return; if (vol < .003f) { if (next > 0) { a.Stop(); b.Stop(); next = 0; } return; } if (c.loadState != AudioDataLoadState.Loaded) { c.LoadAudioData(); return; }
    if (next < now - .2) { next = now + .01; a.Stop(); b.Stop(); } if (next < now + .6) { var s = !a.isPlaying ? a : !b.isPlaying ? b : null; if (s != null) { s.clip = c; s.pitch = pitch; s.PlayScheduled(next); next += circle / pitch; } } a.volume = b.volume = vol; Pan(a, pan); Pan(b, pan);
  }
  void Sustained(float dt) {
    pullMove = Mathf.Max(0, pullMove - dt * 3.5f); bool pulling = Time.unscaledTime - pullAt < .12f; stretchVol = Mathf.MoveTowards(stretchVol, pulling ? (.10f + .55f * pullMove) * (.25f + .75f * pullPower) : 0, dt * 3); clips.TryGetValue("sfx_stretch", out var sc); Sustain(stretch0, stretch1, ref stretchNext, sc, stretchVol * sfx, 1, 0, 4);
    var g = Game.I; if (g == null || g.Sim == null) return; bool fresh = Time.unscaledTime - humAt < .15f; bool sing = g.Phase == Phase.Play && !g.Paused; int li = 0; var ws = g.Sim.Worlds;
    for (int i = 0; i < ws.Count && li < HumN; i++) if (ws[i].kind == WorldKind.Lost) {
      float home = ws[i].dark || !sing ? 0 : .055f * (.5f + .5f * Mathf.Sin((float)(now * (.11 + li * .017) + li * 1.7))), want = fresh ? Mathf.Max(humWant[li], home) : home; humVol[li] = Mathf.Lerp(humVol[li], want, 1 - Mathf.Exp(-dt * (want > humVol[li] ? 14 : 5))); if (humVol[li] < .003f && want <= 0) humVol[li] = 0;
      clips.TryGetValue("hum_" + (li + 1), out var c); Sustain(humA[li], humB[li], ref humNext[li], c, humVol[li] * music, RootPitch, fresh ? humPan[li] : humPan[li] * .5f, 8); li++;
    }
  }

  // ---- time
  void OnPhase(Phase p) { if (p == Phase.Play) StopQueue(); if (p == Phase.Ending) endAt = now; }
  void OnNew() { modeId = null; shelfKey = null; endAt = -1; busy = 0; foreach (var p in pool) if (p.t0 > now) { p.s.Stop(); p.t1 = 0; } }
  /// A real gesture happened: browsers only let sound start after one.
  public void Touch() { if (!open && gestureAt < 0) gestureAt = Time.realtimeSinceStartup; }
  bool Gesture() { var k = Keyboard.current; var m = Mouse.current; var t = Touchscreen.current; var p = Gamepad.current; return k != null && k.anyKey.wasPressedThisFrame || m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || m.leftButton.wasReleasedThisFrame) || t != null && (t.primaryTouch.press.wasReleasedThisFrame || t.primaryTouch.press.wasPressedThisFrame) || p != null && (p.buttonSouth.wasPressedThisFrame || p.startButton.wasPressedThisFrame); }
  void Update() {
    float real = Time.realtimeSinceStartup, gap = real - lastReal; lastReal = real; now = AudioSettings.dspTime; float dt = Mathf.Min(gap, .1f);
    if (!open) { if (Gesture()) Touch(); if (gestureAt >= 0 && real - gestureAt > .06f && now > lastDsp) { open = true; } }          // the clock must be running, too
    if (gap > 1.5f || Math.Abs(now - lastDsp) > 1.5) Resync(); lastDsp = now;                                                         // the tab slept, or the device changed
    music = 1.4f * Mathf.Pow(Mathf.Clamp01(Game.Opt.music), 1.5f); sfx = 1.17f * Mathf.Pow(Mathf.Clamp01(Game.Opt.sfx), 1.5f); busy *= Mathf.Exp(-dt * 1.6f); sting = Mathf.Max(0, sting - dt * .45f); if (!open) return; Fades(dt);
    FindMode(); Beds(dt); Sustained(dt); ShelfTick(); while (queueAt < queue.Count && queue[queueAt].at < now + .25) { var q = queue[queueAt++]; if (q.at > now - .1) Note(q.voice, q.midi, q.at, q.vol, q.pan, Notes, .8f); } if (queueAt > 0 && queueAt >= queue.Count) { queue.Clear(); queueAt = 0; }
  }
  void Resync() { foreach (var p in pool) if (p.t0 > now - .05) { p.s.Stop(); p.t1 = 0; } for (int i = 0; i < 64; i++) recentSlot[i] = null; shelfTo = -99; busy = 0; if (bed != null) bed.Resync(); dark.Resync(); foreach (var d in leaving) d.want = 0; stretchNext = 0; for (int i = 0; i < HumN; i++) humNext[i] = 0; queue.Clear(); queueAt = 0; }
  void OnApplicationPause(bool p) { if (Application.isMobilePlatform || Web) Quiet(p); }
  void OnApplicationFocus(bool f) { if (Application.isMobilePlatform) Quiet(!f); }
  public void Quiet(bool q) { AudioListener.pause = q; if (!q) lastReal = -99; }
}
/// Lives on the Game object so that the page's "Hidden" message reaches the ears as well: a hidden tab is silent.
[UnityEngine.Scripting.Preserve] public sealed class Ears : MonoBehaviour { public void Hidden(string s) { if (Conductor.I) Conductor.I.Quiet(s == "1"); } }
#if DEVELOPMENT_BUILD && !UNITY_WEBGL
/// Development builds only: with TLWR_TAPE=<file.wav> in the environment everything the listener hears is written down, so the real mix can be measured.
public sealed class Tape : MonoBehaviour {
  public static string Path => Environment.GetEnvironmentVariable("TLWR_TAPE"); readonly List<float[]> got = new List<float[]>(); int ch = 2, rate; float say;
  void Awake() => rate = AudioSettings.outputSampleRate;
  void OnAudioFilterRead(float[] d, int c) { ch = c; lock (got) got.Add((float[])d.Clone()); }
  void Update() { if ((say -= Time.unscaledDeltaTime) > 0) return; say = 2; var c = Conductor.I; Debug.Log($"TAPE playing {c.Playing} scheduled {c.Scheduled} merged {c.Merged} dropped {c.Dropped} stolen {c.Stolen} late {c.Late}"); }
  void OnDestroy() {
    lock (got) { using var w = new System.IO.BinaryWriter(System.IO.File.Create(Path)); int n = 0; foreach (var b in got) n += b.Length * 4; void S(string t) { foreach (char x in t) w.Write((byte)x); }
      S("RIFF"); w.Write(36 + n); S("WAVEfmt "); w.Write(16); w.Write((short)3); w.Write((short)ch); w.Write(rate); w.Write(rate * ch * 4); w.Write((short)(ch * 4)); w.Write((short)32); S("data"); w.Write(n); foreach (var b in got) foreach (float x in b) w.Write(x); }
  }
}
#endif
}
