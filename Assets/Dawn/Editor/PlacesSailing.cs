using UnityEngine;

public static partial class Places
{
    public static void Sailing(Quest q)
    {
        Voyage v=q.v;
        var hold=Root(q.camp,"第七盏灯 · 船尾");
        v.keeps[18]=hold.gameObject;
        var b=new Batch(hold,"归船");var g=Glow(b);
        Vector3 post=P(6.4f,0,1.4f);
        b.Drum(Cedar,post,.275f,.18f,4.69f);
        for(int i=0;i<=4;i++)b.Drum(Gold,post+Up*(.24f+i),.29f,.27f,.089f);
        b.Bar(Red,post+P(-1.24f,3.9f),post+P(1.24f,3.9f),.17f);
        for(int i=-1;i<=1;i+=2){
            b.Box(Red,post+P(1.03f*i,2.6f),.42f,2.33f,.071f);
            for(int j=0;j<3;j++)b.Box(Gold,post+P(1.03f*i,1.67f+.24f*j),.45f,.052f,.09f);
        }
        Light(b,g,post+P(0,1.05f,-.38f),1.56f,false,false);
        Name(b,post+P(0,3.224f,-.43f),"船 尾 · 初 火",2.61f);
        Tag(b,740,post+P(0,1.72f,-.48f),P(1.46f,3.2f,1.19f),"挂起归火灯");
        var fire=new Batch(hold,"旧船票 · 投影",true);
        v.keeps[19]=fire.root.gameObject;
        fire.Stone(Cream,post+P(0,2.05f,-.48f),.48f,.771f,.43f);
        for(int k=0;k<6;k++)fire.Ring(Gold,post+P(0,1.57f+.147f*k,-.47f),.38f,.025f,16);
        fire.Flush();
        v.course=Root(fire.root,"照亮旧航路",P(6.4f,.084f,1.4f));
        var line=new Batch(v.course,true);
        for(int i=0;i<38;i++){
            float t=i/37f;
            var p=P(2.14f*t+Mathf.Sin(t*6.28f)*.95f,.03f,8.7f*t);
            line.Box(i%2==0?Cream:Gold,p,.11f,.028f,.245f);
            if(i%7==0)line.Ring(Cream,p+Up*.014f,.224f,.036f);
        }
        line.Flush();
        var matched=new Batch(hold,"岸柱与船环",true);
        v.keeps[20]=matched.root.gameObject;
        var bank=P(8.54f,0,10.1f);
        matched.Ring(Cream,bank+Up*.132f,.884f,.064f);
        matched.Ring(Turquoise,bank+Up*.147f,.602f,.042f);
        for(int i=0;i<12;i++)matched.Stone(Cream,bank+Turn(30*i)*.791f+Up*.29f,.047f,.214f,.037f);
        matched.Flush();
        var moored=new Batch(hold,"码头 · 双缆");v.keeps[21]=moored.root.gameObject;
        for(int i=0;i<2;i++)
        {
            var p=bank+P(1.67f*i,0,.27f);
            var end=i==0?P(17,1.48f,13):P(5.1f,3.95f,12.1f);
            b.Drum(Beam,p,.229f,.224f,.881f);
            b.Ring(Brass,p+Up, .303f,.059f,21,true);
            Tag(moored,742+i,p+Up*1.06f,P(1.313f,2.13f,1.332f),"松开缆绳");
            for(int j=0;j<8;j++){
                float t=j/8f,u=(j+1)/8f;
                moored.Pipe(Rope,Vector3.Lerp(p+Up,end,t)-Up*(t*(1-t)*2),Vector3.Lerp(p+Up,end,u)-Up*(u*(1-u)*2),.056f,.056f);
            }
            if(i==0){
                b.Drum(Cedar,end-Up*2.7f,.52f,.37f,3.57f);
                for(int a=0;a<6;a++)b.Box(Cream,end+P(-.417f,.47f-a*.203f),.29f,.061f,.2f);
                Name(b,end+Up*1.52f,"岸",.73f,-59);
            }else Light(b,g,end-Up*.56f,.97f);
        }
        moored.Flush();
        Tag(b,744,P(4,1.16f,.37f),P(1.19f,2.22f,1.24f),"靠岸 · 回到余灯驿");
        Light(b,g,P(4,0,.37f),1.5f);Name(b,P(4,2.21f,.32f),"靠 岸",1.22f);
        var rise=new Batch(hold,"金乌 · 黎明",true);
        v.keeps[22]=rise.root.gameObject;
        for(int i=0;i<55;i++)
        {
            var d=Turn(137.51f*i);
            var p=d*(5+i*.297f)+P(0,2.2f+i%9*.92f,8);
            rise.Tri(Cream,p,p+P(.37f,.089f),p+P(.12f,.012f,.15f),true);
            rise.Tri(Gold,p,p+P(-.32f,.13f),p+P(.12f,.012f,.15f),true);
        }
        rise.Flush();
        b.Flush();g.Flush();
        hold.gameObject.SetActive(false);

        var balcony=new Batch(q.grove,"隐景 · 空铃室");
        var dawn=Glow(balcony);v.keeps[23]=balcony.root.gameObject;
        Vector3 center=P(0,8,89);
        Platform(balcony,center,7.4f,6.3f,true);
        for(int i=0;i<8;i++){
            Vector3 p=center+Turn(45*i)*3.22f;
            balcony.Drum(Brass,p,.167f,.102f,4.26f);
            Light(balcony,dawn,p+Up*2.2f,.79f);
        }
        for(int i=0;i<3;i++)balcony.Ring(Gold,center+Up*(3.8f+.33f*i),3.21f-.1f*i,.096f,32);
        Light(balcony,dawn,center+P(0,0,1.68f),1.4f);
        Tag(balcony,99,center+P(0,1.05f,1.68f),P(1.45f,2.34f,1.4f),"离开空铃室");
        Name(balcony,center+P(0,2.19f,1.61f),"回 到 圣 所",1.7f);
        balcony.Flush();dawn.Flush();balcony.root.gameObject.SetActive(false);
    }
}
