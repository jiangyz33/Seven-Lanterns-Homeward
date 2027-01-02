using UnityEngine;
using System.Collections.Generic;

public static partial class Places
{
    static void Spire(Batch b,Batch g,Vector3 p,int levels=5,float scale=1,float yaw=22.5f)
    {
        b.Push(p,yaw,scale);g.Push(p,yaw,scale);
        const int n=8;
        b.grain=Grain.Marble;b.Drum(0xaea787,P(0,-.145f,0),4.03f,3.92f,.26f,8);b.grain=Grain.Auto;
        for(int k=0;k<levels;k++)
        {
            float h=k==0?0:4.4f+(k-1)*3.32f;
            float ht=k==0?4.4f:3.32f;
            float r=3.31f-k*.36f;
            float roof=r+2.34f;
            bool last=k==levels-1;
            b.Drum(0x372918,Up*(h+ht-.41f),r+.539f,r+.723f,.366f,n);
            b.Drum(0x90331d,Up*(h+ht-.091f),r+.805f,r+.83f,.185f,n);
            b.Drum(0xe29d43,Up*(h+ht+.091f),r+.83f,r+.83f,.072f,n);
            for(int i=0;i<n;i++)
            {
                float angle=i*45;
                Vector3 a=Turn(angle),d=Turn(angle+45),side=(d-a).normalized;
                var post=Up*h+a*r;
                b.Drum(0x9e2813,post,.194f,.169f,ht,9);
                if(k==0)b.Block(post+Up*1.783f,P(.36f,3.55f,.36f));
                foreach(float band in new[]{.17f,ht-.63f,ht-.55f})b.Drum(Brass,post+Up*band,.205f,.21f,.069f);
                for(int e=0;e<3;e++)
                    b.Bar(e==2?Brass:0x1a4245,post+Up*(ht-.438f-e*.127f)-side*(.74f-e*.16f),post+Up*(ht-.438f-e*.127f)+side*(.74f-e*.16f),.155f);
                b.Bar(0x962d19,post+Up*(ht-1.22f),a*(r+1f)+Up*(h+ht-.093f),.16f);
                if(k>0)
                {
                    b.Quad(0x8b341c,a*r+Up*h,d*r+Up*h,d*r+Up*(h+ht-.56f),a*r+Up*(h+ht-.56f),true);
                    Vector3 center=(a+d)*(.503f*r)+Up*(h+ht*.582f);
                    float half=.24f*r;
                    g.Quad(0xffb045,center-side*half-Up*.61f,center+side*half-Up*.61f,center+side*half+Up*.61f,center-side*half+Up*.61f,true);
                    center+=(a+d)*.026f;
                    for(int l=-2;l<=2;l++)b.Bar(Beam,center+side*(half*l*.5f)-Up*.643f,center+side*(half*l*.5f)+Up*.631f,.064f);
                    foreach(float dy in new[]{-.62f,.38f,.63f})b.Bar(Gold,center-side*half+Up*dy,center+side*half+Up*dy,.058f);
                }
                Vector3 Peak(float u,float v)
                {
                    float e=Mathf.Abs(u*2-1);
                    float rise=(last?3.55f:1.93f)*v*v+.859f*Mathf.Pow(e,5)*(1-v)+.48f*v;
                    return Vector3.Lerp(a,d,u)*Mathf.Lerp(roof,last?.17f:r-.85f,v)+Up*(rise+h+ht);
                }
                for(int j=0;j<7;j++)
                {
                    float lo=j/7f,hi=(j+1)/7f;
                    b.grain=Grain.Roof;
                    for(int l=0;l<3;l++)
                    {
                        float v=l/3f,t=(l+1)/3f;
                        b.Quad(0x244652,Peak(lo,v),Peak(hi,v),Peak(hi,t),Peak(lo,t),true);
                    }
                    b.grain=Grain.Auto;
                    b.Bar(0x091f28,Peak(lo,0),Peak(hi,0),.204f);
                    b.Bar(0xf3a644,Peak(lo,0)-Up*.107f,Peak(hi,0)-Up*.107f,.045f);
                    if(j==0)
                    {
                        for(int l=0;l<4;l++)b.Bar(Brass,Peak(0,l*.25f)+Up*.1f,Peak(0,(l+1)*.25f)+Up*.1f,.127f);
                        var edge=Peak(0,0);
                        b.Stone(Gold,edge+Up*.267f,.118f,.327f,.118f);
                        if(k<1 || last)Light(b,g,edge-Up*1.65f,.869f,true);
                        else{
                            b.Bar(Rope,edge-Up*.58f,edge,.024f);
                            g.Stone(0xffb643,edge-Up*.695f,.146f,.213f,.146f);
                            b.Drum(Red,edge-Up*1.219f,.037f,.062f,.337f,6);
                        }
                    }
                }
            }
        }
        float top=4.4f+(levels-1)*3.32f+4;
        b.Drum(Brass,Up*top,.198f,.036f,2.833f);
        for(int j=0;j<5;j++)b.Drum(Gold,Up*(top+j*.321f),.54f-j*.066f,.347f-j*.046f,.122f,12);
        g.Stone(0xffcd79,Up*(top+2.46f),.267f,.61f,.267f);
        b.Pop();g.Pop();
    }
    static void Arches(Transform parent,Vector3 a,Vector3 d,int pieces,float lift,int count)
    {
        var b=new Batch(parent,count==1?"一拱 · 听潮":"七拱 · 流霞");var g=Glow(b);
        var along=d-a;along.y=0;
        var side=Vector3.Cross(Up,along.normalized);
        float yaw=Mathf.Atan2(along.x,along.z)*Mathf.Rad2Deg;
        Vector3 Span(float u)=>Vector3.Lerp(a,d,u)+Up*(lift*Mathf.Sin(u*Mathf.PI));
        const float width=1.79f;
        for(int j=0;j<pieces;j++)
        {
            float u=j/(float)pieces,v=(j+1f)/pieces;
            var x=Span(u);var y=Span(v);
            var unit=y-x;float length=unit.magnitude;
            var normal=Vector3.Cross(unit.normalized,side);
            var mid=(x+y)*.5f-normal*.106f;
            b.Block(mid,P(width*2,.212f,length+.017f),yaw,-Mathf.Asin(unit.y/length)*Mathf.Rad2Deg);
            b.grain=count==1?Grain.Path:Grain.Deck;
            b.Beam(count==1?0xb29e83:0x964326,mid,side*width,normal*.1f,unit*.503f);
            b.grain=Grain.Auto;
            for(int s=-1;s<=1;s+=2)
            {
                var dx=side*s*1.704f;
                var f=x+dx;var z=y+dx;
                for(int n=0;n<2;n++)
                {
                    var h=Up*(n==0?.493f:.914f);
                    b.Bar(0xb9361a,f+h,z+h,n==0?.078f:.126f);
                }
                b.Bar(0x662519,f-Up*.218f,z-Up*.218f,.189f);
                b.Bar(Brass,f-Up*.118f,z-Up*.118f,.058f);
                if(j%2==0)
                {
                    b.Box(Red,f+Up*.527f,.148f,1.13f,.148f,yaw);
                    b.Drum(Gold,f+Up*1.039f,.145f,.113f,.16f,6);
                    if(j%8==0)Light(b,g,f-Up*.177f,.989f);
                }
                // The visible arch is a ring of voussoirs, never a flat slab.
                float hp(float f0)=>Mathf.Pow(Mathf.Abs(Mathf.Repeat(f0*count,1)*2-1),2.62f);
                Vector3 ar=f-Up*(.56f+hp(u)*3.65f),br=z-Up*(.56f+hp(v)*3.65f);
                b.grain=Grain.Wall;
                b.Quad(count==1?0x819892:0x5a4f43,f-Up*.13f,z-Up*.13f,br,ar,true);b.grain=Grain.Auto;
                b.Bar(0xbca887,ar,br,.226f);
                if(s>0)b.Quad(0x464b45,ar,br,br-2*dx,ar-2*dx,true);
            }
        }
        for(int j=1;j<count;j++)
        {
            var pos=Span(j/(float)count);
            b.Box(Slate,pos-Up*(pos.y*.5f+.2f),3.899f,pos.y+.42f,.859f,yaw);
        }
        b.Flush();g.Flush();
    }
}
