using UnityEngine;

public static partial class Places
{
    static void Chair(Batch b,Vector3 p){
        b.Box(dye,p+Up*.508f,.71f,.178f,.732f);
        for(int k=-1;k<=1;k+=2){
            b.Box(black,p+P(.274f*k,.248f,-.273f),.061f,.49f,.061f);
            b.Box(black,p+P(.274f*k,.692f,.273f),.066f,1.383f,.066f);
        }
        b.Box(ore,p+P(0,1.241f,.273f),.736f,.264f,.107f);
    }
    static void MoonPane(Batch b,Batch g,Vector3 p,float yaw,float size){
        b.Push(p,yaw,size);g.Push(p,yaw,size);
        Disc(g,0x513578,P(),1.27f);
        Disc(g,0xffe7c8,P(.28f,.28f,-.054f),.644f);
        for(int i=-3;i<=3;i++){
            b.Box(black,P(i*.296f,0,-.089f),.055f,Mathf.Sqrt(1.656f-i*i*.088f)*2,.063f);
            if(i%2==0)b.Box(black,P(0,i*.296f,-.098f),Mathf.Sqrt(1.656f-i*i*.088f)*2,.055f,.083f);
        }
        b.Ring(ore,-Z*.068f,1.297f,.094f,24,true);
        b.Pop();g.Pop();
    }
    static void Manor(){
        var b=new Batch(region,"02 · 迎月长廊");var g=Glow(b);
        b.Box(0x2f2349,P(0,-1.21f,50),84,.26f,130);
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<15;i++){
                float w=i<10?12.87f:15.51f;
                if(s<0&&(i==6||i==7))w=24.217f;
                var pos=P(w*s,0,-4+i*7.443f);
                b.Box(bedrock,pos+Up*3.44f,.61f,8.492f,7.45f);
                b.Box(black,pos+Up*7.452f,2.232f,.311f,7.45f);
                Pillar(b,g,pos+P(-.434f*s,0,-3.718f),7.961f,.422f);
                MoonPane(b,g,pos+P(-.354f*s,4.234f),90*s,1.56f);
                if(i%2==0)Tree(b,pos+X*s*5,14,.859f,true,true);
                b.Box(ore,pos+P(-.368f*s,1.53f),.11f,.056f,7.443f);
                for(int k=0;k<4;k++)b.Box(black,pos+P(-.361f*s,.766f,-3.721f+1.86f*k),.16f,1.678f,.207f);
                var post=pos+P(-1.93f*s,0,-3.71f);
                b.Bar(black,post+Up*7.7f,P(0,10.22f,post.z),.29f);
                Light(b,g,post+Up*4.79f,1.71f,true);
                b.Box(dye,post+P(.49f*s,4.74f,-.622f),.05f,5.4f,.903f);
                b.Box(ore,post+P(.49f*s,2.13f,-.622f),.085f,.126f,.903f);
            }
            for(int j=0;j<7;j++){
                var p=P(13.136f*s,0,78.57f+3.99f*j);
                b.Box(black,p+Up*.711f,1.322f,1.469f,3.99f);
                b.Box(dye,p+Up*1.489f,1.446f,.067f,3.99f);
                for(int i=-1;i<=1;i+=2){
                    var candle=p+P(0,1.53f,i*1.074f);
                    b.Drum(Cream,candle,.083f,.074f,.54f,6);
                    g.Stone(shine,candle+Up*.619f,.067f,.169f,.068f);
                }
                Chair(b,p+P(-1.1f*s,0,0));
            }
        }
        Disc(g,0xffd9bc,P(0,10.22f,115),8.86f,48);
        for(int i=0;i<3;i++){
            float z=i==0?15:i==1?32:91;
            b.Ring(ore,P(0,8,z),4.17f,.099f,24);
            for(int j=0;j<12;j++){
                Vector3 p=P(0,8,z)+Turn(j*30)*4.171f;
                b.Bar(ore,p,P(0,11,z),.062f);
                Light(b,g,p-Up*1.724f,1.064f,true);
            }
        }
        b.Flush();g.Flush();

        b=new Batch(region,"03 · 镜门与旧窗闩");g=Glow(b);
        var bow=Bit(10,"照影弓",true);
        var pbow=P(7,0,22);
        MoonPane(b,g,pbow+P(0,1.68f,.613f),0,1.183f);
        for(int i=-1;i<=1;i+=2){
            var u=pbow+P(.25f,1.337f);
            bow.Bar(ore,u,u+P(-.19f,i*.69f),.101f);
            bow.Bar(dye,u+P(-.19f,i*.69f),u+P(-.667f,i*1.07f),.073f);
        }
        bow.Bar(Cream,pbow+P(-.667f,.267f),pbow+P(-.667f,2.41f),.014f);
        Label(b,pbow+Up*3.486f,"照影弓",1.47f);
        Action(bow,20,pbow,"从镜框取下照影弓",2.38f,2.69f);bow.Flush();
        // The spectator gallery above the west wing contains the true
        // mirror. The banquet room has one shared floor and two entrances.
        // Yesterday, people entered from the west. Now that door is painted
        // shut, but the servants' corridor on the east has opened.
        Deck(b,-10.2f,11.96f,40,51,0,South(-10.2f,10.2f),West(40,44),North(-3.1f,3.1f));
        Flight(b,P(-10.2f,0,42),P(-16.6f,2.7f,42),4);
        Deck(b,-22.343f,-16.6f,38.437f,50.362f,2.7f,East(40,44),East(46,50.362f));
        Deck(b,-16.6f,-10.89f,46,50.362f,2.7f,West(46,50.362f));
        TailGate(b,g,P(-10.2f,0,42),4,"镜楼 · 往上",-90);
        Board(b,P(-8.92f,0,49.776f),"昨天从西廊赴宴",-14);
        Board(b,P(7.043f,0,50.484f),"今日从东廊入席",14);
        Marker(b,g,P(10.37f,0,49.5f),15,"机关复位",0);
        Partition(b,P(0,0,43.93f),12.18f,4.28f,0,0x43213d);
        Partition(b,P(8.69f,0,47.217f),7.543f,3.51f,90,0x3a1837);
        // A painted counterpart of the real table is visible on the screen.
        // The moonbeams etched in the lacquer converge over the same cup.
        for(int j=-2;j<=2;j++){
            var screen=P(j*2.329f,2.083f,43.742f);
            b.Box(dye,screen,2.196f,3.481f,.083f);
            if(j%2==0)MoonPane(b,g,screen-Z*.056f,0,.651f);
            else for(int t=-1;t<=1;t+=2){
                b.Bar(ore,screen+P(t*.52f,1.669f,-.088f),screen+P(t*.52f,-1.651f,-.088f),.071f);
                Light(b,g,screen+P(t*.517f,-.529f,-.168f),.629f,true);
            }
        }
        b.Bar(ore,P(0,1.807f,43.614f),P(3.073f,.696f,43.614f),.053f);
        b.Drum(Cream,P(3.073f,.495f,43.537f),.126f,.198f,.228f);
        b.Box(black,P(2.97f,.443f,43.539f),2.371f,.127f,.267f);
        Label(b,P(0,3.685f,43.531f),"一廊两景    月从何来",3.062f);
        for(int j=0;j<4;j++){
            var column=P(-22.091f,2.7f,39.012f+3.647f*j);
            Pillar(b,g,column,3.932f,.183f);
            b.Bar(ore,column+Up*3.934f,column+Up*3.934f+X*5.491f,.093f);
            Light(b,g,column+P(.957f,2.413f),.846f,true);
        }
        Roof(b,P(-19.339f,6.674f,44.216f),6.767f,13.367f,1.486f,0x342747);
        var portal=P(-18.874f,2.7f,46.609f);
        MoonPane(b,g,portal+Up*1.592f,-21,1.183f);
        Action(b,21,portal,"镜门 · 切换年代",2.757f,3.029f,2.39f);
        var old=Bit(11,"昨夜");var past=Glow(old);
        var now=Bit(12,"今朝",true);
        Label(old,portal+Up*3.516f,"昨日 · 返回今朝",2.43f,-42);
        Label(now,portal+Up*3.516f,"今日 · 回到昨日",2.43f,-42);
        Partition(old,P(6,0,47.469f),7.145f,4.202f,90,dye);
        Partition(now,P(-6,0,47.469f),7.145f,4.202f,90,dye);
        for(int i=0;i<3;i++){
            var u=P(5.817f,1.548f,45.079f+2.324f*i);
            old.Box(ore,u,.073f,2.458f,1.884f);
            old.Box(black,u-X*.056f,.071f,2.291f,1.704f);
            now.Box(ore,-X*11.638f+u,.081f,2.913f,1.861f);
            now.Box(black,-X*11.542f+u,.089f,2.731f,1.658f);
            var marker=P((i-1)*3.87f,0,47.42f);
            if(i!=2)Disc(past,0xf7cdab,marker+Up*.033f,.433f,14,false);
            for(int j=0;j<3;j++){
                var candle=P(-1.1f+i*.79f,0,44.64f+j*.277f);
                old.Drum(dye,candle,.122f,.112f,.523f);
                past.Stone(shine,candle+Up*.612f,.074f,.184f,.07f);
            }
        }
        var table=P(3.662f,0,45.84f);
        b.Box(black,table+Up*.874f,3.47f,.196f,1.29f);
        for(int i=-1;i<=1;i+=2) b.Box(black,table+P(1.44f*i,.434f),.131f,.838f,1.116f);
        var cup=table+Up*.974f;
        b.Drum(Cream,cup,.106f,.162f,.283f,9);
        b.Tri(black,cup+P(.06f,.13f,-.164f),cup+P(-.07f,.29f,-.164f),cup+P(.029f,.29f,-.164f));
        Disc(g,0xf6cfc0,cup+Up*.007f,.495f,20,false);
        Action(b,27,table,"向破杯试射");
        var test=Bit(32,"杯口箭光");var target=Glow(test);
        target.Bar(shine,cup+P(0,.11f),cup+P(.32f,.376f,-.87f),.028f);target.Flush();
        var wall=Bit(18,"合拢的书房",true);
        wall.Box(bedrock,P(0,2.819f,50.467f),16.4f,5.68f,.297f);
        wall.Flush();
        var open=Bit(19,"画中庭院");
        for(int s=-1;s<=1;s+=2){
            Tree(open,P(4.76f*s,0,51.676f),7,.38f,true);
            Leaves(open,P(3.563f*s,0,55),2.53f,4.22f,44,true);
            open.Box(black,P(6*s,2.3f,50.423f),4,4.6f,.594f);
        }
        open.Flush();
        for(int i=0;i<3;i++){
            var p=P(4*(i-1),2.114f,49.857f);
            MoonPane(old,past,p,0,1.136f);
            Action(old,22+i,P(4*(i-1),0,49.5f),"给旧窗留箭",3.26f,3.819f,1.179f);
            if(i==1){
                past.Bar(0xffefbc,p-Z*.23f,cup+Up*.273f,.056f);
                past.Stone(Cream,p-Z*.22f,.197f,.197f,.197f);
            }else{
                now.Box(black,p,2.86f,3.64f,.213f);
                for(int k=-2;k<=2;k++)now.Box(dye,p+P(k*.481f,0,-.134f),.441f,3.21f,.105f);
            }
            var shard=Bit(13+i,"第 "+(i+1)+" 窗 · 箭痕");var sun=Glow(shard);
            // When the correct window is marked, the small mirror in
            // the room becomes a second way to switch the entire gallery.
            if(i==1){
                var echo=P(-3.421f,0,44.671f);
                MoonPane(shard,sun,echo+Up*1.297f,180,.779f);
                Action(shard,21,echo,"箭光中切换年代",2.214f,2.572f,1.049f);
                Label(shard,echo+Up*2.718f,"箭中镜 · 切层",2.162f,180);
                Traces(sun,shine,p-Z*1.373f,echo+Up*1.307f);
            }
            var pt=p-Z*1.26f;
            sun.Bar(shine,pt,pt+P(.141f,.311f,-.622f),.035f);
            Inlay(sun,Cream,pt,.417f,.041f,true);
            sun.Flush();
        }
        for(int j=0;j<2;j++){
            var painting=Bit(16+j,j==0?"山水屏":"窗闩",j==0);
            var position=P(3.044f*j,2.014f,49.42f);
            painting.Box(ore,position,2.81f,3.64f,.149f);
            painting.Box(0x372951,position-Z*.096f,2.61f,3.433f,.081f);
            Disc(painting,Cream,position+P(.48f,.854f,-.152f),.53f);
            for(int k=-2;k<=2;k++){
                var a=position+P(.491f*k,-1.568f,-.171f-.015f*k);
                painting.Tri(k%2==0?Blue:Slate,a-X*.319f,a+X*.319f,a+Up*R(.71f,2.289f));
            }
            if(j==1){
                painting.Box(Brass,P(0,1.29f,49.567f),.62f,1.532f,.227f);
                painting.Box(Gold,P(0,1.48f,49.351f),1.492f,.145f,.256f);
            }
            Action(painting,25+j,P(0,0,49.15f),j==0?"移动画轴":"拉开旧窗闩",2.826f,3.744f);
            painting.Flush();
        }
        past.Flush();old.Flush();now.Flush();
        Bit(35,"暗门",true).Block(P(0,2.381f,50.627f),P(12.06f,4.762f,.39f));
        b.Flush();g.Flush();
    }
}
