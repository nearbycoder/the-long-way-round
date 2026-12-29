// Comet ice and its splinters, straight from above:  ice <out folder> [comet_ice shard_a ...]     gcc -O3 -march=native -ffast-math -fopenmp ice.c -lm -lz
// A solid cut by planes is ray marched; under the skin a second ray walks through the ice and meets milk, bubbles, cracks and dirt. Writes <name>_a, _n and _m like maps.c does.
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <zlib.h>
typedef struct { float x, y, z; } V; typedef struct { const char *name; int size, seed, kind; float len, wide, turn; } Ice;
static const Ice ALL[] = { { "comet_ice", 512, 4, 0, 0, 0, 0 }, { "shard_a", 128, 23, 1, .95f, .235f, .62f }, { "shard_b", 128, 59, 1, .86f, .36f, 2.2f }, { "shard_c", 128, 97, 1, .74f, .50f, 1.15f } };
static inline V v(float x, float y, float z) { return (V){ x, y, z }; } static inline V add(V a, V b) { return v(a.x + b.x, a.y + b.y, a.z + b.z); } static inline V mul(V a, float k) { return v(a.x * k, a.y * k, a.z * k); } static inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; } static inline V unit(V a) { return mul(a, 1 / sqrtf(dot(a, a) + 1e-12f)); }
static inline float cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; } static inline float ss(float a, float b, float x) { x = cl((x - a) / (b - a)); return x * x * (3 - 2 * x); } static inline float mixf(float a, float b, float t) { return a + (b - a) * t; } static inline V mixv(V a, V b, float t) { return add(mul(a, 1 - t), mul(b, t)); }
static inline float hs(int a, int b) { uint32_t h = (uint32_t)a * 374761393u + (uint32_t)b * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777216.f; }
static inline float h3(int x, int y, int z, int s) { return hs(x * 73 + y * 19349 + z * 83492, s * 31 + z * 7 + y); }
static float noise(V p, int s) { int X = (int)floorf(p.x), Y = (int)floorf(p.y), Z = (int)floorf(p.z); float a = p.x - X, b = p.y - Y, c = p.z - Z; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); c = c * c * (3 - 2 * c); float r = 0; for (int i = 0; i < 8; i++) r += (i & 1 ? a : 1 - a) * (i & 2 ? b : 1 - b) * (i & 4 ? c : 1 - c) * h3(X + (i & 1), Y + (i >> 1 & 1), Z + (i >> 2 & 1), s); return r * 2 - 1; }
static float fbm(V p, int o, int s) { float a = .5f, r = 0; for (int i = 0; i < o; i++, a *= .5f) { r += a * noise(p, s + i); p = v(p.y * 2.03f + 1.7f, p.z * 2.01f + 9.2f, p.x * 2.02f + 4.1f); } return r; }
static float cell(V p, int s, float *id) { int X = (int)floorf(p.x), Y = (int)floorf(p.y), Z = (int)floorf(p.z); float best = 9; for (int k = -1; k < 2; k++) for (int j = -1; j < 2; j++) for (int i = -1; i < 2; i++) { int a = X + i, b = Y + j, c = Z + k; V q = v(a + h3(a, b, c, s) - p.x, b + h3(a, b, c, s + 1) - p.y, c + h3(a, b, c, s + 2) - p.z); float d = dot(q, q); if (d < best) { best = d; *id = h3(a, b, c, s + 3); } } return sqrtf(best); }
static inline float smax(float a, float b, float k) { float h = cl(.5f - .5f * (b - a) / k); return mixf(b, a, h) + k * h * (1 - h); }

