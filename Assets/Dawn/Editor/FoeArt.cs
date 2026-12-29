using UnityEngine;
using UnityEditor;
using UdonSharpEditor;
using System.IO;

public static partial class FoeArt
{
    public static void Build(Quest q)
    {
        var clips=ForgeChimes();
        var root=Pivot(null,"林庭 · 守护者",Vector3.zero);
        string[] titles={"试剑木桩","枝偶","孢囊","树壳守卫","孢囊","苔甲兽","缠根鹿王","枝偶"};
        Vector3[] at={V(-11,0,5),V(2,0,66),V(-4,0,71),V(-6,0,87),V(0,-4,80),
                    V(9,0,88),V(14,0,114),V(11,0,116)};
        int[] life={100,59,50,362,55,98,1290,60};
        int[] stance={110,55,40,116,40,74,144,55};
        float[] radius={4.5f,5.65f,6.85f,6.75f,6.6f,5.8f,11f,11f};
        float[] height={1.22f,.96f,.94f,1.39f,.94f,.71f,1.54f,.96f};
        for(int i=0;i<8;i++)
        {
            Transform actor=Pivot(root,titles[i]+" · "+i,at[i]);
            actor.localRotation=Quaternion.Euler(0,180,0);
            var f=actor.gameObject.AddUdonSharpComponent<GroveFoe>();
            q.foes[i]=f; f.id=i; f.title=titles[i]; f.home=at[i]; f.q=q;
            f.zone=radius[i]; f.vitality=life[i]; f.resistance=stance[i]; f.height=height[i];
            f.rig=Pivot(actor,"骨架",Vector3.zero).gameObject;
            f.voice=actor.gameObject.AddComponent<AudioSource>();
            f.voice.playOnAwake=false; f.voice.volume=.59f; f.voice.spatialBlend=1f;
            f.voice.rolloffMode=AudioRolloffMode.Linear; f.voice.minDistance=3f; f.voice.maxDistance=21f;
            f.voice.dopplerLevel=0f; f.sounds=clips;
            if(i==6) Deer(f);
            else if(i==4 || i==2) Bud(f);
            else if(i==5) Armadillo(f);
            else CarveGuard(f);
            CreateMagic(f);
            f.rig.SetActive(i==0 || i==6);
        }
    }

    static void Body(GroveFoe f,Vector3 at,Vector3 head,Vector3 lantern,int limbs)
    {
        f.trunk=Pivot(f.rig.transform,"身躯",at);
        f.head=Pivot(f.trunk,"面具",head);
        f.limbs=new Transform[limbs];
        f.heart=Pivot(f.trunk,"灯核",lantern);
        var lamp=new Carving();
        float r=f.id==6?.26f:f.id==3?.205f:.128f;
        lamp.Rim(Bronze,Vector3.zero,r,.17f*r);
        lamp.Rim(Gold,V(0,0,.045f),r*.94f,.075f*r);
        lamp.Point(Light,V(0,0,.079f),r*.5f,r*.91f,r*.62f);
        lamp.Point(White,V(0,.06f,.113f),r*.36f,r*.44f,r*.51f);
        lamp.Hang(f.heart);
    }

