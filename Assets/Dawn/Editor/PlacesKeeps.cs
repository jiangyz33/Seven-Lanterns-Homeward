using UnityEngine;

public static partial class Places
{
    static Batch Keepsake(int n,string title){
        var b=new Batch(quest.camp,title);
        quest.v.keeps[n]=b.root.gameObject;
        b.root.gameObject.SetActive(false);
        return b;
    }
    static void ReturnTide(){
        // Climb back from the previous shore on a second visit. The causeway
        // leads past the left-hand side of the main fight to the old workshop.
        var link=Bit(8,"邻岸 · "+district[isle]);var trail=Glow(link);
        var shut=Bit(34,"尘封的回路",true);
        var east=P(8,0,31);
        for(int s=-1;s<=1;s+=2){
            var plank=east+P(s*1.616f,0,.48f);
            shut.Box(black,plank+Up*1.62f,.288f,3.24f,.214f);
            link.Box(ore,plank+Up*1.62f,.288f,3.24f,.214f);
        }
        if(WestRoute()){
            // The same two mouths are sealed on first arrival and accessible
            // from either side when the other lantern in this pair is lit.
            var frame=new Batch(region,"邻岸 · 西回廊");
            frame.Box(black,P(-5.884f,1.631f,22.733f),.19f,3.262f,4.263f,0,true);
            frame.Box(black,P(-8.958f,3.931f,22.718f),6.199f,.292f,4.922f);
            for(int j=0;j<2;j++){
                float z=j==0?20.66f:27.963f;
                float x=j==0?-8.974f:-7.9f;
                float half=j==0?3.051f:1.909f;
                shut.Box(black,P(x,1.855f,z),half*2,3.71f,.198f,0,true);
                for(int t=-4;t<=4;t++){
                    var v=P(x+t*half*.211f,1.83f,z);
                    shut.Box(dye,v,.163f*half,3.417f,.274f);
                    for(int k=-1;k<=1;k+=2)
                        shut.Box(ore,v+Up*1.258f*k,.195f*half,.075f,.292f);
                }
                for(int s=-1;s<=1;s+=2){
                    var u=P(x+s*(half-.089f),0,z);
                    Pillar(frame,trail,u,4.016f,.148f,false);
                    Light(link,trail,u-X*s*.386f+Up*2.372f,.8f,true);
                }
                frame.Box(ore,P(x,3.772f,z),half*2+.624f,.168f,.328f);
                Label(shut,P(x,2.277f,z+(j==0?-.217f:.217f)),
                    chap==2?"待潮退":chap==3?"待风起":chap==5?"待雷明":"待月升",1.369f,j*180);
            }
            Runway(link,24.85f,28,1.9f,1.9f,1.9f,chap==2,-7.9f);
            var center=P(-10.532f,0,22.676f);
            SealMark(link,trail,center+Up*.031f,1.183f);
            if(chap==2){
                Boat(link,trail,center,.634f);
                Disc(trail,0x247a83,center+Up*.028f,1.286f,20,false);
            }
            if(chap==3) Fan(link,trail,center+Up*1.637f,1.266f,8);
            if(chap==5) {
                Light(link,trail,center,1.556f);
                Bolt(trail,shine,center+Up*3.17f,center+Up*2.138f,.043f);
            }
            if(chap==6) MoonPane(link,trail,center+Up*1.67f,-42,.911f);
            for(int j=0;j<11;j++)
                trail.Box(shine,P(-7.912f,.042f,20.301f+.731f*j),.146f,.019f,.307f);
            string title=chap==2?"潮退 · 航线":chap==3?"回风水轮":chap==5?"昨日灯影":"月下暗线";
            Label(link,P(-8.523f,3.316f,20.443f),title,2.347f);
            Label(link,P(-7.9f,3.287f,28.125f),title,2.247f,180);
            frame.Flush();
        }else{
            shut.Box(dye,east+P(0,1.576f,.716f),2.647f,2.963f,.151f);
            for(int k=0;k<6;k++){
                var pos=east+P((k-2.5f)*.367f,2.251f,.626f);
                trail.Stone(shine,pos,.072f,.144f,.07f);
            }
        }
        shut.Flush();link.Flush();trail.Flush();

        int level=chap-1;
        float order=Mathf.Ceil(level*.5f);
        var portal=P((level%2==0?-4:4)*order,0,16.63f-.42f*order*order);
        var ready=Keepsake(6+isle,"灯座 · "+district[isle]);var lit=Glow(ready);
        lit.Drum(shine,portal+Up*1.634f,.358f,.358f,.66f,8);
        Inlay(lit,shine,portal+Up*.043f,1.028f,.051f);
        lit.Flush();
        var home=Keepsake(12+isle,"修复 · "+relics[isle]);var halo=Glow(home);
        Inlay(halo,shine,portal+Up*1.894f,1.178f,.038f,true);
        for(int j=0;j<12;j++){
            var p=portal+Up*1.894f+Quaternion.Euler(0,0,30*j+15)*X*1.314f;
            halo.Stone(Cream,p,.044f,.072f,.039f);
        }
        halo.Flush();
        var b=Keepsake(isle,"余灯驿 · "+relics[isle]);var g=Glow(b);
        var hub=P(3.563f,.032f,9.642f);
        switch(chap){
            case 2:
                for(int j=0;j<3;j++)Inlay(b,j%2==0?Soot:Brass,hub+Up*(.002f*j),.68f-j*.109f,.043f);
                b.Pipe(Red,P(1.617f,.108f,9.243f),P(1.617f,.108f,10.735f),.129f,.129f,10);
                for(int s=-1;s<=1;s+=2)Pennant(b,P(s*4.393f,1.513f,2.639f),2.328f,dye,s==1?12:166);
                break;
            case 3:
                b.Box(0x237b84,P(0,-.615f,4),71,.23f,59);
                for(int j=0;j<193;j++)g.Box(0x82c6b3,P(R(-26,26),-.482f,R(-18,22)),R(.263f,2.382f),.014f,.069f,-8);
                for(int j=-4;j<=4;j++){
                    float x=j*1.682f;
                    b.Bar(Blue,P(x,-.467f,-3.433f),P(x*.91f,-.46f,-6.222f+x*x*.052f),.098f);
                }
                break;
            case 4:
                b.Drum(Brass,hub,.124f,.13f,.181f,8);
                b.Drum(Gold,hub+Up*.181f,.179f,.181f,.081f,8);
                for(int k=0;k<33;k++){
                    var p=P(4.471f+.33f*k,1.037f-.331f*Mathf.Sin(.095f*k),9.611f);
                    b.Ring(Slate,p,.191f,.039f,8,k%2==0);
                }
                break;
            case 5:
                var mirror=P(-3.032f,1.841f,4.569f);
                Disc(b,0x16405d,mirror,.716f);
                b.Ring(Gold,mirror,.736f,.037f,20,true);
                for(int s=-1;s<=1;s+=2){
                    var p=mirror+P(.243f*s,-.36f,-.05f);
                    b.Drum(Ink,p,.189f,.115f,.416f);
                    g.Stone(Cream,p+Up*.526f,.122f,.143f,.121f);
                    b.Bar(Brass,p+Up*.351f,mirror-Z*.195f,.09f);
                }
                Pulley(b,g,mirror-P(0,.08f,.281f),.213f);
                break;
            case 6:
                var mast=P(14.96f,0,9.611f);
                Pillar(b,g,mast,6.868f,.198f);
                Light(b,g,mast+Up*6.082f,1.288f);
                RopeCord(b,mast+Up*6.38f,P(4.381f,4.116f,9.614f),1.281f);
                for(int j=0;j<6;j++){
                    var a=P(5.361f+j*1.417f,3.881f+.156f*j,9.614f);
                    g.Stone(shine,a,.067f,.125f,.068f);
                }
                break;
            case 7:
                Disc(g,0xffda8c,P(0,13.91f,31),6.27f,48);
                for(int j=0;j<93;j++){
                    var p=P(R(-15,15),R(1.49f,12),R(11,20));
                    g.Stone(Cream,p,.04f,.092f,.04f);
                }
                break;
        }
        b.Flush();g.Flush();
    }
}
