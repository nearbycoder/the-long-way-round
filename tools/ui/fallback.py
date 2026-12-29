#!/usr/bin/env python3
"""Plain stand-in pictures for the drawer (Resources/ui/skin/f_<id>.png), used only while a bloodshot render part_<id>.png is missing.
Worlds are balls wrapped in the game's own world maps; glasses, a lamp and an hour glass are drawn from distances. Needs ImageMagick."""
import subprocess, math, os, sys
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); A = R + '/unity/Assets/Resources/art/'; O = R + '/unity/Assets/Resources/ui/skin/'; N = 192
def tex(n): return subprocess.run(['magick', A + n + '_a.png', '-resize', '384x192!', '-depth', '8', 'rgb:-'], capture_output=True, check=True).stdout
def cl(x, a=0., b=1.): return a if x < a else b if x > b else x
def mix(a, b, t): return tuple(p + (q - p) * t for p, q in zip(a, b))
L = (-.5, -.62, .6)
def ball(px, T, cx, cy, r, glow=0., turn=.1, rim=(1, .86, .6)):
    for y in range(max(0, int(cy - r - 2)), min(N, int(cy + r + 3))):
        for x in range(max(0, int(cx - r - 2)), min(N, int(cx + r + 3))):
            u, v = (x + .5 - cx) / r, (y + .5 - cy) / r; d = math.hypot(u, v); a = cl((1 - d) * r + .5)
            if a <= 0: continue
            k = min(d, .999) / max(d, 1e-6); u *= k; v *= k; w = math.sqrt(max(0, 1 - u * u - v * v)); lo = math.atan2(u, w) / math.tau + turn; la = math.asin(cl(v * .94 - w * .3, -1, 1)) / math.pi + .5
            i = (int(la * 191.9) * 384 + int((lo % 1) * 384) % 384) * 3; c = [T[i + j] / 255 for j in range(3)]
            nl = max(0, u * L[0] + v * L[1] + w * L[2]); h = max(0, u * -.32 + v * -.4 + w * .86) ** 42; f = (1 - w) ** 3; s = .2 + 1.15 * nl + glow
            c = [cl(c[j] * s + h * .55 + f * rim[j] * .5) for j in range(3)]; put(px, x, y, c, a)
def put(px, x, y, c, a):
    if 0 <= x < N and 0 <= y < N and a > 0:
        o = px[y * N + x]; q = a + o[3] * (1 - a); px[y * N + x] = tuple((c[j] * a + o[j] * o[3] * (1 - a)) / q for j in range(3)) + (q,)
def shape(px, f, col):
    for y in range(N):
        for x in range(N):
            d = f(x + .5, y + .5); a = cl(.5 - d)
            if a > 0: put(px, x, y, col(x, y, d), a)
def seg(x, y, ax, ay, bx, by): t = cl(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2)); return math.hypot(x - ax - t * (bx - ax), y - ay - t * (by - ay))
BR = ((.36, .21, .07), (.98, .82, .46))
def brass(half): return lambda x, y, d: mix(BR[0], BR[1], cl(1 - abs(d + half * 1.25) / half) * .85 + .15 * (1 - (x + y) / N / 2))
def ring(px, cx, cy, r, w, sq=1.): shape(px, lambda x, y: abs(math.hypot(x - cx, (y - cy) / sq) - r) * (1 if sq == 1 else (.55 + .45 * sq)) - w, brass(w))
def lens(px, cx, cy, r, tint=(.62, .82, .9)):
    def col(x, y, d): u, v = (x - cx) / r, (y - cy) / r; h = max(0, 1 - math.hypot(u + .38, v + .42) * 2.2); g = max(0, 1 - math.hypot(u - .4, v - .45) * 1.9); return tuple(cl(tint[j] * (.35 + .3 * math.hypot(u, v)) + h * .8 + g * .35) for j in range(3))
    for y in range(N):
        for x in range(N):
            d = math.hypot(x + .5 - cx, y + .5 - cy) - r; a = cl(.5 - d)
            if a > 0: put(px, x, y, col(x, y, d), a * .72)
