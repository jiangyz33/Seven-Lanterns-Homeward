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
    static void Parasol(Chisel g,string slot)
    {
        if(slot=="head")
        {
            g.Egg(Shell,P(0,-.348f,.027f),P(.162f,.246f,.161f),12,7);
            g.Hoop(Gold,P(0,-.118f,.346f),Z,.216f,.024f,20);
            g.Hoop(Champ,P(0,-.118f,.384f),Z,.189f,.013f,20,5);
            for(int s=-1;s<=1;s+=2)
                g.Vane(Violet,P(s*.114f,-.271f,.233f),P(.157f*s,-.447f,.187f),
                    P(.031f*s,-.533f,.221f),.097f,.046f,Z,-1,7,6,Lilac);
        }
        else if(slot=="body")
        {
            for(int i=1;i<9;i++)
            {
                V dir=Rad(40*i);
                g.Vane(Violet,dir*.257f+Y*.129f,dir*.54f-Y*.068f,dir*.282f-Y*.36f,
                    .136f,.076f,dir,i%2==1?2:-1,7,6,Lilac);
            }
        }
        else if(slot=="tail")
        {
            g.Clear();
            // Fourteen fabric gores, a rolled hem and visible radial ribs.
            V Top(float t,float a)
            {
                float r=.843f*(1-t)+.071f*t;
                float h=.142f+.512f*t-.075f*Bulge(t)-.022f*(1-t)*(1+Cos(14*a));
                return P(r*Sin(a),h,r*Cos(a));
            }
            g.SilkTurn(Violet,2,7,8,7,Top);
            g.SilkTurn(Dusk,-1,7,8,7,(t,a)=>Top(t,a)-Y*(.029f+.022f*Bulge(t)));
            g.Sweep(Gold,6,56,t=>Top(0,2*PI*t)-Y*.014f,t=>.023f,Y,1,null,true);
            for(int i=0;i<14;i++)
            {
                float a=(i+.5f)*PI/7;
                V dir=Rad(a*Rad2Deg);
                g.Sweep(Copper,5,8,t=>Top(t,a)-Y*.048f,t=>.014f+.013f*t);
                g.Sweep(Champ,5,8,t=>Top(t,a)+Y*.007f,t=>.011f+.008f*t);
                V p=Top(0,a+PI/14);
                g.Leaf(i%2==0?Frost:Spark,Pearl,p-Y*.011f,p-Y*.169f,.046f,.039f,dir);
                if(i%3==0)
                {
                    V knot=Top(0,a);
                    g.Rod(Copper,knot,knot-Y*.172f,.014f);
                    g.Bead(Spark,knot-Y*.183f,.039f,7);
                    g.Vane(Violet,knot-Y*.197f,knot-Y*.422f,knot-Y*.529f,.056f,.044f,dir,-1,7,6,Lilac);
                }
            }
            g.Coin(Bronze,Y*.627f,Y,.165f,.079f);
            g.Hoop(Champ,Y*.647f,Y,.169f,.022f);
            g.Leaf(Spark,Sun,Y*.652f,Y*.911f,.082f,.083f,Z);
        }
        else
        {
            g.Clear();
            float s=slot=="l"?-1:1;
            for(int j=0;j<3;j++)
            {
                float z=.212f*(j-1);
                var a=P(.232f*s,-.167f,z);var b=P(.397f*s,-.376f,z);
                var c=P(.431f*s,-.598f,z);var d=P((.576f+.058f*j)*s,-.889f+.141f*j,z+.149f);
                g.Sweep(j==1?Opal:Violet,7,12,t=>Through(t,a,b,c,d),
                    t=>.067f*Pow(1-t,.517f),X,.804f);
                g.Bead(Gold,b,.067f,7);
                g.Vane(Frost,c+Y*.074f,c,d,.037f,.04f,Z,-1,6,6,Opal);
            }
        }
    }
    static void Lion(Chisel g,string slot)
    {
        const int Umber=0x763122;
        if(slot=="head")
        {
            // Curled silk on the sides of the mane. Retain the original
            // fourteen gold studs and the red festival crest above the eyes.
            g.Clear();
            for(int i=0;i<14;i++)
            {
                var p=Clock(i*360f/14,.509f,.423f);
                var dir=(p-Z*.423f).normalized;
                g.Egg(i%2==0?Umber:Copper,p,P(.207f,.207f,.241f),10,6);
                g.Hoop(Gold,p+Z*.189f,Z,.123f,.026f,12,5);
                g.Bead(Spark,p+Z*.229f,.061f,7);
                g.Vane(Umber,p-dir*.042f,p+dir*.212f-Z*.041f,
                    p+dir*.184f-Z*.283f,.126f,.1f,dir,-1,7,6,Ochre,.237f);
            }
            var crest=P(0,.449f,.876f);
            g.Coin(Ink,crest,Z,.161f,.069f,12);
            g.Hoop(Gold,crest+Z*.064f,Z,.144f,.021f,14,5);
            g.Leaf(Fire,Blush,crest+Z*.121f-Y*.133f,crest+Z*.121f+Y*.133f,.094f,.078f,Z);
            g.Bead(Sun,crest+Z*.194f,.044f,7);
            g.Egg(Ochre,P(0,.062f,.564f),P(.522f,.511f,.396f),18,10);
            g.Egg(Coal,P(0,-.158f,.908f),P(.37f,.252f,.131f),14,7);
            g.Egg(Champ,P(0,-.282f,.925f),P(.381f,.096f,.129f),12,6);
            g.Egg(Ink,P(0,.019f,1.015f),P(.162f,.117f,.134f),12,6);
            for(int j=-1;j<=1;j+=2)
            {
                V A(float x,float y,float z)=>P(j*x,y,z);
                g.Egg(Cream,A(.239f,.137f,.85f),P(.232f,.214f,.164f),12,7);
                g.Eye(A(.236f,.146f,.967f),j,.167f,.106f,21,28,Sun,Umber);
                g.Egg(Shell,A(.171f,-.048f,.957f),P(.159f,.096f,.112f),10,6);
                g.Vane(Umber,A(.067f,.25f,.964f),A(.522f,.321f,.894f),
                    A(.584f,.538f,.61f),.097f,.081f,Z,-1,8,8,Gold);
                g.Spike(Gold,Champ,.074f,8,Z,1,A(.378f,.318f,.344f),A(.57f,.663f,.311f),A(.469f,.91f,.441f));
                g.Spike(Shell,Cream,.062f,7,Z,1,A(.214f,-.06f,1.012f),A(.232f,-.174f,1.076f),A(.159f,-.239f,1.064f));
                for(int n=-1;n<=1;n++)
                {
                    V a=A(.189f,-.088f+n*.029f,1.039f);
                    g.Arch(Champ,a,A(.393f,-.095f+n*.054f,1.133f),A(.527f,-.018f+n*.076f,.991f),.014f,.006f,5,6);
                }
            }
        }
        else if(slot=="body")
        {
            g.SilkTurn(Umber,3,3,7,8,(t,a)=>{
                float r=.301f+.324f*Bell(t);
                return P(r*Sin(a),r*.899f*Cos(a),-.794f+1.02f*t);
            },null,true,true);
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<4;j++)
            {
                V a=P(s*(.267f+.141f*j),.447f-.061f*j,.056f);
                g.Vane(Umber,a,a+P(s*.14f,.043f,-.456f),
                    P(s*(.241f+.127f*j),.266f-.081f*j,-.826f+.079f*j),.141f,.096f,Y,-1,7,6,Ochre);
            }
        }
        else if(slot=="tail")
        {
            g.Clear();
            var p=P(.202f,.69f,-.977f);
            g.Cord(Umber,.104f,8,P(0,-.021f,-.625f),P(-.219f,.27f,-.983f),P(-.036f,.562f,-1.04f),p);
            g.Bead(Ochre,p,.219f,12);
            for(int j=0;j<6;j++)g.Leaf(Copper,Gold,p,p+Rad(60*j,.192f,.197f),.079f,.072f,Y,.114f);
            g.Bead(Spark,p+Y*.182f,.101f,9);
        }
        else
        {
            float s=slot=="l"?-1:1;
            g.Clear();
            for(int j=0;j<2;j++)
            {
                var upper=P(.361f*s,-.183f,j==0?.236f:-.422f);
                var foot=upper+P(.025f*s,-.642f,j==0?.128f:-.032f);
                g.Sweep(Copper,11,8,t=>Mid(upper,L(upper,foot,.387f)+Z*(j==0?-.132f:.166f),foot,t),
                    t=>.201f+.035f*Bulge(t)-.055f*t,Z,1,t=>Mix(Umber,Ochre,t));
                g.Hoop(Spark,foot+Y*.152f,Y,.19f,.027f,12,5);
                g.Egg(Umber,foot,P(.236f,.144f,.249f),12,6);
                for(int k=-1;k<=1;k++)
                {
                    V toe=foot+P(.114f*k,-.026f,.156f);
                    g.Bead(Copper,toe,.078f,7);
                    g.Arch(Shell,toe,toe+Z*.144f,toe+Z*.189f-Y*.079f,.057f,0,6,4);
                }
            }
        }
    }
}
