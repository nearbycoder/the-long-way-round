import { Orrery } from './orrery.js'; import { Cylinder } from './cylinder.js'; import { PARTS, DEFS } from './parts.js';
import { orbit, at, points, axis, MODES, TOOTH, R } from './orbit.js'; import * as snd from './sound.js';
const $ = s => document.getElementById(s), calm = matchMedia('(prefers-reduced-motion: reduce)').matches, P = Math.PI;
const get = u => fetch(u, { cache: 'no-cache' }).then(r => r.json()).catch(() => ({}));
const [media, release] = await Promise.all([get('data/media.json'), get('data/release.json')]); snd.offer(media.ins);
const WORDS = ['No', 'One', 'Two', 'Three', 'Four', 'Five', 'Six', 'Seven', 'Eight', 'Nine', 'Ten', 'Eleven', 'Twelve'];
const seen = (el, f, m = '0px') => new IntersectionObserver((e, o) => { if (e[0].isIntersecting) { o.disconnect(); f(); } }, { rootMargin: m }).observe(el);

// ---- the first picture: real play when there is some, key art before that, and a working machine before either ----
{
  const box = $('heroPic'), pic = media.keyart || media.heroPoster;
  if (pic) { const i = new Image(); i.src = pic; i.alt = ''; i.fetchPriority = 'high'; $('heroToy').replaceWith(i); }
  else new Orrery($('heroToy'), { sun: innerWidth < 700 ? [.5, .3] : innerWidth < 1020 ? [.6, .33] : [.69, .47], zoom: innerWidth < 700 ? .8 : 1.02, max: 40, wires: [[.2, 7, .1], [.75, 9, .5], [-.35, 8, .3], [1.2, 10, .8], [2.3, 9, .2], [2.85, 11, .6], [3.3, 8, .9], [.05, 13, .4], [3.05, 14, .7], [.45, 16, .15], [2.65, 18, .35]] });
  if (media.hero) { const v = document.createElement('video'), b = $('heroPause'); Object.assign(v, { src: media.hero, muted: true, loop: true, playsInline: true, preload: calm ? 'none' : 'auto' }); v.setAttribute('muted', ''); v.addEventListener('playing', () => v.classList.add('on')); box.append(v); b.hidden = false; const say = () => b.textContent = v.paused ? 'Play the picture' : 'Pause the picture'; b.onclick = () => { v.paused ? v.play() : v.pause(); say(); }; if (!calm) v.play().then(say, say); say(); new IntersectionObserver(e => { if (!e[0].isIntersecting) { v.dataset.was = v.paused ? '' : '1'; v.pause(); } else if (v.dataset.was) v.play().catch(() => { }); }).observe(v); }
}
// ---- the toy ----
const cyl = new Cylinder($('cylinder')), line = $('toyLine'); let lost = 0, mine = 0;
const SUNK = ['Straight into the sun. It happens to everybody once.', 'Into the sun again. It does not mind.', 'The sun has had three of these now.', 'That one was warm, at least.'];
const tell = o => { const n = o.wires.length; if (!n) return void (line.textContent = 'Nothing going round. It is very quiet.'); const t = o.wires.map(w => w.o.teeth), lo = Math.min(...t), hi = Math.max(...t); line.textContent = `${WORDS[n] ?? n} ${n === 1 ? 'comet' : 'comets'} going round. ${n === 1 ? `Back every ${lo} teeth.` : `The shortest takes ${lo} teeth, the longest ${hi}.`}`; };
const toy = new Orrery($('toy'), { interactive: true, sun: innerWidth > 1020 ? [.57, .47] : [.5, .47], wires: [[.42, 8, .2], [2.5, 14, .7], [1.05, 11, .45]], change: o => { if (mine || o.wires.length > 3) tell(o); clearTimeout(cyl.wait); cyl.wait = setTimeout(() => cyl.record(o), 150); }, thrown: () => { mine++; }, lost: () => { line.textContent = SUNK[lost++ % SUNK.length]; } });
toy.t = 40; cyl.record(toy); setInterval(() => { if (toy.live && !cyl.on) cyl.record(toy); }, 4000);
$('toyThrow').onclick = () => { snd.wake(); toy.touched = true; toy.ghost = null; toy.pull = null; const good = [[.15, 8], [.6, 12], [.95, 16], [2.9, 10], [2.35, 14], [3.3, 7], [-.3, 9], [.3, 20], [2.7, 24], [1.1, 11], [2.05, 18], [3.05, 28]], g = good[mine % good.length]; toy.throw(orbit(g[0] + (Math.random() - .5) * .1, g[1])); };
$('toyClear').onclick = () => { toy.touched = true; toy.clear(); toy.run(); };
$('toyMute').onclick = e => { snd.wake(); const m = !snd.isMuted(); snd.mute(m); e.target.setAttribute('aria-pressed', m); e.target.textContent = m ? 'Sound on' : 'Sound off'; };

