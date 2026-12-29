// maps: turns a mesh modelled in Bloodshot (.lwm, see models/kit.blood) into game-ready sprite maps, seen from straight above.
//   gcc -O3 -march=native -fopenmp -o maps maps.c -lm -lz      (tools/maps/build.sh does it)
//   maps in.lwm outdir [--lit preview.png] [--size n]
// Writes <name>_a.png (albedo, straight alpha, padded edges), <name>_n.png (x right, y up, z to the viewer), <name>_m.png (R roughness, G AO, B metal, A emission).
// The geometry gives outline, height and normals (4x4 samples per pixel). Occlusion is ray marched over the height field. Brushing, scratches, wear on proud
// edges, tarnish in recesses, enamel crackle and engraving are added here, in texture space, so that they stay crisp at any size.
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <zlib.h>
typedef struct { float x, y, z; } V;
static V v3(float x, float y, float z) { V a = {x, y, z}; return a; }
static V add(V a, V b) { return v3(a.x + b.x, a.y + b.y, a.z + b.z); }
static V mul(V a, float k) { return v3(a.x * k, a.y * k, a.z * k); }
static float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static V unit(V a) { float l = sqrtf(dot(a, a)); return l > 1e-9f ? mul(a, 1 / l) : v3(0, 0, 1); }
static float cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
static float ss(float a, float b, float x) { float t = cl((x - a) / (b - a)); return t * t * (3 - 2 * t); }
static float mixf(float a, float b, float t) { return a + (b - a) * t; }
static V mixv(V a, V b, float t) { return v3(mixf(a.x, b.x, t), mixf(a.y, b.y, t), mixf(a.z, b.z, t)); }
static float lin(float c) { return c <= .04045f ? c / 12.92f : powf((c + .055f) / 1.055f, 2.4f); }
static float srgb(float c) { c = cl(c); return c <= .0031308f ? c * 12.92f : 1.055f * powf(c, 1 / 2.4f) - .055f; }
static V rgb(uint32_t h) { return v3(lin(((h >> 16) & 255) / 255.f), lin(((h >> 8) & 255) / 255.f), lin((h & 255) / 255.f)); }
static uint32_t hs(int x, int y, int s) { uint32_t h = (uint32_t)x * 374761393u + (uint32_t)y * 668265263u + (uint32_t)s * 2147483647u; h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); }
static float h01(int x, int y, int s) { return (hs(x, y, s) & 0xffffff) / 16777216.f; }
static float vn(float x, float y, int s) { int i = (int)floorf(x), j = (int)floorf(y); float u = x - i, w = y - j; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w); return mixf(mixf(h01(i, j, s), h01(i + 1, j, s), u), mixf(h01(i, j + 1, s), h01(i + 1, j + 1, s), u), w); }
static float fbm(float x, float y, int s, int o) { float a = .5f, t = 0, n = 0; for (int i = 0; i < o; i++) { t += a * vn(x, y, s + i * 17); n += a; a *= .5f; x = x * 2.03f + 7.1f; y = y * 2.03f + 3.7f; } return t / n; }
// nearest and second nearest cell point: cracks run where they are equal
static float crackle(float x, float y, int s) { int i = (int)floorf(x), j = (int)floorf(y); float a = 9, b = 9; for (int q = -1; q < 2; q++) for (int p = -1; p < 2; p++) { float dx = i + p + h01(i + p, j + q, s) - x, dy = j + q + h01(i + p, j + q, s + 5) - y, d = sqrtf(dx * dx + dy * dy); if (d < a) { b = a; a = d; } else if (d < b) b = d; } return b - a; }

