using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class ThicketProof
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("Thicket: "+why);}
    static object Run(object o,string f,params object[] args)=>o.GetType().GetMethod(f,Hidden).Invoke(o,args);
    static void Set(object o,string f,object value)=>o.GetType().GetField(f,Hidden).SetValue(o,value);
    public static void Inspect()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        CheckFights(Object.FindObjectOfType<Quest>());
    }
    static void TracePaths(Quest q)
    {
        bool initial=q.grove.gameObject.activeSelf;
        int pairs=0,clipped=0;
        try
        {
            foreach(int id in new[]{1,3,5})
            {
                var f=q.foes[id];var patch=f.footing;
                Check(patch && !patch.activeSelf && !patch.transform.IsChildOf(q.grove),"independent footing "+id);
                Check(patch.GetComponentsInChildren<Renderer>(true).Length==0,"collider-only patch");
                var solids=patch.GetComponentsInChildren<BoxCollider>(true);
                Check(solids.Length>=1 && Array.TrueForAll(solids,b=>b.enabled && !b.isTrigger && b.gameObject.layer==0),"solids "+id);
                var goals=new List<Vector3>();var expected=new List<Vector3>();
                for(int k=0;k<72;k++)foreach(float distance in new[]{1f,2.77f,4.1f,6f})
                    goals.Add(f.home+Quaternion.Euler(0,k*5f,0)*Vector3.forward*distance);
                q.grove.gameObject.SetActive(true);Physics.SyncTransforms();
                foreach(var g in goals)expected.Add((Vector3)Run(f,"Grounded",g));
                q.grove.gameObject.SetActive(false);Physics.SyncTransforms();
                int moved=0;
                for(int k=0;k<goals.Count;k++)
                {
                    Vector3 point=(Vector3)Run(f,"Grounded",goals[k]);
                    Check((point-expected[k]).sqrMagnitude<.00001f,"hidden floor "+id+"/"+k+" "+point+" != "+expected[k]);
                    Check(!patch.activeSelf,"left physics active");
                    if((point-f.home).sqrMagnitude>1.2f)moved++;
                    if((point-goals[k]).sqrMagnitude>.1f)clipped++;
                    pairs++;
                }
                Check(moved>60,"immobile when hidden "+id);
            }
        }
        finally{q.grove.gameObject.SetActive(initial);Physics.SyncTransforms();}
        Debug.Log("PIER FOOTING PASS actors=3 pairs="+pairs+" clipped="+clipped+" visible=hidden");
    }
    public static void CheckFights(Quest q)
    {
        TracePaths(q);
        int variants=0;
        foreach(int id in new[]{1,2,3,4,5})
        {
            var f=q.foes[id];var set=new HashSet<int>();
            for(int i=0;i<8;i++)
            {
                Set(f,"beat",i);
                foreach(float range in new[]{1.5f,3.05f,5.1f})set.Add((int)Run(f,"Choose",range));
            }
            Debug.Log("THICKET foe="+id+" actions="+string.Join(",",set));
            Check(set.Count>=3,"one-note grove foe "+id);
            Set(f,"beat",0);variants+=set.Count;
        }
        foreach(int region in new[]{2,3})for(int i=0;i<3;i++)
        {
            var set=new HashSet<int>();
            for(int k=0;k<8;k++)foreach(bool half in new[]{true,false})
                set.Add((int)Run(q.v.foes[i],"Pattern",region,i,k,half));
            Check(set.Count>=3,"fixed shore pattern "+region+"/"+i);
            variants+=set.Count;
        }
        for(int shore=1;shore<=3;shore++)for(int k=0;k<6;k++)
        {
            var set=new HashSet<int>();
            for(int turn=0;turn<6;turn++)foreach(float gap in new[]{1.4f,3.6f,5.9f})
                set.Add((int)Run(q.watch,"RoadMove",shore,k,turn,gap,false));
            Check(set.Count>=3 && set.IsSubsetOf(new[]{5,6,7,8,9,10,11,13}),"patrol "+shore+"/"+k);
            variants+=set.Count;
        }
        var bud=q.foes[4];var beast=q.foes[5];
        void Place(GroveFoe f,int k,float z)
        {
            Set(f,"move",k);Set(f,"axis",Vector3.forward);Set(f,"from",f.home);Set(f,"to",f.home+Vector3.forward*z);
        }
        bool Hit(GroveFoe f,float x,float z,float y=0)=>(bool)Run(f,"InDanger",f.home+new Vector3(x,y,z));
        bool cover=q.cover;
        q.cover=false; Place(bud,9,4);
        Check(Hit(bud,0,4)&&Hit(bud,-2.15f,4)&&Hit(bud,2.15f,4)&&!Hit(bud,1.09f,4)&&!Hit(bud,0,4,3),"spore gaps");
        q.cover=true;Check(!Hit(bud,2.15f,4)&&!Hit(bud,0,4),"shelter");q.cover=cover;
        Place(beast,10,0);
        Check(!Hit(beast,0,1.34f)&&Hit(beast,0,1.36f)&&Hit(beast,0,-3.63f)&&!Hit(beast,0,3.66f),"annulus");
        Check(!Hit(beast,0,2,3),"vertical isolation");
        Set(beast,"move",0);Set(bud,"move",0);
        Debug.Log("THICKET COMBAT PASS variants="+variants+" forks=3 gaps=2 shelter=1 annulus=1");
    }
}
