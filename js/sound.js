// A small celesta and a small music box, made of sine waves. Uses the game's own recordings when they are published with the site.
let ctx, out, wet, muted = false; const samples = {}; let manifest = null;
export const ready = () => !!ctx && ctx.state === 'running';
export const now = () => ctx ? ctx.currentTime : 0;
export const isMuted = () => muted;
export function mute(m) { muted = m; if (out) out.gain.setTargetAtTime(m ? 0 : .8, ctx.currentTime, .05); }
export function offer(list) { manifest = list; }
/** Call from a click, a tap or a key: browsers allow sound only then. */
export function wake() {
  if (!ctx) {
    const AC = window.AudioContext || window.webkitAudioContext; if (!AC) return;
    ctx = new AC({ latencyHint: 'interactive' }); const comp = ctx.createDynamicsCompressor(); comp.threshold.value = -18; comp.ratio.value = 3; comp.connect(ctx.destination);
    out = ctx.createGain(); out.gain.value = muted ? 0 : .8; out.connect(comp);
    const len = ctx.sampleRate * 2.8 | 0, ir = ctx.createBuffer(2, len, ctx.sampleRate);
    for (let c = 0; c < 2; c++) { const d = ir.getChannelData(c); let lp = 0; for (let i = 0; i < len; i++) { const k = i / len; lp += ((Math.random() * 2 - 1) - lp) * (.55 - .45 * k); d[i] = lp * (1 - k) ** 3.2 * .5; } }
    const conv = ctx.createConvolver(); conv.buffer = ir; wet = ctx.createGain(); wet.gain.value = .5; wet.connect(conv); conv.connect(out);
    for (const v in manifest || {}) for (const m of manifest[v]) fetch(`media/ins/${v}_${m}.mp3`).then(r => r.arrayBuffer()).then(b => ctx.decodeAudioData(b)).then(b => { (samples[v] ??= {})[m] = b; }).catch(() => { });
  }
  if (ctx.state !== 'running') ctx.resume();
}
const VOICES = {
  celesta: [[1, .5, 2.4], [2, .07, 1.2], [4, .16, .55], [9.2, .03, .09]],
  musicbox: [[1, .42, 1.5], [3.01, .1, .5], [5.9, .06, .22], [11, .02, .06]],
  glass: [[1, .3, 1.8], [2.01, .1, 1.1], [3.02, .03, .6]],
};
export function note(m, when = 0, vel = .7, voice = 'celesta', pan = 0) {
  if (!ready() || muted) return; const t = Math.max(when, ctx.currentTime + .002), g = ctx.createGain(), p = ctx.createStereoPanner ? ctx.createStereoPanner() : null;
  g.gain.value = vel * .42; if (p) { p.pan.value = Math.max(-.8, Math.min(.8, pan)); g.connect(p); p.connect(out); p.connect(wet); } else { g.connect(out); g.connect(wet); }
  const set = samples[voice], have = set && Object.keys(set);
  if (have?.length > 3) { const b = have.reduce((a, c) => Math.abs(c - m) < Math.abs(a - m) ? c : a), s = ctx.createBufferSource(); s.buffer = set[b]; s.playbackRate.value = 2 ** ((m - b) / 12); s.connect(g); s.start(t); return; }
  const f = 440 * 2 ** ((m - 69) / 12), slow = voice === 'glass' ? .05 : .003;
  for (const [k, a, d] of VOICES[voice]) { if (f * k > 16000) continue; const o = ctx.createOscillator(), e = ctx.createGain(); o.frequency.value = f * k; e.gain.setValueAtTime(0, t); e.gain.linearRampToValueAtTime(a, t + slow); e.gain.setTargetAtTime(0, t + slow, d / 3.2); o.connect(e); e.connect(g); o.start(t); o.stop(t + d * 1.9); }
}
export function puff(freq, len, vol) {          // the click wheel and the throw: a breath of filtered noise
  if (!ready() || muted) return; const n = ctx.sampleRate * len | 0, b = ctx.createBuffer(1, n, ctx.sampleRate), d = b.getChannelData(0); for (let i = 0; i < n; i++) d[i] = (Math.random() * 2 - 1) * (1 - i / n) ** 2;
  const s = ctx.createBufferSource(), f = ctx.createBiquadFilter(), g = ctx.createGain(); s.buffer = b; f.type = 'bandpass'; f.frequency.value = freq; f.Q.value = 1.4; g.gain.value = vol; s.connect(f); f.connect(g); g.connect(out); s.start();
  if (len > .1) f.frequency.exponentialRampToValueAtTime(freq * .3, ctx.currentTime + len);
}
