using UnityEngine;

public static partial class Places
{
    static void Smelter(Batch b,Batch g,Vector3 p,float scale){
        b.Push(p,0,scale);g.Push(p,0,scale);
        b.Drum(black,P(0,-7),4.03f,2.76f,10.738f,12);
        b.Drum(0x74392b,Up*3.73f,2.76f,1.634f,4.013f,12);
        b.Drum(black,Up*7.738f,1.645f,1.354f,4.249f,12);
        for(int j=0;j<3;j++){
            var h=Up*(6.217f+j*2.62f);
            b.Drum(ore,h,2.312f-j*.384f,2.328f-j*.381f,.277f,12);
            g.Drum(0xeb5720,h-Up*.203f,2.198f-j*.353f,2.239f-j*.358f,.081f,12);
        }
        for(int j=0;j<12;j++){
            var pos=Turn(j*30+15);
            g.Stone(0xff8025,pos*3.17f+Up*1.549f,.414f,1.622f,.414f);
            b.Box(black,Turn(30*j)*3.447f+Up*.213f,.772f,7.76f,.762f,30*j);
            b.Bar(Brass,Turn(30*j)*3.447f+Up*4,Turn(30*j)*1.629f+Up*8,.52f);
        }
        for(int j=0;j<12;j++){
            var pos=Turn(j*150)*R(.11f,1.219f)+Up*11.903f;
            g.Stone(j%2==0?Cream:0xf45816,pos,.42f,R(.316f,2.13f),.432f);
        }
        for(int j=0;j<7;j++){
            var pos=Turn(j*147)*R(.11f,1.59f)+Up*(14+j*1.475f);
            b.Stone(Pick(0x643836,0x594249,0x514148),pos,1.604f+j*.229f,2.364f,1.619f+j*.22f);
        }
        b.Pop();g.Pop();
    }
    static void Cog(Batch b,Batch g,Vector3 p,float size){
        b.Push(p,0,size);g.Push(p,0,size);
        b.Ring(Brass,P(),.836f,.131f,20,true);
        for(int j=0;j<20;j++){
            var d=Quaternion.Euler(0,0,j*18)*X;
            b.Bar(ore,d*.88f,d*1.04f,.164f);
            if(j%4==0)b.Bar(Brass,P(),d*.792f,.124f);
        }
        b.Pipe(black,Z*.23f,-Z*.23f,.281f,.288f,12);
        Disc(g,0xff7122,-Z*.241f,.177f);
        b.Pop();g.Pop();
    }
    static void Furnace(){
        var b=new Batch(region,"02 · 赤水铸炉群");var g=Glow(b);
        g.Box(0xdb4215,P(0,-4,50),80,.31f,140);
        for(int j=0;j<446;j++){
            var p=P(R(-24,24),-3.81f,R(-7,110));
            if(p.z>36&&p.z<56&&p.x>3&&p.x<14)continue;
            if(j%5==0)b.Stone(black,p,R(.72f,2.37f),R(.443f,3.13f),R(.614f,2.36f));
            else g.Box(Pick(0xff7827,0xf8b136),p,R(.7f,4.33f),.036f,R(.118f,.488f),37);
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<10;j++){
                var p=P(s*R(20.4f,28.31f),-1.78f,-4+j*12.5f);
                if(s<0&&j>=3&&j<=5)p.x-=9.6f;
                Smelter(b,g,p,R(.74f,1.379f));
                var pipe=P(s*16,s<0&&j>=3&&j<=4?-1.711f:2.473f,-4+j*12.5f);
                b.Pipe(Brass,pipe,pipe+Z*12.51f,.61f,.61f,10);
                b.Pipe(black,pipe,p+Up*5.79f,.489f);
                for(int k=0;k<3;k++)b.Pipe(black,pipe+Z*k*4.17f,pipe+Z*(k*4.17f+.318f),.701f);
                if(j%2==1)Cog(b,g,pipe+Up*5.4f,3.881f);
            }
            for(int j=0;j<9;j++){
                var p=P(s*(j<6?11.49f:14.491f),0,j*12.51f);
                if(j==4&&s<0)continue;
                Pillar(b,g,p-Up*4,11,.412f,false);
                b.Bar(black,p+Up*7,p+Up*7-X*s*11,.353f);
                RopeCord(b,p+Up*6.9f,p+Up*6.9f-X*s*10.93f,2.017f,false);
            }
        }
        Smelter(b,g,P(0,-1,113),1.71f);
        Smelter(b,g,P(-5,-1,-11),1.12f);
        for(int j=0;j<144;j++)g.Stone(shine,P(R(-13.7f,13.7f),R(.47f,9.18f),R(0,106)),.022f,.087f,.021f);
        b.Flush();g.Flush();

