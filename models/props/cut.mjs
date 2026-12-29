// Puts a beauty render and its white-on-black twin together into one straight-alpha PNG with padded edges.
//   node cut.mjs beauty.png matte.png out.png W H [trim]
import { execFileSync } from 'node:child_process'
const [, , beauty, matte, out, W, H, trim] = process.argv, w = +W, h = +H
const size = execFileSync('magick', ['identify', '-format', '%w %h', beauty]).toString().trim().split(' ').map(Number), [sw, sh] = size
const raw = f => execFileSync('magick', [f, '-depth', '8', '-alpha', 'off', 'rgb:-'], { maxBuffer: 1 << 30 })
const lin = Float32Array.from({ length: 256 }, (_, i) => Math.pow(i / 255, 2.2))
const b = raw(beauty), m = raw(matte), n = sw * sh, a = new Float32Array(n), c = new Float32Array(n * 3)
let top = 1; for (let i = 0; i < n; i++) top = Math.max(top, m[i * 3 + 1])
for (let i = 0; i < n; i++) { const x = Math.pow(m[i * 3 + 1] / top, 1.35); a[i] = x < 0.015 ? 0 : x > 0.97 ? 1 : x; for (let k = 0; k < 3; k++) c[i * 3 + k] = lin[b[i * 3 + k]] }
// colour under a soft edge comes from the nearest solid neighbours, so no background shows
let known = new Uint8Array(n); for (let i = 0; i < n; i++) known[i] = a[i] >= 0.97 ? 1 : 0
for (let pass = 0; pass < 14; pass++) { const next = known.slice()
  for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) { const i = y * sw + x; if (known[i]) continue; let r = 0, g = 0, l = 0, q = 0
    for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= sw || Y >= sh) continue; const j = Y * sw + X; if (!known[j]) continue; r += c[j * 3]; g += c[j * 3 + 1]; l += c[j * 3 + 2]; q++ }
    if (q) { c[i * 3] = r / q; c[i * 3 + 1] = g / q; c[i * 3 + 2] = l / q; next[i] = 1 } }
  known = next }
let mr = 0, mg = 0, mb = 0, q = 0; for (let i = 0; i < n; i++) if (a[i] > 0.5) { mr += c[i * 3]; mg += c[i * 3 + 1]; mb += c[i * 3 + 2]; q++ }
for (let i = 0; i < n; i++) if (!known[i]) { c[i * 3] = mr / q; c[i * 3 + 1] = mg / q; c[i * 3 + 2] = mb / q }
let x0 = 0, y0 = 0, k = sw / w
if (trim) { let l = sw, r = 0, t = sh, d = 0; for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) if (a[y * sw + x] > 0.03) { l = Math.min(l, x); r = Math.max(r, x); t = Math.min(t, y); d = Math.max(d, y) }
  k = Math.max((r - l + 1) / (w * 0.93), (d - t + 1) / (h * 0.93)); x0 = (l + r + 1) / 2 - w * k / 2; y0 = (t + d + 1) / 2 - h * k / 2 }
const o = Buffer.alloc(w * h * 4), g8 = v => Math.max(0, Math.min(255, Math.round(255 * Math.pow(Math.max(0, v), 1 / 2.2))))
for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { // tent filter, weighted by alpha
  const cx = x0 + (x + 0.5) * k - 0.5, cy = y0 + (y + 0.5) * k - 0.5, R = Math.max(1, k); let s = 0, sa = 0, r = 0, g = 0, l = 0, sc = 0
  for (let Y = Math.ceil(cy - R); Y <= cy + R; Y++) for (let X = Math.ceil(cx - R); X <= cx + R; X++) { const wt = (1 - Math.abs(X - cx) / R) * (1 - Math.abs(Y - cy) / R); if (wt <= 0) continue; const ix = Math.max(0, Math.min(sw - 1, X)), iy = Math.max(0, Math.min(sh - 1, Y)), i = iy * sw + ix, al = X === ix && Y === iy ? a[i] : 0, wc = wt * (al + 1e-4); s += wt; sa += wt * al; sc += wc; r += wc * c[i * 3]; g += wc * c[i * 3 + 1]; l += wc * c[i * 3 + 2] }
  const i = (y * w + x) * 4; o[i] = g8(r / sc); o[i + 1] = g8(g / sc); o[i + 2] = g8(l / sc); o[i + 3] = Math.round(255 * sa / s) }
execFileSync('magick', ['-size', `${w}x${h}`, '-depth', '8', 'rgba:-', '-strip', '-define', 'png:compression-level=9', out], { input: o })
