using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

internal static partial class DawnAtelier
{
    // Editor only. Reduce dense scans once in source space, before placing
    // any copies. Retained vertices keep their original UV, shading and
    // position. Never weld UV seams, smooth sharp corners or alter the FBX.
    sealed class StoneCut
    {
        readonly Vector3[] xyz,normals;
        readonly Vector2[] uv;
        readonly List<int>[] adj;
        readonly bool[] boundary,busy;
        readonly float distanceLimit,planeLimit;
        readonly Dictionary<ulong,int> counts=new Dictionary<ulong,int>();
        readonly List<Edge> queue=new List<Edge>();
        int[] tri;
        struct Edge
        {
            public int a,b;
            public float cost;
        }
        public StoneCut(Mesh src,float accuracy)
        {
            xyz=src.vertices;normals=src.normals;uv=src.uv;tri=src.triangles;
            float span=src.bounds.size.magnitude;
            planeLimit=accuracy*span;
            distanceLimit=span*.064f;
            adj=new List<int>[xyz.Length];
            busy=new bool[xyz.Length];boundary=new bool[xyz.Length];
            for(int i=0;i<xyz.Length;i++)adj[i]=new List<int>(7);
        }
        void Index()
        {
            counts.Clear();queue.Clear();
            foreach(var l in adj)l.Clear();
            Array.Clear(boundary,0,boundary.Length);
            Array.Clear(busy,0,busy.Length);
            for(int i=0;i<tri.Length;i+=3)
            for(int j=0;j<3;j++)
            {
                int a=tri[i+j],b=tri[i+(j+1)%3];
                adj[a].Add(i);
                ulong id=((ulong)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
                counts.TryGetValue(id,out int n);counts[id]=n+1;
            }
            foreach(var e in counts)
            {
                int a=(int)(e.Key>>32),b=(int)(uint)e.Key;
                if(e.Value!=2){boundary[a]=boundary[b]=true;continue;}
                float gap=(xyz[a]-xyz[b]).sqrMagnitude;
                float dot=Vector3.Dot(normals[a],normals[b]);
                if(gap<=1e-14f || gap>distanceLimit*distanceLimit || dot<.92f)continue;
                queue.Add(new Edge{a=a,b=b,cost=gap*(1+24*Mathf.Abs(1-dot))});
            }
            queue.Sort((l,r)=>{
                int v=l.cost.CompareTo(r.cost);
                return v!=0?v:l.a!=r.a?l.a.CompareTo(r.a):l.b.CompareTo(r.b);
            });
        }
        static float Area(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        // A valid manifold edge has precisely two mutual neighbours.
        // For each triangle touching a, take the next vertex in winding order
        // so that each neighbour of this interior vertex is counted once.
        bool Link(int a,int b)
        {
            int count=0;
            foreach(int i in adj[a])
            {
                int x=tri[i]==a?tri[i+1]:tri[i+1]==a?tri[i+2]:tri[i];
                if(x==b)continue;
                foreach(int j in adj[b])
                    if(tri[j]==x || tri[j+1]==x || tri[j+2]==x){count++;break;}
            }
            return count==2;
        }
        bool CanMove(int a,int b)
        {
            if(boundary[a] || !Link(a,b))return false;
            // Only collapse edges with a single fan on each side.
            int shared=0;
            foreach(int i in adj[a])
            {
                int k=tri[i]==a?0:tri[i+1]==a?1:2;
                int x=tri[i+(k+1)%3],y=tri[i+(k+2)%3];
                if(x==b || y==b){shared++;continue;}
                Vector3 p=xyz[y]-xyz[x];
                Vector3 before=Vector3.Cross(p,xyz[a]-xyz[x]);
                Vector3 after=Vector3.Cross(p,xyz[b]-xyz[x]);
                float weight=before.magnitude;
                if(weight<=1e-12f || Vector3.Dot(before,after)<.973f*weight*after.magnitude ||
                   after.sqrMagnitude<before.sqrMagnitude*.0625f)return false;
                if(Mathf.Abs(Vector3.Dot(before,xyz[b]-xyz[a]))>planeLimit*weight)return false;
                Vector2 t=uv[y]-uv[x];
                float s=Area(t,uv[a]-uv[x]),r=Area(t,uv[b]-uv[x]);
                if(s*r<=0 || Mathf.Abs(r)<Mathf.Abs(s)*.24f)return false;
            }
            return shared==2;
        }
        void Retire(int v)
        {
            busy[v]=true;
            foreach(int i in adj[v])
                for(int j=0;j<3;j++)busy[tri[i+j]]=true;
        }
        public Mesh Reduce(float fraction)
        {
            int target=(int)(tri.Length*fraction);
            if(uv.Length!=xyz.Length || normals.Length!=xyz.Length)return null;
            int original=tri.Length;
            for(int pass=0;pass<24 && tri.Length>target;pass++)
            {
                Index();int pending=tri.Length;
                var remap=new int[xyz.Length];
                for(int i=0;i<remap.Length;i++)remap[i]=i;
                foreach(var e in queue)
                {
                    int a=e.a,b=e.b;
                    if(busy[a] || busy[b])continue;
                    if(!CanMove(a,b))
                    {
                        if(!CanMove(b,a))continue;
                        a=e.b;b=e.a;
                    }
                    Retire(a);Retire(b);remap[a]=b;
                    pending-=6;
                    if(pending<=target)break;
                }
                if(pending==tri.Length)break;
                var kept=new List<int>(pending);
                for(int i=0;i<tri.Length;i+=3)
                {
                    int a=remap[tri[i]],b=remap[tri[i+1]],c=remap[tri[i+2]];
                    if(a==b || b==c || c==a)continue;
                    kept.Add(a);kept.Add(b);kept.Add(c);
                }
                if(kept.Count!=pending)throw new InvalidOperationException("Invalid edge collapse.");
                tri=kept.ToArray();
            }
            if(tri.Length>=original || tri.Length<target-6)return null;
            var points=new List<Vector3>();
            var shades=new List<Vector3>();
            var tex=new List<Vector2>();
            var map=new Dictionary<int,int>();
            for(int i=0;i<tri.Length;i++)
            {
                int old=tri[i];
                if(!map.TryGetValue(old,out int next)){
                    next=points.Count;map[old]=next;
                    points.Add(xyz[old]);shades.Add(normals[old]);tex.Add(uv[old]);
                }
                tri[i]=next;
            }
            var m=new Mesh{hideFlags=HideFlags.HideAndDontSave};
            m.SetVertices(points);m.SetNormals(shades);m.SetUVs(0,tex);m.SetTriangles(tri,0);
            m.RecalculateTangents();m.RecalculateBounds();MeshUtility.Optimize(m);
            return m;
        }
    }
    static readonly Dictionary<Mesh,Mesh> reductions=new Dictionary<Mesh,Mesh>();
    static Mesh Compact(string key,Mesh input)
    {
        if(input.subMeshCount!=1)return input;
        bool rock=key==Cliff || key==Canyon;
        if(!rock && key!=Conch && key!=Vase)return input;
        if(!reductions.TryGetValue(input,out var reduced))
        {
            reduced=new StoneCut(input,rock?.0017f:.00135f).Reduce(rock?.46f:.33f);
            reductions.Add(input,reduced);
            if(reduced)Debug.Log($"WEAVE REDUCE {key} {input.triangles.Length/3} -> {reduced.triangles.Length/3}");
        }
        return reduced?reduced:input;
    }
    static void ReleaseReductions()
    {
        foreach(var m in reductions.Values)if(m && !AssetDatabase.Contains(m))Object.DestroyImmediate(m);
        reductions.Clear();
    }
}
