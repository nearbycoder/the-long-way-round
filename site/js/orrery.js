// The toy at the top of the page: pull back, let go, it comes home.
import { R, SUN, MIN, MAX, TOOTH, orbit, at, points, degree, midi, axis } from './orbit.js';
import * as snd from './sound.js';

const TAU = Math.PI * 2, HUES = ['#ffd9a0', '#ffe7c4', '#d6f0e4', '#a9e4ec', '#bcd2ff', '#e6d2ff', '#ffd0c8'];
const glow = {};
function sprite(col) {
  if (glow[col]) return glow[col]; const c = document.createElement('canvas'); c.width = c.height = 128; const g = c.getContext('2d'), r = g.createRadialGradient(64, 64, 0, 64, 64, 64);
  for (let i = 0; i <= 24; i++) { const x = i / 24, a = Math.min(1, .9 * Math.exp(-x * x * 90) + .34 * Math.exp(-x * 7) * (1 - x) ** 1.5); r.addColorStop(x, i < 2 ? '#fff' : col + Math.round(a * 255).toString(16).padStart(2, '0')); } g.fillStyle = r; g.fillRect(0, 0, 128, 128); return glow[col] = c;
}
const rnd = s => () => { s = s * 16807 % 2147483647; return s / 2147483647; };

export class Orrery {
  constructor(canvas, o = {}) {
    this.c = canvas; this.g = canvas.getContext('2d'); this.o = { interactive: false, sun: [.5, .47], wires: [], max: 24, tilt: .9, zoom: 1, ...o };
    this.mode = 'fair'; this.wires = []; this.flying = null; this.pull = null; this.pops = []; this.rings = []; this.t = 0; this.homes = 0; this.glint = 0; this.id = 0; this.extent = this.view = o.extent ?? 13.4; this.dirty = true;
    this.still = matchMedia('(prefers-reduced-motion: reduce)').matches; this.key = { a: Math.PI * .06, k: .5, on: false };
    this.worlds = o.worlds ?? [{ teeth: 6, r: .5, ph: 1.2, col: ['#ffb38a', '#b8432a', '#3d0f10'], deg: 7, voice: 'glass' }, { teeth: 8, r: .62, ph: 3.6, col: ['#c9f5dc', '#3f9079', '#0d2e2b'], deg: 5, voice: 'glass' }];
    for (const [a, n, ph] of this.o.wires) this.add(orbit(a, n), -ph * n * TOOTH, true);
    new ResizeObserver(() => this.size()).observe(canvas); this.size();
    new IntersectionObserver(e => { this.seen = e[0].isIntersecting; if (this.seen) this.run(); }, { rootMargin: '80px' }).observe(canvas);
    if (this.o.interactive) this.listen();
  }
  // ---- sizes ----
  size() {
    const b = this.c.getBoundingClientRect(); if (b.width < 40 || b.height < 40) return; const d = Math.min(2, devicePixelRatio || 1) * (b.width > 1900 ? .75 : 1);
    this.W = b.width; this.H = b.height; this.d = d; this.c.width = b.width * d; this.c.height = b.height * d; this.small = Math.min(b.width, b.height); this.scale(); this.back = null; this.dirty = true; if (!this.live) this.frame(performance.now(), true);
  }
  scale() { const [fx, fy] = this.o.sun; this.k = Math.min(this.H * (1 - fy) / (this.view * .94 * this.o.tilt), this.W * .5 / (this.view * (this.W < 600 ? .74 : .9))) * this.o.zoom; this.cx = this.W * fx; this.cy = this.H * fy; }
  sx(x) { return this.cx + x * this.k; } sy(y) { return this.cy - y * this.k * this.o.tilt; }
  // ---- wires ----
  add(o, t0, quiet) {
    if (this.wires.length >= this.o.max) this.wires.shift();
    const w = { id: ++this.id, o, t0, p: points(o), deg: degree(o.teeth), lit: quiet ? 0 : 1, n: Math.floor((this.t - t0) / o.T + 1e-6), prev: [] }; w.col = HUES[((w.deg % 7) + 7) % 7]; this.wires.push(w); this.fit(); this.dirty = true; this.o.change?.(this); return w;
  }
  clear() { for (const w of this.wires) this.rings.push({ x: 0, y: -R, t: 0, c: w.col }); this.wires = []; this.flying = null; this.fit(); this.dirty = true; this.o.change?.(this); }
  fit() { if (this.o.extent) return; let f = 13.4; for (const w of this.wires) f = Math.max(f, Math.min(19, w.o.far * .72)); this.extent = f; }
  aim(vx, vy) {                                   // the pull, in fractions of a full pull, gives the throw: opposite, and stopped at a whole tooth
    const l = Math.min(1, Math.hypot(vx, vy)); if (l < .08) return null; const k = (l - .08) / .92, teeth = Math.round(MIN + 1 + (MAX - MIN - 1) * k ** 1.35);
    return orbit(Math.atan2(-vy, -vx), teeth);
  }
  throw(o) {
    if (!o || this.flying) return; const t0 = Math.ceil(this.t / (TOOTH / 4)) * TOOTH / 4;
    this.flying = { o, t0, col: HUES[((degree(o.teeth) % 7) + 7) % 7], sunk: o.near < SUN * .92 }; snd.puff(900, .5, .16); this.o.thrown?.(this.flying.o); this.run();
  }
  // ---- hands ----
  listen() {
    const c = this.c, full = () => Math.max(110, this.small * .28); let id = null, x0, y0;
    c.addEventListener('pointerdown', e => { if (e.button) return; if (e.pointerType === 'touch' && !this.near(e)) return; snd.wake(); id = e.pointerId; c.setPointerCapture(id); x0 = e.clientX; y0 = e.clientY; this.touched = true; this.ghost = null; this.key.on = false; this.pull = { x: 0, y: 0 }; this.run(); });
    c.addEventListener('pointermove', e => { if (e.pointerId !== id) return; this.set((e.clientX - x0) / full(), -(e.clientY - y0) / full()); });
    const up = e => { if (e.pointerId !== id) return; id = null; const o = this.pull && this.aim(this.pull.x, this.pull.y); this.pull = null; if (e.type === 'pointerup') this.throw(o); };
    c.addEventListener('pointerup', up); c.addEventListener('pointercancel', up);
    c.addEventListener('contextmenu', e => { if (this.pull) { e.preventDefault(); this.pull = null; id = null; } });
    // On a phone the page must still scroll: only a touch that starts near the machine is a throw.
    c.addEventListener('touchstart', e => { if (this.near(e.touches[0])) e.preventDefault(); }, { passive: false });
    c.addEventListener('keydown', e => {
      const k = this.key, n = { ArrowLeft: [.05, 0], ArrowRight: [-.05, 0], ArrowUp: [0, .04], ArrowDown: [0, -.04], a: [.05, 0], d: [-.05, 0], w: [0, .04], s: [0, -.04] }[e.key];
      if (n) { e.preventDefault(); snd.wake(); this.touched = true; this.ghost = null; k.on = true; k.a += n[0]; k.k = Math.max(.1, Math.min(1, k.k + n[1])); this.set(-Math.cos(k.a) * k.k, -Math.sin(k.a) * k.k); this.run(); }
      else if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); snd.wake(); this.touched = true; if (!this.pull) this.set(-Math.cos(k.a) * k.k, -Math.sin(k.a) * k.k); const o = this.aim(this.pull.x, this.pull.y); this.pull = null; k.on = false; this.throw(o); }
      else if (e.key === 'Escape') { this.pull = null; k.on = false; }
    });
    c.addEventListener('blur', () => { if (this.key.on) { this.key.on = false; this.pull = null; } });
  }
  near(e) { const b = this.c.getBoundingClientRect(), x = e.clientX - b.left, y = e.clientY - b.top; return x > this.W * .1 && x < this.W * .9 && y > this.H * .12 && y < this.H * .97; }
  set(x, y) { const l = Math.hypot(x, y), m = l > 1 ? 1 / l : 1; this.pull = { x: x * m, y: y * m }; const o = this.aim(this.pull.x, this.pull.y), n = o ? o.teeth : 0; if (n !== this.lastTeeth) { this.lastTeeth = n; if (n) snd.puff(2600 + n * 30, .018, .22); } }
  // ---- time ----
  run() { if (this.live || !this.seen) return; this.live = true; this.last = performance.now(); requestAnimationFrame(t => this.frame(t)); }
  frame(now, once) {
    if (!this.W) return; if (!once && (!this.seen || document.hidden)) { this.live = false; if (document.hidden) document.addEventListener('visibilitychange', () => this.run(), { once: true }); return; }
    const dt = once ? 0 : Math.min(.05, Math.max(0, (now - this.last) / 1000)); this.last = now; const idle = this.still && !this.touched; if (!idle) this.step(dt);
    this.draw(); if (!once) { if (idle) this.live = false; else requestAnimationFrame(t => this.frame(t)); }
  }
  step(dt) {
    this.t += dt; const ahead = .06, sound = this.o.interactive && snd.ready(), T = snd.now(), pay = [];
    if (Math.abs(this.view - this.extent) > .02) { this.view += (this.extent - this.view) * Math.min(1, dt * 1.6); this.scale(); this.dirty = true; }
    const f = this.flying; if (f && this.t > f.t0) {
      const p = at(f.o, this.t - f.t0); f.x = p.x; f.y = p.y;
      if (f.sunk && Math.hypot(p.x, p.y) < SUN) { this.flying = null; this.rings.push({ x: p.x, y: p.y, t: 0, c: '#ffb066', big: 1 }); snd.puff(500, .9, .25); this.o.lost?.(); }
      else if (this.t - f.t0 >= f.o.T) { this.flying = null; const w = this.add(f.o, f.t0); w.n = 0; }
    }
    for (const w of this.wires) {
      w.lit = Math.max(0, w.lit - dt * .9); const n = Math.floor((this.t + ahead - w.t0) / w.o.T + 1e-6);
      if (n > w.n) { w.n = n; w.lit = 1; pay.push(w); if (sound) snd.note(midi(this.mode, w.deg), T + ahead, .55, 'celesta', 0); }
      if (sound || this.pops) for (let i = 0; i < this.worlds.length; i++) { const p = at(w.o, this.t - w.t0), q = this.world(i), d = Math.hypot(p.x - q.x, p.y - q.y), a = w.prev[i] ?? [9, 9]; if (a[0] < 1.5 && a[1] > a[0] && d > a[0]) { q.w.hit = 1; if (sound) snd.note(midi(this.mode, q.w.deg), 0, .22, 'glass', q.x / 14); } w.prev[i] = [d, a[0]]; }
    }
    if (pay.length) { const s = pay.reduce((a, w) => a + w.o.teeth, 0) * pay.length; this.homes += pay.length; this.glint += s; this.lit = 1; this.rings.push({ x: 0, y: -R, t: 0, c: pay[0].col, big: pay.length > 1 }); this.pops.push({ s: '+' + s, t: 0 }); this.o.home?.(this); }
    this.lit = Math.max(0, (this.lit ?? 0) - dt * 1.4); for (const w of this.worlds) w.hit = Math.max(0, (w.hit ?? 0) - dt * 2);
    for (const l of [this.rings, this.pops]) { for (const r of l) r.t += dt; while (l[0]?.t > 1.4) l.shift(); }
    // Nobody has touched it yet: a hand shows how.
    if (this.o.interactive && !this.touched && !this.still && this.wires.length < 6) { const g = this.ghost ??= { t: -1.6, a: [.25, 2.72, -.42, 3.4][this.wires.length % 4], k: [.42, .55, .3, .66][this.wires.length % 4] }; if (!this.flying) g.t += dt; if (g.t > 0 && g.t < 1.7) { const k = g.k * Math.min(1, 1.12 * (1 - (1 - g.t / 1.5) ** 3)); this.pull = { x: -Math.cos(g.a) * k, y: -Math.sin(g.a) * k, ghost: true }; } else if (g.t >= 1.7) { const o = this.aim(this.pull?.x ?? 0, this.pull?.y ?? 0); this.pull = null; this.ghost = null; this.throw(o); } }
  }
  world(i) { const w = this.worlds[i], a = w.fix ?? w.ph + TAU * this.t / (w.teeth * TOOTH), r = axis(w.teeth); return { w, a, x: Math.cos(a) * r, y: Math.sin(a) * r }; }
  // ---- pictures ----
  path(g, p, oy = 0) { g.beginPath(); for (let i = 0; i < p.length; i += 2) { const x = this.sx(p[i]), y = this.sy(p[i + 1]) + oy; i ? g.lineTo(x, y) : g.moveTo(x, y); } }
  brass(g, x, y, r) { const c = g.createConicGradient ? g.createConicGradient(-.6, x, y) : g.createLinearGradient(x - r, y - r, x + r, y + r), s = ['#6b4a1c', '#e9c982', '#a87c36', '#5a3d16', '#c59a50', '#fff0c0', '#b78a41', '#5d4018', '#d8b266', '#6b4a1c']; s.forEach((k, i) => c.addColorStop(i / (s.length - 1), k)); return c; }
  gear(g, x, y, r, n, rot, hole = .55) {
    g.save(); g.translate(x, y); g.scale(1, this.o.tilt); g.rotate(rot); g.beginPath(); for (let i = 0; i < n * 4; i++) { const a = i / (n * 4) * TAU, q = (i & 3) < 2 ? r : r * (1 - 1.9 / n); g.lineTo(Math.cos(a) * q, Math.sin(a) * q); } g.closePath(); g.moveTo(r * hole, 0); g.arc(0, 0, r * hole, 0, TAU, true);
    g.rotate(-rot); g.fillStyle = this.brass(g, 0, 0, r); g.shadowColor = '#000a'; g.shadowBlur = 8 * this.d; g.shadowOffsetY = 4 * this.d; g.fill(); g.shadowColor = 'transparent'; g.lineWidth = .8; g.strokeStyle = '#fff3cf88'; g.stroke(); g.restore();
  }
  ground() {                                        // black glass with a sky a long way down in it, and the engraved chapter ring
    const c = document.createElement('canvas'); c.width = this.c.width; c.height = this.c.height; const g = c.getContext('2d'), r = rnd(7919), W = this.W, H = this.H; g.scale(this.d, this.d);
    if (!this.o.clear) {
      const n = document.createElement('canvas'), q = 1 / 7; n.width = Math.ceil(W * q); n.height = Math.ceil(H * q); const h = n.getContext('2d'), img = h.createImageData(n.width, n.height), blobs = Array.from({ length: 34 }, () => { const u = r(), c = [[18, 52, 66], [10, 34, 58], [58, 26, 40], [16, 60, 54], [64, 38, 18]][r() * 5 | 0]; return { x: n.width * (u + (r() - .5) * .3), y: n.height * (.78 - u * .56 + (r() - .5) * .5), s: ((.08 + r() * .2) * Math.max(n.width, n.height)) ** 2, c, a: .1 + r() * .19 }; });
      const wob = (x, y) => Math.sin(x * .11 + Math.sin(y * .07) * 2.1) * Math.cos(y * .09 + Math.sin(x * .05) * 2.6);
      for (let y = 0, i = 0; y < n.height; y++) for (let x = 0; x < n.width; x++, i += 4) { let R0 = 5, G0 = 7, B0 = 11; const w = 1 + .55 * wob(x, y) + .25 * wob(x * 2.7 + 9, y * 2.7); for (const b of blobs) { const d = ((x - b.x) ** 2 + (y - b.y) ** 2) / b.s; if (d < 1) { const f = (1 - d) ** 2 * b.a * w; R0 += b.c[0] * f; G0 += b.c[1] * f; B0 += b.c[2] * f; } } const e = Math.random() - .5; img.data[i] = R0 + e; img.data[i + 1] = G0 + e; img.data[i + 2] = B0 + e; img.data[i + 3] = 255; }
      h.putImageData(img, 0, 0); g.imageSmoothingQuality = 'high'; g.drawImage(n, 0, 0, W, H); g.globalCompositeOperation = 'lighter';
      for (let i = 0; i < W * H / 2400; i++) { const b = r() ** 6; g.fillStyle = `rgba(${200 + r() * 55 | 0},${215 + r() * 30 | 0},255,${.12 + b * .7})`; g.beginPath(); g.arc(r() * W, r() * H, .35 + b * 1.1, 0, TAU); g.fill(); }
      g.globalCompositeOperation = 'source-over';
    }
    const l = g.createRadialGradient(this.cx, this.cy, 0, this.cx, this.cy, this.k * 13); l.addColorStop(0, '#ffb45a3a'); l.addColorStop(.3, '#ff9a401a'); l.addColorStop(1, '#ff8a3000'); g.fillStyle = l; g.fillRect(0, 0, W, H); return c;
  }
  machine() {                                       // everything that stays put until a wire is added: ring, arms' tracks, wires and their reflections in the glass
    const c = this.wireCanvas ??= document.createElement('canvas'); if (c.width !== this.c.width || c.height !== this.c.height) { c.width = this.c.width; c.height = this.c.height; } const g = c.getContext('2d'), k = this.k; g.setTransform(this.d, 0, 0, this.d, 0, 0); g.clearRect(0, 0, this.W, this.H); g.lineJoin = 'round';
    const ring = (r, w, a) => { g.globalAlpha = a; g.beginPath(); g.ellipse(this.cx, this.cy, r * k, r * k * this.o.tilt, 0, 0, TAU); g.lineWidth = w; g.strokeStyle = this.brass(g, this.cx, this.cy, r * k); g.stroke(); g.globalAlpha = 1; };
    for (const w of this.worlds) ring(axis(w.teeth), 1, .35); ring(R, 5, .9); g.globalAlpha = .7; g.beginPath(); g.ellipse(this.cx, this.cy, R * k - 1, (R * k - 1) * this.o.tilt, 0, 0, TAU); g.lineWidth = 1; g.strokeStyle = '#1a1006'; g.stroke(); g.globalAlpha = 1;
    for (let i = 0; i < 96; i++) { const a = i / 96 * TAU, m = i % 8 === 0, r0 = R + .28, r1 = r0 + (m ? .62 : i % 4 ? .2 : .36); g.beginPath(); g.moveTo(this.sx(Math.cos(a) * r0), this.sy(Math.sin(a) * r0)); g.lineTo(this.sx(Math.cos(a) * r1), this.sy(Math.sin(a) * r1)); g.lineWidth = m ? 1.6 : .8; g.strokeStyle = m ? '#d9b76e' : '#a9843f99'; g.stroke(); }
    const off = Math.max(7, k * .55);
    for (const w of this.wires) { this.path(g, w.p, off); g.strokeStyle = '#c08a4a'; for (const [q, a] of [[7, .035], [3.5, .06], [1.2, .1]]) { g.lineWidth = q; g.globalAlpha = a; g.stroke(); } }
    g.globalAlpha = 1; for (const w of this.wires) { this.path(g, w.p); g.strokeStyle = '#1d1206'; g.lineWidth = 3.4; g.stroke(); g.strokeStyle = '#80591f'; g.lineWidth = 2.2; g.stroke(); }
    for (const w of this.wires) { const p = w.p; g.strokeStyle = '#ffe3a0'; for (let i = 0; i < p.length - 2; i += 4) { const x = p[i], y = p[i + 1], r = Math.hypot(x, y), tx = p[(i + 4) % (p.length - 2)] - x, ty = p[(i + 5) % (p.length - 2)] - y, s = Math.abs(tx * y - ty * x) / (Math.hypot(tx, ty) * r + 1e-6), e = i + 4 < p.length ? i + 4 : i + 2; g.globalAlpha = Math.min(1, .1 + (.35 + .65 * s ** 3) * 9 / (r + 4) * .8); g.lineWidth = 1 + 1.1 * Math.max(0, 1 - r / 14); g.beginPath(); g.moveTo(this.sx(x), this.sy(y) - .5); if (e + 1 < p.length) g.lineTo(this.sx(p[e]), this.sy(p[e + 1]) - .5); g.stroke(); } }
    g.globalAlpha = 1; this.dirty = false;
  }
  ball(g, x, y, r, col, lx, ly) { const a = Math.atan2(ly - y, lx - x), q = g.createRadialGradient(x + Math.cos(a) * r * .5, y + Math.sin(a) * r * .5, r * .05, x, y, r * 1.05); q.addColorStop(0, col[0]); q.addColorStop(.45, col[1]); q.addColorStop(1, col[2]); g.fillStyle = q; g.beginPath(); g.arc(x, y, r, 0, TAU); g.fill(); g.beginPath(); g.arc(x, y, r - .6, a - 1.1, a + 1.1); g.strokeStyle = '#fff6da'; g.globalAlpha = .7; g.lineWidth = 1.2; g.stroke(); g.globalAlpha = 1; }
  head(g, o, t, col, size = 1, len = 46) {          // a tail is one tapering ribbon along the path it has just flown, fading by thirds
    const p = {}, k = this.k, X = [], Y = [], step = .02, wired = this.flying?.o !== o;
    for (let i = 0; i <= len; i++) { if (!wired && t - i * step < 0) break; at(o, t - i * step, p); X.push(this.sx(p.x)); Y.push(this.sy(p.y)); }
    const n = X.length - 1; g.globalCompositeOperation = 'lighter'; g.fillStyle = col;
    if (n > 2) for (const [part, wide, a] of [[1, .17, .22], [.6, .16, .3], [.28, .14, .45]]) { const m = Math.max(2, Math.floor(n * part)), L = [], Q = []; for (let i = 0; i <= m; i++) { const j = Math.min(n, i + 1), h = Math.max(0, i - 1), dx = X[j] - X[h], dy = Y[j] - Y[h], l = Math.hypot(dx, dy) || 1, w = k * wide * size * (1 - i / m) ** .8; L.push(X[i] - dy / l * w, Y[i] + dx / l * w); Q.push(X[i] + dy / l * w, Y[i] - dx / l * w); } g.globalAlpha = a; g.beginPath(); g.moveTo(L[0], L[1]); for (let i = 2; i < L.length; i += 2) g.lineTo(L[i], L[i + 1]); for (let i = Q.length - 2; i >= 0; i -= 2) g.lineTo(Q[i], Q[i + 1]); g.fill(); }
    const q = Math.max(16, k * 2.1) * size; g.globalAlpha = 1; g.drawImage(sprite(col), X[0] - q, Y[0] - q, q * 2, q * 2); g.globalCompositeOperation = 'source-over';
  }
  draw() {
    const g = this.g, k = this.k, cx = this.cx, cy = this.cy, tilt = this.o.tilt; this.back ??= this.ground(); if (this.dirty) this.machine();
    g.setTransform(1, 0, 0, 1, 0, 0); g.clearRect(0, 0, this.c.width, this.c.height); g.drawImage(this.back, 0, 0); g.drawImage(this.wireCanvas, 0, 0); g.setTransform(this.d, 0, 0, this.d, 0, 0);
    // arms and worlds
    const ws = this.worlds.map((_, i) => this.world(i));
    for (const q of ws) { const x = this.sx(q.x), y = this.sy(q.y), ux = Math.cos(q.a), uy = -Math.sin(q.a) * tilt, l = Math.hypot(ux, uy), nx = -uy / l, ny = ux / l, w0 = k * .24, w1 = k * .1, bx = cx - ux * k * 2.6, by = cy - uy * k * 2.6; g.beginPath(); g.moveTo(bx + nx * w0, by + ny * w0); g.lineTo(x + nx * w1, y + ny * w1); g.lineTo(x - nx * w1, y - ny * w1); g.lineTo(bx - nx * w0, by - ny * w0); g.closePath(); const b = g.createLinearGradient(cx + nx * w0, cy + ny * w0, cx - nx * w0, cy - ny * w0); b.addColorStop(0, '#4b3313'); b.addColorStop(.45, '#f3d690'); b.addColorStop(.6, '#b98b3f'); b.addColorStop(1, '#3a260c'); g.fillStyle = b; g.shadowColor = '#000c'; g.shadowBlur = 6 * this.d; g.shadowOffsetY = 5 * this.d; g.fill(); g.shadowColor = 'transparent'; this.ball(g, bx, by, k * .36, ['#fff0c2', '#a97b33', '#36240b'], cx, cy); }
    this.gear(g, cx, cy, k * 2.75, 48, this.t * TAU / 24, .74); this.gear(g, cx, cy, k * 2.0, 24, -this.t * TAU / 12, .5);
    for (const q of ws) { const x = this.sx(q.x), y = this.sy(q.y), r = Math.max(4, q.w.r * k); if (q.w.hit > 0) { g.globalCompositeOperation = 'lighter'; g.globalAlpha = q.w.hit; g.drawImage(sprite('#ffe7c4'), x - r * 3.4, y - r * 3.4, r * 6.8, r * 6.8); g.globalAlpha = 1; g.globalCompositeOperation = 'source-over'; } if (q.w.r < 1) { g.beginPath(); g.arc(x, y, r * 1.32, 0, TAU); g.fillStyle = '#d5ad60'; g.fill(); g.beginPath(); g.arc(x, y, r * 1.12, 0, TAU); g.fillStyle = '#2b1b08'; g.fill(); } if (q.w.rings) { g.strokeStyle = '#e6c582'; for (const [e, l] of [[1.55, 3], [1.85, 1.4], [2.1, 2.2]]) { g.lineWidth = l * Math.max(.6, k / 18); g.beginPath(); g.ellipse(x, y, r * e, r * e * .42, -.35, 0, TAU); g.stroke(); } } this.ball(g, x, y, r, q.w.col, cx, cy); if (q.w.rings) for (const [e, l] of [[1.55, 3], [1.85, 1.4], [2.1, 2.2]]) { g.strokeStyle = '#f3d999'; g.lineWidth = l * Math.max(.6, k / 18); g.beginPath(); g.ellipse(x, y, r * e, r * e * .42, -.35, 0, Math.PI); g.stroke(); } }
    // plucked wires
    g.globalCompositeOperation = 'lighter'; for (const w of this.wires) if (w.lit > .02) { this.path(g, w.p); g.strokeStyle = w.col; g.globalAlpha = w.lit ** 2 * .22; g.lineWidth = 6; g.stroke(); g.globalAlpha = w.lit ** 2 * .75; g.lineWidth = 1.5; g.stroke(); } g.globalAlpha = 1; g.globalCompositeOperation = 'source-over';
    // the sun
    const f = 1 + Math.sin(this.t * 2.1) * .015, sr = SUN * k * .92 * f, s = g.createRadialGradient(cx - sr * .2, cy - sr * .25, 0, cx, cy, sr); s.addColorStop(0, '#fffbe8'); s.addColorStop(.55, '#ffd98a'); s.addColorStop(.88, '#ff9c3a'); s.addColorStop(1, '#c8531a'); g.fillStyle = s; g.beginPath(); g.arc(cx, cy, sr, 0, TAU); g.fill();
    g.globalCompositeOperation = 'lighter'; const h = g.createRadialGradient(cx, cy, sr * .6, cx, cy, sr * 5.2); h.addColorStop(0, '#ffb65a88'); h.addColorStop(.25, '#ff983a33'); h.addColorStop(1, '#ff7a2000'); g.fillStyle = h; g.beginPath(); g.arc(cx, cy, sr * 5.2, 0, TAU); g.fill(); g.globalCompositeOperation = 'source-over';
    if (this.o.ember) { const a = 2.02, x = this.sx(Math.cos(a) * 12), y = this.sy(Math.sin(a) * 12), q = k * 5; g.globalCompositeOperation = 'lighter'; g.drawImage(sprite('#ff7a48'), x - q * 1.5, y - q * 1.5, q * 3, q * 3); g.globalCompositeOperation = 'source-over'; this.ball(g, x, y, k * 1.15, ['#fff2d8', '#ff7b3d', '#a52a12'], cx, cy); }
    if (this.o.dark) { g.fillStyle = '#04070bd9'; g.fillRect(0, 0, this.W, this.H); g.globalCompositeOperation = 'lighter'; for (const w of this.wires) { const h = at(w.o, this.t - w.t0), x = this.sx(h.x), y = this.sy(h.y), l = g.createRadialGradient(x, y, 0, x, y, k * 7); l.addColorStop(0, '#fff'); l.addColorStop(1, '#0000'); g.save(); g.beginPath(); g.arc(x, y, k * 7, 0, TAU); g.clip(); this.path(g, w.p); g.strokeStyle = '#d3a95c'; g.globalAlpha = .5; g.lineWidth = 1.4; g.stroke(); g.restore(); } g.globalAlpha = .9; const c = k * 2.4; g.drawImage(sprite('#d9622c'), cx - c, cy - c, c * 2, c * 2); for (const [a, r] of [[1.9, 17], [.6, 15], [3.7, 13]]) for (let i = 1; i < 4; i++) { g.globalAlpha = .34 / i; g.strokeStyle = '#7fb9c4'; g.lineWidth = 1; g.beginPath(); g.ellipse(this.sx(Math.cos(a) * r), this.sy(Math.sin(a) * r), k * i * .9, k * i * .9 * tilt, 0, 0, TAU); g.stroke(); } g.globalAlpha = 1; g.globalCompositeOperation = 'source-over'; }
    this.home(g); if (this.o.moon) { const x = this.sx(2.1), y = this.sy(-R + 2.2); g.strokeStyle = '#b98b3f'; g.lineWidth = 1; g.globalAlpha = .6; g.beginPath(); g.ellipse(this.sx(0), this.sy(-R), k * 3.04, k * 3.04 * tilt, 0, 0, TAU); g.stroke(); g.globalAlpha = 1; this.ball(g, x, y, k * .62, ['#fffdf0', '#cfc7ae', '#4a4434'], cx, cy); }
    for (const w of this.wires) this.head(g, w.o, this.t - w.t0, w.col, .85); const fl = this.flying; if (fl) { if (this.t > fl.t0) { g.globalAlpha = .5; this.head(g, fl.o, this.t - fl.t0, fl.col, 1.2, 60); } }
    for (const r of this.rings) { const u = r.t / (r.big ? 1.2 : .9); if (u >= 1) continue; g.globalAlpha = (1 - u) ** 2 * .9; g.strokeStyle = r.c; g.lineWidth = 2.4 * (1 - u) + .4; const q = k * (.9 + (r.big ? 4.2 : 2.4) * (1 - (1 - u) ** 3)); g.beginPath(); g.ellipse(this.sx(r.x), this.sy(r.y), q, q * tilt, 0, 0, TAU); g.stroke(); } g.globalAlpha = 1;
    g.textAlign = 'center'; g.font = `${Math.max(17, k * 1.15)}px Fell, serif`; let last = 0; for (const p of this.pops) { const u = p.t / 1.3; if (u >= 1) continue; g.globalAlpha = Math.min(1, (1 - u) * 2); g.fillStyle = '#ffe9b8'; g.fillText(p.s, this.sx(0) + k * 2.1 + (last++ % 2) * k * 1.6, this.sy(-R) - k * (.2 + u * 1.7)); } g.globalAlpha = 1;
    if (this.pull) this.drawPull(g);
  }
  home(g) {                                          // a small house on an enamel plate, window lit
    const x = this.sx(0), y = this.sy(-R), r = this.k * 1.05, T = this.o.tilt; g.save(); g.translate(x, y); g.shadowColor = '#000c'; g.shadowBlur = 9 * this.d; g.shadowOffsetY = 5 * this.d; g.fillStyle = this.brass(g, 0, 0, r); g.beginPath(); g.ellipse(0, 0, r * 1.22, r * 1.22 * T, 0, 0, TAU); g.fill(); g.shadowColor = 'transparent';
    const e = g.createRadialGradient(-r * .2, -r * .7, r * .1, 0, 0, r); e.addColorStop(0, '#5fb0b4'); e.addColorStop(.6, '#1c5a68'); e.addColorStop(1, '#0a2832'); g.fillStyle = e; g.beginPath(); g.ellipse(0, 0, r, r * T, 0, 0, TAU); g.fill();
    const w = r * .46; g.fillStyle = '#efe3c6'; g.fillRect(-w, -w * .5, w * 2, w * 1.35); g.fillStyle = '#c9b48a'; g.fillRect(w * .5, -w * .5, w * .5, w * 1.35); g.fillStyle = '#a8432c'; g.beginPath(); g.moveTo(-w * 1.28, -w * .45); g.lineTo(0, -w * 1.5); g.lineTo(w * 1.28, -w * .45); g.closePath(); g.fill(); g.fillStyle = '#d9694a'; g.beginPath(); g.moveTo(-w * 1.28, -w * .45); g.lineTo(0, -w * 1.5); g.lineTo(w * .1, -w * 1.38); g.lineTo(-w * .7, -w * .45); g.closePath(); g.fill();
    g.fillStyle = '#ffd277'; g.fillRect(-w * .55, -w * .12, w * .62, w * .55); const q = r * (1.1 + (this.lit ?? 0) * 2); g.globalCompositeOperation = 'lighter'; g.globalAlpha = .45 + (this.lit ?? 0) * .55; g.drawImage(sprite('#ffd9a0'), -w * .25 - q, w * .15 - q, q * 2, q * 2); g.restore();
  }
  drawPull(g) {
    const p = this.pull, o = this.aim(p.x, p.y), x = this.sx(0), y = this.sy(-R), L = Math.min(this.k * 5.2, this.H - y > 40 ? 1e9 : 1e9), hx = x + p.x * L, hy = y - p.y * L; this.path; g.lineCap = 'round';
    if (o) { const q = {}, sunk = o.near < SUN * .92; g.fillStyle = sunk ? '#ff9a6a' : '#bdf0ee'; const n = 64; for (let i = 1; i < n; i++) { at(o, i / n * o.T, q); if (Math.hypot(q.x, q.y) < SUN) break; g.globalAlpha = .9 * (1 - i / n * .62); g.beginPath(); g.arc(this.sx(q.x), this.sy(q.y), 1.9 - i / n * .7, 0, TAU); g.fill(); } g.globalAlpha = 1; }
    const v = Math.hypot(hx - x, hy - y) || 1, nx = -(hy - y) / v * this.k * .9, ny = (hx - x) / v * this.k * .9; g.strokeStyle = '#e8c87e'; g.lineWidth = 2; g.beginPath(); g.moveTo(x + nx, y + ny); g.lineTo(hx, hy); g.lineTo(x - nx, y - ny); g.stroke();
    g.globalCompositeOperation = 'lighter'; const s = this.k * 1.9; g.drawImage(sprite('#a9e4ec'), hx - s, hy - s, s * 2, s * 2); g.globalCompositeOperation = 'source-over';
    if (p.ghost) { g.globalAlpha = .8; g.strokeStyle = '#fff'; g.lineWidth = 1.5; g.beginPath(); g.arc(hx, hy, 15, 0, TAU); g.stroke(); g.globalAlpha = 1; }
    if (o) { const s = o.near < SUN * .92 ? 'into the sun' : `${o.teeth} teeth`; g.font = `italic ${Math.max(15, this.k * .95)}px Fell, serif`; const w = g.measureText(s).width / 2 + 10, tx = Math.max(w, Math.min(this.W - w, hx + (p.x <= 0 ? -1 : 1) * (w + this.k))), ty = Math.max(24, Math.min(this.H - 12, hy + 5)); g.textAlign = 'center'; g.lineWidth = 4; g.strokeStyle = '#05070bcc'; g.strokeText(s, tx, ty); g.fillStyle = '#fbeec9'; g.fillText(s, tx, ty); }
  }
}
