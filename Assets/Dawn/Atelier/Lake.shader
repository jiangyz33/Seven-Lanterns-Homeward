Shader "Dawn/Still lake"
{
 Properties
 {
    _Hour ("Lake hour",Float)=0
    [NoScaleOffset] _Relief ("Relief",2DArray)="" {}
    [NoScaleOffset] _CloudSea("Peaks",2D)="gray" {}
 }
 SubShader
 {
  Tags { "RenderType"="Transparent" "Queue"="Transparent-92" }
  Pass
  {
   Cull Off ZWrite On
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #define DELTA_SKY
   #include "Delta.cginc"
   UNITY_DECLARE_TEX2DARRAY(_Relief);
   struct A {float4 p:POSITION;float4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 pos:SV_POSITION;float3 wp:TEXCOORD0;float4 c:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A v)
   {
    UNITY_SETUP_INSTANCE_ID(v);
    V o;UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.wp=mul(unity_ObjectToWorld,v.p).xyz;
    o.pos=UnityObjectToClipPos(v.p);o.c=v.c;return o;
   }
   float4 frag(V i):SV_TARGET
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 w=i.wp;
    float3 eye=normalize(_WorldSpaceCameraPos-w);
    float2 p=w.xz-float2(1800,0);
    float t=_Time.y;
    float2 a=UNITY_SAMPLE_TEX2DARRAY(_Relief,float3(p*float2(.105,.311)+t*float2(.027,.019),11)).xy-.5;
    float2 b=UNITY_SAMPLE_TEX2DARRAY(_Relief,float3(p.yx*.171-t*float2(.018,.033),11)).yx-.5;
    float k=sin(p.y*6.2-t*.91+sin(p.x*.624+t*.622)+p.x*.71);
    float2 wave=a*.234+b*.214+float2(k*.008,.013*sin(p.y*3.72+t*.73));
    float3 n=normalize(float3(wave.x,1,wave.y));
    float3 ray=reflect(-eye,n);
    float3 sky=DeltaHeavens(ray);
    float fr=pow(1-saturate(dot(eye,n)),3.4);
    float3 c=lerp(float3(.023,.323,.383),float3(.156,.71,.721),i.c.g);
    c*=BasinTone();
    c=lerp(c,sky,.23+.53*fr);
    float glint=pow(saturate(dot(ray,SunBearing())),354);
    float3 gold=lerp(float3(1,.83,.46),float3(.59,.777,1),Midnight());
    c+=gold*glint*1.12;
    float drift=sin(p.x*.683+p.y*.19)+sin(p.y*1.431+wave.x*11);
    float feather=sin((i.c.r-.45)*15+t*1.19+drift*1.53+wave.y*12);
    float fret=.29+.71*smoothstep(-.057,.052,a.y-b.x+.033*drift);
    float foam=smoothstep(.65,1,feather)*saturate(1-abs(i.c.r-.59)*2.2)*fret;
    c+=float3(.317,.337,.284)*foam*(1-.42*Midnight());
    c+=float3(.024,.073,.03)*smoothstep(.45,.998,i.c.g);
    c+=float3(.125,.23,.233)*(k*.05+wave.y*.72);
    c=BasinMist(c,w);
    #ifndef UNITY_COLORSPACE_GAMMA
      c=GammaToLinearSpace(c);
    #endif
    return float4(c,saturate(.721-fr*.095+glint+foam*.3-.219*i.c.b*(1-fr)));
   }
   ENDCG
  }
 }
}
