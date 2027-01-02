using UnityEngine;

// A portable stage. Only the deck and gunwales collide. Set dressing on
// the horizon never blocks a lance or interferes with a controller ray.
public static partial class Places
{
    const int Midnight=0x122037,SeaGlass=0x63ECE3,Amber=0xFFBF59,DayStar=0xFFF0B1;
    public static void Night(Quest q)
    {
        seed=new System.Random(17047);
        var w=q.watch;
        var v=w.view;
        NightPier(q);
        for(int c=1;c<=7;c++)if(c!=6)HuntBell(q,c);
        v.arena.SetActive(true);
        for(int i=0;i<3;i++)
        {
            var r=Root(v.arena.transform,new[]{"绯叶渡","鲸落湾","千灯台"}[i]);
            v.shores[i]=r.gameObject;
            v.boats[i]=Root(r,"游光");
            Gunwale(r,i);
            if(i==0)RedCrossing(r,v.boats[i]);
            if(i==1)Cetacean(r,v.boats[i]);
            if(i==2)LastPagoda(r,v.boats[i]);
            r.gameObject.SetActive(false);
        }
        var deck=new Batch(v.arena.transform,"舟墙 · 边界");
        deck.Block(P(0,-.28f),P(23.3f,.56f,23.3f));
        for(int i=0;i<32;i++){
            deck.Push(P(),i*11.25f);deck.Block(P(0,1.45f,11.22f),P(2.42f,3.4f,.28f));deck.Pop();
        }
    }
    static void LightHull(Batch b,Batch g,int color)
    {
        // Model junks anchored to the pages of the logbook.
        b.Drum(Beam,P(0,-.08f,0),.22f,.39f,.07f,8);
        b.Box(0x632A31,P(0,-.014f,0),.79f,.12f,.26f);
        b.Box(0x9F3E29,P(0,.062f,0),.91f,.067f,.32f);
        b.Box(Gold,P(0,.09f,0),.94f,.025f,.325f);
        for(int side=-1;side<=1;side+=2){
            float t=side;
            b.Bar(Red,P(t*.36f,0),P(t*.57f,.15f),.125f,.23f);
            g.Bar(Amber,P(t*.44f,.091f,-.14f),P(t*.64f,.235f,-.14f),.022f);
            for(int j=0;j<3;j++)
            {
                var p=P(t*(.112f+j*.101f),.03f,-.17f);
                g.Pipe(DayStar,p,p-Z*.012f,.023f,.023f,8);
            }
        }
        for(int j=0;j<2;j++)
        {
            float h=j==0?.4f:.59f,x=j==0?-.235f:.135f;
            b.Drum(Brass,P(x,.09f),.019f,.013f,h);
            for(int k=0;k<4;k++)
            {
                float y=h*.194f*k,top=y+h*.19f;
                Vector3 a=P(x+.016f,.14f+y,-.036f),c=P(x-.09f-h*.38f*(1-.07f*k),.14f+y,-.03f);
                g.Quad(k==3?DayStar:k%2==1?color:0x43B1AB,a,c,c+P(.018f,top-y),a+Up*(top-y));
            }
            var u=P(x,.073f+h);
            g.Tri(0xFF8855,u,u+P(.211f,.05f),u-Up*.066f);
        }
    }
    static void NightPier(Quest q)
    {
        var chart=Root(q.camp,"夜航台 · 星帆",P(-1.37f,.02f,2.49f),-19);
        var b=new Batch(chart);var g=Glow(b);
        b.Drum(Soot,P(),.58f,.46f,.104f,8);
        b.Drum(Brass,P(0,.104f),.46f,.414f,.07f,8);
        b.Drum(Midnight,P(0,.174f),.409f,.37f,.42f,8);
        for(int i=0;i<8;i++){
            b.Push(P(),45*i);b.Box(Gold,P(0,.34f,-.355f),.025f,.4f,.034f);b.Pop();
        }
        g.Ring(SeaGlass,P(0,.053f),.648f,.015f,32);
        b.Drum(Brass,P(0,.569f),.406f,.61f,.143f,12);
        b.Drum(Midnight,P(0,.713f),.628f,.611f,.117f,12);
        g.Drum(0x156371,P(0,.83f),.616f,.616f,.012f,24);
        g.Ring(SeaGlass,P(0,.84f),.573f,.018f,24);
        b.Box(Gold,P(0,.736f,-.548f),1.32f,.37f,.081f);
        b.Box(Midnight,P(0,.736f,-.578f),1.266f,.33f,.086f);
        Name(b,P(0,.739f,-.635f),"夜航试炼",1.024f,-19);
        b.Push(P(0,.943f));g.Push(P(0,.943f));
        LightHull(b,g,SeaGlass);b.Pop();g.Pop();
        g.Ring(Amber,P(0,1.238f,.178f),.53f,.011f,32,true);
        for(int j=0;j<2;j++)
        {
            int s=j*2-1;
            b.Drum(Red,P(s*.59f,.71f,.18f),.036f,.03f,1.434f);
            b.Drum(Gold,P(s*.59f,2.14f,.18f),.055f,0,.105f);
        }
        Vector3 prev=P(-.59f,2.1f,.18f);
        for(int i=0;i<7;i++)
        {
            float x=(i-3)*.16f;
            var from=P(x,1.97f+.46f*x*x,.18f);var a=from-.19f*Up;
            b.Pipe(Gold,prev,from,.013f);
            b.Pipe(Brass,a,from,.007f);
            b.Drum(Gold,a,.067f,.049f,.025f,8);
            b.Drum(0x123845,a-Up*.114f,.061f,.063f,.119f,8);
            b.Drum(Gold,a-Up*.14f,.033f,.061f,.027f,8);
            var t=new Batch(chart,"凭照 "+(i+1),true);
            var col=new[]{0x91FE79,0xFFDE7B,0x69FDFE,0xFFA764,0xFFA2D1,0xCDC0FF,DayStar}[i];
            t.Drum(col,a-Up*.114f,.066f,.069f,.117f,8);
            t.Stone(col,a-Up*.178f,.026f,.055f,.028f);
            t.Flush();q.book.trophies[i]=t.root.gameObject;t.root.gameObject.SetActive(false);
            prev=from;
        }
        b.Pipe(Gold,prev,P(.59f,2.1f,.18f),.013f);
        Tag(b,48,P(0,1.168f,-.15f),P(1.29f,1.33f,.88f),"夜航帖", -19);
        b.Flush();g.Flush();
    }
    static void HuntBell(Quest q,int c)
    {
        int shade=new[]{0x40E9B1,0xFFCD5F,0x5DE4F5,0xFF7645,0xF588CB,0,0xFFD977}[c-1];
        var stand=Root(c==1?q.grove:q.v.roots[c-2],"悬赏锣 · "+q.watch.encounters[c*5-1],c==1?P(9.1f,0,97.3f):P(4.13f,0,69.1f),c==1?20:28);
        var b=new Batch(stand);var g=Glow(b);
        var f=P(0,1.38f);
        for(int s=-1;s<=1;s+=2)
        {
            b.Box(Ink,P(s*.83f,.1f),.46f,.2f,.87f);
            b.Box(Brass,P(s*.83f,.245f),.34f,.1f,.37f);
            b.Drum(0x902C2C,P(s*.83f,.29f),.086f,.071f,1.99f);
            b.Bar(Brass,P(s*.83f,.74f),P(s*.83f,.164f,-.33f),.089f);
            b.Bar(Red,P(s*.83f,2.21f),P(s*1.09f,2.46f),.136f);
            b.Pipe(Gold,P(s*.509f,2.2f),f+P(s*.35f,.429f),.022f);
            b.Box(Red,P(s*1.048f,1.85f),.155f,.716f,.037f);
            g.Box(shade,P(s*1.048f,1.61f,-.024f),.15f,.066f,.012f);
        }
        b.Box(Brass,P(0,2.257f),2.223f,.12f,.18f);
        b.Box(Midnight,P(0,2.356f),2.29f,.132f,.245f);
        b.Pipe(0x593224,f+Z*.061f,f-Z*.046f,.64f,.62f,32);
        b.Ring(Gold,f-Z*.048f,.585f,.044f,32,true);
        b.Pipe(0x8F512A,f-Z*.046f,f-Z*.09f,.526f,.442f,24);
        b.Pipe(Brass,f-Z*.09f,f-Z*.168f,.335f,.195f,24);
        for(int j=0;j<12;j++)
        {
            float a=j*Mathf.PI/6;
            b.Stone(Gold,f+P(Mathf.Sin(a)*.481f,Mathf.Cos(a)*.481f,-.087f),.035f,.035f,.032f);
        }
        var hit=Root(stand,"金心",f-Z*.187f);
        q.watch.gongs[c-1]=hit;
        var on=new Batch(hit,"点金",true);
        Disc(on,Amber,P(),.215f);
        Inlay(on,DayStar,P(0,0,-.005f),.188f,.018f,true);
        on.Quad(DayStar,P(0,.166f,-.009f),P(.092f,0,-.009f),P(0,-.166f,-.009f),P(-.092f,0,-.009f));
        Inlay(on,shade,P(0,0,.082f),.429f,.019f,true);
        Inlay(on,shade,P(0,0,.105f),.705f,.022f,true);
        on.Box(Midnight,P(0,-.844f,.09f),1.52f,.279f,.06f);
        Name(on,P(0,-.84f,.048f),"悬赏 · 武器敲锣",1.394f,c==1?20:28);
        on.Flush();q.watch.beacons[c-1]=on.root.gameObject;
        on.root.gameObject.SetActive(false);b.Flush();g.Flush();
    }
    static void NightLantern(Batch b,Batch g,Vector3 a,float k,int color)
    {
        b.Push(a,0,k);g.Push(a,0,k);
        b.Drum(Midnight,P(0,-.43f),.22f,.387f,.121f,8);
        b.Drum(Brass,P(0,.33f),.406f,.284f,.122f,8);
        b.Drum(Midnight,P(0,.45f),.334f,.093f,.17f,8);
        b.Drum(Gold,P(0,.62f),.086f,0,.18f,6);
        g.Drum(color,P(0,-.312f),.345f,.346f,.65f,8);
        for(int j=0;j<4;j++)b.Bar(0x742734,Turn(j*90)*.35f-Up*.34f,Turn(j*90)*.35f+Up*.34f,.054f);
        g.Drum(DayStar,P(0,.03f),.352f,.352f,.041f,8);
        g.Stone(Amber,P(0,-.488f),.084f,.142f,.085f);
        b.Drum(Scarlet,P(0,-.864f),.065f,.037f,.31f,5);
        b.Pop();g.Pop();
    }
    static void Gunwale(Transform r,int kind)
    {
        var b=new Batch(r,"灵舟 · "+kind);var g=Glow(b);
        bool red=kind==0,sky=kind==2;
        int col=red?0x922838:sky?0x523554:0x1B5464;
        int filigree=red?0xC68D51:sky?0xBE896A:0x57A9AC;
        int lamp=red?0xFFBE53:sky?0xFFE98D:0x7EFFE5;
        int ink=red?0x39202D:sky?0x191F36:0x0B2C47;
        b.Drum(ink,P(0,-1.08f),10.36f,11.45f,1.06f,64);
        b.grain=red?Grain.Deck:sky?Grain.Basalt:Grain.Marble;
        if(red){
            for(int j=-21;j<=21;j++)
            {
                float z=j*.5f,rx=Mathf.Sqrt(Mathf.Max(0,114-z*z));
                int n=Mathf.Max(2,(int)(rx*.63f));
                float x=-rx;
                for(int i=1;i<=n;i++)
                {
                    float u=-rx+2*rx*i/n+(i==n?0:R(-.63f,.63f));
                    b.Box(Pick(0x77413C,0x713C37,0x704038,0x73403A),P((u+x)*.5f,-.064f,z),u-x-.015f,.128f,.49f);
                    x=u;
                }
            }
        }
        else if(kind==1)
        {
            Disc(b,0x113A51,P(0,-.01f),10.8f,64,false);
            for(int j=0;j<8;j++)
            {
                int n=6*(j+1);
                for(int i=0;i<n;i++)
                {
                    int paint=Pick(0x235469,0x20526B,0x24516B,0x234D69);
                    Inlay(b,paint,P(),(j+1)*1.346f,1.328f,false,4,(i+.5f*(j%2))*360f/n,358f/n);
                }
            }
            for(int j=0;j<6;j++)
            {
                float angle=j*60;
                var p=Turn(angle)*4.2f+Up*.009f;
                for(int k=0;k<4;k++)Inlay(g,0x2A637B,p,.93f+k*.217f,.026f,false,19,angle+152,205);
            }
        }
        else
        {
            Disc(b,0x333454,P(),10.563f,64,false);
            for(int j=0;j<16;j++)
            {
                var a=Turn(j*22.5f);var t=Turn(j*22.5f+90);
                b.Quad(j%2==0?0x403958:0x443952,Up*.004f,a*4.2f+t*.83f+Up*.004f,a*8.2f+Up*.004f,a*4.2f-t*.83f+Up*.004f);
                g.Quad(0x78626B,a*4.63f+Up*.009f,a*5.79f+t*.067f+Up*.009f,a*7.5f+Up*.009f,a*5.79f-t*.067f+Up*.009f);
            }
        }
        b.grain=Grain.Auto;
        Inlay(b,ink,Up*.01f,11.42f,1.091f,false,64);
        Inlay(b,col,Up*.014f,11.23f,.634f,false,64);
        Inlay(g,filigree,Up*.017f,10.42f,.083f,false,64);
        Inlay(g,filigree,Up*.014f,9.37f,.047f,false,64);
        Inlay(b,ink,Up*.016f,2.48f,.19f,false,48);
        Inlay(g,filigree,Up*.019f,2.441f,.076f,false,48);
        Inlay(b,filigree,Up*.012f,1.93f,.026f,false,48);
        for(int i=0;i<8;i++)
        {
            var u=Turn(i*45);var a=Turn(i*45+90);
            float k=(i%2==0?1:.7f);
            b.Quad(filigree,u*.254f+Up*.01f,u*.93f+a*.145f+Up*.01f,u*(1.8f*k)+Up*.01f,u*.93f-a*.145f+Up*.01f);
        }
        for(int i=0;i<32;i++)
        {
            float angle=i*11.25f;
            b.Push(P(),angle);g.Push(P(),angle);
            b.Box(ink,P(0,.089f,11.228f),2.26f,.18f,.37f);
            b.Box(col,P(0,.446f,11.289f),2.28f,.124f,.16f);
            b.Box(Brass,P(0,.529f,11.289f),2.28f,.049f,.164f);
            b.Box(ink,P(1.116f,.449f,11.269f),.172f,.907f,.187f);
            b.Box(Gold,P(1.116f,.841f,11.269f),.227f,.089f,.228f);
            if(i%4==1 || i%4==2)
            {
                b.Box(col,P(1.116f,.968f,11.269f),.243f,.71f,.26f);
                NightLantern(b,g,P(1.116f,1.555f,11.269f),.756f,lamp);
            }
            if(i%4==0)
            {
                g.Quad(filigree,P(0,.019f,8.184f),P(-.282f,.019f,9.64f),P(0,.019f,10.23f),P(.282f,.019f,9.64f));
                g.Quad(ink,P(0,.024f,8.74f),P(-.163f,.024f,9.64f),P(0,.024f,10.1f),P(.163f,.024f,9.64f));
            }
            else
            {
                g.Box(filigree,P(0,.014f,9.904f),.039f,.005f,.653f);
                g.Box(lamp,P(0,.019f,9.905f),.149f,.003f,.149f,45);
            }
            b.Pop();g.Pop();
        }
        int sea=red?0x392639:sky?0x2E203D:0x0F344B;
        g.grain=Grain.Water;g.Box(sea,P(0,-2.23f),148,.2f,148);g.grain=Grain.Auto;
        for(int j=0;j<260;j++)
        {
            float angle=R(0,360);
            var a=Turn(angle)*R(11.52f,46)-2.11f*Up;
            g.Box(Pick(sea+0x122030,sea+0x151218,sea+0x351A16),a,R(.36f,3.22f),.015f,R(.016f,.14f),angle+100);
        }
        for(int j=0;j<26;j++)
        {
            float angle=(j+R())*360f/26;
            b.Stone(Pick(0x172A45,0x31243C,0x202847),Turn(angle)*R(43,63)-Up*5,R(6,14),R(7,13),R(5,16),angle);
        }
        b.Flush();g.Flush();
    }
    static void Autumn(Batch b,Batch g,Vector3 p,float scale)
    {
        float yaw=R(0,360);b.Push(p,yaw,scale);g.Push(p,yaw,scale);
        var knot=P(-.73f,3.1f);var fork=P(.15f,5.5f,.64f);
        b.Pipe(0x35212F,P(),knot,.814f,.53f);b.Pipe(0x45263B,knot,fork,.621f,.389f);
        for(int i=0;i<10;i++){
            var from=i%3==0?knot:fork;
            var to=from+Turn(36*i)*R(1,5)+Up*R(1,3.8f);
            var bend=Vector3.Lerp(from,to,.68f)-Up*R(.41f,1.22f);
            b.Pipe(0x432436,from,bend,.305f,.124f,5);
            b.Pipe(0x52273C,bend,to,.184f,.061f,6);
            DawnAtelier.Leaf(b.root,b.At(to),3.83f*scale,3,false);
            b.Stone(Pick(0x891735,0xAA2637,0xCD3F2F,0xD84728),to,1.14f,R(.59f,1.46f)*.38f,.92f,i*1.303f);
            for(int j=0;j<3;j++)
            {
                var top=to+P(R(-2,2),R(.39f,.82f),R(-2,2));
                int color=Pick(0xF46127,0xDB4329,0xFF9532,0xC32D35,0xAF1935);
                b.Stone(color,Vector3.Lerp(to,top,.46f),R(.73f,1.92f)*.42f,R(.492f,1.064f)*.34f,R(.93f,1.82f)*.38f,R());
                if(j==1)g.Stone(0xFFA345,top-Up*.6f,.14f,.073f,.22f);
            }
        }
        b.Pop();g.Pop();
    }
    static void RedCrossing(Transform r,Transform glide)
    {
        var b=new Batch(r,"朱桥 · 流枫");var g=Glow(b);
        for(int j=0;j<6;j++)
        {
            float angle=j*60;
            b.Push(P(),angle);g.Push(P(),angle);
            var basePt=P(0,-2,19);
            b.Stone(0x48303E,basePt,4.61f,3.17f,4.33f);
            Autumn(b,g,basePt+P(0,2.6f),R(1,1.4f));
            Autumn(b,g,P(3,-1,31),1.59f);
            Autumn(b,g,P(-5,-2,36),1.36f);
            b.Pop();g.Pop();
        }
        for(int i=0;i<6;i++){
            float angle=i*60+30;
            b.Push(P(),angle);g.Push(P(),angle);
            for(int j=0;j<3;j++){
                float z=16+j*7.4f,y=-j*.623f;
                float d=4.12f;
                for(int side=-1;side<=1;side+=2)
                {
                    b.Drum(Midnight,P(d*side,-2.46f,z),.76f,.62f,2.69f+y,10);
                    b.Drum(0xAD2D27,P(d*side,.19f+y,z),.48f,.377f,6.32f);
                    b.Drum(Gold,P(d*side,5.758f+y,z),.421f,.421f,.227f);
                    b.Drum(Midnight,P(d*side,.13f+y,z),.54f,.54f,.37f);
                    b.Bar(Midnight,P(d*side,6.74f+y,z),P(6*side,7.31f+y,z),.37f,.83f);
                    g.Bar(Amber,P(d*side,6.585f+y,z-.407f),P(6*side,7.156f+y,z-.407f),.065f);
                }
                b.Box(0xAE292A,P(0,6.27f+y,z),9.17f,.691f,.67f);
                b.Box(Midnight,P(0,6.737f+y,z),8.35f,.29f,.86f);
                b.Box(0xAA2D2A,P(0,5.45f+y,z),11,.29f,.37f);
                g.Box(Amber,P(0,6.591f+y,z-.406f),8.43f,.063f,.079f);
                b.Box(Brass,P(0,5.74f+y,z-.435f),.94f,1.68f,.155f);
                b.Box(Midnight,P(0,5.74f+y,z-.505f),.82f,1.57f,.167f);
                g.Box(DayStar,P(0,5.8f+y,z-.608f),.278f,.49f,.062f);
                NightLantern(b,g,P(-3.14f,4.54f+y,z),1.09f,Amber);
                NightLantern(b,g,P(3.14f,4.54f+y,z),1.09f,Amber);
            }
            // A curved span between the outlying gates.
            Vector3 rail=default;
            for(int j=0;j<=14;j++)
            {
                float x=(j-7)*1.64f;float y=1.06f-.0197f*x*x;
                var a=P(x,y,20.23f);
                b.Box(0xAE4832,a,1.713f,.34f,2.22f);
                b.Box(0x5D2D2B,a-.44f*Up,1.713f,.76f,2.01f);
                b.Box(0x872527,a+.571f*Up-Z, .14f,1.29f,.18f);
                var next=a+Up*1.13f-Z;
                if(j!=0)g.Bar(0xEE9354,rail,next,.089f);
                rail=next;
            }
            b.Pop();g.Pop();
        }
        b.Flush();g.Flush();
        b=new Batch(glide,"一叶舟");g=Glow(b);
        for(int i=0;i<4;i++)
        {
            b.Push(P(),i*90);g.Push(P(),i*90);
            var p=P(0,9+(i%2)*3.35f,26);
            b.Push(p,0,4.12f);g.Push(p,0,4.12f);LightHull(b,g,0xFFAD53);b.Pop();g.Pop();
            for(int j=0;j<76;j++)
            {
                var a=Turn(R(-25,62))*R(13.1f,24.5f)+Up*R(.44f,10.1f);
                var dir=Turn(R(0,360))*.24f;
                g.Tri(Pick(0xFFDC7A,0xFF8B3D,0xEE463C),a-dir,a+dir,a+Up*R(.064f,.21f));
            }
            b.Pop();g.Pop();
        }
        b.Flush();g.Flush();
    }
    static void StarWhale(Batch b,Batch g,Vector3 start,int facing,float k)
    {
        // The belly has a different profile to the crown. The long pectorals
        // fold out of the body and the tail rises through the spine.
        b.Push(start,facing,k);g.Push(start,facing,k);
        float[] x={-9.2f,-8.47f,-6.2f,-2.6f,.33f,3.16f,5.84f,7.34f,9.21f};
        float[] y={.05f,.08f,.28f,.41f,.42f,.58f,1.27f,2.31f,2.8f};
        float[] r={.08f,1.08f,2.27f,2.81f,2.39f,1.45f,.844f,.475f,.11f};
        Vector3 Point(int z,float a,float extra=0)
        {
            float ang=a*Mathf.PI/6;
            float belly=Mathf.Sin(ang);
            return P(x[z],y[z]+(r[z]+extra)*belly*(belly<0?.793f:.976f),Mathf.Cos(ang)*(r[z]+extra));
        }
        for(int i=1;i<x.Length;i++)
        for(int j=0;j<12;j++)
        {
            var a=Point(i-1,j);var c=Point(i-1,j+1);var h=Point(i,j);var l=Point(i,j+1);
            int col=j==0||j==5?0x238BA4:j<=4?0x2767AC:j==6||j==11?0x73DACA:0xB6F3DC;
            var mid=(a+c+h+l)*.25f;
            b.Tri(col,a,h,mid);b.Tri(col,c,l,mid);
            b.Tri(col+0x0B0611,a,c,mid);b.Tri(col-0x0C1211,h,l,mid);
            if(j==0||j==6)g.Bar(SeaGlass,a,h,.048f);
            if(i<=5 && j>6 && j<11)b.Bar(0x6DBECB,a,h,.037f);
            if(i>1 && i<=6 && j<6 && (i+j)%2==0)
            {
                var p=Point(i,j+.5f,.071f);
                g.Stone(j%3==0?Amber:DayStar,p,.188f,.146f,.159f);
                g.Bar(SeaGlass,p,Point(i-1,j,.106f),.035f);
            }
        }
        for(int side=-1;side<=1;side+=2)
        {
            int s=side;
            var a=P(-3,-.23f,s*1.96f);var c=P(.461f,-.26f,s*1.6f);
            var tip=P(4.3f,-1.36f,s*7.74f);var elbow=P(-1.32f,-.66f,s*5.29f);
            b.Tri(0x4CBECB,a,elbow,c);b.Tri(0x3D94B7,elbow,tip,c);
            b.Tri(0x236DC1,c,tip,P(1.98f,-1.85f,s*4.31f));
            g.Bar(SeaGlass,elbow,tip,.12f);g.Bar(SeaGlass,elbow,a,.11f);
            g.Bar(Amber,a,tip,.047f);
            var tail=P(10.5f,3.72f,s*3.99f);
            b.Tri(0x42BEDF,P(6.87f,2.03f),tail,P(8.61f,3.08f,s*2.86f));
            b.Tri(0x246DBB,P(6.87f,2.03f),tail,P(9.8f,2.36f));
            g.Bar(SeaGlass,P(6.87f,2.03f),tail,.084f);
            g.Bar(Amber,P(9.8f,2.36f),tail,.084f);
            var eye=P(-5.942f,.11f,s*2.41f);
            b.Stone(Midnight,eye,.473f,.421f,.206f);
            g.Stone(Amber,eye+Z*s*.112f,.334f,.313f,.198f);
            g.Stone(DayStar,eye+Z*s*.23f,.203f,.21f,.1f);
            for(int j=0;j<4;j++)
            {
                var p=P(-2+j*.322f,.34f,s*2.82f);
                g.Bar(DayStar,p,p+P(-.28f,.54f,0),.052f);
            }
        }
        b.Tri(0x2382AC,P(-1,2.36f),P(2,4.368f),P(2.26f,1.838f));
        g.Bar(SeaGlass,P(2,4.368f),P(-1,2.36f),.072f);
        for(int j=0;j<20;j++){
            float a=j*.187f;
            var p=P(-3+Mathf.Cos(j*1.534f)*a,2.82f+1.8f*a-.331f*a*a,Mathf.Sin(j*1.534f)*a);
            g.Stone(j%3==1?DayStar:0x6DDFFF,p,.104f,.243f,.106f);
        }
        b.Pop();g.Pop();
    }
    static void Cetacean(Transform r,Transform glide)
    {
        var b=new Batch(r,"碧海 · 天池");var g=Glow(b);
        for(int j=0;j<11;j++)
        {
            float angle=j*360/11+17;
            b.Push(P(),angle);g.Push(P(),angle);
            float h=j%4==0?7.3f:R(2.4f,4.8f);
            b.Stone(0x193350,P(0,-2,19),4.376f,5.62f,3.65f);
            b.Stone(0x205474,P(.874f,-1.22f,18.46f),2.34f,4.43f,1.877f);
            b.Drum(0x1C475D,P(0,-2,22),3.2f,1.32f,2+h,8);
            b.Drum(0x388787,P(0,h,22),1.276f,2.263f,.866f,8);
            g.Drum(SeaGlass,P(0,h+.894f,22),2.153f,2.145f,.058f,8);
            for(int d=-1;d<=1;d+=2){
                int coral=j%2==0?0xFF736A:0x50D5C9;
                Vector3 foot=P(d*2.03f,.777f,16.74f);
                for(int a=0;a<6;a++)
                {
                    var bend=foot+P(R(-1.24f,1.21f),R(.86f,2.69f),R(-.72f,.72f));
                    var tip=bend+P(R(-.56f,.59f),R(.31f,1.33f),R(-.34f,.26f));
                    var finger=bend+P(R(-1,1),.526f,R(-.575f,.575f));
                    b.Pipe(coral,foot,bend,.143f,.094f,5);
                    g.Pipe(coral,bend,tip,.117f,.065f,5);
                    g.Pipe(coral,bend,finger,.092f,.047f,5);
                    g.Stone(DayStar,tip,.113f,.148f,.142f);
                }
            }
            if(j%3!=0){
                for(int a=0;a<9;a++)
                {
                    float x=R(-1.634f,1.61f);
                    var water=P(x,h+.9f,20.36f);var bottom=P(x*1.14f,-1.96f,16.72f+R(-.38f,.39f));
                    var elbow=water+P(0,-.337f,-1.35f);
                    int c=Pick(0x51D6DB,0x258ABC,0x63EFD3,0x39A9BD);
                    float width=R(.12f,.497f);
                    g.Bar(c,elbow,water,width,.08f);g.Bar(c,elbow,bottom,width,.08f);
                }
            }
            else
            {
                g.Stone(SeaGlass,P(0,h+2.168f,22),1.168f,1.096f,1.066f);
                g.Stone(DayStar,P(-.32f,h+2.46f,21.06f),.309f,.31f,.32f);
                Inlay(g,0xF5CE7E,P(0,h+2.242f,22),2.542f,.089f,true,50);
            }
            b.Pop();g.Pop();
        }
        b.Flush();g.Flush();
        b=new Batch(glide,"鲸游 · 星子");g=Glow(b);
        StarWhale(b,g,P(0,8.83f,21),0,1.128f);
        StarWhale(b,g,P(13,8.51f,19),36,.466f);
        StarWhale(b,g,P(-9,8.31f,-21),195,.787f);
        for(int i=0;i<101;i++)
        {
            var p=Turn(i*21.5f)*R(14,24)+Up*R(.4f,10);
            g.Stone(i%4==0?DayStar:SeaGlass,p,.47f,.118f,.22f);
            g.Tri(SeaGlass,p+X*.34f,p+X*.74f+Up*.145f,p+X*.716f-Up*.147f);
        }
        b.Flush();g.Flush();
    }
    static void Pavilion(Batch b,Batch g,Vector3 p,int floors,float k)
    {
        b.Push(p,22.5f,k);g.Push(p,22.5f,k);
        b.Drum(0x372838,P(),3.82f,3.51f,2.47f,8);
        b.Drum(0x944131,Up*2.3f,3.473f,3.84f,.398f,8);
        for(int i=0;i<floors;i++)
        {
            float baseY=2.7f+i*2.55f;
            float width=3.333f-i*.312f;
            b.Drum(0x482944,Up*baseY,width,width-.116f,2.44f,8);
            Vector3 At(int j,float r,float y){return Turn(j*45)*r+P(0,baseY+y);}
            for(int j=0;j<8;j++)
            {
                var a=At(j,width,0);var c=At(j+1,width,0);
                b.Drum(0xA84442,a,.136f,.145f,2.16f);
                b.Drum(Gold,a,.199f,.186f,.212f);
                var l=Vector3.Lerp(a,c,.163f);var e=Vector3.Lerp(a,c,.837f);
                g.Quad((i+j)%3==1?0xE7754D:0xFFBC61,l+Up*.363f,e+Up*.363f,e+Up*1.725f,l+Up*1.725f);
                for(int u=1;u<4;u++)
                {
                    var d=Vector3.Lerp(l,e,u*.25f);
                    b.Bar(0x602B37,d,d+1.76f*Up,.072f);
                }
                b.Bar(Red,a+Up*1.6f,c+Up*1.6f,.16f);
                var peak=At(j,width*.87f,2.64f);
                var flare=At(j,width+1.52f,2.056f);
                var middle=Turn(j*45+22.5f)*(width+.75f)+Up*(baseY+1.824f);
                var next=At(j+1,width+1.52f,2.056f);
                b.Tri(0x252647,peak,flare,middle);
                b.Tri(0x2F2E52,peak,At(j+1,width*.87f,2.64f),middle);
                b.Tri(0x272B45,At(j+1,width*.87f,2.64f),middle,next);
                b.Bar(Brass,peak,flare,.126f);
                g.Bar(Amber,flare,middle,.075f);g.Bar(Amber,middle,next,.075f);
                g.Stone(DayStar,flare+Up*.188f,.111f,.26f,.105f);
                if(j%2==0 && i%2==0)NightLantern(b,g,flare-Up*.49f,.65f,Amber);
            }
        }
        var top=Up*(2.73f+2.55f*floors);
        b.Drum(0x442341,top,1.73f,.45f,1.28f,8);
        b.Drum(Brass,top+1.26f*Up,.73f,.25f,.595f,8);
        b.Drum(Gold,top+1.76f*Up,.243f,0,3.41f,8);
        for(int i=0;i<6;i++)g.Drum(DayStar,top+Up*(2+i*.42f),.643f-i*.068f,.256f,.137f,8);
        b.Pop();g.Pop();
    }
    static void LastPagoda(Transform r,Transform glide)
    {
        var b=new Batch(r,"朝天阙");var g=Glow(b);
        for(int j=0;j<8;j++)
        {
            b.Push(P(),j*45);g.Push(P(),j*45);
            float z=j%2==0?26:19.5f;
            var p=P(0,-2.44f,z);
            b.Stone(0x241E36,p,7.48f,4.03f,5.684f);
            Pavilion(b,g,p+Up*3.154f,j%2==0?5:3,j%2==0?1.06f:.684f);
            for(int side=-1;side<=1;side+=2){
                float x=side*6;
                b.Drum(0x6B2D41,P(x,-2,21),.369f,.26f,10.22f);
                b.Drum(Brass,P(x,8.06f,21),.48f,.53f,.24f);
                b.Drum(Midnight,P(x,8.3f,21),.79f,.113f,.723f);
                g.Stone(DayStar,P(x,9.27f,21),.18f,.47f,.18f);
                NightLantern(b,g,P(x,6.92f,20.349f),1.3f,Amber);
            }
            Vector3 prev=P(-6,7.95f,21);
            for(int i=1;i<=10;i++)
            {
                float x=-6+i*1.2f;
                var a=P(x,5.284f+x*x*.074f,21);
                b.Pipe(Brass,prev,a,.046f);prev=a;
                if(i!=10){
                    g.Drum(i%2==0?0xFF9868:Amber,a-Up*.73f,.223f,.242f,.576f,6);
                    b.Pipe(Brass,a-Up*.89f,a,.024f);
                }
            }
            b.Pop();g.Pop();
        }
        for(int i=0;i<2;i++){
            var a=P(0,9,35*(1-2*i));
            Inlay(g,Amber,a,12.7f,.201f,true,96);
            Inlay(g,0xF58C5F,a,11.85f,.067f,true,96);
            for(int j=0;j<48;j++)
            {
                float angle=j*Mathf.PI/24;
                var u=P(Mathf.Cos(angle),Mathf.Sin(angle));
                var l=P(-u.y,u.x);
                g.Quad(DayStar,a+u*13.14f,a+u*13.7f+l*.186f,a+u*(j%4==0?18.63f:14.549f),a+u*13.7f-l*.186f);
            }
        }
        b.Flush();g.Flush();
        b=new Batch(glide,"金灯长河");g=Glow(b);
        for(int j=0;j<228;j++){
            float angle=2.9f*j;
            var a=Turn(angle)*R(13.92f,32.34f)+Up*(4.23f+Mathf.Sin(angle*.05236f)*1.522f+j*.041f+R(-3.32f,3.32f));
            float scale=R(.243f,.582f);
            int col=Pick(0xFF804F,0xFFB964,0xFFDE88,0xFFF5BC);
            if(j%9==0)NightLantern(b,g,a,1.37f,col);
            else{
                g.Drum(col,a,scale*.641f,scale,scale*1.68f,5);
                b.Drum(0xC55B43,a-Up*.057f,scale*.621f,scale*.657f,.061f,6);
                g.Stone(Amber,a-Up*.16f,.083f,.13f,.1f);
            }
        }
        b.Flush();g.Flush();
    }
}
