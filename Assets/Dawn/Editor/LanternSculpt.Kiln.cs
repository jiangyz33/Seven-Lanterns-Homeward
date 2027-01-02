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
    // Cast iron, kiln bricks and gold pins. The head, boiler, rotating
    // skirt, and two press heads still travel on five independent pivots.
    static void Kiln(Chisel g,string slot)
    {
        const int Iron=0x293345,NightIron=0x202437,Cinder=0x6a3632,BronzeRed=0xb04c27;
        g.Clear();
        if(slot=="head")
        {
            g.Turn(NightIron,O,28,O,P(0,-.433f),P(.51f,-.364f,.52f),P(.665f,-.178f,.719f),
                P(.775f,.186f,.774f),P(.711f,.405f,.69f),P(.388f,.554f,.396f),P(0,.598f));
            g.SilkTurn(Iron,1,4,8,5,(t,a)=>{
                float r=.854f-.174f*t+.041f*Bulge(t);
                return P(Sin(a)*r,.349f+.204f*t-.041f*Cos(4*a)*(1-t),Cos(a)*r);
            },null,true,true);
            g.Hoop(Copper,Y*.556f,Y,.689f,.042f,28);
            g.Hoop(Gold,Y*.394f,Y,.846f,.026f,32);
            g.Coin(Bronze,Y*.599f,Y,.437f,.064f);
            g.Coin(Gold,Y*.672f,Y,.228f,.047f);
            g.Vane(Bronze,O+P(0,-.211f,.858f),P(0,.239f,1.059f),P(0,.61f,.686f),
                .168f,.078f,Z,-1,10,8,Gold);
            g.Vane(Spark,P(0,-.021f,.961f),P(0,.156f,1.026f),P(0,.378f,.95f),.056f,.028f,Z);
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(s*x,y,z);
                V slit=A(.099f,.117f,.768f),corner=A(.59f,.179f,.606f);
                g.Vane(Coal,slit,A(.38f,.116f,.781f),corner,.139f,.099f,Z);
                g.Vane(Spark,slit+Z*.056f,A(.38f,.086f,.945f),corner+Z*.06f,
                    .054f,.052f,Z,-1,11,8,Fire);
                g.Vane(Copper,A(.043f,.162f,.868f),A(.475f,.355f,.841f),A(.798f,.286f,.366f),
                    .126f,.087f,Z,-1,10,8,Champ);
                g.Arch(Gold,A(.124f,.18f,.889f),A(.496f,.244f,.892f),A(.731f,.305f,.439f),.022f,.011f);
                g.Spike(Copper,Champ,.118f,9,Z,1,A(.523f,.303f,.362f),A(.839f,.494f,.123f),A(1,.829f,-.219f));
                g.Coin(Copper,A(.743f,.123f,.086f),s*X,.251f,.093f,14);
                g.Coin(Gold,A(.854f,.123f,.086f),s*X,.11f,.052f,9);
                g.Vane(Iron,A(.186f,-.348f,.627f),A(.593f,-.144f,.909f),
                    A(.763f,.095f,.388f),.198f,.12f,Z,-1,10,8,Steel);
                for(int j=0;j<3;j++)
                {
                    float x=.109f+.109f*j;
                    V lower=A(x*.813f,-.337f+.022f*j,.657f-.033f*j);
                    V upper=A(x,-.047f,.801f-.039f*j);
                    g.Rod(Copper,lower,upper,.05f,.061f);
                    g.Rod(Fire,lower+Z*.056f,upper+Z*.061f,.014f);
                }
            }
            return;
        }
        if(slot=="body")
        {
            // Barrels and turned rails. The middle brace drops below the
            // firebox rather than masking its orange warning diamond.
            g.SilkTurn(Iron,1,4,10,10,(t,a)=>{
                float r=1.027f+.126f*t+.121f*Bulge(t);
                return P(Sin(a)*r,-1.548f+2.515f*t,Cos(a)*r*.867f);
            },null,true,true);
            g.SilkTurn(Cinder,1,6,6,3,(t,a)=>P(Sin(a)*(1.657f-.167f*t),-1.931f+.397f*t,
                Cos(a)*(1.441f-.078f*t)),null,true,true);
            g.Sweep(Bronze,7,36,t=>Rad(360*t,1.471f,-1.54f),t=>.106f,Y,.746f,null,true);
            for(int k=0;k<4;k++)
            {
                float y=new[]{-1.371f,-.654f,.55f,.841f}[k];
                float r=k==3?1.211f:1.298f;
                V Collar(float t)=>P(Sin(2*PI*t)*r,y,Cos(2*PI*t)*r*.896f);
                g.Sweep(k==3?Iron:Copper,8,36,Collar,t=>.073f,Y,.935f,null,true);
                g.Sweep(Spark,5,36,t=>Collar(t)+Y*.081f,t=>.019f,Y,1,null,true);
            }
            g.Hoop(Bronze,Z*1.073f+Y*.061f,Z,.532f,.077f,32,8);
            g.Hoop(Gold,Z*1.142f+Y*.061f,Z,.487f,.028f,32,6);
            for(int j=0;j<12;j++)g.Bead(j%2==0?Gold:Bronze,Clock(j*30,.543f,1.158f)+Y*.061f,.054f,7);
            for(int side=-1;side<=1;side+=2)
            {
                float s=side;
                V A(float x,float y,float z)=>P(s*x,y,z);
                g.Egg(Cinder,A(.819f,.156f,.61f),P(.514f,.624f,.522f),16,8);
                for(int k=0;k<5;k++)
                {
                    V at=A(.643f,.495f-.183f*k,1.088f);
                    g.Arch(k%2==0?Gold:BronzeRed,at,at+A(.337f,.009f,.088f),at+A(.521f,-.036f,-.232f),.064f,.043f);
                }
                g.Cord(Copper,.064f,8,A(.573f,-.107f,1.116f),A(.859f,-.518f,.969f),
                    A(1.03f,-.977f,.806f),A(1.376f,-1.573f,.546f));
                for(int k=0;k<2;k++)
                {
                    float x=.892f+.427f*k,y=2.036f-.438f*k,z=-.786f-.29f*k;
                    V top=A(x,y,z);
                    g.Turn(Iron,top,18,O,P(0,.139f-y),P(.303f,.153f-y,.303f),
                        P(.329f,.277f-y,.329f),P(.236f,-.282f,.236f),P(.289f,-.121f,.289f),P(.223f,.059f,.223f),P(0,.094f));
                    g.SilkTurn(Cinder,1,3,6,3,(t,a)=>top+P(.332f*Sin(a),-.259f+.254f*t,.332f*Cos(a)),null,true,true);
                    g.Hoop(Bronze,top-Y*.243f,Y,.327f,.037f,16);
                    g.Hoop(Gold,top,Y,.346f,.031f,18);
                    g.Coin(Spark,top+Y*.052f,Y,.251f,.042f,14);
                    for(int j=-1;j<=1;j++)
                    {
                        var p=top+A(.123f*j,.043f,.009f);
                        int firstFire=g.Count;
                        g.Vane(Fire,p,p+A(.047f*j,.297f,-.118f),p+A(.082f*j,.586f-.127f*Abs(j),-.22f),
                            .119f,.097f,Z,-1,7,7,Spark);
                        Flame(g,firstFire,p,s,j,k);
                    }
                    g.Cord(Copper,.074f,8,A(.365f+.269f*k,-.821f,-1.061f),A(.69f+.329f*k,-.602f,-1.194f),
                        A(x,.236f,z-.272f),A(x,y-.339f,z-.212f));
                }
            }
            g.Coin(Iron,-Z*1.096f,-Z,.559f,.085f,22);
            g.Hoop(Copper,-Z*1.181f,Z,.523f,.06f,24);
            for(int j=-3;j<=3;j++)
            {
                float y=.12f*j,x=Sqrt(.212f-y*y);
                g.Rod(Bronze,P(-x,y,-1.175f),P(x,y,-1.175f),.048f);
                g.Rod(Fire,P(-x,y,-1.227f),P(x,y,-1.227f),.012f);
            }
            return;
        }
        if(slot=="l"||slot=="r")
        {
            float s=slot=="l"?-1:1;
            V A(float x,float y,float z)=>P(x*s,y,z);
            var axis=A(.193f,0,.048f);
            g.Egg(Iron,axis,P(.639f,.621f,.631f),18,10);
            g.Hoop(Copper,axis+Z*.346f,Z,.524f,.078f,22);
            g.Hoop(Spark,axis+Z*.536f,Z,.351f,.033f,22);
            g.Coin(Cinder,axis+Z*.511f,Z,.341f,.113f,16);
            g.Coin(Bronze,axis+Z*.622f,Z,.244f,.037f,9);
            g.Coin(Gold,axis+Z*.667f,Z,.139f,.045f,6);
            g.Hoop(Bronze,axis-Z*.441f,Z,.411f,.07f,18,6);
            for(int j=0;j<8;j++)
            {
                var bolt=axis+Clock(j*45,.501f,.432f);
                g.Bead(Gold,bolt,.053f,6);
            }
            var head=A(.553f,-1.512f,.389f);
            g.Rod(Iron,axis,head,.303f,.202f,12);
            for(int k=-1;k<=1;k++)
            {
                var end=head+A(.177f*k,.257f,.023f);
                var start=A(.247f+.177f*k,-.207f,.261f);
                g.Rod(Silver,start,end,.066f);
                g.Rod(Copper,L(start,end,.615f),end,.086f,.084f,8);
                g.Hoop(Gold,L(start,end,.624f),end-start,.091f,.011f,10,5);
            }
            g.Arch(Cinder,axis+A(.303f,-.216f,0),A(1.13f,-.753f,-.409f),head+A(.311f,.323f,-.097f),.103f,.086f,8,9);
            g.SilkTurn(Iron,1,3,8,6,(t,a)=>head+P(Sin(a)*(.631f-.079f*t),t-.512f,Cos(a)*(.631f-.079f*t)),null,true,true);
            g.Turn(Bronze,head,22,O,P(0,-.522f),P(.58f,-.514f,.58f),P(.662f,-.477f,.662f),
                P(.674f,-.297f,.674f),P(.619f,-.226f,.619f),P(.524f,-.22f,.524f),P(0,-.217f));
            g.Hoop(Spark,head-Y*.485f,Y,.637f,.038f,22);
            g.Hoop(Bronze,head+Y*.434f,Y,.567f,.061f,22);
            g.Coin(Iron,head+Y*.506f,Y,.411f,.086f,14);
            for(int k=0;k<9;k++)g.Bead(Gold,head+Rad(40*k,.664f,-.343f),.047f,6);
            return;
        }
        if(slot=="hem")
        {
            for(int j=0;j<12;j++)
            {
                var v=Rad(30*j);
                g.Vane(j%3==0?Copper:Cinder,v*1.267f+Y*.452f,v*1.676f,v*1.374f-Y*.436f,
                    .283f,.138f,v,-1,7,7,j%3==0?Champ:Bronze);
                g.Vane(Gold,v*1.44f+Y*.304f,v*1.769f,v*1.563f-Y*.091f,.094f,.039f,v,-1,5,6,Champ);
            }
        }
    }
}
