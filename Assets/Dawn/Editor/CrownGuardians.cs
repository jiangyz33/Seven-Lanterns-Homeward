using UnityEngine;

public static partial class FoeArt
{
    // Basalt falcon. Each priming pose lifts one wing for a feint and both
    // wings before the dive. The chipped right primary exposes a gold shaft.
    static void Gryphon(Doll d)
    {
        d.Rig(V(0,.784f,.626f),V(-.599f,.267f,.07f),V(.599f,.267f,.07f),
            V(0,.009f,.815f),V(0,.85f,-.84f),V(0,.108f,-.73f),.287f);
        var b=d.body;var s=d.face;
        b.Gem(Slate,V(0,.046f,-.262f),.886f,.927f,1.367f,V(17,0,0),10);
        b.Armour(1,4,0xb06e3f,V(0,.134f,.244f),16,Vector3.zero,
            V(0,-.953f,0),V(.605f,-.458f,.488f),V(.766f,0,.618f),V(.608f,.459f,.49f),V(0,.953f,0));
        b.Bar(Smoke,V(0,.197f,.127f),V(0,.728f,.666f),.736f,.459f,8);
        s.Gem(Bone,Vector3.zero,.572f,.503f,.691f,V(16,0,0),9);
        s.Point(Gold,V(0,.233f,.391f),.18f,.343f,.245f,V(-27,0,0));
        s.Point(Light,V(0,.288f,.542f),.079f,.232f,.085f,V(-22,0,0));
        s.Bar(Gold,V(0,-.081f,.372f),V(0,-.227f,.989f),.253f,.097f,5);
        s.Bar(Bronze,V(0,-.216f,.967f),V(0,-.457f,.965f),.111f,0,5);
        s.Bar(Ink,V(0,-.287f,.363f),V(0,-.34f,.91f),.119f,.052f,5);
        Medallion(d.halo,Light,1.166f,12,Bronze);
        for(int sign=-1;sign<=1;sign+=2)
        {
            var sgn=(float)sign;
            var wing=sign<0 ? d.a : d.b;
            s.Point(Ink,V(.293f*sgn,.032f,.508f),.25f,.123f,.14f,V(0,28*sgn,19*sgn));
            s.Point(Light,V(.304f*sgn,.031f,.63f),.108f,.055f,.052f,V(0,0,19*sgn));
            s.Twig(Bronze,.088f,V(.131f*sgn,.119f,.636f),V(.544f*sgn,.304f,.29f),V(.903f*sgn,.501f,-.253f));
            for(int n=0;n<4;n++)
            {
                float x=(.48f-.096f*n)*sgn;
                Tooth(s,n%2==0?White:Bone,Gold,V(x,.18f,.046f),V(x*1.73f,.586f+n*.09f,-.656f),.117f,.066f);
                Tooth(b,n%2==0?Bone:Gold,Bronze,V(.44f*sgn,.598f,.61f-.146f*n),V((.526f+n*.108f)*sgn,-.29f+n*.088f,.77f-.188f*n),.243f,.084f);
            }
            var hip=V(.443f*sgn,-.338f,.062f);var toe=V(.451f*sgn,-1.332f,.342f);
            b.Bar(Smoke,hip,V(.619f*sgn,-.89f,-.167f),.272f,.141f);
            b.Bar(Bronze,V(.619f*sgn,-.89f,-.167f),toe,.142f,.081f);
            b.Gem(Gold,toe,.158f,.1f,.215f);
            for(int n=-1;n<=1;n++) b.Twig(Gold,.066f,toe,V(toe.x+.111f*n,-1.374f,.625f),V(toe.x+.173f*n,-1.593f,.768f));
            wing.Sleeve(3,2,Bronze,Vector3.zero,V(1.69f*sgn,1.027f,-.26f),.214f,.09f,12);
            wing.Bar(Gold,V(1.607f*sgn,1.005f,-.226f),V(3.55f*sgn,1.36f,-.565f),.119f,.005f);
            for(int n=0;n<8;n++)
            {
                float u=n/7f;
                var shoulder=V((.12f+1.46f*u)*sgn,.223f+.749f*u,-.319f*u);
                var tip=V((1.24f+2.75f*u)*sgn,-1.36f+2.94f*u,-.864f-.228f*u);
                if(sign>0 && n==4)
                {
                    wing.Bar(Light,shoulder,tip,.027f,.011f);
                    tip=Vector3.Lerp(shoulder,tip,.47f);
                }
                wing.Quill(4,n%3==0?Silver:Slate,shoulder,tip,.341f,.119f);
                var lip=Vector3.Lerp(shoulder,tip,.81f);
                Tooth(wing,Gold,Bronze,lip,tip,.124f,.064f);
                shoulder.z+=.201f;
                Tooth(wing,n%2==0?Bronze:Gold,n%3==0?Red:Oak,shoulder,Vector3.Lerp(shoulder,tip,.53f),.274f,.135f);
                wing.Point(Light,shoulder,.048f,.124f,.052f,V(0,0,-39*sgn));
            }
            for(int j=0;j<3;j++)Tooth(d.trail,j==0?Bone:Red,Bronze,Vector3.zero,V(sgn*(.315f+.344f*j),-.723f+j*.266f,-1.697f),.208f,.134f);
        }
    }

