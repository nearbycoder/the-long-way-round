using System;
using System.Collections.Generic;

// Newton's part. A whole flight is worked out in one go by Fly(), which both the aim line and the real throw use, so they always agree.
namespace LongWay.Core {
public sealed partial class Sim {
  const double M = 1.0 / 30; const int MaxPts = 6800; readonly V2[] buf = new V2[MaxPts]; int bufN; double flyT; string flyFate; int flyWorld; double splitT; V2 splitP, splitV;
  double[] wa = new double[24], reach = new double[24]; double[] rx = new double[24], ry = new double[24], cx = new double[24], sx = new double[24]; V2[] w0 = new V2[24], w1 = new V2[24]; bool[] solid = new bool[24], heavyW = new bool[24]; double[] mass = new double[24], soft = new double[24], zone = new double[24], zone2 = new double[24], hitR = new double[24];
  readonly float[] hum = new float[7], pan = new float[7]; readonly double[] humD = new double[7]; readonly V2[] humP = new V2[7]; int[] lostIx = new int[24]; V2[] scratch;

  void SetupFlight() {
    int n = Worlds.Count; int li = 0; for (int i = 0; i < n; i++) {
      var w = Worlds[i]; reach[i] = w.radius + (w.kind == WorldKind.Lost ? (Has("echo") ? 2.6 : 1.7) + (pHeavy ? .4 : 0) : reachAdd); double om = 2 * Math.PI / Math.Max(1e-9, w.teeth * K.Tooth) * M; if (w.kind == WorldKind.Sun || w.kind == WorldKind.Home) om = 0; cx[i] = Math.Cos(om); sx[i] = Math.Sin(om);
      mass[i] = w.mass * K.GM; soft[i] = w.radius * w.radius * .5; zone[i] = w.radius * 3 + 2.5; zone2[i] = zone[i] * zone[i]; heavyW[i] = i >= 2 && w.mass > 0; solid[i] = i >= 2 && w.kind != WorldKind.Lost; hitR[i] = w.radius * (w.kind == WorldKind.Moon || w.kind == WorldKind.Child ? .45 : .7); lostIx[i] = w.kind == WorldKind.Lost ? li++ : -1;
    }
    if (li > 0) { li = 0; for (int i = 0; i < n; i++) if (Worlds[i].kind == WorldKind.Lost) for (int k = 0; k < Catalog.Lost.Length; k++) if (Catalog.Lost[k] == Worlds[i].id) lostIx[i] = k; }
  }
  /// Speed at the hand for a pull of 0..1.
  public double Speed(double power) => vmin + (vmax - vmin) * power;
  static double TeethOf(double v) { double inv = 2 / K.HomeR - v * v / K.GM; return inv <= 1e-6 ? 1e9 : K.HomeTeeth * Math.Pow(1 / inv / K.HomeR, 1.5); }
  static double SpeedOf(double teeth) { double a = K.HomeR * Math.Pow(teeth / K.HomeTeeth, 2.0 / 3); return Math.Sqrt(Math.Max(0, K.GM * (2 / K.HomeR - 1 / a))); }
  public double PowerFor(double teeth) => (SpeedOf(teeth) - vmin) / (vmax - vmin);
  /// The click wheel: the power that makes a whole number of teeth nearest to this one. Unchanged without the part.
  public double Snap(double angle, double power) {
    if (!S.parts.Contains("detent")) return power; power = Math.Max(0, Math.Min(1, power)); double t = Math.Round(TeethOf(Speed(power))); if (t < 5) return power; double p = PowerFor(t); while (p > 1 && t > 5) p = PowerFor(--t); return Math.Max(0, Math.Min(1, p));
  }
  /// Until the first comet has come home, a throw straight at the sun is nudged round it. Nobody is told.
  void Help(ref double angle, double power) {
    if (Stats("homes") > 0) return; double s = Math.Sin(angle), c = Math.Cos(angle); const double lim = .80; if (Math.Abs(c) < lim) { double a = Math.Acos(lim); angle = c >= 0 ? (s >= 0 ? a : -a) : (s >= 0 ? Math.PI - a : Math.PI + a); }
  }
  public V2 WorldPos(int i, double t) {
    if (i < 0 || i >= Worlds.Count) return default; var w = Worlds[i]; if (w.kind == WorldKind.Sun) return default; if (w.kind == WorldKind.Home) return K.Home;
    double a = w.phase + 2 * Math.PI * (t / (w.teeth * K.Tooth) % 1); var p = V2.Polar(a, w.orbit); return w.parent > 0 ? p + WorldPos(w.parent, t) : p;
  }
  void Accel(double px, double py, double f, int n, double r2, bool left, out double ax, out double ay) {
    double r = Math.Sqrt(r2), k = -K.GM / (r2 * r); ax = px * k; ay = py * k;
    for (int i = 2; i < n; i++) if (heavyW[i]) { double dx = w0[i].x + (w1[i].x - w0[i].x) * f - px, dy = w0[i].y + (w1[i].y - w0[i].y) * f - py, d2 = dx * dx + dy * dy; if (d2 > zone2[i]) continue; double e = 1 - d2 / zone2[i], q = d2 + soft[i]; k = mass[i] * e * e / (q * Math.Sqrt(q)); ax += dx * k; ay += dy * k; }
    if (left && pPorch2) { double dx = -px, dy = -K.HomeR - py, d2 = dx * dx + dy * dy; if (d2 < 100) { double d = Math.Sqrt(d2) + .01; k = 26 * (1 - d / 10.001) / d; ax += dx * k; ay += dy * k; } }
  }
  /// Fills buf with a point every 1/30 s. Starts at p,v at sim time t0; pre: points already flown (for a split comet).
  void Fly(V2 p, V2 v, double t0, double tmax, bool wasLeft, int pre) {
    int n = Worlds.Count; double px = p.x, py = p.y, vx = v.x, vy = v.y, t = 0; bool left = wasLeft, gone = false, skipped = false; for (int i = 0; i < pre && !gone; i++) { double gx = buf[i].x, gy = buf[i].y + K.HomeR; gone = gx * gx + gy * gy > 100; } /* a flight taken up again remembers that it has been away */ bufN = pre; buf[bufN++] = p; flyWorld = -1; flyFate = "late"; splitT = 0; double nearSun = 1e9; double hd = 1e9;
    for (int k = 0; k < 7; k++) { humD[k] = 1e9; }
    for (int i = 2; i < n; i++) { var w = Worlds[i]; double a = w.phase + 2 * Math.PI * (t0 / (w.teeth * K.Tooth) % 1); rx[i] = Math.Cos(a) * w.orbit; ry[i] = Math.Sin(a) * w.orbit; w1[i] = w.parent > 1 ? new V2(rx[i] + w1[w.parent].x, ry[i] + w1[w.parent].y) : w.parent == 1 ? new V2(rx[i], ry[i] - K.HomeR) : new V2(rx[i], ry[i]); }
    while (t < tmax && bufN < MaxPts - 2) {
      double r2 = px * px + py * py, r = Math.Sqrt(r2); int sub = r > 26 ? 1 : r > 9 ? 2 : r > 5 ? 4 : r > 2.6 ? 8 : 16;
      for (int i = 2; i < n; i++) {
        w0[i] = w1[i]; double x = rx[i] * cx[i] - ry[i] * sx[i]; ry[i] = rx[i] * sx[i] + ry[i] * cx[i]; rx[i] = x; int pa = Worlds[i].parent; w1[i] = pa > 1 ? new V2(x + w1[pa].x, ry[i] + w1[pa].y) : pa == 1 ? new V2(x, ry[i] - K.HomeR) : new V2(x, ry[i]);
        double dx = w0[i].x - px, dy = w0[i].y - py, d2 = dx * dx + dy * dy; if (sub < 4 && d2 < zone2[i] + 4) sub = 4; int l = lostIx[i]; if (l >= 0 && d2 < humD[l] && left) { humD[l] = d2; humP[l] = w0[i]; }
      }
      double h = M / sub; Accel(px, py, 0, n, r2, gone, out var ax, out var ay);
      for (int s = 1; s <= sub; s++) {
        double f = (double)s / sub; vx += ax * h * .5; vy += ay * h * .5; px += vx * h; py += vy * h; r2 = px * px + py * py;
        if (r2 < K.SunR * K.SunR * .85) {
          r = Math.Sqrt(r2); if (pSkip && !skipped) { skipped = true; double nx = px / r, ny = py / r, vn = vx * nx + vy * ny; if (vn < 0) { vx -= 2 * vn * nx; vy -= 2 * vn * ny; } px = nx * K.SunR; py = ny * K.SunR; r2 = K.SunR * K.SunR; skipAt = t + h * s; }
          else { flyFate = "sun"; Finish(t + h * s, px, py); return; }
        }
        Accel(px, py, f, n, r2, gone, out ax, out ay); vx += ax * h * .5; vy += ay * h * .5;
        double hx = px, hy = py + K.HomeR, d2 = hx * hx + hy * hy; if (d2 > 100) gone = true; if (!left) { double lim = porch * 1.2 + .5; if (d2 > lim * lim) left = true; } else if (d2 < porch * porch) { if (d2 >= hd || d2 < .09) { flyFate = "home"; Finish(t + h * s, px, py); return; } hd = d2; } else hd = 1e9;
        if (pSplit && splitT == 0) { if (r2 < 20) { if (r2 > nearSun) { splitT = t + h * s; splitP = new V2(px, py); splitV = new V2(vx, vy); } nearSun = r2; } }
        for (int i = 2; i < n; i++) if (solid[i]) { double dx = w0[i].x + (w1[i].x - w0[i].x) * f - px, dy = w0[i].y + (w1[i].y - w0[i].y) * f - py; if (dx * dx + dy * dy < hitR[i] * hitR[i]) { flyFate = "world"; flyWorld = i; Finish(t + h * s, px, py); return; } }
      }
      t += M; buf[bufN++] = new V2(px, py); if (r2 > K.FarAway * K.FarAway) { flyFate = "away"; flyT = t + pre * M; return; }
    }
    flyT = t + pre * M;
  }
  double skipAt;
  void Finish(double t, double px, double py) { flyT = (bufN - 1) * M; double extra = t - Math.Floor(t / M + 1e-9) * M; if (extra > 1e-6) { flyT += extra; buf[bufN++] = new V2(px, py); } }
  // where the flight in buf is at time t
  V2 BufAt(double t) {
    if (t <= 0) return buf[0]; double u = t / M; int i = (int)u; if (i >= bufN - 2) { double t0 = (bufN - 2) * M, len = Math.Max(1e-6, flyT - t0), q = Math.Min(1, Math.Max(0, (t - t0) / len)); if (bufN < 2) return buf[0]; if (i == bufN - 2 || i >= bufN - 1) return buf[bufN - 2] + (buf[bufN - 1] - buf[bufN - 2]) * q; }
    double f = u - i; V2 a = buf[Math.Max(0, i - 1)], b = buf[i], c = buf[i + 1], d = i + 2 < bufN - 1 ? buf[i + 2] : c + (c - b); return Cat(a, b, c, d, f);
  }
  static V2 Cat(V2 a, V2 b, V2 c, V2 d, double f) { double f2 = f * f, f3 = f2 * f, A = -.5 * f3 + f2 - .5 * f, B = 1.5 * f3 - 2.5 * f2 + 1, C = -1.5 * f3 + 2 * f2 + .5 * f, D = .5 * f3 - .5 * f2; return new V2(a.x * A + b.x * B + c.x * C + d.x * D, a.y * A + b.y * B + c.y * C + d.y * D); }
  static double Ease(double s) => s * s * (3 - 2 * s);

