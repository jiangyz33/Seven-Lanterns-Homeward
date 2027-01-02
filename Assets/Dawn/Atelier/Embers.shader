Shader "Dawn/Embers"
{
    Properties
    {
        _MainTex("Particle",2D)="white"{}
        _Tint("Energy",Float)=1
        _Solid("Opacity",Range(0,1))=0
        _Soft("Near fade in metres",Vector)=(.24,.6,0,0)
        _Halo("Lantern billboard",Float)=0
        _Warm("Heat",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent-26" "IgnoreProjector"="True" "RenderType"="Transparent" "DisableBatching"="True"}
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input
            {
                float4 vertex:POSITION;
                float4 tint:COLOR;
                float2 uv:TEXCOORD0;
                float2 span:TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 clip:SV_POSITION;
                float4 tint:COLOR;
                float4 local:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _MainTex;
            float4 _MainTex_ST,_Soft;
            float _Tint,_Solid,_Halo,_Warm;
            Pixel vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o; UNITY_INITIALIZE_OUTPUT(Pixel,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=UnityObjectToViewPos(v.vertex);
                float depth=-p.z;
                float4 tint=v.tint;
                if(_Halo>.5)
                {
                    // View-aligned local bloom without a camera, depth-copy or
                    // screen pass. Offset the center just beyond the lantern.
                    p+=normalize(-p+1e-5)*min(v.span.x*.226,.19*depth);
                    p.xy+=(v.uv-.5)*v.span.x;
                    tint.a*=.932+.053*sin(v.span.y+_Time.y*3.24)+.015*cos(v.span.y*3+_Time.y*7.12);
                }
                o.local.xy=TRANSFORM_TEX(v.uv,_MainTex);
                o.local.zw=v.uv;
                tint.a*=smoothstep(_Soft.x,_Soft.y,depth);
                o.tint=tint;
                o.clip=mul(UNITY_MATRIX_P,float4(p,1));
                return o;
            }
            half4 frag(Pixel i):SV_Target
            {
                half4 tex=tex2D(_MainTex,i.local.xy);
                float2 q=(i.local.zw-.5)*2;
                float edge=saturate((1-max(abs(q.x),abs(q.y)))*10);
                float strength=saturate(tex.a)*edge;
                float3 ink=i.tint.rgb*tex.rgb*_Tint;
                if(_Halo>.5)
                {
                    float f=saturate(1-dot(q,q));
                    strength=f*f*f*(.31+f*f*f*f*.69);
                    ink=i.tint.rgb*_Tint;
                }
                if(_Warm>.5)
                {
                    float core=saturate(strength*1.64+(.51-i.local.w)*.61);
                    ink=lerp(float3(.98,.19,.027),float3(1,.88,.41),core*core)*_Tint;
                }
                float alpha=strength*i.tint.a;
                #ifndef UNITY_COLORSPACE_GAMMA
                    ink=GammaToLinearSpace(ink);
                #endif
                return half4(ink*alpha,alpha*_Solid);
            }
            ENDCG
        }
    }
}
