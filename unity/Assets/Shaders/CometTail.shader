Shader "LongWay/CometTail" {
  // Two tails on every comet, worked out in the vertex shader from where it is and how fast it goes: thin blue gas straight away from the sun, and dust that lags behind in a curve
  SubShader { Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass { Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off Cull Off
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Pieces.hlsl"
      TEXTURE2D_FLOAT(_Comets); float _Scale, _Crowd, _Press;
      struct A { float3 p : POSITION; float3 uv : TEXCOORD0; };   // p.x slot; uv: side, along, which tail
      struct V { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; half4 c : TEXCOORD1; float3 w : TEXCOORD2; float k : TEXCOORD3; };
      float3 At(float4 r0, float R, float u, float which) {
        float3 p = float3(r0.xy, 0), v = float3(r0.zw, 0), rel = p - _SunPos.xyz; float r = max(length(rel.xy), .8); float3 ou = float3(rel.xy / r, 0); float sp = max(length(v), .01);
        float nr = saturate(9 / r); float L = R * (which < .5 ? 13 + 13 * nr : 15 + 7 * nr) * (.4 + .6 * _Crowd);
        if (which < .5) { float3 d = normalize(ou - v / sp * .22); float s = u * L; return p + d * s - v / sp * s * u * .1; }
        float tau = u * L / sp; float g = 1096.6 / (r * r); float b = tau * tau * .5; float3 d = -v * tau - ou * min(g * b * .5, u * u * L * .3); return p + d + ou * u * u * L * .62;
      }
      V vert(A i) {
        V o = (V)0; int s = (int)i.p.x; float4 r0 = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 0), 0), r1 = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 1), 0); if (r1.x <= 0) { o.pos = float4(0, 0, -2, 1); return o; }
        float R = max(r1.x * _Scale, UnitsPerPx(TransformWorldToHClip(float3(r0.xy, 0)).w) * 2.6); float u = i.uv.y; float3 p = At(r0, R, u, i.uv.z), q = At(r0, R, u + .04, i.uv.z); float3 t = normalize(q - p + 1e-5), e = normalize(_WorldSpaceCameraPos - p), sd = normalize(cross(t, e));
        float w = R * (i.uv.z < .5 ? .55 + u * 1.5 : .85 + u * 3.4); p += sd * i.uv.x * w; o.pos = TransformWorldToHClip(p); o.w = p; o.uv = float4(i.uv, r1.y);
        float ds = length(r0.xy - _SunPos.xy), nr = saturate(1.35 - ds / 26), press = lerp(_Press, 1, smoothstep(9, 23, ds)); half4 tint = LOAD_TEXTURE2D_LOD(_Comets, int2(s, 4), 0); half3 c = i.uv.z < .5 ? half3(.1, .4, 1.25) : half3(.8, .66, .5) * .62; c = lerp(c, tint.rgb, tint.a * (i.uv.z < .5 ? .35 : .6));
        o.c = half4(c * (.12 + nr * nr * 1.15) * press * (i.uv.z < .5 ? max(SunPale(), .12) : max(SunHue() * .5 + SunPale() * .5, .08)) * _Crowd * (.35 + .65 * _Crowd) * (1 + r1.w * 1.6) * r1.z, 1); o.k = length(r0.zw); return o;
      }
      half4 frag(V i) : SV_Target {
        float x = i.uv.x, u = i.uv.y, sh = saturate(1 - x * x); half a = sh * sh * (1 - u) * (1 - u) * saturate(u * 14 + .25);
        half n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, float2(u * .55 - _GameTime * .55 + i.uv.w, x * .11 + i.uv.w * 3.1 + i.uv.z * .4)).r, n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, float2(u * .16 - _GameTime * .22, x * .3 + i.uv.w)).g;
        a *= i.uv.z < .5 ? .45 + n * 1.5 : .35 + n * .7 + n2 * .9; half core = i.uv.z < .5 ? pow(sh, 10) * (1 - u) * .5 : 0; return half4(i.c.rgb * (a + core) * SunShadow(i.w, _SunPos.xyz), 0);
      }
      ENDHLSL
    }
  }
}