    static void CarveGuard(GroveFoe f)
    {
        bool wooden=f.id==0, heavy=f.id==3;
        Body(f,V(0,1.03f,0),V(0,.42f,.07f),V(0,.01f,.305f),2);
        var coat=new Carving();
        if(heavy) f.rig.transform.localScale=Vector3.one*1.42f;
        if(wooden)
        {
            coat.Bar(Oak,V(0,-1,0),V(0,.53f,0),.128f);
            coat.Bar(Bark,V(0,-1.01f,0),V(0,-.76f,0),.47f,.29f,9);
            coat.Bar(Gold,V(0,-.82f,0),V(0,-.76f,0),.32f);
            for(int j=0;j<12;j++){
                float a=Mathf.PI*j/6;
                coat.Bar(Gold,V(.32f*Mathf.Sin(a),-.97f,.32f*Mathf.Cos(a)),V(.45f*Mathf.Sin(a),-.98f,.45f*Mathf.Cos(a)),.018f);
            }
            for(int j=0;j<3;j++) coat.Rim(j==2?Light:Gold,V(0,.02f,.266f),.35f-j*.1f,.018f);
        }
        else
        {
            for(int s=-1;s<=1;s+=2)
            {
                coat.Bar(Oak,V(.14f*s,-.27f,0),V(.22f*s,-.72f,-.058f),.119f,.081f);
                coat.Bar(Bronze,V(.22f*s,-.55f,-.046f),V(.22f*s,-.635f,-.05f),.132f);
                coat.Bar(Bark,V(.22f*s,-.71f,-.058f),V(.246f*s,-.936f,.06f),.109f,.125f);
                coat.Gem(Ink,V(.24f*s,-.944f,.08f),.159f,.127f,.237f);
                coat.Gem(Moss,V(.28f*s,.314f,-.13f),.211f,.205f,.23f);
                coat.Point(Jade,V(.227f*s,-.25f,.206f),.145f,.327f,.106f,V(0,0,23*s));
            }
        }
        coat.Lathe(wooden?Oak:Ink,Vector3.zero,9,Vector3.zero,V(0,-.46f,0),V(.27f,-.385f,.208f),V(.432f,.21f,.283f),V(.218f,.334f,.242f),V(0,.35f,0));
        for(int j=0;j<4;j++) coat.Bar(j==3 ? Gold : Bronze,V(0,-.322f+.033f*j,0),V(0,-.302f+.033f*j,0),.331f);
        for(int s=-1;s<=1;s+=2)
        {
            coat.Bar(heavy?Gold:Oak,V(.31f*s,.29f,.11f),V(.133f*s,-.03f,.274f),.069f,.046f);
            var hand=new Carving();
            Transform pivot=Pivot(f.trunk,"枝臂",V(.39f*s,.182f,0));
            f.limbs[(s+1)/2]=pivot;
            hand.Bar(Oak,V(0,0,0),V(.176f*s,-.513f,.087f),.125f,.076f);
            hand.Gem(heavy?Jade:Bronze,Vector3.zero,.21f,.209f,.26f);
            hand.Bar(Gold,V(.117f*s,-.349f,.063f),V(.139f*s,-.406f,.07f),.139f);
            hand.Gem(Bark,V(.182f*s,-.53f,.097f),.132f,.16f,.161f);
            if(s<0)
            {
                hand.Bar(Oak,V(.192f*s,-.56f,-.097f),V(.192f*s,-.48f,.766f),.045f);
                hand.Bar(Gold,V(.192f*s,-.5f,.53f),V(.192f*s,-.49f,.606f),.076f);
                hand.Twig(heavy?Gold:Oak,.108f,V(.192f*s,-.48f,.575f),V(.19f*s,-.39f,.962f),V(.14f*s,.047f,1.16f));
                hand.Twig(Oak,.065f,V(.19f*s,-.39f,.86f),V(.36f*s,-.37f,1.048f),V(.41f*s,-.299f,1.29f));
                hand.Point(Light,V(.151f*s,-.054f,1.138f),.052f,.146f,.044f,V(14,0,0));
            }
            else if(heavy)
            {
                hand.Gem(Pine,V(.013f,-.38f,.296f),.468f,.77f,.197f);
                hand.Rim(Gold,V(.013f,-.38f,.396f),.378f,.036f);
                hand.Point(Bronze,V(.013f,-.38f,.465f),.25f,.59f,.105f);
                hand.Point(Ember,V(.013f,-.38f,.538f),.123f,.24f,.043f);
                for(int j=-1;j<=1;j++)
                    hand.Twig(Oak,.096f,V(j*.146f,-.1f,.258f),V(j*.239f,.168f,.252f),V(j*.314f,.469f-.171f*Mathf.Abs(j),.296f));
            }
            hand.Hang(pivot);
        }
        coat.Hang(f.trunk);
        var mask=new Carving();
        mask.Gem(wooden?Bark:Pine,V(0,.085f,0),.344f,.369f,.277f);
        mask.Gem(wooden?Oak:Bone,V(0,.034f,.14f),.281f,.315f,.172f);
        mask.Point(Gold,V(0,.114f,.311f),.052f,.138f,.05f);
        for(int s=-1;s<=1;s+=2)
        {
            mask.Point(Bark,V(.137f*s,.023f,.28f),.127f,.067f,.048f,V(0,0,19*s));
            mask.Point(wooden?Spirit:Ember,V(.137f*s,.027f,.315f),.077f,.026f,.018f,V(0,0,19*s));
            mask.Twig(wooden?Oak:Gold,.082f,V(.196f*s,.22f,0),V(.34f*s,.398f,0),V(.406f*s,.698f,-.07f));
            mask.Twig(Gold,.057f,V(.343f*s,.422f,0),V(.548f*s,.482f,-.05f),V(.615f*s,.635f,-.08f));
            mask.Point(Moss,V(.257f*s,.403f,-.073f),.115f,.215f,.065f,V(0,0,-33*s));
        }
        mask.Hang(f.head);
    }

