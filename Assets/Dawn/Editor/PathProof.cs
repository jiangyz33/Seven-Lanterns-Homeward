using System;
using System.Collections.Generic;
using UnityEngine;

// Editor-only smoke test against the generated colliders, including the two
// stacked floors at the drawbridge. Does not run or drive a player controller.
public static class PathProof
{
    static Vector3 V(float x,float z,float y=0) => new Vector3(x,y,z);
    static readonly Vector3 U=Vector3.up;
    const int Solid=1<<0;
    const float Radius=.246f;
    const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
    static int samples, barriers, targets;
    static readonly Collider[] hits=new Collider[16];
    static readonly HashSet<string> failures=new HashSet<string>();

    static void At(Vector3 feet,string label)
    {
        // 45 cm probe clearance also avoids hitting any planks one floor up.
        if(!Physics.Raycast(feet+U*.45f,-U,out var ground,.65f,Solid,Ignore)
            || Mathf.Abs(ground.point.y-feet.y)>.13f || ground.normal.y<.7f)
        {
            failures.Add($"PATH {label} · no walkable surface at {feet}, hit {ground.point}");
            return;
        }
        Vector3 actual=ground.point;
        int n=Physics.OverlapCapsuleNonAlloc(actual+U*.34f,actual+U*1.55f,Radius,hits,Solid,Ignore);
        if(n!=0)failures.Add($"PATH {label} · blocked at {feet} by {hits[0].transform.parent.name} / {hits[0].bounds}");
        samples++;
    }
    static void Walk(string label,params Vector3[] path)
    {
        At(path[0],label);
        for(int i=1;i<path.Length;i++){
            int n=Mathf.CeilToInt((path[i]-path[i-1]).magnitude/.14f);
            for(int j=1;j<=n;j++)At(Vector3.Lerp(path[i-1],path[i],j/(float)n),label);
        }
    }
    static void Closed(GameObject obstacle,Vector3 from,Vector3 to)
    {
        if(!Physics.Linecast(from+U*1.13f,to+U*1.13f,out var hit,Solid,Ignore)
            || !hit.transform.IsChildOf(obstacle.transform))
            failures.Add($"PATH {obstacle.name} · barrier does not intercept {from} → {to}");
        barriers++;
    }
    static void CanAim(Quest q,int code,Vector3 p)
    {
        At(p,"aim "+code);
        Vector3 eye=p+U*1.53f;
        for(int i=0;i<q.codes.Length;i++)
        {
            if(q.codes[i]!=code || !q.targets[i].gameObject.activeInHierarchy)continue;
            var d=q.targets[i].bounds.center-eye;
            float reach=code==23||(code>=25&&code<=28)||code==37||(code>=42&&code<=44)?3.25f:4.4f;
            if(Physics.Raycast(eye,d,out var hit,reach,1<<28,QueryTriggerInteraction.Collide)
               && hit.collider==q.targets[i]) { targets++; return; }
        }
        failures.Add($"PATH target {code} cannot be aimed from {p}");
    }
    static void Switch(Quest q,int off,int on=-1)
    {
        q.parts[off].SetActive(false);
        if(on!=-1)q.parts[on].SetActive(true);
        Physics.SyncTransforms();
    }
    public static void Check(Quest q)
    {
        samples=barriers=targets=0;
        failures.Clear();
        var saved=new Dictionary<GameObject,bool>();
        foreach(var p in q.parts) {
            if(!p)throw new Exception("PATH missing environmental state node");
            saved.Add(p,p.activeSelf);
        }
        saved.Add(q.grove.gameObject,q.grove.gameObject.activeSelf);
        saved.Add(q.camp.gameObject,q.camp.gameObject.activeSelf);
        var originalAngle=q.bridge.localRotation;
        try {
            q.grove.gameObject.SetActive(false);
            q.camp.gameObject.SetActive(true);
            for(int i=0;i<30;i++)q.parts[i].SetActive(false);
            foreach(int i in new []{2,3,5,7,8,10,12,14,16,17,19,20,21,25,26,27,28})
                q.parts[i].SetActive(true);
            q.bridge.localRotation=Quaternion.Euler(90,0,0);
            Physics.SyncTransforms();

            Walk("cabin",V(0,-2.05f),V(0,0),V(0,4.13f),V(1.5f,4.2f),V(1.5f,8.6f),V(0,10),V(0,15));
            Walk("training",V(0,0),V(-6,0),V(-11,1.8f),V(-11,4.1f));
            Walk("smith",V(0,0),V(8.64f,1),V(9,4.86f));
            CanAim(q,1,V(0,3.36f)); CanAim(q,2,V(0,13.8f)); CanAim(q,3,V(0,3.4f));
            CanAim(q,4,V(9,4.31f));CanAim(q,5,V(-1.57f,9.22f));CanAim(q,6,V(6.7f,9));
            CanAim(q,7,V(-1.16f,3.95f));CanAim(q,8,V(0,10.71f));CanAim(q,9,V(3.15f,9));
            for(int i=0;i<3;i++)CanAim(q,10+i,V(-9,1+2*i));
            CanAim(q,13,V(1.98f,3.17f));CanAim(q,14,V(-2.86f,2.02f));
            CanAim(q,15,V(-1,12));
            for(int i=1;i<=6;i++){
                int n=(i+1)/2;
                CanAim(q,15+i,V((i%2==0?-4:4)*n,14.5f-.42f*n*n));
            }

            q.camp.gameObject.SetActive(false);
            q.grove.gameObject.SetActive(true);
            Physics.SyncTransforms();
            Walk("A B",V(0,60),V(0,70),V(-4,70));
            CanAim(q,22,V(3.3f,60));CanAim(q,23,V(-4,70));
            Closed(q.parts[25],V(-5,70),V(-8,70));
            Closed(q.parts[10],V(0,72),V(0,74));
            Closed(q.parts[10],V(0,82),V(0,80));
            Closed(q.parts[10],V(-3.5f,78,-4),V(-1.5f,78,-4));
            Closed(q.parts[3],V(-13,76),V(-13,80));
            Closed(q.parts[16],V(4,90),V(8,90));
            Closed(q.parts[28],V(14,100),V(14,104));
            Closed(q.parts[17],V(14,121),V(14,124.5f));

            Switch(q,25);
            Walk("B C",V(-4,70),V(-13,70),V(-13,74),V(-13,76));
            CanAim(q,24,V(-13,74));CanAim(q,25,V(-13,76));
            Switch(q,2);Switch(q,3,4);
            Walk("C D",V(-13,76),V(-13,84),V(-9,84),V(-6,87),V(0,85),V(2,88));
            CanAim(q,26,V(-10.3f,85.6f)); CanAim(q,27,V(-3.39f,84.61f));
            CanAim(q,28,V(2.68f,85.32f));CanAim(q,29,V(3,85.6f));CanAim(q,30,V(-1.46f,85.66f));
            CanAim(q,31,V(2.5f,88.06f));
            Switch(q,8,11);
            CanAim(q,32,V(3.48f,83.76f));
            Walk("tilted bridge alcove",V(-5,78,-4),V(-6,78,-4));
            CanAim(q,34,V(-5,78,-4));CanAim(q,33,V(-5,78,-4));CanAim(q,29,V(-5,78,-4));
            Switch(q,11,8);
            CanAim(q,33,V(-5,78,-4));
            At(V(3,84),"return from tilted bridge");
            q.bridge.localRotation=Quaternion.identity;
            Switch(q,7);Switch(q,10,9);Switch(q,12,13);
            Walk("locked bridge",V(0,85),V(0,71),V(2,69));
            CanAim(q,35,V(2,69));
            Walk("E reversible secret",V(0,74,-4),V(-1.91f,76,-4),V(-3.29f,78,-4),V(-5,78,-4));
            CanAim(q,34,V(-5,78,-4));CanAim(q,36,V(0,74,-4)); CanAim(q,37,V(0,74,-4));
            Switch(q,14,15);
            Walk("E F",V(0,74,-4),V(2,75.67f,-4),V(4.96f,77.29f,-4),V(9,77.29f,-4),
                 V(9,80,-4),V(9,87.5f),V(9,90),V(14,93),V(14,100.4f));
            CanAim(q,38,V(9,77.26f,-4)); CanAim(q,39,V(8,90));
            CanAim(q,40,V(14,93));CanAim(q,41,V(14,100.4f));
            Switch(q,16);
            Walk("F D shortcut",V(9,90),V(4,90),V(3.9f,88));
            Switch(q,28);
            Walk("F G",V(14,100),V(14,106),V(14,114),V(14,122));
            for(int j=0;j<4;j++)At(V(14+((j%2)*2-1)*.96f,106+(j/2)*1.6f),"party spawn");
            CanAim(q,42,V(10,115));CanAim(q,43,V(18,115));CanAim(q,44,V(14,110));
            Switch(q,17);CanAim(q,45,V(14,122));CanAim(q,22,V(18,120));
            if(failures.Count>0)throw new Exception(string.Join("\n",failures));
            Debug.Log($"DAWN PATH PASS · {samples} ground/headroom samples, {barriers} locked crossings and {targets} interaction rays");
        }finally{
            q.bridge.localRotation=originalAngle;
            foreach(var kv in saved)kv.Key.SetActive(kv.Value);
            Physics.SyncTransforms();
        }
    }
}
