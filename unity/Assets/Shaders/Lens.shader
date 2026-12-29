Shader "LongWay/Lens" {
  // The burning lens: a thick piece of clear glass, and the sheet of gathered light behind it
  Properties { _Beam("Beam", Float) = 0 _Fade("Fade", Float) = 1 }
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha, Zero One
      HLSLPROGRAM
      #pragma target 3.5
      #pragma vertex vert
      #pragma fragment frag
      #include "Orrery.hlsl"
      CBUFFER_START(UnityPerMaterial) float _Beam, _Fade; CBUFFER_END
      struct V2F { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float2 q:TEXCOORD1; };
      V2F vert(float4 v:POSITION) { V2F o; o.w = TransformObjectToWorld(v.xyz); o.q = v.xy * 2; o.pos = TransformWorldToHClip(o.w); return o; }
      half4 frag(V2F i) : SV_Target {
        half3 V = normalize(_WorldSpaceCameraPos - i.w), sun = _SunCol.rgb / (1 + dot(i.w.xy, i.w.xy) / (_SunPos.w * _SunPos.w));
        if (_Beam > .5) { // x 0..1 along, narrowing
          float x = i.q.x * .5 + .5, w = lerp(.86, .42, x), y = i.q.y / w; half k = exp(-y * y * 2.4) * smoothstep(0, .02, x) * smoothstep(1, .55, x); half dust = Noise4L(i.w.xy * .05 + _GameTime * .008, 0).r * 1.2 + Noise4L(i.w.xy * .21 - _GameTime * .013, 0).g * .7 - .35; half c = CausTex(float2(x * 1.2, y * .13)); k *= smoothstep(1, .8, abs(i.q.y));
          return half4(sun * half3(1, .86, .6) * k * (.22 * dust + .55 * c * c * _T08 + .08 * exp(-y * y * 30)) * _Fade, 0);
        }
        float r = length(i.q), aa = fwidth(r); half al = saturate((1 - r) / aa); if (al <= 0) discard; half3 X = TransformObjectToWorldDir(float3(1, 0, 0)), Y = TransformObjectToWorldDir(float3(0, 1, 0)), Z = normalize(cross(X, Y)); if (dot(Z, V) < 0) Z = -Z;
        half3 n = normalize(Z + (X * i.q.x + Y * i.q.y) * .55 * _T02); half nv = saturate(dot(n, V)), fr = .05 + .95 * pow(1 - nv, 4); half3 c = Env(reflect(-V, n), .03) * (fr * 1.4 + .10) + _TintRim.rgb * smoothstep(.72, 1, r) * .28 * _T09;
        half3 L = normalize(_SunPos.xyz - i.w); c += sun * pow(saturate(dot(n, normalize(L + V))), 300) * 6 + sun * pow(saturate(dot(-L, normalize(V + n * .3))), 6) * .35 * _T06; half k = CausTex(i.q * .22); c += sun * k * k * .22 * _T08;
        return half4(c * al * _Fade, al * (.10 + .35 * fr + .3 * smoothstep(.8, 1, r)) * _Fade);
      }
      ENDHLSL
    }
  }
}
