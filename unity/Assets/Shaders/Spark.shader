Shader "LongWay/Spark" {
  // One quad, many drawings: sparks, glints, rings on the glass, shards of ice, steam, engraved marks. b.x says which
  Properties { [Enum(UnityEngine.Rendering.CompareFunction)] _ZT ("ZTest", Float) = 4 }
  SubShader { Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass { Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off ZTest [_ZT]
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Pieces.hlsl"
      struct A { float3 p : POSITION; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float3 ax : TEXCOORD2; float4 c : TEXCOORD3; };
      struct V { float4 pos : SV_POSITION; float4 a : TEXCOORD0; nointerpolation float4 b : TEXCOORD1; half4 c : TEXCOORD2; float3 w : TEXCOORD3; float px : TEXCOORD4; nointerpolation float3 ax : TEXCOORD5; };
      V vert(A i) {
        V o; int ty = (int)(i.b.x + .5); float3 w; float upx = UnitsPerPx(TransformWorldToHClip(i.p).w); float hs = length(i.a.xy) / 1.4142; float fat = 1; half dim = 1;
        if (ty == 1) { float3 ax = i.ax; float L = length(ax); ax /= max(L, 1e-4); float3 sd = normalize(cross(ax, _WorldSpaceCameraPos - i.p)); float hw = max(hs, upx * 1.1); dim = saturate(hs / hw + .3); w = i.p + sd * i.a.z * hw + ax * (i.a.w * (L * .5 + hw)); o.px = hw / upx; }
        else if (ty >= 10) { w = i.p + float3(i.a.xy, 0); o.px = hs / upx; }
        else { float mn = ty == 0 || ty == 2 ? 1.6 : .8; fat = max(1, upx * mn / max(hs, 1e-5)); dim = 1 / fat; w = i.p + (CamRight() * i.a.x + CamUp() * i.a.y) * fat; o.px = hs * fat / upx; }
        o.pos = TransformWorldToHClip(w); o.w = w; o.a = i.a; o.b = i.b; o.c = half4(i.c.rgb, i.c.a * dim); o.ax = i.ax; return o;
      }
      half Aa(float d, float px) { return saturate(.5 - d * px); }
      half4 frag(V i) : SV_Target {
        int ty = (int)(i.b.x + .5); float2 q = i.a.zw; float r = length(q); half3 c = i.c.rgb; half a = i.c.a; float k = i.b.y, sd = i.b.z, k2 = i.b.w; float px = max(i.px, .5);
        if (ty == 0) { half g = saturate(1 - r); return half4(c * a * (g * g * .55 + exp(-r * r * 26) * 1.2 * g), 0); }                                       // soft glow
        if (ty == 1) { half g = saturate(1 - q.x * q.x), h = saturate((q.y + 1) * .5); return half4(c * a * (g * g) * h * h * saturate((1 - q.y) * 5) * 1.6, 0); }             // spark: hot head, thin tail
        if (ty == 2) { float2 z = abs(q); half s = saturate(1 - r); half g = s * s * (.06 / (z.x * z.y * 9 + .035) * .22) + exp(-r * r * 60) * 1.4; return half4(c * a * g, 0); }                     // four-point glint
        if (ty == 3) {                                                                                                                                       // steam
          half n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, q * .16 + sd).r * .65 + SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, q * .4 - sd + _GameTime * .03).g * .35; half g = saturate(1 - r - (n - .35) * k * 1.2); g = g * g * (3 - 2 * g) * a; half li = saturate(dot(normalize(_SunPos.xyz - i.w).xy, q) * .5 + .7); return half4(c * g * li, g * k2); }
        if (ty == 4) {                                                                                                                                       // a shard of loose ice: three facets, light comes through and throws glitter
          float an = sd * 40; float2 p = float2(q.x * cos(an) - q.y * sin(an), q.x * sin(an) + q.y * cos(an)) * 1.25; float h1 = H11(sd), h2 = H11(sd + 3); float d = max(max(dot(p, float2(.96, .28)) - .5 - h1 * .2, dot(p, float2(-.8, .6)) - .42), max(dot(p, float2(-.5, -.86)) - .6 - h2 * .3, dot(p, float2(.7, -.71)) - .55));
          half cov = Aa(d, px); float2 l = normalize(_SunPos.xy - i.w.xy); half f = p.x * .8 > p.y * .6 ? .9 : (p.x > -p.y ? .45 : .2); half fl = pow(saturate(sin(k * 26 + sd * 60 + (f * 9)) * .5 + .5), 14); half3 col = lerp(half3(.12, .4, .9), half3(.8, .95, 1), f) * (.35 + .6 * SunFall(i.w)) * max(SunHue(), .15) + fl * 5 * half3(.8, .95, 1); half gl = saturate(1 - r); return half4((col * cov + half3(.2, .5, 1) * gl * gl * gl * .35) * c * a, cov * a); }
        if (ty == 5) { float2 z = abs(q); half g = exp(-z.y * z.y * 900) * saturate(1 - z.x) + exp(-z.x * z.x * 900) * saturate(1 - z.y); return half4(c * a * (g * .8 + exp(-r * r * 30)), 0); }           // long flare cross
        if (ty == 10) { half w = max(k2, .7 / px); float d = abs(r - (1 - w * 2.2)); half g = exp(-d * d / (w * w) * 2.5); half tr = saturate(1 - (1 - r) * 1.6) * saturate((1 - r) / (w * 4)) * .22; half n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_trilinear_repeat, q * .4 + sd).r; return half4(c * a * (g + tr * k) * (.6 + n * .7) * step(r, 1), 0); }         // ring running out over the glass
        if (ty == 11) { half g = saturate(1 - r * r); return half4(c * a * g * g, 0); }                                                                                 // pool of light
        if (ty == 12) { half g = Aa(r - .55, px); half e = Aa(abs(r - .72) - .05, px) * k; return half4(c * a * (g + e) + c * a * exp(-r * r * 5) * .28 * saturate(1 - r), a * g * .0); }              // engraved dot
        if (ty == 13) { float2 z = abs(q); half g = Aa((z.x - .8), px) * exp(-Sqr(z.y * 1.6)); return half4(c * a * g * step(z.y, .98), 0); }                                             // tick
        if (ty == 14) { half g = saturate(1 - abs(q.x)) ; return half4(c * a * g * g * saturate(1 - abs(q.y)), 0); }
        if (ty == 15) { float an = atan2(q.x, q.y) / 6.28318 + .5; half w = max(k2, .7 / px); float d = abs(r - (1 - w * 2)); half g = exp(-d * d / (w * w) * 2.5); float b = frac(sd - an + 1); g *= exp(-b * k); return half4(c * a * g * step(r, 1), 0); }                                    // light that runs along a ring: sd head 0..1, k how short
        if (ty == 16) { half w = max(k2, .7 / px); float d = abs(r - (1 - w * 2)); half g = Aa(d - w * .55, px); float an = frac(atan2(q.x, q.y) / 6.28318 + 1); return half4(c * a * g * step(an, k), 0); }                                                                             // arc: k is how much of the circle, clockwise from the top
        if (ty == 17) { half n = SAMPLE_TEXTURE2D(_CausTex, sampler_trilinear_repeat, q * .22 + sd + _GameTime * .04).r; half g = saturate(1 - r); return half4(c * a * n * n * g * g * 3, 0); }     // caustic light under ice
        return 0;
      }
      ENDHLSL
    }
  }
}
