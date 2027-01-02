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
    // A straw hat, a ferryman's stave and a working hand-lantern. Their
    // proportions leave the seven seals behind the brim legible in combat.
    static void Warden(Chisel g,string slot)
    {
        if(slot=="body")
        {
            Jacket(g,true);
            g.Cord(Scarlet,.061f,7,P(.338f,.401f,-.053f),P(.349f,.281f,-.352f),
                P(0,.139f,-.433f),P(-.356f,.281f,-.352f),P(-.338f,.404f,-.064f));
            g.Coin(Bronze,P(0,.142f,-.412f),-Z,.18f,.068f);
            g.Hoop(Gold,P(0,.142f,-.473f),Z,.136f,.021f,16,5);
            return;
        }
        if(slot=="hem"){Coat(g,true);return;}
        if(slot=="head")
        {
            Mask(g,true);
            var tilt=Quaternion.Euler(1.6f,0,-6.7f);var at=P(0,.197f,-.028f);
            V Canopy(float u,float t)
            {
                float angle=u*2*PI;
                float r=.928f-.808f*t;
                float rise=.374f*t-.061f*Bulge(t)+.007f*Cos(24*angle)*Bulge(t);
                return at+tilt*P(Sin(angle)*r,rise,Cos(angle)*r);
            }
            g.Turn(Bark,at,48,tilt.eulerAngles,P(0,.217f),P(.178f,.231f,.178f),P(.443f,.071f,.443f),P(.732f,.016f,.732f),
                P(.928f,-.028f,.928f),P(.928f,0,.928f));
            g.SilkTurn(0x8c5028,-1,6,16,8,(t,a)=>Canopy(a/(2*PI),t),
                (t,a)=>Mix(0x693322,0xce8241,.471f+.226f*Cos(24*a)+.17f*t));
            g.Sweep(Gold,6,48,t=>Canopy(t,.017f),t=>.018f,Y,1,null,true);
            g.Sweep(Copper,5,48,t=>Canopy(t,.104f),t=>.021f,Y,1,null,true);
            g.Sweep(Scarlet,6,32,t=>Canopy(t,.781f),t=>.024f,Y,1,null,true);
            g.Coin(Bronze,Canopy(.25f,1)-tilt*X*.121f,tilt*Y,.159f,.06f,16);
            g.Bead(Champ,at+tilt*Y*.441f,.068f,9);
            for(int j=0;j<24;j++)
            {
                float u=j/24f;
                g.Sweep(j%4==0?Gold:0x67391d,5,7,t=>Canopy(u,t)+tilt*Y*.006f,
                    t=>j%4==0?.014f:.009f);
                if(j%4!=0||j==0)continue;
                V top=Canopy(u,0),knot=top-Y*(.216f+.088f*Cos(j));
                g.Rod(Scarlet,top,knot,.011f,.016f,6);
                g.Bead(Champ,knot,.031f,6);
                g.Leaf(Sun,Spark,knot,knot-Y*.147f,.034f,.036f,Z);
                g.Leaf(Scarlet,Rust,knot-Y*.131f,knot-Y*.253f,.032f,.028f,Z);
            }
            return;
        }
        if(slot!="l"&&slot!="r")return;
        float s=slot=="l"?-1:1;
        g.Clear();
        V A(float x,float y,float z)=>P(s*x,y,z);
        var wrist=A(.391f,-.693f,.262f);var palm=A(.414f,-.73f,.302f);
        V center=A(.311f,-.295f,.016f);
        var axis=wrist.normalized;
        V side=Axis(axis,Z);V front=V.Cross(side,axis).normalized;
        g.SilkTurn(Scarlet,3,2,12,9,(t,a)=>{
            V c=Mid(O,center,wrist,t);
            float r=.219f+.142f*t*t+.026f*t*Sin(7*a+t);
            return c+r*(side*Sin(a)+front*Cos(a));
        },null,true,true);
        g.Egg(Scarlet,O,P(.244f,.218f,.248f),12,6);
        g.Hoop(Gold,wrist,axis,.374f,.034f,24,6);
        g.Hoop(Copper,Mid(O,center,wrist,.832f),axis,.343f,.022f,22,6);
        g.Coin(Bark,wrist+axis*.018f,axis,.348f,.048f,18);
        Grip(g,palm+Z*.041f,s<0?P(.203f,1,.096f):P(1,.377f,.113f),.181f,Ink);
        g.Vane(Rust,A(.016f,.057f,.018f),A(.871f,.137f,-.166f),
            A(1.335f,-.381f,-.462f),.108f,.058f,Z,-1,14,8,Scarlet,.261f*s,.134f,63*s);
        g.Arch(Champ,A(.016f,.057f,.071f),A(.87f,.141f,-.064f),A(1.335f,-.381f,-.462f),.018f,.007f,6,13);
        if(s>0)
        {
            var guard=P(.731f,-.548f,.342f);var pommel=P(.116f,-.806f,.252f);
            g.Rod(Bark,pommel,guard,.061f,.069f,10);
            for(int j=0;j<4;j++)g.Hoop(Gold,L(pommel,guard,.068f+.261f*j),guard-pommel,.071f,.019f,10,5);
            g.Bead(Champ,pommel,.081f,8);
            Sabre(g,guard,P(2.648f,.263f,.615f),.129f,Spark,.164f);
            for(int j=-1;j<=1;j+=2)
            {
                V t=P(-.121f,.234f,.12f)*j;
                g.Spike(Copper,Champ,.064f,7,Z,1,guard,guard+t*.738f,guard+t+X*.105f);
            }
        }
        else
        {
            var foot=P(-.075f,-1.958f,.142f);var end=P(-.921f,1.046f,.551f);
            g.Rod(0x854324,foot,end,.064f,.057f,12);
            g.Rod(Bronze,foot,L(foot,end,.117f),.084f,.071f,10);
            g.Rod(Gold,L(foot,end,.867f),end,.081f,.046f,10);
            g.Bead(Champ,end,.082f,8);
            g.Arch(Copper,P(-1.261f,.891f,.556f),P(-.923f,.766f,.55f),P(-.587f,.828f,.517f),.029f,.055f,7,10);
            g.Hoop(Gold,P(-1.21f,.841f,.55f),Z,.074f,.015f,14,6);
            int pendant=g.Count;
            V hook=P(-1.21f,.831f,.553f);
            g.Rod(Scarlet,hook,P(-1.21f,.489f,.537f),.017f);
            var lamp=P(-1.21f,.217f,.537f);
            g.Egg(Sun,lamp,P(.232f,.281f,.232f),16,10);
            for(int j=0;j<8;j++)
            {
                V vec=Rad(j*45);
                g.Arch(Bronze,lamp+vec*.143f-Y*.232f,lamp+vec*.363f,
                    lamp+vec*.143f+Y*.232f,.014f,.014f,5,9);
            }
            for(int j=-1;j<=1;j+=2)
            {
                g.Coin(Copper,lamp+Y*.231f*j,Y,.209f,.038f,14);
                g.Hoop(Gold,lamp+Y*.25f*j,Y,.189f,.018f,16,6);
            }
            g.Bead(Gold,lamp-Y*.298f,.047f,7);
            g.Leaf(Scarlet,Ochre,lamp-Y*.304f,lamp-Y*.554f,.051f,.046f,Z);
            g.Swing(pendant,hook,2.88f,-.51f);
        }
    }
}
