Shader "Dawn/Cloudwater"
{
 Properties
 {
    _Hour ("Lake hour",Float)=0
    [NoScaleOffset] _LakeLight("Autumn shadows",2D)="black" {}
    _Stage ("Surface", Float)=0
    [NoScaleOffset] _Pigment ("Pigment",2DArray)="" {}
    [NoScaleOffset] _Relief ("Relief",2DArray)="" {}
    [NoScaleOffset] _CloudSea("Peaks",2D)="gray" {}
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" }
  Pass
  {
   Cull Off
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #define DELTA_SKY
   #include "Delta.cginc"
   UNITY_DECLARE_TEX2DARRAY(_Pigment);
   UNITY_DECLARE_TEX2DARRAY(_Relief);
   float _Stage;
   sampler2D _LakeLight;
   struct A {float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 pos:SV_POSITION;float3 wp:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float2 uv:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A v)
   {
    UNITY_SETUP_INSTANCE_ID(v);
    V o;UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    if(_Stage==4){
        float gust=_Time.y*1.47+.631*v.p.x+.35*v.p.z;
        v.p.x+=v.c.a*(.031*sin(gust)+.022*sin(gust*1.87));
    }
    o.wp=mul(unity_ObjectToWorld,v.p).xyz;
    o.pos=UnityObjectToClipPos(v.p);
    o.n=UnityObjectToWorldNormal(v.n);o.c=v.c;o.uv=v.uv;return o;
   }
   float4 frag(V i,fixed face:VFACE):SV_TARGET
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 w=i.wp, n=normalize(i.n+float3(0,.00001,0));
    float3 toEye=normalize(_WorldSpaceCameraPos-w);
    float2 p=w.xz-float2(1800,0);
    float2 uv=p*.317;
    float3 c=i.c.rgb;
    if(_Stage==0){
      clip(w.y+.004);
      // Continuous colour masks blend the footpaths, banks and stone.
      float3 a=UNITY_SAMPLE_TEX2DARRAY(_Pigment,float3(uv,6)).rgb;
      float3 b=UNITY_SAMPLE_TEX2DARRAY(_Pigment,float3(uv*.88,9)).rgb;
      float2 side=float2(lerp(w.x,w.z,step(abs(n.z),abs(n.x))),w.y)*.216;
      float3 cliff=UNITY_SAMPLE_TEX2DARRAY(_Pigment,float3(side,7)).rgb;
      float2 detail=UNITY_SAMPLE_TEX2DARRAY(_Relief,float3(uv,6)).xy;
      float3 micro=normalize(n+float3(detail.x-.5,0,detail.y-.5)*.82);
      float3 grain=lerp(a,b,i.uv.x);
      grain=lerp(grain,cliff,saturate(.34*i.uv.y+1-smoothstep(.47,.86,n.y)));
      float sun=saturate(dot(micro,normalize(float3(.48,.72,.44))));
      c*=lerp(1,clamp(grain*2,.37,1.73),.77)*lerp(float3(.52,.64,.77),float3(1.24,1.18,.98),sun);
      float3 sunprint=tex2D(_LakeLight,p/168+.5).rgb;
      c*=i.c.a*BasinTone()*(1-sunprint.r*float3(.45,.357,.278)-.246*sunprint.g);
      c+=sunprint.b*float3(.732,.318,.066)*(.31+DayFall()*.54);
      c=lerp(c*.75+float3(.01,.091,.083),c,smoothstep(.032,.571,w.y));
    }
    else if(_Stage==2){
      // Mix the two cliff faces continuously. Tall overhangs used to
      // stretch a single projection into horizontal streaks.
      float2 j=float2(p.x,w.y-p.x*.147)*.184;
      float2 l=float2(p.y,w.y+p.y*.063)*.184;
      float2 bias=n.xz*n.xz;
      float3 a=UNITY_SAMPLE_TEX2DARRAY(_Pigment,float3(j,7)).rgb;
      float3 b=UNITY_SAMPLE_TEX2DARRAY(_Pigment,float3(l,7)).rgb;
      float3 moss=UNITY_SAMPLE_TEX2DARRAY(_Pigment,float3(p*.116+w.y*.109,6)).rgb;
      float3 detail=lerp(a,b,bias.x/max(.0001,bias.x+bias.y));
      float ridge=sin(w.y*1.78-p.x*.45+sin(p.y*.79)+2.97*detail.g);
      float wet=saturate(1-length((p-float2(2,54))*float2(.081,.144)));
      float cover=smoothstep(.61,.94,moss.y*.77+max(0,n.y)*.427+ridge*.116+.23*wet);
      float3 green=lerp(float3(.071,.264,.212),float3(.46,.562,.16),saturate(1.5*moss.y-.28));
      c=lerp(c,green,cover*.773);
      float sun=saturate(dot(n,normalize(float3(.63,.56,.47))));
      c*=lerp(float3(.55,.706,.814),float3(1.39,1.24,1.09),sun)*BasinTone();
      c*=lerp(.82,1.09,moss)*clamp(.26+detail*1.43+ridge*.06,.46,1.56);
      c+=float3(.061,.138,.145)*(wet*(1-sun));
    }
    else if(_Stage==3){
      float2 wave=UNITY_SAMPLE_TEX2DARRAY(_Relief,float3(p*.27+_Time.y*float2(.032,.063),11)).rg-.5;
      float k=sin(p.y*11+sin(p.x*1.6+_Time.y)+_Time.y*2.01);
      c*=.68+.15*k+.5*wave.x;
      c*=BasinTone();
    }
    else if(_Stage==4){
      c*=BasinTone()*(.84+.29*i.c.a);
    }
    if(_Stage==2){
      float3 v=w-_WorldSpaceCameraPos;
      float3 air=BasinAir(normalize(v));
      float haze=1-exp(-pow(max(0,length(v)-8)*.0097,1.51));
      c=lerp(c,air,haze*.79);
    } else c=BasinMist(c,w);
    #ifndef UNITY_COLORSPACE_GAMMA
      c=GammaToLinearSpace(c);
    #endif
    return float4(c,1);
   }
   ENDCG
  }
 }
}
