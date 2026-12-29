using UnityEngine;

public static partial class Places
{
    static void SparkRod(Batch b,Batch g,Vector3 p,float size){
        b.Push(p,0,size);g.Push(p,0,size);
        b.Drum(black,P(),.202f,.118f,1.09f,8);
        for(int j=0;j<4;j++)b.Drum(ore,Up*(.216f+j*.172f),.314f,.319f,.059f,8);
        g.Stone(shine,Up*1.134f,.262f,.328f,.266f);
        for(int s=-1;s<=1;s+=2)b.Bar(ore,Up*.899f,Up*1.447f+X*s*.391f,.059f);
        b.Pop();g.Pop();
    }
    static void Bolt(Batch g,int color,Vector3 a,Vector3 b,float w){
        var start=a;
        for(int j=1;j<=8;j++){
            var end=j==8?b:Vector3.Lerp(a,b,j/8f)+P(R(-5,5),R(-4,4),R(-3,3))*w;
            g.Bar(color,start,end,w);start=end;
        }
    }
    static void Crown(){
        var b=new Batch(region,"02 · 避雷庭与云海");var g=Glow(b);
        b.Box(0x9eacd6,P(0,-8,50),92,.3f,135);
        for(int i=0;i<200;i++){
            var p=P(R(-35,35),R(-8,-5.7f),R(-8,118));
            b.Stone(Pick(0xaba4d6,0xbfc7dc,0x929bc8),p,R(3.5f,9.44f),R(2.51f,5),R(3.38f,7.45f));
        }
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<12;i++){
                var p=P(s*R(18.5f,28),-8,-5+10.21f*i);
                float h=R(6.84f,21.881f);
                b.Drum(black,p,2.966f,1.917f,h,8);
                SparkRod(b,g,p+Up*h,R(3.62f,6.343f));
                for(int j=0;j<4;j++){
                    var u=p+Up*(h-.278f-j*.34f);
                    b.Drum(ore,u,2.454f,2.549f,.148f,8);
                }
            }
            var last=P(s*7,0,0);
            for(int j=0;j<11;j++){
                Vector3 u=P(s*(j<8?10.979f:14.121f),-8,j*10.37f);
                if(j==4||j==5)u+=X*(s*3.369f);
                Pillar(b,g,u,14,.61f);
                SparkRod(b,g,u+Up*14,2.387f);
                if(j>0){
                    RopeCord(b,last+Up*14.36f,u+Up*14.36f,1.812f,false);
                    if(j%2==0) Bolt(g,shine,last+Up*16.57f,u+Up*16.57f,.12f);
                }
                last=u;
            }
        }
        for(int i=0;i<4;i++){
            var p=P(0,9,110-i*.38f);
            Inlay(i%2==0?b:g,i%2==0?ore:shine,p,10-i*1.18f,i%2==0?.31f:.12f,true,48);
            for(int j=0;j<18;j++){
                var d=Quaternion.Euler(0,0,j*20+i*7)*X;
                b.Bar(ore,p+d*(9.71f-i*1.18f),p+d*(10.62f-i*1.18f),.16f);
            }
        }
        Disc(g,Cream,P(0,9,108),2.28f);
        b.Flush();g.Flush();
        b=new Batch(region,"03 · 分路与云桥锁");g=Glow(b);
        var lance=Bit(10,"可拆卸的导杆",true);var charge=Glow(lance);
        var pickup=P(7,0,22);
        lance.Drum(ore,pickup,.061f,.056f,1.631f);
        SparkRod(lance,charge,pickup+Up*1.631f,.61f);
        Label(lance,pickup+Up*2.994f,"东侧导杆",1.87f);
        SealMark(b,g,pickup+Up*.038f,1.161f);
        Action(lance,20,pickup,"拔下雷索枪",2.136f,2.679f);
        lance.Flush();charge.Flush();
        // The generator, half-charged node and receiver are three
        // islands. The gallery south of the gap is a surveying position:
        // the visible line appears continuous here, until you climb west.
        Deck(b,-6.4f,6.4f,40,43.1f,0,South(-6.4f,6.4f));
        Marker(b,g,P(4.832f,0,42.298f),15,"机关复位",16);
        Board(b,P(.48f,0,42.67f),"甲有两路，乙是断头",0,3.317f);
        Flight(b,P(-8.3f,0,40),P(-8.3f,2.5f,46),3.8f);
        Flight(b,P(8.3f,0,40),P(8.3f,1.41f,46),3.8f);
        Deck(b,-13.2f,-6.4f,46,52,2.5f,South(-10.2f,-6.4f),East(46,49.7f));
        Deck(b,6.4f,12.62f,46,52,1.41f,South(6.4f,10.2f),West(46,49.7f));
        Flight(b,P(-6.4f,2.5f,47.85f),P(-.4f,0,47.85f),3.7f);
        Flight(b,P(3.1f,0,47.85f),P(6.4f,1.41f,47.85f),3.7f);
        Deck(b,-.4f,3.1f,46,49.7f,0,East(46,49.7f),West(46,49.7f),North(-.4f,3.1f));
        Deck(b,-3.1f,3.1f,49.7f,51,0,South(-.4f,3.1f),North(-3.1f,3.1f));
        TailGate(b,g,P(-8.3f,0,40),3.8f,"甲 · 电源");
        TailGate(b,g,P(8.3f,0,40),3.8f,"丙 · 断路");
        // A low drawbar keeps the receiver visible and in gun range. A
        // full-height gate would make the distant shot impossible.
        var cut=Bit(18,"断电横闩",true);var insulator=Glow(cut);
        cut.Box(black,P(3.12f,.573f,47.85f),.239f,1.236f,3.718f,0,true);
        insulator.Box(0xff9a48,P(3.121f,1.17f,47.85f),.248f,.054f,3.721f);
        for(int j=0;j<6;j++){
            var q=P(2.979f,.627f,46.387f+j*.563f);
            cut.Bar(ore,q+P(0,.43f,-.21f),q+P(0,-.432f,.21f),.106f);
        }
        cut.Flush();insulator.Flush();
        // The feeder includes a manual disconnect on the inside, so an
        // unexpected teammate reset cannot leave the central coil stranded.
        Action(b,21,P(-2.07f,0,50.451f),"隔离杆 · 拨甲",1.623f,2.12f,1.116f);
        Pulley(b,g,P(-2.07f,1.078f,50.451f),.367f);
        Label(b,P(-2.07f,1.879f,50.451f),"拨甲",.923f);
        for(int j=0;j<4;j++){
            float angle=90*j;
            Vector3 u=P(.082f,-3.69f,44.578f)+Turn(angle)*1.147f;
            b.Drum(black,u,.326f,.188f,3.261f);
            b.Drum(ore,u+Up*2.96f,.333f,.316f,.236f);
            Bolt(g,shine,u+Up*3.288f,P(.082f,1.482f,44.578f),.036f);
        }
        for(int k=0;k<4;k++){
            var pos=P(.082f,.832f+k*.451f,44.578f);
            b.Ring(ore,pos,.951f-.163f*k,.053f,18);
            g.Stone(shine,pos,.161f,.159f,.157f);
        }
        Vector3[] pins={P(-7.166f,2.5f,50.617f),P(1.117f,0,47.039f),P(8.211f,1.41f,48.38f),P(-11.711f,2.5f,47.966f),P(.443f,0,50.182f)};
        string[] nodeNames={"甲 · 拨片","乙 · 引线","丙 · 断线","地桩","合闸"};
        for(int j=0;j<5;j++){
            Vector3 p=pins[j];
            DrumStand(b,g,p,.743f,.647f);
            if(j<3)SparkRod(b,g,p+Up*.748f,.865f);
            else if(j==3)for(int t=0;t<3;t++)b.Box(Brass,p+Up*(.89f+.192f*t),.47f+.27f*t,.095f,.34f);
            else Pulley(b,g,p+Up*1.338f,.523f);
            Label(b,p+Up*2.387f,nodeNames[j],1.718f);
            Action(b,21+j,p,nodeNames[j],2.171f,2.36f,1.764f);
        }
        for(int i=0;i<5;i++){
            var wire=Bit(11+i,"电流分路 "+i,i==0);var current=Glow(wire);
            var a=pins[i<2?0:1]+Up*.049f;
            var e=pins[i==0||i==4?3:i==3?2:1]+Up*.049f;
            if(i==0){
                Grille(wire,P(-6.401f,2.5f,47.85f),3.712f,90);
                Label(wire,P(-6.62f,4.088f,47.85f),"泄电 · 禁行",1.977f,90);
            }
            if(i==2)SealMark(wire,current,e,1.34f);
            else{
                int color=i==0||i==4?0xff9057:shine;
                if(i!=4)b.Bar(black,a-Up*.013f,e-Up*.013f,.148f,.023f);
                current.Bar(color,a+Up*.082f,e+Up*.082f,.086f);
                Bolt(current,color,a+Up*1.63f,e+Up*1.63f,.036f);
                if(i==0||i==4)Bolt(current,color,e+Up*1.012f,e+P(-3,-.082f,-.73f),.068f);
                if(i==3)current.Bar(shine,e+Up*.026f,pins[4]+Up*.076f,.072f);
            }
            wire.Flush();current.Flush();
        }
        var up=Bit(16,"云桥 · 闭合",true);var bulbs=Glow(up);
        var down=Bit(17,"云桥 · 展开");var path=Glow(down);
        for(int j=0;j<8;j++){
            up.Box(black,P(0,.25f+j*.5f,51),6.19f,.47f,.424f);
            down.Box(dye,P(0,.031f,51.25f+j*.5f),6.16f,.052f,.453f);
            path.Box(shine,P(0,.068f,51.25f+j*.5f),.237f,.013f,.314f);
        }
        for(int i=-1;i<=1;i++)bulbs.Stone(shine,P(i*1.31f,3,50.706f),.239f,.246f,.242f);
        up.Flush();down.Flush();bulbs.Flush();path.Flush();
        Bit(35,"电锁",true).Block(P(0,2,51),P(6.39f,4,.418f));
        b.Flush();g.Flush();
    }
}
