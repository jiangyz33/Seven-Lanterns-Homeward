using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal static partial class LanternSculpt
{
    // A short-range, deterministic horizon test. Only faces in the same
    // animated joint can shade each other. This avoids a permanent shadow
    // across a raised wing or a changing weapon. No textures, lights,
    // physics, per-camera render passes or Udon behaviours are created.
    static Vector2[] Patina(List<V> pos,List<V> norms,List<int> indices)
    {
        int count=pos.Count;
        var result=new Vector2[count];
        var low=pos[0];var high=low;
        for(int i=0;i<count;i++){low=V.Min(low,pos[i]);high=V.Max(high,pos[i]);}
        float diag=(high-low).magnitude;
        if(diag<.0001f)throw new InvalidDataException("Flat sculpt bounds");
        int extent=Clamp(RoundToInt(Sqrt(count)*3.81f),96,416);
        int passes=30;
        var axis=(high+low)*.5f;
        float factor=(extent-4)/diag;
        float maxDistance=Min(.693f,diag*.277f)*factor;
        var proj=new V[count];
        var raster=new float[extent*extent];
        float[] total=new float[count],shadow=new float[count];
        for(int k=0;k<passes;k++)
        {
            float ny=(k+.5f)*2/passes-1;
            V dir=Rad(k*137.507764f,Sqrt(1-ny*ny),ny);
            var dx=Axis(dir,Y);var dy=V.Cross(dir,dx);
            for(int i=0;i<count;i++)
            {
                var p=(pos[i]-axis)*factor;
                proj[i]=P(V.Dot(p,dx)+extent*.5f,V.Dot(p,dy)+extent*.5f,V.Dot(p,dir)+extent);
            }
            Array.Clear(raster,0,raster.Length);
            for(int f=0;f<indices.Count;f+=3)
            {
                var a=proj[indices[f]];var b=proj[indices[f+1]];var c=proj[indices[f+2]];
                var ab=b-a;var ac=c-a;
                float area=ab.x*ac.y-ab.y*ac.x;
                if(Abs(area)<.028f)continue;
                float inv=1/area;
                int x0=Max(0,CeilToInt(Min(Min(a.x,b.x),c.x)));
                int y0=Max(0,CeilToInt(Min(Min(a.y,b.y),c.y)));
                int x1=Min(extent-1,FloorToInt(Max(Max(a.x,b.x),c.x)));
                int y1=Min(extent-1,FloorToInt(Max(Max(a.y,b.y),c.y)));
                for(int y=y0;y<=y1;y++)
                for(int x=x0;x<=x1;x++)
                {
                    float u=((x-a.x)*ac.y-(y-a.y)*ac.x)*inv;
                    float v=((y-a.y)*ab.x-(x-a.x)*ab.y)*inv;
                    if(u<0||v<0||u+v>1)continue;
                    float z=a.z+u*ab.z+v*ac.z;
                    int index=y*extent+x;
                    if(z>raster[index])raster[index]=z;
                }
            }
            for(int i=0;i<count;i++)
            {
                float weight=V.Dot(dir,norms[i]);
                if(weight<=.052f)continue;
                total[i]+=weight;
                V p=proj[i];
                int x=RoundToInt(p.x);int y=RoundToInt(p.y);
                float dz=raster[y*extent+x]-p.z;
                float bias=1.134f+.488f/Max(.16f,weight);
                if(dz>bias)shadow[i]+=weight*Clamp01((dz-bias)*.89f)*Clamp01(1-(dz-bias)/maxDistance);
            }
        }
        // Small folds are averaged along the existing surface. UV seams,
        // hinges and other adjacent sheets do not share filtered values.
        var sum=new float[count];var hits=new float[count];
        for(int i=0;i<count;i++)shadow[i]/=Max(1,total[i]);
        for(int i=0;i<indices.Count;i+=3)
        {
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            float value=shadow[a]+shadow[b]+shadow[c];
            sum[a]+=value;sum[b]+=value;sum[c]+=value;
            hits[a]+=3;hits[b]+=3;hits[c]+=3;
        }
        for(int i=0;i<count;i++)
            result[i]=new Vector2(Clamp01(Lerp(shadow[i],sum[i]/Max(1,hits[i]),.59f)),1);
        return result;
    }
}
