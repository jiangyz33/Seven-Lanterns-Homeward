using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

using UnityEngine.Rendering;
using Stopwatch=System.Diagnostics.Stopwatch;

internal static partial class LanternStudio
{
    // The comparison rig is kept outside the world. Only the shared mesh
    // changes across a pair. Camera, material slots and scene lighting match.
    sealed partial class Comparison : IDisposable
    {
        readonly Camera camera;
        readonly RenderTexture target;
        readonly Texture2D color;
        readonly int resolution;
        readonly GameObject stand;
        readonly List<MeshFilter> filters=new List<MeshFilter>();
        readonly List<Mesh> old=new List<Mesh>(),fresh=new List<Mesh>();
        readonly List<V> points=new List<V>();
        readonly List<LanternSculpt.Figure> source,upgrade;
        V middle;
        internal int batches,sourceTris,freshTris;
        public Comparison(Quest q,int pixels,int samples)
        {
            source=LanternSculpt.Models(q);upgrade=LanternSculpt.Models(q);
            Snapshots("Before",source,true);
            resolution=pixels;
            var go=new GameObject("Lantern Exam");
            camera=go.AddComponent<Camera>();camera.enabled=false;
            camera.nearClipPlane=.012f;camera.farClipPlane=180;
            camera.fieldOfView=31;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.102f,.147f,.176f);
            camera.useOcclusionCulling=false;
            camera.cullingMask=1<<31;camera.allowHDR=false;
            target=new RenderTexture(pixels,pixels,24,RenderTextureFormat.ARGB32){antiAliasing=samples};
            camera.targetTexture=target;
            color=new Texture2D(pixels,pixels,TextureFormat.RGB24,false);
            stand=new GameObject("Plinth");
        }
        public void Reset()
        {
            foreach(var f in filters)Object.DestroyImmediate(f.gameObject);
            filters.Clear();old.Clear();fresh.Clear();points.Clear();
            batches=0;sourceTris=0;freshTris=0;
        }
        public void Place(string key,V basePoint,float yaw=0)
        {
            var a=source.Single(o=>o.key==key);
            var b=upgrade.Single(o=>o.key==key);
            var shift=Matrix4x4.TRS(basePoint,Quaternion.Euler(0,yaw,0),V.one);
            sourceTris+=a.Faces();freshTris+=b.Faces();batches+=b.Draws();
            for(int i=0;i<a.parts.Count;i++)
            {
                var p=b.parts[i];var s=a.parts[i];
                var m=shift*p.toBody;
                var t=new GameObject(key+" "+p.kind);t.layer=31;
                t.transform.SetParent(stand.transform,false);
                t.transform.position=m.MultiplyPoint3x4(V.zero);
                t.transform.rotation=m.rotation;t.transform.localScale=m.lossyScale;
                filters.Add(t.AddComponent<MeshFilter>());old.Add(s.mesh);fresh.Add(p.mesh);
                var r=t.AddComponent<MeshRenderer>();r.sharedMaterials=p.palette;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                if(p.kind.StartsWith("extra"))continue;
                foreach(var v in s.mesh.vertices)points.Add(m.MultiplyPoint3x4(v));
                foreach(var v in p.mesh.vertices)points.Add(m.MultiplyPoint3x4(v));
            }
        }
        public void Choose(bool after)
        {
            var set=after?fresh:old;
            for(int j=0;j<filters.Count;j++)filters[j].sharedMesh=set[j];
        }
        public void Focus(float yaw,float pitch,float fill)
        {
            var a=points[0];var b=a;
            foreach(var p in points){a=V.Min(a,p);b=V.Max(b,p);}
            middle=(a+b)*.5f;
            V dir=Quaternion.Euler(-pitch,yaw,0)*V.forward;
            camera.transform.position=middle+dir;camera.transform.LookAt(middle);
            V u=camera.transform.right,v=camera.transform.up;
            float d=0,slope=Tan(camera.fieldOfView*Deg2Rad*.5f)*fill;
            foreach(var q in points)
            {
                V rel=q-middle;
                float bound=Max(Abs(V.Dot(rel,u)),Abs(V.Dot(rel,v)))/slope;
                d=Max(d,V.Dot(rel,dir)+bound);
            }
            camera.transform.position=middle+d*dir;
        }
        public void Render(bool full)
        {
            var prev=RenderTexture.active;
            camera.Render();
            RenderTexture.active=target;
            int pixels=full?resolution:1;
            color.ReadPixels(new Rect(0,0,pixels,pixels),0,0,false);
            RenderTexture.active=prev;
        }
        public void Write(string path)
        {
            Render(true);color.Apply(false);
            File.WriteAllBytes(path,color.EncodeToJPG(95));
        }
        public void Dispose()
        {
            Reset();
            camera.targetTexture=null;
            target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(color);
            Object.DestroyImmediate(camera.gameObject);Object.DestroyImmediate(stand);
            foreach(var f in source)foreach(var p in f.parts)Object.DestroyImmediate(p.mesh);
        }
    }
    public static void Gallery()
    {
        var q=Open();
        LanternSculpt.Verify(q);
        var path=Home+"Gallery/";Directory.CreateDirectory(path);
        using var stage=new Comparison(q,1080,4);
        var list=LanternSculpt.Models(q);
        foreach(var item in list)
        {
            stage.Reset();stage.Place(item.key,V.zero);
            foreach(int yaw in new[]{0,36,90,138,180})
            {
                stage.Focus(yaw,7,.877f);
                stage.Choose(false);stage.Write(path+item.key+"_"+yaw+"_old.jpg");
                stage.Choose(true);stage.Write(path+item.key+"_"+yaw+"_new.jpg");
            }
        }
        Debug.Log("SCULPT GALLERY PASS models="+list.Count+" pairs="+list.Count*5);
    }

    public static void Bench()
    {
        var q=Open();LanternSculpt.Verify(q);
        const int pixels=1440,msaa=4,n=33,reps=4;
        var output=new StringBuilder("Scene,Variant,SourceTris,UpgradeTris,Slots,MedianMs,P95Ms");
        for(int i=0;i<n;i++)output.Append(",Pass"+(i+1));
        output.AppendLine();
        var watch=new Stopwatch();
        using var stage=new Comparison(q,pixels,msaa);
        void Measure(string name,string[] keys,float spacing)
        {
            stage.Reset();
            for(int i=0;i<keys.Length;i++)
            {
                float offset=i-(keys.Length-1)*.5f;
                stage.Place(keys[i],new V(offset*spacing,0,-.39f*Abs(offset)),offset*-13);
            }
            stage.Focus(keys.Length==1?26:6,7,.861f);
            for(int i=0;i<16;i++){stage.Choose(i%2==0);stage.Render(false);}
            GC.Collect();
            var set=new[]{new double[n],new double[n]};
            for(int pass=0;pass<n;pass++)
            for(int j=0;j<2;j++)
            {
                int side=(pass+j)%2;
                stage.Choose(side==1);
                stage.Render(false);
                watch.Restart();
                for(int r=0;r<reps;r++)stage.Render(false);
                watch.Stop();
                set[side][pass]=watch.Elapsed.TotalMilliseconds/reps;
            }
            for(int side=0;side<2;side++)
            {
                string variant=side==0?"Before":"After";
                var ordered=set[side].OrderBy(v=>v).ToArray();
                double median=ordered[n/2],p95=ordered[CeilToInt(n*.95f)-1];
                string row=FormattableString.Invariant($"{name},{variant},{stage.sourceTris},{stage.freshTris},{stage.batches},{median:F4},{p95:F4}");
                Debug.Log("SCULPT COST "+row);
                output.Append(row);
                foreach(double value in set[side])output.Append(",").Append(value.ToString("F4",CultureInfo.InvariantCulture));
                output.AppendLine();
            }
        }
        for(int i=1;i<=7;i++)Measure("B"+i,new[]{"B"+i},0);
        Measure("Lake4",new[]{"F1","F2","F3","F5"},2.248f);
        Measure("Pass3",new[]{"S60","S62","S61"},2.346f);
        Measure("Night5",new[]{"N0","N1","N3","N2","N4"},2.286f);
        Measure("Dragon5",new[]{"N6","N6","N6","N6","N6"},2.572f);
        var first=Home+"Bench.csv";
        File.WriteAllText(first,output.ToString(),Encoding.UTF8);
        Debug.Log($"SCULPT BENCH PASS groups=11 pairs={n} reps={reps} pixels={pixels} msaa={msaa} device={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType}");
    }
}
