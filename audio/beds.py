"""The slow music under the machine: python beds.py. Seven circles of 32 seconds on D and A only (no thirds, so every scale fits on top),
plus one sung loop for each of the seven lost worlds. Everything is made on a circle, so the end already knows the beginning.
Files run a little past the circle with a fade at each end: start the next copy one circle later and the two add up to exactly 1."""
from lib import *
import instruments as I, sys
from multiprocessing import Pool
SEC = 32; XF = 2.0
D1, A1, D2, A2, D3, A3, D4, A4, D5, A5, D6, A6 = 26, 33, 38, 45, 50, 57, 62, 69, 74, 81, 86, 93
def harm(kind, f0, fc=700, n=48):
    k = np.arange(1, n + 1); f = f0 * k
    a = {'string': k ** -1.0, 'reed': k ** -.9 * np.where(k % 2, 1, .55), 'glass': np.where(k == 1, 1, .11 / k), 'voice': k ** -.75, 'brass': k ** -.8 * (1 - np.exp(-k / 1.5))}[kind]
    a = a / (1 + (f / fc) ** 2.6); a = np.where(k % 5 == 0, a * .2, a); return np.where(k % 7 == 0, a * .25, a)      # thin out the 5th and 7th partials: they are a third and a flat seventh
def layer(name, notes, kind, fc=700, bw=16, form=None, width=1.0, sec=SEC, bs=1.0):
    y = 0
    for i, (m, g) in enumerate(notes): y = y + db(g) * pad(hz(m), sec, harm(kind, hz(m), fc), rng(f'{name}{i}'), bw, 0, width, formant(form) if form else None, bs)
    return y / np.sqrt(np.mean(y ** 2))
def shine(name, times_notes, voice, hallir, g=1.0, dry=.15):
    """real instruments, far away"""
    y = np.zeros((2, SEC * SR)); r = rng(name); cache = {}
    for at, m, v in times_notes:
        if m not in cache: x = I.VOICES[voice][0](m); cache[m] = x / np.abs(x).max()
        wrap_add(y, cache[m], at + r.normal(0, .02), v, r.uniform(-.75, .75))
    w = circ_conv(y, hallir); w *= np.sqrt(np.mean(y ** 2) / np.mean(w ** 2)); return (dry * y + w) * g
def dust(name, n, notes, hallir, lo=.2, hi=1.0):
    r = rng(name); y = np.zeros((2, SEC * SR))
    for i in range(n):
        m = notes[r.integers(len(notes))]; x = modal([(hz(m), 1, 1.3), (hz(m) * 2.32, .2, .3)], 1.6, r); x[:200] *= np.linspace(0, 1, 200); x[-4000:] *= np.linspace(1, 0, 4000)
        wrap_add(y, x, r.random() * SEC, r.uniform(lo, hi) ** 2, r.uniform(-.9, .9))
    w = circ_conv(y, hallir); return .2 * y + w * np.sqrt(np.mean(y ** 2) / np.mean(w ** 2))
