using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object=UnityEngine.Object;

internal static partial class DawnAtelier
{
    const string Generated=Art+"Made/";
    const string Group="陈设 · 四时";
    const string Screen="chinese_screen_panels", Stool="chinese_stool", Table="chinese_tea_table",
        Fern="fern_02", Vase="ceramic_vase_02", Whale="bronze_whale_statue", Chandelier="chinese_chandelier";
    const string Cliff="rock_face_01",Canyon="rock_face_02",Basin="stone_fire_pit",Ray="bronze_ray_statue",
        Katana="antique_katana_01",Conch="lambis_shell";
    static readonly Dictionary<string,Material> inks=new Dictionary<string,Material>();
    static readonly Dictionary<string,Artifact> collection=new Dictionary<string,Artifact>();
    static Vector3 P(float x=0,float y=0,float z=0)=>new Vector3(x,y,z);
    static Vector3 Up=>Vector3.up;
    static Vector3 Axis(float yaw)=>Quaternion.Euler(0,yaw,0)*Vector3.right;
    static Color32 Dye(int col,float alpha=1)=>new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,(byte)Mathf.RoundToInt(255*Mathf.Clamp01(alpha)));
    static Texture2D Look(string file)=>DawnSurfaces.Need<Texture2D>(Art+file);
    static Transform Child(Transform t,string name)
    {
        var r=new GameObject(name).transform;
        r.SetParent(t,false);
        return r;
    }
    static void Renderer(GameObject go,Material material)
    {
        var mr=go.AddComponent<MeshRenderer>();
        mr.sharedMaterial=material;
        mr.shadowCastingMode=ShadowCastingMode.Off;
        mr.receiveShadows=false;
        mr.lightProbeUsage=LightProbeUsage.Off;
        mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }

    static Material Lacquer(string key,string style,float gain=1)
    {
        if(inks.TryGetValue(key,out var found))return found;
        string file=Generated+key+".mat";
        var shader=Shader.Find(style=="moon"?"Dawn/Lune":"Dawn/Inlaid silk");
        if(!shader)throw new InvalidOperationException("Missing Brocade");
        var m=AssetDatabase.LoadAssetAtPath<Material>(file);
        bool fresh=!m;
        if(fresh)m=new Material(shader){name=key};
        else m.shader=shader;
        if(style=="moon")
        {
            m.renderQueue=key=="WinterMoon"?2518:2504;
            m.SetTexture("_MainTex",Look("Painting/Silver.png"));
            m.SetTexture("_HighAir",DawnSurfaces.Need<Texture2D>(HighAir));
        }
        else if(style=="object")
        {
            string stem="Objects/"+key+"/"+key;
            m.SetTexture("_MainTex",Look(stem+"_diff_1k.jpg"));
            m.SetTexture("_Normal",Look(stem+"_nor_gl_1k.jpg"));
            m.SetTexture("_ARM",Look(stem+"_arm_1k.jpg"));
            if(key==Fern)m.SetTexture("_Mask",Look(stem+"_alpha_1k.jpg"));
            m.SetFloat("_Style",key==Chandelier?4:key==Fern?5:0);
            if(key==Screen||key==Table||key==Stool)gain=1.43f;
            if(key==Whale||key==Ray)gain=1.32f;
            if(key==Katana)gain=1.039f;
            if(key==Cliff||key==Canyon)gain=1.166f;
            if(key==Basin)gain=1.32f;
            if(key==Fern)gain=1.14f;
        }
        else
        {
            m.SetTexture("_MainTex",Look("Painting/"+key+".png"));
            m.SetFloat("_Style",style=="bough"?2:style=="cloth"?1:style=="light"?6:3);
        }
        if(style!="moon")m.SetFloat("_Boost",gain);
        if(fresh)AssetDatabase.CreateAsset(m,file);
        else EditorUtility.SetDirty(m);
        inks.Add(key,m);return m;
    }

    // The FBX files are source art only. Flatten each grouped exhibit with
    // its imported world transform (including unit conversion) at edit time.
    // Only a single mesh and material for each prop family survive per zone.
    sealed class Artifact
    {
        public MeshFilter[] parts;
        public Bounds bounds;
        public Artifact(string id)
        {
            var obj=DawnSurfaces.Need<GameObject>(Art+"Objects/"+id+"/"+id+"_1k.fbx");
            parts=obj.GetComponentsInChildren<MeshFilter>(true);
            bounds=BoundsOf(parts);
        }
        public static Bounds BoundsOf(IEnumerable<MeshFilter> parts)
        {
            var b=new Bounds();bool start=true;
            foreach(var part in parts)
            {
                var t=part.transform.localToWorldMatrix;
                foreach(var pt in part.sharedMesh.vertices)
                {
                    var p=t.MultiplyPoint3x4(pt);
                    if(start)b=new Bounds(p,Vector3.zero);
                    else b.Encapsulate(p);
                    start=false;
                }
            }
            return b;
        }
    }

    sealed class Panel
    {
        public readonly List<Vector3> pts=new List<Vector3>();
        public readonly List<Color32> shades=new List<Color32>();
        public readonly List<Vector2> tex=new List<Vector2>();
        public readonly List<int> tri=new List<int>();
        public void Corner(Vector3 p,float u,float v,int tint,float wave=0)
        {
            pts.Add(p);tex.Add(new Vector2(u,v));shades.Add(Dye(tint,wave));
        }
        public void Patch(int a,int b,int c,int d)
        {
            tri.Add(a);tri.Add(b);tri.Add(c);tri.Add(a);tri.Add(c);tri.Add(d);
        }
        public void Quad(Vector3 lt,Vector3 rt,Vector3 rb,Vector3 lb, Vector4 uv,int shade=0xffffff)
        {
            int start=pts.Count;
            Corner(lt,uv.x,uv.w,shade);Corner(rt,uv.z,uv.w,shade);
            Corner(rb,uv.z,uv.y,shade);Corner(lb,uv.x,uv.y,shade);
            Patch(start,start+1,start+2,start+3);
        }
        public Mesh Mesh()
        {
            Mesh m=new Mesh();
            if(pts.Count>65000)m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(pts);m.SetColors(shades);m.SetUVs(0,tex);
            m.SetTriangles(tri,0);m.RecalculateNormals();
            m.RecalculateTangents();m.RecalculateBounds();
            var bb=m.bounds;bb.Expand(.35f);m.bounds=bb;
            return m;
        }
    }
    sealed class Room
    {
        readonly Transform root;
        readonly string name;
        readonly Dictionary<string,Panel> panels=new Dictionary<string,Panel>();
        readonly Dictionary<string,List<CombineInstance>> exhibits=new Dictionary<string,List<CombineInstance>>();
        public Room(Transform parent,string id)
        {
            name=id;
            var last=parent.Find(Group);
            if(last)Object.DestroyImmediate(last.gameObject);
            root=Child(parent,Group);
        }
        public Panel Paint(string key,string mode,float boost=1)
        {
            if(!panels.TryGetValue(key,out var p))
            {
                p=new Panel();panels.Add(key,p);
                Lacquer(key,mode,boost);
            }
            return p;
        }
        public void Sail(Vector3 hull,float size,bool reversed)
        {
            // Follow the six actual battens. Keep the top and bottom edges
            // stitched to the mast, with no moving transparent overdraw.
            var d=Paint("Plumage","trim",1.086f);
            var begin=d.pts.Count;
            for(int j=0;j<=6;j++)
            for(int i=0;i<=8;i++)
            {
                float u=i/8f,v=j/6f;
                var a=P(-.42f+u*(1.697f-.176f*j),.963f+j*.299f,
                    -.149f-.317f*Mathf.Sin(j*.524f)-.024f*Mathf.Sin(u*3.1416f));
                d.Corner(hull+a*size,.507f+.486f*(reversed?1-u:u),.008f+.485f*v,0xffedd4);
                int cur=begin+j*9+i;
                if(i!=0 && j!=0)d.Patch(cur-10,cur-9,cur,cur-1);
            }
        }
        public void Moon(Vector3 p,float radius,int tint,bool eclipse=false)
        {
            var d=Paint(eclipse?"WinterMoon":"Moon","moon");
            var x=P(radius*1.82f);
            var y=Up*radius*1.82f;
            d.Quad(p+y-x,p+y+x,p-y+x,p-y-x,new Vector4(0,0,1,1),tint);
        }
        public void Show(string id,Vector3 place,float height,float yaw=0,int variant=-1,float roll=0)
        {
            if(!collection.TryGetValue(id,out var obj)){obj=new Artifact(id);collection.Add(id,obj);}
            var members=variant<0?obj.parts:new[]{obj.parts[variant%obj.parts.Length]};
            var b=variant<0?obj.bounds:Artifact.BoundsOf(members);
            var pivot=b.center;pivot.y=id==Chandelier?b.max.y:b.min.y;
            if(roll!=0)pivot=b.center;
            var tr=Matrix4x4.TRS(place,Quaternion.Euler(0,yaw,roll),Vector3.one*(height/b.size.y))*Matrix4x4.Translate(-pivot);
            if(!exhibits.TryGetValue(id,out var group)){group=new List<CombineInstance>();exhibits[id]=group;}
            foreach(var mf in members)
            {
                var m=Compact(id,mf.sharedMesh);
                for(int i=0;i<m.subMeshCount;i++)
                    group.Add(new CombineInstance{mesh=m,subMeshIndex=i,transform=tr*mf.transform.localToWorldMatrix});
            }
        }
        public void Save()
        {
            void Hang(string id,Mesh m,Material ink)
            {
                string key=name+"_"+id;
                m.name=key;
                AssetDatabase.CreateAsset(m,Generated+key+".asset");
                var t=Child(root,key);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                Renderer(t.gameObject,ink);
            }
            foreach(var pair in panels)if(pair.Value.pts.Count!=0)Hang(pair.Key,pair.Value.Mesh(),inks[pair.Key]);
            foreach(var pair in exhibits)
            {
                var m=new Mesh();
                if(pair.Value.Sum(v=>v.mesh.vertexCount)>65000)m.indexFormat=IndexFormat.UInt32;
                m.CombineMeshes(pair.Value.ToArray(),true,true,false);
                if(m.tangents.Length!=m.vertexCount)m.RecalculateTangents();
                var colours=new Color32[m.vertexCount];
                for(int i=0;i<colours.Length;i++)colours[i]=new Color32(255,255,255,255);
                m.colors32=colours;
                Hang(pair.Key,m,Lacquer(pair.Key,"object"));
            }
        }
        static Vector4 Ribbon(int row)=>new Vector4(.004f,.754f-.25f*row,.996f,.996f-.25f*row);
        public void Plaque(Vector3 center,float width,float height,int row,float yaw=0)
        {
            var along=Axis(yaw)*width*.5f;
            var rise=Up*height*.5f;
            var d=Paint("Panels","light",1.123f);
            d.Quad(center+rise-along,center+rise+along,center-rise+along,center-rise-along,Ribbon(row),0xffffff);
        }
        public void Lintel(Vector3 center,float width,float height,int row,float yaw=0,int color=0xffffff)
        {
            var along=Axis(yaw)*width*.5f;
            var rise=Up*height*.5f;
            var d=Paint("Goldwork","trim");
            d.Quad(center+rise-along,center+rise+along,center-rise+along,center-rise-along,Ribbon(row),color);
        }
        public void Edging(Vector3 center,float length,float width,int row,int color=0xffffff)
        {
            var a=P(0,0,length*.5f);
            var b=P(width*.5f);
            var d=Paint("Goldwork","trim");
            d.Quad(center-a+b,center+a+b,center+a-b,center-a-b,Ribbon(row),color);
        }
        // A relief attached to the object (wheel, basin, carpet) using a
        // sculpted convex profile. The last brass rim turns into the base.
        public void Medallion(Vector3 p,float radius,int kind,bool flat=true,float yaw=0,int shade=0xffffff)
        {
            bool instrument=kind>=4;
            if(instrument)kind-=4;
            var d=Paint(instrument?"Astrolabe":"Crests","light");
            var x=Axis(yaw);
            var y=flat?Axis(yaw-90):Up;
            var normal=Vector3.Cross(y,x);
            var uv=new Vector2(kind%2==1?.749f:.249f,kind<2?.756f:.255f);
            int start=d.pts.Count;
            const int count=48;
            if(instrument)uv=new Vector2(kind%2==1?.7434f:.245f,kind<2?.759f:.271f);
            // The sky is an inset behind rotating brass needles, not a raised surface.
            float depth=instrument&&kind==3?.001f:flat?.022f:.108f;
            d.Corner(p+normal*depth*radius,uv.x,uv.y,shade);
            var ring=new[]{.56f,.92f,.984f,1f};
            var relief=new[]{.742f,.337f,.411f,-.133f};
            for(int j=0;j<4;j++)
            {
                int first=d.pts.Count;
                for(int i=0;i<count;i++)
                {
                    float angle=i*(Mathf.PI*2/count);
                    var cs=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    var u=uv+cs*((instrument?.2364f:.2426f)*ring[j]);
                    var v=(x*cs.x+y*cs.y)*ring[j]+normal*(relief[j]*depth);
                    d.Corner(p+radius*v,u.x,u.y,j==3?0xb9864b:shade);
                    int a=first+i, b=first+(i+1)%count;
                    if(j==0){d.tri.Add(start);d.tri.Add(b);d.tri.Add(a);}
                    else d.Patch(a-count,b-count,b,a);
                }
            }
        }
        public void Cuff(Vector3 basePoint,float bottom,float top,float h,int row,int tint=0xffffff,int count=32)
        {
            var d=Paint("Goldwork","trim");var uv=Ribbon(row);
            for(int i=0;i<count;i++)
            {
                var first=Axis(360f*i/count);var second=Axis(360f*(i+1)/count);
                float left=(float)i/count,right=(float)(i+1)/count;
                d.Quad(basePoint+Up*h+first*top,basePoint+Up*h+second*top,basePoint+second*bottom,basePoint+first*bottom,
                    new Vector4(Mathf.Lerp(uv.x,uv.z,left),uv.y,Mathf.Lerp(uv.x,uv.z,right),uv.w),tint);
            }
        }
        public void Bell(Vector3 place,float scale)
        {
            Cuff(place+Up*.373f*scale,.477f*scale,.406f*scale,.519f*scale,2,0xffe5b8);
            Cuff(place+Up*.112f*scale,.566f*scale,.536f*scale,.085f*scale,0,0xe7be96);
        }
        void Mounting(Vector3 top,float height,float yaw,float ratio)
        {
            var d=Paint("Goldwork","trim");
            var uv=Ribbon(2);
            var x=Axis(yaw);var toward=Vector3.Cross(Up,x);
            float r=ratio*height*.041f;
            // Round hanging roller with both end caps. Bottom hem is part of the moving textile.
            float half=ratio*height*.59f;
            var lhs=top-half*x;var rhs=top+half*x;
            for(int j=0;j<8;j++)
            {
                float a=j*.785398f,b=(j+1)*.785398f;
                Vector3 u=(Up*Mathf.Cos(a)+toward*Mathf.Sin(a))*r;
                Vector3 v=(Up*Mathf.Cos(b)+toward*Mathf.Sin(b))*r;
                d.Quad(lhs+u,rhs+u,rhs+v,lhs+v,uv);
                d.Quad(lhs+u,lhs+v,lhs-r*x,lhs+u*.5f,uv,0xffbe51);
                d.Quad(rhs+u,rhs+v,rhs+r*x,rhs+u*.5f,uv,0xffbe51);
            }
        }
        public void Scroll(int stage,Vector3 top,float height,float yaw=0,bool mirror=false,float ratio=.258f)
        {
            Mounting(top,height,yaw,ratio);
            int panel=new[]{4,0,5,1,2,6,7,3}[stage];
            var d=Paint(panel>=4?"Waymarks":"Legends","cloth",1.06f);
            float u0=.25f*(panel&3);
            Vector3 x=Axis(yaw),z=Vector3.Cross(Up,x);
            int start=d.pts.Count;
            const int cols=8,rows=12;
            for(int j=0;j<=rows;j++)
            for(int i=0;i<=cols;i++)
            {
                float u=i/(float)cols,v=j/(float)rows;
                float fold=.66f*Mathf.Sin(u*11.8f+v)+.34f*Mathf.Sin(u*19.1f-v*2.3f);
                Vector3 p=top+height*(ratio*(u-.5f)*x-v*Up+(.009f+.012f*v)*fold*z);
                d.Corner(p,u0+.0013f+.2474f*(mirror?1-u:u),.998f-.996f*v,0xffffff,v);
                if(i==0||j==0)continue;
                int n=start+j*(cols+1)+i;
                d.Patch(n-cols-2,n-cols-1,n,n-1);
            }
        }
        // Folded, anchored clusters. No always-facing billboards: both eyes
        // see real depth and the same angle, including from above a balcony.
        public void Spray(int kind,Vector3 a,float yaw,float size,float droop,float tilt,float tint=1)
        {
            Branch(Paint("Boughs","bough"),kind,a,yaw,size,droop,tilt,tint);
        }
        public static void Branch(Panel d,int kind,Vector3 a,float yaw,float size,float droop,float tilt,float tint)
        {
            var along=Axis(yaw);
            var across=Axis(yaw+90);
            int at=d.pts.Count;
            float x=kind%2==0?.004f:.508f,y=kind<2?.995f:.492f;
            for(int r=0;r<=2;r++)for(int j=0;j<=2;j++)
            {
                float u=j*.5f,v=r*.5f;
                Vector3 dir=along*(u-.09f)*.89f+across*((v-.25f)*tilt+.14f*u);
                var p=a+size*(dir+Up*(.19f*4*u*(1-u)-droop*(v-.2f)-.08f*u*u));
                int c=Mathf.RoundToInt(255*Mathf.Clamp(tint+.07f*u-.12f*v,.54f,1));
                d.Corner(p,x+.486f*u,y-.48f*v,c*0x010101,.2f*v+.8f*u);
                int n=at+r*3+j;
                if(j>0&&r>0)d.Patch(n-4,n-3,n,n-1);
            }
        }
        public void Crown(int kind,Vector3 a,float width,int spokes=8,float value=1)
        {
            for(int i=0;i<spokes;i++){
                float direction=i*137.5f+a.z*13;
                float r=width*(.72f+.26f*Mathf.Abs(Mathf.Sin(i*47.8f)));
                Spray(kind,a+Up*width*(i%3-.5f)*.117f,direction,r,.56f+.125f*(i%3),.77f-.08f*(i%4),value);
            }
        }
    }

    static void Dress(Quest q)
    {
        try { BuildRooms(q); }
        finally { ReleaseReductions();collection.Clear();inks.Clear(); }
    }
    static void BuildRooms(Quest q)
    {
        if(!AssetDatabase.IsValidFolder(Art+"Made"))AssetDatabase.CreateFolder(Art.TrimEnd('/'),"Made");
        inks.Clear();collection.Clear();
        Grow();
        var leaves=Lacquer("Boughs","bough");
        foreach(var filter in Object.FindObjectsOfType<MeshFilter>(true))
            if(filter.name.StartsWith("Canopy",StringComparison.Ordinal))
                filter.GetComponent<MeshRenderer>().sharedMaterial=leaves;
        var hall=new Room(q.camp,"Harbour");
        Harbour(hall);
        hall.Save();
        var helm=new Room(q.wheel,"Helm");
        helm.Medallion(P(0,0,-.148f),.169f,3,false);
        helm.Save();
        var wood=new Room(q.grove,"Grove");
        Wood(wood);
        wood.Save();
        for(int stage=2;stage<=7;stage++)
        {
            var d=new Room(q.v.roots[stage-2],"Stage"+stage);
            Road(d,stage);d.Save();
            var chamber=new Room(q.v.coves[stage-2].transform,"Chamber"+stage);
            Secrets(chamber,stage);chamber.Save();
        }
        var first=new Room(q.v.eclipseActs[0].transform,"Dusk");
        first.Moon(P(.4f,9.725f,115.713f),5.244f,0xffd698,true);
        first.Save();
        for(int night=0;night<3;night++)
        {
            var d=new Room(q.watch.view.shores[night].transform,"Reef"+night);
            Offshore(d,night);d.Save();
        }
        Debug.Log("WEAVE COLLECTED "+collection.Count+" models, "+inks.Count+" shared materials");
    }
}
