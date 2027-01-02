using UnityEngine;

public static partial class FoeArt
{
    public static Mesh SilkCord()
    {
        var m=new Carving();
        m.Bar(0xd13d24,Vector3.zero,Vector3.up,.0045f,.0045f,5);
        for(int k=0;k<4;k++)
        {
            float start=k*.29f;
            m.Bar(0xffd879,Vector3.up*start,Vector3.up*(start+.067f),.0052f,.0052f,5);
        }
        return m.Bake("朱丝",false);
    }
    public static void Night(NightView view)
    {
        view.bodies=new Mesh[35];view.signals=new Mesh[36];view.flames=new Mesh[7];
        var studio=new MaskCarver();
        for(int i=0;i<7;i++)
        {
            studio.Mask(view,i);
            view.flames[i]=studio.SpiritArt(i);
        }
        for(int i=0;i<view.signals.Length;i++)view.signals[i]=studio.Trail(i);
        view.targetStar=studio.Carrier();view.starBadge=studio.Badge();
        view.q.blade.jewels=new Mesh[5];
        for(int i=0;i<5;i++)view.q.blade.jewels[i]=studio.Charm(i);
    }

    // A puppet is built in five batches around the same core. The lower
    // numbers in each pair of colours are folded paper, the brighter ones
    // are enamel lit from inside. The positive Z axis always faces the prey.
    sealed class MaskCarver
    {
        const int soot=0x16162b,blue=0x16344e,pale=0xfff1c5,cream=0xffdf9e,metal=0xcb7636,edge=0xfab54b,
                  black=0x0e1728,gold=0x1ffcc62,sun=0x1fff7bb,red=0x1ff523c,ice=0x17dffff,jade=0x15befba;
        readonly int[] paper={0xf25936,0x297880,0x956ad6,0xe48836,0xbb3c87,0xb53330,0x236077};
        readonly int[] dark={0x811733,0x212958,0x333474,0x764024,0x43196b,0x5e213d,0x131d47};
        readonly int[] shine={0x1ff7e32,0x16dfffa,0x184ebff,0x1ffd24e,0x1ff8cd7,0x1ff795a,0x1a3fcff};
        Carving body,head,a,b,tail;
        int paint,under,glaze;

