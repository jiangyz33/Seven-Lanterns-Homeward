Shader "Dawn/Gold lotus"
{
    Properties
    {
        [NoScaleOffset] _Lotus("Gilded petals",2D)="black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-42" "RenderType"="Transparent" "IgnoreProjector"="True" }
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
            sampler2D _Lotus;
            struct In
            {
                float4 vertex:POSITION;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 pos:SV_POSITION;
                float2 q:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V vert(In v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.q=2*v.uv-1;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float r=length(i.q);
                float3 gold=tex2D(_Lotus,float2(.499,.514)+i.q*float2(.498,.484)).rgb;
                float w=clamp(fwidth(r),.001,.013);
                float rim=1-smoothstep(.002,.004+w,abs(r-.994));
                float veil=exp2(-38*max(0,.952-r));
                float pulse=.79+.115*cos(_Time.y*2.48-10.5*r);
                float3 light=gold*pulse+float3(1,.719,.256)*(.61*rim+.085*veil);
                float alpha=.23*gold.r+.22*rim+.053*veil;
                #ifndef UNITY_COLORSPACE_GAMMA
                    light=GammaToLinearSpace(light);
                #endif
                return half4(light,alpha);
            }
            ENDCG
        }
    }
}
