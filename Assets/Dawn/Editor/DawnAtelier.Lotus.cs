using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static partial class DawnAtelier
{
    // The gameplay radius stays in Blade.TickBolts. Draw on a unit disk
    // so the fine gold perimeter tracks the same 3.2 m extent as the ward.
    static void Lotus(Blade b)
    {
        var panel=new Panel();
        const int segments=96;
        panel.Corner(Vector3.zero,.5f,.5f,0xffffff,1f);
        for(int k=0;k<segments;k++)
        {
            float a=k*Mathf.PI*2f/segments;
            float x=Mathf.Cos(a),y=Mathf.Sin(a);
            panel.Corner(P(x,y),.5f+x*.5f,.5f+y*.5f,0xffffff,1f);
            panel.tri.Add(0);panel.tri.Add(1+(k+1)%segments);panel.tri.Add(1+k);
        }
        var disk=panel.Mesh();disk.name="Lotus";
        AssetDatabase.CreateAsset(disk,Generated+"Lotus.asset");
        string file=Generated+"Lotus.mat";
        var ink=AssetDatabase.LoadAssetAtPath<Material>(file);
        bool fresh=!ink;
        var shader=Shader.Find("Dawn/Gold lotus");
        if(!shader)throw new InvalidDataException("Missing gold lotus shader");
        if(fresh)ink=new Material(shader){name="Lotus"};
        else ink.shader=shader;
        ink.SetTexture("_Lotus",Look("Painting/Lotus.png"));
        if(fresh)AssetDatabase.CreateAsset(ink,file);
        else EditorUtility.SetDirty(ink);
        b.wardRing.GetComponent<MeshFilter>().sharedMesh=disk;
        b.wardRing.GetComponent<MeshRenderer>().sharedMaterial=ink;

        // These two pooled meshes serve both the hand and the field. Tag
        // only this family for softening at field scale in Lightbrush.
        foreach(var m in new[]{b.forms[6],b.petals[6]})
        {
            m.uv=Enumerable.Repeat(new Vector2(-7f,0f),m.vertexCount).ToArray();
            EditorUtility.SetDirty(m);
        }
    }
}