    static void Bud(GroveFoe f)
    {
        Body(f,V(0,.83f,0),V(0,.25f,0),V(0,.048f,.34f),0);
        var stalk=new Carving();
        stalk.Bar(Pine,V(0,-.79f,0),V(0,.237f,0),.13f,.215f);
        for(int j=0;j<8;j++)
        {
            float a=j*Mathf.PI/4;
            stalk.Point(j%2==0?Moss:Jade,V(.36f*Mathf.Sin(a),-.45f,.36f*Mathf.Cos(a)),.146f,.59f,.115f,V(54,45*j,0));
        }
        stalk.Gem(Pine,V(0,-.025f,0),.365f,.41f,.346f);
        stalk.Hang(f.trunk);
        var cap=new Carving();
        cap.Lathe(Red,V(0,.025f,0),13,V(-7,0,8),V(0,-.16f,0),V(.61f,-.08f,.61f),V(.69f,.01f,.69f),V(.49f,.39f,.49f),V(0,.57f,0));
        cap.Gem(Gold,V(0,.523f,0),.163f,.157f,.157f);
        for(int j=0;j<9;j++)
        {
            float a=j*2*Mathf.PI/9;
            cap.Gem(j%2==0?Light:Bone,V(.536f*Mathf.Sin(a),.202f,.536f*Mathf.Cos(a)),.079f,.06f,.088f);
        }
        cap.Hang(f.head);
    }

    static void Armadillo(GroveFoe f)
    {
        Body(f,V(0,.625f,0),V(0,0,.56f),V(0,.055f,.83f),4);
        var shell=new Carving();
        shell.Gem(Bark,V(0,.035f,-.079f),.64f,.517f,.896f);
        for(int j=0;j<5;j++)
        {
            float z=-.636f+j*.266f, r=.65f-.046f*Mathf.Abs(2-j);
            shell.Gem(j%2==0?Jade:Pine,V(0,.195f,z),r,r*.86f,.314f,V(14,0,0),10);
            shell.Point(Moss,V(0,.696f,z),.182f,.23f,.123f,V(-39,0,0));
            for(int s=-1;s<=1;s+=2) shell.Point(Gold,V(r*.86f*s,.315f,z),.061f,.231f,.031f,V(19,0,24*s));
        }
        shell.Hang(f.trunk);
        var helmet=new Carving();
        helmet.Gem(Ink,Vector3.zero,.408f,.37f,.344f);
        for(int s=-1;s<=1;s+=2)
        {
            helmet.Point(Ember,V(.233f*s,.079f,.276f),.099f,.046f,.046f,V(0,0,12*s));
            helmet.Twig(Bone,.109f,V(.235f*s,-.14f,.168f),V(.319f*s,-.19f,.4f),V(.412f*s,.07f,.486f));
        }
        helmet.Hang(f.head);
        for(int i=0;i<4;i++)
        {
            int sign=i%2==0?1:-1;
            f.limbs[i]=Pivot(f.trunk,"甲足",V(.476f*sign,-.088f,i<2?.322f:-.385f));
            var foot=new Carving();
            foot.Bar(Ink,Vector3.zero,V(.264f*sign,-.174f,0),.108f);
            foot.Bar(Bronze,V(.264f*sign,-.174f,0),V(.281f*sign,-.541f,.055f),.117f,.042f);
            foot.Hang(f.limbs[i]);
        }
    }
}