    // A tide bell suspended in a cage of blue ribs. The two sets of flexible
    // tentacles counter-rotate and separate as the shield opens.
    static void Medusa(Doll d)
    {
        d.Rig(V(0,.295f,0),V(0,.15f,0),V(0,.15f,0),V(0,-.207f,.666f),V(0,.659f,-.831f),V(0,.026f,0),.273f);
        d.body.Lathe(Azure,Vector3.zero,13,Vector3.zero,V(0,-.523f,0),V(.58f,-.523f,.58f),V(.434f,.215f,.434f),V(0,.354f,0));
        d.body.Gem(Spirit,V(0,-.636f,0),.224f,.26f,.224f);
        var crown=d.face;
        crown.Armour(0,4,0x386899,Vector3.zero,16,Vector3.zero,V(0,-.201f,0),V(1.302f,-.086f,1.302f),
            V(1.38f,.122f,1.38f),V(1.092f,.664f,1.092f),V(.645f,.978f,.645f),V(0,1.072f,0));
        crown.Bar(Spirit,V(0,1.024f,0),V(0,1.24f,0),.323f,.093f,9);
        crown.Point(Aqua,V(0,1.346f,0),.153f,.291f,.148f);
        Medallion(d.halo,Aqua,1.478f,32,Jade);
        for(int k=0;k<16;k++)
        {
            float a=22.5f*k;
            var outwards=Polar(a,1);
            var p1=outwards*1.373f+Vector3.up*.142f;
            var p2=outwards*1.1f+Vector3.up*.698f;
            var p3=outwards*.615f+Vector3.up*1.008f;
            crown.Bar(k%2==0?Spirit:Silver,p1,p2,.036f,.027f);
            crown.Bar(k%2==0?Aqua:Silver,p2,p3,.029f,.026f);
            crown.Bar(Silver,p3,Vector3.up*1.111f,.026f,0);
            crown.Gem(k%2==0?Jade:Patina,outwards*1.243f,.282f,.238f,.241f,V(28,a,0));
            crown.Point(Spirit,p1+outwards*.128f,.084f,.211f,.075f,V(-22,a,0));
            if(k%2==0)d.trail.Point(Pearl,outwards*.93f-Vector3.up*.21f,.175f,.338f,.134f,V(20,a,0));
            if(k==0 || k==1 || k==15)continue;
            var line=k%2==0?d.a:d.b;
            var color=k%2==0?Jade:Azure;
            var first=outwards*1.208f;
            for(int t=1;t<=5;t++)
            {
                var off=Polar(a+16f*Mathf.Sin(t*.92f+k),1.311f+.195f*Mathf.Sin(2.36f*t+k));
                var end=off+V(0,-t*(.269f+.052f*(k%3)),0);
                line.Bar(color,first,end,.094f-.009f*t,.087f-.01f*t,6);
                if(t%2==0)line.Gem(Spirit,end,.06f,.095f,.06f);
                first=end;
            }
            line.Point(k%2==0?Spirit:Aqua,first,.116f,.23f,.105f);
        }
    }

