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

// Project only a square around the existing lamp. Compare the unlit
// diamond's coverage with and without all the other opaque surfaces.
// This is independent of the player's exposure, anti-aliasing and bloom.
internal static partial class LanternStudio
{
    const int Side=128;
    sealed class Shell
    {
        public string slot;
        public bool lamp;
        public V[] points;
        public int[] index;
        public Shell(LanternSculpt.Piece part)
        {
            slot=part.kind;lamp=slot=="core";
            var m=part.mesh;
            points=m.vertices.Select(part.toBody.MultiplyPoint3x4).ToArray();
            index=lamp?m.GetTriangles(m.subMeshCount-1):m.triangles;
        }
    }
    static void Project(Shell s,V camera,V forward,V horiz,V up,float focus,float[] depth)
    {
        var projected=new V[s.points.Length];
        for(int i=0;i<s.points.Length;i++)
        {
            V rel=s.points[i]-camera;
            float d=V.Dot(rel,forward);
            float z=d>.01f?1/d:0;
            projected[i]=new V(V.Dot(rel,horiz)*focus*z+Side*.5f,
                V.Dot(rel,up)*focus*z+Side*.5f,z);
        }
        for(int i=0;i<s.index.Length;i+=3)
        {
            V a=projected[s.index[i]],b=projected[s.index[i+1]],c=projected[s.index[i+2]];
            if(a.z<=0||b.z<=0||c.z<=0)continue;
            int x0=Max(0,CeilToInt(Min(Min(a.x,b.x),c.x))),x1=Min(Side-1,FloorToInt(Max(Max(a.x,b.x),c.x)));
            if(x0>x1)continue;
            int y0=Max(0,CeilToInt(Min(Min(a.y,b.y),c.y))),y1=Min(Side-1,FloorToInt(Max(Max(a.y,b.y),c.y)));
            if(y0>y1)continue;
            V ab=b-a,ac=c-a;
            float area=ab.x*ac.y-ab.y*ac.x;
            if(Abs(area)<.0001f)continue;
            float inv=1/area;
            for(int y=y0;y<=y1;y++)
            for(int x=x0;x<=x1;x++)
            {
                float u=((x-a.x)*ac.y-(y-a.y)*ac.x)*inv;
                float v=((y-a.y)*ab.x-(x-a.x)*ab.y)*inv;
                if(u<0||v<0||u+v>1)continue;
                int slot=y*Side+x;
                float d=a.z+u*ab.z+v*ac.z;
                if(d>depth[slot])depth[slot]=d;
            }
        }
    }

    internal static void Visibility(string label,List<LanternSculpt.Figure> figs)
    {
        var result=new StringBuilder("Key,Eye,Distance,Yaw,Alone,Seen,Percent,Occluder\n");
        int n=0;
        foreach(var f in figs)
        {
            var p=f.parts.FirstOrDefault(piece=>piece.kind=="core");
            if(p==null)continue;
            var center=p.toBody.MultiplyPoint3x4(p.mesh.bounds.center);
            var span=p.mesh.bounds.size.y*p.toBody.lossyScale.y;
            var all=f.parts.Where(x=>x.kind!="halo"&&!x.kind.StartsWith("extra"))
              .Select(x=>new Shell(x)).ToList();
            var lamp=all.Single(x=>x.lamp);
            foreach(float h in new float[]{1.05f,1.6f,2.05f})
            foreach(float distance in new float[]{f.key[0]=='B'?2.8f:1.65f,f.key[0]=='B'?6:3.7f})
            foreach(int angle in new int[]{-42,-22,0,22,42})
            {
                var camera=new V(0,h,0)+Quaternion.AngleAxis(angle,V.up)*V.forward*distance;
                var look=center-camera;V axis=look.normalized;
                var right=V.Cross(V.up,axis).normalized;
                var up=V.Cross(axis,right).normalized;
                var focus=Side*look.magnitude/(span*1.28f);
                var glow=new float[Side*Side];var surface=new float[Side*Side];
                Project(lamp,camera,axis,right,up,focus,glow);
                string block="";int worst=0;
                var tile=new float[Side*Side];
                foreach(var body in all)
                {
                    if(body==lamp)continue;
                    Array.Clear(tile,0,tile.Length);
                    Project(body,camera,axis,right,up,focus,tile);
                    int hit=0;
                    for(int v=0;v<tile.Length;v++)
                    {
                        if(tile[v]>surface[v])surface[v]=tile[v];
                        if(glow[v]>0&&tile[v]>glow[v]+.000001f)hit++;
                    }
                    if(hit>worst){block=body.slot;worst=hit;}
                }
                int solo=0,live=0;
                for(int i=0;i<glow.Length;i++)if(glow[i]>0)
                {
                    solo++;
                    if(glow[i]+.000001f>=surface[i])live++;
                }
                if(solo<16)throw new InvalidDataException("Lamp measurement "+f.key);
                result.AppendLine(FormattableString.Invariant($"{f.key},{h:F2},{distance:F2},{angle},{solo},{live},{100f*live/solo:F2},{block}"));
                n++;
            }
        }
        if(n!=930)throw new InvalidDataException("Lamp count "+n);
        Directory.CreateDirectory(Home+label);
        File.WriteAllText(Home+label+"/Visibility.csv",result.ToString(),Encoding.UTF8);
        Debug.Log("SCULPT LAMPS PASS "+label+" samples="+n);
    }
    public static void Trial()
    {
        var models=LanternSculpt.Models(Open());
        string[] request=File.ReadAllLines(Home+"Preview.txt");
        LanternSculpt.ShapeAll(models,null,false);
        Visibility(request[0],models);
        Plates(request[0],models,new HashSet<string>(request.Skip(1)));
    }
    public static void Measure()
    {
        var models=LanternSculpt.Models(Open());
        Visibility(models[0].parts[0].mesh.name.EndsWith(LanternSculpt.Mark)?"After":"Before",models);
        int changed=LanternSculpt.ShapeAll(models,null,false);
        if(changed>0)
        {
            string request=File.ReadAllLines(Home+"Preview.txt")[0];
            Visibility(request,models);
        }
    }
}