// ---- behind everything: one more wire for every bit of page, until it is a flower ----
{
  const c = $('flower'), g = c.getContext('2d'), N = 34, wires = Array.from({ length: N }, (_, i) => { const s = i % 2 ? 1 : -1, k = Math.floor(i / 2) / (N / 2); return orbit(P / 2 - s * (P / 2 - .06 - k * 1.05), 8 + Math.round(k * 9)); }); let W, H, last = -1;
  const pts = wires.map(w => points(w, 120)), draw = () => {
    const p = Math.min(1, Math.max(0, (scrollY - innerHeight * .8) / (document.documentElement.scrollHeight - innerHeight * 2.2))) * N; if (Math.abs(p - last) < .02) return; last = p; g.clearRect(0, 0, c.width, c.height); const k = Math.min(W * .035, H * .042), cx = W * .5, cy = H * .5 - k * 1.2; g.lineWidth = Math.max(1, W / 1100);
    for (let i = 0; i < Math.ceil(p); i++) { const q = pts[i], u = Math.min(1, p - i), n = Math.max(1, Math.floor(u * 120)); g.beginPath(); for (let j = 0; j <= n; j++) { const x = cx + q[j * 2] * k, y = cy - q[j * 2 + 1] * k; j ? g.lineTo(x, y) : g.moveTo(x, y); } g.strokeStyle = `rgba(211,169,92,${.09 + .08 * u})`; g.stroke(); if (u < 1) { g.fillStyle = '#a9e4ec90'; g.beginPath(); g.arc(cx + q[n * 2] * k, cy - q[n * 2 + 1] * k, W / 420 + 1.5, 0, 7); g.fill(); } }
    if (p > 0) { const s = g.createRadialGradient(cx, cy, 0, cx, cy, k * 5); s.addColorStop(0, 'rgba(255,190,100,.34)'); s.addColorStop(.18, 'rgba(255,150,60,.13)'); s.addColorStop(1, 'rgba(255,130,40,0)'); g.fillStyle = s; g.fillRect(cx - k * 5, cy - k * 5, k * 10, k * 10); } };
  const size = () => { W = c.width = innerWidth; H = c.height = innerHeight; last = -1; draw(); }; addEventListener('resize', size); size(); let q = 0; addEventListener('scroll', () => { if (!q) q = requestAnimationFrame(() => { q = 0; draw(); }); }, { passive: true });
}
// ---- four plates ----
{
  const S = 9.2, X = x => (x * S).toFixed(1), Y = y => (-y * S - 14).toFixed(1), path = (o, n = 120, to = 1) => { const p = points(o, n); let d = ''; for (let i = 0; i <= n * to; i++) d += (i ? 'L' : 'M') + X(p[i * 2]) + ' ' + Y(p[i * 2 + 1]); return d; };
  const base = `<circle class="hair" cx="0" cy="-14" r="${R * S}"/><circle class="hair" cx="0" cy="-14" r="${R * S + 9}"/>` + Array.from({ length: 48 }, (_, i) => { const a = i / 48 * 2 * P, r = R * S + 9, q = r + (i % 4 ? 3 : 7); return `<path class="hair" d="M${(Math.cos(a) * r).toFixed(1)} ${(Math.sin(a) * r - 14).toFixed(1)}L${(Math.cos(a) * q).toFixed(1)} ${(Math.sin(a) * q - 14).toFixed(1)}"/>`; }).join('') + '<circle cx="0" cy="-14" r="11" fill="#ffc163"/><circle cx="0" cy="-14" r="17" fill="none" stroke="#ffc16355"/>';
  const house = `<g transform="translate(0 ${Y(-R)})"><circle r="11" fill="#1c5a68" stroke="#d3a95c" stroke-width="2.5"/><path d="M-6.5 0 0-6.5 6.5 0V5.5H-6.5Z" fill="#efe4c9"/><rect x="-2" y="0" width="4" height="5.5" fill="#ffb65a"/></g>`, comet = '<circle class="c" r="4.6" fill="#e9ffff" style="filter:drop-shadow(0 0 6px #a9e4ec)"/>', o = orbit(.62, 11);
  $('fig1').innerHTML = base + `<path class="dot" d="${path(o)}"/>` + `<g class="p"><path class="q" stroke="#f6dc9c" stroke-width="1.8" fill="none"/>${comet}</g>` + house;
  $('fig2').innerHTML = base + `<path class="hair t" style="stroke:#a9e4ec;stroke-width:2"/>` + comet + house;
  $('fig3').innerHTML = base + `<path class="wire" d="${path(o)}"/><circle class="r" cx="0" cy="${Y(-R)}" r="10" fill="none" stroke="#ffd98a" stroke-width="2" opacity="0"/>` + comet + house;
  const w = 12 * 2 / 3, o4 = orbit(.35, 12); $('fig4').innerHTML = base + `<circle class="hair" cx="0" cy="-14" r="${axis(w) * S}" style="stroke:#6fc0a4"/><path class="glowing" d="${path(o4)}"/><circle class="w" r="7.5" fill="#3f9079" stroke="#d3a95c" stroke-width="2"/>` + comet + house;
  const el = i => $('fig' + i), c = i => el(i).querySelector('.c'), put = (e, p) => { e.setAttribute('cx', X(p.x)); e.setAttribute('cy', Y(p.y)); }, p = {}; let vis = false, t0 = 0;
  const step = t => {
    const s = (t - t0) / 1000, k = Math.min(1, (s % 3.4) / 1.5), e = 1 - (1 - k) ** 3, hx = -Math.cos(.62) * 44 * e, hy = Math.sin(.62) * 44 * e; c(1).setAttribute('cx', hx); c(1).setAttribute('cy', +Y(-R) + hy); el(1).querySelector('.q').setAttribute('d', `M-6 ${+Y(-R) - 8}L${hx} ${+Y(-R) + hy}L6 ${+Y(-R) + 9}`); el(1).querySelector('.dot').style.opacity = e;
    const u = (s % 7) / 5.5, uu = Math.min(1, u); put(c(2), at(o, uu * o.T, p)); let d = ''; for (let i = 0; i <= 26; i++) { const q = at(o, Math.max(0, uu * o.T - i * .06), {}); d += (i ? 'L' : 'M') + X(q.x) + ' ' + Y(q.y); } el(2).querySelector('.t').setAttribute('d', d);
    put(c(3), at(o, s, p)); const r = (s % o.T) / .9; el(3).querySelector('.r').setAttribute('r', 11 + 26 * Math.min(1, r)); el(3).querySelector('.r').style.opacity = Math.max(0, 1 - r); el(3).querySelector('.wire').style.stroke = r < 1 ? '#fff0c4' : '';
    put(c(4), at(o4, s, p)); const a = 2 * P * s / (w * TOOTH) - 1.9; put(el(4).querySelector('.w'), { x: Math.cos(a) * axis(w), y: Math.sin(a) * axis(w) }); if (vis && !calm) requestAnimationFrame(step); };
  step(1900); new IntersectionObserver(e => { const v = e[0].isIntersecting; if (v && !vis && !calm) { vis = true; t0 ||= performance.now(); requestAnimationFrame(step); } vis = v; }).observe(document.querySelector('.plates ol'));
}
// ---- the cylinder ----
{
  const b = $('cylPlay'), set = on => { cyl.play(on); b.setAttribute('aria-pressed', on); b.textContent = on ? 'Stop' : 'Turn the key'; };
  b.onclick = () => { snd.wake(); if (!cyl.on && !cyl.pins.length) cyl.record(toy); set(!cyl.on); };
  $('cylinder').addEventListener('click', e => { snd.wake(); const r = e.currentTarget.getBoundingClientRect(), h = cyl.hit(e.clientX - r.left, e.clientY - r.top); if (h) cyl.toggle(h.t, Math.max(0, Math.min(15, h.r))); });
  $('cylPin').onclick = () => { snd.wake(); cyl.toggle(cyl.rot + (Math.random() * 16 - 8), 3 + Math.random() * 11 | 0, true); }; $('cylPull').onclick = () => { cyl.pins = []; cyl.draw(); };
  $('modes').insertAdjacentHTML('beforeend', Object.entries(MODES).map(([id, m]) => `<label><input type="radio" name="mode" value="${id}"${id === 'fair' ? ' checked' : ''}>${m.name}</label>`).join(''));
  $('modes').addEventListener('change', e => { snd.wake(); cyl.mode = toy.mode = e.target.value; if (!cyl.on) set(true); });
  new IntersectionObserver(e => { if (!e[0].isIntersecting && cyl.on) set(false); }).observe($('cylinder'));
  if (media.listen) { $('listen').hidden = false; $('listenA').src = media.listen; $('listenA').addEventListener('play', () => { if (cyl.on) set(false); }); }
}
// ---- the drawer ----
{
  document.body.insertAdjacentHTML('beforeend', DEFS); const felt = $('felt'), have = new Set(media.parts ?? []), real = PARTS.filter(p => have.has(p.id)), rendered = real.length >= 8, list = rendered ? real : PARTS, pick = id => { const p = PARTS.find(q => q.id === id); $('slipName').textContent = p.name; $('slipLine').textContent = p.line; $('slipNote').textContent = p.note; for (const b of felt.children) b.setAttribute('aria-pressed', b.dataset.id === id); };
  list.forEach((p, i) => { const img = (id, c) => `<img class="${c}" src="img/parts/${id}.webp" alt="" loading="lazy">`, two = rendered && p.id === 'steel' && have.has('felt'), pic = c => rendered ? two ? img('felt', c + ' l') + img('steel', c + ' r') : img(p.id, c) : `<svg class="${c}" viewBox="0 0 122 102" aria-hidden="true">${p.svg}</svg>`, b = document.createElement('button'); b.type = 'button'; b.className = 'part'; b.dataset.id = p.id; b.style.setProperty('--r', [-1.4, .9, -.5, 1.6, .3][i % 5] + 'deg'); b.innerHTML = `<span class="hole">${pic('cut')}${pic('thing')}</span><b>${p.tag ?? p.name}</b>`; b.onclick = () => { pick(p.id); snd.wake(); snd.puff(700, .06, .2); }; b.onmouseenter = b.onfocus = () => pick(p.id); felt.append(b); });
  pick(list.some(p => p.id === 'bell') ? 'bell' : list[0].id); const t = $('tray'); if (!calm) { t.classList.add('shut'); seen(t, () => t.classList.remove('shut'), '-18% 0px'); }
}
// ---- the acts ----
{
  const cinder = { teeth: 6, r: .5, ph: 1.2, col: ['#ffb38a', '#b8432a', '#3d0f10'] }, verd = { teeth: 8, r: .62, ph: 3.6, col: ['#c9f5dc', '#3f9079', '#0d2e2b'] }, marl = { teeth: 18, r: .8, ph: .9, col: ['#c4e4ff', '#2f6ea8', '#0a1d3a'] }, bellows = { teeth: 18, r: 2.9, fix: 1.06, col: ['#ffe0b0', '#a86a36', '#2d160a'], rings: true }, hush = { teeth: 21, r: 1.5, fix: 2.1, col: ['#f2ffff', '#8cc6d6', '#1c4356'] };
  const sets = [{ worlds: [], moon: 1, wires: [[.35, 8, .2], [2.6, 9, .6]], extent: 14 }, { worlds: [cinder, verd, marl], wires: [[.3, 7, .1], [.8, 9, .4], [2.7, 8, .7], [2.2, 11, .3], [.1, 12, .5]], extent: 15.5 }, { worlds: [cinder, verd, marl, bellows, hush], wires: [[.2, 9, .1], [.6, 14, .4], [2.9, 12, .7], [2.4, 18, .3], [.05, 22, .5], [3.1, 24, .15], [1, 10, .9]], extent: 20 },
    { worlds: [cinder, verd, marl], ember: 1, wires: [[.2, 9, .1], [.6, 12, .4], [2.9, 10, .7], [2.4, 14, .3], [.05, 16, .5], [3.1, 13, .15], [1, 10, .9], [-.3, 8, .6], [3.4, 8, .35], [.4, 26, .2]], extent: 19 }, { worlds: [], dark: 1, wires: [[.5, 20, .3], [2.7, 26, .6], [1.1, 14, .8]], extent: 17 }];
  for (const li of $('actList').children) { const n = +li.dataset.act; if (media.acts?.includes(n)) { const i = new Image(); i.loading = 'lazy'; i.alt = ''; i.src = `img/acts/act${n}.webp`; li.prepend(i); } else seen(li, () => { const c = document.createElement('canvas'); c.setAttribute('aria-hidden', 'true'); li.prepend(c); const o = new Orrery(c, { ...sets[n - 1], sun: [.5, n > 2 && n < 5 ? .43 : .37] }); o.still = true; o.t = [0, 1.7, 3.1, 5.4, 6.6, 8.1][n]; o.dirty = true; o.draw(); }, '300px'); }
}
// ---- with and without ----
if (media.gfx?.length) {
  const T = { 1: ['Noise', 'Brushing in the brass, cracks in the enamel, smudges on the glass. Without it everything is a colour from a tin.'], 2: ['Normal maps', 'The enamel wires stand proud and the engraving is cut in. Without them the machine is a photograph of a machine.'], 3: ['Roughness', 'Worn corners shine and dirty ones do not. Fingerprints on the glass.'], 4: ['Ambient occlusion', 'Dark where two things meet. Without it they are only near each other.'], 5: ['Soft shadows', 'Every world throws a long shadow away from the sun, soft at the far end.'], 6: ['Light through things', 'Ice, enamel and the house window let some light through instead of stopping it.'], 7: ['The reflection', 'The black glass really draws the machine a second time, upside down.'], 8: ['Caustics', 'Light bent by ice and by the lens, wandering about on the glass.'], 9: ['Rim light', 'A thin bright edge, so a dark world does not vanish against the dark.'], 10: ['Fog', 'A little haze over the table, and wedges of shadow in it.'], 11: ['Glow', 'Round the sun, the comets and the lit window. Nowhere else.'], 12: ['Film tone', 'Keeps the sun bright and the brass warm at once, as film would.'] };
  $('gfx').hidden = false; const s = $('slider'), r = $('gfxRange'), box = $('picks'), show = n => { const k = String(n).padStart(2, '0'); $('gfxOn').src = `img/gfx/${k}_on.webp`; $('gfxOff').src = `img/gfx/${k}_off.webp`; $('gfxOn').alt = `The orrery with ${T[n][0].toLowerCase()} on`; $('gfxOff').alt = `The same view with ${T[n][0].toLowerCase()} off`; $('gfxLine').textContent = T[n][1]; for (const b of box.children) b.setAttribute('aria-pressed', +b.dataset.n === n); };
  r.oninput = () => s.style.setProperty('--x', r.value + '%'); for (const n of media.gfx) { const b = document.createElement('button'); b.type = 'button'; b.dataset.n = n; b.textContent = T[n][0]; b.onclick = () => show(n); box.append(b); } seen($('gfx'), () => show(media.gfx.includes(7) ? 7 : media.gfx[0]), '600px');
}
if (media.trailer) { $('trailer').hidden = false; const v = $('trVideo'); if (media.trailerPoster) v.poster = media.trailerPoster; v.src = media.trailer; v.addEventListener('play', () => { const a = $('listenA'); a.pause?.(); if (cyl.on) $('cylPlay').click(); }); }

