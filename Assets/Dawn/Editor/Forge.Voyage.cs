using UnityEngine;
using System;
using System.IO;
using UnityEditor;

public static partial class Forge
{
    static void Scores(Quest q)
    {
        var v=q.v;
        var board=Sheet(v.keeps[18].transform,"灯下 · 水尺",1300,96,.0027f,false);
        board.transform.position=new Vector3(3.6f,2.6f,10.54f);
        v.caption=Words(board,"",0,0,1300,96,53,"FFDF87",false);
        v.scores=new AudioClip[6];v.showers=new ParticleSystem[7];
        v.dusk=RenderSettings.skybox;
        v.dawn=Paint("First Morning","Dawn/Last sun");v.dawn.SetFloat("_Dawn",1);
        for(int i=0;i<7;i++)
        {
            Transform parent=i<6?v.roots[i]:q.camp;
            var ps=UnityEngine.Object.Instantiate(q.petals,parent);
            ps.transform.localPosition=new Vector3(0,7.86f,i<6?94:6);
            ps.name="灯火 · "+i;
            var main=ps.main;
            main.startColor=new ParticleSystem.MinMaxGradient(C("FFE59C"),C(new[]{"EAB750","78DBF9","F45423","FFA8DC","9EB3FF","FFBE6B","FFF5CA"}[i]));
            v.showers[i]=ps;
        }
        // Three related pitches make the return melody audible without requiring stereo.
        v.reeds=new AudioClip[3];
        for(int k=0;k<3;k++)
        {
            string file=PathRoot+"Reed"+k+".wav";
            const int sr=22050, samples=28224;
            double frequency=new[]{493.88,369.99,246.94}[k];
            using(var w=new BinaryWriter(File.Create(file))){
                w.Write(0x46464952);w.Write(36+samples*2);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);
                w.Write((short)1);w.Write((short)1);w.Write(sr);w.Write(sr*2);w.Write((short)2);w.Write((short)16);
                w.Write(0x61746164);w.Write(samples*2);
                for(int j=0;j<samples;j++){
                    double sum=0;
                    for(int bounce=0;bounce<3;bounce++){
                        double t=j/(double)sr-bounce*.192;
                        if(t<0)break;
                        double a=2*Math.PI*frequency*t+.032*Math.Sin(29*t);
                        double tone=Math.Sin(a)+.22*Math.Sin(2*a)+.065*Math.Sin(3.01*a);
                        sum+=tone*Math.Pow(.23,bounce)*(1-Math.Exp(-81*t))*Math.Exp(-3.55*t);
                    }
                    w.Write((short)(sum*18000*Math.Min(1,(samples-j)/890.0)));
                }
            }
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
            v.reeds[k]=AssetDatabase.LoadAssetAtPath<AudioClip>(file);
        }
        int[] scale={0,3,5,7,10,12,15,17,19,22};
        int[][] phrase={
            new[]{4,2,3,0,3,4,2,7,6,5,3,2,0,3,1,0},
            new[]{0,3,5,6,4,5,1,3,5,3,2,0,3,1,3,2},
            new[]{0,0,3,4,0,1,3,2,3,1,5,4,0,1,3,2},
            new[]{6,8,4,3,1,4,3,6,7,4,3,5,4,2,3,0},
            new[]{0,5,7,3,6,1,4,5,8,7,3,2,5,4,6,4},
            new[]{0,2,3,5,3,7,8,6,2,1,3,5,2,1,3,0}
        };
        const int rate=22050;
        for(int i=0;i<6;i++)
        {
            string path=PathRoot+"Harbor"+(i+2)+".wav";
            var rng=new System.Random(181+i);
            double beat=new[]{1.39,1.88,1.07,1.68,1.18,1.99}[i];
            double baseNote=new[]{185,146.832,110,220,138.59,196}[i];
            int n=(int)(rate*16*beat);double low=0;
            using(var writer=new BinaryWriter(File.Create(path)))
            {
                writer.Write(0x46464952);writer.Write(36+n*2);writer.Write(0x45564157);writer.Write(0x20746d66);writer.Write(16);
                writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
                writer.Write(0x61746164);writer.Write(n*2);
                for(int j=0;j<n;j++)
                {
                    double time=j/(double)rate;
                    int k=Math.Min(15,(int)(time/beat));
                    low=low*.986+(rng.NextDouble()-.5)*.014;
                    double sum=low*(i==0||i==1?.87:.36)*(.92+.48*Math.Sin(time*2));
                    for(int a=Math.Max(0,k-2);a<=k;a++)
                    {
                        double t=time-a*beat;
                        double hz=baseNote*Math.Pow(2,scale[phrase[i][a]]/12f);
                        sum+=.34*Bell(t,hz,i==2?3.6:1.32)+.18*Bell(t-beat*.57,hz*1.503,2.5);
                        if(a%4==0)sum+=.31*Bell(t,baseNote*.5,1.03);
                        if(i==2||i==4)sum+=.35*Math.Sin(2*Math.PI*(63+t*2)*t)*Math.Exp(-9*t);
                        if(i==3||i==5)sum+=.14*Bell(t-.176,hz*2,1.48);
                    }
                    writer.Write((short)(Math.Max(-1,Math.Min(1,sum))*29500*Math.Min(1,(n-j)/1500.0)));
                }
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            v.scores[i]=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
