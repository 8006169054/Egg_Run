Shader "Egg/Toon" {
  Properties { _Color ("Color", Color) = (1,1,1,1) _Glow ("Glow", Float) = 0 _Tile ("Ground tiles", Float) = 0 _Fog ("Fog", Float) = 1 _Fade ("See-through", Float) = 0 }
  SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
      Tags { "LightMode"="ForwardBase" }
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #include "UnityCG.cginc"
      #include "AutoLight.cginc"
      #include "Curve.cginc"
      fixed4 _Color; float _Glow, _Tile, _Fog, _Fade; float4 _SkyCol; float _Dim; // sky colour and darkness are set by Game.Mood
      struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; fixed3 c : COLOR0; SHADOW_COORDS(2) float2 tile : TEXCOORD3; };
      v2f vert (appdata_full v) {
        v2f o;
        o.c = v.color.rgb * _Color.rgb;
        o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.tile = o.w.xz; // the pattern follows the road
        if (_Fog > 0) { o.w = Bent(o.w); v.vertex = mul(unity_WorldToObject, float4(o.w, 1)); }
        o.pos = UnityWorldToClipPos(o.w);
        o.n = UnityObjectToWorldNormal(v.normal);
        TRANSFER_SHADOW(o);
        return o;
      }
      fixed4 frag (v2f i) : SV_Target {
        if (_Fade > 0) { float2 q = floor(i.pos.xy); clip(frac((q.x + q.y) / 2) - 0.25); }
        float3 n = normalize(i.n), view = normalize(_WorldSpaceCameraPos - i.w);
        float lit = saturate(dot(n, _WorldSpaceLightPos0.xyz) * 0.6 + 0.4) * lerp(0.45, 1, SHADOW_ATTENUATION(i));
        float3 c = i.c;
        // ground: checker plus a small raised-looking square in each tile
        float2 cell = floor(i.tile / 2), f = abs(frac(i.tile / 2) - 0.5);
        float check = fmod(abs(cell.x + cell.y), 2);
        // each tile carries four raised pads with a lit and a shaded edge
        float2 s = frac(i.tile) - 0.5, e = abs(s);
        float pad = step(max(e.x, e.y), 0.27), edge = pad * step(0.21, max(e.x, e.y));
        float side = e.x > e.y ? -s.x : s.y;
        c *= 1 + _Tile * (0.05 * pad - 0.07 * check - 0.05 * step(0.47, max(f.x, f.y)) + edge * (side > 0 ? 0.14 : -0.16));
        float3 col = c * lerp(float3(0.42, 0.50, 0.74), float3(1.20, 1.13, 0.98), lit);
        float rim = pow(1 - saturate(dot(n, view)), 3);
        col += rim * 0.22 * (1 - _Tile);
        float3 h = normalize(view + _WorldSpaceLightPos0.xyz);
        col += pow(saturate(dot(n, h)), 40) * 0.25 * (1 - _Tile);
        col *= 1 - _Dim;
        col = lerp(col, c * 1.25 + rim * 0.5, _Glow);
        float fog = _Fog * saturate((distance(_WorldSpaceCameraPos, i.w) - 36) / 44);
        return fixed4(lerp(col, _SkyCol.rgb, fog), 1);
      }
      ENDCG
    }
    Pass {
      Tags { "LightMode"="ShadowCaster" }
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile_shadowcaster
      #include "UnityCG.cginc"
      #include "Curve.cginc"
      struct v2f { V2F_SHADOW_CASTER; };
      v2f vert (appdata_base v) { v2f o; v.vertex = mul(unity_WorldToObject, float4(Bent(mul(unity_ObjectToWorld, v.vertex).xyz), 1)); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
      float4 frag (v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
      ENDCG
    }
  }
}
