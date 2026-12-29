using System;
using System.Globalization;
namespace LongWay.Core {
public static class Fmt {
  static readonly string[] Suf = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc", "Ud", "Dd", "Td", "Qad", "Qid" };
  static readonly CultureInfo C = CultureInfo.InvariantCulture;
  /// 1,240 · 38.2K · 4.10M · 1.20B
  public static string Num(double v) {
    if (double.IsNaN(v)) return "0"; if (double.IsInfinity(v)) return "a great deal"; if (v < 0) return "-" + Num(-v);
    if (v < 10 && v != Math.Floor(v)) return v.ToString("0.0", C);
    if (v < 10000) return Math.Floor(v).ToString("#,0", C);
    int i = 0; while (v >= 999.5 && i < Suf.Length - 1) { v /= 1000; i++; }
    if (v >= 1000) return v.ToString("0.00e0", C) + Suf[i];
    return v.ToString(v < 9.995 ? "0.00" : v < 99.95 ? "0.0" : "0", C) + Suf[i];
  }
  /// 4 min · 3 h 20 min · 45 s
  public static string Time(double s) {
    if (!(s > 0)) return "0 s"; if (s < 60) return Math.Ceiling(s).ToString("0", C) + " s"; if (s < 3600) return Math.Floor(s / 60).ToString("0", C) + " min";
    double h = Math.Floor(s / 3600), m = Math.Floor((s - h * 3600) / 60); if (h >= 48) return Math.Floor(h / 24).ToString("0", C) + " days"; return h.ToString("0", C) + " h" + (m > 0 ? " " + m.ToString("0", C) + " min" : "");
  }
  public static string Times(double k) => "x" + (k < 10 && k != Math.Floor(k) ? k.ToString("0.0", C) : Num(k));
}
}
