// The same sums the game does. One sun, inverse-square pull, so every loop closes exactly where it was thrown from.
export const R = 10, TOOTH = 0.5, SUN = 1.35;                       // Home's distance, seconds in a tooth, the sun's radius
export const GM = 4 * Math.PI ** 2 * R ** 3 / (12 * TOOTH) ** 2;    // so that a circle at Home's distance takes 12 teeth
export const axis = teeth => R * (teeth / 12) ** (2 / 3);           // Kepler's third law
export const MIN = 5, MAX = 32;                                     // teeth: the shortest and longest throw on this page

/** Throw from Home (0,-R) at an angle, hard enough to be back in a whole number of teeth. */
export function orbit(angle, teeth) {
  const a = axis(teeth), v = Math.sqrt(GM * (2 / R - 1 / a)), vx = Math.cos(angle) * v, vy = Math.sin(angle) * v, x = 0, y = -R;
  const k = v * v - GM / R, d = x * vx + y * vy, ex = (k * x - d * vx) / GM, ey = (k * y - d * vy) / GM, e = Math.hypot(ex, ey), h = x * vy - y * vx, s = Math.sign(h) || 1;
  const px = e > 1e-6 ? ex / e : 0, py = e > 1e-6 ? ey / e : -1, qx = -py * s, qy = px * s, b = a * Math.sqrt(Math.max(1e-6, 1 - e * e));
  const E0 = Math.atan2((x * qx + y * qy) / b, (x * px + y * py) / a + e), M0 = E0 - e * Math.sin(E0);
  return { angle, teeth, a, b, e, px, py, qx, qy, M0, T: teeth * TOOTH, near: a * (1 - e), far: a * (1 + e) };
}
/** Where on the loop, a given number of seconds after it left the hand. */
export function at(o, t, out = {}) {
  let M = (o.M0 + 2 * Math.PI * t / o.T) % (2 * Math.PI); if (M > Math.PI) M -= 2 * Math.PI; if (M < -Math.PI) M += 2 * Math.PI;
  let E = o.e > 0.8 ? Math.PI * Math.sign(M) * Math.min(1, Math.abs(M) * 1.2 + .15) : M + o.e * Math.sin(M);
  for (let i = 0; i < 7; i++) { const d = (E - o.e * Math.sin(E) - M) / (1 - o.e * Math.cos(E)); E -= d; if (Math.abs(d) < 1e-5) break; }
  const c = o.a * (Math.cos(E) - o.e), s = o.b * Math.sin(E); out.x = c * o.px + s * o.qx; out.y = c * o.py + s * o.qy; return out;
}
/** The loop as points, evenly spaced round the ellipse. */
export function points(o, n = 160) {
  const p = new Float32Array(n * 2 + 2);
  for (let i = 0; i <= n; i++) { const E = i / n * 2 * Math.PI, c = o.a * (Math.cos(E) - o.e), s = o.b * Math.sin(E); p[i * 2] = c * o.px + s * o.qx; p[i * 2 + 1] = c * o.py + s * o.qy; }
  return p;
}
// Modes, as they are in the game: semitones above the root.
export const MODES = {
  fair: { name: 'Fair Weather', root: 62, scale: [0, 2, 4, 7, 9] }, harbour: { name: 'Harbour', root: 62, scale: [0, 2, 3, 5, 7, 9, 10] },
  winter: { name: 'Winter', root: 62, scale: [0, 3, 5, 7, 10] }, lantern: { name: 'Lantern', root: 62, scale: [0, 2, 4, 6, 7, 9, 11] },
  road: { name: 'Old Road', root: 62, scale: [0, 2, 3, 7, 8] }, morning: { name: 'Clear Morning', root: 62, scale: [0, 2, 4, 5, 7, 9, 11] },
};
export const degree = teeth => Math.round(12 * (1 - Math.log(teeth / MIN) / Math.log(MAX / MIN)));      // farther out, lower note
export const midi = (mode, deg) => { const m = MODES[mode], n = m.scale.length; return m.root + m.scale[((deg % n) + n) % n] + 12 * Math.floor(deg / n); };
