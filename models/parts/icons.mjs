// Turns the raw frames of the drawer film (linear EXR: beauty, matte, matte without glass, shade on the felt) into straight-alpha icons.
//   node icons.mjs <raw dir> <out dir> <names in film order...>    (SIZE=256, PREFIX=part_)
import { existsSync, readFileSync, writeFileSync, mkdirSync } from 'node:fs'; import { deflateSync, inflateSync, crc32 } from 'node:zlib'
const [raw, out, ...names] = process.argv.slice(2), OUT = +(process.env.SIZE_OUT || 256), PREFIX = process.env.PREFIX || 'part_', EV = +(process.env.EV || 1); mkdirSync(out, { recursive: true })
// OpenEXR, scanlines of half floats, zipped sixteen lines at a time
const half = new Float32Array(65536); for (let i = 0; i < 65536; i++) { const e = i >> 10 & 31, m = i & 1023; half[i] = (i & 32768 ? -1 : 1) * (e === 0 ? m * 2 ** -24 : e === 31 ? 65504 : (1 + m / 1024) * 2 ** (e - 15)) }
const exr = f => { const b = readFileSync(f); let p = 8, w = 0, h = 0, z = 0; const ch = [], str = () => { let e = p; while (b[e]) e++; const s = b.toString('latin1', p, e); p = e + 1; return s }
  while (b[p]) { const n = str(); str(); const l = b.readUInt32LE(p); p += 4; const q = p; if (n === 'channels') while (b[p]) { ch.push(str()); p += 16 } else if (n === 'compression') z = b[p]; else if (n === 'dataWindow') { w = b.readInt32LE(p + 8) + 1; h = b.readInt32LE(p + 12) + 1 } p = q + l } p++
  const rows = z === 3 ? 16 : 1, out = Object.fromEntries(ch.map(c => [c.toLowerCase(), new Float32Array(w * h)])), blocks = Math.ceil(h / rows)
  for (let k = 0; k < blocks; k++) { const o = Number(b.readBigUInt64LE(p + k * 8)), y0 = b.readInt32LE(o), len = b.readUInt32LE(o + 4), ny = Math.min(rows, h - y0), want = ny * w * ch.length * 2; let d = b.subarray(o + 8, o + 8 + len)
    if (z && len < want) { const t = inflateSync(d); for (let i = 1; i < t.length; i++) t[i] = t[i - 1] + t[i] - 128; d = Buffer.alloc(t.length); const m = t.length + 1 >> 1; for (let i = 0; i < m; i++) { d[2 * i] = t[i]; if (m + i < t.length) d[2 * i + 1] = t[m + i] } }
    let i = 0; for (let y = 0; y < ny; y++) for (const c of ch) { const a = out[c.toLowerCase()], r = (y0 + y) * w; for (let x = 0; x < w; x++, i += 2) a[r + x] = half[d[i] | d[i + 1] << 8] } }
  return { w, h, ...out } }
