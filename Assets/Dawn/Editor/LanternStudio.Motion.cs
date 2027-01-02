using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Paired turntable for the comparison film. The exact same camera follows
// both casts. Pre-fit its path to the union, so a new wing cannot get cropped.
internal static partial class LanternStudio
{
    sealed partial class Comparison
    {
        public void Orbit(string folder,int frames,float first,float last,float lift)
        {
            Directory.CreateDirectory(folder);
            var directions=new V[frames];var limit=new float[frames];var rail=new float[frames];
            for(int i=0;i<frames;i++)
            {
                float t=i/(frames-1f);
                float yaw=Lerp(first,last,.46f*t+.54f*SmoothStep(0,1,t));
                float pitch=lift+4.8f*Sin(PI*t);
                Focus(yaw,pitch,.911f);
                V offset=camera.transform.position-middle;
                directions[i]=offset.normalized;limit[i]=offset.magnitude;
            }
            // A symmetric envelope anticipates wide poses and smooths the move
            // over a full second without moving in on a narrow side view.
            float far=limit.Max(),pad=far*.027f;
            for(int i=0;i<frames;i++)
            {
                float d=far*.721f;
                for(int j=0;j<frames;j++)d=Max(d,limit[j]-far*Abs(i-j)*.0042f);
                rail[i]=d+pad;
            }
            float previous=Shader.GetGlobalFloat(AirTime);
            try
            {
                for(int i=0;i<frames;i++)
                {
                    float d=0,sum=0;
                    for(int k=-15;k<=15;k++)
                    {
                        float weight=16-Abs(k);
                        d+=weight*rail[Clamp(i+k,0,frames-1)];sum+=weight;
                    }
                    camera.transform.position=middle+directions[i]*(d/sum);
                    camera.transform.LookAt(middle);
                    string tag=i.ToString("D4")+".jpg";
                    // An editor orbit renders as fast as it can. Sample the same 30 Hz
                    // clock as the film so secondary movement never depends on GPU load.
                    Shader.SetGlobalFloat(AirTime,1+i/30f);
                    Choose(false);Write(folder+"/old"+tag);
                    Choose(true);Write(folder+"/new"+tag);
                }
            }
            finally{Shader.SetGlobalFloat(AirTime,previous);}
        }
    }
    public static void Motion()=>MotionStudy(false);
    public static void CaptainMotion()=>MotionStudy(true);
    static void MotionStudy(bool captains)
    {
        var q=Open();LanternSculpt.Verify(q);
        string path=Home+(captains?"CaptainMotion/":"Motion/");Directory.CreateDirectory(path);
        var summary=new StringBuilder("Key,Frames,YawStart,YawEnd,Elevation\n");
        using var stage=new Comparison(q,1080,4);
        int frames=0;
        void Take(string key,int count,float a,float b,float elevation)
        {
            stage.Reset();stage.Place(key,V.zero);
            stage.Orbit(path+key,count,a,b,elevation);frames+=count;
            summary.AppendLine(FormattableString.Invariant($"{key},{count},{a},{b},{elevation}"));
            Debug.Log("SCULPT ORBIT "+key+" pairs="+count);
        }
        if(captains)
        {
            // Each orbit ends on or near the front for a cut to the
            // same silhouette at the beginning of a real encounter.
            Take("S22",108,157,-12,4);
            Take("S32",108,-165,7,9);
            Take("S42",108,172,-14,4);
            Take("S52",108,-132,12,7);
            Take("S62",108,153,-8,5);
            Take("S72",108,-147,8,7);
        }
        else
        {
            Take("B1",120,-4,110,4);
            Take("F3",60,7,67,6);
            Take("F5",60,89,12,6);
            Take("N6",60,1,75,4);
            Take("N0",60,99,12,6);
            Take("B2",120,10,134,8);
            Take("B3",120,116,-6,3);
            Take("B4",108,151,13,7);
            Take("B5",108,-132,-5,5);
            Take("B6",108,3,126,5);
            Take("B7",108,111,-6,5);
        }
        File.WriteAllText(path+"Track.csv",summary.ToString(),Encoding.UTF8);
        Debug.Log((captains?"SCULPT CAPTAIN MOTION PASS pairs=":"SCULPT MOTION PASS pairs=")+frames);
    }
}
