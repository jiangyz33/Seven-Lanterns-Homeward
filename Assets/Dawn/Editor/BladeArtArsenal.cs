using TMPro;
using UnityEngine;
using UnityEngine.UI;

// New tools are built around a common grip at local zero. No imported weapon art.
public static partial class BladeArt
{
    const int Moon=0xe4d8ff, Iris=0x7562a9, Tide=0x54ced9, Rust=0xb34221,
              Blue=0x34479e, Storm=0x92adff, Ember=0xff7434;

    static void Stem(Shape m,float y0,float y1,int c)
    {
        m.Rod(P(0,y0),P(0,y1),.023f,.027f,c);
        for(int k=-5;k<=5;k++)
            m.Rod(P(0,k*.023f),P(0,k*.023f+.014f),.03f,.031f,k%5==0?Gold:Bronze);
        m.Rod(P(0,y0),P(0,y0+.073f),.031f,.041f,Gold);
        m.Rod(P(0,y1-.091f),P(0,y1),.045f,.032f,Gold);
    }

    static Mesh Tool(int id,bool evolved)
    {
        var m=new Shape();
        if(id==1)
        {
            m.Ring(P(0,.18f),.21f,.042f,0,360,Pine,48);
            for(int j=0;j<8;j++)
            {
                float a=45*j;
                m.Ring(P(0,.18f,-.006f),.214f,.008f,a,a+36,Sand,8);
                m.Ring(P(0,.18f,-.006f),.172f,.009f,a,a+43,Gold,8);
                var p=P(0,.18f);
                m.Leaf(p+At(.19f,a),p+At(.253f,a+32),.036f,.019f,Tide,Cloud);
                m.Leaf(p+At(.185f,a),p+At(.226f,a+14),.016f,.023f,Gold,Sand);
            }
            m.Rod(P(-.091f,0,0),P(.091f,0,0),.024f,.024f,Bronze);
        }
        if(id==2)
        {
            Stem(m,-.56f,.57f,Pine);
            int c=evolved?Tide:Cloud;
            int jade=evolved?Blue:Jade;
            for(int s=-1;s<=1;s+=2)
            {
                m.Leaf(P(0,.38f),P(.119f*s,.678f),.036f,.037f,jade,c);
                m.Leaf(P(.095f*s,.564f),P(.153f*s,.811f),.024f,.018f,Gold,Sand);
                if(evolved) m.Leaf(P(.106f*s,.68f),P(.209f*s,.85f),.023f,.028f,c,Moon);
            }
            m.Leaf(P(0,.586f),P(0,.852f),.069f,.072f,c,Foam);
            m.Ring(P(0,.719f),.139f,.012f,0,360,Gold);
            if(evolved) for(int i=0;i<6;i++){
                Vector3 p=P(0,.719f);m.Leaf(p+At(.128f,i*60),p+At(.208f,i*60),.02f,.02f,Storm,Foam);
            }
        }
        if(id==3)
        {
            Stem(m,-.33f,.73f,Silk);
            m.Rod(P(-.245f,.674f),P(.245f,.674f),.154f,.154f,Ink,8);
            for(int s=-1;s<=1;s+=2)
            {
                m.Rod(P(s*.168f,.674f),P(s*.218f,.674f),.154f,.195f,Bronze);
                m.Rod(P(s*.218f,.674f),P(s*.248f,.674f),.196f,.196f,Gold);
                m.Rod(P(s*.248f,.674f),P(s*.297f,.674f),.187f,.154f,Rust);
                m.Leaf(P(s*.144f,.607f,-.164f),P(s*.086f,.759f,-.164f),.015f,.012f,Ember,Sand);
            }
            m.Ring(P(0,.674f,-.163f),.085f,.018f,0,360,Gold,8);
            m.Leaf(P(0,.605f,-.166f),P(0,.742f,-.166f),.053f,.023f,Rust,Ember);
            m.Rod(P(0,.79f),P(0,.88f),.083f,.052f,Gold);
        }
        if(id==4)
        {
            Stem(m,-.131f,.131f,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                var last=P(0,s*.119f);
                for(int j=1;j<=12;j++){
                    float t=j/12f;
                    var p=P(.065f*Mathf.Sin(t*4.1f),s*(.119f+.496f*t),-.207f*t*t);
                    m.Rod(last,p,.034f-.017f*t,.032f-.018f*t,j%4==0?Gold:(evolved?Iris:Silk),6);
                    last=p;
                }
                m.Leaf(P(0,s*.086f),P(.121f,s*.344f),.027f,.029f,Gold,Sand);
                m.Leaf(P(.072f,s*.316f,-.036f),P(.031f,s*.479f,-.098f),.018f,.03f,evolved?Iris:Pine,evolved?Moon:Sand);
                if(evolved){
                    m.Leaf(P(.061f,s*.312f),P(.17f,s*.438f),.022f,.018f,Moon,Iris);
                    m.Ring(P(.075f,s*.242f,-.048f),.048f,.009f,40,310,Moon,16);
                }
            }
            m.Leaf(P(-.05f,-.615f,-.207f),P(-.061f,-.675f,-.14f),.017f,.019f,Bronze,Gold);
            m.Leaf(P(-.05f,.615f,-.207f),P(-.061f,.675f,-.14f),.017f,.019f,Bronze,Gold);
        }
        if(id==5)
        {
            Stem(m,-.61f,.87f,Blue);
            m.Leaf(P(0,.814f),P(0,1.392f),.061f,.042f,Storm,Pearl);
            for(int s=-1;s<=1;s+=2)
            {
                m.Leaf(P(0,.776f),P(.128f*s,.955f),.034f,.026f,Bronze,Gold);
                m.Leaf(P(.128f*s,.955f),P(.036f*s,1.134f),.028f,.02f,Blue,Storm);
                m.Leaf(P(.027f*s,.93f,-.026f),P(0,1.267f,-.032f),.014f,.013f,Iris,Storm);
            }
            for(int j=0;j<5;j++)m.Ring(P(0,.23f+j*.102f,-.029f),.035f,.012f,0,360,Storm,6);
        }
        if(id==6)
        {
            m.Ring(P(0,-.056f),.085f,.019f,-30,210,Bronze);
            m.Rod(P(0,-.143f),P(0,-.084f),.139f,.076f,Gold);
            m.Rod(P(0,-.381f),P(0,-.143f),.09f,.116f,Sand);
            m.Rod(P(0,-.412f),P(0,-.374f),.10f,.13f,Gold);
            m.Leaf(P(0,-.58f),P(0,-.39f),.034f,.03f,Silk,Rust);
            for(int j=0;j<8;j++){
                Vector3 d=Quaternion.Euler(0,j*45,0)*Vector3.forward;
                m.Rod(d*.097f-P(0,.387f),d*.124f-P(0,.125f),.011f,.01f,Bronze);
            }
            m.Leaf(P(0,-.365f,-.126f),P(0,-.172f,-.126f),.041f,.008f,Ember,Rust);
        }
        return m.Mesh("器形"+id+(evolved?" · 觉醒":" · 旅者"));
    }
    static Mesh Shot(int id)
    {
        var m=new Shape();
        if(id==1)
        {
            m.Ring(Vector3.zero,.333f,.048f,0,360,Foam);
            for(int j=0;j<6;j++)
                m.Leaf(At(.32f,j*60),At(.4f,j*60+39),.021f,.025f,Cloud,Tide);
        }
        if(id==2)
        {
            m.Leaf(P(0,-.144f),P(0,.144f),.112f,.13f,Foam,Tide);
            for(int j=0;j<3;j++)
                m.Rod(At(.113f,j*120),At(.04f,j*120,-.49f),.022f,.002f,Storm,7);
        }
        if(id==3)
        {
            m.Cut(1f,-67,.29f,.146f,-.22f,Gold,Ember); m.Cut(.9f,-57,.26f,.05f,-.375f,Sand,Rust);
        }
        if(id==4)
        {
            m.Rod(P(0,0,-.78f),P(0,0,-.08f),.009f,.02f,Moon);
            m.Rod(P(0,0,-.152f),P(0,0,.05f),.046f,.003f,Pearl,5);
            for(int j=0;j<3;j++)m.Rod(At(.061f,j*120,-.78f),P(0,0,-.59f),.019f,.002f,Iris,4);
        }
        if(id==5)
        {
            Vector3 a=Vector3.zero;
            for(int j=0;j<12;j++)
            {
                Vector3 b=At(j==11?0:.093f,j*213f,(j+1)/12f);
                m.Rod(a,b,.027f,.018f,j%2==0?Storm:Pearl,5);
                if(j%3==0)m.Rod(a,At(.26f,j*23,(j+1)/12f),.014f,.002f,Storm,4);
                a=b;
            }
        }
        if(id==6)m.Cut(.665f,8,.17f,.08f,-.04f,Sand,Ember);
        return m.Mesh("流光"+id);
    }
    static Mesh Impact(int id)
    {
        var m=new Shape();
        if(id>=1 && id<=4)return DawnAtelier.Surge(id);
        int c=id==5?Storm:Sand;
        int n=id==6?7:10;
        for(int j=0;j<n;j++)
        {
            float a=j*360f/n,d=360f/n;
            m.Ring(Vector3.zero,.92f,.019f,a,a+d-5,c,7);
            m.Ring(Vector3.zero,.999f,.006f,a+4,a+d,Pearl,6);
            if(id==6) {
                m.Leaf(At(.642f,a),At(.865f,a+d/2),.034f,.005f,Gold,Sand);
                m.Leaf(At(.865f,a+d/2),At(.642f,a+d),.034f,.005f,Sand,Gold);
                m.Rod(At(.91f,a+d/2),At(.91f,a+d/2,-.38f),.017f,.003f,Ember,4);
            }
            else m.Leaf(At(.37f,a),At(1.147f,a+10),.026f,.015f,c,Pearl);
        }
        return m.Mesh("共鸣"+id);
    }


