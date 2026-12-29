using UnityEngine;

public static partial class FoeArt
{
    // The bells hang between antler tines so that the open spaces read even
    // when the guardian is silhouetted against the canopy.
    static void Deer(GroveFoe f)
    {
        Body(f,V(0,1.53f,0),V(0,.94f,1.081f),V(0,.014f,1.075f),4);
        var body=new Carving();
        body.Gem(Ink,V(0,.11f,-.273f),.754f,.74f,1.387f,Vector3.zero,11);
        body.Gem(Pine,V(0,.142f,.429f),.803f,.815f,.781f,Vector3.zero,9);
        body.Bar(Jade,V(0,.252f,.395f),V(0,.879f,1.022f),.703f,.462f,9);
        body.Gem(Jade,V(0,.269f,-1.518f),.277f,.452f,.32f,V(-35,0,0));
        body.Point(Gold,V(0,.281f,-1.709f),.082f,.395f,.131f,V(-35,0,0));
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=0;j<6;j++)
            {
                float x=(.687f-.056f*j)*side,y=.265f+.134f*j,z=.312f+.095f*j;
                body.Point(j%2==0?Jade:Patina,V(x,y,z),.217f,.576f,.285f,V(-42,20*side,-61*side));
                body.Point(j%2==0?Pine:Jade,V(x*.84f,y-.28f,z+.091f),.224f,.433f,.216f,V(-36,16*side,-49*side));
            }
            for(int j=0;j<4;j++)
            {
                float z=.12f-.397f*j,x=(.689f-.039f*j)*side;
                body.Gem(Bronze,V(x,.161f,z),.123f,.537f,.349f,V(-20,0,0));
                body.Point(j%2==0?Pine:Jade,V(x*1.072f,.136f,z),.164f,.51f,.329f,V(-20,0,0));
                body.Point(Gold,V(x*1.26f,.125f,z),.034f,.193f,.124f,V(-20,0,0));
            }
            body.Bar(Gold,V(side*.624f,.425f,.789f),V(side*.227f,.106f,1.107f),.055f,.047f);
            body.Bar(Gold,V(side*.481f,-.378f,.751f),V(side*.173f,-.14f,1.071f),.049f,.028f);
            body.Point(Red,V(side*.395f,-.316f,.839f),.123f,.398f,.072f,V(0,0,-17*side));
            body.Point(Bone,V(side*.381f,-.22f,.907f),.054f,.138f,.044f,V(0,0,-17*side));
        }
        body.Hang(f.trunk);
        for(int i=0;i<4;i++)
        {
            float s=(i%2==0 ? 1f : -1f);
            bool front=i<2;
            f.limbs[i]=Pivot(f.trunk,"踏云蹄",V(s*.49f,-.027f,front?.571f:-.947f));
            var leg=new Carving();
            var knee=V(s*.122f,-.719f,front?.128f:-.277f);
            var ankle=V(s*.201f,-1.31f,front?.197f:.038f);
            leg.Bar(Pine,Vector3.zero,knee,.318f,.14f);
            leg.Bar(Ink,knee,ankle,.134f,.078f);
            leg.Gem(Bronze,knee,.193f,.25f,.21f);
            leg.Point(Jade,knee+V(0,.006f,.121f),.16f,.286f,.149f);
            leg.Point(Gold,knee+V(0,.026f,.22f),.075f,.13f,.06f);
            leg.Bar(Gold,Vector3.Lerp(knee,ankle,.79f),ankle,.135f,.15f);
            leg.Bar(Bark,ankle,ankle+V(0,-.176f,.065f),.14f,.211f);
            leg.Bar(Bronze,ankle+V(0,-.151f,.054f),ankle+V(0,-.2f,.071f),.206f,.212f);
            leg.Hang(f.limbs[i]);
        }

        var skull=new Carving();
        skull.Gem(Pine,V(0,.095f,-.041f),.558f,.633f,.61f,Vector3.zero,10);
        skull.Lathe(Bone,V(0,.041f,.318f),10,V(-16,0,0),V(0,-.659f,0),V(.263f,-.439f,.268f),V(.488f,-.045f,.37f),V(.437f,.332f,.3f),V(0,.594f,0));
        skull.Gem(0xe6c892,V(0,-.272f,.564f),.24f,.345f,.252f,V(-27,0,0));
        skull.Gem(Ink,V(0,-.453f,.737f),.199f,.151f,.173f);
        skull.Point(Gold,V(0,.34f,.622f),.165f,.369f,.119f,V(-18,0,0));
        skull.Point(Spirit,V(0,.348f,.725f),.074f,.211f,.054f,V(-18,0,0));
        for(int side=-1;side<=1;side+=2)
        {
            float s=side;
            skull.Point(Jade,V(.681f*s,.308f,-.098f),.188f,.531f,.143f,V(-5,0,-61*s));
            skull.Point(Gold,V(.705f*s,.319f,-.007f),.113f,.39f,.053f,V(-5,0,-61*s));
            skull.Point(Ink,V(.289f*s,.036f,.604f),.215f,.123f,.085f,V(0,22*s,28*s));
            skull.Point(Ember,V(.295f*s,.044f,.681f),.134f,.063f,.058f,V(0,22*s,28*s));
            skull.Point(White,V(.292f*s,.045f,.723f),.057f,.052f,.025f);
            skull.Bar(Gold,V(.556f*s,.327f,.355f),V(.154f*s,.115f,.741f),.073f,.02f);
            skull.Bar(Bark,V(.383f*s,-.061f,.573f),V(.149f*s,-.392f,.759f),.038f,.017f);
            for(int j=0;j<3;j++)
                skull.Point(j==0?Gold:Jade,V(s*(.461f+.034f*j),-.213f,-j*.138f),.115f,.466f+j*.098f,.097f,V(-12,5,-17*s));

            // Three sweeps define the crown, with smaller forks on the inside.
            skull.Twig(Gold,.154f,V(.313f*s,.407f,.012f),V(.61f*s,.86f,-.14f),V(1.16f*s,1.05f,-.215f),
                V(1.573f*s,1.359f,-.351f),V(1.862f*s,1.915f,-.23f),V(1.787f*s,2.237f,-.112f));
            skull.Twig(Bronze,.092f,V(.61f*s,.858f,-.127f),V(.833f*s,1.311f,-.143f),V(.719f*s,1.862f,.225f));
            skull.Twig(Gold,.076f,V(.829f*s,1.312f,-.143f),V(1.14f*s,1.573f,-.136f),V(1.164f*s,1.985f,-.118f));
            skull.Twig(Gold,.082f,V(1.171f*s,1.056f,-.21f),V(1.779f*s,1.157f,-.12f),V(2.238f*s,1.469f,-.03f),V(2.327f*s,1.819f,.074f));
            skull.Twig(Light,.052f,V(1.742f*s,1.68f,-.274f),V(1.583f*s,1.913f,-.223f),V(1.613f*s,2.296f,-.116f));
            skull.Twig(Light,.05f,V(2.173f*s,1.421f,-.048f),V(2.462f*s,1.491f,.074f),V(2.634f*s,1.767f,.178f));
            for(int j=0;j<3;j++)
            {
                float x=s*(j==0?1.036f:j==1?1.744f:2.232f);
                float y=j==0?1.016f:j==1?1.153f:1.474f;
                float z=j==0?-.195f:j==1?-.138f:-.029f;
                float b=y-.428f-j*.112f;
                skull.Bar(Red,V(x,y,z),V(x,b,z),.013f);
                skull.Bar(Gold,V(x,b,z),V(x,b-.132f,z),.063f,.109f,8);
                skull.Gem(Light,V(x,b-.141f,z),.06f,.064f,.067f);
                skull.Point(Red,V(x,b-.267f,z),.045f,.172f,.04f);
            }
        }
        skull.Hang(f.head);
    }
}

