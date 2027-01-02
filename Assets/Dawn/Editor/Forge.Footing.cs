using System;
using UnityEngine;

public static partial class Forge
{
    // Copy the few colliders the patrols actually reach. The local owner of
    // an enemy may be a nonmember in camp, and voyage visuals are local.
    internal static void BakeFooting(Quest q)
    {
        bool shown=q.grove.gameObject.activeSelf;
        q.grove.gameObject.SetActive(true);Physics.SyncTransforms();
        var boxes=q.grove.GetComponentsInChildren<BoxCollider>();
        foreach(int id in new[]{1,3,5})
        {
            var f=q.foes[id];
            var patch=new GameObject("巡路 · "+id);
            patch.SetActive(false);
            f.footing=patch;
            foreach(var solid in boxes)
            {
                if(!solid.enabled || solid.isTrigger || solid.gameObject.layer!=0)continue;
                Bounds zone=solid.bounds;
                if(zone.min.y>f.home.y+.7f || zone.max.y<f.home.y-.52f)continue;
                Vector3 gap=zone.ClosestPoint(f.home)-f.home;
                gap.y=0;
                if(gap.sqrMagnitude>5.12f*5.12f)continue;
                var src=solid.transform;
                var slab=new GameObject("Footing").transform;
                slab.SetParent(patch.transform,false);
                slab.SetPositionAndRotation(src.position,src.rotation);
                slab.localScale=src.lossyScale;
                var copy=slab.gameObject.AddComponent<BoxCollider>();
                copy.size=solid.size;copy.center=solid.center;
            }
            if(patch.transform.childCount==0)throw new InvalidOperationException("Missing floor near "+id);
            Debug.Log("PIER FOOTING actor="+id+" boxes="+patch.transform.childCount);
        }
        q.grove.gameObject.SetActive(shown);
    }
}
