using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class Places
{
    // Local space of the delta. The four contours form a through route and
    // three spurs. The west and east footbridges cut across to the bell isle.
    internal static readonly Vector3[] Shoreline={
        P(0,5,-49),P(-16,5,-48),P(-31,3,-42),P(-46,1.35f,-33),
        P(-55,1.4f,-18),P(-53,2,1),P(-56,4,17),P(-48,7,31),
        P(-35,8,44),P(-18,6,51),P(-4,3,49),P(12,1.4f,44),
        P(28,1.65f,41),P(40,2,32),P(49,3,14),P(54,7,0),
        P(54,11,-18),P(43,12,-32),P(32,9,-46),P(16,5,-49),P(0,5,-49)
    };
    internal static readonly Vector3[] Strand={P(-16,5,-48),P(-22,3,-37),P(-17,1.04f,-31),P(-5,.91f,-30),P(6,.79f,-29),P(17,1,-32),P(23,1.9f,-37),P(16,5,-49)};
    internal static readonly Vector3[] Summit={P(54,11,-18),P(65,14,-16),P(71,17.7f,-8),P(70,21.88f,6),P(63,23,14)};
    internal static readonly Vector3[] Gorge={P(-18,6,51),P(-14,5,60),P(-6,4,61),P(5,3,60.73f),P(13,2.45f,60.25f),P(16,2,55),P(28,1.65f,41)};
    internal static readonly Vector3[] WesternLanding={P(-53,2,1),P(-43,2,2),P(-39,2,2)};
    internal static readonly Vector3[] EasternLanding={P(49,3,14),P(40,2.6f,13),P(36,2.2f,13)};
    internal static readonly Vector3[] Isle={P(-21,2,2),P(-16,2.8f,5.68f),P(-13,3,6),P(-5,3,6),P(1,2.1f,9)};
    internal static readonly Vector3[][] Tracks={Shoreline,Strand,Summit,Gorge,WesternLanding,EasternLanding,Isle};
    // Each clearing blends into the contour, without changing the level
    // of any main-story arena or adding a physics ray per runtime frame.
    internal static readonly Vector3[] Clearings={
        P(-46,1.35f,-33),P(-48,7,31),P(40,2,32),P(43,12,-32)
    };
    internal static readonly Vector3[] Caches={P(-31,0,-30),P(-64,0,3),P(-32,0,53),P(2,0,60),P(38,0,20),P(64,0,14),P(-10,0,12)};
    internal static readonly Vector3[] Vistas={P(2.17f,5,-45.956f),P(-48,7,24),P(-6,4,61),P(61,23,10.9f),P(-13.28f,3,10.39f)};
    static readonly Vector3[] mounds={
        P(-32,3,-30),P(-64,3,3),P(-32,9,53),P(2,3,60),P(38,2,20),P(63,23,14),P(-10,3,12)
    };
    static Material moss,stonewash,ripple,glint,meadow,cataract;
    static readonly Vector3 deltaBase=P(1800,0,0);
    static float Ease(float a,float b,float x){float v=Mathf.Clamp01((x-a)/(b-a));return v*v*(3-2*v);}
    static float Distance(float x,float z,Vector3 p){float a=x-p.x,b=z-p.z;return Mathf.Sqrt(a*a+b*b);}
    static float Trail(float x,float z,out float nearest)
    {
        nearest=0;float best=99999;
        foreach(var trail in Tracks)
        for(int i=1;i<trail.Length;i++)
        {
            var a=trail[i-1];var d=trail[i]-a;
            float f=Mathf.Clamp01(((x-a.x)*d.x+(z-a.z)*d.z)/(d.x*d.x+d.z*d.z));
            float dx=x-a.x-d.x*f,dz=z-a.z-d.z*f;
            float gap=dx*dx+dz*dz;
            if(gap<best){best=gap;nearest=a.y+d.y*f;}
        }
        return Mathf.Sqrt(best);
    }
    static float Wave(float x,float z,float k=1)
        =>Mathf.PerlinNoise(x*.058f*k+135f,z*.058f*k+179f)-.5f;
    static float Basin(float x,float z,out float gap)
    {
        gap=Trail(x,z,out float path);
        float low=Wave(x,z),high=Wave(x,z,3.2f);
        float r=Mathf.Sqrt(x*x*.7569f+z*z)+low*5f+high*1.32f;
        float h=Mathf.Lerp(-3.25f,2.85f+low*5.5f+high*.84f,Ease(29,47,r));
        h+=Ease(48,76,r)*(3.97f+low*8.72f+high*1.73f);
        h+=Ease(12,54,x)*Ease(30,-22,z)*(7.3f+low*3.1f);
        h+=Ease(52,68,x)*Ease(36,13,z)*Ease(-33,-14,z)*11.4f;
        h+=Ease(0,-43,x)*Ease(-4,27,z)*4.35f;
        float rr=Distance(x,z,P(-10,0,6));
        h=Mathf.Lerp(h,3+low*2.03f,Ease(18+low*4,8,rr));
        // The path remains walkable with jumping disabled.
        h=Mathf.Lerp(h,path,Ease(13.2f,2.18f,gap));
        foreach(var point in Clearings)h=Mathf.Lerp(h,point.y,Ease(14.1f,7.32f,Distance(x,z,point)));
        for(int i=0;i<mounds.Length;i++)
        {
            float rad=i==5?5.92f:2.05f;
            h=Mathf.Lerp(h,mounds[i].y,Ease(rad+6.15f,rad,Distance(x,z,mounds[i])));
        }
        h=Mathf.Lerp(h,5,Ease(1,0,Mathf.Max((Mathf.Abs(x)-16)/5.1f,(Mathf.Abs(z+52)-7)/4.76f)));
        h=Mathf.Lerp(h,3,Ease(11,7.2f,rr));
        // Dock the bridge ends into the sloping shore, no lip at either end.
        foreach(var foot in bridgeEnds)h=Mathf.Lerp(h,foot.y,Ease(4.47f,1.79f,Distance(x,z,foot)));
        // Break up the high-water line without moving the traversable path.
        if(z< -19 && z> -30 && Mathf.Abs(x)<17)
            h+=Ease(.56f,.04f,Mathf.Abs(h))*Wave(x,z,4.52f)*.53f;
        return h;
    }
    internal static readonly Vector3[] bridgeEnds={P(-39,2,2),P(-21,2,2),P(1,2.1f,9),P(36,2.2f,13)};
    internal static float Floor(float x,float z)=>Basin(x,z,out _);
    static Vector3 Bank(float x,float z)=>P(x,Floor(x,z),z);
    static Vector3 Bank(Vector3 p)=>Bank(p.x,p.z);
    static void Tones(bool lab)
    {
        var map=DawnSurfaces.Need<Texture2D>("Assets/Dawn/Atelier/Painting/CloudSea.png");
        Material Paint(string key,float phase,bool water=false)
        {
            var sh=Shader.Find(water?"Dawn/Still lake":phase==1?"Dawn/White silk":"Dawn/Cloudwater");
            if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("CLOUDSEA shader "+key);
            var m=new Material(sh){name=key};
            if(!water){if(phase!=1)m.SetFloat("_Stage",phase);m.SetTexture("_Pigment",Forge.lit.GetTexture("_Pigment"));}
            m.SetTexture("_Relief",Forge.lit.GetTexture("_Relief"));
            m.SetTexture("_CloudSea",map);
            if(!lab)Forge.Asset(m,key);
            return m;
        }
        moss=Paint("Cloud Banks",0);
        cataract=Paint("Pearl Falls",1);
        stonewash=Paint("Ink Spires",2);
        glint=Paint("Lake silhouettes",3);
        meadow=Paint("Drift grass",4);
        ripple=Paint("Lotus Pool",5,true);
    }
    static Transform BasinMesh(Transform group,string title,Mesh shape,Material m,bool ground=false)
    {
        var tr=Root(group,title);
        shape.name=title;
        if(shape.normals.Length==0)shape.RecalculateNormals();
        Forge.Save(shape);
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh=shape;
        var mr=tr.gameObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial=m;mr.lightProbeUsage=LightProbeUsage.Off;mr.shadowCastingMode=ShadowCastingMode.Off;
        mr.receiveShadows=false;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
        if(ground)tr.gameObject.AddComponent<MeshCollider>().sharedMesh=shape;
        return tr;
    }
    static void Relief(Transform root)
    {
        const int span=225;
        const float step=.75f;
        Vector3[] grid=new Vector3[span*span],water=new Vector3[span*span];
        var uv=new Vector2[grid.Length];
        var shades=new Color32[grid.Length];var waves=new Color32[grid.Length];
        var tiles=new List<int>();var lake=new List<int>();
        for(int j=0;j<span;j++)for(int k=0;k<span;k++)
        {
            int i=j*span+k;
            float x=(k-span/2)*step,z=(j-span/2)*step;
            float y=Basin(x,z,out var gap);
            float noise=Wave(x,z,3.04f);
            float brush=Wave(x,z,.86f);
            float path=Ease(1.65f,.83f,gap+noise*.9f);
            float beach=Ease(1.61f,.45f,y+noise);
            var c=Color.Lerp(Tint(0x2a6245),Tint(0xbccd55),Mathf.Clamp01(.48f+brush*1.54f+noise*.74f));
            c=Color.Lerp(c,Tint(0x617774),Ease(21,7,gap)*.076f);
            c=Color.Lerp(c,Tint(0xc3a16c),path);
            c=Color.Lerp(c,Tint(0xeed29a),beach);
            float ao=.961f+noise*.17f;
            foreach(var p in Clearings)ao-=.082f*Ease(9,6,Distance(x,z,p));
            c.a=ao;
            grid[i]=P(x,y,z);shades[i]=c;uv[i]=new Vector2(Mathf.Max(path,beach),Ease(7,15,gap));
            water[i]=P(x,0,z);
            float shallows=Ease(6.2f,2.7f,Distance(x,z,P(3,0,-22)));
            waves[i]=new Color(Ease(-.99f,.16f,y),Ease(-3.5f,.43f,y)+.2f*brush,shallows,1);
            if(k==0||j==0)continue;
            int a=i-span-1,b=i-1,d=i-span;
            float lo=Mathf.Min(Mathf.Min(y,grid[b].y),Mathf.Min(grid[a].y,grid[d].y));
            float hi=Mathf.Max(Mathf.Max(y,grid[b].y),Mathf.Max(grid[a].y,grid[d].y));
            void Fill(List<int> t){t.Add(a);t.Add(b);t.Add(i);t.Add(i);t.Add(d);t.Add(a);}
            if(hi>-.16f)Fill(tiles);
            if(lo<.07f)Fill(lake);
        }
        var land=new Mesh{vertices=grid,colors32=shades,uv=uv};land.SetTriangles(tiles,0);land.RecalculateNormals();
        var n=land.normals;
        for(int k=0;k<n.Length;k++)
        {
            var c=Color32.Lerp(shades[k],Tint(0x4a655d),Ease(.81f,.54f,n[k].y));
            c.a=shades[k].a;
            shades[k]=c;
        }
        land.colors32=shades;
        BasinMesh(root,"信步 · 岸径",land,moss,true);
        // Compress lake vertices to just the basin, preserving smooth shoals.
        var remap=new int[grid.Length];var pts=new List<Vector3>();var tint=new List<Color32>();
        for(int j=0;j<lake.Count;j++){
            int x=lake[j];
            if(remap[x]==0){pts.Add(water[x]);tint.Add(waves[x]);remap[x]=pts.Count;}
            lake[j]=remap[x]-1;
        }
        var plane=new Mesh();plane.SetVertices(pts);plane.SetColors(tint);plane.SetTriangles(lake,0);
        BasinMesh(root,"镜水 · 澄波",plane,ripple);
        // A submerged safety floor; the local ferry returns swimmers to the
        // last dry shore, without a world respawn or a main quest death.
        var stop=new Batch(root,"隐堤");
        stop.Block(P(0,-1.39f,0),P(170,.42f,170));
        for(int s=-1;s<=1;s+=2){
            stop.Block(P(s*80,12,0),P(.68f,58,163));
            stop.Block(P(0,12,s*78),P(163,58,.68f));
        }
    }
}
