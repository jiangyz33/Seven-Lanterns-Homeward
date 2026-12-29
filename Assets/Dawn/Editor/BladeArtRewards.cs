using UnityEngine;

// All 21 weapons keep the existing grip, draw string, edge sample and charge
// pivots. Each silhouette is a single flat-shaded mesh in the original palette.
public static partial class BladeArt
{
    const int Cherry=0x8b273d, Scarlet=0xe94d38, FlameGold=0xffae40, Night=0x232039,
        Graphite=0x384256, SteelBlue=0x607998, SilverEdge=0xe4f2ef, Aqua=0x43e8cb,
        Malachite=0x0d7b82, Ice=0xa9ebff, Violet=0xaa83f5, Coral=0xf39281;
    static readonly string[] Keepsakes={
        "赤羽长锋","青莲流光","玄龟折刃","逐风双镰","千叶浮轮","四象铜仪",
        "白浪三叉","沧海月珠","冰晶魔眼","赤炭破城","熔星法槌","玄铁狮首",
        "疾隼长弓","流月星弧","螳螂反曲","突雷长锥","紫电双戟","金鳞钩镰",
        "燎原风灯","莲华天灯","金刚铜灯"
    };
    static readonly string[] Stamps={"青叶","银月","金日","紫星","烬凰"};

    static void MountRewards(Blade b)
    {
        b.styles=new GameObject[21];b.crests=new GameObject[35];
        var seals=new Mesh[5];
        for(int tier=0;tier<5;tier++)seals[tier]=Badge(tier);
        Vector3[] anchor={
            P(0,.139f,-.072f),P(0,.008f,-.046f),P(0,.412f,-.051f),
            P(0,.413f,-.05f),P(.044f,.16f,-.059f),P(0,.419f,-.047f),P(0,-.134f,-.161f)
        };
        float[] sizes={.84f,.81f,.91f,.97f,.76f,.86f,.84f};
        for(int w=0;w<7;w++)
        {
            for(int style=0;style<3;style++)
            {
                int i=w*3+style;
                var m=new Shape();
                switch(w)
                {
                    case 0:RewardSword(m,style);break;
                    case 1:RewardWheel(m,style);break;
                    case 2:RewardStaff(m,style);break;
                    case 3:RewardHammer(m,style);break;
                    case 4:RewardBow(m,style);break;
                    case 5:RewardSpear(m,style);break;
                    case 6:RewardLantern(m,style);break;
                }
                var t=Piece(b.hand,Keepsakes[i],m.Mesh(Keepsakes[i]));
                t.gameObject.SetActive(false);
                b.styles[i]=t.gameObject;
            }
            for(int tier=0;tier<5;tier++)
            {
                var mark=Piece(b.hand,"器印 · "+Stamps[tier],seals[tier],true);
                mark.localPosition=anchor[w];
                mark.localScale=Vector3.one*sizes[w];
                mark.gameObject.SetActive(false);
                b.crests[w*5+tier]=mark.gameObject;
            }
        }
        BladeRewardProof.Verify(b);
    }

