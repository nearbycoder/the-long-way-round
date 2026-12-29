Shader "LongWay/Haze" {
  // Air over the table, lit by the lamp. Marched through the slab above the glass, so every world drags a wedge of shade behind it
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha, Zero One
      HLSLPROGRAM
      #pragma target 3.5
      #pragma vertex vert
      #pragma fragment frag
      #include "Orrery.hlsl"
      struct V2F { float4 pos:SV_POSITION; float3 w:TEXCOORD0; };
      V2F vert(float4 v:POSITION) { V2F o; o.w = TransformObjectToWorld(v.xyz); o.pos = TransformWorldToHClip(o.w); return o; }
      half4 frag(V2F i) : SV_Target {
        if (_T10 < .01) discard; float3 ro = _WorldSpaceCameraPos, rd = normalize(i.w - ro); float jit = .34 + .32 * frac(52.9829189 * frac(dot(i.pos.xy, float2(.06711056, .00583715)))); int n = _Tier < .5 ? 2 : _Tier < 1.5 ? 3 : _Tier < 2.5 ? 5 : 7;
        half3 c = 0; half T = 1; half two = step(.001, _Sun2Col.r + _Sun2Col.b); float2 wind = float2(_GameTime * .0045, _GameTime * .0021);
        for (int k = 0; k < 7; k++) {
          if (k >= n) break; float z = lerp(-3.2, GLASS_Z - .05, (k + jit) / n); float3 p = ro + rd * ((z - ro.z) / rd.z);
          half a = Noise4L(p.xy * .017 + wind + z * .012, 0).r, b = Noise4L(p.xy * .051 - wind * 1.6 + z * .03, 0).g; half d = saturate(a * .85 + b * .5 - .42) * 1.9; d *= .35 + .65 * saturate((z + 3.2) / 3.4);
          float2 e = p.xy - _SunPos.xy; float d2 = dot(e, e) + (z - _SunPos.z) * (z - _SunPos.z) * .4; half att = 1 / (1 + d2 / (_SunPos.w * _SunPos.w * .55)); half s = SunShadow(p, _SunPos.xyz); half3 L = _SunCol.rgb * _TintFogA.rgb * att * lerp(.10, 1, s);
          if (two > .5) { e = p.xy - _Sun2Pos.xy; L += _Sun2Col.rgb * _TintFogA.rgb * lerp(.1, 1, SunShadow(p, _Sun2Pos.xyz)) / (1 + dot(e, e) / (_Sun2Pos.w * _Sun2Pos.w * .55)); }
          half al = 1 - exp(-d * .13 / n * _FogR.z * lerp(.85, 1, smoothstep(.85, 1.1, length(p.xy) / max(_FogR.w, 1)))); c += T * al * (L * .80 + _TintFogB.rgb * .34); T *= 1 - al * .55;
        }
        return half4(c * _T10, (1 - T) * _T10);
      }
      ENDHLSL
    }
  }
}
