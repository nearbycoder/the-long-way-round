Shader "LongWay/Comet" {
  // Every comet in one draw: a chipped lump of ice (a real ray against twelve cut planes, so it has a true thickness for light to come through) and its coma
  SubShader { Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass { Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Pieces.hlsl"
      TEXTURE2D_FLOAT(_Comets); float _Scale, _Lamp, _Crowd, _Press;
      struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };
      struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; nointerpolation float4 a : TEXCOORD2; nointerpolation float4 tint : TEXCOORD3; nointerpolation float2 dir : TEXCOORD4; float px : TEXCOORD5; };
      #define EXT 5.5
      V vert(A i) {
        V o = (V)0; int s = (int)i.p.x; float4 r0 = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 0), 0), r1 = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 1), 0);
        if (r1.x <= 0) { o.pos = float4(0, 0, -2, 1); return o; }
        float R = r1.x * _Scale; float3 c = float3(r0.xy, 0); float4 cc = TransformWorldToHClip(c); R = max(R, UnitsPerPx(cc.w) * 2.6);
        float3 w = c + (CamRight() * i.uv.x + CamUp() * i.uv.y) * R * EXT; w += CamBack() * R * .4;
        o.pos = TransformWorldToHClip(w); o.w = c; o.uv = i.uv * EXT; o.a = r1; o.a.x = R; o.tint = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 4), 0); o.dir = r0.zw; o.px = R / UnitsPerPx(cc.w); return o;
      }
      float3 Rot(float3 p, float3 k, float a) { float s = sin(a), c = cos(a); return p * c + cross(k, p) * s + k * dot(k, p) * (1 - c); }
      half4 frag(V i) : SV_Target {
        float2 q = i.uv; float r = length(q), seed = i.a.y; half lit = i.a.w; float3 X = CamRight(), Y = CamUp(), Z = CamBack();
        float3 toSun = _SunPos.xyz - i.w; float sd = length(toSun); toSun /= max(sd, 1e-3); half3 hue = SunPale(); half fall = SunFall(i.w); half sh = SunShadow(i.w, _SunPos.xyz);
        float3 l = float3(dot(toSun, X), dot(toSun, Y), dot(toSun, Z)); l = normalize(l + float3(0, 0, .28));
        half3 ice = lerp(half3(.62, .84, 1), i.tint.rgb, i.tint.a * .5);
        // the lump
        half4 col = 0; float t = _GameTime * (1.1 + H11(seed) * 1.4) + seed * 9; float3 k = normalize(float3(H11(seed + 1) - .5, H11(seed + 2) - .5, H11(seed + 3) - .5) + .01);
        if (r < 1.35) {
          float3 ro = Rot(float3(q, 3), k, t), rd = Rot(float3(0, 0, -1), k, t); float tn = 0, tf = 9; float3 nn = -rd, nf = rd; 
          [unroll] for (int j = 0; j < 12; j++) {
            float fj = j; float z = 1 - (2 * fj + 1) / 12.0, a = fj * 2.39996 + seed; float3 n = float3(sqrt(1 - z * z) * float2(cos(a), sin(a)), z); n = normalize(n + (float3(H11(seed + fj), H11(seed + fj * 1.7 + 4), H11(seed + fj * 2.3 + 7)) - .5) * .5);
            float h = .72 + .4 * H11(seed * 1.3 + fj * 3.1); float dn = dot(rd, n), d = (h - dot(ro, n)); 
            if (dn < 0) { float x = d / dn; if (x > tn) { tn = x; nn = n; } } else { float x = d / max(dn, 1e-4); if (x < tf) { tf = x; nf = n; } }
          }
          float th = tf - tn; half cov = saturate(th * i.px * .35);
          if (th > 0) {
            float3 hp = ro + rd * tn; float3 n = normalize(nn + hp * .45); float g = H21(floor(hp.xy * 9) + floor(hp.z * 9) * 17); n = normalize(n + (float3(g, frac(g * 7.3), frac(g * 13.1)) - .5) * .22);
            float3 nv = Rot(n, k, -t), nb = Rot(nf, k, -t); half ndl = dot(nv, l), ndv = saturate(nv.z), fr = pow(1 - ndv, 3);
            half thru = exp(-th * .8), back = Sqr(saturate(dot(-nv, l) * .5 + .62));
            half3 c = ice * (.04 + .96 * Sqr(saturate(ndl * .75 + .25))) * hue * fall * sh * 1.1;                                            // lit face
            c += half3(.1, .42, 1) * (back * (.3 + thru) * 1.5 + thru * .45 + fr * .5) * hue * fall * sh * _T06;                                 // light through the ice
            float3 h = normalize(l + float3(0, 0, 1)); half sp = pow(saturate(dot(nv, h)), 90) * 5 + pow(saturate(dot(nb, l)), 26) * 1.6; c += sp * hue * fall * sh;
            c += half3(.5, .8, 1.15) * fr * (.28 + fall * .4) * _T09; c += half3(.05, .1, .17) + ice * lit * .9; c += Env(reflect(-Z, X * nv.x + Y * nv.y + Z * nv.z), .2) * (.12 + fr * .5);
            col = half4(c, 1) * cov;
          }
        }
        // the coma: gas lit by the sun, blown away from it, with a little of the light of whatever it carries
        float2 away = -normalize(l.xy + 1e-4); float2 cq = q - away * max(0, dot(q, away)) * .42; float cr = length(cq); float ed = saturate(1 - r / EXT);
        half n1 = .75 + .5 * SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_trilinear_repeat, q * .07 + float2(seed, -_GameTime * .06), 0).r; half co = (exp(-cr * 1.25) * 1.5 + .2 / (1 + cr * cr * 1.4)) * ed * ed * n1;
        half3 cc = lerp(half3(.14, .46, 1), half3(.6, .86, 1.1), exp(-cr * 1.1)) * (.62 + .8 * min(fall, 2.4) * sh) * max(hue, .2); cc = lerp(cc, cc * .5 + i.tint.rgb * .8, i.tint.a * .7); cc *= 1 + lit * 2.4;
        cc += half3(1, .74, .4) * (_Lamp * .5); half heart = exp(-r * r * 2.4) * (.35 + .65 * saturate(1.4 - i.px * .035)); // far away it is a star, close by it is a stone
        col.rgb += (cc * co * (1 - col.a * .5) + half3(.62, .86, 1.15) * heart * (.55 + .5 * min(fall, 2.4) * sh) * max(hue, .35)) * i.a.z * (.25 + .75 * _Crowd + lit) * lerp(.06 + .94 * _Press, 1, smoothstep(9, 23, sd));
        return col;
      }
      ENDHLSL
    }
  }
}
