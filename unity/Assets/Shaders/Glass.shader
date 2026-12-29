Shader "LongWay/Glass" {
  // The table: black glass with a true mirrored render in it, greasy with fingerprints, and a very long way down: stars and coloured cloud
  Properties { _SmudgeTex("Smudge", 2D) = "gray" {} _HasMaps("Has maps", Float) = 0 }
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+100" "RenderType"="Opaque" }
    Pass {
      Tags { "LightMode"="UniversalForward" } Cull Off ZWrite On ZTest LEqual
      HLSLPROGRAM
      #pragma target 3.5
      #pragma vertex vert
      #pragma fragment frag
      #include "Orrery.hlsl"
      TEXTURE2D(_SmudgeTex);
      CBUFFER_START(UnityPerMaterial) float4 _SmudgeTex_ST; float _HasMaps; CBUFFER_END
      struct V2F { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float4 sp:TEXCOORD1; };
      V2F vert(float4 v:POSITION) { V2F o; o.w = TransformObjectToWorld(v.xyz); o.pos = TransformWorldToHClip(o.w); o.sp = ComputeScreenPos(o.pos); return o; }

      // sharp stars in cells, never smaller than a pixel
      half3 Stars(float2 p, float cell, float keep, float seed) {
        float2 g = p / cell, i = floor(g), f = frac(g); float px = max(fwidth(g.x) + fwidth(g.y), 1e-4) * .5;
        float2 h = Hash2(i + seed), c = .2 + .6 * h; float k = Hash(i * 1.37 + seed * 3.1); if (k < keep) return 0;
        float mag = (k - keep) / (1 - keep); mag = mag * mag * mag; float r = max(.012 + .035 * mag, px * .75), e = min(1, (.012 + .035 * mag) / r); e = lerp(e, 1, .35);
        float d = length(f - c); half core = saturate(1.3 - d / r) ; half glow = exp(-d / (r * 2.6)) * .22 * mag;
        half tw = .75 + .25 * sin(_GameTime * (1 + 3 * h.x) + h.y * 40); half3 tint = lerp(half3(1, .78, .55), half3(.6, .78, 1), h.y);
        return tint * (core + glow) * e * (.25 + 2.6 * mag) * tw;
      }
      // cloud far below the glass, marched so near billows slide over far ones when the camera moves
      half3 Deep(float3 ro, float3 rd, float jit) {
        half3 c = 0; half T = 1; int n = _Tier < .5 ? 4 : _Tier < 1.5 ? 6 : 9;
        for (int i = 0; i < 9; i++) {
          if (i >= n) break;
          float f = (i + jit) / n, z = lerp(5, 62, f * f * .6 + f * .4); float3 p = ro + rd * ((z - ro.z) / rd.z);
          float2 q = p.xy * .0105 + float2(z * .0043, -z * .0051) + float2(sin(p.y * .021 + z * .05), cos(p.x * .017 - z * .04)) * .11 + _GameTime * .00022 * float2(1, .4);
          half a = Noise4L(q, 0).r, b = Noise4L(q * 2.9 + a * .16, .5).g, d2 = Noise4L(q * 7.3 - b * .1, 1).r;
          half band = Noise4L(p.xy * .0043 + .21, 2).g; half d = saturate(a * .72 + b * .42 + d2 * .14 - .60 - (.5 - band) * .8) * 2.2; d *= d * 1.4;
          half3 col = lerp(_TintCloudA.rgb, _TintCloudB.rgb, saturate(b * 2.2 - .55)); col = lerp(col, _TintCloudC.rgb, saturate(d * .8) * saturate(f * 1.6));
          float r = length(p.xy); col += _SunCol.rgb * .035 / (1 + r * r * .012); // the lamp shines down into it
          half al = 1 - exp(-d * 9.0 / n * 1.1); c += T * al * col * (1.35 - .7 * f); T *= 1 - al * .8;
        }
        float3 s0 = ro + rd * ((9 - ro.z) / rd.z), s1 = ro + rd * ((26 - ro.z) / rd.z), s2 = ro + rd * ((60 - ro.z) / rd.z);
        half3 st = Stars(s2.xy, 1.9, .55, 7) * .5 + Stars(s1.xy + 3.3, 3.7, .72, 31) * .9 + Stars(s0.xy, 9.5, .82, 57) * 1.25;
        return (_TintSky.rgb + c) * .92 + st * T * (1 - .35 * _Dark * 0);
      }
      half4 frag(V2F i) : SV_Target {
        float3 P = i.w, V = normalize(_WorldSpaceCameraPos - P); float2 suv = i.sp.xy / i.sp.w;
        // hands and years on the glass: greasy arcs, dust and hairline scratches
        half4 n0 = Noise4(P.xy * .021), n1 = Noise4(P.xy * .087 + .3), n2 = Noise4(P.xy * .41);
        half grease = smoothstep(.42, .78, n0.r * .6 + n1.g * .5); half wipe = Noise4(float2(dot(P.xy, float2(.94, .34)) * .012, dot(P.xy, float2(-.34, .94)) * .19) + n0.rg * .05).r;
        half smudge = saturate(grease * (.35 + .9 * wipe) + (n2.a - .5) * .06);
        if (_HasMaps > .5) smudge = saturate(smudge * .55 + SAMPLE_TEXTURE2D(_SmudgeTex, sampler_trilinear_repeat, P.xy * .043).r * .75 * _T01);
        half rough = lerp(.30, .06 + .62 * smudge, _T03);
        float2 wob = (n2.rg - .5) * .006 + (n1.rg - .5) * .004; half3 N = normalize(half3(wob * 1.5 * _T02, -1));
        half nv = saturate(dot(N, V)), fr = .040 + .96 * pow(1 - nv, 5);
        // light that reaches the glass
        float2 ds = P.xy - _SunPos.xy; float d2 = dot(ds, ds); half att = 1 / (1 + d2 / (_SunPos.w * _SunPos.w)); float3 ms = MachineShade(P);
        half s1 = SunShadow(P, _SunPos.xyz) * ms.y, s2 = 0; half3 L = _SunCol.rgb * att * s1;
        if (_Sun2Col.r + _Sun2Col.b > .001) { float2 e = P.xy - _Sun2Pos.xy; s2 = SunShadow(P, _Sun2Pos.xyz) * ms.z; L += _Sun2Col.rgb * s2 / (1 + dot(e, e) / (_Sun2Pos.w * _Sun2Pos.w)); }
        half film = .007 + .040 * smudge + .006 * n2.a; half pool = exp(-d2 / (_SunPos.w * _SunPos.w * .20)) * .030;
        half3 c = 0;
        half contact = lerp(1, ms.x, .9); for (int k = 0; k < OCC_MAX; k++) { if (k >= (int)_OccN) break; float3 q = P - _Occ[k].xyz; float r = _Occ[k].w; contact *= 1 - .6 * _T04 * exp(-max(length(q) - r, 0) / (r * .55)); }
        // no dither here: it wove a pattern over the whole sky. Inside the ring the glass is black, so that the brass has something dark to shine against
        half inside = 1 - smoothstep(.90, 1.02, length(P.xy) / max(_FogR.w, 1)); half3 deep = Deep(_WorldSpaceCameraPos, -V, .5) * (1 - .62 * inside); half shade = lerp(.42, 1, s1);
        c += deep * (1 - .55 * smudge) * lerp(1, contact, .75) * lerp(1, shade, .55 * saturate(att * 2));
        c += L * (film + pool) * (1 - .6 * inside) * contact + _TintFill.rgb * film * .10 * contact;
        c += Caustics(P) * (.40 + .45 * smudge) * lerp(1, contact, .5);
        // the mirrored machine
        half3 refl = 0; float2 uv = suv + wob * float2(1, 1); float lod = rough * 6.2;
        refl = SAMPLE_TEXTURE2D_LOD(_ReflTex, sampler_trilinear_clamp, uv, lod).rgb * .62 + SAMPLE_TEXTURE2D_LOD(_ReflTex, sampler_trilinear_clamp, uv, lod + 1.6).rgb * .38;
        half3 room = Env(reflect(-V, N), rough) * .35;
        c += refl * _T07 * (.20 + .22 * inside + fr) * (1 - .25 * smudge) + room * (fr * .9 + .02) * contact;
        // the lamp itself, smeared in the grease
        half3 R = reflect(-V, N), toL = normalize(_SunPos.xyz - P); half g = pow(saturate(dot(R, toL)), lerp(260, 24, rough)); c += _SunCol.rgb * g * lerp(.5, .07, rough) * s1;
        return half4(max(Fog(c, P), 0), 1);
      }
      ENDHLSL
    }
  }
}
