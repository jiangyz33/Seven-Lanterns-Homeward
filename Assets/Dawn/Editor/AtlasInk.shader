Shader "Hidden/Dawn/Atlas ink"
{
 Properties { _AtlasKind("Kind",Float)=0 _Alpha("Leaves",2D)="white" {} }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _AtlasKind;
   sampler2D _Alpha;
   struct VE {float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0;};
   struct Screen {float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;float4 c:COLOR;};
   Screen vert(VE i) {
     Screen o;o.p=UnityObjectToClipPos(i.vertex);o.n=UnityObjectToWorldNormal(i.normal);
     o.w=mul(unity_ObjectToWorld,i.vertex).xyz;o.uv=i.uv;o.c=i.color;return o;
   }
   float raw(float2 p) {float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
   float4 frag(Screen i,fixed f:VFACE):SV_Target {
     float3 w=i.w;float2 p=w.xz-_WorldSpaceCameraPos.xz;
     float3 n=normalize(i.n)*(f>0?1:-1);
     float v=.8+.33*max(0,dot(n,normalize(float3(-.42,.59,.56))));
     float3 col=float3(.148,.241,.248);
     float3 sand=float3(.95,.781,.483), tea=float3(.216,.444,.374), ink=float3(.089,.177,.199);
     float3 wash=float3(.71,.808,.606);
     if(_AtlasKind==1) {
        float h=w.y;
        float2 ramp=saturate(i.uv);
        float path=smoothstep(.04,.73,ramp.x);
        float contour=abs(frac(h*.334+.5)-.5);
        float contourBand=(1-smoothstep(.011,.069,contour))*saturate((1-n.y)*18+.11);
        float hill=saturate(.13+h*.023+i.c.g*.22);
        col=lerp(lerp(tea,ink,.47*ramp.y),wash,hill*v);
        col=lerp(col,tea,contourBand*.67);
        col=lerp(col,sand,path);
        col=lerp(col,float3(1,.913,.67),1-smoothstep(.34,.7,h));
        v=lerp(v,1,.36*path);
     }else if(_AtlasKind==2) {
        float tide=sin(2.17*p.y+.73*sin(.76*p.x)+.34*p.x)*.5+.5;
        float shallow=saturate(i.c.g);
        col=lerp(float3(.054,.23,.274),float3(.219,.617,.604),pow(shallow,1.39));
        col+=.031*pow(tide,8)*smoothstep(.36,.9,sin(p.x*.47+p.y*.1));
        col=lerp(col,float3(.79,.904,.766),.88*smoothstep(.54,.95,i.c.r));
        v=1;
     }else if(_AtlasKind==3) {
        clip(tex2D(_Alpha,i.uv).a-.5);
        col=lerp(float3(.099,.259,.238),float3(.842,.436,.189),saturate((i.c.r-i.c.g)*2.14+.12));
        col=lerp(col,sand,.17*max(0,n.y));
     }else if(_AtlasKind==4) {
        col=lerp(ink,wash,saturate(.12+n.y*.28));
     }else if(_AtlasKind==5) {
        col=float3(.70,.932,.854);
     }else{
        col=lerp(ink,float3(.779,.526,.30),smoothstep(.13,.48,i.c.r));
        col=lerp(col,sand,saturate((i.c.r-.62)*2.25));
        col=lerp(col,float3(.82,.30,.12),saturate((i.c.r-i.c.g)*1.49));
        v=lerp(.87,v,.8);
     }
     float brim=max(abs(p.x),abs(p.y));
     col=lerp(col*v,ink,smoothstep(70,85,brim)*.87);
     col+=(raw(i.p.xy)-.5)*.061+sin(p.x*18+p.y*.1)*.009;
     #ifndef UNITY_COLORSPACE_GAMMA
     col=GammaToLinearSpace(col);
     #endif
     return float4(col,1);
   }
   ENDCG
  }
 }
}
