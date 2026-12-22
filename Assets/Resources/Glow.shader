// Soft light around something: a square that always faces the camera, with rays that turn slowly and a gentle pulse.
Shader "Egg/Glow" {
  Properties { _Color ("Color", Color) = (1,1,1,1) _Rays ("Rays", Float) = 8 }
  SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      #include "Curve.cginc"
      fixed4 _Color; float _Rays;
      struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
      v2f vert (appdata_base v) {
        v2f o;
        float size = length(unity_ObjectToWorld._m00_m10_m20);
        float3 mid = mul(UNITY_MATRIX_V, float4(Bent(mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz), 1)).xyz;
        o.pos = mul(UNITY_MATRIX_P, float4(mid + float3(v.vertex.xy * size, 0), 1));
        o.p = v.vertex.xy * 2;
        return o;
      }
      fixed4 frag (v2f i) : SV_Target {
        float r = length(i.p), a = atan2(i.p.y, i.p.x);
        float ray = 0.5 + 0.5 * sin(a * _Rays + _Time.y * 0.9);
        float soft = saturate(1 - r); // 1 in the middle, 0 at the rim
        float light = soft * 1.5 * (0.55 + 0.45 * ray) * (0.9 + 0.1 * sin(_Time.y * 3));
        float3 c = lerp(_Color.rgb, float3(1, 1, 1), saturate(soft - 0.45) * 0.8);
        return fixed4(c, saturate(light));
      }
      ENDCG
    }
  }
}
