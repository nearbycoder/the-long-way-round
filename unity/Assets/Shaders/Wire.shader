Shader "LongWay/Wire" {
  // Sixty-four settled loops a draw. Each is a thin brass wire: a ribbon that always faces you, lit as if it were round, with a bead of light running behind its comet
  Properties { _Page("", Float) = 0 _Scale("", Float) = 1 _Crowd("", Float) = 1 _Safe("", Float) = 0 _Halo("", Float) = 0 }
  SubShader { Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass { Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Pieces.hlsl"
      TEXTURE2D_FLOAT(_Comets); TEXTURE2D_FLOAT(_Paths);
      CBUFFER_START(UnityPerMaterial) float _Page, _Scale, _Crowd, _Safe, _Halo; CBUFFER_END
      struct A { float3 p : POSITION; };   // point 0..256, side, row
      struct V { float4 pos : SV_POSITION; float4 u : TEXCOORD0; float3 w : TEXCOORD1; float3 t : TEXCOORD2; float3 sd : TEXCOORD3; nointerpolation float4 r2 : TEXCOORD4; nointerpolation float4 r3 : TEXCOORD5; nointerpolation float4 r5 : TEXCOORD6; float2 px : TEXCOORD7; nointerpolation half4 tint : TEXCOORD8; };
      float4 Pt(int i, int row) { return LOAD_TEXTURE2D_LOD(_Paths, int2(i & 255, row), 0); }
      float2 Wob(float s, float4 r2, float4 r3, float per) {    // the string: standing waves while it sounds, a pluck that runs both ways, and the spring of a wire just bent
        float a = r3.x * sin(s * 3.14159 * r3.y) * sin(_GameTime * (34 + r3.y * 3.1)); float d = abs(s - r3.w); d = min(d, 1 - d); float e = saturate(1 - r3.z); // r3.z pluck 1..0
        a += r3.z * r3.z * .34 * (exp(-Sqr((d - e * .16) * 38)) - .45 * exp(-Sqr((d - e * .16 + .02) * 30))) * cos(_GameTime * 52);
        float b = r2.y - s; if (r2.w > 0) a += r2.w * exp(-max(b, 0) * 7) * sin(b * 70 - _GameTime * 30) * .3; return a * saturate(min(s, 1 - s) * 22);
      }
      V vert(A i) {
        V o = (V)0; int row = (int)i.p.z, s = row + (int)_Page * 64, n = (int)i.p.x; float4 r2 = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 2), 0), r5 = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 5), 0);
        if (r5.y <= 0) { o.pos = float4(0, 0, -2, 1); return o; }
        float4 r3 = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 3), 0), a = Pt(n - 1 + 256, row), b = Pt(n, row), c = Pt(n + 1, row); if (n == 256) { b.z = 1; b.w = 1; } if (n == 0) { b.z = 0; b.w = 0; }
        float2 t = normalize(c.xy - a.xy + 1e-6), nn = float2(-t.y, t.x); float3 p = float3(b.xy + nn * Wob(b.w, r2, r3, r5.x) * sqrt(_Scale), 0), T = float3(t, 0);
        float3 e = normalize(_WorldSpaceCameraPos - p), sd = normalize(cross(T, e)); float upx = UnitsPerPx(TransformWorldToHClip(p).w);
        float want = _Halo > .5 ? .34 * _Scale : .042 * lerp(1, 1.25, r5.w) * sqrt(_Scale), hw = max(want, upx * .62); o.px = float2(hw / upx, saturate(want / hw)); hw += upx * .7; if (_Halo > .5) hw *= step(frac(r2.x - b.z + 1) * r5.x, 2.6); /* only the part still lit costs anything */
        p += sd * i.p.y * hw; o.pos = TransformWorldToHClip(p); o.w = p; o.t = T; o.sd = sd; o.u = float4(i.p.y * hw / upx, b.z, b.w, 0); o.r2 = r2; o.r3 = r3; o.r5 = r5; o.tint = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 4), 0); return o;
      }
      half4 frag(V i) : SV_Target {
        float s = i.u.z, draw = i.r2.y; if (s > draw) discard; float x = i.u.x / i.px.x; half cov = saturate(i.px.x + .5 - abs(i.u.x)); x = clamp(x, -.98, .98);
        float behind = frac(i.r2.x - i.u.y + 1) * i.r5.x; half tune = i.r2.z, age = i.r5.y, lit = i.r5.z, sound = saturate(abs(i.r3.x) * 9);
        half3 hue = SunHue(); float3 sun = _SunPos.xyz - i.w; float sdist = length(sun); sun /= max(sdist, 1e-3); half fall = SunFall(i.w), sh = SunShadow(i.w, _SunPos.xyz);
        if (_Halo > .5) {                                                       // Long Tails: the lit trail that stays in the glass
          half life = saturate(1 - behind / 2.4); half gl = Sqr(saturate(1 - x * x)); half nz = SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, float2(s * 9 - _GameTime * .1, x * .13)).r;
          return half4(lerp(half3(.2, .5, 1), i.tint.rgb, .6 * i.tint.a) * gl * life * life * (.12 + nz * .5) * _Crowd, 0);
        }
        float3 e = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.sd * x + e * sqrt(1 - x * x));
        half3 brass = lerp(half3(.93, .6, .25), half3(1, .72, .3), tune); half worn = SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, float2(s * 23, .37)).r; brass *= .7 + worn * .6;
        half3 T = normalize(i.t); half tl = dot(T, sun), th = dot(T, normalize(sun + e)); half spec = pow(saturate(1 - th * th), 60) * 1.2 + pow(saturate(dot(n, normalize(sun + e))), 40) * 2.2;   // a drawn wire shines along its whole length where the light crosses it
        half dif = saturate(dot(n, sun) * .75 + .3) * sqrt(saturate(1 - tl * tl * .8)); half3 c = brass * (dif * .62 + spec) * hue * fall * sh + brass * Env(reflect(-e, n), .3) * .35 + brass * .035;
        half hub = lerp(1, .42 + .58 * smoothstep(2.4, 9.5, length(i.w.xy)), saturate((1 - _Crowd) * 2.2)); c *= age * _Crowd * hub;
        half run = exp(-behind * 7) * 2.2 + exp(-behind * 1.5) * .42; half3 bead = lerp(half3(.62, .85, 1), half3(1, .74, .34), .35 + .65 * tune); bead = lerp(bead, i.tint.rgb, i.tint.a * .5);
        half core = .35 + .65 * (1 - x * x); c += bead * run * core * (.45 + .55 * _Crowd);
        half shimmer = .62 + .2 * sin(s * 140 - _GameTime * 7) + .7 * pow(.5 + .5 * sin(s * 25.1327 - _GameTime * 2.4), 12); if (_Safe > .5) shimmer *= .35 + 1.3 * step(.5, frac(s * 60)); c += half3(1.1, .62, .17) * tune * core * (1.2 * shimmer * _Crowd * hub * (.4 + .6 * age) + sound * 1.1);
        c += lerp(half3(1, .72, .4), i.tint.rgb, i.tint.a * .6) * core * (lit * .8 + sound * .35);
        half tip = exp(-(draw - s) * 34) * step(draw, .999) + i.r2.w * .22; c += half3(1.6, .72, .24) * tip * core * 3;
        half al = cov * i.px.y; return half4(c * al, al * saturate(age * 1.4) * .92);
      }
      ENDHLSL
    }
  }
}
