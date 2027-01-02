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
    static void Thunder(Chisel g,string slot)
    {
        const int Storm=0x344880,Charge=0x1beadff,Indigo=0x2e2856,Moon=0xb2bee7;
        g.Clear();
        if(slot=="body")
        {
            g.SilkTurn(Storm,6,3,10,11,(t,a)=>{
                float r=.265f+.439f*Pow(Bell(t),.93f);
                return P(Sin(a)*r,-.827f+1.67f*t,Cos(a)*r*.831f);
            },null,true,true);
            g.Egg(Indigo,P(0,.325f,-.18f),P(.82f,.533f,.551f),16,9);
            V plate=P(0,.288f,-.687f);
            g.Coin(Steel,plate,-Z,.45f,.085f,22);
            g.Hoop(Silver,plate-.076f*Z,Z,.346f,.041f,22,6);
            g.Hoop(Charge,plate-.119f*Z,Z,.272f,.014f,22,6);
            for(int j=0;j<6;j++)
            {
                var ray=Clock(j*60);
                g.Vane(Silver,plate-.123f*Z,plate+ray*.158f-Z*.203f,
                    plate+ray*.326f-.138f*Z,.074f,.039f,-Z,-1,7,6,Moon,.278f);
            }
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(x*s,y,z);
                var knee=A(.366f,-.96f,.119f);var shoe=A(.436f,-1.376f,.084f);
                g.Rod(Storm,A(.257f,-.452f,.004f),knee,.195f,.129f,10);
                g.Rod(Steel,knee,shoe,.138f,.103f,10);
                g.Egg(Indigo,shoe,P(.198f,.18f,.267f),12,7);
                g.Hoop(Gold,shoe+Y*.095f,Y,.182f,.019f,14,5,1.14f);
                g.Leaf(Storm,Moon,shoe+Y*.169f,shoe+Z*.367f,.193f,.086f,Y,.116f);
                g.Arch(Charge,knee+Z*.289f,L(knee,shoe,.48f)+Z*.343f,shoe+Z*.309f,.019f,.004f,5,6);
                g.Coin(Silver,knee+Z*.113f,Z,.139f,.071f,12);
                g.Vane(Steel,knee+Z*.119f+Y*.143f,L(knee,shoe,.48f)+Z*.324f,
                    shoe+Z*.271f,.159f,.092f,Z,-1,9,8,Moon);
                g.Arch(Silver,A(.133f,.006f,.495f),A(.718f,-.228f,.579f),A(.681f,.366f,.143f),.036f,.069f);
                // Fractures on the herald's anatomical right are deliberately
                // open. A narrow lightning strand bridges each of the breaks.
                for(int j=0;j<7;j++)
                {
                    bool cracked=s>0&&j<5;
                    V heel=A(.42f,.116f+j*.076f,-.312f);
                    V elbow=A(1.86f-.176f*j,-.179f+.288f*j,-.412f);
                    V end=A(3.5f-.248f*j,-.718f+.58f*j,-1.056f-.121f*Sin(j));
                    float t=cracked?.38f+.07f*(j%2):1;
                    V root=Mid(heel,elbow,end,t);
                    V view=A(-.182f,.027f,1);
                    g.Vane(Storm,heel,L(heel,elbow,t),root,cracked?.202f:.31f,.155f,view,5,
                        cracked?9:14,10,Moon,-s*.166f,.132f,16*s);
                    if(cracked)
                    {
                        V shard=Mid(heel,elbow,end,.749f);
                        g.Vane(Storm,shard,L(elbow,end,.749f),end,.127f,.084f,view,5,7,8,Moon,-.17f);
                        V c=L(root,shard,.397f)+P(0,.127f,.13f);
                        V d=L(root,shard,.573f)+P(0,.034f,.072f);
                        int arc=g.Count;
                        g.Rod(Charge,root,c,.034f,.026f,6);
                        g.Rod(Charge,c,d,.026f,.018f,6);
                        g.Rod(Charge,d,shard,.019f,.012f,6);
                        SparkArc(g,arc,root,shard,j);
                        g.Leaf(Charge,Pearl,root-Y*.121f,root+Y*.151f,.037f,.029f,Z);
                    }
                    else
                    {
                        var pin=Mid(heel,elbow,end,.519f)+Z*.142f;
                        g.Arch(Charge,pin,L(elbow,end,.511f)+Z*.169f,end,.021f,.004f,5,8);
                    }
                    V tail=Mid(heel,elbow,end,j%2==1?.479f:.39f);
                    g.Vane(Indigo,heel-Z*.144f,L(heel,elbow,.32f)-Z*.382f,tail-Z*.082f,
                        .216f,.093f,-view,6,8,8,Moon,.152f*s);
                    if(j>2)g.Vane(Storm,heel+Z*.115f,L(heel,elbow,.314f)+Z*.38f,tail+Z*.033f,
                        .147f,.093f,view,-1,8,8,Silver,.076f*s);
                }
            }
            return;
        }
        if(slot=="head")
        {
            g.Egg(Midnight,P(0,.196f,.016f),P(.445f,.559f,.45f),18,11);
            g.Vane(Steel,P(0,-.211f,.408f),P(0,.428f,.803f),P(0,.947f,.048f),.176f,.106f,Z,-1,13,10,Moon);
            g.Vane(Charge,P(0,.183f,.612f),P(0,.609f,.691f),P(0,.941f,.097f),.052f,.047f,Z,-1,10,8,Frost);
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(x*s,y,z);
                for(int j=0;j<3;j++)
                {
                    float x=.061f+j*.111f;
                    g.Vane(Indigo,A(x,.692f,-.036f),A(x*1.583f,.272f,-.649f),
                        A(.102f+x,-.124f,-.528f+j*.024f),.119f,.078f,-Z,-1,8,8,Silver);
                }
                g.Eye(A(.219f,.141f,.401f),s,.164f,.076f,27,22,Charge,Silver,Frost);
                g.Vane(Steel,A(.044f,.186f,.557f),A(.491f,.353f,.419f),
                    A(.651f,.764f,-.041f),.143f,.086f,Z,6,9,8,Moon);
                g.Spike(Silver,Champ,.145f,10,Z,.656f,A(.264f,.34f,.178f),A(.587f,.631f,.01f),A(.813f,1.026f,-.241f));
                for(int j=0;j<4;j++)
                {
                    var crown=A(.288f,.354f,.149f-.108f*j);
                    g.Vane(Indigo,crown,A(.638f,.066f,.137f-.24f*j),
                        A(.424f+.047f*j,-.307f+.067f*j,-.363f-.153f*j),
                        .148f,.089f,A(1,0,.276f),5,9,8,Moon);
                }
                g.Leaf(Steel,Moon,A(.302f,.11f,.227f),A(.113f,-.237f,.404f),.091f,.051f,Z,.154f);
            }
            return;
        }
        if(slot=="hem")
        {
            for(int j=0;j<12;j++)
            {
                float angle=30*j;V dir=Rad(angle);
                g.Vane(Indigo,dir*.403f+Y*.071f,dir*1.04f-Y*.294f,
                    dir*(.946f-.131f*Cos(angle*Deg2Rad))-Y*(.729f-.099f*Sin(angle*Deg2Rad)),
                    .19f,.087f,dir,j%2==0?6:-1,8,8,Moon);
            }
            return;
        }
        float side=slot=="l"?-1:1;
        V palm=P(.577f*side,-.673f,.354f);
        g.Sweep(Steel,10,7,t=>Mid(O,palm*.692f-Y*.066f,palm,t),t=>.187f-.067f*t);
        g.Egg(Indigo,O,P(.433f,.431f,.419f),14,8);
        g.Hoop(Silver,Z*.245f,Z,.334f,.042f,20);
        g.Coin(Storm,Z*.356f,Z,.243f,.096f,14);
        g.Leaf(Gold,Champ,P(0,-.223f,.423f),P(0,.255f,.449f),.141f,.106f,Z);
        g.Hoop(Silver,palm*.754f,palm,.148f,.03f,14);
        for(int j=0;j<3;j++)
        {
            V from=P(.039f*side,.206f,.199f-.139f*j);
            V to=P((.581f+.041f*j)*side,.069f-.049f*j,.174f-.117f*j);
            g.Vane(Indigo,from,P(.232f*side,.639f,.277f-.185f*j),to,.143f,.132f,
                P(.72f*side,1,0),-1,8,8,j==0?Moon:Silver);
        }
        Grip(g,palm,Y,.182f,Steel);
        if(side<0)
        {
            V baseP=P(-.97f,-1.854f,.179f),guard=P(.014f,1.59f,.783f),tip=P(.379f,2.823f,.999f);
            g.Rod(Bronze,baseP,guard,.072f,.082f,12);
            for(int j=0;j<=7;j++)
            {
                float t=j<3?.044f*j:1-(j-2)*.039f;
                g.Hoop(j%2==0?Silver:Gold,L(baseP,guard,t),tip-guard,.081f,.023f,12,5);
            }
            g.Vane(Silver,guard-Z*.043f,L(guard,tip,.414f)+X*.176f,tip,.219f,.117f,Z,5,12,10,Moon);
            g.Spike(Charge,Frost,.081f,8,Z,1,P(-.056f,1.295f,.716f),P(-.367f,1.758f,.76f),P(-.26f,2.236f,.881f));
            g.Vane(Charge,guard,L(guard,tip,.43f)+P(.208f,0,.207f),tip,.044f,.048f,Z,-1,11,8,Frost);
        }
        else
        {
            V p=P(.623f,-.227f,.401f);
            g.Hoop(Charge,p,Z,.325f,.025f,26);
            g.Hoop(Gold,p,P(.72f,.23f,.69f),.289f,.019f,22);
            g.Vane(Opal,p-Y*.271f,p,p+Y*.278f,.128f,.124f,Z,-1,9,8,Frost);
        }
    }
}
