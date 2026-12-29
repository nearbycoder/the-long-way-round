// A music-box cylinder. Sixty-four teeth once round, thirty-two seconds, the same as in the game.
import { TOOTH, midi, at } from './orbit.js';
import * as snd from './sound.js';
const TAU = Math.PI * 2, LOOP = 64, ROWS = 15;
const HERS = [1, 1, 4, 4, 2, 2, 3, 0].flatMap((r, b) => [[0, 0], [2, 2], [4, 4], [6, 2], ...(b % 2 ? [[7, 3]] : [])].map(([t, d]) => ({ t: b * 8 + t, r: r + d, v: t ? .26 : .4 })));      // Winifred's left hand, already on the brass
export class Cylinder {
  constructor(c) { this.c = c; this.g = c.getContext('2d'); this.mode = 'fair'; this.pins = []; this.rot = 0; this.on = false; this.tines = new Float32Array(ROWS + 1);
    new ResizeObserver(() => this.size()).observe(c); this.size(); document.addEventListener('visibilitychange', () => { if (this.on) this.run(); }); new IntersectionObserver(e => { this.seen = e[0].isIntersecting; if (this.seen) { this.draw(); this.run(); } }).observe(c); }
  size() { const b = this.c.getBoundingClientRect(); if (b.width < 80 || b.height < 60) return; const d = Math.min(2, devicePixelRatio || 1); this.d = d; this.W = b.width; this.H = b.height; this.c.width = b.width * d; this.c.height = b.height * d; this.tex = null; this.draw(); }
  /** The last sixty-four teeth of whatever is going round at the top of the page. */
  record(o) {
    const own = this.pins.filter(p => p.own), out = []; const end = o.t / TOOTH, from = end - LOOP;
    for (const w of o.wires) for (let k = Math.ceil((from - w.t0 / TOOTH) / w.o.teeth); ; k++) { const t = w.t0 / TOOTH + k * w.o.teeth; if (t >= end) break; out.push({ t: (Math.round((((t % LOOP) + LOOP) % LOOP) * 4) / 4) % LOOP, r: Math.max(0, Math.min(ROWS, w.deg + 1)), v: .55 }); }
    // and every world a comet brushed past on the way
    const p = {}; for (const w of o.wires) o.worlds.forEach((q, i) => { let a = 9, b = 9; const r = 10 * (q.teeth / 12) ** (2 / 3); for (let t = 0; t <= LOOP; t += .125) { const s = (from + t) * TOOTH; at(w.o, s - w.t0, p); const u = q.ph + TAU * s / (q.teeth * TOOTH), d = Math.hypot(p.x - Math.cos(u) * r, p.y - Math.sin(u) * r); if (a < 1.6 && b > a && d > a) out.push({ t: Math.round((((from + t) % LOOP) + LOOP) % LOOP * 4) / 4 % LOOP, r: q.deg + 3 + i, v: .3 }); b = a; a = d; } });
    this.pins = out.concat(HERS, own); this.draw();
  }
  toggle(t, r, only) { t = Math.round(((t % LOOP) + LOOP) % LOOP * 2) / 2 % LOOP; const i = this.pins.findIndex(p => p.r === r && Math.abs(p.t - t) < 1); if (i >= 0 && !only) this.pins.splice(i, 1); else if (i < 0) { this.pins.push({ t, r, v: .6, own: true }); snd.note(midi(this.mode, r - 1), 0, .5, 'musicbox', this.pan(r)); this.tines[r] = 1; } this.draw(); this.run(); }
  pan(r) { return (r / ROWS - .5) * 1.1; }
  geo() { const W = this.W, H = this.H, m = Math.max(34, W * .07); return { x0: m, x1: W - m, cy: H * .46, R: H * .37 }; }
  hit(px, py) { const { x0, x1, cy, R } = this.geo(), s = (py - cy) / R; if (px < x0 || px > x1 || Math.abs(s) > .97) return null; return { t: (this.rot - Math.asin(s) / TAU * LOOP), r: Math.round((px - x0) / (x1 - x0) * (ROWS + 1) - .5) }; }
  play(on) { this.on = on; this.last = performance.now(); this.run(); }
  run() { if (this.live || !this.seen) return; this.live = true; this.last = performance.now(); const f = n => { const dt = Math.min(.3, Math.max(0, (n - this.last) / 1000)); this.last = n; let busy = this.on;
    if (this.on) { const a = this.rot - COMB, b = a + dt / TOOTH; for (const p of this.pins) { const q = ((p.t - a) % LOOP + LOOP) % LOOP; if (q < b - a) { snd.note(midi(this.mode, p.r - 1), snd.now() + q * TOOTH, p.v, 'musicbox', this.pan(p.r)); this.tines[p.r] = 1; p.lit = 1; } } this.rot = (this.rot + dt / TOOTH) % LOOP; }
    for (let i = 0; i <= ROWS; i++) if (this.tines[i] > .01) { this.tines[i] *= Math.exp(-dt * 5); busy = true; } for (const p of this.pins) if (p.lit > .01) { p.lit -= dt * 1.6; busy = true; }
    this.draw(); if (busy && this.seen && !document.hidden) requestAnimationFrame(f); else this.live = false; }; requestAnimationFrame(f); }
  metal() {
    const { x0, x1, cy, R } = this.geo(), c = document.createElement('canvas'); c.width = this.c.width; c.height = this.c.height; const g = c.getContext('2d'); g.scale(this.d, this.d); const v = g.createLinearGradient(0, cy - R, 0, cy + R);
    [[0, '#3a260c'], [.07, '#7d5a22'], [.2, '#d9b265'], [.29, '#fff3c9'], [.36, '#e2bc70'], [.55, '#a67a34'], [.78, '#5f421a'], [.93, '#2c1c09'], [1, '#6b4a1c']].forEach(s => v.addColorStop(...s));
    g.fillStyle = '#0008'; g.filter = 'blur(12px)'; g.fillRect(x0, cy + R * .7, x1 - x0, R * .55); g.filter = 'none';
    g.fillStyle = '#c9d2d3'; const s = g.createLinearGradient(0, cy - 8, 0, cy + 8); s.addColorStop(0, '#4b565a'); s.addColorStop(.35, '#f1f6f6'); s.addColorStop(1, '#2a3337'); g.fillStyle = s; g.fillRect(0, cy - R * .08, this.W, R * .16);
    g.fillStyle = v; g.fillRect(x0, cy - R, x1 - x0, R * 2); let q = 41; const r = () => (q = q * 16807 % 2147483647) / 2147483647;
    for (let i = 0; i < 260; i++) { const y = cy - R + r() * 2 * R, a = x0 + r() * (x1 - x0), w = (.05 + r() * .5) * (x1 - x0); g.fillStyle = r() < .5 ? '#fff4cf' : '#2a1a06'; g.globalAlpha = .02 + r() * .06; g.fillRect(a, y, Math.min(w, x1 - a), .5 + r() * 1.1); } g.globalAlpha = 1;
    for (const x of [x0 - 13, x1]) { g.fillStyle = v; g.fillRect(x, cy - R * 1.09, 13, R * 2.18); g.fillStyle = '#0006'; g.fillRect(x === x1 ? x : x + 12, cy - R, 1.5, 2 * R); for (let i = 0; i < 44; i++) { const a = (i + .5) / 44 * Math.PI - Math.PI / 2, y = cy + Math.sin(a) * R * 1.09; g.fillStyle = '#1d1206aa'; g.fillRect(x, y, 13, Math.max(.6, Math.cos(a) * 3)); } }
    this.tex = c;
  }
  draw() {
    const g = this.g; if (!this.W) return; if (!this.tex) this.metal(); const { x0, x1, cy, R } = this.geo(), dx = (x1 - x0) / (ROWS + 1); g.setTransform(1, 0, 0, 1, 0, 0); g.clearRect(0, 0, this.c.width, this.c.height); g.drawImage(this.tex, 0, 0); g.setTransform(this.d, 0, 0, this.d, 0, 0);
    g.fillStyle = '#fff2c4'; for (let i = 0; i < 16; i++) { const a = -(i * 4 - this.rot) / LOOP * TAU, c = Math.cos(a); if (c > .02) { g.globalAlpha = .06 + c * .1; g.fillRect(x0, cy + Math.sin(a) * R, x1 - x0, i % 4 ? .7 : 1.6); } }
    g.globalAlpha = 1; const pr = Math.max(2.2, Math.min(5, dx * .13));
    for (const p of this.pins) { const a = -(p.t - this.rot) / LOOP * TAU, c = Math.cos(a); if (c < .04) continue; const x = x0 + (p.r + .5) * dx, s = Math.sin(a), y = cy + s * R, h = pr * 1.7; const tx = x, ty = y + s * h; g.lineCap = 'round'; g.strokeStyle = '#1a0f04aa'; g.lineWidth = pr * 1.7; g.beginPath(); g.moveTo(x + 1.5, y + 2.6); g.lineTo(tx + 2, ty + 4); g.stroke(); g.strokeStyle = s < .3 ? '#f1f4ee' : '#aeb6b2'; g.lineWidth = pr * 1.4; g.beginPath(); g.moveTo(x, y); g.lineTo(tx, ty); g.stroke(); g.fillStyle = p.lit > 0 ? '#fff' : '#fffef4'; g.beginPath(); g.arc(tx - .5, ty - .6, pr * .5, 0, TAU); g.fill(); if (p.lit > 0) { g.globalCompositeOperation = 'lighter'; const q = g.createRadialGradient(tx, ty, 0, tx, ty, 26); q.addColorStop(0, `rgba(255,200,110,${p.lit * .8})`); q.addColorStop(1, 'rgba(255,170,80,0)'); g.fillStyle = q; g.fillRect(tx - 26, ty - 26, 52, 52); g.globalCompositeOperation = 'source-over'; } }
    // the comb
    const ty = cy + Math.sin(COMB / LOOP * TAU) * R, by = Math.min(this.H - 16, cy + R * 1.16);
    for (let r = 0; r <= ROWS; r++) { const x = x0 + (r + .5) * dx, w = dx * .56, k = this.tines[r] > .02 ? Math.sin(performance.now() * .09 + r) * this.tines[r] * 2.4 : 0, l = by + 4, t = g.createLinearGradient(x - w / 2, 0, x + w / 2, 0); t.addColorStop(0, '#5b676b'); t.addColorStop(.3, this.tines[r] > .1 ? '#fff' : '#e7eeee'); t.addColorStop(1, '#59656a'); g.fillStyle = '#0006'; g.fillRect(x - w / 2 + 3, ty + 8, w, l - ty - 4); g.fillStyle = t; g.beginPath(); g.moveTo(x - w / 2, l); g.lineTo(x - w * .3 + k, ty + 3); g.lineTo(x + w * .3 + k, ty + 3); g.lineTo(x + w / 2, l); g.fill(); }
    const b = g.createLinearGradient(0, by - 3, 0, this.H); b.addColorStop(0, '#f4f8f7'); b.addColorStop(.18, '#8f9b9e'); b.addColorStop(1, '#2b3539'); g.fillStyle = b; g.fillRect(x0 - 20, by - 2, x1 - x0 + 40, this.H - by); for (const x of [x0 - 6, (x0 + x1) / 2, x1 + 6]) { g.fillStyle = '#c79b50'; g.beginPath(); g.arc(x, (by + this.H) / 2, 5, 0, TAU); g.fill(); g.strokeStyle = '#3a260c'; g.lineWidth = 1.2; g.beginPath(); g.moveTo(x - 3.4, (by + this.H) / 2 - 2); g.lineTo(x + 3.4, (by + this.H) / 2 + 2); g.stroke(); }
  }
}
const COMB = 10;                                     // the comb sits this many teeth in front of the middle
