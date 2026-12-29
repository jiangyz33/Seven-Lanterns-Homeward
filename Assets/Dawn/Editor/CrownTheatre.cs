using UnityEditor;
using UnityEngine;
using System.IO;
using System;

public static partial class FoeArt
{
    static Transform Hidden(Transform parent, string label, Carving carving, Vector3 pos=default)
    {
        var o=Pivot(parent,label,pos);
        carving.Hang(o); o.gameObject.SetActive(false); return o;
    }

    // World-space telegraphs share a mesh between seats. Different silhouettes
    // communicate the escape option even if the viewer disables decorative FX.
    static void Theatre(Crown f)
    {
        Transform p=f.transform;
        f.surfaces=new Transform[9];f.ticks=new Transform[9];f.streaks=new Transform[6];
        if(f.id==0)
        {
            for(int k=0;k<9;k++) DrawDanger(f,k);
            for(int k=0;k<6;k++) f.streaks[k]=Hidden(p,"灯息 "+k,Resonance(k+2));
            var glint=new Carving();
            glint.Point(Light,Vector3.zero,.659f,.024f,.036f);
            glint.Point(White,Vector3.zero,.029f,.524f,.027f);
            glint.Rim(White,Vector3.zero,.141f,.019f);
            f.glint=Hidden(p,"锋鸣",glint);
            var bolt=new Carving();
            bolt.Gem(Ember,Vector3.zero,.24f,.24f,.24f);
            bolt.Rim(White,Vector3.zero,.293f,.025f);
            for(int j=0;j<5;j++) bolt.Point(Light,Polar(j*72,.242f),.052f,.246f,.043f,V(0,0,35));
            f.shot=Hidden(p,"流矢",bolt);
            var shock=new Carving();
            Band(shock,Light,0,360,1,.045f,48,true);
            Band(shock,White,0,360,.86f,.011f,48,false);
            for(int j=0;j<16;j++)shock.Point(j%2==0?Ember:Light,Polar(j*22.5f,.85f)+Vector3.up*.142f,
                .036f,.158f,.028f,V(11,j*22.5f,0));
            f.shock=Hidden(p,"回响",shock);
            var lightning=new Carving();
            for(int j=0;j<3;j++)
            {
                var a=Polar(j*120f,.127f);
                lightning.Twig(j==2?White:Violet,.116f,a,a+V(.37f,1.6f,-.31f),
                    a+V(-.45f,3f,.43f),a+V(.283f,3.38f,-.238f),a+V(-.327f,5.2f,.4f),a+V(0,8.5f,0));
            }
            f.lightning=Hidden(p,"裂雷",lightning);
            var fracture=new Carving();
            Band(fracture,Spirit,0,360,1,.05f,48,true);
            for(int j=0;j<8;j++)
            {
                var a=Polar(j*45f,.79f);
                fracture.Point(White,a+Vector3.up*.162f,.043f,.164f,.041f);
                fracture.Bar(Spirit,a,Polar(j*45f+.017f,.565f),.017f);
            }
            f.fracture=Hidden(p,"解甲",fracture);
            var link=new Carving();
            link.Twig(Violet,.037f,Vector3.zero,V(.06f,.085f,.25f),V(-.134f,.093f,.41f),V(.052f,-.068f,.49f),V(-.159f,.126f,.764f),Vector3.forward);
            f.tether=Hidden(p,"护甲电索",link);
        }
        else
        {
            Crown first=f.q.v.foes[0];
            for(int k=0;k<9;k++)
            {
                f.surfaces[k]=UnityEngine.Object.Instantiate(first.surfaces[k],p,false);
                f.ticks[k]=f.surfaces[k].GetChild(0);
            }
            for(int k=0;k<6;k++)f.streaks[k]=UnityEngine.Object.Instantiate(first.streaks[k],p,false);
            f.glint=UnityEngine.Object.Instantiate(first.glint,p,false);
            f.shot=UnityEngine.Object.Instantiate(first.shot,p,false);
            f.shock=UnityEngine.Object.Instantiate(first.shock,p,false);
            f.lightning=UnityEngine.Object.Instantiate(first.lightning,p,false);
            f.fracture=UnityEngine.Object.Instantiate(first.fracture,p,false);
            f.tether=UnityEngine.Object.Instantiate(first.tether,p,false);
        }
        var whole=new Carving();
        Band(whole,White,0,360,1.16f,.066f,48,false);
        Band(whole,Plum,0,360,1.01f,.041f,40,false);
        f.mirrorRing=Hidden(p,"实环",whole);
        for(int j=0;j<2;j++)
        {
            var ghost=Pivot(p,"缺影",Vector3.zero);
            f.echoes[j]=ghost;
            if(f.id>=2)
            {
                var cut=new Carving();
                Band(cut,Plum,0,360,1.16f,.064f,32,true);
                Band(cut,Silver,0,360,1.01f,.041f,32,true);
                cut.Hang(Pivot(ghost,"断环",Vector3.up*.092f));
                var clone=UnityEngine.Object.Instantiate(f.models[3],ghost,false);
                clone.gameObject.SetActive(true);
            }
            ghost.gameObject.SetActive(false);
        }
        f.gauge=Pivot(p,"斗志",Vector3.up*3);
        f.gauge.localScale=Vector3.one*(f.id==3 ? 1.95f : f.id==2 ? 1.32f:.94f);
        var bg=new Carving();
        bg.Quad(Ink,V(-.614f,-.061f,0),V(.614f,-.061f,0),V(.614f,.077f,0),V(-.614f,.077f,0));
        for(int j=-1;j<=1;j+=2)bg.Point(Light,V(.643f*j,0,0),.035f,.063f,.038f);
        bg.Hang(f.gauge);
        f.health=Bar(f.gauge,.031f,.045f,0x1ff7845);
        f.balance=Bar(f.gauge,-.029f,.024f,Light);
        f.gauge.gameObject.SetActive(false);
    }

