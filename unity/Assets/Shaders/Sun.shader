Shader "LongWay/Sun" {
  // A little sun in a brass cage: grains that boil, dark seams between them, and a restless crown. Goes down to a coal in the last act
  Properties { _MapA("Albedo", 2D) = "white" {} _HasMaps("Has maps", Float) = 0 _Rad("Radius", Float) = 1.35 _ColHot("Hot", Color) = (1,.86,.55,1) _ColCool("Cool", Color) = (1,.32,.06,1) _Gain("Gain", Float) = 1 _Crown("Crown", Float) = 1 _Seed("Seed", Float) = 0 _Beat("Beat", Float) = 0 _Coal("Coal", Float) = 0 }
  HLSLINCLUDE
  #pragma target 3.5
  #include "Orrery.hlsl"
  TEXTURE2D(_MapA);
  CBUFFER_START(UnityPerMaterial) float4 _MapA_ST; half4 _ColHot, _ColCool; float _HasMaps, _Rad, _Gain, _Crown, _Seed, _Beat, _Coal; CBUFFER_END
  struct V2F { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 c:TEXCOORD1; float2 q:TEXCOORD2; };
  V2F Board(float4 v, float k) { V2F o; o.c = TransformObjectToWorld(float3(0, 0, 0)); float3 f = normalize(_WorldSpaceCameraPos - o.c), r = normalize(cross(float3(0, 1, 0), f)), u = cross(f, r); o.q = v.xy * 2 * k; o.w = o.c + (r * v.x + u * v.y) * 2 * _Rad * k; o.pos = TransformWorldToHClip(o.w); return o; }
  ENDHLSL
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Name "Ball" Tags { "LightMode"="SRPDefaultUnlit" } Cull Off ZWrite On ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      V2F vert(float4 v:POSITION) { return Board(v, 1.05); }
      half4 frag(V2F i, out float depth : SV_Depth) : SV_Target {
        float3 ro = _WorldSpaceCameraPos, rd = normalize(i.w - ro), oc = i.c - ro; float t = dot(oc, rd); float3 q = ro + rd * t - i.c; float perp = length(q), aa = max(fwidth(perp), 1e-4); half al = saturate((_Rad - perp) / aa + .5); clip(al - .004);
        float3 h = q - rd * sqrt(max(_Rad * _Rad - perp * perp, 0)); half3 n = normalize(h); float4 cp = TransformWorldToHClip(i.c + h); depth = cp.z / cp.w;
        #if !UNITY_REVERSED_Z
          depth = depth * .5 + .5;
        #endif
        float a = _GameTime * .05 + _Seed; float3 o = float3(n.x * cos(a) + n.z * sin(a), n.y, n.z * cos(a) - n.x * sin(a)); half3 w = abs(o);
        half slow = TriNoise(o * .33 + _GameTime * .004, w); half warp = TriNoise(o * .8 - _GameTime * .011, w); half cell = 0; { half3 ww = w * w; ww /= dot(ww, 1); float2 k = float2(warp, slow) * .22 + _GameTime * .006; cell = Noise4(o.yz * .92 + k).b * ww.x + Noise4(o.zx * .92 + k + .3).b * ww.y + Noise4(o.xy * .92 + k + .6).b * ww.z; }
        half heat = saturate(.22 + cell * .9 + (slow - .5) * 1.5), spot = smoothstep(.36, .27, slow * .6 + warp * .4); half mu = saturate(dot(n, -rd)); half limb = .35 + .65 * pow(mu, .55);
        half3 c = lerp(_ColCool.rgb, _ColHot.rgb, smoothstep(.25, .85, heat * limb)) * (.55 + 1.6 * heat * heat) * limb * (1 - spot * .35); c += _ColCool.rgb * pow(1 - mu, 2.5) * 1.1;
        if (_HasMaps > .5) { float2 uv = float2(atan2(o.x, -o.z) * .15915494 + .5, asin(clamp(o.y, -1, 1)) * .31830988 + .5); half3 m = SAMPLE_TEXTURE2D_LOD(_MapA, sampler_trilinear_repeat, uv, 0).rgb; c *= .8 + m * .5; }
        c += lerp(_ColHot.rgb, half3(1, .92, .70), .4) * mu * mu * mu * (.75 + .9 * cell);      // the brightest thing on the table: white-hot in the middle, orange only at the rim
        half seam = smoothstep(.46, .30, cell + (warp - .5) * .5); half3 coal = half3(.018, .014, .013) * (.6 + cell) + _ColCool.rgb * half3(1, .55, .35) * seam * seam * (.55 + .35 * sin(_GameTime * .9 + slow * 20)) * 1.5; coal += Env(reflect(rd, n), .5) * .05;
        c = lerp(c * _Gain * (1 + _Beat * .35), coal, _Coal); return half4(max(c, 0), al);
      }
      ENDHLSL
    }
    Pass {
      Name "Crown" Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off ZTest LEqual Blend One One, Zero One
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      V2F vert(float4 v:POSITION) { return Board(v, 5); }
      half4 frag(V2F i) : SV_Target {
        float r = length(i.q), x = r - 1; if (x < -.04 || x > 4) discard; float a = atan2(i.q.y, i.q.x) * .15915494; half f1 = Noise4L(float2(a * 2, x * .10 - _GameTime * .012 + _Seed), 0).r, f2 = Noise4L(float2(a * 5 + .3, x * .22 - _GameTime * .025), 0).g, f3 = Noise4L(float2(a * 13, x * .1 - _GameTime * .03), 0).a;
        half ray = saturate(f1 * 1.3 + f2 * .7 - .55 + (f3 - .5) * .16); half k = exp(-max(x, 0) * lerp(5, 1.5, ray)) * (.25 + 1.5 * ray) + exp(-max(x, 0) * 9) * .9; k *= smoothstep(4, 1.2, x) * smoothstep(-.04, .02, x);
        half3 c = lerp(_ColCool.rgb, _ColHot.rgb, saturate(exp(-max(x, 0) * 2.2) * ray * 1.6)) * k * _Crown * _Gain * .42 * (1 + _Beat * .6); return half4(c * (1 - _Coal * .93), 0);
      }
      ENDHLSL
    }
  }
}
