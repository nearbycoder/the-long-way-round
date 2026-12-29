"""Small synthesis library for The Long Way Round. Everything you hear in the game starts here: sums of decaying modes
(measured-style inharmonic partials), real contact pulses, a wooden room, a plate, and PADsynth ensembles."""
import numpy as np, zlib, os, json, subprocess
from scipy import signal
from scipy.fft import rfft, irfft, next_fast_len
import soundfile as sf
SR = 44100
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORK = os.environ.get('TLWR_WORK', os.path.join(ROOT, 'build/audio')); WAV = os.path.join(WORK, 'wav'); OUT = os.environ.get('TLWR_OUT', os.path.join(ROOT, 'unity/Assets/Resources/audio'))
os.makedirs(WAV, exist_ok=True); os.makedirs(OUT, exist_ok=True)
def rng(name): return np.random.default_rng(zlib.crc32(name.encode()))
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def db(x): return 10 ** (x / 20)
def T(sec): return np.arange(int(sec * SR)) / SR
def fft_conv(a, b):
    n = len(a) + len(b) - 1; f = next_fast_len(n); return irfft(rfft(a, f) * rfft(b, f), f)[:n]
def lp(x, fc, o=2): return signal.sosfilt(signal.butter(o, min(fc, SR * .49), 'low', fs=SR, output='sos'), x)
def hp(x, fc, o=2): return signal.sosfilt(signal.butter(o, fc, 'high', fs=SR, output='sos'), x)
def bp(x, a, b, o=2): return signal.sosfilt(signal.butter(o, [a, min(b, SR * .49)], 'band', fs=SR, output='sos'), x)
def peq(x, f, q, g):
    A = 10 ** (g / 40); w = 2 * np.pi * f / SR; al = np.sin(w) / (2 * q); c = np.cos(w)
    b = np.array([1 + al * A, -2 * c, 1 - al * A]); a = np.array([1 + al / A, -2 * c, 1 - al / A]); return signal.lfilter(b / a[0], a / a[0], x)
def shelf(x, f, g, high=True):
    A = 10 ** (g / 40); w = 2 * np.pi * f / SR; c = np.cos(w); al = np.sin(w) / 2 * np.sqrt(2); s = 2 * np.sqrt(A) * al; k = 1 if high else -1
    b = np.array([A * ((A + 1) + k * (A - 1) * c + s), -2 * k * A * ((A - 1) + k * (A + 1) * c), A * ((A + 1) + k * (A - 1) * c - s)])
    a = np.array([(A + 1) - k * (A - 1) * c + s, 2 * k * ((A - 1) - k * (A + 1) * c), (A + 1) - k * (A - 1) * c - s]); return signal.lfilter(b / a[0], a / a[0], x)

def modal(parts, sec, r, split=.0012):
    """parts: (freq, amp, t60). Every mode is a doublet (no real bar is perfectly even): slightly split, so the tail breathes."""
    t = T(sec); y = np.zeros(len(t))
    for f, a, d in parts:
        if f > SR * .46 or a == 0: continue
        s = min(1.1, f * split * (0.5 + r.random())); k = 6.908 / d; u = .22 + .2 * r.random()
        y += a * np.exp(-k * t) * ((1 - u) * np.sin(2 * np.pi * f * t) + u * np.exp(k * .12 * t) * np.sin(2 * np.pi * (f + s) * t + .3 * r.random()))
    return y
def contact(tau, r, grit=.0, f=0):
    """the force of a hammer: a rounded pulse, tau seconds long, a little rough. Never so long that it smothers the note itself"""
    if f: tau = min(tau, .5 / f)
    n = max(4, int(tau * SR)); p = np.sin(np.pi * (np.arange(n) + .5) / n) ** 1.6
    if grit: p = p * (1 + grit * r.standard_normal(n))
    return p / p.sum()
def knock(modes, sec, r, tau=.0012):
    """the wooden part of a sound: a handful of short, wide body modes hit by the same blow"""
    return fft_conv(modal([(f * (1 + .02 * r.standard_normal()), a, d) for f, a, d in modes], sec, r, .004), contact(tau, r, .3))
