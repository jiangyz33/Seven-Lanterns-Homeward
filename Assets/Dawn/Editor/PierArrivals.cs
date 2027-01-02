using System;
using UnityEngine;
using UnityEditor.SceneManagement;
using VRC.SDKBase;
using VRC.SDK3.Components;
using Object=UnityEngine.Object;

public static class PierArrivals
{
    public static void Build(Quest q,VRCSceneDescriptor descriptor)
    {
        var inn=new Vector3[24];
        int count=0;
        void Camp(float x,float z)=>inn[count++]=new Vector3(x,.12f,z);
        Camp(0,-2.05f);
        for(int i=1;i<=6;i++)
        {
            float x=i*1.62f;
            Camp(-x,-2.05f);Camp(1.98f+(i-1)*1.55f,-2.05f);
        }
        Camp(0,-.36f);
        foreach(float x in new[]{1.62f,3.24f,4.86f,8.3f})
        {
            Camp(-x,-.36f);Camp(x==4.86f?9.92f:x,-.36f);
        }
        Camp(-3.07f,1.21f);Camp(3.07f,1.21f);
        if(count!=24)throw new Exception("PIER camp spread");
        q.innPads=inn;
        var feet=new Transform[count];
        feet[0]=descriptor.spawns[0];
        for(int i=1;i<count;i++)
        {
            var p=feet[i]=new GameObject("余灯驿 · 入口 "+(i+1)).transform;
            p.SetParent(descriptor.transform,false);p.position=inn[i];
            var heading=new Vector3(0,.12f,7.1f)-inn[i];
            p.rotation=Quaternion.LookRotation(heading,Vector3.up);
        }
        descriptor.spawns=feet;
        descriptor.spawnOrder=VRC_SceneDescriptor.SpawnOrder.Sequential;
        var hall=new Vector3[24];count=0;
        void Quay(float x,float z)=>hall[count++]=q.ramble.landing+new Vector3(x,0,z);
        foreach(float z in new[]{0,1.62f,-1.62f,-3.24f,-4.86f,3.24f})
        {
            Quay(0,z);Quay(-1.62f,z);Quay(1.62f,z);
        }
        foreach(float z in new[]{1.62f,-3.24f,-4.86f}){Quay(-3.24f,z);Quay(3.24f,z);}
        if(count!=24)throw new Exception("PIER quay spread");
        q.quayPads=hall;
    }
    public static void Inspect()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();var d=Object.FindObjectOfType<VRCSceneDescriptor>();
        if(d.spawns.Length==1)Build(q,d);
        Check(q);
    }
    static void CheckParty(Quest q)
    {
        // The same offsets used by Quest and Voyage. Check that the feet
        // have support on four sides, not only directly under the centre.
        var levels=new GameObject[7];
        levels[0]=q.grove.gameObject;
        for(int i=0;i<6;i++)levels[i+1]=q.v.roots[i].gameObject;
        var prior=new bool[7];
        for(int i=0;i<7;i++)prior[i]=levels[i].activeSelf;
        int groups=0,spots=0;
        float minimum=20;
        var rims=new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back};
        void Group(Vector3 start,bool ahead=false,int arena=0)
        {
            groups++;
            var landed=new Vector3[4];
            for(int seat=0;seat<4;seat++)
            {
                Vector3 p=arena==1?PartyFooting.ForestFight(seat):arena==2?PartyFooting.ShoreFight(start,seat):
                    PartyFooting.Group(start,seat,ahead);
                if(!Physics.Raycast(p+Vector3.up*.32f,Vector3.down,out var floor,.73f,1,QueryTriggerInteraction.Ignore)
                    ||floor.normal.y<.99f||floor.point.y>p.y||p.y-floor.point.y>.26f)
                    throw new Exception($"PIER missing party floor {groups}/{seat} {p:F2}");
                foreach(var rim in rims)
                    if(!Physics.Raycast(p+rim*.27f+Vector3.up*.32f,Vector3.down,out var edge,.73f,1,QueryTriggerInteraction.Ignore)
                        ||Mathf.Abs(edge.point.y-floor.point.y)>.10f)
                        throw new Exception($"PIER party ledge {groups}/{seat} {p:F2} {rim}");
                var block=Physics.OverlapCapsule(floor.point+Vector3.up*.46f,floor.point+Vector3.up*1.86f,
                    .42f,1|(1<<28),QueryTriggerInteraction.Collide);
                if(block.Length>0)throw new Exception($"PIER blocked party landing {groups}/{seat} {p:F2} {block[0].name}");
                for(int j=0;j<seat;j++)
                {
                    float gap=Vector3.Distance(landed[j],p);
                    if(gap<1.49f)throw new Exception($"PIER shared landing {groups}/{seat} {p:F2} {gap}");
                    minimum=Mathf.Min(minimum,gap);
                }
                if(arena==0 && PartyFooting.Group(start,-1,ahead)!=start)
                    throw new Exception("PIER solo arrival moved");
                landed[seat]=p;spots++;
            }
        }
        try
        {
            for(int c=1;c<=7;c++)
            {
                for(int i=0;i<7;i++)levels[i].SetActive(c==i+1);
                Physics.SyncTransforms();
                if(c==1)
                {
                    Group(new Vector3(0,.1f,60));
                    Group(new Vector3(-13,.1f,76));
                    Group(new Vector3(0,.1f,85));
                    Group(new Vector3(0,-3.9f,74),true);
                    Group(new Vector3(14,.09f,93));
                    Group(new Vector3(14,.1f,99));
                    Group(Vector3.zero,false,1);
                }
                else
                {
                    var o=q.v.Origin(c);
                    foreach(int z in new[]{0,27,56,58,69,99})Group(o+new Vector3(0,.12f,z),z==56||z==99);
                    Group(o,false,2);
                }
            }
        }
        finally
        {
            for(int i=0;i<7;i++)levels[i].SetActive(prior[i]);
            Physics.SyncTransforms();
        }
        Debug.Log($"PIER PARTY PASS points={groups} positions={spots} floorRays={5*spots} radius=.42 minSpacing={minimum:F2}");
    }
    public static void Check(Quest q)
    {
        var desc=Object.FindObjectOfType<VRCSceneDescriptor>();
        if(desc.spawns.Length!=24||q.innPads.Length!=24||q.quayPads.Length!=24||
           desc.spawnOrder!=VRC_SceneDescriptor.SpawnOrder.Sequential)throw new Exception("PIER arrival configuration");
        var camp=q.camp.gameObject;var lake=q.ramble.land;
        bool visible=camp.activeSelf,water=lake.activeSelf;
        float narrow=100;
        try
        {
            foreach(bool shore in new[]{false,true})
            {
                camp.SetActive(!shore);lake.SetActive(shore);Physics.SyncTransforms();
                var pads=shore?q.quayPads:q.innPads;
                for(int j=0;j<pads.Length;j++)
                {
                    var p=pads[j];
                    if(!shore&&(desc.spawns[j].position-p).sqrMagnitude>.001f)throw new Exception("PIER spawn transform "+j);
                    if(!Physics.Raycast(p+Vector3.up*.4f,Vector3.down,out var floor,.81f,1,QueryTriggerInteraction.Ignore) ||
                       floor.normal.y<.99f || floor.point.y>p.y || p.y-floor.point.y>.24f)
                        throw new Exception($"PIER missing floor {shore} {j} {p:F2}");
                    var block=Physics.OverlapCapsule(floor.point+Vector3.up*.46f,floor.point+Vector3.up*1.86f,.42f,1|(1<<28),QueryTriggerInteraction.Collide);
                    if(block.Length>0)throw new Exception($"PIER obstructed pad {shore} {j} {p:F2} {block[0].name}");
                    float distance=120;
                    for(int i=0;i<j;i++)distance=Mathf.Min(distance,Vector3.Distance(p,pads[i]));
                    narrow=Mathf.Min(narrow,distance);
                    if(distance<1.5f)throw new Exception($"PIER close pads {shore} {j} {distance}");
                }
            }
        }
        finally {camp.SetActive(visible);lake.SetActive(water);Physics.SyncTransforms();}
        CheckParty(q);
        Debug.Log($"PIER ARRIVALS PASS spawn=24 landing=24 radius=.42 minSpacing={narrow:F2}");
    }
}
