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
            float3 worldPos;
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
            // What glows breathes a little, each part after its own place, so that no two lamps flick together: a flame
            // in a lantern box is never quite still (2026-12-26). Only what glows at all breathes.
            float still = sin (_Time.y * 2.3 + IN.worldPos.x * 1.9 + IN.worldPos.z * 2.7) * sin (_Time.y * 5.1 + IN.worldPos.x * 3.1);
            float breath = lerp (1.0, 0.93 + 0.07 * still, saturate (IN.surface.x * 2.0));
            o.Albedo = c.rgb;
            o.Metallic = IN.surface.y * 0.6;
            o.Smoothness = IN.surface.y;
            o.Emission = c.rgb * IN.surface.x * _Emission * breath;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
