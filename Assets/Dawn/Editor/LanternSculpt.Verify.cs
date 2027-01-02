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
    // This intentionally checks persisted assets through the scene bindings,
    // not the transient editor buffer used to design or photograph a figure.
    internal static void Verify(Quest q)
    {
        AirLayers(q,false);
        var all=Models(q);
        var assets=new HashSet<Mesh>();
        int figures=0,biggest=0,sum=0,peak=0,draws=0;
        void Check(bool valid,string condition)
        {
            if(!valid)throw new InvalidDataException("Relief audit "+condition);
        }
        Check(all.Count==38,"model list");
        for(int seat=2;seat<=3;seat++)
        {
            var unit=q.v.foes[seat];
            var actor=unit.models[3];
            var source=actor.GetComponentsInChildren<MeshFilter>(true)
                .Where(m=>m.name!=LanternShade.Label).Select(m=>m.sharedMesh).ToArray();
            Check(source.Length==7 && unit.echoes.Length==2,"mirror rig "+seat);
            foreach(var image in unit.echoes)
            {
                Check(image && image.childCount==2 && image.GetChild(0).name=="断环","mirror ring "+seat);
                var mask=image.GetChild(1);
                Check(mask.localPosition==V.zero && mask.localScale==V.one && mask.localRotation==Quaternion.identity &&
                    !mask.GetComponentsInChildren<Collider>(true).Any(),"mirror placement "+seat);
                var meshes=mask.GetComponentsInChildren<MeshFilter>(true);
                Check(meshes.Length==7 && meshes.All(m=>source.Contains(m.sharedMesh)),"mirror mesh "+seat);
            }
        }
        foreach(var item in all)
        {
            int triangles=item.Faces();
            bool boss=item.key.StartsWith("B",StringComparison.Ordinal);
            Check(triangles>=(boss?18000:3600)&&triangles<=(boss?36000:21000),item.key+" triangle budget "+triangles);
            Check(item.Draws()<=13,item.key+" material count");
            int count=0;
            foreach(var p in item.parts)
            {
                var m=p.mesh;
                Check(m&&p.palette.Length==m.subMeshCount&&p.palette.All(x=>x),item.key+" material binding "+p.kind);
                bool tagged=m.name.EndsWith(Mark,StringComparison.Ordinal);
                if(p.kind=="core")Check(!tagged,item.key+" lamp mesh");
                if(p.kind=="body"||p.kind=="head")Check(tagged,item.key+" missing "+p.kind);
                if(!tagged)continue;
                Check(assets.Add(m),item.key+" duplicate mesh");
                Check(AssetDatabase.GetAssetPath(m).StartsWith("Assets/Dawn/World/Carving",StringComparison.Ordinal),m.name+" asset");
                var points=m.vertices;var normals=m.normals;var c=m.colors32;var light=m.uv3;var atlas=m.uv;
                int n=points.Length;
                Check(n>3&&n<65535&&m.indexFormat==UnityEngine.Rendering.IndexFormat.UInt16&&
                    normals.Length==n&&light.Length==n&&c.Length==n&&(atlas.Length==0||atlas.Length==n),item.key+" vertex streams");
                for(int j=0;j<n;j++)
                {
                    if(!(points[j].sqrMagnitude<100&&Abs(normals[j].sqrMagnitude-1)<.002f&&
                        light[j].x>=0&&light[j].x<=1&&(light[j].y==1||light[j].y>=1.5f&&light[j].y<=36)&&c[j].a>=10&&c[j].a<=15&&
                        (atlas.Length==0||atlas[j].sqrMagnitude<65)))
                        throw new InvalidDataException("Invalid vertex "+item.key+"/"+p.kind+" @"+j);
                }
                for(int s=0;s<m.subMeshCount;s++)
                {
                    var ix=m.GetTriangles(s);
                    Check(ix.Length%3==0&&ix.All(x=>x>=0&&x<n),item.key+" indices");
                    for(int j=0;j<ix.Length;j+=3)
                    {
                        V a=points[ix[j]],b=points[ix[j+1]],d=points[ix[j+2]];
                        if(V.Cross(b-a,d-a).sqrMagnitude<1e-18f)
                            throw new InvalidDataException("Degenerate face "+item.key+"/"+p.kind+" @"+j);
                    }
                }
                count++;peak=Max(peak,n);
            }
            Check(count>=3,item.key+" incomplete model "+count);
            biggest=Max(biggest,triangles);sum+=triangles;draws+=item.Draws();figures++;
        }
        int[] family={1,2,5,3};
        int shared=0;
        for(int i=0;i<family.Length;i++)
        {
            var source=all.Single(f=>f.key=="F"+family[i]);
            var copies=q.ramble.actors[i].GetComponentsInChildren<MeshFilter>(true).Select(x=>x.sharedMesh).ToArray();
            foreach(var part in source.parts)
            {
                if(!assets.Contains(part.mesh))continue;
                Check(copies.Contains(part.mesh),"lake "+i+" missing "+part.kind);
                shared++;
            }
        }
        LanternStudio.CheckBreeze(all,false);
        Check(assets.Count==192,"mesh count "+assets.Count);
        Check(q.watch.view.bodies.All(m=>assets.Contains(m)),"night binding");
        Debug.Log($"SCULPT MESH PASS figures={figures} pivots={assets.Count} lakeLinks={shared} nightParts=35 triangles={sum} biggest={biggest} index16=1 maxVerticesPerMesh={peak} submeshes={draws}");
    }
}
