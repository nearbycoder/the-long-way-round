"""Hands, brass, wood, paper and ice: python sfx.py [names]. Pitched ones are in D, root and fifth only."""
from lib import *
import instruments as I, beds, sys
from multiprocessing import Pool
def brass(f, sec, r, tau=.0007, damp=1.0):   # a small piece of brass struck by another
    return fft_conv(modal([(f * k * (1 + .004 * r.standard_normal()), a, d * damp) for k, a, d in ((1, 1, .11), (1.51, .6, .09), (2.21, .7, .07), (2.93, .5, .055), (4.1, .4, .04), (5.7, .3, .025), (7.9, .2, .016))], sec, r, .003), contact(tau, r, .3))[:int(sec * SR)]
def wood(f, sec, r, tau=.0022): return knock([(f, 1, .11), (f * 1.62, .7, .08), (f * 2.38, .5, .055), (f * 3.7, .3, .035), (f * 5.9, .15, .02)], sec, r, tau)[:int(sec * SR)]
def sweep(sec, f0, f1, r, q=1.6, shape=1.0):    # moving band of air: overlapping filtered noise bands with gliding gains
    n = int(sec * SR); t = np.linspace(0, 1, n); c = np.log2(f0) + (np.log2(f1) - np.log2(f0)) * t ** shape; x = r.standard_normal(n); y = np.zeros(n)
    for b in np.arange(6.5, 13.6, .5): y += bp(x, 2 ** (b - .35), 2 ** (b + .35), 1) * np.exp(-((b - c) * q) ** 2)
    return y / (np.abs(y).max() + 1e-9)
def glide(f0, f1, sec, k=1.0, vib=0): t = np.linspace(0, 1, int(sec * SR)); f = f0 * (f1 / f0) ** (t ** k); f = f * (1 + vib * np.sin(2 * np.pi * 5.2 * t * sec)); return np.sin(2 * np.pi * np.cumsum(f) / SR)
def env(n, a, d): t = np.arange(n) / SR; return (1 - np.exp(-t / a)) * np.exp(-6.908 * t / d)
def note(v, m): x = I.VOICES[v][0](m); return x / np.abs(x).max()
def buf(s): return np.zeros(int(s * SR))
def fit(x, s): y = buf(s); return add(y, x)
FX = {}
def fx(sec, wood_=.10, plt=.05, loud_=-20, tail=.3):
    def d(f): FX[f.__name__] = (f, sec, wood_, plt, loud_, tail); return f
    return d
def ratchet_(r, k): y = buf(.16); add(y, brass(1850 * k, .12, r), 0, .5); add(y, brass(2600 * k, .1, r), .011, .22); add(y, wood(410 * k, .12, r, .0012), .001, .5); return y
@fx(.22, .10, .02, -27)
def ratchet_1(r): return ratchet_(r, 1.0)
@fx(.22, .10, .02, -27)
def ratchet_2(r): return ratchet_(r, 1.06)
@fx(.22, .10, .02, -27)
def ratchet_3(r): return ratchet_(r, .95)
@fx(.35, .10, .04, -22)
def click(r): y = buf(.3); add(y, brass(1420, .2, r, .0009, 1.3), 0, .5); add(y, wood(260, .2, r), 0, .8); add(y, note('celesta', 86)[:int(.28 * SR)] * np.linspace(1, 0, int(.28 * SR)) ** 2, .002, .35); add(y, brass(2100, .12, r), .026, .25); return y
@fx(1.5, .10, .10, -18)
def throw(r):
    y = buf(1.4); arm = fft_conv(modal([(73.4, 1, .5), (147, .6, .4), (220, .4, .3), (296, .25, .2), (587, .12, .15), (1170, .06, .08)], .9, r, .004), contact(.003, r, .2)); add(y, arm / np.abs(arm).max(), 0, .8); add(y, wood(150, .3, r, .003), 0, .7); add(y, brass(900, .3, r, .001, 1.6), .004, .18)
    w = sweep(1.0, 420, 2600, r, 1.3, .6); add(y, w * env(len(w), .05, .95), .01, .42); s = glide(294, 587, .5, .5); add(y, s * env(len(s), .01, .42), .01, .16); return y
