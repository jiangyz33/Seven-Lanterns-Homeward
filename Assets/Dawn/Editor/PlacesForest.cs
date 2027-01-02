using UnityEngine;

public static partial class Places
{
    static void Grove(Transform tr){
        Surroundings(tr);
        ForestApproach(tr);
        NorthPier(tr);
        Bridge(tr);
        Underpass(tr);
        Sanctuary(tr);
        Court(tr);
        LowerTimbers(tr);
    }
    // The view from below reveals how the two landings are fastened, while
    // keeping the line of sight between the underpass and the bridge open.
    static void LowerTimbers(Transform tr) {
        var b=new Batch(tr,"山壁 · 木撑与悬根");var g=Glow(b);
        for(int j=0;j<14;j++){
            var anchor=P(-15.5f+j*2.67f,-.3f,j<8?81:87.59f);
            b.Box(Beam,anchor-Up*3.97f,.55f,8.19f,.46f);
            b.Bar(Cedar,anchor-Up*2.13f,anchor+X*1.27f,.267f);
            b.Bar(Cedar,anchor-Up*2.13f,anchor-X*1.27f,.267f);
            b.Box(Brass,anchor-Up*.367f,.591f,.096f,.52f);
            b.Box(Brass,anchor-Up*2.29f,.598f,.096f,.52f);
            Vine(b,anchor-Z*.265f,anchor-Up*R(1.36f,2.97f)-Z*.216f,j%3==2);
        }
        b.Box(Clay,P(-5.5f,-.5f,81),23,.33f,.32f);
        b.Box(Clay,P(13.5f,-.5f,87.61f),15,.33f,.32f);
        for(int j=0;j<10;j++){
            var p=P(12.57f,-3.3f,74.1f+j*1.33f);
            float dy=j*.436f;
            b.Stone(Rock(),p+Up*(dy-1.9f),1.52f,3.83f,1.87f);
            Shrub(b,p+Up*(dy+.045f),1.11f);
            if(j%3==0)Tree(b,p+Up*dy,8.613f,.678f,j==3);
        }
        for(int j=0;j<19;j++){
            var p=P(-7.11f+j*.701f,-3.985f,80.47f);
            b.Stone(Green(),p+Up*R(.035f,.22f),.569f,.338f,.431f);
            Grass(b,p-Z*.29f,.381f,9,true);
            var anchor=p+P(.247f,3.29f,-.054f);
            b.Stone(Crawl(),anchor,.562f,.411f,.46f);
            if(j%2==1)Vine(b,anchor,anchor-Up*R(.61f,1.85f),true);
        }
        for(int j=0;j<26;j++){
            var a=P(R(-6.88f,4.29f),R(-3.9f,-1.38f),R(74.623f,80.04f));
            g.Stone(Turquoise,a,.023f,.031f,.024f);
        }
        for(int j=0;j<10;j++){
            float z=71.7f+j*.77f;
            var p=P(-15.8f+.17f*Mathf.Sin(z),.021f,z);
            Grass(b,p,.57f,14,true);
            if(j%3==1) {
                Light(b,g,p+P(.38f,2.37f,0),.73f,true);
                b.Bar(Rope,p+P(.38f,3.51f,0),p+P(.38f,6.52f,0),.02f);
            }
            var d=P(R(.7f,1.81f),0,R(-.6f,.7f));
            var target=p+d;
            Vine(b,p+Up*6,target+Up*R(2.83f,3.98f),true);
            b.Pipe(Bark,p+Up*R(.61f,2.21f),target-Up*.17f,.226f,.058f);
        }
        for(int j=0;j<8;j++){
            var p=P(-15.33f,.687f,74.31f);
            var dir=Turn(j*45f);
            b.Stone(Deep,p+dir*.78f-Up*.58f,.27f,.28f,.36f);
            g.Stone(Turquoise,p+dir*.81f-Up*.32f,.039f,.064f,.038f);
        }
        Leaves(b,P(-12.9f,.071f,73.3f),3.42f,4.8f,93);
        Leaves(g,P(-14.24f,.09f,74.31f),1.69f,1.82f,26,true);
        for(int j=0;j<36;j++){
            var p=P(-3.92f+R(-.82f,.79f),R(-3.258f,-2.22f),76.17f+R(-.42f,.48f));
            g.Stone(Cream,p,.012f,.021f,.012f);
        }
        b.Flush();g.Flush();
    }
    static void Surroundings(Transform tr){
        var b=new Batch(tr,"雾谷与高林");var g=Glow(b);
        Sky(b,P(2,0,91),40,51,false);
        b.Box(Deep,P(0,-8.88f,92),110,.25f,112);
        Land(b,P(-14,-.92f,50),P(-14,-.92f,65),7);
        Land(b,P(-21,-.97f,66),P(-21,-.97f,100),12);
        Land(b,P(-18,-.97f,96),P(0,-.97f,96),7);
        Land(b,P(0,-.95f,102),P(0,-.95f,126),9);
        Land(b,P(-1,-.97f,129),P(29,-.97f,129),10);
        Land(b,P(28,-.9f,127),P(28,-.9f,97),12);
        Land(b,P(22.94f,-.94f,99),P(22.94f,-.94f,66),12);
        Land(b,P(19,-.93f,61),P(13,-.93f,54),5);
        Land(b,P(-5,-.9f,54),P(7,-.9f,53),6);
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<4;i++){
                var pos=P((6.98f+R(.3f,1.22f))*s,-.68f,57.64f+i*2.58f);
                Tree(b,pos,R(8.43f,14.5f),R(.72f,1.2f),i==2);
                Shrub(b,pos+Up*.82f,1.527f);
            }
        }
        for(int i=0;i<6;i++){
            Vector3 p=P(16+R(-1.3f,1.41f),-3.45f,65+3.17f*i);
            Tree(b,p,R(11,16),R(.78f,1.61f),i%3==1);
            Shrub(b,p+Up*2.87f,2.203f);
        }
        // The giant bell remains on the northern skyline from the first trail.
        b.Push(P(14,0,128));g.Push(P(14,0,128));
        for(int s=-1;s<=1;s+=2){
            b.Box(Ink,P(s*5.1f,2.25f),2.77f,7,4.2f);
            b.Drum(Beam,P(s*5.1f,4),.772f,.644f,11.9f,10);
            b.Drum(Red,P(s*5.1f,6),.834f,.833f,1.17f,10);
            b.Drum(Brass,P(s*5.1f,7.2f),.844f,.844f,.16f,10);
            b.Bar(Cedar,P(s*5.1f,11),P(s*2.3f,15),.68f);
            for(int j=0;j<6;j++)Vine(b,P(s*(j+2.55f),14.61f,.63f),P(s*(j+2.33f),R(4,11),-.45f),j%3==1);
        }
        b.Box(Red,P(0,14.83f,0),16,.69f,.61f);
        Roof(b,Up*16.17f,17,8.4f,3.8f);
        Bell(b,g,Up*6.37f,5.53f);
        for(int j=0;j<5;j++)RopeCord(b,P(-5.28f,7+j*.31f,-.22f),P(5.28f,9.61f+j*.37f,-.24f),2.11f+j*.17f,j==0);
        b.Pop();g.Pop();
        b.Flush();g.Flush();
    }
    // A single visual language for cuttable links: two bindings, three leaves,
    // a bright seam and a copper knot. Structural ropes never use this mark.
    static void Knot(Batch b,Vector3 p,int id,string label,Vector3 top,Vector3 foot,float yaw=0){
        var g=Glow(b);
        b.Pipe(Crawl(),top,p,.111f,.086f,8);
        b.Pipe(Crawl(),p,foot,.087f,.125f,8);
        b.Stone(Pine,p,.224f,.34f,.197f);
        for(int s=-1;s<=1;s+=2){
            b.Drum(Brass,p+Up*(.175f*s-.031f),.188f,.188f,.062f);
            g.Drum(Turquoise,p+Up*(.228f*s-.018f),.163f,.164f,.036f);
        }
        for(int j=0;j<3;j++){
            Vector3 d=Turn(120*j+yaw);
            b.Tri(Leaf,p+.25f*Up,p+.46f*d+.385f*Up,p+.094f*Up,true);
        }
        for(int j=0;j<4;j++){
            Vector3 v=p+Turn(j*90+yaw)*.197f;
            g.Stone(Turquoise,v,.066f,.129f,.066f);
        }
        Tag(b,id,p,P(1.12f,1.53f,1.15f),label,yaw);
        g.Flush();
    }
    static void Tangle(Batch b,Vector3 p,float width,float height,float yaw=0){
        b.Push(p,yaw);
        for(int i=0;i<9;i++){
            var a=P(R(-.48f,.48f)*width,0,R(-.155f,.16f));
            var z=P(R(-.49f,.49f)*width,height*R(.74f,1.22f),R(-.15f,.11f));
            var joint=Vector3.Lerp(a,z,.57f)+P(R(-.57f,.62f),0,0);
            b.Pipe(Bark,a,joint,.135f,.099f);
            b.Pipe(Crawl(),joint,z,.103f,.012f);
            b.Pipe(Bark,joint,joint+P(R(-.45f,.41f),.36f),.069f,0);
        }
        b.Block(Up*height*.5f,P(width,height,.31f));b.Pop();
    }
    static void PortalBack(Batch b,Batch g,Vector3 p,float yaw=0){
        Light(b,g,p,1.15f);
        b.Ring(Brass,p+Up*1.24f,.572f,.04f,18,true);
        Tag(b,22,p+Up*.935f,P(1.31f,1.91f,1.14f),"返回余灯驿");
    }
    static void ForestApproach(Transform tr){
        var b=new Batch(tr,"林间驿站 · 断桥南台");var g=Glow(b);
        Platform(b,P(0,0,65),12,16,false);
        Fence(b,-5.92f,57,5.92f,57);Fence(b,-5.92f,57,-5.92f,67.81f);
        Fence(b,5.92f,57,5.92f,72.96f);Fence(b,-5.92f,72.95f,-2.15f,72.95f);
        Fence(b,2.15f,72.95f,5.92f,72.95f);
        Gate(b,g,P(0,0,64.79f),5.32f,4.595f);
        b.Box(Beam,P(0,3.838f,64.51f),2.66f,.61f,.1f);
        Name(b,P(0,3.838f,64.439f),"苔 铃 林 庭",2.39f);
        PortalBack(b,g,P(4.37f,0,61.95f),37);
        Bird(b,g,P(-2.06f,0,61.86f),-28);
        for(int s=-1;s<=1;s+=2) {
            for(int j=0;j<6;j++){
                Shrub(b,P(s*5.49f,-.06f,58.8f+j*1.334f),R(.63f,1.03f));
                Grass(b,P(s*R(2.674f,4.26f),0,59.55f+j*1.43f),.61f,18,true);
            }
            for(int j=0;j<9;j++)
                b.Box(Pick(Stone,0x728577,0x7a857c),P(s*.642f+R(-.06f,.06f),.018f,61.03f+j*1.31f),1.22f,.051f,1.24f,R(-4f,4f));
        }
        for(int j=0;j<9;j++){
            Vector3 p=P(-.27f-.658f*j,.063f,68.19f+1.357f*Mathf.Sin(j*.24f)+(j%2==0?.148f:-.13f));
            for(int s=-1;s<=1;s+=2)b.Box(Gold,p+Z*.044f*s,.153f,.011f,.056f,-23+j*3+s*9);
        }
        Leaves(b,P(0,.048f,64.9f),5.74f,7.49f,276);
        Leaves(g,P(0,0,67),5,5,37,true);
        Light(b,g,P(-2.66f,0,72.52f),1.05f);
        b.Box(Brass,P(0,.041f,72.85f),4.13f,.072f,.29f);
        b.Box(Beam,P(3.61f,.086f,71.3f),2.21f,.161f,2.12f);
        var lid=Part(12,tr,"南台 · 桥锁扣紧的梯口");
        for(int j=0;j<6;j++)lid.Box(WoodTone(),P(2.831f+j*.31f,.179f,71.3f),.286f,.089f,1.89f);
        lid.Box(Brass,P(3.62f,.232f,71.3f),2.08f,.072f,.31f);
        lid.Ring(Brass,P(3.62f,.299f,71.3f),.191f,.042f);
        lid.Flush();
        var down=Part(13,tr,"桥底 · 降梯");var light=Glow(down);
        down.Box(Soot,P(3.59f,.181f,71.3f),1.87f,.052f,1.89f);
        for(int j=0;j<4;j++)down.Box(Cedar,P(3.59f,.213f,70.62f+j*.43f),1.43f,.06f,.142f);
        light.Ring(Turquoise,P(3.59f,.26f,71.3f),.75f,.022f);
        for(int j=-1;j<=1;j+=2)light.Bar(Cream,P(3.61f,.285f,71.6f),P(3.61f+j*.37f,.285f,71.18f),.024f);
        Tag(down,35,P(3.609f,.745f,71.3f),P(2.26f,1.84f,2.24f),"沿底梯进入根道");
        light.Flush();down.Flush();
        b.Flush();g.Flush();

        b=new Batch(tr,"空心树腹 · 侧窗");g=Glow(b);
        Platform(b,P(-11.5f,0,70),11,6,true);
        Platform(b,P(-13,0,77),8,8,true);
        Fence(b,-17,67,-6,67);Fence(b,-6,67,-6,67.81f);
        Fence(b,-17,67,-17,81);Fence(b,-9,73,-9,81);Fence(b,-9,73,-6,73);
        // Hollow tree formed from segmented curved staves. The east opening
        // is wide enough to inspect the hinge of the raised bridge in profile.
        var center=P(-13,0,74);
        for(int k=0;k<22;k++){
            float a=k*360f/22;
            var dir=Turn(a);
            Vector3 foot=center+P(dir.x*4.32f,-.31f,dir.z*6.85f);
            bool open=dir.x>.5f||dir.z>.78f;
            var high=center+P(dir.x*3.54f,6.85f,dir.z*5.733f);
            b.Pipe(Bark,open?Vector3.Lerp(foot,high,.54f):foot,high,1.062f,.839f,8,false);
            b.Pipe(Bark,high,high-dir*.73f+Up*4.1f,.893f,.74f,8,false);
            if(k%2==0){
                Vine(b,high-dir*.81f,high-dir*1.1f-Up*R(1.45f,3.16f),true);
                b.Stone(Green(),high+Up*4.14f,2.83f,1.31f,3.27f);
            }
            if(!open)Shrub(b,foot+Up*.52f,.911f);
        }
        var br=Part(25,tr,"拦路枯枝");
        Tangle(br,P(-6,0,70.39f),5.24f,2.61f,90);
        Knot(br,P(-5.66f,1.21f,70.29f),23,"砍开枯枝",P(-5.67f,2.66f,71.81f),P(-5.67f,0,69.14f));
        br.Flush();
        Light(b,g,P(-8.1f,0,68.16f));
        Bird(b,g,P(-9.72f,0,75.69f),37);
        Vector3 axle=P(-15.33f,.916f,74.31f);
        b.Drum(Ink,axle-Up*.92f,.87f,.737f,.69f,8);
        b.Push(axle,-54);
        b.Ring(Brass,P(),.71f,.071f,12,true);
        for(int j=0;j<8;j++)b.Bar(Cedar,P(),Quaternion.Euler(0,0,j*45)*Up*.78f,.092f);
        b.Pop();
        var sword=Part(2,tr,"绞盘 · 被封住的剑");var sheen=Glow(sword);
        sword.Push(axle,-54,1.18f);sheen.Push(axle,-54,1.18f);
        Sword(sword,sheen,P(0,-.226f,-.26f));
        sword.Pop();sheen.Pop();
        Tag(sword,24,axle+P(.17f,.451f,-.174f),P(1.36f,1.76f,1.11f),"取下绞盘中的芽纹剑");
        sheen.Flush();sword.Flush();
        for(int s=-1;s<=1;s+=2){
            b.Box(Beam,P(-13+s*2.05f,1.66f,78),.33f,3.32f,.394f);
            b.Bar(Red,P(-13+s*2.05f,2.3f,78),P(-13+s*1.281f,3.3f,78),.15f);
            Rail(b,P(-13+s*2.05f,0,78),P(-13+s*4,0,78));
        }
        b.Box(Cedar,P(-13,3.261f,78),5,.315f,.39f);
        var brace=Part(3,tr,"短梯 · 承重藤");
        for(int j=0;j<6;j++)brace.Box(WoodTone(),P(-13,j*.42f+.33f,78),3.64f,.22f,.247f);
        for(int s=-1;s<=1;s+=2)brace.Box(Beam,P(-13+s*1.64f,1.46f,78),.24f,2.93f,.294f);
        brace.Block(P(-13,1.63f,78),P(4.16f,3.25f,.4f));
        Knot(brace,P(-13,1.249f,77.71f),25,"切断短梯吊藤",P(-13,3.31f,77.63f),P(-13,.31f,77.71f));
        brace.Flush();Bell(b,g,P(-11.13f,2.26f,77.737f),.61f);
        var ladder=Part(4,tr,"短梯已落下");
        for(int j=0;j<6;j++)ladder.Box(WoodTone(),P(-13,.041f,78.24f+j*.428f),3.63f,.071f,.339f);
        for(int s=-1;s<=1;s+=2)ladder.Box(Cedar,P(-13+s*1.686f,.102f,79.43f),.15f,.171f,2.83f);
        ladder.Flush();
        g.Flush();b.Flush();
    }


    static void NorthPier(Transform tr){
        var b=new Batch(tr,"荆棘祭所 · 绞盘与锻台");var g=Glow(b);
        Platform(b,P(-5.5f,0,87),23,12,false);
        Fence(b,-17,81,-17,93);Fence(b,-17,93,6,93);
        Fence(b,-9,81,-2.15f,81);Fence(b,2.15f,81,6,81);
        Fence(b,6,81,6,88.32f);Fence(b,6,91.74f,6,93);
        for(int j=0;j<12;j++){
            Shrub(b,P(-16.54f+j*1.67f,-.09f,92.72f),R(.67f,1.24f));
            Grass(b,P(-16.24f+j*1.68f,.05f,92.32f),.71f,15,true);
        }
        for(int i=0;i<4;i++) Shrub(b,P(-16.75f,-.046f,82.16f+i*2.96f),1.4f);
        Leaves(b,P(-5,0,87),10.66f,5.49f,343);
        b.Ring(0x8f885e,P(-6,.014f,87),4.27f,.03f,36);
        for(int j=0;j<5;j++){
            var pt=P(-8,.011f,85.34f)+Turn(j*58)*R(1.62f,2.41f);
            b.Stone(Ink,pt,.428f,.017f,.694f);
            b.Stone(0x657872,pt,.29f,.037f,.526f);
        }
        var snare=Part(5,tr,"守卫 · 吊枝");
        Knot(snare,P(-10.49f,1.36f,83.65f),26,"放下树杈",P(-9.43f,4.64f,84),P(-11.35f,0,84.18f));
        Vector3 trap=P(-9,0,84);
        snare.Pipe(Bark,trap+P(0,3.82f),trap+P(.76f,4.96f),.226f,.084f);
        snare.Pipe(Bark,trap+P(0,3.82f),trap+P(-.74f,5.07f),.224f,.073f);
        snare.Stone(Green(),trap+Up*4.91f,1.78f,.66f,1.1f);
        snare.Flush();
        var fork=Part(6,tr,"守卫 · 盾击陷阱");
        for(int s=-1;s<=1;s+=2){
            fork.Pipe(Bark,trap,trap+P(s*.72f,1.56f),.214f,.064f);
            fork.Pipe(Pine,trap+P(s*.42f,.92f),trap+P(s*1.2f,1.28f),.146f,.026f);
            fork.Stone(Green(),trap+P(s*1.2f,1.28f),.47f,.251f,.41f);
        }
        var clue=Glow(fork);clue.Ring(Turquoise,trap+Up*.044f,1.09f,.024f);
        clue.Flush();fork.Flush();
        b.Bar(Bark,P(-13,6.15f,82),P(-8.55f,4.97f,84),.33f);
        b.Pipe(Bark,P(-13,6.15f,82),P(-16,3.11f,86),.376f,.44f);
        Tree(b,P(-17.92f,.12f,86),11,1.24f,true);
        Anvil(b,g,P(2.5f,0,90),31);
        for(int s=-1;s<=1;s+=2)b.Bar(Brass,P(3.875f,2.13f,90+s*.697f),P(3.875f,3.73f,90+s*.697f),.025f);
        for(int s=-1;s<=1;s+=2){
            b.Drum(Beam,P(2.53f+s*2,0,91),.197f,.148f,3.72f);
            Light(b,g,P(2.53f+s*1.647f,0,90.54f),.81f);
        }
        Roof(b,P(2.53f,3.73f,91),5.71f,3.592f,1.12f);
        Bird(b,g,P(-1.52f,0,90.71f));
        g.Flush();b.Flush();
    }
    static void Bridge(Transform tr){
        quest.bridge=Root(tr,"铜轴 · 断桥",P(0,0,81));
        var board=new Batch(quest.bridge);var trim=Glow(board);
        for(int j=0;j<20;j++){
            board.Box(WoodTone(),P(0,-.121f,-.2f-j*.4f),4.04f,.246f,.389f);
            for(int s=-1;s<=1;s+=2)board.Drum(Brass,P(1.71f*s,0,-.2f-j*.4f),.045f,.045f,.026f,6);
        }
        for(int s=-1;s<=1;s+=2){
            board.Box(Beam,P(1.708f*s,-.283f,-4),.33f,.31f,8);
            board.Box(Brass,P(1.96f*s,.011f,-4),.111f,.044f,8);
            board.Bar(Cedar,P(1.68f*s,-.406f,-.31f),P(-1.68f*s,-.406f,-7.64f),.192f);
            board.Bar(Cedar,P(1.68f*s,.022f,-.41f),P(-1.68f*s,.022f,-7.57f),.099f);
        }
        board.Box(Gold,P(0,-.105f,-7.92f),4.06f,.276f,.16f);
        board.Ring(Brass,P(0,.04f,-4),.89f,.072f,24);
        for(int j=0;j<8;j++){
            var dir=Turn(j*45);
            board.Bar(Brass,P(0,.051f,-4)+dir*.36f,P(0,.051f,-4)+dir*.78f,.071f);
            trim.Stone(Cream,P(0,.073f,-4)+dir*.84f,.057f,.066f,.061f);
        }
        board.Flush();trim.Flush();
        quest.bridge.localRotation=Quaternion.Euler(90,0,0);
        var deck=Part(9,tr,"桥板 · 锁定状态");
        deck.Block(P(0,-.17f,77),P(4.22f,.34f,8.07f));
        Fence(deck,-2.05f,73,-2.05f,81);Fence(deck,2.05f,73,2.05f,81);
        // After the pin drops there is no cuttable knot on the hinge.
        deck.Pipe(Pine,P(2.32f,1.83f,81.37f),P(1.58f,.18f,81.12f),.083f);
        deck.Pipe(Brass,P(1.58f,.18f,81.12f),P(-1.65f,.18f,81.12f),.073f);
        for(int s=-1;s<=1;s+=2)deck.Drum(Gold,P(s*1.6f,.189f,81.12f),.126f,.153f,.155f,8);
        deck.Flush();
        var fence=Part(10,tr,"岸边 · 保险链");
        // Until the span is locked, the bonus alcove has a fixed exit to the
        // north pier but must not provide a shortcut into the unlit root path.
        Tangle(fence,P(-2.51f,-4,78),6,3.31f,90);
        for(int j=0;j<2;j++){
            float z=j==0?73:81;
            fence.Block(P(0,1.83f,z),P(4.35f,3.66f,.23f));
            RopeCord(fence,P(-2.13f,1.11f,z),P(2.13f,1.11f,z),.49f,false);
        }
        fence.Flush();
        var b=new Batch(tr,"保险链与铜轴");var g=Glow(b);
        for(int s=-1;s<=1;s+=2){
            b.Drum(Beam,P(s*2.328f,-7,81.16f),.29f,.174f,16.6f);
            for(int j=0;j<4;j++)b.Drum(Brass,P(s*2.328f,j*2.94f+.39f,81.16f),.227f,.23f,.16f);
            for(int j=0;j<17;j++){
                var p=P(s*2.14f,9.57f-j*.334f,81);
                b.Ring(j%2==0?Slate:Brass,p,.161f,.041f,8,true);
            }
            for(int j=0;j<4;j++){
                var p=P(-1.917f+j*1.063f,.077f,81.05f);
                if(s==1)b.Pipe(Brass,p,p+X*.633f,.172f,.172f,10);
            }
        }
        b.Box(Cedar,P(0,9.58f,81.16f),6.41f,.35f,.375f);
        Roof(b,P(0,10.051f,81.16f),7.51f,2.46f,1.42f);
        b.Ring(Gold,P(0,9.44f,81.39f),.41f,.062f,16,true);
        var outer=Part(7,tr,"吊藤 · 悬铃");
        Knot(outer,P(-2.916f,1.267f,82.81f),27,"斩断 · 悬铃藤",P(-2.72f,9.27f,81.46f),P(-3.03f,.17f,82.974f));
        outer.Pipe(Pine,P(-2.72f,9.27f,81.46f),P(.03f,9.61f,81.39f),.106f,.123f);
        outer.Pipe(Pine,P(.03f,9.61f,81.39f),P(.04f,7.81f,81.12f),.116f,.108f);
        var gleam=Glow(outer);Bell(outer,gleam,P(0,7.73f,81.53f),.736f);gleam.Flush();outer.Flush();
        var inner=Part(8,tr,"铰藤 · 铜轴");
        Knot(inner,P(2.81f,1.26f,83.45f),28,"斩断 · 扣轴藤",P(2.32f,1.83f,81.37f),P(1.58f,.18f,81.12f));
        inner.Pipe(Pine,P(1.58f,.18f,81.12f),P(-1.65f,.18f,81.12f),.04f);
        inner.Flush();
        b.Box(Beam,P(-1.695f,.55f,83.866f),.213f,1.1f,.24f);
        b.Ring(Cedar,P(-1.695f,1.16f,83.866f),.541f,.094f,12,true);
        for(int i=0;i<6;i++)b.Bar(Brass,P(-1.695f,1.16f,83.866f),P(-1.695f,1.16f,83.866f)+Quaternion.Euler(0,0,i*60)*Up*.64f,.056f);
        Tag(b,30,P(-1.695f,1.16f,83.866f),P(1.214f,1.39f,.77f),"轻转绞盘 · 观察受力");
        Bell(b,g,P(4.724f,.918f,85.61f),.75f);
        b.Box(Cedar,P(5.147f,1.158f,85.64f),.18f,2.312f,.192f);
        b.Box(Beam,P(4.865f,2.19f,85.64f),1.424f,.184f,.187f);
        Tag(b,29,P(4.724f,1.25f,85.61f),P(1.168f,1.768f,1.24f),"复位铃 · 重新长藤");
        var hid=Part(11,tr,"歪桥 · 露出的树洞");var glow=Glow(hid);
        hid.Ring(Bark,P(3.84f,1.08f,81.28f),1.06f,.28f,16,true);
        hid.Box(Soot,P(3.84f,1.08f,81.23f),1.84f,1.82f,.126f);
        glow.Ring(Turquoise,P(3.84f,1.08f,81.477f),.745f,.02f,16,true);
        Tag(hid,32,P(3.84f,1.118f,81.74f),P(1.811f,2.13f,1.036f),"钻进桥边的树洞");
        hid.Flush();glow.Flush();b.Flush();g.Flush();
    }


    static void Underpass(Transform tr){
        var b=new Batch(tr,"桥底根道 · 秘藏");var g=Glow(b);
        Platform(b,P(0,-4,76),5,10,false);
        Platform(b,P(-5,-4,78),5,6,false);
        Platform(b,P(7.25f,-4,77.5f),9.5f,5,false);
        Wall(b,-2.46f,71,2.47f,71,-4,3.5f);
        Wall(b,2.47f,71,2.47f,75,-4,3.5f);
        Wall(b,-2.46f,71,-2.46f,75,-4,3.5f);
        Wall(b,-2.46f,75,-7.46f,75,-4,3.5f);
        Wall(b,-7.46f,75,-7.46f,81,-4,3.5f);
        Wall(b,-7.46f,81,2.46f,81,-4,3.5f);
        Wall(b,2.46f,81,2.46f,80,-4,3.5f);
        Wall(b,2.46f,80,6,80,-4,3.5f);
        Wall(b,11.96f,75,11.96f,80,-4,4);
        Wall(b,2.47f,75,11.96f,75,-4,3.5f);
        for(int j=0;j<9;j++){
            Vector3 p=P(-7.45f+j*1.096f,-4,81);
            b.Stone(Rock(),p+Up*1.56f,.824f,2.6f,.474f);
            p=P(-7.44f,-4,75.07f+j*.688f);
            b.Stone(Rock(),p+Up*1.59f,.463f,2.92f,.942f);
            p=P(2.83f+j*1.14f,-4,74.91f);
            b.Stone(Rock(),p+Up*1.67f,.906f,2.76f,.479f);
            if(j%2==0)Grass(b,p+Z*.62f,.39f,15,true);
        }
        for(int j=0;j<8;j++){
            var p=P(0,-3.72f+.389f*j,71.53f);
            b.Box(Clay,p,1.52f,.092f,.17f);
        }
        for(int s=-1;s<=1;s+=2)b.Box(Cedar,P(s*.712f,-2.17f,71.53f),.164f,3.56f,.19f);
        Tag(b,36,P(0,-2.87f,71.99f),P(1.83f,2.18f,.92f),"攀回断桥南台");
        b.Pipe(Bark,P(1.77f,-4.05f,72.41f),P(1.14f,-.65f,75.23f),.429f,.179f);
        b.Pipe(Bark,P(1.14f,-.65f,75.23f),P(-2.33f,-1.22f,76.12f),.207f,.24f);
        Light(b,g,P(-1.69f,-4,73.01f),.88f);
        Light(b,g,P(-5.95f,-4,79.91f),.95f);
        Light(b,g,P(4.37f,-4,75.79f),.81f);
        b.Ring(Brass,P(-6.06f,-2.68f,80.36f),.77f,.127f,12,true);
        Tag(b,33,P(-6.06f,-2.61f,80.05f),P(1.64f,1.8f,1.01f),"洞口 · 回到北台");
        Bell(b,g,P(-6.71f,-3.13f,76.77f),.712f);
        b.Box(Beam,P(-6.71f,-1.988f,76.77f),1.15f,.121f,.23f);
        b.Box(Beam,P(-7.19f,-2.99f,76.77f),.121f,2.01f,.24f);
        Tag(b,29,P(-6.71f,-2.97f,76.77f),P(1.23f,1.35f,1.21f),"复位铃 · 让桥藤重新生长");
        var chart=Part(26,tr,"六岸修船图");var shimmer=Glow(chart);
        b.Box(Beam,P(-3.89f,-3.682f,76.19f),1.79f,.621f,1.072f);
        b.Box(Cedar,P(-3.89f,-3.365f,76.19f),1.68f,.027f,.987f);
        chart.Box(Cream,P(-3.89f,-3.35f,76.19f),1.431f,.04f,.827f);
        for(int i=-1;i<=1;i+=2)chart.Bar(Brass,P(-3.89f+i*.72f,-3.31f,75.635f),P(-3.89f+i*.72f,-3.31f,76.769f),.111f);
        // The ribs and six brass nail marks on the drawing echo the hatch at camp.
        var hull=P(-3.89f,-3.318f,76.176f);
        chart.Bar(Blue,hull-X*.611f,hull+X*.611f,.013f);
        for(int s=-1;s<=1;s+=2){
            var last=hull-X*.61f;
            for(int i=1;i<=12;i++){
                float fraction=i/12f;
                var next=hull+X*(1.22f*fraction-.61f)+s*Z*Mathf.Sin(fraction*Mathf.PI)*.271f;
                chart.Bar(Cedar,last,next,.025f);
                if(i%3==0&&i!=12) {
                    chart.Bar(Deep,next,hull+X*(next.x-hull.x),.018f);
                    chart.Drum(Brass,next, .046f,.041f,.019f,6);
                }
                last=next;
            }
        }
        chart.Box(Red,hull+P(.515f,0,.279f),.118f,.016f,.122f);
        chart.Box(Cream,hull+P(.515f,.014f,.279f),.054f,.014f,.054f,45);
        shimmer.Stone(Gold,P(-3.89f,-2.83f,76.19f),.13f,.24f,.11f);
        Tag(chart,34,P(-3.89f,-3.01f,76.19f),P(1.95f,1.61f,1.31f),"收藏 · 船工修理图");
        chart.Flush();shimmer.Flush();
        var rope=Part(14,tr,"掩体 · 封枝");
        Knot(rope,P(1.76f,-2.69f,75.76f),37,"放下枝条 · 隔断孢子",P(1.07f,-.67f,75.38f),P(2.11f,-4.02f,75.59f));
        rope.Flush();
        var cover=Part(15,tr,"掩体 · 落枝");
        cover.Pipe(Bark,P(-1.3f,-3.14f,77),P(1.4f,-3.17f,77),.42f,.43f);
        for(int j=0;j<6;j++)cover.Stone(Green(),P(-1.17f+j*.45f,-2.73f,77),.558f,.38f,.467f);
        cover.Block(P(0,-3.35f,77),P(2.74f,1.28f,.63f));cover.Flush();
        for(int j=0;j<6;j++) {
            var p=P(11.8f,-4,75.5f+j*.93f);
            b.Stone(Slate,p+Up*1.44f,.623f,2.53f,.814f);
        }
        for(int j=0;j<4;j++){
            var p=P(11.21f,-3.98f+.793f*j,77.82f);
            g.Bar(0xffb753,p,p+P(0,.77f,(j%2==0?.46f:-.46f)),.047f);
        }
        Tag(b,38,P(11.083f,-2.66f,77.97f),P(1.03f,2.381f,2.512f),"轻敲空铃室的裂墙");
        // Follow the turquoise floor marks from the foot of the ladder to
        // the ramp. The west alcove holds the optional drawing.
        for(int j=0;j<8;j++)
        {
            Vector3 p=j<2?P(.21f,-3.955f,74.71f+j*1.16f):P(1.73f+(j-2)*1.356f,-3.955f,76.24f);
            Vector3 along=j==0?Z:j==1?(X+Z).normalized:X;
            Vector3 across=Vector3.Cross(Up,along);
            for(int s=-1;s<=1;s+=2)g.Bar(Turquoise,p+along*.14f,p-along*.075f+across*(s*.161f),.029f);
        }
        Forge.TraceAt(b.root,b.root.TransformPoint(b.At(P(8.91f,-2.64f,75.56f))),1,"木坡");
        // The ramp rises east of the forge. Actual surface and rendered slope
        // share the same normal, leaving no stair edges for seated locomotion.
        float tilt=-Mathf.Atan2(4,7.5f)*Mathf.Rad2Deg;
        var rotation=Quaternion.Euler(tilt,0,0);
        Vector3 start=P(9,-4,80),end=P(9,0,87.5f),up=rotation*Up;
        float length=Vector3.Distance(start,end);
        b.Block((start+end)*.5f-up*.135f,P(6,.27f,length+.05f),0,tilt);
        b.Beam(Beam,(start+end)*.5f-up*.124f,X*3,up*.11f,(end-start)*.5f);
        for(int i=0;i<22;i++){
            var p=Vector3.Lerp(start,end,(i+.5f)/22f);
            b.Beam(WoodTone(),p-up*.05f,X*2.98f,up*.05f,(end-start)*.0219f);
        }
        for(int s=-1;s<=1;s+=2){
            Rail(b,start+X*2.93f*s,end+X*2.93f*s,false);
            Wall(b,9+s*2.93f,80,9+s*2.93f,87.52f,-4,7);
        }
        Leaves(b,P(3,-3.999f,77.41f),7.61f,2.14f,163);
        b.Flush();g.Flush();
    }
    static void Sanctuary(Transform tr){
        var b=new Batch(tr,"钟下圣所");var g=Glow(b);
        Platform(b,P(13.5f,0,94.95f),15,14.9f,false);
        Fence(b,12,87.55f,21,87.55f);Fence(b,21,87.55f,21,102.4f);
        Fence(b,6,93,6,102.4f);
        Fence(b,6,102.4f,11.76f,102.4f);Fence(b,16.24f,102.4f,21,102.4f);
        for(int j=0;j<4;j++){
            Shrub(b,P(20.71f,-.026f,89.51f+j*3.71f),1.23f);
            Shrub(b,P(6.42f,-.026f,94.731f+j*2.266f),1.268f);
        }
        for(int s=-1;s<=1;s+=2){
            Light(b,g,P(14+s*4.03f,0,100.67f),1.12f);
            Tree(b,P(14+s*7.526f,-.72f,97.3f),11,.981f,true);
        }
        PortalBack(b,g,P(19,0,91.46f),46);
        Bird(b,g,P(11.67f,0,94.46f),-28);
        Plinth(b,g,P(18.3f,0,95.63f),13,"偏好设置",24);
        var gate=Part(16,tr,"近道 · 反锁");
        for(int j=0;j<9;j++)gate.Box(WoodTone(),P(6,1.5f,88.54f+.373f*j),.242f,3,.367f);
        gate.Box(Brass,P(6.146f,1.34f,90),.109f,.264f,3.35f);
        gate.Push(P(6.25f,1.29f,90),-90);
        gate.Ring(Gold,P(),.242f,.048f,14,true);
        gate.Pop();
        gate.Block(P(6,1.55f,90),P(.317f,3.1f,3.54f));
        Tag(gate,39,P(6.28f,1.26f,90),P(.62f,2.456f,3.522f),"推开返回荆棘锻台的门");
        gate.Flush();
        b.Box(Red,P(6,3.27f,90),.34f,.41f,4.5f);
        for(int s=-1;s<=1;s+=2)b.Box(Beam,P(6,1.6f,90+s*1.759f),.376f,3.2f,.26f);
        Vector3 altar=P(15.67f,0,95.88f);
        b.Drum(Stone,altar,.915f,.743f,.19f);
        b.Drum(Deep,altar+Up*.19f,.516f,.34f,.47f);
        b.Drum(Brass,altar+Up*.66f,.37f,.75f,.277f);
        g.Drum(Turquoise,altar+Up*.933f,.69f,.7f,.023f);
        g.Ring(Cream,altar+Up*.982f,.521f,.015f);
        for(int j=0;j<11;j++)g.Stone(j%2==0?Cream:Turquoise,altar+Up*R(1.04f,1.57f)+Turn(j*137f)*.337f,.032f,.071f,.042f);
        Tag(b,40,altar+Up*1.06f,P(1.74f,1.77f,1.742f),"圣泉 · 休息并记录");
        Gate(b,g,P(14,0,102.322f),4.86f,5.04f);
        b.Box(Beam,P(14,4.31f,102),2.92f,.625f,.153f);
        Name(b,P(14,4.31f,101.912f),"鹿 王 庭 院",2.61f);
        var door=Part(28,tr,"鹿角门");
        for(int j=0;j<11;j++)door.Box(Cedar,P(11.98f+j*.403f,1.76f,102.4f),.392f,3.52f,.25f);
        door.Block(P(14,1.76f,102.43f),P(4.66f,3.52f,.294f));
        for(int s=-1;s<=1;s+=2){
            door.Box(Red,P(14,1.92f+s*1.32f,102.261f),4.45f,.174f,.101f);
            door.Ring(Brass,P(14+s*.44f,1.36f,102.181f),.209f,.036f,14,true);
            for(int j=0;j<4;j++){
                var p=P(14+s*(j+1)*.27f,1.8f+j*.21f,102.161f);
                door.Bar(Gold,p,p+P(s*.32f,.24f),.076f);
                door.Bar(Gold,p+P(s*.32f,.24f),p+P(s*.218f,.525f),.056f);
            }
        }
        Tag(door,41,P(14,1.605f,102.18f),P(4.615f,3.5f,.601f),"推门 · 挑战缠根鹿王");
        door.Flush();
        Leaves(b,P(14,0,94.86f),6.5f,7.2f,267);
        b.Flush();g.Flush();
    }


    static void Court(Transform tr){
        var b=new Batch(tr,"鹿王庭院");var g=Glow(b);
        Platform(b,P(14,0,114.4f),24,24,false);
        Fence(b,2,102.4f,6,102.4f);Fence(b,21,102.4f,26,102.4f);
        Fence(b,2,102.4f,2,126.4f);Fence(b,26,102.4f,26,126.4f);
        Fence(b,2,126.4f,26,126.4f);
        var center=P(14,0,114);
        for(int i=0;i<5;i++)b.Ring(i%2==0?Rope:Stone,center+Up*.012f,new float[]{1.5f,4.12f,7.58f,8.75f,8.9f}[i],.022f,64);
        for(int j=0;j<48;j++){
            var dir=Turn(7.5f*j);
            b.Box(Brass,center+dir*8.18f+Up*.018f,j%4==0?.84f:.31f,.026f,.067f,j*7.5f);
            if(j%4==0)b.Box(Rope,center+dir*7.6f+Up*.027f,.288f,.036f,.288f,j*7.5f+45);
            if(Mathf.Abs(dir.x)<.43f)continue;
            var pos=center+dir*11.31f;
            if(j%4==0) Light(b,g,pos,1.44f);
            else Shrub(b,pos,R(.821f,1.43f));
            Grass(b,pos-dir*.86f,.69f,16,true);
        }
        for(int s=-1;s<=1;s+=2) {
            for(int i=0;i<4;i++){
                var p=P(14+s*10.88f,0,104.67f+6.41f*i);
                b.Drum(Stone,p,.789f,.622f,1.34f,6);
                b.Drum(Red,p+Up*1.341f,.315f,.276f,4.6f,8);
                b.Drum(Gold,p+Up*5.93f,.344f,.368f,.214f,8);
                b.Stone(Ink,p+Up*6.44f,.39f,.612f,.394f);
                if(i<3)RopeCord(b,p+Up*5.82f,p+Up*5.841f+Z*6.41f,.87f);
                b.Box(Red,p+P(-s*.829f,4.33f,0),1.041f,2.823f,.047f);
                b.Box(Gold,p+P(-s*.829f,4.43f,-.041f),.58f,.58f,.026f,0);
                b.Box(Beam,p+P(-s*.708f,5.78f,0),1.91f,.084f,.086f);
            }
        }
        for(int j=0;j<3;j++){
            var p=center+(j==0?P(-5,0,3):j==1?P(5,0,3):P(0,0,-6));
            b.Drum(Deep,p,.917f,.91f,.069f,9);
            b.Ring(Rope,p+Up*.074f,.828f,.061f,16);
            var bed=Part(19+j,tr,"种床 · 吊藤 "+(j+1));
            Knot(bed,p+Up*.963f,42+j,"斩开种床 · 引冲锋撞根",p+Up*1.613f,p);
            for(int k=0;k<4;k++) {
                Vector3 mid=p+Turn(90*k)*.49f+Up*.627f;
                bed.Pipe(Crawl(),mid,p+Up*1.62f,.108f,.071f);
                bed.Pipe(Bark,p+Turn(90*k)*.72f,mid,.178f,.101f);
            }
            bed.Flush();
            var grown=Part(22+j,tr,"种床 · 粗根 "+(j+1));var ring=Glow(grown);
            for(int k=-1;k<=1;k++){
                var joint=p+P(.67f*k,1.31f,.17f*k);
                grown.Pipe(Bark,p+X*k*.38f,joint,.39f,.23f);
                grown.Pipe(Cedar,joint,joint+P(k*.44f,.921f,-k*.15f),.24f,.045f);
                grown.Stone(Green(),joint,.47f,.35f,.41f);
                ring.Stone(Turquoise,joint+Up*.39f,.102f,.211f,.106f);
            }
            ring.Ring(Turquoise,p+Up*.135f,.97f,.021f);
            grown.Flush();ring.Flush();
        }
        var altar=P(14,0,124.22f);
        b.Drum(Brass,altar,1.27f,1.056f,.317f);
        Light(b,g,altar+Up*.32f,1.68f,false,false);
        Tag(b,45,altar+Up*1.485f,P(2.24f,3.215f,2.21f),"点亮森灯");
        var closed=Part(17,tr,"森灯 · 根系封印");
        Tangle(closed,altar-Z*.916f,2.691f,2.452f);
        closed.Flush();
        var restored=Part(18,tr,"森灯复苏 · 金叶");var shine=Glow(restored);
        shine.Drum(Cream,altar+Up*1.849f,.42f,.42f,.741f);
        shine.Ring(Turquoise,altar+Up*2.097f,1.464f,.031f,32,true);
        for(int k=0;k<12;k++){
            var p=altar+Up*2.097f+Quaternion.Euler(0,0,k*30)*Up*1.479f;
            shine.Stone(Gold,p,.093f,.122f,.09f);
        }
        for(int s=-1;s<=1;s+=2)Tree(restored,altar+P(s*4.335f,-.45f,1.43f),8.217f,.789f,true);
        Leaves(restored,center+Up*.052f,10.75f,10.32f,527);
        Leaves(shine,center,10.81f,10.749f,119,true);
        restored.Flush();shine.Flush();
        PortalBack(b,g,P(19.81f,0,122.04f),32);
        Leaves(b,center+Up*.034f,11,10.69f,246);
        b.Flush();g.Flush();
    }
}
