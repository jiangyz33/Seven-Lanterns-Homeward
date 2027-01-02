using UnityEngine;

public static partial class Places
{
    static void Boat(Batch b,Batch g,Vector3 p,float scale){
        b.Push(p,0,scale);g.Push(p,0,scale);
        // Six chine sections, paired sheer strakes and a full-bellied sail.
        for(int j=0;j<6;j++){
            float x=j*.6667f-2,v=x+.6667f,y=x*x*.058f,h=v*v*.058f;
            float w=.66f-x*x*.154f,t=.66f-v*v*.154f;
            for(int s=-1;s<=1;s+=2){
                var a=P(x,y+.52f,w*s);var z=P(v,h+.52f,t*s);
                b.Quad(Cedar,P(x*.91f,y,w*.47f*s),P(v*.91f,h,t*.47f*s),z,a);
                b.Bar(Brass,a,z,.081f);
                b.Quad(Beam,a,z,P(v,h+.52f),P(x,y+.52f));
            }
        }
        b.Bar(Beam,Up*.13f,Up*2.982f,.118f);
        for(int i=0;i<6;i++){
            float a=1.697f-.176f*i, c=a-.176f;
            var u=P(-.42f,.963f+i*.299f,-.14f-.317f*Mathf.Sin(i*.524f));
            var e=P(-.42f,.963f+(i+1)*.299f,-.14f-.317f*Mathf.Sin((i+1)*.524f));
            b.Quad(i==2?Red:Cream,u,u+X*a,e+X*c,e);
            b.Bar(Beam,u-X*.039f,u+X*(a+.036f),.026f);
        }
        g.Stone(0xffca50,P(-1.458f,.898f,0),.101f,.157f,.102f);
        b.Pop();g.Pop();
    }
    static void LastFerry(){
        var b=new Batch(region,"02 · 六岸倒影");var g=Glow(b);
        b.grain=Grain.Water;b.Box(0x163944,P(0,-2.77f,53),80,.168f,140);b.grain=Grain.Auto;
        Disc(g,0xffbe59,P(0,10,118),10.843f,64);
        for(int k=0;k<260;k++) {
            Vector3 surface=P(R(-29,29),-2.64f,R(-9,118));
            g.Box(Pick(0xc9843e,0x327475,0x36717b),surface,R(.39f,3.38f),.026f,.067f,6);
            if(k%3==0) {
                Vector3 light=P(R(0,1)<.5f?R(-22,-12):R(12,22),R(0,15),R(1,110));
                g.Drum(Gold,light,.23f,.32f,.65f,6);
                b.Drum(Brass,light,.241f,.257f,.062f,6);
            }
        }
        Boat(b,g,P(-6,-2.986f,112),3.94f);
        Boat(b,g,P(14,-2.629f,111),2.44f);
        for(int s=-1;s<=1;s+=2){
            Boat(b,g,P(19*s,-2.878f,33),2.59f);
            Boat(b,g,P(21*s,-2.981f,74),3.619f);
            for(int j=0;j<15;j++){
                var p=P(s*(j<6?7.46f:10.37f),0,j*1.834f-3.23f);
                var mid=p+P(s*.77f,3.719f);
                b.Bar(Cedar,p-Up*1.269f,mid,.429f);
                b.Bar(Beam,mid,P(s*5.38f,6.61f,p.z),.43f);
                b.Bar(Cedar,P(s*5.38f,6.61f,p.z),P(0,7.271f,p.z),.336f);
                if(j%2==1)Light(b,g,P(s*4.81f,4.387f,p.z),1.19f,true);
                if(j<5){
                    b.Box(Beam,p+P(.781f*s,1.491f),.13f,5.081f,1.834f);
                    b.Bar(Beam,P(5.359f*s,6.71f,p.z),P(0,7.412f,p.z),.191f,1.838f);
                }
            }
            for(int j=0;j<7;j++){
                var pole=P(13.793f*s,0,77+j*4.379f);
                Pillar(b,g,pole,5.832f,.281f);
                Light(b,g,pole+Up*5.386f,1.368f);
                if(j>0)RopeCord(b,pole+Up*5.311f,pole+P(0,5.311f,-4.379f),1.217f);
            }
        }
        var names=new[]{"森","风","潮","炉","镜","雷"};
        for(int i=0;i<6;i++){
            int s=i%2==0?-1:1;
            Vector3 ticket=P(6*s,0,4+i/2*4);
            DrumStand(b,g,ticket,.833f,.656f);
            b.Push(ticket,s*48);g.Push(ticket,s*48);
            b.Box(Cream,Up*1.571f,.757f,1.386f,.074f);
            for(int j=0;j<6;j++){
                var h=P(0,1.123f+.184f*j,-.046f);
                b.Box(dye,h,.421f,.034f,.026f);
                if(j==i)Disc(g,0xff8432,h-Z*.03f,.097f,8);
            }
            b.Pop();g.Pop();
            Label(b,ticket+Up*2.58f,names[i]+"岸",1.179f,s*48);
            Action(b,20+i,ticket,"透过旧票 · "+names[i]+"岸",2.079f,2.514f,2.12f);
            var reveal=Bit(10+i,"票孔 · "+names[i]);var gold=Glow(reveal);
            var center=P(s*1.562f,4.98f,ticket.z);
            gold.Bar(shine,ticket+Up*(1.123f+.184f*i),center,.027f);
            Inlay(gold,shine,center,1.095f,.066f,true);
            switch(i){
                case 0: Bell(reveal,gold,center-Up*.617f,.929f);break;
                case 1: Fan(reveal,gold,center,.831f,6);break;
                case 2: gold.Stone(Turquoise,center,.489f,.831f,.521f);break;
                case 3: Cog(reveal,gold,center,.875f);break;
                case 4: MoonPane(reveal,gold,center,0,.688f);break;
                case 5: SparkRod(reveal,gold,center-Up*.721f,1.076f);break;
            }
            gold.Flush();reveal.Flush();
        }
        var fire=Bit(16,"归火灯",true);var amber=Glow(fire);
        var lamp=P(7,0,22);
        Light(fire,amber,lamp,1.439f);
        Label(fire,lamp+Up*2.938f,"归火灯",1.412f);
        Action(fire,26,lamp,"六张票 · 汇聚初火",2.317f,2.961f);
        amber.Flush();fire.Flush();
        b.Flush();g.Flush();

        b=new Batch(region,"03 · 三岸登台");g=Glow(b);
        // The common keel splits into three physically independent paths.
        // Port climbs the rigging, the centre follows a serpentine lock, and
        // starboard goes down into the shadow of the hull just above the tide.
        Deck(b,-10.2f,10.2f,40,40.9f,0,South(-10.2f,10.2f),North(-10.2f,-6.4f),North(-1.9f,1.9f),North(6.4f,10.2f));
        Marker(b,g,P(3.341f,0,39.428f),15,"机关复位",11);
        Flight(b,P(-8.3f,0,40.9f),P(-8.3f,2.6f,46.6f),3.8f);
        Deck(b,-15.41f,-6.4f,46.6f,50.1f,2.6f,South(-10.2f,-6.4f),North(-10.2f,-6.4f));
        Flight(b,P(-8.3f,2.6f,50.1f),P(-8.3f,0,55),3.8f);
        b.Drum(Cedar,P(-11.547f,-2.984f,49.73f),.427f,.264f,14.21f);
        b.Bar(Beam,P(-15.343f,10.534f,49.73f),P(-7.962f,10.534f,49.73f),.218f);
        RopeCord(b,P(-11.547f,10.613f,49.73f),P(-14.957f,3.67f,47),.328f);
        RopeCord(b,P(-11.547f,10.613f,49.73f),P(-6.891f,3.67f,47),.328f);
        for(int k=0;k<7;k++){
            float u=10.339f-.642f*k;
            b.Quad(k==5?dye:Cream,P(-14.607f,u,49.836f),P(-8.454f,u,49.836f),
                P(-8.232f,u-.615f,49.533f),P(-14.816f,u-.615f,49.533f));
            b.Bar(Cedar,P(-14.66f,u,49.837f),P(-8.409f,u,49.837f),.061f);
        }
        Deck(b,-5.3f,1.9f,40.9f,44.2f,0,South(-1.9f,1.9f),North(-5.3f,-2));
        Deck(b,-5.3f,5.3f,44.2f,47.61f,0,South(-5.3f,-2),North(2,5.3f));
        Deck(b,-1.9f,5.3f,47.61f,51,0,South(2,5.3f),North(-1.9f,1.9f));
        Deck(b,-1.9f,1.9f,51,55,0,South(-1.9f,1.9f),North(-1.9f,1.9f));
        Partition(b,P(-.05f,0,44.2f),3.9f,3.23f,0,Blue);
        Partition(b,P(.05f,0,47.61f),3.9f,3.23f,0,0x854b39);
        for(int j=0;j<2;j++){
            var cog=P(0,3.208f,44.2f+j*3.41f);
            Cog(b,g,cog-Z*.35f,1.099f);
            for(int t=-1;t<=1;t+=2){
                var a=cog+P(t*1.164f,0,-.226f);
                b.Bar(ore,a+Up*.88f,a-Up*2.162f,.115f);
                b.Drum(Brass,a-Up*2.284f,.231f,.232f,.743f);
            }
        }
        Flight(b,P(8.3f,0,40.9f),P(8.3f,-1.85f,45.426f),3.8f);
        Deck(b,6.4f,14.983f,45.426f,50.1f,-1.85f,South(6.4f,10.2f),North(6.4f,10.2f));
        Flight(b,P(8.3f,-1.85f,50.1f),P(8.3f,0,55),3.8f);
        b.Box(Beam,P(10.917f,2.713f,47.882f),9.229f,.446f,5.668f);
        for(int j=0;j<4;j++){
            var u=P(6.439f,-1.87f,45.523f+j*1.487f);
            b.Bar(Cedar,u,u+Up*4.466f,.219f);
            b.Bar(Cedar,u+Up*4.178f,u+P(8.46f,4.178f),.254f);
            b.Bar(Cedar,u+P(8.46f,4.31f),u+P(8.46f,0),.224f);
            if(j%2==0)Light(b,g,u+P(6.238f,2.128f),.942f,true);
        }
        Partition(b,P(10.519f,-1.85f,49.081f),2.017f,3.159f,90,0x3a2643);
        MoonPane(b,g,P(10.281f,-.104f,49.083f),90,.591f);
        var points=new[]{
            P(-8.3f,0,39.31f),P(-10.498f,2.6f,47.311f),P(-7.367f,2.6f,49.164f),
            P(.452f,0,42.71f),P(-3.793f,0,46.061f),P(3.666f,0,49.317f),
            P(8.3f,0,39.272f),P(12.832f,-1.85f,47.627f),P(7.547f,-1.85f,49.135f)
        };
        var clues=new[]{"驻风环","断外索","召回展帆","冻结锁舌","放水","敲碎铸壳","影箭留痕","切断接地","接通桥锁"};
        int[] lanes={0xe9ad4b,0x79efeb,0xdd97ff};
        for(int j=0;j<3;j++){
            float x=(j-1)*8.3f;
            int color=lanes[j];
            var title=j==0?"根与风":j==1?"潮与炉":"镜与雷";
            TailGate(b,g,P(x,0,40.74f),3.8f,title);
            for(int k=0;k<3;k++){
                int step=j*3+k;
                var a=points[step];
                DrumStand(b,g,a,.713f,.477f);
                if(j==0)Fan(b,g,a+Up*1.261f,.49f,k+3);
                if(j==1){
                    if(k==2)Cog(b,g,a+Up*1.241f,.439f);
                    else Pulley(b,g,a+Up*1.241f,.387f);
                }
                if(j==2){
                    if(k==0)MoonPane(b,g,a+Up*1.247f,0,.353f);
                    else SparkRod(b,g,a+Up*.711f,.727f);
                }
                Label(b,a+Up*2.128f,clues[step],1.647f);
                Action(b,step==8?36:27+step,a,clues[step],1.828f,2.306f,1.469f);
                var cleared=Bit(17+step,clues[step]);var signal=Glow(cleared);
                Inlay(signal,color,a+Up*.064f,1.062f,.119f);
                if(j==1&&k==0){
                    Traces(signal,color,a+Up*.061f,P(-3.8f,.061f,42.71f));
                    Traces(signal,color,P(-3.8f,.061f,42.71f),points[4]+Up*.061f);
                }else if(j==1&&k==1){
                    Traces(signal,color,a+Up*.061f,P(3.666f,.061f,46.061f));
                    Traces(signal,color,P(3.666f,.061f,46.061f),points[5]+Up*.061f);
                }else{
                    var via=j==0?P(x,2.6f,46.6f):P(x,-1.85f,45.426f);
                    if(k==0){
                        Traces(signal,color,a+Up*.09f,P(x,.09f,40.9f));
                        Traces(signal,color,P(x,.09f,40.9f),via+Up*.09f);
                        Traces(signal,color,via+Up*.09f,points[step+1]+Up*.09f);
                    }else if(k==1)Traces(signal,color,a+Up*.073f,points[step+1]+Up*.073f);
                }
                signal.Stone(color,a+Up*2.692f,.159f,.256f,.169f);
                signal.Flush();
            }
            var closed=Bit(29+j,title+" · 悬桥",true);
            var open=Bit(26+j,title+" · 通行");var clear=Glow(open);
            var threshold=P(x,j==0?2.6f:j==2?-1.85f:0,j==1?51:50.1f);
            var shore=P(x,0,55);
            closed.Block(threshold+Up*2.01f,P(3.92f,4.02f,.437f));
            for(int i=0;i<9;i++){
                closed.Box(j==0?Cream:j==1?Brass:Slate,threshold+Up*(.217f+i*.439f),3.736f,.421f,.21f);
                var a=Vector3.Lerp(threshold,shore,(i+.5f)/9f)+Up*.077f;
                open.Bar(j==0?Cream:j==1?Brass:Slate,a-X*1.799f,a+X*1.799f,.089f);
            }
            for(int t=-1;t<=1;t+=2){
                closed.Box(dye,threshold+P(t*1.176f,1.958f,-.134f),.296f,3.916f,.144f);
                var trim=P(t*1.34f,.096f);
                clear.Bar(color,threshold+trim,shore+trim,.09f);
            }
            closed.Flush();open.Flush();clear.Flush();
        }
        for(int i=-1;i<=1;i+=2){
            Rail(b,P(1.9f*i,0,55),P(6.4f*i,0,55),true,Beam);
            Rail(b,P(10.2f*i,0,55),P(10.9f*i,0,55),true,Beam);
        }
        Bit(35,"初火锻台入口",true).Block(P(0,2,55),P(22,4,.255f));
        b.Flush();g.Flush();
    }
}
