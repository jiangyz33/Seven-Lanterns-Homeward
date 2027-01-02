using UnityEngine;
public static partial class Places {
    static int chap,isle,shine,dye,ore,black,bedrock;
    static Transform region;
    static readonly string[] arrival={"峡口旗林","潮痕外墙","废料坡","迎宾厅","云井","长屋舱底"},
        district={"风蚀石峡","沉潮回廊","赤炉铸城","镜月行馆","雷冠高塔","归灯圣所"},
        patrons={"放下吊网","水阀","开冷却槽","照破倒影","引雷柱","投影火"},
        returnNames={"七管风琴","浮仓鱼群","失落炮艇","镜中人","星盘缺口","同行者"},
        daybooks={"旗背","水尺","车轴","空椅","漏电","最后的票"},
        seals={"照影弓","照影弓","雷索枪","归火灯","归火灯","三岸登台"},
        arena={"石鹫巢台","潮钟大厅","巨匠平台","宴会厅","塔冠","黎明渡口"},
        combatNames={"风闸","水槽","冷却阀","照影镜","避雷柱","船灯"},
        relics={"风灯","潮灯","炉灯","镜灯","雷灯","归灯"};
    public static void GreatJourney(Quest q){
        quest=q;
        q.chimeFaces=new Transform[5];q.chimePrizes=new Transform[2];q.chimeLights=new GameObject[8];
        for(chap=2;chap<=7;chap++){
            isle=chap-2; seed=new System.Random(712+isle);
            region=q.v.roots[isle];region.position=P(180*(chap-1));
            shine=new[]{0xffef87,0x6efffe,0xff8925,0xffaae9,0x99eaff,0xffdf79}[isle];
            dye=new[]{0xbf3b29,0x167583,0xaa3421,0x813464,0x484ab1,0xad3320}[isle];
            ore=new[]{Gold,0x97dcca,Brass,0xe6bd91,0xaabcf8,Gold}[isle];
            black=new[]{Beam,0x153753,0x32293a,0x3b2347,0x343e6a,Beam}[isle];
            bedrock=new[]{0xb37450,0x477580,0x50414a,0x60415e,0x606f9c,0x945336}[isle];
            PlaceApproach(); LastSteps();
            switch(chap){
                case 2:Quarry();break;
                case 3:PumpHall();break;
                case 4:Furnace();break;
                case 5:Manor();break;
                case 6:Crown();break;
                case 7:LastFerry();BuildEclipse();break;
            }
            ReturnTide();
            BuriedShore();
            if(chap==2||chap==3)ReedChimes();
        }
        quest=null;
    }
    static int ID(int n)=>chap*100+n;
    static Batch Bit(int n,string title,bool on=false){
        var b=new Batch(region,n.ToString("00")+" · "+title);
        quest.v.parts[isle*36+n]=b.root.gameObject;b.root.gameObject.SetActive(on);return b;
    }
    static void Inlay(Batch b,int c,Vector3 p,float r,float w,bool vertical=false,int count=32,float begin=0,float span=360){
        var d=vertical?Quaternion.Euler(0,0,begin)*X:Turn(begin);
        for(int j=1;j<=count;j++){
            float angle=begin+j*span/count;
            var e=vertical?Quaternion.Euler(0,0,angle)*X:Turn(angle);
            b.Quad(c,p+d*r,p+e*r,p+e*(r-w),p+d*(r-w));d=e;
        }
    }
    static void Disc(Batch b,int c,Vector3 p,float r,int count=24,bool vertical=true)=>Inlay(b,c,p,r,r,vertical,count);
    static void Action(Batch b,int n,Vector3 p,string text,float w=1.71f,float h=1.97f,float depth=1.4f,float yaw=0)=>
        Tag(b,ID(n),p+Up*(h*.5f+.093f),P(w,h,depth),text,yaw);
    // Only architectural titles are permanent. The controls themselves
    // get reusable proximity marks from their actual hit volumes.
    static void Label(Batch b,Vector3 p,string t,float w=1.41f,float yaw=0){
        string mark="";
        switch(t){
            case "注二":mark="+2";break;
            case "退一":mark="-1";break;
            case "3 尺":mark="3";break;
            case "5 尺":mark="5";break;
            case "北":mark="N";break;
            case "锻台定型后通行":mark="锻印";break;
            case "一引二　　二引一三　　三引二四　　四引三":mark="连火";break;
            case "去时  短  长  中    ·    归时倒吹":mark="1 · 3 · 2";break;
            case "大罐留四尺    ·    水过铜线即开闸":mark="4";break;
            case "金线为镜　找出右侧两席少掉的烛火":mark="镜面";break;
        }
        if(mark!="")Forge.TraceAt(b.root,b.root.TransformPoint(b.At(p)),chap,mark);
    }
    static void ArchTitle(Batch b,Vector3 p,string t,float w=1.41f,float yaw=0){
        float letters=Mathf.Max(1,t.Length);
        float textWidth=Mathf.Min(w,.513f*letters);
        float boardHeight=.156f+textWidth/letters*1.182f;
        b.Box(black,p,w+.19f,boardHeight,.104f,yaw);
        for(int i=-1;i<=1;i+=2)b.Box(ore,p+Up*(boardHeight*.5f)*i,w+.24f,.026f,.124f,yaw);
        Name(b,p-Quaternion.Euler(0,yaw,0)*Z*.083f,t,textWidth,yaw);
    }
    static void Marker(Batch b,Batch g,Vector3 p,int id,string text,float yaw=0){
        Light(b,g,p,.958f);
        Label(b,p+Up*2.154f,text,1.77f,yaw);
        Action(b,id,p,text);
    }
    static void SealMark(Batch b,Batch g,Vector3 p,float r,bool vertical=false){
        Inlay(g,shine,p,r,r*.039f,vertical);Inlay(b,ore,p,r*.86f,r*.023f,vertical,6);
        Inlay(g,Cream,p,r*.655f,r*.042f,vertical,3);
    }
    static void DrumStand(Batch b,Batch g,Vector3 p,float h=.91f,float size=.58f){
        b.Drum(black,p,size,size*.74f,h);
        b.Drum(ore,p+Up*h*.81f,size*.81f,size*.971f,h*.17f);
        g.Drum(shine,p+Up*h*.98f,size*.966f,size*.816f,h*.043f);
    }
    // Enamel band, turned grips, stepped brass hub and hammered rivets.
    // The great pump gets a visible tooth train and a hand-painted index arm.
    static void Pulley(Batch b,Batch g,Vector3 p,float r,float yaw=0,int n=6,bool pump=false)
    {
        b.Push(p,yaw,r);g.Push(p,yaw,r);
        int finish=chap==3?0x0b434c:0x3c302c;
        int bronze=chap==3?0xba7633:0x9a682d;
        b.Ring(finish,P(),.976f,.114f,24,true);
        b.Ring(bronze,-Z*.067f,1.028f,.047f,24,true);
        b.Ring(0xf3ce77,-Z*.096f,.942f,.026f,24,true);
        b.Ring(ore,Z*.078f,.968f,.035f,24,true);
        b.Pipe(bronze,Z*.146f,-Z*.182f,.317f,.303f,16);
        b.Pipe(finish,-Z*.191f,-Z*.241f,.276f,.234f,12);
        b.Ring(0xffda82,-Z*.249f,.179f,.031f,12,true);
        g.Stone(shine,-Z*.258f,.123f,.123f,.066f);
        for(int i=0;i<n;i++)
        {
            float t=i*360f/n;
            Vector3 dir=Quaternion.Euler(0,0,t)*X;
            b.Bar(finish,dir*.247f,dir*1.082f,.12f,.098f);
            b.Pipe(bronze,dir*.291f,dir*.451f,.104f,.068f,6);
            b.Pipe(bronze,dir*.801f,dir*.951f,.072f,.108f,6);
            b.Pipe(0xd49240,dir*1.005f,dir*1.141f,.082f,.093f);
            b.Pipe(0x60301a,dir*1.14f,dir*1.283f,.083f,.072f);
            b.Pipe(0xe3ba6a,dir*1.28f,dir*1.334f,.093f,.074f);
            b.Stone(0xfce3a6,dir*.987f-Z*.125f,.053f,.053f,.038f);
            if(!pump)continue;
            b.Bar(0xda994d,dir*.442f-Z*.054f,dir*.832f-Z*.054f,.028f);
            var cross=Vector3.Cross(dir,Z);
            for(int side=-1;side<=1;side+=2)
            {
                var foot=dir*.884f;
                b.Pipe(bronze,dir*.521f,foot+side*cross*.262f,.031f,.022f,5);
            }
            for(int j=0;j<4;j++)
            {
                var d=Quaternion.Euler(0,0,15*j+7.5f)*dir;
                b.Bar(0xb87535,d*.947f+Z*.158f,d*1.147f+Z*.158f,.132f,.121f);
                b.Stone(0xe8b45b,d*.955f-Z*.132f,.025f,.025f,.016f);
            }
        }
        if(pump)
        {
            b.Ring(finish,Z*.147f,1.006f,.096f,32,true);
            b.Pipe(0xb07835,-Z*.304f-Up*.12f,-Z*.304f+Up*.586f,.074f,.036f);
            b.Tri(0xffdf87,-Z*.325f+Up*.772f,-Z*.325f+P(.107f,.52f,0),-Z*.325f+P(-.107f,.52f,0),true);
            g.Stone(shine,-Z*.394f+Up*.228f,.049f,.091f,.049f);
        }
        b.Pop();g.Pop();
    }

