Shader "Dawn/Glimmer"
{
    Properties
    {
        _Near ("Clearance", Float) = .25
        _Far ("Full colour", Float) = 2.5
        _Density ("Density", Range(0,1)) = .86
    }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct In
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 pos : SV_POSITION;
                float3 rgb : COLOR;
                float z : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float _Near, _Far, _Density;
            V vert(In v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                UNITY_INITIALIZE_OUTPUT(V,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                // View distance interpolates correctly across a large burst
                // or arc, including triangles that cross the near plane.
                o.z=-UnityObjectToViewPos(v.vertex).z;
                o.rgb=v.color.rgb*1.13;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.rgb=GammaToLinearSpace(o.rgb);
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float alpha=smoothstep(_Near, _Far, i.z)*_Density;
                return half4(i.rgb,alpha);
            }
            ENDCG
        }
    }
}
