using UnityEngine;

public static partial class FoeArt
{
    // Shared pivot spacing keeps armour pieces interchangeable at build time;
    // the mine foreman, tide sluice, smith, duellist, rider and phantom each
    // carry the object that tells the player how they attack.
    static void Knight(Doll d)
    {
        bool officer=d.id==2;
        int k=d.k;
        int shell=k==0?Oak:k==1?Jade:k==2?Rust:k==3?Amethyst:k==4?Cobalt:Silver;
        int edge=k==0?Gold:k==1?Patina:k==2?Bronze:k==3?Mauve:k==4?Silver:Smoke;
        int accent=d.tint;
        float w=officer?.492f:.356f;
        d.Rig(V(0,w+.131f,0),V(-w,.277f,0),V(w,.277f,0),
            V(0,.031f,w*.963f),V(0,.529f,-.384f),V(0,-.217f,0),w*.341f);
        var b=d.body;
        b.Armour(k==0?1:k==1?0:k==2?1:k==5?3:k==4?6:2,2,shell,Vector3.zero,12,Vector3.zero,V(0,-.489f,0),V(w,-.398f,.311f),
            V(w*.796f,-.114f,w*.717f),V(w*1.159f,.302f,w*.901f),V(w*.621f,w*.881f,w*.643f),V(0,w*.984f,0));
        b.Bar(Bark,V(0,-.223f,0),V(0,-.146f,0),w*.969f,w*.976f);
        b.Bar(edge,V(0,-.149f,0),V(0,-.119f,0),w*.978f,.956f*w);
        d.face.Gem(Ink,V(0,.069f,0),w*.789f,w*.918f,w*.74f);
        if(k==0)
        {
            d.face.Bar(Bronze,V(0,.206f,0),V(0,.347f,0),w*1.165f,w*.784f,8);
            d.face.Gem(Flame,V(0,.312f,w*.817f),.126f,.095f,.089f);
        }
        if(k==1)
        {
            d.face.Bar(Jade,V(0,.259f,0),V(0,.394f,0),w*1.12f,w*.633f,9);
            d.face.Twig(Spirit,.119f,V(0,.338f,0),V(.224f,.561f,0),V(-.033f,.688f,0),V(-.129f,.644f,0));
        }
        if(k==2 || k==5)
        {
            d.face.Bar(edge,V(0,.219f,0),V(0,.336f,0),w*.887f,w*.698f,8);
            for(int n=-2;n<=2;n++)d.face.Bar(shell,V(.086f*n,-.152f,w*.62f),V(.092f*n,.011f,w*.702f),.019f);
        }
        if(k==3 || k==4)
        {
            d.face.Gem(k==3?Pearl:Silver,V(0,.011f,w*.307f),w*.684f,w*.76f,w*.477f);
            d.face.Point(accent,V(0,.173f,w*.726f),.046f,.127f,.055f);
        }
        if(k==5 && officer)
            d.face.Lathe(Slate,V(0,.212f,0),13,Vector3.zero,V(0,0,0),V(.608f,.011f,.608f),V(0,.29f,0));
        if(officer)Medallion(d.halo,accent,.675f,10,edge);
        else d.halo.Point(edge,V(0,.58f,0),.121f,.194f,.059f);
        for(int s=-1;s<=1;s+=2)
        {
            var arm=s<0?d.a:d.b;
            float x=.336f*w*s;
            d.face.Point(k==3?Silk:accent,V(x,.051f,w*.697f),.124f,.04f,.055f,V(0,0,s*14));
            if(k==3 || k==4)
                Tooth(d.face,shell,edge,V(s*.197f,.204f,0),V(s*(k==3?.306f:.534f),.662f,-.179f),.12f,.079f);
            if(k==1 || k==5)
                Fray(d.face,shell,V(x,.182f,.017f),V(.33f*s,-.517f,-.295f),.064f,edge);
            b.Bar(Ink,V(.56f*w*s,-.339f,0),V(.71f*w*s,-d.h+.141f,0),.14f,.084f);
            b.Gem(Bark,V(.69f*w*s,-d.h+.129f,.064f),.141f,.12f,.218f);
            b.Point(edge,V(.68f*w*s,-d.h+.384f,.076f),.123f,.215f,.142f);
            d.trail.Point(edge,V(.693f*w*s,-.175f,.175f),.143f,.319f,.126f,V(0,0,s*12));
            arm.Gem(edge,Vector3.zero,w*.689f,w*.56f,w*.678f);
            arm.Bar(Ink,Vector3.zero,V(.143f*s,-.479f,.261f),.153f,.098f);
            arm.Gem(shell,V(.154f*s,-.472f,.253f),.157f,.182f,.162f);
            arm.Point(accent,V(.112f*s,-.329f,.341f),.038f,.135f,.03f);
        }
        if(k==0 || k==5)
        {
            // Plank shield bound in ore straps. The phantom's shield has a
            // hollow lantern in place of a wood boss.
            for(int j=-2;j<=2;j++)
            {
                float h=.595f-.099f*Mathf.Abs(j);
                d.a.Bar(shell,V(-.157f+j*.136f,-.41f-h,.389f),V(-.157f+j*.136f,-.41f+h,.389f),.093f,.086f,4);
            }
            d.a.Rim(edge,V(-.157f,-.412f,.487f),.307f,.022f);
            d.a.Point(accent,V(-.157f,-.412f,.512f),.145f,.243f,.12f);
            d.b.Bar(edge,V(.187f,-.961f,.213f),V(.179f,.305f,.309f),.061f);
            if(k==0)
            {
                d.b.Twig(Silver,.134f,V(.156f,.243f,.299f),V(.497f,.217f,.302f),V(.78f,-.084f,.299f));
                d.b.Bar(Gold,V(.151f,.241f,.305f),V(-.136f,.313f,.276f),.131f,.074f);
            }
            else Tooth(d.b,Pearl,edge,V(.199f,.011f,.308f),V(.72f,.989f,.452f),.109f,.074f);
        }
        if(k==1 || k==4)
        {
            d.b.Bar(edge,V(.181f,-1.171f,.172f),V(.266f,.781f,.452f),.056f);
            Tooth(d.b,Silver,accent,V(.266f,.713f,.453f),V(.295f,1.477f,.617f),.126f,.086f);
            for(int s=-1;s<=1;s+=2)
            {
                d.b.Twig(accent,.062f,V(.258f,.567f,.391f),V(.262f+s*.224f,.86f,.459f),V(.264f+.156f*s,1.109f,.543f));
                if(k==4)
                {
                    b.Twig(Silver,.116f,V(s*.376f,.266f,-.154f),V(s*.85f,.477f,-.314f),V(s*1.052f,1.02f,-.561f));
                    b.Point(Violet,V(s*.864f,.552f,-.305f),.067f,.167f,.091f,V(0,0,-s*27));
                }
            }
            d.a.Rim(edge,V(-.188f,-.409f,.41f),.316f,.041f);
            d.a.Point(accent,V(-.188f,-.409f,.406f),.168f,.236f,.071f);
        }
        if(k==2)
        {
            d.b.Bar(Bronze,V(.113f,-.746f,.177f),V(.741f,.303f,.397f),.071f);
            d.b.Bar(Ink,V(.407f,.325f,.35f),V(.976f,-.014f,.39f),.272f,.261f,8);
            d.b.Bar(Flame,V(.936f,.009f,.388f),V(.971f,-.012f,.389f),.277f);
            d.a.Gem(Rust,V(-.17f,-.559f,.304f),.236f,.246f,.198f);
            b.Bar(Bronze,V(-.212f,.155f,-.328f),V(-.282f,1.026f,-.386f),.164f,.134f);
            b.Point(Flame,V(-.289f,1.145f,-.391f),.151f,.302f,.159f);
        }
        if(k==3)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var arm=s<0?d.a:d.b;
                arm.Bar(Silk,V(.045f*s,-.668f,.19f),V(.29f*s,-.303f,.281f),.041f);
                Tooth(arm,Pearl,Plum,V(.29f*s,-.311f,.281f),V(1.152f*s,.436f,.542f),.082f,.055f);
                Fray(arm,Amethyst,V(.034f*s,.03f,0),V(.436f*s,-.75f,-.33f),.115f,Plum);
            }
        }
    }

    static void Scout(Doll d)
    {
        d.Rig(V(0,.204f,.247f),V(-.243f,.136f,0),V(.243f,.136f,0),
            V(0,-.079f,.311f),V(0,.133f,-.211f),V(0,0,-.372f),.11f);
        d.body.Gem(Slate,Vector3.zero,.358f,.295f,.507f);
        d.face.Gem(Bone,Vector3.zero,.236f,.248f,.306f);
        d.face.Bar(Gold,V(0,0,.218f),V(0,-.098f,.512f),.089f,.009f);
        d.halo.Rim(Gold,Vector3.zero,.386f,.019f);
        for(int s=-1;s<=1;s+=2)
        {
            d.face.Point(Ink,V(.126f*s,.055f,.215f),.088f,.048f,.047f,V(0,0,14*s));
            var wing=s<0?d.a:d.b;
            for(int j=0;j<5;j++)
                Tooth(wing,j%2==0?Silver:Ink,Gold,V(.123f*s*j,.076f*j,0),V((.446f+.176f*j)*s,-.571f+.304f*j,-.366f),.147f,.088f);
            d.trail.Point(Red,V(.101f*s,-.173f,-.276f),.164f,.429f,.118f,V(46,0,s*24));
        }
    }

    static void Crab(Doll d)
    {
        d.Rig(V(0,.028f,.236f),V(-.529f,.067f,.207f),V(.529f,.067f,.207f),
            V(0,-.076f,.611f),V(0,.186f,-.175f),V(0,-.145f,-.382f),.135f);
        d.body.Gem(Pine,V(0,.036f,0),.808f,.434f,.552f);
        d.body.Gem(Jade,V(0,.141f,-.046f),.661f,.381f,.54f);
        d.face.Gem(Ink,Vector3.zero,.427f,.215f,.344f);
        d.halo.Point(Gold,V(0,.231f,0),.227f,.257f,.051f);
        d.trail.Point(Silver,Vector3.zero,.384f,.158f,.172f);
        for(int s=-1;s<=1;s+=2)
        {
            d.face.Bar(Ink,V(.193f*s,.074f,.116f),V(.255f*s,.344f,.295f),.052f);
            d.face.Gem(Spirit,V(.255f*s,.344f,.295f),.077f,.083f,.072f);
            var claw=s<0?d.a:d.b;
            claw.Bar(Coral,Vector3.zero,V(.314f*s,.033f,.387f),.118f);
            claw.Gem(Coral,V(.318f*s,.041f,.447f),.249f,.238f,.23f);
            claw.Twig(Red,.134f,V(.314f*s,.033f,.487f),V(.311f*s,.177f,.641f),V(.262f*s,.081f,.798f));
            claw.Bar(Bone,V(.328f*s,-.08f,.557f),V(.336f*s,-.132f,.783f),.113f,0);
            for(int j=-1;j<=1;j++)
            {
                var knee=V(s*(.768f+.087f*(j+1)),0,j*.389f);
                d.body.Bar(Jade,V(.438f*s,-.18f,0),knee,.109f);
                d.body.Bar(Pine,knee,knee+V(s*.24f,-.631f,.127f),.099f,.023f);
            }
        }
    }

    static void Bubble(Doll d)
    {
        d.Rig(V(0,.119f,.145f),V(-.325f,.034f,0),V(.325f,.034f,0),
            V(0,-.114f,.404f),V(0,.285f,-.274f),V(0,-.349f,0),.138f);
        d.body.Gem(0x3989a8,Vector3.zero,.422f,.478f,.417f,Vector3.zero,11);
        d.halo.Rim(Aqua,Vector3.zero,.335f,.019f);
        d.face.Gem(Jade,Vector3.zero,.308f,.26f,.302f);
        for(int s=-1;s<=1;s+=2)
        {
            d.face.Point(Spirit,V(.114f*s,.058f,.269f),.05f,.098f,.023f);
            var a=s<0?d.a:d.b;
            for(int j=0;j<4;j++)
            {
                float r=.161f-.031f*j;
                a.Gem(j%2==0?Patina:Spirit,V((.058f+.138f*j)*s,.036f*j*j,0),r,r,r);
                d.trail.Point(j%2==0?Patina:Silver,V(.135f*s,-.127f,.141f*j-.221f),.058f,.254f,.078f,V(j*11,0,-19*s));
            }
        }
    }

    static void Slag(Doll d)
    {
        d.Rig(V(0,.081f,.173f),V(-.42f,.015f,0),V(.42f,.015f,0),
            V(0,-.065f,.493f),V(0,.25f,-.091f),V(0,-.407f,0),.152f);
        d.body.Gem(Ember,Vector3.zero,.446f,.507f,.431f);
        d.face.Gem(Smoke,Vector3.zero,.45f,.327f,.322f,V(0,0,-13));
        for(int n=0;n<8;n++)
        {
            var off=Polar(n*45f,.372f);
            d.body.Gem(n%2==0?Coal:Rust,off+V(0,-.119f+.174f*(n%3),0),.254f,.267f,.253f);
            d.trail.Gem(Bark,off*.8f,.204f,.242f,.145f);
        }
        d.halo.Point(Flame,V(0,.389f,0),.174f,.371f,.16f,V(-22,0,-17));
        for(int s=-1;s<=1;s+=2)
        {
            d.face.Point(Light,V(.151f*s,.046f,.282f),.093f,.041f,.041f);
            (s<0?d.a:d.b).Gem(Coal,V(.186f*s,.089f,0),.219f,.3f,.271f);
        }
    }

    static void Oven(Doll d)
    {
        d.Rig(V(0,.221f,.19f),V(-.393f,.186f,0),V(.393f,.186f,0),
            V(0,-.138f,.492f),V(0,.26f,-.268f),V(0,-.68f,0),.176f);
        d.body.Bar(Slate,V(0,-1.054f,0),V(0,.273f,0),.541f,.267f,8);
        d.face.Bar(Rust,V(0,0,-.308f),V(0,0,.457f),.415f,.298f,9);
        d.face.Bar(Ember,V(0,0,.452f),V(0,0,.474f),.21f);
        d.face.Rim(Gold,V(0,0,.459f),.278f,.04f);
        d.halo.Rim(Bronze,Vector3.zero,.612f,.082f);
        d.trail.Bar(Bronze,V(0,-.109f,0),V(0,.076f,0),.537f);
        for(int s=-1;s<=1;s+=2)
        {
            var pipe=s<0?d.a:d.b;
            pipe.Bar(Coal,V(0,-.424f,0),V(.1f*s,.52f,0),.172f,.139f);
            pipe.Bar(Flame,V(.1f*s,.52f,0),V(.1f*s,.579f,0),.131f);
        }
    }

    static void Hound(Doll d)
    {
        d.Rig(V(0,.231f,.527f),V(-.228f,-.06f,.372f),V(.228f,-.06f,.372f),
            V(0,.084f,.557f),V(0,.157f,-.453f),V(0,.129f,-.615f),.137f);
        d.body.Gem(Coal,Vector3.zero,.362f,.404f,.747f);
        d.face.Gem(Amethyst,Vector3.zero,.316f,.351f,.364f);
        d.face.Point(Silver,V(0,-.063f,.339f),.185f,.161f,.271f);
        d.halo.Point(Mauve,V(0,.115f,0),.174f,.353f,.179f);
        d.trail.Twig(Amethyst,.143f,Vector3.zero,V(.29f,.285f,-.276f),V(.539f,.843f,-.633f));
        for(int s=-1;s<=1;s+=2)
        {
            d.face.Point(Plum,V(.153f*s,.039f,.305f),.104f,.054f,.055f,V(0,0,24*s));
            d.face.Point(Ink,V(.195f*s,.302f,-.038f),.147f,.312f,.116f,V(-19,0,-22*s));
            d.body.Bar(Ink,V(.237f*s,-.031f,-.388f),V(.314f*s,-.74f,-.441f),.154f,.046f);
            (s<0?d.a:d.b).Bar(Smoke,Vector3.zero,V(.061f*s,-.697f,.17f),.133f,.038f);
        }
    }

    static void Orb(Doll d)
    {
        int glow=d.c==6?Violet:White;
        d.Rig(V(0,.141f,.088f),V(-.273f,0,0),V(.273f,0,0),
            V(0,0,.332f),V(0,0,-.069f),V(0,-.187f,0),.171f);
        d.body.Gem(Cobalt,Vector3.zero,.324f,.342f,.325f);
        d.face.Point(Silver,V(0,.165f,0),.119f,.24f,.157f);
        Medallion(d.halo,glow,.564f,8,Gold);
        d.trail.Point(glow,V(0,-.187f,0),.109f,.257f,.105f);
        for(int s=-1;s<=1;s+=2)
        {
            var fin=s<0?d.a:d.b;
            fin.Twig(glow,.073f,V(0,-.051f,0),V(.171f*s,.082f,0),V(.319f*s,.567f,0));
            fin.Point(Silver,V(.15f*s,.201f,0),.11f,.309f,.128f,V(0,0,-17*s));
        }
    }
}

