#ifndef ORRERY_INCLUDED
#define ORRERY_INCLUDED
// Light, noise and materials shared by everything on the table. Look.cs sets every global here once a frame.
// Height above the table is -z. The glass is at z = GLASS_Z. The camera is on the -z side.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#define GLASS_Z 1.6
#define OCC_MAX 24
#define GLASS_MAX 8
#define RING_MAX 12
#define ARM_MAX 12

float4 _SunPos, _Sun2Pos;            // xyz position of the light, w: distance at which it has fallen to half
half4  _SunCol, _Sun2Col;            // rgb * intensity
float  _SunRad, _Sun2Rad;
float4 _Occ[OCC_MAX]; float _OccN;   // sphere shadow casters: xyz, radius
float4 _Glass[GLASS_MAX]; float _GlassN; half4 _GlassTint[GLASS_MAX]; // things that throw caustics: xyz, radius
float4 _Rings[RING_MAX]; float _RingN;   // brass rings: radius, half width, height above the glass, strength
float4 _Arms[ARM_MAX]; float _ArmN;      // arms: cos, sin, outer radius, half width
half4 _TintKey, _TintFill, _TintRim, _TintFogA, _TintFogB, _TintCloudA, _TintCloudB, _TintCloudC, _TintSky; // act palette
float4 _FogR;                        // x: radius where the table begins to fade, y: how fast, z: haze amount, w: table radius
float _T01, _T02, _T03, _T04, _T05, _T06, _T07, _T08, _T09, _T10, _T11, _T12;
float _Dark, _Aim, _GameTime, _Tier, _EnvGain, _MipBias;
TEXTURE2D(_NoiseTex); TEXTURE2D(_CausTex); TEXTURE2D(_EnvTex); TEXTURE2D(_ReflTex); TEXTURE2D(_RoomTex);
SAMPLER(sampler_trilinear_repeat); SAMPLER(sampler_trilinear_clamp); SAMPLER(sampler_linear_clamp);

