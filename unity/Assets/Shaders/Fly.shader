Shader "LongWay/Fly" {
  // A picture in the air: visitors, and parts on their way from the drawer. Sunlit from the side the sun is on, with a warm edge
  Properties { _MainTex ("Picture", 2D) = "black" {} _Alpha ("Alpha", Float) = 1 _Warm ("Warm", Float) = 0 }
  SubShader { Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass { Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off ZTest Always
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Pieces.hlsl"
      TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _MainTex_TexelSize; float _Alpha, _Warm;
      struct A { float3 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
      V vert(A i) { V o; o.w = TransformObjectToWorld(i.p); o.pos = TransformWorldToHClip(o.w); o.uv = i.uv; return o; }
      half4 frag(V i) : SV_Target { half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); float2 l = normalize(_SunPos.xy - i.w.xy + 1e-4); half b = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + l * .03, 2).a; half edge = saturate(t.a - b); half3 c = t.rgb * (.85 + .3 * saturate(dot(i.uv - .5, l) * 2 + .3)) + edge * (max(SunHue(), .2) * .9 * _T09 + half3(1, .7, .3) * _Warm) + t.rgb * _Warm * .5; half r = length(i.uv - .5) * 2; half g = saturate(1 - r); half al = t.a * _Alpha; return half4(c * al + half3(1, .66, .3) * g * g * (.1 + _Warm * .35) * _Alpha * (1 - t.a), al); }
      ENDHLSL
    }
  }
}
