Shader "SLH/Foliage"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Blades", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.42
        _WindStrength ("Wind strength", Range(0, 0.4)) = 0.17
        _WindSpeed ("Wind speed", Range(0, 4)) = 1.3
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off
        LOD 200
        CGPROGRAM
        // Alpha-tested grass cards. Normals point up so both sides catch the same soft light.
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow alphatest:_Cutoff
        #pragma multi_compile_instancing
        #pragma target 3.5

        struct Input
        {
            float2 uv_MainTex;
            float4 tint;
        };

        sampler2D _MainTex;
        fixed4 _Color;
        float _WindStrength, _WindSpeed;

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT (Input, o);
            o.tint = v.color;
            float weight = v.color.a;
            float3 world = mul (unity_ObjectToWorld, v.vertex).xyz;
            float phase = _Time.y * _WindSpeed + world.x * 0.21 + world.z * 0.17;
            float3 offset = float3 (sin (phase), 0, cos (phase * 0.81)) * _WindStrength * weight;
            v.vertex.xyz += mul ((float3x3)unity_WorldToObject, offset);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D (_MainTex, IN.uv_MainTex);
            o.Albedo = tex.rgb * IN.tint.rgb * _Color.rgb;
            o.Metallic = 0;
            o.Smoothness = 0.06;
            o.Alpha = tex.a;
        }
        ENDCG
    }
    Fallback "Transparent/Cutout/Diffuse"
}
