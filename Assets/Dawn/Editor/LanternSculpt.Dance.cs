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
    static void Dance(Chisel g,string slot)
    {
        const int Star=0x1fb95e2;
        if(slot=="head"){Mask(g,false);return;}
        if(slot=="body"){Jacket(g,false);return;}
        if(slot=="hem"){Coat(g,false);return;}
        if(slot!="l"&&slot!="r")return;
        g.Clear();
        float s=slot=="l"?-1:1;
        V A(float x,float y,float z)=>P(x*s,y,z);
        V elbow=A(.322f,-.151f,.137f),palm=A(.617f,-.192f,.33f);
        g.Sweep(Lilac,12,8,t=>Mid(O,elbow,palm,t),
            t=>.126f-.051f*t+Bulge(t)*.019f,Z,1,t=>Mix(Violet,Snow,t));
        g.Egg(Violet,O,P(.226f,.238f,.226f),14,8);
        g.Hoop(Gold,L(elbow,palm,.73f),palm-elbow,.097f,.022f,14,6);
        g.Vane(Violet,A(.162f,.068f,.003f),A(.418f,-.672f,.183f),
            A(1.228f,-.919f,-.299f),.218f,.071f,Z,2,16,10,Lilac,.131f*s,.05f,53*s);
        g.Arch(Gold,A(.162f,.068f,.077f),A(.418f,-.672f,.28f),A(1.228f,-.919f,-.299f),.022f,.007f,6,11);
        Blossom(g,A(.062f,.101f,.187f),.13f,Star);
        if(s>0)
        {
            V pommel=P(.367f,-.341f,.26f),guard=P(.842f,-.014f,.357f);
            Grip(g,palm,guard-pommel,.129f,Shell);
            g.Rod(Bark,pommel,guard,.048f,.054f,10);
            g.Bead(Gold,pommel,.07f,8);
            Sabre(g,guard,P(2.047f,1.053f,.558f),.094f,Star,.095f);
            g.Hoop(Gold,guard,Z,.161f,.021f,20);
            return;
        }
        Grip(g,palm,A(1,.29f,0),.12f,Shell);
        var heel=palm+Z*.109f;
        // Each leaf of the fan alternates between the crest of a fold
        // and its valley. The ribs sit against the pleats on both sides.
        V Fan(float u,float t)
        {
            float rad=(228-120*u)*Deg2Rad;
            float r=.222f+.829f*t+.015f*Cos(12*PI*u)*t;
            float z=.065f*Cos(12*PI*u)*r+.092f*Sin(PI*t)+.039f*t;
            return heel+P(Cos(rad)*r,Sin(rad)*r,z);
        }
        g.Brocade(2,1,24,7,Violet,Dusk,Gold,Fan,(u,t)=>Z*.028f);
        for(int j=0;j<=12;j++)
        {
            float u=j/12f;
            g.Rod(Gold,heel,Fan(u,0),.019f,.013f,6);
            g.Sweep(Gold,6,8,t=>Fan(u,t)+Z*.009f,t=>j==0||j==12?.019f:.011f);
            if(j%2==0)g.Bead(Star,Fan(u,1)+Z*.017f,.026f,6);
        }
        g.Sweep(Star,5,36,t=>Fan(t,1),t=>.011f);
        g.Coin(Gold,heel+Z*.061f,Z,.084f,.036f);
        Blossom(g,heel+Z*.099f,.092f,Star);
        g.Cord(Gold,.012f,5,heel,heel+A(.055f,-.177f,.044f),heel+A(.123f,-.307f,.064f));
        g.Leaf(Star,Blush,heel+A(.123f,-.307f,.064f),heel+A(.174f,-.506f,.066f),.041f,.041f,Z);
    }
}