    static RectTransform Rectangle(Transform p,string name,float x,float y,float w,float h)
    {
        var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        t.SetParent(p,false); t.sizeDelta=new Vector2(w,h); t.anchoredPosition=new Vector2(x,y);
        return t;
    }
    static Color InkColor(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    static Image Patch(Quest q,Transform p,float x,float y,float w,float h,int tint,float angle=0f)
    {
        var t=Rectangle(p,"灯纹",x,y,w,h);
        t.localRotation=Quaternion.Euler(0,0,angle);
        var img=t.gameObject.AddComponent<Image>();
        img.color=InkColor(tint);img.material=Forge.InterfaceInk;img.raycastTarget=false;return img;
    }
    static TextMeshProUGUI Title(Quest q,Transform p,float y,float w,string text,int size,int tint)
    {
        var t=Rectangle(p,"铭",0,y,w,2.6f*size);
        return DawnLettering.Draw(t,text,size,InkColor(tint),true);
    }
    static void Wheel(Quest q,Blade b,Transform root)
    {
        var r=Rectangle(root,"七灯盘 · 兵器",0,0,1040,1040);
        b.dial=r;var canvas=r.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        canvas.sortingOrder=90;r.localScale=Vector3.one*.00091f;
        Forge.DialBack(r);
        b.dialTitle=Title(q,r,85,280,"七 灯 盘",35,Sand);
        b.dialNote=Title(q,r,-4,310,"",23,Foam);
        b.dialKey=Title(q,r,-88,320,"",21,0xe1cba4);
        b.dialTiles=new RectTransform[8];b.dialRims=new Image[8];b.dialNames=new TextMeshProUGUI[8];b.dialHints=new TextMeshProUGUI[8];
        b.dialIcons=new RawImage[8];
        for(int id=0;id<8;id++)
        {
            Vector3 at=At(337f,90-id*45f);
            var t=Rectangle(r,"灯龛"+id,at.x,at.y,202,202);
            b.dialTiles[id]=t;
            b.dialRims[id]=Forge.Slot(t);
            b.dialIcons[id]=Forge.Jade(t,id,0,9,102);
            b.dialNames[id]=Title(q,t,-53,189,"",24,Pearl);
            b.dialHints[id]=Title(q,t,69,146,"",22,Sand);
        }
        b.dialCursor=Patch(q,r,0,0,19,19,0x0d1822,45).rectTransform;
        Patch(q,b.dialCursor,0,0,11,11,Pearl);
        r.gameObject.SetActive(false);
    }

    // Each miniature has its own local grip origin. The central ray target
    // remains accessible to seated players who cannot reach the handles.
    static void Stand(Quest q,Blade b)
    {
        Transform stand=Node(q.camp,"三器 · 唤兵台");
        stand.localPosition=P(-2.94f,0,6.7f);stand.localRotation=Quaternion.Euler(0,-90,0);
        var m=new Shape();
        m.Rod(P(0,.04f),P(0,.19f),.39f,.35f,Pine,8);
        m.Rod(P(0,.19f),P(0,.26f),.30f,.28f,Gold,8);
        m.Rod(P(0,.26f),P(0,.73f),.265f,.24f,Ink,8);
        m.Rod(P(0,.73f),P(0,.82f),.26f,.395f,Gold,8);
        m.Rod(P(0,.82f),P(0,.875f),.40f,.41f,Pine,8);
        m.Leaf(P(0,.31f,-.267f),P(0,.68f,-.267f),.106f,.018f,Gold,Sand);
        Piece(stand,"锁金台",m.Mesh("唤兵台"));
        var baseMesh=b.shortSword.GetComponent<MeshFilter>().sharedMesh;
        b.rack=new Transform[3];
        for(int j=0;j<3;j++){
            var item=j==0?b.starterBow.GetComponent<MeshFilter>().sharedMesh:
                j==1?baseMesh:b.starterStaff.GetComponent<MeshFilter>().sharedMesh;
            var icon=Piece(stand,"旅者兵器",item);
            b.rack[j]=icon;
            icon.localPosition=P((j-1)*.225f,j==1?1.011f:1.197f);
            icon.localRotation=Quaternion.Euler(0,0,(1-j)*18);
            icon.localScale=Vector3.one*.57f;
        }
        Forge.Sign(stand,P(-2.94f,1.753f,6.7f),"七灯盘 · 选择兵器",1.49f,-90);
        Forge.Sign(stand,P(-2.94f,1.575f,6.7f),"握住柄取用  ·  点击选器",1.43f,-90);
        Forge.Tag(stand,88,P(-2.94f,1.08f,6.7f),P(1.13f,1.59f,.71f),"空手握住展台上的柄取用  ·  点击打开七灯盘",-90);
    }
    static void Arsenal(Quest q,Blade b,Transform root)
    {
        b.kit=new GameObject[7]; b.kit[0]=b.sprout;
        for(int j=1;j<=6;j++)b.kit[j]=Piece(b.hand,"灯器"+j,Tool(j,true)).gameObject;
        b.starterBow=Piece(b.hand,"练习弓",Tool(4,false)).gameObject;
        b.starterStaff=Piece(b.hand,"溪流杖",Tool(2,false)).gameObject;
        b.bowLine=new Transform[2];
        var stroke=new Shape();
        stroke.Rod(P(0,0,0),P(0,0,1),.0018f,.0018f,Pearl,4);
        var cord=stroke.Mesh("弦");
        for(int s=0;s<2;s++)b.bowLine[s]=Piece(b.hand,"弓弦"+s,cord,true);
        var bead=new Shape();
        bead.Leaf(P(0,-.032f),P(0,.032f),.024f,.024f,Foam,Pearl);
        b.aimPoint=Piece(root,"瞄点",bead.Mesh("瞄点"),true);
        b.aimPoint.gameObject.SetActive(false);
        var tune=new Shape();
        tune.Ring(Vector3.zero,.093f,.008f,0,360,Gold);
        tune.Ring(Vector3.zero,.078f,.004f,0,360,Foam);
        for(int k=0;k<6;k++)tune.Leaf(At(.064f,k*60),At(.122f,k*60),.008f,.009f,Sand,Pearl);
        b.attune=Piece(b.hand,"技能蓄力",tune.Mesh("技能蓄力"),true);
        b.shots=new Transform[24];b.bursts=new Transform[24];
        for(int j=1;j<=6;j++)
        {
            var shot=Shot(j);var burst=Impact(j);
            for(int k=0;k<4;k++){
                int i=k*6+j-1;
                b.shots[i]=Piece(root,"飞行"+i,shot,true);b.bursts[i]=Piece(root,"落点"+i,burst,true);
                b.shots[i].gameObject.SetActive(false);b.bursts[i].gameObject.SetActive(false);
            }
            if(j==6)b.wardRing=Piece(root,"守灯光域",burst,true);
        }
        b.wardRing.gameObject.SetActive(false);
        Wheel(q,b,root); Stand(q,b);
    }
}
