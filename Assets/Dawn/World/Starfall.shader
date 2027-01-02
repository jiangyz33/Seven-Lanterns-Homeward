Shader "Dawn/Starfall"
{
 Properties { _Shore ("Crossing",Float)=0
 [NoScaleOffset] _HighAir ("Clouds of the crossing",2D)="gray" {} }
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
 float _Shore;
 sampler2D _HighAir;
 struct A {float4 v:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct O {float4 p:SV_POSITION;float3 d:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 O vert(A i){
     UNITY_SETUP_INSTANCE_ID(i);O o;UNITY_INITIALIZE_OUTPUT(O,o);
     UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.p=UnityObjectToClipPos(i.v);o.d=i.v.xyz;
     return o;
 }
 float hash(float2 i){
     float3 p=frac(i.xyx*float3(.1031,.11369,.13787));
     p+=dot(p,p.yzx+19.19);
     return frac((p.x+p.y)*p.z);
 }
 float clusters(float2 uv,float speed) {
     float a=hash(floor(uv));
     float rnd=hash(floor(uv)+17.33);
     float2 local=frac(uv)-.2-.6*float2(a,rnd);
     float st=1-smoothstep(.026,.116,length(local));
     return st*step(.922,rnd)*(.82+.18*cos(a*278+speed));
 }
 float4 frag(O i):SV_Target {
     UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     float3 d=normalize(i.d);
     float f=step(.5,_Shore),g=step(1.5,_Shore);
     float3 low=lerp(lerp(float3(.97,.43,.34),float3(.105,.75,.75),f),float3(.84,.41,.52),g);
     float3 high=lerp(lerp(float3(.10,.086,.24),float3(.013,.055,.16),f),float3(.092,.049,.214),g);
     float3 twilight=lerp(lerp(float3(.46,.19,.38),float3(.06,.27,.53),f),float3(.38,.14,.47),g);
     float3 moon=lerp(lerp(float3(1,.84,.57),float3(.71,.99,1),f),float3(1,.87,.66),g);
     float h=saturate(d.y);
     float3 c=lerp(lerp(low,twilight,smoothstep(-.05,.28,h)),high,smoothstep(.1,.62,h));
     float t=_Time.y;
     float2 sphere=float2(.5+atan2(d.x,d.z)*.15915494+.00018*t+_Shore*.19,asin(h)*.63661977);
     float4 sky=tex2Dlod(_HighAir,float4(sphere,0,.4));
     float openness=smoothstep(.015,.14,h);
     float clouds=lerp(lerp(sky.g,sky.r,f),sky.a,g);
     c+=openness*(.17*sky.b+.09*clouds)*float3(.8,.77,1.18);
     c=lerp(c,twilight*.67+low*.41,.373*openness*smoothstep(.12,.95,clouds));
     float ribbon=d.y+.076*sin(5*d.x+4*d.z+.03*t)+.042*cos(8*d.z-2*d.x-.022*t);
     float glints=.55+.45*sin(31*d.x+4*cos(9*d.z+.084*t)-.1*t+54*d.z);
     c+=lerp(float3(.14,.031,.056),float3(.04,.26,.22),f-g)*(.6+.4*glints)
             *smoothstep(.24,.34,ribbon)*(1-smoothstep(.34,.64,ribbon));
     float2 uv=float2(atan2(d.z,d.x),asin(clamp(d.y,-1,1)));
     c+=moon*smoothstep(.018,.3,h)*(clusters(uv*41,1.1*t)+.62*clusters(uv*72,-1.4*t));
     float3 axis=normalize(lerp(lerp(float3(-.29,.34,1),float3(.38,.36,1),f),float3(-.32,.51,1),g));
     float m=length(axis-d);
     float r=lerp(.143,.107,f);
     float crescent=length(normalize(axis+float3(.049,.032,0))-d);
     float coverage=lerp(1,smoothstep(r*.89,r*.93,crescent),f-g);
     c+=moon*.31*exp(-5*m);
     c=lerp(c,moon+.08*d.y,coverage*(1-smoothstep(r-.002,r,m)));
     c+=moon*.44*(1-smoothstep(.0003,.0019,abs(m-r-.019)));
     c=lerp(c,low+.18,.32*smoothstep(.33,.88,clouds)*(1-smoothstep(.05,.31,h)));
     c=lerp(c,high,smoothstep(0,.28,-d.y));
     #ifndef UNITY_COLORSPACE_GAMMA
     c=GammaToLinearSpace(max(c,0));
     #endif
     return float4(c,1);
 }
 ENDCG
 }
 }
}