        static Vector3 Pt(float r,float d,float z=0)
        {
            float a=d*Mathf.Deg2Rad;
            return V(r*Mathf.Cos(a),r*Mathf.Sin(a),z);
        }
        static Vector3 Rad(float r,float d,float y=0)=>Quaternion.Euler(0,d,0)*V(0,y,r);
        static void Feather(Carving c,int col,int fold,Vector3 root,Vector3 tip,Vector3 half,float bend=.04f)
        {
            var mid=Vector3.Lerp(root,tip,.43f);
            var p=mid+half;var q=mid-half;var n=mid+V(0,0,bend);
            c.Tri(col,root,p,n);c.Tri(col,n,p,tip);
            c.Tri(fold,root,n,q);c.Tri(fold,q,n,tip);
            c.Tri(fold,root,q,p);c.Tri(col,p,q,tip);
        }
        static void Bead(Carving c,Vector3 p,float r,int tint)
        {
            c.Gem(black,p,r,r,r*.55f);
            c.Rim(edge,p+V(0,0,r*.36f),r*.85f,r*.112f,10);
            c.Point(tint,p+V(0,0,r*.62f),r*.65f,r*.83f,r*.52f);
            c.Point(sun,p+V(0,0,r*.95f),r*.29f,r*.47f,r*.28f);
        }
        static void Eye(Carving c,int s,Vector3 p,float size,int tint,float angle=19)
        {
            var rot=V(0,s*18,s*angle);
            c.Gem(black,p,.135f*size,.069f*size,.057f*size,rot,6);
            c.Gem(tint,p+V(0,.005f,.031f)*size,.101f*size,.041f*size,.038f*size,rot,6);
            c.Gem(sun,p+V(-s*.014f,0,.064f)*size,.019f*size,.032f*size,.011f*size,default,5);
        }
        static void Tassel(Carving c,Vector3 p,float length,int tint,int gem)
        {
            c.Bar(edge,p,p+Vector3.down*length*.35f,.014f,.012f,5);
            c.Gem(gem,p-Vector3.up*length*.21f,.034f,.05f,.034f);
            c.Bar(tint,p-Vector3.up*length*.33f,p-Vector3.up*length,.021f,.068f,6);
            c.Bar(gold,p-Vector3.up*length*.4f,p-Vector3.up*length*.49f,.039f,.039f,6);
        }
        internal void Mask(NightView v,int k)
        {
            body=new Carving();head=new Carving();a=new Carving();b=new Carving();tail=new Carving();
            paint=paper[k];under=dark[k];glaze=shine[k];
            switch(k)
            {
                case 0: Fox();break;
                case 1: Kite();break;
                case 2: Umbrella();break;
                case 3: Lion();break;
                case 4: Moth();break;
                case 5: Drum();break;
                case 6: Dragon();break;
            }
            var parts=new[]{body,head,a,b,tail};
            for(int m=0;m<5;m++)v.bodies[k*5+m]=parts[m].Bake("面影 "+k+"-"+m,true);
        }
        void Fox()
        {
            body.Gem(under,V(0,-.06f,-.17f),.284f,.329f,.58f,V(-11,0,0),9);
            body.Gem(paint,V(0,0,-.08f),.294f,.283f,.526f);
            body.Gem(pale,V(0,.012f,.251f),.304f,.32f,.33f);
            body.Gem(edge,V(0,.13f,.248f),.401f,.12f,.4f);
            Bead(body,V(0,-.041f,.544f),.115f,glaze);
            head.Gem(pale,V(0,.277f,.391f),.406f,.306f,.327f,default,9);
            head.Gem(cream,V(0,.19f,.64f),.184f,.126f,.169f);
            head.Gem(soot,V(0,.24f,.791f),.061f,.048f,.055f);
            head.Point(paint,V(0,.43f,.673f),.052f,.135f,.034f);
            head.Point(gold,V(0,.45f,.706f),.022f,.053f,.024f);
            for(int s=-1;s<=1;s+=2)
            {
                Feather(head,paint,under,V(s*.16f,.33f,.36f),V(s*.439f,.91f,.296f),V(.181f*s,-.035f,.026f),.116f);
                Feather(head,pale,edge,V(s*.19f,.421f,.455f),V(s*.385f,.801f,.382f),V(.084f*s,-.023f,.013f));
                Eye(head,s,V(.173f*s,.306f,.663f),1.04f,glaze);
                Feather(head,pale,cream,V(.101f*s,.16f,.58f),V(.503f*s,.165f,.503f),V(.033f,.101f,.04f));
                head.Twig(paint,.035f,V(s*.12f,.41f,.636f),V(s*.283f,.477f,.603f),V(s*.362f,.556f,.47f));
                head.Twig(under,.026f,V(s*.14f,.208f,.686f),V(s*.31f,.214f,.632f),V(s*.399f,.271f,.579f));
                var leg=s<0?a:b;
                for(int j=0;j<2;j++)
                {
                    float z=j==0?.159f:-.48f;
                    float dz=j==0?-.075f:.114f;
                    var knee=V(s*.207f,-.382f,z+dz);
                    var paw=V(s*.201f,-.692f,z-dz);
                    leg.Bar(paint,V(s*.145f,-.053f,z),knee,.124f,.079f);
                    leg.Bar(soot,knee,paw,.078f,.039f);
                    leg.Bar(gold,knee,knee+V(0,-.05f,0),.086f,.081f);
                    leg.Gem(under,paw+V(0,0,.04f),.088f,.083f,.152f);
                }
                Tassel(body,V(s*.323f,.064f,.354f),.372f,paint,glaze);
            }
            for(int i=-1;i<=1;i++)
            {
                var p=V(i*.101f,-.037f,-.47f);
                var arc=V(i*.481f,.216f,-.873f+i*i*.14f);var crest=V(i*.481f,.586f,-.987f+i*i*.12f);
                var q=V(i*.684f,.941f-i*i*.23f,-.73f);
                tail.Bar(under,p,arc,.088f,.186f,7);tail.Bar(paint,arc,crest,.19f,.144f);
                tail.Bar(cream,crest,q,.144f,.014f);
                tail.Twig(glaze,.027f,arc+V(.057f,0,-.174f),crest+V(.045f,0,-.141f),q);
                tail.Point(glaze,q+Vector3.up*.08f,.05f,.127f,.052f);
            }
        }
        void Kite()
        {
            body.Gem(under,V(0,.012f,-.048f),.252f,.253f,.402f);
            body.Gem(cream,V(0,-.056f,.153f),.216f,.261f,.263f);
            Bead(body,V(0,-.115f,.39f),.157f,glaze);
            head.Gem(pale,V(0,.164f,.182f),.283f,.241f,.282f);
            head.Gem(paint,V(0,.28f,.145f),.312f,.167f,.323f);
            head.Point(edge,V(0,.118f,.496f),.089f,.092f,.219f,V(13,0,0));
            for(int s=-1;s<=1;s+=2)
            {
                var w=s<0?a:b;
                Eye(head,s,V(.135f*s,.194f,.421f),.92f,glaze);
                head.Twig(gold,.031f,V(.044f*s,.278f,.461f),V(.256f*s,.321f,.326f),V(.381f*s,.397f,.081f));
                Feather(head,paint,under,V(.122f*s,.331f,.127f),V(.249f*s,.529f,-.201f),V(.066f,0,0));
                w.Bar(edge,V(0,0,0),V(s*.644f,.299f,.072f),.061f,.034f);
                for(int j=0;j<6;j++)
                {
                    Vector3 start=V((.128f+j*.088f)*s,j*.041f,0),p=V((.503f+.154f*j)*s,-.345f+.183f*j,-.218f+j*.05f);
                    Feather(w,j%2==0?paint:blue,j%2==0?under:paint,start,p,V(0,.141f,.042f));
                    Feather(w,j%2==0?ice:pale,edge,Vector3.Lerp(start,p,.51f)+V(0,0,.063f),p+V(0,0,.034f),V(.027f,.034f,.038f));
                }
                Feather(w,edge,metal,V(.088f*s,.043f,.117f),V(1.229f*s,.54f,.102f),V(0,.055f,.019f));
                Bead(w,V(.628f*s,.262f,.169f),.108f,glaze);
                for(int j=0;j<3;j++)Feather(tail,j==1?pale:paint,under,V(0,0,-.247f),V(s*(.18f+j*.125f),-.512f,-1.14f+j*.236f),V(.098f,.014f,0));
                Tassel(tail,V(s*.201f,-.351f,-.771f),.32f,under,glaze);
            }
        }
        void Umbrella()
        {
            body.Gem(under,V(0,-.088f,0),.392f,.383f,.383f);
            body.Gem(paint,V(0,-.178f,0),.341f,.344f,.331f);
            body.Rim(gold,V(0,-.113f,.212f),.263f,.024f);
            Bead(head,V(0,-.118f,.363f),.187f,ice);
            head.Twig(soot,.026f,V(-.133f,-.324f,.271f),V(0,-.391f,.296f),V(.13f,-.324f,.271f));
            head.Gem(cream,V(0,-.34f,.03f),.143f,.255f,.148f);
            for(int j=0;j<14;j++)
            {
                var p=Rad(.84f,j*360f/14f,.142f);var d=Rad(.84f,(j+1)*360f/14f,.142f);
                var top=V(0,.655f,0);
                tail.Tri(j%2==0?paint:under,p,top,d);
                tail.Bar(edge,p,top,.014f,.03f);
                tail.Bar(gold,p,d,.017f);
                var mid=(d+p)*.52f;
                tail.Tri(j%2==0?cream:paint,p,d,mid-Vector3.up*.148f);
                tail.Point(j%2==0?ice:gold,mid-Vector3.up*.15f,.044f,.082f,.044f);
                if(j%3==0)Tassel(tail,p,.483f,paint,glaze);
            }
            tail.Gem(metal,V(0,.623f,0),.178f,.104f,.187f);
            tail.Point(gold,V(0,.757f,0),.082f,.151f,.081f);
            for(int s=-1;s<=1;s+=2)
            {
                var wing=s<0?a:b;
                for(int j=0;j<3;j++)
                {
                    float z=.212f*(j-1);
                    wing.Twig(j==1?glaze:paint,.049f,V(.232f*s,-.167f,z),V(.397f*s,-.376f,z),V(.431f*s,-.598f,z),V((.576f+.058f*j)*s,-.889f+.141f*j,z+.149f));
                    wing.Point(glaze,V(.426f*s,-.622f,z),.033f,.091f,.043f);
                }
            }
        }

