Shader "Dawn/Painted Cedar"
{
 Properties {
    [NoScaleOffset] _LakeLight("Autumn shadows",2D)="black" {}
    _Hour ("Lake hour",Float)=0
    _Lit ("Diffuse",Float)=1
    [NoScaleOffset] _GoldFoil ("Gilding",2D)="gray" {}
    [NoScaleOffset] _Plumage ("Feathers and storm armour",2D)="gray" {}
    [NoScaleOffset] _Brocade ("Armour and robes",2D)="gray" {}
    [NoScaleOffset] _Ginkgo ("Forest masks and gilt scales",2D)="gray" {}
    [NoScaleOffset] _Crests ("Bronze mirrors",2D)="gray" {}
    [NoScaleOffset] _Courts ("Sunlight and lanterns",2DArray)="" {}
    [NoScaleOffset] _Pigment ("Surface colour",2DArray)="" {}
    [NoScaleOffset] _Relief ("Surface normal, roughness, occlusion",2DArray)="" {}
 }
 SubShader
 {
 Tags { "RenderType"="Opaque" "DisableBatching"="True" }
 Pass
 {
 Cull Off
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "../Atelier/Delta.cginc"
 UNITY_DECLARE_TEX2DARRAY(_Courts);
 UNITY_DECLARE_TEX2DARRAY(_Pigment);
 UNITY_DECLARE_TEX2DARRAY(_Relief);
 struct MeshIn {float4 vertex:POSITION; float4 color:COLOR; float3 normal:NORMAL; float2 cloth:TEXCOORD0; float2 burnished:TEXCOORD2; float4 flex:TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct V {
    float4 pos:SV_POSITION;
    float4 color:COLOR;
    float3 wp:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float4 uv:TEXCOORD2;
    float3 du:TEXCOORD3;
    float3 dv:TEXCOORD4;
    float4 inlay:TEXCOORD5;
    float2 cloth:TEXCOORD6;
    UNITY_VERTEX_OUTPUT_STEREO
 };
 float _Lit;
 // Zero is normal play. The offline comparison camera can request a fixed phase or the rest pose.
 float _DawnStudyPhase;
 sampler2D _LakeLight;
 sampler2D _GoldFoil,_Crests,_Brocade,_Plumage,_Ginkgo;
 float pool(float3 p,float3 at,float k)
 {
    float3 d=p-at;
    float f=saturate(1-dot(d,d)*k);
    return f*f*f;
 }
 V vert(MeshIn v)
 {
    UNITY_SETUP_INSTANCE_ID(v);
    V o; UNITY_INITIALIZE_OUTPUT(V,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float4 pose=v.vertex;
    float a=floor(v.color.a*255+.5);
    // Artist-authored secondary motion. Time and local space are identical
    // in both eyes. Keep the brocade coordinates on the undeformed surface.
    UNITY_BRANCH
    if(v.burnished.y>1.25 && a>=10 && a<16 && _DawnStudyPhase>=0
        // A missing TEXCOORD can alias the primary UVs, including tiled
        // values greater than one. Only accept independent weight channels.
        && any(v.burnished!=v.cloth) && any(v.burnished!=v.flex.xy)){
        float seconds=_DawnStudyPhase>0?_DawnStudyPhase-1:_Time.y;
        float rate=v.burnished.y;
        if(rate>=30) {
            float s=v.flex.x*sin((rate-30)*seconds+v.flex.w);
            float c=sqrt(1-s*s);
            pose.xy=float2(c*pose.x-s*pose.y,s*pose.x+c*pose.y);
            v.normal.xy=float2(c*v.normal.x-s*v.normal.y,s*v.normal.x+c*v.normal.y);
        } else if(rate>=20) {
            float s=.09*sin((rate-20)*seconds+v.flex.w);
            float c=sqrt(1-s*s);
            float3 axis=normalize(float3(v.flex.x,0,v.flex.z));
            float3 offset=pose.xyz-v.flex.xyz;
            pose.xyz=v.flex.xyz+offset*c+cross(axis,offset)*s+axis*dot(axis,offset)*(1-c);
            v.normal=v.normal*c+cross(axis,v.normal)*s+axis*dot(axis,v.normal)*(1-c);
        } else if(rate>=10) {
            float s=.115*sin((rate-10)*seconds+v.flex.w);
            float c=sqrt(1-s*s);
            float2 d=pose.yz-v.flex.yz;
            pose.yz=v.flex.yz+float2(c*d.x-s*d.y,s*d.x+c*d.y);
            v.normal.yz=float2(c*v.normal.y-s*v.normal.z,s*v.normal.y+c*v.normal.z);
        } else {
            pose.xyz+=v.flex.xyz*sin(rate*seconds+v.flex.w);
        }
    }
    o.wp=mul(unity_ObjectToWorld,pose).xyz;
    o.pos=UnityObjectToClipPos(pose);
    o.normal=UnityObjectToWorldNormal(v.normal);
    float3 c=v.color.rgb;
    float access=floor(a*.0625);
    float slot=a-access*16;
    // Actors and blades keep their local projection as they move. Glow
    // and action indicators never borrow the surface's detail or shadows.
    bool movable=a>254.5 || a<16;
    o.inlay=float4(v.vertex.xyz,a<16?a:0);
    o.cloth=v.cloth;
    if(movable){
        bool gilded=c.x>c.z*1.46 && c.x>.48 && c.y>c.x*.47;
        bool yarn=c.r>.38 && c.g<c.r*.45;
        slot=gilded?11:(yarn?14:12);
        access=15;
    }
    float3 axis=abs(v.normal);
    bool level=axis.y>max(axis.x,axis.z);
    float3 X=float3(1,0,0),Y=float3(0,1,0),Z=float3(0,0,1);
    float3 du=level||axis.z>axis.x?X:Z;
    float3 dv=level?Z:Y;
    if(!level && slot==1 && abs(v.normal.y)<.22){
        float3 temp=du;du=dv;dv=temp;
    }
    o.du=UnityObjectToWorldDir(du);
    o.dv=UnityObjectToWorldDir(dv);
    float2 coord=float2(dot(v.vertex.xyz,du),dot(v.vertex.xyz,dv));
    float scale=slot==0?.24:slot==1?.72:slot==2?.36:slot==3?.29:slot==4?.32:
        slot==5?.35:slot==6?.27:slot==7?.33:slot==8?.4:slot==9?.31:slot==10?.23:
        slot==11?1.42:slot==12?.74:slot==13?1:1.16;
    // Grain follows material axes. A single projection per flat face keeps
    // the texture-fetch cost independent of the total number of materials.
    o.uv=float4(coord*scale*(movable?2.65:1),slot,movable?1:0);
    if(a>=10 && a<16 && v.burnished.y>.5)o.uv.w=2+saturate(v.burnished.x);
    o.color=float4(c,saturate(access/15.0));
    return o;
 }
 float4 frag(V i, fixed facing:VFACE):SV_Target
 {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 w=i.wp;
    float3 n=normalize(i.normal+float3(0,.00001,0))*(facing>0?1:-1);
    float3 v=w-_WorldSpaceCameraPos;
    float3 eye=-normalize(v);
    float3 c=i.color.rgb;
    float id=floor(i.uv.z+.5);
    float3 sampleUV=float3(i.uv.xy,min(id,14));
    float3 pigment=UNITY_SAMPLE_TEX2DARRAY(_Pigment,sampleUV).rgb;
    float4 relief=UNITY_SAMPLE_TEX2DARRAY(_Relief,sampleUV);
    float3 sun=normalize(float3(-.52,.71,-.37));
    float3 amber=float3(1,.71,.35);
    float metal=(id==11 || id==12)?1:0;
    float coin=id==11?1:0;
    float handheld=saturate(i.uv.w);
    float strength=id>=11?.74:id==8?1.08:.94;
    float2 bump=(relief.rg*2-1)*strength;
    float3 nv=normalize(n+i.du*bump.x+i.dv*bump.y);
    float key=dot(nv,sun);
    float rim=1-saturate(abs(dot(nv,eye)));
    rim*=rim; rim*=rim;
    float shiny=1-saturate(relief.z);
    float3 halfRay=normalize(eye+sun);
    float sparkle=pow(saturate(dot(halfRay,nv)),15+shiny*50);
    float3 bounce=reflect(-eye,nv);
    float band=pow(saturate(1-abs(bounce.y-.21)),7);
    float3 baseTint=c;
    float3 grains=clamp(pigment*1.99,.35,1.65);
    float detail=id==0?.61:id==1?.7:id==10?.58:id==5?.74:.86;
    float3 toned=lerp(1,grains,lerp(detail,.72,handheld))*lerp(.56+relief.w*.44,1,handheld*.48);
    float3 material=c*toned;
    float3 light=float3(.53,.63,.72)+max(key,0)*float3(.68,.55,.36)+.13*nv.y;
    float access=i.color.a;
    float pools=saturate(1.0-length(float2(w.x,w.z-6.17))*.235);
    float3 paint=material*light*lerp(.54,1,access);
    paint+=rim*(.056+.08*metal)*lerp(float3(.62,.93,.78),amber,coin);
    float coat=.064+shiny*.078+.115*metal+handheld*.113;
    float3 alloy=lerp(float3(.84,.92,1),float3(1,.72,.32),coin);
    paint+=alloy*coat*(sparkle*1.14+band*(.085+.36*metal))*access;
    paint+=coin*(.07+saturate(dot(nv,sun))*.05)*c;
    float gold=pool(w,float3(-3.89,-3.3,76.2),.059)+pool(w,float3(-15.33,1,74.31),.049)
               +pool(w,float3(9,1.1,6.1),.033);
    float jade=pool(w,float3(0,2.1,16.6),.019)+pool(w,float3(15.67,1,95.88),.048);
    float flame=.965+.027*sin(_Time.y*4.1)+.018*sin(_Time.y*7.7);
    // The first two districts occupy separate Z ranges at the same X.
    float island=floor(.5+w.x/180);
    float region=island<.5?step(40,w.z):min(island+1,8);
    float2 mapUV=(w.xz-float2(island*180-32,region==1?30:-12))/float2(64,128);
    float4 court=UNITY_SAMPLE_TEX2DARRAY(_Courts,float3(saturate(mapUV),region));
    float ground=(1-smoothstep(.12,2.7,abs(w.y)))*(1-handheld);
    float openAir=1-ground*(.205*court.r+.11*court.a)-.067*court.a*(1-handheld);
    float standing=1-.49*court.g*(1-smoothstep(.055,.34,abs(w.y)))*saturate(n.y)*(1-handheld);
    float sunspot=(1-court.r)*(1-court.a);
    paint*=standing*openAir;
    paint+=ground*sunspot*float3(.072,.046,.011)*(.5+material);
    paint+=court.b*flame*float3(.357,.176,.043)*(.45+material)*lerp(.57,1,ground)*saturate(1.21-abs(w.y-1.25)*.22)*(1-handheld*.57);
    paint+=(pools*float3(.48,.191,.026)+gold*float3(.37,.204,.047))*flame*(.5+material);
    paint+=jade*float3(.012,.42,.327)*(.42+material);
    paint*=1-.21*saturate(-w.y*.37);
    // Brushwork follows the moving local frame. The old glow and attack
    // cues retain a clean silhouette even on highly patterned armour.
    float family=i.inlay.w;
    if(family>.5 && _Lit>.5)
    {
        float3 p=i.inlay.xyz;
        float wear=family<8.5?1:0;
        bool haft=wear>.5 && family!=8 && abs(p.x)<.042 && abs(p.z)<.044;
        bool gem=baseTint.b>baseTint.r*1.46 && baseTint.g>.48;
        float bandNo=coin>.5?2:(baseTint.x>baseTint.y*1.32?1:baseTint.b>baseTint.g*1.08?3:0);
        float2 scroll=wear>.5?float2(p.y*1.69+.13,(p.x+p.z)*9.16+.5):
            float2(i.uv.x*.49,i.uv.y*3.64);
        if(haft)scroll=float2(p.y*2.49+.5,(p.x+p.z)*12+.5);
        if(family==1 && p.y>.255)scroll=float2(p.y*1.18-.24,p.x*9.7+.5);
        if(family==2)scroll=float2(atan2(p.x,p.y-.18)*1.27324+.5,(length(p.xy-float2(0,.18))-.171)*24.3);
        if(family==3 && p.y>.48)scroll=float2(p.y*2.46,p.x*4.81+.5);
        if(family==4 && p.y>.502)
        {
            // The steel head runs along local X. Give each face a whole
            // taotie, with a separate turned rim at each end.
            float2 side=float2(p.x,atan2(p.y-.674,.001+abs(p.z)));
            float2 plateUV=float2(.622+clamp(side.x,-.169,.169)*.714,
                                  .802+clamp(side.y,-1.42,1.42)*.0635);
            float3 panel=tex2D(_Brocade,plateUV).rgb;
            float sideMask=(1-smoothstep(.158,.175,abs(p.x)))*smoothstep(.51,.541,p.y);
            paint=lerp(paint,panel*(.93+.184*key),sideMask*.94);
            scroll=float2(p.x*1.59+.5,side.y*.63662+.5);
        }
        if(family==6 && p.y>.782)scroll=float2(p.y*1.87+.26,p.x*6.7+.5);
        if(family==7)scroll=float2(atan2(p.x,p.z)*.63662+.5,(p.y+.387)*4.17);
        float2 rc=frac(scroll);
        float2 markUV=float2(rc.x,(3-bandNo)*.25+.006+.238*rc.y);
        float3 enamel=tex2Dgrad(_GoldFoil,markUV,ddx(scroll)*float2(1,.238),ddy(scroll)*float2(1,.238)).rgb;
        float edgeMask=saturate((1-abs(rc.y*2-1))*15);
        float gilding=smoothstep(.53,.93,enamel.r)*smoothstep(.28,.69,enamel.g);
        float weight=(wear>.5?.61:.43)*edgeMask*lerp(1,.64,coin);
        if(gem)weight*=.39;
        if(family==4 && p.y>.51 && abs(p.x)<.175)weight*=.037;
        float3 motif=lerp(paint*(.67+.64*enamel.g),enamel*(.83+.24*key),gilding);
        paint=lerp(paint,motif,weight);
        float shine=saturate(1-abs(dot(normalize(nv+float3(.6,.2,.1)),eye)-.66)*9);
        paint+=alloy*(.19*shine+.066)*(.23+coin+.37*wear);
        if(gem)paint+=baseTint*(.13+.28*rim)+float3(.16,.28,.33)*shine;
        if(i.cloth.y>5.5)
        {
            float3 lacquer=tex2D(_Ginkgo,i.cloth-float2(0,6)).rgb;
            float gilt=smoothstep(.42,.87,lacquer.r)*smoothstep(.30,.66,lacquer.g);
            float3 glaze=lacquer*(float3(.73,.78,.83)+.23*max(key,0)+.1*nv.y+.08*rim);
            glaze+=gilt*amber*(.04+.12*shine+.18*sparkle);
            paint=lerp(paint,glaze,.947);
        }
        else if(i.cloth.y>1.5)
        {
            bool wing=i.cloth.y>3.5;
            float3 silk=wing?tex2D(_Plumage,i.cloth-float2(0,4)).rgb:tex2D(_Brocade,i.cloth-float2(0,2)).rgb;
            float trim=smoothstep(.39,.93,silk.r)*smoothstep(.28,.62,silk.g);
            float3 thread=silk*(float3(.86,.86,.92)+.24*key+.12*rim);
            thread+=trim*amber*(.07+.16*shine+.24*sparkle);
            if(wing && i.cloth.y>4.5)
            {
                float vane=saturate(max(silk.r,silk.b)*1.21);
                thread+=vane*silk*(.196+.135*rim);
            }
            paint=lerp(paint,thread,.915);
        }
        // UV3 carries a local occlusion weight for movable reliefs. Use
        // the carved surface normal for the broad key instead of letting
        // the dominant texture axis put a seam on a round porcelain face.
        if(i.uv.w>1.5)
        {
            float cavity=saturate(i.uv.w-2);
            float edge=1-saturate(abs(dot(n,eye)));
            float sheen=edge*edge*edge;
            if(i.cloth.y<1.5)
            {
                float warm=saturate((baseTint.r-baseTint.b-.034)*3.24)*smoothstep(.3,.838,baseTint.r);
                float unlitRim=dot(n,sun);
                float diffuse=smoothstep(-.49,.876,unlitRim);
                float glaze=pow(saturate(dot(halfRay,n)),24+warm*22);
                float banding=pow(saturate(1-abs(reflect(-eye,n).y-.225)),9);
                float3 bright=float3(.538,.612,.729)+diffuse*float3(.692,.611,.459)+.129*n.y;
                float3 fired=baseTint*bright;
                float3 accent=lerp(float3(.731,.923,1),float3(1,.791,.387),warm);
                fired+=accent*((.112+.294*warm)*glaze+(.047+.081*warm)*banding);
                fired+=accent*sheen*(.086+.143*warm);
                paint=lerp(paint,fired,.807-.154*warm);
            }
            paint*=1-cavity*float3(.586,.569,.493);
        }
        if(family==7 && abs(p.y+.263)<.115 && abs(p.x)<.113)
        {
            float2 detail=float2(atan2(p.x,.003+abs(p.z))*.165,(p.y+.26)*2.08);
            float3 shade=tex2D(_Crests,float2(.249,.255)+detail).rgb;
            float mask=smoothstep(.27,.52,baseTint.g)*(1-smoothstep(.204,.233,length(detail)));
            paint=lerp(paint,shade+float3(.22,.102,.009),mask*.83);
        }
        if(family==8)
        {
            float radius=length(p.xy);
            bool back=p.z<.071;
            float2 picture=back?float2(.247,.756):float2(.749,.753);
            float2 emblemUV=picture+float2(back?1:-1,1)*p.xy*(back?1.185:1.143);
            float3 plate=tex2D(_Crests,emblemUV).rgb;
            float visible=1-smoothstep(back?.189:.194,back?.2:.206,radius);
            if(back)visible*=smoothstep(.063,.075,radius);
            paint=lerp(paint,plate*(.89+.21*key+.129*shine)+.115*sparkle*amber,visible*.95);
        }
    }
    c=lerp(baseTint*1.13,paint,_Lit);
    if(_Lit<.5 && id==13 && handheld<.5)
        c=baseTint*(.9+.26*grains)*flame+float3(.08,.044,.016);
    if(id==15)
    {
        // Two counter-moving ripples are evaluated only on real water.
        float2 uv=w.xz*float2(.145,.27);
        float2 wave=UNITY_SAMPLE_TEX2DARRAY(_Relief,float3(uv+_Time.y*float2(.033,.011),11)).xy;
        wave+=UNITY_SAMPLE_TEX2DARRAY(_Relief,float3(uv.yx*1.9-_Time.y*float2(.012,.044),11)).yx;
        float3 ripple=normalize(float3((wave.x-1)*.73,1,(wave.y-1)*.73));
        float3 seaRay=reflect(-eye,ripple);
        float f=pow(1-saturate(dot(eye,ripple)),3);
        float3 horizon=lerp(float3(.32,.72,.8),float3(.48,.44,.7),step(800,w.x));
        float sky=smoothstep(.25,.97,dot(seaRay,normalize(float3(.4,.45,1))));
        c=lerp(baseTint,horizon,(.08+.44*f)*(.4+.6*sky))+
          pow(saturate(dot(seaRay,normalize(float3(.4,.4,1)))),96)*float3(.86,.72,.52);
    }
 float range=length(v);
 float fog=1-exp(-pow(max(0,range-4)*.033,1.6));
 float3 haze=lerp(float3(.24,.52,.52),float3(.99,.82,.54),saturate(.1+normalize(v).y*2.6+max(0,normalize(v).x)*.2));
 float chapter=floor(.5+_WorldSpaceCameraPos.x/180);
 if(chapter>0){
 float3 lo=0,hi=0,tone=1;
 if(chapter==1){lo=float3(.67,.39,.25);hi=float3(1,.8,.47);tone=float3(1.09,.95,.86);}
 if(chapter==2){lo=float3(.073,.36,.47);hi=float3(.61,.88,.93);tone=float3(.86,1,1.11);}
 if(chapter==3){lo=float3(.43,.12,.08);hi=float3(1,.48,.22);tone=float3(1.16,.78,.64);}
 if(chapter==4){lo=float3(.19,.14,.32);hi=float3(.58,.43,.78);tone=float3(.84,.78,1.14);}
 if(chapter==5){lo=float3(.22,.31,.54);hi=float3(.59,.82,.99);tone=float3(.91,.92,1.15);}
 if(chapter>=6){lo=float3(.11,.13,.23);hi=float3(.37,.33,.43);tone=float3(1,.88,.84);}
 haze=lerp(lo,hi,saturate(.23+normalize(v).y*2.05));
 fog=1-exp(-pow(max(0,range-7)*.027,1.5));
 if(chapter==7){
     haze=lerp(float3(.17,.27,.39),float3(.5,.48,.68),saturate(.14+normalize(v).y*1.35));
     fog=1-exp(-pow(max(0,range-9)*.016,1.52));
     tone=float3(.94,1,1.2);
     // Warm pools around the gunwale. Keep the center quiet for cues.
     float radius=length(w.xz-float2(1260,20));
     float ring=saturate(1-abs(radius-10)*.34);
     c+=float3(.12,.052,.017)*ring*ring*_Lit*saturate(n.y);
 }
 if(chapter==10)
 {
     tone=BasinTone();
     float3 sunprint=tex2D(_LakeLight,(w.xz-float2(1800,0))/168+.5).rgb;
     float floorArea=_Lit*step(.46,n.y)*(1-handheld)*step(abs(w.y-5.051),.13);
     c*=1-floorArea*(sunprint.r*.233+sunprint.g*.18);
     c+=float3(.704,.321,.107)*sunprint.b*flame*(_Lit*.171+floorArea*.34)*(.61+DayFall());
     float light=pow(saturate(1-abs(n.y)),2.1)*saturate(dot(-normalize(v),n));
     c+=float3(.152,.083,.019)*max(0,dot(n,SunBearing()))+float3(.015,.026,.043)*light;
     c=BasinMist(c*lerp(float3(1,1,1),tone,_Lit),w);
     fog=0;tone=1;
 }
 c*=lerp(float3(1,1,1),tone,_Lit);
 }
 c=lerp(c,haze,saturate(fog));
 // Authored vertex colours and lighting ramps use a display-space palette.
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 return float4(c,1);
 }
 ENDCG
 }
 }
}
