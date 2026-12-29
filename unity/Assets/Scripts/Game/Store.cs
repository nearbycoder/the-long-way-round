using System; using System.IO; using System.IO.Compression; using System.Runtime.InteropServices; using System.Text; using UnityEngine;
namespace LongWay {
/// Where the save lives. Web: localStorage (written at once, so a killed tab loses nothing). Elsewhere: a file written beside the old one and swapped in. The save before it is always kept.
public static class Store {
  const string A = "tlwr-save", B = "tlwr-save-before";
#if UNITY_WEBGL && !UNITY_EDITOR
  [DllImport("__Internal")] static extern string TlwrGet(string k); [DllImport("__Internal")] static extern int TlwrSet(string k, string v); [DllImport("__Internal")] static extern void TlwrDel(string k);
  static float lastB = -999;
  public static string Read() { var t = TlwrGet(A); return string.IsNullOrEmpty(t) ? null : Unpack(t); }
  public static string ReadBackup() { try { var t = TlwrGet(B); return string.IsNullOrEmpty(t) ? null : Unpack(t); } catch { return null; } }
  public static void Write(string t) { if (Time.realtimeSinceStartup - lastB > 60) { var o = TlwrGet(A); if (!string.IsNullOrEmpty(o)) { try { Unpack(o); TlwrSet(B, o); } catch { } } lastB = Time.realtimeSinceStartup; } TlwrSet(A, Pack(t)); }
  public static void Clear() { TlwrDel(A); TlwrDel(B); }
#else
  static string P(string n) => Path.Combine(Application.persistentDataPath, n + ".txt"); static float lastB = -999;
  public static string Read() => File.Exists(P(A)) ? Unpack(File.ReadAllText(P(A))) : null;
  public static string ReadBackup() { try { return File.Exists(P(B)) ? Unpack(File.ReadAllText(P(B))) : null; } catch { return null; } }
  public static void Write(string t) {
    string f = P(A), tmp = f + ".new"; File.WriteAllText(tmp, Pack(t));
    if (File.Exists(f)) { if (Time.realtimeSinceStartup - lastB > 60) { bool ok; try { Unpack(File.ReadAllText(f)); ok = true; } catch { ok = false; } if (ok) File.Copy(f, P(B), true); lastB = Time.realtimeSinceStartup; } File.Delete(f); }
    File.Move(tmp, f);
  }
  public static void Clear() { foreach (var n in new[] { A, B }) if (File.Exists(P(n))) File.Delete(P(n)); }
#endif
  public static string Pack(string t) { var m = new MemoryStream(); using (var z = new DeflateStream(m, System.IO.Compression.CompressionLevel.Fastest, true)) { var b = Encoding.UTF8.GetBytes(t); z.Write(b, 0, b.Length); } var o = m.ToArray(); return "LWR1." + Sum(o).ToString("x8") + "." + Convert.ToBase64String(o); }
  public static string Unpack(string s) {
    if (s.StartsWith("{")) return s; if (!s.StartsWith("LWR1.") || s.Length < 16) throw new FormatException("not a save"); var o = Convert.FromBase64String(s.Substring(14)); if (Sum(o).ToString("x8") != s.Substring(5, 8)) throw new FormatException("damaged");
    using (var z = new DeflateStream(new MemoryStream(o), CompressionMode.Decompress)) using (var r = new StreamReader(z, Encoding.UTF8)) return r.ReadToEnd();
  }
  static uint Sum(byte[] b) { uint a = 2166136261; foreach (var x in b) a = (a ^ x) * 16777619; return a; }
}
}
