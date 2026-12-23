Shader "SLH/Detail"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _WindStrength ("Wind strength", Range(0, 0.3)) = 0.085
        _WindSpeed ("Wind speed", Range(0, 4)) = 1.15
        _Emission ("Emission", Range(0, 8)) = 1.6
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200
        CGPROGRAM
        // Instanced: every lantern, tree and rock in the world shares one mesh and one draw call.
        // Vertex channels: colour.rgb = albedo, colour.a = wind weight, uv.x = emission, uv.y = smoothness.
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma multi_compile_instancing
        #pragma target 3.5

        struct Input
        {
            float4 tint;
            float2 surface;
        };

        fixed4 _Color;
        float _WindStrength, _WindSpeed, _Emission;

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT (Input, o);
            o.tint = v.color;
            o.surface = v.texcoord.xy;
            float weight = v.color.a;
            float3 world = mul (unity_ObjectToWorld, v.vertex).xyz;
            float phase = _Time.y * _WindSpeed + world.x * 0.15 + world.z * 0.11;
            float3 offset = float3 (sin (phase), 0, cos (phase * 0.73)) * (sin (phase * 1.7) * 0.5 + 0.5) * _WindStrength * weight;
            v.vertex.xyz += mul ((float3x3)unity_WorldToObject, offset);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = IN.tint * _Color;
            o.Albedo = c.rgb;
            o.Metallic = IN.surface.y * 0.6;
            o.Smoothness = IN.surface.y;
            o.Emission = c.rgb * IN.surface.x * _Emission;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
