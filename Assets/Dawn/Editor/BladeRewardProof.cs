using System;
using System.Collections.Generic;
using UnityEngine;

// Read-only and independent of player state. This also runs on the editor
// proxy before the rig is baked, catching a bad hardpoint during generation.
public static class BladeRewardProof
{
    public static void Verify(Blade b)
    {
        if(!b || b.styles==null || b.crests==null || b.styles.Length!=21 || b.crests.Length!=35)
            throw new InvalidOperationException("Incomplete reward weapon bank");
        var models=new HashSet<Mesh>();
        var names=new HashSet<string>();
        int peak=0;
        Mesh Read(GameObject go,Material expected)
        {
            if(!go || go.activeSelf || go.transform.parent!=b.hand ||
                go.GetComponent<MeshRenderer>().sharedMaterial!=expected ||
                go.GetComponent<Collider>()!=null)
                throw new InvalidOperationException("Weapon routing or material mismatch");
            var m=go.GetComponent<MeshFilter>().sharedMesh;
            if(!m || m.subMeshCount!=1 || m.vertexCount<48 || m.vertexCount>12500 ||
                m.colors32.Length!=m.vertexCount || m.bounds.size.z<.006f)
                throw new InvalidOperationException("Invalid baked reward "+go.name);
            return m;
        }
        float[] length={.90f,.37f,.895f,.741f,.607f,1.34f,-.023f};
        for(int i=0;i<21;i++)
        {
            GameObject go=b.styles[i];
            Mesh m=Read(go,Forge.lit);
            int weapon=i/3;
            if(!models.Add(m) || !names.Add(go.name) || m.bounds.max.y<length[weapon] ||
                m.bounds.min.y>0 || go.transform.localPosition!=Vector3.zero)
                throw new InvalidOperationException("Reward shape does not reach its joint "+go.name);
            if(weapon==4)
            {
                var v=m.vertices;
                foreach(int s in new[]{-1,1})
                {
                    Vector3 end=new Vector3(-.052f,s*.615f,-.207f);
                    if(!Array.Exists(v,p=>(p-end).sqrMagnitude<.0004f))
                        throw new InvalidOperationException("Detached bowstring "+go.name);
                }
            }
            peak=Mathf.Max(peak,m.vertexCount);
        }
        var crests=new HashSet<Mesh>();
        for(int i=0;i<35;i++)
        {
            Mesh mesh=Read(b.crests[i],Forge.glow);
            if(i<5 ? !crests.Add(mesh) : mesh!=b.crests[i%5].GetComponent<MeshFilter>().sharedMesh)
                throw new InvalidOperationException("Invalid reward seal "+i);
        }
        Debug.Log("[BladeRewardProof] PASS 21 silhouettes, 35 sockets, five shared seals. Peak vertices "+peak);
    }
}