  // ---------------------------------------------------------------- aiming
  AimInfo aim; public AimInfo Aim(double angle, double power) {
    if (double.IsNaN(angle) || double.IsNaN(power)) { angle = 0; power = 0; } power = Math.Max(0, Math.Min(1, power)); Help(ref angle, power); var v = V2.Polar(angle, Speed(power)); skipAt = -1; Fly(K.Home, v, S.time, maxFlight, false, 0);
    aim.v0 = v; aim.power = power; aim.angle = angle; aim.comesHome = flyFate == "home"; aim.fate = flyFate == "late" ? "unknown" : flyFate; aim.teeth = aim.comesHome ? Teeth(flyT) : 0; aim.note = aim.comesHome ? NoteOf(aim.teeth) : 0; aim.tuneWorld = aim.comesHome && pTune ? TuneOf(aim.teeth, out _, out _) : -1; aim.inTune = aim.tuneWorld >= 0;
    if (aim.comesHome) { V2 gap = K.Home - buf[bufN - 1]; for (int i = 1; i < bufN; i++) buf[i] = buf[i] + gap * Ease(Math.Min(1, i * M / flyT)); }
    aim.path = buf; aim.count = bufN; bool dark = S.act >= 5 && foundN < 7; int see = dark ? 14 : glass == 0 ? 46 : glass == 3 ? MaxPts : 135; aim.shown = Math.Min(bufN, see); aim.hum = hum; aim.pan = pan; double range = Has("trumpet") ? 22 : 11;
    for (int k = 0; k < 7; k++) { hum[k] = 0; } for (int i = 2; i < Worlds.Count; i++) { int l = lostIx[i]; if (l < 0 || !Sings(i) || humD[l] > 1e8) continue; double d = Math.Sqrt(humD[l]) - Worlds[i].radius; hum[l] = (float)Math.Pow(Math.Max(0, Math.Min(1, 1 - (d - .6) / range)), 1.4); pan[l] = (float)Math.Max(-1, Math.Min(1, humP[l].x / 45)); }
    return aim;
  }
  static int Teeth(double t) => Math.Max(3, (int)Math.Round(t / K.Tooth));
  /// A throw that comes home after so many teeth. False (and the nearest thing found) when there is none. Different each time, so a machine that throws for itself draws a flower.
  int petal; public bool BestAim(int wantTeeth, out double angle, out double power) {
    power = PowerFor(wantTeeth); angle = 0; if (power > 1) { power = 1; } if (power < 0) power = 0; petal++;
    for (int k = 0; k < 10; k++) { double u = (petal * .6180339887 + k * .37) % 1; double a = (u * 1.7 - .55) * (k > 6 ? .5 : 1); if ((petal + k) % 2 == 0) a = Math.PI - a; Fly(K.Home, V2.Polar(a, Speed(power)), S.time, maxFlight, false, 0); if (flyFate == "home" && Teeth(flyT) == wantTeeth) { angle = a; return true; } if (k == 0) angle = a; }
    return false;
  }