    static void Pillar(Batch b,Batch g,Vector3 p,float h,float r,bool emissive=true){
        b.Drum(black,p,r,r*.93f,h,8);
        for(int j=0;j<2;j++){
            var u=p+Up*h*(j==0?.08f:.913f);
            b.Drum(ore,u,r*1.23f,r*1.25f,.12f);
            if(emissive)g.Drum(shine,u+Up*.152f,r*1.08f,r*1.08f,.044f);
        }
    }
    static void Pennant(Batch b,Vector3 p,float h,int c,float yaw,bool longFlag=false){
        b.Push(p,yaw,h);
        b.Drum(black,P(),.017f,.012f,1,6);
        b.Bar(ore,Up,Up+X*.316f,.019f);
        for(int j=0;j<6;j++){
            var a=P(.024f,1-j*.082f,Mathf.Sin(j*1.22f)*.031f);
            var e=P(.024f,1-(j+1)*.082f,Mathf.Sin((j+1)*1.22f)*.031f);
            b.Quad(j==4?Cream:c,a,a+X*.255f,e+X*.255f,e);
        }
        b.Pop();
    }
    static void Archway(Batch b,Batch g,Vector3 p,float w,float h,string title){
        for(int s=-1;s<=1;s+=2){
            var a=p+X*s*w*.5f;
            Pillar(b,g,a,h,.34f);
            b.Bar(ore,a+Up*(h-1.4f),a-X*s*1.27f+Up*h,.201f);
            Light(b,g,a-X*s*.804f+Up*(h-1.39f),.892f,true);
        }
        b.Box(black,p+Up*h,w+2,.416f,.812f);
        b.Box(ore,p+Up*(h+.222f),w+2.22f,.086f,.983f);
        if(chap==5||chap==7)Roof(b,p+Up*(h+.254f),w+3,2.86f,1.18f);
        bool entrance=p.z<10;
        float drop=entrance?(chap==7?1.319f:1.047f):.586f;
        if(entrance)for(int t=-1;t<=1;t+=2){
            b.Bar(ore,p+P(t*1.058f,h,-.43f),p+P(t*1.058f,h-drop,-.62f),.065f);
        }
        ArchTitle(b,p+P(0,h-drop,-.62f),title,2.566f);
    }
    static void Lock(Transform tr,int index,int id,float z,float width,string text){
        var a=Bit(index,text,true);var g=Glow(a);
        var pos=P(0,2.08f,z);
        a.Box(black,pos,width,4.16f,.32f,0,true);
        for(int k=-5;k<=5;k++)a.Box(dye,pos+P(width*k/11,0,-.187f),width*.086f,3.778f,.081f);
        SealMark(a,g,pos-Z*.264f,1.362f,true);
        Label(a,pos-Z*.341f,text,2.471f);
        if(id>0)Action(a,id,Z*z,text,width,3.87f,1.419f);
        a.Flush();g.Flush();
    }
    static bool WestRoute()=>chap==2||chap==3||chap==5||chap==6;
    static void EndRail(Batch b,float a,float z,float end){
        if(end<-10 && WestRoute() && (z==24.85f||z==28)){
            Rail(b,P(a,0,z),P(-6,0,z),true,black);
            Rail(b,P(-9.8f,0,z),P(end,0,z),true,black);
        }else Rail(b,P(a,0,z),P(end,0,z),true,black);
    }
    static Grain Paving(bool wood)
    {
        if(chap==7)return Grain.Deck;
        if(wood)return chap==4?Grain.Steel:Grain.Deck;
        switch(chap)
        {
            case 2:return Grain.Sandstone;
            case 3:return Grain.Wall;
            case 4:return Grain.Basalt;
            case 5:return Grain.Marble;
            case 6:return Grain.Steel;
            default:return Grain.Path;
        }
    }
    static void Runway(Batch b,float start,float end,float w,float left,float right,bool wood=false,float x=0){
        float d=end-start;
        var p=P(x,-.253f,(start+end)*.5f);
        b.Box(black,p,2*w,.452f,d); b.Block(p,P(2*w,.506f,d));
        b.grain=Paving(wood);
        int n=Mathf.CeilToInt(d/(wood?.51f:1.707f)),m=Mathf.CeilToInt(2*w/(wood?4.5f:2.1f));
        for(int j=0;j<n;j++)for(int k=0;k<m;k++)
            b.Box(bedrock+seed.Next(0,13)*0x010101,P(x-w+(k+.5f)*w*2/m,-.041f,start+(j+.5f)*d/n),w*2/m-.019f,.08f,d/n-.016f);
        b.grain=Grain.Auto;
        for(int s=-1;s<=1;s+=2){
            Rail(b,P(x+s*w,0,start),P(x+s*w,0,end),true,black);
            if(left<w)EndRail(b,x+s*left,start,x+s*w);
            if(right<w)EndRail(b,x+s*right,end,x+s*w);
            b.Box(ore,P(x+s*(w-.454f),.009f,p.z),.09f,.014f,d);
        }
    }

