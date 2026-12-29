Shader "LongWay/Tail" {
  // Ribbons built by hand each frame: where a throw has flown, the sling's bands, trails of guests and parts, the last tail of all
  Properties { [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 10 }
  SubShader { Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass { Tags { "LightMode"="UniversalForward" } Blend One [_Dst] ZWrite Off Cull Off
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Pieces.hlsl"
      struct A { float3 p : POSITION; float3 t : TEXCOORD0; float4 a : TEXCOORD1; float4 c : TEXCOORD2; };
      struct V { float4 pos : SV_POSITION; float4 a : TEXCOORD0; half4 c : TEXCOORD1; float3 w : TEXCOORD2; float3 sd : TEXCOORD3; float3 t : TEXCOORD4; float px : TEXCOORD5; };
      V vert(A i) {
        V o; float3 T = normalize(i.t + 1e-6), e = normalize(_WorldSpaceCameraPos - i.p), sd = normalize(cross(T, e)); float upx = UnitsPerPx(TransformWorldToHClip(i.p).w), hw = max(i.a.y, upx * .8); float3 p = i.p + sd * i.a.x * hw;
        o.pos = TransformWorldToHClip(p); o.w = p; o.a = i.a; o.c = half4(i.c.rgb, i.c.a * saturate(i.a.y / hw + .15)); o.sd = sd; o.t = T; o.px = hw / upx; return o;
      }
      half4 frag(V i) : SV_Target {
        half x = i.a.x, u = i.a.z; half g = saturate(1 - x * x);
        if (i.a.w > .5 && i.a.w < 1.5) {                                          // a band of waxed leather, lit, with a stitched edge
          float3 e = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.sd * x * .9 + e), sun = _SunPos.xyz - i.w; sun = normalize(sun); half cov = saturate((1 - abs(x)) * i.px + .5); half d = saturate(dot(n, sun) * .7 + .35), sp = pow(saturate(dot(n, normalize(sun + e))), 22);
          half st = step(.55, frac(u * 26)) * smoothstep(.18, .1, abs(abs(x) - .68)); half3 b = lerp(i.c.rgb, half3(.95, .8, .55), st * .7) * (.75 + .5 * H21(floor(i.w.xy * 40))); half3 c = b * (d * SunHue() * SunFall(i.w) * .8 + .12) + sp * .5 * SunHue() + i.c.rgb * i.c.a * .0; return half4(c * cov, cov);
        }
        half n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, float2(u * 1.3 - _GameTime * .4, x * .12 + u)).r; half a = i.c.a * (g * g * (.35 + n * .7) + pow(g, 12) * .8);
        if (i.a.w > 1.5) a *= smoothstep(.35, .5, abs(frac(u) - .5) * 2);
        return half4(i.c.rgb * a, 0);
      }
      ENDHLSL
    }
  }
}
