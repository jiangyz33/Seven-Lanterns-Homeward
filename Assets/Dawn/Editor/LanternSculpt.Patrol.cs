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
    // The gate patrols share a skeleton. Each district keeps its own
    // material, face, head silhouette, back equipment, weapon and rank marks.
    struct Livery
    {
        public bool chief;
        public int ward,paint,trim,hot,design;
        public float w,ground;
        public Livery(Figure f)
        {
            chief=f.index==2;ward=f.chapter;
            w=chief?.492f:.356f;
            ground=f.parts[0].toBody.MultiplyPoint3x4(O).y;
            if(ground<.883f||ground>1.59f)throw new InvalidDataException("Patrol pivot "+f.key);
            paint=new[]{0x643435,Jade,Rust,Violet,0x293769,Steel}[ward-2];
            trim=new[]{Gold,Sea,Copper,Lilac,Silver,0xb4ad95}[ward-2];
            hot=new[]{Sun,Frost,Spark,0x1ffade1,Opal,Pearl}[ward-2];
            design=new[]{1,0,1,2,6,3}[ward-2];
        }
    }
    static void Patrol(Chisel g,string slot,Figure f)
    {
        var l=new Livery(f);
        g.Clear();
        if(slot=="body")Uniform(g,l);
        else if(slot=="head")Helm(g,l);
        else if(slot=="l"||slot=="r")Arms(g,l,slot=="l"?-1:1);
        else if(slot=="hem")
        {
            for(int i=0;i<6;i++)
            {
                float a=i*60+30;
                var v=Rad(a);
                var p=v*l.w*.627f+Y*.133f;
                if(i%3!=1)
                    g.Arch(l.trim,p+v*.064f,v*l.w*1.604f-Y*.141f,v*l.w*1.124f-Y*(l.chief?.552f:.33f),.019f,.009f,5,5);
                g.Vane(l.paint,p,v*l.w*1.308f-Y*.131f,v*l.w*1.11f-Y*(l.chief?.551f:.323f),
                    l.w*.447f,.069f,v,l.design,7,6,l.trim);
            }
        }
    }
    static void Uniform(Chisel g,Livery l)
    {
        float w=l.w;
        int k=l.ward;
        g.SilkTurn(l.paint,l.design,2,10,7,(t,a)=>{
            float r=w*(.846f-.104f*Sin(t*2*PI)+.174f*Sin(t*PI));
            return P(r*Sin(a),-.416f+t*(.514f+.628f*w),r*.813f*Cos(a));
        },null,true,true);
        g.Hoop(l.trim,-Y*.137f,Y,w*.926f,.027f,18,5,.876f);
        g.Hoop(l.trim,Y*(w*.647f),Y,.779f*w,.045f,16,5,.899f);
        g.Sweep(Bark,16,1,t=>-Y*(.208f-.07f*t),t=>.929f*w,Z,.865f);
        for(int sign=-1;sign<=1;sign+=2)
        {
            float s=sign;
            V A(float x,float y,float z)=>P(s*x,y,z);
            V hip=A(w*.515f,-.269f,-.016f);
            if(k==4)PressLeg(g,l,sign,hip);
            else
            {
                V foot=A(w*.702f,-l.ground+.112f,.074f);
                V knee=L(hip,foot,.519f)+Z*.036f;
                g.Sweep(Ink,8,6,t=>Mid(hip,knee+Z*.055f,foot,t),t=>.124f-.036f*t+.009f*Sin(t*3*PI));
                g.Egg(Bark,foot,P(.137f,.113f,.206f),10,6,P(-7,0));
                g.Leaf(l.paint,l.trim,foot+Y*.087f,foot+Z*.247f,.107f,.056f,Y,.068f,5);
                g.Vane(l.paint,knee+Y*.149f+Z*.041f,knee+Z*.251f,foot+Y*.06f+Z*.091f,
                    .125f,.062f,Z,-1,7,6,l.trim);
                var leg=(knee-foot).normalized;
                g.Rod(l.paint,knee,foot,.119f,.092f,9);
                g.Hoop(l.trim,L(knee,foot,.317f),leg,.12f,.018f,12,5);
                g.Hoop(Bronze,L(knee,foot,.79f),leg,.109f,.02f,12,5);
                g.Egg(l.paint,knee,P(.138f,.149f,.133f),10,5);
                g.Coin(l.trim,knee+Z*.138f,Z,.083f,.035f,9);
                g.Bead(Champ,knee+Z*.182f,.046f,6);
            }
            g.Arch(l.trim,A(.064f,-.11f,.836f*w),A(.33f,.073f,w),A(.231f,.333f,.179f),
                .016f,.035f,5,6);
            if(k==6)
            {
                var spur=A(1.052f,1.02f,-.561f);
                g.Spike(Blue,Silver,.128f,8,Z,1,A(.376f,.266f,-.154f),A(.85f,.477f,-.314f),spur);
                g.Vane(Opal,A(.669f,.39f,-.173f),A(.993f,.657f,-.389f),spur,.053f,.032f,Z,-1,7,6,Pearl);
                if(l.chief)g.Vane(Dusk,A(.241f,.162f,-.21f),A(.912f,.271f,-.512f),
                    A(1.094f,.486f,-.749f),.151f,.077f,Z,5,8,8,Silver);
            }
            if(k==5)
            {
                g.Vane(Violet,A(.127f,.277f,-.127f),A(.395f,.107f,-.528f),
                    A(l.chief?.483f:.401f,-.691f,-.731f),.132f,.043f,-Z,2,9,6,Lilac,.138f*s,.138f,53*s);
            }
            if(l.chief)
                g.Vane(l.paint,A(.086f,.251f,-.186f),A(.38f,.124f,-.504f),
                    A(.204f,-.496f,-.479f),.166f,.077f,-Z,l.design,8,6,l.trim);
        }
        if(l.chief)RankMantle(g,k);
        if(k==3)Conch(g);
        if(k==4)Boiler(g);
    }

    static void Helm(Chisel g,Livery l)
    {
        int k=l.ward;float w=l.w;
        g.Egg(k==5?Dusk:Ink,Y*.061f,P(w*.804f,w*.918f,w*.794f),15,9);
        bool mask=k==5||k==6;
        if(mask)
        {
            g.Egg(k==5?Snow:Steel,P(0,.029f,w*.437f),P(w*.685f,w*.728f,w*.481f),14,9);
            g.Leaf(l.trim,Champ,P(0,.054f,w*.898f),P(0,w*.775f,w*.666f),w*.161f,w*.137f,Z,w*.323f);
            g.Leaf(l.hot,Pearl,P(0,.124f,w*1.016f),P(0,w*.61f,w*.895f),.024f,.021f,Z,.051f);
        }
        if(k==2||k==3||k==4||k==7)
        {
            float r=(l.chief&&k==7?1.256f:1.069f)*w;
            float h=k==7&&l.chief?.325f:.237f;
            V p=Y*.186f;
            if(l.chief&&k==7)KeeperHat(g);
            else
            {
                g.Turn(k==7?Slate:l.paint,p,18,O,P(0,-.014f),P(r*.967f,-.019f,r*.967f),
                    P(r,.03f,r),P(r*.822f,.091f,r*.822f),P(r*.594f,h*.817f,r*.594f),P(r*.29f,h,r*.29f),P(0,h+.018f));
                g.Hoop(l.trim,p+Y*.027f,Y,r,.019f,18,5);
                g.Hoop(k==2?Bronze:l.trim,p+Y*h*.814f,Y,r*.617f,.023f,16,5);
            }
            if(k==2)
            {
                var lamp=p+P(0,.092f,w*.843f);
                g.Coin(Bronze,lamp,Z,.141f,.054f,12);
                g.Coin(Spark,lamp+Z*.042f,Z,.097f,.056f,12);
                g.Hoop(Champ,lamp+Z*.056f,Z,.116f,.014f,12,5);
            }
            if(k==3)
            {
                g.Spike(Jade,Sea,.102f,8,Z,1,Y*.357f,P(.182f,.542f),P(.032f,.706f),P(-.133f,.64f,.087f));
                g.Bead(Frost,P(-.108f,.619f,.063f),.056f,7);
            }
            if(k==4||k==7)
            {
                for(int n=-2;n<=2;n++)
                {
                    V upper=P(n*.074f,-.018f,w*.811f-.032f*Abs(n));
                    V low=P(n*.058f,-w*.517f,w*.699f-.022f*Abs(n));
                    g.Rod(l.trim,low,upper,.026f,.035f,6);
                    if(k==4)g.Rod(Fire,low+Z*.027f,upper+Z*.035f,.009f,.011f,5);
                }
            }
        }
        if(k==3)Gill(g);
        if(k==4)SmithVisor(g);
        if(l.chief)RankCrest(g,k);
        var chin=-Y*(w*.342f);
        if(k==2||k==3)
        {
            g.Egg(Slate,chin+Z*w*.644f,P(.15f,.126f,.118f),12,6);
            g.Coin(l.trim,chin+Z*w*.844f,Z,.113f,.064f,10);
            g.Coin(Ink,chin+Z*w*.989f,Z,.073f,.041f,9);
            for(int i=-1;i<=1;i++)
                g.Rod(l.trim,chin+P(-.056f,.037f*i,w*.992f+.044f),chin+P(.056f,.037f*i,w*.992f+.044f),.011f,.011f,5);
        }
        if(mask)
        {
            var lower=chin+Z*w*.849f;
            if(k==5)
            {
                g.Egg(Rust,lower+Y*.057f,P(.044f,.011f,.029f),8,4);
                g.Leaf(Shell,Snow,lower+Y*.041f,lower+Y*.192f,.039f,.029f,Z,.038f);
            }
            else g.Leaf(Steel,Silver,lower-Y*.083f,lower+Y*.308f,.08f,.053f,Z,.08f);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            float s=sign;
            V A(float x,float y,float z)=>P(x*s,y,z);
            float depth=mask?.854f:.737f;
            V at=A(w*.349f,.054f,w*depth);
            g.Vane(Coal,at-X*.128f*s,at+Z*.048f,at+A(.119f,.068f,-.054f),.068f,.066f,Z,-1,7,6,Ink);
            g.Vane(l.hot,at+A(-.093f,-.01f,.051f),at+Z*.114f,
                at+A(.105f,.056f,.014f),.033f,.031f,Z,-1,7,6,Pearl);
            g.Arch(mask?l.paint:l.trim,at+A(-.106f,.038f,.047f),at+A(0,.116f,.086f),
                at+A(.171f,.092f,-.052f),.015f,.026f,5,6);
            if(k==5)
            {
                var streak=A(w*.473f,-.041f,w*.789f);
                g.Arch(Rust,streak+A(-.045f,0,.028f),streak+A(.053f,-.089f,-.016f),streak+A(.096f,-.011f,-.077f),.024f,.008f,5,5);
                g.Bead(l.hot,streak+A(.018f,-.038f,.023f),.016f,6);
            }
            V temple=A(w*.744f,.042f,0);
            g.Coin(l.trim,temple,s*X,.108f,.026f,10);
            if(mask)
            {
                var fork=A(k==5?.297f:.534f,l.chief?.737f:.596f,-.192f);
                g.Spike(k==5?Dusk:Steel,l.trim,.105f,8,Z,.842f,A(.157f,.173f,.019f),A(.262f,.405f,-.089f),fork);
                if(k==5)g.Vane(Violet,temple,temple+A(.149f,-.003f,-.281f),
                    A(.287f,-.325f,-.526f),.086f,.063f,X*s,2,7,6,Lilac);
            }
            if(k==3||k==7)
            {
                g.Vane(l.paint,temple,A(.379f,-.124f,-.104f),A(.324f,-.508f,-.348f),
                    .094f,.058f,X*s,l.design,9,6,l.trim,.143f*s);
            }
            g.Vane(l.paint,temple+A(-.146f,.104f,-.041f),temple+A(.092f,-.143f,-.021f),
                temple+A(.003f,-.273f,.037f),.103f,.038f,X*s,l.design,7,6,l.trim);
            if(l.chief)
            {
                V point=A(w*(k==2?1.17f:1.066f),k==2?.512f:.406f,-.201f);
                g.Vane(l.paint,temple,A(.524f,.366f,-.124f),point,.098f,.064f,Z,-1,8,6,l.trim);
            }
        }
    }
    static void Arms(Chisel g,Livery l,float s)
    {
        float w=l.w;
        int k=l.ward;
        V A(float x,float y,float z)=>P(s*x,y,z);
        V grip=A(.154f,-.472f,.253f);
        V axis=grip.normalized;
        g.Sweep(Ink,8,5,t=>Mid(O,A(.159f,-.33f,.021f),grip,t),t=>.13f-.043f*t);
        g.Egg(l.paint,O,P(.678f*w,.551f*w,.661f*w),12,7);
        var joint=Z*(w*.595f)+Y*.018f;
        g.Coin(Slate,joint,Z,w*.42f,.052f,12);
        g.Hoop(l.trim,joint+Z*.041f,Z,w*.365f,.018f,14,5);
        g.Coin(l.trim,joint+Z*.076f,Z,w*.174f,.033f,6);
        g.Hoop(l.trim,L(O,grip,.742f)-Z*.058f,axis,.119f,.028f,12,5);
        g.Egg(Bark,grip,P(.143f,.145f,.144f),10,5);
        for(int j=-1;j<=1;j++)g.Arch(l.paint,grip+A(.096f,j*.061f,.032f),
            grip+A(.076f,j*.061f,.201f),grip+A(-.063f,j*.061f,.131f),.039f,.029f,5,4);
        g.Vane(l.hot,A(.102f,-.192f,.196f),A(.132f,-.319f,.231f),A(.15f,-.446f,.356f),
            .034f,.033f,Z,-1,6,6,Pearl);
        for(int j=0;j<(l.chief?3:2);j++)
        {
            float shift=.077f*j;
            V a=A(.009f,.057f-shift,.034f),b=A(.657f*w,.391f-shift,-.027f),
                to=A(w*.981f+.023f*j,.031f-.104f*j,-.081f);
            g.Arch(l.trim,a+Y*.017f,b+Y*.09f,to,.019f,.012f,5,5);
            g.Vane(l.paint,a,b,to,w*.526f,.083f,P(s,1,0),j==1?-1:l.design,7,6,l.trim);
        }
        if(k==3)TideRelic(g,s);
        if(k==4)PressJaw(g,s);
        if(l.chief)RankWeapon(g,k,s);
        if(k==2||k==7)
        {
            if(l.chief&&k==2&&s>0)MinerPick(g);
            else if(l.chief&&s<0)
            {
                if(k==2)QuarryShield(g);else EchoShield(g);
            }
            else if(s<0)
            {
                var p=P(-.221f,-.412f,.383f);
                g.Egg(l.paint,p,P(.413f,.573f,.106f),16,8);
                g.Hoop(l.trim,p+Z*.027f,Z,.402f,.03f,22,5,1.377f);
                g.Hoop(Bronze,p+Z*.087f,Z,.283f,.029f,18);
                for(int j=-1;j<=1;j+=2)
                {
                    g.Arch(l.trim,p+P(j*.029f,-.543f,.03f),p+P(j*.149f,-.331f,.124f),p+P(j*.216f,-.192f,.106f),.023f,.012f,5,5);
                    g.Arch(l.trim,p+P(j*.029f,.543f,.03f),p+P(j*.149f,.331f,.124f),p+P(j*.216f,.192f,.106f),.023f,.012f,5,5);
                }
                g.Coin(k==7?Ink:Bronze,p+Z*.108f,Z,.191f,.044f,8);
                g.Leaf(l.hot,Pearl,p-Y*.206f+Z*.146f,p+Y*.213f+Z*.146f,.122f,.056f,Z);
                for(int n=0;n<6;n++)
                {
                    var v=Clock(n*60);
                    g.Bead(l.trim,p+P(.396f*v.x,.548f*v.y,.042f),.043f,6);
                }
            }
            else
            {
                V end=P(.171f,.288f,.314f),pommel=P(.16f,-.965f,.216f);
                g.Rod(k==7?Ink:Bronze,pommel,end,.057f,.064f,9);
                g.Bead(l.trim,pommel,.076f,6);
                if(k==2)
                {
                    g.Spike(Steel,Glass,.147f,8,Z,.721f,P(-.143f,.267f,.272f),
                        P(.213f,.263f,.311f),P(.533f,.181f,.302f),P(.782f,-.083f,.302f));
                    g.Coin(Gold,end-Z*.007f,Z,.124f,.108f,10);
                    g.Coin(Bronze,end+Z*.092f,Z,.066f,.039f,7);
                }
                else Sabre(g,P(.162f,.011f,.295f),P(.726f,.997f,.455f),.108f,Pearl,.018f);
            }
        }
        else if(k==3||k==6)
        {
            if(s>0)
            {
                V low=P(.156f,-1.171f,.158f),baseP=P(.252f,.716f,.453f),tip=P(.304f,1.477f,.619f);
                g.Rod(k==3?Jade:Steel,low,baseP,.054f,.046f,9);
                g.Coin(l.trim,baseP,tip-baseP,.131f,.058f,12);
                g.Vane(Silver,baseP,L(baseP,tip,.396f)+X*.046f,tip,.129f,.078f,Z,k==6?5:-1,9,8,l.trim);
                for(int j=-1;j<=1;j+=2)
                {
                    V flare=P(.269f+.144f*j,1.155f,.538f);
                    g.Spike(l.trim,l.hot,.076f,6,Z,.844f,P(.258f,.564f,.392f),P(.267f+.223f*j,.86f,.459f),flare);
                    g.Leaf(l.hot,Pearl,flare-Y*.177f,flare+Y*.065f,.029f,.037f,Z);
                }
            }
            else
            {
                var p=P(-.188f,-.409f,.433f);
                g.Hoop(l.trim,p,Z,.317f,.038f,20);
                g.Hoop(l.hot,p,P(.591f,.635f,1),.263f,.016f,16,5);
                g.Leaf(l.hot,Pearl,p-Y*.218f,p+Y*.217f,.141f,.106f,Z,.111f,8,8);
            }
        }
        else if(k==4)
        {
            if(s>0)
            {
                V a=P(.418f,.319f,.357f),b=P(.971f,-.012f,.389f),dir=(b-a).normalized;
                g.Rod(Bronze,P(.066f,-.763f,.181f),P(.662f,.208f,.397f),.069f,.063f,9);
                g.Rod(Slate,a,b,.275f,.267f,12);
                g.Hoop(Copper,L(a,b,.12f),dir,.276f,.038f,16,5);
                g.Hoop(Gold,L(a,b,.754f),dir,.272f,.032f,16,5);
                g.Coin(Spark,b,dir,.274f,.031f,12);
            }
            else
            {
                g.Egg(Bronze,P(-.17f,-.536f,.336f),P(.233f,.232f,.23f),12,6);
                for(int i=-1;i<=1;i++)
                    g.Spike(Steel,Gold,.087f,6,Z,1,P(-.17f+.133f*i,-.51f,.456f),
                        P(-.17f+.153f*i,-.631f,.591f),P(-.17f+.114f*i,-.806f,.51f));
            }
        }
        else
        {
            V guard=A(.296f,-.298f,.289f),pommel=A(.042f,-.669f,.193f);
            g.Rod(Bark,pommel,guard,.043f);
            Sabre(g,guard,A(1.144f,.432f,.531f),.079f,l.hot,(l.chief?.235f:.089f)*s);
            g.Vane(Violet,A(.037f,.03f,-.017f),A(.493f,-.446f,-.088f),
                A(.448f,-.769f,-.354f),.129f,.05f,Z,2,8,6,Lilac);
        }
    }
}
