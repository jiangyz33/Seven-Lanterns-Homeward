using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal static partial class LanternSculpt
{
    // These four patrols share their rig with a common soldier. Keep each
    // silhouette readable from the front, then let it tell a different
    // story at the sides and at the back. The fit follows the existing
    // head, shoulder and coat pivots, including the recovery animation.
    static void RankCrest(Chisel g,int k)
    {
        if(k==2)
        {
            // A miner's caged storm lantern, with the black cap shadowed
            // by its raised brass handle. It turns with the headlamp.
            V lamp=Y*.661f-Z*.048f;
            g.Turn(Bronze,lamp,12,O,P(0,-.231f),P(.162f,-.221f,.162f),
                P(.196f,-.154f,.196f),P(.154f,-.127f,.154f),P(0,-.118f));
            g.Egg(Spark,lamp,P(.142f,.17f,.142f),12,7);
            g.Hoop(Champ,lamp-Y*.11f,Y,.159f,.018f,12,5);
            for(int i=0;i<6;i++)
            {
                var r=Rad(60*i+30);
                g.Arch(Bronze,lamp-Y*.15f+r*.144f,lamp+r*.217f,lamp+Y*.169f+r*.116f,.018f,.016f,5,4);
            }
            g.Turn(Gold,lamp,12,O,P(0,.137f),P(.182f,.151f,.182f),
                P(.169f,.178f,.169f),P(.076f,.225f,.076f),P(.048f,.251f,.048f),P(0,.261f));
            g.Hoop(Bronze,lamp+Y*.292f,Z,.083f,.017f,12,5);
            for(int s=-1;s<=1;s+=2)
            {
                g.Arch(Gold,P(s*.397f,.123f,0),P(s*.522f,.419f,-.031f),P(s*.132f,.493f,-.055f),
                    .051f,.048f,7,6);
                g.Coin(Bronze,P(s*.421f,.117f,.006f),X*s,.144f,.064f,10);
                g.Coin(Champ,P(s*.484f,.117f,.006f),X*s,.066f,.021f,7);
            }
        }
        else if(k==5)
        {
            // A headdress in the shape of a partially opened folding fan.
            // Temple pendants frame the lacquered face, leaving both eyes clear.
            V spring=P(0,.239f,-.187f);
            for(int i=-4;i<=4;i++)
            {
                float a=14.8f*i;
                V r=Clock(a);
                float len=.671f-.043f*Abs(i)+(i%2==0?.036f:0);
                V axis=spring+r*len-Z*.107f;
                g.Vane(Violet,spring,r*(len*.85f)+spring-Z*.037f,axis,
                    .174f,.049f,Z,i%2==0?2:-1,8,6,i%2==0?Lilac:0xf1b8eb);
                g.Rod(Champ,spring+r*.16f+Z*.043f,axis+Z*.026f,.011f,.014f,5);
                if(i%2==0)g.Bead(Blush,axis+Z*.023f,.036f,6);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V p=P(s*.441f,.16f,.098f), end=P(s*.492f,-.292f,.14f);
                g.Coin(Gold,p,Z,.103f,.048f,8);
                g.Bead(Blush,p+Z*.054f,.054f,6);
                g.Arch(Champ,p,p+P(s*.085f,-.189f,.023f),end,.015f,.009f,5,6);
                g.Leaf(Violet,Blush,end+Y*.073f,end-Y*.107f,.041f,.047f,Z);
            }
            g.Coin(Violet,P(0,.067f,-.349f),-Z,.22f,.054f,10);
            g.Hoop(Champ,P(0,.068f,-.408f),Z,.171f,.019f,12,5);
            g.Egg(0xe8c0eb,P(0,.069f,-.428f),P(.084f,.106f,.037f),8,5);
            g.Vane(Gold,P(0,.199f,.333f),P(0,.458f,.309f),P(0,.673f,.023f),.147f,.062f,Z,-1,9,8,Champ);
            g.Leaf(Blush,Sun,P(0,.288f,.392f),P(0,.553f,.22f),.074f,.044f,Z,.079f);
        }
        else if(k==6)
        {
            // Swept crest with an open notch between the two outer plumes.
            V root=P(0,.36f,-.035f);
            g.Coin(Silver,root,Y,.199f,.065f,10);
            g.Vane(Blue,P(0,.435f),P(0,.158f,-.562f),P(0,-.27f,-.272f),.122f,.072f,-Z,5,9,8,Steel);
            g.Arch(Silver,P(0,.409f,-.156f),P(0,.147f,-.601f),P(0,-.269f,-.332f),.036f,.017f,6,8);
            for(int i=-2;i<=2;i++)
            {
                V p=root+X*(.065f*i);
                V bend=P(i*.122f,1.232f-.107f*Abs(i),-.203f);
                V end=P(i*.213f,.739f-.189f*Abs(i),-1.073f+.137f*Abs(i));
                g.Vane(Blue,p,bend,end,.125f,.081f,P(i*.41f,.426f,1),5,10,8,Silver,.177f*i,.16f,22*i);
            }
            g.Arch(Opal,root+Z*.043f,P(0,1.36f,-.141f),P(0,.751f,-1.055f),.037f,.006f,6,10);
            for(int s=-1;s<=1;s+=2)
            {
                V p=P(s*.239f,.137f,.242f);
                g.Vane(Steel,p,P(s*.549f,.241f,.205f),P(s*.764f,.704f,-.148f),.127f,.062f,Z,-1,8,8,Silver);
                g.Arch(Opal,p+Z*.045f,P(s*.531f,.248f,.29f),P(s*.764f,.704f,-.148f),.022f,.005f,5,8);
            }
        }
    }
    static void KeeperHat(Chisel g)
    {
        // Several lost panels let the light through the bamboo ribs.
        // The front rim is low but leaves an opening across the face.
        const int n=24;
        V rim=P(0,.227f,-.036f);
        V Point(float a,float t)
        {
            V v=Rad(a);
            float lift=.414f*(1-t)+.071f*(1-Cos(t*PI));
            return rim+v*(.073f+.751f*t)+Y*(lift-.107f*t+.078f*v.x*t+.036f*t*Cos(7*a*Deg2Rad));
        }
        g.Coin(Slate,rim+Y*.391f,Y,.153f,.084f,12);
        g.Hoop(Champ,rim+Y*.454f,Y,.131f,.022f,14,5);
        g.Leaf(Sun,Pearl,rim+Y*.432f,rim+Y*.711f,.052f,.052f,Z);
        for(int i=0;i<n;i++)
        {
            float a=360f*i/n;
            bool split=i==3||i==4||i==10||i==15||i==18||i==19;
            float reach=split?.496f+.116f*Cos(13*i):1f;
            float tail=split?.81f+.092f*Sin(9*i):1;
            g.Arch(i%4==0?Champ:Bronze,Point(a,.04f),Point(a,.36f)-Y*.079f,Point(a,tail),.018f,.012f,5,5);
            for(int j=0;j<4;j++)
            {
                float lo=reach*j*.25f;
                float hi=reach*(j+1)*.25f;
                V p=Point(a,lo),q=Point(a,hi),r=Point(a+15,hi),v=Point(a+15,lo);
                int col=j==3?0x785447:((i+j)%3==0?0x3b3938:0x2a2e38);
                int A=g.Put(col,p),B=g.Put(col,q),C=g.Put(col,r),D=g.Put(col,v);
                g.Quad(col,A,B,C,D);
                A=g.Put(Coal,p-Y*.024f);B=g.Put(Coal,q-Y*.024f);C=g.Put(Coal,r-Y*.024f);D=g.Put(Coal,v-Y*.024f);
                g.Quad(Coal,D,C,B,A);
                void Edge(V x,V y)
                {
                    var offset=-Y*.024f;
                    g.Quad(Bronze,g.Put(Bronze,x),g.Put(Bronze,x+offset),
                        g.Put(Bronze,y+offset),g.Put(Bronze,y));
                }
                if(j==3)
                {
                    Edge(q,r);
                    g.Rod(split?Shell:Champ,q,r,.017f,.017f,5);
                }
                if(split||i==5||i==11||i==16||i==20)Edge(p,q);
                if(split||i==2||i==9||i==14||i==17)Edge(r,v);
            }
        }
        for(int i=-2;i<=2;i++)
        {
            var back=Rad(180+i*28);
            var top=back*.281f+Y*.274f;
            var low=back*.356f-Y*(.357f+.069f*Cos(i*3));
            g.Vane(Slate,top,back*.526f,low,.146f,.053f,back,-1,8,6,Coal);
            g.Arch(Shell,top,back*.621f,low,.019f,.009f,5,6);
        }
        var hanging=Point(-56,1)-Y*.014f;
        g.Rod(Gold,hanging,hanging-Y*.282f,.011f);
        g.Leaf(Sun,Pearl,hanging-Y*.23f,hanging-Y*.461f,.058f,.056f,Z);
        g.Hoop(Copper,hanging-Y*.346f,Z,.106f,.017f,12,5,1.04f);
    }
    // Each crystal shares a mineral seam with a bright pyramidal cap.
    // Use hard normals along crystal faces and a dark vein at the foot.
    static void Crystal(Chisel g,V a,V b,float r,int seed)
    {
        V dir=(b-a).normalized;
        V side=Axis(dir,Z),outward=V.Cross(side,dir);
        int tone=seed%2==0?0x167778:0x255567;
        V point(int i,int j)
        {
            int k=(i+6)%6;
            float angle=(k*60+seed*19)*Deg2Rad;
            float height=j==3?1:j==2?.745f+.083f*Cos(2*angle):j==1?.254f:.006f;
            float width=j==3?0:j==2?(.897f+.083f*Cos(3*angle+seed)):j==1?1:.693f;
            return L(a,b,height)+(side*Sin(angle)+outward*Cos(angle))*width*r;
        }
        for(int i=0;i<6;i++)
        {
            int hue=Tone(tone,.74f+.35f*(1+Cos(2.12f*i+seed)));
            int sheen=Mix(0x7fdabc,0xc6fff0,.51f+.44f*Cos(i*3+seed));
            var u=point(i,0);
            var v=point(i+1,0);
            int face(int c,V p)=>g.Put(c,p);
            g.Tri(tone,face(tone,a),face(tone,v),face(tone,u));
            for(int j=0;j<2;j++)
            {
                var x=point(i,1+j);
                var y=point(i+1,1+j);
                int from=Tone(hue,j==0?.367f:.741f);
                int to=j==0?hue:Mix(hue,sheen,.183f+.317f*(i%2));
                g.Quad(tone,face(from,u),face(from,v),face(to,y),face(to,x));
                u=x;v=y;
            }
            g.Tri(tone,face(Mix(hue,sheen,.232f),u),face(sheen,v),face(0xf1f7fa,b));
            if((i+seed)%3==0)
                g.Rod(0xa8f4df,L(point(i,1),u,.381f),u,.0025f,.0052f,4);
        }
    }
    static void QuarryPack(Chisel g)
    {
        V rack=P(0,.038f,-.541f);
        g.Turn(Bark,rack,14,O,P(0,-.465f),P(.362f,-.447f,.172f),P(.489f,.112f,.292f),
            P(.481f,.143f,.282f),P(.439f,.141f,.219f),P(.341f,-.24f,.141f),P(0,-.304f));
        for(int i=0;i<10;i++)
        {
            var d=Rad(i*36);
            var lo=rack+P(.365f*d.x,-.436f,.184f*d.z);
            var hi=rack+P(.488f*d.x,.11f,.297f*d.z);
            g.Rod(i%2==0?Copper:Rust,lo,hi,.032f,.042f,6);
            g.Bead(Champ,L(lo,hi,.867f)-Z*.035f,.025f,6);
        }
        for(int i=0;i<4;i++)
        {
            float t=i/3f;
            g.Hoop(i==3?Gold:Bronze,rack+Y*Lerp(-.432f,.128f,t),Y,.379f+.119f*t,i==3?.042f:.028f,16,5,.528f+.053f*t);
        }
        OreVein(g,rack);
        for(int i=-1;i<=2;i++)
        {
            float t=i*.5f;
            V a=rack+P(t*.25f,-.129f,.023f);
            V b=rack+P(t*(.66f+.107f*Cos(i)),.887f+.162f*Sin(i*4.63f)-.175f*t*t,-.115f-.173f*Cos(2*i));
            Crystal(g,a,b,.123f+.024f*Cos(1.73f*i),i+2);
        }
        for(int i=-1;i<=1;i++)
        {
            var a=rack+P(i*.173f,-.084f,-.061f);
            var b=rack+P(i*.392f,.467f+.073f*Cos(i*7+2),-.313f+.085f*i);
            Crystal(g,a,b,.098f,i+4);
        }
        g.Leaf(Gold,Champ,rack+P(0,-.324f,-.246f),rack+P(0,.043f,-.343f),.134f,.051f,-Z);
        g.Leaf(Jade,Glass,rack+P(0,-.227f,-.316f),rack+P(0,-.031f,-.372f),.064f,.039f,-Z);
    }
    static void RankMantle(Chisel g,int k)
    {
        // Only the torso owns these. Raised edges are on the coat's outer
        // side. All nose, lamp, grip and blade transforms stay put.
        if(k==2)QuarryPack(g);
        for(int s=-1;s<=1;s+=2)
        {
            V A(float x,float y,float z)=>P(s*x,y,z);
            if(k==2)
            {
                g.Cord(Copper,.032f,6,A(.371f,-.405f,-.504f),A(.432f,.108f,-.527f),A(.286f,.341f,-.167f));
            }
            if(k==5)
            {
                // Butterfly-wing lengths repeat the mirror gallery's screen dividers.
                for(int i=0;i<3;i++)
                {
                    V upper=A(.127f,.233f,-.197f);
                    V bend=A(1.437f-.364f*i,.328f-.145f*i,-.708f);
                    V end=A(.959f-.194f*i,-.652f-.242f*i,-.873f-i*.107f);
                    g.Vane(Dusk,upper,bend,end,.239f,.074f,-Z,i==1?-1:2,11,8,i==1?0xbd749b:Lilac,.08f*s,.12f,44*s);
                    g.Arch(0xdca271,upper,bend-Z*.147f,end,.024f,.009f,5,9);
                    g.Leaf(Champ,0xffbdcf,end+Y*.158f-Z*.076f,end,.047f,.031f,-Z);
                }
                V shoulder=A(.246f,.244f,-.246f);
                V endL=A(1.191f,1.126f,-.697f);
                g.Vane(Violet,shoulder,A(1.369f,.766f,-.572f),endL,.158f,.067f,Z,2,10,8,Lilac,.215f*s,.04f,50*s);
                g.Arch(Gold,A(.707f,.439f,-.486f),A(.867f,.427f,-.581f),A(.927f,.754f,-.487f),.04f,.035f,6,6);
                g.Arch(0xdca271,shoulder,A(1.39f,.77f,-.447f),endL,.032f,.009f,6,9);
                g.Coin(Gold,A(.927f,.754f,-.472f),Z,.146f,.031f,10);
                g.Coin(0xf8cff4,A(.927f,.754f,-.441f),Z,.108f,.027f,10);
            }
            if(k==6)
            {
                for(int i=0;i<4;i++)
                {
                    float d=.164f*i;
                    var baseP=A(.243f,.246f,-.234f);
                    var endP=A(1.15f+.224f*Sin(.95f*i),1.457f-d*2.29f,-.716f-.097f*i);
                    var bend=A(1.086f,.457f-d,-.449f);
                    g.Vane(Blue,baseP,bend,endP,.164f,.077f,Z,5,10,8,Silver,.203f*s,.19f,24*s);
                    g.Arch(Silver,baseP,bend+Z*.113f,endP,.027f,.012f,6,9);
                    g.Leaf(0xd4edff,Glass,Mid(baseP,bend,endP,.727f)+Z*.047f,endP,.056f,.028f,Z,.011f);
                }
            }
            if(k==7)
            {
                for(int i=0;i<3;i++)
                {
                    V start=A(.209f,.278f,-.196f);
                    V bend=A(.977f-.191f*i,-.065f,-.707f);
                    V end=A(.842f-.294f*i,-.878f-.161f*i+.127f*s,-.67f-.153f*i);
                    g.Vane(i==1?0x905746:Rust,start,bend,end,.216f,.072f,-Z,i==1?-1:3,10,8,Coal,.247f*s,.28f,27*s);
                    g.Arch(0xd2a068,start,bend-Z*.147f,end,.015f,.008f,5,7);
                }
                for(int i=0;i<2;i++)
                {
                    V p=A(.234f,.291f,-.235f);
                    V q=A(.727f,.423f-i*.186f,-.436f);
                    V r=A(1.49f-i*.22f,.754f-i*.455f+.287f*s,-.689f);
                    g.Vane(0x914038,p,q,r,.119f,.043f,Z,3,12,6,0x585867,.216f*s,.45f,-93*s);
                }
            }
        }
    }
    static void RankWeapon(Chisel g,int k,float s)
    {
        V A(float x,float y,float z)=>P(s*x,y,z);
        if(k==5)
        {
            var start=A(.303f,-.287f,.289f);
            var tip=A(1.144f,.432f,.531f);
            g.Vane(0xb072cd,start,A(1.038f,-.13f,.476f),tip,.097f,.042f,Z,2,10,8,0xffcdbf);
            g.Arch(Blush,start,A(1.056f,-.135f,.561f),tip,.014f,.008f,5,10);
            var mirror=A(.323f,-.224f,.344f);
            g.Coin(Violet,mirror,Z,.134f,.059f,12);
            g.Hoop(Champ,mirror+Z*.059f,Z,.115f,.017f,12,5);
            g.Coin(0xebe6ff,mirror+Z*.078f,Z,.081f,.021f,10);
        }
        if(k==6 && s>0)
        {
            V root=P(.237f,.636f,.43f);
            for(int sign=-1;sign<=1;sign+=2)
            {
                V p=root+X*(sign*.027f);
                V end=P(.288f+.241f*sign,1.354f,.578f);
                V mid=P(.266f+.51f*sign,.864f,.508f);
                g.Vane(Blue,p,mid,end,.096f,.058f,Z,5,9,8,Silver);
                g.Arch(Opal,p+Z*.027f,mid+Z*.076f,end,.021f,.007f,5,8);
            }
        }
        if(k==6 && s<0)
        {
            V p=P(-.188f,-.409f,.433f);
            for(int j=0;j<3;j++)
            {
                V u=Clock(j*120),v=Clock(j*120+90);
                g.Vane(0x566990,p+u*.264f-v*.104f,p+u*.372f+v*.033f,p+u*.394f+v*.217f,
                    .067f,.058f,Z,-1,7,8,Glass);
                g.Bead(Opal,p+u*.317f+Z*.034f,.031f,6);
            }
        }
        if(k==7 && s>0)
        {
            var start=P(.162f,.011f,.295f);
            g.Vane(Rust,start,P(.666f,.167f,.268f),P(.871f,.696f,.419f),.101f,.066f,Z,3,10,8,0xe2b577);
            g.Arch(Sun,start,P(.766f,.218f,.384f),P(.871f,.696f,.419f),.015f,.007f,5,10);
            g.Hoop(Champ,start,Z,.128f,.027f,14,5);
        }
    }
    static void MinerPick(Chisel g)
    {
        // Heavy counterweight inward, steel tooth outward. The golden
        // ferrules follow the tool shaft through the original fist.
        V grip=P(.154f,-.472f,.253f);
        V head=P(.659f,.654f,.349f);
        V axis=(head-grip).normalized;
        V end=grip-axis*.438f;
        g.Rod(Bark,end,head,.067f,.071f,9);
        g.Coin(Gold,end,axis,.097f,.056f,9);
        g.Coin(Bronze,grip-axis*.147f,axis,.079f,.043f,9);
        for(int i=0;i<3;i++)
        {
            V at=L(grip,head,.373f+.226f*i);
            g.Coin(Copper,at,axis,.093f,.061f,10);
            g.Hoop(Gold,at,axis,.091f,.018f,10,5);
        }
        g.Egg(0x705141,head,P(.209f,.216f,.182f),12,7);
        g.Coin(Bronze,head+Z*.155f,Z,.192f,.046f,8);
        g.Coin(Champ,head+Z*.222f,Z,.111f,.045f,8);
        g.Coin(0x137473,head+Z*.268f,Z,.077f,.034f,6);
        // Faceted broken-rock maul on the inside of the pick.
        V across=P(.927f,-.375f,-.012f).normalized;
        V h=head-across*.427f;
        g.Rod(Slate,head-across*.054f,h,.185f,.12f,8);
        g.Coin(Steel,h,across,.195f,.092f,8);
        g.Hoop(Champ,h+across*.062f,across,.196f,.023f,8,5);
        V toe=head+P(.493f,-.744f,-.009f);
        g.Spike(0x517088,0xd2f5ed,.182f,8,Z,.66f,
            head+across*.028f,head+P(.303f,-.144f),head+P(.51f,-.446f),toe);
        g.Arch(Gold,head+P(.134f,-.069f,.118f),head+P(.5f,-.165f,.071f),toe,.035f,.007f,5,9);
        g.Vane(0x9ccabd,head+P(.18f,-.107f,.105f),head+P(.436f,-.259f,.07f),toe,
            .063f,.041f,Z,-1,7,8,0xfaf6d6);
    }
    static void OreVein(Chisel g,V rack)
    {
        // The tall seam sits at one side of the pack. Bind its foot to the
        // top rim and keep the crystal tips distinct from the lantern.
        V foot=rack+P(-.253f,.01f,-.066f);
        V peak=rack+P(-1.039f,1.517f,-.264f);
        Crystal(g,foot,peak,.224f,2);
        Crystal(g,foot+P(.074f,0,-.038f),rack+P(-.643f,1.281f,-.389f),.183f,1);
        Crystal(g,foot+P(-.044f,.067f,.031f),rack+P(-1.216f,1.04f,-.152f),.167f,7);
        var axis=(peak-foot).normalized;
        V up=foot+axis*.573f;
        g.Hoop(Bronze,up,axis,.26f,.027f,14,5);
        g.Hoop(Champ,up-axis*.073f,axis,.254f,.015f,14,5);
        g.Cord(Copper,.031f,6,rack+P(-.406f,-.274f,.051f),
            rack+P(-.681f,.264f,-.178f),up+P(-.226f,-.118f,-.104f));
    }
    static void QuarryShield(Chisel g)
    {
        var p=P(-.258f,-.382f,.427f);
        // Long rectangular targe with clipped corners and a brazier inside.
        V Corner(int j,float inset,float z)
        {
            float x=j==0||j==3||j==4||j==7?.287f:.384f;
            float y=j==0||j==3||j==4||j==7?.612f:.459f;
            return p+P((j<4?x:-x)*inset,(j<2||j>5?y:-y)*inset,z);
        }
        var depth=new[]{-.142f,-.089f,-.042f,.066f,.097f,.087f,.129f,.153f};
        var width=new[]{0,.866f,1,1,.911f,.844f,.572f,0};
        var color=new[]{Ink,Bark,Bronze,Gold,Champ,Slate,Ink,Steel};
        g.Rise(Bronze,8,7,(j,u)=>Corner(7-RoundToInt(u*4/PI),width[j],depth[j]),(j,u)=>color[j]);
        for(int i=0;i<8;i++)
        {
            var a=Corner(i,.93f,.099f);
            g.Bead(Gold,a,.042f,6);
            g.Rod(Champ,a,Corner((i+1)%8,.93f,.099f),.016f,.016f,5);
        }
        g.Hoop(Bronze,p+Z*.159f,Z,.214f,.044f,12,6,1.368f);
        g.Egg(Spark,p+Z*.154f,P(.162f,.249f,.068f),10,6);
        for(int i=-1;i<=1;i++)
            g.Arch(Gold,p+P(i*.126f,-.242f,.156f),p+P(i*.128f,0,.357f),p+P(i*.126f,.242f,.166f),.023f,.019f,5,6);
        for(int i=-1;i<=1;i+=2)
            g.Leaf(Copper,Champ,p+P(0,.288f*i,.137f),p+P(0,.556f*i,.108f),.093f,.034f,Z);
    }
    static void EchoShield(Chisel g)
    {
        V p=P(-.232f,-.395f,.402f);
        // Light in a broken halo. Gaps sit on the outer edge, away from the core.
        g.Coin(Slate,p,Z,.296f,.108f,12);
        g.Hoop(Shell,p+Z*.101f,Z,.244f,.021f,16,5);
        g.Leaf(Sun,Pearl,p-Y*.208f+Z*.141f,p+Y*.221f+Z*.141f,.119f,.082f,Z);
        for(int i=0;i<9;i++)
        {
            float a=i*40f;
            if(i==2||i==5||i==8)continue;
            V u=Clock(a),v=Clock(a+90);
            g.Vane(0xa7865b,p+u*.285f-v*.146f,p+u*.471f+Z*.199f,
                p+u*.471f+v*.197f+Z*.086f,.106f,.067f,Z,3,8,8,Champ);
            g.Rod(Champ,p+u*.272f,p+u*.396f,.034f,.026f,6);
            g.Leaf(Sun,Pearl,p+u*.34f+Z*.146f,p+u*.417f+v*.087f+Z*.191f,.036f,.031f,Z);
        }
    }
}