    static void PlaceApproach(){
        var b=new Batch(region,"01 · "+arrival[isle]);var g=Glow(b);
        float neck=chap==2?2.6f:chap==3?5.1f:chap==4?3.6f:chap==5?4.2f:chap==6?2.7f:4.8f;
        Runway(b,-4,7,7.8f,0,6.7f,chap==2||chap==7);
        Runway(b,7,20,10.49f,6.7f,9.87f,chap==7);
        Runway(b,20,24.85f,12,9.87f,neck,chap==2||chap==4||chap==7);
        Runway(b,24.85f,28,neck,neck,neck,chap==2||chap==7);
        Runway(b,28,40,10.7f,neck,10.2f);
        if(chap!=7)Archway(b,g,Z*6.84f,11.26f,5.44f,district[isle]);
        else Archway(b,g,Z*6.78f,9.37f,5.869f,district[isle]);
        Marker(b,g,P(4,0,2),1,"返回驿站",24);
        Bird(b,g,P(-3,0,3),-17,ID(13));
        Bird(b,g,P(5.6f,0,40),31,ID(13));
        EntryWork(b,g);
        // A return lamp and its counterpart appear only after the main puzzle.
        var way=Bit(9,"直达锻台");var wg=Glow(way);
        Marker(way,wg,P(-4.5f,0,0),16,"去往锻台",-66);
        Marker(way,wg,P(-3.7f,0,58),14,"返回入口",-26);
        wg.Flush();way.Flush();
        for(int s=-1;s<=1;s+=2){
            b.Box(ore,P(s*1.81f,.019f,26.45f),.16f,.019f,3.18f);
            if(chap!=7)Pennant(b,P(s*8.16f,0,9.1f),4.4f,dye,s>0?14:165);
            if(chap==5||chap==7)Light(b,g,P(s*5.63f,0,25.58f),1.09f);
        }
        Inlay(b,ore,Z*35+Up*.014f,5.03f,.078f,false,52);
        Inlay(b,dye,Z*35+Up*.013f,5.19f,.097f,false,52);
        Inlay(b,ore,Z*14+Up*.021f,4.44f,.059f,false,44);
        for(int j=0;j<18;j++){
            Vector3 p=P(0,.032f,35)+Turn(j*20)*5.079f;
            b.Box(ore,p,.247f,.022f,.247f,j*20+45);
        }
        Expedition(b,g);
        var device=P(-6.8f,0,35);
        DrumStand(b,g,device);
        switch(chap){
            case 2: Fan(b,g,device+Up*1.52f,.674f,4);break;
            case 3: case 4: Pulley(b,g,device+Up*1.343f,.431f,-18);break;
            case 5: b.Box(dye,device+Up*1.392f,.784f,1.16f,.134f);
                g.Bar(Cream,device+P(-.32f,1.069f,-.09f),device+P(.31f,1.683f,-.09f),.049f);break;
            case 6: SparkRod(b,g,device+Up*.882f,.734f);break;
            case 7: Disc(b,ore,device+Up*1.43f,.532f);Disc(g,Cream,device+P(0,1.43f,-.04f),.451f);break;
        }
        Label(b,device+Up*2.382f,patrons[isle],1.92f,-24);
        Action(b,4,device,patrons[isle]);
        var used=Bit(3,"反制 · "+patrons[isle]);var ug=Glow(used);
        SealMark(used,ug,device+Up*.033f,1.082f);
        for(int i=0;i<8;i++){
            var d=device+X*(.8f+i*.741f)+Up*.039f;
            ug.Box(shine,d,.411f,.019f,.083f);
        }
        switch(chap){
            case 2:
                for(int i=0;i<8;i++){
                    var a=P(-1.34f+i*.38f,3.08f,33.63f);
                    used.Bar(Rope,a,a+Z*2.74f,.038f);
                    a=P(-1.34f,3.08f,33.63f+i*.38f);
                    used.Bar(Rope,a,a+X*2.74f,.038f);
                }
                for(int i=0;i<4;i++)used.Bar(Rope,Z*35+Turn(45+90*i)*1.94f+Up*3.08f,P(0,6.81f,35),.054f);
                break;
            case 3: case 4:
                Inlay(ug,Turquoise,P(0,.028f,35),2.62f,.163f);
                for(int i=0;i<20;i++) {
                    Vector3 p=P(0,.048f,35)+Turn(i*18)*2.373f;
                    ug.Stone(Turquoise,p,.076f,.149f,.066f);
                }
                break;
            case 5: case 6: case 7:
                for(int i=-1;i<=1;i+=2) {
                    Vector3 exit=P(8.16f*i,4.38f,38);
                    ug.Bar(shine,exit,P(0,.096f,35),.035f);
                    ug.Stone(Cream,exit,.275f,.661f,.329f);
                }break;
        }
        ug.Flush();used.Flush();
        g.Flush();b.Flush();
    }
    static void Expedition(Batch b,Batch g){
        Vector3 diary=P(-8,0,19),hidden=P(8,0,31);
        DrumStand(b,g,diary,.697f,.648f);
        if(chap==2) Pennant(b,diary+P(-1.52f,0,.23f),3.6f,dye,-20,true);
        if(chap==5){ Chair(b,diary+P(.31f,0,.832f)); }
        if(chap==6){
            for(int j=0;j<6;j++)g.Box(shine,diary+P(-.23f,.73f,(-.16f+j*.069f)),.14f+j*.056f,.02f,.019f);
        }
        b.Box(Cream,diary+Up*.773f,.791f,.036f,.482f);
        for(int j=0;j<7;j++)b.Box(black,diary+P(-.257f+.085f*j,.799f,0),.021f,.014f,.31f-.022f*j);
        for(int s=-1;s<=1;s+=2)b.Bar(ore,diary+P(.41f*s,.766f,-.263f),diary+P(.41f*s,.766f,.263f),.065f);
        g.Stone(Cream,diary+Up*1.113f,.091f,.171f,.09f);
        Action(b,2,diary,"船工记录 · "+daybooks[isle]);
        // Side alcoves are approached from the front. Behind each locked
        // specimen is a view of the machinery that unlocks it on a later trip.
        for(int s=-1;s<=1;s+=2){
            Pillar(b,g,hidden+P(1.37f*s,0,.81f),3.42f,.146f,false);
            b.Box(black,diary+P(1.34f*s,.716f,.14f),.183f,1.44f,1.53f);
        }
        b.Box(black,hidden+P(0,3.38f,.81f),3.298f,.29f,.682f);
        Label(b,hidden+P(0,2.975f,.56f),returnNames[isle],1.66f);
        DrumStand(b,g,hidden,.926f,.728f);
        b.Ring(ore,hidden+Up*1.531f,.541f,.059f,14,true);
        g.Stone(Cream,hidden+Up*1.531f,.082f,.153f,.088f);
        Action(b,3,hidden,returnNames[isle]+" · "+seals[isle]);
        var a=Bit(4,"珍藏 · "+returnNames[isle]);var light=Glow(a);
        SealMark(a,light,hidden+Up*.032f,.997f);
        var p=hidden+P(0,1.117f,-.269f);
        switch(chap){
            case 2:
                for(int i=-3;i<=3;i++){
                    float h=.51f+(i+3)*.153f;
                    a.Drum(Brass,p+X*i*.156f,.069f,.069f,h,7);
                    light.Stone(Turquoise,p+X*i*.156f+Up*h,.054f,.067f,.052f);
                }break;
            case 3:
                Disc(light,0x167d96,p+Up*.438f,.56f);
                for(int i=-2;i<=2;i++){
                    Vector3 fish=p+P(i*.136f,.396f+Mathf.Sin(i*3.75f)*.244f,-.06f);
                    a.Stone(Cream,fish,.127f,.067f,.046f);
                    a.Tri(Gold,fish-X*.082f,fish+P(-.154f,.073f),fish+P(-.154f,-.074f));
                }break;
            case 4: Boat(a,light,p,.5f);break;
            case 5: case 7:
                for(int s=-1;s<=1;s+=2) {
                    a.Drum(black,p+X*s*.211f,.237f,.1f,.539f+s*.065f);
                    light.Stone(Cream,p+P(s*.211f,.66f+s*.065f,0),.126f,.154f,.123f);
                    a.Bar(black,p+P(s*.209f,.46f),p+Up*.32f,.066f);
                }break;
            case 6:
                for(int i=0;i<8;i++){
                    Vector3 pt=p+P(Mathf.Cos(i*2.43f)*.471f,.314f+.091f*i,-.035f);
                    light.Stone(shine,pt,.05f,.061f,.051f);
                    if(i!=0)light.Bar(shine,pt,p+P(Mathf.Cos((i-1)*2.43f)*.471f,.223f+.091f*i,-.035f),.014f);
                }break;
        }
        light.Flush();a.Flush();
    }
    static void LastSteps(){
        var b=new Batch(region,"05 · 锻台与静室");var g=Glow(b);
        if(chap!=7&&chap!=3)Runway(b,51,55,3.1f,3.1f,3.1f,chap==2);
        Runway(b,55,63,chap==7?11.7f:7.6f,chap==7?10.9f:3.1f,3.3f);
        Runway(b,63,76,8.33f,3.3f,3.3f);
        Runway(b,76,105,14.55f,3.3f,0);
        Archway(b,g,Z*63,6.94f,5.83f,"定 型 门");
        Archway(b,g,Z*76,6.94f,6.2f,arena[isle]);
        Lock(region,0,0,63,6.83f,"锻台定型后通行");
        Lock(region,1,7,76,6.83f,"触门应战");
        Anvil(b,g,P(3.5f,0,58.8f),ID(5),21);
        Label(b,P(3.5f,2.113f,58.8f),"锻 台",1.121f,21);
        var spring=P(-3.5f,0,69);
        DrumStand(b,g,spring,.954f,.866f);
        Disc(g,Turquoise,spring+Up*.987f,.656f,26,false);
        for(int j=0;j<19;j++)g.Stone(Cream,spring+Turn(j*137)*R(.09f,.64f)+Up*R(1.038f,1.736f),.021f,.043f,.021f);
        Label(b,spring+Up*2.087f,"圣所 · 休息",1.912f,-22);
        Action(b,6,spring,"休息并补满药瓶");
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<4;j++){
                Vector3 l=P(7.933f*s,0,64.64f+3.119f*j);
                Pillar(b,g,l,5.49f,.412f);
                if(j%2==0)Light(b,g,l-X*.63f*s,1.217f);
            }
            b.Box(black,P(7.933f*s,5.37f,69.5f),1.29f,.681f,12.33f);
        }
        var center=Z*90;
        Inlay(b,ore,center+Up*.018f,11.97f,.128f,false,72);
        Inlay(g,shine,center+Up*.022f,11.57f,.026f,false,72);
        Inlay(b,dye,center+Up*.017f,8.73f,.111f,false,64);
        Inlay(b,ore,center+Up*.015f,3.32f,.071f,false,48);
        for(int i=0;i<36;i++){
            var dir=Turn(i*10);
            var p=center+dir*10.717f+Up*.033f;
            b.Box(ore,p,i%3==0?1.213f:.432f,.016f,.099f,i*10);
            if(i%3==0) {
                g.Stone(shine,p+dir*.819f,.11f,.018f,.118f);
                b.Box(ore,center+dir*3.32f+Up*.032f,.31f,.012f,.31f,45+i*10);
            }
        }
        for(int i=0;i<3;i++){
            Vector3 p=i==0?P(-7,0,89):i==1?P(7,0,89):P(0,0,97);
            DrumStand(b,g,p,.722f,.696f);
            switch(chap){
                case 2:Fan(b,g,p+Up*1.519f,.63f,5);break;
                case 3:
                    b.Drum(Blue,p+Up*.762f,.464f,.338f,.385f,8);
                    g.Stone(Turquoise,p+Up*1.21f,.13f,.39f,.178f);
                    break;
                case 4:Pulley(b,g,p+Up*1.338f,.429f,0);break;
                case 5:Disc(b,Blue,p+Up*1.52f,.691f);b.Ring(ore,p+Up*1.52f,.65f,.052f,14,true);break;
                case 6:SparkRod(b,g,p+Up*.741f,.813f);break;
                case 7:Light(b,g,p+Up*.773f,.904f,false,false);break;
            }
            Action(b,10+i,p,combatNames[isle]+" · "+(i+1),2.21f,2.64f,2.04f);
            var on=Bit(5+i,"点亮 · "+combatNames[isle]+(i+1));var lit=Glow(on);
            Inlay(lit,shine,p+Up*.051f,1.198f,.123f);
            Inlay(lit,shine,p+Up*1.438f,1.053f,.079f,true);
            lit.Stone(Cream,p+Up*2.651f,.173f,.353f,.173f);
            for(int j=0;j<6;j++) lit.Stone(shine,p+Turn(j*60)*.916f+Up*(.152f+j*.334f),.041f,.172f,.041f);
            lit.Flush();on.Flush();
        }
        var lamp=Z*102;
        b.Drum(ore,lamp,.99f,.802f,.214f,10);
        Light(b,g,lamp+Up*.218f,1.68f,false,false);
        Label(b,lamp+Up*3.476f,relics[isle],1.37f);
        Action(b,8,lamp,"点亮"+relics[isle],2.54f,3.013f,1.79f);
        Marker(b,g,P(4,0,102),9,"回到驿站",21);
        var end=Bit(2,"恢复 · "+relics[isle]);var flames=Glow(end);
        flames.Drum(shine,lamp+Up*1.693f,.415f,.416f,.803f);
        SealMark(end,flames,lamp+Up*2.014f,1.48f,true);
        for(int i=0;i<36;i++){
            Vector3 p=lamp+Turn(i*137)*R(.2f,1.93f)+Up*R(.21f,4.83f);
            flames.Stone(i%2==0?shine:Cream,p,.047f,.094f,.047f);
        }
        flames.Flush();end.Flush();
        b.Flush();g.Flush();
    }
}
