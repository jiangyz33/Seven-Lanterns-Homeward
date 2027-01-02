Shader "Dawn/Cloud carp"
{
 Properties
 {
    _Hour ("Hour",Float)=0
    [HideInInspector]_Study ("Exposure",Float)=-1
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "Queue"="Geometry+330" "DisableBatching"="True" }
  Pass
  {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float _Hour,_Study;
   struct A{float4 p:POSITION;float4 c:COLOR;float4 pool:TEXCOORD0;float4 fish:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float4 ink:COLOR;float3 wp:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A v)
   {
    UNITY_SETUP_INSTANCE_ID(v);
    V o;UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float t=_Study<0?_Time.y:_Study;
    float a=t*v.fish.x+v.fish.y;
    float sn=sin(a),cs=cos(a);
    float2 centre=v.pool.xy+float2(cs,sn)*v.pool.zw;
    float2 course=normalize(float2(-sn,cs)*v.pool.zw)*sign(v.fish.x);
    float2 across=float2(course.y,-course.x);
    float3 p=v.p.xyz;
    float tail=saturate((.34-p.z)*1.02);
    float u=t*4.78+v.fish.y*11+p.z*6;
    p.x+=(.009+.155*tail*tail)*sin(u);
    p.y+=.013*sin(u*.5)*tail;
    if(v.c.a>.4 && v.c.a<.65)p.y+=.044*sin(3.78*t+v.fish.y)*saturate(abs(p.x)*6.2-.56);
    p*=v.fish.z;
    float2 place=centre+course*p.z+across*p.x;
    float depth=v.fish.w+.021*sin(t*1.14+v.fish.y);
    float3 local=float3(place.x,p.y-depth,place.y);
    o.pos=UnityObjectToClipPos(float4(local,1));
    o.wp=mul(unity_ObjectToWorld,float4(local,1)).xyz;
    float stroke=.067*sin(place.x*18+place.y*8.2+t*2.7)+.06*sin(place.y*12+place.x*3-t*2);
    float3 color=v.c.rgb*(1.32+stroke);
    color=lerp(color,float3(.056,.4,.491),saturate(.155+depth*.5-p.y*.79));
    color*=lerp(float3(1,.98,.974),float3(.836,.87,.975),saturate(_Hour*.5));
    o.ink=float4(color,1);
    return o;
   }
   float4 frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 c=i.ink.rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
     c=GammaToLinearSpace(c);
    #endif
    return float4(c,1);
   }
   ENDCG
  }
 }
}
