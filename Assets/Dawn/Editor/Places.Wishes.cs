using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class Places
{
    // Turn a curved paper shade, dark bamboo hoops, pierced cap, silk cords,
    // tassel and an emissive shell. Each draw contains three separate lanterns.
    static void Wishes(Ramble r,bool preview)
    {
        var shader=Shader.Find("Dawn/Silk lantern");
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("CLOUDSEA lantern shader");
        var paper=new Material(shader){name="Silk lantern"};
        if(!preview)Forge.Asset(paper,paper.name);
        var v=new List<Vector3>();
        var uv=new List<Vector2>();var part=new List<Vector2>();var tris=new List<int>();
        for(int n=-1;n<=1;n++)
        {
            void Lathe(int channel,int cuts,params float[] list)
            {
                int first=v.Count;
                for(int j=0;j<list.Length;j+=2)
                {
                    float y=list[j],radius=list[j+1];
                    for(int k=0;k<=cuts;k++)
                    {
                        float a=k*Mathf.PI*2/cuts;
                        int i=v.Count;
                        v.Add(P(radius*Mathf.Sin(a),y,radius*Mathf.Cos(a)));
                        uv.Add(new Vector2((float)k/cuts,y));part.Add(new Vector2(n,channel));
                        if(j==0 || k==0)continue;
                        int m=i-cuts-1;
                        tris.Add(m-1);tris.Add(m);tris.Add(i);
                        tris.Add(m-1);tris.Add(i);tris.Add(i-1);
                    }
                }
                if(v.Count<=first)throw new Exception("CLOUDSEA empty lathe");
            }
            Lathe(0,16,-.29f,.152f,-.24f,.204f,-.128f,.241f,.156f,.256f,.26f,.236f,.3f,.18f,.31f,0);
            Lathe(1,16,-.31f,0,-.31f,.157f,-.28f,.172f,-.27f,.181f,-.267f,.178f);
            Lathe(1,16,.253f,.24f,.271f,.225f,.285f,.212f,.292f,.195f);
            Lathe(2,12,-.32f,.059f,-.31f,.146f,-.298f,.165f);
            Lathe(2,12,.308f,.116f,.328f,.096f,.336f,0);
            Lathe(3,6,-.601f,.027f,-.476f,.011f,-.447f,.029f,-.417f,.006f,-.31f,.005f);
            Lathe(4,12,-1.23f,0,-1.06f,.61f,-.615f,1.065f,0,1.23f,.615f,1.065f,1.06f,.61f,1.23f,0);
            for(int j=0;j<5;j++)
                Lathe(5+j,4,-.033f,0,0,.013f,.026f,0);
        }
        var mesh=new Mesh{name="溪愿 · 天灯"};
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetUVs(1,part);mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals();Forge.Save(mesh);
        // The wind and lift are evaluated on the GPU. Include the full flight
        // in the renderer bounds so moving the eye never clips a lantern.
        mesh.bounds=new Bounds(P(0,12.5f,13f),P(24,32,36));
        var rack=Root(r.land.transform,"归愿 · 同游天灯");
        r.lanterns=new MeshRenderer[24];
        for(int i=0;i<r.lanterns.Length;i++)
        {
            var t=Root(rack,"风信 "+(i+1));
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial=paper;mr.shadowCastingMode=ShadowCastingMode.Off;
            mr.receiveShadows=false;mr.lightProbeUsage=LightProbeUsage.Off;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
            mr.allowOcclusionWhenDynamic=false;
            r.lanterns[i]=mr;t.gameObject.SetActive(false);
        }
    }
}
