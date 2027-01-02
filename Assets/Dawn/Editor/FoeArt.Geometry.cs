using System.Collections.Generic;
using UnityEngine;

// Geometry for the grove's jointed wooden puppets. Each moving part is a single
// faceted mesh, with a second draw only where it needs unlit inlaid metal/glass.
public static partial class FoeArt
{
    const int Jade = 0x187375, Pine = 0x10454a, Moss = 0x76994C, Ink = 0x132833,
              Patina = 0x42a798, Gold = 0xeeb454, Bronze = 0x9e5126, Bone = 0xffecc4,
              Red = 0xab3429, Oak = 0x5d3e2c, Bark = 0x34212b;
    // A separate high bit denotes self-lit facets. The low 24 bits are sRGB.
    const int Light = 0x1ffed88, Ember = 0x1ff6237, Spirit = 0x180ffe8,
              Warning = 0x1ff4927, White = 0x1fffacd;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Transform Pivot(Transform p, string title, Vector3 at)
    {
        var t = new GameObject(title).transform;
        t.SetParent(p, false); t.localPosition = at; return t;
    }

    sealed partial class Carving
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> baseTris = new List<int>();
        readonly List<int> lightTris = new List<int>();

        public void Tri(int c, Vector3 a, Vector3 b, Vector3 d)
        {
            var face = c > 0xffffff ? lightTris : baseTris;
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(d);
            var color = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
            colors.Add(color); colors.Add(color); colors.Add(color);
            face.Add(n); face.Add(n+1); face.Add(n+2);
        }

        public void Quad(int c, Vector3 a, Vector3 b, Vector3 d, Vector3 e)
        {
            Tri(c,a,b,d); Tri(c,a,d,e);
        }

        // Concentric rings around a common axis. Counterclockwise as viewed
        // from +Y when axis is vertical. Y components of the supplied profile
        // are relative to the pivot. Rotation is about the local center.
        public void Lathe(int c, Vector3 at, int count, Vector3 rot, params Vector3[] profile)
        {
            Quaternion q = rot == Vector3.zero ? Quaternion.identity : Quaternion.Euler(rot);
            var previous = new Vector3[count];
            var ring = new Vector3[count];
            for (int j = 0; j < profile.Length; j++)
            {
                Vector3 f = profile[j];
                for (int i = 0; i < count; i++)
                {
                    float a = i * 2f * Mathf.PI / count;
                    ring[i] = at + q * V(Mathf.Sin(a)*f.x, f.y, Mathf.Cos(a)*f.z);
                }
                if (j > 0)
                {
                    for (int i = 0; i < count; i++)
                    {
                        int k = (i+1)%count;
                        float low=0,high=1;
                        if(loom>=0)
                        {
                            int end=profile.Length-1;
                            float from=profile[0].x==0?profile[1].y:profile[0].y;
                            float to=profile[end].x==0?profile[end-1].y:profile[end].y;
                            low=Mathf.InverseLerp(from,to,profile[j-1].y);
                            high=Mathf.InverseLerp(from,to,f.y);
                        }
                        if (profile[j-1].x > 0f)
                        {
                            Tri(c,previous[i],previous[k],ring[k]);
                            if(loom>=0 && f.x>0)Silk(loom,count,i,low,high,false);
                        }
                        if (f.x > 0f)
                        {
                            Tri(c,previous[i],ring[k],ring[i]);
                            if(loom>=0 && profile[j-1].x>0)Silk(loom,count,i,low,high,true);
                        }
                    }
                }
                var swap = ring; ring = previous; previous = swap;
            }
        }

        public void Gem(int c, Vector3 center, float x, float y, float z,
                        Vector3 rot = default, int count = 7)
        {
            Lathe(c,center,count,rot,V(0,-y,0),V(x*.79f,-y*.48f,z*.79f),
                V(x,.04f*y,z),V(x*.75f,y*.56f,z*.75f),V(0,y,0));
        }

        public void Point(int c, Vector3 center, float x, float y, float z, Vector3 rot = default)
        {
            Lathe(c,center,4,rot,V(0,-y,0),V(x,0,z),V(0,y,0));
        }

        public void Bar(int c, Vector3 start, Vector3 end, float r, float s = -1, int count = 7)
        {
            if (s < 0) s = r;
            Vector3 axis = end-start;
            if (axis.sqrMagnitude < .000001f) return;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, axis.normalized);
            Vector3 px = q*Vector3.right, pz = q*Vector3.forward;
            Vector3 last = pz;
            for (int i = 1; i <= count; i++)
            {
                float a = i*2f*Mathf.PI/count;
                Vector3 dir = px*Mathf.Sin(a) + pz*Mathf.Cos(a);
                Vector3 v0=start+last*r, v1=start+dir*r, v2=end+dir*s, v3=end+last*s;
                Tri(c,start,v1,v0); Tri(c,v0,v1,v2);
                if(loom>=0)Silk(loom,count,i-1,0,1,false);
                if (s > 0f)
                {
                    Tri(c,v0,v2,v3);
                    if(loom>=0)Silk(loom,count,i-1,0,1,true);
                    Tri(c,end,v3,v2);
                }
                last = dir;
            }
        }
        public void Twig(int c, float radius, params Vector3[] pts)
        {
            for (int i = 1; i < pts.Length; i++)
                Bar(c,pts[i-1],pts[i],radius*(pts.Length-i+1)/pts.Length,
                    i+1==pts.Length ? 0 : radius*(pts.Length-i)/pts.Length, 6);
        }

        public void Rim(int c, Vector3 at, float radius, float width, int count = 20)
        {
            var p = at + V(radius,0,0);
            for (int i=1;i<=count;i++)
            {
                float a=i*2f*Mathf.PI/count;
                var n = at + V(Mathf.Cos(a)*radius, Mathf.Sin(a)*radius, 0);
                Bar(c,p,n,width,width,5); p=n;
            }
        }

        public Mesh Bake(string name,bool separate)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices);mesh.SetColors(colors);
            if(separate)
            {
                mesh.subMeshCount=2;mesh.SetTriangles(baseTris,0);mesh.SetTriangles(lightTris,1);
            }
            else
            {
                var both=new List<int>(baseTris);both.AddRange(lightTris);mesh.SetTriangles(both,0);
            }
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return Forge.Save(mesh);
        }
        public Renderer Hang(Transform t)
        {
            var mesh = new Mesh { name = "Foe_" + t.name };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            SavePattern(mesh);
            bool lit = baseTris.Count > 0;
            bool emissive = lightTris.Count > 0;
            mesh.subMeshCount = lit && emissive ? 2 : 1;
            if (lit) mesh.SetTriangles(baseTris, 0);
            if (emissive) mesh.SetTriangles(lightTris, lit ? 1 : 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = Forge.Save(mesh);
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterials = lit && emissive ? new[] {Forge.lit, Forge.glow}
                                : new[] {lit ? Forge.lit : Forge.glow};
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }
    }
}
