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
    static void Butterfly(Chisel g,string slot)
    {
        const int Pink=0x1ff93e5,InkRose=0x421862;
        if(slot=="l"||slot=="r")
        {
            float s=slot=="l"?-1:1;
            g.Clear();
            // Four separately curved lobes. The front is patterned silk,
            // the lining has raised veins and a separate, glowing eyespot.
            for(int j=0;j<2;j++)
            {
                float h=j==0?1:-1;
                V Point(float u,float t)
                {
                    float width=j==0?1.065f:.81f;
                    float height=j==0?.818f:.694f;
                    V root=P(.047f*s,.059f*h,.053f);
                    V tip=P(width*s,height*h,-.159f-.263f*j);
                    V back=P((width-.044f)*s,.031f*h,-.162f-.263f*j);
                    V high=P(.247f*s,.544f*h,.136f);
                    V low=P(.752f*s,.006f*h,.166f);
                    V p=Mid(root,high,tip,t),q=Mid(root,low,back,t);
                    float shape=.181f+.803f*Bell(t);
                    V pos=L(q,p,u)+P(.105f*s,0,.121f)*shape*Bulge(u);
                    pos.y+=.052f*h*t*(.5f+.5f*Cos(8*u*PI));
                    return pos;
                }
                g.Brocade(2,1,10,10,Violet,InkRose,Gold,
                    (u,t)=>Point(u,.047f+.953f*t),(u,t)=>Z*(.048f+.038f*Bulge(u)));
                g.Sweep(Gold,6,12,t=>Point(1,t),t=>.033f-.017f*t);
                g.Sweep(InkRose,6,12,t=>Point(0,t),t=>.039f-.017f*t);
                g.Sweep(Copper,5,15,u=>Point(u,1),u=>.024f);
                for(int k=1;k<5;k++)
                {
                    float u=.2f*k;
                    g.Sweep(k==2?Gold:Lilac,5,7,t=>Point(u,t)-Z*.101f,t=>.019f-.008f*t);
                    g.Bead(Spark,Point(u,.948f)+Z*.025f,.024f,6);
                }
                V spot=Point(.454f,.578f)+Z*.063f;
                g.Egg(InkRose,spot,P(.174f,.139f,.059f),12,6,P(0,0,s*h*23));
                g.Vane(Pink,spot-X*.144f+Z*.053f,spot+Z*.088f,spot+X*.144f+Z*.053f,.088f,.041f,Z);
                g.Bead(Sun,spot+Z*.104f,.037f,7);
                g.Egg(Lilac,spot-Z*.198f,P(.109f,.087f,.046f),10,5);
                g.Bead(Pink,spot-Z*.23f,.053f,7);
            }
        }
        else if(slot=="tail")
        {
            g.Clear();
            for(int i=-1;i<=1;i+=2)
            {
                var end=P(.39f*i,-.988f,-.347f);
                g.Vane(InkRose,P(.091f*i,-.163f,-.038f),P(.483f*i,-.524f,-.139f),end,.092f,.047f,Z,-1,12,8,Lilac,.13f*i,0,i*55);
                g.Leaf(Pink,Pearl,end+Y*.141f,end-Y*.046f,.034f,.034f,Z,.051f);
            }
        }
        else if(slot=="body")
        {
            g.Egg(InkRose,P(0,-.076f,-.054f),P(.194f,.406f,.138f),14,8);
            for(int i=0;i<3;i++)g.Hoop(i==0?Gold:Copper,P(0,-.241f+.121f*i,-.054f),Y,.194f,.016f,14,5,.731f);
        }
        else if(slot=="head")
        {
            g.Clear();
            g.Egg(Cream,P(0,.211f,.148f),P(.19f,.208f,.159f),14,7);
            g.Egg(InkRose,P(0,.272f,.068f),P(.201f,.176f,.154f),12,6);
            for(int i=-1;i<=1;i+=2)
            {
                V A(float x,float y,float z)=>P(x*i,y,z);
                g.Eye(A(.092f,.215f,.282f),i,.073f,.036f,21,18,Pink,InkRose);
                g.Spike(Gold,Champ,.026f,6,Z,1,A(.083f,.341f,.164f),A(.164f,.594f,.112f),
                    A(.337f,.628f,.09f),A(.298f,.534f,.054f));
                g.Bead(Pink,A(.304f,.553f,.068f),.03f,6);
                g.Vane(Violet,A(.012f,.257f,.318f),A(.161f,.443f,.255f),A(.257f,.344f,.006f),
                    .079f,.054f,Z,-1,7,6,InkRose);
            }
        }
    }
    static void FestivalDrum(Chisel g,string slot)
    {
        const int Crimson=0xba322b,Flame=0x1ff8053;
        if(slot=="body")
        {
            g.SilkTurn(Crimson,3,4,8,6,(t,a)=>{
                float r=.506f+.039f*Bulge(t);
                return P(Sin(a)*r,Cos(a)*r,-.303f+.607f*t);
            },null,true,true);
            g.Coin(Bronze,-Z*.316f,Z,.424f,.062f,22);
            g.Hoop(Gold,-Z*.384f,Z,.363f,.027f,20);
            for(int j=0;j<8;j++)
            {
                V n=Clock(j*45);
                g.Vane(Crimson,-Z*.369f,n*.229f-Z*.442f,n*.366f-Z*.379f,.067f,.035f,-Z,-1,7,6,Champ,.222f);
            }
        }
        else if(slot=="head")
        {
            g.Clear();
            g.Egg(Shell,P(0,0,.339f),P(.412f,.412f,.066f),22,8);
            g.Egg(Crimson,P(0,0,.393f),P(.319f,.319f,.031f),20,7);
            g.Hoop(Bronze,P(0,0,.409f),Z,.291f,.023f,20);
            g.Vane(Flame,P(0,-.204f,.452f),P(0,-.101f,.463f),P(0,-.035f,.456f),.064f,.029f,Z);
            for(int s=-1;s<=1;s+=2)
            {
                g.Eye(P(.133f*s,.038f,.431f),s,.103f,.056f,0,25,Flame,Bark);
                g.Arch(Gold,P(.026f*s,.109f,.437f),P(.178f*s,.199f,.481f),P(.229f*s,.169f,.421f),.019f,.012f,6,7);
            }
        }
        else if(slot=="tail")
        {
            g.Clear();
            for(int j=-2;j<=2;j++)
            {
                V p=P(j*.369f,1.046f-.144f*Abs(j),-.551f);
                g.Vane(Crimson,P(0,.112f,-.339f),P(.227f*j,.719f,-.326f),p,
                    .144f,.071f,Z,1,9,8,Gold);
                g.Arch(Gold,P(0,.129f,-.416f),P(.218f*j,.741f,-.454f),p,.022f,.017f);
                g.Bead(Spark,p,.056f,7);
            }
        }
        else
        {
            float s=slot=="l"?-1:1;
            V p=P(.633f*s,.481f,.531f);
            g.Egg(Crimson,p,P(.152f,.16f,.147f),12,7);
            g.Hoop(Gold,p,Y,.153f,.024f,14,5);
            g.Hoop(Copper,p-Y*.167f,P(.208f*s,-.745f,-.281f),.074f,.022f,12,5);
            g.Bead(Sun,p+Z*.147f,.041f,7);
        }
    }
}
