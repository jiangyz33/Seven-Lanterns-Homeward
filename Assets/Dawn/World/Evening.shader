Shader "Dawn/Last sun"
{
 Properties { _Dawn ("First light",Float)=0
 _Hour ("Lake hour", Float)=0
 [NoScaleOffset] _CloudSea("Cloud sea",2D)="gray" {}
 [NoScaleOffset] _HighAir("Clouds of the crossing",2D)="gray" {} }
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #define DELTA_SKY
 #include "../Atelier/Delta.cginc"
 float _Dawn;
 sampler2D _HighAir;
 struct A {float4 v:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct O {float4 p:SV_POSITION;float3 d:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 O vert(A i) {UNITY_SETUP_INSTANCE_ID(i);O o; UNITY_INITIALIZE_OUTPUT(O,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.p=UnityObjectToClipPos(i.v);o.d=i.v.xyz; return o;}
 float4 frag(O i):SV_Target {
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float3 d=normalize(i.d);
 float3 c=lerp(float3(1,.84,.6),float3(.12,.51,.63),saturate(max(0,d.y-.12)*1.7));
 float chapter=floor(.5+_WorldSpaceCameraPos.x/180);
 float3 low=float3(1,.84,.6),high=float3(.12,.51,.63);
 float night=0;
 if(chapter==1){low=float3(1,.77,.42);high=float3(.38,.43,.67);}
 if(chapter==2){low=float3(.52,.89,.92);high=float3(.055,.23,.49);}
 if(chapter==3){low=float3(1,.43,.17);high=float3(.16,.063,.14);}
 if(chapter==4){low=float3(.43,.31,.64);high=float3(.073,.068,.21);night=1;}
 if(chapter==5){low=float3(.54,.76,.97);high=float3(.125,.155,.37);night=.52;}
 if(chapter==6){low=float3(.17,.21,.37);high=float3(.033,.042,.126);night=1;}
 if(_Dawn>.5){low=float3(1,.92,.72);high=float3(.39,.79,.94);}
 float y=clamp(d.y,0,1);
 float2 sphere=float2(.5+atan2(d.x,d.z)*.15915494,asin(y)*.63661977);
 sphere.x+=.00021*_Time.y;
 float4 sky=tex2Dlod(_HighAir,float4(sphere,0,.35));
 float clouds=sky.r;
 if(chapter==1||chapter==3){
    float drift=tex2Dlod(_HighAir,float4(1-sphere.x+.34,sphere.y*.86+.147,0,.4)).r;
    clouds=.328*sky.g+.672*drift;
 }
 if(chapter==4||chapter==6)clouds=.725*sky.b+.275*sky.r;
 if(_Dawn>.5)clouds=sky.a;
 float air=smoothstep(.025,.155,y);
 float sheet=saturate(.15*clouds+.85*smoothstep(.165,.84,clouds));
 c=lerp(low,high,saturate(y*1.57));
 float3 mist=lerp(low*1.093,float3(.99,.913,.69),.475);
 if(chapter==2||chapter==5)mist=float3(.855,.91,1);
 if(chapter==3)mist=float3(.972,.453,.115);
 if(chapter==1)mist=float3(1,.844,.684);
 float3 cover=lerp(mist,low*1.44,night);
 c=lerp(c,cover,sheet*air*(.67-.42*night));
 c+=air*low*(.113*clouds+.079*sheet-.094)*(1-.67*night);
 c+=night*air*sky.b*float3(.178,.225,.341);
 c*=1-.074*air*(1-sheet)*(1-.54*night);
 float sun=distance(d,normalize(float3(.3,.25,1)));
 c+=lerp(float3(1,.74,.4),float3(.83,.93,1),night)*(.35*exp(-sun*6)+(chapter>=4?0:.87)*(1-smoothstep(.061,.066,sun)));
 if(night>.1){
 float2 p=float2(atan2(d.z,d.x),asin(d.y))*79;
 float a=frac(sin(dot(floor(p),float2(127.1,311.7)))*43758.54);
 c+=night*step(.959,a)*smoothstep(.13,0,length(frac(p)-.5))*float3(1,.88,.65);
 }
 if(chapter==10){
    c=DeltaHeavens(d);
    float2 p=float2(atan2(d.z,d.x),asin(clamp(d.y,-1,1)))*89;
    float a=frac(sin(dot(floor(p),float2(127.1,311.7)))*43758.54);
    c+=Midnight()*air*step(.946,a)*(1-smoothstep(.023,.164,length(frac(p)-.5)))*float3(.87,.82,.73);
 }
 if(chapter!=10)c=lerp(c,chapter>0?low*.32:float3(.23,.43,.48),smoothstep(0,.28,-d.y));
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 return float4(c,1);
 }
 ENDCG
 }
 }
}
