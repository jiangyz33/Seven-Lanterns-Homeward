using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Orthographic imprint of the scenery, independent of view position. A
// single DXT texture drives the trail, jetty and pools of light after dusk.
internal sealed class LakeLight
{
    const int S=1024;
    const float Scale=S/168f;
    readonly float[] shadow=new float[S*S],amp=new float[S*S],contact=new float[S*S];
    readonly float[] heights=new float[225*225];
    Vector3 at;
    float Ground(float x,float z)
    {
        int i=Mathf.Clamp(Mathf.RoundToInt(x/.75f)+112,0,224);
        int j=Mathf.Clamp(Mathf.RoundToInt(z/.75f)+112,0,224);
        return heights[j*225+i];
    }
    void Dab(float[] layer,float x,float z,float r,float amount)
    {
        if(r<.5f)return;
        int x0=Mathf.Max((int)(x-r),0),x1=Mathf.Min((int)(x+r)+1,S-1);
        int z0=Mathf.Max((int)(z-r),0),z1=Mathf.Min((int)(z+r)+1,S-1);
        float scale=1/(r*r);
        for(int j=z0;j<=z1;j++)
        for(int i=x0;i<=x1;i++){
            float gap=1-((i-x)*(i-x)+(j-z)*(j-z))*scale;
            if(gap>0)layer[j*S+i]=Mathf.Max(layer[j*S+i],amount*gap*gap);
        }
    }
    void Read(MeshFilter f)
    {
        var renderer=f.GetComponent<MeshRenderer>();
        var m=renderer?renderer.sharedMaterial:null;
        if(!m || !f.sharedMesh)return;
        bool plant=m.name=="Boughs",fire=m==Forge.glow,stone=m.name=="Ink Spires";
        if(m!=Forge.lit && !plant && !fire && !stone)return;
        if(plant && f.transform.parent.name=="崖松")return;
        if(f.name=="千峰 · 渐远")return;
        var shape=f.sharedMesh;
        var v=shape.vertices;var tris=shape.triangles;
        var col=fire?shape.colors32:null;
        for(int j=0;j<v.Length;j++)
        {
            var p=f.transform.TransformPoint(v[j])-at;
            if(Mathf.Abs(p.x)>83 || Mathf.Abs(p.z)>83)continue;
            float y=p.y-Ground(p.x,p.z);
            float x=(p.x+84)*Scale,z=(p.z+84)*Scale;
            if(fire && j<col.Length && y>.22f && y<6 && j%5==0)
                Dab(amp,x,z,Scale*(col[j].r<178?1.44f:3.75f),.95f);
            if(!plant&&!fire&&y<.52f && y>-.72f && j%4==0)
                Dab(contact,x,z,Scale*.68f,.75f);
            v[j]=new Vector3(x-Scale*.46f*y,z-Scale*.83f*y,y);
        }
        if(fire)return;
        for(int j=0;j<tris.Length;j+=3)
        {
            var p=v[tris[j]];var q=v[tris[j+1]];var r=v[tris[j+2]];
            if(Mathf.Max(p.z,Mathf.Max(q.z,r.z))<.31f)continue;
            var mn=Vector3.Min(p,Vector3.Min(q,r));
            var mx=Vector3.Max(p,Vector3.Max(q,r));
            if(mx.x-mn.x>199||mx.y-mn.y>199)continue;
            int lo=Math.Max(0,(int)mn.x),hi=Math.Min(S-1,(int)mx.x+1);
            int a=Math.Max(0,(int)mn.y),b=Math.Min(S-1,(int)mx.y+1);
            float ax=q.x-p.x,ay=q.y-p.y,bx=r.x-p.x,by=r.y-p.y;
            float det=ax*by-ay*bx;
            if(Mathf.Abs(det)<.04f)continue;
            float darkness=plant?.74f:stone?.61f:1;
            for(int y=a;y<=b;y++)for(int x=lo;x<=hi;x++)
            {
                float u=((x-p.x)*by-(y-p.y)*bx)/det;
                float w=((y-p.y)*ax-(x-p.x)*ay)/det;
                if(u>=0&&w>=0&&u+w<=1)shadow[y*S+x]=Mathf.Max(darkness,shadow[y*S+x]);
            }
        }
    }
    static float[] Feather(float[] a,int steps)
    {
        var temp=new float[a.Length];
        for(int pass=0;pass<steps;pass++)
        {
            for(int j=S;j<a.Length-S;j++)temp[j]=a[j]*.5f+(a[j-1]+a[j+1])*.25f;
            for(int j=S;j<a.Length-S;j++)a[j]=temp[j]*.5f+(temp[j-S]+temp[j+S])*.25f;
        }
        return a;
    }
    internal static void Record(Ramble r,bool preview)
    {
        var atlas=new LakeLight{at=r.land.transform.position};
        var list=r.land.GetComponentsInChildren<MeshFilter>(true);
        var land=list.Single(f=>f.name=="信步 · 岸径");
        var v=land.sharedMesh.vertices;
        for(int i=0;i<v.Length;i++)atlas.heights[i]=v[i].y;
        foreach(var f in list)atlas.Read(f);
        var image=new Texture2D(S,S,TextureFormat.RGBA32,true,true){name="Lake light",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=3};
        Feather(atlas.shadow,2);Feather(atlas.contact,4);
        var pixels=new Color32[S*S];
        for(int j=0;j<pixels.Length;j++)pixels[j]=new Color(atlas.shadow[j],atlas.contact[j],atlas.amp[j],1);
        image.SetPixels32(pixels);image.Apply(true,false);
        EditorUtility.CompressTexture(image,TextureFormat.DXT1,TextureCompressionQuality.Normal);
        image.Apply(false,true);
        if(!preview)AssetDatabase.CreateAsset(image,DawnWeaveImport.Art+"LakeSun.asset");
        foreach(var mat in r.pigments.Where(m=>m.HasProperty("_LakeLight")))
        {
            mat.SetTexture("_LakeLight",image);
            if(!preview)EditorUtility.SetDirty(mat);
        }
    }
}
