using UnityEngine;

public static partial class Places
{
    static void Flood(Batch b,Batch g,Vector3 p,float h){
        for(int j=-2;j<=2;j++){
            Vector3 top=p+X*.47f*j;
            g.Bar(j%2==0?shine:0x4387c7,top,top-Up*h,.423f);
            for(int i=0;i<5;i++){
                var a=top-Up*R(.08f,h*.869f)-Z*.235f;
                g.Bar(Cream,a,a-Up*R(.1f,h*.129f),.043f);
            }
            for(int i=0;i<5;i++)
                b.Stone(0x9ce0db,top-Up*h+P(R(-.6f,.6f),R(0,.53f),R(-1,1)),.57f,.48f,.6f);
        }
    }

    static void PumpHall(){
        var b=new Batch(region,"02 · 古水道");var g=Glow(b);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<16;j++){
                var a=P(s*(j<11?14.17f:17.276f),-4,-5+7.47f*j);
                if(s<0 && j>=6 && j<=8){
                    // The maintenance gallery passes between the old piers and
                    // two new piers farther inland, underneath the aqueduct.
                    var relocated=a-X*11.25f;
                    Pillar(b,g,relocated,14,1.363f);
                    b.Bar(black,a+Up*12.68f,relocated+Up*12.68f,.893f);
                    b.Bar(Brass,a+Up*12.68f,relocated+Up*7.62f,.366f);
                }else Pillar(b,g,a,14,1.223f);
                b.Drum(bedrock,a+Up*12.329f,1.43f,2.13f,1.639f,8);
                b.Box(black,a+P(0,14.07f,3.73f),3.53f,1.21f,7.5f);
                b.Box(Blue,a+P(0,14.77f,3.73f),3.62f,.38f,7.5f);
                // Aqueduct arches spring from the edges of each pier.
                for(int k=0;k<4;k++){
                    var u=a+P(0,10.4f+.738f*k,3.73f);
                    for(int t=-1;t<=1;t+=2)
                        b.Box(bedrock,u+Z*t*(2.93f-.402f*k),1.97f,.762f,1.33f+k*.72f);
                }
                if(j%3==1 && !(s<0&&j==7))Flood(b,g,a+P(-s*2.1f,14.87f,3.64f),13.84f);
                for(int k=0;k<3;k++){
                    Vector3 coral=a+P(s*R(5,12),1,R(-3,3));
                    if(s<0&&j>=5&&j<=8)coral.x=-R(28,34);
                    float h=R(6,23);
                    b.Drum(Pick(0x165675,0x277287,0x133658),coral,3.97f,1.11f,h,7);
                    b.Stone(0x36888e,coral+Up*h,2.16f,1.09f,2.16f);
                }
            }
            for(int i=0;i<6;i++){
                var foot=P(s*13.86f,-.21f,79+4.8f*i);
                Pillar(b,g,foot,8.1f,.652f);
                b.Pipe(ore,foot+Up*8.1f,P(0,13,90),.16f);
                Bell(b,g,foot+P(-s*1.017f,5,0),1.21f);
            }
            for(int k=0;k<5;k++){
                float z=k==0?0:k==1?15:k==2?33:k==3?57:69;
                var foot=P(6.81f*s,0,z);
                b.Drum(Blue,foot,.316f,.279f,2.67f);
                for(int t=1;t<=10;t++)
                    g.Box(t%5==0?Cream:shine,foot+P(0,.25f*t,-.32f),t%5==0?.43f:.201f,.043f,.11f);
            }
        }
        Bell(b,g,P(0,9.23f,108),6.89f);
        Inlay(g,shine,P(0,9.21f,112),8,.16f,true,48);
        for(int i=0;i<2;i++){
            var sea=Bit(10+i,i==0?"涨潮 · 抬闸":"落潮 · 降闸",i==1);var sg=Glow(sea);
            float surface=i==0?-.292f:-2.53f;
            sea.grain=Grain.Water;sea.Box(0x19748a,P(0,surface-.14f,51),80,.25f,140);sea.grain=Grain.Auto;
            for(int j=0;j<365;j++){
                var p=P(R(-24,24),surface,R(-7,111));
                sg.Box(j%4==0?0x8fdecf:0x549ba7,p,R(.42f,2.18f),.023f,.075f,13);
            }
            for(int s=-1;s<=1;s+=2){
                var buoy=P(s*3.73f,3.4f+surface,48.7f);
                sea.Drum(Brass,buoy,.57f,.65f,.77f);
                sea.Drum(Cream,buoy+Up*.41f,.68f,.68f,.17f);
                sea.Bar(ore,buoy+Up*.68f,P(s*3.73f,5.6f,48.7f),.074f);
            }
            if(i==0){
                sea.Box(Blue,P(0,4.96f,48.7f),5.68f,1.69f,.52f);
                Inlay(sg,Turquoise,P(7.7f,.048f,22),1.36f,.131f);
                sea.Box(Brass,P(7.7f,.194f,22),2.45f,.39f,1.784f);
            }
            sg.Flush();sea.Flush();
        }
        var staff=Bit(12,"浮仓 · 潮汐杖",true);var pearl=Glow(staff);
        var staffPos=P(7.7f,0,22);
        staff.Pipe(ore,staffPos,staffPos+Up*1.914f,.055f);
        staff.Ring(ore,staffPos+Up*1.94f,.326f,.049f,12,true);
        pearl.Stone(shine,staffPos+Up*1.946f,.141f,.237f,.141f);
        Action(staff,21,staffPos,"浮仓 · 拿起潮汐杖",2.28f,2.49f);
        Label(b,staffPos+Up*2.761f,"浮仓 · 等涨潮",2.25f);
        staff.Flush();pearl.Flush();
        // A second pump beside the cargo hold avoids a forced double back.
        quest.v.capstans=new Transform[2];
        for(int j=0;j<2;j++){
            var p=j==0?P(0,0,43):P(4.6f,0,22);
            DrumStand(b,g,p);
            b.Drum(0x17454b,p+Up*.014f,.583f,.542f,.143f,16);
            b.Drum(0xc38442,p+Up*.125f,.565f,.561f,.046f,16);
            b.Drum(0xc38442,p+Up*.668f,.504f,.478f,.047f,16);
            for(int i=0;i<12;i++){
                var foot=Turn(30*i);
                b.Pipe(0x9c6c3c,p+Up*.161f+foot*.539f,p+Up*.682f+foot*.472f,.029f,.025f,6);
                b.Stone(0xe0ac5a,p+Up*.355f+foot*.53f,.031f,.055f,.031f);
            }
            var yoke=p+Up*1.32f;
            b.Box(0x124556,p+P(0,1.061f,.186f),.28f,.81f,.275f);
            b.Pipe(0x9f6330,yoke+Z*.409f,yoke-Z*.097f,.129f,.198f,10);
            var tr=Root(b.root,"潮轮 · "+j,yoke-Z*.196f);
            quest.v.capstans[j]=tr;
            var shell=new Batch(tr);var ember=Glow(shell);
            Pulley(shell,ember,P(),.591f,0,6,true);shell.Flush();ember.Flush();
            Label(b,p+Up*2.328f,"泵轮 · 升降水",1.961f);
            Action(b,20,p,"升降水位");
        }
        // Look down into a spillway from two storeys. The only connection
        // to the raised catch is the line of ice across the western jet.
        Deck(b,-10.2f,10.2f,40,44.3f,0,South(-10.2f,10.2f),West(40,44.3f),North(-3.1f,3.1f),North(6,10.2f));
        Deck(b,6,10.2f,44.3f,46.67f,0,South(6,10.2f));
        Deck(b,-3.1f,3.1f,44.3f,49,0,South(-3.1f,3.1f),North(-3.1f,3.1f));
        Deck(b,-3.1f,10.2f,49,52.3f,0,South(-3.1f,3.1f),South(6,10.2f),North(-3.1f,3.1f));
        Deck(b,6,10.2f,47.17f,49,0,North(6,10.2f));
        Deck(b,-3.1f,3.1f,52.3f,55,0,South(-3.1f,3.1f),North(-3.1f,3.1f));
        Marker(b,g,P(8.9f,0,45.8f),15,"机关复位",17);
        Marker(b,g,P(4.73f,0,51.483f),1,"检修口 · 归驿",0);
        Flight(b,P(-10.2f,0,42.15f),P(-16.2f,2.4f,42.15f),4.3f,Turquoise);
        Deck(b,-22.7f,-16.2f,39.13f,51.5f,2.4f,East(40,44.3f),East(46,50));
        Deck(b,-8.28f,-3.54f,45.41f,51.41f,2.4f,West(46,50));
        // The collision bed is permanent so a teammate cannot drop somebody
        // into the channel by resetting it. The upstream grille changes state.
        Deck(b,-16.2f,-8.28f,46,50,2.4f,West(46,50),East(46,50));
        var jet=Bit(18,"喷流 · 冰桥前栅",true);var bubbles=Glow(jet);
        Grille(jet,P(-16.17f,2.4f,48),4,90);
        for(int j=0;j<9;j++){
            var start=P(-15.77f,2.374f,46.236f+.432f*j);
            var apex=start+P(.43f,R(1.83f,3.4f));
            bubbles.Bar(0x4fd2d4,start,apex,.123f);
            bubbles.Bar(0x97fff7,apex,apex+P(.52f,-.433f),.074f);
        }
        jet.Flush();bubbles.Flush();
        // An upstream release can be reached from the bridge if the control
        // was reset while someone was on the other bank.
        Action(b,22,P(-14.01f,2.4f,49.727f),"西井 · 重新冻结",1.47f,1.632f,1.282f);
        b.Ring(Brass,P(-14.01f,3.526f,49.727f),.31f,.048f,13,true);
        Label(b,P(-14.01f,4.165f,49.727f),"回水阀",1.337f);
        Board(b,P(-9.236f,0,43.674f),"西井在上层",-16);
        Board(b,P(6.669f,0,46.196f),"水退，齿须留高处",18,2.628f);
        for(int j=0;j<4;j++){
            var u=P(-22.143f,-3,40+j*3.469f);
            Pillar(b,g,u,10.433f,.438f);
            b.Bar(Blue,u+Up*10,u+Up*10+X*5.91f,.449f);
            b.Bar(ore,u+Up*7.882f,u+Up*10+X*2.796f,.26f);
        }
        b.Box(black,P(-19.489f,7.719f,45.089f),6.817f,.328f,12.248f);
        for(int j=0;j<4;j++){
            var pipe=P(-18.638f+j*4.487f,6.968f,51.201f);
            b.Pipe(Brass,pipe,pipe+X*4.473f,.243f);
            b.Pipe(black,pipe,pipe+X*.354f,.312f,.321f,8);
        }
        b.Pipe(Brass,P(-18.638f,6.968f,51.201f),P(-18.638f,-2.17f,51.201f),.252f);
        b.Pipe(Brass,P(-4.933f,6.968f,51.201f),P(-4.933f,6.346f,49.332f),.196f);
        var well=P(-19.67f,2.4f,46.878f);
        b.Drum(Blue,well,1.64f,1.58f,.281f);
        Disc(g,0x3587b8,well+Up*.292f,1.412f,24,false);
        for(int j=0;j<6;j++){
            Vector3 a=well+Turn(60*j)*.73f;
            g.Drum(shine,a,.136f,.013f,R(.491f,1.121f),7);
        }
        Action(b,22,well,"冻结西井喷流",2.877f,1.83f,2.48f);
        Label(b,well+Up*1.954f,"西井 · 冻结喷流",2.218f,-31);
        for(int j=0;j<3;j++){
            var ice=Bit(13+j,j==0?"西井冰台":j==1?"高位止回":"低位止回");
            var iceglow=Glow(ice);
            var pt=j==0?well+Up*.317f:P(-4.933f,j==1?5.11f:3.073f,49.083f);
            if(j==0){
                for(int n=0;n<8;n++){
                    var slot=P(-15.71f+.99f*n,2.432f,48);
                    ice.Box(n%2==0?0x77bfd0:0x9fd1ea,slot,.958f,.061f,3.934f);
                    iceglow.Bar(0xafffff,slot+P(-.482f,.036f,1.532f),slot+P(.48f,.036f,-.818f),.044f);
                }
            }
            ice.Drum(0x86c6df,pt,j==0?1.613f:.729f,j==0?1.538f:.628f,.248f,8);
            for(int i=0;i<9;i++)iceglow.Stone(0x9df5ff,pt+Turn(i*40)*(j==0?1.216f:.541f),.112f,R(.26f,.8f),.115f);
            ice.Flush();iceglow.Flush();
        }
        var pawl=P(-4.933f,2.4f,48.611f);
        b.Bar(ore,pawl+Z*.712f,pawl+P(0,4.715f,.712f),.224f);
        for(int j=0;j<13;j++)b.Box(Slate,pawl+P(0,.33f*j+.42f,.569f),.57f,.198f,.426f);
        Label(b,pawl+Up*1.74f,"止回棘爪",1.71f);
        Action(b,23,pawl,"棘爪 · 冻结或解冻",2.15f,3.72f);
        b.Box(black,P(0,5.531f,48.7f),9.17f,.351f,.492f);
        for(int s=-1;s<=1;s+=2){
            Pillar(b,g,P(s*2.727f,0,48.7f),5.62f,.381f);
            b.Box(black,P(s*2.877f,2.255f,48.7f),.612f,4.51f,.376f,0,true);
        }
        for(int j=0;j<2;j++){
            var door=Bit(16+j,j==0?"低水 · 铁闸":"高水 · 湍流",j==0);
            door.Block(P(0,2,48.7f),P(5.433f,4,.46f));
            if(j==0){
                for(int i=-5;i<=5;i++)door.Box(black,P(.516f*i,2.135f,48.7f),.157f,4.27f,.185f);
                for(int i=0;i<3;i++)door.Box(ore,P(0,.23f+1.911f*i,48.7f),5.43f,.14f,.295f);
            }else{
                var spray=Glow(door);
                Flood(door,spray,P(-1.164f,4.212f,48.7f),4.21f);
                Flood(door,spray,P(1.164f,4.212f,48.7f),4.21f);
                spray.Flush();
            }
            door.Flush();
        }
        var bolt=P(1.62f,0,51.55f);
        b.Box(ore,bolt+Up*1.14f,1.172f,.207f,.219f);
        Label(b,bolt+Up*1.612f,"插销",.825f);
        Action(b,24,bolt,"推上机械门栓",1.77f,1.962f,.854f);
        Lock(region,35,0,52.3f,6.27f,"闸内上栓");
        b.Flush();g.Flush();
    }
}
