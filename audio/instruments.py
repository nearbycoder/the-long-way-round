"""The eight voices of the machine, one sample every four semitones: python instruments.py"""
from lib import *
import sys
from multiprocessing import Pool

def sympathetic(x, m, sec, r, g=.02):
    """the other strings and bars in the box answer quietly: octaves and fifths of the note, swelling late"""
    f = hz(m); t = T(sec); h = np.zeros(len(t))
    for k, a in ((.5, .7), (1.5, .6), (2, .8), (3, .5), (4, .3)):
        if 60 < f * k < 6000: h += a * np.sin(2 * np.pi * f * k * (1 + .0006 * r.standard_normal()) * t) * np.exp(-6.908 * t / 2.6) * (1 - np.exp(-t / .12))
    y = fft_conv(x, h)[:len(t)]; return y * g * np.abs(x).max() / (np.abs(y).max() + 1e-9)

def celesta(m):
    """a felt hammer on a steel bar over a tuned wooden box: nearly a pure tone, a short bright bar partial, wood behind it"""
    r = rng(f'celesta{m}'); f = hz(m); d = 3.4 * (261 / f) ** .42; tau = .0021
    bar = modal([(f, 1, d), (2.0 * f, .17, d * .55), (3.0 * f, .075, d * .36), (2.756 * f, .22, d * .15), (4.02 * f, .085, d * .24), (5.404 * f, .12, d * .07), (8.933 * f, .06, d * .035), (13.3 * f, .03, d * .02)], 3.4, r)
    y = fft_conv(bar, contact(tau, r, .25, f=f))[:int(3.4 * SR)]
    y = add(y, knock([(142, .5, .07), (236, .8, .06), (418, .6, .05), (690, .4, .035), (1180, .22, .02), (2300, .1, .012)], .3, r, .0016), 0, .10)
    y = add(y, noise_hit(.06, 900, 6500, .022, r), 0, .05); y += np.pad(sympathetic(y, m, 3.4, r, .014), (0, 0))
    return finish(place(y, 3.4, .13, .07, .10))

def glass(m):
    """a wet finger that lands on a wine glass: a soft ping, then the rim sings and turns"""
    r = rng(f'glass{m}'); f = hz(m); d = 3.2 * (440 / f) ** .3; sec = 3.4; t = T(sec)
    ping = fft_conv(modal([(f, .8, d), (2.32 * f, .11, d * .22), (4.25 * f, .06, d * .11), (6.63 * f, .025, d * .06)], sec, r, .0018), contact(.0032, r, .1, f=f))[:len(t)]
    turn = 4.3 + .5 * r.random(); trem = 1 - (.16 * (.5 - .5 * np.cos(2 * np.pi * turn * t))) * np.clip(t / .5, 0, 1); vib = .0011 * np.sin(2 * np.pi * turn * t + 1)
    ph = 2 * np.pi * f * (t + np.cumsum(vib) / SR); env = (1 - np.exp(-t / .055)) * np.exp(-6.908 * t / (d * .92))
    rub = sum(a * np.sin(k * ph + r.random() * .4) * env ** p for k, a, p in ((1, 1, 1), (2, .21, 1.2), (3, .12, 1.5), (4, .05, 1.8), (6, .02, 2)))
    fric = bp(r.standard_normal(len(t)), f * .97, f * 1.04, 1) * .03 + bp(r.standard_normal(len(t)), 2200, 7000) * .006
    y = ping * .62 + rub * trem * .6 + fric * env; y = add(y, noise_hit(.05, 1500, 7000, .02, r), 0, .02)
    return finish(place(y, sec, .10, .15), .45)