def circ_noise(name, shape, sec=SEC, width=1.0):
    n = int(sec * SR); r = rng(name); f = np.arange(n // 2 + 1) / sec; p = r.random(len(f)); S = np.stack([shape(np.maximum(f, 1)) * np.exp(2j * np.pi * (p + width * r.random(len(f)))) for _ in (0, 1)]); y = irfft(S, n); return y / np.sqrt(np.mean(y ** 2))
def L(*a, **k): return lfo(SEC, *a, **k)
def mix(parts): return sum(db(g) * e * y for y, g, e in parts)
def tonebal(y, fn): n = y.shape[1]; return irfft(rfft(y) * fn(np.maximum(np.arange(n // 2 + 1) * SR / n, 1)), n)

def bed(which):
    H = hall('bed'); W = {}
    low = lambda: layer('low', [(D2, 0), (A2, -3), (D3, -5)], 'reed', 420, 9, width=.6)
    glassy = lambda: layer('glassy', [(D4, 0), (A4, -4)], 'glass', 3000, 7)
    strings = lambda fc: layer('str', [(D3, 0), (A3, -1), (D4, -5)], 'string', fc, 19)
    sub = lambda: layer('sub', [(D1, 0), (D2, -7)], 'string', 130, 5, width=.15)
    oo = lambda: layer('oo', [(D3, 0), (A3, -2), (D4, -5)], 'voice', 2600, 22, 'oo')
    ah = lambda: layer('ah', [(A3, 0), (D4, -1), (A4, -7)], 'voice', 3800, 24, 'ah')
    b1 = lambda: [(low(), -6, L(4, 0, .55, 1)), (glassy(), -15, L(2, .1, .1, 1, sharp=1.4)), (layer('g2', [(A4, 0), (D5, -3)], 'glass', 3000, 6), -20, L(3, .55, 0, 1, sharp=2)),
                  (shine('h1', [(3.1, D4, .8), (4.6, A4, .5), (11.4, A3, .8), (13.2, D5, .4), (19.6, D4, .7), (20.4, A4, .5), (21.3, D5, .45), (27.7, A3, .6), (29.0, D4, .5)], 'harp', H), -3, 1)]
    b2 = lambda: b1() + [(strings(620), -11, L(2, .4, .15, 1, sharp=1.2)), (dust('d2', 26, [D6, A5, A6], H), -23, L(1, 0, .4, 1)), (shine('k2', [(6.4, A4, .6), (6.9, D5, .5), (15.8, D4, .6), (16.4, A4, .5), (24.6, D5, .5), (30.9, A4, .4)], 'glass', H), -8, 1)]
    b3 = lambda: b2() + [(sub(), -8, L(2, .25, .5, 1)), (oo(), -13, L(3, .2, .15, 1, sharp=1.3)), (shine('b3', [(.4, D3, 1), (16.3, A2, .9), (24.2, D3, .5)], 'bell', H, dry=.05), -3, 1)]
    b4 = lambda: b3() + [(strings(1500), -12, L(2, .9, .1, 1, sharp=1.5)), (layer('br', [(D3, 0), (A3, -3)], 'brass', 1000, 14), -15, L(1, .1, 0, 1, sharp=1.6)), (ah(), -17, L(2, .15, 0, 1, sharp=1.6)), (dust('d4', 40, [A5, D6, A6], H), -23, L(2, .5, .3, 1))]
    b5 = lambda: [(sub(), -9, L(2, 0, .5, 1)), (layer('cold', [(D4, 0), (A4, -2), (D5, -7)], 'glass', 3500, 4), -13, L(3, .3, .15, 1, sharp=1.3)), (layer('far', [(A3, 0), (D4, -2)], 'voice', 2200, 26, 'oo'), -11, L(2, .5, .05, 1, sharp=1.8)), (layer('mm', [(D3, 0)], 'voice', 1500, 15, 'mm'), -13, L(1, .2, .1, 1)),
                  (shine('w5', [(1.2, D3, 1), (12.9, A3, .7), (22.6, D3, .8)], 'bowl', H, dry=.03), -4, 1), (dust('d5', 9, [A5, D6], H), -25, 1)]
    be = lambda: b4() + [(ah(), -9, L(2, .6, .4, 1)), (strings(2200), -10, L(2, .1, .4, 1)), (layer('hi', [(D5, 0), (A5, -5)], 'string', 3200, 16), -20, L(4, .3, .2, 1)),
                  (shine('he', [(i * 1.0 + .02 * (i % 3), [D3, A3, D4, A4, D5, A4, D4, A3][i % 8], .55 + .25 * (i % 8 == 0)) for i in range(32)], 'harp', H), -4, 1), (shine('ge', [(0, D2 + 12, 1), (8, A2, .8), (16, D3, 1), (24, A2, .8)], 'bell', H, dry=.05), -3, 1)]
    if which == 'dark':
        air = circ_noise('air', lambda f: f ** -1.0 / (1 + (f / 900) ** 2) * (f > 40)); far = shine('m', [(2.3, D3, .8), (9.1, A3, .4), (17.7, D2 + 12, .7), (25.4, A2, .6)], 'bowl', hall('far', 6, 7), dry=0)
        r = rng('metal'); y = np.zeros((2, SEC * SR))
        for at in (5.2, 13.7, 20.9, 29.3): wrap_add(y, modal([(hz(D4) * k * (1 + .003 * r.standard_normal()), a, 5 / k ** .6) for k, a in ((.5, .5), (1, 1), (1.5, .5), (2.99, .4), (4.02, .3))], 6, r) * np.clip(T(6) / 1.2, 0, 1) ** 2 * np.clip((6 - T(6)) / 2, 0, 1), at, 1, r.uniform(-.8, .8))
        y = circ_conv(y, hall('far', 6, 7)); y /= np.sqrt(np.mean(y ** 2)); far /= np.sqrt(np.mean(far ** 2))
        out = mix([(air, -14, L(3, .2, .5, 1)), (far, -5, 1), (y, -11, 1), (sub(), -7, L(2, .3, .4, 1))]); target = -34
    else:
        out = mix({'1': b1, '2': b2, '3': b3, '4': b4, '5': b5, 'end': be}[which]()); target = {'1': -26, '2': -25.5, '3': -24.5, '4': -24, '5': -26, 'end': -21}[which]
        s = circ_conv(out, H); s *= np.sqrt(np.mean(out ** 2) / np.mean(s ** 2)); out = out + .45 * s
    out = tonebal(out, lambda f: 1 / np.sqrt(1 + (32 / f) ** 6) / np.sqrt(1 + (f / 9000) ** 4) * (1 - .22 * np.exp(-(np.log2(f / 260) / .8) ** 2)))
    c = np.concatenate([out, out], 1); g = db(target - lufs(c)); g = min(g, .85 / np.abs(out).max()); return out * g
def circle(y, sec, xf):
    k = int(xf * SR); y = np.concatenate([y, y[:, :k]], 1); f = np.linspace(0, 1, k); y[:, :k] *= f; y[:, -k:] *= 1 - f; return y

HUM = [  # the lost worlds, each with its own throat. (name, midi, vowel, kind, extra)
 (50, 'oh', 'string', 900), (74, 'ee', 'voice', 4200), (62, 'oo', 'glass', 3500), (57, 'oo', 'voice', 1800), (45, 'oh', 'brass', 700), (50, 'mm', 'string', 1500), (69, 'mm', 'glass', 5000)]
def hum(i):
    m, v, kind, fc = HUM[i]; sec = 8; y = layer(f'hum{i}', [(m, 0), (m + 12, -13), (m + 7, -22)], kind, fc, 13 if i != 1 else 24, v, .0, sec)[0:1] * lfo(sec, 2 + i % 3, i * .13, .72, 1)
    if i == 3:   # Mostly Rain
        n = circ_noise('rain', lambda f: np.exp(-(np.log2(f / 2600) / 1.0) ** 2), sec)[0:1]; r = rng('drops'); d = np.interp(np.arange(sec * SR) % (sec * SR), np.arange(0, sec * SR, 900), r.random(int(np.ceil(sec * SR / 900))) ** 5); y = y + .5 * n * d
    if i == 4: y = y + .35 * circ_noise('sea', lambda f: f ** -.6 * np.exp(-(np.log2(f / 500) / 1.4) ** 2), sec)[0:1] * lfo(sec, 1, .2, .05, 1, 2.0)   # Dover
    h = plate('hum', 1.6); y = y / np.sqrt(np.mean(y ** 2)) + .35 * (lambda w: w / np.sqrt(np.mean(w ** 2)))(circ_conv(y, h)); return y * db(-21 - lufs(np.concatenate([y, y], 1)))
def job(w):
    if w.startswith('hum'): i = int(w[4:]) - 1; y = hum(i); y *= min(1, .85 / np.abs(y).max()); save(w, circle(y, 8, 1.0), 4)
    else: y = bed(w); save('bed_' + w, circle(y, SEC, XF), 4)
    return w, lufs(np.concatenate([y, y], 1)), 20 * np.log10(np.abs(y).max())
if __name__ == '__main__':
    want = sys.argv[1:] or ['1', '2', '3', '4', '5', 'end', 'dark'] + [f'hum_{i}' for i in range(1, 8)]
    with Pool(7) as p:
        for w, l, pk in p.imap_unordered(job, want, 1): print(f'{w:8s} {l:6.1f} LUFS  peak {pk:5.1f} dB', flush=True)
