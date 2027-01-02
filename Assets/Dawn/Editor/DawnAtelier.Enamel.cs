using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static partial class DawnAtelier
{
    // A separate range (1..15) of the stored colour alpha is assigned to
    // moving equipment. It changes only the shading of existing triangles.
    // Grip pivots, shape bounds, weapon sockets and renderer counts stay put.
    static void Enamel(Quest q)
    {
        var done=new HashSet<Mesh>();
        void Mark(Mesh m,int family)
        {
            if(!m||!done.Add(m))return;
            var data=m.colors32;
            if(data.Length!=m.vertexCount)return;
            bool changed=false;
            for(int j=0;j<data.Length;j++)
                if(data[j].a!=family){data[j].a=(byte)family;changed=true;}
            if(changed){m.colors32=data;EditorUtility.SetDirty(m);}
        }
        void Apply(Transform t,int family)
        {
            if(!t)return;
            foreach(var part in t.GetComponentsInChildren<MeshFilter>(true))
            {
                var r=part.GetComponent<MeshRenderer>();
                if(!r||!r.sharedMaterials.Contains(Forge.lit))continue;
                Mark(part.sharedMesh,family);
            }
        }
        var b=q.blade;
        for(int j=0;j<b.styles.Length;j++)Apply(b.styles[j].transform,1+j/3);
        for(int j=0;j<7;j++)Apply(b.kit[j].transform,j+1);
        Apply(b.shortSword.transform,1);Apply(b.starterStaff.transform,3);Apply(b.starterBow.transform,5);
        Apply(b.buckler,8);
        foreach(var piece in q.armorPieces)if(piece)Apply(piece.transform,9);
        foreach(var f in q.foes)if(f)Apply(f.rig.transform,10);
        foreach(var f in q.v.foes)
        {
            if(!f)continue;
            for(int i=0;i<f.models.Length;i++)Apply(f.models[i],11+i%4);
        }
        var v=q.watch.view;
        foreach(var m in v.bodies)Mark(m,15);
        foreach(var m in new[]{Forge.lit,Forge.glow})
        {
            // Query the shader before setting a property on a reimported material.
            void Bind(string uniform,string image)
            {
                var texture=Look("Painting/"+image+".png");
                bool declared=m.HasProperty(uniform);
                m.SetTexture(uniform,texture);
                if(!declared || m.GetTexture(uniform)!=texture)
                    throw new System.InvalidOperationException(m.name+" could not bind "+uniform);
            }
            Bind("_GoldFoil","Goldwork");
            Bind("_Crests","Crests");
            Bind("_Ginkgo","Ginkgo");
            Bind("_Brocade","Imperial");
            Bind("_Plumage","Plumage");
            EditorUtility.SetDirty(m);
        }
        Debug.Log("WEAVE ENAMEL "+done.Count+" articulated pieces");
    }
}
