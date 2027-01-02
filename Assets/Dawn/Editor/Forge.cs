using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UdonSharp;
using UdonSharpEditor;
using UdonSharp.Compiler;
using VRC.SDK3.Components;
using VRC.SDK3.ClientSim.Editor;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Object=UnityEngine.Object;

public static partial class Forge
{
    public const string PathRoot="Assets/Dawn/World/", Scene=PathRoot+"Homeward.unity";
    public static Material lit,glow;
    static Material ink,overlay,veil;
    internal static Material InterfaceInk=>overlay;
    static List<Collider> hits=new List<Collider>();
    static List<string> labels=new List<string>();
    static List<int> keys=new List<int>();
    static int sequence;
    // Registration is deferred only inside Build. Reimporting every carving
    // separately scans the project thousands of times on a complete rebuild.
    static List<Mesh> carvings;
    static void FlushCarvings()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            for(int i=0;i<carvings.Count;i++)Asset(carvings[i],"Carving"+(i+1).ToString("D3"));
        }
        finally {carvings=null;AssetDatabase.StopAssetEditing();}
    }

    public static Mesh Save(Mesh m)
    {
        m.RecalculateBounds();
        sequence++;
        if(carvings!=null)carvings.Add(m);
        else Asset(m,"Carving"+sequence.ToString("D3"));
        return m;
    }
    public static void Asset(Object o,string name)
    {
        var path=PathRoot+name+(o is Material?".mat":".asset");
        AssetDatabase.CreateAsset(o,path);
    }
    static Material Paint(string id,string shader)
    {
        var sh=Shader.Find(shader);
        if(sh==null)throw new Exception("Missing "+shader);
        var m=new Material(sh){name=id};
        Asset(m,id);return m;
    }
    static Transform Node(string name,Transform parent=null)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
    }
    public static void Tag(Transform parent,int id,Vector3 worldPos,Vector3 size,string label,float yaw=0)
    {
        label=Short(id,label);
        var t=Node("互动 "+id+" · "+label,parent);
        t.SetPositionAndRotation(worldPos,Quaternion.Euler(0,yaw,0));
        t.gameObject.layer=28;
        var c=t.gameObject.AddComponent<BoxCollider>();
        c.size=size;c.isTrigger=true;
        hits.Add(c);labels.Add(label);keys.Add(id);
    }
    static RectTransform Rect(string n,Transform p,float x,float y,float w,float h)
    {
        var g=new GameObject(n,typeof(RectTransform));
        var t=(RectTransform)g.transform;t.SetParent(p,false);
        t.sizeDelta=new Vector2(w,h);
        t.anchoredPosition=new Vector2(x,y);
        return t;
    }
    static RectTransform Sheet(Transform p,string name,int w,int h,float scale,bool onTop)
    {
        var t=Rect(name,p,0,0,w,h);
        var c=t.gameObject.AddComponent<Canvas>(); c.renderMode=RenderMode.WorldSpace;c.sortingOrder=onTop?40:0;
        t.localScale=Vector3.one*scale;
        return t;
    }
    static Color C(string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;
    }
    static TextMeshProUGUI Words(Transform p,string text,float x,float y,float w,float h,int sz,string color="FFF4D3",bool front=true)
    {
        var t=Rect("文 · "+text,p,x,y,w,h);
        return DawnLettering.Draw(t,text,sz,C(color),front);
    }
    public static void Sign(Transform parent,Vector3 worldPos,string text,float width,float yaw=0)
    {
        int n=text.Split('\n').Max(s=>s.Length);
        float scale=width/(52*Mathf.Max(1,n));
        var t=Sheet(parent,"题字 "+text,52*n,86,scale,false);
        t.SetPositionAndRotation(worldPos,Quaternion.Euler(0,yaw,0));
        Words(t,text,0,0,52*n,86,50,"FFECB6",false);
    }
    static RectTransform Band(Transform p,float x,float y,float w,float h,string col,bool soft=false)
    {
        var t=Rect("描金",p,x,y,w,h);
        var o=t.gameObject.AddComponent<Image>();
        o.color=C(col);o.raycastTarget=false;o.material=soft?veil:overlay;
        return t;
    }
    static Transform Meter(Transform parent,float x,float w,string colour)
    {
        Band(parent,x,-611,w,11,"09181CED");
        var fill=Band(parent,x,-611,w-4,7,colour);
        fill.pivot=new Vector2(0,.5f); fill.anchoredPosition=new Vector2(x-w*.5f+2,-611);
        return fill;
    }
    static void Interface(Quest q)
    {
        var root=Node("引灯者 · 本地");
        var hud=Sheet(root,"向导",2200,1480,.0014f,true);q.hud=hud;
        var goalTrim=Rect("路标衬线",hud,0,0,2200,1480);q.goalTrim=goalTrim.gameObject;
        Band(goalTrim,0,598,1230,66,"031419C7",true);
        Band(goalTrim,0,631,1160,2,"F3C275D7",true);
        Band(goalTrim,0,565,1160,2,"C28F4C96",true);
        q.objective=Words(hud,"",0,598,1350,64,35,"FFF3C6");
        q.dangerBand=Band(hud,0,528,1040,57,"07151AD2",true).gameObject;
        q.threat=Words(hud,"",0,528,1550,60,33,"FFD17E");
        q.promptBand=Band(hud,0,-93,950,57,"041919BD",true).gameObject;
        q.prompt=Words(hud,"",0,-93,1100,56,32,"BCFFED");
        q.noteBand=Band(hud,0,-428,1460,69,"071D21C6",true).gameObject;
        q.note=Words(hud,"",0,-428,1600,64,35);
        q.desktop=Rect("旅者状态",hud,0,0,2100,1410).gameObject;
        Transform panel=q.desktop.transform;
        var aim=Band(panel,0,0,13,13,"071F23CE");
        aim.localRotation=Quaternion.Euler(0,0,45);
        Band(aim,0,0,8,8,"FFF8C1");
        var actionTrim=Rect("状态衬线",panel,0,0,2100,1410);q.actionTrim=actionTrim.gameObject;
        Band(actionTrim,0,-610,1230,146,"05191BD0",true);
        Band(actionTrim,0,-682,1100,2,"B48C58C9",true);
        var strip=Rect("血量 · 专注 · 盾势",panel,0,0,2100,1410);
        q.meters=strip.gameObject;
        q.healthBar=Meter(strip,-421,243,"FF8764");
        q.focusBar=Meter(strip,-177,197,"75E4FE");
        q.shieldBar=Meter(strip,35,184,"FFCB59");
        Ribbon(q,hud,strip);
        q.vitals=Words(panel,"",0,-610,1650,116,33,"ECF9EE");
        q.roster=Words(hud,"",0,671,780,44,25,"BDEADD");
        var wr=Sheet(root,"左腕",800,250,.00046f,true);q.wrist=wr;
        q.wristText=Words(wr,"",0,26,800,150,30);
        var bracelet=Node("腕带",wr);
        bracelet.localScale=Vector3.one/.00046f;
        Band(wr,0,24,865,123,"061820E3",true);
        q.wristText.transform.SetAsLastSibling();
        Tile(wr,-115,-62,197,68);Tile(wr,115,-62,197,68);
        Jade(wr,61,-175,-62,54);Jade(wr,12,55,-62,54);
        Words(wr,"行囊",-98,-62,115,65,35,"FFD597");Words(wr,"药瓶",135,-62,115,65,35,"FFD597");
        Tag(bracelet,13,new Vector3(-.053f,-.028f,0),new Vector3(.093f,.037f,.028f),"行囊");
        Tag(bracelet,59,new Vector3(.053f,-.028f,0),new Vector3(.093f,.037f,.028f),"喝药");
        wr.gameObject.SetActive(false);
        var menu=Node("行囊 · 河图",root);q.menu=menu.gameObject;
        q.panelFirst=hits.Count;
        var page=Sheet(menu,"松烟纸",1060,684,.00118f,true);
        Frontispiece(q,page,menu);
        q.armorTab=Words(page,"护具",-322,262,179,55,29,"FFDF91");
        Tag(menu,68,new Vector3(-352*.00118f,262*.00118f,0),new Vector3(.295f,.067f,.044f),"护具");
        var track=Band(page,0,103,742,6,"071D21F0");
        var fill=Band(track,0,0,742,5,"6BE7BC");
        fill.pivot=new Vector2(0,.5f);fill.anchoredPosition=new Vector2(-371,0);
        q.xpFill=fill;q.xpTrack=track.gameObject;q.xpTrack.SetActive(false);
        ArmorArt.Build(q,menu);
        q.smithTab=Words(page,"武库",383,262,179,55,29,"FFDF91");
        Tag(menu,67,new Vector3(352*.00118f,262*.00118f,0),new Vector3(.295f,.067f,.044f),"武库");
        q.ledger=Words(page,"",0,164,1000,128,30);
        q.settings=new TextMeshProUGUI[9];q.navigation=new TextMeshProUGUI[17];
        for(int j=0;j<9;j++)
        {
            int x=(j%3-1)*256,y=51-(j/3)*68;
            Tile(page,x,y,234,57);
            q.book.labels[j]=Jade(page,16+j,x-85,y,49);
            q.settings[j]=Words(page,"",x,y,232,55,32,"EBF5EC");
            q.navigation[j]=q.settings[j];
            Tag(menu,50+j,new Vector3(x*.00118f,y*.00118f,0),new Vector3(.28f,.071f,.044f),"选择");
        }
        string[] ping={"集合","危险","有发现","需要帮助"};
        for(int j=0;j<4;j++)
        {
            float x=(j-1.5f)*197;
            q.book.labels[j+9]=Jade(page,25+j,x-72,-186,46);
            q.navigation[10+j]=Words(page,ping[j],x,-186,190,64,30,"F6DB98");
            Tag(menu,60+j,new Vector3(x*.00118f,-.219f,0),new Vector3(.218f,.075f,.044f),ping[j]);
        }
        string[] utility={"职业轮盘","河图 / 翻页","问纸鸟"};
        for(int j=0;j<3;j++){
            int x=(j-1)*278;
            Tile(page,x,-267,256,58,j==1?2:0);
            q.book.labels[j+13]=Jade(page,29+j,x-91,-267,51);
            q.navigation[14+j]=Words(page,utility[j],x,-267,256,56,30,"FFDD90");
            Tag(menu,64+j,new Vector3(x*.00118f,-267*.00118f,0),new Vector3(.295f,.067f,.044f),utility[j]);
        }
        var controls=Node("握姿与步法",menu);
        q.inputTabs=controls.gameObject;
        var tabs=Sheet(controls,"手柄设置",1060,684,.00118f,true);
        tabs.GetComponent<Canvas>().sortingOrder=41;
        for(int i=0;i<2;i++)
        {
            float x=i==0?-444:444;
            Band(tabs,x,-17,112,130,"213D40");
            Band(tabs,x,47,112,3,"6BDEC7");
            var option=Words(tabs,i==0?"握姿\n回中":"滑步\n闪避",x,-17,112,118,30,"BDF5E5");
            if(i==0)q.gripTab=option;else q.stepTab=option;
            Tag(controls,69+i,new Vector3(x*.00118f,-17*.00118f,0),new Vector3(.14f,.158f,.044f),i==0?"回正武器握姿":"切换闪避位移");
        }
        for(int i=0;i<2;i++)
        {
            float x=i==0?-444:444;
            Band(tabs,x,147,132,85,"213D40");
            Band(tabs,x,189,132,3,"E7C373");
            var option=Words(tabs,i==0?"语言\nLanguage":"组队",x,147,127,78,26,"FFDF91");
            if(i==0)q.languageTab=option;else q.crewTab=option;
            Tag(controls,72+i,new Vector3(x*.00118f,147*.00118f,0),new Vector3(.155f,.102f,.044f),i==0?"语言":"组队");
        }
        q.menuFocus=Band(page,0,0,120,60,"52F5D338").GetComponent<Image>();
        q.menuFocus.gameObject.SetActive(false);
        // Project onto the actual page, not the near side of a button's
        // collider. This also gives a continuous cursor over blank margins.
        q.panelHalf=page.sizeDelta*(page.localScale.x*.5f);
        q.panelButtons=new Vector4[hits.Count-q.panelFirst];
        for(int j=0;j<q.panelButtons.Length;j++)
        {
            var button=(BoxCollider)hits[q.panelFirst+j];
            var p=button.transform.localPosition;
            var half=button.size*.5f;
            q.panelButtons[j]=new Vector4(p.x-half.x,p.y-half.y,p.x+half.x,p.y+half.y);
        }
        q.menu.SetActive(false);
        var globe=Sheet(root,"同伴标记",700,90,.0024f,false);
        q.label=Words(globe,"",0,0,700,90,48,"FFDE85",false);q.marker=globe;globe.gameObject.SetActive(false);
        q.fallen=new Transform[4];
        for(int i=0;i<4;i++){
            var r=Node("救援 "+i,root);q.fallen[i]=r;
            for(int k=0;k<4;k++)Sign(r,Vector3.zero,"＋   持武器长按 3 秒",1.48f,k*90f);
            r.gameObject.SetActive(false);
        }
        var cursor=Sheet(root,"指尖 · 交互落点",32,32,.001f,true);
        cursor.GetComponent<Canvas>().sortingOrder=75;
        var pen=Paint("Interaction cursor","Dawn/Ink");
        pen.SetInt("_Depth",8);pen.renderQueue=4020;
        var diamond=Band(cursor,0,0,19,19,"092632");
        diamond.localRotation=Quaternion.Euler(0,0,45);
        Band(diamond,0,0,14,14,"77FFE3");
        Band(diamond,0,0,9,9,"123441");
        Band(diamond,0,0,5,5,"FFF3B7");
        foreach(var graphic in cursor.GetComponentsInChildren<Image>())graphic.material=pen;
        q.pointer=cursor;cursor.gameObject.SetActive(false);
        q.bird=Node("船票",root);
        var m=new Mesh();
        m.vertices=new[]{new Vector3(0,0,.28f),new Vector3(-.34f,.096f,-.16f),new Vector3(0,-.08f,-.095f),new Vector3(.34f,.096f,-.16f),new Vector3(0,.024f,-.17f)};
        m.triangles=new[]{0,1,2,0,2,3,0,4,1,0,3,4};
        m.colors=new[]{C("FFE286"),C("FFFCDD"),C("FFE196"),C("FFFCEE"),C("C28242")};
        m.RecalculateNormals();
        q.bird.gameObject.AddComponent<MeshFilter>().sharedMesh=Save(m);
        q.bird.gameObject.AddComponent<MeshRenderer>().sharedMaterial=glow;q.bird.gameObject.SetActive(false);
    }
    [MenuItem("七灯归途/1  配置 SDK 与编译 Udon")]
    public static void Prepare()
    {
        if(!UpdateLayers.AreLayersSetup())UpdateLayers.SetupEditorLayers();
        if(!UpdateLayers.IsCollisionLayerMatrixSetup())UpdateLayers.SetupCollisionLayerMatrix();
        if(!ClientSimProjectSettingsSetup.IsUsingCorrectInputAxesSettings())
            ClientSimProjectSettingsSetup.ApplyClientSimInputAxes();
        if(!ClientSimProjectSettingsSetup.IsUsingCorrectAudioSettings()) ClientSimProjectSettingsSetup.SetAudioSettings();
        foreach(string id in new[]{"Quest","Blade","GroveFoe","Voyage","Crown","NightWatch","NightView","LanternBook","Ramble"})
        {
            string src="Assets/Dawn/Scripts/"+id;
            var script=AssetDatabase.LoadAssetAtPath<MonoScript>(src+".cs");
            var a=AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(src+".asset");
            if(a==null)
            {
                a=ScriptableObject.CreateInstance<UdonSharpProgramAsset>();a.sourceCsScript=script;
                a.ScriptVersion=UdonSharpProgramVersion.CurrentVersion;
                AssetDatabase.CreateAsset(a,src+".asset");
            }
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        UdonSharpCompilerV1.CompileSync();
        if(UdonSharpProgramAsset.AnyUdonSharpScriptHasError())throw new InvalidOperationException("UdonSharp compilation failed, generation stopped");
        Debug.Log("DAWN SDK prepared");
    }
    [MenuItem("七灯归途/2  重新生成余灯驿与七关")]
    public static void Build()
    {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Prepare();
        // Rebuilding the authored geometry must keep the binding of THIS scene.
        // Never inherit a different world from the user's active scene.
        string existingId="";
        if(File.Exists(Scene))
        {
            var old=EditorSceneManager.OpenScene(Scene);
            var pipeline=old.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<VRC.Core.PipelineManager>(true)).SingleOrDefault();
            if(pipeline)existingId=pipeline.blueprintId;
        }
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        PlayerSettings.productName="Seven Lanterns Homeward";
        var desc=Node("VRCWorld").gameObject.AddComponent<VRCSceneDescriptor>();
        desc.gameObject.AddComponent<VRC.Core.PipelineManager>().blueprintId=existingId;
        Transform spawn=Node("出生 · 余灯驿",desc.transform);spawn.position=new Vector3(0,.12f,-2.05f);
        desc.spawns=new[]{spawn};desc.RespawnHeightY=-12;
        var cam=Node("Reference Camera",desc.transform).gameObject.AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=65;cam.nearClipPlane=.035f;cam.farClipPlane=185;
        desc.ReferenceCamera=cam.gameObject;
        var lamp=Node("斜阳").gameObject.AddComponent<Light>();lamp.type=LightType.Directional;
        lamp.color=C("FFE4BC");lamp.intensity=1.12f;lamp.transform.rotation=Quaternion.Euler(49,147,0);
        RenderSettings.sun=lamp; RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=C("8AABA6");
        sequence=0;hits.Clear();labels.Clear();keys.Clear();stillMarks.Clear();stillWords.Clear();stillRegions.Clear();
        DawnLettering.Prepare();
        lit=Paint("Cedar","Dawn/Painted Cedar");glow=Paint("Sunlight","Dawn/Painted Cedar");glow.SetFloat("_Lit",0);
        ink=Paint("Plaques","Dawn/Ink");overlay=Paint("Guidance","Dawn/Ink");overlay.SetInt("_Depth",8);
        veil=Paint("Vignette","Dawn/Ink");veil.SetInt("_Depth",8);veil.SetFloat("_Fade",1);
        RenderSettings.skybox=Paint("Evening Sky","Dawn/Last sun");
        var q=Node("归船 · Quest").gameObject.AddUdonSharpComponent<Quest>();
        q.blade=Node("引灯者 · Blade").gameObject.AddUdonSharpComponent<Blade>();
        q.camp=Node("零 · 余灯驿");q.grove=Node("壹 · 苔铃林庭");q.parts=new GameObject[30];
        q.foes=new GroveFoe[8];q.mapMarks=new GameObject[7];
        var v=Node("航行 · Voyage").gameObject.AddUdonSharpComponent<Voyage>();
        q.v=v;v.q=q;
        v.roots=new Transform[6];v.parts=new GameObject[216];v.keeps=new GameObject[24];v.foes=new Crown[4];
        string[] areas={"贰 · 风蚀石峡","叁 · 沉潮回廊","肆 · 赤炉铸城","伍 · 镜月行馆","陆 · 雷冠高塔","柒 · 归灯圣所"};
        for(int i=0;i<areas.Length;i++)v.roots[i]=Node(areas[i]);
        NightCast(q);
        Lacquer();
        DawnSurfaces.Bind();
        DawnAtelier.Begin();
        carvings=new List<Mesh>();
        try
        {
        Places.Build(q);Interface(q);Chorus(q);
        BladeArt.Build(q);BladeSockets.Bake(q.blade);BuildCompanions(q.blade);FoeArt.Build(q);q.blade.q=q;
        BladeArt.StyleEffects(q.blade);
        Glades(q);
        AssetDatabase.StartAssetEditing();
        try
        {
            Places.GreatJourney(q);
            Places.Sailing(q);
        }
        finally {AssetDatabase.StopAssetEditing();}
        Scores(q);
        CrownArt.Build(q);
        CarveNight(q);
        BasinCast(q,false);
        PierArrivals.Build(q,desc);
        FlushCarvings();
        }
        finally {carvings=null;}
        DawnAtelier.Assemble(q);
        LanternSculpt.Apply(q);
        LanternShade.Apply(q,true);
        AtlasFold(q);
        DawnSpatial.Setup(scene);
        EngraveAll(q);
        foreach(var isle in v.roots)isle.gameObject.SetActive(false);
        q.targets=hits.ToArray();q.labels=labels.ToArray();q.codes=keys.ToArray();
        BindLanguages(q);
        foreach(int i in new[]{0,1,4,6,9,11,13,15,18,22,23,24,29})if(q.parts[i])q.parts[i].SetActive(false);
        BakeFooting(q);
        q.grove.gameObject.SetActive(false);
        q.bridge.localRotation=Quaternion.Euler(90,0,0);
        foreach(var b in Object.FindObjectsOfType<UdonSharpBehaviour>(true))
        {
            UdonSharpEditorUtility.CopyProxyToUdon(b);
            EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(b));
        }
        AssignStations(desc);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Scene)) throw new Exception("Unable to save");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("DAWN BUILT "+sequence+" meshes · "+hits.Count+" interactions");
        if(!Application.isBatchMode) Selection.activeGameObject=desc.gameObject;
    }
}