enum { NONE, CIRC, LINE, SUN, PERL, CYL, GUIL };
// engine turning: n waves round the circle that swing k times on their way out
static float guil(float x, float y, float n, float k, float half) { float r = sqrtf(x * x + y * y) / half, a = atan2f(y, x); return .5f + .5f * sinf(a * n + 1.5f * sinf(r * k)) * ss(0, .12f, r * 60 / n); }
typedef struct { const char *name; uint32_t col; float rough, metal, emit; int brush; float bamt, tarnish, wear, crack, grain; } Mat;
static const Mat MATS[] = {
  //                 colour    rough metal emit  brush bamt  tarn wear crack grain
  {"brass",         0xE2BA6E, .30, 1, 0,        CIRC, .55, .75, .8, 0, .10},   // brushed faces
  {"brass_line",    0xE2BA6E, .31, 1, 0,        LINE, .60, .75, .8, 0, .10},
  {"brass_sun",     0xE5BE74, .27, 1, 0,        SUN,  .60, .60, .8, 0, .08},   // sunburst
  {"brass_perl",    0xDFB86E, .28, 1, 0,        PERL, .80, .70, .7, 0, .08},   // perlage: overlapping turned spots
  {"brass_polish",  0xF0CC84, .13, 1, 0,        NONE, .00, .35, .5, 0, .04},   // chamfers and turned mouldings
  {"brass_dark",    0x7A5A30, .46, 1, 0,        NONE, .00, .90, .6, 0, .35},   // sunk, aged, matted
  {"gold",          0xF2CD84, .14, 1, 0,        NONE, .00, .20, .4, 0, .05},
  {"gold_line",     0xEEC77C, .24, 1, 0,        LINE, .50, .20, .4, 0, .05},
  {"steel",         0xB9BCC4, .20, 1, 0,        CIRC, .40, .35, .5, 0, .06},
  {"steel_line",    0xB9BCC4, .24, 1, 0,        LINE, .60, .35, .5, 0, .06},
  {"blued",         0x2A469C, .17, 1, 0,        CIRC, .30, .15, .9, 0, .04},   // heat-blued steel
  {"blued_line",    0x2A469C, .19, 1, 0,        LINE, .35, .15, .9, 0, .04},
  {"copper",        0xD58A66, .26, 1, 0,        CIRC, .45, .80, .8, 0, .10},
  {"enamel_blue",   0x123A8C, .11, 0, 0,        NONE, .00, .15, .0, .5, .03},
  {"enamel_night",  0x0A1C4E, .10, 0, 0,        NONE, .00, .15, .0, .5, .03},
  {"enamel_cream",  0xEFE3C6, .13, 0, 0,        NONE, .00, .35, .0, .8, .03},
  {"enamel_red",    0xA23A26, .14, 0, 0,        NONE, .00, .30, .0, .5, .04},
  {"enamel_green",  0x2F6B48, .14, 0, 0,        NONE, .00, .30, .0, .5, .05},
  {"enamel_teal",   0x1C6C78, .12, 0, 0,        NONE, .00, .25, .0, .5, .04},
  {"enamel_white",  0xF6F1E4, .15, 0, 0,        NONE, .00, .30, .0, .4, .03},
  {"ruby",          0xA80C34, .05, 0, .10,      NONE, .00, .00, .0, 0, .00},   // jewel bearings
  {"window",        0xFFC46A, .10, 0, 1,        NONE, .00, .00, .0, 0, .00},
  {"ember",         0xFF7A30, .35, 0, .8,       NONE, .00, .00, .0, 0, .30},
  {"black",         0x0B0A0C, .28, 0, 0,        NONE, .00, .10, .0, 0, .15},
  {"stone",         0x8A8578, .70, 0, 0,        NONE, .00, .70, .3, 0, .70},
  {"leather",       0x5A2C1C, .52, 0, 0,        NONE, .00, .40, .3, 0, .60},
  {"wood",          0x6B3F22, .42, 0, 0,        LINE, .90, .40, .3, 0, .20},
  {"paper",         0xE9DDBF, .80, 0, 0,        NONE, .00, .40, .0, 0, .40},
  {"felt",          0x23513A, .93, 0, 0,        NONE, .00, .20, .0, 0, 1.0},
  {"soot",          0x16120F, .80, 0, 0,        NONE, .00, .20, .0, 0, .50},
  {0}};
enum { NM = 64 };
typedef struct { int mat, brush; float bx, by; uint32_t dye; } Tri;   // what a triangle is made of
static uint8_t *file; static size_t at_;
static uint32_t u32(void) { uint32_t a; memcpy(&a, file + at_, 4); at_ += 4; return a; }
static float f32(void) { float a; memcpy(&a, file + at_, 4); at_ += 4; return a; }
static void str(char *o) { uint32_t n = u32(); memcpy(o, file + at_, n); o[n] = 0; at_ += n; }

static void png(const char *path, const uint8_t *px, int w, int h, int ch) {
  FILE *f = fopen(path, "wb"); if (!f) { perror(path); exit(1); }
  size_t rb = (size_t)w * ch; uint8_t *raw = malloc((rb + 1) * h);
  for (int y = 0; y < h; y++) { uint8_t *o = raw + (rb + 1) * y; const uint8_t *r = px + rb * y, *u = y ? r - rb : 0; long best = -1; uint8_t tmp[5][16384 * 4];
    for (int k = 0; k < 5; k++) { long sum = 0; for (size_t i = 0; i < rb; i++) { int a = i >= (size_t)ch ? r[i - ch] : 0, b = u ? u[i] : 0, c = u && i >= (size_t)ch ? u[i - ch] : 0, p = a + b - c, pa = abs(p - a), pb = abs(p - b), pc = abs(p - c); int pr = k == 0 ? 0 : k == 1 ? a : k == 2 ? b : k == 3 ? (a + b) / 2 : pa <= pb && pa <= pc ? a : pb <= pc ? b : c; tmp[k][i] = r[i] - pr; sum += abs((int8_t)tmp[k][i]); } if (best < 0 || sum < best) { best = sum; o[0] = k; memcpy(o + 1, tmp[k], rb); } } }
  uLongf n = compressBound((rb + 1) * h); uint8_t *z = malloc(n + 12); compress2(z, &n, raw, (rb + 1) * h, 7);
  uint8_t hd[8] = {137, 80, 78, 71, 13, 10, 26, 10}; fwrite(hd, 1, 8, f);
#define BE(p, v) (p)[0] = (v) >> 24, (p)[1] = (v) >> 16, (p)[2] = (v) >> 8, (p)[3] = (v)
  uint8_t c[25]; BE(c, 13); memcpy(c + 4, "IHDR", 4); BE(c + 8, w); BE(c + 12, h); c[16] = 8; c[17] = ch == 4 ? 6 : 2; c[18] = c[19] = c[20] = 0; uint32_t q = crc32(0, c + 4, 17); BE(c + 21, q); fwrite(c, 1, 25, f);
  uint8_t l[8]; BE(l, (uint32_t)n); memcpy(l + 4, "IDAT", 4); fwrite(l, 1, 8, f); fwrite(z, 1, n, f); q = crc32(crc32(0, l + 4, 4), z, n); BE(l, q); fwrite(l, 1, 4, f);
  uint8_t e[12] = {0, 0, 0, 0, 'I', 'E', 'N', 'D', 0xae, 0x42, 0x60, 0x82}; fwrite(e, 1, 12, f); fclose(f); free(raw); free(z);
}
static void blur(float *a, int n, float s) { // gaussian, separable
  int r = (int)ceilf(s * 2.6f); if (r < 1) return; float *k = malloc((2 * r + 1) * 4), t = 0; for (int i = -r; i <= r; i++) t += k[i + r] = expf(-i * i / (2 * s * s)); for (int i = 0; i <= 2 * r; i++) k[i] /= t;
  float *b = malloc((size_t)n * n * 4);
#pragma omp parallel for
  for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float q = 0; for (int i = -r; i <= r; i++) { int p = x + i; p = p < 0 ? 0 : p >= n ? n - 1 : p; q += a[y * n + p] * k[i + r]; } b[y * n + x] = q; }
