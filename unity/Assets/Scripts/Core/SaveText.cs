using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Saves as text: LWR1.<checksum>.<json>. Its own small reader and writer: no reflection, nothing for a compiler to strip.
// Unknown fields are ignored, missing ones keep their default, wires are packed as small steps.
namespace LongWay.Core {
public static class SaveText {
  const string Head = "LWR1."; static readonly CultureInfo C = CultureInfo.InvariantCulture; const double Q = 64;
  static uint Sum(string s, int from) { uint h = 2166136261; for (int i = from; i < s.Length; i++) { h ^= s[i]; h *= 16777619; } return h; }

  // ---- writing
  sealed class W {
    public readonly StringBuilder b = new StringBuilder(8192); bool first = true;
    void Sep() { if (!first) b.Append(','); first = false; } void Key(string k) { Sep(); b.Append('"').Append(k).Append("\":"); }
    public void Open(string k = null) { if (k != null) Key(k); else Sep(); b.Append('{'); first = true; } public void Close() { b.Append('}'); first = false; }
    public void Arr(string k) { Key(k); b.Append('['); first = true; } public void EndArr() { b.Append(']'); first = false; }
    public void N(string k, double v) { Key(k); Num(v); } public void Num(double v) { if (double.IsNaN(v) || double.IsInfinity(v)) v = 0; b.Append(v == Math.Floor(v) && Math.Abs(v) < 1e15 ? ((long)v).ToString(C) : v.ToString("R", C)); }
    public void Item(double v) { Sep(); Num(v); } public void Item(string s) { Sep(); Str(s); }
    public void B(string k, bool v) { if (!v) return; Key(k); b.Append("true"); } public void T(string k, string v) { if (v == null) return; Key(k); Str(v); }
    void Str(string s) { b.Append('"'); foreach (char c in s) { if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); } b.Append('"'); }
    public void L(string k, List<string> l) { Arr(k); foreach (var s in l) Item(s); EndArr(); }
  }
  public static string Write(GameState s) {
    var w = new W(); w.Open(); w.N("version", s.version); w.T("seed", s.seed.ToString(C)); w.N("time", s.time); w.N("played", s.played); w.N("totalPlayed", s.totalPlayed); w.N("glint", s.glint); w.N("runGlint", s.runGlint); w.N("allGlint", s.allGlint); w.N("turns", s.turns); w.N("allTurns", s.allTurns); w.N("winds", s.winds); w.N("act", s.act); w.T("mode", s.mode); w.N("wires", s.wires); w.N("wiresBought", s.wiresBought); w.N("nextId", s.nextId);
    w.L("parts", s.parts); w.L("off", s.off); w.L("keys", s.keys); w.L("seen", s.seen); w.L("stories", s.stories); w.L("guests", s.guests); w.L("letters", s.letters); w.L("marks", s.marks); w.L("found", s.found);
    w.Open("stats"); foreach (var k in s.stats) w.N(k.Key, k.Value); w.Close(); w.Open("pings"); foreach (var k in s.pings) w.N(k.Key, k.Value); w.Close();
    w.B("lastReady", s.lastReady); w.B("lastThrown", s.lastThrown); w.B("finished", s.finished); w.N("lastThrownAt", s.lastThrownAt); w.N("savedAtUnix", s.savedAtUnix);
    Comets(w, "comets", s.comets); w.Arr("shelf"); foreach (var c in s.shelf) { w.Open(); w.N("wind", c.wind); w.N("act", c.act); w.N("comets", c.comets); w.T("mode", c.mode); w.N("pay", c.pay); w.Arr("pins"); foreach (var p in c.pins) { w.Item(Math.Round(p.t * 4)); w.Item(p.midi); w.Item(Math.Round(p.vel * 100)); w.Item(p.voice); } w.EndArr(); Comets(w, "best", c.best); w.Close(); } w.EndArr(); w.Close();
    string j = w.b.ToString(); return Head + Sum(j, 0).ToString("x8") + "." + j;
  }
  static void Comets(W w, string key, List<Comet> l) {
    w.Arr(key); foreach (var c in l) {
      if (c.path == null || c.state == CometState.Leaving) continue; w.Open(); w.N("id", c.id); w.N("st", c.state == CometState.Flying ? 0 : 1); w.N("size", c.size); w.B("arm", c.byArm); w.N("born", c.born); w.N("teeth", c.teeth); w.N("ph", c.phase0); w.N("note", c.note); w.N("bk", c.basket); w.N("homes", c.homes); w.N("pay", c.lastPay); w.N("train", c.train); w.N("lead", c.lead); w.N("ang", c.angle); w.N("pow", c.power);
      if (c.state == CometState.Flying) { w.N("dur", c.dur); w.T("fate", c.fate); w.N("fw", c.fateWorld); } if (c.train == 0) w.T("path", Pack(c.path)); w.Close();
    } w.EndArr();
  }
  // second differences of the path in 1/64ths, zigzag, seven bits a byte, base64
  static string Pack(float[] p) { var o = new List<byte>(p.Length * 2); for (int a = 0; a < 2; a++) { long p1 = 0, p2 = 0; for (int i = a; i < p.Length; i += 2) { long v = (long)Math.Round(p[i] * Q), d = v - 2 * p1 + p2; p2 = p1; p1 = v; ulong z = (ulong)((d << 1) ^ (d >> 63)); while (z >= 128) { o.Add((byte)(z & 127 | 128)); z >>= 7; } o.Add((byte)z); } } return Convert.ToBase64String(o.ToArray()); }
  static float[] Unpack(string s) { var b = Convert.FromBase64String(s); var p = new float[K.PathPoints * 2]; int at = 0; for (int a = 0; a < 2; a++) { long p1 = 0, p2 = 0; for (int i = a; i < p.Length; i += 2) { ulong z = 0; int sh = 0; while (true) { if (at >= b.Length || sh > 56) throw new FormatException("a wire is broken"); byte q = b[at++]; z |= (ulong)(q & 127) << sh; sh += 7; if (q < 128) break; } long d = (long)(z >> 1) ^ -(long)(z & 1), v = d + 2 * p1 - p2; p2 = p1; p1 = v; if (Math.Abs(v) > 1e7) throw new FormatException("a wire is broken"); p[i] = (float)(v / Q); } } return p; }

