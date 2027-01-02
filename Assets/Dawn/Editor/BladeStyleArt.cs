using UnityEngine;

public static partial class BladeArt
{
    // Every motif is a single vertex-colour mesh. Both the travelling
    // ribbon and the hit seal use the original pooled renderer and clock.
    static void Feather(Shape m,Vector3 a,Vector3 z,float size)
    {
        Vector3 side=Vector3.Cross(z-a,Vector3.forward).normalized*size;
        m.Leaf(a,z,size*.44f,size*.18f,0xffd56a,0xff7041);
        for(int j=0;j<3;j++)
        {
            var p=Vector3.Lerp(a,z,.18f+j*.19f);
            m.Leaf(p,Vector3.Lerp(a,z,.46f+j*.21f)+side*(1-j*.19f),size*.27f,.013f,0xff9b2c,0xe83d21);
        }
    }
    static void Cell(Shape m,Vector3 at,float radius,float roll,int colour)
    {
        m.Ring(at,radius,radius*.134f,roll,roll+360,colour,6);
        m.Ring(at+P(0,0,.014f),radius*.7f,radius*.048f,roll,roll+360,0xffed9c,6);
    }
    static Mesh StyleArc(int style,int action)
    {
        var m=new Shape();
        bool full=action==5;
        float angle=action==0?-23:action==1?32:action==2?77:action==3?-36:action==4?23:0;
        float w=full?1.49f:action<2?.86f:1.04f;
        var turn=Quaternion.AngleAxis(angle,Vector3.forward);
        if(style==0)
        {
            m.Cut(w,angle,.42f,.155f,-.24f,0xffef94,0xfb5223);
            m.Cut(w*.83f,angle-9,.34f,.064f,-.302f,0xffad4a,0xe02921);
            int n=full?7:4;
            for(int j=-n;j<=n;j++){
                float x=(float)j/n;
                Vector3 p=P(x*w*.81f,.16f-.29f*x*x,.04f);
                Feather(m,turn*p,turn*(p+P(x*.28f,.13f+.27f*Mathf.Abs(x),-.19f)),.069f);
            }
        }
        if(style==1)
        {
            m.Cut(w,angle,.48f,.118f,-.246f,0xd7ffff,0x22d9ca);
            m.Cut(w*.87f,angle,.41f,.044f,-.305f,0xf5defe,0x889bff);
            for(int j=-4;j<=4;j++){
                float x=j*.22f;
                var p=P(x*w,.145f-x*x*.47f,.071f);
                m.Leaf(turn*p,turn*(p+P(x*.193f,(1f-x*x*.6f)*(full?.49f:.247f),-.17f)),
                    full?.091f:.058f,.036f,0x66fff3,j%2==0?0xa1c0ff:0x46bdd7);
                Spark(m,turn*(p-P(.08f,.29f,.108f)),.033f,0xcb9cfe);
            }
            if(full)m.Ring(P(0,.165f,.28f),.432f,.022f,-55,218,0xffffe1,28);
        }
        if(style==2)
        {
            m.Cut(w,angle,.29f,.155f,-.15f,0xffda79,0x468d87);
            for(int j=-3;j<=3;j++)
            {
                float x=j*.25f;
                var c=turn*P(x*w,.157f-.26f*x*x,-.037f);
                Cell(m,c,w*.137f,angle+30,0xffb436);
                m.Leaf(c, c+turn*P(.045f,.256f,-.146f),.05f,.035f,0x76e5ae,0x197276);
            }
        }
        return m.Mesh("剑气 "+style+"."+action);
    }
    static Mesh StyleSeal(int style,bool focus)
    {
        var m=new Shape();
        float r=focus?.278f:.657f;
        if(style==0)
        {
            for(int j=0;j<9;j++){
                float a=40*j;
                Feather(m,At(r*.31f,a),At(r,a+21,r*.37f),r*.145f);
                m.Ring(P(0,0,-.041f),r*.72f,r*.029f,a,a+27,0xffdd65,5);
            }
        }
        if(style==1)
        {
            for(int j=0;j<8;j++){
                float a=45*j;
                m.Leaf(At(r*.34f,a),At(r,a,r*.35f),r*.158f,r*.068f,0x42efdb,0x5b9dff);
                m.Leaf(At(r*.26f,a+22,-.04f),At(r*.686f,a+22,-.145f),r*.107f,.033f,0xffddf3,0xb69efa);
                Spark(m,At(r*1.1f,a+23),r*.048f,0xa1edfe);
            }
            m.Ring(P(0,0,0),r*.78f,.009f,0,360,0xadffff);
        }
        if(style==2)
        {
            Cell(m,Vector3.zero,r*.333f,0,0xe6b245);
            for(int j=0;j<6;j++)Cell(m,At(r*.627f,j*60+30,.04f),r*.329f,0,0x4ef6ca);
            Cell(m,P(0,0,.102f),r*1.08f,30,0xeeb040);
        }
        if(!focus)Spark(m,Vector3.zero,.137f,0xffebb4);
        return m.Mesh((focus?"蓄势 ":"命中 ")+style);
    }
    static Mesh StyleWake(int style)
    {
        var m=new Shape();
        for(int j=0;j<3;j++){
            float a=j*120;
            if(style==0){
                Braid(m,a,72,.26f,.039f,0,1,.054f,0xffbd48,0xed5021);
                Feather(m,At(.087f,a+42,.51f),At(.24f,a,.16f),.06f);
            }
            if(style==1){
                Braid(m,a,-194,.086f,.139f,0,1,.032f,0x96ffeb,0x5da3ff);
                m.Leaf(At(.066f,a,.32f),At(.177f,a+32,.52f),.044f,.026f,0xffdef4,0xb79beb);
            }
            if(style==2)Cell(m,P(0,0,.19f+j*.29f),.185f-j*.028f,a+j*18,0xffcd63);
        }
        if(style==2)Braid(m,0,146,.076f,.016f,0,1,.068f,0x82e8c1,0x379b96);
        return m.Mesh("尾流 "+style);
    }
    public static void StyleEffects(Blade b)
    {
        b.slashFilters=new MeshFilter[24];
        b.slashForms=new Mesh[24];b.styleSeals=new Mesh[3];b.styleCharges=new Mesh[3];b.styleTrails=new Mesh[3];
        for(int j=0;j<24;j++){
            b.slashFilters[j]=b.arcs[j/6*11+j%6].GetComponent<MeshFilter>();
            b.slashForms[j]=j<6?b.slashFilters[j].sharedMesh:StyleArc(j/6-1,j%6);
        }
        for(int j=0;j<3;j++){
            b.styleSeals[j]=StyleSeal(j,false);b.styleCharges[j]=StyleSeal(j,true);b.styleTrails[j]=StyleWake(j);
        }
    }
}
