using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Editor-only contact sheet. Shared meshes are read, never posed in the live scene.
public static class ArsenalGallery
{
    const int W = 2680, H = 2544;
    const float Unit = .001f;
    static readonly string[] Roles = {"剑卫","御风者","法师","重卫","射手","枪士","守灯者"};
    static readonly string[] Relics = {"芽纹剑","回风环","潮汐杖","炉心锤","照影弓","雷索枪","归火灯"};
    static readonly string[] Columns = {"剧情原型","普攻","蓄力  /  光域","追击"};
    static readonly int[] Tones = {0x9ec7d4,0xffac83,0x78e5cb,0xe0beff};
    static readonly int[] Jewels = {0x8ddcae,0xe9c191,0x7dd5e9,0xf69370,0xd6b8ff,0x9dbdff,0xffd076};
    static readonly float[] Roll = {-67,-9,-72,-71,-77,-70,-4};
    static readonly float[] Turn = {12,15,9,18,39,12,21};

    static Color Ink(int rgb)
    {
        return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    }

    static Vector3 Pos(float x,float y,float z=0)
    {
        return new Vector3((x-W*.5f)*Unit,(H*.5f-y)*Unit,z);
    }

    // A single vertex-colour plate behind the objects, with a recessed edge,
    // tide rings and a soft central lift in each cell.
    sealed class Plate
    {
        readonly List<Vector3> p = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color lo,Color hi)
        {
            int i=p.Count;
            p.Add(a);p.Add(b);p.Add(d);p.Add(e);
            c.Add(lo);c.Add(lo);c.Add(hi);c.Add(hi);
            t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);
        }
        public void Band(float x,float y,float width,float h,int color,float z=.52f)
        {
            float a=x-width/2,b=x+width/2,f=y-h/2,g=y+h/2;
            Quad(Pos(a,f,z),Pos(b,f,z),Pos(b,g,z),Pos(a,g,z),Ink(color),Ink(color));
        }
        public void Star(float x,float y,float r,int color)
        {
            Quad(Pos(x-r,y,.43f),Pos(x,y-r*1.5f,.43f),Pos(x+r,y,.43f),Pos(x,y+r*1.5f,.43f),Ink(color),Ink(color));
        }
        public void Orbit(float x,float y,float r,float w,int color,int count=80,bool broken=false)
        {
            Vector3 At(float i,float radius)
            {
                float a=2*Mathf.PI*i/count;
                return Pos(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),.46f);
            }
            for(int j=0;j<count;j++)
            {
                float k=j+(broken?.12f:1f);
                Quad(At(j,r),At(k,r),At(k,r+w),At(j,r+w),Ink(color),Ink(color));
            }
        }
        public void Cell(float x,float y,int col,int row)
        {
            Color baseColor=Ink(0x0e1c29),accent=Ink(Tones[col]);
            Color outer=Color.Lerp(baseColor,accent,.04f);
            Color centre=Color.Lerp(Ink(0x193047),Ink(Jewels[row]),.1f);
            Band(x,y+22,565,294,0x304253,.64f);
            // Subdivided quads produce a continuous gradient through the weapon.
            for(int j=0;j<10;j++)for(int k=0;k<10;k++)
            {
                Vector3 V(int a,int b)=>Pos(x+(a-5)*56.2f,y+22+(b-5)*29.1f,.60f);
                Color Shade(int a,int b)
                {
                    float d=(a-5)*(a-5)*.029f+(b-4)*(b-4)*.038f;
                    return Color.Lerp(outer,centre,Mathf.Exp(-d*2.4f));
                }
                Quad(V(j,k),V(j+1,k),V(j+1,k+1),V(j,k+1),outer,outer);
                int n=c.Count-4;
                c[n]=Shade(j,k);c[n+1]=Shade(j+1,k);
                c[n+2]=Shade(j+1,k+1);c[n+3]=Shade(j,k+1);
            }
            Orbit(x,y,107,1.2f,0x304658);
            Orbit(x,y,111,5,0x466070,48,true);
            for(int s=-1;s<=1;s+=2)
            {
                Band(x+s*160,y+140,102,1.5f,0x475365);
                Star(x+s*95,y+140,3,Tones[col]);
                Band(x+s*258,y-110,21,2,0x627581);
                Band(x+s*268,y-102,2,18,0x627581);
            }
        }
        public void Bake(Mesh mesh)
        {
            mesh.SetVertices(p);mesh.SetColors(c);mesh.SetTriangles(t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
    }

    static MeshRenderer Model(Transform root,Mesh mesh,Material material)
    {
        var go=new GameObject(mesh.name);
        SceneManager.MoveGameObjectToScene(go,root.gameObject.scene);
        go.transform.SetParent(root,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return renderer;
    }

    static void Pose(Transform root,Blade blade,GameObject source,Material surface,int row,Vector3 at)
    {
        Mesh mesh=source.GetComponent<MeshFilter>().sharedMesh;
        var shown=Model(root,mesh,surface).transform;
        // The bow has a fore-aft curve. Rotate it towards its side so the
        // actual string is distinguishable from the two limbs.
        var rot=Quaternion.AngleAxis(Roll[row],Vector3.forward)*
                Quaternion.Euler(row==6?9:4,Turn[row],0);
        Vector3[] verts=mesh.vertices;
        var bounds=new Bounds(rot*verts[0],Vector3.zero);
        foreach(var vertex in verts)bounds.Encapsulate(rot*vertex);
        float scale=Unit*Mathf.Min(506/bounds.size.x,220/bounds.size.y);
        shown.localRotation=rot;
        shown.localPosition=at-bounds.center*scale;
        shown.localScale=Vector3.one*scale;
        if(row!=4)return;
        for(int i=0;i<2;i++)
        {
            var cord=blade.bowLine[i];
            var shownString=Model(shown,cord.GetComponent<MeshFilter>().sharedMesh,
                cord.GetComponent<MeshRenderer>().sharedMaterial).transform;
            var a=new Vector3(-.052f,i==0?.615f:-.615f,-.207f);
            var b=new Vector3(-.052f,.04f,-.207f);
            shownString.localPosition=a;
            shownString.localRotation=Quaternion.LookRotation(b-a,Vector3.right);
            shownString.localScale=new Vector3(1,1,(b-a).magnitude);
        }
    }

    public static void Render(Quest q)
    {
        var blade=q.blade;
        if(blade.kit==null || blade.kit.Length!=7 || blade.styles==null || blade.styles.Length!=21)
            throw new InvalidOperationException("Arsenal gallery expects the original seven and twenty-one rewards");
        var font=AssetDatabase.LoadAssetAtPath<Font>(Forge.PathRoot+"NotoSansSC-Medium.otf");
        var page=AssetDatabase.LoadAssetAtPath<Material>(Forge.PathRoot+"Guidance.mat");
        if(!font || !page)throw new InvalidOperationException("Missing world typeface or ink");
        var active=RenderTexture.active;
        var scene=EditorSceneManager.NewPreviewScene();
        Material surface=null,flat=null;
        Texture2D image=null;
        RenderTexture target=null;
        Mesh panel=null;
        Camera camera=null;
        try
        {
            GameObject Make(string name,bool rect=false)
            {
                var go=rect?new GameObject(name,typeof(RectTransform)):new GameObject(name);
                SceneManager.MoveGameObjectToScene(go,scene);
                return go;
            }
            var root=Make("武库图录").transform;
            // Keep the material's chapter, fog and local light pools neutral.
            // Painted Cedar uses an authored directional key, independent of scene lights.
            root.position=new Vector3(-24,36,-30);
            camera=Make("正投影").AddComponent<Camera>();
            camera.enabled=false;
            camera.scene=scene;
            camera.transform.SetParent(root,false);
            camera.transform.localPosition=new Vector3(0,0,-2);
            camera.orthographic=true;
            camera.orthographicSize=H*Unit*.5f;
            camera.aspect=(float)W/H;
            camera.nearClipPlane=.05f;
            camera.farClipPlane=3.5f;
            camera.useOcclusionCulling=false;
            camera.allowHDR=false;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Ink(0x09141f);
            target=new RenderTexture(W,H,24,RenderTextureFormat.ARGB32){antiAliasing=2};
            camera.targetTexture=target;
            surface=new Material(blade.kit[0].GetComponent<MeshRenderer>().sharedMaterial);
            surface.SetFloat("_Lit",.68f);
            flat=new Material(surface);flat.SetFloat("_Lit",0);
            var print=Make("题签",true).AddComponent<Canvas>();
            print.renderMode=RenderMode.WorldSpace;
            print.worldCamera=camera;
            var rect=(RectTransform)print.transform;
            rect.SetParent(root,false);
            rect.sizeDelta=new Vector2(W,H);
            rect.localPosition=Vector3.back*.55f;
            rect.localScale=Vector3.one*Unit;
            void Label(string text,float x,float y,int size,int color)
            {
                var tag=Make(text,true).AddComponent<Text>();
                var rt=tag.rectTransform;
                rt.SetParent(rect,false);
                rt.sizeDelta=new Vector2(900,size*1.6f);
                rt.anchoredPosition=new Vector2(x-W/2,H/2-y);
                tag.font=font;tag.material=page;tag.fontSize=size;tag.color=Ink(color);
                tag.alignment=TextAnchor.MiddleCenter;
                tag.horizontalOverflow=HorizontalWrapMode.Overflow;
                tag.verticalOverflow=VerticalWrapMode.Overflow;
                tag.raycastTarget=false;tag.supportRichText=false;tag.text=text;
            }
            var plate=new Plate();
            plate.Band(W/2,H/2,W,H,0x08121d,.72f);
            plate.Band(W/2,82,W-82,119,0x102638,.67f);
            plate.Band(W/2,145,W-82,2,0x9f865b);
            plate.Orbit(158,83,36,2,0xb5905c);
            plate.Orbit(158,83,40,5,0xe5bd76,28,true);
            plate.Star(158,83,19,0xffda89);
            Label("七 灯 归 途",386,80,44,0xffdd99);
            Label("武  库  图  录",W/2,78,63,0xffe2a4);
            Label("七职业    /    二十八件兵器",2252,82,35,0xc1dce0);
            Label("职业",164,183,31,0xaac6d2);
            for(int col=0;col<4;col++)
            {
                float x=595+580*col;
                Label(Columns[col],x,182,35,Tones[col]);
                plate.Band(x,212,235,2,Tones[col]);
            }
            for(int row=0;row<7;row++)
            {
                float y=352+310*row;
                plate.Orbit(164,y-24,45,2,0x476271);
                plate.Orbit(164,y-24,50,4,Jewels[row],32,true);
                plate.Star(164,y-78,6,Jewels[row]);
                Label((row+1).ToString("00"),164,y-24,31,Jewels[row]);
                Label(Roles[row],164,y+67,41,0xffe7b8);
                for(int col=0;col<4;col++)
                {
                    float x=595+580*col;
                    var src=col==0?blade.kit[row]:blade.styles[row*3+col-1];
                    plate.Cell(x,y,col,row);
                    Pose(root,blade,src,surface,row,Pos(x,y));
                    Label(col==0?Relics[row]:src.name,x,y+137,33,col==0?0xd1e3ed:0xffe8c6);
                }
            }
            plate.Band(W/2,2411,W-82,2,0x756846);
            Label("行囊  /  武库       ·       通关本岸后，选取一件新兵器",667,2470,29,0xc3d7db);
            Label("图录按外形分别缩放，未佩戴饰章",2082,2470,29,0xa4bcc8);
            panel=new Mesh{name="描金底板"};
            plate.Bake(panel);
            Model(root,panel,flat);
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active=target;
            image=new Texture2D(W,H,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,W,H),0,0);
            image.Apply(false);
            Directory.CreateDirectory("Docs/Preview");
            File.WriteAllBytes("Docs/Preview/Arsenal.jpg",image.EncodeToJPG(96));
            Debug.Log("DAWN Arsenal gallery: 7 originals + 21 rewards");
        }
        finally
        {
            RenderTexture.active=active;
            if(camera)camera.targetTexture=null;
            EditorSceneManager.ClosePreviewScene(scene);
            if(image)Object.DestroyImmediate(image);
            if(target){target.Release();Object.DestroyImmediate(target);}
            if(surface)Object.DestroyImmediate(surface);
            if(flat)Object.DestroyImmediate(flat);
            if(panel)Object.DestroyImmediate(panel);
        }
    }
}
