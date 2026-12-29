using UnityEngine;

// Six small, local side spaces. The puzzle state belongs to the group.
// The seal in the open chamber is collected independently by each visitor.
public static partial class Places
{
    static readonly string[] coves={"倒吹岩窟","船底量水间","四眼息炉","背镜小宴","失星台","袖珍渡口"};
    static readonly string[] motifs={"一道向里的风","干燥的排水口","煤灰下的指印","缺角的铜镜","断了一截的星轨","帆布下有橹声"};
    static readonly Vector3[] holes={P(-19,3,43),P(8,0,50.5f),P(9,-2.4f,49),P(10.3f,0,46),P(-9,2.5f,50),P(-13,2.6f,49)};
    static Transform chamber;
    static Batch RoomProp(int k,Vector3 foot,string name,bool lit=false,bool on=true)
    {
        var t=Root(chamber,name,foot);
        quest.v.props[isle*10+k]=t.gameObject;
        t.gameObject.SetActive(on);
        return new Batch(t,lit);
    }
    static void BuriedShore()
    {
        Voyage v=quest.v;
        if(isle==0){
            v.coves=new GameObject[6];v.props=new GameObject[60];v.berths=new Vector3[6];v.memories=new GameObject[7];
        }
        seed=new System.Random(6145+chap);
        var seam=new Batch(region,"侧路 · "+motifs[isle]);var veins=Glow(seam);
        Vector3 entry=holes[isle];
        v.berths[isle]=region.position+entry+P(0,.11f,-2);
        var cut=entry+P(0,1.13f,0);
        // Tiny crescents recur at the mouth and on the reward, never a large quest sign.
        seam.Stone(black,entry+Up*.3f,.89f,.44f,.6f);
        seam.Ring(ore,cut,.69f,.065f,8,true);
        Inlay(veins,shine,cut-Z*.083f,.567f,.068f,true,23,-37,249);
        for(int j=0;j<3;j++)veins.Stone(shine,cut+P(.21f-j*.166f,.187f-.184f*j,-.104f),.08f,.154f,.068f);
        for(int j=0;j<5;j++)veins.Bar(shine,entry+P(.52f,.083f,-1.12f-.47f*j),entry+P(.365f,.079f,-1.25f-.47f*j),.038f);
        Action(seam,50,entry,motifs[isle],1.56f,2.21f,1.09f);seam.Flush();veins.Flush();
        chamber=Root(region,"隐岸 · "+coves[isle],P(62,0,22));v.coves[isle]=chamber.gameObject;
        var b=new Batch(chamber);var g=Glow(b);
        switch(chap){
            case 2:ReedCave(b,g);break;
            case 3:SoundingTank(b,g);break;
            case 4:CinderBells(b,g);break;
            case 5:DoubleTable(b,g);break;
            case 6:PolarVault(b,g);break;
            case 7:ChartSea(b,g);break;
        }
        // A paper bird marks the way out. Reset and leave are independent actions.
        var back=P(-2.5f,0,-.45f);
        Bird(b,g,back,0,ID(57));Label(b,back+Up*2.2f,"原路返回",1.71f);
        var rewind=P(2.55f,0,-.45f);
        DrumStand(b,g,rewind,.72f,.51f);Pulley(b,g,rewind+Up*1.12f,.4f);
        Label(b,rewind+Up*2.2f,"机关复位",1.74f);
        Action(b,59,rewind,"复位本室机关");
        // Keep the centre clear for the organ, star chart and water sight lines.
        b.Bar(ore,P(-3.52f,3.52f,-1.63f),P(3.52f,3.52f,-1.63f),.176f);
        for(int s=-1;s<=1;s+=2){
            Pillar(b,g,P(s*3.35f,0,-1.63f),3.66f,.116f);
            b.Bar(ore,P(1.18f*s,3.55f,-1.63f),P(1.18f*s,2.93f,-1.63f),.028f);
        }
        Label(b,P(0,2.92f,-1.63f),coves[isle],2.31f,180);
        b.Flush();g.Flush();
        chamber.gameObject.SetActive(false);
        // Small collection on the back beam of the camp.
        var h=Root(quest.camp,"船印 · "+coves[isle],P((isle-2.5f)*.76f,3.69f,12.32f));
        var hang=new Batch(h);var glow=Glow(hang);
        hang.Pipe(ore,Up*.32f,Up*1.12f,.024f);
        hang.Ring(ore,P(),.315f,.035f,6,true);
        Disc(glow,shine,P(),.236f,4+isle);
        Inlay(hang,black,P(0,0,-.02f),.134f,.048f,true,6);
        hang.Flush();glow.Flush();v.memories[isle]=h.gameObject;h.gameObject.SetActive(false);
        if(isle!=5)return;
        var fleet=new Batch(quest.camp,"遇见 · 迟来的船队");var fleetGlow=Glow(fleet);
        for(int i=0;i<9;i++){
            var p=P((i%2==0?-1:1)*R(22,32),R(4,11),R(8,34));
            fleet.Push(p,-37+i*23,1.36f);fleetGlow.Push(p,-37+i*23,1.36f);
            BoatToken(fleet,fleetGlow,1.6f);fleet.Pop();fleetGlow.Pop();
        }
        fleet.Flush();fleetGlow.Flush();v.memories[6]=fleet.root.gameObject;v.memories[6].SetActive(false);
    }
    static void BoatToken(Batch b,Batch g,float r)
    {
        b.Box(black,Up*.21f,.83f*r,.25f*r,1.53f*r);
        for(int s=-1;s<=1;s+=2){
            b.Bar(ore,P(s*.39f*r,.34f,-.71f*r),P(s*.39f*r,.45f,.81f*r),.077f*r);
            b.Bar(ore,P(-.39f*r,.33f,.69f*r*s),P(0,.42f,1.14f*r*s),.115f*r);
            b.Bar(ore,P(.39f*r,.33f,.69f*r*s),P(0,.42f,1.14f*r*s),.115f*r);
        }
        b.Pipe(ore,Up*.24f,Up*(1.78f*r),.039f*r);
        g.Tri(shine,P(0,1.68f,.03f)*r,P(0,.65f,.7f)*r,P(0,.59f,0)*r,true);
        b.Tri(Cream,P(.04f,1.6f,0)*r,P(.04f,.61f,0)*r,P(.04f,.65f,-.63f)*r,true);
        g.Stone(shine,P(0,.48f,1.04f)*r,.128f*r,.193f*r,.144f*r);
    }
    static void Boards(Batch b,Vector3 p,float w,float d,int color)
    {
        b.Box(color,p-Up*.32f,w,.64f,d,0,true);
        for(int i=0;i<d;i++)b.Box(ore,p+Z*(i+.05f-d*.5f),w,.012f,.031f);
        for(int s=-1;s<=1;s+=2)b.Box(ore,p+X*s*(w*.5f-.1f),.095f,.02f,d);
    }
    static void Prize(Batch b,Batch g,Vector3 p,float yaw=0)
    {
        var chest=RoomProp(0,p,"往日船印",false,false);var shineB=Glow(chest);
        DrumStand(chest,shineB,P(),.835f,.747f);
        chest.Ring(ore,Up*1.72f,.695f,.075f,12,true);
        Inlay(shineB,shine,Up*1.72f,.54f,.051f,true,24,-37,249);
        shineB.Stone(shine,Up*1.72f,.23f,.396f,.23f);
        Label(chest,Up*2.76f,"取走船印",1.71f);
        Action(chest,58,P(),"收藏 · "+coves[isle],1.76f,2.34f);
        chest.Flush();shineB.Flush();chest.root.localRotation=Quaternion.Euler(0,yaw,0);
        var captive=RoomProp(1,p,"尚未解除");var bars=Glow(captive);
        captive.Drum(black,P(),.926f,.81f,.47f);
        for(int k=0;k<8;k++){
            var a=Turn(k*45)*.759f;
            captive.Bar(ore,a+Up*.35f,a+Up*2.12f,.091f);
            bars.Bar(shine,a+Up*1.94f,Up*2.71f,.033f);
        }
        captive.Ring(ore,Up*2.11f,.77f,.065f,8);
        captive.Stone(ore,Up*1.26f,.24f,.4f,.24f);
        captive.Flush();bars.Flush();
        SealMark(b,g,p+Up*.047f,1.35f);
    }
    static void ReedCave(Batch b,Batch g)
    {
        Boards(b,P(0,0,2.5f),8,11,bedrock);
        Boards(b,P(0,0,10),22,4,black);
        Boards(b,P(0,0,15),5,6,bedrock);
        for(int i=-1;i<=1;i+=2){
            Boards(b,P(8*i,0,5.4f),4,5.2f,bedrock);
            for(int j=0;j<8;j++)Pennant(b,P(i*3.83f,0,j*.97f),R(2.5f,5),dye,21,true);
        }
        for(int i=0;i<48;i++){
            float a=i*7.5f;
            Vector3 baseRock=Turn(a)*R(15,19)+P(0,-11,9);
            float h=R(13,28);b.Drum(Pick(0x975339,0xc48856,0x925043),baseRock,2.75f,R(.7f,2.5f),h,7);
            for(int m=0;m<4;m++)b.Drum(ore,baseRock+Up*(m*2.74f+1),2.83f,2.82f,.132f,7);
        }
        Label(b,P(0,2.87f,4.5f),"去时  短  长  中    ·    归时倒吹",5.97f);
        for(int j=0;j<3;j++){
            Vector3 p=j==1?P(0,0,16):P(j==0?-8:8,0,4);
            float h=3+j*2;
            for(int d=-2;d<=2;d++){
                var a=p+X*.494f*d;float ht=h-Mathf.Abs(d)*.51f;
                b.Drum(ore,a,.223f,.228f,ht,9);
                b.Drum(black,a+Up*(ht-.275f),.255f,.258f,.208f);
                g.Drum(shine,a+Up*ht,.249f,.232f,.123f);
            }
            Action(b,51+j,p,"吹奏 · "+new[]{"短管","中管","长管"}[j],2.35f,2.33f,1.56f);
            var light=RoomProp(2+j,P((j-1)*1.14f,3.1f,10.3f),"归歌 "+j,true,false);
            light.Stone(shine,P(),.229f,.422f,.229f);light.Flush();
        }
        Prize(b,g,P(0,0,10));
    }
    static void SoundingTank(Batch b,Batch g)
    {
        Boards(b,P(0,0,5),11,16,0x1b535d);
        Boards(b,P(-8,0,6),5,4,0x266d73);
        Boards(b,P(8,0,6),5,4,0x266d73);
        for(int j=0;j<30;j++){
            float a=j*12;Vector3 r=Turn(a);
            var foot=P(0,-5,6)+r*13;
            Pillar(b,g,foot,16,1.15f,j%3==0);
            b.Bar(ore,foot+Up*15,P(0,17,6),.54f);
            if(j%3!=1)Flood(b,g,foot-r*1.24f+Up*13,14);
            for(int k=0;k<8;k++)g.Ring(0x71cbc1,foot-r*R(1,4)+P(0,R(.7f,16),R(-1,1)),R(.04f,.22f),.013f,8,true);
        }
        b.Box(0x205976,P(0,-.821f,6),27,.78f,28);
        b.Drum(black,P(0,12.41f,6),10,.6f,4.64f,24);
        for(int k=0;k<2;k++){
            int n=k==0?5:3;
            Vector3 p=P(k==0?-3.61f:3.61f,.13f,9.33f);
            b.Drum(ore,p-Up*.13f,1.28f,1.21f,.13f);
            for(int i=0;i<=n;i++){
                b.Ring(ore,p+Up*i*.875f,1.18f,.047f);
                g.Box(k==0&&i==4?0xffbc37:shine,p+P(0,.875f*i,-1.24f),i==4?1.52f:.368f,.052f,.098f);
            }
            for(int i=0;i<6;i++)b.Bar(ore,p+Turn(i*60)*1.181f,p+Turn(i*60)*1.181f+Up*n*.875f,.057f);
            var liquid=RoomProp(k+2,p,"计量水柱",true);
            liquid.Drum(0x59bfea,P(),1.09f,1.09f,.862f,18);
            liquid.Ring(shine,Up*.862f,1.09f,.028f);liquid.Flush();
            Label(b,p+Up*(n*.875f+.46f),n+" 尺",1.43f);
        }
        for(int j=0;j<4;j++){
            var p=P((j-1.5f)*2.48f,0,3.16f);
            var text=new[]{"灌满大罐","大倒入小","排空小罐","小倒入大"}[j];
            DrumStand(b,g,p,.64f,.486f);Pulley(b,g,p+Up*1.07f,.4f);
            Label(b,p+Up*1.97f,text,1.61f);
            Action(b,51+j,p,text);
        }
        Label(b,P(0,5.53f,10),"大罐留四尺    ·    水过铜线即开闸",6.64f);
        Prize(b,g,P(0,0,11));
    }
    static void CinderBells(Batch b,Batch g)
    {
        Boards(b,P(0,0,0),8,6,black);
        b.Drum(0x3f282b,P(0,-1.44f,10),9.41f,9.41f,1.44f,24);
        // Tangent planks with a solid central bed and a circular rim of viewports.
        b.Block(P(0,-.32f,10),P(14,.64f,12));b.Block(P(0,-.32f,10),P(9,.64f,16));
        b.Ring(ore,P(0,.039f,10),7.43f,.103f,24);
        for(int i=0;i<24;i++){
            if(i>=5&&i<=7)continue;
            var a=P(0,0,10)+Turn(i*15)*9.96f;
            Pillar(b,g,a,11,.816f,i%3==0);b.Bar(black,a+Up*10,P(0,14,10),1.027f);
            var p=Vector3.Lerp(a,P(0,0,10),.166f);
            if(i%6!=0)b.Pipe(black,p+Up*10,p+Up*R(4.76f,9.46f),.33f);
            g.Bar(0xf96122,a+Up*.88f,a+Up*8,.375f);
        }
        b.Drum(0x742725,P(0,-3.13f,10),16,16,1,16);
        g.Ring(shine,P(0,5.34f,10),4.83f,.089f,24);
        for(int i=0;i<4;i++){
            var p=P(i<2?-4.9f:4.9f,0,i==0||i==3?5.55f:14.45f);
            int angle=i<2?97:-97;
            b.Drum(black,p,1.61f,.99f,.932f,8);
            b.Drum(ore,p+Up*.92f,1.1f,1.29f,.228f);
            for(int j=0;j<8;j++)b.Pipe(ore,p+Turn(j*45)*1.13f+Up*1.11f,p+Turn(j*45)*.88f+Up*4.47f,.083f);
            b.Drum(black,p+Up*4.47f,1.11f,.62f,7);
            var ember=RoomProp(2+i,p,"炉芯 "+i,true);
            for(int j=0;j<9;j++)ember.Drum(j%2==0?0xff963e:0xef481d,Up*(1.25f+.34f*j),.93f-.044f*j,.78f-.043f*j,.31f);
            ember.Flush();
            Label(b,p+P(0,2.46f,-1.298f),"炉 "+(i+1),1.15f);
            Label(b,p+P(i<2?1.274f:-1.274f,2.46f,0),"炉 "+(i+1),1.15f,angle);
            Action(b,51+i,p,"切换炉 "+(i+1)+" 及相邻炉火",2.62f,3.2f,2.72f);
            if(i<3)g.Bar(shine,p+Up*.04f,(i==1?P(4.9f,0,14.45f):P(p.x,0,i==0?14.45f:5.55f))+Up*.04f,.038f);
        }
        Label(b,P(0,3,5),"一引二　　二引一三　　三引二四　　四引三",6.95f);
        Prize(b,g,P(0,0,10));
    }
    static void DoubleTable(Batch b,Batch g)
    {
        Boards(b,P(0,0,6.5f),19,19,0x3a283e);
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<7;j++){
                var p=P(side*8.91f,0,-2+j*2.91f);
                Pillar(b,g,p,7,.418f,false);Light(b,g,p+P(-.86f*side,5.17f,0),1.06f,true);
                b.Box(0x682f51,p+P(0,3.44f,1.44f),.142f,6.88f,2.94f);
                for(int k=0;k<7;k++)b.Box(ore,p+P(-.12f*side,3.36f,k*.413f),.15f,6.8f,.044f);
            }
            // A reflection across the centre seam, with two altered settings.
            for(int j=0;j<4;j++){
                var p=P(side*4.72f,0,2.83f+j*3.36f);
                b.Box(black,p+Up*.83f,2.67f,.208f,2.64f);
                for(int d=-1;d<=1;d+=2)b.Box(ore,p+P(d*.985f,.39f,0),.14f,.78f,1.973f);
                b.Drum(Cream,p+Up*.96f,.738f,.795f,.105f);
                bool wrong=side>0&&(j==1||j==3);
                int count=wrong?j==1?1:3:j+1;
                for(int i=0;i<count;i++){
                    float phase=i*360f/count;
                    var a=p+Up*1.078f+Turn(phase)*.364f;
                    b.Drum(ore,a,.14f,.08f,.514f);
                    g.Stone(shine,a+Up*.664f,.073f,.185f,.073f);
                }
                if(side<0)continue;
                Action(b,51+j,p,"指认第 "+(j+1)+" 席的倒影",2.72f,2.34f,2.48f);
                var lotus=RoomProp(2+j,p,"镜面破除 "+j,true,false);
                SealMark(lotus,lotus,Up*.096f,1.67f);
                lotus.Flush();
            }
        }
        for(int j=0;j<26;j++)g.Box(0xe8bbf1,P(0,.032f,-2+j*.664f),.042f,.061f,.471f);
        for(int j=0;j<8;j++)b.Box(black,P(0,7.1f,-1+j*2.31f),19,.486f,.398f);
        b.Box(0x502749,P(0,7.77f,6.42f),20,.84f,20);
        b.Box(black,P(0,3,16.25f),19,7,.5f);
        Disc(g,0xefcaec,P(0,3.42f,15.97f),3.18f,42);
        Label(b,P(0,3.13f,3),"金线为镜　找出右侧两席少掉的烛火",6.9f);
        Prize(b,g,P(0,0,13));
    }
    static void PolarVault(Batch b,Batch g)
    {
        Boards(b,P(0,0,3),8.77f,12,black);
        Boards(b,P(0,0,10.52f),18,3.04f,bedrock);
        for(int s=-1;s<=1;s+=2)Boards(b,P(s*7,0,5.49f),4,7.11f,black);
        for(int k=0;k<29;k++){
            Vector3 p=P(0,-23,9)+Turn(k*12.41f)*R(18,27);
            float h=R(14,38);
            b.Drum(0x393754,p,R(1,3),1.172f,h,5);
            b.Drum(ore,p+Up*h,1.764f,.092f,2.73f,6);
            g.Pipe(shine,p+Up*(h+2.74f),p+Up*(h+5.51f),.057f);
        }
        var centre=P(0,5.37f,14);
        Disc(b,0x171b41,centre+Z*.086f,5.05f,48);
        Inlay(g,0xefe7bb,centre,5.1f,.04f,true,48);
        for(int i=0;i<4;i++)g.Bar(shine,centre,centre+Quaternion.Euler(0,0,i*90)*Up*4.71f,.038f);
        Label(b,centre+Up*5.66f,"北",.811f);
        for(int j=0;j<3;j++){
            float r=4.43f-1.34f*j;
            var dial=RoomProp(2+j,centre-Z*.15f,"星盘 "+j);
            var gem=Glow(dial);
            Inlay(dial,ore,P(),r,.086f,true,48);
            for(int i=0;i<20;i++){
                var d=Quaternion.Euler(0,0,18*i)*Up;
                dial.Bar(ore,d*r,d*(r-.18f),.057f);
            }
            gem.Stone(j==1?0xffcf65:shine,Up*r,.34f,.495f,.283f);
            gem.Bar(shine,Up*r,Up*(r-.721f),.127f);gem.Flush();dial.Flush();
            var p=P((j-1)*7,0,3.63f);
            string tx=new[]{"外环　带动中环","中环　带动内环","内环　单独转"}[j];
            DrumStand(b,g,p);Pulley(b,g,p+Up*1.5f,.55f);
            Action(b,51+j,p,tx);Label(b,p+Up*2.396f,tx,2.797f);
        }
        Prize(b,g,P(0,0,10.5f));
    }
    static void ChartSea(Batch b,Batch g)
    {
        Boards(b,P(0,0,1),16,8,0x60342c);
        for(int s=-1;s<=1;s+=2){
            Boards(b,P(6.61f*s,0,10),2.78f,10,0x60342c);
            for(int j=0;j<6;j++){
                var p=P(s*7.72f,0,j*3.471f-1);
                Pillar(b,g,p,6.54f,.162f,false);
                if(j<5)b.Bar(ore,p+Up*5.733f,p+P(0,5.733f,3.471f),.044f);
                Light(b,g,p+P(0,5.68f,1.69f),1.66f,true);
            }
        }
        Boards(b,P(0,0,16.5f),16,3,0x60342c);
        b.Box(0x193542,P(0,-1.36f,10),110,1.73f,108);
        // Each movement is mirrored on a raised chart behind the reef.
        b.Box(0x12282a,P(0,7.52f,16.94f),8.44f,8.48f,.268f);
        for(int s=-1;s<=1;s+=2){
            Pillar(b,g,P(s*4.34f,0,16.94f),12.17f,.146f);
            b.Box(ore,P(0,7.52f+s*4.21f,16.94f),9.35f,.145f,.356f);
            Light(b,g,P(s*4.34f,12.18f,16.94f),1.48f);
        }
        for(int y=0;y<5;y++)for(int x=0;x<5;x++){
            var p=P(2*x-4,-.327f,6+2*y);
            b.Box(((y+x)%2==0?0x1a4154:0x295469),p,1.93f,.17f,1.93f);
            bool rock=(y==1&&x!=1)||(y==3&&x!=3);
            var mark=P(1.55f*(x-2),4.42f+1.55f*y,16.73f);
            b.Box((x+y)%2==0?0x234a4d:0x1a3c45,mark,1.51f,1.51f,.097f);
            if(rock){
                g.Tri(0xff8957,mark+P(-.52f,-.41f,-.13f),mark+P(0,.43f,-.13f),mark+P(.52f,-.41f,-.13f),true);
                b.Stone(0x0d202e,p,.925f,1.39f,.871f);
                g.Ring(0xff7739,p+Up*.45f,.747f,.047f);
            }else if(y==4&&x==4){
                Light(b,g,p,1.477f);SealMark(b,g,mark-Z*.13f,.64f,true);
            }
        }
        for(int j=0;j<3;j++){
            var p=P(3.55f*(j-1),0,3.85f);string title=new[]{"左转","前进一步","右转"}[j];
            Pulley(b,g,p+Up*1.09f,.611f);b.Drum(ore,p,.226f,.173f,1.06f);
            Action(b,51+j,p,title);Label(b,p+Up*2.047f,title,1.68f);
        }
        var arrow=RoomProp(3,P(-3.1f,4.42f,16.48f),"船首与舵",true);
        arrow.Quad(0x8fffea,P(0,.646f),P(.46f,-.454f),P(0,-.257f),P(-.46f,-.454f),true);
        arrow.Flush();
        var boat=RoomProp(2,P(-4,-.139f,6),"一叶归舟");var lantern=Glow(boat);
        BoatToken(boat,lantern,.928f);
        lantern.Tri(shine,P(-.31f,.64f,.72f),P(.31f,.64f,.72f),P(0,.64f,1.5f),true);
        boat.Flush();lantern.Flush();
        for(int j=0;j<80;j++){
            var p=Turn(j*4.5f)*R(19,34)+P(0,R(-1,5),10);
            b.Stone(bedrock,p,3,7,3);Light(b,g,p+Up*7,1.46f);
        }
        Prize(b,g,P(0,0,16.5f));
    }
}