    static void DrawDanger(Crown f,int k)
    {
        Transform surface=Pivot(f.transform,"起手 "+k,Vector3.zero);
        f.surfaces[k]=surface;
        f.ticks[k]=Pivot(surface,"收线",Vector3.up*.025f);
        var line=new Carving();var pulse=new Carving();
        if(k==0 || k==4)
        {
            float r=k==0?1f:8.65f, a=k==0?70:60;
            Band(line,Warning,-a,2*a,r,.032f*r,32,false);
            Band(line,Ember,-a,2*a,.91f*r,.011f*r,32,false);
            Band(pulse,White,-a,2*a,r,.014f*r,32,false);
            for(int j=-1;j<=1;j+=2)line.Bar(Ember,Vector3.zero,Polar(j*a,r),.012f*r);
            if(k==4)
                for(int j=-6;j<=6;j++)line.Bar(Warning,Polar(j*9,.71f),Polar(j*9,r*.91f),.039f);
            else
                for(int j=-5;j<=5;j++) line.Point(Light,Polar(j*12,.835f),.012f,.018f,.057f,V(0,j*12,0));
        }
        if(k==1 || k==7)
        {
            for(int s=-1;s<=1;s+=2)
            {
                line.Quad(Warning,V(s-.038f,0,0),V(s-.038f,0,1),V(s+.038f,0,1),V(s+.038f,0,0));
                pulse.Quad(White,V(s-.018f,0,0),V(s-.018f,0,1),V(s+.018f,0,1),V(s+.018f,0,0));
                for(int j=0;j<7;j++)
                {
                    float z=.018f+j/7f;
                    line.Quad(Ember,V(0,0,z+.061f),V(.59f*s,0,z),V(.59f*s,0,z+.021f),V(0,0,z+.083f));
                }
            }
            if(k==7)line.Quad(Light,V(-.023f,0,0),V(-.023f,0,1),V(.023f,0,1),V(.023f,0,0));
        }
        if(k==2 || k==6 || k==8)
        {
            Band(line,Warning,0,360,1,.04f,52,k!=8);
            Band(line,Ember,0,360,.776f,.019f,48,k!=8);
            Band(pulse,White,0,360,1,.018f,48,false);
            if(k==6)
            {
                line.Twig(White,.041f,V(-.06f,0,.56f),V(-.247f,0,0),V(.153f,0,0),V(-.135f,0,-.555f));
                for(int j=0;j<4;j++)line.Point(Violet,Polar(j*90f,.972f)+Vector3.up*.118f,.061f,.176f,.062f);
            }
            else if(k==8) Band(line,White,0,360,.315f,.021f,32,false);
            else for(int j=-1;j<=1;j+=2)line.Bar(White,V(-.328f,0,-.328f*j),V(.328f,0,.328f*j),.018f);
        }
        if(k==3)
        {
            Band(line,Warning,28,304,7.8f,.138f,72,false);
            Band(line,Ember,28,304,2.015f,.07f,52,false);
            for(int j=0;j<3;j++)Band(line,Warning,28,304,3.4f+j*1.49f,.068f,60,true);
            Band(pulse,White,28,304,7.8f,.058f,76,false);
            for(int s=-1;s<=1;s+=2)line.Bar(Spirit,Polar(s*28,1.95f),Polar(s*28,7.8f),.04f);
        }
        if(k==5)
        {
            for(int s=-1;s<=1;s+=2)
            {
                line.Bar(Warning,V(s*.84f,0,-8),V(s*.84f,0,8),.046f);
                line.Bar(Warning,V(-8,0,s*.84f),V(8,0,s*.84f),.046f);
                pulse.Bar(White,V(s*.84f,0,-8),V(s*.84f,0,8),.019f);
            }
            Band(line,Ember,0,360,.631f,.071f,24,true);
        }
        line.Hang(surface);pulse.Hang(f.ticks[k]);surface.gameObject.SetActive(false);
    }

