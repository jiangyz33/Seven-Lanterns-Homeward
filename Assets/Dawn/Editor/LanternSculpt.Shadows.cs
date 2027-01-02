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
    static void CoalSprite(Chisel g,string slot)
    {
        g.Clear();
        if(slot=="body")
        {
            g.Egg(Fire,O,P(.473f,.513f,.429f),14,8);
            g.Coin(Ink,P(0,-.065f,.419f),Z,.211f,.069f,18);
            g.Hoop(Bark,P(0,-.065f,.486f),Z,.191f,.042f,18,6);
            for(int i=1;i<9;i++)
            {
                var v=Rad(40*i);
                var at=v*.361f+Y*(-.119f+.142f*(i%3));
                g.Egg(i%2==0?Midnight:0x673038,at,P(.212f,.263f,.241f),9,5,P(21,40*i,6*Sin(i)));
                g.Spike(Bark,Bronze,.101f,6,v,1,at+v*.146f,at+v*.231f+Y*.059f,at+v*.28f+Y*.183f);
            }
            for(int j=-2;j<=2;j++)
            {
                var p=P(.129f*j,.297f,-.158f);
                g.Vane(Fire,p,p+P(.093f,.369f,-.08f),p+P(-.111f,.516f-.071f*Abs(j),-.096f),
                    .107f,.127f,Z,-1,7,6,Spark);
            }
        }
        else if(slot=="head")
        {
            g.Egg(Dusk,P(0,.056f,.014f),P(.395f,.288f,.271f),14,8,P(0,0,-10));
            for(int i=-1;i<=1;i+=2)
            {
                V A(float x,float y,float z)=>P(x*i,y,z);
                g.Eye(A(.183f,.081f,.271f),i,.117f,.069f,29,21,Sun,Copper);
                g.Vane(Rust,A(.052f,.093f,.331f),A(.248f,.316f,.283f),
                    A(.434f,.389f,-.063f),.115f,.083f,Z,1,7,6,Bronze);
                g.Leaf(Bronze,Copper,A(.292f,.133f,.099f),A(.257f,-.132f,.359f),.103f,.091f,A(1,0,1),.111f);
                g.Spike(Bronze,Cream,.056f,7,Y,1,A(.226f,-.038f,.212f),A(.236f,-.098f,.327f),A(.183f,.037f,.399f));
            }
            g.Offset(P(0,.146f,-.063f));
        }
        else if(slot=="hem")
        {
            for(int j=0;j<8;j++)
            {
                V foot=Rad(j*45,.298f);
                g.Egg(j%2==0?Bark:Dusk,foot,P(.181f,.226f,.143f),9,5,P(12,j*45));
                g.Hoop(Copper,foot-Y*.051f,Y,.151f,.019f,10,5);
            }
        }
        else
        {
            float s=slot=="l"?-1:1;
            var p=P(.185f*s,.062f,.08f);
            g.Egg(Dusk,p,P(.247f,.298f,.252f),12,6);
            g.Coin(Bronze,p+X*s*.222f,X*s,.155f,.046f,10);
            g.Coin(Scarlet,p+X*s*.268f,X*s,.098f,.028f,8);
            for(int j=-1;j<=1;j++)
            {
                V finger=p+P(j*.121f,-.088f,.101f);
                g.Spike(Bark,Copper,.087f,7,Z,.884f,finger,finger+P(0,-.069f,.147f),finger+P(0,-.183f,.191f));
            }
        }
    }
    static void Turret(Chisel g,string slot)
    {
        g.Clear();
        if(slot=="body")
        {
            g.SilkTurn(Slate,1,3,8,7,(t,a)=>{
                float r=.527f-.205f*t+.062f*Cos(t*PI*3);
                return P(r*Sin(a),-1.039f+1.314f*t,r*Cos(a));
            },null,true,true);
            g.Hoop(Bronze,-Y*.986f,Y,.572f,.042f,24);
            g.Hoop(Copper,-Y*.36f,Y,.451f,.039f,22);
            for(int j=0;j<8;j++)
            {
                var dir=Rad(j*45);
                g.Vane(Ink,dir*.326f-Y*.283f,dir*.695f-Y*.711f,
                    dir*.63f-Y*1.049f,.135f,.068f,dir,-1,8,6,Bronze);
                g.Bead(Champ,dir*.598f-Y*.822f,.033f,6);
            }
        }
        else if(slot=="head")
        {
            g.Turn(Copper,O,24,P(90,0),P(0,-.321f),P(.443f,-.29f,.443f),P(.394f,-.143f,.394f),
                P(.361f,.256f,.361f),P(.327f,.451f,.327f),P(.259f,.471f,.259f),P(.244f,.256f,.244f),P(0,.233f));
            g.Hoop(Slate,Z*.331f,Z,.338f,.059f,24);
            g.Hoop(Gold,Z*.455f,Z,.308f,.039f,24);
            g.Hoop(Fire,Z*.371f,Z,.254f,.023f,20);
            g.Coin(Fire,Z*.264f,Z,.245f,.04f,14);
            g.Bead(Spark,Z*.276f,.147f);
            for(int j=0;j<8;j++)
            {
                V v=Clock(j*45);
                g.Rod(Bronze,v*.351f+Z*.328f,v*.404f-Z*.146f,.035f,.044f,6);
                g.Bead(Champ,v*.316f+Z*.471f,.025f,6);
            }
            Iris(g);
            g.Offset(P(0,.178f,-.067f));
        }
        else if(slot=="hem")
        {
            g.Coin(Copper,O,Y,.553f,.093f,18);
            for(int j=0;j<12;j++)g.Bead(Gold,Rad(j*30,.538f),.047f,6);
        }
        else
        {
            float s=slot=="l"?-1:1;
            V start=-Y*.426f,end=P(.103f*s,.533f);
            V dir=(end-start).normalized;
            Recoil(g,s);
            g.Rod(Slate,start,end,.182f,.152f,14);
            g.Coin(Bronze,end,dir,.181f,.064f,14);
            g.Coin(Spark,end+dir*.085f,dir,.124f,.039f,12);
            g.Hoop(Gold,end-Y*.054f,dir,.174f,.022f,14,5);
            g.Cord(Copper,.039f,6,start,start+X*.184f*s,
                (start+end)*.5f+X*.211f*s,end+X*.15f*s);
        }
    }
    static void Hound(Chisel g,string slot)
    {
        g.Clear();
        const int Deep=0x2b2045,Lavender=0x8862af,Flare=0x1fc8adc;
        if(slot=="body")
        {
            g.Egg(Deep,P(0,.019f,-.108f),P(.384f,.367f,.682f),14,8,P(3,0));
            g.Egg(Deep,P(0,.306f,.191f),P(.303f,.351f,.291f),14,8,P(11,0));
            g.Egg(Violet,P(0,.077f,.107f),P(.363f,.414f,.365f),12,8);
            for(int j=-1;j<=1;j+=2)
            {
                float s=j;
                V A(float x,float y,float z)=>P(s*x,y,z);
                var hip=A(.216f,-.051f,-.435f);
                var knee=A(.32f,-.387f,-.616f);
                var toe=A(.32f,-.662f,-.451f);
                g.Egg(Deep,hip,P(.203f,.289f,.257f),12,7,P(26,0));
                g.Sweep(Dusk,9,8,t=>Through(t,hip,knee,toe),t=>.18f-.107f*t);
                Paw(g,toe);
                for(int k=0;k<4;k++)
                {
                    g.Vane(k==0?Violet:Deep,A(.127f,.371f,.351f-.144f*k),
                        A(.512f,.289f,.139f-.163f*k),A(.321f,.047f,.024f-.207f*k),
                        .13f,.079f,A(.788f,.653f,-.07f),k==0?2:-1,8,6,Lavender,.167f*s);
                }
            }
        }
        else if(slot=="head")
        {
            var brow=P(0,.069f,-.049f);
            g.Egg(Violet,brow,P(.311f,.276f,.345f),16,9);
            g.Egg(0x946ba1,P(0,-.038f,.322f),P(.184f,.127f,.241f),12,7,P(7,0));
            g.Egg(Ink,P(0,-.002f,.524f),P(.106f,.068f,.068f),12,6);
            g.Egg(Deep,P(0,-.122f,.296f),P(.148f,.067f,.205f),12,6,P(7,0));
            for(int i=-1;i<=1;i+=2)
            {
                float s=i;
                V A(float x,float y,float z)=>P(x*s,y,z);
                g.Eye(A(.176f,.083f,.238f),s,.114f,.062f,38,21,Flare,Lilac);
                g.Vane(Deep,A(.136f,.206f,.089f),A(.276f,.418f,.013f),
                    A(.348f,.631f,-.177f),.131f,.11f,Z,-1,9,8,Lavender);
                g.Vane(Lilac,A(.184f,.296f,.142f),A(.291f,.469f,.079f),
                    A(.339f,.604f,-.141f),.072f,.041f,Z,-1,8,6,Shell);
                g.Arch(Coal,A(.223f,.003f,.223f),A(.164f,-.109f,.398f),A(.066f,-.106f,.518f),.022f,.011f,6);
                g.Spike(Shell,Cream,.037f,6,Z,.93f,A(.176f,-.042f,.378f),A(.151f,-.136f,.408f),A(.147f,-.182f,.401f));
                for(int j=0;j<3;j++)g.Leaf(Violet,Lilac,A(.162f,.189f,.114f-.087f*j),
                    A(.381f,.052f-.082f*j,-.203f-.087f*j),.109f,.061f,A(1,0,.16f),.136f);
            }
            g.Leaf(Flare,Pearl,P(0,.148f,.275f),P(0,.377f,.024f),.031f,.024f,Z,.166f);
            g.Offset(P(0,.326f,-.207f));
        }
        else if(slot=="hem")
        {
            V tail(float t)=>Along(O,P(.061f,.436f,-.414f),P(.566f,.299f,-.679f),P(.529f,.885f,-.639f),t);
            g.Sweep(Violet,12,15,tail,t=>(.095f+.127f*Bulge(t))*Pow(1-t,.4f),X,1,
                t=>Mix(Deep,Lilac,t));
            for(int k=0;k<5;k++)
            {
                V v=Rad(72*k);
                g.Vane(Violet,tail(.36f)+v*.047f,tail(.72f)+v*.307f,
                    tail(.93f)+v*.086f,.091f,.084f,v,-1,9,6,Lilac,.14f);
            }
        }
        else
        {
            float side=slot=="l"?-1:1;
            V toe=P(.061f*side,-.611f,.153f);
            g.Sweep(Deep,10,8,t=>Mid(O,P(.137f*side,-.31f,-.163f),toe,t),
                t=>.137f-.066f*t);
            g.Egg(Violet,O,P(.146f,.18f,.146f),10,6);
            Paw(g,toe);
        }
    }
    static void Paw(Chisel g,V at)
    {
        g.Egg(Dusk,at,P(.103f,.081f,.139f),10,6);
        g.Hoop(Lilac,at+Y*.101f,Y,.088f,.021f,12,5);
        for(int n=-1;n<=1;n++)
        {
            var pad=at+P(n*.061f,-.016f,.087f);
            g.Egg(Violet,pad,P(.043f,.059f,.073f),8,4);
            g.Arch(Shell,pad+Z*.042f,pad+Z*.091f,pad+Z*.117f-Y*.044f,.025f,0,5,4);
        }
    }

    static void Coil(Chisel g,string slot,bool ash)
    {
        g.Clear();
        int fill=ash?Steel:Blue,trim=ash?Shell:Silver,lamp=ash?Pearl:Opal;
        if(slot=="body")
        {
            CoilArmature(g,ash);
            g.Egg(ash?Ink:Dusk,O,P(.331f,.346f,.315f),18,9);
            for(int j=1;j<10;j++)
            {
                var v=Rad(36*j);
                g.Vane(fill,v*.131f-Y*.253f,v*.592f+Y*.031f,v*.082f+Y*.319f,
                    .104f,.072f,v,j%2==0?(ash?3:5):-1,9,6,trim,.136f);
            }
            g.Hoop(trim,-Z*.044f,Z,.365f,.019f,22);
            g.Hoop(ash?Copper:Steel,-Z*.244f,Z,.257f,.037f,16,5);
        }
        else if(slot=="head")
        {
            if(ash){ Wick(g);return; }
            g.Vane(Dusk,-Y*.064f,P(0,.139f,-.07f),P(.018f,.449f,-.188f),
                .138f,.089f,Z,5,10,8,Silver);
            g.Arch(Silver,P(0,.136f,-.022f),P(0,.313f,.024f),P(.018f,.449f,-.188f),.023f,.008f,5,7);
            for(int s=-1;s<=1;s+=2)g.Leaf(trim,Snow,P(.061f*s,.027f,.023f),
                P(.17f*s,.314f,-.081f),.058f,.063f,Z,.026f,7);

        }
        else if(slot=="hem")
        {
            g.Vane(lamp,-Y*.017f,-Y*.192f,-Y*(ash?.477f:.447f),.103f,.097f,Z,-1,10,9,lamp);
        }
        else
        {
            float s=slot=="l"?-1:1;
            CoilVaning(g,s,ash);
        }
    }
}
