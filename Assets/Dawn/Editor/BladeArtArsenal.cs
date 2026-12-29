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
        int c=id==1?Cloud:id==2?Tide:id==3?Ember:id==4?Moon:id==5?Storm:Sand;
        int n=id==2?6:id==6?7:10;
        for(int j=0;j<n;j++)
        {
            float a=j*360f/n,d=360f/n;
            m.Ring(Vector3.zero,.92f,.019f,a,a+d-5,c,7);
            m.Ring(Vector3.zero,.999f,.006f,a+4,a+d,Pearl,6);
            if(id==3)
            {
                m.Rod(At(.089f,a),At(.471f,a+11),.018f,.013f,Sand,4);
                m.Rod(At(.471f,a+11),At(.971f,a),.017f,.003f,Ember,4);
                Vector3 p=At(.63f,a+11);
                m.Rod(p,At(.725f,a+13,-.067f),.042f,.031f,Rust,4);
                m.Rod(At(.725f,a+13,-.067f),At(.79f,a+16,-.15f),.031f,.001f,Gold,4);
                m.Rod(At(.428f,a+9),At(.68f,a-11),.011f,.002f,Gold,4);
            }
            else if(id==6) {
                m.Leaf(At(.642f,a),At(.865f,a+d/2),.034f,.005f,Gold,Sand);
                m.Leaf(At(.865f,a+d/2),At(.642f,a+d),.034f,.005f,Sand,Gold);
                m.Rod(At(.91f,a+d/2),At(.91f,a+d/2,-.38f),.017f,.003f,Ember,4);
            }
            else if(id==2) {
                m.Rod(At(.14f,a),At(.91f,a),.016f,.006f,c,5);
                m.Leaf(At(.53f,a),At(.832f,a-17),.028f,.016f,Foam,Tide);
                m.Leaf(At(.53f,a),At(.832f,a+17),.028f,.016f,Foam,Tide);
                m.Rod(At(.69f,a),At(.795f,a,-.31f),.049f,.001f,Tide,5);
                m.Rod(At(.73f,a),At(.792f,a+7,-.188f),.027f,.001f,Foam,5);
            }
            else if(id==1)Braid(m,a,38,.57f,.98f,.12f,-.17f,.059f,Foam,Cloud,8);
            else if(id==4){
                m.Leaf(At(.996f,a),At(1.136f,a+9,-.079f),.024f,.019f,c,Pearl);
                if(j%2==0)Spark(m,At(.743f,a+11,-.126f),.084f,Moon);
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
        img.color=InkColor(tint);img.material=q.objective.material;img.raycastTarget=false;return img;
    }
    static Text Title(Quest q,Transform p,float y,float w,string text,int size,int tint)
    {
        var t=Rectangle(p,"铭",0,y,w,2.6f*size);
        var txt=t.gameObject.AddComponent<Text>();
        txt.text=text;txt.font=q.objective.font;txt.fontSize=size;txt.color=InkColor(tint);
        txt.material=q.objective.material; txt.alignment=TextAnchor.MiddleCenter;txt.raycastTarget=false;
        txt.horizontalOverflow=HorizontalWrapMode.Overflow;txt.verticalOverflow=VerticalWrapMode.Overflow;
        return txt;
    }
    static void Line(Quest q,Transform p,Vector3 a,Vector3 b,float width,int c)
    {
        Vector3 middle=(a+b)*.5f;
        Patch(q,p,middle.x,middle.y,Vector3.Distance(a,b)+.7f,width,c,
            Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
    }
    static void Glyph(Quest q,Transform p,int id)
    {
        int c=id==0?Cloud:id==1?Foam:id==2?Tide:id==3?Ember:id==4?Moon:id==5?Storm:id==6?Sand:0xd5b994;
        void Stroke(float x,float y,float a,float b,float width=4)=>Line(q,p,P(x,y),P(a,b),width,c);
        void Dot(float x,float y,float size=8)=>Patch(q,p,x,y,size,size,Sand,45);
        if(id==1 || id==2){
            int n=id==1?12:8;
            float r=id==1?29:17;
            Vector3 center=P(0,id==1?0:16);
            for(int j=0;j<n;j++){
                Line(q,p,center+At(r,360f*j/n),center+At(r,360f*(j+1)/n),4,c);
                if(id==1 && j%3==0)Line(q,p,At(29,j*30),At(39,j*30+22),5,Sand);
            }
            if(id==1){Stroke(-18,0,18,0);Dot(0,0);}
            else {Stroke(0,0,0,-35);Dot(0,16,13);Stroke(-15,-5,0,-13);Stroke(0,-13,15,-5);}
        }
        if(id==0 || id==5)
        {
            Stroke(-25,-28,12,9,5);
            Stroke(13,1,29,30);Stroke(1,13,29,30);Stroke(13,1,1,13);
            if(id==0){Stroke(-27,-4,-3,-27);Dot(-15,-15);}
            else{Stroke(-24,4,-5,4);Stroke(-5,4,-17,17);Stroke(-17,17,-5,24);Dot(0,-8);}
        }
        if(id==3){
            Stroke(-22,-30,11,13,7);Stroke(-9,31,28,-5,21);Stroke(-13,20,0,33);Stroke(17,-10,30,3);Dot(10,13,11);
        }
        if(id==4)
        {
            Stroke(-18,33,10,20);Stroke(10,20,15,0);Stroke(15,0,10,-20);Stroke(10,-20,-18,-33);
            Stroke(-18,-33,-18,33,2);Stroke(-29,0,32,0);Stroke(18,11,32,0);Stroke(18,-11,32,0);Dot(-18,0);
        }
        if(id==6){
            Stroke(-24,16,24,16);Stroke(-24,16,-14,-19);Stroke(24,16,14,-19);
            Stroke(-16,-19,16,-19);Stroke(-12,16,0,29);Stroke(12,16,0,29);Stroke(0,-18,0,-32);Dot(0,0,13);
        }
        if(id==7){
            Stroke(-27,6,0,-18);Stroke(27,6,0,-18);Stroke(-27,22,0,-2);Stroke(27,22,0,-2);
            Stroke(-23,-30,23,-30,3);
        }
    }
    static void Wheel(Quest q,Blade b,Transform root)
    {
        var r=Rectangle(root,"七灯盘 · 兵器",0,0,1040,1040);
        b.dial=r;var canvas=r.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        canvas.sortingOrder=90;r.localScale=Vector3.one*.00091f;
        // A translucent indigo disc keeps the weapon glyphs legible above world labels.
        var ink=new Texture2D(512,512,TextureFormat.RGBA32,false);
        ink.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[512*512];
        for(int j=0;j<512;j++)for(int i=0;i<512;i++)
        {
            float x=i-255.5f,y=j-255.5f;
            float d=Mathf.Sqrt(x*x+y*y);
            float rays=(Mathf.Cos(8*Mathf.Atan2(y,x))+1)*.5f;
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(230,255,d));
            // Dawn/Ink samples the mask's alpha and takes RGB from the UI vertex.
            float opacity=(.95f-.14f*rays*d/255)*fade;
            pixels[j*512+i]=new Color32(255,255,255,(byte)(opacity*255));
        }
        ink.SetPixels32(pixels);ink.Apply(false,true);
        UnityEditor.AssetDatabase.CreateAsset(ink,"Assets/Dawn/World/DialShade.asset");
        var cloth=Rectangle(r,"绀纱",0,0,982,982).gameObject.AddComponent<RawImage>();
        cloth.material=q.objective.material;cloth.color=InkColor(0x091C26);cloth.texture=ink;cloth.raycastTarget=false;
        for(int i=0;i<32;i++){
            float a=i*11.25f;
            Line(q,r,At(447,a),At(447,a+11.25f),1.6f,0x95794c);
            Line(q,r,At(345,a),At(345,a+11.25f),2,Gold);
            Line(q,r,At(211,a),At(211,a+11.25f),2,0xbaa573);
            if(i%4==2)Line(q,r,At(331,a),At(359,a),5,Sand);
        }
        Patch(q,r,0,0,286,286,Bronze,45);
        Patch(q,r,0,0,282,282,0x092027,45);
        Patch(q,r,0,0,326,225,0x092027);
        Patch(q,r,0,49,209,2,Gold);
        Patch(q,r,0,-55,209,2,Gold);
        b.dialTitle=Title(q,r,85,280,"七 灯 盘",35,Sand);
        b.dialNote=Title(q,r,-4,310,"",23,Foam);
        b.dialKey=Title(q,r,-88,320,"",21,0xe1cba4);
        b.dialTiles=new RectTransform[8];b.dialRims=new Image[8];b.dialNames=new Text[8];b.dialHints=new Text[8];
        for(int id=0;id<8;id++)
        {
            Vector3 at=At(337f,90-id*45f);
            var t=Rectangle(r,"灯龛"+id,at.x,at.y,202,202);
            b.dialTiles[id]=t;
            b.dialRims[id]=Patch(q,t,0,0,152,152,Gold,45);
            Patch(q,t,0,0,142,142,0x09252c,45);
            Patch(q,t,0,0,146,108,0x09252c);
            var mark=Rectangle(t,"武器印",0,14,86,80);
            Glyph(q,mark,id);
            b.dialNames[id]=Title(q,t,-41,192,"",24,Pearl);
            b.dialHints[id]=Title(q,t,72,146,"",20,Sand);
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
