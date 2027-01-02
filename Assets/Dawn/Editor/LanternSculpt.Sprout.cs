using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal static partial class LanternSculpt
{
    static void Sprout(Chisel g,string slot,bool cave)
    {
        int baseCol=cave?Midnight:Fir,tip=cave?Sea:Moss,light=cave?Frost:Sun;
        float radius=cave?.612f:.699f;
        if(slot=="head")
        {
            // Follow the existing uneven contour of the red and blue caps,
            // including the hand-painted crown and its off-centre peak.
            V Top(float u,float v)
            {
                float flute=Sin(PI*u*18);
                float r=v*radius*(1+.038f*flute*v);
                float height=.517f-.472f*Pow(v,1.63f)+.032f*v*flute+.063f*v*Sin(PI*u*2f);
                return Rad(u*360,r,height)-X*(.056f*(1-v));
            }
            for(int j=0;j<9;j++)
            {
                float u=(j+.25f)/9f;
                g.Sweep(cave?Silver:Gold,5,8,t=>Top(u,.057f+.94f*t)+Y*.005f,
                    t=>.012f-.006f*t);
                var dir=Rad(360*u);
                var endpoint=Top(u,1)-Y*.032f;
                g.Vane(cave?Blue:Shell,dir*.112f+Y*.056f,
                    dir*.467f-Y*.186f,endpoint,.114f,.043f,-Y,-1,8,6,cave?Glass:Champ);
                var stud=Top(u,.674f);
                g.Bead(cave?Sea:Champ,stud,.038f,7);
                g.Bead(light,stud+Y*.032f+dir*.011f,.017f,6);
                if(cave&&j%3==1)
                {
                    g.Vane(Blue,Top(u,.37f),Top(u,.835f)+Y*.126f,
                        Top(u,1)+dir*.127f+Y*.217f,.098f,.059f,Y,-1,8,7,Sea);
                }
            }
            g.Sweep(cave?Glass:Copper,6,54,t=>Top(t,1)-Y*.03f,t=>.024f,Y,1,null,true);
            g.Offset(P(0,cave?.065f:.109f,-.028f));
            return;
        }
        if(slot=="tuft")
        {
            V shift=P(0,cave?.065f:.109f,-.028f);
            int stems=cave?5:7;
            for(int i=0;i<stems;i++)
            {
                V n=Rad(i*360f/stems);
                float h=cave?.22f:.114f;
                var end=n*(cave?.132f:.177f)+Y*(h+.027f*Sin(i*11));
                int firstLeaf=g.Count;
                g.Vane(cave?Jade:Rust,O,n*.172f+Y*.011f,end,.061f,.034f,n,
                    -1,7,6,cave?Sea:Ochre);
                g.Bead(light,end,.019f,6);
                g.Swing(firstLeaf,shift,2.66f+.079f*i,.72f*i);
            }
            g.Offset(shift);
            return;
        }
        if(slot!="body")return;
        g.Clear();
        var profile=new[]{P(.223f,-.778f,.209f),P(.144f,-.476f,.126f),P(.286f,-.136f,.246f),
            P(.266f,.074f,.218f),P(.174f,.27f,.144f),P(.131f,.479f,.119f)};
        g.SilkTurn(baseCol,cave?6:2,3,8,12,(t,a)=>{
            var p=Through(t,profile);
            return P(p.x*Sin(a),p.y,p.z*Cos(a));
        },null,true,true);
        for(int n=0;n<12;n++)
        {
            var q=Quaternion.Euler(0,n*30,0);
            float extension=.651f+.113f*Sin(n*21.78f);
            var from=q*P(0,-.716f,.069f);
            var to=q*P(.096f,-.452f+.183f*Cos(n*2.9f),extension);
            var ctrl=q*P(.111f,-.153f,.412f);
            g.Vane(n%2==0?baseCol:Fir,from,ctrl,to,.201f,.068f,Y,-1,
                9,8,n%2==0?tip:Teal,.093f,.106f,16*Sin(n));
            if(n%2==0)
            {
                g.Arch(cave?Sea:Champ,from+Y*.008f,ctrl+Y*.104f,to,.013f,.006f,5,6);
                var point=to+Y*.157f;
                g.Arch(baseCol,from,ctrl+Y*.17f,point,.021f,.007f,5,6);
                g.Egg(light,point,P(.03f,.056f,.03f),7,4);
            }
        }
        for(int j=1;j<8;j++)
        {
            V dir=Rad(j*45);
            g.Vane(baseCol,dir*.107f-Y*.452f,dir*.459f-Y*.196f,dir*.248f+Y*.162f,
                .096f,.055f,dir,-1,8,6,tip,.143f);
            g.Bead(cave?Opal:Champ,dir*.317f-Y*.007f,.036f,6);
        }
        for(int i=-1;i<=1;i+=2)
        {
            V eye=P(.182f*i,.149f,.188f);
            g.Vane(Coal,eye-.084f*X*i,eye+Z*.058f,eye+P(.099f*i,.074f,-.082f),.048f,.044f,Z,-1,7,6,Ink);
            g.Egg(light,eye+Z*.051f,P(.052f,.029f,.019f),8,4,P(0,i*28,i*22));
        }
    }
    static void Boar(Chisel g,string slot)
    {
        if(slot=="body")
        {
            g.Line(Fir,Copper,(v,uv)=>uv.y>5.8f,p=>P(-p.x,.149f-p.y).normalized*.038f);
            g.Egg(Ink,P(0,.086f,-.023f),P(.638f,.538f,.911f),18,10);
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(s*x,y,z);
                for(int j=0;j<4;j++)
                {
                    float z=.429f-.316f*j;
                    g.Vane(Jade,A(.398f,.077f,z),A(.749f,-.156f,z-.047f),
                        A(.514f,-.317f,z-.177f),.166f,.077f,A(1,0,.137f),-1,7,6,Teal);
                }
                g.Vane(Fir,A(.131f,.36f,-.528f),A(.486f,.166f,-.942f),
                    A(.229f,-.201f,-.931f),.219f,.089f,A(.478f,0,-1),0,8,8,Gold);
            }
            return;
        }
        if(slot=="head")
        {
            g.Original((v,c,u)=>u.y>1.5f||c!=0xffecc4&&c!=0x1ff6237);
            g.Line(Bronze,Gold,(v,uv)=>uv.y>6.48f,p=>P(-p.x,0,-p.z).normalized*.042f);
            g.Egg(Ink,P(0,.023f,-.011f),P(.442f,.387f,.397f),16,9);
            g.Egg(Fir,P(0,-.121f,.297f),P(.221f,.137f,.18f),14,7,P(-11,0));
            g.Egg(Coal,P(0,-.127f,.424f),P(.153f,.074f,.092f),12,6,P(-7,0));
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(s*x,y,z);
                g.Eye(A(.247f,-.051f,.328f),s,.112f,.055f,32,19,Fire,Copper);
                g.Egg(Steel,A(.068f,-.142f,.505f),P(.036f,.017f,.019f),7,4,P(0,s*24,s*20));
                g.Spike(Shell,Cream,.104f,10,Z,.95f,A(.183f,-.136f,.164f),
                    A(.328f,-.167f,.365f),A(.411f,-.038f,.438f),A(.454f,.205f,.462f));
                g.Vane(Jade,A(.261f,-.091f,.167f),A(.538f,.151f,.143f),A(.551f,.321f,-.123f),.113f,.086f,X*s,-1,9,8,Sea);
                g.Vane(Copper,A(.174f,.059f,.397f),A(.41f,.074f,.332f),A(.454f,.121f,.134f),
                    .052f,.041f,Y,-1,7,6,Gold);
            }
            g.Vane(Fir,P(0,.131f,.416f),P(0,.442f,.259f),P(0,.534f,-.024f),.137f,.072f,Y,-1,10,8,Gold);
            return;
        }
        if(slot=="tuft")
        {
            var end=P(.192f,-.29f,-.64f);
            for(int i=1;i<4;i++)
            {
                float t=i*.233f;
                g.Hoop(i==2?Champ:Teal,end*t,end,.139f-.068f*t,.027f,10,5);
            }
            g.Egg(Bronze,end,P(.169f,.16f,.151f),12,6);
            for(int i=0;i<6;i++)
            {
                var v=Clock(60*i);
                g.Leaf(Gold,Champ,end+v*.058f,end+v*.226f-Z*.141f,.067f,.062f,Z,0,6);
            }
            return;
        }
        if(!slot.StartsWith("limb",StringComparison.Ordinal))return;
        g.Original((v,c,u)=>c!=0xffecc4);
        float side=(slot[4]-'0')%2==0?1:-1;
        V knee=P(.234f*side,-.161f,.016f),ankle=P(.282f*side,-.416f,.06f);
        g.Egg(Jade,knee,P(.178f,.149f,.168f),10,6);
        g.Coin(Bronze,knee+side*X*.154f,side*X,.089f,.035f,10);
        g.Bead(Gold,knee+side*X*.191f,.041f,6);
        g.Egg(Ink,ankle,P(.146f,.105f,.119f),10,6);
        for(int j=-1;j<=1;j++)
        {
            V p=ankle+X*j*.079f;
            g.Spike(Shell,Cream,.047f,6,Y,1,p+Y*.033f,p+Z*.08f,p+Z*.163f-Y*.106f);
        }
    }
}
