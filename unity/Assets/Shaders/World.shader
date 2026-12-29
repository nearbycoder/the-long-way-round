Shader "LongWay/World" {
  // A true sphere drawn on one quad: enamel over copper, turning, with air round it. Maps are equirect, or painted here from noise when there are none
  Properties {
    _MapA("Albedo", 2D) = "white" {} [NoScaleOffset] _MapN("Normal", 2D) = "bump" {} [NoScaleOffset] _MapM("R rough G ao B metal A glow", 2D) = "black" {}
    _HasMaps("Has maps", Float) = 0  _Kind("Pattern 0 rock 1 land 2 bands 3 ice 4 copper", Float) = 0
    _ColA("Colour A", Color) = (.1,.35,.4,1) _ColB("Colour B", Color) = (.9,.8,.6,1) _ColC("Wire", Color) = (.9,.65,.3,1)
    _Air("Air", Color) = (.3,.6,1,1) _AirK("Air strength", Float) = 1 _Sss("Subsurface", Color) = (0,0,0,0) _GlowCol("Glow", Color) = (1,.7,.3,1)
    _Rad("Radius", Float) = 1 _Spin("Spin", Float) = 0 _Pole("Pole", Vector) = (.25,.95,-.2,0) _Lit("Lit 0 lost 1 found", Float) = 1 _RingR("Rings inner outer tilt", Vector) = (0,0,0,0) _Coat("Clear coat", Float) = 1 _Flash("Flash", Float) = 0 _Seed("Seed", Float) = 0
  }
  HLSLINCLUDE
  #pragma target 3.5
  #include "Orrery.hlsl"
  TEXTURE2D(_MapA); TEXTURE2D(_MapN); TEXTURE2D(_MapM); SAMPLER(sampler_MapA);
  CBUFFER_START(UnityPerMaterial)
    float4 _MapA_ST; half4 _ColA, _ColB, _ColC, _Air, _Sss, _GlowCol; float4 _Pole, _RingR; float _HasMaps, _Kind, _AirK, _Rad, _Spin, _Lit, _Coat, _Flash, _Seed;
  CBUFFER_END
  struct V2F { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 c:TEXCOORD1; };
  V2F Board(float4 v, float k) {
    V2F o; o.c = TransformObjectToWorld(float3(0, 0, 0)); float3 f = normalize(_WorldSpaceCameraPos - o.c), r = normalize(cross(float3(0, 1, 0), f)), u = cross(f, r);
    o.w = o.c + (r * v.x + u * v.y) * 2 * _Rad * k; o.pos = TransformWorldToHClip(o.w); return o;
  }
  float3 Hit(V2F i, out float perp, out float3 rd) { float3 ro = _WorldSpaceCameraPos; rd = normalize(i.w - ro); float3 oc = i.c - ro; float t = dot(oc, rd); float3 q = ro + rd * t - i.c; perp = length(q); float h = sqrt(max(_Rad * _Rad - perp * perp, 0)); return (q - rd * h); }
  ENDHLSL
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass { // the ball
      Name "Ball" Tags { "LightMode"="SRPDefaultUnlit" } Cull Off ZWrite On ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      V2F vert(float4 v:POSITION) { return Board(v, 1.08); }
      // pattern height in x, colour mix in y, wire mask in z, glow in w
      float4 Pattern(float3 p, half3 n) {
        float3 q = p + _Seed; half big = TriNoise(q * .21, n), mid = TriNoise(q * .63 + .4, n), fine = TriNoise(q * 2.1, n);
        if (_Kind > 3.5) { float k = big * .6 + mid * .5; float w = abs(k - .55); return float4(k * .7 + fine * .3, smoothstep(.45, .62, k), smoothstep(.022, .010, w), 0); }
        if (_Kind > 2.5) { float cr = abs(mid - .5) + abs(big - .5) * .4; return float4(fine * .4 + mid * .6, saturate(p.y * .5 + .5 + (mid - .5) * .6), smoothstep(.035, .0, cr) * .35, 0); }
        if (_Kind > 1.5) { float y = p.y * 3.1 + (big - .5) * 1.3 + (mid - .5) * .35; float b = sin(y * 2.4) * .5 + .5, w = abs(frac(y * .764) - .5); return float4(b * .3 + fine * .25, smoothstep(.25, .75, b + (fine - .5) * .3), smoothstep(.055, .025, w), 0); }
        if (_Kind > .5) { float k = big * .65 + mid * .45; return float4(max(k, .55) + fine * .08, smoothstep(.548, .56, k), smoothstep(.020, .008, abs(k - .553)), smoothstep(.72, .80, fine) * step(.56, k)); }
        float cr = 1 - smoothstep(0, .06, abs(mid - .5)); return float4(mid * .6 + fine * .5 - cr * .3, big * 1.4 - .2, 0, cr);
      }
      half4 frag(V2F i, out float depth : SV_Depth) : SV_Target {
        float perp; float3 rd, h = Hit(i, perp, rd); float aa = max(fwidth(perp), 1e-4); half al = saturate((_Rad - perp) / aa + .5); clip(al - .004);
        half3 n = normalize(h); float3 P = i.c + h; float4 cp = TransformWorldToHClip(P); depth = cp.z / cp.w;
        #if !UNITY_REVERSED_Z
          depth = depth * .5 + .5;
        #endif
        // turn into the world's own frame
        float3 py = normalize(_Pole.xyz), px = normalize(cross(py, float3(0, 0, -1))), pz = cross(px, py); float cs = cos(_Spin), sn = sin(_Spin); float3 bx = px * cs + pz * sn, bz = pz * cs - px * sn;
        float3 o = float3(dot(n, bx), dot(n, py), dot(n, bz)); half3 T = normalize(cross(py, n) + 1e-4), B = cross(n, T);
        half3 albedo; half rough, metal, ao, glow; half3 N = n;
        float u0 = atan2(o.x, -o.z) * .15915494 + .5, u1 = frac(u0 + .5) - .5; float2 uv = float2(fwidth(u0) <= fwidth(u1) + 1e-5 ? u0 : u1, asin(clamp(o.y, -1, 1)) * .31830988 + .5);
        if (_HasMaps > .5) {
          float2 dx = ddx(uv), dy = ddy(uv); half4 a = SAMPLE_TEXTURE2D_GRAD(_MapA, sampler_trilinear_repeat, uv, dx, dy), m = SAMPLE_TEXTURE2D_GRAD(_MapM, sampler_trilinear_repeat, uv, dx, dy); half3 t = Unpack3(SAMPLE_TEXTURE2D_GRAD(_MapN, sampler_trilinear_repeat, uv, dx, dy), 1.25);
          albedo = a.rgb; rough = m.r; ao = m.g; metal = m.b; glow = m.a; N = normalize(T * t.x + B * t.y + n * t.z);
        } else {
          float4 p0 = Pattern(o, abs(o)); float e = .018; float3 oT = float3(dot(T, bx), dot(T, py), dot(T, bz)), oB = float3(dot(B, bx), dot(B, py), dot(B, bz));
          float hx = Pattern(o + oT * e, abs(o)).x + Pattern(o + oT * e, abs(o)).z * .5, hy = Pattern(o + oB * e, abs(o)).x + Pattern(o + oB * e, abs(o)).z * .5, h0 = p0.x + p0.z * .5;
          N = normalize(n - (T * (hx - h0) + B * (hy - h0)) / e * .045 * _T02 * (_Kind > 1.5 && _Kind < 3.5 ? .5 : 1));
          half grain = TriNoise(o * 3.7, abs(o)); albedo = lerp(_ColA.rgb, _ColB.rgb, saturate(p0.y)) * (.72 + .56 * grain); albedo = lerp(albedo, _ColC.rgb, p0.z); metal = p0.z; rough = lerp(.16 + .5 * grain * (1 - saturate(p0.y) * .4), .28, p0.z); ao = saturate(.55 + p0.x * .75); glow = p0.w;
        }
        Surf s = NewSurf(P, N, albedo); s.v = -rd; s.rough = rough; s.metal = metal; s.ao = ao; s.rim = .9; s.sss = _Sss.a; s.sssCol = _Sss.rgb; s.emit = 0;
        half3 toS = normalize(_SunPos.xyz - P); half day = dot(n, toS), night = smoothstep(.15, -.25, day);
        half pulse = .8 + .2 * sin(_GameTime * 1.7 + _Seed * 9); s.emit = _GlowCol.rgb * glow * _GlowCol.a * lerp(.35, 1, night) * pulse * 2.2;
        half sh1 = SunShadow(P, _SunPos.xyz), sh2 = 1; if (_Sun2Col.r + _Sun2Col.b > .001) sh2 = SunShadow(P, _Sun2Pos.xyz);
        if (_RingR.y > 0) { half3 ax = normalize(half3(_RingR.zw, -1)); float den = dot(toS, ax), tt = -dot(h, ax) / (abs(den) < 1e-3 ? 1e-3 : den); float rr = length(h + toS * tt); sh1 *= 1 - .72 * _T05 * step(0, tt) * smoothstep(_RingR.x - .1, _RingR.x + .1, rr) * smoothstep(_RingR.y + .1, _RingR.y - .1, rr) * (.7 + .3 * sin(rr * 24)); }
        half3 c = OrreryLitS(s, sh1, sh2);
        // fired enamel: a clear, hard coat over everything, and light bouncing up from the glass
        half nv = saturate(dot(n, s.v)), cf = (.045 + .955 * pow(1 - nv, 5)) * _Coat; half3 R = reflect(-s.v, normalize(lerp(n, N, .25))); c += (Env(R, .04) + Room(R, 1.5) * 1.3) * cf * .9 * lerp(1, ao, .4);
        half3 H = normalize(s.v + toS); c += _SunCol.rgb * sh1 * pow(saturate(dot(n, H)), 420) * _Coat * 2.2 * saturate(day * 4);
        c += albedo * (_SunCol.rgb * .055 + _TintKey.rgb * .05) * saturate(-n.z) * ao + _Air.rgb * _T09 * _AirK * pow(1 - nv, 2.6) * (.10 + .95 * saturate(day * .8 + .35)) * _SunCol.rgb * .17;
        half3 dead = (albedo * .010 + _TintRim.rgb * pow(1 - nv, 3) * .17 * _T09 + Env(R, .2) * cf * .25); c = lerp(dead, c, _Lit); c += _GlowCol.rgb * _Flash * (.15 + pow(1 - nv, 2) * 1.6);
        return half4(max(c, 0), al);
      }
      ENDHLSL
    }
    Pass { // the air round it
      Name "Air" Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off ZTest LEqual Blend One One, Zero One
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      V2F vert(float4 v:POSITION) { return Board(v, 1.7); }
      half4 frag(V2F i) : SV_Target {
        float perp; float3 rd, h = Hit(i, perp, rd); float x = perp / _Rad - 1; float aa = fwidth(perp) / _Rad; if (x > .7) discard;
        float3 q = i.w - i.c; q -= rd * dot(q, rd); half3 n = q / max(length(q), 1e-4), toS = normalize(_SunPos.xyz - i.c); half day = saturate(dot(n, toS) * .75 + .4);
        half k = exp(-max(x, 0) * 10) * smoothstep(.7, .2, x) * smoothstep(-aa * 2, aa, x) * lerp(1, 0, saturate(-x * 40)); half3 c = _Air.rgb * _SunCol.rgb * k * day * day * .16 * _AirK * _T09 * _Lit;
        c += _GlowCol.rgb * _Flash * exp(-max(x, 0) * 5) * smoothstep(-aa, aa, x) * smoothstep(.7, .1, x) * .8;
        return half4(c, 0);
      }
      ENDHLSL
    }
  }
}
