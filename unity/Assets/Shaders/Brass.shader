Shader "LongWay/Brass" {
  // Solid turned and brushed metal with engraving. Mesh data: uv.x turns or length 0..1, uv.y across the top face 0..1 (or -1 elsewhere), uv1 real lengths, colour r AO, g glow, b enamel, a brushing strength
  Properties {
    _Color("Metal", Color) = (.86,.60,.27,1) _Enamel("Enamel", Color) = (.05,.25,.28,1) _Rough("Roughness", Float) = .3 _Glow("Glow", Color) = (1,.6,.2,1) _Ticks("Ticks", Float) = 0 _Major("Every nth is long", Float) = 4 _Inlay("Inlay width", Float) = 0
    _Patina("Patina", Float) = .25 _Scale("Units per tick turn", Float) = 1 _GrowR("Grow round this radius", Float) = 0 _Grow("Grow", Float) = 1 _Flash("Flash", Float) = 0
  }
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
    Pass {
      Tags { "LightMode"="UniversalForward" } Cull Off ZWrite On ZTest LEqual
      HLSLPROGRAM
      #pragma target 3.5
      #pragma vertex vert
      #pragma fragment frag
      #include "Orrery.hlsl"
      CBUFFER_START(UnityPerMaterial) half4 _Color, _Enamel, _Glow; float _Rough, _Ticks, _Major, _Inlay, _Patina, _Scale, _GrowR, _Grow, _Flash; CBUFFER_END
      struct A { float4 v:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float2 u2:TEXCOORD1; half4 c:COLOR; };
      struct V2F { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float3 t:TEXCOORD2; float4 uv:TEXCOORD3; half4 c:COLOR; };
      V2F vert(A i) { V2F o; if (_GrowR > 0) { float r = max(length(i.v.xy), 1e-3); i.v.xy *= (_GrowR + (r - _GrowR) * _Grow) / r; } o.w = TransformObjectToWorld(i.v.xyz); o.n = TransformObjectToWorldNormal(i.n); o.t = TransformObjectToWorldDir(i.t.xyz); o.uv = float4(i.uv, i.u2); o.c = i.c; o.pos = TransformWorldToHClip(o.w); return o; }
      half4 frag(V2F i) : SV_Target {
        half3 N = normalize(i.n), T = normalize(i.t - N * dot(i.t, N) + 1e-5), B = cross(N, T); half3 V = normalize(_WorldSpaceCameraPos - i.w); if (dot(N, V) < 0 && i.c.a < .01) N = -N;
        float2 L2 = i.uv.zw; half enamel = i.c.b, brush = i.c.a;
        // brushing: long thin scratches along T
        half4 g0 = Noise4(float2(L2.x * .035, L2.y * 1.7)), g1 = Noise4(float2(L2.x * .11 + .4, L2.y * 5.3)), low = Noise4(i.w.xy * .13 + i.w.z * .2), mid = Noise4(L2 * .45 + .2);
        half br = (g0.a - .5) * .9 + (g1.a - .5) * .7; half3 n = N;
        n += B * br * .10 * brush * _T02 * (1 - enamel); n += (T * (mid.r - .5) + B * (mid.g - .5)) * .055 * _T02;
        // engraving, cut into the top face and filled with dark wax or enamel
        half cut = 0, slope = 0, inlay = 0; float top = step(0, i.uv.y);
        if (_Ticks > .5 && top > 0) {
          float k = i.uv.x * _Ticks, id = round(k), f = (k - id) * _Scale / _Ticks, aa = max(fwidth(k) * _Scale / _Ticks, 1e-4), big = step(abs(id / _Major - round(id / _Major)), .01);
          float w = lerp(.012, .022, big), len = lerp(.68, .42, big), y = i.uv.y, ay = max(fwidth(y), 1e-4); float in01 = smoothstep(len - ay, len + ay, y) * smoothstep(.94 + ay, .94 - ay, y);
          cut = saturate((w - abs(f)) / aa + .5) * in01 * saturate(w * 2.5 / aa); slope = clamp(f / w, -1, 1) * cut;
          if (_Inlay > 0) { float m = abs(y - .24); inlay = saturate((_Inlay - m) / ay + .5) * saturate(_Inlay * 2.4 / ay); cut = max(cut, saturate((.02 - abs(m - _Inlay)) / ay + .5) * .6 * saturate(.05 / ay)); }
        }
        n += T * slope * .7 * _T02; n = normalize(n);
        half wear = saturate(low.g * .9 + mid.b * .35 - .25), pat = saturate((1 - i.c.r) * 1.5 + (low.r - .55) * 1.6) * _Patina;
        half3 brass = _Color.rgb * (.80 + .34 * low.r) * (1 - .10 * abs(br)); brass = lerp(brass, brass * half3(.50, .38, .30), saturate(pat + cut * .85)); brass = lerp(brass, half3(.10, .24, .20) * .8, saturate(pat * pat * 1.6 - .1) * .55);
        Surf s = NewSurf(i.w, n, brass); s.v = V; s.metal = lerp(1, .25, saturate(pat * .6 + cut * .7)); s.rough = saturate(_Rough + wear * .30 + abs(br) * .15 + pat * .3 + cut * .3 - .08); s.ao = i.c.r * (1 - cut * .55); s.rim = .55; s.sss = 0; s.sssCol = 0;
        half en = max(enamel, inlay); if (en > .002) { half cr = smoothstep(.035, 0, abs(mid.b - .5)) * .3; half3 ec = _Enamel.rgb * (.7 + .6 * mid.r) * (1 - cr * .6); s.albedo = lerp(s.albedo, ec, en); s.metal *= 1 - en; s.rough = lerp(s.rough, .12 + cr * .5 + .15 * wear, en); s.sss = .35 * en; s.sssCol = _Enamel.rgb; }
        s.emit = _Glow.rgb * _Glow.a * i.c.g * (1.6 + .25 * sin(_GameTime * 2.3 + i.w.x)) + _Color.rgb * _Flash;
        s.rough = Calmer(s.rough, n);
        half3 c = OrreryLit(s);
        // a turned face throws a long streak across the grain
        half3 Ls = _SunPos.xyz - i.w; float d2 = dot(Ls, Ls); half3 H = normalize(normalize(Ls) + V); half th = dot(T, H), nl = saturate(dot(N, normalize(Ls)) + .25); half st = pow(saturate(1 - th * th), 90) * nl; half sh = SunShadow(i.w, _SunPos.xyz);
        c += brass * _SunCol.rgb * st * brush * .55 * sh * (1 - en) * (1 - cut) * (.7 + br) / (1 + d2 / (_SunPos.w * _SunPos.w)) * i.c.r;
        return half4(max(c, 0), 1);
      }
      ENDHLSL
    }
  }
}