        void Lion()
        {
            body.Gem(under,V(0,-.013f,-.12f),.601f,.589f,.749f,default,10);
            body.Gem(paint,V(0,.035f,.049f),.618f,.51f,.64f);
            body.Gem(blue,V(0,-.078f,.25f),.532f,.465f,.46f);
            for(int j=0;j<14;j++)
            {
                Vector3 p=Pt(.508f,j*360f/14,.428f);
                head.Gem(j%2==0?under:metal,p,.204f,.202f,.239f);
                head.Rim(edge,p+V(0,0,.181f),.124f,.031f,8);
                head.Gem(glaze,p+V(0,0,.219f),.065f,.061f,.032f);
            }
            head.Gem(paint,V(0,.048f,.611f),.52f,.513f,.341f,default,11);
            head.Gem(black,V(0,-.15f,.891f),.361f,.246f,.088f);
            head.Gem(cream,V(0,-.279f,.916f),.353f,.08f,.116f);
            head.Gem(soot,V(0,.005f,1.019f),.148f,.099f,.105f);
            Bead(head,V(0,.441f,.875f),.16f,red);
            for(int s=-1;s<=1;s+=2)
            {
                var paw=s<0?a:b;
                head.Gem(cream,V(.252f*s,.138f,.858f),.214f,.209f,.142f);
                Eye(head,s,V(s*.219f,.127f,.982f),1.41f,glaze);
                head.Twig(under,.088f,V(s*.071f,.249f,.962f),V(s*.394f,.348f,.826f),V(s*.581f,.512f,.642f));
                head.Bar(pale,V(s*.213f,-.04f,1.008f),V(s*.181f,-.213f,1.079f),.071f,0);
                head.Twig(gold,.05f,V(s*.382f,.318f,.34f),V(s*.561f,.686f,.277f),V(s*.471f,.92f,.431f));
                head.Gem(pale,V(s*.169f,-.018f,.943f),.154f,.087f,.084f);
                for(int j=0;j<2;j++)
                {
                    var top=V(s*.361f,-.183f,j==0?.236f:-.422f);
                    var foot=top+V(.025f*s,-.642f,j==0?.128f:-.032f);
                    paw.Bar(soot,top,foot,.183f,.151f);
                    paw.Bar(metal,top-Vector3.up*.11f,foot+Vector3.up*.15f,.252f,.201f);
                    paw.Bar(gold,foot+Vector3.up*.143f,foot+Vector3.up*.082f,.216f,.217f);
                    paw.Gem(under,foot,.237f,.141f,.246f);
                    for(int k=-1;k<=1;k++)paw.Point(cream,foot+V(.115f*k,-.025f,.171f),.053f,.062f,.143f);
                }
            }
            tail.Twig(under,.115f,V(0,-.03f,-.626f),V(-.218f,.26f,-.986f),V(-.036f,.559f,-1.04f),V(.199f,.69f,-.977f));
            tail.Gem(paint,V(.199f,.69f,-.977f),.224f,.212f,.197f);
            tail.Gem(glaze,V(.253f,.77f,-.947f),.11f,.136f,.124f);
        }
        void Moth()
        {
            body.Gem(under,V(0,-.07f,-.072f),.229f,.39f,.163f);
            body.Point(edge,V(0,-.135f,.092f),.137f,.356f,.117f);
            Bead(body,V(0,-.123f,.182f),.109f,glaze);
            head.Point(cream,V(0,.209f,.173f),.223f,.263f,.143f);
            head.Point(under,V(0,.251f,.208f),.241f,.223f,.081f);
            for(int s=-1;s<=1;s+=2)
            {
                Eye(head,s,V(s*.089f,.218f,.297f),.641f,glaze);
                head.Twig(gold,.024f,V(s*.094f,.353f,.181f),V(s*.149f,.557f,.118f),V(s*.311f,.625f,.108f));
                var f=s<0?a:b;
                for(int j=0;j<2;j++)
                {
                    float sy=j==0?1:-1;
                    Vector3 tip=V(s*(j==0?1.071f:.772f),sy*(j==0?.838f:.69f),-.05f);
                    Vector3 mid=V(s*(j==0?.65f:.495f),sy*.247f,.044f);
                    Vector3 outer=V(s*(j==0?.96f:.799f),sy*.031f,-.071f);
                    Vector3 root=V(s*.083f,sy*.067f,.077f);
                    Vector3 spine=V(s*.409f,sy*.455f,-.044f);
                    f.Tri(under,root,spine,mid);f.Tri(paint,spine,tip,mid);
                    f.Tri(under,mid,tip,outer);f.Tri(paint,mid,outer,root);
                    f.Bar(edge,root,spine,.023f,.033f);f.Bar(gold,spine,tip,.03f,.011f);
                    f.Bar(soot,tip,outer,.018f,.048f);
                    f.Bar(edge,root,outer,.036f,.013f);
                    f.Point(under,mid,.204f,.179f,.093f);
                    f.Point(glaze,mid+Vector3.forward*.082f,.161f,.113f,.056f);
                    f.Point(sun,mid+Vector3.forward*.123f,.073f,.087f,.043f);
                    for(int r=0;r<4;r++)f.Gem(gold,Vector3.Lerp(tip,outer,(r+.5f)/5f)+V(-.053f*s,0,.054f),.022f,.021f,.02f);
                }
                Feather(tail,paint,under,V(.089f*s,-.212f,-.056f),V(.39f*s,-.98f,-.347f),V(.066f,.018f,0));
                tail.Point(glaze,V(.377f*s,-.92f,-.303f),.034f,.088f,.041f);
            }
        }
        void Drum()
        {
            body.Bar(under,V(0,0,-.32f),V(0,0,.304f),.517f,.518f,14);
            for(int i=-1;i<=1;i+=2)
            {
                body.Rim(metal,V(0,0,.303f*i),.478f,.087f);
                body.Rim(gold,V(0,0,.363f*i),.394f,.025f);
            }
            for(int n=0;n<12;n++)
            {
                Vector3 p=Pt(.523f,n*30,.31f);
                body.Bar(edge,p,Pt(.529f,n*30+15,-.293f),.025f);
                body.Bar(pale,p,Pt(.529f,n*30-15,-.293f),.021f);
                body.Gem(gold,Pt(.474f,n*30,.388f),.039f,.041f,.041f);
            }
            head.Gem(cream,V(0,0,.339f),.41f,.41f,.061f,default,14);
            head.Rim(paint,V(0,0,.395f),.28f,.035f);
            head.Gem(paint,V(0,0,.393f),.302f,.301f,.026f);
            for(int s=-1;s<=1;s+=2)
            {
                Eye(head,s,V(.136f*s,.041f,.419f),.942f,glaze);
                var hand=s<0?a:b;
                hand.Bar(blue,V(s*.466f,0,0),V(s*.772f,-.108f,.287f),.065f);
                hand.Gem(metal,V(s*.772f,-.108f,.292f),.133f,.137f,.128f);
                hand.Bar(under,V(s*.848f,-.339f,.224f),V(s*.647f,.422f,.512f),.041f,.066f);
                hand.Gem(edge,V(s*.637f,.451f,.521f),.129f,.147f,.123f);
                hand.Gem(gold,V(s*.625f,.487f,.561f),.118f,.091f,.103f);
                Tassel(body,V(s*.271f,-.371f,.271f),.471f,paint,glaze);
            }
            head.Point(glaze,V(0,-.118f,.442f),.07f,.091f,.031f);
            for(int j=-2;j<=2;j++)
            {
                Vector3 tip=V(j*.369f,1.048f-.14f*Mathf.Abs(j),-.551f);
                tail.Bar(edge,V(0,.081f,-.34f),tip,.044f,.017f);
                tail.Gem(gold,tip,.071f,.051f,.051f);
                Feather(tail,paint,under,V(0,.11f,-.342f),tip,V(.103f,.02f,.044f));
            }
        }
        void Dragon()
        {
            body.Gem(blue,V(0,-.132f,-.184f),.475f,.581f,.62f);
            body.Gem(paint,V(0,.099f,-.027f),.452f,.501f,.61f);
            for(int i=0;i<6;i++)
            {
                var p=V(0,-.58f+.115f*i,.181f+.058f*i);
                body.Point(i%2==0?cream:edge,p,.281f+.015f*i,.179f,.137f);
            }
            Bead(body,V(0,-.375f,.449f),.163f,glaze);
            head.Gem(paint,V(0,.369f,.457f),.482f,.392f,.472f,default,10);
            head.Gem(under,V(0,.234f,.757f),.29f,.167f,.414f);
            head.Gem(cream,V(0,.211f,.946f),.224f,.172f,.237f);
            head.Gem(blue,V(0,.1f,.973f),.24f,.114f,.201f);
            head.Gem(gold,V(0,.107f,1.072f),.21f,.043f,.145f);
            head.Gem(cream,V(0,.007f,.912f),.229f,.082f,.26f);
            head.Point(gold,V(0,.632f,.847f),.126f,.256f,.08f,V(-17,0,0));
            for(int s=-1;s<=1;s+=2)
            {
                Eye(head,s,V(.237f*s,.407f,.844f),1.25f,red);
                head.Twig(edge,.077f,V(s*.215f,.554f,.437f),V(s*.427f,.786f,.247f),V(s*.449f,1.034f,-.139f),V(s*.612f,1.26f,-.106f));
                head.Twig(gold,.051f,V(.394f*s,.827f,.142f),V(s*.655f,1.04f,.06f),V(s*.712f,1.149f,.182f));
                head.Twig(gold,.029f,V(s*.194f,.241f,1.088f),V(s*.451f,.114f,1.064f),V(s*.759f,.118f,.859f),V(s*.832f,.258f,.711f));
                head.Bar(pale,V(s*.194f,.189f,1.128f),V(s*.178f,.044f,1.164f),.061f,0);
                var fin=s<0?a:b;
                for(int j=0;j<5;j++)
                {
                    Vector3 root=V(.19f*s,.033f+j*.061f,.14f);
                    Vector3 tip=V((1.19f-.089f*j)*s,.74f-.267f*j,-.538f);
                    Feather(fin,paint,under,root,tip,V(0,.204f,.049f));
                    fin.Bar(j%2==0?glaze:gold,root+Vector3.forward*.134f,tip,.031f,.012f);
                    Feather(head,glaze,blue,V(s*.295f,.216f+j*.096f,.523f),V(s*(.745f-.085f*j),.113f+j*.169f,.215f),V(.031f,.075f,.049f));
                }
            }
            Vector3 p0=V(0,-.207f,-.333f);
            for(int i=0;i<11;i++)
            {
                float t=(i+1)/11f;
                var p=V(Mathf.Sin(t*4.7f)*.76f,-.221f-Mathf.Sin(t*3.36f)*.655f,-.478f-t*1.81f);
                float r=.401f-t*.32f;
                tail.Bar(i%3==0?paint:under,p0,p,r+.036f,r,8);
                tail.Bar(gold,p,p+(p0-p)*.13f,r+.019f,r+.02f,8);
                tail.Point(glaze,p+Vector3.up*r,.066f,.191f,.086f,V(-24,0,0));p0=p;
            }
            for(int j=-1;j<=1;j++)Feather(tail,paint,glaze,p0,p0+V(.352f*j,.52f,-.312f),V(.139f,0,.025f));
        }

