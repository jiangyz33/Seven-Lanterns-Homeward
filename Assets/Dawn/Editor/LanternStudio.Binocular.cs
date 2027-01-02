using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using UnityEngine;
using V=UnityEngine.Vector3;
using Stopwatch=System.Diagnostics.Stopwatch;

// A repeatable pair of ordinary cameras. Measures both renders and the
// synchronization readbacks, separate from the game and from headset timing.
internal static partial class LanternStudio
{
    sealed partial class Comparison
    {
        V leftEye,rightEye;
        public void Eyes(float angle)
        {
            camera.fieldOfView=90;
            camera.nearClipPlane=.05f;
            Focus(angle,7,.81f);
            V middleEye=camera.transform.position;
            V baseline=.032f*camera.transform.right;
            leftEye=middleEye-baseline;
            rightEye=middleEye+baseline;
        }
        public void DrawPair()
        {
            camera.transform.position=leftEye;Render(false);
            camera.transform.position=rightEye;Render(false);
        }
    }
    public static void Binocular()
    {
        var q=Open();LanternSculpt.Verify(q);
        const int pixels=1920,msaa=4,n=35,reps=4;
        var output=new StringBuilder("Scene,Variant,OriginalTriangles,RevisedTriangles,Slots,PairMedianMs,PairP95Ms");
        for(int pass=1;pass<=n;pass++)output.Append(",Pass"+pass);
        output.AppendLine();
        using var stage=new Comparison(q,pixels,msaa);
        var clock=new Stopwatch();
        void Measure(string name,string[] keys,float spacing)
        {
            stage.Reset();
            for(int i=0;i<keys.Length;i++)
            {
                float step=i-.5f*(keys.Length-1);
                stage.Place(keys[i],new V(spacing*step,0,-.39f*Mathf.Abs(step)),-13*step);
            }
            float yaw=keys.Length==1?26:6;
            stage.Eyes(yaw);
            for(int p=0;p<16;p++){stage.Choose(p%2==0);stage.DrawPair();}
            GC.Collect();
            var set=new[]{new double[n],new double[n]};
            for(int p=0;p<n;p++)
            {
                // The two versions take turns going first at the same yaw.
                stage.Eyes(yaw+4*(p%7-3));
                for(int j=0;j<2;j++)
                {
                    int side=(p+j)&1;
                    stage.Choose(side==1);
                    stage.DrawPair();
                    clock.Restart();
                    for(int r=0;r<reps;r++)stage.DrawPair();
                    clock.Stop();
                    set[side][p]=clock.Elapsed.TotalMilliseconds/reps;
                }
            }
            for(int j=0;j<2;j++)
            {
                var order=set[j].OrderBy(x=>x).ToArray();
                string label=j==0?"Before":"After";
                string line=FormattableString.Invariant($"{name},{label},{stage.sourceTris},{stage.freshTris},{stage.batches},{order[n/2]:F4},{order[Mathf.CeilToInt(n*.95f)-1]:F4}");
                output.Append(line);
                foreach(double ms in set[j])output.Append(",").Append(ms.ToString("F4",CultureInfo.InvariantCulture));
                output.AppendLine();
                Debug.Log("SCULPT PAIR "+line);
            }
        }
        for(int i=1;i<=7;i++)Measure("B"+i,new[]{"B"+i},0);
        Measure("Lake4",new[]{"F1","F2","F3","F5"},2.248f);
        Measure("Pass3",new[]{"S60","S62","S61"},2.346f);
        Measure("Night5",new[]{"N0","N1","N3","N2","N4"},2.286f);
        Measure("Dragon5",new[]{"N6","N6","N6","N6","N6"},2.572f);
        File.WriteAllText(Home+"Binocular.csv",output.ToString(),new UTF8Encoding(true));
        Debug.Log($"SCULPT BINOCULAR PASS scenes=11 pairs={n} reps={reps} yaw=7 pixels={pixels} msaa={msaa} baselineMm=64 device={SystemInfo.graphicsDeviceName}");
    }
}
