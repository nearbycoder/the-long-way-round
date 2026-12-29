"""Listens before you do. python mix.py [act] renders 60 s of a simulated piece exactly the way Conductor.cs mixes it, then measures it.
python mix.py trailer renders the 45 s trailer cue from the same samples (audio/trailer.ogg)."""
from lib import *
import sys
SCALE = {'fair': [0, 2, 4, 7, 9], 'harbour': [0, 2, 3, 5, 7, 9, 10], 'winter': [0, 3, 5, 7, 10], 'lantern': [0, 2, 4, 6, 7, 9, 11], 'road': [0, 2, 3, 7, 8], 'morning': [0, 2, 4, 5, 7, 9, 11]}
TRIM = {'celesta': .95, 'glass': .66, 'kalimba': 1.0, 'bell': 1.0, 'harp': 1.0, 'bowl': .66, 'choir': .8, 'musicbox': 1.0}      # the same numbers as in Conductor.cs
_c = {}
def wav(n):
    if n not in _c: _c[n] = sf.read(f'{WAV}/{n}.wav', always_2d=True)[0].T
    return _c[n]
BANK = {}
for f in sorted(os.listdir(WAV)):
    if f.startswith('ins_'): _, v, m = f[:-4].split('_'); BANK.setdefault(v, []).append(int(m))
class Mix:
    def __init__(s, sec, seed=1): s.y = np.zeros((2, int((sec + 10) * SR))); s.sec = sec; s.r = np.random.default_rng(seed); s.busy = 0; s.last = 0; s.n = 0; s.recent = []; s.crowd = .9
    def put(s, x, at, vol, pan=0, pitch=1.0):
        if pitch != 1: k = x.shape[1]; q = np.arange(0, k - 1, pitch); x = np.stack([np.interp(q, np.arange(k), c) for c in x])
        i = int(at * SR); n = min(x.shape[1], s.y.shape[1] - i)
        if n <= 0: return
        a = (np.clip(pan, -.9, .9) * .85 + 1) * np.pi / 4; L, R = (x[0], x[0]) if x.shape[0] == 1 else x; s.y[0, i:i + n] += L[:n] * vol * np.cos(a) * 1.0; s.y[1, i:i + n] += R[:n] * vol * np.sin(a) * 1.0; s.n += 1
    def note(s, v, m, at, vol, pan=0, shelf=False):
        ms = BANK[v]
        while m > ms[-1] + 3: m -= 12
        while m < ms[0] - 3: m += 12
        s.recent = [q for q in s.recent if q[0] > at - 1]; tog = sum(abs(q[0] - at) < .03 for q in s.recent)
        if any(abs(q[0] - at) < .03 and q[1] == (v, m) for q in s.recent) or tog >= (6 if shelf else 12): return
        s.recent.append((at, (v, m))); s.busy *= np.exp(-1.6 * max(0, at - s.last)); s.last = max(at, s.last); b = min(ms, key=lambda q: abs(q - m)); crowd = 1 / np.sqrt(1 + s.crowd * max(0, s.busy - 3)) / (1 + .1 * tog)
        s.put(wav(f'ins_{v}_{b}'), at + s.r.random() * .005, min(1, vol * TRIM[v] * crowd * s.r.uniform(.92, 1.06)), pan, 2 ** ((m - b + s.r.uniform(-.025, .025)) / 12)); s.busy += vol * (.35 if shelf else 1)
    def bed(s, n, a, b, vol, fi=3., fo=3.):
        x = wav(n); y = np.zeros_like(s.y); t = a - 0.0
        while t < b: i = int(t * SR); k = min(x.shape[1], y.shape[1] - i); y[:, i:i + k] += x[:, :k]; t += 32
        tt = np.arange(y.shape[1]) / SR; s.y += y * vol * np.clip((tt - a) / fi, 0, 1) ** 2 * np.clip((b - tt) / fo, 0, 1) ** 2 * .7071       # Unity's pan law puts a centred stereo clip straight through, a mono one at -3 dB
    def sfx(s, n, at, vol=1, pan=0, pitch=1): s.put(wav('sfx_' + n), at, vol * .95, pan, pitch)
