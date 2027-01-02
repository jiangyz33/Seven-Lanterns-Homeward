using System.Collections.Generic;
using UnityEngine;

public static partial class Places
{
    sealed class Cliffwork
    {
        internal readonly List<Vector3> p=new List<Vector3>();
        internal readonly List<Color32> c=new List<Color32>();
        internal readonly List<int> ix=new List<int>();
        internal int Point(Vector3 v,Color32 hue){p.Add(v);c.Add(hue);return p.Count-1;}
        internal void Face(int a,int b,int d){ix.Add(a);ix.Add(b);ix.Add(d);}
        internal void Quad(int a,int b,int d,int e){Face(a,b,d);Face(a,d,e);}
        internal void Pour(Transform t,string name,Material pigment)
        {
            if(p.Count==0)return;
            var mesh=new Mesh();
            if(p.Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(p);mesh.SetColors(c);mesh.SetTriangles(ix,0);
            BasinMesh(t,name,mesh,pigment);p.Clear();c.Clear();ix.Clear();
        }
    }
    static void Needle(Cliffwork rocks,Vector3 baseP,float h,float width,float deep,int key,bool cap=true)
    {
        int n=key%2==0?9:11;
        float yaw=key*71.14f;
        Vector3 lean=Turn(yaw+68)*width*.27f;
        float[] rad={1,.874f,.691f,.48f,.257f,.136f};
        float[] ht={-.24f,.273f,.54f,.819f,.924f,1};
        int start=rocks.p.Count;
        float[] bumps=new float[n];
        for(int j=0;j<n;j++)bumps[j]=R(.62f,1.29f);
        var tint=Tint(Pick(0x526a67,0x476760,0x3e575e,0x6e7173,0x586464,0x555f56));
        for(int l=0;l<rad.Length;l++)
        {
            for(int j=0;j<n;j++){
                float a=yaw+j*360f/n;
                float d=bumps[j]*rad[l]*R(.87f,1.16f);
                float u=ht[l]+R(-.039f,.024f);
                Vector3 ray=Turn(a+l*1.68f);
                var p=baseP+P(ray.x*width*d,u*h,ray.z*d*deep)+lean*u;
                Color col=Color.Lerp(tint,Tint(0xbec0ad),Mathf.Clamp01(u*.37f+R(-.248f,.15f)));
                if(l>=4&&cap)col=Color.Lerp(Tint(0x27503a),Tint(0xaabb54),R(.09f,.78f));
                int at=rocks.Point(p,col);
                int prev=start+l*n+(j+n-1)%n;
                if(l>0)rocks.Quad(prev-n,at-n,at,prev);
            }
        }
        int center=rocks.Point(baseP+Up*(h*1.022f)+lean,cap?Tint(0x6e843f):tint);
        for(int j=0;j<n;j++)rocks.Face(center,center-n+j,center-n+(j+1)%n);
    }
    static void Landscape(Transform t)
    {
        var peaks=new Cliffwork();var leaves=new Batch(t,"崖松");
        for(int j=0;j<58;j++)
        {
            float a=j*360f/58+R(-2,2);var v=Turn(a);
            float h=R(13,35)*(1-.51f*Ease(.72f,1,v.z));
            float r=R(87,99),w=R(7.1f,14.86f);
            var p=P(v.x*r,0,v.z*r);
            Needle(peaks,p,h,w,w*.826f,j);
            for(int i=0;i<2;i++)Needle(peaks,p+Turn(a+123+i*105)*w*.582f,h*R(.5f,.85f),w*.67f,w*.47f,j*3+i);
            if(j%2==0)
            {
                Vector3 q=p+Up*(h-.83f)+Turn(j*71.14f+68)*w*.27f;
                Tree(leaves,q,R(4.7f,7.9f),.407f,j%8==0,true);
            }
        }
        for(int j=0;j<22;j++)
        {
            float x=R(6,47);var p=P(x+4.3f,1,R(70.6f,74));
            float h=R(7,14)*(1+Ease(10,28,x)*.38f);
            Needle(peaks,p,h,R(4.3f,9.71f),R(3,5.91f),j);
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=0;j<13;j++){
                var p=P(s*R(69,75),-.1f,R(-56,56));
                if(s==1&&p.z<32&&p.z> -28)continue;
                Needle(peaks,p,R(13,27),R(4,9),R(6,11),j);
            }
        }
        peaks.Pour(t,"千峰 · 渐远",stonewash);leaves.Flush();
        // The waterfall crosses the NORTH trail. A path remains behind its
        // curtain, with enough space for walking and a hidden coffer.
        var drip=new float[35];var spray=new float[35];
        for(int side=-1;side<=1;side+=2)
        for(int i=0;i<6;i++)
        {
            var p=P(2+side*R(6.5f,9.2f),1.1f,R(54.92f,55.52f));
            Needle(peaks,p,R(13.7f,23.17f),R(2.32f,3.97f),R(1.91f,2.38f),i);
        }
        Needle(peaks,P(1,1,69.81f),19.4f,10.7f,4.53f,27);
        Needle(peaks,P(2,16.53f,58.23f),3.25f,10,6.145f,11);
        for(int i=0;i<35;i++)
        {
            drip[i]=R(.211f,.36f);
            spray[i]=R(54.12f,54.923f);
        }
        for(int j=0;j<53;j++){
            var p=Bank(R(-3,7),R(52.84f,55.83f));
            Needle(peaks,p-Up*.066f,R(.22f,.81f),R(.249f,.869f),R(.15f,.57f),j,false);
        }
        var canopy=new Batch(t,"飞瀑 · 垂枝");
        for(int k=0;k<17;k++){
            var p=P(-5.7f+k*.94f,R(18.71f,19.81f),R(54.76f,56.91f));
            Needle(peaks,p-Up*.924f,R(1.28f,2.43f),R(1.18f,2.34f),R(.9f,1.81f),k);
            if(k%2==0)Maple(canopy,p,R(2.75f,5.86f),k%6==0?1:0,k*113);
        }
        for(int j=0;j<5;j++)
        {
            float x=10.69f+j*.512f;
            float ht=R(7.82f,12.95f);
            var p=P(x,0,53+j*.49f);
            Needle(peaks,p,ht,2.16f,3.77f,j);
            Maple(canopy,p+Up*(ht-.65f),R(2.24f,4.91f),0,j*137);
        }
        canopy.Flush();
        peaks.Pour(t,"水帘后径",stonewash);
        Falls(t,drip,spray);
        var solidity=new Batch(t,"涧石");
        solidity.Block(P(2,8.08f,66.32f),P(14,18,5.2f));
        for(int s=-1;s<=1;s+=2)solidity.Block(P(2+s*6.46f,8,55.81f),P(4.2f,17,3.8f));
    }

    static void MirrorLake(Transform t)
    {
        // A single, static inverted proxy avoids a second camera in VR.
        // Cull hidden and tiny trim before batching it for the water surface.
        var glimmer=new Cliffwork();
        foreach(Transform item in t)
        {
            if(!item.name.StartsWith("灯心岛")&&!item.name.StartsWith("一拱")&&!item.name.StartsWith("七拱")&&!item.name.StartsWith("岛榭"))continue;
            foreach(var f in item.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=f.sharedMesh;
                if(!mesh)continue;
                var v=mesh.vertices;var col=mesh.colors32;var idx=mesh.triangles;
                for(int j=0;j<idx.Length;j+=3)
                {
                    int a=idx[j],b=idx[j+1],d=idx[j+2];
                    if(Vector3.Cross(v[b]-v[a],v[d]-v[a]).sqrMagnitude<.023f)continue;
                    int Entry(int n){
                        var x=t.InverseTransformPoint(f.transform.TransformPoint(v[n]));
                        x.y=-x.y-.033f;return glimmer.Point(x,col[n]);
                    }
                    glimmer.Face(Entry(a),Entry(b),Entry(d));
                }
            }
        }
        glimmer.Pour(t,"水影 · 楼阁",glint);
    }
}
