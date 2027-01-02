Shader "Dawn/White silk"
{
    Properties
    {
        _Hour ("Lake hour",Float)=0
        [NoScaleOffset] _Relief ("Relief",2DArray)="" {}
        [NoScaleOffset] _Pigment ("Pigment",2DArray)="" {}
        [NoScaleOffset] _CloudSea ("Peaks",2D)="gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-72" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #define DELTA_SKY
            #include "Delta.cginc"
            UNITY_DECLARE_TEX2DARRAY(_Relief);
            UNITY_DECLARE_TEX2DARRAY(_Pigment);
            struct A {float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 pos:SV_POSITION;float4 c:COLOR;float3 wp:TEXCOORD0;float2 uv:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            V vert(A a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                V o;UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float t=_Time.y;
                if(a.c.g>.1){
                    float sway=sin(5.2*a.uv.y-t*1.63+a.c.r*4.6)+.41*sin(13*a.uv.y-t*3.14+a.c.r*12);
                    a.p.x+=sway*.094*a.uv.y;
                    a.p.z+=sway*.135*a.uv.y;
                }
                o.c=a.c;o.uv=a.uv;
                o.pos=UnityObjectToClipPos(a.p);
                o.wp=mul(unity_ObjectToWorld,a.p).xyz;
                return o;
            }
            float4 frag(V i):SV_TARGET
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p=i.wp-float3(1800,0,0);
                float t=_Time.y;
                float3 c;float a;
                if(i.c.g<.1)
                {
                    float2 w=UNITY_SAMPLE_TEX2DARRAY(_Relief,float3(p.xz*.47+t*float2(.031,.071),14)).xy-.5;
                    float2 uv=i.uv+w*.123;
                    float dist=length(uv*float2(.72,1));
                    float r=sin(23*dist-4*t+sin(12*uv.x)+w.x*2.6)*.5+.5;
                    float foam=smoothstep(.7,.03,dist)*.74+smoothstep(.56,.99,r)*.28;
                    float3 normal=normalize(float3(w.x*.71,1,w.y*.56));
                    float3 eye=normalize(i.wp-_WorldSpaceCameraPos);
                    c=lerp(float3(.044,.397,.39),float3(.79,.984,.916),foam)*BasinTone();
                    c+=DeltaHeavens(reflect(eye,normal))*(.17+.23*r);
                    a=smoothstep(1.03,.68,length(i.uv)+.094*w.x)*.936;
                }
                else
                {
                    // uv.y is time along the ballistic arc, so the features
                    // start slowly at the lip and lengthen during the fall.
                    float u=i.uv.x,v=i.uv.y;
                    float lane=i.c.r;
                    float layer=i.c.g;
                    float curtain=1-smoothstep(.3,.46,layer);
                    float phase=lane*11+t*(1.23+layer*.48);
                    float2 uv=float2(p.x*.87+lane*.371+v*.065*sin(8*v-phase),v*3.47-phase);
                    float2 n=UNITY_SAMPLE_TEX2DARRAY(_Relief,float3(uv,14)).xy-.5;
                    float3 grain=UNITY_SAMPLE_TEX2DARRAY(_Pigment,float3(uv*float2(1.37,.476)+n*.114,6)).rgb;
                    float taper=sin(p.x*2.76+v*3.79+sin(v*8.31+lane*23))*.84;
                    float ripple=sin(p.x*6.13+lane*21+taper+v*3.58+n.x*2.7+sin(12*v-phase*3)*.54);
                    float rim=1-smoothstep(.015,.151,abs(u-.5)-.329+(.089*n.y+.046*ripple)*(v+.47));
                    float lace=smoothstep(.335,.67,grain.r*.93+n.y*.378+.15*ripple);
                    float toe=smoothstep(.64,1,v+n.y*.073);
                    float frosted=saturate(.112+.137*ripple+lace*.46+layer*.26+toe*.319+.2*(1-smoothstep(.07,.21,v)));
                    c=lerp(float3(.071,.407,.5),float3(.73,.96,.933),.15+frosted*.85);
                    c=lerp(c,float3(.98,1,.945),saturate(.25*lace+.23*layer+.57*toe+.27*rim*lace));
                    c*=BasinTone()*(.847+.153*layer);
                    c+=float3(.052,.137,.191)*Midnight();
                    a=(curtain*(.303+.058*ripple+.049*taper)+.183+.242*lace+.19*toe)*rim*i.c.a;
                }
                c=BasinMist(c,i.wp);
                #ifndef UNITY_COLORSPACE_GAMMA
                  c=GammaToLinearSpace(c);
                #endif
                return float4(c,saturate(a));
            }
            ENDCG
        }
    }
}