#define NP 34
typedef struct { Ice i; V n[NP]; float d[NP], soft; int np; V pit[8]; float pr[8]; int pits; V cn[9]; V cc[9]; float cr[9]; int cracks; } Body;
static V local(const Body *b, V q) { float c = cosf(b->i.turn), s = sinf(b->i.turn); return b->i.kind ? v(q.x * c + q.y * s, -q.x * s + q.y * c, q.z) : q; }
static Body body(Ice i) {
  Body b; memset(&b, 0, sizeof b); b.i = i; int s = i.seed;
  if (!i.kind) { b.np = 30; b.soft = .022f; for (int k = 0; k < b.np; k++) { float z = 1 - 2 * (k + .5f) / b.np, r = sqrtf(1 - z * z), a = k * 2.39996f + hs(s, k) * 1.3f; b.n[k] = unit(v(cosf(a) * r, sinf(a) * r, z)); b.d[k] = (.60f + .19f * hs(s, k + 60)) * (1 - .10f * fabsf(b.n[k].y)); }
    b.pits = 7; for (int k = 0; k < 7; k++) { float a = hs(s, 200 + k) * 6.283f, r = .12f + .48f * hs(s, 210 + k); b.pit[k] = v(cosf(a) * r, sinf(a) * r, .66f - r * .30f); b.pr[k] = .06f + .11f * hs(s, 220 + k); } }
  else { int n = 6; b.np = 0; b.soft = .004f; for (int k = 0; k < n; k++) { float a = (k + .9f * hs(s, k)) / n * 6.283f; float lean = .10f + .9f * i.wide * hs(s, 20 + k); b.n[b.np] = unit(v(lean, cosf(a), sinf(a))); b.d[b.np++] = i.wide * (.62f + .42f * hs(s, 40 + k)); }
    for (int k = 0; k < 7; k++) { float g = k & 1 ? 1 : -1, a = hs(s, 60 + k) * 6.283f, t = .30f + .75f * hs(s, 70 + k); b.n[b.np] = unit(v(g * (g > 0 ? .85f : .60f), cosf(a) * t, sinf(a) * t)); b.d[b.np++] = i.len * (g > 0 ? .74f + .14f * hs(s, 80 + k) : .52f + .20f * hs(s, 80 + k)); } }
  b.cracks = i.kind ? 4 : 9; for (int k = 0; k < b.cracks; k++) { b.cn[k] = unit(v(hs(s, 300 + k) - .5f, hs(s, 310 + k) - .5f, (hs(s, 320 + k) - .5f) * .7f)); float R = i.kind ? .22f : .42f; b.cc[k] = v((hs(s, 330 + k) - .5f) * 2 * (i.kind ? .5f : R), (hs(s, 340 + k) - .5f) * 2 * (i.kind ? .12f : R), (hs(s, 350 + k) - .3f) * R); b.cr[k] = (i.kind ? .22f : .26f) + .30f * hs(s, 360 + k); }
  return b;
}
static float dist(const Body *b, V q) {
  q = local(b, q); float d = -9; if (!b->i.kind) q = add(q, mul(v(fbm(mul(q, 1.6f), 2, 5), fbm(mul(q, 1.6f), 2, 11), 0), .13f));
  for (int k = 0; k < b->np; k++) d = smax(d, dot(q, b->n[k]) - b->d[k], b->soft); for (int k = 0; k < b->pits; k++) { V c = add(q, mul(b->pit[k], -1)); d = smax(d, -(sqrtf(dot(c, c)) - b->pr[k]), .03f); }
  return b->i.kind ? d + .010f * fbm(mul(q, 8), 3, b->i.seed) : d + .035f * fbm(mul(q, 4.5f), 5, b->i.seed) + .012f * fabsf(fbm(mul(q, 13), 3, 40));
}
static V grad(const Body *b, V p, float e) { float o = dist(b, p); return unit(v(dist(b, v(p.x + e, p.y, p.z)) - o, dist(b, v(p.x, p.y + e, p.z)) - o, dist(b, v(p.x, p.y, p.z + e)) - o)); }
static V lin(uint32_t h) { V c = v((h >> 16 & 255) / 255.f, (h >> 8 & 255) / 255.f, (h & 255) / 255.f); return v(powf(c.x, 2.2f), powf(c.y, 2.2f), powf(c.z, 2.2f)); }

