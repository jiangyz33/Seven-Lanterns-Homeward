Shader "SLH/Water"
{
    Properties
    {
        _Color ("Shallow color", Color) = (0.10, 0.42, 0.50, 0.72)
        _DeepColor ("Deep tint", Color) = (0.02, 0.12, 0.22, 1)
        _Noise ("Noise", 2D) = "white" {}
        _Speed ("Speed", Range(0, 1)) = 0.25
        _Shimmer ("Shimmer", Range(0, 1)) = 0.6
        _Glossiness ("Smoothness", Range(0, 1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0

        struct Input
        {
            float3 worldPos;
            float3 viewDir;
        };

        sampler2D _Noise;
        fixed4 _Color, _DeepColor;
        float _Speed, _Shimmer, _Glossiness;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz * 0.09;
            float t = _Time.y * _Speed;
            float a = tex2D (_Noise, p + float2 (t * 0.11, t * 0.07)).r;
            float b = tex2D (_Noise, p * 1.9 - float2 (t * 0.09, -t * 0.13)).g;
            float h = a * 0.65 + b * 0.35;
            float lines = smoothstep (0.54, 0.63, h) * smoothstep (0.8, 0.7, h);
            float fresnel = pow (1 - saturate (dot (normalize (IN.viewDir), float3 (0, 1, 0))), 2.2);
            o.Albedo = lerp (_Color.rgb, _DeepColor.rgb, 0.35) + lines * 0.22;
            o.Metallic = 0;
            o.Smoothness = _Glossiness;
            o.Alpha = saturate (_Color.a + fresnel * 0.25);
            o.Emission = _Color.rgb * (lines * _Shimmer * 0.6 + fresnel * 0.2);
        }
        ENDCG
    }
    Fallback "Transparent/Diffuse"
}
