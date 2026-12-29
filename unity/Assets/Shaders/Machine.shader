Shader "LongWay/Machine" {
  // Flat pieces modelled in Blood, baked from above, and lit live: normals turn with the piece
  Properties { _MainTex("Albedo", 2D) = "white" {} [NoScaleOffset] _MapN("Normal", 2D) = "bump" {} [NoScaleOffset] _MapM("R rough G ao B metal A glow", 2D) = "white" {} _HasMaps("Has maps", Float) = 1 _Color("Tint", Color) = (1,1,1,1) _Glow("Glow", Color) = (1,.7,.35,1) _NK("Normal strength", Float) = 1 _Flash("Flash", Float) = 0 _Under("Shaded by wheels: x y radius strength", Vector) = (0,0,0,0) _Under2("Second", Vector) = (0,0,0,0) _Clip("Keep only inside this radius", Float) = 0 }
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma target 3.5
      #pragma vertex vert
      #pragma fragment frag
      #include "Orrery.hlsl"
      TEXTURE2D(_MainTex); TEXTURE2D(_MapN); TEXTURE2D(_MapM);
      CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; half4 _Color, _Glow; float4 _Under, _Under2; float _HasMaps, _NK, _Flash, _Clip; CBUFFER_END
      struct V2F { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float2 uv:TEXCOORD1; float3 n:TEXCOORD2; float3 t:TEXCOORD3; };
      V2F vert(float4 v:POSITION, float3 n:NORMAL, float4 t:TANGENT, float2 uv:TEXCOORD0) { V2F o; o.w = TransformObjectToWorld(v.xyz); o.uv = uv; o.n = TransformObjectToWorldNormal(n); o.t = TransformObjectToWorldDir(t.xyz); o.pos = TransformWorldToHClip(o.w); return o; }
      half4 frag(V2F i) : SV_Target {
        half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_trilinear_repeat, i.uv) * _Color; if (_Clip > 0) { float q = length(i.uv - .5) * 2; a.a *= saturate((_Clip - q) / max(fwidth(q), 1e-4) + .5); } clip(a.a - .004); half3 Z = normalize(i.n), X = normalize(i.t - Z * dot(i.t, Z)), Y = cross(X, Z);
        half3 t = Unpack3(SAMPLE_TEXTURE2D(_MapN, sampler_trilinear_repeat, i.uv), _NK); half4 m = SAMPLE_TEXTURE2D(_MapM, sampler_trilinear_repeat, i.uv);
        m.g *= 1 - _Under.w * smoothstep(_Under.z * 1.35, _Under.z * .75, length(i.w.xy - _Under.xy)); m.g *= 1 - _Under2.w * smoothstep(_Under2.z * 1.35, _Under2.z * .75, length(i.w.xy - _Under2.xy));
        half4 g = Noise4(i.uv * 1.7); Surf s = NewSurf(i.w, normalize(X * t.x + Y * t.y + Z * t.z), a.rgb * (.9 + .2 * g.r)); s.rough = Calmer(saturate(m.r + (g.g - .5) * .16), s.n); s.ao = m.g; s.metal = m.b; s.rim = .5; s.emit = _Glow.rgb * m.a * _Glow.a * 2.4 + a.rgb * _Flash;
        return half4(max(OrreryLit(s), 0), a.a);
      }
      ENDHLSL
    }
  }
}
