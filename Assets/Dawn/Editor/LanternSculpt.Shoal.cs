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
    static void Scout(Chisel g,string slot)
    {
        g.Clear();
        if(slot=="head")
        {
            g.Egg(Cream,P(0,.016f,-.013f),P(.247f,.233f,.321f),16,9,P(8,0));
            g.Sweep(Gold,10,9,t=>Mid(P(0,-.031f,.212f),P(0,.012f,.59f),P(0,-.137f,.497f),t),
                t=>.114f*Pow(1-t,.614f),Y,.722f,t=>Mix(Champ,Bronze,t));
            g.Arch(Bark,P(0,-.083f,.186f),P(0,-.134f,.405f),P(0,-.103f,.456f),.071f,.022f,7);
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                g.Eye(P(s*.143f,.041f,.241f),s,.083f,.054f,31,16,Champ,Bronze,Cream);
                g.Leaf(Copper,Gold,P(s*.034f,.076f,.287f),P(s*.349f,.23f,-.114f),.054f,.056f,Z,.104f);
                for(int j=0;j<3;j++)g.Vane(Shell,P(.134f*s,.095f,.064f-.058f*j),
                    P(.309f*s,.175f,-.118f-.044f*j),P(s*(.22f-.032f*j),.063f*j,-.356f-.047f*j),
                    .082f,.068f,X*s,-1,6,6,j==0?Gold:Cream);
            }
            g.Offset(P(0,.067f,-.051f));
        }
        else if(slot=="body")
        {
            g.Egg(Slate,P(0,.043f,-.134f),P(.357f,.297f,.407f),14,8);
            for(int i=-1;i<=1;i+=2)for(int j=0;j<4;j++)
            {
                float s=i;
                g.Vane(Steel,P(.05f*s*j,.257f,.066f),P(.48f*s,.221f,-.183f*j),
                    P(.323f*s,-.212f,.121f-.142f*j),.128f,.073f,X*s,j%2==0?6:-1,7,6,Shell);
            }
            g.Arch(Gold,P(-.22f,.026f,.252f),P(0,-.494f,.306f),P(.22f,.026f,.252f),.019f,.019f,6,8);
        }
        else if(slot=="hem")
        {
            for(int j=-2;j<=2;j++)g.Vane(Rust,P(.062f*j,.091f,0),P(.091f*j,.071f,-.366f),
                P(.137f*j,-.273f+.037f*Abs(j),-.692f+.083f*Abs(j)),
                .123f,.051f,Y,4,7,6,Gold,0,.095f,9*j);
        }
        else
        {
            float s=slot=="l"?-1:1;
            g.Arch(Slate,O,P(.559f*s,.288f,-.074f),P(1.107f*s,.644f,-.379f),.125f,.016f,8,8);
            for(int j=0;j<6;j++)
            {
                V shoulder=P(.093f*j*s,.064f*j,-.009f*j);
                V tip=P((.46f+.138f*j)*s,-.567f+.247f*j,-.396f-.039f*j);
                var mid=L(shoulder,tip,.42f)+P(.063f*s,-.042f,.181f);
                g.Vane(Steel,shoulder,mid,tip,.149f,.073f,Z,j%2==0?6:-1,9,8,j%2==0?Glass:Gold,.067f*s,.187f,11*s);
                g.Vane(Copper,shoulder+Z*.093f,L(shoulder,mid,.669f)+Z*.163f,
                    Mid(shoulder,mid,tip,.623f)+Z*.079f,.105f,.054f,Z,-1,7,6,Champ,.169f*s);
                g.Leaf(Snow,Shell,shoulder-Z*.067f,Mid(shoulder,mid,tip,.68f)-Z*.096f,.079f,.049f,-Z,.108f);
            }
        }
    }
    static void Crab(Chisel g,string slot)
    {
        g.Clear();
        const int Coral=0xbd4232;
        if(slot=="body")
        {
            g.Egg(Fir,P(0,.031f,0),P(.787f,.417f,.565f),16,9);
            g.SilkTurn(Jade,0,4,8,7,(t,a)=>{
                float r=.703f*Pow(1-t*t,.56f)+.042f;
                return P(Sin(a)*r,.12f+t*.436f-.044f*Cos(8*a)*(1-t),Cos(a)*r*.77f-.011f);
            },null,true,true);
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(s*x,y,z);
                for(int j=-1;j<=1;j++)
                {
                    V joint=A(.799f+.072f*(j+1),.04f,j*.392f);
                    V foot=joint+A(.248f,-.679f,.089f);
                    g.Arch(Teal,A(.43f,-.173f,.086f*j),joint+A(-.163f,-.023f,0),joint,.127f,.087f,7,5);
                    g.Egg(Jade,joint,P(.126f,.115f,.112f),9,5);
                    g.Spike(Fir,Glass,.103f,7,Z,1,joint,joint+A(.163f,-.157f,.047f),foot);
                    g.Hoop(Gold,joint+A(.147f,-.121f,.038f),joint-foot,.083f,.017f,10,5);
                    g.Vane(Jade,A(.318f,.32f,j*.176f),A(.761f,.377f,.263f*j),
                        A(.787f,.129f,.297f*j),.121f,.091f,X*s,-1,7,6,Sea,.073f*s);
                }
            }
            return;
        }
        if(slot=="head")
        {
            g.Egg(Ink,P(0,0,0),P(.431f,.224f,.323f),12,7);
            for(int j=-1;j<=1;j+=2)
            {
                float s=j;
                V stem=P(.19f*s,.068f,.118f),eye=P(.258f*s,.343f,.285f);
                g.Arch(Jade,stem,eye-X*s*.112f,eye,.078f,.051f);
                g.Egg(Teal,eye,P(.106f,.115f,.107f),10,6);
                g.Eye(eye+Z*.071f,s,.089f,.084f,11,6,Frost,Gold);
                g.Spike(Copper,Shell,.061f,6,Y,1,P(.162f*s,.088f,.231f),P(.168f*s,.142f,.373f),
                    P(.059f*s,.051f,.401f));
            }
            return;
        }
        if(slot=="hem")
        {
            g.Egg(Jade,O,P(.384f,.179f,.205f),12,6);
            for(int j=-1;j<=1;j++)
                g.Vane(Jade,P(j*.102f,.136f,0),P(j*.21f,.077f,-.264f),P(j*.193f,-.136f,-.203f),.108f,.065f,-Z,-1,7,6,Sea);
            return;
        }
        float side=slot=="l"?-1:1;
        V B(float x,float y,float z)=>P(x*side,y,z);
        var claw=B(.323f,.042f,.427f);
        g.Arch(Coral,O,B(.347f,-.036f,.141f),claw,.105f,.142f,9,6);
        g.Egg(Coral,claw,P(.246f,.239f,.256f),14,8,P(18,side*12));
        g.Coin(Bronze,claw+X*(.214f*side),X*side,.127f,.046f,10);
        g.Bead(Champ,claw+X*(.255f*side),.059f);
        g.Spike(Coral,Cream,.15f,10,X,.741f,claw+Y*.076f,B(.334f,.221f,.597f),
            B(.285f,.176f,.743f),B(.274f,.047f,.829f));
        g.Spike(Bronze,Cream,.12f,9,X,.687f,B(.346f,-.069f,.477f),B(.354f,-.143f,.656f),B(.31f,-.068f,.818f));
        for(int j=0;j<3;j++)
        {
            var point=B(.316f,.136f,.575f+.052f*j);
            g.Rod(Cream,point,point-Y*.121f,.036f,0,6);
        }
    }

    static void Mist(Chisel g,string slot)
    {
        g.Clear();
        if(slot=="body")
        {
            g.Egg(0x3789a6,O,P(.441f,.451f,.419f),20,12);
            for(int j=1;j<10;j++)
            {
                var v=Rad(j*36);
                g.Vane(Blue,v*.076f+Y*.296f,v*.642f+Y*.039f,v*.332f-Y*.298f,.156f,.082f,v,
                    j%2==0?0:-1,8,6,Sea,.184f);
                g.Bead(Glass,v*.464f+Y*.033f,.039f,7);
            }
        }
        else if(slot=="head")
        {
            g.Egg(Jade,P(0,.076f,.042f),P(.347f,.269f,.304f),16,9);
            g.Egg(Sea,P(0,.186f,-.069f),P(.303f,.201f,.291f),12,6);
            for(int j=-1;j<=1;j+=2)
            {
                g.Eye(P(.142f*j,.103f,.302f),j,.089f,.117f,22,-8,Frost,Glass,Pearl);
                g.Vane(Teal,P(.232f*j,.051f,0),P(.495f*j,.144f,.023f),
                    P(.394f*j,.27f,-.232f),.106f,.061f,Z,-1,7,6,Sea);
            }
            g.Arch(Blue,P(-.101f,.015f,.354f),P(0,.077f,.412f),P(.101f,.015f,.354f),.017f,.016f,6,5);
        }
        else if(slot=="hem")
        {
            for(int j=0;j<8;j++)
            {
                var dir=Rad(j*45);
                g.Vane(Blue,dir*.13f+Y*.149f,dir*.382f-Y*.146f,Rad(j*45+33,.163f,-.409f+.067f*Sin(j)),
                    .103f,.082f,dir,-1,9,7,Glass);
            }
        }
        else
        {
            float s=slot=="l"?-1:1;
            for(int j=0;j<4;j++)
            {
                V p=P((.063f+.144f*j)*s,.036f*j*j,.064f*Sin(j));
                float r=.163f-.03f*j;
                g.Bead(j%2==0?Teal:Blue,p,r,12);
                g.Bead(Frost,p+P(-.282f,.413f,.773f)*r,r*.212f,6);
                g.Hoop(Sea,p,Y+X*.42f,r*.986f,.011f,12,5);
            }
        }
    }
}
