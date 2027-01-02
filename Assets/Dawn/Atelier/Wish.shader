Shader "Dawn/Silk lantern"
{
 Properties
 {
    _Born("Launch clock",Float)=0
    _Jade("Crest",Float)=0
    [HideInInspector]_Study("Exposure time",Float)=-1
 }
 SubShader
 {
  Tags { "RenderType"="Transparent" "Queue"="Transparent-34" "DisableBatching"="True" }
  Pass
  {
   Cull Back ZWrite Off Blend One OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float _Born,_Jade,_Study;
   struct A {float4 p:POSITION;float2 uv:TEXCOORD0;float2 part:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 pos:SV_POSITION;float4 silk:TEXCOORD0;float4 world:TEXCOORD1;float4 tint:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A v)
   {
    UNITY_SETUP_INSTANCE_ID(v);
    V o;UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float band=v.part.x,id=v.part.y;
    float t=(_Study>=0?_Study:_Time.y-_Born)-.57*abs(band)-.29*band;
    float seed=band*3.9+_Jade;
    float a=max(0,t);
    float up=.59*a+.028*a*a;
    float3 route=float3(band*(.68+a*.249)+.476*sin(a*.548+seed)+a*.097,up+.21*sin(a*1.41+seed),.92*a+.33*sin(a*.827+seed)+abs(band)*.59);
    float tilt=sin(a*1.07+seed)*.099;
    float3 p=v.p.xyz;
    if(id>4.5)
    {
        float h=frac(.71*a+id*.214);
        p+=float3(sin(id+a)*.18*h,-.3-1.36*h,cos(id+a)*.27*h);
    }
    if(id>2.5 && id<3.5)p.x+=max(0,-.31-p.y)*sin(a*3+seed)*.24;
    p.xy+=float2(p.y,-p.x)*tilt;
    float c=cos(a*.422+seed),s=sin(a*.422+seed);
    p.xz=float2(c*p.x+s*p.z,-s*p.x+c*p.z);
    float fade=smoothstep(.02,.74,t)*(1-smoothstep(16.1,20.95,t));
    p*=lerp(1,.756,abs(band))*lerp(.342,1,fade)*(1+min(a,13)*.023);
    o.pos=UnityObjectToClipPos(float4(p+route,1));
    o.world=float4(mul(unity_ObjectToWorld,float4(p+route,1)).xyz,fade);
    o.silk=float4(v.uv,id,length(p));
    o.tint=float4(UnityObjectToWorldDir(p+float3(0,.00001,0)),frac((_Jade+band+1)*.2));
    return o;
   }
   float4 frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 ray=_WorldSpaceCameraPos-i.world.xyz;
    float f=i.world.a*smoothstep(.65,1.8,length(ray));
    float y=i.silk.y,k=i.silk.z;
    float3 amber=lerp(float3(1,.273,.051),float3(1,.696,.116),i.tint.w);
    if(i.tint.w>.79)amber=float3(.281,.867,.801);
    float3 ink;
    float opacity=1;
    if(k<.5)
    {
        float silk=.27+.71*saturate(1-abs(y+.084)*2.79);
        float rib=abs(frac(i.silk.x*16+.5)-.5);
        float2 q=float2((frac(i.silk.x*4)-.5)*.389,y);
        float angle=atan2(q.x,q.y+.045);
        float r=length(q+float2(0,.045));
        float leaf=smoothstep(.086,.074,r)*smoothstep(1.12,1.01,abs(angle))*smoothstep(.012,.019,abs(angle));
        float crest=max(leaf,smoothstep(.007,.003,abs(length(q)-.113)));
        crest=max(crest,smoothstep(.007,.004,abs(q.x+.07*(q.y+.046)))*step(-.087,q.y)*step(q.y,-.04));
        float thread=smoothstep(.005,.001,abs(abs(y-.009)-.223));
        ink=lerp(amber*.77,float3(1,.971,.623),silk);
        ink+=float3(.173,.041,.052)*silk;
        ink=lerp(ink,float3(.92,.178,.031),crest*.72);
        ink*=lerp(.77,1,smoothstep(.001,.049,rib));
        ink=lerp(ink,float3(1,.885,.477),thread);
    }
    else if(k<1.5)ink=float3(.99,.621,.189);
    else if(k<2.5)ink=float3(.451,.106,.02);
    else if(k<3.5)ink=lerp(float3(.991,.126,.047),float3(1,.82,.268),smoothstep(-.438,-.421,y));
    else if(k<4.5)
    {
        float facing=saturate(dot(normalize(ray),normalize(i.tint.xyz)));
        ink=amber*pow(facing,9)*.378;
        opacity=0;
    }
    else {ink=float3(1,.72,.254);opacity=0;}
    #ifndef UNITY_COLORSPACE_GAMMA
     ink=GammaToLinearSpace(ink);
    #endif
    return float4(ink*f,opacity*f);
   }
   ENDCG
  }
 }
}