    // Folded bevels along a curved spine. Separate faces, spine and cutting
    // edges stay visible in profile when turning the wrist in VR.
    static void Edge(Shape m,Vector3 a,Vector3 control,Vector3 b,float width,float thick,
        int shade,int face,int lip,float start=.18f,float finish=0,int steps=9)
    {
        Vector3 l=default,r=default,f=default,g=default,p=default;
        for(int k=0;k<=steps;k++){
            float u=k/(float)steps;
            Vector3 c=Vector3.Lerp(Vector3.Lerp(a,control,u),Vector3.Lerp(control,b,u),u);
            var along=Vector3.Lerp(control-a,b-control,u).normalized;
            var across=Vector3.Cross(Vector3.forward,along).normalized;
            var normal=Vector3.Cross(along,across).normalized;
            float bulge=Mathf.Lerp(start,finish,u)+(1f-(start+finish)*.5f)*Mathf.Sin(Mathf.PI*u);
            var left=c+across*(width*bulge);var right=c-across*(width*bulge);
            var front=c-normal*(thick*bulge);var back=c+normal*(thick*bulge);
            var ridge=Vector3.Lerp(right,front,.23f);
            if(k!=0)
            {
                m.Quad(l,left,front,f,shade);m.Quad(f,front,ridge,p,face);
                m.Quad(p,ridge,right,r,lip);m.Quad(r,right,back,g,lip);m.Quad(g,back,left,l,face);
            }
            l=left;r=right;f=front;g=back;p=ridge;
        }
    }
    static void Jewel(Shape m,Vector3 p,float radius,int dark,int light,int sides=8)
    {
        var z=Vector3.up*radius;
        m.Rod(p-z,p-z*.39f,radius*.08f,radius*.86f,dark,sides);
        m.Rod(p-z*.39f,p+z*.36f,radius*.86f,radius,light,sides);
        m.Rod(p+z*.36f,p+z,radius,.02f*radius,dark,sides);
    }
    static void Block(Shape m,Vector3 p,Vector3 h,int face,int flank,int top)
    {
        var x=Vector3.right*h.x;var y=Vector3.up*h.y;var z=Vector3.forward*h.z;
        Vector3 a=p-x-y-z,b=p-x+y-z,c=p+x+y-z,d=p+x-y-z;
        z*=2;
        m.Quad(a,b,c,d,face);m.Quad(a+z,d+z,c+z,b+z,face);
        m.Quad(a,a+z,b+z,b,flank);m.Quad(d,c,c+z,d+z,flank);
        m.Quad(b,b+z,c+z,c,top);m.Quad(a,d,d+z,a+z,flank);
    }
    static void Pole(Shape m,int style,float bottom,float top)
    {
        int baseTone=style==0?Cherry:style==1?Malachite:Graphite;
        Stem(m,bottom,top,baseTone);
        for(int k=0;k<4;k++){
            float y=Mathf.Lerp(.15f,top-.04f,k/3f);
            m.Rod(P(0,y),P(0,y+.008f),.029f,.03f,k%2==0?Gold:Sand);
        }
        for(int s=-1;s<=1;s+=2){
            var last=P(.024f*s,.117f);
            for(int j=1;j<=16;j++){
                float t=j/16f;
                var next=Quaternion.Euler(0,t*413,0)*P(.027f*s,Mathf.Lerp(.117f,top,t));
                m.Rod(last,next,.0031f,.0031f,style==1?Ice:Gold,4);
                last=next;
            }
        }
        Jewel(m,P(0,bottom-.013f),.044f,baseTone,Gold,6);
    }
    static void RewardSword(Shape m,int style)
    {
        int bind=style==0?Cherry:style==1?Pine:Night;
        m.Rod(P(0,-.161f),P(0,.161f),.023f,.026f,bind);
        for(int j=-5;j<=5;j++){
            float y=j*.022f;
            m.Rod(P(0,y),P(0,y+.007f),.024f,.025f,j%3==0?Gold:Bronze);
        }
        Jewel(m,P(0,-.158f),.042f,bind,Gold);
        m.Leaf(P(-.161f,.136f),P(.161f,.136f),.031f,.043f,Gold,Bronze);
        if(style==0)
        {
            Edge(m,P(0,.134f),P(-.075f,.499f),P(.081f,1.022f),.067f,.019f,Cherry,Scarlet,Sand,.81f);
            for(int j=0;j<5;j++){
                float y=.197f+j*.114f;
                m.Leaf(P(-.018f,y),P(-.131f+.008f*j,y+.165f),.023f,.014f,Cherry,j%2==0?FlameGold:Scarlet);
                m.Rod(P(-.018f,y,-.015f),P(-.101f+.008f*j,y+.137f,-.003f),.004f,.001f,Sand,4);
            }
            for(int s=-1;s<=1;s+=2)
                Edge(m,P(.021f*s,.112f),P(.139f*s,.125f),P(.174f*s,.274f),.024f,.022f,Cherry,FlameGold,Sand);
        }
        if(style==1)
        {
            m.Leaf(P(0,.132f),P(0,.978f),.026f,.022f,Foam,Aqua);
            for(int s=-1;s<=1;s+=2)
            {
                Edge(m,P(.016f*s,.125f),P(.116f*s,.512f),P(.001f*s,.934f),.024f,.012f,Malachite,Tide,Foam);
                for(int j=0;j<3;j++)
                    m.Leaf(P(0,.124f,-.008f*j),P(s*(.188f-.052f*j),.169f+.069f*j),
                        .027f,.022f,j==1?Malachite:Aqua,j==1?Foam:Sand);
            }
            m.Ring(P(0,.35f,-.001f),.067f,.009f,0,360,Gold,16);
        }
        if(style==2)
        {
            Edge(m,P(0,.123f),P(0,.447f),P(0,.962f),.083f,.021f,Night,SteelBlue,SilverEdge,.79f);
            for(int j=0;j<5;j++){
                float y=.249f+.102f*j;
                float r=.054f-j*.004f;
                m.Ring(P(0,y,-.024f),r,.009f,30,390,Gold,6);
                m.Leaf(P(0,y-r*.71f,-.022f),P(0,y+r*.75f,-.022f),r*.54f,.009f,Graphite,SteelBlue);
            }
            for(int s=-1;s<=1;s+=2){
                Edge(m,P(s*.035f,.204f),P(s*.2f,.125f),P(s*.12f,.004f),.034f,.023f,Graphite,Gold,Sand);
                m.Leaf(P(.043f*s,.527f),P(.098f*s,.806f),.033f,.011f,Graphite,SilverEdge);
            }
            m.Ring(P(0,.144f,-.034f),.093f,.017f,0,360,Gold,6);
        }
        Jewel(m,P(0,.135f,-.015f),.054f,bind,Gold,6);
    }
    static void RewardWheel(Shape m,int style)
    {
        var p=P(0,.18f);
        m.Rod(P(-.094f,0),P(.094f,0),.026f,.026f,Bronze);
        int n=style==0?16:style==1?24:8;
        for(int j=0;j<n;j++){
            float a=360f*j/n;
            m.Rod(p+At(.182f,a),p+At(.182f,a+360f/n),.024f,.024f,j%2==0?Gold:style==0?Cherry:style==1?Pine:Night,6);
        }
        if(style==0)for(int a=0;a<360;a+=180)
        {
            Edge(m,p+At(.192f,a-66),p+At(.481f,a+12),p+At(.281f,a+77),.046f,.021f,Cherry,Scarlet,Sand,.72f);
            Edge(m,p+At(.187f,a-55),p+At(.385f,a+15),p+At(.209f,a+55),.014f,.012f,Gold,FlameGold,Pearl);
            for(int j=0;j<3;j++)
                m.Leaf(p+At(.173f,a-57+j*17),p+At(.273f,a-63+j*17),.018f,.016f,Scarlet,Gold);
        }
        if(style==1){
            m.Ring(p,.146f,.009f,0,360,Gold,36);
            for(int j=0;j<16;j++){
                float a=22.5f*j;
                m.Leaf(p+At(.165f,a),p+At(j%2==0?.307f:.261f,a+28),.027f,.024f,j%2==0?Malachite:Tide,Aqua);
                m.Leaf(p+At(.181f,a,-.014f),p+At(.251f,a+21,-.024f),.009f,.008f,Gold,Foam);
                m.Leaf(p+At(.142f,a),p+At(.113f,a+14),.009f,.008f,Cloud,Foam);
            }
        }
        if(style==2)for(int i=0;i<4;i++){
            float a=i*90;
            m.Ring(p,.221f,.019f,a-39,a+39,Graphite,7);
            m.Leaf(p+At(.167f,a+45),p+At(.318f,a+45),.061f,.032f,Graphite,Gold);
            m.Ring(p+At(.242f,a+45,-.026f),.041f,.01f,0,360,Sand,4);
            Jewel(m,p+At(.241f,a+45,-.029f),.021f,Blue,Storm,5);
            m.Rod(p+At(.138f,a-45),p+At(.138f,a+45),.009f,.009f,Bronze,5);
            m.Rod(p,p+At(.172f,a),.012f,.009f,Gold,5);
        }
        if(style==2)Jewel(m,p,.047f,Night,Gold,6);
    }
    static void RewardStaff(Shape m,int style)
    {
        Pole(m,style,-.557f,.535f);
        var c=P(0,.711f);
        if(style==0){
            Edge(m,P(0,.5f),P(0,.713f),P(0,.992f),.046f,.027f,Blue,Ice,Pearl,.49f);
            for(int s=-1;s<=1;s+=2){
                Edge(m,P(0,.517f),P(s*.219f,.523f),P(s*.162f,.904f),.043f,.028f,Malachite,Tide,Foam);
                Edge(m,P(s*.068f,.538f),P(.227f*s,.592f),P(s*.235f,.764f),.02f,.012f,Gold,SilverEdge,Pearl);
                m.Leaf(P(.116f*s,.675f),P(.071f*s,.792f),.016f,.018f,Ice,Pearl);
            }
        }
        if(style==1){
            Jewel(m,c,.112f,Blue,Tide,12);
            m.Ring(c,.176f,.021f,156,480,Gold,40);
            m.Ring(c,.205f,.011f,6,330,Aqua,40);
            for(int j=0;j<5;j++){
                var p=c+At(.206f,j*72+18);
                Jewel(m,p,.028f,Iris,Moon,6);
                m.Leaf(p,c+At(.266f,j*72+18),.016f,.012f,Gold,Sand);
            }
            m.Ring(c+P(0,0,-.105f),.068f,.019f,109,367,Foam,17);
            Spark(m,c+P(.037f,.023f,-.108f),.021f,Sand);
        }
        if(style==2){
            for(int s=-1;s<=1;s+=2){
                Edge(m,c-P(.252f,0),c+P(0,.256f*s),c+P(.252f,0),.027f,.023f,Blue,Iris,Ice);
                m.Leaf(P(0,.488f),P(s*.215f,.731f),.027f,.036f,Graphite,Storm);
                for(int i=0;i<3;i++)m.Leaf(c+P(s*.063f*i,.1f),c+P(s*.106f*i,.246f-.039f*i),.028f,.02f,Ice,Storm);
            }
            Jewel(m,c,.099f,Iris,Storm,8);
            m.Ring(c-P(0,0,.085f),.083f,.013f,0,360,Gold,16);
            m.Leaf(c+P(0,-.076f,-.104f),c+P(0,.076f,-.104f),.017f,.007f,Night,Blue);
        }
    }
    static void RewardHammer(Shape m,int style)
    {
        Pole(m,style,-.365f,.641f);
        var c=P(0,.674f);
        if(style==0)
        {
            Block(m,c,P(.268f,.119f,.114f),Graphite,Cherry,Night);
            for(int s=-1;s<=1;s+=2){
                Block(m,c+P(s*.231f,0),P(.046f,.169f,.148f),Bronze,Gold,FlameGold);
                Block(m,c+P(s*.291f,0),P(.025f,.144f,.128f),Cherry,Scarlet,Ember);
                for(int j=-1;j<=1;j++){
                    m.Rod(c+P(s*.305f,j*.087f),c+P(s*.371f,j*.087f),.036f,.004f,Graphite,4);
                    m.Leaf(c+P(s*.05f,-.055f,-.116f),c+P(s*.17f,j*.081f,-.116f),.017f,.012f,Rust,FlameGold);
                }
            }
            Jewel(m,c+P(0,0,-.124f),.065f,Rust,Ember,6);
        }
        if(style==1)
        {
            Jewel(m,c,.178f,Rust,Ember,12);
            m.Ring(c,.214f,.019f,0,360,Gold,18);
            for(int i=0;i<10;i++){
                float a=i*36;
                m.Leaf(c+At(.155f,a),c+At(i%2==0?.285f:.235f,a+7),.044f,.043f,Gold,FlameGold);
                m.Leaf(c+At(.053f,a,-.162f),c+At(.16f,a+12,-.061f),.015f,.019f,Sand,Pearl);
            }
            for(int s=-1;s<=1;s+=2){
                m.Rod(c+P(s*.132f,0),c+P(.222f*s,0),.085f,.141f,Cherry,8);
                m.Rod(c+P(.222f*s,0),c+P(.256f*s,0),.144f,.101f,Gold,8);
            }
            Spark(m,c+P(0,0,-.173f),.073f,Pearl);
        }
        if(style==2){
            m.Rod(c-P(.23f,0),c+P(.23f,0),.137f,.137f,Graphite,10);
            for(int i=0;i<14;i++)
                m.Leaf(c+At(.085f,i*360f/14,-.105f),c+At(.197f,i*360f/14+19,-.135f),.031f,.035f,Bronze,Gold);
            Jewel(m,c+P(0,0,-.133f),.109f,Graphite,SteelBlue);
            for(int s=-1;s<=1;s+=2){
                m.Rod(c+P(.173f*s,0),c+P(.23f*s,0),.185f,.175f,Bronze);
                m.Rod(c+P(.23f*s,0),c+P(.283f*s,0),.177f,.143f,Graphite);
                m.Leaf(c+P(.022f*s,.014f,-.241f),c+P(.088f*s,.062f,-.23f),.013f,.009f,FlameGold,Sand);
                Jewel(m,c+P(.035f*s,-.042f,-.228f),.034f,Bronze,Gold);
                m.Leaf(c+P(.065f*s,-.048f,-.217f),c+P(.036f*s,-.132f,-.233f),.015f,.012f,SilverEdge,Pearl);
                m.Leaf(c+P(.061f*s,.066f,-.131f),c+P(.144f*s,.175f,-.116f),.038f,.036f,SteelBlue,Gold);
            }
            Jewel(m,c+P(0,-.018f,-.252f),.027f,Night,Graphite,6);
        }
    }
    static void RewardBow(Shape m,int style)
    {
        Stem(m,-.131f,.131f,style==1?Iris:Night);
        for(int s=-1;s<=1;s+=2){
            Vector3 a=P(0,.094f*s),nock=P(-.052f,.615f*s,-.207f);
            Vector3 p=style==0?P(.099f,.351f*s,.016f):style==1?P(.129f,.31f*s,-.044f):P(.151f,.357f*s,.049f);
            int face=style==0?Cherry:style==1?Iris:Graphite;
            int accent=style==0?FlameGold:style==1?Moon:Aqua;
            Edge(m,a,P(.067f,.211f*s,.056f),p,.046f,.03f,face,Gold,accent,.57f,.61f);
            Edge(m,p,P(.063f,.53f*s,-.067f),nock,.034f,.027f,face,accent,Sand,.88f,.41f);
            Jewel(m,nock,.019f,Bronze,Gold,5);
            if(style==0){
                for(int j=0;j<6;j++){
                    float u=j/6f;
                    var foot=P(.022f+.078f*u,s*(.161f+.188f*u));
                    m.Leaf(foot,foot+P(.132f-.091f*u,s*(.062f+.152f*u),-.059f),
                        .023f,.017f,j%2==0?Cherry:Scarlet,j%2==0?FlameGold:Gold);
                }
                m.Leaf(nock,nock+P(.068f,s*.102f,.08f),.021f,.016f,Scarlet,Sand);
            }
            if(style==1){
                Edge(m,a,P(-.048f,s*.37f,-.088f),nock,.012f,.009f,Iris,Moon,Pearl);
                var c=P(.055f,s*.31f,-.043f);
                m.Ring(c,.07f,.012f,0,360,Gold,24);
                m.Ring(c,.051f,.012f,54,302,Moon,18);
                Spark(m,c,.022f,Ice);
                for(int j=0;j<3;j++)Jewel(m,c+P(.066f-j*.027f,(.094f+.034f*j)*s,-.008f),.013f,Blue,Moon,5);
            }
            if(style==2){
                Edge(m,p,P(.315f,s*.146f,-.021f),P(.145f,s*.074f,-.068f),.036f,.021f,Pine,Jade,Foam);
                Edge(m,p,P(.186f,s*.447f,-.056f),P(.128f,s*.55f,-.086f),.027f,.019f,Graphite,Gold,Foam);
                for(int j=0;j<4;j++)
                    m.Leaf(P(.09f,.287f*s),P(.007f,.36f*s+j*.045f*s,-.094f),.017f,.019f,Jade,Gold);
                Jewel(m,p,.043f,Pine,Aqua,6);
            }
        }
    }
    static void RewardSpear(Shape m,int style)
    {
        Pole(m,style,-.629f,.866f);
        if(style==0)
        {
            Edge(m,P(0,.81f),P(0,1.126f),P(0,1.42f),.049f,.044f,Blue,SteelBlue,SilverEdge,.81f);
            for(int j=0;j<5;j++){
                float y=.866f+.058f*j;
                m.Ring(P(0,y,-.041f),.054f-.006f*j,.009f,0,360,j%2==0?Gold:Storm,4);
            }
            for(int s=-1;s<=1;s+=2)
                Edge(m,P(0,.776f),P(.133f*s,.87f),P(.043f*s,1.081f),.019f,.017f,Cherry,Scarlet,Gold);
        }
        if(style==1)
        {
            m.Leaf(P(0,.812f),P(0,1.41f),.054f,.036f,Iris,Storm);
            for(int s=-1;s<=1;s+=2)
            {
                Edge(m,P(0,.841f),P(.218f*s,.936f),P(.114f*s,1.29f),.042f,.022f,Iris,Violet,Ice);
                Edge(m,P(.024f*s,.926f),P(.127f*s,.983f),P(.179f*s,1.131f),.016f,.016f,Blue,Gold,Pearl);
                m.Leaf(P(.091f*s,.901f),P(.124f*s,.77f),.023f,.017f,Gold,Violet);
            }
            m.Ring(P(0,.963f),.101f,.009f,0,360,Gold,12);
            Jewel(m,P(0,.966f,-.041f),.048f,Blue,Ice);
        }
        if(style==2)
        {
            Edge(m,P(0,.76f),P(.037f,1.087f),P(-.053f,1.396f),.067f,.031f,Graphite,SteelBlue,Sand,.62f);
            Edge(m,P(.004f,1.186f),P(.324f,1.03f),P(.156f,.786f),.052f,.023f,Night,Gold,SilverEdge);
            Edge(m,P(-.037f,1.077f),P(-.071f,.917f),P(-.145f,.869f),.039f,.02f,Night,Bronze,Sand);
            for(int i=0;i<6;i++)
                m.Leaf(P(-.031f,.851f+.052f*i,-.033f),P(.046f,.91f+.052f*i,-.032f),.022f,.009f,Bronze,Gold);
        }
    }

