Shader "Dawn/Lightbrush"
{
    Properties
    {
        [NoScaleOffset] _Tuft("Brush fibres",2D)="white" {}
        [NoScaleOffset] _Plume("Spindrift",2D)="white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-33" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _Tuft,_Plume;
            struct In
            {
                float4 vertex:POSITION;
                float4 tint:COLOR;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 pos:SV_POSITION;
                float4 tint:COLOR;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Pixel vert(In v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;UNITY_INITIALIZE_OUTPUT(Pixel,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.tint=float4(v.tint.rgb,smoothstep(.154,.662,-UnityObjectToViewPos(v.vertex).z));
                // The small filigree on a held lantern also expands across
                // the ward. Fade that geometry before it can eclipse the floor.
                if(v.uv.x< -6.0)
                {
                    float span=length(unity_ObjectToWorld._m00_m10_m20);
                    o.tint.a*=1-.939*smoothstep(1.24,2.82,span);
                }
                else if(v.uv.x< -2.0)
                    o.tint.a*=lerp(.139,.644,smoothstep(.54,3.36,-UnityObjectToViewPos(v.vertex).z));
                o.uv=v.uv;
                return o;
            }
            half4 frag(Pixel i):SV_Target
            {
                float3 color=i.tint.rgb;
                float coverage=1;
                float absorb=.936;
                if(i.uv.y>1.5)
                {
                    float u=i.uv.x;
                    float v=i.uv.y-3;
                    float taper=saturate(u*(1-u)*16);
                    float2 st=float2(.064+.872*u,.499+(v-.5)*.13);
                    float tuft=tex2D(_Tuft,st).a;
                    float mist=tex2D(_Plume,float2(.157+u*.686,.644-.276*v)).a;
                    float d=v-.13+.12*(.51-mist);
                    float streak=exp2(-57*d*d);
                    float tail=exp2(-1.78*abs(d));
                    float filament=exp2(-104*abs(d-.741+mist*.237));
                    coverage=(.79*streak+.52*tail+.46*tuft+.35*filament+.44*mist)*taper;
                    coverage*=smoothstep(-.6,-.13,v)*(1-smoothstep(1.11,2.36,v));
                    float3 vivid=saturate((color-.53)*1.92+.38);
                    color=lerp(vivid*.91,color*1.06,tail);
                    color=lerp(color,float3(1,.997,.852),streak*.876);
                    absorb=.22+.65*streak;
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    color=GammaToLinearSpace(color);
                #endif
                return half4(color*(i.tint.a*coverage),saturate(i.tint.a*coverage*absorb));
            }
            ENDCG
        }
    }
}
