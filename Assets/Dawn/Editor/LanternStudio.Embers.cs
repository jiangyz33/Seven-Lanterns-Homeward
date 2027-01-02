using System;
using System.Linq;
using System.IO;
using UnityEngine;
using Obj=UnityEngine.Object;

internal static partial class LanternStudio
{
    static void CheckObject(Mesh sample,bool sun)
    {
        var v=sample.vertices;
        var paint=sample.colors32;
        var normals=sample.normals;
        var indices=sample.triangles;
        var used=new bool[v.Length];
        float radius=0;
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            used[a]=used[b]=used[c]=true;
            var cross=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
            if(!(cross.sqrMagnitude>1e-16f))throw new InvalidDataException("Empty face "+i/3);
        }
        for(int i=0;i<v.Length;i++)
        {
            if(!used[i] || !(normals[i].sqrMagnitude>.995f) || paint[i].a!=255 ||
                !(v[i].magnitude<(sun?2.765f:1.128f)))throw new InvalidDataException("Ember vertex "+i+" "+v[i]);
            radius=Math.Max(radius,v[i].magnitude);
        }
        int colors=paint.Distinct().Count();
        if(colors<36 || sample.subMeshCount!=(sun?1:2) || v.Length>7900 || indices.Length>30000 ||
           radius<(sun?2.75f:1.12f))throw new InvalidDataException("Ember budget "+v.Length+"/"+indices.Length+" colors "+colors+" radius "+radius);
        Debug.Log(FormattableString.Invariant($"SCULPT RELIC {(sun?"Sun":"Lamp")} vertices={v.Length} triangles={indices.Length/3} colors={colors} slots={sample.subMeshCount} radius={radius:F5}"));
    }

    public static void Embers()
    {
        var q=Open();
        var bank=q.v.foes[3].finale;
        foreach(bool sun in new[]{false,true})
        {
            Mesh candidate=FoeArt.FinaleLayer(sun);
            try
            {
                CheckObject(candidate,sun);
                var selected=bank[sun?35:27];
                var packed=selected.GetComponent<MeshFilter>().sharedMesh;
                if(selected.GetComponent<MeshRenderer>().sharedMaterials.Length!=candidate.subMeshCount ||
                    packed.subMeshCount!=candidate.subMeshCount || !packed.vertices.SequenceEqual(candidate.vertices) ||
                    !packed.colors32.SequenceEqual(candidate.colors32))throw new InvalidDataException("Saved relic differs from builder "+selected.name);
                for(int i=0;i<packed.subMeshCount;i++)
                    if(!candidate.GetTriangles(i).SequenceEqual(packed.GetTriangles(i)))throw new InvalidDataException("Relic topology "+selected.name);
                if(!sun && (bank[43].GetComponent<MeshFilter>().sharedMesh!=packed || bank[51].GetComponent<MeshFilter>().sharedMesh!=packed))
                    throw new InvalidDataException("Lamp instance link");
                CheckObject(packed,sun);
            }
            finally{Obj.DestroyImmediate(candidate);}
        }
        LanternSculpt.AirLayers(q,false);
        Debug.Log("SCULPT RELIC PASS lampCopies=3 suns=1 slots=7");
    }
}