def noise_hit(sec, lo, hi, dec, r, att=.0004):
    t = T(sec); return bp(r.standard_normal(len(t)), lo, hi) * np.exp(-6.908 * t / dec) * (1 - np.exp(-t / att))
def add(y, x, at=0, g=1.0):
    i = int(at * SR); n = min(len(x), len(y) - i)
    if n > 0: y[i:i + n] += g * x[:n]
    return y

BANDS = [(60, 250), (250, 700), (700, 1800), (1800, 4500), (4500, 11000)]
def room(name, t60=(.55, .6, .5, .36, .22), size=1.0, n_er=16, late=.5, sec=.9, pre=.004):
    """impulse response of a small workshop with wood in it: uneven early reflections, each duller than the last, then a short band-dependent tail"""
    r = rng('room' + name); n = int(sec * SR); h = np.zeros(n); ts = np.sort(pre + size * (.0022 + .042 * r.random(n_er) ** 1.35))
    for i, a in enumerate(ts):
        imp = np.zeros(400); imp[0] = (.75 / (1 + 38 * a)) * (1 if r.random() < .62 else -1); add(h, lp(imp, 9000 / (1 + 40 * a), 1), a)
    t = np.arange(n) / SR; rise = np.clip((t - pre) / (.03 * size), 0, 1) ** 1.5; tail = np.zeros(n)
    for (a, b), d in zip(BANDS, t60):
        v = bp(r.standard_normal(n), a, b); tail += v / np.sqrt(np.mean(v ** 2)) * np.exp(-6.908 * t / d) * np.sqrt((b - a) / 3000) * .5
    tail *= rise; h /= np.sqrt(np.sum(h ** 2)); tail /= np.sqrt(np.sum(tail ** 2)); return h * (1 - late) + tail * late
def plate(name, t=1.7, sec=2.2, pre=.012, bright=1.0): return room('plate' + name, (t * .8, t, t * .95, t * .7 * bright, t * .42 * bright), .7, 24, .93, sec, pre)
def hall(name, t=3.4, sec=4.5): return np.stack([room('hall%s%d' % (name, c), (t * .9, t, t * .85, t * .55, t * .3), 1.6, 20, .95, sec, .022) for c in (0, 1)])
_ir = {}
def IR(kind):
    if kind not in _ir: _ir[kind] = {'wood': lambda: room('wood'), 'plate': lambda: plate('a'), 'box': lambda: room('box', (.12, .18, .2, .14, .1), .22, 14, .35, .3, .0006)}[kind]()
    return _ir[kind]
def place(x, sec, wood=.12, plt=.06, box=0):
    """put a dry sound into the room, lightly"""
    y = np.zeros(int(sec * SR)); add(y, x)
    if box: add(y, fft_conv(x, IR('box')), 0, box)
    d = y.copy(); add(y, fft_conv(d, IR('wood')), 0, wood); add(y, fft_conv(d, IR('plate')), 0, plt); return y
