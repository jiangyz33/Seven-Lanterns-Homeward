using UnityEngine;

public static partial class Places
{
    static void Fan(Batch b,Batch g,Vector3 p,float r,int petals){
        for(int j=0;j<petals;j++){
            Vector3 d=Quaternion.Euler(0,0,j*360f/petals)*X*r;
            Vector3 v=Vector3.Cross(Z,d);
            b.Quad(j%2==0?dye:Cream,p+d*.222f,p+d*.965f,p+d*.836f+v*.32f,p+d*.18f+v*.085f);
            b.Bar(ore,p+d*.116f,p+d+v*.013f,r*.057f);
            g.Bar(shine,p+d*.867f,p+d*.789f+v*.312f,r*.028f);
        }
        b.Pipe(black,p+Z*.168f*r,p-Z*.131f*r,r*.231f,r*.212f,10);
        g.Stone(Cream,p-Z*.145f*r,r*.137f,r*.142f,r*.14f);
    }
    static void Spire(Batch b,Vector3 p,float scale,int n=7){
        b.Push(p,R(-50,50),scale);
        b.Drum(0x834736,P(0,-9),1.83f,2.52f,8.36f,n);
        b.Drum(0xbd7446,P(0,-.64f),2.71f,2.66f,.596f,n);
        int[] strata={0xaa5b3b,0xc67c4c,0xd29861,0xc87040,0x95503c,0xc78955};
        float h=0,r=R(1.54f,2.63f);
        for(int j=0;j<6;j++){
            float dh=R(.39f,1.57f);
            float next=r*R(.86f,1.04f);
            b.Drum(strata[j],Up*h,r,next,dh,n);
            h+=dh;r=next;
        }
        b.Drum(0xf0b475,Up*h,r*1.12f,r*1.194f,.364f,n);
        b.Drum(0xdb934e,Up*(h+.343f),r*1.05f,r*.94f,.572f,n);
        b.Pop();
    }
    static void Mill(Batch b,Batch g,Vector3 p,float scale,float yaw){
        b.Push(p,yaw,scale);g.Push(p,yaw,scale);
        b.Drum(0x875342,P(0,-10),3.5f,1.64f,16.4f,10);
        b.Drum(Cream,Up*2.38f,2.21f,2.15f,.43f);
        b.Drum(ore,Up*6.24f,1.83f,1.97f,.354f);
        b.Drum(black,Up*6.6f,2.27f,.311f,1.739f);
        b.Drum(dye,Up*8.337f,.317f,.04f,.988f);
        for(int j=0;j<8;j++){
            Vector3 p1=Turn(j*45)*1.967f+Up*4.013f;
            b.Stone(black,p1,.267f,.828f,.267f);
        }
        b.Pipe(Beam,Up*5.534f,P(0,5.534f,-2.572f),.394f);
        Fan(b,g,P(0,5.534f,-2.589f),4.416f,6);
        b.Pop();g.Pop();
    }
    static void Quarry(){
        var b=new Batch(region,"02 · 峡口旗林与采石吊机");var g=Glow(b);
        b.Box(0xdba46c,P(0,-11.48f,50),96,.16f,151);
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<17;i++){
                Vector3 foot=P(s*R(19.4f,30),R(-6,2),-8+i*7.67f);
                if(s<0&&foot.z>30&&foot.z<62)foot.x=-R(30.2f,35.1f);
                if(s>0 && foot.z>18 && foot.z<45)foot.x+=13.71f;
                if(s<0 && foot.z>11 && foot.z<32)foot.x-=13.4f;
                if(foot.z>94)foot.x+=12f*s;
                Spire(b,foot,R(1.2f,2.789f));
                if(i%3==1&&(s>0||i<6||i>9))Mill(b,g,P(s*R(15.57f,18.63f),R(-1.7f,2.6f),-7+i*7.194f),R(.73f,1.338f),s*55);
            }
            for(int i=0;i<11;i++){
                Pennant(b,P(6.54f*s,0,-3+i*.831f),R(3.131f,6.61f),i%2==0?dye:0xe35926,s==1?R(124,161):R(-24,36));
            }
            for(int j=0;j<8;j++){
                Vector3 p=P(s*R(7.51f,9.477f),.061f,R(9.611f,17.311f));
                b.Stone(Pick(0xca9456,0x8f5b3d,0xb87337),p,.42f,R(.16f,.583f),.451f);
                Grass(b,p,.39f,4);
            }
            for(int i=0;i<5;i++){
                Vector3 p=P(14*s,0,78.31f+6.27f*i);
                Pennant(b,p,R(4.616f,7.45f),dye,s==1?173:8);
                b.Drum(0x924d35,p-Up*11,.727f,.644f,11.21f);
            }
            RopeCord(b,P(6.54f*s,4.67f,3),P(9.82f*s,4.997f,19),1.444f);
            RopeCord(b,P(9.82f*s,4.997f,19),P(11.43f*s,6.31f,33),2.218f);
            Pillar(b,g,P(9.82f*s,0,19),5.23f,.247f,false);
            for(int i=0;i<3;i++){
                var p=P(s*10.09f,0,29.71f+i*3.99f);
                b.Box(Beam,p+Up*2.981f,.331f,5.962f,.341f);
                b.Box(ore,p+Up*5.897f,.556f,.226f,.546f);
            }
            b.Bar(Beam,P(10.11f*s,6.1f,33.71f),P(s*5.11f,8.11f,35),.425f);
            b.Bar(Cedar,P(10.11f*s,3.41f,33.71f),P(s*6.74f,7.41f,34.52f),.216f);
            b.Bar(Rope,P(s*5.11f,8.11f,35),P(s*5.11f,5.05f,35),.072f);
            b.Box(Cedar,P(s*5.11f,4.54f,35),1.05f,1.05f,1.05f);
            for(int z=-1;z<=1;z+=2)b.Box(Ink,P(s*5.11f+z*.374f,4.54f,35),.097f,1.134f,1.096f);
        }
        Mill(b,g,P(-5,0,112),1.841f,12);
        Mill(b,g,P(9,-.5f,109),.936f,-27);
        for(int i=0;i<9;i++)Spire(b,P(R(-18,18),-2,129),R(.679f,1.58f));
        for(int i=0;i<6;i++)Spire(b,P(R(-17,17),-4,-10),R(.84f,1.86f));
        for(int j=0;j<5;j++){
            Vector3 a=P(j*3.34f-6.47f,-.4f,28);
            b.Box(Beam,a-Up*5,.31f,10,.323f);
            b.Bar(Beam,a-Up*2.6f,a+X*1.38f,.263f);
        }
        RopeCord(b,P(-10.1f,6.451f,33.63f),P(10.1f,6.451f,33.63f),1.234f);
        b.Flush();g.Flush();

        b=new Batch(region,"03 · 磨坊与单向风闸");g=Glow(b);
        var ax=P(7.7f,1.65f,22);
        b.Pipe(Beam,ax,ax+Z*1.57f,.283f);
        b.Bar(Beam,P(6.6f,0,23.366f),ax+Z*1.344f,.236f);
        b.Bar(Beam,P(8.8f,0,23.366f),ax+Z*1.344f,.236f);
        b.Box(Beam,P(5,.653f,22.18f),.216f,1.306f,.244f);
        b.Box(Cedar,P(5,1.35f,22.041f),1.083f,.617f,.192f);
        b.Bar(BlackIron,P(5.07f,1.31f,22),P(6.78f,1.62f,22.42f),.105f);
        Label(b,P(5,1.446f,21.841f),"止风板",1.32f);
        Action(b,20,P(5,0,22),"压下挡板 · 停磨");
        var spinner=Bit(10,"磨坊 · 转",true);var wings=Glow(spinner);
        spinner.root.localPosition=ax;
        Fan(spinner,wings,P(),1.579f,8);
        wings.Flush();spinner.Flush();
        var held=Bit(11,"磨坊 · 止");var white=Glow(held);
        Fan(held,white,ax,1.579f,8);
        held.Box(ore,P(6.603f,1.049f,21.739f),.216f,.47f,.147f);
        white.Flush();held.Flush();
        var ring=Bit(12,"回风环",true);var glow=Glow(ring);
        ring.Ring(Brass,ax-Z*.34f,.52f,.067f,22,true);
        Inlay(glow,shine,ax-Z*.4f,.541f,.039f,true);
        Action(ring,21,P(7.7f,0,22),"取下轮心的回风环",2.531f,2.83f,1.24f);
        glow.Flush();ring.Flush();

        // The two routes describe a loop viewed from above. The upwind
        // entrance is open from the start. Parking the ring unlocks the lee
        // chute high above the old floor, leading back toward the south mark.
        Deck(b,-10.2f,10.2f,40,44,0,South(-10.2f,10.2f),West(40,44),North(-4,4),North(6,10.2f));
        Deck(b,-4,4,44,51,0,South(-4,4),West(46,50),North(-3.1f,3.1f));
        Deck(b,6,10.2f,44,48.51f,0,South(6,10.2f));
        Marker(b,g,P(8.3f,0,46.64f),15,"机关复位",21);
        Flight(b,P(-10.2f,0,42),P(-17.4f,3,42),4);
        Deck(b,-22,-17.4f,38.5f,46,3,East(40,44),North(-22,-17.4f));
        Deck(b,-22,-13,46,52,3,South(-22,-17.4f),East(46,50));
        Flight(b,P(-13,3,48),P(-4,0,48),4);
        var detour=Bit(16,"背风槽 · 驻环后解锁",true);
        Grille(detour,P(-13,3,48),4,90);
        Grille(detour,P(-4,0,48),4,90);
        Label(detour,P(-3.79f,1.81f,48),"西台未挂环",2.08f,-90);
        detour.Flush();
        TailGate(b,g,P(-13,3,48),4,"顺风下行",-90);
        for(int i=0;i<3;i++){
            var bluff=P(-22.3f+i*3.899f,-8.5f,51.16f);
            b.Drum(0x894831,bluff,2.17f,2.782f,10.816f,8);
            b.Drum(0xb6723d,bluff+Up*10.816f,2.861f,2.949f,.415f,8);
        }
        // A narrow fin of sediment hides the shortcut until the ascent.
        for(int i=0;i<4;i++){
            var fin=P(-14.89f+i*2.397f,-8,45);
            float h=R(8.75f,11.87f);
            b.Box(0x824335,fin+Up*(h*.5f),2.533f,h,1.329f);
            b.Box(0xba744a,fin+Up*h,2.53f,.63f,1.419f);
            b.Box(0xe9a460,fin+Up*(h+.498f),2.642f,.398f,1.566f);
        }
        // A counterweight, pulley and a train of pennants trace the line
        // from the high western station to the catch above the gate.
        b.Bar(Beam,P(-16,3,51.35f),P(-16,9,51.35f),.362f);
        b.Bar(Beam,P(-16,7.45f,51.35f),P(-12.4f,8.6f,51.35f),.321f);
        b.Bar(Beam,P(-16,5.7f,51.35f),P(-13.46f,8.21f,51.35f),.243f);
        Pulley(b,g,P(-12.38f,8.6f,51.15f),.48f);
        RopeCord(b,P(-12.38f,8.6f,51.35f),P(0,4.85f,51.35f),1.267f,true);
        for(int j=0;j<6;j++)Pennant(b,P(-22,3,39.09f+j*2.413f),3.39f+(j%3)*.607f,j%2==0?Cream:dye,-37);
        Board(b,P(-8.91f,0,43.5f),"沿红旗上西台",-21);
        Board(b,P(6.67f,0,48.02f),"镜亮的一侧迎回风",23,2.597f);
        var west=P(-18.1f,3,49.53f);var south=P(0,0,42.9f);
        for(int j=0;j<2;j++){
            var p=j==0?west:south;
            SealMark(b,g,p+Up*.036f,1.492f);
            b.Drum(ore,p,.584f,.557f,.068f);
            g.Stone(shine,p+Up*.188f,.237f,.086f,.265f);
            Label(b,p+Up*1.566f,j==0?"西台 · 投环":"南台 · 召回",1.869f,j==0?-37:0);
            Action(b,j==0?22:24,p,j==0?"把环驻在峡心风印":"用回程撬动叶背",2.022f,1.731f,1.93f);
        }
        var hub=P(0,1.629f,50.74f);
        b.Ring(ore,hub,.851f,.088f,22,true);
        Inlay(g,shine,hub,.801f,.035f,true);
        for(int j=0;j<6;j++){
            var d=Quaternion.Euler(0,0,60*j)*Up*.924f;
            b.Tri(dye,hub+d,hub+d+X*.201f,hub+d+P(.42f,-.634f,-.491f));
        }
        var parked=Bit(13,"回风环 · 风印");var line=Glow(parked);
        line.Ring(shine,hub-Z*.176f,.569f,.072f,22,true);
        for(int j=0;j<9;j++){
            var p=Vector3.Lerp(hub,south+Up*.239f,.098f*j);
            line.Bar(shine,p-X*.107f,p-Z*.121f,.03f);
            line.Bar(shine,p+X*.107f,p-Z*.121f,.03f);
        }
        Traces(line,shine,west+Up*.209f,P(-13,3.105f,48));
        Traces(line,shine,P(-13,3.089f,48),P(-4,.089f,48));
        Traces(line,shine,P(-4,.089f,48),south+Up*.121f);
        line.Flush();parked.Flush();
        var shutter=Bit(14,"风叶 · 正面",true);
        for(int j=0;j<6;j++){
            var pos=P(-2.49f+.996f*j,.082f,51.46f);
            shutter.Box(j%2==0?dye:0x9b763e,pos+Up*1.982f,.946f,3.88f,.186f);
            shutter.Box(Cream,pos+Up*2.134f+Z*.146f,.897f,3.22f,.142f);
            shutter.Box(ore,pos+Up*3.314f,.975f,.085f,.219f);
        }
        Action(shutter,23,P(0,0,49),"试推风叶正面",2.15f,2.33f,2.13f);
        shutter.Flush();
        var flats=Bit(15,"风叶铺成桥面");
        for(int j=0;j<6;j++)flats.Box(j%2==0?dye:0x9b763e,P(-2.49f+.996f*j,.017f,53),.951f,.057f,3.989f);
        flats.Flush();
        var lockGate=Bit(35,"风闸 · 关闭",true);
        lockGate.Block(P(0,1.963f,51),P(6.33f,3.926f,.394f));
        g.Flush();b.Flush();
    }
    const int BlackIron=0x293034;
}
