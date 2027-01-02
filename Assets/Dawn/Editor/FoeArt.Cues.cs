using UnityEditor;
using UnityEngine;
using System.IO;
using System;

public static partial class FoeArt
{
    // A chevron line, solid fan and broken circles have different outlines
    // even without colour. Their unit lengths match the contact tests.
    static Vector3 Polar(float theta,float r) => V(Mathf.Sin(theta*Mathf.Deg2Rad)*r,0,Mathf.Cos(theta*Mathf.Deg2Rad)*r);
    static void Band(Carving c,int color,float angle,float sweep,float r,float thickness,int steps,bool dashed)
    {
        for(int i=0;i<steps;i++)
        {
            if(dashed && i%4==3) continue;
            float a=angle+sweep*i/steps,b=angle+sweep*(i+1)/steps;
            c.Quad(color,Polar(a,r-thickness),Polar(a,r),Polar(b,r),Polar(b,r-thickness));
        }
    }

    static void CreateMagic(GroveFoe f)
    {
        var pivot=f.transform;
        bool buds=f.id==2 || f.id==4;
        int shapes=buds?5:f.id==3 || f.id==5?4:3;
        f.warnings=new Transform[shapes]; f.timers=new Transform[shapes];
        f.seeds=new Transform[buds?2:0];f.splashes=new Transform[buds?2:0];
        for(int i=0;i<shapes;i++)
        {
            var anchor=Pivot(pivot,"危险边界 "+i,Vector3.zero);
            f.warnings[i]=anchor; f.timers[i]=Pivot(anchor,"收束",V(0,.014f,0));
            var line=new Carving(); var pulse=new Carving();
            if(i==0)
            {
                Band(line,Warning,-70,140,1,.024f,24,false);
                Band(line,Ember,-70,140,.91f,.01f,24,false);
                Band(pulse,White,-70,140,1,.014f,24,false);
                for(int j=-1;j<=1;j+=2) line.Bar(Ember,Vector3.zero,Polar(70*j,1),.013f);
                for(int j=-5;j<=5;j++) line.Bar(Warning,Polar(12*j,.848f),Polar(12*j,.951f),.003f,.014f,4);
            }
            if(i==1)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    line.Quad(Warning,V(j-.029f,0,0),V(j-.029f,0,1),V(j+.029f,0,1),V(j+.029f,0,0));
                    pulse.Quad(White,V(j-.019f,0,0),V(j-.019f,0,1),V(j+.019f,0,1),V(j+.019f,0,0));
                    for(int k=0;k<6;k++)
                    {
                        float z=k/6f+.03f;
                        if(j<0) line.Quad(Ember,V(0,0,z+.06f),V(0,0,z+.081f),V(-.52f,0,z+.021f),V(-.52f,0,z));
                        else line.Quad(Ember,V(.52f,0,z),V(.52f,0,z+.021f),V(0,0,z+.081f),V(0,0,z+.06f));
                    }
                }
            }
            if(i==3 && !buds)
            {
                const float inside=1.35f/3.65f;
                Band(line,Warning,0,360,1,.033f,64,false);
                Band(line,Spirit,0,360,inside+.014f,.014f,56,false);
                Band(pulse,White,0,360,1,.02f,64,true);
                for(int k=0;k<24;k++)
                {
                    float a=k*15f;
                    line.Tri(Ember,Polar(a-2.1f,.964f),Polar(a,.65f),Polar(a+2.1f,.964f));
                    line.Tri(Warning,Polar(a-2f,.41f),Polar(a+2f,.41f),Polar(a,.58f));
                }
            }
            if(i==2 || i>2 && buds)
            {
                Band(line,Warning,0,360,1,.047f,56,true);
                Band(line,Ember,0,360,.8f,.016f,48,true);
                Band(line,Ember,0,360,.56f,.014f,40,true);
                Band(pulse,White,0,360,1,.023f,56,false);
                for(int j=-1;j<=1;j+=2) line.Bar(White,V(-.24f,0,-.24f*j),V(.24f,0,.24f*j),.018f);
            }
            line.Hang(anchor); pulse.Hang(f.timers[i]); anchor.gameObject.SetActive(false);
        }

        f.flare=Pivot(f.head,"接触星芒",V(0,.31f,f.id==6?.86f:.346f));
        var glint=new Carving();
        glint.Point(White,Vector3.zero,.043f,.426f,.038f);
        glint.Point(Light,Vector3.zero,.51f,.033f,.04f);
        glint.Rim(White,Vector3.zero,.176f,.01f);
        glint.Hang(f.flare);

        f.twin=Pivot(f.head,"双响",V(0,1.071f,.164f));
        var pair=new Carving();
        for(int s=-1;s<=1;s+=2) pair.Point(Ember,V(s*.295f,0,0),.11f,.242f,.126f);
        pair.Hang(f.twin);

        f.slam=Pivot(pivot,"冲击",Vector3.zero);
        var shock=new Carving();
        Band(shock,Light,0,360,1,.046f,48,true);
        for(int j=0;j<12;j++)
            shock.Point(j%3==0?Light:Ember,Polar(j*30,.73f)+V(0,.167f,0),.039f,.24f,.034f,V(51,j*30,0));
        shock.Hang(f.slam);

        f.bolt=Pivot(pivot,"孢子",Vector3.zero);
        var orb=new Carving();
        orb.Gem(Ember,Vector3.zero,.18f,.18f,.18f);
        orb.Rim(White,Vector3.zero,.237f,.015f);
        for(int j=0;j<5;j++) orb.Point(Light,Polar(j*72,.217f),.038f,.114f,.038f);
        orb.Hang(f.bolt);
        if(buds)for(int j=0;j<2;j++)
        {
            f.seeds[j]=UnityEngine.Object.Instantiate(f.bolt,pivot,false);
            f.splashes[j]=UnityEngine.Object.Instantiate(f.slam,pivot,false);
            f.seeds[j].localScale=Vector3.one*.72f;
            f.seeds[j].gameObject.SetActive(false);f.splashes[j].gameObject.SetActive(false);
        }

        f.panel=Pivot(pivot,"体力与架势",V(0,2.22f,0));
        f.panel.localScale=Vector3.one*(f.id==6 ? 1.85f : f.id==3 ? 1.36f : .95f);
        var bg=new Carving();
        bg.Quad(Ink,V(-.613f,-.063f,0),V(.613f,-.063f,0),V(.613f,.074f,0),V(-.613f,.074f,0));
        for(int s=-1;s<=1;s+=2) bg.Point(Light,V(s*.63f,0,0),.036f,.065f,.025f);
        bg.Hang(f.panel);
        f.healthBar=Bar(f.panel,.031f,.045f,0x1ff7544);
        f.poiseBar=Bar(f.panel,-.027f,.021f,Light);
        f.flare.gameObject.SetActive(false); f.twin.gameObject.SetActive(false);
        f.slam.gameObject.SetActive(false); f.bolt.gameObject.SetActive(false); f.panel.gameObject.SetActive(false);
    }

    static Transform Bar(Transform p,float y,float h,int rgb)
    {
        var t=Pivot(p,"余量",V(.59f,y,.008f));
        var c=new Carving();
        c.Quad(rgb,V(-1.18f,-h*.5f,0),V(0,-h*.5f,0),V(0,h*.5f,0),V(-1.18f,h*.5f,0));
        c.Hang(t);
        return t;
    }

    // Synthesize mono PCM at scene creation. Inharmonic bronze, drum skin,
    // kicked-up grit and a descending pair of bells share a pitch family.
    static AudioClip[] ForgeChimes()
    {
        AudioClip[] clips=new AudioClip[4];
        const int rate=24000;
        for(int i=0;i<4;i++)
        {
            string path="Assets/Dawn/World/GroveCue"+i+".wav";
            var rng=new System.Random(i+932);
            int count=(int)((i==3 ? 1.75 : .74)*rate);
            using(var file=new BinaryWriter(File.Create(path)))
            {
                file.Write(0x46464952);file.Write(36+count*2);file.Write(0x45564157);
                file.Write(0x20746d66);file.Write(16);file.Write((short)1);file.Write((short)1);
                file.Write(rate);file.Write(2*rate);file.Write((short)2);file.Write((short)16);
                file.Write(0x61746164);file.Write(count*2);
                double low=0;
                for(int j=0;j<count;j++)
                {
                    double t=(double)j/rate,w=t*Math.PI*2,noise=rng.NextDouble()*2-1;
                    low+=(noise-low)*.108;
                    double v;
                    if(i==0) v=(Math.Sin(w*992)+.37*Math.Sin(w*2147)+.27*Math.Sin(w*4061))*Math.Exp(-9*t);
                    else if(i==1) v=(Math.Sin(w*(218-127*t))+.6*Math.Sin(151*w)+low*.66)*Math.Exp(-5*t);
                    else if(i==2) v=(Math.Sin(w*(92-75*t))+low*2.6+noise*.31)*Math.Exp(-10*t);
                    else v=(Math.Sin(w*330)+.54*Math.Sin(w*494)+Math.Sin(w*663)*.36+noise*.34*Math.Exp(-8*t))*Math.Exp(-2.1*t);
                    file.Write((short)(Math.Tanh(v)*24700*Math.Min(1,t*1333)*Math.Min(1,(count-j)/512.0)));
                }
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            clips[i]=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        return clips;
    }
}