def finish(y, tail=.35, dc=True, lead=.0008):
    y = hp(y, 28, 2) if dc else y; n = len(y); k = int(tail * n); y[n - k:] *= np.cos(np.linspace(0, np.pi / 2, k)) ** 2
    a = int(lead * SR); y[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2; return y

def tame(x, thr):
    """look-ahead limiter for the first contact only: keeps the click, takes off the spike"""
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    g = np.minimum(1, thr / np.maximum(np.abs(x), 1e-9)); return x * uniform_filter1d(minimum_filter1d(g, 133), 89)
def kweight(x):
    f0, G, Q = 1681.97, 3.99984, .70717; K = np.tan(np.pi * f0 / SR); Vh = 10 ** (G / 20); Vb = Vh ** .49967; a0 = 1 + K / Q + K * K
    y = signal.lfilter([(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0], x)
    f0, Q = 38.135, .50033; K = np.tan(np.pi * f0 / SR); a0 = 1 + K / Q + K * K; return signal.lfilter([1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0], y)
def loud(x, win=.4, hop=.1):
    """loudest 400 ms, in LUFS"""
    x = np.atleast_2d(x); p = np.stack([kweight(np.pad(c, (0, SR // 2))) ** 2 for c in x]).sum(0); c = np.concatenate([[0], np.cumsum(p)]); n = int(win * SR)
    return -.691 + 10 * np.log10((c[n:] - c[:-n]).max() / n + 1e-12)
def lufs(x):
    x = np.atleast_2d(x); n, h = int(.4 * SR), int(.1 * SR); p = np.stack([kweight(c) ** 2 for c in x]).sum(0); c = np.concatenate([[0], np.cumsum(p)]); e = (c[n:] - c[:-n])[::h] / n
    l = -.691 + 10 * np.log10(e + 1e-14); e = e[l > -70]; l = l[l > -70]
    if not len(e): return -99.
    th = -.691 + 10 * np.log10(e.mean()) - 10; return -.691 + 10 * np.log10(e[l > th].mean())
def save(name, x, q=5):
    """wav for the mixer, ogg for the game"""
    x = np.atleast_2d(x); sf.write(f'{WAV}/{name}.wav', x.T, SR, subtype='FLOAT')
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', f'{WAV}/{name}.wav', '-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', str(q), f'{OUT}/{name}.ogg'], check=True)

# ---- PADsynth: an ensemble as a cloud of random phases around each harmonic. Perfectly periodic over `sec`, so it loops for ever.
def pad(f0, sec, harm, r, bw=18., stretch=0.0, width=1.0, formant=None, bwscale=1.0):
    """harm: list of amplitudes. bw: width of each partial in cents. Returns stereo (2, n)"""
    n = int(sec * SR); S = np.zeros((2, n // 2 + 1), complex); fr = np.arange(n // 2 + 1) / sec; M = np.zeros(n // 2 + 1)
    for i, a in enumerate(harm):
        k = i + 1; f = f0 * k * np.sqrt(1 + stretch * k * k)
        if f > 16000 or a == 0: continue
        if formant is not None: a = a * formant(f)
        b = max(.35 / sec * 2, (2 ** (bw / 1200) - 1) * f0 * k ** bwscale); lo, hi = np.searchsorted(fr, [f - 5 * b, f + 5 * b]); g = np.exp(-((fr[lo:hi] - f) / b) ** 2)
        if len(g): M[lo:hi] += a * g / np.sqrt(np.sum(g ** 2))
    p0 = r.random(len(M)); 
    for c in (0, 1): S[c] = M * np.exp(2j * np.pi * (p0 + width * (r.random(len(M)) - .5) * np.clip(fr / 300, .12, 1)))
    y = irfft(S, n); return y / (np.sqrt(np.mean(y ** 2)) + 1e-12)
def circ_conv(x, h):
    n = x.shape[-1]; hh = np.zeros((h.shape[0] if h.ndim > 1 else 1, n)); h = np.atleast_2d(h); hh[:, :h.shape[1]] = h[:, :n]; return irfft(rfft(x) * rfft(hh), n)
def wrap_add(y, x, at, g=1.0, pan=0.0):
    """drop a mono sound into a stereo circle"""
    n = y.shape[1]; i = (int(at * SR) + np.arange(len(x))) % n; a = (pan + 1) * np.pi / 4
    y[0, i] += x * g * np.cos(a) * 1.414; y[1, i] += x * g * np.sin(a) * 1.414
def lfo(sec, cycles, phase=0, lo=0., hi=1., sharp=1.0):
    t = np.arange(int(sec * SR)) / (sec * SR); return lo + (hi - lo) * (.5 - .5 * np.cos(2 * np.pi * (cycles * t + phase))) ** sharp
FORM = {'oo': [(330, 1, 90), (760, .25, 110), (2300, .04, 200), (3000, .02, 250)], 'oh': [(430, 1, 100), (820, .5, 120), (2500, .06, 220), (3300, .03, 300)],
        'ah': [(680, 1, 130), (1080, .62, 140), (2550, .16, 240), (3400, .1, 320)], 'ee': [(300, 1, 80), (2200, .28, 200), (2950, .2, 260), (3700, .08, 320)], 'mm': [(250, 1, 90), (1050, .06, 180), (2100, .02, 300)]}
def formant(v, floor=.015): return lambda f: floor + sum(a / (1 + ((f - c) / b) ** 2) for c, a, b in FORM[v])
