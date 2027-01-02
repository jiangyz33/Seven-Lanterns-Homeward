using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Geometry is authored in metres. +Y is the sword edge, +Z the outside of the shield.
public static partial class BladeArt
{
    const int Ink=0x192630, Pine=0x174248, Silk=0x944025, Jade=0x278f78, Cloud=0x83d7ba;
    const int Bronze=0x94512c, Gold=0xe6ac53, Sand=0xffdf8c, Pearl=0xfff7dd, Foam=0xabfff1;
    static Vector3 P(float x,float y,float z=0) => new Vector3(x,y,z);
    static Vector3 At(float r,float deg,float z=0)
    {
        float a = deg * Mathf.Deg2Rad;
        return new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),z);
    }

    // One mesh per rigid piece, with flat normals and per-facet vertex colours.
    class Shape
    {
        readonly List<Vector3> v=new List<Vector3>();
        readonly List<int> idx=new List<int>();
        readonly List<Color32> cs=new List<Color32>();
        void T(Vector3 a, Vector3 b, Vector3 c, int rgb)
        {
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-16f) return;
            int i=v.Count; v.Add(a);v.Add(b);v.Add(c);
            idx.Add(i);idx.Add(i+1);idx.Add(i+2);
            Color32 color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            cs.Add(color);cs.Add(color);cs.Add(color);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c,Vector3 d,int rgb)
        {
            T(a,b,c,rgb);T(c,d,a,rgb);
        }
        public void Rod(Vector3 a,Vector3 b,float r,float end,int rgb,int n=8)
        {
            var axis=(b-a).normalized;
            Vector3 i=Vector3.Cross(Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up,axis).normalized;
            Vector3 j=Vector3.Cross(axis,i);
            Vector3 prev=i;
            for(int k=1;k<=n;k++)
            {
                float theta=k*Mathf.PI*2/n;
                Vector3 next=i*Mathf.Cos(theta)+j*Mathf.Sin(theta);
                Quad(a+prev*r,a+next*r,b+next*end,b+prev*end,rgb);
                T(a,a+next*r,a+prev*r,rgb);T(b,b+prev*end,b+next*end,rgb);
                prev=next;
            }
        }
        public void Leaf(Vector3 a, Vector3 b,float width, float rise, int l, int r)
        {
            Vector3 middle = Vector3.Lerp(a,b,.48f);
            Vector3 side = Vector3.Cross(b-a,Vector3.forward).normalized*width;
            Vector3 peak=middle+Vector3.forward*rise;
            Vector3 under=middle-Vector3.forward*rise;
            Vector3 x=middle-side,y=middle+side;
            T(a,y,peak,l); T(peak,y,b,l);
            T(a,peak,x,r); T(peak,b,x,r);
            T(a,under,y,l); T(under,b,y,l);
            T(a,x,under,r); T(under,x,b,r);
        }
        public void Ring(Vector3 c,float rad,float width,float start,float end,int rgb,int steps=36)
        {
            Vector3 prev=At(1,start);
            for(int i=1;i<=steps;i++)
            {
                Vector3 next=At(1,Mathf.Lerp(start,end,(float)i/steps));
                Vector3 a=c+prev*rad,b=c+next*rad,d=c+prev*(rad-width),e=c+next*(rad-width);
                Quad(a,b,e,d,rgb); Quad(d,e,b,a,rgb);
                prev=next;
            }
        }
        List<Vector2> stroke;
        // A swept ribbon with a bright leading edge and broad, translucent
        // brushwork behind it. The two eyes share the same bent surface.
        public void Cut(float size,float tilt,float arc,float width,float raise,int edge,int core)
        {
            if(stroke==null)stroke=new List<Vector2>();
            while(stroke.Count<v.Count)stroke.Add(Vector2.zero);
            Quaternion rot=Quaternion.AngleAxis(tilt,Vector3.forward);
            for(int i=0;i<=32;i++)
            {
                float t=i/16f-1f,h=1-t*t;
                Vector3 p=rot*P(t*size,raise+h*arc,.21f*h);
                Vector3 tip=rot*P(.08f*t*width,-width,0)*Mathf.Max(.012f,h);
                for(int j=0;j<3;j++)
                {
                    float radial=j==0?-.62f:j==1?.213f:2.38f;
                    int col=j==0?edge:core;
                    int n=v.Count;
                    v.Add(p+radial*tip);
                    stroke.Add(new Vector2(i/32f,radial+3));
                    cs.Add(new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,255));
                    if(i==0||j==0)continue;
                    idx.Add(n-4);idx.Add(n-1);idx.Add(n);
                    idx.Add(n);idx.Add(n-3);idx.Add(n-4);
                }
            }
        }
        public Mesh Mesh(string name)
        {
            var mesh=new Mesh{ name="W-"+name };
            mesh.SetVertices(v);
            if(stroke!=null)
            {
                while(stroke.Count<v.Count)stroke.Add(Vector2.zero);
                mesh.SetUVs(0,stroke);
            }
            mesh.SetTriangles(idx,0);mesh.SetColors(cs);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return Forge.Save(mesh);
        }
    }
    static Transform Node(Transform p,string name)
    {
        var t=new GameObject(name).transform;
        t.SetParent(p,false);return t;
    }
    static Transform Piece(Transform p,string name,Mesh mesh,bool light=false)
    {
        var t=Node(p,name);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=light?Forge.glow:Forge.lit;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return t;
    }
    static Mesh Steel(bool sprout)
    {
        var m=new Shape();
        m.Rod(P(0,-.142f),P(0,.119f),.021f,.021f,Ink);
        for(int i=0;i<13;i++){
            float y=-.128f+.0173f*i;
            m.Rod(P(0,y),P(0,y+.012f),.0238f,.0232f,i%4==0?Bronze:Pine);
        }
        m.Rod(P(0,-.165f),P(0,-.134f),.031f,.025f,Gold);
        m.Leaf(P(0,-.221f),P(0,-.148f),.041f,.034f,Bronze,Gold);
        m.Rod(P(0,.092f),P(0,.114f),.028f,.039f,Gold);
        m.Leaf(P(-.14f,.129f),P(.14f,.129f),.033f,.036f,Bronze,Gold);
        float[] yy={.128f,.202f,.317f,sprout?.733f:.634f,sprout?.968f:.819f};
        float[] ww={.038f,.059f,.042f,.034f,0};
        for(int s=-1;s<=1;s+=2){
            int light=sprout?0xc4ffec:0xe5e8dc,body=sprout?Jade:0x708695;
            int shade=sprout?0x165a5a:0x425465;
            for(int i=1;i<yy.Length;i++){
                float y=yy[i-1],u=yy[i],a=ww[i-1]*s,b=ww[i]*s;
                for(int f=-1;f<=1;f+=2){
                    float z=.017f*f,w=i==yy.Length-1?0:z;
                    var l=P(a*.76f,y,z*.4f);var h=P(b*.76f,u,w*.4f);
                    if(s==f){
                        m.Quad(P(0,y,z),l,h,P(0,u,w),body);
                        m.Quad(l,P(a,y),P(b,u),h,light);
                    }
                    else{
                        m.Quad(P(0,u,w),h,l,P(0,y,z),shade);
                        m.Quad(h,P(b,u),P(a,y),l,light);
                    }
                }
            }
            m.Leaf(P(s*.018f,.105f),P(s*.154f,.175f),.022f,.023f,Gold,Sand);
            m.Leaf(P(s*.01f,.149f),P(s*.077f,.237f),.016f,.025f,sprout?Jade:Bronze,sprout?Cloud:Gold);
            if(sprout){
                m.Leaf(P(s*.077f,.143f),P(s*.179f,.22f),.016f,.016f,Gold,Bronze);
                m.Leaf(P(s*.021f,.143f),P(s*.123f,.244f),.022f,.018f,Jade,Cloud);
            }
            for(int f=-1;f<=1;f+=2){
                m.Rod(P(.016f*s,.18f,f*.018f),P(.011f*s,.299f,f*.018f),.005f,.001f,Gold,4);
            }
        }
        m.Leaf(P(0,.072f),P(0,.213f),.05f,.059f,Bronze,Gold);
        for(int s=-1;s<=1;s+=2)
            m.Leaf(P(0,.118f,s*.051f),P(0,.178f,s*.051f),.02f,.016f,Jade,Cloud);
        return m.Mesh(sprout?"芽纹剑":"旅者剑");
    }
    static Mesh Buckler()
    {
        var m=new Shape();
        m.Rod(P(0,0,.043f),P(0,0,.078f),.233f,.239f,Bronze,32);
        m.Rod(P(0,0,.035f),P(0,0,.086f),.22f,.22f,Pine,32);
        m.Rod(P(0,0,.086f),P(0,0,.12f),.20f,.089f,Ink,32);
        m.Rod(P(0,0,.12f),P(0,0,.128f),.092f,.073f,Gold,16);
        m.Rod(P(0,0,.128f),P(0,0,.152f),.076f,.032f,Jade,8);
        m.Ring(P(0,0,.043f),.233f,.016f,0,360,Gold,32);
        m.Ring(P(0,0,.034f),.206f,.006f,0,360,Sand);
        m.Ring(P(0,0,.033f),.153f,.006f,0,360,Bronze);
        m.Ring(P(0,0,.084f),.234f,.018f,0,360,Gold,32);
        for(int i=0;i<16;i++){
            float a=i*22.5f;
            m.Rod(At(.185f,a,.034f),At(.185f,a,.023f),.008f,.005f,Gold,6);
            m.Leaf(At(.101f,a,.12f),At(.204f,a+9,.091f),.017f,.01f,i%2==0?Jade:Bronze,i%2==0?Cloud:Gold);
            m.Leaf(At(.071f,a,.033f),At(.148f,a+6,.032f),.015f,.009f,Ink,Gold);
        }
        for(int s=-1;s<=1;s+=2)
            m.Rod(P(0,s*.093f,0),P(0,s*.093f,.049f),.022f,.033f,Gold,8);
        m.Rod(P(0,-.098f,0),P(0,.098f,0),.019f,.019f,Silk,8);
        for(int i=-4;i<=4;i++)m.Rod(P(0,i*.017f,0),P(0,i*.017f+.005f,0),.021f,.021f,Bronze);
        return m.Mesh("回纹圆盾");
    }

    // FX meshes use broad silhouettes with hairline companions. Local +Z points towards the target.
    static Mesh Ribbon(int id)
    {
        var m=new Shape();
        switch(id)
        {
            case 0: case 1: case 2:
                float tilt=id==0?28:id==1?-14:49;
                float wide=id==2?1.12f:.92f;
                m.Cut(wide,tilt,.246f,.064f,-.16f,Pearl,Foam);
                m.Cut(wide*.86f,tilt+3,.197f,.014f,-.18f,Cloud,Jade);
                break;
            case 3: // Riposte
                m.Cut(1.22f,-46,.27f,.109f,-.1f,Pearl,Sand);
                m.Cut(.96f,-36,.23f,.035f,-.19f,Foam,Gold);
                m.Cut(.83f,-58,.35f,.023f,-.17f,Sand,Gold);
                break;
            case 4:
                m.Cut(1.19f,10,.25f,.108f,-.09f,Pearl,0x7ae1ff);
                m.Cut(.91f,4,.16f,.024f,-.16f,Foam,0x67bfea);
                break;
            case 5: // Two crossing crescents, strung with jade and gold veins
                for(int s=-1;s<=1;s+=2){
                    m.Cut(1.44f,s*38,.34f,.125f,-.30f,Pearl,s==1?0x6affc0:0x67f0ec);
                    m.Cut(1.18f,s*44,.32f,.043f,-.42f,Foam,Jade);
                    m.Cut(1.23f,s*40,.29f,.014f,-.50f,Sand,Gold);
                    m.Cut(1.10f,s*27,.24f,.014f,-.035f,Cloud,Cloud);
                }
                for(int j=0;j<4;j++)
                {
                    float a=45+j*90;
                    Braid(m,a-48,68,.41f,1.21f,-.18f,.24f,.023f,Gold,Sand,12);
                    m.Leaf(At(.43f,a+9),At(.87f,a+17,.24f),.046f,.036f,Foam,Jade);
                    Spark(m,At(1.04f,a+12,.14f),.059f,Sand);
                }
                break;
            case 6: // Shield star
                m.Leaf(P(-.55f,0),P(.55f,0),.028f,.022f,Sand,Pearl);
                m.Leaf(P(0,-.37f),P(0,.37f),.026f,.02f,Pearl,Foam);
                for(int j=0;j<4;j++){
                    float a=j*90;
                    m.Ring(Vector3.zero,.237f,.013f,a+8,a+72,Sand,12);
                    m.Ring(Vector3.zero,.183f,.006f,a+34,a+96,Pearl,9);
                    m.Leaf(At(.062f,a+41),At(.317f,a+41),.014f,.008f,Gold,Sand);
                }
                break;
            case 7: // Low helix, open in front so the landing is always visible
                for(int j=0;j<8;j++)
                {
                    float a=j*45;
                    m.Ring(P(0,0,-j*.028f),.42f,.023f,a,a+36,0x8ceaff,8);
                    m.Ring(P(0,0,-j*.034f),.49f,.008f,a+11,a+51,Foam,9);
                }
                break;
            case 8: // splinter
                for(int j=0;j<12;j++){
                    float a=j*30;
                    m.Leaf(At(.019f,a),At(j%3==0?.23f:.135f,a),.008f,.009f,Sand,Pearl);
                }
                break;
            case 9:
                for(int j=0;j<4;j++)
                    m.Ring(Vector3.zero,.369f,.019f,j*90,j*90+77,0x79ffa6,12);
                break;
            case 10:
                m.Cut(.56f,29,.08f,.049f,-.07f,0xffbc84,0xd45332);
                m.Cut(.42f,18,.04f,.012f,.06f,0xffce91,0xb73c28);
                break;
        }
        return m.Mesh("回响"+id);
    }
    static Mesh Scatter(int id)
    {
        var m=new Shape();
        int n=id==5?31:id==6?26:id==7?20:10;
        for(int j=0;j<n;j++)
        {
            float a=j*137.508f,b=(j*13%29)/29f;
            float r=.092f+b*.39f,len=.073f+b*.14f,w=.008f;
            int tone=Sand,edge=Pearl;
            if(id<=5){
                r=.21f+b*.84f;
                if(id==5){len=.082f;w=.028f;tone=j%5==0?Sand:Cloud;edge=j%5==0?Gold:Jade;}
                else if(id==4){tone=0x59caff;edge=Foam;}
            } else if(id==7||id==9){
                len=.089f;w=.026f;tone=id==9?0x69ef91:0x83dfff;
                edge=Foam;
            }
            m.Leaf(At(r,a,.084f*b),At(r+len,a+(id==5?5:0),.137f*(1-b)),w,.008f,tone,edge);
        }
        return m.Mesh("飞花"+id);
    }

    public static void Build(Quest q)
    {
        var b=q.blade; b.q=q;
        var root=Node(b.transform,"引灯者 · 兵装");
        b.hand=Node(root,"持械手");
        b.shortSword=Piece(b.hand,"旅者短剑",Steel(false)).gameObject;
        b.sprout=Piece(b.hand,"芽纹剑",Steel(true)).gameObject;
        b.buckler=Piece(root,"圆盾",Buckler());

        var m=new Shape();
        m.Leaf(P(0,0,-.019f),P(0,.48f,-.014f),.006f,.003f,Foam,Cloud);
        b.focusBar=Piece(b.hand,"专注",m.Mesh("专注"),true);
        b.focusBar.localPosition=P(0,.258f,0);
        b.gauges=new GameObject[5];
        for(int j=0;j<5;j++)
        {
            m=new Shape();
            if(j<3) m.Ring(P(0,0,.024f),.178f,.017f,38+j*36,70+j*36,Sand,10);
            else{
                float a=j==3?26:154;
                m.Leaf(At(.14f,a,.024f),At(.207f,a,.021f),.019f,.015f,Foam,0x69dfff);
            }
            b.gauges[j]=Piece(b.buckler,j<3?"盾势":"化影",m.Mesh("盾灯"+j),true).gameObject;
        }
        m=new Shape();m.Ring(P(0,0,-.076f),.093f,.009f,0,360,Sand);
        b.cue=Piece(b.hand,"反击余韵",m.Mesh("反击余韵"),true);
        b.cue.localPosition=P(0,.139f);
        b.buds=new Transform[3];
        for(int j=0;j<3;j++)
        {
            m=new Shape();float s=j%2==0?1:-1;
            m.Leaf(P(0,0,-.023f),P(s*.13f,.135f,-.026f),.031f,.013f,Foam,0x5dff9b);
            m.Rod(P(0,0,-.023f),P(s*.13f,.135f,-.031f),.005f,.002f,Sand,5);
            b.buds[j]=Piece(b.hand,"蓄力 · 叶",m.Mesh("叶"+j),true);
            b.buds[j].localPosition=P(0,.241f+.142f*j,0);
        }
        b.hand.gameObject.SetActive(false);b.buckler.gameObject.SetActive(false);
        // Two reserved local trails and two remote ones prevent teammate bursts
        // from hiding the owner's parry. No material or mesh allocation during play.
        b.arcs=new Transform[44];b.bits=new Transform[44];
        var fx=Node(root,"特效池");
        for(int k=0;k<11;k++)
        {
            var a=Ribbon(k);var f=Scatter(k);
            for(int j=0;j<4;j++){
                int i=k+j*11;
                b.arcs[i]=Piece(fx,"斩光"+i,a,true);
                b.bits[i]=Piece(fx,"碎光"+i,f,true);
                b.arcs[i].gameObject.SetActive(false); b.bits[i].gameObject.SetActive(false);
            }
        }
        b.sfx=Node(root,"近身声").gameObject.AddComponent<AudioSource>();
        b.sfx.playOnAwake=false;b.sfx.spatialBlend=0;b.sfx.volume=.54f;
        b.tones=MakeSfx();
        Arsenal(q,b,root);
        Depth(b,fx);
        MountRewards(b);
    }
}
