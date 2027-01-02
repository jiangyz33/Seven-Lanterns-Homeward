using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal static partial class LanternSculpt
{
    // The spiral is a solid, widening whorl on a leather bed. The ridges
    // span a section of the shell so they cast shadows from oblique views.
    static void Conch(Chisel g)
    {
        V hub=P(0,.162f,-.64f);
        V Rim(float t)
        {
            float a=2*PI*(1.593f*t-.198f);
            float r=.069f+.492f*t*t;
            return hub+P(Sin(a)*r,Cos(a)*r,-.112f+.139f*t);
        }
        g.Egg(Fir,hub+P(0,-.063f,.223f),P(.56f,.565f,.209f),16,8);
        g.Sweep(Teal,12,48,Rim,t=>.047f+.243f*t*t,-Z,1.09f,
            t=>Mix(Sea,Jade,t*.79f),false,true,true,
            (t,a)=>1+.064f*Cos(2*PI*19*t)*(.47f+.53f*t));
        for(int i=5;i<=19;i++)
        {
            float t=i/19f;
            var n=(Rim(t+.004f)-Rim(t-.004f)).normalized;
            g.Hoop(i%3==1?Champ:0xbce4c8,Rim(t),n,.052f+.256f*t*t,
                i==19?.03f:.017f,12,4,1.045f);
        }
        V lip=Rim(1);
        var mouth=(lip-Rim(.993f)).normalized;
        g.Coin(Fir,lip+mouth*.024f,mouth,.267f,.014f,12);
        g.Hoop(Sea,lip+mouth*.035f,mouth,.214f,.017f,12,4);
        g.Bead(Cream,lip+mouth*.038f,.118f,10);
        for(int s=-1;s<=1;s+=2)
        {
            V A(float x,float y,float z)=>P(x*s,y,z);
            V at=A(.387f,.315f,-.347f);
            for(int i=0;i<3;i++)
            {
                V tip=A(.884f-.081f*i,.776f-.148f*i,-.64f-.085f*i);
                g.Vane(i==1?Fir:Jade,at,A(.756f,.288f,-.503f),tip,.119f,.062f,Z,
                    i==2?0:-1,8,6,Sea,.093f*s,.11f,31*s);
                g.Arch(Sea,at,A(.783f,.328f-.021f*i,-.419f),tip,.027f,.007f,5,6);
            }
        }
    }
    // Helm fins fold around a pearl, keeping the eyes and breathing port open.
    static void Gill(Chisel g)
    {
        for(int s=-1;s<=1;s+=2)
        {
            V A(float x,float y,float z)=>P(x*s,y,z);
            V root=A(.378f,.144f,.106f);
            for(int j=0;j<3;j++)
            {
                var tip=A(.741f+.115f*j,.743f-.267f*j,-.287f+.039f*j);
                V bend=A(.573f+.089f*j,.182f-.181f*j,.072f);
                g.Vane(Teal,root,bend,tip,.137f,.054f,Z,-1,10,8,j==1?0x319e95:Sea,-.12f*s,.088f,9*s);
                g.Arch(j==0?Champ:Shell,root+Z*.026f,bend+Z*.096f,tip,.022f,.006f,5,7);
            }
            g.Egg(Sea,root+Z*.021f,P(.093f,.13f,.09f),9,6);
            g.Bead(Frost,root+Z*.083f,.061f,8);
            g.Arch(Gold,A(.043f,.197f,.513f),A(.225f,.244f,.486f),
                A(.265f,.378f,.079f),.019f,.012f,5,5);
        }
    }
    static void TideRelic(Chisel g,float side)
    {
        if(side>0)
        {
            var neck=P(.252f,.716f,.453f);
            var stem=(neck-P(.156f,-1.171f,.158f)).normalized;
            g.Hoop(Gold,neck-stem*.113f,stem,.083f,.018f,10,4);
            for(int s=-1;s<=1;s+=2)
            {
                V a=neck-stem*.214f,b=P(.286f+s*.403f,.951f,.47f),tip=P(.297f+s*.335f,1.297f,.59f);
                g.Vane(Jade,a,b,tip,.103f,.054f,Z,-1,9,6,Sea);
                g.Arch(Frost,a+Z*.046f,b+Z*.063f,tip,.012f,.006f,5,6);
            }
        }
        else
        {
            // A little sluice wheel around the droplet.
            var ring=P(-.188f,-.409f,.433f);
            g.Hoop(0x206e78,ring-Z*.024f,Z,.458f,.021f,21,5);
            for(int i=0;i<7;i++)
            {
                var a=Clock(51.42857f*i);
                var b=Clock(51.42857f*i+24);
                g.Vane(0x106776,ring+a*.287f,ring+a*.62f-Z*.039f,ring+b*.497f-Z*.028f,.082f,.042f,Z,
                    -1,8,6,0xb2eded,-.18f);
                g.Arch(Champ,ring+a*.326f,ring+a*.559f+Z*.055f,ring+b*.497f-Z*.028f,.011f,.005f,4,5);
                g.Bead(Champ,ring+a*.334f+Z*.028f,.034f,6);
            }
        }
    }
    // The foreman rests his weight on two broad, flat striking dies.
    // Rings and stops bolt onto the leg instead of following the skirt.
    static void PressLeg(Chisel g,Livery l,float sign,V hip)
    {
        V A(float x,float y,float z)=>P(sign*x,y,z);
        var basePlate=A(.479f,-l.ground,.087f);
        var knee=basePlate+A(-.047f,.668f,.036f);
        var ankle=basePlate+Y*.15f;
        g.Sweep(Slate,8,6,t=>Mid(hip,knee-Y*.047f-Z*.061f,ankle,t),
            t=>.172f-.073f*t+.016f*Sin(t*4*PI));
        g.Turn(Coal,basePlate,10,P(0,sign*9),P(0,.002f),P(.228f,.002f,.295f),
            P(.239f,.063f,.312f),P(.236f,.099f,.309f),P(.211f,.176f,.28f),
            P(.163f,.21f,.177f),P(0,.221f));
        g.Turn(Bronze,basePlate+A(.012f,0,.171f),6,P(0,sign*9),
            P(0,.087f),P(.227f,.102f,.184f),P(.235f,.157f,.189f),
            P(.21f,.207f,.148f),P(.083f,.228f,.108f),P(0,.229f));
        g.Vane(Rust,knee+P(0,-.036f,.057f),basePlate+P(0,.404f,.325f),ankle+P(0,.052f,.207f),
            .204f,.067f,Z,1,7,6,Copper);
        var axis=(knee-ankle).normalized;
        g.Rod(Steel,knee,ankle,.155f,.195f,9);
        g.Hoop(Bronze,L(knee,ankle,.39f),axis,.205f,.047f,12,5);
        g.Hoop(Copper,L(knee,ankle,.82f),axis,.209f,.033f,12,5);
        g.Turn(Slate,knee,10,O,P(0,-.171f),P(.194f,-.131f,.181f),
            P(.215f,-.069f,.195f),P(.213f,.076f,.192f),P(.186f,.141f,.163f),P(0,.169f));
        g.Coin(Bronze,knee+Z*.164f,Z,.147f,.059f,9);
        g.Bead(Slate,knee+Z*.224f,.082f,6);
    }
    static void Boiler(Chisel g)
    {
        // One tank perched above the belt. The rear gauge has a red end
        // stop and a raised brass needle. Twin pipes join the two stacks.
        var tank=P(0,.058f,-.562f);
        g.Turn(Slate,tank,18,O,P(0,-.612f),P(.33f,-.539f,.236f),P(.414f,-.432f,.29f),
            P(.433f,.409f,.304f),P(.35f,.556f,.24f),P(.132f,.643f,.122f),P(0,.658f));
        for(int i=-1;i<=1;i+=2)
            g.Hoop(Copper,tank+Y*(i*.381f),Y,.444f,.043f,16,5,.711f);
        var meter=tank-Y*.036f-Z*.305f;
        g.Coin(Copper,meter,Z,.273f,.082f,16);
        g.Coin(Cream,meter-Z*.088f,Z,.213f,.01f,16);
        g.Hoop(Gold,meter-Z*.1f,Z,.229f,.024f,18,5);
        for(int i=-4;i<=4;i++)
            g.Rod(i<-2?Scarlet:Ink,meter+Clock(26*i,.139f,-.1f),
                meter+Clock(26*i,.189f,-.1f),.011f,.014f,4);
        g.Rod(Scarlet,meter-Z*.117f,meter+Clock(-74,.183f,-.117f),.026f,.011f,5);
        g.Bead(Bronze,meter-Z*.112f,.038f,7);
        for(int sign=-1;sign<=1;sign+=2)
        {
            V A(float x,float y,float z)=>P(sign*x,y,z);
            V cap=A(.828f,sign<0?1.301f:.978f,-.518f);
            V tube=A(.375f,-.083f,-.53f);
            g.Cord(Bronze,.135f,8,tube,A(.599f,-.076f,-.574f),
                A(.827f,.173f,-.531f),cap-Y*.271f);
            g.Turn(Slate,cap,12,O,P(0,-.589f),P(.168f,-.508f,.168f),P(.199f,-.452f,.199f),
                P(.146f,-.247f,.146f),P(.238f,-.074f,.238f),P(.232f,.01f,.232f),
                P(.139f,.017f,.139f),P(.104f,-.124f,.104f),P(0,-.126f));
            g.Hoop(Gold,cap-Y*.033f,Y,.232f,.036f,14,5);
            g.Hoop(Copper,cap-Y*.24f,Y,.158f,.027f,12,4);
            for(int j=-1;j<=1;j+=2)
                g.Vane(Fire,cap-Y*.074f,cap+P(.169f*j,.12f,.023f),cap+
                    P(.066f*j,j==sign?.395f:.251f,-.122f),.092f,.068f,Z,-1,8,6,Spark);
            g.Arch(Copper,tank+A(.166f,.23f,-.13f),A(.611f,.399f,-.79f),
                cap-Y*.229f,.048f,.039f,6);
        }
    }
    static void SmithVisor(Chisel g)
    {
        // A riveted cheek plate either side of a hot open grate.
        for(int s=-1;s<=1;s+=2)
        {
            V A(float x,float y,float z)=>P(x*s,y,z);
            V hub=A(.391f,.037f,-.077f);
            g.Coin(Slate,hub,X,.172f,.082f,10);
            g.Coin(Gold,hub+A(.079f,0,0),X,.104f,.035f,8);
            g.Coin(Coal,hub+A(.11f,0,0),X,.061f,.03f,6);
            var edge=A(.141f,-.278f,.341f);
            g.Vane(Rust,hub+A(.012f,.01f,.09f),A(.379f,-.143f,.39f),edge,.113f,.039f,Z,1,8,6,Bronze);
            g.Arch(Gold,hub+Z*.092f,A(.356f,-.242f,.378f),edge,.022f,.032f,6);
            g.Vane(Copper,A(.123f,.222f,.489f),A(.342f,.205f,.344f),A(.483f,.496f,.169f),
                .13f,.066f,Z,-1,7,7,Gold);
        }
        g.Hoop(Bronze,Y*.389f,Y,.219f,.026f,16,5);
        g.Coin(Bronze,Y*.465f,Y,.124f,.049f,8);
    }
    static void PressJaw(Chisel g,float side)
    {
        if(side>0)
        {
            V a=P(.418f,.319f,.357f),b=P(.971f,-.012f,.389f);
            V normal=(b-a).normalized,u=V.Cross(normal,Z).normalized,v=V.Cross(u,normal);
            for(int i=0;i<8;i++)
            {
                V r=u*Sin(PI*i*.25f)+v*Cos(PI*i*.25f);
                g.Rod(i%2==0?Bronze:Steel,a+r*.263f,b+r*.268f,.058f,.046f,6);
                g.Bead(Champ,b+normal*.011f+r*.251f,.033f,6);
            }
            g.Hoop(Bronze,b+normal*.014f,normal,.258f,.041f,16,5);
            g.Hoop(Fire,b+normal*.039f,normal,.187f,.017f,12,5);
            g.Coin(Bark,b+normal*.038f,normal,.119f,.012f,6);
            g.Coin(Spark,b+normal*.06f,normal,.067f,.016f,6);
        }
        else
        {
            // Two ceramic insulators with dark seams behind the claw.
            V anchor=P(-.277f,-.226f,.161f);
            for(int i=-1;i<=1;i+=2)
            {
                var at=anchor+Z*(.092f*i);
                var v=P(.21f,-1,.15f).normalized;
                g.Rod(Coal,at-v*.228f,at+v*.201f,.074f,.068f,8);
                for(int k=0;k<4;k++)
                    g.Hoop(k==0?Copper:Ochre,at+v*(.066f*k-.13f),v,.084f,.017f,9,4);
            }
        }
    }
    // The forks belong to the two original animated electrodes. Leave clear
    // negative space around the light, which still has its own hit indicator.
    static void CoilVaning(Chisel g,float s,bool ash)
    {
        V A(float x,float y,float z)=>P(x*s,y,z);
        if(ash)
        {
            // Three tattered leaves from the empty lamp. Their split ends
            // fan down and back, in contrast with the tower's upright prongs.
            g.Arch(Bronze,O,A(.378f,.392f,-.137f),A(.561f,.196f,-.181f),.035f,.017f,6);
            for(int i=0;i<3;i++)
            {
                V a=A(.097f+i*.051f,.105f+.083f*i,.004f);
                V b=A(.582f+i*.071f,.052f+.239f*i,-.164f);
                V c=A(.433f+.153f*i,-.426f+.172f*i,-.381f-.048f*i);
                g.Vane(i==2?Rust:Slate,a,b,c,.117f+.012f*i,.053f,Z,3,
                    10,8,Champ,.1f*s,.27f,35*s);
                g.Arch(Copper,a+Z*.012f,b+Z*.07f,c,.022f,.009f,5,8);
                g.Arch(Pearl,L(c,b,.126f),c+A(.074f,-.09f,.053f),c-Y*.109f,.018f,.001f,5,4);
            }
            g.Spike(Shell,Champ,.084f,7,Z,.771f,O,A(.36f,.176f,.121f),A(.51f,.437f,-.018f));
            g.Bead(Pearl,A(.499f,.423f,-.017f),.038f,7);
        }
        else
        {
            V baseP=A(.091f,.056f,.031f),wrist=A(.283f,.295f,-.063f);
            V tip=A(.374f,.787f,-.186f);
            g.Arch(Dusk,O,A(.21f,.04f,.013f),wrist,.125f,.074f,9,8);
            for(int k=0;k<3;k++)
            {
                V mid=L(baseP,wrist,.22f*k);
                g.Hoop(k==1?Silver:Steel,mid,wrist-baseP,.126f-.012f*k,.024f,10,4);
            }
            for(int j=0;j<3;j++)
            {
                V a=L(O,wrist,.37f+.201f*j);
                V b=A(.308f+.109f*j,.364f-.11f*j,-.163f);
                V p=tip+A(.102f*j,-.212f*j,-.014f*j);
                g.Vane(Blue,a,b,p,.098f,.062f,Z,5,9,6,Silver,.06f*s,0,18*s);
                g.Arch(Opal,a,b+Z*.097f,p,.02f,.006f,5,7);
            }
            g.Hoop(Silver,wrist,P(.21f,1,-.174f),.107f,.015f,10,4);
            // Backwards spur and a smaller tine visible through the split.
            g.Spike(Silver,Snow,.061f,6,Z,.824f,wrist,A(.249f,.45f,-.08f),A(.185f,.589f,-.072f));
            g.Leaf(Opal,Pearl,A(.233f,.371f,-.078f),A(.189f,.576f,-.072f),.03f,.035f,Z);
        }
    }
    static void CoilArmature(Chisel g,bool ash)
    {
        if(ash)
        {
            g.Turn(0x702c2d,O,12,O,P(0,-.404f),P(.109f,-.386f,.109f),
                P(.211f,-.312f,.211f),P(.186f,-.257f,.186f),P(0,-.248f));
            g.Hoop(Gold,-Y*.342f,Y,.172f,.018f,14,4);
            for(int i=-1;i<=1;i+=2)
            {
                var hook=P(.173f*i,-.298f,-.094f);
                g.Arch(Bronze,hook,P(.356f*i,-.501f,-.19f),
                    P(.244f*i,-.709f,-.275f),.021f,.012f,5,7);
                g.Vane(Rust,hook,P(.291f*i,-.555f,-.096f),P(.108f*i,-.861f,-.319f),
                    .069f,.035f,Z,3,9,6,Gold,.18f*i,.18f,-24*i);
            }
            var seal=P(0,-.015f,-.377f);
            g.Coin(Bronze,seal,Z,.229f,.051f,12);
            g.Hoop(Gold,seal-Z*.049f,Z,.175f,.021f,14,4);
            for(int j=0;j<6;j++)
                g.Leaf(Shell,Gold,seal+Clock(60*j,.042f,-.079f),seal+Clock(60*j+23,.159f,-.064f),
                    .038f,.025f,-Z,.026f,6);
        }
        else
        {
            // Rear ceramic bobbin. Two opposed bands make a helical cage.
            var plug=P(0,0,-.404f);
            g.Coin(Steel,plug,Z,.192f,.109f,12);
            g.Hoop(Silver,plug-Z*.08f,Z,.193f,.019f,15,5);
            g.Bead(Blue,plug-Z*.089f,.124f,8);
            for(int i=-1;i<=1;i+=2)
            {
                var axis=P(.141f*i,.94f,.566f*i);
                g.Hoop(0x788eb3,O,axis,.468f,.021f,24,5,.813f);
                var a=P(.197f*i,-.216f,-.23f);
                g.Vane(Blue,a,P(.357f*i,-.511f,-.096f),P(.137f*i,-.689f,-.235f),
                    .111f,.063f,Z,5,9,6,Silver);
                g.Bead(Snow,P(.197f*i,-.129f,-.367f),.036f,6);
            }
        }
    }
    static void Wick(Chisel g)
    {
        // A low temple roof and a fork of pale flame, seen above the halo.
        V deck=Y*.236f-Z*.065f;
        g.Turn(Rust,deck,8,O,P(0,-.112f),P(.443f,-.096f,.407f),
            P(.427f,-.049f,.399f),P(.341f,-.043f,.32f),
            P(.128f,.074f,.121f),P(.079f,.133f,.076f),P(0,.166f));
        for(int i=0;i<8;i++)
        {
            V v=Rad(45*i);
            g.Arch(Gold,deck+Y*.093f,deck+v*.209f-Y*.089f,deck+v*.447f-Y*.047f,.017f,.012f,5,5);
            g.Bead(Shell,deck+v*.441f-Y*.046f,.026f,6);
        }
        g.Spike(Shell,Snow,.102f,9,Z,.711f,deck+Y*.1f,deck+P(.102f,.263f),
            deck+P(-.03f,.397f),deck+P(.103f,.531f));
    }
    static void Recoil(Chisel g,float side)
    {
        // Strapped copper pressure cylinders each carry their own return
        // spring and rear hose, moving together with the existing mounts.
        V cap=P(.103f*side,.533f);
        V axis=(cap+Y*.426f).normalized;
        V a=P(.175f*side,-.229f,-.007f);
        V b=a+axis*.502f;
        g.Rod(Rust,a,b,.101f,.087f,9);
        g.Coin(Copper,b,axis,.109f,.036f,8);
        g.Hoop(Gold,a,axis,.104f,.021f,10,5);
        g.Sweep(0x9ca5af,5,36,t=>L(a,b,t)+Rad(1455*t,.106f),t=>.016f);
        g.Cord(Ink,.046f,6,b,b-Z*.314f,a-P(.174f*side,.026f,.378f),
            a-P(.312f*side,.114f,.194f));
    }
    static void Iris(Chisel g)
    {
        // Eight overlapping vanes expose the molten centre.
        for(int i=0;i<8;i++)
        {
            V r=Clock(45*i),v=Clock(45*i+32);
            g.Vane(Bronze,r*.301f+Z*.386f,r*.252f+Z*.467f,
                v*.17f+Z*.349f,.078f,.031f,Z,-1,7,6,Gold);
            g.Arch(Steel,r*.337f+Z*.398f,r*.479f+Z*.084f,
                r*.392f-Z*.218f,.019f,.031f,6,6);
        }
        g.Hoop(Copper,Z*.047f,Z,.401f,.026f,24,5);
        // A raised breech with a grilled air inlet. Keep its bearing
        // separate from the floating targeting ring behind the cannon.
        V vent=P(0,.086f,-.339f);
        g.Coin(Bronze,vent,Z,.285f,.07f,16);
        g.Coin(Coal,vent-Z*.062f,Z,.224f,.035f,14);
        g.Hoop(Gold,vent-Z*.09f,Z,.234f,.023f,18,5);
        for(int i=-2;i<=2;i++)
        {
            float h=.21f-.019f*i*i;
            g.Rod(i==0?Gold:Steel,vent+P(-h,i*.071f,-.105f),
                vent+P(h,i*.071f,-.105f),.021f,.021f,6);
        }
        for(int n=0;n<6;n++)g.Bead(Copper,vent+Clock(60*n,.238f,-.103f),.027f,6);
        var pin=Y*.408f;
        g.Coin(Slate,pin,Y,.157f,.029f,10);
        g.Hoop(Gold,pin+Y*.098f,Z,.092f,.018f,14,5);
        g.Rod(Coal,pin,pin+Y*.087f,.018f,.009f,6);
    }
}