@fx(1.5, .10, .16, -18)
def throw_big(r): y = throw(r); add(y, sweep(1.2, 260, 1500, r, 1.2, .7) * env(int(1.2 * SR), .08, 1.2), .02, .35); s = glide(110, 65, .5, .6); add(y, s * env(len(s), .004, .5), 0, .7); return y
@fx(1.9, .10, .14, -20)
def wirebend(r):
    y = buf(1.8); g = glide(196, 587, .42, .7); g2 = glide(196 * 2.76, 587 * 2.76, .42, .7); e = np.sin(np.linspace(0, np.pi, len(g))) ** .8; cr = 1 + .6 * lp(r.standard_normal(len(g)), 90, 1) / .05 * .2
    add(y, (g + .3 * g2 + .15 * g ** 3) * e * np.clip(cr, 0, 2), 0, .30)
    for i in range(7): add(y, brass(1500 + 160 * i, .08, r), .03 + i * .053, .10)
    add(y, note('musicbox', 86), .42, .8); add(y, note('glass', 74), .42, .5); add(y, brass(2300, .2, r), .42, .2); return y
@fx(1.6, .08, .18, -21)
def burn(r):
    y = buf(1.5); n = r.standard_normal(int(1.3 * SR)); t = T(1.3); fz = hp(n, 1800) * env(len(n), .02, 1.0); cr = np.zeros(len(n)); idx = (r.random(160) ** 1.7 * len(n) * .8).astype(int); cr[idx] = r.uniform(-1, 1, 160); cr = bp(cr, 900, 7000) * 5
    add(y, fz * .10 + cr * np.exp(-3 * t), 0, .9); s = glide(150, 48, .7, .5); add(y, s * env(len(s), .008, .6), 0, .75); add(y, bp(r.standard_normal(int(.8 * SR)), 90, 600) * env(int(.8 * SR), .02, .6), 0, .5); return y
@fx(1.1, .10, .14, -20)
def bounce(r):
    y = buf(1.0)
    for i, (at, m) in enumerate(((0, 74), (.10, 81), (.175, 86))): add(y, wood(300 * 1.22 ** i, .2, r, .0014), at, .6 - .13 * i); add(y, note('kalimba', m)[:int(.7 * SR)] * np.linspace(1, 0, int(.7 * SR)), at, .5 - .08 * i)
    return y
def slide(sec, r, f=520, rough=34):
    n = int(sec * SR); t = T(sec); x = r.standard_normal(n); j = 1 + .7 * np.interp(t, np.arange(0, sec + .1, 1 / rough), r.random(len(np.arange(0, sec + .1, 1 / rough)))); y = bp(x, f * .35, f * 2.4, 1) + .35 * bp(x, 1600, 5200, 1)
    for a, q, g in ((190, 3, 7), (330, 4, 6), (610, 3, 4)): y = peq(y, a, q, g)
    return y * j / np.abs(y).max()
@fx(1.05, .16, .03, -23)
def drawer_open(r):
    y = buf(1.0); s = slide(.46, r); add(y, s * np.sin(np.linspace(0, np.pi, len(s))) ** .6, .02, .5); add(y, wood(330, .1, r), 0, .35); add(y, wood(128, .3, r, .004), .47, 1.0)
    for i in range(7): add(y, brass(r.uniform(1300, 3600), .12, r), .47 + .02 * i + .012 * r.random(), .13 * (1 - i / 9))
    return y
@fx(.95, .16, .03, -23)
def drawer_close(r):
    y = buf(.9); s = slide(.30, r, 460, 40); add(y, s * np.linspace(.25, 1, len(s)) ** 1.5 * np.minimum(1, np.linspace(12, 0, len(s))), 0, .5); add(y, wood(104, .35, r, .005), .30, 1.25); add(y, wood(240, .2, r), .302, .5)
    for i in range(5): add(y, brass(r.uniform(1300, 3000), .1, r), .305 + .017 * i, .10 * (1 - i / 7))
    return y
@fx(1.1, .12, .10, -24)
def lift(r): y = buf(1.0); s = bp(r.standard_normal(int(.22 * SR)), 300, 2600, 1); add(y, s * np.sin(np.linspace(0, np.pi, len(s))), 0, .22); add(y, brass(1174.7, .6, r, .001, 3.2), .13, .3); add(y, note('celesta', 81), .14, .45); add(y, note('celesta', 86), .22, .35); return y
@fx(1.5, .14, .08, -21)
def screw(r):
    y = buf(1.4)
    for i in range(5):
        at = i * .125; s = glide(330 * 1.09 ** i, 430 * 1.09 ** i, .10, 1); q = slide(.10, r, 900, 90); add(y, (.12 * np.sign(s) * np.abs(s) ** .5 * np.abs(q) + .3 * q) * np.sin(np.linspace(0, np.pi, len(s))), at, .8); add(y, brass(1300 * 1.06 ** i, .1, r), at + .1, .3)
    add(y, wood(170, .3, r, .003), .66, 1.0); add(y, brass(980, .3, r, .001, 2.0), .66, .45); add(y, note('bell', 74), .665, .4); add(y, note('celesta', 86), .665, .3); return y
