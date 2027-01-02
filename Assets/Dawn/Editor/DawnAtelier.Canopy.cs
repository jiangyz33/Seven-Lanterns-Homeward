using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Branch anchors are collected while the original deterministic plant
// geometry is placed. This keeps restored gardens on their quest switch,
// leaves all collision/path meshes alone, and adds no per-tree GameObjects.
internal static partial class DawnAtelier
{
    sealed class Bouquet
    {
        public Transform frame;
        public Panel panel=new Panel();
    }
    static readonly List<Bouquet> plants=new List<Bouquet>();

    public static void Begin()
    {
        plants.Clear();
        if(!AssetDatabase.IsValidFolder(Art+"Made"))AssetDatabase.CreateFolder(Art.TrimEnd('/'),"Made");
    }
    public static void Leaf(Transform parent,Vector3 tip,float r,int kind,bool far)
    {
        var b=plants.Find(t=>t.frame==parent);
        if(b==null){
            b=new Bouquet{frame=parent};
            plants.Add(b);
        }
        float hue=kind==3?.967f:far?.78f:.945f;
        int count=far?3:5;
        for(int i=0;i<count;i++)
        {
            float spin=tip.z*97.2f+i*(360f/count)+tip.x*31;
            float radius=r*(1.02f+.19f*Mathf.Sin(i*45f+tip.x));
            var origin=tip+Vector3.up*radius*(.11f+.16f*(i%2));
            Room.Branch(b.panel,kind,origin,spin,radius,.59f+.1f*(i%2),.83f-.096f*(i%3),hue);
        }
    }
    internal static void Grow(bool preview=false)
    {
        if(plants.Count==0)return;
        int n=0,sprays=0;
        var m=Lacquer("Boughs","bough");
        foreach(var b in plants)
        {
            var key="Canopy"+(++n).ToString("D2");
            var mesh=b.panel.Mesh();
            mesh.name=key;
            if(!preview)AssetDatabase.CreateAsset(mesh,Generated+key+".asset");
            var o=Child(b.frame,key).gameObject;
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            Renderer(o,m);
            sprays+=mesh.vertexCount/9;
        }
        Debug.Log("WEAVE GARDENS "+n+" batches, "+sprays+" folded boughs");
        plants.Clear();
    }
}
