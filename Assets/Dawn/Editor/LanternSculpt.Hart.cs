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
    // Face of carved ivory. A continuous bridge follows the brow, muzzle
    // and under-jaw profile. The socket and lashes are independent volumes.
    static void Hart(Chisel g,string slot)
    {
        if(slot=="head")
        {
            g.Clear();
            g.Egg(Fir,P(0,.074f,-.087f),P(.577f,.65f,.66f),22,13,P(12,0));
            V[] jaw={P(0,-.67f,.69f),P(.187f,-.58f,.686f),P(.218f,-.416f,.69f),
                P(.286f,-.235f,.54f),P(.474f,-.044f,.37f),P(.502f,.201f,.302f),
                P(.397f,.435f,.26f),P(.242f,.564f,.2f),P(0,.624f,.105f)};
            float[] deep={0,.205f,.246f,.31f,.361f,.356f,.314f,.282f,0};
            g.Rise(Cream,28,24,(j,a)=>{
                float h=j/24f;
                V r=Through(h,jaw);
                int i=Min(j/3,7);float d=Lerp(deep[i],deep[i+1],j/3f-i);
                float bridge=.045f*Bulge(h)*Pow(Max(Cos(a),0),12);
                return P(Sin(a)*r.x,r.y,r.z+Cos(a)*d+bridge);
            },(j,a)=>Mix(Shell,Cream,Clamp01(.52f*Cos(a)+j*.038f)));
            g.Egg(Ink,P(0,-.463f,.871f),P(.207f,.137f,.15f),18,9,P(-16,0));
            g.Egg(Shell,P(0,-.595f,.666f),P(.184f,.105f,.239f),14,8,P(-7,0));
            g.Cord(Bark,.018f,6,P(-.187f,-.49f,.645f),P(-.167f,-.558f,.8f),
                P(0,-.58f,.897f),P(.167f,-.558f,.8f),P(.187f,-.49f,.645f));
            g.Vane(Gold,P(0,.047f,.754f),P(0,.482f,.803f),P(0,.746f,.25f),.166f,.083f,Z,-1,13,10,Champ);
            g.Vane(Glow,P(0,.163f,.829f),P(0,.445f,.85f),P(0,.614f,.557f),.079f,.048f,Z,-1,10,8,Frost);
            for(int side=-1;side<=1;side+=2)
            {
                float s=side;
                V A(float x,float y,float z)=>P(s*x,y,z);
                var gaze=A(.303f,.046f,.654f);
                g.Eye(gaze,s,.202f,.096f,31,24,Fire,Bronze);
                g.Egg(Coal,A(.104f,-.466f,.989f),P(.054f,.029f,.023f),10,6,P(-12,s*28,s*36));
                g.Arch(Teal,A(.055f,-.398f,.991f),A(.132f,-.406f,.993f),A(.164f,-.45f,.943f),.011f,.003f);
                g.Arch(Bronze,A(.438f,-.005f,.529f),A(.242f,-.197f,.845f),A(.146f,-.421f,.879f),.031f,.012f,7,9);
                g.Leaf(Gold,Champ,A(.4f,-.072f,.562f),A(.216f,-.344f,.808f),.032f,.023f,A(.52f,0,1),.14f);
                g.Vane(Gold,A(.118f,.087f,.746f),A(.469f,.302f,.585f),A(.734f,.522f,.166f),
                    .093f,.066f,Z,-1,11,8,Champ,.15f*s);
                // Concave ears. A gold keel runs up the inside of each blade.
                var baseEar=A(.343f,.15f,.005f);var tip=A(1.092f,.56f,-.357f);
                g.Vane(Jade,baseEar,A(.851f,.19f,-.016f),tip,.21f,.121f,Z,-1,12,10,Sea,0,0,23*s);
                g.Vane(Gold,A(.552f,.209f,.076f),A(.882f,.295f,.056f),tip,.096f,.04f,Z,-1,11,8,Champ);
                for(int k=0;k<5;k++)
                {
                    float u=k/4f;
                    var from=A(.357f+.084f*Sin(u*PI),.256f-.196f*u,.23f-.703f*u);
                    var to=A(.461f+.196f*Bulge(u),-.515f-.396f*u,-.047f-.9f*u);
                    var bend=A(.773f+.03f*Bulge(u),-.273f-.124f*u,.194f-.624f*u);
                    g.Vane(k==0?Gold:Fir,from,bend,to,.155f,.107f,A(1,.2f,.24f),-1,8,8,
                        k==0?Champ:k%2==0?Teal:Sea,.13f*s,.1f,33*s);
                }
                for(int j=0;j<4;j++)
                {
                    float w=.136f*j+.054f;
                    g.Vane(Jade,A(w*.6f,.58f,-.252f),A(w*1.3f,.24f,-.884f),A(w,-.594f+j*.091f,-.766f),
                        .155f,.115f,A(.1f,0,-1),-1,9,8,j==0?Champ:Teal,.133f*s);
                }
                for(int n=0;n<3;n++)
                {
                    V baseHorn=A(.32f,.39f,.043f);
                    float dot=.15f+.156f*n;
                    g.Egg(n==1?Gold:Jade,baseHorn+P(.165f*s,.22f,-.072f)*dot,
                        P(.225f-.009f*n,.086f,.225f-.009f*n),12,5,P(-20,0,-36*s));
                }
                // The two trees sweep away from the ears in depth, then
                // curve back over the bell strings. The inner tines open forward.
                var fork=A(.627f,.861f,-.144f);
                var rail=A(1.141f,1.063f,-.303f);
                var arc=A(1.64f,1.462f,-.406f);
                g.Spike(Copper,Champ,.188f,12,Z,.92f,A(.307f,.366f,.067f),fork,rail,
                    arc,A(1.878f,1.9f,-.163f),A(1.774f,2.277f,.084f));
                g.Spike(Bronze,Gold,.113f,9,Z,1,fork,A(.841f,1.304f,-.03f),A(.742f,1.86f,.357f));
                g.Spike(Gold,Champ,.083f,8,Z,1,A(.828f,1.271f,-.041f),A(1.164f,1.549f,.016f),A(1.132f,1.979f,-.033f));
                g.Spike(Gold,Champ,.115f,9,Y,.92f,rail,A(1.772f,1.189f,-.14f),A(2.218f,1.474f,.074f),A(2.37f,1.866f,.268f));
                g.Spike(Gold,Champ,.072f,8,Z,1,A(1.767f,1.653f,-.346f),A(1.556f,1.955f,-.531f),A(1.632f,2.311f,-.485f));
                g.Spike(Champ,Cream,.069f,8,Z,1,A(2.199f,1.456f,.048f),A(2.481f,1.483f,-.081f),A(2.62f,1.822f,-.192f));
                g.Cord(Gold,.024f,6,A(.435f,.488f,.171f),A(.519f,.708f,.036f),
                    A(.792f,.96f,-.083f),A(1.173f,1.115f,-.191f),A(1.447f,1.269f,-.306f));
                for(int k=0;k<3;k++)
                {
                    V p=k==0?A(1.09f,1.039f,-.289f):k==1?A(1.766f,1.187f,-.148f):A(2.206f,1.451f,.054f);
                    // The curved cast bells have rolled rims and dark inner lips.
                    var knot=p-Y*(.406f+.115f*k);
                    int pendant=g.Count;
                    g.Rod(Scarlet,p,knot,.015f);
                    g.Bead(Gold,p,.084f-.016f*k,8);
                    g.Bead(Scarlet,knot+Y*.016f,.047f,7);
                    g.Turn(Gold,knot,12,O,P(.088f,-.148f,.088f),P(.113f,-.153f,.113f),P(.116f,-.129f,.116f),
                        P(.089f,-.118f,.089f),P(.078f,-.048f,.078f),P(.051f,-.011f,.051f),O);
                    g.Bead(Sun,knot-Y*.157f,.051f,7);
                    g.Leaf(Scarlet,Bronze,knot-Y*.162f,knot-Y*.409f+Z*.076f,.049f,.043f,Z);
                    g.Swing(pendant,p,3.69f-.33f*k,s*.62f+.91f*k);
                }
            }
            return;
        }
        if(slot=="body")
        {
            g.Original((v,col,tex)=>tex.y>1||!(Abs(v.x)>.396f&&v.z<.13f&&
                (col==0x9e5126||col==0x10454a||col==0x187375||col==0xeeb454)));
            // Arched back draped in overlapping jade plates. The opening
            // in front of the breast lamp is never crossed by these scales.
            for(int side=-1;side<=1;side+=2)
            {
                float s=side;
                V A(float x,float y,float z)=>P(s*x,y,z);
                g.Egg(Fir,A(.387f,-.044f,-.916f),P(.429f,.61f,.618f),14,9,P(-26,0));
                g.Arch(Bronze,A(.558f,.503f,.769f),A(.749f,.4f,.922f),A(.214f,.035f,1.136f),.046f,.024f);
                for(int j=0;j<5;j++)
                {
                    float k=j/4f;float x=.535f+.138f*Bulge(k);
                    V a=A(.286f,.493f-.099f*k,.176f-.274f*j);
                    V b=A(x+.321f,.588f-.089f*k,-.063f-.271f*j);
                    V d=A(x+.163f,-.239f-.114f*k,-.334f-.249f*j);
                    V n=A(.84f,.58f,.06f);
                    g.Vane(j%2==0?Fir:Jade,a,b,d,.298f,.108f,n,-1,9,8,j%2==0?Teal:Sea,.04f*s);
                    g.Arch(Gold,a+n*.052f,b+n*.148f,d+n*.016f,.023f,.005f,6,8);
                    var button=Mid(a,b,d,.646f)+n*.087f;
                    g.Bead(Champ,button,.043f,6);
                }
                for(int j=0;j<3;j++)
                {
                    float k=j/2f;
                    V a=A(.097f+.139f*k,.705f,.452f-.234f*k);
                    V b=A(.342f+.144f*k,.959f,.024f-.093f*k);
                    V d=A(.375f+.225f*k,.454f,-.618f-.203f*k);
                    g.Vane(Fir,a,b,d,.235f,.132f,A(.55f,.88f,0),-1,9,8,j==0?Gold:Teal);
                }
                for(int j=0;j<4;j++)
                {
                    float z=.178f-.284f*j;
                    g.Vane(Fir,A(.046f,.844f-.035f*j,z),A(.47f,.872f-.051f*j,z-.263f),
                        A(.657f,.292f-.065f*j,z-.671f),.325f,.124f,A(.577f,.873f,-.145f),
                        j%2==0?0:-1,10,8,j==1?Jade:Sea,.082f*s);
                }
                g.Vane(Jade,A(.055f,.344f,-1.254f),A(.309f,.582f,-1.776f),
                    A(.166f,.08f,-2.011f),.169f,.15f,A(1,1,0),-1,9,8,Champ);
            }
            g.Vane(Fir,P(0,.822f,.543f),P(0,1.152f,-.511f),P(0,.395f,-1.505f),.427f,.145f,Y,0,18,12);
            g.Arch(Gold,P(0,1.013f,.58f),P(0,1.195f,-.289f),P(0,.485f,-1.487f),.056f,.017f,8,12);
            g.Hollow(P(0,.014f,1.075f),.302f);
            return;
        }
        if(!slot.StartsWith("limb",StringComparison.Ordinal))return;
        int index=slot[4]-'0';
        float sideLeg=index%2==0?1:-1;
        bool front=index<2;
        V knee=P(sideLeg*.122f,-.719f,front?.128f:-.277f);
        V ankle=P(sideLeg*.201f,-1.31f,front?.197f:.038f);
        V up=(knee-ankle).normalized;
        V outer=sideLeg*X;
        g.Sweep(Fir,10,7,t=>Mid(O+Y*.126f,knee*.42f+outer*.09f+(front?-1:1)*Z*.21f,knee,t),
            t=>(.288f-.163f*t)*(1+.146f*Bulge(t)),Z,1.06f,null,false,true,false);
        g.Egg(Jade,knee,P(.217f,.201f,.21f),12,7);
        g.Coin(Bronze,knee+outer*.186f,outer,.126f,.055f,10);
        g.Coin(Champ,knee+outer*.229f,outer,.068f,.027f,9);
        g.Sweep(Ink,10,6,t=>L(knee,ankle,t),t=>.088f+.065f*Abs(Cos(PI*t)));
        g.Arch(Gold,knee+outer*.161f- Y*.127f,L(knee,ankle,.53f)+outer*.075f,ankle+outer*.158f,.024f,.014f,6,5);
        g.Hoop(Gold,ankle+up*.123f,up,.147f,.022f,14,5);
        g.Hoop(Bronze,ankle,up,.158f,.022f,14,5);
        for(int i=-1;i<=1;i+=2)
        {
            var foot=ankle+P(i*.094f,-.123f,.132f);
            g.Turn(Bark,foot,10,P(0,6*i),P(0,-.076f),P(.132f,-.073f,.193f),
                P(.136f,-.031f,.199f),P(.094f,.063f,.129f),P(0,.126f));
            g.Arch(Gold,foot+P(0,.048f,.157f),foot+P(0,.008f,.196f),foot+P(i*.011f,-.061f,.194f),.019f,.009f,5,4);
        }
    }
}