@fx(1.6, .12, .10, -21)
def wire(r):
    y = buf(1.5)
    for i in range(6): add(y, brass(1900 + 90 * i, .06, r), i * .034, .16)
    add(y, note('harp', 62), .20, .7); add(y, note('harp', 74), .205, .6); add(y, note('musicbox', 81), .30, .45); return y
@fx(2.3, .15, .07, -21)
def key(r):
    y = buf(2.2)
    for i in range(4):
        at = i * .30 - .012 * i * i; add(y, wood(150 + 14 * i, .3, r, .003), at, .9); add(y, brass(820 * 1.05 ** i, .3, r, .001, 1.8), at, .4); add(y, brass(1700, .12, r), at + .04, .25); s = slide(.2, r, 340, 60); add(y, s * np.sin(np.linspace(0, np.pi, len(s))), at + .05, .22)
        g = glide(73 * 1.12 ** i, 80 * 1.12 ** i, .24); add(y, np.tanh(g * 2) * np.sin(np.linspace(0, np.pi, len(g))), at + .04, .10)
    add(y, note('bell', 62), 1.16, .55); add(y, wood(110, .4, r, .004), 1.16, .8); return y
@fx(2.8, .12, .08, -21)
def pins(r):
    y = buf(2.7); seq = [74, 81, 86, 81, 93, 86, 98, 93, 86, 98, 93, 98]
    for i, m in enumerate(seq): add(y, note('musicbox', m), .02 + 1.45 * (i / 12) ** 1.25 + .006 * r.standard_normal(), .35 + .3 * i / 12); add(y, brass(3000, .05, r), .02 + 1.45 * (i / 12) ** 1.25, .10)
    return y
@fx(.6, .10, .02, -27)
def page(r): y = buf(.55); s = sweep(.36, 1500, 4800, r, .9); e = np.sin(np.linspace(0, np.pi, len(s))) ** 1.4 * (1 + .8 * np.interp(np.arange(len(s)), np.arange(0, len(s), 700), r.random(len(np.arange(0, len(s), 700))))); add(y, s * e, 0, .5); add(y, bp(noise_hit(.08, 300, 3000, .04, r), 300, 3500), .30, .5); return y
@fx(1.5, .13, .08, -23)
def postcard(r): y = buf(1.4); add(y, page(r), 0, .7); add(y, wood(118, .3, r, .006), .40, 1.0); add(y, noise_hit(.1, 200, 1500, .05, r, .001), .40, .4); add(y, note('celesta', 69), .56, .42); add(y, note('celesta', 74), .70, .36); return y
@fx(2.6, .12, .12, -19)
def doorbell(r):
    y = buf(2.5)
    for at, m, g in ((0, 86, 1), (.09, 93, .55), (.23, 86, .6), (.34, 93, .4), (.52, 86, .32), (.76, 86, .16)):
        x = fft_conv(modal([(hz(m) * k, a, d) for k, a, d in ((1, 1, 1.7), (1.995, .6, 1.0), (2.99, .5, .6), (4.02, .22, .4), (5.4, .2, .25), (8.1, .1, .1))], 2.2, r, .0022), contact(.0006, r)); add(y, x / np.abs(x).max(), at, g * .7); add(y, brass(3300, .05, r), at, .1 * g)
    return y
@fx(1.2, .10, .16, -20)
def crack(r):
    y = buf(1.1)
    for at in (0, .013, .031, .07, .11): add(y, noise_hit(.09, 1200, 11000, .03, r, .0001), at, .5 * r.uniform(.4, 1)); add(y, modal([(r.uniform(1500, 6500), r.uniform(.2, .6), r.uniform(.08, .5)) for _ in range(7)], .7, r), at, .16)
    add(y, wood(420, .15, r, .0008), 0, .6); add(y, note('glass', 86), .02, .25); return y
def gem_(r, ms):
    y = buf(1.0)
    for i, m in enumerate(ms): x = modal([(hz(m), 1, .8), (hz(m) * 2.32, .3, .2), (hz(m) * 4.25, .16, .1)], .9, r); add(y, x, i * .055 + .008 * r.random(), .5 - .1 * i); add(y, noise_hit(.02, 4000, 12000, .008, r, .0001), i * .055, .15)
    return y