const png = (w, h, px) => { const row = Buffer.alloc((w * 4 + 1) * h); for (let y = 0; y < h; y++) px.copy(row, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4)
  const ch = (t, d) => { const b = Buffer.alloc(12 + d.length); b.writeUInt32BE(d.length, 0); b.write(t, 4, 'latin1'); d.copy(b, 8); b.writeUInt32BE(crc32(b.subarray(4, 8 + d.length)) >>> 0, 8 + d.length); return b }, ih = Buffer.alloc(13); ih.writeUInt32BE(w, 0); ih.writeUInt32BE(h, 4); ih[8] = 8; ih[9] = 6
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), ch('IHDR', ih), ch('IDAT', deflateSync(row, { level: 9 })), ch('IEND', Buffer.alloc(0))]) }
const clamp = x => x < 0 ? 0 : x > 1 ? 1 : x, enc = x => { x = clamp(x); return x <= 0.0031308 ? x * 12.92 : 1.055 * x ** (1 / 2.4) - 0.055 }
const film = x => { x = Math.max(0, x) * 0.92; return clamp(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14)) }
const blur = (a, w, h, r) => { let s = a; for (let k = 0; k < 3; k++) { const t = new Float32Array(w * h), u = new Float32Array(w * h), n = 2 * r + 1; for (let y = 0; y < h; y++) { let c = 0; for (let x = -r; x < w; x++) { if (x + r < w) c += s[y * w + x + r]; if (x - r - 1 >= 0) c -= s[y * w + x - r - 1]; if (x >= 0) t[y * w + x] = c / n } } for (let x = 0; x < w; x++) { let c = 0; for (let y = -r; y < h; y++) { if (y + r < h) c += t[(y + r) * w + x]; if (y - r - 1 >= 0) c -= t[(y - r - 1) * w + x]; if (y >= 0) u[y * w + x] = c / n } } s = u } return s }
const ONLY = process.env.ONLY ? process.env.ONLY.split(' ') : null
names.forEach((name, i) => { if (ONLY && !ONLY.includes(name)) return
  const f = k => `${raw}/f${i * 4 + k}.exr`; if (!existsSync(f(3))) return
  const B = exr(f(0)), A = exr(f(1)), O = exr(f(2)), S = exr(f(3)), { w, h } = B, n = w * h, bg = [B.r[0], B.g[0], B.b[0]], lit = S.g[w * 2 + 2]
  // lone bright specks are pulled down to their neighbours
  const lu = new Float32Array(n), v = new Float32Array(8); for (let k = 0; k < n; k++) lu[k] = B.r[k] * 0.3 + B.g[k] * 0.55 + B.b[k] * 0.15
  for (let y = 1; y < h - 1; y++) for (let x = 1; x < w - 1; x++) { const k = y * w + x; if (lu[k] < 1.35 * (lu[k - 1] + lu[k + 1] + lu[k - w] + lu[k + w]) * 0.25 + 0.01) continue; v[0] = lu[k - 1]; v[1] = lu[k + 1]; v[2] = lu[k - w]; v[3] = lu[k + w]; v[4] = lu[k - w - 1]; v[5] = lu[k - w + 1]; v[6] = lu[k + w - 1]; v[7] = lu[k + w + 1]; v.sort(); const top = v[6] * 1.15 + 0.01; if (lu[k] > top) { const f = top / lu[k]; B.r[k] *= f; B.g[k] *= f; B.b[k] *= f } }
  const P = [new Float32Array(n), new Float32Array(n), new Float32Array(n)], al = new Float32Array(n), hot = [new Float32Array(n), new Float32Array(n), new Float32Array(n)]; let glow = 0
  for (let k = 0; k < n; k++) {
    const a = clamp(A.g[k]), o = clamp(O.g[k]), p = [B.r[k], B.g[k], B.b[k]].map((x, c) => Math.max(0, x - (1 - a) * bg[c]) * EV), lum = film(p[0] * 0.3 + p[1] * 0.55 + p[2] * 0.15)
    let q = Math.max(o, a * 0.30); if (a > o) q = Math.max(q, Math.min(a, o + (a - o) * Math.min(1, 0.25 + lum * 1.1))); al[k] = q
    if (q > 0.004) { const m = p.map(x => x / q), top = Math.max(...m); for (let c = 0; c < 3; c++) { let x = film(m[c]); if (top > 2.2) x += (1 - x) * clamp((top - 2.2) / 14) * 0.7; P[c][k] = x * q } }
    if (Math.max(...p) > 2.3) { glow++; for (let c = 0; c < 3; c++) hot[c][k] = Math.min(3, p[c]) } }
  // the shade it lays on the felt, and a breath of light round anything that glows
  let sh = new Float32Array(n); for (let k = 0; k < n; k++) sh[k] = clamp((1 - S.g[k] / lit - 0.03) * 1.05); sh = blur(sh, w, h, Math.round(w / 180)); const g = hot.map(x => blur(x, w, h, Math.round(w / 34)))
  const s = w / OUT, px = Buffer.alloc(OUT * OUT * 4), rgb = [0, 1, 2].map(() => new Float32Array(OUT * OUT)), aa = new Float32Array(OUT * OUT)
  for (let y = 0; y < OUT; y++) for (let x = 0; x < OUT; x++) { let c = [0, 0, 0], a = 0; for (let v = 0; v < s; v++) for (let u = 0; u < s; u++) { const xx = x * s + u, yy = y * s + v, k = yy * w + xx, edge = clamp(Math.min(xx, yy, w - 1 - xx, h - 1 - yy) / (w * 0.07)), q = al[k], d = sh[k] * 0.62 * edge * (1 - q), gl = [0, 1, 2].map(j => g[j][k] * 0.42 * edge), ga = clamp(Math.max(...gl)) * (1 - q - d); a += q + d + ga * 0.8; for (let j = 0; j < 3; j++) c[j] += P[j][k] + [0.006, 0.010, 0.009][j] * d + gl[j] * (1 - 0.5 * q) }
    const k = y * OUT + x; aa[k] = a / (s * s); for (let j = 0; j < 3; j++) rgb[j][k] = aa[k] > 0.002 ? c[j] / a : 0 }
  // colour runs on under the clear pixels so that no dark line shows when the icon is scaled
  let has = aa.map(a => a > 0.02 ? 1 : 0); for (let pass = 0; pass < 10; pass++) { const nx = has.slice(); for (let y = 0; y < OUT; y++) for (let x = 0; x < OUT; x++) { const k = y * OUT + x; if (has[k]) continue; let m = 0, c = [0, 0, 0]; for (const [u, v] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + u, Y = y + v; if (X < 0 || Y < 0 || X >= OUT || Y >= OUT || !has[Y * OUT + X]) continue; m++; for (let j = 0; j < 3; j++) c[j] += rgb[j][Y * OUT + X] } if (m) { nx[k] = 1; for (let j = 0; j < 3; j++) rgb[j][k] = c[j] / m } } has = nx }
  for (let k = 0; k < OUT * OUT; k++) { for (let j = 0; j < 3; j++) px[k * 4 + j] = Math.round(enc(rgb[j][k]) * 255); px[k * 4 + 3] = Math.round(clamp(aa[k]) * 255) }
  writeFileSync(`${out}/${PREFIX}${name}.png`, png(OUT, OUT, px)); console.log(`${name}: ${w} -> ${OUT}${glow > 40 ? ', glows' : ''}`)
})
