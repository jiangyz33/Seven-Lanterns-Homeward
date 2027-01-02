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

// Local turntable snapshots. These are editor fixtures outside Assets.
// A read is only valid against the same rigs and the same material slots.
internal static partial class LanternStudio
{
    static void Snapshots(string label,List<LanternSculpt.Figure> models,bool read)
    {
        string path=Home+label+"/Original";
        Directory.CreateDirectory(path);
        foreach(var f in models)
        {
            string file=path+"/"+f.key+".bin";
            if(read)
            {
                using var input=new BinaryReader(File.OpenRead(file));
                if(input.ReadInt32()!=f.parts.Count)throw new InvalidDataException(f.key+" part count");
                foreach(var part in f.parts)
                {
                    var tag=input.ReadString();
                    var m=new Mesh{name=input.ReadString()};
                    if(tag.StartsWith("extra")&&part.kind.StartsWith("extra"))tag=part.kind;
                    if(tag!=part.kind)throw new InvalidDataException(tag+" != "+part.kind);
                    var matrix=new Matrix4x4();
                    for(int j=0;j<16;j++)matrix[j]=input.ReadSingle();
                    part.toBody=matrix;
                    int n=input.ReadInt32();
                    if(n<3||n>=65535)throw new InvalidDataException(f.key+" count");
                    V[] vec(){var q=new V[n];for(int k=0;k<n;k++)q[k]=new V(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());return q;}
                    Vector2[] uv(){var q=new Vector2[n];for(int k=0;k<n;k++)q[k]=new Vector2(input.ReadSingle(),input.ReadSingle());return q;}
                    m.vertices=vec();m.normals=vec();
                    var c=new Color32[n];
                    for(int k=0;k<n;k++)c[k]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),input.ReadByte());
                    m.colors32=c;
                    if(input.ReadBoolean())m.uv=uv();
                    if(input.ReadBoolean())m.uv3=uv();
                    // A negative slot count carries an optional per-vertex
                    // motion field. Static and historical records stay byte-compatible.
                    int slots=input.ReadInt32();
                    if(slots<0)
                    {
                        var flex=new Vector4[n];
                        for(int k=0;k<n;k++)flex[k]=new Vector4(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                        m.SetUVs(3,flex);slots=-slots;
                    }
                    m.subMeshCount=slots;
                    if(m.subMeshCount!=part.palette.Length)throw new InvalidDataException("Material mismatch");
                    for(int s=0;s<m.subMeshCount;s++)
                    {
                        if(input.ReadString()!=part.palette[s].name)throw new InvalidDataException("Palette mismatch");
                        int count=input.ReadInt32();
                        if(count<0||count>250000)throw new InvalidDataException("Index size");
                        var id=new int[count];
                        for(int k=0;k<count;k++)id[k]=input.ReadUInt16();
                        m.SetTriangles(id,s,false);
                    }
                    m.RecalculateBounds();part.mesh=m;
                }
                if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException(f.key+" snapshot read");
            }
            else
            {
                using var output=new BinaryWriter(File.Open(file,FileMode.Create));
                output.Write(f.parts.Count);
                foreach(var part in f.parts)
                {
                    var mesh=part.mesh;int count=mesh.vertexCount;
                    output.Write(part.kind);output.Write(mesh.name);
                    for(int j=0;j<16;j++)output.Write(part.toBody[j]);
                    output.Write(count);
                    foreach(V p in mesh.vertices){output.Write(p.x);output.Write(p.y);output.Write(p.z);}
                    var norm=mesh.normals;
                    for(int i=0;i<count;i++)
                    {
                        var n=norm.Length>0?norm[i]:V.up;
                        output.Write(n.x);output.Write(n.y);output.Write(n.z);
                    }
                    var tint=mesh.colors32;
                    for(int i=0;i<count;i++)
                    {
                        Color32 c=tint.Length>0?tint[i]:new Color32(255,255,255,0);
                        output.Write(c.r);output.Write(c.g);output.Write(c.b);output.Write(c.a);
                    }
                    foreach(var channel in new[]{mesh.uv,mesh.uv3})
                    {
                        output.Write(channel.Length>0);
                        foreach(var uv in channel){output.Write(uv.x);output.Write(uv.y);}
                    }
                    var flex=new List<Vector4>();
                    mesh.GetUVs(3,flex);
                    if(flex.Count!=0&&flex.Count!=count)throw new InvalidDataException("Travel field length");
                    output.Write(flex.Count==0?mesh.subMeshCount:-mesh.subMeshCount);
                    foreach(var v in flex){output.Write(v.x);output.Write(v.y);output.Write(v.z);output.Write(v.w);}
                    for(int j=0;j<mesh.subMeshCount;j++)
                    {
                        output.Write(part.palette[j].name);
                        var ids=mesh.GetTriangles(j);output.Write(ids.Length);
                        foreach(int i in ids)output.Write((ushort)i);
                    }
                }
            }
        }
        Debug.Log($"SCULPT SNAPSHOT PASS set={label} read={read} models={models.Count}");
    }
    public static void FirstCast()
    {
        var q=Open();var old=LanternSculpt.Models(q);
        if(old.Any(f=>f.parts.Any(p=>p.mesh.name.EndsWith(LanternSculpt.Mark))))
            throw new InvalidDataException("An upgraded asset is already present.");
        Snapshots("Before",old,false);
        Plates("Before",old,null);
        LanternSculpt.Apply(q);LanternSculpt.Verify(q);
        AssetDatabase.SaveAssets();
        var current=LanternSculpt.Models(q);
        if(LanternSculpt.ShapeAll(current,null,true)!=0)throw new InvalidDataException("Double bake");
        Debug.Log("SCULPT SAVE PASS");
    }
    public static void Reopen()
    {
        var q=Open();
        LanternSculpt.Verify(q);
        var current=LanternSculpt.Models(q);
        var old=LanternSculpt.Models(q);
        Snapshots("Before",old,true);
        Snapshots("After",current,false);
        foreach(var f in current)
        {
            var o=old.Single(x=>x.key==f.key);
            if(o.parts.Count!=f.parts.Count||o.Draws()!=f.Draws())throw new InvalidDataException(f.key+" draw budget");
            for(int i=0;i<f.parts.Count;i++)
            {
                var a=o.parts[i];var b=f.parts[i];
                if(a.toBody!=b.toBody||a.kind!=b.kind||a.mesh.subMeshCount!=b.mesh.subMeshCount)
                    throw new InvalidDataException(f.key+" rig changed");
                if(b.kind=="core"&&(a.mesh.vertexCount!=b.mesh.vertexCount||!a.mesh.vertices.SequenceEqual(b.mesh.vertices)))
                    throw new InvalidDataException(f.key+" lamp changed");
            }
        }
        Plates("After",current,null);
        Visibility("After",current);
        Debug.Log("SCULPT REOPEN PASS material slots, matrices, lamp geometry equal");
    }
}
