using UnityEngine;

public static partial class Places
{
    static Quest quest;
    static Batch Part(int index,Transform parent,string name){
        var tr=Root(parent,name);
        quest.parts[index]=tr.gameObject;
        return new Batch(tr);
    }
    static Batch Glow(Batch b)=>new Batch(b.root,true);
    static void Tag(Batch b,int id,Vector3 p,Vector3 size,string text,float yaw=0) =>
        Forge.Tag(b.root,id,b.root.TransformPoint(b.At(p)),size*bScale(b),text,yaw);
    static float bScale(Batch b)=>(b.At(X)-b.At(Vector3.zero)).magnitude;
    static void Name(Batch b,Vector3 p,string label,float width,float yaw=0) =>
        Forge.Sign(b.root,b.root.TransformPoint(b.At(p)),label,width,yaw);

    public static void Build(Quest q) {
        seed=new System.Random(314159);
        quest=q;
        Camp(q.camp);
        Grove(q.grove);
        quest=null;
    }
    static void Land(Batch b,Vector3 start,Vector3 end,int n,float size=1){
        for(int j=0;j<=n;j++){
            var a=Vector3.Lerp(start,end,j/(float)n);
            float r=R(1.05f,2.42f)*size;
            b.Stone(Rock(),a-Up*.53f,r,R(1.6f,4.8f)*size,r,R(0,4));
            Shrub(b,a+P(R(-1,1),.26f,R(-1,1)),R(.73f,1.57f)*size);
            if(j%2==0)Tree(b,a-Up*.55f,R(7,14)*size,R(.38f,.87f)*size,j%8==2,j%4==0);
        }
    }
    static void Sky(Batch b,Vector3 center,float rx,float rz,bool camp){
        // Soft ridgelines frame the skyline and conceal the other district.
        for(int j=0;j<38;j++){
            float a=j*2*Mathf.PI/38;
            Vector3 edge=P(Mathf.Cos(a)*rx,-4,Mathf.Sin(a)*rz);
            var p=center+edge;
            b.Stone(Pick(0x28595c,0x4a7266,0x647a6b),p,R(6,12),R(11,22),R(7,11),a);
            Tree(b,p+Up*2,R(13,23),R(.57f,1.35f),false,true);
            if(j%3==0)b.Stone(Pick(0x254d52,0x426566),p+edge*.35f,13,R(24,36),14,a);
        }
        if(camp){
            // Bridge pilings with an old water line and barnacles.
            for(int i=0;i<14;i++){
                float x=R(-13,13),z=R(-12,-4.6f);
                b.Drum(Bark,P(x,-2.85f,z),.37f,.31f,R(2.36f,4.7f),9);
                b.Drum(Stone,P(x,-.67f,z),.38f,.385f,.19f,9);
                for(int v=0;v<7;v++) b.Stone(Cream,P(x,-.84f+R(-.15f,.14f),z)+Turn(v*51)*.347f,.074f,.07f,.074f);
            }
            b.grain=Grain.Sand;b.Box(Clay,P(0,-3,-.5f),58,.3f,45);b.grain=Grain.Auto;
            for(int i=0;i<220;i++){
                Vector3 p=P(R(-16,16),-2.79f,R(-15,16));
                b.Stone(Pick(0x977657,0x8e664d,0xae815d),p,R(.4f,1.7f),.12f,R(.62f,1.5f));
            }
        }
    }
    static void Bird(Batch b,Batch g,Vector3 p,float yaw=0,int code=7){
        b.Push(p,yaw);g.Push(p,yaw);
        b.Drum(Ink,P(),.35f,.29f,.15f,6);
        b.Drum(Cedar,Up*.15f,.083f,.07f,.88f);
        b.Box(Brass,Up*1.02f,.56f,.088f,.16f);
        b.Stone(Cream,P(0,1.2f,0),.184f,.115f,.313f);
        for(int s=-1;s<=1;s+=2){
            var tip=P(s*.47f,1.53f,.19f);var fold=P(s*.075f,1.2f,.25f);
            b.Tri(Cream,tip,fold,P(s*.08f,1.21f,-.189f),true);
            b.Tri(Gold,tip,fold,P(s*.218f,1.18f,.26f),true);
            b.Tri(Cream,fold,P(0,1.2f,.04f),P(s*.14f,1.27f,.5f),true);
        }
        b.Pipe(Cream,P(0,1.18f,-.155f),P(0,1.38f,-.262f),.083f,.052f,4);
        b.Pipe(Scarlet,P(0,1.386f,-.237f),P(0,1.33f,-.44f),.069f,0,4);
        g.Stone(Cream,P(0,1.27f,-.42f),.067f,.104f,.028f);
        Tag(b,code,Up*1.27f,P(.92f,.9f,.86f),"问纸鸟 · 再问可听更具体的提示");
        b.Pop();g.Pop();
    }
    static void Plinth(Batch b,Batch g,Vector3 p,int id,string label,float yaw=0,bool hot=true,float width=1.35f){
        b.Push(p,yaw);
        if(id>0)
        {
            // A different metalwork silhouette at each station. No board at
            // eye level. The local floating caption appears only in reach.
            g.Push(p,yaw);
            b.Drum(Slate,P(),.354f,.303f,.115f,10);
            b.Drum(Brass,Up*.11f,.314f,.262f,.073f,10);
            b.Drum(Beam,Up*.179f,.215f,.135f,.49f,10);
            b.Ring(Brass,Up*.338f,.205f,.022f);
            b.Drum(Brass,Up*.663f,.147f,.227f,.148f,10);
            b.Drum(Ink,Up*.792f,.265f,.216f,.047f,10);
            g.Ring(hot?Turquoise:Gold,Up*.829f,.223f,.012f,21);
            var hub=Up*1.086f;
            if(id==46)
            {
                // An open, gilt-edged field guide, visible from the spawn.
                for(int s=-1;s<=1;s+=2)
                {
                    var tip=hub+P(s*.227f,.104f,0);
                    b.Bar(Red,hub,tip,.047f,.279f);
                    b.Bar(Brass,hub+Up*.02f,tip+Up*.02f,.03f,.271f);
                    for(int r=0;r<3;r++)
                        b.Bar(Cream,hub+Up*(.034f+r*.007f),tip+Up*(.034f+r*.014f),.01f,.242f);
                }
                b.Pipe(Red,hub-P(0,.085f,.162f),hub+P(0,.034f,-.115f),.019f);
                g.Stone(Turquoise,hub+Up*.211f,.049f,.091f,.049f);
            }
            else if(id==13)
            {
                for(int i=-1;i<=1;i++)
                {
                    var c=hub+Up*(i*.123f);
                    b.Pipe(Gold,c-X*.201f,c+X*.201f,.015f);
                    g.Stone(Turquoise,c+X*(i==0?-.109f:i<0?.029f:.125f),.041f,.041f,.041f);
                }
            }
            else if(id==10 || id==15)
            {
                if(id==10)Bell(b,g,Up*.879f,.286f);
                else
                {
                    b.Ring(Brass,hub,.195f,.022f,24,true);
                    for(int r=0;r<3;r++)
                        g.Pipe(Gold,hub+P(.093f,.057f-.057f*r,0),hub+P(-.058f,.147f-.147f*r,0),.026f);
                }
            }
            else
            {
                for(int i=-1;i<=1;i+=2)
                {
                    if(id==11)
                    {
                        var a=hub+P(i*.083f,i*.066f,0);
                        b.Pipe(Brass,a-Up*.081f,a+Up*.069f,.036f,.059f);
                        g.Stone(Turquoise,a-Up*.111f,.043f,.034f,.043f);
                    }
                    else
                    {
                        var d=P(.71f*i,.71f,0);
                        b.Pipe(Beam,hub-d*.251f,hub+d*.187f,.026f);
                        g.Pipe(Turquoise,hub-d*.081f,hub+d*.293f,.042f,.005f);
                        b.Bar(Brass,hub-d*.116f+P(-.053f,.053f*i,0),hub-d*.116f+P(.053f,-.053f*i,0),.04f);
                    }
                }
            }
            Name(b,Up*1.516f,label,Mathf.Min(.832f,width*.613f),yaw);
            Tag(b,id,Up*1.02f,P(width+.09f,1.1f,.46f),label,yaw);
            g.Pop();b.Pop();return;
        }
        b.Drum(Slate,P(),.36f,.29f,.17f,6);b.Drum(Beam,Up*.16f,.104f,.085f,.96f,6);
        b.Box(Brass,Up*1.08f,width+.08f,.458f,.1f);b.Box(Ink,P(0,1.08f,-.022f),width,.406f,.11f);
        g.Box(hot?0xffc36b:0x8bb2a3,b.At(Up*1.35f),.25f,.031f,.05f,yaw);
        Name(b,P(0,1.08f,-.09f),label,width*.81f,yaw);
        b.Pop();
    }
    static void Anvil(Batch b,Batch g,Vector3 p,int id,float yaw=0){
        b.Push(p,yaw);g.Push(p,yaw);
        b.Drum(Slate,P(),.82f,.69f,.18f,8);
        b.Drum(Beam,Up*.18f,.62f,.51f,.575f,8);
        b.Drum(Brass,Up*.65f,.56f,.57f,.046f,8);
        b.Box(Ink,Up*.77f,.85f,.13f,.55f);
        b.Box(Slate,Up*.9f,.46f,.14f,.35f);
        b.Box(Ink,Up*1.037f,.91f,.165f,.46f);
        b.Pipe(Ink,P(-.45f,1.019f),P(-.79f,1.065f),.108f,.013f,6);
        b.Box(Scarlet,P(-.1f,1.121f),.77f,.033f,.095f);
        g.Box(0xffc24a,P(-.104f,1.14f),.44f,.016f,.062f);
        b.Bar(Cedar,P(.22f,1.29f),P(.57f,1.13f,-.54f),.058f);
        b.Box(Slate,P(.24f,1.25f),.35f,.239f,.184f,-31);
        b.Box(Brass,P(.24f,1.25f),.051f,.252f,.194f,-31);
        b.Block(Up*.54f,P(1.04f,1.08f,.86f));
        Tag(b,id,Up*1.05f,P(1.88f,1.46f,1.17f),id==4?"铁匠 · 锻造与精炼":id==31?"荆棘锻台 · 定型芽纹剑":"锻台 · 定型本区武器",yaw);
        b.Pop();g.Pop();
    }
    static void Keeper(Batch b,Vector3 p,float yaw,bool smith){
        b.Push(p,yaw);
        int shirt=smith?0x93391e:Deep;
        for(int s=-1;s<=1;s+=2){
            b.Pipe(Soot,P(s*.133f,.046f),P(s*.116f,.77f),.113f,.15f);
            b.Stone(Beam,P(s*.14f,.075f,-.04f),.118f,.106f,.2f);
            b.Pipe(shirt,P(s*.22f,1.247f),P(s*.37f,.948f),.143f,.118f);
            b.Pipe(Clay,P(s*.365f,.97f),P(s*.195f,1,-.314f),.111f,.071f);
            b.Stone(0xedb985,P(s*.19f,1,-.318f),.079f,.082f,.091f);
        }
        b.Drum(shirt,Up*.47f,.354f,.258f,.86f);
        b.Drum(Beam,Up*.831f,.344f,.33f,.13f);
        b.Drum(Gold,Up*.871f,.352f,.35f,.027f);
        b.Stone(0xe6b283,Up*1.532f,.207f,.271f,.208f);
        b.Stone(smith?0x372920:0xd1c9af,P(0,1.37f,-.134f),.151f,.241f,.082f);
        for(int s=-1;s<=1;s+=2){
            b.Box(Soot,P(.076f*s,1.52f,-.183f),.056f,.019f,.022f);
            b.Bar(Gold,P(s*.178f,1.315f,-.18f),P(-s*.088f,1.08f,-.269f),.038f);
        }
        if(smith){
            b.Stone(Beam,P(0,1.705f,.031f),.243f,.188f,.25f);
            b.Drum(Red,Up*1.608f,.241f,.236f,.085f);
            b.Box(Beam,P(0,1.049f,-.284f),.353f,.453f,.046f);
            b.Box(Gold,P(0,1.14f,-.318f),.081f,.081f,.03f);
        }else{
            b.Drum(Cedar,Up*1.68f,.418f,.062f,.24f,12);
            b.Drum(Rope,Up*1.67f,.424f,.432f,.045f,12);
            b.Box(Cream,P(0,1.062f,-.371f),.454f,.35f,.047f);
            for(int s=-1;s<=1;s+=2)b.Drum(Brass,P(s*.234f,.844f,-.371f),.045f,.045f,.422f);
        }
        b.Block(Up*.82f,P(.54f,1.64f,.55f));b.Pop();
    }
    static void Camp(Transform tr) {
        var far=new Batch(tr,"枯河床与远山");
        Sky(far,P(0,0,4),38,35,true);
        Land(far,P(-18,-1,-7),P(-18,-1,22),10);
        Land(far,P(18,-1,-7),P(18,-1,22),10);
        Land(far,P(-16,-1,23),P(16,-1,23),10);
        far.Flush();

        var b=new Batch(tr,"余灯驿 · 长屋");var g=Glow(b);
        Platform(b,P(0,0,8),31,22,true);
        Fence(b,-15.4f,-2.8f,15.4f,-2.8f);
        for(int s=-1;s<=1;s+=2)Fence(b,15.4f*s,-2.8f,15.4f*s,18.8f);
        Fence(b,-15.4f,18.8f,15.4f,18.8f);
        Plinth(b,g,P(1,0,-2.45f),0,"当心水深",180,false);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<5;j++){
                float z=2.64f+j*2.31f;
                Vector3 baseP=P(4.38f*s,0,z);
                b.Drum(Beam,baseP,.186f,.201f,4.33f,9);
                b.Drum(Gold,baseP+Up*.22f,.196f,.196f,.089f);
                b.Drum(Brass,baseP+Up*3.36f,.226f,.226f,.13f);
                b.Block(baseP+Up*2,P(.374f,4,.374f));
                b.Bar(Cedar,baseP+Up*3.18f,baseP+P(-.89f*s,4.071f,0),.19f);
                b.Bar(Cedar,baseP+Up*3.17f,baseP+P(0,4.071f,j==4?-.89f:.89f),.19f);
                if(s==1)b.Box(Cedar,P(0,4.09f,z),9.45f,.227f,.249f);
                if(j==0||j==4){
                    b.Ring(Brass,baseP+P(0,1.4f,-.24f),.166f,.034f,14,true);
                    for(int m=0;m<5;m++)b.Drum(Rope,baseP+Up*(1.68f+m*.046f),.21f,.209f,.036f);
                }
            }
            for(int j=0;j<3;j++){
                float z=2.41f+j*4.55f;
                Light(b,g,P(s*2.935f,2.074f,z),1.03f,true);
                b.Bar(Rope,P(s*2.935f,3.831f,z),P(s*2.935f,4.17f,z),.03f);
            }
            b.Box(Cedar,P(4.4f*s,3.952f,7.26f),.29f,.291f,10.58f);
            Rail(b,P(4.4f*s,0,5),P(4.4f*s,0,9.52f));
            b.Box(Beam,P(4.4f*s,1.45f,7.26f),.09f,.19f,4.51f);
            for(int v=0;v<8;v++)b.Box(Cedar,P(4.4f*s,.76f,5.3f+v*.55f),.096f,1.28f,.381f);
            for(int j=0;j<5;j++){
                float z=2.61f+j*2.31f;
                b.Bar(Brass,P(4.955f*s,4.43f,z),P(5.57f*s,4.71f,z),.092f);
            }
        }
        Roof(b,P(0,4.56f,7.26f),12.05f,13.66f,2.46f);
        b.Box(Brass,P(0,3.33f,3.77f),2.65f,.696f,.099f);
        b.Box(Ink,P(0,3.33f,3.738f),2.58f,.631f,.114f);
        Name(b,P(0,3.33f,3.657f),"余 灯 驿",2.07f);
        for(int s=-1;s<=1;s+=2) {
            b.Bar(Brass,P(s*1.05f,3.58f,3.77f),P(s*1.05f,4.42f,3.77f),.047f);
            RopeCord(b,P(s*4.41f,3.46f,2.535f),P(s*1.31f,3.52f,3.77f),.27f);
        }
        for(int j=0;j<4;j++){
            b.Box(0x6c2320,P(0,.007f,.37f+3.14f*j),3.39f,.012f,3.134f);
            for(int s=-1;s<=1;s+=2){
                b.Box(Rope,P(s*1.58f,.019f,.37f+3.14f*j),.031f,.012f,3.14f);
                b.Box(Rope,P(s*1.458f,.019f,.37f+3.14f*j),.097f,.012f,.097f,45);
            }
        }
        Light(b,g,P(-2.46f,0,1.68f),.86f);Light(b,g,P(2.46f,0,1.68f),.86f);
        Bell(b,g,P(0,1.876f,6.17f),1.23f);
        b.Pipe(Rope,P(0,3.6f,6.17f),P(0,4.47f,6.17f),.057f);
        Tag(b,1,P(0,2.15f,6.17f),P(1.69f,2.11f,1.45f),"敲响铜钟");
        // Fire pit & waiting bench
        b.grain=Grain.Basalt;
        b.Drum(0x2f3237,P(0,0,6.17f),1.1f,.97f,.197f,12);
        b.grain=Grain.Auto;
        b.Drum(Brass,P(0,.197f,6.17f),.978f,.975f,.046f,12);
        b.grain=Grain.Basalt;
        b.Drum(0x272831,P(0,.243f,6.17f),.94f,1.05f,.176f,12);
        b.grain=Grain.Auto;
        b.Block(P(0,.36f,6.17f),P(1.82f,.72f,1.83f));
        for(int j=0;j<13;j++){
            Vector3 l=P(0,.42f,6.17f)+Turn(j*137f)*R(0,.55f);
            g.Stone(j%3==1?0xff9e38:0xc8431c,l,.152f,R(.048f,.124f),.128f);
            b.Pipe(Beam,l-X*.246f,l+X*.25f+Up*.12f,.093f);
        }
        Tag(b,3,P(0,.512f,6.17f),P(2.35f,.862f,2.28f),"围炉 · 入队 / 等候");
        Bird(b,g,P(-1.834f,0,5.25f),-28);
        Plinth(b,g,P(2.08f,0,4.84f),13,"偏好设置",-15);
        var lid=Part(27,tr,"六枚铜钉 · 舱盖");
        var rib=Part(1,tr,"船肋与第一片落叶");
        var center=P(0,.073f,8.81f);
        b.Box(Ink,center,2.43f,.103f,1.55f);
        g.Box(Gold,center+Up*.061f,1.84f,.02f,1.25f);
        for(int j=-3;j<=3;j++) lid.Box(WoodTone(),center+P(.277f*j,.097f,0),.269f,.068f,1.28f);
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j++) b.Drum(Brass,center+P(i*1.08f,.063f,j*.522f),.065f,.064f,.09f,6);
            if(i>0)continue; // Right-hand seats belong to the tea service.
            b.Box(Cedar,P(3.43f*i,.417f,6.86f),.634f,.112f,2.47f);
            for(int k=-1;k<=1;k+=2)b.Box(Beam,P(3.43f*i,.211f,6.86f+k*.93f),.52f,.42f,.23f);
        }
        for(int j=-1;j<=1;j++) {
            rib.Bar(Cedar,center+P(-1,.29f,.45f*j),center+P(0,.079f,.45f*j),.119f);
            rib.Bar(Cedar,center+P(1,.29f,.45f*j),center+P(0,.079f,.45f*j),.119f);
        }
        rib.Box(Beam,center+P(0,.076f,0),1.985f,.015f,1.236f);
        rib.Stone(Gold,center+P(.19f,.191f,.26f),.172f,.039f,.095f);
        Tag(b,8,center+Up*.04f,P(2.51f,.58f,1.68f),"检查发光的舱盖");
        Vector3 prev=center+P(.63f,.189f,0);
        for(int j=0;j<13;j++){
            var t=P(1.242f+Mathf.Sin(j*.74f)*.347f,.147f,8.898f+j*.534f);
            lid.Pipe(Bark,prev,t,.145f,.147f,8,false);
            lid.Stone(Pine,t,.151f,.162f,.152f);
            g.Stone(Turquoise,t+Up*.16f,.038f,.049f,.035f);
            prev=t;
        }
        lid.Flush();rib.Flush();
        CampFriends(b,g,tr);
        CampGates(b,g,tr);
        CampLesson(b,g,tr);
        Leaves(b,P(0,0,7),14,9,172);
        b.Flush();g.Flush();
    }


    // Second, unsynchronised practice post. No solid or click volumes cover
    // the target, the player's feet, or the walk to the smith.
    static void CampLesson(Batch b,Batch g,Transform tr)
    {
        Plinth(b,g,P(1.72f,0,2.77f),46,"新手教程",29,true,1.42f);
        g.Ring(Turquoise,P(1.72f,.036f,2.77f),.45f,.016f,24);
        var post=Root(tr,"鹿角桩 · 初鸣",P(10,0,2.25f));
        quest.lessonPost=post;
        var wood=new Batch(post);var glow=Glow(wood);
        Plinth(wood,glow,P(-1.86f,0,-.12f),46,"重练", -31,true,1.03f);
        Plinth(wood,glow,P(1.86f,0,-.12f),47,"离开",31,true,1.03f);
        var feet=P(0,.037f,-2.55f);
        glow.Ring(Turquoise,feet,.51f,.014f,26);
        wood.Drum(Slate,P(),.59f,.49f,.158f,8);
        wood.Drum(Brass,Up*.158f,.452f,.4f,.097f,8);
        wood.Drum(Cedar,Up*.2f,.23f,.188f,1.37f,8);
        for(int j=0;j<5;j++)wood.Ring(Rope,Up*(.37f+j*.054f),.227f,.026f,12);
        wood.Drum(Deep,Up*1.47f,.31f,.24f,.225f,8);
        wood.Stone(Beam,Up*1.84f,.318f,.39f,.33f);
        wood.Stone(Cedar,P(0,1.72f,-.23f),.215f,.2f,.198f);
        wood.Stone(Ink,P(0,1.76f,-.397f),.11f,.065f,.062f);
        for(int s=-1;s<=1;s+=2)
        {
            glow.Stone(Turquoise,feet+X*(.14f*s)+Z*.065f,.074f,.008f,.141f);
            glow.Stone(Turquoise,feet+X*(.14f*s)-Z*.127f,.06f,.008f,.068f);
            var horn=P(s*.48f,2.25f,0);
            wood.Pipe(Brass,P(s*.112f,1.94f,0),horn,.084f,.061f);
            wood.Pipe(Gold,horn,P(s*.75f,2.53f,.05f),.066f,.012f);
            wood.Pipe(Gold,horn,P(s*.394f,2.59f,.102f),.046f,.007f);
            wood.Pipe(Gold,horn,P(s*.83f,2.29f,-.06f),.044f,.009f);
            wood.Pipe(Cedar,P(s*.198f,1.94f,0),P(s*.504f,2.056f,.01f),.113f,.017f);
            glow.Stone(Cream,P(s*.159f,1.883f,-.249f),.048f,.03f,.031f);
            wood.Pipe(Rope,P(s*.748f,2.29f,0),P(s*.748f,2f,0),.013f);
            Bell(wood,glow,P(s*.748f,1.817f,0),.167f);
        }
        var core=P(0,1.16f,-.3f);
        wood.Pipe(Brass,core+Z*.15f,core,.365f,.329f,12);
        wood.Pipe(Ink,core,core-Z*.032f,.298f,.289f,12);
        glow.Ring(Turquoise,core-Z*.05f,.244f,.021f,24,true);
        glow.Stone(Turquoise,core-Z*.047f,.071f,.127f,.052f);
        wood.Flush();glow.Flush();
        quest.lessonArm=Root(post,"横扫杆",P(0,.982f,.06f));
        var arm=new Batch(quest.lessonArm);
        arm.Pipe(Cedar,-X*1.08f,X*1.08f,.078f);
        for(int s=-1;s<=1;s+=2){
            arm.Pipe(Red,X*(s*.765f),X*(s*1.088f),.098f);
            arm.Stone(Gold,X*(s*1.09f),.091f,.135f,.13f);
        }
        arm.Flush();
        quest.lessonFlash=Root(post,"第二声铃",core-Z*.137f);
        var star=new Batch(quest.lessonFlash,true);
        star.Stone(Cream,P(),.54f,.047f,.047f);
        star.Stone(Cream,P(),.05f,.503f,.046f);
        star.Ring(Cream,P(),.148f,.014f,16,true);star.Flush();
        quest.lessonFlash.gameObject.SetActive(false);
        quest.lessonLines=new Transform[2];quest.lessonRings=new Transform[2];
        for(int i=0;i<2;i++)
        {
            var line=Root(post,i==0?"横扫界线":"震地界线");
            var pulse=Root(line,"收束",Up*.014f);
            quest.lessonLines[i]=line;quest.lessonRings[i]=pulse;
            var ink=new Batch(line,true);var time=new Batch(pulse,true);
            float radius=i==0?4:2.5f;
            int steps=i==0?28:48;
            for(int k=0;k<steps;k++)
            {
                var a=Turn(-90+(i==0?-70+5*k:7.5f*k));
                var d=Turn(-90+(i==0?-65+5*k:7.5f*(k+1)));
                if(i==0||k%4!=3)ink.Pipe(Scarlet,a*radius,d*radius,.036f,.036f,5,false);
                ink.Pipe(Gold,a*(radius-.18f),d*(radius-.18f),.012f,.012f,4,false);
                time.Pipe(Cream,a*radius,d*radius,.022f,.022f,4,false);
                if(i==0 && k==0)ink.Pipe(Gold,P(),a*radius,.022f);
                if(i==0 && k==steps-1)ink.Pipe(Gold,P(),d*radius,.022f);
            }
            ink.Flush();time.Flush();line.gameObject.SetActive(false);
        }
    }
    static void Sword(Batch b,Batch g,Vector3 p){
        b.Drum(Brass,p,.095f,.049f,.26f,5);
        b.Box(0xc8e7dc,p+Up*.581f,.103f,.84f,.048f);
        g.Box(Turquoise,p+P(0,.642f,-.0275f),.024f,.73f,.01f);
        b.Bar(Brass,p+P(-.244f,1.014f),p+P(.244f,1.014f),.061f);
        for(int s=-1;s<=1;s+=2)b.Bar(Jade,p+P(.119f*s,1.016f),p+P(.258f*s,.876f),.049f);
        b.Drum(Deep,p+Up*1.033f,.043f,.043f,.341f,8);
        b.Stone(Brass,p+Up*1.43f,.071f,.087f,.071f);
        g.Stone(Turquoise,p+P(0,1.006f,-.054f),.058f,.083f,.035f);
    }
    static void CampFriends(Batch b,Batch g,Transform tr){
        Keeper(b,P(-3,0,10.65f),-28,false);
        Tag(b,5,P(-3,1.07f,10.65f),P(1.1f,1.83f,1.09f),"记录员 · 船票与收藏");
        Name(b,P(-3,2.103f,10.65f),"记录员",1.02f,-28);
        Keeper(b,P(9.93f,0,6.88f),24,true);
        Tag(b,4,P(9.93f,1.158f,6.88f),P(1.12f,1.57f,.86f),"铁匠 · 切换特性");
        Anvil(b,g,P(9,0,6.1f),4,24);
        Name(b,P(9.56f,2.195f,6.9f),"铁匠",.79f,24);
        for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j+=2){
            var p=P(10.2f+s*2.66f,0,6.74f+j*2.04f);
            b.Box(Cedar,p+Up*1.85f,.211f,3.7f,.211f,0,true);
            b.Box(Brass,p+Up*.305f,.239f,.19f,.239f);
        }
        Roof(b,P(10.2f,3.68f,6.74f),7.1f,5.2f,1.64f);
        b.Drum(Ink,P(11.8f,0,7.31f),.947f,.724f,.57f,8);
        b.Drum(Cedar,P(11.8f,.57f,7.31f),.753f,.83f,.38f,8);
        g.Drum(Scarlet,P(11.8f,.95f,7.31f),.78f,.66f,.108f,8);
        for(int j=0;j<10;j++)g.Stone(j%3==0?Gold:Scarlet,P(11.8f,1.035f,7.31f)+Turn(j*37)*.511f,.18f,R(.045f,.092f),.16f);
        b.Block(P(11.8f,.52f,7.31f),P(1.45f,1.04f,1.45f));
        b.Drum(Beam,P(11.8f,2.03f,7.31f),1,.38f,.81f,8);b.Drum(Ink,P(11.8f,2.84f,7.31f),.321f,.333f,2.74f);
        Plinth(b,g,P(-7,0,1),10,"听铃",-51);
        Plinth(b,g,P(-7,0,3),11,"踩点",-51);
        Plinth(b,g,P(-7,0,5),12,"对练",-51);
        for(int j=0;j<36;j++){
            Vector3 dir=Turn(10*j);
            b.Box(Brass,P(-11,.028f,5)+dir*3.84f,.156f,.027f,.61f,j*10);
        }
        Gate(b,g,P(-11,0,9.55f),4.34f,4.36f);
        Name(b,P(-11,3.494f,9.28f),"鹿 角 桩",1.48f);
        for(int s=-1;s<=1;s+=2){
            b.Box(Beam,P(-3+s*1.26f,.44f,3.77f),.148f,.88f,.884f,0,true);
        }
        b.Box(Cedar,P(-3,.845f,3.77f),2.83f,.143f,1.42f,0,true);
        b.Box(0x9e8357,P(-3,.932f,3.77f),2.61f,.064f,1.27f);
        Vector3 prev=P(-4.21f,.967f,3.32f);
        quest.mapMarks=new GameObject[7];
        for(int i=0;i<7;i++){
            var p=P(-4.061f+i*.349f,.967f,3.67f+(i%2==0?.26f:-.22f));
            b.Bar(Blue,prev,p,.024f);
            b.Drum(i==0?Gold:Stone,p,.16f,.141f,.06f,6);
            if(i==0)Bell(b,g,p+Up*.164f,.178f);
            else if(i==3||i==5) b.Drum(Slate,p+Up*.062f,.079f,.055f,.13f+i*.046f,6);
            else b.Stone(Slate,p+Up*.11f,.104f,.152f,.111f);
            var mark=new Batch(b.root,"河图 · 航标 "+i,true);
            mark.Ring(Turquoise,p+Up*.061f,.143f,.011f,10);
            mark.Stone(Cream,p+Up*.445f,.054f,.095f,.054f);
            mark.Flush();
            quest.mapMarks[i]=mark.root.gameObject;
            prev=p;
        }
        b.Box(Ink,P(-3,.778f,3.015f),1.48f,.334f,.087f);
        Name(b,P(-3,.778f,2.956f),"六 岸 河 图",1.238f);
        Tag(b,14,P(-3,1,3.77f),P(2.81f,1.12f,1.49f),"河图 · 查看路线与收藏");
        Vector3 wheel=P(3.6f,1.22f,10.68f);
        quest.wheel=Root(tr,"沉睡的舵",wheel);
        var w=new Batch(quest.wheel);
        w.Ring(Cedar,P(),.487f,.077f,16,true);w.Ring(Brass,P(0,0,-.059f),.489f,.016f,16,true);
        for(int j=0;j<8;j++){
            Vector3 dir=Quaternion.Euler(0,0,j*45)*Up;
            w.Pipe(Beam,P(),dir*.684f,.039f);
            w.Stone(Brass,dir*.705f,.061f,.058f,.06f);
        }
        w.Stone(Gold,P(),.131f,.13f,.146f);
        w.Flush();
        b.Box(Beam,wheel+P(0,-.38f,.17f),.235f,1.631f,.235f,0,true);
        Tag(b,9,wheel,P(1.54f,1.58f,.61f),"转动旧木轮");
        b.Box(Cedar,P(6.7f,.265f,10.78f),1.96f,.527f,.773f,0,true);
        for(int j=-1;j<=1;j+=2)b.Box(Beam,P(6.7f+j*.68f,1.042f,10.93f),.136f,1.54f,.145f);
        for(int j=-1;j<=1;j+=2)
            for(int i=0;i<2;i++){
                var perch=P(6.7f+j*.68f,1.091f+i*.255f,10.825f);
                b.Box(Brass,perch,.071f,.04f,.214f);
                b.Box(Brass,perch+P(0,.034f,-.094f),.071f,.094f,.023f);
            }
        b.Box(Cedar,P(6.7f,.835f,10.92f),1.94f,.116f,.145f);
        Name(b,P(6.7f,2.192f,10.83f),"武 器 架",1.37f);
        var exhibit=Part(29,tr,"芽纹剑 · 展示");var gilt=Glow(exhibit);
        Sword(exhibit,gilt,P(6.7f,.513f,10.65f));exhibit.Flush();gilt.Flush();
        Tag(b,6,P(6.7f,1.093f,10.79f),P(2,1.8f,.92f),"武器架 · 试握或归还");
    }
    static void CampGates(Batch b,Batch g,Transform tr) {
        string[] names={"苔铃林庭","风蚀石峡","沉潮回廊","赤炉铸城","镜月行馆","雷冠高塔","归灯圣所"};
        Gate(b,g,P(0,0,16.84f),3.91f,4.96f);
        b.Box(Ink,P(0,3.981f,16.56f),3.03f,.58f,.16f);
        Name(b,P(0,3.981f,16.458f),"苔 铃 林 庭",2.49f);
        for(int i=0;i<7;i++){
            int dir=i%2==0?-1:1;
            float n=Mathf.Ceil(i*.5f);
            var p=P(dir*n*4,0,16.63f-.42f*n*n);
            if(i>0) {
                b.Drum(Slate,p,.785f,.625f,.348f,6);
                Light(b,g,p+Up*.348f,1.44f,false,false);
                Name(b,p+Up*3.07f,names[i],1.29f,dir*21f);
                Tag(b,15+i,p+Up*1.425f,P(1.65f,2.86f,1.4f),names[i]+" · 传送灯");
            }else{
                b.Drum(Brass,p,1,.87f,.197f);
                b.Drum(Deep,p+Up*.197f,.87f,.67f,.25f);
                Light(b,g,p+Up*.447f,1.49f);
                g.Ring(Turquoise,p+P(0,1.85f,.07f),1.32f,.022f,32,true);
                for(int j=0;j<18;j++){
                    Vector3 a=p+P(0,1.85f,.083f)+Quaternion.Euler(0,0,j*20)*Up*1.469f;
                    b.Stone(Brass,a,.084f,.083f,.069f);
                }
                Tag(b,2,p+Up*1.834f,P(4.04f,3.68f,1.25f),"林庭灯 · 出发 / 续行");
            }
            b.Block(p+Up*.65f,P(1.16f,1.3f,1.16f));
        }
        Plinth(b,g,P(-2.68f,0,13.56f),15,"重演林庭",-15,false);
        var savedSeed=seed;
        seed=new System.Random(7401);
        for(int j=-10;j<=10;j++){
            var p=P(j*1.406f,-.071f,18.63f);
            Shrub(b,p, R(.67f,1.47f));
            Grass(b,p+P(.27f,.105f,-.95f),.513f,15,true);
            if(j%3==1||j%3==-1)Tree(b,p+Z*1.25f,R(8,12),R(.59f,.82f),j%2==1||j%2==-1);
        }
        for(int j=0;j<33;j++){
            var pos=P(R(-2.12f,2.12f),R(.47f,3.88f),R(16.72f,18.12f));
            g.Stone(j%2==0?Gold:Turquoise,pos,.018f,.029f,.018f);
        }
        seed=savedSeed;
        var garden=Part(0,tr,"林庭复苏");
        for(int s=-1;s<=1;s+=2){
            Tree(garden,P(s*6.51f,-.43f,17.991f),7.3f,.59f,true);
            for(int j=0;j<11;j++)Grass(garden,P(s*R(1.9f,2.55f),.05f,2.32f+j*1.04f),.38f,16,true);
            Leaves(garden,P(s*3,0,10),2.55f,6,60,true);
            Tree(b,P(s*13,-.49f,17.71f),9.23f,.871f,true);
            Shrub(b,P(s*13,-.08f,17.71f),1.321f);
        }
        garden.Flush();
    }
}
