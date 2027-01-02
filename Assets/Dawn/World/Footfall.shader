Shader "Dawn/Soft Footfall"
{
    Properties
    {
        _Ink ("Contact, centre, half stance, long axis", Vector)=(.38,.14,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-35" "IgnoreProjector"="True" "DisableBatching"="True" }
        // The native quad faces up. No view-dependent billboard or depth write.
        ZWrite Off Cull Back Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float4 _Ink;
            struct Source
            {
                float4 vertex:POSITION;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varying
            {
                float4 vertex:SV_POSITION;
                float3 ground:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varying vert(Source v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varying o;
                UNITY_INITIALIZE_OUTPUT(Varying,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // The local Z of the quad has unit length and points down. On
                // a near pass the parent suit can fold up to the chest pivot.
                // Fade in the first 0.2% of that motion to stay on the floor.
                float vertical=abs(unity_ObjectToWorld[1][2]);
                float onFloor=saturate((vertical-.998)*500);
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.ground=float3(v.uv*2-1,onFloor);
                return o;
            }
            float4 frag(Varying i):SV_Target
            {
                float2 uv=i.ground.xy;
                float rim=saturate(1-dot(uv,uv));
                float2 sole=float2(abs(uv.x)-_Ink.z,uv.y*_Ink.w);
                float foot=saturate(1-11*dot(sole,sole));
                float a=i.ground.z*(_Ink.x*rim*rim+_Ink.y*foot*foot);
                return float4(.009,.018,.033,1)*a;
            }
            ENDCG
        }
    }
}
