using System;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class FloodProof
{
    public static void Inspect()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        var land=q.gameObject.scene.GetRootGameObjects().FirstOrDefault(x=>x.name=="泽 · 云栖泽");
        if(!land)throw new Exception("CLOUDSEA missing district");
        Check(land);
    }
    internal static void Walk(Transform root)
    {
        var start=root.position;
        int samples=0;
        float worst=0;
        Vector3 Step(Vector3 local)
        {
            var from=start+local+Vector3.up*3.21f;
            if(!Physics.Raycast(from,Vector3.down,out var hit,6.67f,1,QueryTriggerInteraction.Ignore) ||
               hit.point.y<.04f || hit.normal.y<.704f)
                throw new Exception($"CLOUDSEA no safe ground at {local:F2} normal={hit.normal.y:F2} h={hit.point.y:F2}");
            Vector3 foot=hit.point+Vector3.up*.251f;
            if(Physics.CheckCapsule(foot,foot+Vector3.up*1.32f,.19f,1,QueryTriggerInteraction.Ignore))
                throw new Exception("CLOUDSEA obstacle on route "+local.ToString("F2"));
            samples++;return hit.point;
        }
        foreach(var trail in Places.Tracks)
        {
            for(int i=1;i<trail.Length;i++){
                Vector3 a=trail[i-1],b=trail[i];int k=Mathf.CeilToInt(Vector3.Distance(a,b)/.34f);
                var last=Step(a);
                for(int j=1;j<=k;j++)
                {
                    Vector3 planned=Vector3.Lerp(a,b,(float)j/k);
                    Vector3 here=Step(planned);
                    float jump=Mathf.Abs(last.y-here.y);
                    worst=Mathf.Max(worst,jump);
                    if(jump>.241f)throw new Exception("CLOUDSEA step at "+planned+" dh="+jump);
                    last=here;
                }
            }
        }
        for(int b=0;b<2;b++)
        {
            Vector3 a=Places.bridgeEnds[b*2],z=Places.bridgeEnds[b*2+1];
            Vector3 side=Vector3.Cross(Vector3.up,z-a).normalized;
            for(int k=-1;k<=1;k++)for(int j=0;j<=169;j++)
            {
                float f=j/169f;
                Step(Vector3.Lerp(a,z,f)+Vector3.up*(Mathf.Sin(f*Mathf.PI)*(b==0?1.64f:1.15f))+side*k*.89f);
            }
        }
        Debug.Log($"CLOUDSEA ROUTES PASS sample={samples} deltaMax={worst:F3}");
    }
    internal static void Probe(Ramble r)
    {
        var host=r.land.transform;
        var list=host.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.gameObject.layer==28 && c.isTrigger).ToArray();
        int readings=0;
        if(r.landings.Length!=5 || r.lanterns.Length!=24 || r.lanterns.Any(b=>!b || b.gameObject.activeSelf ||
           !b.sharedMaterial || b.sharedMaterial.shader.name!="Dawn/Silk lantern"))throw new Exception("CLOUDSEA sky lanterns");
        var sounds=r.soundscape.GetComponentsInChildren<AudioSource>(true);
        if(sounds.Length!=5 || sounds.Any(a=>!a.clip || !a.loop || a.clip.channels!=1 || a.spatialBlend<.95f || a.dopplerLevel>.001f))
            throw new Exception("CLOUDSEA spatial audio");
        for(int k=0;k<r.landings.Length;k++)
        {
            var p=r.landings[k];
            if(!Physics.Raycast(p+Vector3.up*.27f,Vector3.down,out var hit,.94f,1,QueryTriggerInteraction.Ignore) ||
               hit.point.y<=0 || hit.normal.y<.694f || (p-r.lookouts[k]).sqrMagnitude<2.09f ||
               Physics.CheckCapsule(hit.point+Vector3.up*.293f,hit.point+Vector3.up*1.78f,.252f,
                   1|(1<<28),QueryTriggerInteraction.Collide))
                throw new Exception($"CLOUDSEA bad landing {k} at {p:F3} floor={hit.point:F3} normal={hit.normal.y:F2}");
        }
        Debug.Log("CLOUDSEA LANDINGS PASS sites=5 meshPool=24 audio=5");
        foreach(var site in r.lookouts)foreach(var box in r.chests)
        {
            if((box.position-site).sqrMagnitude<3.25f*3.25f)
                throw new Exception("CLOUDSEA overlapping chest and vista "+box.name);
        }
        foreach(var tag in list)
        {
            var at=tag.bounds.center;bool clear=false;
            for(int j=0;j<16;j++)
            {
                var from=at+Quaternion.Euler(0,22.5f*j,0)*Vector3.forward*2.28f;
                if(!Physics.Raycast(from+Vector3.up*1.4f,Vector3.down,out var ground,4.61f,1,QueryTriggerInteraction.Ignore))continue;
                from=ground.point+Vector3.up*1.57f;
                if(ground.point.y<=0 || Vector3.Distance(from,at)>3.97f)continue;
                if(Physics.Linecast(from,at,1,QueryTriggerInteraction.Ignore))continue;
                if(!Physics.Raycast(from,(at-from).normalized,out var mark,4.4f,1<<28,QueryTriggerInteraction.Collide) || mark.collider!=tag)continue;
                clear=true;break;
            }
            if(!clear)throw new Exception("CLOUDSEA blocked target "+tag.name);
            readings++;
        }
        var sites=host.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null &&
            (f.name=="水帘后径" || f.name=="行道石" || f.name=="塔下湖石" || f.name=="千峰 · 渐远" || f.transform.parent.name=="岛榭 · 枫影"));
        foreach(var f in sites)
        {
            var points=f.sharedMesh.vertices;
            foreach(var p in points){
                Vector3 v=f.transform.TransformPoint(p);
                for(int k=0;k<7;k++){
                    Vector3 d=v-r.chests[k].position;
                    if(d.y>.187f && d.y<1.42f && d.x*d.x+d.z*d.z<.678f)
                        throw new Exception($"CLOUDSEA obstruction {f.name} cache {k} offset={d:F2}");
                }
            }
        }
        if(readings<21)throw new Exception("CLOUDSEA missing interactions");
        Debug.Log("CLOUDSEA SIGHT PASS targets="+readings+" chests=7");
    }
    internal static void Check(GameObject land)
    {
        bool before=land.activeSelf;land.SetActive(true);Physics.SyncTransforms();
        var terrain=land.GetComponentsInChildren<MeshCollider>(true);
        if(!terrain.Any(t=>t.bounds.size.x>132 && t.bounds.size.z>132))
            throw new Exception("CLOUDSEA missing walkable ground");
        var place=land.GetComponentsInChildren<Transform>(true);
        if(place.Count(t=>t.parent==land.transform && t.name.StartsWith("螺匣 · "))!=7)throw new Exception("CLOUDSEA missing shells");
        if(place.Count(t=>t.parent==land.transform && t.name.StartsWith("候船桌 · "))!=6)throw new Exception("CLOUDSEA party tables");
        Walk(land.transform);
        Probe(Object.FindObjectOfType<Quest>().ramble);
        land.SetActive(before);
    }
}
