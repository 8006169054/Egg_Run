Shader "EggRun/GardenSurface"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Surface texture", 2D) = "white" {}
        _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _Glossiness ("Smoothness", Range(0, 1)) = 0.28
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _EmissionColor;
        half _Glossiness;
        struct Input { float2 uv_MainTex; };
        void surf(Input input, inout SurfaceOutputStandard output)
        {
            output.Albedo = tex2D(_MainTex, input.uv_MainTex).rgb * _Color.rgb;
            output.Emission = _EmissionColor.rgb;
            output.Smoothness = _Glossiness;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
