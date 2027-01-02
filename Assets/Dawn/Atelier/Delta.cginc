#ifndef DAWN_DELTA
#define DAWN_DELTA
// Painterly display space, before the project's final gamma conversion.
// Only materials in the lake district sample this palette.
float _Hour;
float DayFall(){return saturate(_Hour);}
float Midnight(){return saturate(_Hour-1);}
float3 SunBearing(){return normalize(float3(.267,.197+Midnight()*.132,1));}
float3 BasinTone(){return lerp(lerp(float3(1.04,.998,.97),float3(1.18,.724,.64),DayFall()),float3(.39,.574,.926),Midnight());}
float3 BasinAir(float3 dir){
    float3 a=lerp(lerp(float3(.604,.826,.819),float3(.992,.632,.417),DayFall()),float3(.238,.403,.612),Midnight());
    float3 b=lerp(lerp(float3(1,.943,.775),float3(1,.785,.49),DayFall()),float3(.572,.549,.754),Midnight());
    return lerp(a,b,saturate(.13+dir.y*1.134+.47*max(0,dot(dir,SunBearing()))));
}
float3 BasinMist(float3 col,float3 w){
    float3 v=w-_WorldSpaceCameraPos;
    float dist=length(v);
    float fog=1-exp(-pow(max(0,dist-6)*.0127,1.48));
    float vale=saturate(1-(w.y-2)*.17)*saturate(dist*.026-.64);
    return lerp(col,BasinAir(v/max(.01,dist)),saturate(fog+.127*vale));
}
#ifdef DELTA_SKY
sampler2D _CloudSea;
float3 DeltaHeavens(float3 d){
    float a=atan2(d.x,d.z)*.15915494;
    // A soft crossfade joins the two ends behind the foothills.
    float u=frac(.681+a*2);
    float v=.352+asin(clamp(d.y,-.9999,.9999))*.847;
    float3 plate=tex2Dlod(_CloudSea,float4(.071+.923*u,clamp(v,.008,.992),0,0)).rgb;
    if(u>.93)plate=lerp(plate,tex2Dlod(_CloudSea,float4(.071+.923*(u-1),clamp(v,.008,.992),0,0)).rgb,smoothstep(.93,1,u));
    float upper=smoothstep(.74,1.04,v);
    float3 sky=lerp(plate,lerp(float3(.326,.719,.795),float3(.04,.31,.59),saturate((v-.85)*1.25)),upper);
    sky=lerp(float3(.59,.808,.803),sky,smoothstep(-.084,.13,d.y)*.48+.52);
    float cloud=saturate((sky.r-.37)*1.54);
    float3 late=lerp(float3(.247,.287,.516),float3(1,.529,.355),cloud)+float3(.237,.31,.407)*sky.g;
    late*=.55+.45*sky.b;
    late+=float3(.31,.22,.063)*pow(saturate(1-d.y),3);
    float3 night=sky*float3(.137,.219,.42)+float3(.106,.156,.206)*cloud;
    night+=float3(.097,.119,.217)*pow(saturate(1-d.y),4);
    sky=lerp(lerp(sky,late,DayFall()),night,Midnight());
    float r=distance(d,SunBearing());
    float disc=(1-smoothstep(.053,.055,r));
    float glow=.28*exp(-r*5.6)+.28*exp(-r*16);
    sky+=lerp(float3(1,.723,.324),float3(.56,.82,1),Midnight())*glow;
    sky=lerp(sky,lerp(float3(1,.999,.922),float3(1,.891,.559),DayFall()-Midnight()),disc);
    return sky;
}
#endif
#endif