#pragma omp parallel for
  for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float q = 0; for (int i = -r; i <= r; i++) { int p = y + i; p = p < 0 ? 0 : p >= n ? n - 1 : p; q += b[p * n + x] * k[i + r]; } a[y * n + x] = q; }
  free(b); free(k);
}
// a small photographer's studio, for the previews only: big soft window top left, strip light right, warm bench below
static V studio(V d, float r) { float w = .02f + r * .5f; V c = mixv(v3(.05, .045, .05), v3(.30, .32, .38), ss(-.6f, 1, d.y * .6f + d.z * .5f)); float a = ss(.35f + w, .35f - w, fabsf(d.x + .52f)) * ss(.30f + w, .30f - w, fabsf(d.y - .42f)), b = ss(.07f + w, .07f - w, fabsf(d.x - .62f)) * ss(.6f + w, .6f - w, fabsf(d.y)); float e = 1 / (1 + r * 3); c = add(c, mul(v3(2.6, 2.4, 2.1), a * e)); c = add(c, mul(v3(1.0, 1.2, 1.6), b * e)); return add(c, mul(v3(.30, .17, .08), ss(0, -.9f, d.y))); }

int main(int ac, char **av) {
  if (ac < 3) { fprintf(stderr, "maps in.lwm outdir [--lit preview.png] [--size n]\n"); return 1; }
  const char *lit = 0; int force = 0; for (int i = 3; i + 1 < ac; i++) { if (!strcmp(av[i], "--lit")) lit = av[i + 1]; if (!strcmp(av[i], "--size")) force = atoi(av[i + 1]); }
  FILE *f = fopen(av[1], "rb"); if (!f) { perror(av[1]); return 1; } fseek(f, 0, 2); long len = ftell(f); rewind(f); file = malloc(len); if (fread(file, 1, len, f) != (size_t)len) return 1; fclose(f);
  char name[64], node[128], mname[64], tag[16]; str(tag); if (strcmp(tag, "LWM1")) { fprintf(stderr, "not an .lwm\n"); return 1; } str(name);
  int N = u32(); if (force) N = force; float half = f32(); int parts = u32();
  const int S = 4, W = N * S; size_t A = (size_t)N * N, B = (size_t)W * W; int seed = 0; for (char *c = name; *c; c++) seed = seed * 31 + *c;
  float *z = malloc(B * 4), *nx = calloc(B, 4), *ny = calloc(B, 4), *nz = calloc(B, 4); int *id = malloc(B * 4); for (size_t i = 0; i < B; i++) z[i] = -1e9f, id[i] = -1;
  float *cut = calloc(B, 4); int *wax = calloc(B, 4); static Tri tr[4096]; int nt = 0; float px = 2 * half / N; long tris = 0;
  for (int pass = 0; pass < 1; pass++) for (int k = 0; k < parts; k++) { // engraving parts must come after the solids they cut into
    str(node); str(mname); int nv = u32(); V *p = malloc(nv * sizeof(V)), *n = malloc(nv * sizeof(V)); uint32_t *dy = malloc(nv * 4);
    for (int i = 0; i < nv; i++) { p[i] = v3(0, 0, 0); p[i].x = f32(); p[i].y = f32(); p[i].z = f32(); n[i].x = f32(); n[i].y = f32(); n[i].z = f32(); dy[i] = u32(); }
    int ni = u32(); uint32_t *ix = (uint32_t *)malloc(ni * 4); for (int i = 0; i < ni; i++) ix[i] = u32(); tris += ni / 3;
    int eng = !strncmp(mname, "engrave", 7), waxc = eng ? (!strcmp(mname, "engrave_blue") ? 0x14307A : !strcmp(mname, "engrave_gold") ? 0xE6BC6A : !strcmp(mname, "engrave_red") ? 0x8A2418 : !strcmp(mname, "engrave") ? 0x4A3418 : 0x12100F) : 0;
    Tri t = {0, 0, 0, 0, 0}; if (!eng) { int m = -1; for (int i = 0; MATS[i].name; i++) if (!strcmp(MATS[i].name, mname)) m = i; if (m < 0) { fprintf(stderr, "%s: no material %s\n", name, mname); m = 0; } t.mat = m; t.brush = MATS[m].brush; char *q = strchr(node, ':'); if (q) sscanf(q + 1, "%f,%f", &t.bx, &t.by); if (!strncmp(node, "lin", 3)) t.brush = LINE; if (!strncmp(node, "circ", 4)) t.brush = CIRC; if (!strncmp(node, "sun", 3)) t.brush = SUN; if (!strncmp(node, "cyl", 3)) t.brush = CYL; if (!strncmp(node, "guil", 4)) t.brush = GUIL; if (!strncmp(node, "flat", 4)) t.brush = NONE; }
    int tid = nt; if (nt < 4095) tr[nt++] = t; (void)NM;
    for (int i = 0; i + 2 < ni; i += 3) { V a = p[ix[i]], b = p[ix[i + 1]], c = p[ix[i + 2]]; float x0 = (a.x + half) / px * S, y0 = (half - a.y) / px * S, x1 = (b.x + half) / px * S, y1 = (half - b.y) / px * S, x2 = (c.x + half) / px * S, y2 = (half - c.y) / px * S;
      double ar = (double)(x1 - x0) * (y2 - y0) - (double)(x2 - x0) * (y1 - y0); if (fabs(ar) < 1e-9) continue;
      int lx = fmaxf(0, floorf(fminf(x0, fminf(x1, x2)))), hx = fminf(W - 1, ceilf(fmaxf(x0, fmaxf(x1, x2)))), ly = fmaxf(0, floorf(fminf(y0, fminf(y1, y2)))), hy = fminf(W - 1, ceilf(fmaxf(y0, fmaxf(y1, y2))));
      V na = n[ix[i]], nb = n[ix[i + 1]], nc = n[ix[i + 2]]; uint32_t d = dy[ix[i]];
      for (int y = ly; y <= hy; y++) for (int x = lx; x <= hx; x++) { double qx = x + .5, qy = y + .5; float w1 = ((qx - x0) * (y2 - y0) - (x2 - x0) * (qy - y0)) / ar, w2 = ((x1 - x0) * (qy - y0) - (qx - x0) * (y1 - y0)) / ar, w0 = 1 - w1 - w2; if (w0 < 0 || w1 < 0 || w2 < 0) continue;
        float zz = w0 * a.z + w1 * b.z + w2 * c.z; size_t j = (size_t)y * W + x;
        if (eng) { if (zz > z[j] - half * .002f && z[j] > -1e8f && zz < z[j] + half * .05f) cut[j] = 1, wax[j] = waxc; continue; }
        if (zz > z[j]) { z[j] = zz; V m = add(add(mul(na, w0), mul(nb, w1)), mul(nc, w2)); if (m.z < 0) m = mul(m, -1); nx[j] = m.x; ny[j] = m.y; nz[j] = m.z; id[j] = tid; nt < 4096 ? (void)0 : (void)0; if (d >> 24) { /* dyed corner colour */ } } } }
    // per part dye: the first corner's colour paints the part
    if (nv && (dy[0] >> 24)) tr[tid].dye = dy[0];
    free(p); free(n); free(dy); free(ix); }
  float *al = calloc(A, 4), *hz = calloc(A, 4), *ax = calloc(A, 4), *ay = calloc(A, 4), *az = calloc(A, 4), *ro = calloc(A, 4), *me = calloc(A, 4), *em = calloc(A, 4), *cu = calloc(A, 4), *met = calloc(A, 4); V *co = calloc(A, sizeof(V)), *wx = calloc(A, sizeof(V)); int *own = malloc(A * 4);
  float zlo = 1e9; for (size_t i = 0; i < B; i++) if (z[i] > -1e8f && z[i] < zlo) zlo = z[i];
#pragma omp parallel for
  for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { size_t o = (size_t)y * N + x; int hit = 0, cnt = 0, bestn = 0, best = -1; float zt = 0, cw = 0; V c = v3(0, 0, 0), nn = c, w = c; float r = 0, m = 0, e = 0;
    for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { size_t q = (size_t)(y * S + j) * W + x * S + i; if (id[q] < 0) continue; Tri *t = tr + id[q]; const Mat *k = MATS + t->mat; V b = rgb(k->col); if (t->dye >> 24) b = mixv(b, rgb(t->dye & 0xffffff), (t->dye >> 24) / 255.f); c = add(c, b); nn = add(nn, unit(v3(nx[q], ny[q], nz[q]))); r += k->rough; m += k->metal; e += k->emit; zt += z[q]; hit++; if (cut[q] > 0) { cw += 1; w = add(w, rgb(wax[q])); } if (id[q] == best) cnt++; else if (!bestn || cnt < 0) { best = id[q]; cnt = 1; bestn = 1; } }
    own[o] = best; if (!hit) { hz[o] = zlo - half; az[o] = 1; continue; } float k = 1.f / hit; al[o] = hit / (float)(S * S); co[o] = mul(c, k); nn = unit(nn); ax[o] = nn.x; ay[o] = nn.y; az[o] = nn.z; ro[o] = r * k; me[o] = met[o] = m * k; em[o] = e * k; hz[o] = zt * k; cu[o] = cw * k; if (cw > 0) wx[o] = mul(w, 1 / cw); }
  free(z); free(nx); free(ny); free(nz); free(cut); free(wax); free(id);
  // engraving: the groove is the cut shape, softened, so narrow lines are V grooves and wide ones have a floor
  float *gr = malloc(A * 4); memcpy(gr, cu, A * 4); blur(gr, N, .9f * N / 1024 + .35f);
  // colour bleeds a pixel or two outwards from the edge of wax: spread wax colour
  for (int it = 0; it < 2; it++) { V *b = malloc(A * sizeof(V)); memcpy(b, wx, A * sizeof(V)); for (int y = 1; y < N - 1; y++) for (int x = 1; x < N - 1; x++) { size_t o = y * N + x; if (wx[o].x + wx[o].y + wx[o].z > 0) continue; V s = v3(0, 0, 0); int c = 0; for (int j = -1; j < 2; j++) for (int i = -1; i < 2; i++) { V q = wx[o + j * N + i]; if (q.x + q.y + q.z > 0) s = add(s, q), c++; } if (c) b[o] = mul(s, 1.f / c); } memcpy(wx, b, A * sizeof(V)); free(b); }
  // occlusion: 20 directions, steps that grow, how high the horizon stands
  float *ao = malloc(A * 4); float reach = .11f * N;
#pragma omp parallel for schedule(dynamic, 16)
  for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { size_t o = (size_t)y * N + x; if (al[o] <= 0) { ao[o] = 1; continue; } float s = 0, j0 = h01(x, y, 91) * .3f; for (int d = 0; d < 20; d++) { float a = (d + j0) * .31415927f, cx = cosf(a), cy = sinf(a), hor = 0; float slope = (ax[o] * cx - ay[o] * cy) / fmaxf(.2f, az[o]); for (float t = 1.3f; t < reach; t = t * 1.32f + .4f) { int p = (int)(x + cx * t + .5f), q = (int)(y + cy * t + .5f); if (p < 0 || q < 0 || p >= N || q >= N) break; float dz = (hz[q * N + p] - hz[o]) / px, tn = dz / t; float fall = 1 - t / reach; if (tn > 0) { float sn = tn / sqrtf(1 + tn * tn) * (.35f + .65f * fall); if (sn > hor) hor = sn; } } (void)slope; s += 1 - hor * hor; } ao[o] = s / 20; }
  blur(ao, N, .8f);
  // proud and sunk: the difference between the height here and round about, at two sizes, clipped to the object
  float *c1 = malloc(A * 4), *wt = malloc(A * 4), *cv = calloc(A, 4);
  for (int k = 0; k < 2; k++) { float s = (k ? 5.f : 1.8f) * N / 1024 + .3f; for (size_t i = 0; i < A; i++) { wt[i] = al[i] > .5f; c1[i] = wt[i] * hz[i]; } blur(c1, N, s); blur(wt, N, s); for (size_t i = 0; i < A; i++) if (al[i] > .5f) { float d = (hz[i] - c1[i] / fmaxf(wt[i], .05f)) / px / s; cv[i] += d * (k ? .6f : .8f); } }
  // edges also wear where there is nothing beside them
  memcpy(wt, al, A * 4); blur(wt, N, 2.2f * N / 1024 + .4f);
  // scratches: hairlines at every angle, most of them faint
  float *sc = calloc(A, 4); int cnt = N * N / 5200; for (int i = 0; i < cnt; i++) { float x = h01(i, 1, seed) * N, y = h01(i, 2, seed) * N, a = h01(i, 3, seed) * 6.2832f, l = (.01f + .09f * powf(h01(i, 4, seed), 3)) * N, d = .12f + .6f * powf(h01(i, 5, seed), 4), be = (h01(i, 6, seed) - .5f) * .012f; for (float t = 0; t < l; t += .5f) { a += be * .5f; x += cosf(a) * .5f; y += sinf(a) * .5f; int p = (int)x, q = (int)y; if (p < 1 || q < 1 || p >= N - 2 || q >= N - 2) break; float fx = x - p, fy = y - q, e = d * ss(0, .2f, t / l) * ss(1, .7f, t / l) * .5f; sc[q * N + p] += e * (1 - fx) * (1 - fy); sc[q * N + p + 1] += e * fx * (1 - fy); sc[(q + 1) * N + p] += e * (1 - fx) * fy; sc[(q + 1) * N + p + 1] += e * fx * fy; } }
  uint8_t *oa = malloc(A * 4), *on = malloc(A * 3), *om = malloc(A * 4); V *alb = malloc(A * sizeof(V)); float K = 1024.f / N; if (K > 2.2f) K = 2.2f;
#pragma omp parallel for schedule(dynamic, 16)
  for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { size_t o = (size_t)y * N + x; if (al[o] <= 0) { alb[o] = v3(0, 0, 0); continue; }
    Tri *t = tr + own[o]; const Mat *k = MATS + t->mat; float X = x * K, Y = y * K, wx_ = (x + .5f) * px - half, wy = half - (y + .5f) * px, sx = 0, sy = 0; V c = co[o]; float r = ro[o], up = ss(.75f, .98f, az[o]);   // brushing lies on the faces, not on polished slopes
    if (t->brush == CYL) up = 1;
    float shade = 0; if (t->brush == GUIL) { float e = px, h = guil(wx_, wy, t->bx, t->by, half), hx = guil(wx_ + e, wy, t->bx, t->by, half), hy = guil(wx_, wy + e, t->bx, t->by, half), am = me[o] > .5f ? 1.1f : .30f; sx -= (hx - h) * am; sy -= (hy - h) * am; c = mul(c, me[o] > .5f ? .90f + .16f * h : .62f + .75f * h); }
    if (t->brush && t->brush != GUIL && k->bamt > 0) { float ux, uy, a, b; // u along the stroke
      if (t->brush == CIRC || t->brush == SUN || t->brush == PERL) { float dx = wx_ - t->bx, dy = wy - t->by; if (t->brush == PERL) { float g = half * .115f, gx = floorf(wx_ / g + .5f), gy = floorf(wy / g + .5f); int bi = 0; for (int q = 1; q >= -1; q--) for (int p = 1; p >= -1; p--) { float ex = wx_ - (gx + p) * g, ey = wy - (gy + q) * g; if (!bi && ex * ex + ey * ey < g * g * .52f) dx = ex, dy = ey, bi = 1; } } float R = sqrtf(dx * dx + dy * dy) + 1e-6f, th = atan2f(dy, dx); float pr = R / px * K; if (t->brush == SUN) { ux = dx / R; uy = dy / R; a = R / half * 6; b = th * 160; } else { ux = -dy / R; uy = dx / R; a = th * 5; b = pr * .55f; } }
      else { float an = t->bx * .0174533f; ux = cosf(an); uy = sinf(an); a = (wx_ * ux + wy * uy) / half * 5; b = (-wx_ * uy + wy * ux) / px * K * .55f; }
      // a slope across the stroke, from streaks of three widths, and the matching shade
      float s1 = vn(a, b, seed + 1) - .5f, s2 = vn(a * 1.7f + 9, b * .43f, seed + 2) - .5f, s3 = vn(a * .6f + 4, b * .13f, seed + 3) - .5f; float q = (s1 * .9f + s2 * .8f + s3 * .5f) * k->bamt * up; sx += -uy * q * .34f; sy += ux * q * .34f; shade = (s2 + s3) * k->bamt * up; r += .07f * k->bamt * up + shade * .10f; c = mul(c, 1 + shade * .10f); }
    float g1 = fbm(X * .012f, Y * .012f, seed + 20, 4), g2 = fbm(X * .05f, Y * .05f, seed + 30, 3); if (k->grain > 0) { float e = .6f, h0 = vn(X * .45f, Y * .45f, seed + 40), hx = vn((X + e) * .45f, Y * .45f, seed + 40), hy = vn(X * .45f, (Y + e) * .45f, seed + 40); sx -= (hx - h0) * k->grain * .35f; sy += (hy - h0) * k->grain * .35f; c = mul(c, 1 + (h0 - .5f) * k->grain * .25f); r += (h0 - .5f) * k->grain * .15f; }
    // broad unevenness no hand can polish away
    sx += (vn(X * .021f, Y * .021f, seed + 50) - .5f) * .035f; sy += (vn(X * .021f + 40, Y * .021f, seed + 50) - .5f) * .035f;
    r += (g1 - .5f) * .16f * (k->emit > 0 ? 0 : 1);   // smudges
    float metal = me[o], rec = cl((1 - ao[o]) * 1.5f) * .8f + cl(-cv[o] * 1.1f) * .7f, proud = cl(cv[o] * 1.0f) * .8f + cl((1 - wt[o]) * 1.6f) * .7f;
    float ta = k->tarnish * cl(rec * 1.15f * (.5f + g2) + ss(.56f, .86f, g1) * .35f); if (metal > .5f) { V old = strstr(k->name, "blued") ? v3(.03f, .03f, .06f) : strstr(k->name, "steel") ? v3(.16f, .14f, .12f) : v3(.17f, .085f, .030f); c = mixv(c, old, ta * .72f); r += ta * .26f; metal = mixf(metal, .82f, ta); } else { c = mul(c, 1 - ta * .45f); r += ta * .18f; }
    float we = k->wear * cl(proud * (.45f + 1.0f * g2)) * (1 - ta); if (metal > .5f) { V nw = strstr(k->name, "blued") ? v3(.32f, .36f, .50f) : mul(c, 1.28f); c = mixv(c, nw, we * .75f); r = mixf(r, .12f, we * .7f); }
    if (metal > .4f) { float q = cl(sc[o]) * (1 - ta * .6f); r += q * .20f; c = mul(c, 1 + q * .10f); if (x > 0 && y > 0 && x < N - 1 && y < N - 1) { sx += (sc[o + 1] - sc[o - 1]) * -.10f; sy += (sc[o - N] - sc[o + N]) * -.10f; } }
    if (k->crack > 0) { float cs = crackle(X * .021f + g2 * .6f, Y * .021f, seed + 60), ln = ss(.045f, .0f, cs) * ss(.35f, .62f, g1 + .12f) * k->crack; c = mixv(c, mul(c, .55f), ln * .55f); r += ln * .25f; float dep = vn(X * .03f, Y * .03f, seed + 70); c = mul(c, .90f + .2f * dep); }
    // engraving
    if (gr[o] > .002f) { float e = ss(.05f, .75f, gr[o]); if (x > 0 && y > 0 && x < N - 1 && y < N - 1) { float dx = (gr[o + 1] - gr[o - 1]) * .5f, dy = (gr[o - N] - gr[o + N]) * .5f; sx += dx * -2.1f; sy += dy * -2.1f; } V w = wx[o]; float mw = w.x > .5f ? 1 : 0; c = mixv(c, w, e * .93f); r = mixf(r, mw > 0 ? .25f : .52f, e); metal = mixf(metal, mw, e * .95f); }
    // slopes: height up along +x gives a normal leaning to -x. sx, sy above are already the lean of the normal
    V n = unit(v3(ax[o] / fmaxf(.12f, az[o]) + sx * 1.0f, ay[o] / fmaxf(.12f, az[o]) + sy, 1)); if (gr[o] > .002f) { }
    ax[o] = n.x; ay[o] = n.y; az[o] = n.z; alb[o] = v3(cl(c.x), cl(c.y), cl(c.z)); ro[o] = r < .045f ? .045f : r > 1 ? 1 : r; me[o] = cl(metal); ao[o] = cl(ao[o] * (1 - .35f * ss(.1f, .8f, gr[o]))); }
  if (!strcmp(name, "rim_segment")) { int w = N / 7; for (int y = 0; y < N; y++) for (int x = 0; x < w; x++) { float t = .5f * (1 - x / (float)w); size_t a = (size_t)y * N + x, b = (size_t)y * N + N - 1 - x; (void)0; V ca = alb[a], cb = alb[b], na = v3(ax[a], ay[a], az[a]), nb = v3(ax[b], ay[b], az[b]); float ra = ro[a], rb = ro[b], t2 = t * t * 2; alb[a] = mixv(ca, cb, t2); alb[b] = mixv(cb, ca, t2); if (x < 2) { V m = unit(add(na, nb)); m.x = 0; ax[a] = ax[b] = m.x; ay[a] = ay[b] = m.y; az[a] = az[b] = m.z; } ro[a] = mixf(ra, rb, t2); ro[b] = mixf(rb, ra, t2); } }
  // pad: colours, normals and masks run on past the edge so that mips never pick up black
  float *fill = malloc(A * 4); for (size_t i = 0; i < A; i++) fill[i] = al[i] > .02f; V *nm = malloc(A * sizeof(V)), *mm = malloc(A * sizeof(V)); for (size_t i = 0; i < A; i++) { nm[i] = v3(ax[i], ay[i], az[i]); mm[i] = v3(ro[i], ao[i], me[i]); }
  int st = 1; for (int it = 0; it < 10; it++) { V *a2 = malloc(A * sizeof(V)), *n2 = malloc(A * sizeof(V)), *m2 = malloc(A * sizeof(V)); float *f2 = malloc(A * 4); memcpy(a2, alb, A * sizeof(V)); memcpy(n2, nm, A * sizeof(V)); memcpy(m2, mm, A * sizeof(V)); memcpy(f2, fill, A * 4); if (it > 5) st = 1 << (it - 4);
#pragma omp parallel for
    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { size_t o = (size_t)y * N + x; if (fill[o] > 0) continue; V a = v3(0, 0, 0), n = a, m = a; int c = 0; for (int j = -1; j < 2; j++) for (int i = -1; i < 2; i++) { int p = x + i * st, q = y + j * st; if (p < 0 || q < 0 || p >= N || q >= N) continue; size_t w = (size_t)q * N + p; if (fill[w] > 0) a = add(a, alb[w]), n = add(n, nm[w]), m = add(m, mm[w]), c++; } if (c) a2[o] = mul(a, 1.f / c), n2[o] = unit(n), m2[o] = mul(m, 1.f / c), f2[o] = 1; }
    memcpy(alb, a2, A * sizeof(V)); memcpy(nm, n2, A * sizeof(V)); memcpy(mm, m2, A * sizeof(V)); memcpy(fill, f2, A * 4); free(a2); free(n2); free(m2); free(f2); }
  for (size_t i = 0; i < A; i++) { if (!(fill[i] > 0)) alb[i] = v3(.3f, .2f, .08f), nm[i] = v3(0, 0, 1), mm[i] = v3(.5f, 1, 0); float dth = (hs(i % N, i / N, 77) & 255) / 255.f - .5f; float q[4] = {srgb(alb[i].x), srgb(alb[i].y), srgb(alb[i].z), al[i]}; for (int j = 0; j < 4; j++) oa[i * 4 + j] = cl(q[j]) * 255 + .5f + (j < 3 ? dth * .6f : 0); on[i * 3] = cl(nm[i].x * .5f + .5f) * 255 + .5f; on[i * 3 + 1] = cl(nm[i].y * .5f + .5f) * 255 + .5f; on[i * 3 + 2] = cl(nm[i].z * .5f + .5f) * 255 + .5f; om[i * 4] = cl(mm[i].x) * 255 + .5f; om[i * 4 + 1] = cl(mm[i].y) * 255 + .5f; om[i * 4 + 2] = cl(mm[i].z) * 255 + .5f; om[i * 4 + 3] = cl(em[i]) * al[i] * 255 + .5f; }
  char path[4096]; snprintf(path, 4096, "%s/%s_a.png", av[2], name); png(path, oa, N, N, 4); snprintf(path, 4096, "%s/%s_n.png", av[2], name); png(path, on, N, N, 3); snprintf(path, 4096, "%s/%s_m.png", av[2], name); png(path, om, N, N, 4);
  printf("{\"name\":\"%s\",\"size\":%d,\"half\":%.4f,\"triangles\":%ld}\n", name, N, half, tris);
  if (lit) { // the maps put back together under a lamp at the left, at the right, and in the studio: reads only what was written, so a wrong sign shows
    uint8_t *p = malloc(A * 9); float L[3][3] = {{-1.3f, .35f, .55f}, {1.3f, .35f, .55f}, {-.5f, 1.1f, 1.0f}};
#pragma omp parallel for
    for (int y = 0; y < N; y++) for (int k = 0; k < 3; k++) for (int x = 0; x < N; x++) { size_t o = (size_t)y * N + x; V n = unit(v3(on[o * 3] / 127.5f - 1, on[o * 3 + 1] / 127.5f - 1, on[o * 3 + 2] / 127.5f - 1)), a = v3(lin(oa[o * 4] / 255.f), lin(oa[o * 4 + 1] / 255.f), lin(oa[o * 4 + 2] / 255.f)); float r = om[o * 4] / 255.f, occ = om[o * 4 + 1] / 255.f, m = om[o * 4 + 2] / 255.f, e = om[o * 4 + 3] / 255.f, cov = oa[o * 4 + 3] / 255.f; float X = 2 * (x + .5f) / N - 1, Y = 1 - 2 * (y + .5f) / N; V l = v3(L[k][0] - X, L[k][1] - Y, L[k][2]); float d2 = dot(l, l); l = unit(l); V v = unit(v3(-X * .12f, .28f - Y * .12f, 1)), h = unit(add(l, v)); float nl = cl(dot(n, l)), nh = cl(dot(n, h)), nv = fmaxf(.05f, dot(n, v)), vh = cl(dot(v, h)), al2 = r * r * r * r, dd = nh * nh * (al2 - 1) + 1, D = al2 / (3.14159f * dd * dd), G = .5f / (nl * sqrtf(nv * nv * (1 - al2) + al2) + nv * sqrtf(nl * nl * (1 - al2) + al2) + 1e-4f), F = powf(1 - vh, 5); V f0 = mixv(v3(.05f, .05f, .05f), a, m), fr = add(f0, mul(v3(1 - f0.x, 1 - f0.y, 1 - f0.z), F)); float I = 5.5f / (1 + d2 * 1.2f) * nl * (k == 2 ? .5f : 1);
        V c = mul(v3(fr.x * 1.0f, fr.y * .93f, fr.z * .8f), fminf(D * G, 40) * I); c = add(c, mul(a, (1 - m) * I * .32f + .10f * (1 - m) * occ)); V R = add(mul(n, 2 * dot(n, v)), mul(v, -1)), en = studio(R, r); float fe = powf(1 - nv, 5) * (1 - r); V fv = add(f0, mul(v3(1 - f0.x, 1 - f0.y, 1 - f0.z), fe)); c = add(c, mul(v3(en.x * fv.x, en.y * fv.y, en.z * fv.z), occ * (k == 2 ? .95f : .22f))); c = add(c, mul(a, e * 2.2f)); V bg = v3(.012f, .013f, .02f); c = mixv(bg, c, cov); float ch[3] = {c.x, c.y, c.z}; for (int j = 0; j < 3; j++) { float q = ch[j] * .85f; q = (q * (2.51f * q + .03f)) / (q * (2.43f * q + .59f) + .14f); p[((size_t)y * N * 3 + (size_t)k * N + x) * 3 + j] = srgb(q) * 255 + .5f; } }
    png(lit, p, N * 3, N, 3); }
  return 0;
}
