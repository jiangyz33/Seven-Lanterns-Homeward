Shader "Dawn/Last sun"
{
 Properties { _Dawn ("First light",Float)=0 }
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 float _Dawn;
 struct A {float4 v:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct O {float4 p:SV_POSITION;float3 d:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 O vert(A i) {UNITY_SETUP_INSTANCE_ID(i);O o; UNITY_INITIALIZE_OUTPUT(O,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.p=UnityObjectToClipPos(i.v);o.d=i.v.xyz; return o;}
 float4 frag(O i):SV_Target {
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
 float clouds=sin(d.x*16+d.z*7+.009*_Time.y)+.56*cos(d.z*25+sin(d.x*27)+d.y*68);
 c=lerp(low,high,saturate(y*1.52));
 c+=.1*low*smoothstep(.3,1.3,clouds)*smoothstep(.02,.29,y)*(.96-night*.74);
 float sun=distance(d,normalize(float3(.3,.25,1)));
 c+=lerp(float3(1,.74,.4),float3(.83,.93,1),night)*(.35*exp(-sun*6)+(chapter==4?0:.87)*(1-smoothstep(.061,.066,sun)));
 if(night>.1){
 float2 p=float2(atan2(d.z,d.x),asin(d.y))*79;
 float a=frac(sin(dot(floor(p),float2(127.1,311.7)))*43758.54);
 c+=night*step(.959,a)*smoothstep(.13,0,length(frac(p)-.5))*float3(1,.88,.65);
 }
 c=lerp(c,chapter>0?low*.32:float3(.23,.43,.48),smoothstep(0,.28,-d.y));
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 return float4(c,1);
 }
 ENDCG
 }
 }
}
