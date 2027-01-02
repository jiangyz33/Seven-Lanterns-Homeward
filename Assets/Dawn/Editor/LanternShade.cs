using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

// An unlit footprint between the receiver and attack indicators. It follows
// the existing actor hierarchy. There is no component to simulate or sync.
internal static class LanternShade
{
    internal const string Label="落影";
    const string ShaderName="Dawn/Soft Footfall";
    static readonly string[] Names={"ContactStep","ContactLoft","ContactBase"};
    static readonly Vector4[] Ink={
        new Vector4(.40f,.32f,.254f,1),
        new Vector4(.315f,.044f,0,.83f),
        new Vector4(.555f,.132f,0,.9f)
    };

    static Material Palette(int brush,bool create)
    {
        string path=Forge.PathRoot+Names[brush]+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m&&create)
        {
            var shader=Shader.Find(ShaderName);
            if(!shader||!shader.isSupported)throw new InvalidDataException(ShaderName);
            m=new Material(shader){name=Names[brush],enableInstancing=true};
            m.SetVector("_Ink",Ink[brush]);AssetDatabase.CreateAsset(m,path);
        }
        if(!m||m.shader.name!=ShaderName||m.GetVector("_Ink")!=Ink[brush]||!m.enableInstancing)
            throw new InvalidDataException("Contact material "+Names[brush]);
        return m;
    }

    static int Shape(string key,out V size,out V offset)
    {
        int brush=0;
        float x=1.86f,z=1.6f,forward=.071f;
        if(key[0]=='N')
        {
            // Five slots are reused by the seven species. They share a
            // diffuse footprint, at deck height even during a crossing.
            brush=1;x=2.34f;z=1.9f;forward=0;
        }
        else if(key[0]=='B')
        {
            switch(key)
            {
                case "B2":x=3.63f;z=3.29f;forward=.65f;break;
                case "B3":brush=1;x=4.1f;z=3.5f;forward=0;break;
                case "B4":brush=2;x=5.48f;z=4.53f;forward=0;break;
                case "B5":x=1.94f;z=2.23f;break;
                case "B6":x=3.4f;z=2.34f;break;
                case "B7":x=2.24f;z=2;break;
                default:throw new InvalidDataException(key);
            }
        }
        else if(key.Length==3&&key[0]=='S')
        {
            if(key[2]=='2'){x=2.58f;z=2.14f;}
            else if(key=="S30"){brush=2;x=3.44f;z=2.04f;}
            else if(key=="S40"||key=="S41"){brush=2;x=2.25f;z=2.02f;}
            else if(key=="S51"){brush=2;x=1.73f;z=2.2f;forward=-.13f;}
            else if(key[2]=='1'){brush=1;x=2.2f;z=1.81f;forward=0;}
        }
        else throw new InvalidDataException(key);
        size=new V(x,z,1);offset=new V(0,.027f,forward);return brush;
    }

    internal static GameObject Quad(string key,Transform parent,bool create)
    {
        int brush=Shape(key,out var size,out var offset);
        var mat=Palette(brush,create);
        var t=parent.Find(Label);
        var turn=Quaternion.Euler(90,0,0);
        if(!t&&create)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            t=g.transform;g.name=Label;t.SetParent(parent,false);
            t.localRotation=turn;t.localPosition=offset;t.localScale=size;
            var r=g.GetComponent<MeshRenderer>();
            r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        }
        if(!t || !t.gameObject.activeSelf || t.localPosition!=offset || t.localScale!=size ||
           Quaternion.Angle(t.localRotation,turn)>.04f || t.GetComponent<Collider>())
            throw new InvalidDataException("Footprint transform "+key);
        var renderer=t.GetComponent<MeshRenderer>();
        var filter=t.GetComponent<MeshFilter>();
        if(!filter||!filter.sharedMesh||filter.sharedMesh.vertexCount!=4||filter.sharedMesh.GetIndexCount(0)!=6||
           !renderer||!renderer.enabled||renderer.sharedMaterial!=mat||renderer.shadowCastingMode!=ShadowCastingMode.Off)
            throw new InvalidDataException("Footprint surface "+key);
        return t.gameObject;
    }

    public static void Apply(Quest q,bool create)
    {
        int count=0;
        for(int c=2;c<=7;c++)
        for(int j=0;j<4;j++)
        {
            string key=j==3?"B"+c:"S"+c+j;
            Quad(key,q.v.foes[j].models[c-2],create);count++;
        }
        var masks=q.watch.view.roots;
        for(int i=0;i<masks.Length;i++){Quad("N",masks[i],create);count++;}
        int found=0;
        foreach(var r in Object.FindObjectsOfType<MeshRenderer>(true))
            if(r.name==Label)found++;
        if(count!=29||found!=count)throw new InvalidDataException("Footprint count "+found);
        Debug.Log($"SCULPT FOOTFALL PASS anchors={count} sentries=24 masks={masks.Length} colliders=0");
    }

    // Incremental migration for an already bound scene, without rebuilding
    // the rest of the map or changing its PipelineManager.
    public static void Install()
    {
        var q=LanternStudio.Open();
        LanternSculpt.Verify(q);
        Apply(q,true);AssetDatabase.SaveAssets();
        var scene=q.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Save footprints");
        Apply(LanternStudio.Open(),false);
    }

    // This check needs only the saved scene. Render the real receiver through
    // a batch-only camera, below all damage indicators and without the suit.
    public static void Levels()
    {
        var q=LanternStudio.Open();
        Apply(q,false);
        const int pixels=256, shadeLayer=31;
        var camera=new GameObject("Footfall test").AddComponent<Camera>();
        camera.enabled=false;
        camera.orthographic=true;
        camera.orthographicSize=3.3f;
        camera.nearClipPlane=.01f;camera.farClipPlane=6;
        camera.allowHDR=false;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.white;
        camera.cullingMask=1<<shadeLayer;
        camera.transform.rotation=Quaternion.Euler(90,0,0);
        var target=new RenderTexture(pixels,pixels,16,RenderTextureFormat.ARGB32);
        var cpu=new Texture2D(pixels,pixels,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        bool shaderMode=ShaderUtil.allowAsyncCompilation;
        int normal=0, clear=0, feet=0, blend=0;
        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            camera.targetTexture=target;
            var log=new System.Text.StringBuilder("Key,RootY,Normal,HalfFade,Folded,Collapsed,Hidden\n");
            int Sample()
            {
                camera.Render();RenderTexture.active=target;
                cpu.ReadPixels(new Rect(0,0,pixels,pixels),0,0,false);
                int light=0;
                foreach(var c in cpu.GetPixels32())light+=255-c.r;
                return light;
            }
            void Check(Transform parent,string key,Transform rig,V pivot)
            {
                var plate=Quad(key,parent,false);
                if(!plate.activeInHierarchy)throw new InvalidDataException("Parked "+key);
                var layer=plate.layer;plate.layer=shadeLayer;
                camera.transform.position=parent.position+V.up*4;
                var start=rig.localPosition;var scale=rig.localScale;
                bool moving=rig==parent;
                int Pose(float size)
                {
                    rig.localScale=scale*size;
                    rig.localPosition=start+pivot*(1-size);
                    int ink=Sample();
                    if(!moving && Mathf.Abs(plate.transform.position.y-(parent.position.y+.027f))>.0002f)
                        throw new InvalidDataException("Night deck "+key);
                    return ink;
                }
                int ink=Pose(1),transition=Pose(.999f),pass=Pose(.98f),gone=Pose(0);
                parent.gameObject.SetActive(false);
                int hidden=Sample();
                parent.gameObject.SetActive(true);
                plate.layer=layer;rig.localPosition=start;rig.localScale=scale;
                if(ink<3000||hidden!=0)throw new InvalidDataException("Visibility "+key+" "+ink+"/"+hidden);
                normal++;
                if(moving)
                {
                    if(transition>=ink*.84f||transition<=ink*.2f||pass!=0||gone!=0)
                        throw new InvalidDataException($"Fold shade {key} {ink}/{transition}/{pass}/{gone}");
                    blend++;clear+=2;
                }
                else
                {
                    if(transition!=ink||pass!=ink||gone!=ink)throw new InvalidDataException("Deck shadow shifted "+key);
                    feet+=3;
                }
                log.AppendLine(FormattableString.Invariant($"{key},{parent.position.y:F4},{ink},{transition},{pass},{gone},{hidden}"));
            }
            for(int c=2;c<=7;c++)
            {
                for(int j=0;j<4;j++)
                {
                    var f=q.v.foes[j];f.DisplayForm(c);
                    var rig=f.models[c-2];
                    Check(rig,j==3?"B"+c:"S"+c+j,rig,f.torso[c-2].localPosition);
                    f.DisplayForm(0);
                }
            }
            var view=q.watch.view;
            for(int i=0;i<view.roots.Length;i++)
            {
                var root=view.roots[i];
                root.gameObject.SetActive(true);root.position=q.watch.pier;
                root.localRotation=Quaternion.Euler(0,32*i,0);
                Check(root,"Nslot"+i,view.rigs[i],V.up*1.4f);
                root.gameObject.SetActive(false);
            }
            if(normal!=29||blend!=24||clear!=48||feet!=15)throw new InvalidDataException("Foot tests");
            Directory.CreateDirectory(LanternStudio.Home);
            File.WriteAllText(LanternStudio.Home+"Footfall.csv",log.ToString(),new System.Text.UTF8Encoding(false));
            Debug.Log($"SCULPT FLOOR PASS roots={normal} fading={blend} clear={clear} deckFixed={feet} hidden={normal}");
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation=shaderMode;
            RenderTexture.active=previous;camera.targetTexture=null;
            target.Release();
            Object.DestroyImmediate(target);Object.DestroyImmediate(cpu);Object.DestroyImmediate(camera.gameObject);
        }
    }
}