def kalimba(m):
    """a thumb leaves a steel tine on a hollow board"""
    r = rng(f'kalimba{m}'); f = hz(m); d = 1.75 * (220 / f) ** .4; sec = 2.2
    tine = modal([(f, 1, d), (2.0 * f, .13, d * .55), (3.0 * f, .05, d * .4), (5.62 * f, .13, d * .09), (6.27 * f, .07, d * .07), (15.4 * f, .02, d * .02)], sec, r, .0009)
    y = fft_conv(tine, contact(.0017 * (220 / f) ** .25, r, .15, f=f))[:int(sec * SR)]; y = peq(y, 236, 2.2, 2.5)
    y = add(y, knock([(118, .7, .09), (231, 1, .075), (352, .6, .06), (598, .4, .04), (910, .25, .03), (1650, .1, .015)], .3, r, .002), 0, .22)
    y = add(y, noise_hit(.03, 1200, 5200, .012, r), 0, .05); return finish(place(y, sec, .17, .05, .22))

def bell(m):
    """a long brass tube and a rawhide mallet, heard across a room. No tierce: it has to fit every scale"""
    r = rng(f'bell{m}'); f = hz(m); d = 5.2 * (220 / f) ** .35; sec = 4.4
    P = [(.5, .42, 1.25), (1.0, 1, 1.0), (1.5, .16, .55), (2.0, .52, .62), (2.98, .27, .40), (4.0, .10, .3), (4.17, .13, .25), (5.44, .09, .17), (6.79, .06, .12), (8.2, .04, .08), (10.9, .025, .05)]
    y = fft_conv(modal([(f * k, a, d * q) for k, a, q in P], sec, r, .0016), contact(.0019 * (220 / f) ** .3, r, .2, f=f))[:int(sec * SR)]
    y = add(y, knock([(310, .5, .05), (540, .7, .045), (1230, .5, .03), (2650, .3, .02)], .2, r, .0011), 0, .07); y = shelf(y, 3800, -2.5)
    return finish(place(y, sec, .10, .20), .45)

def harp(m):
    """gut string, plucked a third of the way along by a finger with a little flesh on it, over a spruce board"""
    r = rng(f'harp{m}'); f = hz(m); sec = 3.6; d0 = 3.3 * (147 / f) ** .5; B = 6e-5 * (f / 220) ** 1.1; parts = []
    for k in range(1, 40):
        fk = f * k * np.sqrt(1 + B * k * k)
        if fk > 13000: break
        a = abs(np.sin(np.pi * k * .29)) / k ** 1.45 * np.exp(-(fk / 5200) ** 1.3); parts.append((fk, a * (1 + .1 * r.standard_normal()), d0 / (1 + .028 * k ** 1.55 + (fk / 5200) ** 2 * .9)))
    y = fft_conv(modal(parts, sec, r, .0007), contact(.0007, r, f=f))[:int(sec * SR)]
    for fr, q, g in ((112, 2, 2), (205, 2.5, 3), (330, 3, 2), (560, 3, 1.5)): y = peq(y, fr, q, g)
    y = add(y, knock([(98, .6, .09), (186, .9, .08), (322, .5, .05), (640, .25, .03)], .3, r, .003), 0, .07); y = add(y, noise_hit(.05, 700, 3800, .016, r, .001), 0, .03)
    y += sympathetic(y, m, sec, r, .018); return finish(place(y, sec, .14, .10, .10))

def bowl(m):
    """a bronze bowl and a wool mallet: slow doublets beating against each other, a very long breath out"""
    r = rng(f'bowl{m}'); f = hz(m); d = 7.5 * (150 / f) ** .3; sec = 4.8
    P = [(1, 1, 1), (2.0, .10, .6), (2.77, .26, .5), (5.12, .10, .26), (7.95, .035, .14), (11.2, .012, .08)]
    y = fft_conv(modal([(f * k, a, d * q) for k, a, q in P], sec, r, .0042), contact(.0052, r, .05, f=f))[:int(sec * SR)]; t = T(sec); y *= .55 + .45 * (1 - np.exp(-t / .16))
    y = add(y, knock([(92, .8, .1), (170, .6, .08), (310, .3, .05)], .3, r, .005), 0, .08); return finish(place(y, sec, .08, .20), .5)

