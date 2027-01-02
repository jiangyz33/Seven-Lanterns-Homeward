using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Udon;
using UdonSharpEditor;
using VRC.SDK3.Components;
using Object=UnityEngine.Object;

public static class DawnReview
{
    public static void Rebuild()
    {
        Forge.Build();
        Inspect();
    }

    [MenuItem("七灯归途/3  验证关卡与战斗")]
    public static void Inspect()=>Validate(true);
    // A release check must be able to run without replacing the screenshots
    // used in published comparison books.
    public static void CheckSaved()=>Validate(false);
    static void Validate(bool capture)
    {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var s=EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        if(!q || !q.blade || !q.bridge || q.foes.Length!=8 || q.parts.Length<30 ||
            !q.parts.All(x=>x) || !q.targets.All(x=>x) || q.targets.Length!=q.labels.Length)
            throw new Exception("Missing world bindings");
        foreach(var b in Object.FindObjectsOfType<UdonBehaviour>(true))
            if(b.ProgramSize<=0) throw new Exception(b.name+" program is empty");
        for(int i=1;i<=45;i++) if(!q.codes.Contains(i))throw new Exception("Missing interaction "+i);
        if(UdonSharp.UdonSharpProgramAsset.AnyUdonSharpScriptHasError())throw new Exception("UdonSharp compilation failed");
        DawnComfort.Inspect(s);
        DawnAtelier.Check(q);
        LanternSculpt.Verify(q);
        LanternShade.Apply(q,false);
        Debug.Log("DAWN references OK, "+q.targets.Length+" tags / scene "+s.name);
        if(capture && Application.isBatchMode && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null) Shots(q);
        NightProof.Check(q);
        BladeSockets.Check(q.blade);GripProof.Check(q);ClockProof.Check(q);PointerProof.Check(q);
        BladeProof.Check(q);FoeProof.Check(q);PathProof.Check(q);
        ArmProof.Check(q);CrownProof.Check(q);TierProof.Check(q);LockerProof.Check(q);ArmorArt.Verify(q);GrowthProof.Check(q);IsleProof.Check(q);SecretProof.Check(q);
        ThicketProof.CheckFights(q);
        WispProof.Check(q);
        FloodProof.Check(q.ramble.land);
        PierProof.Check(q);PierArrivals.Check(q);
        LocaleProof.Check(q);
        Debug.Log("DAWN verified");
    }
    private static void Shots(Quest q)
    {
        Directory.CreateDirectory("Docs/Preview");
        ArsenalGallery.Render(q);
        var go=new GameObject("Framing");
        var cam=go.AddComponent<Camera>();cam.enabled=false;
        var rt=new RenderTexture(1440,810,24){antiAliasing=4};cam.targetTexture=rt;
        cam.nearClipPlane=.045f;cam.farClipPlane=180;
        var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        q.hud.gameObject.SetActive(false);
        void Shot(string name,Vector3 from,Vector3 at,float fov=62)
        {
            cam.transform.position=from;cam.transform.LookAt(at);cam.fieldOfView=fov;
            Canvas.ForceUpdateCanvases();
            DawnAtelier.Settle(q);
            cam.Render();RenderTexture.active=rt;
            t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();RenderTexture.active=null;
            File.WriteAllBytes("Docs/Preview/"+name+".jpg",t.EncodeToJPG(92));
        }
        Shot("Camp",new Vector3(-2.5f,1.77f,-5),new Vector3(0,2.6f,5.9f),57);
        Shot("Foyer",new Vector3(0,1.7f,0),new Vector3(0,1.83f,7));
        Shot("AtelierWheel",new Vector3(3.061f,1.643f,9.021f),new Vector3(3.609f,1.26f,10.62f),43);
        Shot("AtelierFire",new Vector3(1.046f,1.147f,3.58f),new Vector3(0,.946f,6.17f),53);
        Shot("AtelierArmory",new Vector3(6.42f,1.47f,8.47f),new Vector3(6.669f,1.209f,10.65f),48);
        Shot("AtelierRest",new Vector3(.89f,1.41f,5.73f),new Vector3(3.76f,1.247f,7.44f),57);
        Shot("Lanterns",new Vector3(.5f,1.8f,9.8f),new Vector3(0,1.96f,16.68f));
        q.grove.gameObject.SetActive(true);q.camp.gameObject.SetActive(false);
        foreach(var f in q.foes)f.rig.SetActive(true);
        Shot("Arrival",new Vector3(0,1.7f,60),new Vector3(0,2.3f,69));
        Shot("Pitch",new Vector3(0,1.7f,69),new Vector3(0,3,81));
        Shot("Hollow",new Vector3(-8,1.57f,71),new Vector3(-13,1.47f,75));
        Shot("Bridge",new Vector3(-.9f,2.2f,90),new Vector3(0,2,81));
        Shot("Under",new Vector3(-.5f,-2.35f,73),new Vector3(0,-2.42f,80));
        Shot("AtelierSpring",new Vector3(14.84f,1.824f,94.392f),new Vector3(15.67f,1.014f,95.88f),51);
        Shot("Hart",new Vector3(13,1.53f,107),new Vector3(14,2.36f,114),50);
        Shot("Grove",new Vector3(9.4f,2.54f,108),new Vector3(14,2.61f,114),60);
        q.grove.gameObject.SetActive(false);
        for(int c=2;c<=7;c++)
        {
            var root=q.v.roots[c-2];
            root.gameObject.SetActive(true);
            Vector3 org=root.position;
            foreach(var f in q.v.foes)f.DisplayForm(c);
            Shot("Land"+c,org+new Vector3(-1.4f,1.77f,1),org+new Vector3(.5f,2.4f,15),63);
            if(c<=3){
                Shot("Chime"+c,org+new Vector3(-4.94f,1.63f,10.02f),org+new Vector3(-4.8f,2.38f,17.4f),42);
                var prize=q.chimePrizes[c-2];
                prize.gameObject.SetActive(true);
                for(int j=0;j<3;j++)q.chimeLights[4*(c-2)+j].SetActive(true);
                Shot("Song"+c,org+new Vector3(-2.8f,1.66f,9.07f),org+new Vector3(-4.8f,3.41f,17.4f),47);
                prize.gameObject.SetActive(false);
                for(int j=0;j<3;j++)q.chimeLights[4*(c-2)+j].SetActive(false);
            }
            if(c==3)Shot("AtelierSea",org+new Vector3(1.57f,1.47f,7.945f),org+new Vector3(5.44f,1.02f,10.4f),49);
            if(c==2)Shot("AtelierCanyon",org+new Vector3(6.75f,1.68f,28.43f),org+new Vector3(19.2f,2.6f,36.7f),64);
            if(c==7)Shot("AtelierMoon",org+new Vector3(2.55f,1.66f,95.14f),org+new Vector3(0,7.2f,113.26f),58);
            Shot("Vista"+c,org+new Vector3(1.9f,3.8f,24),org+new Vector3(0,1.48f,39),65);
            Shot("Boss"+c,org+new Vector3(-1.65f,1.62f,83.9f),org+new Vector3(0,2.05f,90),52);
            if(c==7){
                // Contact geometry posed in the actual courtyard. The first-person
                // snapshots in DawnPlay.Duels come from a live ClientSim round.
                var boss=q.v.foes[3];
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var centerDeck=org+new Vector3(0,0,90);
                var ids=new[]{18,15,16,17,19};
                void SetBoss(string key,object x){typeof(Crown).GetField(key,flags).SetValue(boss,x);}
                SetBoss("region",7);SetBoss("origin",centerDeck);SetBoss("heading",Vector3.back);
                SetBoss("duration",1.6f);SetBoss("hp",2800);SetBoss("cap",2800);SetBoss("stanceMax",248);SetBoss("posture",248);
                for(int i=0;i<5;i++){
                    q.v.eclipseActs[i].SetActive(true);
                    SetBoss("act",i);SetBoss("move",ids[i]);SetBoss("target",centerDeck+Vector3.back*3);
                    var eye=centerDeck+new Vector3(i==0?-3.5f:i==2?5f:1.6f,i==4?3.44f:i==1?5:i==3?7.55f:3.61f,i==4?-10:-11);
                    var aim=centerDeck+Vector3.up*(i==4?3.36f:1.5f);
                    for(int p=0;p<2;p++){
                        SetBoss("elapsed",p==0?-.54f:.15f);
                        typeof(Crown).GetMethod("DrawFinale",flags).Invoke(boss,null);
                        typeof(Crown).GetMethod("DrawRig",flags).Invoke(boss,new object[]{p==0?.66f:1f,eye});
                        boss.gauge.gameObject.SetActive(false);
                        Shot((p==0?"Overture":"Break")+ids[i],eye,aim,62);
                    }
                    q.v.eclipseActs[i].SetActive(false);
                }
                SetBoss("region",0);SetBoss("act",0);SetBoss("move",0);
                boss.DisplayForm(7);
            }
            var vantage=new[]{new Vector3(-20,5.4f,47),new Vector3(-20.2f,5.1f,44),new Vector3(-16,5.3f,48),
                new Vector3(-5.2f,1.68f,45.5f),new Vector3(-8.88f,4.47f,46.7f),new Vector3(0,7.7f,31)};
            var view=new[]{new Vector3(-3,1.35f,48),new Vector3(-4.9f,3.5f,48.6f),new Vector3(1,.9f,46),
                new Vector3(.6f,1.75f,49.6f),new Vector3(.65f,1.51f,47.8f),new Vector3(-1,1.4f,48)};
            int offset=(c-2)*36;
            var previewState=new System.Collections.Generic.Dictionary<GameObject,bool>();
            void Stage(int k,bool on){
                var o=q.v.parts[offset+k];previewState[o]=o.activeSelf;o.SetActive(on);
            }
            if(c==2){Stage(16,false);Stage(13,true);}
            if(c==3){Stage(18,false);Stage(13,true);}
            if(c==6){Stage(11,false);Stage(18,false);Stage(12,true);Stage(13,true);Stage(14,true);}
            Shot("Route"+c,org+vantage[c-2],org+view[c-2],67);
            foreach(var pair in previewState)pair.Key.SetActive(pair.Value);
            var cave=q.v.coves[c-2];cave.SetActive(true);
            var center=cave.transform.position;
            var from=new[]{new Vector3(-3.13f,5.85f,1.77f),new Vector3(.34f,2.88f,.11f),
                new Vector3(-.4f,4.43f,4.91f),new Vector3(.31f,2.87f,3.96f),
                new Vector3(-1.36f,2.84f,1.1f),new Vector3(.1f,8.77f,1.67f)};
            var focus=new[]{new Vector3(1,1,9),new Vector3(.05f,2.4f,9),new Vector3(.05f,2.1f,11),
                new Vector3(0,1.8f,10),new Vector3(0,4.36f,14),new Vector3(0,2.2f,10.86f)};
            int h=(c-2)*10;
            if(c==4)q.v.props[h+3].SetActive(false);
            if(c==6)for(int k=0;k<3;k++)q.v.props[h+2+k].transform.localRotation=Quaternion.Euler(0,0,k==1?-90:90);
            Shot("Cove"+c,center+from[c-2],center+focus[c-2],68);
            if(c==4)q.v.props[h+3].SetActive(true);
            if(c==6)for(int k=0;k<3;k++)q.v.props[h+2+k].transform.localRotation=Quaternion.identity;
            cave.SetActive(false);
            root.gameObject.SetActive(false);
        }
        foreach(var f in q.v.foes)f.DisplayForm(0);
        q.hud.gameObject.SetActive(true);q.camp.gameObject.SetActive(true);
        foreach(var f in q.foes) f.rig.SetActive(f.id==0 || f.id==6);
        cam.targetTexture=null;rt.Release();Object.DestroyImmediate(t);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);
    }
}