def rod(px, ax, ay, bx, by, w): shape(px, lambda x, y: seg(x, y, ax, ay, bx, by) - w, brass(w))
def halo(px, cx, cy, r, c):
    for y in range(N):
        for x in range(N): k = max(0, 1 - math.hypot(x - cx, y - cy) / r); put(px, x, y, c, k * k * .8)
def save(px, n): raw = bytes(int(cl(v) * 255 + .5) for p in px for v in p); subprocess.run(['magick', '-size', f'{N}x{N}', '-depth', '8', 'rgba:-', O + 'f_' + n + '.png'], input=raw, check=True)
def new(): return [(0., 0., 0., 0.)] * (N * N)
for n in ('moon', 'cinder', 'verdigris', 'marl', 'hush'): p = new(); ball(p, tex(n), 96, 96, 76, .25 if n == 'cinder' else 0); save(p, n)
p = new(); halo(p, 96, 96, 95, (1, .5, .2)); ball(p, tex('ember'), 96, 96, 66, .6, rim=(1, .5, .2)); save(p, 'ember')
p = new(); ball(p, tex('bellows'), 96, 96, 58, .05); q = new(); ring(q, 96, 96, 86, 4, .3); [put(p, i % N, i // N, c[:3], c[3]) for i, c in enumerate(q) if c[3] > 0 and (i // N > 96 or math.hypot(i % N - 96, i // N - 96) > 58)]; save(p, 'bellows')
p = new(); ta, tb = tex('child_a'), tex('child_b'); ball(p, ta, 62, 62, 40); ball(p, tb, 134, 74, 28); ball(p, tb, 76, 138, 26, turn=.6); ball(p, ta, 134, 134, 34, turn=.5); save(p, 'moons')
p = new(); rod(p, 116, 118, 168, 170, 9); lens(p, 80, 80, 56); ring(p, 80, 80, 58, 6); save(p, 'glass1')
p = new(); rod(p, 96, 150, 96, 178, 8); lens(p, 96, 84, 60, (.7, .66, .95)); ring(p, 96, 84, 62, 6); ring(p, 96, 84, 30, 2.5); save(p, 'glass2')
p = new(); ring(p, 96, 96, 82, 5); lens(p, 96, 96, 56, (.66, .9, .74)); ring(p, 96, 96, 56, 5); rod(p, 14, 96, 38, 96, 5); rod(p, 154, 96, 178, 96, 5); save(p, 'glass3')
p = new(); halo(p, 96, 84, 90, (1, .75, .35)); lens(p, 96, 84, 66, (1, .8, .5)); ring(p, 96, 84, 68, 8); rod(p, 60, 176, 132, 176, 8); rod(p, 96, 154, 96, 172, 8); save(p, 'lens')
p = new(); halo(p, 96, 108, 90, (1, .82, .45)); rod(p, 96, 14, 96, 40, 4); ring(p, 96, 24, 14, 4); ball(p, tex('sun'), 96, 108, 36, .9); lens(p, 96, 108, 52, (1, .9, .6)); ring(p, 96, 108, 54, 5); rod(p, 56, 164, 136, 164, 7); save(p, 'lamp')
p = new()
def sand(x, y): h = abs(y - 96) / 66; return abs(x - 96) - (7 + 43 * cl(h) ** .8) if h <= 1 else 99
shape(p, sand, lambda x, y, d: (.95, .78, .45) if (y > 128 or 74 < y < 96 and d < -3) else mix((.55, .74, .8), (.85, .95, .98), cl(-d / 40))); rod(p, 40, 26, 152, 26, 8); rod(p, 40, 166, 152, 166, 8); rod(p, 46, 32, 46, 160, 4); rod(p, 146, 32, 146, 160, 4); save(p, 'patience')
