using UnityEngine;

public static partial class Places
{
    // Only projectile hits count. Nothing here blocks the causeway or
    // steals the normal interaction ray from another player.
    static void ReedChimes()
    {
        bool wind=chap==2;
        var frame=new Batch(region,wind?"羽信 · 三弦风靶":"听潮 · 双向水尺");
        var light=Glow(frame);
        var p=P(-4.8f,0,17.4f);
        for(int s=-1;s<=1;s+=2){
            Vector3 foot=p+X*(s*3.19f);
            frame.Drum(black,foot,.37f,.27f,.47f);
            frame.Bar(Beam,foot,foot+Up*4.4f,.19f);
            for(int j=0;j<3;j++)frame.Drum(ore,foot+Up*(.47f+j*1.77f),.2f,.2f,.095f);
            light.Stone(shine,foot+Up*4.56f,.115f,.26f,.115f);
        }
        frame.Bar(Beam,p+P(-3.53f,4.17f),p+P(3.53f,4.17f),.214f);
        Label(frame,p+P(0,4.25f,-.16f),wind?"弓 · 依尾羽从少到多射靶":"杖 · 让水尺恰好亮三格",4.36f);
        for(int i=0;i<(wind?3:2);i++){
            int feathers=i==0?3:i==1?1:2;
            Vector3 at=p+P(wind?(i-1)*2.02f:(i*2-1)*1.71f,2.61f);
            var face=Root(region,wind?"风铃靶 · "+feathers+"羽":"潮铃靶 · "+(i==0?"注水":"泄水"));
            face.localPosition=at;
            quest.chimeFaces[wind?i:i+3]=face;
            frame.Bar(ore,at+Up*.52f,at+Up*1.51f,.052f);
            frame.Pipe(black,at,at+Z*.142f,.678f,.68f,24);
            frame.Ring(ore,at-Z*.045f,.618f,.068f,24,true);
            for(int j=0;j<3;j++)
                Inlay(light,j==1?Cream:shine,at-Z*(.08f+.012f*j),.51f-.146f*j,.039f,true);
            light.Stone(wind?0xff7842:0x6cffff,at-Z*.157f,.167f,.19f,.112f);
            if(wind){
                for(int j=0;j<feathers;j++){
                    var a=at+P(.285f*(j-(feathers-1)*.5f),-.63f);
                    frame.Bar(ore,a,a-Up*.23f,.035f);
                    light.Stone(shine,a-Up*.44f,.117f,.25f,.062f);
                }
            }else Label(frame,at-Up*.997f,i==0?"注二":"退一",1.04f);
        }
        for(int i=0;i<4;i++){
            Vector3 a=p+P((i-1)*.423f,.76f);
            if(!wind)a=p+P(0,1.77f+.487f*i);
            var signal=new Batch(region,"回响 · 第"+(i+1)+"音",true);
            if(!wind||i<3){
                frame.Ring(ore,a,.181f,.039f,12,true);
                signal.Stone(i==3?0xff7347:shine,a-Z*.033f,.156f,.156f,.104f);
            }
            signal.Flush();quest.chimeLights[isle*4+i]=signal.root.gameObject;
            signal.root.gameObject.SetActive(false);
        }
        frame.Flush();light.Flush();
        var prize=new Batch(region,wind?"隐景 · 金翅风鸢":"隐景 · 月白潮鲤",true);
        int bright=wind?0xffc053:0x57e9ff;
        prize.Stone(bright,P(),.73f,wind?.17f:.36f,.27f);
        prize.Stone(Cream,P(.52f,.1f),.29f,.195f,.225f);
        prize.Stone(black,P(.625f,.137f,-.145f),.051f,.05f,.058f);
        if(wind)prize.Stone(0xff8533,P(.805f,.058f),.205f,.076f,.104f);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<7;j++){
                Vector3 end=wind?P(.29f-j*.166f,.86f-.056f*j,s*(1.21f-.106f*j)):
                    P(-.21f-j*.077f,.39f-.051f*j,s*(.64f-.035f*j));
                prize.Bar(j%2==0?bright:Cream,P(.34f-j*.068f),end,.102f);
            }
            prize.Bar(bright,P(-.53f),P(-1.22f,s*.38f),.138f);
            for(int j=0;j<6;j++)prize.Stone(j%2==0?Cream:bright,P(-1.4f-j*.21f,.32f*s+.07f*Mathf.Sin(j)),.056f,.045f,.045f);
        }
        prize.Flush();prize.root.localPosition=p+Up*5.65f;
        quest.chimePrizes[isle]=prize.root;prize.root.gameObject.SetActive(false);
    }
}
