Shader "Dawn/Inlaid silk"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Artwork",2D)="white" {}
        [NoScaleOffset] _Normal("Normal",2D)="bump" {}
        [NoScaleOffset] _ARM("AO and roughness",2D)="white" {}
        [NoScaleOffset] _Mask("Leaf mask",2D)="white" {}
        _Style("0 artifact 1 cloth 2 canopy 3 inlay 4 lamp 5 fern 6 amber",Float) = 0
        _Cut("Alpha cut",Range(0,1))=.37
        _Hour("Lake hour",Float)=0
        _Boost("Exposure",Float)=1
    }
    SubShader
    {
        Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest" "IgnoreProjector"="True"}
        Pass
        {
            ZWrite On
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Delta.cginc"
            sampler2D _MainTex,_Normal,_ARM,_Mask;
            float _Style,_Cut,_Boost;
            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 tint : COLOR;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 tint : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float3 tangent : TEXCOORD3;
                float3 bitangent : TEXCOORD4;
                float3 world : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Pixel vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;UNITY_INITIALIZE_OUTPUT(Pixel,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                float sway=v.tint.a;
                float breeze=_Time.y*1.72+sin(p.z*1.28+p.x*.38)+p.y*1.84;
                if(_Style==1)
                {
                    float gust=.8+.2*sin(_Time.y+.64*p.z);
                    float2 flow=float2(.041*sin(breeze),.074*sin(breeze+.6*p.x)+.024*cos(breeze*2));
                    p.xz+=sway*gust*flow;
                }
                if(_Style==2 || _Style==5)
                {
                    float wind=(_Style==2?.079:.021)*sway;
                    p+=wind*float3(sin(breeze*.67),.54*cos(breeze*1.1),.7*sin(breeze*.8));
                }
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.world=p;o.uv=v.uv;o.tint=v.tint;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.tangent=UnityObjectToWorldDir(v.tangent.xyz);
                o.bitangent=cross(o.normal,o.tangent)*v.tangent.w*unity_WorldTransformParams.w;
                return o;
            }
            float4 frag(Pixel i, fixed face:VFACE):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 art=tex2D(_MainTex,i.uv);
                float3 p=i.world;
                float3 into=p-_WorldSpaceCameraPos;
                float dist=length(into);
                float3 eye=-into/max(.0001,dist);
                float3 sun=normalize(float3(-.52,.71,-.37));
                float3 normal=normalize(i.normal+1e-6)*(face>0?1:-1);
                float3 c=art.rgb*i.tint.rgb;
                if(_Style==2)
                {
                    clip(art.a-max(.19,_Cut-dist*.003));
                    c*=.89+.13*saturate(normal.y)+.09*sin(.87*p.x+.67*p.y+sin(p.z*.63));
                    c+=float3(.24,.18,.05)*pow(saturate(dot(-eye,sun)),6)*art.r;
                }
                else if(_Style==1 || _Style==3 || _Style==6)
                {
                    float gold=smoothstep(.52,.94,art.r)*saturate(art.g*1.37);
                    float cloth=_Style==1?1:0;
                    float fold=dot(normal,normalize(float3(.7,.27,-.44)));
                    c*=.93+cloth*(fold*.136+.035*sin(i.uv.x*95));
                    c+=gold*float3(.16,.121,.061)*(1-abs(dot(eye,normal)));
                    if(_Style==6)c+=gold*float3(.09,.057,.014);
                }
                else
                {
                    if(_Style==5)clip(tex2D(_Mask,i.uv).r-_Cut);
                    float3 t=tex2D(_Normal,i.uv).xyz*2-1;
                    float3 arm=tex2D(_ARM,i.uv).rgb;
                    normal=normalize(normal+(.65*t.x*i.tangent+.65*t.y*i.bitangent));
                    float nl=saturate(dot(sun,normal));
                    float sheen=pow(saturate(dot(normal,normalize(eye+sun))),12+28*(1-arm.g));
                    float fresnel=pow(1-saturate(dot(eye,normal)),4);
                    c*=float3(.82,.865,.925)+float3(.37,.276,.122)*nl;
                    c*=lerp(.44,1,arm.r);
                    c+=(sheen*(.06+.24*(1-arm.g))+.064*fresnel)*float3(1,.85,.57);
                    if(_Style==4)
                    {
                        float wick=smoothstep(.34,.65,art.g)*(.976+.02*sin(_Time.y*4.1)+.014*sin(_Time.y*8.4));
                        c=lerp(c*1.3+float3(.079,.039,.012),float3(1,.752,.384)*(.72+art.g*.44),wick);
                    }
                }
                c*=_Boost;
                float area=floor(.5+p.x/180);
                float3 haze=float3(.36,.59,.54);
                if(area==1)haze=float3(.8,.53,.29);
                if(area==2)haze=float3(.24,.55,.68);
                if(area==3)haze=float3(.61,.24,.14);
                if(area==4)haze=float3(.32,.23,.48);
                if(area==5)haze=float3(.42,.54,.76);
                if(area>=6)haze=float3(.183,.218,.32);
                float mist=1-exp(-pow(max(0,dist-5)*(area==0?.029:area==7?.015:.025),1.49));
                c=area==10?BasinMist(c*BasinTone(),p):lerp(c,haze,mist);
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                return float4(c,1);
            }
            ENDCG
        }
    }
}
