using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Phase-locked comparisons for the small amount of secondary motion.
// No extra cameras, controls or global parameter changes ship with the scene.
internal static partial class LanternStudio
{
    const string AirTime="_DawnStudyPhase";
    static readonly string[] Threads={"B1.head","B2.hem","B3.l","B3.r","B4.body",
        "B5.hem","B6.body","B7.hem","B7.l","F2.tuft","F4.tuft","N0.tail","N6.tail"};

    internal static V Breeze(V p,Vector4 data,float rate,float t)
    {
        if(rate<1.25f)return p;
        if(rate<10)return p+(V)data*Sin(rate*t+data.w);
        if(rate>=30)
        {
            float k=data.x*Sin((rate-30)*t+data.w),cos=Sqrt(1-k*k);
            return new V(cos*p.x-k*p.y,k*p.x+cos*p.y,p.z);
        }
        if(rate>=20)
        {
            float k=.09f*Sin((rate-20)*t+data.w),cos=Sqrt(1-k*k);
            V axis=new V(data.x,0,data.z).normalized,r=p-(V)data;
            return (V)data+cos*r+k*V.Cross(axis,r)+(1-cos)*V.Dot(axis,r)*axis;
        }
        float s=.115f*Sin((rate-10)*t+data.w),c=Sqrt(1-s*s);
        V d=p-(V)data;
        return new V(p.x,data.y+c*d.y-s*d.z,data.z+s*d.y+c*d.z);
    }
    internal static void Bend(Mesh mesh,V[] positions,float seconds)
    {
        if(!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3)||
            !mesh.name.EndsWith(LanternSculpt.Mark,StringComparison.Ordinal))return;
        var data=new List<Vector4>(positions.Length);
        mesh.GetUVs(3,data);
        var light=mesh.uv3;
        for(int i=0;i<positions.Length;i++)
            positions[i]=Breeze(positions[i],data[i],light[i].y,seconds);
    }
    internal static void CheckBreeze(List<LanternSculpt.Figure> figures,bool details)
    {
        if(details)Directory.CreateDirectory(Home);
        var csv=new StringBuilder("Key,Part,Vertices,Moving,Hinges,Frames,MaxOffset,MaxStep,MaxStretch,MinLengthRatio,Escaped,Switched\n");
        var found=new List<string>();
        var invalidData=new List<string>();
        int moving=0,hinges=0,vertices=0,frames=details?120:1;
        foreach(var item in figures)
        foreach(var part in item.parts)
        {
            Mesh mesh=part.mesh;
            string key=item.key+"."+part.kind;
            bool marked=Threads.Contains(key);
            if(!marked)
            {
                if(mesh.name.EndsWith(LanternSculpt.Mark,StringComparison.Ordinal)&&
                    mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3))
                    throw new InvalidDataException("Unexpected travel field "+key);
                continue;
            }
            found.Add(key);
            var local=mesh.vertices;
            var flow=new List<Vector4>();
            mesh.GetUVs(3,flow);
            var light=mesh.uv3;var cloth=mesh.uv;
            if(flow.Count!=local.Length||light.Length!=local.Length||part.kind=="core")
                throw new InvalidDataException("Missing travel "+key);
            var active=new List<int>();
            int hook=0;
            for(int i=0;i<local.Length;i++)
            {
                float rate=light[i].y;var d=flow[i];
                if(rate==1)
                {
                    if(d!=Vector4.zero)throw new InvalidDataException("Unmarked motion "+key);
                    continue;
                }
                if(!((rate>=1.5f&&rate<=8.99f||rate>=11.5f&&rate<=16||rate>=21.5f&&rate<=26||rate>=31.5f&&rate<=36&&d.x<=.16f)&&
                    d.sqrMagnitude<1024f&&((V)d).sqrMagnitude<(rate>10?20:.049f)))
                    throw new InvalidDataException("Motion stream "+key+" "+i);
                var primary=cloth.Length==0?Vector2.zero:cloth[i];
                if((light[i]-primary).sqrMagnitude<1e-6f||(light[i]-new Vector2(d.x,d.y)).sqrMagnitude<1e-6f)
                    throw new InvalidDataException("Motion channel alias "+key);
                bool night=item.key=="N0"||item.key=="N6";
                if(night!=(rate>=30))throw new InvalidDataException("Tail support "+key);
                if(rate>10&&rate<20)hook++;
                active.Add(i);
            }
            if(active.Count==0)throw new InvalidDataException("Motion has no weights "+key);
            moving+=active.Count;hinges+=hook;vertices+=local.Length;
            if(!details)continue;
            var sampled=new V[local.Length];local.CopyTo(sampled,0);
            var bounds=mesh.bounds;bounds.Expand(.000012f);
            var ids=mesh.triangles;
            var faces=new List<int>();
            for(int i=0;i<ids.Length;i+=3)
                if(light[ids[i]].y>1||light[ids[i+1]].y>1||light[ids[i+2]].y>1)faces.Add(i);
            var next=new int[3]{1,2,0};
            float distance=0,step=0,maxStretch=1,minStretch=1;
            int invalid=0,turned=0;
            for(int sample=0;sample<frames;sample++)
            {
                float t=sample/30f;
                foreach(int i in active)
                {
                    var point=Breeze(local[i],flow[i],light[i].y,t);
                    distance=Max(distance,V.Distance(point,local[i]));
                    if(sample>0)step=Max(step,V.Distance(point,sampled[i]));
                    if(!bounds.Contains(point))invalid++;
                    if(light[i].y>=30&&(Abs(point.sqrMagnitude-local[i].sqrMagnitude)>.00001f||
                        point.z!=local[i].z))throw new InvalidDataException("Tail envelope "+key);
                    sampled[i]=point;
                }
                foreach(int i in faces)
                {
                    V Normal(V[] p)=>V.Cross(p[ids[i+1]]-p[ids[i]],p[ids[i+2]]-p[ids[i]]);
                    if(V.Dot(Normal(sampled),Normal(local))<=0)turned++;
                    for(int k=0;k<3;k++)
                    {
                        int first=ids[i+k],last=ids[i+next[k]];
                        float rest=V.Distance(local[first],local[last]);
                        if(rest<.00001f)continue;
                        float stretch=V.Distance(sampled[first],sampled[last])/rest;
                        maxStretch=Max(maxStretch,stretch);minStretch=Min(minStretch,stretch);
                    }
                }
            }
            if(invalid!=0||turned!=0||distance>.215f||step>.025f||
                maxStretch>(item.key=="B4"?1.38f:1.21f)||minStretch<(item.key=="B4"?.68f:.802f)||
                hook==active.Count&&(maxStretch>1.00005f||minStretch<.99995f))
                invalidData.Add(key);
            csv.AppendLine(FormattableString.Invariant($"{item.key},{part.kind},{local.Length},{active.Count},{hook},{frames},{distance:F6},{step:F6},{maxStretch:F6},{minStretch:F6},{invalid},{turned}"));
        }
        if(!found.OrderBy(t=>t).SequenceEqual(Threads.OrderBy(t=>t)))throw new InvalidDataException("Motion groups");
        if(details)
        {
            File.WriteAllText(Home+"Breeze.csv",csv.ToString(),new UTF8Encoding(true));
            if(invalidData.Count!=0)throw new InvalidDataException("Unsafe movement "+string.Join(",",invalidData));
            Debug.Log($"SCULPT WIND PASS poses={frames} meshes={found.Count} moving={moving} pendulum={hinges} streamed={vertices} bytes={vertices*16}");
        }
    }
    // On desktop Unity may substitute the primary UVs when a mesh has no
    // TEXCOORD2 or TEXCOORD3. Compare the old meshes and the untouched
    // parts of the new ones at identical camera transforms and frame time.
    public static void Still()
    {
        var q=Open();LanternSculpt.Verify(q);
        var list=LanternSculpt.Models(q);
        int runs=0,wrong=0,parts=0,badOld=0,badNew=0;
        const int pixels=384;
        using var stage=new Comparison(q,pixels,1);
        var output=new StringBuilder("Key,Variant,Parts,Yaw,Time,PixelsChanged\n");
        float previous=Shader.GetGlobalFloat(AirTime);
        try
        {
            foreach(var entry in list)
            {
                stage.Reset();stage.Place(entry.key,V.zero);
                for(int cast=0;cast<2;cast++)
                {
                    bool after=cast!=0;
                    int count=stage.StillParts(after);
                    string label=after?"After":"Before";
                    parts+=count;
                    foreach(int yaw in new[]{36,141})
                    {
                        stage.Focus(yaw,7,.877f);
                        Shader.SetGlobalFloat(AirTime,-1);
                        stage.Render(true);
                        var original=stage.Photo();
                        foreach(float seconds in new[]{.31f,1.17f,2.93f})
                        {
                            Shader.SetGlobalFloat(AirTime,1+seconds);
                            stage.Render(true);var test=stage.Photo();
                            int changed=0;
                            for(int i=0;i<test.Length;i++)
                            {
                                var a=original[i];var b=test[i];
                                if(a.r!=b.r||a.g!=b.g||a.b!=b.b)changed++;
                            }
                            runs++;
                            if(changed!=0)
                            {
                                wrong++;
                                if(after)badNew++;else badOld++;
                            }
                            output.AppendLine(FormattableString.Invariant($"{entry.key},{label},{count},{yaw},{seconds:F2},{changed}"));
                        }
                    }
                }
            }
        }
        finally{Shader.SetGlobalFloat(AirTime,previous);}
        File.WriteAllText(Home+"Still.csv",output.ToString(),new UTF8Encoding(false));
        Debug.Log($"SCULPT STILL RESULT parts={parts} pairs={runs} changed={wrong} old={badOld} active={badNew}");
        if(runs!=456||parts!=495||wrong!=0)throw new InvalidDataException("Unmarked mesh changed with phase");
        Debug.Log($"SCULPT STILL PASS parts={parts} pairs={runs} pixels={runs*pixels*pixels}");
    }

    sealed partial class Comparison
    {
        internal int StillParts(bool after)
        {
            Choose(after);
            int count=0;
            foreach(var filter in filters)
            {
                bool marked=filter.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3);
                filter.GetComponent<MeshRenderer>().enabled=!marked;
                if(!marked)count++;
            }
            return count;
        }
    }
    public static void Wind()
    {
        var q=Open();LanternSculpt.Verify(q);
        CheckBreeze(LanternSculpt.Models(q),true);
    }
    public static void Air()
    {
        var q=Open();LanternSculpt.Verify(q);
        CheckBreeze(LanternSculpt.Models(q),true);
        var root=Home+"Breeze/";Directory.CreateDirectory(root);
        using var stage=new Comparison(q,880,4);
        float previous=Shader.GetGlobalFloat(AirTime);
        try
        {
            int actors=0;
            foreach(string key in Threads.Select(s=>s.Split('.')[0]).Distinct())
            {
                stage.Reset();stage.Place(key,V.zero);
                stage.Focus(key=="N0"||key=="N6"||key=="B2"?154:key=="B1"?49:key=="B7"?47:25,6,.90f);
                stage.Choose(true);
                int difference=0;
                Color32[] reference=null;
                for(int i=-1;i<8;i++)
                {
                    Shader.SetGlobalFloat(AirTime,i<0?-1:1+i*.382f);
                    stage.Write(root+key+"_"+(i<0?"still":i.ToString())+".jpg");
                    var rgb=stage.Photo();
                    if(i<0){reference=rgb;continue;}
                    int changed=0;
                    for(int j=0;j<rgb.Length;j++)
                    {
                        var a=reference[j];var b=rgb[j];
                        if(Abs(a.r-b.r)+Abs(a.g-b.g)+Abs(a.b-b.b)>27)changed++;
                    }
                    difference=Max(difference,changed);
                }
                if(difference<250)throw new InvalidDataException("Static comparison "+key);
                Debug.Log("SCULPT WIND FRAME "+key+" changed="+difference);
                actors++;
            }
            Debug.Log("SCULPT WIND FRAME PASS actors="+actors);
        }
        finally{Shader.SetGlobalFloat(AirTime,previous);}
    }
    sealed partial class Comparison
    {
        internal Color32[] Photo()=>color.GetPixels32();
    }
}