  // ---------------------------------------------------------------- comets
  Comet Spawn(double angle, double power, bool arm) {
    var v = V2.Polar(angle, Speed(power)); skipAt = -1; Fly(K.Home, v, S.time, maxFlight, false, 0); var c = new Comet { id = S.nextId++, state = CometState.Flying, size = pHeavy ? 1 : 0, byArm = arm, born = S.time, p = K.Home, v = v, angle = angle, power = power }; c.lead = c.id; Bend(c);
    if (splitT > 0 && flyFate != "sun") { c.splitAt = splitT; c.splitP = splitP; c.splitV = splitV; } if (skipAt > 0) Emit(EvKind.Skip, GridOf(S.time + skipAt) * K.Grid, c.id, 0, 0, 0, DegreeNote(13), .7, 0, BufAt(skipAt)); S.comets.Add(c); return c;
  }
  // the flight in buf becomes the comet's path: 256 points, closed if it comes home, and timed to end on the grid
  void Bend(Comet c) {
    c.fate = flyFate; c.fateWorld = flyWorld; bool home = flyFate == "home"; double end = c.born + flyT, g = GridOf(end); c.dur = g * K.Grid - c.born; c.due = (long)g; c.teeth = home ? Teeth(flyT) : 0; c.path = new float[K.PathPoints * 2]; V2 gap = home ? K.Home - buf[bufN - 1] : default; int n = home ? K.PathPoints : K.PathPoints - 1;
    for (int i = 0; i < K.PathPoints; i++) { double s = (double)i / n; V2 q = BufAt(s * flyT) + gap * Ease(s); c.path[i * 2] = (float)q.x; c.path[i * 2 + 1] = (float)q.y; } if (home) { c.path[0] = 0; c.path[1] = (float)-K.HomeR; c.note = NoteOf(c.teeth); } else c.note = NoteOf(24);      // also one that never comes home is heard: when it touches the second porch, or something on its way
  }
  void CrackInTwo(Comet c, double t) {
    double turn = .16 + .1 * Rnd(); if (Rnd() < .5) turn = -turn; double cs = Math.Cos(turn), sn = Math.Sin(turn); int pre = Math.Max(1, (int)((t - c.born) / M)); if (pre > MaxPts / 2) return; var p = c.splitP; var v = new V2(c.splitV.x * cs - c.splitV.y * sn, c.splitV.x * sn + c.splitV.y * cs);
    double real = t - c.born; for (int i = 0; i < pre; i++) buf[i] = FlightPos(c, i * M * real / (pre * M)); splitT = 0; bool sp = pSplit, sk = pSkip; pSplit = false; pSkip = false; Fly(p, v, t, maxFlight, true, pre); pSplit = sp; pSkip = sk;
    var k = new Comet { id = S.nextId++, state = CometState.Flying, size = c.size, byArm = c.byArm, born = t - pre * M, angle = c.angle, power = c.power, p = p, v = v }; k.lead = k.id; Bend(k); S.comets.Add(k); Emit(EvKind.Split, GridOf(t) * K.Grid, k.id, 0, c.id, 0, DegreeNote(16), .7, 0, p);
  }
  /// How many turns of its loop a wired comet has made at time t (whole part: turns, fraction: where on the loop).
  public double Phase(Comet c, double t) { if (c.wrap) { double s = Math.Max(0, Math.Min(1, 1 - (everyT - t) / (WarpG * K.Grid))); return c.warpA + (c.warpB - c.warpA) * (s * .55 + .45 * s * s * (3 - 2 * s)); } return (t - c.phase0) / (c.teeth * K.Tooth); }
  /// A point on the comet's wire, phase 0..1 (smooth between the stored points).
  public static V2 PathAt(Comet c, double phase) {
    phase -= Math.Floor(phase); var q = c.path; const int N = K.PathPoints; double u = phase * N; int i = (int)u; double f = u - i; if (i >= N) i = 0; int a = (i + N - 1) % N * 2, b = i * 2, d = (i + 1) % N * 2, e = (i + 2) % N * 2; return Cat(new V2(q[a], q[a + 1]), new V2(q[b], q[b + 1]), new V2(q[d], q[d + 1]), new V2(q[e], q[e + 1]), f);
  }
  V2 FlightPos(Comet c, double flown) {
    if (c.fate == "last") flown = flown / LastDur * c.dur; double s = c.dur > 0 ? flown / c.dur : 1; if (s <= 0) return K.Home; if (c.fate == "home") return s >= 1 ? K.Home : PathAt(c, s); const int N = K.PathPoints; var q = c.path; if (s >= 1) return new V2(q[N * 2 - 2], q[N * 2 - 1]);
    double u = s * (N - 1); int i = (int)u; int a = Math.Max(0, i - 1) * 2, b = i * 2, d = Math.Min(N - 1, i + 1) * 2, e = Math.Min(N - 1, i + 2) * 2; return Cat(new V2(q[a], q[a + 1]), new V2(q[b], q[b + 1]), new V2(q[d], q[d + 1]), new V2(q[e], q[e + 1]), u - i);
  }
  public V2 CometPos(Comet c, double t) {
    if (c.state == CometState.Flying) return FlightPos(c, t - c.born); if (c.state == CometState.Leaving || c.state == CometState.Gone) return c.p + c.v * Math.Max(0, t - c.born);
    if (!c.wrap && t <= c.phase0) return t > c.phase0 - 30 && c.train == 0 && c.homes <= 1 && c.born < c.phase0 - .01 && c.dur > 0 ? FlightPos(c, t - c.born) : K.Home; return PathAt(c, Phase(c, t));
  }
  V2 PathVel(Comet c, double phase, double period) { const double e = 1e-3; V2 d = PathAt(c, phase + e) - PathAt(c, phase - e); return d * (1 / (2 * e * Math.Max(.1, period))); }
  public V2 CometVel(Comet c, double t) { if (c.state == CometState.Leaving || c.state == CometState.Gone) return c.v; const double h = .01; return (CometPos(c, t + h) - CometPos(c, t - h)) * (1 / (2 * h)); }
}
}