// ---------- noise (01)
float Hash(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float2 Hash2(float2 p) { float3 q = frac(float3(p.xyx) * float3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
half4 Noise4(float2 p) { return lerp(half4(.5, .5, .5, .5), SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, p), _T01); }
half4 Noise4L(float2 p, float lod) { return lerp(half4(.5, .5, .5, .5), SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_trilinear_repeat, p, lod), _T01); }
// r: soft clouds, g: other soft clouds, b: cells, a: white grain. One tile of the texture is 1 unit of p.
half Fbm(float2 p) { half4 a = Noise4(p), b = Noise4(p * 2.63 + .37); return a.r * .62 + b.g * .38; }
half Fbm3(float3 p) { float2 o = float2(.317, .729); float k = p.z * 4; float i = floor(k); half a = Noise4L(p.xy + o * i, 0).r, b = Noise4L(p.xy + o * (i + 1), 0).r; return lerp(a, b, smoothstep(0, 1, k - i)); }
half TriNoise(float3 p, half3 n) { half3 w = abs(n); w *= w; w /= dot(w, 1); return Fbm(p.yz) * w.x + Fbm(p.zx + .31) * w.y + Fbm(p.xy + .67) * w.z; }

// ---------- studio (metal needs something to mirror)
half3 Env(half3 d, half rough) {
  float2 uv = float2(atan2(d.y, d.x) * 0.15915494 + .5, asin(clamp(-d.z, -.999, .999)) * 0.31830988 + .5);
  return SAMPLE_TEXTURE2D_LOD(_EnvTex, sampler_trilinear_repeat, uv, saturate(rough) * 6.0).rgb * _EnvGain;
}

// The workshop itself, sharp, for hard clear glaze: two windows and a lamp
half3 Room(half3 d, half lod) { float2 uv = float2(atan2(d.y, d.x) * 0.15915494 + .5, asin(clamp(-d.z, -.999, .999)) * 0.31830988 + .5); half3 c = SAMPLE_TEXTURE2D_LOD(_RoomTex, sampler_trilinear_repeat, uv, lod).rgb; return c * (c * 1.7 + .08) * _EnvGain; }

// ---------- soft shadows (05): how much of a ball of light is hidden behind balls
half DiscHide(float h, float r, float w) { float k = saturate((r + w - h) / (2 * min(r, w) + 1e-4)); return k * k * (3 - 2 * k) * min(1, r * r / (w * w + 1e-5)); }
half SphereShadow(float3 p, float3 l, float lr) {
  float3 d = l - p; float dist = length(d); d /= max(dist, 1e-4); half s = 1;
  for (int i = 0; i < OCC_MAX; i++) {
    if (i >= (int)_OccN) break;
    float3 oc = _Occ[i].xyz - p; float r = _Occ[i].w, t = dot(oc, d), q = dot(oc, oc);
    float3 lc = _Occ[i].xyz - l;
    if (t > 0 && t < dist && q > r * r * 1.21 && dot(lc, lc) > r * r) s *= 1 - DiscHide(sqrt(max(q - t * t, 0)), r, lr * t / dist + .02);
  }
  return s;
}
half SunShadow(float3 pos, float3 lightPos) { return lerp(1, SphereShadow(pos, lightPos, _SunRad), _T05); }

// Brass rings and arms over the glass. x: how much sky is covered (contact shade), y: how much sun, z: how much of the second sun
float3 MachineShade(float3 p) {
  float3 o = float3(1, 1, 1); float h = GLASS_Z - p.z, rho = length(p.xy); float3 q1 = _SunPos.xyz, q2 = _Sun2Pos.xyz;
  float H1 = GLASS_Z - q1.z, H2 = GLASS_Z - q2.z;
  for (int i = 0; i < RING_MAX; i++) {
    if (i >= (int)_RingN) break;
    float4 R = _Rings[i]; float z = R.z - h; if (z <= 0) continue;
    float d = abs(rho - R.x) - R.y; o.x *= 1 - R.w * .62 * smoothstep(z * 1.6 + .1, -R.y, d);
    float a = length(lerp(p.xy, q1.xy, z / (H1 - h))), w = .05 + _SunRad * z / (H1 - h); o.y *= 1 - R.w * .85 * smoothstep(w, -min(w, R.y), abs(a - R.x) - R.y);
    if (_Sun2Col.r > .001) { a = length(lerp(p.xy, q2.xy, z / (H2 - h))); o.z *= 1 - R.w * .85 * smoothstep(w, -min(w, R.y), abs(a - R.x) - R.y); }
  }
  for (int j = 0; j < ARM_MAX; j++) {
    if (j >= (int)_ArmN) break;
    float4 A = _Arms[j]; float2 l = float2(dot(p.xy, A.xy), dot(p.xy, float2(-A.y, A.x)));
    float d = max(abs(l.y) - A.w, max(l.x - A.z, -l.x)); o.x *= 1 - .55 * smoothstep(1.1, -A.w, d);
  }
  return float3(lerp(1, o.x, _T04), lerp(float2(1, 1), o.yz, _T05));
}

// ---------- caustics (08): light gathered by ice, water and the big lens, thrown outward over the glass
half CausTex(float2 p) { float t = _GameTime * .035; half a = SAMPLE_TEXTURE2D_LOD(_CausTex, sampler_trilinear_repeat, p + float2(t, t * .6), .5).r, b = SAMPLE_TEXTURE2D_LOD(_CausTex, sampler_trilinear_repeat, -p * 1.17 + float2(t * .7, -t), .5).r; return min(a, b); }
half3 CausOne(float3 p, float3 l, half3 lc) {
  half3 c = 0;
  for (int i = 0; i < GLASS_MAX; i++) {
    if (i >= (int)_GlassN) break;
    float3 C = _Glass[i].xyz; float r = _Glass[i].w; float2 ax = C.xy - l.xy; float L = max(length(ax), .01); ax /= L;
    float2 q = p.xy - C.xy; float v = dot(q, ax) / r, u = dot(q, float2(-ax.y, ax.x)) / r;
    float w = .85 + max(v, 0) * .16; float m = exp(-u * u / (w * w) * 1.6) * smoothstep(-.4, .9, v) * exp(-max(v - 1, 0) * .34);
    float shore = exp(-dot(q, q) / (r * r) * .45) * .5;
    half k = CausTex(float2(u, v * .55) * .23 + i * .37), fold = exp(-abs(abs(u) - w * .62) * 7) * .5 + exp(-u * u * 9) * .9;
    c += _GlassTint[i].rgb * (m * (k * k * 5 + fold * (.35 + k)) + shore * k * k * 3);
  }
  return c * lc;
}
half3 Caustics(float3 pos) { half3 c = CausOne(pos, _SunPos.xyz, _SunCol.rgb / (1 + dot(pos.xy - _SunPos.xy, pos.xy - _SunPos.xy) / (_SunPos.w * _SunPos.w))); return c * _T08; }

// ---------- air
half3 Fog(half3 c, float3 pos) { float f = (1 - exp(-max(0, length(pos.xy) - _FogR.x) * _FogR.y)) * _T10; return lerp(c, _TintFogB.rgb * .25, f * .75); }

// ---------- one material model for brass, enamel and ice
struct Surf {
  float3 pos;                         // world position
  half3 n, v, albedo;                 // unit normal, unit direction to the eye, colour
  half rough, metal, ao, sss, rim;    // sss: 0 none, 1 wax. rim: 0..1
  half3 sssCol, emit;
};
half Ggx(half3 N, half3 V, half3 L, half a, half nl, half nv) { half3 H = SafeNormalize(V + L); half nh = saturate(dot(N, H)); half d = nh * nh * (a * a - 1) + 1; half k = a * .5 + .02; return a * a / (d * d + 1e-5) * .25 / ((nl * (1 - k) + k) * (nv * (1 - k) + k)); }
half3 LitBy(Surf s, half3 F0, half3 diff, float3 lp, half3 lc, float reach, float lr, half sh, half nv) {
  float3 d = lp - s.pos; float d2 = dot(d, d), dist = sqrt(d2); half3 L = d / max(dist, 1e-3); half att = 1 / (1 + d2 / (reach * reach));
  half nl = dot(s.n, L), w = s.sss * .55 * _T06; half a = min(1, s.rough * s.rough + lr / max(dist, lr) * .35);
  half dl = saturate((nl + w) / ((1 + w) * (1 + w)));
  half3 H = SafeNormalize(s.v + L); half3 F = F0 + (1 - F0) * pow(1 - saturate(dot(H, s.v)), 5);
  half3 c = diff * dl + F * Ggx(s.n, s.v, L, a, saturate(nl), nv) * saturate(nl);
  // light that went in and came out again: strongest just past the edge of day, and straight through against the light
  half edge = saturate(1 - abs(nl + .12) * 2.2), thru = pow(saturate(dot(-L, normalize(s.v - s.n * .55))), 3);
  c += s.sssCol * s.sss * _T06 * (edge * .45 + thru * .9);
  return c * lc * att * sh;
}
half3 OrreryLitS(Surf s, half sh1, half sh2) {
  s.rough = max(.045, lerp(.42, s.rough, _T03)); s.ao = lerp(1, s.ao, _T04);
  half3 F0 = lerp(half3(.045, .045, .045), s.albedo, s.metal), diff = s.albedo * (1 - s.metal); half nv = saturate(dot(s.n, s.v)) + 1e-3;
  half3 c = LitBy(s, F0, diff, _SunPos.xyz, _SunCol.rgb, _SunPos.w, _SunRad, sh1 * lerp(1, s.ao, .5), nv);
  if (_Sun2Col.r + _Sun2Col.b > .001) c += LitBy(s, F0, diff, _Sun2Pos.xyz, _Sun2Col.rgb, _Sun2Pos.w, _Sun2Rad, sh2 * lerp(1, s.ao, .5), nv);
  half3 F = F0 + (max(1 - s.rough, F0) - F0) * pow(saturate(1 - nv), 5), R = reflect(-s.v, s.n);
  half so = saturate(pow(saturate(nv + s.ao), exp2(-10 * s.rough - 1)) - 1 + s.ao);
  c += Env(R, s.rough) * F * so + Env(s.n, 1) * diff * s.ao;
  half3 toSun = normalize(_SunPos.xyz - s.pos); half fr = pow(saturate(1 - nv), 3.2);
  c += _T09 * s.rim * fr * (_TintRim.rgb * (.35 + .65 * saturate(-dot(s.n, toSun) + .6)) + _SunCol.rgb * .22 * saturate(dot(s.n, toSun) + .3)) * lerp(1, s.ao, .6);
  c += s.sssCol * s.sss * _T06 * .06 * _TintFill.rgb;
  if (_Dark > .01) { half up = saturate(dot(s.n, half3(-.38, .86, -.34))); c += _Dark * lerp(half3(.5, .5, .5), s.albedo + .25, .5) * half3(.16, .30, .62) * (up * up * up * 1.5 + fr * saturate(s.n.y + .3) * .8) * s.ao; }      // a dead sun: the outline of everything, from one far cold star
  return Fog(c + s.emit, s.pos);
}
// detail finer than a pixel makes a surface rougher, instead of making it sparkle
half Calmer(half rough, half3 n) { half3 a = ddx(n), b = ddy(n); return sqrt(saturate(rough * rough + min(.22, .6 * (dot(a, a) + dot(b, b))))); }
half3 OrreryLit(Surf s) { half b = (_Sun2Col.r + _Sun2Col.b > .001) ? SunShadow(s.pos, _Sun2Pos.xyz) : 1; return OrreryLitS(s, SunShadow(s.pos, _SunPos.xyz), b); }
Surf NewSurf(float3 pos, half3 n, half3 albedo) { Surf s; s.pos = pos; s.n = n; s.v = normalize(_WorldSpaceCameraPos.xyz - pos); s.albedo = albedo; s.rough = .4; s.metal = 0; s.ao = 1; s.sss = 0; s.rim = .5; s.sssCol = albedo; s.emit = 0; return s; }
half3 Unpack3(half4 t, half k) { half3 n = t.xyz * 2 - 1; n.xy *= k * _T02; return normalize(half3(n.xy, max(n.z, .05))); }
#endif
