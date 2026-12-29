Shader "LongWay/Popup" {
  // Numbers over the table: a font's own glyphs with a dark edge and a brass face, and the four-point glint drawn exactly
  Properties { _MainTex ("Glyphs", 2D) = "white" {} }
  SubShader { Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass { Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off ZTest Always
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Pieces.hlsl"
      TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _MainTex_TexelSize;
      struct A { float3 p : POSITION; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float4 c : TEXCOORD3; };
      struct V { float4 pos : SV_POSITION; float4 a : TEXCOORD0; float3 uv : TEXCOORD1; half4 c : TEXCOORD2; float px : TEXCOORD3; float asp : TEXCOORD4; };
      V vert(A i) { V o; float3 w = i.p + CamRight() * i.a.x + CamUp() * i.a.y; o.pos = TransformWorldToHClip(w); o.a = i.a; o.uv = float3(i.b.yz, i.b.x); o.c = i.c; o.asp = i.b.w; o.px = abs(i.a.y) / UnitsPerPx(o.pos.w); return o; }
      half G(float2 u) { return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, u, 1.5).a; }
      half4 frag(V i) : SV_Target {
        half a, o; if (i.uv.z > 1.5) { float asp = i.asp, r = .62; float2 q = abs(i.uv.xy) - float2(asp, 1) + r; float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - r, w = fwidth(d); half body = saturate(.5 - d / w), line1 = saturate(.5 - (abs(d + .09) - .022) / w); return half4(i.c.rgb * line1 * body, body * .78) * i.c.a; }
        if (i.uv.z > .5) { float2 z = abs(i.a.zw) * 1.25; float d = pow(z.x, .55) + pow(z.y, .55) - 1; float w = fwidth(d); a = saturate(.5 - d / w); o = saturate(1 - max(d, 0) * 2.2) * .8; }
        else { float2 u = i.uv.xy, e = _MainTex_TexelSize.xy * 4.5; a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u).a; o = (G(u + e) + G(u - e) + G(u + float2(e.x, -e.y)) + G(u + float2(-e.x, e.y)) + G(u + float2(e.x * 1.4, 0)) + G(u - float2(e.x * 1.4, 0)) + G(u + float2(0, e.y * 1.4)) + G(u - float2(0, e.y * 1.4))) * .125; o = saturate(o * 1.5); }
        half3 face = i.c.rgb * (.82 + .36 * saturate(i.a.w * .5 + .5)); half al = max(a, o * .72); return half4(face * a, al) * i.c.a;
      }
      ENDHLSL
    }
    Pass { Name "Copy" Blend One Zero ZWrite Off Cull Off ZTest Always
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); struct A { float3 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
      V vert(A i) { V o; o.pos = float4(i.p.xy, .5, 1);
      #if UNITY_UV_STARTS_AT_TOP
        o.pos.y = -o.pos.y;
      #endif
        o.uv = i.uv; return o; }
      half4 frag(V i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a; }
      ENDHLSL
    }
  }
}
