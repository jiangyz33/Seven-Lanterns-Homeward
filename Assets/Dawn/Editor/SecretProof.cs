using System;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Flood-fill the actual walkable floor in every hidden space, then require a
// usable hand/eye ray from a reachable cell. Check each return pad separately.
public static class SecretProof
{
    static bool Stand(Vector3 p){
        return Physics.Raycast(p+Vector3.up*.26f,Vector3.down,out var r,.48f,1,QueryTriggerInteraction.Ignore)
            && Mathf.Abs(r.point.y-p.y)<.12f && !Physics.CheckCapsule(p+Vector3.up*.31f,p+Vector3.up*1.54f,.25f,1,QueryTriggerInteraction.Ignore);
    }
    static int eyes;
    static bool Reach(Collider col,Vector3 p){
        Vector3 at=p+Vector3.up*1.52f;
        var delta=col.bounds.center-at;
        if(delta.magnitude>3.79f||delta.magnitude<1.05f)return false;
        eyes++;
        return Physics.Raycast(at,delta,out var hit,4.25f,1<<28,QueryTriggerInteraction.Collide)
            && hit.collider==col && !Physics.Raycast(at,delta,Mathf.Max(.01f,hit.distance-.05f),1,QueryTriggerInteraction.Ignore);
    }
    public static void Check(Quest q)
    {
        var v=q.v;
        if(!v||v.coves.Length!=6||v.memories.Length!=7||!v.memories.All(x=>x))throw new Exception("Missing chamber bindings");
        var bad=new List<string>();int tags=0,tiles=0;eyes=0;
        for(int i=0;i<6;i++){
            int c=i+2;
            var root=v.roots[i].gameObject;var room=v.coves[i];
            var prize=v.props[10*i];var closed=v.props[10*i+1];
            try{
                root.SetActive(true);
                room.SetActive(true);
                prize.SetActive(true);closed.SetActive(false);
                Physics.SyncTransforms();
                var origin=room.transform.position;
                Vector3 back=v.berths[i]-Vector3.up*.11f;
                if(!Stand(back))bad.Add("return "+c+" at "+(back-root.transform.position));
                var todo=new Queue<Vector2Int>();
                var visited=new HashSet<Vector2Int>();
                var nearby=new List<Vector3>();
                todo.Enqueue(Vector2Int.zero);
                var directions=new[]{Vector2Int.up,Vector2Int.right,Vector2Int.left,Vector2Int.down};
                while(todo.Count>0){
                    var a=todo.Dequeue();
                    if(!visited.Add(a)||Math.Abs(a.x)>30||Math.Abs(a.y)>44)continue;
                    var p=origin+new Vector3(.5f*a.x,0,.5f*a.y);
                    if(!Stand(p))continue;
                    tiles++;nearby.Add(p);
                    foreach(var d in directions)todo.Enqueue(a+d);
                }
                int targets=0;
                for(int n=0;n<q.codes.Length;n++){
                    int id=q.codes[n];
                    if(id/100!=c || id%100<50 || id%100>59)continue;
                    var target=q.targets[n];tags++;targets++;
                    bool ok=id%100==50?Reach(target,back):nearby.Any(p=>Reach(target,p));
                    if(!ok)bad.Add("no walkable approach "+id+" at "+(target.bounds.center-root.transform.position));
                }
                if(targets<(c==3||c==4||c==5?8:7))bad.Add("missing targets "+c+" total="+targets);
            } finally {
                closed.SetActive(true);prize.SetActive(false);
                root.SetActive(false);room.SetActive(false);
            }
        }
        Physics.SyncTransforms();
        if(bad.Count>0)throw new Exception("DAWN SECRET ERROR "+string.Join(" / ",bad));
        Debug.Log($"DAWN COVES PASS {tiles} connected walk cells, {tags} interaction volumes, {eyes} rays, 6 return pads");
    }
}
