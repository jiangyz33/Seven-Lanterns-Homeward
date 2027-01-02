using System;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using Object=UnityEngine.Object;

// All parts are in the original animated pivots. The same meshes are also used
// by the four lakeside hunts and by the optional night companion.
internal static partial class LanternSculpt
{
    internal sealed class Figure
    {
        public string key,title;
        public int chapter,index;
        public Transform root;
        public readonly List<Piece> parts=new List<Piece>();
        public Figure(string label,string name,int level,int unit, Transform stage)
        {
            key=label;title=name;chapter=level;index=unit;root=stage;
        }
        public void Attach(string tag,Transform part,Mesh shape=null,Material[] materials=null)
        {
            if(!part&&!shape)return;
            var asset=shape?shape:part.GetComponent<MeshFilter>()?.sharedMesh;
            if(!asset)return;
            var copy=new Piece{
                kind=tag, mesh=asset,
                toBody=part?root.worldToLocalMatrix*part.localToWorldMatrix:Matrix4x4.identity,
                palette=materials??part.GetComponent<MeshRenderer>().sharedMaterials
            };
            parts.Add(copy);
        }
        public int Faces()=>parts.Sum(p=>p.mesh.triangles.Length/3);
        public int Vertices()=>parts.Sum(p=>p.mesh.vertexCount);
        public int Draws()=>parts.Sum(p=>p.mesh.subMeshCount);
    }
    internal sealed class Piece
    {
        public string kind;
        public Mesh mesh;
        public Material[] palette;
        public Matrix4x4 toBody;
    }
    internal static List<Figure> Models(Quest q)
    {
        var list=new List<Figure>();
        for(int i=1;i<8;i++)
        {
            var f=q.foes[i];
            var o=new Figure(i==6?"B1":"F"+i,f.title,1,i,f.transform);
            o.Attach("body",f.trunk);o.Attach("head",f.head);o.Attach("core",f.heart);
            for(int j=0;j<f.limbs.Length;j++)o.Attach("limb"+j,f.limbs[j]);
            if(f.shins!=null)for(int j=0;j<f.shins.Length;j++)o.Attach("shin"+j,f.shins[j]);
            if(f.tuft)o.Attach("tuft",f.tuft);
            foreach(var mf in f.rig.GetComponentsInChildren<MeshFilter>(true))
            {
                if(o.parts.Any(p=>p.mesh==mf.sharedMesh))continue;
                if(f.twin&&mf.transform.IsChildOf(f.twin)||f.flare&&mf.transform.IsChildOf(f.flare))continue;
                if(!mf.gameObject.activeSelf)continue;
                o.Attach("extra"+o.parts.Count,mf.transform);
            }
            list.Add(o);
        }
        for(int k=0;k<6;k++)for(int j=0;j<4;j++)
        {
            var f=q.v.foes[j];int c=k+2;
            var o=new Figure(j==3?"B"+c:"S"+c+j,f.titles[k],c,j,f.models[k]);
            o.Attach("body",f.torso[k]);o.Attach("head",f.heads[k]);
            o.Attach("l",f.left[k]);o.Attach("r",f.right[k]);
            o.Attach("halo",f.halos[k]);o.Attach("hem",f.skirts[k]);o.Attach("core",f.emblems[k]);
            list.Add(o);
        }
        string[] names={"狐","鸢","伞","狮","蝶","鼓","龙"};
        var n=q.watch.view;
        var pieces=new[]{"body","head","l","r","tail"};
        for(int k=0;k<7;k++)
        {
            var o=new Figure("N"+k,names[k],0,k,null);
            for(int j=0;j<5;j++)o.Attach(pieces[j],null,n.bodies[k*5+j],n.joints[j].GetComponent<MeshRenderer>().sharedMaterials);
            list.Add(o);
        }
        return list;
    }
}
internal static partial class LanternStudio
{
    internal const string Home="Logs/Studio/";
    internal static Quest Open()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Run the model comparison in a batch editor.");
        EditorSceneManager.OpenScene(Forge.Scene);
        return Object.FindObjectOfType<Quest>();
    }
    public static void Before()=>Plates("Before",LanternSculpt.Models(Open()),null);
    internal static string FormatPoint(Vector3 p)=>p.ToString("F3").Replace(",","/");
    internal static void Plates(string label,List<LanternSculpt.Figure> all,HashSet<string> keys)
    {
        var dir=Home+label+"/";Directory.CreateDirectory(dir);
        var table=new StringBuilder("Key,Title,Triangles,Vertices,Submeshes,Width,Height,Depth\n");
        var detail=new StringBuilder("Key,Part,LocalPosition,Center,Extents,Triangles,Vertices,Materials,Family,Asset\n");
        var go=new GameObject("Inspector");
        var cam=go.AddComponent<Camera>();cam.enabled=false;cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.102f,.147f,.176f);cam.cullingMask=1<<31;cam.nearClipPlane=.02f;cam.farClipPlane=80;
        cam.fieldOfView=32;
        var rt=new RenderTexture(800,800,24){antiAliasing=4};
        var img=new Texture2D(800,800,TextureFormat.RGB24,false);cam.targetTexture=rt;
        var previous=RenderTexture.active;
        try
        {
            foreach(var item in all.OrderBy(m=>m.key))
            {
                if(keys!=null&&!keys.Contains(item.key))continue;
                var filters=new List<GameObject>();
                var high=new Vector3(-999,-999,-999);var low=-high;
                foreach(var part in item.parts)
                {
                    var mesh=part.mesh;var m=part.toBody;
                    var t=new GameObject(part.kind);
                    t.layer=31;filters.Add(t);
                    t.transform.position=m.MultiplyPoint3x4(Vector3.zero);
                    t.transform.localScale=m.lossyScale;t.transform.rotation=m.rotation;
                    t.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var r=t.AddComponent<MeshRenderer>();r.sharedMaterials=part.palette;
                    foreach(var pos in mesh.vertices){var v=m.MultiplyPoint3x4(pos);high=Vector3.Max(high,v);low=Vector3.Min(low,v);}
                    var c=mesh.colors32;
                    detail.AppendLine($"{item.key},{part.kind},{FormatPoint(t.transform.position)},{FormatPoint(mesh.bounds.center)},{FormatPoint(mesh.bounds.extents)},{mesh.triangles.Length/3},{mesh.vertexCount},{string.Join("/",part.palette.Select(a=>a?a.name:"none"))},{(c.Length>0?c[0].a:0)},{AssetDatabase.GetAssetPath(mesh)}");
                }
                var extent=high-low;var target=(high+low)*.5f;
                if(float.IsInfinity(extent.x)||float.IsNaN(extent.x)||extent.magnitude<=0)throw new InvalidDataException(item.key);
                table.AppendLine($"{item.key},{item.title},{item.Faces()},{item.Vertices()},{item.Draws()},{extent.x:F3},{extent.y:F3},{extent.z:F3}");
                float distance=Mathf.Max(extent.y,Mathf.Max(extent.x,extent.z))*2.17f;
                float[] turns=item.key[0]=='B'?new float[]{0,42,90,148,180}:new float[]{0,54,135};
                foreach(float angle in turns)
                {
                    cam.transform.position=target+Quaternion.Euler(-7,angle,0)*Vector3.forward*distance;
                    cam.transform.LookAt(target);
                    cam.Render();RenderTexture.active=rt;
                    img.ReadPixels(new Rect(0,0,800,800),0,0,false);img.Apply(false);
                    File.WriteAllBytes(dir+item.key+"_"+angle+".jpg",img.EncodeToJPG(96));
                }
                foreach(var f in filters)Object.DestroyImmediate(f);
            }
            File.WriteAllText(dir+"Totals.csv",table.ToString(),Encoding.UTF8);
            File.WriteAllText(dir+"Parts.csv",detail.ToString(),Encoding.UTF8);
        }
        finally
        {
            cam.targetTexture=null;RenderTexture.active=previous;
            rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(img);Object.DestroyImmediate(go);
        }
        Debug.Log("SCULPT PLATES PASS "+label+" models="+(keys==null?all.Count:keys.Count));
    }
}