        static void Arc(Carving c,int color,Vector3 center,float radius,float line,int steps=40,float angle=360)
        {
            var p=center+Rad(radius,-angle*.5f);
            for(int i=1;i<=steps;i++)
            {
                var q=center+Rad(radius,angle*((float)i/steps-.5f));
                c.Bar(color,p,q,line,line,4);p=q;
            }
        }
        static void Teeth(Carving m,int tint,float radius,int count,float width)
        {
            for(int i=0;i<count;i++)
            {
                float d=i*360f/count;
                m.Tri(tint,Rad(radius,d-.85f),Rad(radius,d+.85f),Rad(radius-width,d,.095f));
            }
        }
        // Woven cord originates at the hilt. The same folded three-dimensional
        // carving is shown beside the folio and on any of the 31 grip meshes.
        internal Mesh Charm(int id)
        {
            var m=new Carving();
            const int scarlet=0xff4044,rouge=0xad1f3f,teal=0x008783,sky=0x77f7ff,azure=0x327dce;
            int tint=id==0?scarlet:id==1?teal:id==2?azure:id==3?rouge:0x138f9c;
            var o=V(0,-1.42f,0);
            m.Rim(gold,V(0,-.105f,0),.107f,.031f,10);
            m.Bar(rouge,V(0,-.162f,0),V(0,-.65f,0),.038f,.038f,5);
            for(int k=0;k<3;k++)m.Gem(k==1?tint:sun,V(0,-.245f-k*.118f,0),.102f,.102f,.087f,default,5);
            m.Rim(gold,o,.774f,.034f,26);
            m.Rim(0xb05725,o+V(0,0,.045f),.709f,.042f,24);
            // Openwork, with a ring of small enamel pins.
            for(int a=0;a<360;a+=45)
                m.Point(a%90==0?sun:tint,o+Pt(.757f,a,-.022f),.072f,.121f,.079f,V(0,0,a-90));
            if(id==0)
            {
                for(int a=0;a<360;a+=45)
                {
                    float r=a%90==0?.898f:.569f;
                    Feather(m,a%90==0?scarlet:gold,a%90==0?rouge:edge,o+Pt(.12f,a),o+Pt(r,a),Pt(.145f,a+90),-.092f);
                    Feather(m,sun,gold,o+Pt(.15f,a,-.098f),o+Pt(r*.81f,a,-.02f),Pt(.046f,a+90),-.013f);
                }
                m.Gem(black,o,.285f,.285f,.153f,default,8);
                m.Point(scarlet,o+V(0,0,-.13f),.197f,.246f,.115f);
                m.Point(sun,o+V(0,0,-.21f),.061f,.147f,.087f);
            }
            else if(id==1)
            {
                for(int s=0;s<=1;s++)
                {
                    int c=s==0?scarlet:teal,f=s==0?cream:sky;
                    var r=Quaternion.Euler(0,0,180*s+14);
                    Vector3 A(float x,float y,float z=0)=>o+r*V(x,y,z);
                    m.Gem(c,A(-.294f,.236f),.212f,.272f,.144f,V(0,0,s*180-39));
                    m.Gem(f,A(-.421f,.104f,-.031f),.129f,.206f,.128f,V(0,0,s*180+12));
                    m.Bar(c,A(-.141f,.39f),A(.235f,.394f),.179f,.065f,7);
                    Feather(m,gold,c,A(.158f,.393f),A(.634f,.438f),r*V(.01f,.146f,0),-.082f);
                    Feather(m,c,f,A(.15f,.423f),A(.44f,.101f),r*V(.088f,.074f,0),-.076f);
                    Feather(m,edge,f,A(-.217f,.324f,-.077f),A(-.331f,.668f),r*V(.109f,-.044f,0),-.095f);
                    m.Gem(black,A(-.369f,.178f,-.155f),.056f,.056f,.043f,default,5);
                    m.Point(sun,A(-.383f,.191f,-.19f),.022f,.024f,.01f);
                }
                m.Gem(sun,o,.127f,.128f,.09f,default,6);
            }
            else if(id==2)
            {
                for(int a=30;a<390;a+=60)
                {
                    Feather(m,ice,azure,o,o+Pt(.98f,a),Pt(.116f,a+90),-.104f);
                    for(int s=-1;s<=1;s+=2)
                        Feather(m,sky,azure,o+Pt(.308f,a),o+Pt(.669f,a+22*s),Pt(.078f,a+90+30*s),-.085f);
                }
                m.Rim(gold,o+V(0,0,-.08f),.291f,.035f,6);
                m.Point(0xaa98ff,o+V(0,0,-.132f),.215f,.287f,.166f);
                m.Point(sun,o+V(0,0,-.238f),.081f,.163f,.077f);
            }
            else if(id==3)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=0;j<5;j++)
                    {
                        float a=47-j*17;
                        Vector3 p=Pt(1.014f-j*.095f,a);
                        Feather(m,j%2==0?gold:scarlet,j%2==0?0xe44721:rouge,o+V(.043f*s,-.15f,0),
                            o+V(s*p.x,p.y,0),V(-s*.135f*Mathf.Sin(a*Mathf.Deg2Rad),.125f,0),-.118f);
                    }
                    Feather(m,red,rouge,o+V(.052f*s,.023f,-.122f),o+V(.404f*s,-.837f,0),V(s*.113f,.056f,0),-.135f);
                    Feather(m,scarlet,gold,o+V(0,.293f,-.106f),o+V(.278f*s,.665f,0),V(.085f*s,-.023f,0),-.064f);
                }
                m.Gem(scarlet,o+V(0,.153f,-.133f),.162f,.284f,.139f,V(0,0,12));
                m.Gem(gold,o+V(-.086f,.357f,-.144f),.155f,.155f,.132f);
                m.Bar(sun,o+V(-.156f,.355f,-.114f),o+V(-.38f,.259f,-.123f),.091f,0,4);
                m.Gem(black,o+V(-.111f,.39f,-.264f),.032f,.038f,.037f);
                m.Point(sun,o+V(0,-.183f,-.204f),.121f,.491f,.129f);
            }
            else
            {
                var prev=o+Pt(.48f,144);
                for(int i=1;i<=14;i++)
                {
                    float a=144-i*20;
                    Vector3 pt=o+Pt(.48f,a,-.047f);
                    float r=.203f-i*.0107f;
                    m.Bar(i%3==0?0x38d5ab:teal,prev,pt,r+.013f,r,7);
                    if(i<=11)Feather(m,sky,edge,pt,pt+Pt(r+.206f,a+18),Pt(.084f,a+90),-.114f);
                    m.Gem(i%2==0?gold:jade,pt+V(0,0,-r),.045f,.054f,.04f,default,4);
                    prev=pt;
                }
                var head=o+V(-.327f,.161f,-.061f);
                for(int s=-1;s<=1;s+=2)
                {
                    var stem=head+V(s*.125f,.085f,0);
                    m.Twig(gold,.061f,stem,stem+V(s*.152f,.223f,0),stem+V(s*.143f,.52f,0));
                    m.Twig(edge,.041f,stem+V(s*.142f,.207f,0),stem+V(s*.302f,.322f,0));
                }
                m.Gem(teal,head,.233f,.235f,.212f);
                m.Gem(cream,head+V(.009f,-.16f,-.092f),.187f,.134f,.121f);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Point(sun,head+V(s*.088f,.018f,-.2f),.046f,.077f,.036f,V(0,0,-s*30));
                    m.Twig(gold,.027f,head+V(.132f*s,-.13f,-.132f),head+V(.31f*s,-.2f,-.06f),head+V(.415f*s,-.156f,0));
                }
                m.Gem(0xff5653,o+V(.071f,-.107f,-.075f),.169f,.169f,.14f);
                m.Point(sun,o+V(.038f,-.071f,-.203f),.046f,.084f,.055f);
            }
            // Central braid and two short silk streamers.
            m.Gem(edge,o+V(0,-.886f,0),.117f,.176f,.101f);
            for(int s=-1;s<=1;s+=2)Feather(m,tint,gold,o+V(0,-.892f,0),o+V(s*.167f,-1.479f,0),V(.062f,.029f*s,0),-.042f);
            m.Point(sun,o+V(0,-1.106f,-.04f),.062f,.159f,.055f);
            return m.Bake("星饰 "+id,false);
        }
        internal Mesh Badge()
        {
            var m=new Carving();
            var z=Vector3.zero;
            // Backplate and cyan studs distinguish the pursuit from both
            // light gold attacks and the lion's gold-and-brass mane.
            m.Gem(black,z,1.08f,.093f,1.08f,V(90,0,0),12);
            m.Rim(gold,z,1.02f,.068f,18);
            m.Rim(0xc04434,V(0,0,-.061f),.91f,.062f,18);
            for(int i=0;i<5;i++)
            {
                float a=90-i*72;
                var p=Pt(.384f,a-36,-.132f);
                var q=Pt(.384f,a+36,-.132f);
                var end=Pt(.886f,a,-.129f);
                var center=V(0,0,-.237f);
                m.Tri(sun,center,p,end);m.Tri(gold,center,end,q);
                m.Point(ice,Pt(.714f,a+36,-.136f),.056f,.096f,.04f,V(0,0,a-54));
            }
            m.Point(sun,V(0,-1.181f,0),.234f,.343f,.069f);
            return m.Bake("追星 · 星令",false);
        }
        internal Mesh Carrier()
        {
            var m=new Carving();
            for(int a=0;a<360;a+=90)
            {
                Vector3 normal=Rad(1,a);
                Vector3 r=Rad(1,a+90);
                Vector3 center=normal*1.04f+V(0,.53f,0);
                for(int j=0;j<5;j++)
                {
                    float h=j*72f*Mathf.Deg2Rad;
                    var d=V(0,Mathf.Cos(h),0)+r*Mathf.Sin(h);
                    var e=V(0,-Mathf.Sin(h),0)+r*Mathf.Cos(h);
                    var end=center+d*.287f;
                    var p=center+e*.104f;
                    var q=center-e*.104f;
                    m.Tri(sun,center+normal*.052f,p,end);
                    m.Tri(gold,center+normal*.052f,end,q);
                    m.Tri(edge,center-normal*.051f,end,p);
                    m.Tri(gold,center-normal*.051f,q,end);
                }
                m.Gem(sun,center,.075f,.075f,.075f,default,5);
                for(int k=0;k<6;k++)
                {
                    float b=a+18+11*k;
                    float y=.53f-.28f*Mathf.Sin((k+1)*Mathf.PI/7);
                    float l=.059f-.006f*k;
                    m.Point(k<2?sun:gold,Rad(1.04f,b,y),l,l*1.77f,l);
                }
            }
            return m.Bake("逐星 · 目标",false);
        }
        internal Mesh Trail(int id)
        {
            var m=new Carving();
            if(id==0||id==1||id==7){
                float w=id==0?.92f:id==1?.68f:.12f;int col=id==7?jade:gold;
                for(int s=-1;s<=1;s+=2)
                {
                    m.Quad(col,V(w*s,0,0),V((w-.069f)*s,0,0),V((w-.069f)*s,0,1),V(w*s,0,1));
                    for(int k=0;k<7;k++)
                    {
                        float z=.135f*k+.013f;
                        m.Tri(col,V(w*.414f*s,0,z),V(0,.012f,z+.09f),V(0,.011f,z+.062f));
                    }
                }
            }
            if(id==2||id==3||id==5||id==12){
                float radius=id==2?2.4f:id==3?3.6f:id==5?6.4f:2.35f;
                Arc(m,red,Vector3.zero,radius,.043f,64);
                Arc(m,sun,V(0,.016f,0),radius-.133f,.011f,54);
                Teeth(m,red,radius,id==5?48:24,.45f);
                if(id==5){Arc(m,jade,Vector3.zero,2,.056f);Teeth(m,red,2,24,-.31f);}
                else for(int j=0;j<6;j++)m.Bar(red,Rad(radius*.13f,j*60),Rad(radius*.67f,j*60+28),.052f,0);
                if(id==12)
                    for(int j=0;j<5;j++)m.Twig(red,.086f,Rad(.72f,j*72),Rad(1.09f,j*72+10,1.63f),Rad(.56f,j*72-6,3.2f),V(0,4.72f,0));
            }
            if(id==4){
                for(int k=0;k<4;k++)
                {
                    float yaw=45+90*k;
                    Vector3 side=Rad(.686f,yaw+90),p=Rad(4.075f,yaw);
                    m.Bar(gold,side,p+side,.049f);m.Bar(gold,-side,p-side,.049f);
                    m.Bar(sun,p-side,p+side,.021f);m.Bar(edge,Vector3.zero,p,.022f);
                    m.Point(gold,p,.091f,.218f,.092f);
                }
            }
            if(id==6||id==8){
                float spread=id==6?140:50;
                float length=id==6?3.7f:10;
                int col=id==6?gold:red;
                Arc(m,col,Vector3.zero,length,.051f,37,spread);
                Arc(m,col,Vector3.zero,length-.15f,.018f,37,spread);
                for(int s=-1;s<=1;s+=2)m.Bar(col,Vector3.zero,Rad(length,s*.5f*spread),.043f);
                for(int i=-3;i<=3;i++)m.Bar(col,Rad(length*.2f,i*spread/7f),Rad(length*.67f,i*spread/7f),.041f,0);
            }
            if(id>=9&&id<=11)
            {
                int tint=id==9?gold:id==10?red:jade;
                m.Point(tint,Vector3.zero,.19f,.29f,.19f);
                m.Point(sun,Vector3.zero,.132f,.342f,.131f);
                m.Rim(tint,Vector3.zero,.276f,.017f,8);
                Arc(m,tint,Vector3.zero,.37f,.018f,16);
            }
            if(id==13||id==14)
            {
                for(int k=id==13?0:-1;k<=(id==13?0:1);k++)
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        float x=k*5.2f+s*.91f;
                        m.Bar(red,V(x,0,-10.5f),V(x,0,10.5f),.041f);
                        for(int j=-9;j<=9;j+=2)
                        {
                            m.Point(edge,V(x,.49f,j),.028f,.56f,.086f);
                            m.Tri(red,V(x,0,j-.42f),V(x,0,j+.42f),V(x-.8f*s,.028f,j));
                        }
                    }
                }
            }
            if(id==15){
                m.Rim(gold,V(0,.054f,-.417f),.947f,.024f,32);
                for(int j=0;j<12;j++)m.Point(red,Pt(.928f,j*30,-.41f),.054f,.123f,.066f,V(0,0,30*j));
            }
            if(id==16){
                m.Bar(0x212030,V(0,.015f,0),V(0,.02f,0),.41f,.44f,14);
                Arc(m,0x9c6670,V(0,.021f,0),.43f,.016f,20);
            }
            if(id==17)
            {
                for(int i=0;i<32;i++){
                    float d=i*137.503f;
                    m.Point(i%3==0?gold:i%3==1?ice:sun,Rad(.34f+.035f*(i%9),d,.41f*Mathf.Sin(d)),.045f,.109f,.023f,V(d,42,d));
                }
            }
            if(id==18||id==22)
            {
                // The three rush lanes and eight rays are independent hit volumes.
                int count=id==18?3:8;
                float half=id==18?.92f:.68f,zEnd=id==18?18:9;
                for(int j=0;j<count;j++)
                {
                    float yaw=id==18?0:j*45;
                    var axis=Rad(1,yaw);
                    var side=Rad(1,yaw+90);
                    var basePt=id==18?V(3.72f*(j-1),0,0):Vector3.zero;
                    var toe=basePt+axis*(id==18?-.4f:.66f);
                    var crest=basePt+axis*zEnd;
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Bar(gold,toe+side*(half*s),crest+side*(half*s),.043f,.043f,4);
                        for(float run=1.41f;run<zEnd-.6f;run+=1.81f)
                        {
                            var p=basePt+axis*run;
                            m.Tri(gold,p+side*(half*.69f*s),p+axis*.53f,p+axis*.26f);
                            m.Tri(sun,p+side*(half*.45f*s),p+axis*.04f,p-axis*.077f);
                        }
                        m.Bar(gold,crest+side*(half*s),crest,.043f,.023f,4);
                    }
                    m.Point(sun,crest,.094f,.34f,.094f);
                }
                if(id==22){Arc(m,gold,Vector3.zero,1.17f,.044f,24);Teeth(m,sun,1.17f,8,.75f);}
            }
            if(id==19||id==20)
            {
                // Hatched red surf marks danger. Short jade jewels stay on the safe shore.
                for(int j=0;j<2;j++)
                {
                    float inside=id==19?(j==0?2:6.8f):j==0?0:5.9f;
                    float outside=id==19?(j==0?4.4f:10.5f):j==0?3.5f:8.5f;
                    int knots=j==0?28:52;
                    if(inside>0)
                    {
                        Arc(m,red,Vector3.zero,inside,.043f,knots*2);
                        Teeth(m,red,inside,knots,-.41f);
                    }
                    Arc(m,red,Vector3.zero,outside,.057f,knots*2);
                    Teeth(m,red,outside,knots,.48f);
                    for(int k=0;k<knots;k++)
                    {
                        float yaw=k*360f/knots;
                        m.Bar(red,Rad(inside+.16f,yaw),Rad(outside-.18f,yaw+310f/knots),.045f,.014f,3);
                        if(j==0 && k%2==0)
                        {
                            float safe=id==19?5.6f:4.7f;
                            var p=Rad(safe,yaw,.024f);
                            m.Point(jade,p,.13f,.102f,.13f);
                            m.Bar(jade,p,Rad(safe,yaw+5),.028f,0);
                        }
                    }
                }
            }
            if(id==21)
            {
                Arc(m,red,Vector3.zero,.5f,.041f,18);
                for(int n=-1;n<=1;n++)
                {
                    float yaw=n*58;
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Bar(red,Vector3.zero,Rad(15,yaw+16*s),.046f);
                        for(int j=0;j<8;j++)
                        {
                            float theta=yaw+2*j*s;
                            m.Bar(red,Rad(15,theta),Rad(15,theta+2*s),.063f);
                            m.Tri(red,Rad(14.9f,theta),Rad(14.9f,theta+1.7f*s),Rad(13.93f,theta+1.05f*s));
                        }
                        for(int j=0;j<7;j++)
                        {
                            float r=1.55f+j*1.82f;
                            m.Tri(red,Rad(r,yaw+s*11),Rad(r+.3f,yaw),Rad(r+.86f,yaw,.061f));
                        }
                    }
                }
            }
            if(id>=23&&id<=25)
            {
                int tint=id==23?0x1ff7e32:id==24?ice:0x1ee8cff;
                int paths=id==23?3:id==24?2:4;
                for(int l=0;l<paths;l++)
                {
                    float phase=l*360f/paths;
                    var p=Rad(1.29f,phase,-.24f);
                    for(int n=1;n<=21;n++)
                    {
                        float u=n/21f;
                        float theta=phase+u*320/paths;
                        var next=Rad(1.29f-.19f*u,theta,-.24f+.275f*Mathf.Sin(u*4.8f));
                        m.Bar(tint,p,next,.04f*(1-u)+.006f,.04f*(1-u)+.006f,4);
                        m.Bar(sun,p+Vector3.up*.076f,next+Vector3.up*.076f,.013f,.01f,3);
                        p=next;
                    }
                    var center=Rad(1.31f,phase,-.24f);
                    m.Point(tint,center,.095f,.215f,.096f);
                    m.Point(sun,center,.059f,.241f,.059f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var mid=Rad(1.36f,phase+7*s,-.24f);
                        m.Bar(gold,center+V(0,.286f,0),mid,.017f);
                        m.Bar(gold,center-V(0,.286f,0),mid,.017f);
                    }
                }
            }
            if(id==26)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=0;j<4;j++)
                    {
                        var p=V(.31f*s,-.14f-j*.064f,-.33f);
                        Feather(m,gold,sun,p,V((1.76f-j*.24f)*s,.86f-.322f*j,-.56f),V(.061f*s,-.13f,.013f));
                    }
                    m.Point(ice,V(1.16f*s,.65f,-.52f),.085f,.181f,.079f);
                }
            }
            if(id==27)
            {
                var origin=V(0,1.17f,-.15f);
                Arc(m,sun,origin,.615f,.037f,28);
                for(int j=0;j<8;j++)
                {
                    float a=j*45;
                    var gem=origin+Rad(.61f,a);
                    m.Point(j%2==0?gold:ice,gem,.088f,j%2==0?.247f:.112f,.091f);
                }
                m.Point(gold,origin,.112f,.31f,.11f);
            }
            if(id==28)
            {
                // A maple leaf cleft into seven facets around a hot ember.
                var core=V(0,-.104f,.031f);
                for(int j=-3;j<=3;j++)
                {
                    float a=90+j*37;
                    Vector3 tip=Pt(j==0?.697f:.656f-.054f*Mathf.Abs(j),a);
                    var mid=Vector3.Lerp(core,tip,.57f);var side=Pt(.157f,a+90);
                    var knot=mid+V(0,0,.113f);
                    m.Tri(red,core,mid+side,knot);m.Tri(0xff8141,mid+side,tip,knot);
                    m.Tri(0xff9e29,core,knot,mid-side);m.Tri(gold,knot,tip,mid-side);
                    m.Bar(sun,core,tip,.014f,0);
                }
                m.Bar(gold,core,V(0,-.59f,0),.041f,.014f);
                m.Point(sun,V(0,-.083f,.16f),.123f,.172f,.133f);
                m.Rim(gold,Vector3.zero,.716f,.025f,32);
                Arc(m,gold,V(0,-1.37f,0),.6f,.025f,24);
                for(int j=0;j<8;j++)m.Point(sun,Rad(.52f,45*j,-1.23f),.024f,.18f,.024f);
            }
            if(id==29)
            {
                Arc(m,jade,Vector3.zero,1.9f,.057f,60);
                Arc(m,ice,V(0,.036f,0),1.71f,.022f,52);
                for(int j=0;j<16;j++)
                {
                    float z=j*22.5f;
                    m.Tri(jade,Rad(1.49f,z),Rad(1.49f,z+12),Rad(.935f,z+16,.06f));
                    m.Point(ice,Rad(1.87f,z,.26f),.061f,.271f,.061f);
                }
                for(int j=0;j<4;j++)
                {
                    var p=Rad(.77f,j*90);
                    for(int t=1;t<=16;t++)
                    {
                        var q=Rad(.77f-t*.046f,j*90+t*7,.063f);
                        m.Bar(ice,p,q,.043f,.035f,4);p=q;
                    }
                }
            }
            if(id>=30&&id<=32)
            {
                const int lilac=0x1e29aff;
                int light=id==30?gold:id==31?ice:lilac;
                m.Rim(light,Vector3.zero,.739f,.03f,36);
                m.Rim(sun,Vector3.zero,.796f,.011f,36);
                Arc(m,light,V(0,-1.37f,0),.63f,.023f,30);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Bar(light,V(.27f*s,-.68f,0),V(.27f*s,-1.18f,0),.012f);
                    m.Point(sun,V(.27f*s,-1.18f,0),.04f,.102f,.04f);
                }
                if(id==30)
                {
                    m.Rim(gold,Vector3.zero,.283f,.048f,24);
                    m.Point(sun,Vector3.zero,.19f,.19f,.08f);
                    for(int j=0;j<12;j++)
                        m.Tri(gold,Pt(.38f,j*30-11),Pt(.38f,j*30+11),Pt(.61f,j*30));
                }
                if(id==31)
                {
                    var a=Pt(.556f,81);var b=a;
                    for(int j=1;j<=24;j++)
                    {
                        var s=Pt(.556f,81+237*j/24f);
                        var t=j==24?s:Pt(.483f,106+152*j/24f)+V(.223f,.101f,.033f);
                        m.Quad(ice,a,s,t,b);a=s;b=t;
                    }
                    m.Point(sun,V(.234f,.168f,.016f),.118f,.19f,.118f);
                }
                if(id==32)
                {
                    for(int j=0;j<5;j++)
                    {
                        var a=Pt(.25f,54+j*72);var b=Pt(.25f,126+j*72);
                        var tip=Pt(.65f,90+j*72);
                        m.Tri(lilac,a,tip,V(0,0,.12f));m.Tri(sun,b,tip,V(0,0,.12f));
                    }
                }
            }
            if(id==33)
            {
                Arc(m,sun,V(0,.076f,0),1.39f,.037f,52);
                for(int i=0;i<12;i++)
                {
                    m.Point(sun,Rad(1.39f,i*30,.079f),.062f,.093f,.062f);
                    m.Point(ice,Rad(1.78f,i*30,.134f),.029f,.076f,.029f);
                }
            }
            if(id==34)
            {
                for(int j=0;j<24;j++)
                {
                    var o=Rad(.89f,j*15,.3f*Mathf.Sin(j));
                    var f=Rad(.5f,j*15,.14f);
                    m.Bar(j%2==0?gold:ice,o,f,.032f,0);
                    m.Point(sun,o,.041f,.111f,.031f,V(j*15,j*15,15));
                }
                Arc(m,gold,Vector3.zero,.94f,.019f);
                Arc(m,ice,V(0,.09f,0),.79f,.029f);
            }
            if(id==35)
            {
                m.Rim(gold,Vector3.zero,1.45f,.027f,48);
                m.Rim(ice,Vector3.zero,1.565f,.014f,48);
                for(int k=0;k<30;k++)
                {
                    var tip=Pt(1.51f,k*12);
                    m.Point(k%3==0?gold:ice,tip,.041f,k%3==0?.18f:.063f,.046f,V(0,0,k*12-90));
                    if(k%3==0)m.Point(sun,tip,.121f,.037f,.042f,V(0,0,k*12-90));
                }
            }
            return m.Bake("潮痕 "+id,false);
        }
        internal Mesh SpiritArt(int id)
        {
            int[] colors={0x62ffe0,0xbaff7d,0x65c9ff,0xff592c,0xf9a3ec,0xad87ff,0xffe472};
            var m=new Carving();int col=colors[id];
            for(int j=0;j<14;j++)
            {
                float angle=360*j/14f;
                Vector3 p=Rad(.451f,angle,-.29f);
                switch(id)
                {
                    case 0:
                        Feather(m,sun,col,p,Rad(1.37f,angle+50,.42f),Rad(.116f,angle+136),.11f);break;
                    case 1:
                        for(int k=0;k<8;k++)
                            m.Bar(k%2==0?col:sun,Rad(.97f-.06f*k,angle+9*k,-.53f+.16f*k),
                                Rad(.91f-.06f*k,angle+9*(k+1),-.37f+.16f*k),.021f,.013f,4);
                        break;
                    case 2:
                        m.Point(col,Rad(.73f,angle,-.13f),.069f,j%2==0?.91f:.61f,.097f,V(8,angle,24));
                        m.Point(sun,Rad(.82f,angle,.412f),.037f,.23f,.057f);break;
                    case 3:
                        m.Bar(col,p,Rad(1.57f,angle,-.42f),.092f,.002f);
                        m.Point(gold,Rad(.84f,angle,.24f),.061f,.49f,.07f,V(angle,angle,24));break;
                    case 4:
                        m.Bar(col,p,Rad(1.17f,angle+23,1.68f),.024f,.002f);
                        m.Point(sun,p,.045f,.265f,.048f);break;
                    case 5:
                        m.Twig(col,.051f,p,Rad(.92f,angle+19,.42f),Rad(1,angle,.63f),Rad(1.69f,angle+31,1.04f));break;
                    case 6:
                        Feather(m,col,sun,p,Rad(1.19f,angle,.63f),Rad(.169f,angle+90),.05f);
                        m.Point(gold,Rad(.78f,angle,.94f),.034f,.092f,.034f);break;
                }
            }
            Arc(m,col,Vector3.zero,.755f,.018f);
            Arc(m,gold,V(0,-.34f,0),1.1f,.023f);
            return m.Bake("极意 "+id,false);
        }
    }
}