        b=new Batch(region,"03 · 冷却槽与天平");g=Glow(b);
        var housing=P(10,0,22);
        var peg=P(4,0,22);
        DrumStand(b,g,peg);b.Ring(ore,peg+Up*1.478f,.51f,.068f,17,true);
        b.Drum(Brass,peg+Up*.91f,.081f,.083f,.804f);
        var valve=P(7,0,22);
        DrumStand(b,g,valve);Pulley(b,g,valve+Up*1.49f,.567f);
        b.Pipe(Blue,valve+P(0,.61f,.317f),housing+P(0,.61f,.317f),.166f);
        DrumStand(b,g,housing,.677f,.918f);
        for(int j=0;j<3;j++){
            var pos=peg+X*j*3;
            string text=j==0?"回风 · 取销":j==1?"铸模冷却":"破壳 · 取锤";
            Action(b,20+j,pos,text,2.19f,2.31f);
            Label(b,pos+Up*2.461f,text,1.92f,12);
        }
        for(int i=0;i<3;i++){
            var mold=Bit(10+i,new[]{"模具","冷却","碎壳"}[i],i==0);
            var heat=Glow(mold);
            if(i==0){
                mold.Box(0x883819,housing+Up*1.223f,1.102f,.93f,.97f);
                mold.Bar(Brass,housing+P(-1.16f,1.91f),housing+P(.11f,1.389f),.162f);
            }else if(i==1){
                for(int j=0;j<4;j++)heat.Box(Turquoise,housing+Up*(.902f+j*.213f),1.106f,.057f,1.016f);
            }else for(int j=0;j<7;j++)mold.Stone(Clay,housing+Turn(51*j)*.564f+Up*.751f,.184f,.188f,.208f);
            mold.Flush();heat.Flush();
        }
        // Three elevations around a common weighing beam. The short stop
        // is reachable from the starting trolley. The long stop can only
        // be reached by going up the western gantry and looking back down.
        Deck(b,-10.2f,4,40,44,0,South(-10.2f,4),West(40,44),North(-10.2f,-4.2f),North(-3.1f,3.1f));
        Deck(b,-10.2f,-4.2f,44,47.51f,0,South(-10.2f,-4.2f));
        Deck(b,-3.1f,3.1f,44,51,0,South(-3.1f,3.1f),North(-3.1f,3.1f));
        Flight(b,P(-10.2f,0,42),P(-18,3.2f,42),4);
        Deck(b,-23,-18,39.6f,52,3.2f,East(40,44),East(47.6f,52));
        Deck(b,-18,-9.8f,47.6f,52,3.2f,West(47.6f,52));
        Board(b,P(-9.55f,0,46.869f),"远挡在梁顶",-22,1.92f);
        Board(b,P(-20.4f,3.2f,51.26f),"车离支点越远，门越高",-24,3.357f);
        TailGate(b,g,P(-18,3.2f,42),4,"悬臂车间",-90);
        // The chain passes out over the gap and down to a flywheel. Standing
        // at the high stop gives a first clear view of the track and its pin.
        Cog(b,g,P(-5.924f,3.914f,50.994f),1.48f);
        b.Bar(black,P(-11.829f,5.506f,51.2f),P(-3,5.506f,51.2f),.557f);
        b.Bar(Brass,P(-11.829f,4.797f,51.2f),P(-6,.11f,51.2f),.22f);
        b.Drum(black,P(-6,-3.8f,51.2f),.916f,.617f,8.193f,8);
        for(int i=0;i<18;i++){
            Vector3 p=Vector3.Lerp(P(-10.6f,4.286f,49),P(-1.24f,.453f,49),i/17f);
            b.Ring(Brass,p,.282f,.047f,7,i%2==0);
        }
        for(int j=0;j<3;j++){
            Vector3 brace=P(-22,-4,40.5f+5*j);
            b.Box(black,brace+Up*5.6f,.66f,11.2f,.66f);
            b.Bar(ore,brace+Up*4.97f,brace+P(3,7.005f),.289f);
        }
        // A separate entrance off the eastern edge descends below rail level.
        // An emergency switch on the inside can call the trolley back when a
        // teammate resets its position with another player still in the pit.
        Deck(b,8.2f,10.2f,40,43.61f,0,South(8.2f,10.2f));
        Flight(b,P(6.1f,0,40),P(6.1f,-2.4f,46),4.2f,Turquoise);
        Deck(b,4,12.618f,46,53.84f,-2.4f,South(4,8.2f));
        var pit=Bit(18,"停车后开启的制动井",true);
        Grille(pit,P(6.1f,-2.4f,46.079f),4.197f);
        Label(pit,P(6.1f,-.483f,45.88f),"远挡承重开启",2.316f);
        pit.Flush();
        TailGate(b,g,P(6.1f,0,40),4.2f,"制动井");
        Marker(b,g,P(9.18f,0,42.347f),15,"机关复位",21);
        Marker(b,g,P(11.07f,-2.4f,52.693f),1,"检修梯 · 归驿",16);
        b.Box(black,P(8.341f,1.881f,49.913f),9.1f,.572f,8.314f);
        for(int j=0;j<5;j++){
            var u=P(4.655f+j*1.816f,1.387f,49.983f);
            b.Bar(Brass,u-Z*3.989f,u+Z*3.989f,.311f);
            g.Bar(Turquoise,u-Z*3.1f-Up*.21f,u+Z*3.1f-Up*.21f,.081f);
        }
        for(int j=0;j<5;j++){
            var a=P(12.362f,-2.511f,46.416f+j*1.718f);
            b.Drum(black,a,.311f,.291f,4.334f);
            b.Drum(Brass,a+Up*1.14f,.359f,.362f,.182f);
        }
        for(int s=-1;s<=1;s+=2){
            b.Box(ore,P(s*.56f,.076f,45),.176f,.16f,10.58f);
            b.Bar(black,P(s*3,0,50.418f),P(s*3,6.5f,50.418f),.573f);
            Cog(b,g,P(s*3,6,50.295f),1.104f);
            b.Bar(ore,P(s*3,6,50.295f),P(-3.17f*s,.141f,41),.071f);
        }
        for(int j=0;j<14;j++)b.Box(black,P(0,.023f,40+j*.798f),1.856f,.037f,.317f);
        for(int j=0;j<3;j++){
            var pos=j==2?P(-11.893f,3.2f,49):P(-7,0,41+j*4);
            DrumStand(b,g,pos,.67f,.646f);
            Pulley(b,g,pos+Up*1.142f,.39f,-25);
            var text=j==0?"发车":j==1?"近挡":"远挡";
            Label(b,pos+Up*1.928f,text,1.213f,-24);
            Action(b,j==0?25:22+j,pos,text);
            for(int i=0;i<9;i++)b.Box(ore,pos+P(.81f+.575f*i,.028f),.373f,.031f,.101f);
            var cart=Bit(13+j,"矿车 · "+text,j==0);
            cart.root.localPosition=Z*pos.z;
            cart.Box(black,Up*.888f,1.717f,.864f,1.949f);
            for(int s=-1;s<=1;s+=2){
                cart.Box(Brass,Up*(.922f+s*.369f),1.814f,.137f,2.047f);
                for(int t=-1;t<=1;t+=2){
                    var axle=P(s*.536f,.456f,t*.579f);
                    cart.Pipe(Brass,axle,axle+X*s*.254f,.311f,.297f,10);
                }
            }
            for(int k=0;k<9;k++)cart.Stone(Pick(Soot,Ink,Slate),P(R(-.67f,.67f),1.38f,R(-.74f,.74f)),.369f,R(.165f,.439f),.341f);
            cart.Flush();
        }
        var brake=P(5.608f,-2.4f,51.39f);
        DrumStand(b,g,brake);Pulley(b,g,brake+Up*1.369f,.441f);
        Action(b,26,brake,"冷却制动齿");Label(b,brake+Up*2.15f,"制动",1.02f);
        var chill=Bit(16,"制动冷却");var cold=Glow(chill);
        SealMark(chill,cold,brake+Up*.04f,1.09f);
        cold.Bar(Turquoise,brake+Up*.29f,P(0,.31f,49),.094f);cold.Flush();chill.Flush();
        Pillar(b,g,P(2.64f,0,45),6.082f,.61f);
        Action(b,27,P(2.64f,0,45),"敲响空心柱",2.22f,3.16f);
        Label(b,P(2.64f,2.03f,44.3f),"空心柱",1.43f);
        b.Bar(Brass,P(2.64f,5.814f,45),P(3,6.715f,51),.16f);
        var open=Bit(17,"炉门高悬");
        open.Box(black,P(0,5.658f,51),6.17f,3.41f,.487f);
        for(int j=-5;j<=5;j++)open.Box(Brass,P(.56f*j,5.7f,50.71f),.132f,3.26f,.115f);
        open.Flush();
        Lock(region,35,0,51,6.3f,"配重天平");
        b.Flush();g.Flush();
    }
}
