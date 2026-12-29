// Shared by the comets, wires, tails, sparks and aim marks
#ifndef LONGWAY_PIECES
#define LONGWAY_PIECES
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Orrery.hlsl"
// World units covered by one pixel at this clip-space w
float UnitsPerPx(float w) { return 2 * w / (abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y); }
float3 CamRight() { return normalize(UNITY_MATRIX_V[0].xyz); }
float3 CamUp() { return normalize(UNITY_MATRIX_V[1].xyz); }
float3 CamBack() { return normalize(UNITY_MATRIX_V[2].xyz); }
float H11(float n) { return frac(sin(n * 127.1) * 43758.5453); }
float H21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
half3 SunHue() { half3 c = _SunCol.rgb; half m = max(c.r, max(c.g, c.b)); return m > 1e-3 ? c / max(m, 1) : half3(0, 0, 0); }
// What ice and gas make of that light: they glow in their own colour, so only a little of the lamp's gold comes through
half3 SunPale() { half3 h = SunHue(); half m = max(h.r, max(h.g, h.b)); return lerp(half3(m, m, m), h, .3); }
// Light from the sun at a place on the table: strong close by, never quite gone
half SunFall(float3 p) { float r = length(p - _SunPos.xyz); return 0.35 + 2.6 * 6.0 / (6.0 + r * r * 0.12); }
half Sqr(half x) { return x * x; }
#endif