def degree(d, sc, root=50):
    n = len(sc); m = root + sc[d % n] + 12 * (d // n)
    while m > 96: m -= 12
    while m < 45: m += 12
    return m
def noteof(teeth, sc): h = 1 - np.log(max(3, teeth) / 3) / np.log(70); return degree(int(round(np.clip(h, 0, 1) * 3.6 * len(sc))), sc)
WORLDS = [('glass', 12, 6), ('kalimba', 9, 8), ('glass', 7, 18), ('bell', 0, 36), ('bowl', 5, 60), ('choir', 2, 48)]
def piece(m, teeth, sc, t0, t1, worlds, r, tune=()):
    for j, T_ in enumerate(teeth):
        ph = r.integers(0, T_ * 4) / 4 if j else 0
        for k in range(400):
            t = t0 + (ph + k * T_) * .5
            if t >= t1: break
            v = .6; m.note('celesta', noteof(T_, sc), t, .34 + .45 * v, r.uniform(-.22, .22))
            if j in tune: m.note('musicbox', noteof(T_, sc) + 12, t + .008, .13, r.uniform(-.2, .2))
            for wi in range(worlds):
                vo, dg, orb = WORLDS[wi]
                if (j * 7 + wi * 3) % 4 == 0 and orb < T_ * 2.2:
                    tp = t + round((.2 + .15 * wi) * T_ * 4) / 4 * .5
                    if tp < t1: m.note(vo, degree(dg, sc), tp, (.16 + .5 * r.uniform(.25, .6)) * .8, r.uniform(-.7, .7))
def shelf(m, sc, t0, t1, n, r, lv=(.17, .11, .035)):
    for c in range(n):
        ts = sorted(r.integers(0, 256, 60)); ms = [66 + (degree(int(r.integers(5, 16)), sc) - 66) % 30 for _ in ts]; ms = [q if (q - 50) % 12 in sc else 74 for q in ms]
        for base in np.arange(t0, t1, 32):
            for q, mm in zip(ts, ms):
                if base + q * .125 < t1: m.note('musicbox', mm, base + q * .125, lv[min(c, 2)] * .9, -.7 + 1.4 * c / max(1, n - 1) if n > 1 else .3, True)
def report(y, name):
    from scipy.signal import spectrogram, find_peaks
    pk = 20 * np.log10(np.abs(y).max()); print(f'{name}: integrated {lufs(y):.1f} LUFS, loudest 400 ms {loud(y):.1f}, peak {pk:.1f} dBFS, clipped samples {(np.abs(y) >= 1).sum()}, dc {y.mean():.1e}, L/R {20 * np.log10(np.std(y[0]) / np.std(y[1])):+.1f} dB, correlation {np.corrcoef(y)[0, 1]:.2f}')
    P = np.abs(rfft(y.mean(0))) ** 2; f = np.arange(len(P)) * SR / y.shape[1]; tot = P.sum(); print('   bands dB:', ' '.join(f'{a}-{b}:{10 * np.log10(P[(f >= a) & (f < b)].sum() / tot + 1e-12):.0f}' for a, b in ((20, 60), (60, 120), (120, 250), (250, 500), (500, 1000), (1000, 2000), (2000, 4000), (4000, 8000), (8000, 16000))))
    d = np.abs(np.diff(y, 2, axis=1)).max(0); w = SR // 100; e = np.array([d[i * w:(i + 1) * w].max() for i in range(len(d) // w)]); base = np.median(e) + 1e-9; print(f'   roughest sample step {e.max():.4f} ({e.max() / base:.0f} x the median 10 ms)')
def rough(y):      # dissonance: Plomp-Levelt roughness of the strongest partials, averaged. Unison = 0, a minor second in the middle = about 1
    n = 16384; out = []
    for i in range(0, y.shape[1] - n, SR // 2):
        S = np.abs(rfft(y.mean(0)[i:i + n] * np.hanning(n))); pk, _ = signal.find_peaks(S, height=S.max() * .03, distance=3); pk = pk[np.argsort(-S[pk])[:24]]; f, a = pk * SR / n, S[pk] / (np.sqrt((S[pk] ** 2).sum()) + 1e-9)
        D = np.abs(f[:, None] - f[None]); s = .24 / (.021 * np.minimum(f[:, None], f[None]) + 19); out.append((a[:, None] * a[None] * (np.exp(-3.5 * s * D) - np.exp(-5.75 * s * D))).sum() / 2 / .18)
    return np.mean(out), np.max(out)
def picture(y, name):
    import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
    f, t, S = signal.spectrogram(y.mean(0), SR, nperseg=4096, noverlap=3072); fig, ax = plt.subplots(2, 1, figsize=(16, 9), height_ratios=[1, 3]); ax[0].plot(np.arange(0, y.shape[1], 50) / SR, y[0, ::50], lw=.4, color='#8a6a2a'); ax[0].set_xlim(0, y.shape[1] / SR); ax[0].set_ylim(-1, 1)
    ax[1].pcolormesh(t, f, 10 * np.log10(S + 1e-14), vmin=-125, vmax=-45, cmap='magma', shading='auto'); ax[1].set_yscale('log'); ax[1].set_ylim(40, 16000); plt.tight_layout(); plt.savefig(f'{WORK}/{name}.png', dpi=60); plt.close()
ACT = {1: ([8, 12, 14], 0, 0, 'fair'), 2: ([8, 12, 14, 16, 18, 24, 10, 32], 3, 1, 'fair'), 3: ([8, 12, 16, 16, 18, 24, 24, 32, 36, 10, 48, 54, 64, 20, 40], 5, 3, 'harbour'), 4: ([8, 12, 16, 18, 24, 24, 32, 36, 48, 64, 72, 96, 30, 40, 54, 60, 80, 10, 14, 20, 28] * 2, 6, 5, 'lantern'), 5: ([12, 24, 36, 48, 60, 72, 96, 32, 64, 18, 40, 54] * 3, 6, 6, 'road')}
def act(a):
    teeth, w, sh, mode = ACT[a]; m = Mix(60, a); r = np.random.default_rng(a); sc = SCALE[mode]; m.bed(f'bed_{a}', 0, 64, .9 * (1 - .25 * min(1, len(teeth) / 20)), .5); piece(m, teeth, sc, 1, 58, w, r, range(0, len(teeth), 3)); shelf(m, sc, 1, 58, sh, r)
    if a <= 2:
        for i in range(12): m.sfx(f'ratchet_{i % 3 + 1}', 6 + i * .05, .5 + .02 * i, 0, .82 + .05 * i)
        m.sfx('click', 6.7, .8, 0, 1.1); m.sfx('throw', 7, .7); m.sfx('wirebend', 13, .62); m.sfx('lift', 20, .7); m.sfx('screw', 20.62, .85); m.sfx('doorbell', 28, .55); m.sfx('gem_1', 31, .4)
    if a == 3:
        for q in range(4):
            for i in range(6): m.note('harp', degree(4 + i, sc), 9 + q * 12 + i * .125, .5, -.4 + .1 * i)
    return m.y[:, :60 * SR]
def trailer():
    sc = SCALE['fair']; m = Mix(45, 4); m.crowd = .22; r = np.random.default_rng(12); D = lambda d: degree(d, sc)
    m.bed('bed_1', -0.0, 20, .75, 1.5, 4); m.bed('bed_3', 14, 34, .85, 3, 3); m.bed('bed_end', 24, 43.5, 1.0, 5, 6)
    for i in range(14): m.sfx(f'ratchet_{i % 3 + 1}', .5 + i * .075 - i * i * .0012, .45 + .03 * i, 0, .82 + .045 * i)
    m.sfx('click', 1.42, .8, 0, 1.2); m.sfx('throw', 2.0, .85); m.sfx('wirebend', 5.4, .5)
    line = [10, 12, 13, 15, 13, 12, 10, 8, 10, 12, 15, 17, 15, 13, 12, 10]           # the tune: one comet, then the flower
    for k, t in enumerate(np.arange(4, 12, 1.0)): m.note('celesta', D(line[k % 16]), t, .75, -.1 + .2 * (k % 2))
    for k, t in enumerate(np.arange(8, 40, .5)):
        g = min(1, .45 + (t - 8) / 26); d = line[k % 16]
        if t >= 12: m.note('celesta', D(d), t, .72 * g + .1, r.uniform(-.2, .2))
        if t >= 12 and k % 4 == 2: m.note('glass', D(d - 5), t + .25, .4 * g, -.5)
        if t >= 16 and k % 8 == 0: m.note('bell', D([0, 3, 0, 2][k // 8 % 4]), t, .75 * g, .1)
        if t >= 16: m.note('kalimba', D(5 + [0, 2, 3, 5][k % 4]), t + .125, .26, .45)
        if t >= 20:
            for j in range(4): m.note('harp', D([0, 3, 5, 8][j] + [0, 0, -1, 1][k // 8 % 4] * (j % 2)), t + j * .125, .34 * g, -.35 + .1 * j)
        if t >= 24 and k % 2 == 0: m.note('musicbox', D(d) + 12, t + .375, .35 * g, .6); m.note('choir', D([5, 8, 5, 7][k // 8 % 4]), t, .3 * g, 0) if k % 8 == 0 else None
        if t >= 28: m.note('musicbox', D(15 + [0, 2, 3, 5, 3, 2][k % 6]), t + .1875, .22, -.7)
        if t >= 32 and k % 4 == 0: m.note('choir', D([10, 13, 10, 12][k // 8 % 4]), t, .45, .2); m.note('celesta', D(d - 5), t, .5, 0)
    m.sfx('everyone', 24, .8); m.sfx('swell', 35.4, .9); m.sfx('last', 40, 1.0)
    for i, d in enumerate((10, 13, 15)): m.note('musicbox', D(d), 41.5 + i * .5, .5 - .08 * i, .2)
    m.note('celesta', D(10), 43.0, .42, 0)                                         # the one that came home first has the last word
    y = m.y[:, :45 * SR]; y[:, -int(1.5 * SR):] *= np.cos(np.linspace(0, np.pi / 2, int(1.5 * SR))) ** 2
    y = y * db(-15.5 - lufs(y)); from scipy.ndimage import minimum_filter1d, uniform_filter1d; g = np.minimum(1, db(-1.6) / np.maximum(np.abs(y).max(0), 1e-9)); y = y * uniform_filter1d(minimum_filter1d(g, 441), 301); return y
if __name__ == '__main__':
    a = sys.argv[1] if len(sys.argv) > 1 else 'all'
    if a == 'trailer':
        y = trailer(); report(y, 'trailer'); picture(y, 'trailer'); sf.write(WORK + '/trailer.wav', y.T, SR); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', WORK + '/trailer.wav', '-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', '5', WORK + '/trailer.ogg'], check=True)
    else:
        for k in ([1, 2, 3, 4, 5] if a == 'all' else [int(a)]):
            y = act(k); report(y, f'act {k} ({ACT[k][3]})'); print('   roughness mean %.2f max %.2f' % rough(y)); picture(y, f'mix{k}'); sf.write(f'{WORK}/mix{k if a == "all" else ""}.wav', y.T, SR)
