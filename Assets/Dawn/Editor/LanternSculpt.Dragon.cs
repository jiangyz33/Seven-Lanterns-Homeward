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
    static void AzureDragon(Chisel g,string slot)
    {
        const int Accent=0x1a3fcff,Deep=0x131d47;
        if(slot=="tail")
        {
            g.Clear();
            V Curve(float t)=>P(Sin(t*4.7f)*.76f,-.207f-Sin(t*3.36f)*.655f,
                -.345f-1.941f*t-.126f*Bulge(t));
            float R(float t)=>.407f-.328f*t;
            g.Sweep(Deep,13,44,Curve,R,Y,.946f,t=>Mix(Deep,Jade,.249f+.186f*Cos(22*PI*t)));
            for(int i=1;i<=11;i++)
            {
                float t=i/11f;V p=Curve(t),normal=(Curve(t+.013f)-Curve(t-.013f)).normalized;
                float r=R(t);
                g.Hoop(i%2==0?Gold:Champ,p,normal,r+.008f,.019f,13,5);
                V up=V.Cross(Axis(normal,Y),normal).normalized;
                var crest=p+up*r;
                g.Vane(Accent,p+up*(.649f*r),crest+up*.14f,crest+normal*.183f+up*.213f,
                    .063f,.049f,X,-1,6,6,Frost);
                for(int j=-1;j<=1;j+=2)
                {
                    V side=Axis(normal,Y)*j;
                    var v=(side+.36f*up).normalized;
                    g.Vane(Blue,p+v*(.762f*r),p+v*(r+.098f)+normal*.147f,
                        p+v*(r*.887f)+normal*.262f,r*.388f,.056f,v,0,6,6,Sea);
                }
            }
            for(int j=-1;j<=1;j++)
            {
                var p=Curve(1);
                g.Vane(Jade,p,p+P(.176f*j,.174f,-.437f),p+P(.352f*j,.52f,-.312f),
                    .125f,.083f,-Z,-1,9,8,Sea,.119f*j);
            }
            RiverTail(g);
        }
        else if(slot=="head")
        {
            g.Clear();
            g.Egg(Jade,P(0,.357f,.473f),P(.487f,.433f,.477f),17,10,P(-11,0));
            g.Sweep(Blue,12,10,t=>Mid(P(0,.299f,.591f),P(0,.217f,.891f),P(0,.224f,1.126f),t),
                t=>.284f-.098f*t,Y,.687f,t=>Mix(Deep,Teal,t));
            g.Egg(Shell,P(0,.231f,1.01f),P(.247f,.144f,.196f),14,7);
            g.Egg(Ink,P(0,.097f,.924f),P(.252f,.091f,.289f),12,6);
            g.Egg(Cream,P(0,-.013f,.913f),P(.236f,.089f,.265f),12,6,P(-4,0));
            g.Egg(Spark,P(0,.087f,1.074f),P(.167f,.042f,.139f),12,5);
            g.Vane(Gold,P(0,.433f,.958f),P(0,.723f,.989f),P(0,.917f,.508f),.136f,.079f,Z,-1,9,8,Champ);
            g.Leaf(Spark,Sun,P(0,.559f,.992f),P(0,.831f,.763f),.063f,.047f,Z,.119f);
            for(int i=-1;i<=1;i+=2)
            {
                V A(float x,float y,float z)=>P(i*x,y,z);
                g.Eye(A(.243f,.427f,.859f),i,.137f,.079f,26,23,Fire,Champ);
                g.Egg(Bronze,A(.134f,.316f,1.112f),P(.069f,.044f,.073f),9,5,P(-6,14*i));
                g.Egg(Ink,A(.147f,.345f,1.146f),P(.044f,.024f,.04f),8,4);
                g.Vane(Teal,A(.102f,.504f,.917f),A(.397f,.596f,.868f),A(.603f,.814f,.427f),
                    .097f,.079f,Z,-1,8,8,Sea);
                g.Spike(Copper,Champ,.098f,9,Z,1,A(.223f,.568f,.461f),A(.429f,.792f,.249f),
                    A(.449f,1.034f,-.139f),A(.612f,1.261f,-.106f));
                g.Spike(Gold,Champ,.064f,7,Z,1,A(.417f,.812f,.179f),A(.662f,1.043f,.074f),A(.715f,1.149f,.184f));
                g.Spike(Champ,Shell,.059f,7,Y,1,A(.198f,.178f,1.108f),A(.201f,.091f,1.159f),A(.167f,.034f,1.174f));
                g.Cord(Spark,.023f,6,A(.196f,.249f,1.082f),A(.461f,.084f,1.153f),
                    A(.827f,.146f,.904f),A(.766f,.301f,.732f));
                for(int j=0;j<5;j++)
                {
                    var from=A(.283f,.121f+.096f*j,.521f);
                    var end=A(.739f-.073f*j,.079f+j*.18f,.199f-.078f*j);
                    g.Vane(Blue,from,A(.56f,.183f+.137f*j,.473f),end,.137f,.094f,Z,-1,7,6,Sea);
                    g.Leaf(Accent,Pearl,from+Z*.071f,end,.043f,.027f,Z,.219f);
                }
            }
            g.Vane(Teal,P(0,.063f,.97f),P(0,-.214f,1.173f),P(0,-.306f,.804f),.141f,.063f,Z,-1,9,8,Sea);
        }
        else if(slot=="body")
        {
            g.Egg(Blue,P(0,-.059f,-.138f),P(.462f,.547f,.586f),14,7);
            for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++)
            {
                g.Vane(Jade,P(.146f*s,.423f-.123f*i,.24f),P(.641f*s,.154f-.123f*i,.199f),
                    P(.409f*s,-.093f-.147f*i,-.22f),.15f,.091f,X*s,0,7,6,Sea);
            }
        }
        else
        {
            g.Clear();
            float s=slot=="l"?-1:1;
            for(int j=0;j<5;j++)
            {
                var a=P(.191f*s,.029f+.063f*j,.14f);
                var b=P((1.19f-.093f*j)*s,.741f-.267f*j,-.538f);
                var c=L(a,b,.527f)+P(s*.099f,.078f,.221f);
                g.Vane(Blue,a,c,b,.194f,.086f,Z,j%2==0?5:-1,10,8,Sea,.071f*s,.114f);
                g.Arch(j%2==0?Accent:Spark,a+Z*.079f,c+Z*.136f,b,.023f,.008f,5,8);
            }
        }
    }
}
