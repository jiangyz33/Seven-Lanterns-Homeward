Shader "Dawn/Lune"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Silver",2D)="white" {}
        [NoScaleOffset] _HighAir("Clouds",2D)="black" {}
    }
    SubShader
    {
        Tags { "Queue"="Geometry+504" "RenderType"="Transparent" "IgnoreProjector"="True" }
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
            sampler2D _MainTex,_HighAir;
            struct Shape
            {
                float4 vertex:POSITION;
                float4 color:COLOR;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Sky
            {
                float4 pos:SV_POSITION;
                float4 tint:COLOR;
                float2 q:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Sky vert(Shape v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Sky o;UNITY_INITIALIZE_OUTPUT(Sky,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.q=(v.uv-.5)*3.64;
                o.tint=v.color;
                return o;
            }
            half4 frag(Sky i):SV_Target
            {
                float r=length(i.q);
                float edge=max(.0015,fwidth(r)*.55);
                float disk=1-smoothstep(1-edge,1+edge,r);
                float halo=exp(-abs(r-1)*4.89)*(1-smoothstep(1.4,1.795,r));
                float3 moon=tex2D(_MainTex,float2(.496,.504)+i.q*.464).rgb;
                float2 wind=i.q*float2(.127,.34)+float2(.492-_Time.y*.0027,.3);
                float clouds=tex2D(_HighAir,wind).r*(1-smoothstep(-.69,.19,i.q.y));
                float pearl=dot(moon,float3(.3,.59,.11));
                float3 surface=saturate(moon*.46+pearl*.57+.016)*i.tint.rgb;
                surface=lerp(surface,surface*.8+float3(.035,.037,.123),clouds);
                float3 color=(surface*1.075+halo*.078)*disk+
                    i.tint.rgb*halo*(1-disk)*(.31-.091*clouds);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color=GammaToLinearSpace(color);
                #endif
                return half4(color,disk*.946);
            }
            ENDCG
        }
    }
}