    static Carving Resonance(int c)
    {
        int color=Thread(c);var a=new Carving();
        for(int j=0;j<12;j++)
        {
            float angle=j*30f;Vector3 p=Polar(angle,.641f);
            if(c==2)
            {
                Tooth(a,j%2==0?Silver:Gold,color,p,Polar(angle+48,.937f)+Vector3.up*.73f,.046f,.031f);
            }
            if(c==3)
            {
                a.Gem(Aqua,p+Vector3.up*(.34f+.168f*(j%3)),.049f,.167f,.057f);
                a.Gem(Spirit,p*1.318f+Vector3.up*(.785f+.091f*(j%4)),.033f,.084f,.033f);
            }
            if(c==4)
            {
                a.Twig(Flame,.041f,p*.19f,p*.63f,Polar(angle+12,.577f),Polar(angle,1));
                a.Gem(j%2==0?Rust:Coal,p+Vector3.up*(.179f+.106f*(j%4)),.065f,.141f,.075f,V(29,angle,0));
            }
            if(c==5)
                a.Point(j%2==0?Pearl:Plum,p+.46f*Vector3.up,.087f,.57f,.028f,V(26,angle,14));
            if(c==6)
                a.Twig(Violet,.034f,p*.4f,Polar(angle+17,.56f)+Vector3.up*.515f,p,Polar(angle,.973f)+Vector3.up*.269f);
            if(c==7)
            {
                a.Point(Light,p+.42f*Vector3.up,.104f,.419f,.045f,V(39,angle,0));
                a.Point(Ember,p*1.363f+Vector3.up*.943f,.037f,.079f,.038f);
            }
        }
        return a;
    }

