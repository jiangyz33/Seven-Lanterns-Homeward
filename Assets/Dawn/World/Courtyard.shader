Shader "Dawn/Painted Cedar"
{
 Properties { _Lit("Diffuse",Float)=1 }
 SubShader
 {
 Tags { "RenderType"="Opaque" }
 Pass
 {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct MeshIn {float4 vertex:POSITION; float4 color:COLOR; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct V {float4 pos:SV_POSITION; float4 color:COLOR; float3 wp:TEXCOORD0;float3 normal:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
 float _Lit;
 float pool(float3 p,float3 at,float k)
 {
 float3 d=p-at;
 float f=saturate(1-dot(d,d)*k);
 return f*f*f;
 }
 V vert(MeshIn v)
 {
 UNITY_SETUP_INSTANCE_ID(v);
 V o; UNITY_INITIALIZE_OUTPUT(V,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.pos=UnityObjectToClipPos(v.vertex);
 o.normal=UnityObjectToWorldNormal(v.normal);
 o.color=v.color; return o;
 }
 float4 frag(V i, fixed facing:VFACE):SV_Target
 {
 float3 w=i.wp;
 float3 n=normalize(i.normal+float3(0,.00001,0))*(facing>0?1:-1);
 float key=dot(n,normalize(float3(-.52,.71,-.37)));
 float3 light=float3(.56,.67,.74)+max(key,0)*float3(.66,.53,.31)+.14*n.y;
 float3 v=w-_WorldSpaceCameraPos;
 float rim=pow(1-saturate(abs(dot(n,normalize(v)))),4);
 float2 p=w.xz+float2(.7,-.4)*w.y;
 float leaves=saturate(.65*sin(1.4*p.x+.6*sin(p.y*4))+.39*sin(p.y*2.5)+.32*sin(2*p.x+3*p.y)+.55);
 float pools=saturate(1.0-length(float2(w.x,w.z-6.17))*.235);
 float shadow=1-.33*saturate(n.y)*leaves;
 float3 c=i.color.rgb;
 float3 paint=c*light*shadow+rim*.08*float3(.62,.93,.78);
 float gold=pool(w,float3(-3.89,-3.3,76.2),.059)+pool(w,float3(-15.33,1,74.31),.049)
            +pool(w,float3(9,1.1,6.1),.033);
 float jade=pool(w,float3(0,2.1,16.6),.019)+pool(w,float3(15.67,1,95.88),.048);
 float flame=.965+.027*sin(_Time.y*4.1)+.018*sin(_Time.y*7.7);
 paint+=(pools*float3(.42,.159,.022)+gold*float3(.37,.204,.047))*flame*(.5+c);
 paint+=jade*float3(.012,.42,.327)*(.42+c);
 paint*=1-.21*saturate(-w.y*.37);
 c=lerp(c*1.13,paint,_Lit);
 float range=length(v);
 float fog=1-exp(-pow(max(0,range-4)*.033,1.6));
 float3 haze=lerp(float3(.24,.52,.52),float3(.99,.82,.54),saturate(.1+normalize(v).y*2.6+max(0,normalize(v).x)*.2));
 float chapter=floor(.5+_WorldSpaceCameraPos.x/180);
 if(chapter>0){
 float3 lo=0,hi=0,tone=1;
 if(chapter==1){lo=float3(.67,.39,.25);hi=float3(1,.8,.47);tone=float3(1.09,.95,.86);}
 if(chapter==2){lo=float3(.073,.36,.47);hi=float3(.61,.88,.93);tone=float3(.86,1,1.11);}
 if(chapter==3){lo=float3(.43,.12,.08);hi=float3(1,.48,.22);tone=float3(1.16,.78,.64);}
 if(chapter==4){lo=float3(.19,.14,.32);hi=float3(.58,.43,.78);tone=float3(.84,.78,1.14);}
 if(chapter==5){lo=float3(.22,.31,.54);hi=float3(.59,.82,.99);tone=float3(.91,.92,1.15);}
 if(chapter>=6){lo=float3(.11,.13,.23);hi=float3(.37,.33,.43);tone=float3(1,.88,.84);}
 haze=lerp(lo,hi,saturate(.23+normalize(v).y*2.05));
 fog=1-exp(-pow(max(0,range-7)*.027,1.5));
 c*=lerp(float3(1,1,1),tone,_Lit);
 }
 c=lerp(c,haze,saturate(fog));
 // Authored vertex colours and lighting ramps use a display-space palette.
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 return float4(c,1);
 }
 ENDCG
 }
 }
}
