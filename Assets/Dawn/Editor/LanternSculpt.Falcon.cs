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
    // A falcon with a broken primary. There is an actual gap around its
    // exposed spar even when both wings fold in to signal a dive.
    static void Falcon(Chisel g,string slot)
    {
        if(slot=="l"||slot=="r")
        {
            float s=slot=="l"?-1:1;
            V A(float x,float y,float z)=>P(x*s,y,z);
            g.Clear();
            g.Sweep(Slate,14,14,t=>Along(A(-.21f,-.072f,.013f),A(.79f,.179f,.119f),
                A(1.354f,1.229f,-.282f),A(3.535f,1.446f,-.702f),t),
                t=>.264f*Pow(1-t,.662f),Z,1.22f,t=>Mix(Ink,Gold,t));
            g.Cord(Gold,.042f,7,A(.026f,.204f,.145f),A(.688f,.464f,.185f),
                A(1.503f,1.024f,-.011f),A(2.411f,1.324f,-.273f),A(3.556f,1.441f,-.679f));
            for(int n=0;n<8;n++)
            {
                float u=n/7f;
                V a=A(.099f+1.472f*u,.152f+.807f*u,-.239f*u);
                V b=A(.586f+2.623f*u,-.813f+2.195f*u,-.192f-.237f*u);
                V d=A(1.241f+2.75f*u,-1.36f+2.94f*u,-1.103f-.288f*u);
                bool broken=s>0&&n==4;
                if(broken)
                {
                    g.Arch(Sun,a,b,d,.025f,.003f,6,11);
                    d=Mid(a,b,d,.466f);b=L(a,b,.466f);
                }
                float w=broken?.226f:.366f;
                V up=A(.036f,-.048f,1);
                g.Vane(Rust,a,b,d,w,.139f,up,4,15,10,Gold,-.18f*s,.256f,14*s);
                V shaft=Mid(a,b,d,.294f)+Z*.109f;
                g.Arch(n%2==0?Champ:Gold,shaft,L(b,d,.259f)+Z*.147f,d,.025f,.003f,5,8);
                // Shorter coverts occupy both sides of the shoulder.
                V mid=Mid(a,b,d,broken?.78f:.636f);
                V top=a+A(0,.039f,.16f);V tip=mid+Z*.182f;
                g.Vane(n%2==0?Copper:Rust,top,L(a,b,.546f)+Z*.372f,tip,
                    .212f,.119f,up,n%2==1?1:-1,9,8,n%2==0?Champ:Gold,.076f*s,.12f,18*s);
                g.Vane(n%2==0?Slate:Ink,a-Z*.104f,L(a,b,.538f)-Z*.292f,
                    mid-Z*.182f,.264f,.127f,-up,6,9,8,Gold,-.118f*s);
                if(n<7)
                {
                    V root=a+A(-.073f,.032f,.218f);
                    g.Leaf(Slate,Silver,root,L(top,tip,.64f)+Z*.23f,.145f,.082f,Z,.18f);
                    g.Leaf(Spark,Sun,root+Z*.095f,L(top,tip,.407f)+Z*.349f,.03f,.021f,Z,.095f,5);
                }
            }
            var joint=A(.295f,.227f,.153f);
            g.Egg(Bronze,joint,P(.417f,.293f,.204f),14,7,P(0,11*s,36*s));
            g.Coin(Gold,joint+Z*.161f,Z,.177f,.054f,14);
            g.Coin(Rust,joint+Z*.209f,Z,.116f,.041f,12);
            g.Bead(Spark,joint+Z*.251f,.069f);
            return;
        }
        if(slot=="head")
        {
            g.Clear();
            g.Egg(Cream,P(0,.025f,-.068f),P(.586f,.513f,.715f),20,13,P(15,0));
            g.Egg(Slate,P(0,-.166f,.038f),P(.521f,.387f,.608f),16,9,P(27,0));
            // The upper beak curves down over a separate lower mandible.
            g.Sweep(Gold,15,14,t=>Along(P(0,-.112f,.34f),P(0,-.039f,.918f),
                P(0,-.134f,1.116f),P(0,-.516f,.966f),t),
                t=>.266f*Pow(1-t,.716f),Y,.794f,t=>Mix(Champ,Copper,t),false,true,true,(t,a)=>1+.088f*Cos(a*3));
            g.Sweep(Bronze,12,8,t=>Mid(P(0,-.257f,.295f),P(0,-.445f,.704f),P(0,-.354f,.937f),t),
                t=>.189f*Pow(1-t,.45f),Y,.58f);
            g.Vane(Copper,P(0,.027f,.673f),P(0,.459f,.714f),P(0,.584f,.117f),.175f,.102f,Z,-1,10,8,Champ);
            g.Leaf(Spark,Sun,P(0,.125f,.761f),P(0,.49f,.51f),.069f,.043f,Z,.123f);
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(s*x,y,z);
                g.Eye(A(.327f,.029f,.564f),s,.216f,.096f,35,21,Sun,Bronze);
                g.Egg(Bark,A(.149f,-.082f,.77f),P(.026f,.028f,.064f),8,5,P(0,-26*s,0));
                g.Arch(Coal,A(.215f,-.223f,.545f),A(.203f,-.323f,.799f),A(.03f,-.367f,.952f),.027f,.012f,6,7);
                g.Vane(Copper,A(.097f,.103f,.618f),A(.641f,.218f,.494f),
                    A(.943f,.557f,-.317f),.121f,.095f,Z,-1,12,8,Champ);
                g.Arch(Champ,A(.131f,.127f,.696f),A(.612f,.302f,.54f),
                    A(.931f,.555f,-.302f),.029f,.009f,6,9);
                for(int k=0;k<5;k++)
                {
                    float x=.508f-.109f*k;
                    var p=A(x*.7f,.137f,.17f);
                    var to=A(x*1.687f,.531f+k*.091f,-.681f-k*.063f);
                    g.Vane(Shell,p,A(x*1.31f,.538f,-.098f),to,.15f,.105f,Y,-1,9,8,
                        k%2==0?Cream:Champ,.054f*s,.153f);
                    g.Vane(k%2==0?Shell:Cream,A(.349f,.043f,.438f-.078f*k),
                        A(.686f+.017f*k,-.229f,.224f-.09f*k),
                        A(.514f+.029f*k,-.513f+.039f*k,-.044f-.113f*k),
                        .136f,.105f,A(1,0,.47f),-1,8,7,k%2==0?Snow:Shell,.1f*s);
                }
            }
            return;
        }
        if(slot=="hem")
        {
            g.Clear();
            for(int k=-4;k<=4;k++)
            {
                float u=k/4f;
                V a=P(u*.223f,.118f,-.101f),b=P(u*.922f,.032f,-1.008f),
                    p=P(u*1.131f,-.726f+u*u*.544f,-1.854f+u*u*.278f);
                g.Vane(Rust,a,b,p,.264f,.087f,Y,k%2==0?4:-1,11,8,Gold,0,.164f,18*u);
                g.Arch(Champ,a,b+Y*.135f,p,.026f,.007f,5,7);
            }
            PlumeFan(g);
            return;
        }
        if(slot!="body")return;
        g.Clear();
        g.SilkTurn(Slate,1,4,10,12,(t,a)=>{
            float f=Pow(Bell(t),.878f);
            return P(.852f*f*Sin(a),-.991f+t*1.862f,-.301f+t*.096f+1.034f*f*Cos(a));
        },null,true,true);
        g.Egg(Ink,P(0,.524f,.439f),P(.522f,.498f,.38f),14,8);
        g.Egg(Slate,P(0,.137f,-.621f),P(.692f,.481f,.83f),16,9,P(21,0));
        for(int i=-1;i<=1;i+=2)
        {
            float s=i;
            V A(float x,float y,float z)=>P(x*s,y,z);
            g.Cord(Gold,.028f,6,A(.22f,.012f,.78f),A(.447f,-.091f,.686f),A(.363f,-.336f,.67f),
                A(.139f,-.429f,.716f),A(.036f,-.559f,.632f));
            for(int k=0;k<3;k++)
            {
                g.Vane(Slate,A(.075f+.147f*k,-.194f,.626f),A(.243f+.164f*k,-.643f,.778f-.079f*k),
                    A(.164f+.196f*k,-.925f+.076f*k,.271f-.091f*k),.151f,.093f,Z,-1,8,8,k==0?Gold:Silver,.116f*s);
            }
            // A collar of ivory hackles leaves the attack light visible.
            for(int j=0;j<6;j++)
            {
                float u=j/5f;
                g.Vane(j%2==0?Shell:Copper,A(.29f,.738f,.709f-.466f*u),
                    A(.776f+.225f*u,.302f,.967f-.752f*u),A(.438f+.472f*u,-.37f+.245f*u,.755f-.94f*u),
                    .165f,.109f,A(.32f,.142f,1),-1,9,8,j%2==0?Cream:Gold,.139f*s);
                var tip=A(.499f+.268f*Bulge(u),-.234f+.763f*u,-1.318f+.873f*u);
                g.Vane(Slate,A(.15f,.756f,.336f-.263f*u),
                    A(.853f,.774f,-.72f+.666f*u),tip,.23f,.121f,A(.65f,.77f,-.316f),-1,8,8,j%2==0?Silver:Steel);
            }
            for(int n=0;n<4;n++)
            {
                float a=n/3f;
                g.Vane(Ink,A(.074f+.191f*a,.721f,.134f),A(.091f+.697f*a,1.187f,-1.149f),
                    A(.111f+.677f*a,-.266f,-1.664f+.352f*a),.246f,.168f,Y,n==0?1:6,10,8,Gold);
            }
            V knee=A(.619f,-.89f,-.167f);V toe=A(.451f,-1.332f,.342f);
            g.Egg(Slate,A(.511f,-.59f,.013f),P(.306f,.465f,.346f),12,8,P(27,0));
            g.Rod(Bronze,knee,toe,.155f,.117f,10);
            for(int j=0;j<3;j++)g.Hoop(j==1?Copper:Gold,L(knee,toe,.158f+.171f*j),knee-toe,.143f-.006f*j,.019f,12,5);
            for(int n=-1;n<=1;n++)
            {
                var bend=A(.451f+.129f*n,-1.381f,.631f);
                var hook=A(.451f+.179f*n,-1.543f,.765f);
                g.Sweep(Gold,7,6,t=>Mid(toe,bend+Y*.062f,hook,t),t=>.087f-.037f*t);
                g.Spike(Bark,Coal,.063f,6,Y,1,L(bend,hook,.65f),hook+Z*.042f,hook-P(0,.153f,.087f));
            }
        }
    }
}