    // An immobile forge housing with two independent, reciprocating hammers.
    static void Smith(Doll d)
    {
        d.Rig(V(0,1.108f,.344f),V(-1.36f,.652f,.04f),V(1.36f,.652f,.04f),
            V(0,.062f,1.098f),V(0,1,-.971f),V(0,-1.022f,0),.459f);
        var b=d.body;
        b.Armour(1,4,Coal,Vector3.zero,12,Vector3.zero,V(0,-1.91f,0),V(1.652f,-1.91f,1.41f),
            V(1.56f,-1.602f,1.27f),V(.951f,-1.337f,.874f),V(1.287f,.566f,1.124f),V(.99f,.93f,.861f),V(0,.93f,0));
        for(int k=0;k<5;k++)
        {
            float y=-1.581f+.437f*k;
            float width=k==0?1.53f:1.096f+.081f*k;
            b.Bar(k%2==0?Rust:Bronze,V(0,y,0),V(0,y+.105f,0),width,width,12);
            b.Bar(Flame,V(0,y+.109f,0),V(0,y+.131f,0),width,width,12);
        }
        Medallion(d.halo,Flame,1.26f,20,Bronze);
        d.face.Gem(Slate,V(0,.128f,0),.835f,.551f,.815f);
        d.face.Bar(Bronze,V(0,.413f,0),V(0,.572f,0),.865f,.591f,8);
        d.face.Bar(Flame,V(-.506f,.174f,.612f),V(.506f,.174f,.612f),.09f);
        d.face.Point(Gold,V(0,.189f,.774f),.117f,.33f,.145f);
        for(int n=0;n<11;n++)
        {
            Vector3 p=Polar(n*360f/11,1.28f);
            d.trail.Point(n%2==0?Rust:Gold,p,.252f,.441f,.235f);
        }
        for(int s=-1;s<=1;s+=2)
        {
            var arm=s<0?d.a:d.b;
            for(int k=0;k<2;k++)
            {
                float x=(.892f+.427f*k)*s, y=2.036f-.438f*k, z=-.786f-.29f*k;
                b.Bar(Slate,V(x,.37f,z),V(x,y,z),.314f,.207f,8);
                b.Bar(Rust,V(x,y-.226f,z),V(x,y+.03f,z),.288f,.342f,8);
                b.Bar(Flame,V(x,y+.035f,z),V(x,y+.098f,z),.262f,.203f,8);
                b.Point(Ember,V(x,y+.242f,z),.237f,.369f,.216f,V(-22,0,0));
            }
            b.Gem(Rust,V(.777f*s,.268f,.576f),.549f,.577f,.516f);
            for(int k=0;k<4;k++)
                b.Bar(Gold,V(.72f*s,.553f-.189f*k,1.047f),V(1.086f*s,.528f-.166f*k,.86f),.033f);
            arm.Gem(Bronze,Vector3.zero,.623f,.615f,.664f);
            arm.Gem(Slate,V(.21f*s,0,.042f),.611f,.59f,.63f);
            arm.Rim(Flame,V(.153f*s,0,.61f),.328f,.041f);
            arm.Point(Gold,V(.153f*s,0,.65f),.195f,.245f,.081f);
            arm.Bar(Rust,V(.19f*s,0,0),V(.563f*s,-1.16f,.193f),.271f,.205f);
            for(int k=-1;k<=1;k++)
                arm.Bar(Silver,V((.08f+.19f*k)*s,-.19f,.168f),V((.53f+.19f*k)*s,-1.248f,.365f),.064f);
            var head=V(.553f*s,-1.512f,.389f);
            arm.Sleeve(1,2,Coal,head+V(0,-.501f,0),head+V(0,.49f,0),.631f,.522f,8);
            arm.Bar(Rust,head+V(0,-.477f,0),head+V(0,-.254f,0),.655f,.655f,8);
            arm.Bar(Flame,head+V(0,-.519f,0),head+V(0,-.465f,0),.659f,.659f,8);
            for(int k=-1;k<=1;k++)
                arm.Gem(Gold,head+V(.261f*k,.113f,.56f-.066f*Mathf.Abs(k)),.071f,.081f,.056f);
        }
    }