def singer(f, sec, r, vowel, vib=4.9, att=.12, breath=.02, drift=.0022):
    """one voice: a glottal pulse train through formants, with a human's vibrato and drift"""
    t = T(sec); n = len(t); wob = np.interp(t, np.linspace(0, sec, int(sec * 3) + 2), r.standard_normal(int(sec * 3) + 2)) * drift
    vd = .0052 * np.clip((t - .25) / .7, 0, 1); ph = 2 * np.pi * np.cumsum(f * (1 + wob + vd * np.sin(2 * np.pi * (vib + .4 * r.random()) * t + r.random() * 6))) / SR + r.random() * 6; F = formant(vowel); y = np.zeros(n)
    for k in range(1, int(min(60, 7000 / f)) + 1): y += np.sin(k * ph + r.random() * 6) * F(f * k) / k ** 1.05
    y /= np.sqrt(np.mean(y ** 2)); br = bp(r.standard_normal(n), 500, 5200); br /= np.sqrt(np.mean(br ** 2)); return (y + breath * br) * (1 - np.exp(-(t / att) ** 1.6))

def choir(m):
    r = rng(f'choir{m}'); f = hz(m); sec = 3.6; t = T(sec); y = np.zeros(len(t))
    for i in range(6): add(y, singer(f * 2 ** (r.normal(0, 6) / 1200), sec, r, 'oo' if i % 3 else 'oh', 4.6 + r.random(), .10 + .06 * r.random()), .02 * r.random(), .5)
    y = lp(y, 3600, 1) * np.exp(-6.908 * np.clip(t - .35, 0, None) / 3.6); return finish(place(y, sec, .10, .30), .55, lead=.01)

def musicbox(m):
    """a pin lets go of a steel tooth: a click of brass, a bright small tone, a cigar box underneath"""
    r = rng(f'musicbox{m}'); f = hz(m); d = 2.1 * (880 / f) ** .45; sec = 2.6
    tooth = modal([(f, 1, d), (2.0 * f, .16, d * .5), (3.0 * f, .055, d * .35), (6.27 * f, .16, d * .11), (17.5 * f, .03, d * .03)], sec, r, .0014)
    y = fft_conv(tooth, contact(.00055, r, .1, f=f))[:int(sec * SR)]
    y = add(y, noise_hit(.02, 2500, 11000, .006, r, .0002), 0, .10); y = add(y, knock([(340, .7, .045), (610, .8, .04), (1120, .5, .03), (1900, .3, .018), (3300, .2, .01)], .2, r, .0008), 0, .10)
    y += sympathetic(y, m, sec, r, .02); return finish(place(y, sec, .12, .05, .28))

TOP = 15.5      # no note's attack may stand more than this many dB above its own loudness
VOICES = {'celesta': (celesta, 46, 98), 'glass': (glass, 46, 94), 'kalimba': (kalimba, 42, 90), 'bell': (bell, 34, 78), 'harp': (harp, 34, 94), 'bowl': (bowl, 34, 82), 'choir': (choir, 42, 82), 'musicbox': (musicbox, 54, 102)}
def job(a):
    v, m = a; y = VOICES[v][0](m); return v, m, y
if __name__ == '__main__':
    want = sys.argv[1:] or list(VOICES); jobs = [(v, m) for v in want for m in range(VOICES[v][1], VOICES[v][2] + 1, 4)]
    with Pool(12) as p: res = p.map(job, jobs, 1)
    table = {}
    for v in want:
        S = [(m, y) for vv, m, y in res if vv == v]; L = [loud(y) for _, y in S]; g = [db(-L_) for L_ in L]      # every note of a voice equally loud ...
        S = [(m, tame(y * k, db(TOP))) for (m, y), k in zip(S, g)]; g = [db(-loud(y)) for _, y in S]
        top = max(np.abs(y).max() * k for (_, y), k in zip(S, g)); k0 = db(-3) / top                                    # ... and the tallest peak at -3 dB
        for (m, y), k in zip(S, g): save(f'ins_{v}_{m}', y * k * k0, 5)
        table[v] = round(20 * np.log10(k0), 2); print(v, len(S), 'notes', 'LUFS(400ms)', table[v])
    p = WORK + '/voices.json'; old = json.load(open(p)) if os.path.exists(p) else {}; old.update(table); json.dump(old, open(p, 'w'))
