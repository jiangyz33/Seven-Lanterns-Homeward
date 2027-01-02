using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal static partial class LanternSculpt
{
    internal const string Mark=" [Relief 1]";
    static readonly V X=V.right,Y=V.up,Z=V.forward,O=V.zero;
    static V P(float x,float y,float z=0)=>new V(x,y,z);
    static V Rad(float deg,float r=1,float h=0)=>P(Sin(deg*Deg2Rad)*r,h,Cos(deg*Deg2Rad)*r);
    static V Clock(float deg,float r=1,float z=0)=>P(Sin(deg*Deg2Rad)*r,Cos(deg*Deg2Rad)*r,z);
    static V L(V a,V b,float t)=>V.LerpUnclamped(a,b,t);
    static V Mid(V a,V b,V c,float t)=>L(L(a,b,t),L(b,c,t),t);
    static V Along(V a,V b,V c,V d,float t)=>L(Mid(a,b,c,t),Mid(b,c,d,t),t);
    static float Bulge(float t)=>t<=0||t>=1?0:Max(0,Sin(PI*t));
    static float Bell(float t)=>Sqrt(Max(0,4*t*(1-t)));
    static V Through(float t,params V[] path)
    {
        float u=Clamp01(t)*(path.Length-1);int j=Min(FloorToInt(u),path.Length-2);
        var a=path[Max(0,j-1)];var b=path[j];var c=path[j+1];var d=path[Min(path.Length-1,j+2)];
        u-=j;
        return b+.5f*u*((c-a)+u*((2*a-5*b+4*c-d)+u*(3*(b-c)+d-a)));
    }
    static V Axis(V n,V view)
    {
        var w=V.Cross(n,view);
        return w.sqrMagnitude>.0000001f?w.normalized:V.Cross(n,Abs(n.y)<.75f?Y:X).normalized;
    }

    const int Coal=0x101a28,Ink=0x172c36,Moss=0x638a59,Jade=0x167577,Teal=0x2faaa0,
        Sea=0x89dbca,Fir=0x10444a,Cream=0xffefc6,Shell=0xe3c7a1,Gold=0xefaf50,
        Champ=0xffda84,Copper=0xb06532,Bronze=0x8c4829,Scarlet=0xb5362e,Ochre=0xe46f30,
        Bark=0x442534,Rust=0x7c3234,Steel=0x485874,Slate=0x2a3a53,Glass=0xaddbda,
        Silver=0x97abc0,Snow=0xe6f3ed,Violet=0x5d3972,Lilac=0x9776ba,Blue=0x235580,
        Dusk=0x242340,Midnight=0x171a39;
    const int Sun=0x1fff0b2,Spark=0x1ffb342,Frost=0x18ffff7,Fire=0x1ff4d27,
        Pearl=0x1ffffe3,Opal=0x1b6b6ff,Glow=0x179f5bc,Blush=0x1ffada4;
    static int Mix(int a,int b,float weight)
    {
        int C(int s)=>RoundToInt(Lerp((a>>s)&255,(b>>s)&255,weight))<<s;
        return (a&0x1000000)|C(16)|C(8)|C(0);
    }
    static int Tone(int a,float v)=>v<1?Mix(a,0,1-v):Mix(a,0xffffff,v-1);
    static Vector2 Silk(int design,float u,float v)
    {
        if(design<0)return Vector2.zero;
        return new Vector2((design%2)*.5f+.01f+.48f*Clamp01(u),
            (design>=4?4f:2f)+(design%4<2?.5f:0)+.012f+.476f*Clamp01(v));
    }

    // Temporary editor data. The runtime receives one indexed mesh in place
    // of the original asset per pivot, including its existing emission slot.
    sealed partial class Chisel
    {
        public readonly Piece piece;
        public readonly Mesh source;
        public readonly byte family;
        readonly List<V> pos=new List<V>(),normals=new List<V>();
        readonly List<Color32> tint=new List<Color32>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int>[] faces;
        public int Count=>pos.Count;
        public void Hollow(V center,float radius)
        {
            // Recess breast plates around the fixed lantern without moving
            // either the hit point or its animated mounting transform.
            for(int i=0;i<pos.Count;i++)
            {
                var point=pos[i];
                float r=new Vector2(point.x-center.x,point.y-center.y).magnitude;
                if(r>=radius*1.61f||point.z<center.z-.17f)continue;
                float depth=center.z-.067f+.28f*SmoothStep(0,1,InverseLerp(.59f,1.61f,r/radius));
                point.z=Min(point.z,depth);
                pos[i]=point;
            }
            for(int i=0;i<normals.Count;i++)normals[i]=O;
            foreach(var indices in faces)
            for(int j=0;j<indices.Count;j+=3)
            {
                int a=indices[j],b=indices[j+1],c=indices[j+2];
                var n=V.Cross(pos[b]-pos[a],pos[c]-pos[a]);
                normals[a]+=n;normals[b]+=n;normals[c]+=n;
            }
        }
        public void Offset(V shift)
        {
            for(int i=0;i<pos.Count;i++)pos[i]+=shift;
        }
        public bool Glows=>faces.Length>1;
        public Chisel(Piece work)
        {
            piece=work;source=piece.mesh;family=source.colors32[0].a;
            faces=new List<int>[source.subMeshCount];
            for(int i=0;i<faces.Length;i++)faces[i]=new List<int>();
            Original(null);
        }
        public void Clear()
        {
            pos.Clear();normals.Clear();tint.Clear();uv.Clear();air?.Clear();
            foreach(var f in faces)f.Clear();
        }
        public int Put(int col,V at,Vector2 cloth=default)
        {
            int i=Count;
            pos.Add(at);normals.Add(O);uv.Add(cloth);
            tint.Add(new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,family));
            return i;
        }
        static bool Valid(V f)=>f.sqrMagnitude>1e-18f;
        public void Tri(int col,int i,int j,int k)
        {
            if(i==j||i==k||j==k)return;
            V n=V.Cross(pos[j]-pos[i],pos[k]-pos[i]);
            if(!Valid(n))return;
            var list=faces[col>0xffffff&&Glows?1:0];
            list.Add(i);list.Add(j);list.Add(k);
            normals[i]+=n;normals[j]+=n;normals[k]+=n;
        }
        public void Quad(int col,int i,int j,int k,int l)
        {
            Tri(col,i,j,k);Tri(col,i,k,l);
        }
        // Keep UV seams, face families and creases when reusing inlaid parts.
        // A cluster is keyed by the first normal so a chain of gentle faces
        // cannot accidentally wrap all the way around a sharp carving.
        public void Original(Func<V,int,Vector2,bool> keep)
        {
            Clear();
            var p=source.vertices;var c=source.colors32;var q=source.uv;
            var lookup=new Dictionary<(V,int,Vector2),List<(int,V)>>();
            int Find(int i,int slot,V normal)
            {
                var color=c[i];
                int col=(slot<<24)|(color.r<<16)|(color.g<<8)|color.b;
                Vector2 coord=q.Length>0?q[i]:Vector2.zero;
                var key=(p[i],col,coord);
                if(!lookup.TryGetValue(key,out var fan))lookup[key]=fan=new List<(int,V)>(1);
                foreach(var a in fan)if(V.Dot(a.Item2,normal)>.644f)return a.Item1;
                int added=Put(col,p[i],coord);fan.Add((added,normal));
                return added;
            }
            for(int j=0;j<faces.Length;j++)
            {
                int[] indices=source.GetTriangles(j);
                for(int k=0;k<indices.Length;k+=3)
                {
                    int a=indices[k],b=indices[k+1],d=indices[k+2];
                    var axis=V.Cross(p[b]-p[a],p[d]-p[a]);
                    if(!Valid(axis))continue;
                    var n=axis/axis.magnitude;
                    int col=(j<<24)|(c[a].r<<16)|(c[a].g<<8)|c[a].b;
                    if(keep!=null&&!keep((p[a]+p[b]+p[d])/3,col,q.Length>0?q[a]:Vector2.zero))continue;
                    Tri(col,Find(a,j,n),Find(b,j,n),Find(d,j,n));
                }
            }
        }
        public Mesh Finish()
        {
            if(Count>=65535||Count<3)throw new InvalidDataException(source.name+" vertex count "+Count);
            for(int i=0;i<Count;i++)
            {
                V n=normals[i];
                normals[i]=Valid(n)?n/n.magnitude:Y;
                if(float.IsNaN(pos[i].sqrMagnitude)||float.IsInfinity(pos[i].sqrMagnitude))
                    throw new InvalidDataException(source.name+" non-finite vertex");
            }
            var m=new Mesh{name=source.name+Mark};
            m.SetVertices(pos);m.SetNormals(normals);m.SetColors(tint);
            Streams(m);
            if(uv.Any(t=>t!=Vector2.zero))m.SetUVs(0,uv);
            m.subMeshCount=faces.Length;
            for(int j=0;j<faces.Length;j++)
            {
                if(faces[j].Count==0&&source.GetIndexCount(j)!=0)
                    throw new InvalidDataException(source.name+" lost submesh "+j);
                m.SetTriangles(faces[j],j,false);
            }
            m.RecalculateBounds();
            Enclose(m);
            return m;
        }

        // A circle can collapse to one vertex at a pole. Each pair of loops
        // is joined with consistent winding, including the terminal fans.
        public void Join(int col,int[] prev,int[] next,bool close=true)
        {
            int m=Max(prev.Length,next.Length);
            for(int j=0;j<m-(close?0:1);j++)
            {
                int k=(j+1)%m;
                Quad(col,prev[j%prev.Length],prev[k%prev.Length],
                    next[k%next.Length],next[j%next.Length]);
            }
        }
        public void Rise(int col,int sides,int steps,Func<int,float,V> sample,
            Func<int,float,int> color=null,Func<int,float,Vector2> cloth=null,
            bool closeStart=true,bool closeEnd=true,bool loop=false)
        {
            int[] first=null,prior=null;
            for(int j=0;j<=steps;j++)
            {
                int[] current;
                if(loop&&j==steps)current=first;
                else
                {
                    int count=((j==0&&closeStart)||(j==steps&&closeEnd))&&!loop?1:sides;
                    current=new int[count];
                    for(int i=0;i<count;i++)
                    {
                        float a=i*2*PI/sides;
                        current[i]=Put(color?.Invoke(j,a)??col,sample(j,a),cloth?.Invoke(j,a)??Vector2.zero);
                    }
                }
                if(j==0)first=current;else Join(col,prior,current);
                prior=current;
            }
        }
        public void Egg(int col,V center,V size,int sides=12,int steps=7,V tilt=default,float style=.07f)
        {
            var q=Quaternion.Euler(tilt);
            Rise(col,sides,steps,(j,a)=>{
                if(j==0||j==steps)return center+q*(Y*size.y*(j==0?-1:1));
                float lat=PI*(j/(float)steps-.5f);
                return center+q*V.Scale(size,P(Sin(a)*Cos(lat),Sin(lat),Cos(a)*Cos(lat)));
            },(j,a)=>Tone(col,1+style*(j*1.5f/steps-1)));
        }
        public void Bead(int col,V center,float r,int n=8)=>Egg(col,center,V.one*r,n,n/2+1);
        public void Turn(int col,V center,int sides,V tilt,params V[] profile)
        {
            var q=Quaternion.Euler(tilt);
            Rise(col,sides,profile.Length-1,(j,a)=>{
                V p=profile[j];
                return center+q*P(Sin(a)*p.x,p.y,Cos(a)*p.z);
            },(j,a)=>Tone(col,.94f+.06f*Min(1,j)),null,profile[0].x==0,profile[profile.Length-1].x==0);
        }
        // Parallel transport keeps narrow tubes from rolling over where a
        // knot or an antler bends through the projection direction.
        public void Sweep(int col,int sides,int steps,Func<float,V> center,Func<float,float> radius,
            V view=default,float flat=1,Func<float,int> shade=null,bool loop=false,
            bool capA=true,bool capB=true,Func<float,float,float> relief=null)
        {
            var points=new V[steps+1];var across=new V[steps+1];var normal=new V[steps+1];
            var width=new float[steps+1];
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                points[j]=center(t);width[j]=Max(0,radius(t));
                float d=.37f/steps;
                V dir=(center(loop?t+d:Min(1,t+d))-center(loop?t-d:Max(0,t-d))).normalized;
                if(dir==O)dir=Y;
                V n=j==0||loop?(view==O?Z:view):normal[j-1];
                across[j]=Axis(dir,n);
                normal[j]=V.Cross(across[j],dir).normalized;
            }
            int shadeAt(int j,float a)=>shade==null?col:shade(j/(float)steps);
            Rise(col,sides,steps,(j,a)=>{
                float w=width[j]*(relief==null?1:relief(j/(float)steps,a));
                return points[j]+w*(Sin(a)*across[j]+flat*Cos(a)*normal[j]);
            },shadeAt,null,width[0]==0,width[steps]==0,loop);
            int end=Count-sides;
            // Flat caps split off from the wall to preserve the turned edge.
            if(!loop&&capA&&width[0]>0)Cap(shadeAt(0,0),points[0],Count-((width[steps]==0?1:sides)+steps*sides),sides,true);
            if(!loop&&capB&&width[steps]>0)Cap(shadeAt(steps,0),points[steps],end,sides,false);
        }
        void Cap(int col,V center,int start,int sides,bool reverse)
        {
            int tip=Put(col,center);var ring=new int[sides];
            for(int j=0;j<sides;j++)ring[j]=Put(col,pos[start+j]);
            for(int i=0;i<sides;i++)
            {
                int k=(i+1)%sides;
                if(reverse)Tri(col,tip,ring[k],ring[i]);else Tri(col,tip,ring[i],ring[k]);
            }
        }
        public void Rod(int col,V a,V b,float r,float end=-1,int sides=8)
        {
            Sweep(col,sides,1,t=>L(a,b,t),t=>Lerp(r,end<0?r:end,t));
        }
        public void Cord(int col,float r,int sides,params V[] path)
        {
            Sweep(col,sides,(path.Length-1)*3,t=>Through(t,path),t=>r);
        }
        public void Arch(int col,V a,V b,V c,float start,float end,int sides=7,int steps=6)
        {
            Sweep(col,sides,steps,t=>Mid(a,b,c,t),t=>Lerp(start,end,t));
        }
        public void Spike(int col,int tip,float r,int sides,V view,float flat,params V[] path)
        {
            Sweep(col,sides,(path.Length-1)*4,t=>Through(t,path),
                t=>r*Pow(1-t,.72f)*(1+.12f*Bulge(t)),view,flat,t=>Mix(col,tip,SmoothStep(.02f,1,t)));
        }
        public void Hoop(int col,V center,V normal,float r,float wire,int sides=20,int round=6,float ratio=1)
        {
            var u=Axis(normal,Abs(normal.y)>.99f?Z:Y);
            V v=V.Cross(normal,u).normalized*ratio;
            Sweep(col,round,sides,t=>center+r*(u*Cos(t*2*PI)+v*Sin(t*2*PI)),t=>wire,normal,1,null,true);
        }
        public void Coin(int col,V center,V normal,float r,float deep,int sides=18)
        {
            normal.Normalize();
            var q=Quaternion.FromToRotation(Y,normal);
            Turn(col,center,sides,q.eulerAngles,P(0,-deep),P(.82f*r,-deep,.82f*r),
                P(r,-deep*.61f,r),P(r,deep*.38f,r),P(.87f*r,deep*.88f,.87f*r),P(0,deep));
        }

        // The front and back share a curved perimeter. A convex leading
        // ridge and a second, shallower underside keep every vane solid
        // while its hand-painted atlas remains continuous at both edges.
        public void Vane(int col,V a,V b,V c,float width,float high,V view,
            int design=-1,int rows=9,int sides=8,int tip=-1,float curl=0,float cut=0,float twist=0)
        {
            if(tip<0)tip=col;
            var mid=new V[rows+1];var ax=new V[rows+1];var up=new V[rows+1];
            for(int j=0;j<=rows;j++)
            {
                float t=j/(float)rows;
                V dir=(L(b-a,c-b,t)).normalized;
                if(dir==O)dir=(c-a).normalized;
                ax[j]=Quaternion.AngleAxis(twist*t,dir)*Axis(dir,view);
                up[j]=V.Cross(ax[j],dir).normalized;
                mid[j]=Mid(a,b,c,t);
            }
            Rise(col,sides,rows,(j,u)=>{
                if(j==0||j==rows)return mid[j];
                float t=j/(float)rows,s=Sin(u),f=Cos(u),k=Pow(Bulge(t),.69f)*(1.13f-.34f*t);
                float notch=cut>0&&j>1&&j<rows-1&&Abs(s)>.92f&&((s>0&&j%4==2)||(s<0&&j%5==4))?cut:0;
                float w=width*k*((1-notch)*s+curl*t);
                float h=high*k*(f>0?Pow(f,1.7f):.68f*f);
                return mid[j]+ax[j]*w+up[j]*h;
            },(j,u)=>{
                float t=j/(float)rows;
                return Tone(Mix(col,tip,SmoothStep(0,1,t)),.78f+.16f*t+.105f*Cos(u)+.07f*Abs(Sin(u)));
            },(j,u)=>Silk(design,j==0||j==rows?.5f:.5f+.5f*Sin(u),1-j/(float)rows));
        }
        public void Leaf(int col,int tip,V a,V b,float width,float high,V view,float bow=0,int rows=6,int sides=6)
        {
            V mid=L(a,b,.4f)+view.normalized*bow;
            Vane(col,a,mid,b,width,high,view,-1,rows,sides,tip);
        }
        public void Eye(V at,float s,float w,float h,float yaw,float roll,int iris,int rim=Gold,int lamp=Pearl)
        {
            V tilt=P(0,yaw*s,roll*s);var q=Quaternion.Euler(tilt);
            V u=q*(X*w*s),v=q*(Y*h),n=q*Z;
            Egg(Coal,at,P(w,h,h*.62f),12,6,tilt);
            Egg(iris,at+n*h*.36f,P(w*.716f,h*.644f,h*.5f),12,6,tilt);
            Egg(Coal,at+n*h*.81f,P(.118f*w,h*.533f,h*.124f),8,4,tilt);
            Bead(lamp,at+n*h*.96f+v*.212f-u*.172f,h*.18f,6);
            Arch(rim,at-u*.94f+n*h*.14f,at+v*1.75f+n*h*.86f,at+u*1.23f+v*.26f,h*.19f,h*.076f);
        }
    }
}