    static void RewardLantern(Shape m,int style)
    {
        var c=P(0,-.259f);
        m.Ring(P(0,-.064f),.086f,.02f,-39,219,Gold,18);
        m.Rod(P(0,-.111f),P(0,-.143f),.076f,.115f,Bronze);
        int n=style==0?6:style==1?9:4;
        int col=style==0?Scarlet:style==1?Aqua:Gold;
        Jewel(m,c,.112f,style==1?Ice:Ember,style==1?Foam:Sand,n);
        for(int i=0;i<n;i++){
            var u=Quaternion.Euler(0,i*360f/n,0)*Vector3.forward;
            Vector3 a=c+u*.083f-Vector3.up*.132f;
            if(style==0)
            {
                var h=c+u*.119f;
                m.Rod(a,h,.017f,.011f,Cherry,5);
                m.Rod(h,c+u*.12f+Vector3.up*.13f,.012f,.015f,Gold,5);
                m.Leaf(h,h+u*.046f+Vector3.up*.071f,.023f,.02f,Scarlet,FlameGold);
                m.Rod(a,a-Vector3.up*.113f,.011f,.002f,Scarlet,4);
            }
            if(style==1)
            {
                m.Leaf(a,c+u*.208f+Vector3.up*.008f,.045f,.028f,Malachite,Aqua);
                m.Leaf(a,c+u*.157f+Vector3.up*.061f,.034f,.021f,Aqua,Foam);
                Jewel(m,c+u*.148f+Vector3.up*.106f,.017f,Blue,Gold,5);
                m.Rod(c+u*.119f,c+u*.102f+Vector3.up*.128f,.004f,.008f,Gold,4);
            }
            if(style==2)
            {
                var middle=c+u*.19f;
                m.Rod(a,middle,.026f,.029f,Graphite,5);
                m.Rod(middle,c+u*.067f+Vector3.up*.14f,.031f,.022f,Gold,5);
                Jewel(m,middle,.039f,Graphite,Bronze,6);
                m.Rod(c,c+u*.237f,.043f,.007f,Bronze,4);
            }
        }
        m.Rod(c-Vector3.up*.106f,c-Vector3.up*.151f,.123f,.07f,Gold,n);
        m.Rod(c+Vector3.up*.125f,c+Vector3.up*.157f,.158f,.059f,style==2?Graphite:Bronze,n);
        m.Leaf(P(0,-.4f),P(0,-.571f),.032f,.026f,Bronze,col);
        Jewel(m,P(0,-.42f),.032f,Gold,col);
    }
    static Mesh Badge(int tier)
    {
        var m=new Shape();
        var p=Vector3.zero;
        // Dark enamel and an interrupted gilt rim separate every mark from
        // its backing, including bright lamps and reflective sword guards.
        m.Rod(P(0,0,-.004f),P(0,0,.019f),.047f,.038f,Ink,12);
        m.Ring(P(0,0,-.006f),.048f,.005f,0,360,Gold,24);
        m.Ring(P(0,0,-.007f),.041f,.0015f,0,360,Sand,24);
        p.z=-.011f;
        if(tier==0)
        {
            m.Leaf(p+P(-.019f,-.028f),p+P(.021f,.034f),.018f,.004f,Jade,Aqua);
            m.Rod(p+P(-.021f,-.032f,-.005f),p+P(.013f,.023f,-.005f),.002f,.001f,Foam,4);
            m.Leaf(p+P(-.013f,-.012f),p+P(-.031f,.014f),.008f,.003f,Cloud,Jade);
        }
        if(tier==1)
        {
            m.Ring(p,.033f,.011f,87,318,Ice,24);
            m.Ring(p-P(0,0,.001f),.033f,.003f,78,335,Pearl,24);
            Spark(m,p+P(.017f,.009f),.012f,Pearl);
            m.Leaf(p+P(-.011f,.043f),p+P(0,.072f),.009f,.006f,SteelBlue,Ice);
        }
        if(tier==2)
        {
            Jewel(m,p,.023f,FlameGold,Pearl,8);
            for(int j=0;j<12;j++){
                float a=30*j;
                m.Leaf(p+At(.026f,a),p+At(j%3==0?.069f:.039f,a),.006f,.004f,Ember,Sand);
            }
        }
        if(tier==3)
        {
            for(int j=0;j<8;j++){
                float a=j*45f;
                m.Leaf(p+At(.004f,a),p+At(j%2==0?.077f:.034f,a),.011f,.006f,Iris,Violet);
                m.Leaf(p+At(.007f,a,-.007f),p+At(.029f,a,-.008f),.003f,.003f,Moon,Pearl);
            }
            Jewel(m,p-P(0,0,.009f),.014f,Violet,Foam);
        }
        if(tier==4)
        {
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<3;j++){
                    var a=p+P(s*.009f,.002f-.011f*j);
                    var tip=p+P(s*(.11f-.014f*j),.073f-.03f*j);
                    Edge(m,a,p+P(.066f*s,-.014f*j),tip,.011f,.006f,Cherry,j==1?Ember:FlameGold,Pearl,0,0,5);
                }
                m.Leaf(p+P(0,-.01f),p+P(s*.028f,-.067f),.009f,.006f,Scarlet,FlameGold);
            }
            m.Leaf(p+P(0,-.03f,-.014f),p+P(0,.048f,-.014f),.012f,.006f,Ember,Sand);
            Spark(m,p+P(0,.017f,-.022f),.014f,Pearl);
        }
        return m.Mesh("器印"+Stamps[tier]);
    }
}
