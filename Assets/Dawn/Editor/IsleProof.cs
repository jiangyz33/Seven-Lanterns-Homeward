using System;
using System.Collections.Generic;
using UnityEngine;

// Editor-only pass over built Unity colliders. All toggles are restored even
// for a failing probe. Covers each interaction volume, not just each code.
public static class IsleProof
{
    static readonly HashSet<string> errors=new HashSet<string>();
    static readonly Vector3 Up=Vector3.up;
    static Quest quest;
    static Vector3 origin;
    static int world,walked,aimed,locked;
    static GameObject Part(int n)=>quest.v.parts[36*(world-2)+n];
    static Vector3 Point(float x,float z,float height=0)=>origin+new Vector3(x,height,z);
    static void Toggle(int n,bool on=true){
        var go=Part(n);
        if(!go)errors.Add($"ISLES {world} · missing part {n}");else go.SetActive(on);
    }
    static bool Stand(Vector3 p){
        if(!Physics.Raycast(p+Up*.4f,-Up,out var floor,.56f,1,QueryTriggerInteraction.Ignore))return false;
        if(Mathf.Abs(floor.point.y-p.y)>.09f || floor.normal.y<.85f)return false;
        return !Physics.CheckCapsule(p+Up*.33f,p+Up*1.55f,.249f,1,QueryTriggerInteraction.Ignore);
    }
    static void Walk(float x0,float z0,float x1,float z1){
        Segment(Point(x0,z0),Point(x1,z1));
    }
    static void ReturnTrip(params Vector3[] route){
        for(int j=1;j<route.Length;j++)Segment(route[j-1],route[j]);
        for(int j=route.Length-1;j>0;j--)Segment(route[j],route[j-1]);
    }
    static void Segment(Vector3 a,Vector3 b){
        int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.13f)+1;
        for(int i=0;i<=n;i++){
            Vector3 p=Vector3.Lerp(a,b,i/(float)n);walked++;
            if(!Stand(p)){errors.Add($"ISLES {world} · obstructed or unsupported {p-origin}");return;}
        }
    }
    static void Lock(int part,float x,float z,float height=0,bool across=false){
        locked++;
        var p=Point(x,z,height+.89f);
        var dir=(across?Vector3.right:Vector3.forward)*.67f;
        if(!Physics.Linecast(p-dir,p+dir,out var hit,1,QueryTriggerInteraction.Ignore)
            || !hit.transform.IsChildOf(Part(part).transform))
            errors.Add($"ISLES {world} · part {part} failed to block {x}, {height}, {z}");
    }
    static void Target(int i){
        var volume=quest.targets[i];
        int code=quest.codes[i];
        if(!volume.gameObject.activeInHierarchy){errors.Add("ISLES inactive target "+code);return;}
        Vector3 center=volume.bounds.center;
        for(int j=0;j<32;j++){
            Vector3 feet=center+Quaternion.Euler(0,j*45,0)*Vector3.back*(1.6f+.43f*(j/8));
            // A target can be on a gallery or in the maintenance pit.
            // Use its own floor instead of projecting to the main deck.
            if(!Physics.Raycast(feet+Up*.28f,-Up,out var hitFloor,4.61f,1,QueryTriggerInteraction.Ignore))continue;
            feet.y=hitFloor.point.y;
            if(!Stand(feet))continue;
            Vector3 eye=feet+Up*1.53f;
            if(Physics.Linecast(eye,center,out var wall,1,QueryTriggerInteraction.Ignore) && !volume.bounds.Contains(wall.point))continue;
            if(Physics.Raycast(eye,center-eye,out var hit,3.35f,1<<28,QueryTriggerInteraction.Collide)
                && hit.collider==volume){aimed++;return;}
        }
        errors.Add($"ISLES target {code} has no clear approach to {center-origin}");
    }
    static void Inspect(){
        Physics.SyncTransforms();
        Lock(0,0,63);Lock(1,0,76);
        Lock(35,0,world==3?52.3f:world==7?55:51);
        switch(world){
            case 2: Lock(16,-13,48,3,true);Lock(16,-4,48,0,true);Toggle(16,false);Toggle(13);break;
            case 3:
                Lock(18,-16.17f,48,2.4f,true);Toggle(18,false);Toggle(13);
                Lock(16,0,48.7f);Toggle(16,false);Toggle(17);
                Physics.SyncTransforms();Lock(17,0,48.7f);Toggle(17,false);break;
            case 4: Lock(18,6.1f,46.079f,-2.4f);Toggle(18,false);break;
            case 5:
                Lock(12,-6,46.51f,0,true);
                Toggle(12,false);Toggle(11);Physics.SyncTransforms();Lock(11,6,46.51f,0,true);
                Toggle(14);break;
            case 6:
                Lock(11,-6.401f,47.85f,2.5f,true);Lock(18,3.12f,47.85f,0,true);
                Toggle(11,false);Toggle(12);Toggle(18,false);Toggle(14);break;
            case 7:
                Lock(29,-8.3f,50.1f,2.6f);Lock(30,0,51);Lock(31,8.3f,50.1f,-1.85f);break;
        }
        bool west=world==2||world==3||world==5||world==6;
        if(west){
            Lock(34,-7.9f,20.66f);
            Lock(34,-7.9f,27.96f);
        }
        Toggle(35,false);Toggle(9);Toggle(8);Toggle(34,false);
        if(west){
            Physics.SyncTransforms();
            Walk(-7.9f,18,-7.9f,31);
            Walk(-7.9f,31,-7.9f,18);
            Walk(-7.9f,22,-9.05f,22);
        }
        for(int i=0;i<quest.codes.Length;i++){
            int code=quest.codes[i];
            if(code/100!=world || code%100>=40)continue;
            int n=code%100;
            if(world==5){
                bool past=n>=22&&n<=24;
                Toggle(11,past);Toggle(12,!past);Toggle(16,!past&&n!=26);Toggle(17,n==26);
            }
            Physics.SyncTransforms();
            Target(i);
        }
        Toggle(0,false);Toggle(1,false);
        if(world==2){Toggle(14,false);Toggle(15);}
        if(world==5){Toggle(18,false);Toggle(19);}
        if(world==6){Toggle(16,false);Toggle(17);}
        Physics.SyncTransforms();
        Walk(0,0,0,18.32f);
        Walk(-4.5f,0,4,0);
        Walk(-8,18.32f,5.7f,18.32f);
        Walk(5.7f,18.32f,5.7f,23.8f);
        Walk(5.7f,22,7.5f,22);
        Walk(5.7f,23.8f,0,23.8f);
        Walk(0,23.8f,0,39.42f);
        Walk(0,31,8,31);
        Walk(-6.8f,35,6,35);
        Walk(-8.3f,39.42f,8.3f,39.42f);
        switch(world){
            case 2:
                ReturnTrip(Point(0,39.42f),Point(0,42),Point(-10.2f,42),Point(-17.4f,42,3),
                    Point(-19,42,3),Point(-19,41,3),Point(-19,48,3),Point(-13,48,3),
                    Point(-4,48),Point(0,48),Point(0,42));
                Walk(0,42,0,56);break;
            case 3:
                ReturnTrip(Point(0,39.42f),Point(0,42.15f),Point(-10.2f,42.15f),
                    Point(-16.2f,42.15f,2.4f),Point(-19,42.15f,2.4f),Point(-19,48,2.4f),
                    Point(-5.27f,48,2.4f));
                Walk(0,42,0,56);
                ReturnTrip(Point(0,50.25f),Point(8,50.25f),Point(8,48.5f));break;
            case 4:
                ReturnTrip(Point(0,39.42f),Point(0,42),Point(-7,42),Point(-7,45),
                    Point(-7,42),Point(-10.2f,42),Point(-18,42,3.2f),Point(-20,42,3.2f),
                    Point(-20,49,3.2f),Point(-12,49,3.2f));
                ReturnTrip(Point(6.1f,39.42f),Point(6.1f,40),Point(6.1f,46,-2.4f),
                    Point(6.1f,51,-2.4f),Point(6.1f,47,-2.4f),Point(9,47,-2.4f));
                Walk(0,39.42f,0,56);break;
            case 5:
                ReturnTrip(Point(0,39.42f),Point(0,42),Point(-10.2f,42),
                    Point(-16.6f,42,2.7f),Point(-19,42,2.7f),Point(-19,47.2f,2.7f),
                    Point(-12,47.2f,2.7f));
                Toggle(11);Toggle(12,false);Physics.SyncTransforms();
                ReturnTrip(Point(0,42),Point(-7.3f,42),Point(-7.3f,47.25f),Point(0,47.25f));
                Toggle(11,false);Toggle(12);Physics.SyncTransforms();
                ReturnTrip(Point(0,42),Point(10.3f,42),Point(10.3f,44));
                ReturnTrip(Point(0,42),Point(7.24f,42),Point(7.24f,47.25f),Point(0,47.25f));
                Walk(0,47.25f,0,56);break;
            case 6:
                ReturnTrip(Point(-8.3f,39.42f),Point(-8.3f,40),Point(-8.3f,46,2.5f),
                    Point(-8.3f,47.85f,2.5f),Point(-9,48,2.5f),Point(-6.4f,47.85f,2.5f),
                    Point(-.4f,47.85f),Point(3.1f,47.85f),Point(6.4f,47.85f,1.41f),
                    Point(8.3f,47.85f,1.41f),Point(8.3f,46,1.41f),Point(8.3f,40),Point(8.3f,39.42f));
                Walk(1.2f,47.85f,1.2f,56);Walk(1.2f,56,0,56);break;
            case 7:
                for(int j=0;j<3;j++){
                    for(int k=0;k<3;k++){Toggle(29+k,k!=j);Toggle(26+k,k==j);}
                    Physics.SyncTransforms();
                    if(j==1)ReturnTrip(Point(0,39.42f),Point(0,42.52f),Point(-3.65f,42.52f),
                        Point(-3.65f,45.84f),Point(3.61f,45.84f),Point(3.61f,49.34f),
                        Point(0,49.34f),Point(0,56));
                    else{
                        bool port=j==0;float x=port?-8.3f:8.3f,h=port?2.6f:-1.85f;
                        ReturnTrip(Point(x,39.42f),Point(x,40.9f),Point(x,port?46.6f:45.426f,h),
                            Point(x,47,h),Point(port?-13:12.83f,47,h),Point(x,47,h),
                            Point(x,50.1f,h),Point(x,55),Point(x,56),Point(0,56));
                    }
                }
                break;
        }
        Walk(0,56,0,103);Walk(-3.7f,58,3.5f,58);Walk(0,69,-3.5f,69);
        for(int k=0;k<4;k++) Walk(k%2*2-1,82+k/2*1.5f,0,90);
        for(int k=0;k<12;k++){
            float x=11.93f*Mathf.Cos(k*Mathf.PI/6),z=11.93f*Mathf.Sin(k*Mathf.PI/6);
            Walk(0,90,x,90+z);
        }
    }
    public static void Check(Quest q){
        quest=q;walked=aimed=locked=0;errors.Clear();
        var saved=new Dictionary<GameObject,bool>();
        foreach(var o in q.v.parts)if(o)saved[o]=o.activeSelf;
        foreach(var root in q.v.roots)saved[root.gameObject]=root.gameObject.activeSelf;
        try{
            for(world=2;world<=7;world++){
                origin=new Vector3((world-1)*180,0,0);
                var current=q.v.roots[world-2];
                current.gameObject.SetActive(true);Inspect();current.gameObject.SetActive(false);
            }
            if(errors.Count>0)throw new Exception(string.Join("\n",errors));
            Debug.Log($"DAWN ISLES PASS · {walked} walk samples · {aimed} target rays · {locked} locked crossings");
        }finally{
            foreach(var pair in saved)pair.Key.SetActive(pair.Value);
            Physics.SyncTransforms();quest=null;
        }
    }
}