    static AudioClip[] LastChimes(){return VoiceBank(true);}
    static AudioClip[] VoiceBank(bool final=false)
    {
        AudioClip[] result=new AudioClip[final?6:9];
        const int rate=24000;
        for(int i=0;i<result.Length;i++)
        {
            string path=Forge.PathRoot+(final?"KeeperNote":"CrownNote")+i+".wav";
            int n=(int)((final?(i==4?2.15:i==5?1.8:1.27):i==6?.33:i==8?1.81:1.08)*rate);
            var r=new System.Random(1631+i);
            using(var file=new BinaryWriter(File.Create(path)))
            {
                file.Write(0x46464952);file.Write(36+n*2);file.Write(0x45564157);
                file.Write(0x20746d66);file.Write(16);file.Write((short)1);file.Write((short)1);
                file.Write(rate);file.Write(rate*2);file.Write((short)2);file.Write((short)16);
                file.Write(0x61746164);file.Write(n*2);
                double filtered=0;
                for(int j=0;j<n;j++)
                {
                    double t=(double)j/rate, w=t*Math.PI*2;
                    double noise=r.NextDouble()*2-1;
                    filtered+=(noise-filtered)*.09;
                    double x;
                    switch(final?9+i:i)
                    {
                        // Rising surf, three blade sweeps, a six-tooth chime,
                        // three descending bells and a low sun with fifths.
                        case 9:
                            x=(filtered*3.6+Math.Sin(w*(121+99*t))*.49+Math.Sin(w*(180+149*t))*.3)*
                              Math.Sin(2.31*t);break;
                        case 10:
                            x=0;
                            for(int k=0;k<3;k++){
                                double s=t-.19*k;
                                if(s>=0)x+=(noise*.3+filtered*1.5+.52*Math.Sin(6.283*s*(560-330*s+114*k)))*
                                     Math.Exp(-5*s)*Math.Min(1,s*30);
                            }
                            break;
                        case 11:
                            x=0;
                            for(int k=0;k<6;k++){
                                double s=t-k*.147;
                                if(s>=0)x+=Math.Sin(6.283*s*392*Math.Pow(2,k/6.0))*.63*Math.Exp(-6*s);
                            }
                            break;
                        case 12:
                            x=0;
                            for(int k=0;k<3;k++){
                                double s=t-k*.21;
                                if(s>=0)x+=(.59*Math.Sin(6.283*s*(784-130*k-108*s))+.23*Math.Sin(6.283*s*(1571-251*k)))*Math.Exp(-3.3*s);
                            }
                            break;
                        case 13:
                            x=(Math.Sin(w*110)+.69*Math.Sin(w*165)+.51*Math.Sin(w*220)+.22*Math.Sin(w*(330+25*t)))*(.35+.2*t)
                              +1.7*filtered*t*Math.Sin(11*t*t);break;
                        case 14:
                            x=(1.33*Math.Sin(w*(60+95*Math.Exp(-8*t)))+filtered*3.5)*Math.Exp(-4*t)
                              +(.5*Math.Sin(w*330)+.38*Math.Sin(w*496)+.22*Math.Sin(w*661))*Math.Exp(-2.47*t);break;
                        case 0:x=(filtered*2.3+.47*Math.Sin(w*(613-171*t)))*Math.Sin(t*3.14);break;
                        case 1:x=Math.Sin(w*(172+317*t))*Math.Exp(-2*t)+.52*Math.Sin(w*621)*Math.Exp(-6*t);break;
                        case 2:x=(Math.Sin(w*116)+Math.Sin(w*168)+noise*.36)*Math.Exp(-4*t);break;
                        case 3:x=(Math.Sin(w*736)+Math.Sin(w*748)+.59*Math.Sin(w*1611))*Math.Exp(-4*t);break;
                        case 4:x=(1.6*filtered+.44*noise+Math.Sin(246*w))*Math.Exp(-3*t)*Math.Sin(73*t);break;
                        case 5:x=(Math.Sin(277*w)+.57*Math.Sin(415*w)+.49*Math.Sin(552*w))*Math.Exp(-2.75*t);break;
                        case 6:x=(Math.Sin(1174*w)+.58*Math.Sin(2498*w))*Math.Exp(-17*t);break;
                        case 7:x=(Math.Sin(w*(133-188*t))+2.3*filtered+.18*noise)*Math.Exp(-8*t);break;
                        default:x=(Math.Sin(w*369)+.74*Math.Sin(w*554)+Math.Sin(w*(738-2*t))*.44)*Math.Exp(-2.43*t);break;
                    }
                    file.Write((short)(27500*Math.Tanh(x)*Math.Min(1,t*871)*Math.Min(1,(n-j)/431.0)));
                }
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            result[i]=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        return result;
    }
}