  // ---- reading
  sealed class R {
    readonly string s; int i; int depth; public R(string s, int i) { this.s = s; this.i = i; } FormatException Bad() => new FormatException("not a save"); void Ws() { while (i < s.Length && s[i] <= ' ') i++; }
    public object Val() {
      Ws(); if (i >= s.Length || ++depth > 40) throw Bad(); char c = s[i]; object o;
      if (c == '{') { i++; var d = new Dictionary<string, object>(); Ws(); if (i < s.Length && s[i] == '}') i++; else while (true) { Ws(); string k = Str(); Ws(); if (i >= s.Length || s[i++] != ':') throw Bad(); d[k] = Val(); Ws(); if (i >= s.Length) throw Bad(); char e = s[i++]; if (e == '}') break; if (e != ',') throw Bad(); } o = d; }
      else if (c == '[') { i++; var l = new List<object>(); Ws(); if (i < s.Length && s[i] == ']') i++; else while (true) { l.Add(Val()); Ws(); if (i >= s.Length) throw Bad(); char e = s[i++]; if (e == ']') break; if (e != ',') throw Bad(); } o = l; }
      else if (c == '"') o = Str(); else if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; o = true; } else if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; o = false; } else if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; o = null; }
      else { int a = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++; if (!double.TryParse(s.Substring(a, i - a), NumberStyles.Float, C, out var v)) throw Bad(); o = v; }
      depth--; return o;
    }
    string Str() { if (i >= s.Length || s[i++] != '"') throw Bad(); var b = new StringBuilder(); while (true) { if (i >= s.Length) throw Bad(); char c = s[i++]; if (c == '"') return b.ToString(); if (c != '\\') { b.Append(c); continue; } if (i >= s.Length) throw Bad(); c = s[i++]; if (c == 'u') { if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, C, out var u)) throw Bad(); b.Append((char)u); i += 4; } else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c); } }
  }
  static double N(Dictionary<string, object> d, string k, double def = 0) => d.TryGetValue(k, out var o) && o is double v && !double.IsNaN(v) && !double.IsInfinity(v) ? v : def;
  static int I(Dictionary<string, object> d, string k, int def = 0) { double v = N(d, k, def); return v > 2e9 ? 2000000000 : v < -2e9 ? -2000000000 : (int)v; }
  static bool B(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var o) && o is bool b && b; static string T(Dictionary<string, object> d, string k, string def = null) => d.TryGetValue(k, out var o) && o is string s ? s : def;
  static List<object> A(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var o) && o is List<object> l ? l : new List<object>();
  static List<string> L(Dictionary<string, object> d, string k) { var r = new List<string>(); foreach (var o in A(d, k)) if (o is string s && !r.Contains(s)) r.Add(s); return r; }
  /// Throws FormatException on anything that is not a whole, undamaged save.
  public static GameState Read(string text) {
    if (text == null) throw new FormatException("empty"); text = text.Trim(); if (!text.StartsWith(Head, StringComparison.Ordinal) || text.Length < 20 || text[13] != '.') throw new FormatException("not a save from this game");
    if (!uint.TryParse(text.Substring(5, 8), NumberStyles.HexNumber, C, out var sum) || Sum(text, 14) != sum) throw new FormatException("this save is damaged");
    if (!(new R(text, 14).Val() is Dictionary<string, object> d)) throw new FormatException("not a save");
    var s = new GameState { version = 1, time = N(d, "time"), played = N(d, "played"), totalPlayed = N(d, "totalPlayed"), glint = N(d, "glint"), runGlint = N(d, "runGlint"), allGlint = N(d, "allGlint"), turns = I(d, "turns"), allTurns = I(d, "allTurns"), winds = I(d, "winds"), act = I(d, "act", 1), mode = T(d, "mode", "fair"), wires = I(d, "wires", 3), wiresBought = I(d, "wiresBought"), nextId = Math.Max(1, I(d, "nextId", 1)), lastReady = B(d, "lastReady"), lastThrown = B(d, "lastThrown"), finished = B(d, "finished"), lastThrownAt = N(d, "lastThrownAt"), savedAtUnix = (long)N(d, "savedAtUnix") };
    ulong.TryParse(T(d, "seed", "1"), NumberStyles.Integer, C, out s.seed); if (s.seed == 0) s.seed = 1; s.parts = L(d, "parts"); s.off = L(d, "off"); s.keys = L(d, "keys"); s.seen = L(d, "seen"); s.stories = L(d, "stories"); s.guests = L(d, "guests"); s.letters = L(d, "letters"); s.marks = L(d, "marks"); s.found = L(d, "found");
    if (d.TryGetValue("stats", out var o) && o is Dictionary<string, object> st) foreach (var k in st) if (k.Value is double v) s.stats[k.Key] = v; if (d.TryGetValue("pings", out o) && o is Dictionary<string, object> pg) foreach (var k in pg) if (k.Value is double v) s.pings[k.Key] = (int)v;
    ReadComets(A(d, "comets"), s.comets); foreach (var q in A(d, "shelf")) if (q is Dictionary<string, object> c) { var y = new Cylinder { wind = I(c, "wind"), act = I(c, "act", 1), comets = I(c, "comets"), mode = T(c, "mode", "fair"), pay = Math.Max(1, Math.Min(10, N(c, "pay", 1))) }; var ps = A(c, "pins"); for (int i = 0; i + 3 < ps.Count; i += 4) if (ps[i] is double a && ps[i + 1] is double m && ps[i + 2] is double ve && ps[i + 3] is double vo) y.pins.Add(new PinNote { t = (float)(a / 4), midi = Math.Max(24, Math.Min(108, (int)m)), vel = (float)(ve / 100), voice = Math.Max(0, Math.Min(7, (int)vo)) }); ReadComets(A(c, "best"), y.best); s.shelf.Add(y); }
    return s;
  }
  static void ReadComets(List<object> l, List<Comet> to) {
    var lead = new Dictionary<int, Comet>(); foreach (var o in l) if (o is Dictionary<string, object> d) {
      var c = new Comet { id = I(d, "id"), state = (CometState)Math.Max(0, Math.Min(3, I(d, "st"))), size = I(d, "size"), byArm = B(d, "arm"), born = N(d, "born"), teeth = I(d, "teeth"), phase0 = N(d, "ph"), note = I(d, "note", 60), basket = N(d, "bk"), homes = (long)N(d, "homes"), lastPay = N(d, "pay"), train = I(d, "train"), lead = I(d, "lead"), angle = N(d, "ang"), power = N(d, "pow"), dur = N(d, "dur"), fate = T(d, "fate", ""), fateWorld = I(d, "fw", -1) };
      string p = T(d, "path"); if (p != null) { c.path = Unpack(p); lead[c.id] = c; } else if (lead.TryGetValue(c.lead, out var q)) c.path = q.path; to.Add(c);
    }
  }
}
}
