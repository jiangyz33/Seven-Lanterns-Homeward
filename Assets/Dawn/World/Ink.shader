Shader "Dawn/Ink"
{
 Properties { [PerRendererData]_MainTex("Page",2D)="white"{} [Enum(UnityEngine.Rendering.CompareFunction)]_Depth("Depth",Float)=4 _Fade("Edge falloff",Float)=0 _ColorPage("Enamel",Float)=0 }
 SubShader {
 Tags { "Queue"="Overlay+10" "IgnoreProjector"="True" "RenderType"="Transparent" }
 Cull Off ZWrite Off ZTest [_Depth] Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct A {float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 sampler2D _MainTex;
 V vert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.p=UnityObjectToClipPos(i.p);o.uv=i.uv;o.c=i.c;return o;}
 float _Fade, _ColorPage;
 float4 frag(V i):SV_Target{
 float4 page=tex2D(_MainTex,i.uv);
 float a=page.a*i.c.a;
 if(_Fade>.5) a*=smoothstep(0,.22,min(i.uv.x,1-i.uv.x));
 return float4(i.c.rgb*lerp(1.0,page.rgb,_ColorPage),a);
 }
 ENDCG
 }
 }
}