typedef struct { float col[3], n[3], m[4], a; } Px;   // weighted sums
static Px look(const Body *b, float x, float y, float pix) {
  Px o; memset(&o, 0, sizeof o); V q = v(x, y, 1.0f); int hit = 0; for (int i = 0; i < 160 && q.z > -.95f; i++) { float d = dist(b, q); if (d < .0012f) { hit = 1; break; } q.z -= fmaxf(.0025f, d * .6f); } if (!hit) return o;
  V n = grad(b, q, pix * 1.1f); if (n.z < .05f) n = unit(v(n.x, n.y, .05f)); int kind = b->i.kind; float occ = 0; for (int i = 1; i < 6; i++) { float h = i * .05f; occ += fmaxf(0, h - dist(b, add(q, mul(n, h)))) / i; } occ = cl(occ * 2.6f);
  // the walk through the ice: bent towards the middle by the skin
  V dir = unit(v(-n.x * .42f, -n.y * .42f, -1)); float step = kind ? .022f : .034f, T = 1, thick = 0; V sum = v(0, 0, 0); V deep = lin(0x1F78BC), pale = lin(0xA9DAF2), white = lin(0xF4FBFF), dirt = lin(0x3A3128), rust = lin(0x6E5238); float fog = 0;
  float off[9]; for (int k = 0; k < b->cracks; k++) off[k] = 0;
  float prev[9]; int have = 0; V p = add(q, mul(dir, step * .5f)); for (int i = 0; i < 70; i++, p = add(p, mul(dir, step))) { if (dist(b, p) > 0) break; thick += step; V l = local(b, p); float dep = thick;
    float milk = ss(-.02f, .34f, fbm(mul(l, kind ? 3.6f : 2.3f), 4, 33)), band = .5f + .5f * sinf((l.x * .7f + l.y * 1.1f + l.z * .5f) * 17 + 3 * fbm(mul(l, 2), 2, 77)); float dens = .8f + 5.0f * milk * milk + 1.6f * band * milk; V c = mixv(mixv(deep, pale, .25f + .6f * milk), white, ss(.55f, 1, milk) * .6f);
    float id, w = cell(mul(l, kind ? 15 : 13), 50, &id); if (id < (kind ? .06f : .085f)) { float r = .07f + 2.2f * id; float k = ss(r + .10f, r - .02f, w); dens += 60 * k; c = mixv(c, white, k); }   // bubbles
    float dz = ss(.02f, .34f, fbm(mul(add(l, v(3, 1, 0)), 2.1f), 3, 91)); w = cell(mul(l, kind ? 17 : 19), 150, &id); float want = kind ? .015f + .10f * dz : .012f + .26f * dz * dz; if (id < want) { float r = .10f + .28f * powf(hs((int)(id * 1e5f), 3), 2); float k = ss(r + .12f, r - .06f, w); dens += 75 * k; c = mixv(c, mixv(dirt, rust, hs((int)(id * 1e5f), 5)), k); } if (!kind) { float k = dz * ss(.05f, .30f, fbm(mul(l, 7), 3, 95)); dens += 14 * k; c = mixv(c, mixv(dirt, rust, .35f), .85f * k); }
    for (int k = 0; k < b->cracks; k++) { V e = add(l, mul(b->cc[k], -1)); float h = dot(e, b->cn[k]) + .05f * fbm(mul(l, 4), 3, 120 + k); if (have && h * prev[k] < 0) { float r = sqrtf(dot(e, e)); float s = ss(b->cr[k], b->cr[k] * .55f, r + .10f * fbm(mul(l, 6), 2, 130 + k)) * (.30f + .70f * ss(-.1f, .25f, fbm(mul(l, 9), 3, 140 + k))); float A = .80f * s; sum = add(sum, mul(white, T * A)); T *= 1 - A; } prev[k] = h; } have = 1;
    float A = 1 - expf(-dens * step); float dim = expf(-dep * .55f); sum = add(sum, mul(c, T * A * dim)); T *= 1 - A; fog += A; if (T < .01f) break; }
  // what is left leaves at the back; the skin is a little frosted, white along every edge that sticks out
  sum = add(sum, mul(mixv(deep, lin(0x9AD4EE), .35f), T * .85f)); float e = kind ? .035f : .05f; float cv = 0; for (int k = 0; k < 6; k++) { float a = k * 1.0472f; V t = unit(v(cosf(a), sinf(a), 0)); t = unit(add(t, mul(n, -dot(t, n)))); cv += dist(b, add(q, mul(t, e))); } cv /= 6 * e; float edge = ss(.10f, .42f, cv), frost = ss(.0f, .45f, fbm(mul(q, 5.5f), 5, 180)) * .35f; float fk = cl(.80f * edge + frost * (1 - occ)); sum = mixv(sum, white, fk); sum = mul(sum, 1 - .25f * occ);
  float thin = expf(-thick * (kind ? 2.0f : 1.35f)) * (1 - .5f * cl(fog * .2f)); o.a = 1; o.col[0] = sum.x; o.col[1] = sum.y; o.col[2] = sum.z; o.n[0] = n.x; o.n[1] = n.y; o.n[2] = n.z; o.m[0] = .10f + .42f * fk + .10f * ss(.1f, .4f, fbm(mul(q, 9), 3, 7)); o.m[1] = 1 - .8f * occ; o.m[2] = 0; o.m[3] = mixf(.25f, 1, thin) * (.55f + .45f * cl(sum.z)); 
  o.a = kind ? mixf(.99f, .74f, ss(.35f, .95f, thin) * (1 - fk)) : mixf(1, .86f, ss(.4f, 1, thin) * (1 - fk)); return o;
}
static void chunk(FILE *f, const char *t, const uint8_t *d, uint32_t n) { uint8_t h[8] = { n >> 24, n >> 16, n >> 8, n, t[0], t[1], t[2], t[3] }; fwrite(h, 1, 8, f); if (n) fwrite(d, 1, n, f); uint32_t c = crc32(crc32(0, h + 4, 4), d, n); uint8_t e[4] = { c >> 24, c >> 16, c >> 8, c }; fwrite(e, 1, 4, f); }
static void png(const char *dir, const char *name, const char *suf, int n, const uint8_t *px) { char path[700]; snprintf(path, sizeof path, "%s/%s_%s.png", dir, name, suf); size_t row = n * 4 + 1; uint8_t *raw = malloc(row * n); for (int y = 0; y < n; y++) { uint8_t *r = raw + y * row; r[0] = y ? 2 : 0; for (int i = 0; i < n * 4; i++) r[1 + i] = px[y * n * 4 + i] - (y ? px[(y - 1) * n * 4 + i] : 0); } uLongf z = compressBound(row * n); uint8_t *o = malloc(z); compress2(o, &z, raw, row * n, 9); FILE *f = fopen(path, "wb"); if (!f) { perror(path); exit(1); } fwrite("\x89PNG\r\n\x1a\n", 1, 8, f); uint8_t h[13] = { n >> 24, n >> 16, n >> 8, n, n >> 24, n >> 16, n >> 8, n, 8, 6, 0, 0, 0 }; chunk(f, "IHDR", h, 13); chunk(f, "IDAT", o, z); chunk(f, "IEND", (const uint8_t *)"", 0); fclose(f); free(raw); free(o); }
static uint8_t b8(float x) { return (uint8_t)(cl(x) * 255 + .5f); } static uint8_t g8(float x) { x = cl(x); return b8(x < .0031308f ? x * 12.92f : 1.055f * powf(x, 1 / 2.4f) - .055f); }
// colours past the edge: averages of averages, from fine to coarse and back
static void fill(float *c, float *w, int n, int ch) { if (n < 2) return; int h = n / 2; float *C = calloc(h * h * ch, 4), *W = calloc(h * h, 4); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int i = y * n + x, j = y / 2 * h + x / 2; W[j] += w[i]; for (int k = 0; k < ch; k++) C[j * ch + k] += c[i * ch + k] * w[i]; } for (int j = 0; j < h * h; j++) { if (W[j] > 0) for (int k = 0; k < ch; k++) C[j * ch + k] /= W[j]; W[j] = W[j] > 0 ? 1 : 0; } fill(C, W, h, ch); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int i = y * n + x, j = y / 2 * h + x / 2; if (w[i] <= 0) for (int k = 0; k < ch; k++) c[i * ch + k] = C[j * ch + k]; } free(C); free(W); }
int main(int ac, char **av) {
  if (ac < 2) return 2; for (int k = 0; k < 4; k++) { int on = ac == 2; for (int i = 2; i < ac; i++) on |= !strcmp(av[i], ALL[k].name); if (!on) continue; Body b = body(ALL[k]); int n = b.i.size, S = n > 256 ? 3 : 6; float *c = calloc(n * n * 10, 4), *w = calloc(n * n, 4), *al = calloc(n * n, 4);
#pragma omp parallel for schedule(dynamic, 2)
    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float *o = c + (y * n + x) * 10, N = 0, A = 0; for (int j = 0; j < S * S; j++) { Px p = look(&b, ((x + (j % S + .5f) / S) / n * 2 - 1), 1 - (y + (j / S + .5f) / S) / n * 2, 2.f / n); if (p.a <= 0) continue; N++; A += p.a; for (int i = 0; i < 3; i++) { o[i] += p.col[i]; o[3 + i] += p.n[i]; } for (int i = 0; i < 4; i++) o[6 + i] += p.m[i]; } if (N > 0) for (int i = 0; i < 10; i++) o[i] /= N; w[y * n + x] = N > 0; al[y * n + x] = A / (S * S); }
    fill(c, w, n, 10); uint8_t *a = malloc(n * n * 4), *nn = malloc(n * n * 4), *m = malloc(n * n * 4); for (int i = 0; i < n * n; i++) { float *o = c + i * 10; V q = unit(v(o[3], o[4], o[5])); for (int j = 0; j < 3; j++) a[i * 4 + j] = g8(o[j]); a[i * 4 + 3] = b8(al[i]); nn[i * 4] = b8(q.x * .5f + .5f); nn[i * 4 + 1] = b8(q.y * .5f + .5f); nn[i * 4 + 2] = b8(q.z * .5f + .5f); nn[i * 4 + 3] = 255; for (int j = 0; j < 4; j++) m[i * 4 + j] = b8(o[6 + j]); }
    png(av[1], b.i.name, "a", n, a); png(av[1], b.i.name, "n", n, nn); png(av[1], b.i.name, "m", n, m); printf("%s %d\n", b.i.name, n); free(a); free(nn); free(m); free(c); free(w); free(al); }
  return 0;
}
