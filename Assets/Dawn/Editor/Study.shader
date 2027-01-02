Shader "Hidden/Dawn/Value study"
{
 Properties { _Key("Sun",Vector)=(.43,.78,-.42,0) _Tint("Base",Float)=1 _Leaves("Leaves",Float)=0 _Alpha("Mask",2D)="white" {} }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float3 _Key;
   float _Tint,_Leaves;
   sampler2D _Alpha;
   struct P {float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;};
   P vert(appdata_base i){P o;o.p=UnityObjectToClipPos(i.vertex);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;o.uv=i.texcoord.xy;o.n=UnityObjectToWorldNormal(i.normal);return o;}
   float4 frag(P i,fixed f:VFACE):SV_Target {
     if(_Leaves>.5)clip(tex2D(_Alpha,i.uv).a-.37);
     float3 n=normalize(i.n)*(f>0?1:-1);
     float value=(.284+.114*n.y+.477*max(0,dot(n,_Key)))*_Tint;
     value=lerp(value,.87,1-exp(-length(i.w-_WorldSpaceCameraPos)*.0081));
     #ifndef UNITY_COLORSPACE_GAMMA
     value=GammaToLinearSpace(float3(value,value,value)).x;
     #endif
     return float4(value,value,value,1);
   }
   ENDCG
  }
 }
}