@fx(1.1, .10, .14, -25)
def gem_1(r): return gem_(r, (93, 98, 105))
@fx(1.1, .10, .14, -25)
def gem_2(r): return gem_(r, (98, 93, 110))
@fx(1.1, .10, .14, -25)
def gem_3(r): return gem_(r, (86, 98, 105))
def ocarina(f0, f1, sec, r): t = T(sec); s = glide(f0, f1, sec, .25, .006); h = glide(f0 * 2, f1 * 2, sec, .25, .006); n = bp(r.standard_normal(len(t)), f1 * .9, f1 * 1.15, 1); return (s + .10 * h + .10 * n) * np.minimum(1 - np.exp(-t / .03), np.clip((sec - t) / .12, 0, 1))
@fx(2.2, .10, .24, -24)
def guest(r): y = buf(2.0); add(y, ocarina(hz(74) * .94, hz(74), .30, r), 0, .5); add(y, ocarina(hz(81) * .94, hz(81), .55, r), .30, .55); add(y, ocarina(hz(86) * .97, hz(86), .7, r), .86, .4); return y
@fx(2.4, .10, .16, -20)
def caught(r):
    y = buf(2.3)
    for i, m in enumerate((74, 81, 86, 93)): add(y, note('harp', m), i * .07, .6); add(y, note('celesta', m), i * .07 + .004, .45)
    add(y, ocarina(hz(86) * .97, hz(86), .5, r), .32, .25); return y
@fx(6.5, .08, .35, -17, .45)
def found(r):
    y = buf(6.3)
    for i, m in enumerate((38, 50, 57, 62, 69, 74)): v = np.concatenate([note('choir', max(46, min(82, m))), buf(2)]); add(y, v, .04 * i, .30)
    for m, at, g in ((50, 0, .9), (57, .5, .5), (62, 1.0, .6), (74, 1.5, .5), (81, 2.0, .4), (86, 2.5, .35)): add(y, note('bell', m), at, g * .7)
    for i in range(18): add(y, modal([(hz([86, 93, 98][i % 3]), 1, 1.1)], 1.2, r), 1 + r.random() * 3.2, .05)
    p = beds.pad(hz(50), 6, beds.harm('string', hz(50), 1400), rng('fp'), 18)[0]; t = T(6); add(y, p * np.clip(t / 1.2, 0, 1) ** 2 * np.clip((6 - t) / 3, 0, 1), 0, .07); return y
@fx(5.2, .06, .25, -20, .12)
def swell(r):
    y = buf(5); t = T(4.6); e = (t / 4.6) ** 2.2 * np.clip((4.6 - t) / .12, 0, 1)
    for m, g in ((38, .5), (50, .4), (57, .35), (62, .3), (69, .22), (74, .18)): p = beds.pad(hz(m), 5, beds.harm('string', hz(m), 1700), rng(f'sw{m}'), 18)[0][:len(t)]; add(y, p * e, 0, g * .22)
    add(y, sweep(4.6, 300, 6500, r, 1.2) * e, 0, .12)
    for i in range(26): add(y, note('musicbox', [74, 81, 86, 93, 98][i % 5]), 4.55 * (1 - (1 - i / 26) ** 1.9), .05 + .15 * i / 26)
    return y
@fx(9.0, .06, .35, -15, .4)
def last(r):
    y = buf(8.8); add(y, throw_big(r), 0, .9); s = glide(98, 36.7, 1.6, .4); add(y, s * env(len(s), .006, 1.8), 0, .9)
    for m, at, g in ((38, 0, 1), (50, .02, .8), (57, .05, .5), (62, .08, .5), (74, .12, .4)): add(y, note('bell', m), at, g * .7)
    w = sweep(6.5, 1800, 260, r, 1.2, .5); t = T(6.5); add(y, w * np.exp(-t / 1.9) * (1 - np.exp(-t / .15)), .05, .4)
    p = beds.pad(hz(50), 8, beds.harm('string', hz(50), 1500), rng('lp'), 18)[0]; t = T(8); add(y, p * np.exp(-t / 2.4) * (1 - np.exp(-t / .05)), 0, .14); return y
@fx(3.4, .06, .30, -23, .5)
def ping(r):
    y = buf(3.2); x = note('bowl', 74)[:int(2.4 * SR)] * np.linspace(1, 0, int(2.4 * SR)) ** 1.5
    for i, g in enumerate((1, .42, .2, .09)): add(y, lp(x, 5200 / (1 + i), 1), i * .375, g * .7)
    return y
