using TMPro;
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common;
using VRC.SDK3.ClientSim;
using VRC.SDK3.Persistence;
using Object=UnityEngine.Object;

// Batch-only integration test. Run a separate, disposable scene so that
// ClientSim's per-scene PlayerData never touches the author's Homeward save.
[InitializeOnLoad]
public static partial class DawnPlay
{
    const string Key="DawnPlay.session";
    static double deadline;
    static int step;
    static float wait;
    static UdonBehaviour quest, blade;
    static VRCPlayerApi player;
    static bool finished;
    static DawnPlay()
    {
        if(!Application.isBatchMode || SessionState.GetString(Key,"")=="")return;
        EditorApplication.playModeStateChanged+=Change;
        EditorApplication.update+=Frame;
        deadline=EditorApplication.timeSinceStartup+(SessionState.GetBool(Key+".duels",false)?1500:290);
    }
    public static void Duels()
    {
        SessionState.SetBool(Key+".duels",true);Run();
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new Exception("Use batch mode");
        string path="Assets/Dawn/World/PlayProbe"+DateTime.UtcNow.Ticks+".unity";
        if(!AssetDatabase.CopyAsset(Forge.Scene,path))throw new Exception("Copy failed");
        EditorSceneManager.OpenScene(path);
        SessionState.SetString(Key,path);SessionState.SetInt(Key+".ok",1);
        EditorApplication.EnterPlaymode();
    }
    static void Change(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode)return;
        string path=SessionState.GetString(Key,"");
        if(path.StartsWith("Assets/Dawn/World/PlayProbe") && path.EndsWith(".unity"))
        {
            if(AnotherPass(path))return;
            EditorSceneManager.OpenScene(Forge.Scene);
            AssetDatabase.DeleteAsset(path);
        }
        SessionState.EraseString(Key);
        EditorApplication.Exit(SessionState.GetInt(Key+".ok",1));
    }
    static void End(bool ok,string reason)
    {
        finished=true;CloseReel();
        if(ok) Debug.Log("DAWN CLIENTSIM PASS "+reason);
        else Debug.LogError("DAWN CLIENTSIM STOP at "+step+" · "+reason);
        SessionState.SetInt(Key+".ok",ok?0:1);
        EditorApplication.ExitPlaymode();
    }
    static void Assert(bool ok,string reason)
    {
        if(!ok)throw new Exception(reason);
    }
    static int State()=>quest.GetProgramVariable<int>("state");
    static void Has(int bits)=>Assert((State()&bits)==bits,"expected "+bits+", got "+State()+" / "+quest.GetProgramVariable<TextMeshProUGUI>("note").text);
    static void Port(float x,float z,float y=0f)
    {
        player.TeleportTo(new Vector3(x,y+.07f,z),Quaternion.identity);
    }
    static string[] Symbols(UdonBehaviour u) => ((VRC.Udon.Common.Interfaces.IUdonProgram)typeof(UdonBehaviour).GetField("_program",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(u)).SymbolTable.GetSymbols().ToArray();
    static void Use(int n,bool slash=false)
    {
        var ids=quest.GetProgramVariable<int[]>("codes");
        var targets=quest.GetProgramVariable<Collider[]>("targets");
        Vector3 from=player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        Physics.SyncTransforms();
        var target=Enumerable.Range(0,ids.Length).Where(j=>ids[j]==n && targets[j].gameObject.activeInHierarchy)
            .OrderBy(j=>Vector3.Distance(from,targets[j].bounds.center)).FirstOrDefault();
        Assert(ids[target]==n,"inactive target "+n);
        var d=(targets[target].bounds.center-from).normalized;
        if(n>=50 && n<=73 && n!=59){
            var menu=quest.GetProgramVariable<GameObject>("menu");
            var buttons=Physics.RaycastAll(from,d,4.4f,1<<28,QueryTriggerInteraction.Collide)
                .Where(r=>r.collider.transform.IsChildOf(menu.transform)).OrderBy(r=>r.distance).ToArray();
            Assert(buttons.Length>0 && buttons[0].collider==targets[target],"unreachable menu item "+n);
            if(Physics.Raycast(from,d,out var world,4.4f,1<<28,QueryTriggerInteraction.Collide)&&world.collider!=targets[target])
                Debug.Log("DAWN overlay hit "+n+" through "+world.collider.name);
        }
        else Assert(Physics.Raycast(from,d,out var hit,4.4f,1<<28,QueryTriggerInteraction.Collide)&&hit.collider==targets[target],
               "bad sightline "+n+" from "+from+" got "+hit.collider);
        foreach(var sym in Symbols(quest)) {if(sym.Contains("_origin__param"))quest.SetProgramVariable(sym,from);if(sym.Contains("_dir__param"))quest.SetProgramVariable(sym,d);if(sym.Contains("_slash__param"))quest.SetProgramVariable(sym,slash);}
        quest.RunProgram("__0_Use");
        Debug.Log("DAWN use "+n+" @ "+from+" / "+State());
    }
    // Attack, counter and spend charges using the same Udon events as a player.
    // Repositioning is scripted. No writes to health, focus, poise or AI state.
    static float release, nextSwing, lastPort;
    static int dodged=-1, attacks;
    static bool phaseTwo;
    static UdonBehaviour boss;
    static bool Duel()
    {
        if(!boss)boss=Object.FindObjectsOfType<UdonBehaviour>().First(b=>b.name.EndsWith("· 6"));
        int hp=boss.GetProgramVariable<int>("life");
        if(hp<=0)
        {
            Assert(phaseTwo,"second phase never reached");
            Debug.Log("DAWN duel PASS life=0, followup attack inputs="+attacks+" player hp="+blade.GetProgramVariable<float>("hp"));
            return true;
        }
        Assert(!quest.GetProgramVariable<bool>("dead") && player.GetPosition().z>103,
            $"lost duel at {hp} pos={player.GetPosition():F3} hp={HeroFloat("hp")} wipe={QI("wipe")} step={GripFlag("stepping")}");
        float now=Time.time;
        if(hp<=645 && !phaseTwo)
        {
            phaseTwo=true;
            Debug.Log("DAWN second phase triggered at "+hp+" player hp="+blade.GetProgramVariable<float>("hp"));
        }
        int action=boss.GetProgramVariable<int>("move");
        int serial=boss.GetProgramVariable<int>("serial");
        double eta=boss.GetProgramVariable<double>("deadline")-Networking.GetServerTimeInSeconds();
        if(action>=2 && action<=4 && eta<.152 && eta>.036 && dodged!=serial)
        {
            dodged=serial;
            Button("_inputJump",true);Button("_inputJump",false);
        }
        if(blade.GetProgramVariable<float>("hp")<55 && blade.GetProgramVariable<int>("bottles")>0)
            blade.SendCustomEvent("Heal");
        Vector3 spot=boss.transform.position;
        float z=Mathf.Max(103.86f,spot.z-2.29f);
        // Do not overlap a scripted reposition with a physical player step.
        if(GripFlag("stepping"))return false;
        if((new Vector3(spot.x,0,z)-player.GetPosition()).sqrMagnitude>1 && now-lastPort>.4f &&
            !(action==4 && eta<.24 && eta>-.24))
        {
            Port(spot.x,z);lastPort=now;return false;
        }
        if(release>0)
        {
            if(now<release)return false;
            Button("_inputUse",false);
            release=0;nextSwing=now+.70f;attacks++;return false;
        }
        if(now<nextSwing || (action>=2 && action<=4 && eta<.22 && eta>-.06))return false;
        Button("_inputUse",true);
        if(action==6 && blade.GetProgramVariable<float>("focus")>=25)
        {
            release=now+.52f;return false;
        }
        Button("_inputUse",false);nextSwing=now+.50f;attacks++;
        return false;
    }
    static void Button(string name,bool pressed)
    {
        blade.RunInputEvent(name,new UdonInputEventArgs(pressed,HandType.RIGHT));
    }
    static void Photo(string name,float pitch=0)
    {
        var eye=player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        var g=new GameObject("Capture");
        var camera=g.AddComponent<Camera>();camera.enabled=false;
        camera.cullingMask=1; // Just the authored scene and in-world HUD. Skip ClientSim's InternalUI.
        camera.transform.SetPositionAndRotation(eye.position,eye.rotation*Quaternion.Euler(pitch,0,0));
        camera.fieldOfView=67;camera.nearClipPlane=.035f;camera.farClipPlane=185;
        var rt=new RenderTexture(1600,900,24){antiAliasing=4};
        camera.targetTexture=rt;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        Canvas.ForceUpdateCanvases();camera.Render();
        RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
        RenderTexture.active=old;camera.targetTexture=null;rt.Release();
        // The field guide uses selected frames. A random close-range lunge
        // during a test must not replace the illustrations in the guide.
        string folder="Docs/Preview";
        if(name.StartsWith("Boarding",StringComparison.Ordinal) && File.Exists(Path.Combine(folder,name+".jpg")))
            folder="Logs/Nightwatch/Capture";
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder,name+".jpg"),tex.EncodeToJPG(94));
        Object.Destroy(g);Object.Destroy(tex);Object.Destroy(rt);
    }
    static UdonBehaviour dummy;
    static bool OnBeat(int move,float before)
    {
        double left=dummy.GetProgramVariable<double>("deadline")-Networking.GetServerTimeInSeconds();
        return dummy.GetProgramVariable<int>("move")==move && left>before-.05 && left<before+.035;
    }
    static void Frame()
    {
        if(EditorApplication.timeSinceStartup>deadline){Debug.LogError("DAWN CLIENTSIM timeout");EditorApplication.Exit(2);return;}
        if(snapshots!=null && !finished)
        {
            try{GrabPicture();}
            catch(Exception ex){Time.captureFramerate=0;End(false,ex.ToString());return;}
        }
        if(!EditorApplication.isPlaying || finished || Time.time<wait || Time.time<3)return;
        try
        {
            wait=Time.time+.42f;
            switch(step){
            case 0:
                if(!ClientSimMain.HasInstance() || Networking.LocalPlayer==null)return;
                player=Networking.LocalPlayer;
                var all=Object.FindObjectsOfType<UdonBehaviour>();
                quest=all.First(b=>b.name.Contains("Quest"));blade=all.First(b=>b.name.Contains("Blade"));
                dummy=all.First(b=>b.name.EndsWith("· 0"));
                if(SessionState.GetBool(Key+".languages",false)){BeginLanguages();return;}
                if(quest.GetProgramVariable<int>("pick")==72 && !SessionState.GetBool(Key+".pier",false))
                {
                    Use(50);return;
                }
                Debug.Log("DAWN live player "+player.playerId+" at "+player.GetPosition());
                Debug.Log("DAWN objective "+quest.GetProgramVariable<TextMeshProUGUI>("objective").text+" / "+quest.GetProgramVariable<TextMeshProUGUI>("note").text);
                if(SessionState.GetBool(Key+".pier",false)){DepartForPier(all);return;}
                if(SessionState.GetBool(Key+".lakeCamera",false)){BeginCruise(all);return;}
                if(SessionState.GetInt(Key+".night",0)!=0){BeginNight(all);step=105;return;}
                OpenReel();
                if(snapshots!=null)deadline=EditorApplication.timeSinceStartup+720;
                if(SessionState.GetBool(Key+".palette",false)){StartArt(all);step=106;return;}
                if(SessionState.GetBool(Key+".captains",false)){MeetCaptains(all);step=111;return;}
                if(SessionState.GetBool(Key+".duels",false)){BeginDuels(all);step=101;return;}
                if(SessionState.GetBool(Key+".tour",false)){BeginTour(all);step=100;return;}
                if(SessionState.GetBool(Key+".grip",false)){BeginGrip();step=102;return;}
                if(SessionState.GetBool(Key+".lesson",false)){BeginLesson();step=103;return;}
                if(SessionState.GetBool(Key+".pair",false)){BeginPeerTest();step=104;return;}
                if(SessionState.GetBool(Key+".lobby",false)){BeginLobby(all);step=110;return;}
                Photo("Start");Port(0,3);break;
            case 100: TourStep();return;
            case 101: DuelStep();return;
            case 102: GripStep();return;
            case 103: LessonStep();return;
            case 104: PeerStep();return;
            case 105: NightStep();return;
            case 106: BrushStep();return;
            case 107: PierStep();return;
            case 108: LanguageStep();return;
            case 109: ShootLake();return;
            case 110: LobbyStep();return;
            case 111: CaptainStep();return;
            case 1: Button("_inputUse",true);Button("_inputUse",false);break;
            case 2:
                Assert(quest.GetProgramVariable<TextMeshProUGUI>("note").text.Contains("纸鸟"),"bell via input");
                Port(-6,1);break;
            case 3: Use(10);break;
            case 4:
                Assert(quest.GetProgramVariable<bool>("training"),"training");
                if(!OnBeat(2,.091f)){wait=Time.time;return;}
                Button("_inputDrop",true);step=60;wait=Time.time+.147f;return;
            case 60:
                if(blade.GetProgramVariable<int>("riposte")!=3)
                {
                    if(OnBeat(2,.02f)){wait=Time.time;return;}
                    throw new Exception("parry at dummy, "+quest.GetProgramVariable<TextMeshProUGUI>("note").text);
                }
                // Impact is scheduled 42 ms after the actual parry. Wait for a
                // rendered frame after that delay, independent of the input lead.
                float parryAge=Time.time-blade.GetProgramVariable<float>("deflectAt");
                if(parryAge<.09f){wait=Time.time;return;}
                Assert(blade.GetProgramVariable<ParticleSystem[]>("scatter")[7].particleCount>0,
                    "parry sparks, age "+parryAge+", light mode "+quest.GetProgramVariable<bool>("lightFX"));
                Photo("Parry");Button("_inputDrop",false);
                Button("_inputUse",true);Button("_inputUse",false);
                Assert(blade.GetProgramVariable<int>("move")==3,"riposte after block");
                break;
            case 61:
                if(!OnBeat(2,.107f)){wait=Time.time;return;}
                Button("_inputJump",true);Button("_inputJump",false);wait=Time.time+.19f;break;
            case 62:
                Assert(blade.GetProgramVariable<int>("riposte")==4,"perfect evade");
                Assert(blade.GetProgramVariable<ParticleSystem>("evadeWind").particleCount>0,"evade breeze");
                Photo("AtelierDodge");
                Button("_inputUse",true);Button("_inputUse",false);
                Assert(blade.GetProgramVariable<int>("move")==4,"riposte after evade");
                Debug.Log("DAWN counters PASS parry + riposte / evade + chase");
                step=5;return;
            case 5: Assert(blade.GetProgramVariable<int>("steps")==1,"evade charge");Port(0,14);break;
            case 6: Use(2);wait+=.52f;break;
            case 7:Assert(quest.GetProgramVariable<bool>("playing")&&player.GetPosition().z>56,"journey");Port(-4,70);break;
            case 8:Use(23,true);break;
            case 9:Has(1|16384);Port(-13,74);break;
            case 10:Use(24);break;
            case 11:Has(2);Port(-13,76);break;
            case 12:Use(25,true);break;
            case 13:Has(4);Port(-9.41f,83.5f);break;
            case 14:Use(26,true);Port(-9,82.64f);wait+=2.48f;step=80;return;
            case 80:
                Has(8);
                var guard=Object.FindObjectsOfType<UdonBehaviour>().First(b=>b.name.EndsWith("· 3"));
                Assert(guard.GetProgramVariable<int>("move")==7,"snare "+guard.transform.position+" to "+guard.GetProgramVariable<Vector3>("to"));
                Button("_inputUse",true);Button("_inputUse",false);step=15;return;
            case 15:Has(16);Port(2.68f,85.32f);break;
            case 16:Use(28,true);wait+=2;break;
            case 17:Has(32);Port(3.48f,83.76f);break;
            case 18:Use(32);break;
            case 19:Use(34);break;
            case 20:Has(32768);Use(29);wait+=3.1f;break;
            case 21:Assert((State()&32)==0,"bridge reset");Use(33);break;
            case 22:Port(-3.39f,84.61f);break;
            case 23:Use(27,true);wait+=2;break;
            case 24:Has(128);Port(2.5f,88.06f);break;
            case 25:Use(31);break;
            case 26:Has(256);Port(2,69);break;
            case 27:Use(35);break;
            case 28:Has(65536);Use(37,true);break;
            case 29:Has(512);Port(8,90);break;
            case 30:Use(39);break;
            case 31:Has(1024);Port(14,93);break;
            case 32:Use(40);break;
            case 33:Has(2048);Port(14,100.4f);break;
            case 34:Use(41);wait+=.37f;break;
            case 35:Assert(player.GetPosition().z>104,"boss entry");Button("_inputUse",true);wait+=.19f;step=70;return;
            case 70:Button("_inputUse",false);wait=Time.time+.161f;break;
            case 71:
                Assert(blade.GetProgramVariable<int>("move")==5 && blade.GetProgramVariable<float>("focus")==75,"skill and cost");
                Photo("Skill");quest.SendCustomEvent("Die");wait+=.6f;step=36;return;
            case 36:Assert(!quest.GetProgramVariable<bool>("dead")&&player.GetPosition().z<100,"single player retry");Has(128|256|512|1024|2048);Port(14,100.4f);break;
            case 37:Use(41);wait+=.66f;break;
            case 38:Photo("Battle");Port(14,110);break;
            case 39:Use(44,true);Port(14,105.31f);wait+=1.32f;step=81;return;
            case 81:
                var stag=Object.FindObjectsOfType<UdonBehaviour>().First(b=>b.name.EndsWith("· 6"));
                Assert(stag.GetProgramVariable<int>("move")==6,"stag broke on root");
                Photo("AtelierFlank");
                ExamineShoulder(stag);
                Port(stag.transform.position.x,stag.transform.position.z-1.91f);
                step=84;return;
            case 84:
                Photo("AtelierHeart");
                var wounded=Object.FindObjectsOfType<UdonBehaviour>().First(b=>b.name.EndsWith("· 6"));
                ExamineHeart(wounded);
                Button("_inputUse",true);wait+=.23f;step=82;return;
            case 82:Button("_inputUse",false);break;
            case 83:
                var enemy=Object.FindObjectsOfType<UdonBehaviour>().First(b=>b.name.EndsWith("· 6"));
                Assert(enemy.GetProgramVariable<int>("life")<=1170,"charged strike on the exposed heart");
                Debug.Log("DAWN terrain PASS snare, extraction, charge into root, cut heart");
                step=40;return;
            case 40:if(!Duel()){wait=Time.time;return;}wait+=.42f;break;
            case 41:Has(4096);Port(14,122);break;
            case 42:Use(45);step=200;wait+=1.55f;return;
            case 200:
                Assert(QI("pick")==67 && QI("armPage")==0,"first weapon draft");
                Photo("FirstCase");Use(51);break;
            case 201:Use(65);break;
            case 202:
                CheckChoice(0,2);
                step=43;return;
            case 43:Has(8192);Assert(quest.GetProgramVariable<int>("maxHp")==110,"lamp growth");Port(18,120);break;
            case 44:Use(22);break;
            case 45:Assert(!quest.GetProgramVariable<bool>("playing"),"return");Port(9,4);break;
            case 46:Use(4);break;
            case 47:
                Assert(quest.GetProgramVariable<int>("trait")==1,"refine");
                Assert(PlayerData.GetInt(player,"ferry.edge")==1 && (PlayerData.GetInt(player,"ferry.book")&8192)!=0 &&
                    (PlayerData.GetInt(player,"ferry.path")&4096)!=0,"PlayerData");
                Port(0,14);break;
            case 48:Use(2);wait+=.48f;break;
            case 49:Has(8192|4096|128|256|32768);Assert(player.GetPosition().z>=90,"resume");
                Port(18,120);break;
            case 50:Use(22);wait+=.37f;break;
            case 51:Port(0,10.71f);break;
            case 52:Use(8);break;
            case 53:
                Assert(quest.GetProgramVariable<GameObject[]>("parts")[1].activeInHierarchy,"hatch");
                Port(1.98f,3.17f);break;
            case 54:Use(13);break;
            case 55:
                Assert(quest.GetProgramVariable<GameObject>("menu").activeSelf,"bag");
                Photo("Settings");Use(51);break;
            case 56:Assert(quest.GetProgramVariable<bool>("lightFX"),"light fx");Use(50);step=210;return;
            case 210:Use(54);break;
            case 211:Photo("Tiers");Use(55);break;
            case 212:Assert(QI("difficulty")==4,"choose ash");Use(50);break;
            case 213:Use(50);break;
            case 214:Use(55);break;
            case 215:Assert(QI("difficulty")==0 && quest.GetProgramVariable<bool>("assist"),"choose assist");Use(50);break;
            case 216:Use(51);break;
            case 217:Use(55);break;
            case 218:Assert(QI("difficulty")==1 && !quest.GetProgramVariable<bool>("assist"),"restore standard");Use(67);break;
            case 219:Use(52);break;
            case 220:Use(65);break;
            case 221:Assert(QI("pick")==67 && PlayerData.GetInt(player,"river.case0")==8466,"no second draft");
                Use(57);break;
            case 222:Use(65);break;
            case 223:Assert(PlayerData.GetInt(player,"river.case0")==8450,"restore prototype");
                Debug.Log("DAWN CASE PASS difficulty / single grant / prototype");
                Use(13);break;
            case 224:Use(68);break;
            case 225:
                Assert(QI("pick")==69 && quest.GetProgramVariable<GameObject>("armorRack").activeInHierarchy,"equipment screen");
                Assert(PlayerData.GetInt(player,"river.armor")==130,"lamp XP or duplicate payout on reentry");
                Use(52);break;
            case 226:Use(58);break;
            case 227:
                Assert(PlayerData.GetInt(player,"river.armor")==130,"locked helmet purchase");
                Use(50);break;
            case 228:Use(58);break;
            case 229:
                Assert(PlayerData.GetInt(player,"river.armor")==130+(1<<11),"level 2 helmet save");
                Photo("FirstArmor");Use(66);break;
            case 230:
                Assert(!quest.GetProgramVariable<GameObject>("armorRack").activeInHierarchy,"rack dismissed");
                Debug.Log("DAWN GROWTH PASS forest 130 XP, no duplicate, locked helmet refused, legal save / close");
                step=57;return;
            case 57:Port(-1,12);break;
            case 58:Use(15);break;
            case 59:Use(15);step=90;wait+=.52f;return;
            case 90:
                Assert(State()==0 && quest.GetProgramVariable<int>("maxHp")==110,"replay");
                Port(-4.57f,70.3f);wait+=3;break;
            case 91:Has(16384|1);
                Assert(PlayerData.GetInt(player,"river.armor")==130+(1<<11),"persistent replay");
                End(true,"bell, parry, evade, branch, tilt, reset, craft, shrine, skill, wipe, second pull, lamp, return, refine, PlayerData, resume, hatch, bag, replay, spore");return;
            }
            step++;
        }
        catch(Exception e){End(false,e.ToString());}
    }
}
