using System;
using System.IO;
using UnityEngine;
using UnityEditor;

// Original pentatonic scores. Render notes through the loop point into the
// beginning of the clip, so that the bells ring out even at a measure boundary.
public static partial class Forge
{
    const int NightRate=24000;
    static AudioClip PressSong(string name,float[] sound,bool loop)
    {
        string path=PathRoot+name+".wav";
        using(var w=new BinaryWriter(File.Create(path)))
        {
            w.Write(0x46464952);w.Write(36+sound.Length*2);w.Write(0x45564157);
            w.Write(0x20746D66);w.Write(16);w.Write((short)1);w.Write((short)1);
            w.Write(NightRate);w.Write(NightRate*2);w.Write((short)2);w.Write((short)16);
            w.Write(0x61746164);w.Write(sound.Length*2);
            for(int i=0;i<sound.Length;i++)
            {
                double damp=loop?1:Math.Min(1,Math.Min(i/54.0,(sound.Length-1-i)/700.0));
                w.Write((short)(29900*Math.Tanh(sound[i]*1.46)*damp));
            }
        }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
    static void NightMusic(NightView v)
    {
        const double tau=Math.PI*2;
        var rng=new System.Random(181209);
        v.sounds=new AudioClip[9];v.scores=new AudioClip[3];
        double[] lengths={1.95,.72,.34,.83,1.12,1.69,1.3,.96,1.48};
        for(int k=0;k<9;k++)
        {
            var samples=new float[(int)(NightRate*lengths[k])];
            double lp=0,body=0;
            for(int i=0;i<samples.Length;i++)
            {
                double t=i/(double)NightRate;
                double hiss=rng.NextDouble()*2-1;
                lp=lp*.77+hiss*.23;body=body*.946+.054*lp;
                double crack=(hiss-lp)*Math.Exp(-t*68);
                double thud=Math.Sin(tau*(62*t+2.7*(1-Math.Exp(-36*t))))*Math.Exp(-13*t);
                double a=0;
                switch(k)
                {
                    case 0:a=Bell(t,147,1.8)+.34*Bell(t-.105,442,2.1)+.24*Bell(t-.22,660,2.6)+.39*body;break;
                    case 1:a=.64*Bell(t,988,5.7)+.52*Bell(t-.065,1480,6)+.3*crack;break;
                    case 2:a=thud+.62*crack+.29*Bell(t,214,21)+lp*Math.Exp(-t*35);break;
                    case 3:a=.74*thud+crack+.55*Bell(t,392,7.4)+.35*Bell(t-.024,1568,8.5)+.87*lp*Math.Exp(-7*t);break;
                    case 4:a=.42*thud+.45*Bell(t,587,4)+.45*Bell(t-.072,880,4)+.42*Bell(t-.158,1175,4)+1.33*lp*Math.Exp(-7*t);break;
                    case 5:a=.8*thud+.74*Bell(t,196,2)+.4*Bell(t-.074,392,2.3)+.38*Bell(t-.117,587,2.6)+.34*Bell(t-.173,784,3)
                        +(1.8*body+.8*lp)*Math.Exp(-t*4.7)+.19*Math.Sin(tau*(260*t+840*t*t))*Math.Exp(-t*9);break;
                    case 6:a=.48*Bell(t,523,2.8)+.51*Bell(t-.146,659,3)+.49*Bell(t-.24,784,3.2);break;
                    case 7:a=.74*Bell(t,97,3.4)+.63*Bell(t-.122,122,5)+Math.Sin(tau*(168*t-66*t*t))*.21*Math.Exp(-t*2.8)+lp*Math.Exp(-t*6);break;
                    case 8:a=.47*Bell(t,88,2)+.33*Bell(t-.051,176,2)+.96*body*Math.Exp(-t*1.2)
                        +Math.Sin(tau*(84*t+52*t*t))*Math.Exp(-3*t)*.4+.18*Bell(t-.31,494,4);break;
                }
                samples[i]=(float)a;
            }
            v.sounds[k]=PressSong("NightCue"+k,samples,false);
        }
        double[] roots={146.8324,123.4708,164.8138};
        int[][] phrases={
            new[]{0,2,4,5,7,5,4,2,3,1,2,4,6,7,4,2},
            new[]{5,7,6,4,1,2,0,1,2,4,5,1,2,0,-1,0},
            new[]{0,2,3,7,8,7,5,2,6,7,4,6,7,8,10,7}
        };
        int[] scale={0,2,5,7,9};
        for(int k=0;k<3;k++)
        {
            int beat=new[]{12000,14400,10800}[k];
            var mix=new float[64*beat];
            double Tone(int n){n+=10;return roots[k]*Math.Pow(2,(n/5-2)+scale[n%5]/12.0);}
            void Note(double start,double freq,double level,double duration,int voice)
            {
                int from=(int)(start*beat);
                int end=(int)(duration*NightRate);
                double drift=0;
                for(int a=0;a<end;a++)
                {
                    double t=a/(double)NightRate,x=a/(double)end;
                    double p=t*tau*freq;
                    double levelNow=level*Math.Min(1,(1-x)*12);
                    double signal=0;
                    if(voice==0)
                    {
                        double vib=Math.Sin(t*31)*.133*Math.Min(1,3*t);
                        signal=Math.Sin(Math.PI*x)*(.43*Math.Sin(p+vib)+.4*Math.Sin(p*1.004)+.14*Math.Sin(p*2+.6*vib));
                    }
                    else if(voice==1)
                    {
                        signal=(.62*Math.Sin(p)+.22*Math.Sin(2.007*p)+.14*Math.Sin(3.01*p)+.15*Math.Sin(5.03*p)*Math.Exp(-15*t))*Math.Exp(-4*x)*Math.Min(1,t*320);
                    }
                    else if(voice==2)
                    {
                        signal=Bell(t,freq,4.1/duration);
                    }
                    else
                    {
                        drift=drift*.65+.35*(rng.NextDouble()*2-1);
                        signal=(.73*Math.Sin(p+11*(1-Math.Exp(-25*t)))+.25*Math.Sin(p*1.6)+drift*Math.Exp(-43*t))*Math.Exp(-6*x)*Math.Min(1,t*380);
                    }
                    mix[(from+a)%mix.Length]+=(float)(levelNow*signal);
                }
            }
            for(int bar=0;bar<16;bar++)
            {
                int d=phrases[k][bar],root=phrases[k][bar-bar%4],at=bar*4;
                if(bar%2==0)
                {
                    Note(at,Tone(root-5),.215,5.4,0);
                    Note(at+.11,Tone(root-2)*.996,.13,5.12,0);
                }
                Note(at,Tone(d+5),.31,1.89,1);
                Note(at+.72,Tone(d+5),.072,1.96,2);
                Note(at+1.5,Tone(d+2),.19,1.63,1);
                Note(at+2.5,Tone(d+4),.24,1.8,1);
                if(bar%4!=3)Note(at+3.5,Tone(d+5),.145,1.56,2);
                if(k!=1||bar%2==0)Note(at,roots[k]*.45,.41,.78,3);
                Note(at+2,roots[k]*.77,.25,.6,3);
                if(k==2||bar%4==2)Note(at+2.75,roots[k]*.89,.155,.43,3);
                if(k==2)Note(at+3.5,roots[k]*.51,.23,.59,3);
                if(bar%4==3)
                {
                    for(int i=0;i<5;i++)Note(at+2+i*.25,Tone(d+3+i),.159-i*.014,1.8,2);
                }
            }
            v.scores[k]=PressSong("NightShore"+k,mix,true);
        }
    }
}
