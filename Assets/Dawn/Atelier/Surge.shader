Shader "Dawn/Cast rings"
{
    Properties
    {
        [NoScaleOffset] _Echoes("Wind, tide, forge and moon",2D)="black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-38" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZTest LEqual
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _Echoes;
            struct In
            {
                float4 vertex:POSITION;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 pos:SV_POSITION;
                float3 st:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V vert(In v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.st=float3(v.uv,-UnityObjectToViewPos(v.vertex).z);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 ink=tex2D(_Echoes,i.st.xy).rgb;
                float power=smoothstep(.139,1.12,i.st.z)*.91;
                float alpha=max(ink.r,max(ink.g,ink.b))*.49;
                #ifndef UNITY_COLORSPACE_GAMMA
                    ink=GammaToLinearSpace(ink);
                #endif
                return half4(ink*power,alpha*power);
            }
            ENDCG
        }
    }
}