// ---- downloads ----
{
  const ua = navigator.userAgent, os = /Android/i.test(ua) ? 'android' : /iPhone|iPad/i.test(ua) || (/Macintosh/.test(ua) && navigator.maxTouchPoints > 2) ? 'ios' : /Mac/i.test(ua) ? 'mac' : /Win/i.test(ua) ? 'windows' : /Linux|X11/i.test(ua) ? 'linux' : '', size = b => b > 1e6 ? `${(b / 1e6).toFixed(b > 1e8 ? 0 : 1)} MB` : '';
  const items = [...$('dlList').children]; for (const li of items) { const f = release.files?.[li.dataset.os]; if (f) { li.querySelector('a').href = f.url; li.querySelector('em').textContent = size(f.bytes); } else { li.querySelector('a').removeAttribute('href'); li.querySelector('em').textContent = 'soon'; li.classList.add('soon'); } if (li.dataset.os === os) { li.classList.add('you'); $('dlList').prepend(li); } }
  if (release.version) $('dlVer').textContent = `Version ${release.version}${release.date ? `, ${release.date}` : ''}.`; else { $('dlVer').textContent = 'The boxes are being packed. The browser version is ready now.'; } if (release.sums) $('dlSums').href = release.sums; else $('dlSums').hidden = true; const d = document.querySelector(`.honest details[data-os="${os}"]`); if (d) { d.open = true; document.querySelector('.honest h3 + p').after(d); }
  $('dlYou').textContent = { ios: 'There is no iPhone version, but this page is one: press Play and it runs in the browser. For a computer or an Android phone, here it is in a box.', android: 'The browser version works on a phone. The APK starts faster and works when you have no signal.', windows: 'The browser version is the whole game. This is the same thing in a box. You appear to have Windows, so that one is on top.', mac: 'The browser version is the whole game. This is the same thing in a box. You appear to have a Mac, so that one is on top.', linux: 'The browser version is the whole game. This is the same thing in a box. You appear to have Linux, so that one is on top.' }[os] ?? $('dlYou').textContent;
}
{ let d = ''; for (let i = 0; i < 9; i++) for (const s of [1, -1]) { const p = points(orbit(P / 2 - s * (P / 2 - .1 - i * .16), 7 + i * .5), 60); d += '<path d="'; for (let j = 0; j <= 60; j++) d += (j ? 'L' : 'M') + (110 + p[j * 2] * 3.4).toFixed(1) + ' ' + (104 - p[j * 2 + 1] * 3.4).toFixed(1); d += '"/>'; } $('sealFlower').innerHTML = d; }
document.documentElement.dataset.ready = '1';
