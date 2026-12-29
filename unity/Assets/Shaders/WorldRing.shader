Shader "LongWay/WorldRing" {
  // Rings of ice and brass wire round a giant: fine bands, light through them, the giant's own shadow across them
  Properties { _Rin("Inner", Float) = 1.4 _Rout("Outer", Float) = 2.4 _Rad("Planet radius", Float) = 1 _Col("Colour", Color) = (.95,.75,.5,1) _ColB("Colour B", Color) = (.5,.35,.3,1) _Strum("Strum", Float) = 0 _Front("Front half", Float) = 0 _Fade("Fade", Float) = 1 }
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma target 3.5
      #pragma vertex vert
      #pragma fragment frag
      #include "Orrery.hlsl"
      CBUFFER_START(UnityPerMaterial) half4 _Col, _ColB; float _Rin, _Rout, _Rad, _Strum, _Front, _Fade; CBUFFER_END
      struct V2F { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float2 l:TEXCOORD1; float3 c:TEXCOORD2; float3 n:TEXCOORD3; };
      V2F vert(float4 v:POSITION) { V2F o; o.l = v.xy * 2 * _Rout * 1.02; o.w = TransformObjectToWorld(float3(o.l, 0)); o.c = TransformObjectToWorld(float3(0, 0, 0)); o.n = TransformObjectToWorldDir(float3(0, 0, -1)); o.pos = TransformWorldToHClip(o.w); return o; }
      half4 frag(V2F i) : SV_Target {
        float r = length(i.l), a = atan2(i.l.y, i.l.x), aa = fwidth(r); r += sin(a * 9 + _GameTime * 30) * .012 * _Strum; float x = (r - _Rin) / (_Rout - _Rin); half edge = smoothstep(0, aa * 1.5, r - _Rin) * smoothstep(0, aa * 1.5, _Rout - r); if (edge <= 0) discard;
        half n = Noise4L(float2(x * .83 + .11, .37), 0).r, m = Noise4L(float2(x * 3.1, .71), 0).g, f = Noise4L(float2(x * 6, a * .3), 0).a;
        half gap = 1 - smoothstep(.05, .02, abs(x - .62)) * .9; half d = saturate(.25 + (n - .35) * 1.6 + (m - .5) * 1.1) * gap; float fine = frac(x * 14), wire = smoothstep(.5 + aa * 9, .5, abs(fine - .5) * 6) ;
        d *= lerp(1, smoothstep(.2, 1.1, _Rad * .01 + x * 20) , .3); half al = saturate(d * .82 + wire * .25) * edge * _Fade;
        half3 V = normalize(_WorldSpaceCameraPos - i.w), L = normalize(_SunPos.xyz - i.w); float3 p = i.w - i.c; float t = dot(-p, L); float h = length(p + L * t); half sh = t > 0 ? 1 - DiscHide(h, _Rad, .10 * _Rad + t * .06) * _T05 : 1; // the giant's shadow
        half nl = abs(dot(i.n, L)) * .7 + .35; half thru = pow(saturate(dot(-L, V)), 2) * _T06; float d2 = dot(_SunPos.xyz - i.w, _SunPos.xyz - i.w); half att = 1 / (1 + d2 / (_SunPos.w * _SunPos.w));
        half3 alb = lerp(_ColB.rgb, _Col.rgb, saturate(n * 1.6 - .3 + (m - .5))) * (.75 + .5 * f); half3 c = alb * (_SunCol.rgb * att * sh * (nl + thru) * .55 + Env(half3(0, 0, -1), .8) * .5); c += _Col.rgb * wire * pow(saturate(dot(normalize(i.n * sign(dot(i.n, V))), normalize(L + V))), 14) * _SunCol.rgb * att * sh * .8; c += _SunCol.rgb * _Strum * wire * .5;
        return half4(Fog(c, i.w) * al, al);
      }
      ENDHLSL
    }
  }
}
