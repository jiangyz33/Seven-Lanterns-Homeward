using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Static illumination of the paths. Project only the fixed scenery. Doors,
// actors, changing bridge states and other puzzle objects do not leave
// permanent shadows. The three night decks share the same railing footprint.
internal static class DawnSunprint
{
    const int W=512,H=1024;
    const float Texels=8;
    const string Path=DawnWeaveImport.Art+"Courts.asset";

    sealed class Page
    {
        readonly float west,south;
        readonly float[] contact=new float[W*H], shade=new float[W*H],
            diffuse=new float[W*H], light=new float[W*H];
        readonly List<Vector3> wicks=new List<Vector3>();
        readonly float sx,sz;
        public Page(int n)
        {
            west=180*Math.Max(n-1,0)-32;
            south=n==1?30:-12;
            sx=n==5?.15f:.72f;
            sz=n==5?.19f:.48f;
            if(n==0){Lamp(new Vector3(0,.53f,6.17f),4.7f);Lamp(new Vector3(11.8f,1.1f,7.31f),4.6f);}
            if(n==8)for(int j=0;j<16;j++){
                float a=j*Mathf.PI/8;
                Lamp(new Vector3(1260+10.6f*Mathf.Cos(a),1,20+10.6f*Mathf.Sin(a)),3.7f);
            }
        }
        void Lamp(Vector3 p,float r)
        {
            float x=(p.x-west)*Texels, z=(p.z-south)*Texels, size=r*Texels;
            float intensity=Mathf.Lerp(.97f,.51f,Mathf.InverseLerp(1.2f,5.5f,p.y));
            if(p.y<-.28f||p.y>8)return;
            float scale=1/(size*size);
            for(int j=Math.Max(0,(int)(z-size));j<=Math.Min(H-1,(int)(z+size));j++)
            for(int i=Math.Max(0,(int)(x-size));i<=Math.Min(W-1,(int)(x+size));i++)
            {
                float d=Math.Max(0,1-((i-x)*(i-x)+(j-z)*(j-z))*scale);
                light[j*W+i]=Math.Min(1,light[j*W+i]+d*d*d*intensity);
            }
        }
        Vector3 Plan(Vector3 p) => new Vector3((p.x-west)*Texels,p.y,(p.z-south)*Texels);
        Vector3 Project(Vector3 p) => new Vector3(p.x+p.y*sx*Texels,p.y,p.z+p.y*sz*Texels);
        // Rasterize height intervals, including faces seen only from below.
        // Contact stays close to the base. Sun shadows travel along the
        // authored key direction. No per-eye shadow map is required.
        void Mark(Vector3 a,Vector3 b,Vector3 c,bool sun)
        {
            int x0=Math.Max(0,(int)Math.Min(a.x,Math.Min(b.x,c.x)));
            int x1=Math.Min(W-1,(int)Math.Max(a.x,Math.Max(b.x,c.x)));
            int z0=Math.Max(0,(int)Math.Min(a.z,Math.Min(b.z,c.z)));
            int z1=Math.Min(H-1,(int)Math.Max(a.z,Math.Max(b.z,c.z)));
            if(x1<x0 || z1<z0)return;
            float px=b.x-a.x,py=b.z-a.z,qx=c.x-a.x,qy=c.z-a.z;
            float det=px*qy-qx*py;
            if(Math.Abs(det)<.00001f)return;
            float inv=1/det;
            for(int z=z0;z<=z1;z++)
            for(int x=x0;x<=x1;x++)
            {
                float dx=x+.5f-a.x,dz=z+.5f-a.z;
                float u=(dx*qy-dz*qx)*inv,v=(dz*px-dx*py)*inv;
                if(u<0||v<0||u+v>1)continue;
                float y=a.y+u*(b.y-a.y)+v*(c.y-a.y);
                if(y<.066f||y>18)continue;
                int i=z*W+x;
                if(sun){
                    shade[i]=Math.Max(shade[i],Math.Min(1,Math.Min((18-y)*.08f+.23f,y*5)));
                }else{
                    if(y<2.2f)contact[i]=Math.Max(contact[i],Math.Min(1,(2.2f-y)*.76f+.18f));
                    if(y>1.52f)diffuse[i]=Math.Max(diffuse[i],Math.Min(1,(19-y)*.07f+.14f));
                }
            }
        }
        public void Read(MeshFilter f,bool lamps)
        {
            var m=f.sharedMesh;
            if(!m)return;
            var v=m.vertices;
            var transform=f.transform.localToWorldMatrix;
            if(lamps)
            {
                var colour=m.colors32;
                for(int i=0;i<colour.Length;i++)
                {
                    if(colour[i].a!=253 || colour[i].r<220)continue;
                    var at=transform.MultiplyPoint3x4(v[i]);
                    bool near=false;
                    foreach(var p in wicks)if((p-at).sqrMagnitude<2.6f){near=true;break;}
                    if(!near){wicks.Add(at);Lamp(at,Mathf.Lerp(3.36f,6.3f,Mathf.Clamp01(at.y/6)));}
                }
                return;
            }
            var t=m.triangles;
            for(int i=0;i<v.Length;i++)v[i]=Plan(transform.MultiplyPoint3x4(v[i]));
            for(int i=0;i<t.Length;i+=3)
            {
                var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];
                if(a.y<.066f&&b.y<.066f&&c.y<.066f)continue;
                if(a.y>18&&b.y>18&&c.y>18)continue;
                Mark(a,b,c,false);
                Mark(Project(a),Project(b),Project(c),true);
            }
        }
        static void Blur(float[] data,int radius)
        {
            float[] tmp=new float[data.Length];
            float div=1f/(1+radius*2);
            for(int row=0;row<data.Length;row+=W)
            {
                float sum=0;
                for(int x=0;x<radius;x++)sum+=data[row+x];
                for(int x=0;x<W;x++)
                {
                    if(x>=radius+1)sum-=data[row+x-radius-1];
                    if(x+radius<W)sum+=data[row+x+radius];
                    tmp[row+x]=sum*div;
                }
            }
            for(int x=0;x<W;x++)
            {
                float sum=0;
                for(int z=0;z<radius;z++)sum+=tmp[z*W+x];
                for(int z=0;z<H;z++)
                {
                    if(z>=radius+1)sum-=tmp[(z-radius-1)*W+x];
                    if(z+radius<H)sum+=tmp[(z+radius)*W+x];
                    data[z*W+x]=sum*div;
                }
            }
        }
        static byte Byte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v*255),0,255);
        public void Write(Texture2DArray book,int index)
        {
            var edge=(float[])contact.Clone();
            Blur(contact,1);Blur(contact,2);
            Blur(shade,1);Blur(shade,1);
            Blur(diffuse,5);Blur(diffuse,6);
            var pixels=new Color32[W*H];
            for(int i=0;i<edge.Length;i++)
                pixels[i]=new Color32(Byte(shade[i]),Byte(contact[i]*1.64f+edge[i]*.31f),
                    Byte(light[i]),Byte(diffuse[i]));
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,true,true);
            try
            {
                tex.SetPixels32(pixels);
                tex.Apply(true,false);
                EditorUtility.CompressTexture(tex,TextureFormat.DXT5,TextureCompressionQuality.Normal);
                for(int i=0;i<book.mipmapCount;i++)book.SetPixelData(tex.GetPixelData<byte>(i),i,index);
            }
            finally{Object.DestroyImmediate(tex);}
        }
    }
    public static void Make(Quest q)
    {
        var zones=new[]{q.camp,q.grove}.Concat(q.v.roots).Concat(new[]{q.watch.view.shores[0].transform}).ToArray();
        var dynamic=new HashSet<GameObject>(q.parts.Concat(q.v.parts).Where(o=>o));
        var book=new Texture2DArray(W,H,zones.Length,TextureFormat.DXT5,true,true){
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2
        };
        int count=0;
        for(int n=0;n<zones.Length;n++)
        {
            var page=new Page(n);
            var root=zones[n];
            foreach(Transform t in root)
            {
                if(!t.gameObject.activeSelf||dynamic.Contains(t.gameObject))continue;
                foreach(Transform obj in t)
                {
                    var f=obj.GetComponent<MeshFilter>();
                    if(!f||!f.sharedMesh || f.sharedMesh.vertexCount<96)continue;
                    var r=obj.GetComponent<MeshRenderer>();
                    if(!r || !(r.sharedMaterial==Forge.glow || r.sharedMaterial==Forge.lit))continue;
                    page.Read(f,r.sharedMaterial==Forge.glow);
                    count++;
                }
            }
            page.Write(book,n);
        }
        book.Apply(false,true);
        AssetDatabase.CreateAsset(book,Path);
        Forge.lit.SetTexture("_Courts",book);
        Forge.glow.SetTexture("_Courts",book);
        EditorUtility.SetDirty(Forge.glow);
        EditorUtility.SetDirty(Forge.lit);
        Debug.Log("WEAVE LANTERNS "+zones.Length+" static light fields from "+count+" batches");
    }
}