    // Six silk blades orbit the dancer's waist. The left hand carries an open
    // folding fan, the right a narrow sword with the same crescent hilt.
    static void Dancer(Doll d)
    {
        d.Rig(V(0,.693f,.035f),V(-.414f,.385f,0),V(.414f,.385f,0),
            V(0,.065f,.383f),V(0,.754f,-.287f),V(0,-.206f,0),.165f);
        var b=d.body;
        b.Armour(2,2,Cobalt,Vector3.zero,10,Vector3.zero,V(0,-.389f,0),V(.468f,-.352f,.36f),V(.259f,-.066f,.232f),
            V(.479f,.382f,.348f),V(.164f,.519f,.169f),V(0,.533f,0));
        b.Bar(Gold,V(0,-.173f,0),V(0,-.127f,0),.354f,.342f);
        b.Bar(Mauve,V(0,-.228f,0),V(0,-.175f,0),.381f,.364f);
        d.face.Gem(0x211734,V(0,.171f,-.082f),.435f,.523f,.411f);
        d.face.Gem(Pearl,V(0,.083f,.167f),.337f,.453f,.224f);
        d.face.Point(Plum,V(0,.205f,.399f),.05f,.111f,.043f);
        d.face.Point(Silk,V(0,-.123f,.334f),.057f,.024f,.036f);
        d.trail.Mantle(2,Mauve,.418f,1.107f,.491f,Gold);
        Medallion(d.halo,Plum,.783f,12,Mauve);
        Crescent(d.halo,Gold,.902f,.62f,164,203);
        for(int j=0;j<2;j++)
        {
            int s=j*2-1;
            var hand=j==0?d.a:d.b;
            d.face.Point(Smoke,V(.159f*s,.071f,.349f),.146f,.035f,.064f,V(0,0,14*s));
            d.face.Point(Plum,V(.16f*s,.079f,.396f),.066f,.013f,.03f,V(0,0,14*s));
            d.face.Gem(Amethyst,V(.313f*s,.424f,-.19f),.208f,.292f,.201f,V(0,0,-32*s));
            d.face.Bar(Gold,V(.094f*s,.412f,-.158f),V(.637f*s,.649f,-.151f),.024f);
            d.face.Point(Plum,V(.623f*s,.648f,-.151f),.057f,.134f,.054f);
            for(int k=0;k<3;k++)Fray(d.trail,k==1?Silk:Amethyst,V((.161f+.107f*k)*s,0,.147f-.148f*k),
                V(s*(.381f+.521f*k),-1.017f+.18f*k,-.218f-.404f*k),.163f,Gold);
            b.Bar(Silver,V(.164f*s,-.23f,0),V(.244f*s,-1.073f,.076f),.129f,.085f);
            b.Gem(Smoke,V(.245f*s,-1.169f,.095f),.12f,.236f,.146f);
            hand.Bar(Pearl,Vector3.zero,V(.62f*s,-.197f,.329f),.123f,.064f);
            hand.Gem(Amethyst,Vector3.zero,.226f,.215f,.239f);
            Fray(hand,Mauve,V(.231f*s,-.09f,.105f),V(1.164f*s,-.877f,-.26f),.203f,Gold);
            hand.Gem(Gold,V(.623f*s,-.194f,.328f),.124f,.11f,.122f);
        }
        Vector3 fan=V(-.612f,-.184f,.321f);
        for(int j=0;j<12;j++)
        {
            float angle=(108f+j*10f)*Mathf.Deg2Rad;
            float next=angle+10*Mathf.Deg2Rad;
            Vector3 x=V(Mathf.Cos(angle),Mathf.Sin(angle),0),y=V(Mathf.Cos(next),Mathf.Sin(next),0);
            d.a.Quad(j%2==0?Amethyst:Mauve,fan+x*.217f,fan+x*1.025f,fan+y*1.025f,fan+y*.217f);
            d.a.Pleat(2,j/12f,(j+1)/12f);
            d.a.Bar(Gold,fan,fan+x*1.105f,.011f);
            d.a.Bar(Plum,fan+x*1.04f,fan+y*1.04f,.019f);
        }
        d.b.Bar(Cobalt,V(.376f,-.297f,.289f),V(.876f,.036f,.374f),.062f);
        Tooth(d.b,Pearl,Plum,V(.815f,-.04f,.357f),V(2.047f,1.053f,.558f),.084f,.063f);
        d.b.Rim(Gold,V(.845f,-.012f,.354f),.153f,.021f);
    }

