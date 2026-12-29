Shader "Dawn/Lamp dust" {
 Properties { _Shade ("Shadow",Float)=0 }
 SubShader {
 Tags {"Queue"="Transparent-20" "IgnoreProjector"="True" "RenderType"="Transparent" }
 ZWrite Off Cull Off Blend One OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct Input { float4 p:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
 float _Shade;
 V vert(Input v) {
 UNITY_SETUP_INSTANCE_ID(v); V o; UNITY_INITIALIZE_OUTPUT(V,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.p=UnityObjectToClipPos(v.p);o.uv=v.uv*2-1;o.c=v.c;return o;
 }
 float4 frag(V i):SV_Target {
 float d=dot(i.uv,i.uv);
 float r=saturate(1-d);
 if(_Shade>.5)return float4(.005,.012,.016,.58)*r*r;
 float power=.28*r*r*r+saturate(1-d*32);
 return float4(i.c.rgb*power*i.c.a,0);
 }
 ENDCG
 }
 }
}
