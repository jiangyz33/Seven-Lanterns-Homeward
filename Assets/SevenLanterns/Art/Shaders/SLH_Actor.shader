Shader "SLH/Actor"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Emission ("Emission", Range(0, 8)) = 1.5
        // A blow lights the whole body white for a moment; 0 is an actor that was not just struck.
        _Flash ("Hit flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200
        CGPROGRAM
        // Enemies and weapons: one tint per actor drives every state colour.
        // Vertex channels: colour.rgb = albedo, colour.a = emission, uv.x = metallic, uv.y = smoothness.
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.5

        struct Input
        {
            float4 color : COLOR;
            float2 material;
        };

        fixed4 _Color;
        float _Emission;
        float _Flash;

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT (Input, o);
            o.material = v.texcoord.xy;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = IN.color * _Color;
            // The flash bleaches the body halfway and adds a white heat of its own, enough to bloom and no more: the
            // creature stays legible as itself while it lights up.
            o.Albedo = lerp(c.rgb, fixed3(1, 1, 1), _Flash * 0.3);
            o.Metallic = IN.material.x;
            o.Smoothness = IN.material.y;
            o.Emission = IN.color.rgb * IN.color.a * _Emission * _Color.rgb + fixed3(1, 1, 1) * _Flash * 0.5;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