    static void Crescent(Carving c,int fill,float radius,float inner,float angle,float arc)
    {
        for(int j=0;j<32;j++)
        {
            float t=j/32f,u=(j+1)/32f;
            float a=(angle+t*arc)*Mathf.Deg2Rad,b=(angle+u*arc)*Mathf.Deg2Rad;
            Vector3 p=V(Mathf.Cos(a),Mathf.Sin(a),0),q=V(Mathf.Cos(b),Mathf.Sin(b),0);
            float r1=Mathf.Lerp(radius,inner,Mathf.Sin(t*Mathf.PI)),r2=Mathf.Lerp(radius,inner,Mathf.Sin(u*Mathf.PI));
            c.Quad(fill,p*r1,p*radius,q*radius,q*r2);
        }
    }

    static void Herald(Doll d)
    {
        d.Rig(V(0,.715f,.032f),V(-.603f,.44f,0),V(.603f,.44f,0),
            V(0,.129f,.594f),V(0,.673f,-.772f),V(0,-.202f,0),.263f);
        d.body.Armour(6,3,Cobalt,V(0,.036f,0),18,Vector3.zero,
            V(0,-.956f,0),V(.577f,-.459f,.475f),V(.73f,0,.601f),V(.576f,.457f,.476f),V(0,.956f,0));
        d.body.Gem(Slate,V(0,.275f,-.132f),.852f,.621f,.542f);
        d.face.Gem(Ink,V(0,.191f,0),.42f,.577f,.418f);
        d.face.Point(Silver,V(0,.351f,.308f),.378f,.51f,.251f);
        d.face.Point(Violet,V(0,.576f,.513f),.055f,.312f,.058f);
        Medallion(d.halo,Violet,1.235f,15,Silver);
        for(int s=-1;s<=1;s+=2)
        {
            d.face.Point(Violet,V(.192f*s,.134f,.409f),.168f,.058f,.079f,V(0,0,16*s));
            Tooth(d.face,Silver,Gold,V(.224f*s,.356f,.156f),V(.812f*s,1.027f,-.124f),.168f,.083f);
            d.body.Bar(Cobalt,V(.232f*s,-.386f,0),V(.466f*s,-1.372f,.047f),.19f,.098f);
            d.body.Point(Silver,V(.379f*s,-1.186f,.158f),.151f,.354f,.142f);
            d.body.Gem(Amethyst,V(.427f*s,-1.392f,.072f),.198f,.18f,.267f);
            for(int j=0;j<3;j++) Tooth(d.trail,j%2==0?Azure:Cobalt,Silver,V((.33f+.05f*j)*s,0,.162f-j*.127f),V((.56f+.235f*j)*s,-.835f+.16f*j,-.037f-.271f*j),.212f,.161f);
            var arm=s<0?d.a:d.b;
            arm.Sleeve(6,2,Ink,Vector3.zero,V(s*.58f,-.69f,.385f),.198f,.118f,12);
            arm.Gem(Amethyst,Vector3.zero,.416f,.393f,.429f);
            arm.Point(Gold,V(.051f*s,0,.354f),.162f,.255f,.147f);
            arm.Gem(Silver,V(s*.577f,-.673f,.354f),.18f,.173f,.18f);
            for(int j=0;j<7;j++)
            {
                bool fractured=s>0 && j<5;
                Vector3 heel=V(.42f*s,.116f+j*.076f,-.312f);
                Vector3 end=V((3.5f-.248f*j)*s,-.718f+.58f*j,-.919f);
                Vector3 shard=Vector3.Lerp(heel,end,fractured?.38f+.07f*(j%2):1f);
                d.body.Quill(5,j%2==0?Silver:Amethyst,heel,shard,.273f,.107f);
                if(fractured)
                {
                    Vector3 broken=Vector3.Lerp(heel,end,.763f);
                    d.body.Quill(5,Silver,broken,end,.118f,.071f);
                    d.body.Twig(Violet,.043f,shard,Vector3.Lerp(shard,broken,.4f)+V(0,.129f,.152f),broken);
                }
                else d.body.Bar(Violet,Vector3.Lerp(heel,end,.64f),end,.035f,.011f);
            }
        }
        d.a.Bar(Bronze,V(-.97f,-1.854f,.179f),V(.014f,1.59f,.783f),.083f);
        Tooth(d.a,Silver,Violet,V(.014f,1.59f,.783f),V(.379f,2.823f,.999f),.206f,.141f);
        d.a.Twig(Violet,.108f,V(-.056f,1.295f,.716f),V(-.44f,1.818f,.761f),V(-.26f,2.236f,.881f));
        d.b.Rim(Violet,V(.623f,-.227f,.401f),.325f,.029f);
        d.b.Point(White,V(.623f,-.227f,.401f),.146f,.269f,.141f);
    }

