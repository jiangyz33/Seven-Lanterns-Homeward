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
    sealed partial class Chisel
    {
        // Keep the shoulder socket at the origin. Only the prepared blade
        // arm is turned. The attack animation cancels this rest angle.
        public void CarrySword()
        {
            Quaternion q=Quaternion.Euler(0,-GroveFoe.CarryAngle,0);
            for(int i=0;i<pos.Count;i++)
            {
                pos[i]=q*pos[i];
                normals[i]=q*normals[i];
            }
        }
        // Only the painted panel is used as the source for the lining.
        // Make one inset copy and weld its boundary to the cut perimeter.
        // Inset directions are radial to keep the mirrored plates symmetric.
        public void Line(int lining,int edge,Func<V,Vector2,bool> pick,Func<V,V> offset)
        {
            var map=new Dictionary<int,int>();
            var border=new Dictionary<(int,int),(int,int)>();
            int In(int i)
            {
                if(!map.TryGetValue(i,out int v))map[i]=v=Put(lining,pos[i]+offset(pos[i]));
                return v;
            }
            void Pair(int i,int j)
            {
                var key=(Min(i,j),Max(i,j));
                if(!border.Remove(key))border.Add(key,(i,j));
            }
            int n=faces[0].Count;
            for(int j=0;j<n;j+=3)
            {
                var s=faces[0];
                int a=s[j],b=s[j+1],c=s[j+2];
                if(!pick((pos[a]+pos[b]+pos[c])/3,uv[a]))continue;
                Tri(lining,In(a),In(c),In(b));
                Pair(a,b);Pair(b,c);Pair(c,a);
            }
            foreach(var pair in border.Values)
            {
                int a=pair.Item1,b=pair.Item2;
                Quad(edge,Put(edge,pos[b]),Put(edge,pos[a]),Put(edge,pos[In(a)]),Put(edge,pos[In(b)]));
            }
        }
    }
    static void Branch(Chisel g,string slot,int id)
    {
        bool heavy=id==3,autumn=id==7;
        int tip=heavy?Champ:autumn?Ochre:Teal;
        int baseCol=heavy?Bronze:autumn?Rust:Fir;
        if(slot=="head")
        {
            // Preserve the signed brushwork on the existing hand-painted
            // fox mask. The new mane grows behind its edge, leaving the
            // animated lines at each eye on top of the lacquer.
            g.Line(Bark,Copper,(v,uv)=>uv.y>6.5f&&uv.x<.5f,p=>P(-p.x*.057f,0,-.034f));
            g.Egg(Fir,P(0,.069f,-.059f),P(.304f,.292f,.259f),14,8);
            for(int j=-1;j<=1;j+=2)
            {
                float s=j;
                V A(float x,float y,float z)=>P(x*s,y,z);
                g.Vane(baseCol,A(.161f,.073f,.095f),A(.401f,.346f,.066f),A(.437f,.477f,-.179f),
                    .117f,.091f,Z,-1,8,8,tip,-.06f*s);
                g.Vane(Scarlet,A(.221f,.201f,.134f),A(.359f,.35f,.123f),
                    A(.424f,.47f,-.143f),.054f,.036f,Z,-1,7,6,Gold);
                for(int k=0;k<4;k++)
                {
                    float f=k/3f;
                    g.Vane(baseCol,A(.155f,.22f,.074f-.306f*f),
                        A(.437f-.299f*f*f,.007f,.086f-.591f*f),
                        A(.315f-.254f*f*f,-.211f-.063f*f,-.075f-.312f*f),
                        .104f,.081f,A(1-f,.13f,-f),-1,7,6,k%2==0?tip:heavy?Gold:Jade,.086f*s,.131f);
                }
                if(!heavy)
                {
                    V root=A(.116f,.278f,-.136f);
                    V end=autumn?A(.58f,.677f,-.458f):A(.264f,.467f,-.37f);
                    g.Vane(baseCol,root,A(.303f,.538f,-.176f),end,
                        autumn?.138f:.094f,.082f,Y,-1,9,6,tip);
                    if(autumn)g.Vane(Scarlet,A(.262f,.206f,-.126f),A(.624f,.389f,-.232f),
                        A(.641f,.261f,-.429f),.082f,.048f,Y,-1,8,6,Gold);
                }
                else
                {
                    var outwards=A(.498f,.781f,-.363f);
                    g.Spike(Copper,Champ,.054f,7,Z,1,A(.308f,.682f,-.025f),outwards,A(.541f,.966f,-.398f));
                    g.Leaf(Jade,Champ,A(.211f,.223f,.077f),A(.544f,.385f,-.194f),.118f,.072f,Y,.198f);
                }
            }
            g.Arch(Gold,P(-.16f,.232f,-.273f),P(0,.138f,-.377f),P(.16f,.232f,-.273f),.017f,.017f);
            if(autumn)
            {
                Blossom(g,P(-.283f,.36f,.119f),.116f,Sun);
                g.Vane(Rust,P(-.112f,.299f,.014f),P(-.297f,.576f,-.068f),P(.136f,.829f,-.149f),.148f,.093f,Z,4,10,8,Gold);
                g.Leaf(Scarlet,Gold,P(.014f,.261f,.107f),P(.297f,.617f,-.271f),.108f,.064f,Z,.136f,8,8);
            }
            g.Vane(baseCol,P(0,.294f,-.082f),P(0,.148f,-.539f),
                P(0,-.237f,-.407f),.117f,.091f,-Z,0,8,6,tip);
        }
        if(slot=="body")
        {
            g.Line(Fir,Bronze,(v,uv)=>uv.y>5.9f&&v.y<-.173f,p=>P(-p.x,0,-p.z).normalized*.024f);
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(x*s,y,z);
                var n=A(.45f,.033f,-.991f);
                g.Vane(baseCol,A(.051f,.249f,-.177f),A(.441f,.062f,-.405f),
                    A(.13f,-.326f,-.346f),.173f,.072f,n,heavy?1:0,9,8,tip);
                g.Cord(Gold,.016f,5,A(.267f,.265f,-.147f),A(.334f,.077f,-.263f),
                    A(.214f,-.147f,-.36f),A(.045f,-.185f,-.374f));
                if(autumn||heavy)
                {
                    g.Vane(autumn?Scarlet:Gold,A(.235f,.248f,-.132f),
                        A(.341f,.156f,-.576f),A(.393f,-.41f,-.608f),
                        .083f,.046f,n,-1,9,6,autumn?Ochre:Copper,.061f*s,.13f,52*s);
                }
            }
            var pin=P(0,-.134f,-.339f);
            g.Coin(Copper,pin,Z,.105f,.04f,10);
            g.Bead(heavy?Glow:Spark,pin-Z*.055f,.046f,7);
            return;
        }
        if(slot=="shin0"||slot=="shin1")
        {
            float s=slot=="shin0"?-1:1;
            V knee=P(s*.078f,-.367f,.073f),foot=P(.061f*s,-.681f,-.03f);
            g.Coin(Bronze,knee+X*s*.11f,X*s,.078f,.024f,9);
            g.Egg(baseCol,foot+P(0,.004f,.087f),P(.151f,.093f,.206f),10,6,P(-6,0));
            g.Leaf(baseCol,tip,foot+Y*.104f,foot+Z*.306f+Y*.026f,.118f,.054f,Y,.068f);
            return;
        }
        if(slot!="limb0"&&slot!="limb1")return;
        float side=slot=="limb0"?-1:1;
        g.Line(baseCol,Bronze,(v,uv)=>uv.y>5.93f&&uv.y<6.53f&&v.y>-.212f,
            p=>P(-p.x,0,-p.z).normalized*.026f);
        g.Vane(baseCol,P(.086f*side,.077f,0),P(.388f*side,.144f,-.066f),
            P(.41f*side,-.045f,-.211f),.114f,.073f,Y,-1,8,7,tip);
        var grip=P(.181f*side,-.504f,.093f);
        g.Egg(Bark,grip,P(.108f,.117f,.125f),10,5);
        if(side<0)
        {
            // A rolled spine at the back of the moving blade catches light
            // when the monster turns to begin a cut.
            V end=grip+P(-.061f,.073f,.477f);
            V Edge(float v)=>end+P(-.068f*Bulge(v),.043f+.08f*v+.451f*v*v,.68f*v);
            g.Sweep(baseCol,8,13,t=>Edge(t)-X*.021f,
                t=>(heavy?.182f:.114f)*(.918f-.78f*t+.444f*Bulge(t)),X,.253f,t=>Mix(baseCol,tip,t));
            g.Sweep(Gold,5,12,t=>Edge(t)-X*.062f,t=>.015f*(1-t));
            g.CarrySword();
        }
        if(side>0&&heavy)
        {
            var p=P(.142f,-.326f,.32f);
            g.Hoop(Bronze,p-Z*.019f,Z,.44f,.047f,24,6,1.095f);
            for(int k=-1;k<=1;k+=2)
                g.Arch(Copper,p+P(k*.247f,.381f,-.041f),p+P(k*.213f,0,-.278f),p+P(k*.238f,-.366f,-.053f),.026f,.021f);
            g.Offset(P(.079f,0,-.009f));
        }
    }
}
