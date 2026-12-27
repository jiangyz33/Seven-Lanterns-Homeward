// A soft glow that always faces the eye: the light about a lamp, a flame or a flying bolt. Additive, unlit and
// instanced, drawn from the light-pool texture. It breathes a little, each after its own place, so that no two lamps
// flick together. colour.rgb is the light, colour.a scales it; _Breath is how far it breathes (0 none).
Shader "SLH/Halo"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Shape", 2D) = "white" {}
        _Breath ("Breath", Range(0, 1)) = 0.16
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend One One
        Cull Off
        Lighting Off
        ZWrite Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Breath;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float breath : TEXCOORD2;
                UNITY_FOG_COORDS(1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID (v);
                UNITY_TRANSFER_INSTANCE_ID (v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO (o);
                // The quad is stood about the origin of its own object, across the eye's way, and is set in the eye's
                // own space, where right and up are given and not read out of a matrix: its x runs to the eye's right
                // and its y up the eye, each as wide as the object is scaled. The object's own turn is nothing to it.
                // (A first version took right and up for rows of the view matrix and drew nothing that could be seen:
                // 2026-12-26.)
                float4 centre = mul (UNITY_MATRIX_MV, float4 (0, 0, 0, 1));
                float across = length (unity_ObjectToWorld._m00_m10_m20), upward = length (unity_ObjectToWorld._m01_m11_m21);
                float4 inView = centre + float4 (v.vertex.x * across, v.vertex.y * upward, 0, 0);
                o.pos = mul (UNITY_MATRIX_P, inView);
                o.uv = TRANSFORM_TEX (v.uv, _MainTex);
                o.color = v.color;
                // The breath: two slow beats against each other, phased by where the glow stands.
                float4 place = mul (unity_ObjectToWorld, float4 (0, 0, 0, 1));
                float phase = place.x * 1.9 + place.z * 2.7;
                float still = sin (_Time.y * 2.3 + phase) * sin (_Time.y * 5.1 + place.x * 3.1);
                o.breath = 1.0 - _Breath + _Breath * still;
                UNITY_TRANSFER_FOG (o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID (i);
                fixed4 tex = tex2D (_MainTex, i.uv);
                fixed4 c = tex * i.color * _Color;
                c.rgb *= c.a * tex.a * i.breath;
                // Adding fog colour would brighten distant glows; they simply fade out instead.
                UNITY_APPLY_FOG_COLOR (i.fogCoord, c, fixed4 (0, 0, 0, 0));
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
