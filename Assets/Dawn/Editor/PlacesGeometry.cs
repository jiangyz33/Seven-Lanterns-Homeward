using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// Batches carry per-face surface indices in vertex alpha. Only the floor,
// architecture and actual barriers receive colliders. Leaves do not block rays.
public static partial class Places
{
    static readonly Vector3 Up = Vector3.up, X = Vector3.right, Z = Vector3.forward;
    static Vector3 P(float x=0,float y=0,float z=0) => new Vector3(x,y,z);
    static Vector3 Turn(float degrees) => Quaternion.Euler(0,degrees,0)*X;
    static System.Random seed;
    static float R(float a=0,float b=1) => a+(b-a)*(float)seed.NextDouble();
    static int Pick(params int[] colors) => colors[seed.Next(colors.Length)];
    static Color32 Tint(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);

    static Transform Root(Transform parent,string name,Vector3 offset=default,float yaw=0) {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false); t.localPosition=offset;
        t.localRotation=Quaternion.Euler(0,yaw,0);
        return t;
    }

    // A batch uses a movable local frame. Geometry ends up relative to the
    // grouping transform, so gameplay elements can move independently.
    sealed class Batch
    {
        public readonly Transform root;
        readonly List<Vector3> v=new List<Vector3>(4096);
        readonly List<Color32> c=new List<Color32>(4096);
        readonly List<int> t=new List<int>(8192);
        Matrix4x4 frame=Matrix4x4.identity;
        readonly Stack<Matrix4x4> frames=new Stack<Matrix4x4>();
        int part;
        readonly bool glow;
        public Grain grain=Grain.Auto;
        Color32 Surface(int color)
        {
            var tint=Tint(color);
            if(grain==Grain.Auto && glow)return tint;
            var slot=grain==Grain.Auto?DawnSurfaces.Timber(color):grain;
            tint.a=(byte)(slot==Grain.Water?239:240+(int)slot);
            return tint;
        }
        public Batch(Transform tr,bool emissive=false){root=tr;glow=emissive;}
        public Batch(Transform tr,string name,bool emissive=false):this(Root(tr,name),emissive){}
        public void Push(Vector3 p,float yaw=0,float scale=1) {
            frames.Push(frame);
            frame=frame*Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),Vector3.one*scale);
        }
        public void Pop(){ frame=frames.Pop(); }
        public Vector3 At(Vector3 p) => frame.MultiplyPoint3x4(p);
        public void Block(Vector3 p,Vector3 size,float yaw=0,float pitch=0) {
            var tr=Root(root,"实体",At(p));
            tr.localRotation=frame.rotation*Quaternion.Euler(pitch,yaw,0);
            tr.gameObject.AddComponent<BoxCollider>().size=size*frame.lossyScale.x;
        }
        public void Tri(int color,Vector3 a,Vector3 b,Vector3 d,bool both=false){
            if(v.Count>64000)Flush();
            var col=Surface(color); int i=v.Count;
            v.Add(At(a));v.Add(At(b));v.Add(At(d));
            c.Add(col);c.Add(col);c.Add(col);
            t.Add(i);t.Add(i+1);t.Add(i+2);
            if(both)Tri(color,a,d,b);
        }
        public void Quad(int color,Vector3 a,Vector3 b,Vector3 d,Vector3 e,bool both=false){
            if(v.Count>64000)Flush();
            var col=Surface(color);int i=v.Count;
            v.Add(At(a));v.Add(At(b));v.Add(At(d));v.Add(At(e));
            c.Add(col);c.Add(col);c.Add(col);c.Add(col);
            t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);
            if(both) Quad(color,e,d,b,a);
        }
        public void Beam(int color,Vector3 p,Vector3 u,Vector3 w,Vector3 d) {
            Quad(color,p-u-w-d,p-u+w-d,p+u+w-d,p+u-w-d);
            Quad(color,p-u-w+d,p+u-w+d,p+u+w+d,p-u+w+d);
            Quad(color,p-u+w-d,p-u+w+d,p+u+w+d,p+u+w-d);
            Quad(color,p-u-w-d,p+u-w-d,p+u-w+d,p-u-w+d);
            Quad(color,p-u-w-d,p-u-w+d,p-u+w+d,p-u+w-d);
            Quad(color,p+u-w-d,p+u+w-d,p+u+w+d,p+u-w+d);
        }
        public void Box(int color,Vector3 p,float x,float y,float z,float yaw=0,bool solid=false) {
            var q=Quaternion.Euler(0,yaw,0);
            Beam(color,p,q*X*x*.5f,Up*y*.5f,q*Z*z*.5f);
            if(solid)Block(p,P(x,y,z),yaw);
        }
        public void Bar(int color,Vector3 a,Vector3 b,float width,float depth=0) {
            if((a-b).sqrMagnitude<.000001f) return;
            var q=Quaternion.FromToRotation(Up,b-a);
            Beam(color,(a+b)*.5f,q*X*width*.5f,(b-a)*.5f,q*Z*(depth>0?depth:width)*.5f);
        }
        public void Pipe(int color,Vector3 a,Vector3 b,float ra,float rb=-1,int n=7,bool caps=true){
            if((a-b).sqrMagnitude<.000001f)return;
            if(rb<0) rb=ra;
            var q=Quaternion.FromToRotation(Up,b-a);
            Vector3 u=q*X;
            for(int i=1;i<=n;i++) {
                float angle=i*6.2831853f/n;
                Vector3 w=q*P(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 l0=a+ra*u,l1=a+ra*w,h0=b+rb*u,h1=b+rb*w;
                if(rb>0)Quad(color,l0,h0,h1,l1); else Tri(color,l0,b,l1);
                if(caps){if(rb>0)Tri(color,b,h1,h0);Tri(color,a,l0,l1);}
                u=w;
            }
        }
        public void Drum(int color,Vector3 p,float bottom,float top,float height,int n=10) {
            Pipe(color,p,p+height*Up,bottom,top,n);
        }
        public void Ring(int color,Vector3 p,float radius,float thickness,int n=16,bool upright=false){
            Vector3 prev=p+X*radius;
            for(int i=1;i<=n;i++){
                float a=i*6.2831853f/n;
                Vector3 curr=p+(X*Mathf.Cos(a)+(upright?Up:Z)*Mathf.Sin(a))*radius;
                Pipe(color,prev,curr,thickness,thickness,5,false);prev=curr;
            }
        }
        public void Stone(int color,Vector3 p,float x,float y,float z,float angle=0) {
            Vector3 top=p+Up*y,bot=p-Up*y;
            float step=6.2831853f/5;
            for(int i=0;i<5;i++){
                float a=i*step+angle;
                Vector3 hi=p+P(Mathf.Cos(a)*x,y*.42f,Mathf.Sin(a)*z),
                lo=p+P(Mathf.Cos(a+step*.5f)*x,-y*.42f,Mathf.Sin(a+step*.5f)*z),
                hi2=p+P(Mathf.Cos(a+step)*x,y*.42f,Mathf.Sin(a+step)*z),
                lo2=p+P(Mathf.Cos(a+step*1.5f)*x,-y*.42f,Mathf.Sin(a+step*1.5f)*z);
                Tri(color,top,hi2,hi);Tri(color,hi,hi2,lo);Tri(color,lo,hi2,lo2);Tri(color,bot,lo,lo2);
            }
        }
        public Mesh BakedMesh(string title)
        {
            var mesh=new Mesh{name=title};
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return Forge.Save(mesh);
        }
        public void Flush(){
            if(v.Count==0)return;
            var mesh=new Mesh{name=root.name+"."+part++};
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            SaveMesh(root,mesh,glow);
            v.Clear();c.Clear();t.Clear();
        }
    }
}
