Shader "SLH/Additive"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Shape", 2D) = "white" {}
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
            // Ground light pools: additive, unlit, instanced. colour.rgb is light, colour.a scales it.
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;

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
                UNITY_FOG_COORDS(1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID (v);
                UNITY_TRANSFER_INSTANCE_ID (v, o);
                o.pos = UnityObjectToClipPos (v.vertex);
                o.uv = TRANSFORM_TEX (v.uv, _MainTex);
                o.color = v.color;
                UNITY_TRANSFER_FOG (o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID (i);
                fixed4 tex = tex2D (_MainTex, i.uv);
                fixed4 c = tex * i.color * _Color;
                c.rgb *= c.a * tex.a;
                // Adding fog colour would brighten distant pools; they simply fade out instead.
                UNITY_APPLY_FOG_COLOR (i.fogCoord, c, fixed4 (0, 0, 0, 0));
                return c;
            }
            ENDCG
        }
    }
}
