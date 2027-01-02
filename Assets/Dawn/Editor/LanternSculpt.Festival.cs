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
    // Night puppets retain their festival colours and the moving five-piece
    // rig shared by the optional travelling companion and the hostile masks.
    static void Fox(Chisel g,string slot)
    {
        const int Wine=0x811733,Red=0xd94332,Light=0x1ff873e;
        if(slot=="tail")
        {
            g.Clear();
            for(int j=-1;j<=1;j++)
            {
                var a=P(.092f*j,-.069f,-.475f);var b=P(.448f*j,.143f,-.932f+.116f*j*j);
                var c=P(.498f*j,.508f,-.993f+.123f*j*j);
                var d=P(.668f*j,.948f-.232f*j*j,-.728f);
                V Plume(float t)=>Through(t,a,b,c,d);
                int brush=g.Count;
                float R(float t)=>.092f*(1-t)+.167f*Pow(Bulge(t),.723f);
                g.Sweep(Red,11,17,Plume,R,X,.951f,t=>t>.613f?Mix(Ochre,Cream,Clamp01((t-.613f)*4.8f)):
                    Mix(Wine,Red,t*1.54f),false,true,true,(t,u)=>1+.052f*Cos(5*u-2*t));
                g.Sweep(Light,5,13,t=>Plume(.277f+.722f*t)-Z*R(.277f+.722f*t),
                    t=>.017f*(1-t),Y);
                g.Vane(Light,d-Y*.038f,d+Y*.082f,d+Y*.215f,.04f,.044f,Z,-1,6,6,Sun);
                FoxBrush(g,brush,j);
            }
        }
        else if(slot=="head")
        {
            g.Clear();
            g.Egg(Cream,P(0,.289f,.374f),P(.396f,.307f,.31f),17,9);
            g.Egg(Shell,P(0,.207f,.625f),P(.188f,.107f,.181f),12,7);
            g.Egg(Coal,P(0,.232f,.782f),P(.069f,.047f,.053f),10,6);
            g.Arch(Wine,P(-.102f,.163f,.724f),P(0,.115f,.822f),P(.102f,.163f,.724f),.011f,.011f,6);
            g.Leaf(Wine,Red,P(0,.321f,.698f),P(0,.614f,.402f),.053f,.035f,Z,.164f);
            g.Leaf(Spark,Sun,P(0,.389f,.704f),P(0,.497f,.663f),.021f,.024f,Z);
            for(int i=-1;i<=1;i+=2)
            {
                V A(float x,float y,float z)=>P(x*i,y,z);
                g.Eye(A(.189f,.317f,.635f),i,.129f,.072f,26,23,Light,Red);
                g.Vane(Wine,A(.137f,.355f,.366f),A(.401f,.559f,.363f),A(.439f,.912f,.268f),
                    .163f,.116f,Z,-1,9,8,Red);
                g.Leaf(Shell,Champ,A(.233f,.441f,.469f),A(.406f,.807f,.374f),.083f,.059f,Z,.067f);
                g.Arch(Red,A(.089f,.419f,.648f),A(.267f,.48f,.566f),A(.326f,.591f,.47f),.027f,.011f);
                g.Arch(Wine,A(.119f,.216f,.689f),A(.27f,.217f,.581f),A(.358f,.291f,.507f),.019f,.011f);
                for(int k=0;k<3;k++)
                {
                    g.Vane(Cream,A(.162f,.333f,.456f-.083f*k),A(.392f,.151f,.621f-.136f*k),
                        A(.513f-.025f*k,.171f-.027f*k,.407f-.161f*k),.093f,.074f,Y,-1,7,6,k==0?Snow:Shell);
                }
            }
        }
        else if(slot=="body")
        {
            g.Egg(Red,P(0,.029f,-.106f),P(.313f,.294f,.494f),14,7);
            for(int i=-1;i<=1;i+=2)
            {
                g.Leaf(Cream,Shell,P(.161f*i,.121f,.351f),P(.129f*i,-.316f,.337f),
                    .142f,.109f,Z,.227f,8,8);
                g.Vane(Wine,P(.108f*i,.17f,.062f),P(.376f*i,.163f,-.248f),
                    P(.289f*i,-.182f,-.468f),.136f,.068f,X*i,3,7,6,Gold);
            }
        }
        else
        {
            g.Clear();
            float s=slot=="l"?-1:1;
            for(int j=0;j<2;j++)
            {
                float z=j==0?.159f:-.48f;
                float dz=j==0?-.075f:.114f;
                V knee=P(s*.207f,-.382f,z+dz),paw=P(s*.201f,-.692f,z-dz);
                g.Sweep(Red,8,7,t=>Through(t,P(.146f*s,-.042f,z),knee,paw),
                    t=>.117f-.066f*t,Z,1,t=>Mix(Red,Coal,t));
                g.Hoop(Spark,knee-Y*.021f,Y,.086f,.018f,12,5);
                g.Egg(Wine,paw+Z*.044f,P(.094f,.083f,.153f),10,6);
                for(int n=-1;n<=1;n++)g.Bead(Bark,paw+P(.049f*n,-.012f,.138f),.043f,6);
            }
        }
    }
    static void Kite(Chisel g,string slot)
    {
        int indigo=0x212958;
        if(slot=="head")
        {
            g.Clear();
            g.Egg(Cream,P(0,.164f,.171f),P(.284f,.249f,.279f),14,8);
            g.Egg(Jade,P(0,.288f,.132f),P(.319f,.187f,.316f),14,8);
            g.Sweep(Gold,10,8,t=>Mid(P(0,.109f,.343f),P(0,.157f,.675f),P(0,.022f,.691f),t),
                t=>.107f*Pow(1-t,.666f),Y,.813f,t=>Mix(Champ,Copper,t));
            for(int s=-1;s<=1;s+=2)
            {
                V A(float x,float y,float z)=>P(s*x,y,z);
                g.Eye(A(.157f,.203f,.413f),s,.121f,.067f,23,22,Frost,Copper);
                g.Arch(Spark,A(.033f,.276f,.466f),A(.282f,.376f,.392f),
                    A(.41f,.443f,.064f),.022f,.009f);
                for(int j=0;j<3;j++)
                {
                    g.Vane(indigo,A(.152f,.327f,.1f),A(.31f,.436f,-.146f),
                        A(.32f-.084f*j,.431f+.041f*j,-.197f-.067f*j),.086f,.058f,Y,-1,7,6,Teal);
                    g.Leaf(j==0?Gold:Shell,Cream,A(.179f,.152f,.116f-.056f*j),
                        A(.311f,.023f+.022f*j,.017f-.131f*j),.077f,.074f,X*s,.057f);
                }
            }
        }
        if(slot=="body")
        {
            g.Egg(Teal,P(0,.017f,-.132f),P(.257f,.253f,.386f),14,8);
            for(int s=-1;s<=1;s+=2)
                g.Vane(indigo,P(.069f*s,.187f,-.047f),P(.277f*s,.254f,-.347f),
                    P(.079f*s,-.061f,-.511f),.136f,.076f,Y,6,9,6,Sea);
        }
        if(slot=="l"||slot=="r")
        {
            float s=slot=="l"?-1:1;
            V A(float x,float y,float z)=>P(s*x,y,z);
            g.Clear();
            for(int j=0;j<6;j++)
            {
                var a=A(.091f+j*.086f,j*.041f,0);
                var b=A(.472f+.177f*j,-.364f+.186f*j,-.319f+j*.042f);
                var c=L(a,b,.41f)+Z*.121f;
                g.Vane(j%2==0?Jade:indigo,a,c,b,.137f,.074f,Z,j%2==0?6:-1,
                    9,8,Sea,.199f*s,.188f,21*s);
                g.Leaf(j%2==0?Frost:Shell,j%2==0?Frost:Cream,Mid(a,c,b,.544f)+Z*.074f,
                    b+Z*.011f,.037f,.024f,Z,.029f);
                g.Vane(Gold,a-Z*.036f,L(a,c,.84f)-Z*.163f,Mid(a,c,b,.763f)-Z*.064f,
                    .104f,.061f,-Z,-1,7,6,Teal);
            }
            var p=A(.628f,.262f,.163f);
            g.Arch(Copper,A(.067f,.064f,.123f),A(.681f,.244f,.154f),A(1.219f,.562f,.066f),.056f,.009f);
            g.Coin(Gold,p,Z,.131f,.046f,12);
            g.Hoop(indigo,p+Z*.047f,Z,.089f,.019f,14,5);
            g.Leaf(Frost,Pearl,p+Z*.064f-Y*.104f,p+Z*.064f+Y*.104f,.062f,.047f,Z);
        }
        if(slot=="tail")
        {
            for(int i=-1;i<=1;i+=2)for(int j=0;j<3;j++)
            {
                var tip=P(i*(.179f+j*.128f),-.515f,-1.144f+j*.236f);
                g.Vane(indigo,-Z*.211f,P(.216f*i,-.153f,-.761f),tip,
                    .112f,.062f,Y,j%2==0?6:-1,8,7,Sea);
            }
        }
    }
}