    // Last crossing. Instead of another towering monster: straw hat, split
    // coat, a long oar, seven ticket-shaped seals and the empty folding chair.
    static void Ferryman(Doll d)
    {
        d.Rig(V(0,.72f,.036f),V(-.461f,.421f,.018f),V(.461f,.421f,.018f),
            V(0,.141f,.431f),V(0,.318f,-.746f),V(0,-.184f,0),.196f);
        d.body.Armour(3,2,0x302e46,Vector3.zero,16,Vector3.zero,V(0,-.58f,0),V(.471f,-.435f,.419f),
            V(.383f,-.086f,.281f),V(.559f,.397f,.391f),V(.27f,.542f,.282f),V(0,.589f,0));
        d.trail.Mantle(3,Red,.461f,1.177f,.312f,Gold);
        d.body.Bar(Red,V(0,-.214f,0),V(0,-.057f,0),.439f,.418f);
        d.body.Bar(Gold,V(0,-.186f,0),V(0,-.151f,0),.454f);
        d.face.Gem(0x27182a,V(0,.055f,.014f),.321f,.409f,.337f);
        d.face.Gem(Bone,V(0,-.033f,.147f),.243f,.282f,.214f);
        d.face.Point(Silk,V(0,-.162f,.332f),.064f,.025f,.041f);
        d.face.Lathe(Oak,V(0,.18f,0),20,V(6,0,-6),V(0,-.02f,0),V(.933f,-.016f,.933f),
            V(.932f,.023f,.932f),V(.184f,.377f,.184f),V(0,.426f,0));
        for(int j=0;j<20;j++)
        {
            Vector3 rim=V(0,.188f,0)+Quaternion.Euler(6,0,-6)*Polar(j*18,.929f);
            d.face.Bar(j%4==0?Gold:Bronze,V(.031f,.609f,.033f),rim,.014f);
            if(j%4==0 && j>2 && j<18)
            {
                d.face.Bar(Gold,rim,rim-Vector3.up*.273f,.014f);
                d.face.Point(Light,rim-Vector3.up*.292f,.036f,.084f,.039f);
            }
        }
        d.halo.Rim(Gold,Vector3.zero,1.398f,.025f,48);
        d.halo.Rim(Light,Vector3.zero,1.583f,.012f,48);
        int[] seals={Spirit,Light,Aqua,Flame,Plum,Violet,White};
        for(int k=0;k<7;k++)
        {
            float theta=2*Mathf.PI*k/7;
            var v=V(Mathf.Sin(theta),Mathf.Cos(theta),0);
            d.halo.Point(Gold,v*1.538f,.189f,.369f,.095f,V(0,0,-360f*k/7));
            d.halo.Point(seals[k],v*1.538f+Vector3.forward*.069f,.12f,.241f,.071f,V(0,0,-360f*k/7));
        }
        for(int s=-1;s<=1;s+=2)
        {
            d.face.Point(Smoke,V(.114f*s,.033f,.336f),.102f,.031f,.042f,V(0,0,11*s));
            d.face.Point(Light,V(.111f*s,.041f,.367f),.055f,.016f,.032f);
            d.body.Bar(Red,V(.431f*s,.447f,.215f),V(.077f*s,-.011f,.329f),.092f,.047f);
            d.body.Bar(Ink,V(.211f*s,-.331f,0),V(.279f*s,-1.396f,.117f),.158f,.118f);
            d.body.Gem(Bark,V(.281f*s,-1.417f,.162f),.138f,.154f,.242f);
            var arm=s<0?d.a:d.b;
            arm.Sleeve(3,2,Silk,Vector3.zero,V(.386f*s,-.697f,.261f),.232f,.361f,16);
            arm.Bar(Gold,V(.367f*s,-.65f,.226f),V(.398f*s,-.715f,.28f),.376f,.389f,9);
            arm.Gem(Ink,V(.429f*s,-.731f,.283f),.174f,.158f,.211f);
            Fray(arm,Red,V(0,0,.106f),V(1.335f*s,-.381f,-.462f),.087f,Light);
            for(int n=0;n<4;n++)Fray(d.trail,n%2==0?Silk:Ink,V((.147f+.085f*n)*s,0,.29f-.139f*n),
                V((.273f+.216f*n)*s,-1.043f+.08f*n,.04f-.253f*n),.139f,Gold);
        }
        d.a.Bar(Bronze,V(-.677f,-1.958f,.157f),V(-.079f,1.046f,.471f),.061f);
        d.a.Bar(Gold,V(-.474f,.864f,.445f),V(.223f,.741f,.418f),.036f);
        d.a.Bar(Red,V(-.454f,.832f,.439f),V(-.454f,.491f,.437f),.027f);
        d.a.Lathe(Light,V(-.454f,.243f,.437f),7,Vector3.zero,V(0,-.324f,0),V(.189f,-.191f,.189f),
            V(.228f,.086f,.228f),V(.133f,.248f,.133f),V(0,.32f,0));
        for(int j=-1;j<=1;j+=2)d.a.Bar(Bronze,V(-.454f,.23f+.211f*j,.437f),V(-.454f,.28f+.211f*j,.437f),.223f);
        d.b.Bar(Bronze,V(.121f,-.806f,.252f),V(.71f,-.575f,.336f),.06f);
        Tooth(d.b,Pearl,Gold,V(.733f,-.548f,.342f),V(2.648f,.263f,.615f),.125f,.058f);
        d.b.Bar(Gold,V(.626f,-.401f,.319f),V(.833f,-.753f,.344f),.038f);
    }
}