@fx(1.4, .12, .10, -25)
def lamp(r): y = buf(1.3); s = glide(420, 110, .8, .6); add(y, s * env(len(s), .02, .9), .05, .25); add(y, brass(1500, .2, r), 0, .4); add(y, hp(r.standard_normal(int(.9 * SR)), 2500) * env(int(.9 * SR), .02, .8), .03, .06); add(y, wood(200, .2, r), 0, .5); return y
@fx(.4, .14, .02, -26)
def no(r): y = buf(.35); add(y, wood(98, .3, r, .007), 0, 1); add(y, wood(92, .25, r, .007), .085, .7); return y
@fx(.16, .10, .0, -32)
def hover(r): y = buf(.12); add(y, wood(820, .1, r, .0009), 0, .7); add(y, brass(3200, .05, r), 0, .08); return y
@fx(.25, .12, .02, -26)
def tap(r): y = buf(.2); add(y, wood(360, .18, r, .0015), 0, 1); add(y, brass(1900, .08, r), .001, .16); return y
@fx(2.6, .10, .14, -20)
def ready(r):
    y = buf(2.5)
    for i, m in enumerate((74, 81, 86, 93)): add(y, note('musicbox', m), i * .125, .7); add(y, note('glass', m if m < 94 else 86), i * .125, .3)
    add(y, note('bell', 62), .375, .5); return y
@fx(1.3, .10, .10, -23)
def bye(r): y = buf(1.2); add(y, brass(1600, .1, r), 0, .3); s = glide(587, 294, .4, .8); add(y, s * env(len(s), .01, .4), .01, .2); add(y, note('harp', 62)[:int(1.0 * SR)] * np.linspace(1, 0, int(1.0 * SR)), .02, .6); w = sweep(.8, 2200, 500, r); add(y, w * env(len(w), .05, .7), .02, .18); return y
@fx(1.6, .10, .14, -21)
def swap(r): y = buf(1.5); add(y, note('harp', 69), 0, .5); add(y, note('harp', 81), .09, .6); add(y, brass(1700, .1, r), 0, .25); add(y, brass(2200, .1, r), .09, .25); return y
@fx(3.0, .08, .28, -19, .45)
def eight(r):
    y = buf(2.9)
    for i, m in enumerate((62, 69, 74, 81, 86, 81, 86, 93)): add(y, note('harp', m), i * .0625, .5); add(y, note('bell', min(m, 78)), i * .0625, .10)
    return y
@fx(5.0, .08, .3, -17, .45)
def act(r):
    y = buf(4.8); add(y, note('bell', 38), 0, .9); add(y, note('bell', 50), .02, .7); add(y, note('bowl', 50), 0, .5)
    for i, m in enumerate((62, 69, 74, 81)): add(y, note('harp', m), .5 + i * .25, .5); add(y, note('choir', m), .4 + i * .2, .22)
    return y
@fx(2.4, .08, .22, -21)
def everyone(r):
    y = buf(2.3)
    for i, m in enumerate((50, 57, 62, 69, 74, 81, 86)): add(y, note('bell', min(m, 78)), i * .012, .3); add(y, note('harp', m), i * .018, .4)
    return y
def stretch(r):   # loop: gut and leather taking the strain. 4 s circle
    n = 4 * SR; y = np.zeros((1, n)); ph = 0.0; k = 0
    while ph < 4: x = wood(170 * r.uniform(.93, 1.08), .12, r, .0025); i = (int(ph * SR) + np.arange(len(x))) % n; y[0, i] += x * r.uniform(.3, 1); ph += r.uniform(.016, .034)
    y += .3 * beds.layer('st', [(38, 0), (45, -4)], 'string', 700, 12, sec=4)[:1] * np.std(y); return y / np.abs(y).max()
def one(name):
    r = rng('sfx' + name)
    if name == 'stretch': y = stretch(r); y *= db(-27 - lufs(np.concatenate([y, y], 1))); save('sfx_stretch', beds.circle(y, 4, .5), 4); return name, -27, 0
    f, sec, w, p, l, tl = FX[name]; y = finish(place(f(r), sec, w, p), tl, lead=.0004); y *= db(l - loud(y)); pk = np.abs(y).max()
    if pk > db(-1.5): y *= db(-1.5) / pk
    save('sfx_' + name, y, 5); return name, loud(y), 20 * np.log10(np.abs(y).max())
if __name__ == '__main__':
    with Pool(8) as p:
        for a in p.imap_unordered(one, sys.argv[1:] or list(FX) + ['stretch'], 1): print('%-14s %6.1f LUFS peak %5.1f' % a, flush=True)
