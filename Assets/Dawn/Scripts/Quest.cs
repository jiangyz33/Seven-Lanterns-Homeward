using TMPro;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.Persistence;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

// One journey in the instance. Only its owner may advance the shared environment.
// Personal records contain irreversible milestones and a separate resumable route.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Quest : UdonSharpBehaviour
{
    public Transform camp, grove, bridge, hud, wrist, bird, marker, pointer, wheel;
    public Transform[] fallen;
    public GameObject[] parts;
    public GroveFoe[] foes;
    public Blade blade;
    public Voyage v;
    public NightWatch watch;
    public LanternBook book;
    public Ramble ramble;
    [HideInInspector] public bool atNight;
    [UdonSynced] public bool procession;
    [HideInInspector] public Vector3 impact;
    [HideInInspector] public bool atSea;
    [UdonSynced] public int chapter, shore, signal, phase, impulse, misses, echo;
    [UdonSynced] public double until;
    [UdonSynced] public int duet;
    public Transform[] chimeFaces, chimePrizes;
    public GameObject[] chimeLights;
    private int lastSong=-1,lastTune=-1;
    [UdonSynced] private int[] joinedLights=new int[4], joinedPaths=new int[4];
    private float thumbAt;
    private bool thumbLatch;
    private int page;
    public bool Mastered(int id)
    {
        if(atNight && id>=0 && id<7)return true;
        if(id==0)return bladeReady;
        return id>=1&&id<=6&&v.Learned(id);
    }
    public bool Weapon(int id){return id==0||id==2||id==4||Mastered(id);}
    public int Living()
    {
        int n=0;
        for(int i=0;i<4;i++)if(ids[i]>0 && (down&(1<<i))==0)n++;
        return n;
    }
    public void Bump(int n){rounds[n]++;}
    private bool Finished(){return chapter==1?Has(Stag):chapter>1&&v.WonFight();}
    private void Toggle(){if(roaming && ramble.photo){ramble.Camera();return;}if(custom)Close();else if(!blade.selecting)Open(13);}
    public override void InputLookVertical(float value,VRC.Udon.Common.UdonInputEventArgs args)
    {
        if(!vr)return;
        if(value<.55f){thumbAt=0;thumbLatch=false;}
        else if(value>.80f && !thumbLatch && thumbAt==0)thumbAt=Time.time+.46f;
    }
    public Collider[] targets;
    public int[] codes;
    public string[] labels;
    // Udon exposes fontSize on TMP_Text and rectTransform on Graphic.
    public TextMeshProUGUI objective, prompt, note, vitals, threat, wristText, label, ledger, roster;
    public TextMeshProUGUI[] settings,navigation;
    public TextMeshProUGUI gripTab,stepTab;
    public GameObject inputTabs;
    public Image menuFocus;
    public GameObject dangerBand, promptBand, noteBand, desktop, meters, goalTrim, actionTrim;
    public Transform healthBar, focusBar, shieldBar;
    public AudioSource voice, ambient;
    public AudioClip[] sounds;
    public ParticleSystem petals;
    public GameObject[] weather;
    public GameObject[] mapMarks;
    public GameObject menu;

    // Each bit pays once, regardless of deaths, leaving the area or replays.
    private const int Side=1, Sword=2, Step=4, Snare=8, Warden=16, Tilt=32,
        Cut=64, Span=128, ForgeSword=256, ShieldWall=512, Gate=1024,
        Shrine=2048, Stag=4096, Lamp=8192, Bramble=16384, Chart=32768,
        Under=65536, Walked=131072;
    private const int Permanent=Side|Sword|Step|Warden|Span|ForgeSword|Stag|Lamp|Chart;
    private const int Route=0x70000000|Permanent|ShieldWall|Gate|Shrine|Bramble|Snare|Under|Walked;
    [UdonSynced] public int[] ids=new int[4];
    [UdonSynced] public int state;
    [UdonSynced] public bool assist;
    [UdonSynced] public int difficulty=1;
    // The practice stump never reserves the instance's journey or consumes
    // a shared enemy round. Each visitor gets their own parry cadence.
    [HideInInspector] public int trainMode;
    private int trainer,practiceRound;
    [UdonSynced] public bool journey, fight;
    [UdonSynced] public int down, wave, wipe, run;
    [UdonSynced] private double[] expire=new double[4];
    [UdonSynced] private int beds;
    [UdonSynced] private double[] cooldown=new double[3];
    [UdonSynced] private double bridgeTime;
    [UdonSynced] private int motion;
    [UdonSynced] private int[] recovery=new int[4];
    [UdonSynced] private int[] tickets=new int[4];
    [UdonSynced] private int[] rounds=new int[12];
    private float retryDown, retryExit, retryTravel, alarm;
    private int deathToken;

    [HideInInspector] public bool playing, training, dead, bladeReady, lightFX, trap, cover, cleared;
    // This post is private to the local player. It never reserves the shared
    // trainer, changes its attack cycle, or writes to the party's round state.
    public Transform lessonPost, lessonArm, lessonFlash;
    public Transform[] lessonLines, lessonRings;
    [HideInInspector] public int lesson;
    [HideInInspector] public float lessonHitAt;
    private float lessonNext;
    private bool lessonBell;
    private string lessonReply="";
    private const int MetTeacher=64;
    [HideInInspector] public int maxHp=100, trait;
    private int history, resume, prefs, slot=-1, old=-1, seenWave, seenWipe, seenRun, seenRevive;
    private int hint, hintAt=-1, aimed=-1, pending=-1, pick=-1, moveTo=-1;
    private int myId;
    [HideInInspector] public bool inForest;
    private bool restored, vr, belled, display, custom, advancing, hasJump;
    private float savedJump, messageUntil, nextUI, nextAction, nextPoll, inspectAt, hatchAt, changeAt, markerUntil, reviveAt, wheelAt, tapAt;
    private float birdStart=-10f;
    private Vector3 markerPos, landing;
    private VRCPlayerApi me;
    private string saved="";

    private bool Has(int key) { return (state & key)==key; }
    private bool Own(int key) { return (history & key)==key; }
    private int IndexOf(int pid)
    {
        if(pid<=0) return -1;
        for(int i=0;i<4;i++) if(ids[i]==pid) return i;
        return -1;
    }
    public int Count()
    {
        int n=0;
        for(int i=0;i<4;i++) if(ids[i]>0) n++;
        return n;
    }
    private void Start()
    {
        me=Networking.LocalPlayer;
        if(!Utilities.IsValid(me)) return;
        myId=me.playerId;
        vr=me.IsUserInVR();
        savedJump=me.GetJumpImpulse();
        hasJump=true;
        grove.gameObject.SetActive(false);
        camp.gameObject.SetActive(true);
        wrist.gameObject.SetActive(vr);
        desktop.SetActive(!vr);
        if(vr)hud.localScale=Vector3.one*.00123f;
        ambient.clip=sounds[5];
        ambient.loop=true;
        ambient.Play();
        if(!restored) Toast(L("余灯驿站   ·   正在取回你的船票"));
    }

    public override void OnPlayerRestored(VRCPlayerApi p)
    {
        if(!p.isLocal || restored) return;
        me=p; myId=p.playerId; vr=p.IsUserInVR();
        history=Read("ferry.book")&Permanent;
        resume=Read("ferry.path")&Route;
        trait=Mathf.Clamp(Read("ferry.edge"),0,2);
        prefs=Read("ferry.options");
        belled=Read("ferry.bell")==1;
        ReadFerry();
        int edition=Read("ferry.language");
        if(edition<1 || edition>8)firstLeaf=Time.time+.38f;
        else{SetLanguage(edition-1);if(passLoaded)firstLeaf=Time.time+.62f;}
        restored=true;
        ApplyPrefs();
        v.Restore(Own(Lamp),Own(ForgeSword),Own(Chart));maxHp=v.Health();
        book.Restore();ramble.Ready();
        old=-1;
        Toast(Own(Lamp)?L("森灯已亮 · 火塘下有回声"):(resume!=0?L("已找回船票 · 可续行"):L("七 灯 归 途    /    一座没有河的渡口")));
    }
    private int Read(string key)
    {
        if(PlayerData.HasKey(me,key)) return PlayerData.GetInt(me,key);
        return 0;
    }
    private void ApplyPrefs()
    {
        lightFX=(prefs&1)!=0;
        if(weather!=null)for(int i=0;i<weather.Length;i++)
            if(Utilities.IsValid(weather[i]) && weather[i].activeSelf==lightFX)weather[i].SetActive(!lightFX);
        blade.leftHanded=(prefs&2)!=0;
        blade.triggerOnly=(prefs&4)!=0;
        blade.haptics=(prefs&8)==0;
        blade.doubleTap=(prefs&16)!=0;
        blade.stillEvade=(prefs&128)!=0;
        ambient.volume=(prefs&32)==0?.27f:0f;
        if(Utilities.IsValid(ramble.soundscape))ramble.soundscape.SetActive((prefs&32)==0);
        if(roaming)ramble.flurry.SetActive(!lightFX);
    }
    private void Save()
    {
        if(!restored) return;
        PlayerData.SetInt("ferry.book",history);
        PlayerData.SetInt("ferry.path",resume);
        PlayerData.SetInt("ferry.edge",trait);
        PlayerData.SetInt("ferry.options",prefs);
        PlayerData.SetInt("ferry.bell",belled?1:0);
        saved=L("已记录");
        changeAt=Time.time+2.6f;
    }
    private int Fibers()
    {
        int n=0;
        if(Own(Side)) n+=4;
        if(Own(Step)) n+=4;
        if(Own(Warden)) n+=4;
        if(Own(Span)) n+=4;
        if(Own(ForgeSword)) n-=12;
        if(Own(Stag)) n+=8;
        if(trait>0) n-=8;
        return n;
    }
    private int Essence() { return Own(Warden)&&!Own(ForgeSword)?3:0; }
    public void Toast(string s)
    {
        note.text=s;
        messageUntil=Time.time+3.6f;
    }
    public void Chime(int n)
    {
        voice.PlayOneShot(sounds[n],.78f);
    }
    public bool Root(int n)
    {
        return n>=0 && n<3 && (beds&(1<<n))!=0 && !DawnClock.Active(Networking.GetServerTimeInSeconds(),cooldown[n]);
    }
    public int Round(int id) { return id==0?practiceRound:rounds[id]; }
    public void SporeFall(Vector3 point)
    {
        if(Has(Bramble)||!journey||Vector3.Distance(point,new Vector3(-5.66f,0,70.29f))>1.65f)return;
        if(Networking.IsOwner(gameObject)) OpenBranch();
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(FieldHit),2,0,rounds[2]);
    }
    private void OpenBranch()
    {
        state|=Bramble|Side; RequestSerialization();
    }
    [NetworkCallable(maxEventsPerSecond: 5)]
    public void FieldHit(int enemy,int index,int cycle)
    {
        if(!Networking.IsOwner(gameObject) || !journey || (enemy!=2 && enemy!=6))return;
        VRCPlayerApi source=NetworkCalling.CallingPlayer;
        if(!Utilities.IsValid(source)||!Networking.IsOwner(source,foes[enemy].gameObject)||cycle!=rounds[enemy])return;
        if(enemy==2)OpenBranch();
        else if(fight) Crush(index);
    }
    public void Crush(int n)
    {
        if(!Networking.IsOwner(gameObject))
        {
            SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(FieldHit),6,n,rounds[6]);return;
        }
        if(!Root(n)) return;
        cooldown[n]=DawnClock.After(Networking.GetServerTimeInSeconds(),13.0);
        RequestSerialization();
    }
    public bool Active(int id)
    {
        if(id==0) return trainer>0;
        if(!journey || chapter!=1) return false;
        if(id==3) return Has(Step)&&!Has(Warden);
        if(id==6) return fight&&!Has(Stag);
        if(id==7) return fight&&!Has(Stag)&&foes[6].Enraged();
        if(id==4 || id==5) return Has(Under);
        return true;
    }
    public bool Eligible(int pid,int id)
    {
        if(id==0) return pid==trainer;
        int i=IndexOf(pid);
        return journey && i>=0 && (down&(1<<i))==0;
    }

    [HideInInspector] public bool menuLeft;
    [HideInInspector] public int panelFirst;
    [HideInInspector] public Vector2 panelHalf;
    [HideInInspector] public Vector4[] panelButtons;
    private Vector3 aimSurface;
    private bool overPanel;
    private int previousKey=-1;
    private float differentKeyAt;
    private float nextPointer;
    private Collider[] nearby=new Collider[8];
    private int lastTarget=-1;
    private int PanelAim(Vector3 from,Vector3 dir)
    {
        overPanel=false;
        Transform page=menu.transform;
        Vector3 normal=page.forward;
        float facing=Vector3.Dot(dir,normal);
        if(facing<.01f)return -1;
        float d=Vector3.Dot(page.position-from,normal)/facing;
        if(d<-.03f || d>4.4f)return -1;
        aimSurface=from+dir*d;
        Vector3 p=page.InverseTransformPoint(aimSurface);
        if(Mathf.Abs(p.x)>panelHalf.x || Mathf.Abs(p.y)>panelHalf.y)return -1;
        overPanel=true;
        for(int j=0;j<panelButtons.Length;j++)
        {
            Vector4 b=panelButtons[j];
            if(p.x<b.x || p.y<b.y || p.x>b.z || p.y>b.w)continue;
            Collider button=targets[panelFirst+j];
            if(button.enabled && button.gameObject.activeInHierarchy)return panelFirst+j;
        }
        return -1;
    }
    private int HandsOnPanel(Vector3 at,Vector3 dir,Vector3 other,Vector3 otherDir)
    {
        int current=PanelAim(at,dir);
        if(current>=0)return current;
        bool onPage=overPanel;
        Vector3 point=aimSurface;
        int alternate=PanelAim(other,otherDir);
        if(alternate>=0){menuLeft=!menuLeft;return alternate;}
        overPanel=onPage;aimSurface=point;
        return -1;
    }
    private int TargetIndex(Collider c)
    {
        if(lastTarget>=0 && targets[lastTarget]==c)return lastTarget;
        for(int j=0;j<targets.Length;j++)
            if(c==targets[j]){lastTarget=j;return j;}
        return -1;
    }
    // Both forms of contact must obey the same floor, distance and room rules.
    private int WorldAim(Collider c,Vector3 from,Vector3 dir,float distance)
    {
        int i=TargetIndex(c);
        if(i<0)return -1;
        if(i>=panelFirst && i<panelFirst+panelButtons.Length)return -1;
        int id=codes[i];
        if(id==47 && lesson==0)return -1;
        if(id>=800 && id<900)
        {
            if(!roaming || ramble.hunt>=0 || ramble.photo)return -1;
            if(distance>.06f && Physics.Raycast(from,dir,distance-.05f,1,QueryTriggerInteraction.Ignore))return -1;
        }
        if(id!=13 && id!=59 && !Vine(id) && inForest && !fight && chapter!=6 &&
           !training && Utilities.IsValid(watch) && watch.Aiming(from,dir))return -1;
        if(lesson>0 && id!=46 && id!=47 && id!=13 && id!=59)return -1;
        if(atSea&&id>=200)
        {
            int n=id%100;
            if(v.inside&&(n<51||n>=60))return -1;
            if(n>=20&&n<=36||n>=50&&n<60)
            {
                if(distance>.06f && Physics.Raycast(from,dir,distance-.05f,1,QueryTriggerInteraction.Ignore))return -1;
                if(distance<=.06f && Physics.Linecast(me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position,from,1,QueryTriggerInteraction.Ignore))return -1;
            }
        }
        if(atSea&&fight&&id>=200 && (id%100<10 || id%100>12 || chapter==7&&!v.Ward(3)))return -1;
        if(id>=50 && id<=70 && id!=59)return -1;
        if(distance>4.4f && !(id>=522&&id<=524||id==623||id==624||id>=710&&id<=712))return -1;
        if((id==33 || id==34 || id==36 || id==37 || id==38) && me.GetPosition().y> -2f)return -1;
        if((id==35||id==32)&&me.GetPosition().y< -1f)return -1;
        return i;
    }
    private int Aim(Vector3 from,Vector3 dir)
    {
        if(custom)return PanelAim(from,dir);
        // Unity rays miss a volume when a VR hand has gone inside it. Allow
        // direct contact without enlarging the ray or catching items behind us.
        if(vr)
        {
            int count=Physics.OverlapSphereNonAlloc(from,.018f,nearby,1<<28,QueryTriggerInteraction.Collide);
            int pickIndex=-1;float best=100f;
            for(int j=0;j<count;j++)
            {
                Collider item=nearby[j];
                Vector3 delta=item.bounds.center-from;
                if(delta.sqrMagnitude>=best || Vector3.Dot(delta,dir)<-.32f)continue;
                int index=WorldAim(item,from,dir,0);
                if(index<0)continue;
                pickIndex=index;best=delta.sqrMagnitude;
            }
            if(pickIndex>=0){aimSurface=from+dir*.024f;return pickIndex;}
        }
        RaycastHit hit;
        float reach=4.4f;
        if(atSea && (chapter==5||chapter==6||chapter==7))reach=chapter==7 && fight?22f:9f;
        if(!Physics.Raycast(from,dir,out hit,reach,1<<28,QueryTriggerInteraction.Collide)) return -1;
        aimSurface=hit.point;
        return WorldAim(hit.collider,from,dir,hit.distance);
    }
    private bool Vine(int n) { return n==23 || (n>=25&&n<=28) || n==37 || (n>=42&&n<=44); }
    private bool Near(Vector3 pos,float r) { return Vector3.Distance(me.GetPosition(),pos)<r; }
    private bool CanPull()
    {
        return chapter==1&&inForest&&!Has(Warden)&&trap&&foes[3].Pinned()&&Near(foes[3].Center(),3.6f);
    }
    public bool Use(Vector3 origin,Vector3 dir,bool slash)
    {
        if(dead || !Utilities.IsValid(me)) return false;
        int i=Aim(origin,dir);
        if(custom&&i<0)return true;
        if(roaming && ramble.photo)return true;
        if(!custom && !slash && CanPull() && Vector3.Dot(dir,(foes[3].Center()-origin).normalized)>.45f)
        {
            foes[3].Strike(9999,9999,true); Toast(L("腐根已拔出")); return true;
        }
        if(i<0) return false;
        int n=codes[i];
        if(slash!=Vine(n)) return false;
        if(slash && Vector3.Distance(origin,targets[i].ClosestPoint(origin))>3.25f)
        { Toast(L("靠近藤结再挥剑")); return true; }
        // Switching hands after opening the night log is often faster than
        // the double-click guard. Protect the last key for the full interval,
        // but let a deliberate press on another night-log button through.
        float now=Time.time;
        bool distinct=custom && pick==71 && chapter!=6 && previousKey>=0 && previousKey!=n;
        if(now>=nextAction || distinct && now>=differentKeyAt)
        {
            previousKey=custom||n==48?n:-1;
            differentKeyAt=now+.09f;
            nextAction=now+.22f;
            Touch(n);
        }
        return true;
    }
    // A song is optional. Its score is shared, but discovery and XP belong
    // to the player. Low three bits store the note, high bits reject a
    // second shot sent against the same view of the puzzle.
    public int NextNote(int c,int note,int key)
    {
        if(note==7 || key<0 || key>(c==2?2:1))return note;
        if(c==2){
            int expected=note==0?1:note==1?2:0;
            if(key==expected)return note==2?7:note+1;
            return key==1?1:0;
        }
        int water=key==0?note+2:note-1;
        return water==3?7:Mathf.Clamp(water,0,4);
    }
    public int SongTarget(int c,Vector3 from,Vector3 axis)
    {
        int start=c==2?0:3;
        float nearest=15.5f;
        int index=-1;
        for(int i=start;i<(c==2?3:5);i++)
        {
            Vector3 delta=chimeFaces[i].position-from;
            float along=Vector3.Dot(delta,axis);
            if(along<.1f || along>=nearest || (delta-axis*along).sqrMagnitude>.49f)continue;
            if(Physics.Raycast(from,axis,along-.08f,1,QueryTriggerInteraction.Ignore))continue;
            index=i-start;nearest=along;
        }
        return index;
    }
    private bool SoundBell(Vector3 from,Vector3 dir)
    {
        if((chapter!=2&&chapter!=3)||fight||v.inside||(duet&7)==7||from.z>25f)return false;
        int key=SongTarget(chapter,from,dir.normalized);
        if(key<0)return false;
        if(blade.weapon!=(chapter==2?4:2))
        {
            Toast(chapter==2?L("风靶 · 弓"):L("水尺 · 杖"));
            return false;
        }
        impact=chimeFaces[(chapter==2?0:3)+key].position;
        Send(90+key,duet);
        return true;
    }
    private void ScoreBell(int pid,int key,int observed)
    {
        if((chapter!=2&&chapter!=3)||fight||observed!=duet||(duet&7)==7||key<0||key>(chapter==2?2:1))return;
        VRCPlayerApi player=VRCPlayerApi.GetPlayerById(pid);
        if(!Utilities.IsValid(player) || Vector3.Distance(player.GetPosition(),chimeFaces[(chapter==2?0:3)+key].position)>19f)return;
        int next=NextNote(chapter,duet&7,key);
        duet=((duet&~7)+8)|next;
        if(next==7)v.OpenRelay();
    }
    private void ShowSong()
    {
        if(!atSea || (chapter!=2&&chapter!=3)){lastSong=-1;return;}
        int score=duet&7;
        int which=chapter-2;
        if(lastSong!=run||lastTune!=duet){
            bool changed=lastSong==run;
            lastSong=run;lastTune=duet;
            for(int j=0;j<4;j++){
                bool lit=score==7 ? j<3 : j<score;
                chimeLights[which*4+j].SetActive(lit);
            }
            chimePrizes[which].gameObject.SetActive(score==7);
            if(score==7){
                int mark=1<<(8+which);
                bool first=(prefs&mark)==0;
                if(first){prefs|=mark;Save();v.SongReward();}
                if(changed||first){
                    Chime(3);
                    Toast((which==0?L("风鸢归巢    ·    磨坊停转"):L("潮鲤跃浪    ·    水尺合拍"))+(first?"    /    "+v.gained:""));
                }
            }
            else if(changed){
                Chime(score==0?2:1);
                Toast(which==0?(score==0?L("风靶失序"):L("风靶    ")+score+" / 3"):
                    L("水尺    ")+score+" / 3    ·    "+(score>3?L("溢出"):"≈"));
            }
        }
        if(score==7 && !fight && me.GetPosition().z<30f){
            float t=Time.time;
            chimePrizes[which].localPosition=new Vector3(-4.8f+Mathf.Sin(.58f*t)*1.55f,5.65f+Mathf.Cos(t*1.7f)*.32f,17.4f);
            chimePrizes[which].localRotation=Quaternion.Euler(0,15*Mathf.Sin(t),9*Mathf.Sin(1.36f*t));
        }
    }
    private int Outgoing(int damage)
    {
        if(inForest && chapter==6 || damage<=0)return damage;
        return damage+(damage*v.Power(v.helm,v.mail)+50)/100;
    }
    public bool Strike(Vector3 origin,Vector3 dir,int damage,int poise,int move)
    {
        if(!playing || dead) return false;
        impact=Vector3.zero;
        if(roaming)return ramble.hunt>=0 && Fire(origin,dir,Outgoing(damage),poise,move);
        if(atSea && SoundBell(origin,dir))return true;
        if(!training && !atNight && watch.Bell(origin,dir.normalized))return true;
        if(atNight && procession && move!=6 && watch.Ritual(origin,dir.normalized,blade.weapon,move==5))return true;
        // The personal aiming exercise must actually face the post, even
        // for broad sword sweeps and ground slams. Live combat is unchanged.
        if(lesson>0 && Vector3.Dot(dir.normalized,(Target(0)-origin).normalized)<.96f)return false;
        damage=Outgoing(damage);
        if(blade.weapon!=0||atSea||atNight||(!training && watch.Seats()>0))return Fire(origin,dir,damage,poise,move);
        int who=-1; float best=100f;
        float reach=move==5?5.4f:((move==3||move==4)?4.25f:3.38f);
        for(int i=0;i<8;i++)
        {
            if(!CanHit(i)) continue;
            Vector3 d=Target(i)-origin;
            float dist=d.magnitude;
            if(dist>reach+(i==6?.96f:0f)) continue;
            float facing=Vector3.Dot(dir.normalized,d.normalized);
            if(facing<(dist<1.25f?-.1f:(vr?.20f:.50f))) continue;
            float score=dist-facing*2.65f;
            if(move==5)
            {
                bool heart=i==6 && foes[i].Broken() && facing>(vr?.64f:.86f);
                Damage(i,heart?damage+38:damage,poise+((trait==1&&facing>.94f)?9:0),true);
                if(heart)
                {
                    Chime(1);Toast(L("胸藤斩断    ·    灯核重创"));
                    blade.Remote(6,foes[i].heart.position,dir);
                }
            }
            if(score<best){ best=score; who=i; }
        }
        if(who<0) return false;
        impact=Target(who);
        if(move!=5)
        {
            float dot=Vector3.Dot(dir.normalized,(impact-origin).normalized);
            Damage(who,damage,poise+((trait==1&&dot>.94f)?9:0),false);
        }
        if(who==0) Toast(L("训练命中   ")+damage+L(" 伤害    ·    ")+poise+L(" 架势"));
        return true;
    }
    private bool CanHit(int id)
    {
        if(roaming)return ramble.CanHit(id);
        if(id>=8)return watch.Alive(id-8);
        if(atNight)return false;
        if(lesson>0)return id==0;
        if(atSea&&id>=4)return false;
        if(atSea)return v.foes[id].Available();
        return Active(id)&&Eligible(myId,id)&&foes[id].Available();
    }
    private Vector3 Target(int id)
    {
        if(roaming)return ramble.Center(id);
        if(id>=8)return watch.Center(id-8);
        if(lesson>0)return lessonPost.position+Vector3.up*1.16f;
        return atSea?v.foes[id].Center():foes[id].Center();
    }
    private void Damage(int i,int amount,int stagger,bool skill)
    {
        if(lesson>0)return;
        if(roaming){ramble.Hit(i,amount,stagger);return;}
        if(atSea)v.foes[i].Strike(amount,stagger,skill);
        else foes[i].Strike(amount,stagger,skill);
    }
    // Remember only the outbound point of aim, scoped to this enemy spawn.
    // The return still passes through the original single damage loop.
    private int windMark=-1,windRound;
    private int SpawnOf(int id){return roaming?ramble.epoch:id>=8?watch.spawn:Round(id+(atSea?8:0));}
    private bool GuideWind(int enemy,int round,float distance)
    {
        return (!inForest || chapter!=6) && enemy==windMark && round==windRound && distance<=2.6f;
    }
    private bool Fire(Vector3 from,Vector3 dir,int damage,int poise,int move)
    {
        int w=blade.weapon,total=roaming||atSea?4:8;
        int seats=training||roaming?0:watch.Seats();
        if(seats>0)total=8+seats;
        bool skill=move==5;
        bool ring=w==1||move==6;
        bool returning=w==1 && move==6 && (!inForest || chapter!=6);
        if(w==1 && !returning)windMark=-1;
        bool guided=false;
        float reach=skill?5.4f:(move>=3?4.25f:3.38f);
        if(ring)reach=move==6?20:skill?18:16;
        if(w==2)reach=skill?20:16;
        if(w==3)reach=skill?4.8f:3.7f;
        if(w==4)reach=skill?24:20;
        if(w==5)reach=skill?10:5;
        if(w==6)reach=6;
        dir=dir.normalized;
        int who=-1;
        float score=100f;
        if((v.refined&(1<<w))!=0)poise+=8;
        for(int i=atNight?8:0;i<total;i++)
        {
            if(!CanHit(i))continue;
            Vector3 d=Target(i)-from;
            float dist=d.magnitude;
            if(dist>reach+(i==(atSea?3:6)?1:0))continue;
            float facing=Vector3.Dot(dir,d.normalized);
            float arc=w==4?(skill?.975f:.985f):w==2?.926f:w==1?.94f:vr?.22f:.5f;
            if(dist<1.35f)arc=-.1f;
            else if(dist<3.9f&&w==4)arc=.86f;
            if(skill && (w==3||w==6))arc=-1;
            if(ring&&dist<.85f)arc=-1;
            bool follow=returning && GuideWind(i,SpawnOf(i),dist);
            if(facing<arc && !follow)continue;
            if((dist>3.4f || ((i>=8 || follow) && dist>.35f)) &&
               Physics.Raycast(from,d.normalized,dist-.35f,1,QueryTriggerInteraction.Ignore))continue;
            float rating=follow?-100f:dist-facing*(w==4?18:4);
            if(rating<score){score=rating;who=i;guided=follow && facing<arc;}
        }
        if(returning)windMark=-1;
        if(who<0)return false;
        if(w==1 && !returning && (!inForest || chapter!=6))
        {
            windMark=who;windRound=SpawnOf(who);
        }
        if(guided)blade.windRescues++;
        impact=Target(who);
        int sparks=0,mask=0,main=-1,nightPower=damage,nightPoise=poise;
        for(int i=atNight?8:0;i<total;i++)
        {
            if(!CanHit(i))continue;
            Vector3 p=Target(i),d=p-from;
            bool hit=i==who;
            if(!hit && ring)hit=d.magnitude<=reach&&(d.magnitude<.85f||Vector3.Dot(d.normalized,dir)>.94f);
            if(!hit && skill)
            {
                if(w==2)hit=Vector3.Distance(p,impact)<2.7f;
                if(w==3||w==6)hit=d.magnitude<reach;
                if(w==0)hit=d.magnitude<reach && Vector3.Dot(dir,d.normalized)>.48f;
                if(w==5&&sparks<2&&Vector3.Distance(p,impact)<6.2f){hit=true;sparks++;}
            }
            if(!hit)continue;
            if(i!=who && Physics.Raycast(from,d.normalized,d.magnitude-.28f,1,QueryTriggerInteraction.Ignore))continue;
            int bonus=trait==1&&Vector3.Dot(dir,d.normalized)>.94f?9:0;
            int power=damage;
            // Only the point of aim benefits. Splash and extra wind targets keep their old damage.
            if(i==who && (!inForest || chapter!=6))
            {
                if(w==2 && Mastered(2))power+=skill?9:2;
                if(w==1 && move==6)power+=5;
            }
            if(i>=8)
            {
                mask|=1<<(i-8);
                if(main<0 || i==who){main=i-8;nightPower=power;nightPoise=poise+bonus;}
                continue;
            }
            if(!atSea&&i==6&&skill&&foes[i].Broken())power+=22;
            Damage(i,power,poise+bonus,skill);
        }
        if(mask!=0)watch.Strike(mask,main,nightPower,nightPoise,w,move);
        if(training)Toast(L("演练    ")+blade.WeaponName()+L("    伤害 ")+damage+L("    削势 ")+poise);
        return true;
    }
    public void Flash(int move,Vector3 point,Vector3 dir)
    {
        if(lesson>0)return;
        if(inForest && Count()>1) SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(Spark),move,point,dir);
    }
    [NetworkCallable(maxEventsPerSecond: 14)]
    public void Spark(int move,Vector3 point,Vector3 dir)
    {
        if(!roaming && lesson==0 && Utilities.IsValid(me) && Near(point,24f) && move>=0 && move<=46) blade.Remote(move,point,dir);
    }
    // Target assist can bend a flight towards a nearby hit. Send the
    // initial socket direction separately so other players see the same cast.
    public void FlashAimed(int move,Vector3 point,Vector3 delta,Vector3 axis)
    {
        if(inForest && lesson==0 && Count()>1)
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(SparkAimed),move,point,delta,axis);
    }
    [NetworkCallable(maxEventsPerSecond: 14)]
    public void SparkAimed(int move,Vector3 point,Vector3 delta,Vector3 axis)
    {
        if(roaming || !Utilities.IsValid(me) || !Near(point,24f) || lesson>0)return;
        if(!((move>=8 && move<=19)||(move>=21 && move<=32)||(move>=34 && move<=39)))return;
        if(axis.sqrMagnitude>.98f && axis.sqrMagnitude<1.02f && delta.sqrMagnitude<900f)
            blade.RemoteAimed(move,point,delta,axis.normalized);
    }

    // Cosmetic state is per player, including the camp before a party forms.
    // Keep it separate from owner-authoritative encounter serialization.
    public void ShareGrip(int appearance,int condition,Quaternion offset)
    {
        SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(SeeGrip),appearance,condition,offset);
    }
    [NetworkCallable(maxEventsPerSecond: 10)]
    public void SeeGrip(int appearance,int condition,Quaternion offset)
    {
        var source=NetworkCalling.CallingPlayer;
        float norm=Quaternion.Dot(offset,offset);
        if(!Utilities.IsValid(source) || source.isLocal || appearance<0 || (appearance>>9)>590 ||
           !(norm>.999f && norm<1.001f) ||
           condition<0 || (condition>>18)>5 || (condition&255)>((condition>>8)&255))return;
        blade.PeerGrip(source,appearance,condition,offset);
    }

    private void QuietLesson()
    {
        lessonLines[0].gameObject.SetActive(false);
        lessonLines[1].gameObject.SetActive(false);
        lessonFlash.gameObject.SetActive(false);
        lessonArm.localRotation=Quaternion.identity;
        lessonHitAt=0;
        lessonBell=false;
    }
    private void BeginLesson()
    {
        if(inForest||trainer==myId)return;
        QuietLesson();
        lesson=1;
        lessonReply="";
        windMark=-1;
        display=false;
        training=true;
        playing=true;
        bladeReady=true;
        blade.Restore(1f);
        Go(lessonPost.position-Vector3.forward*2.55f+Vector3.up*.08f);
        Toast(vr?L("鹿角桩    ·    任一手按住握把键召出武器，松开脱手"):L("鹿角桩    ·    自动拔出武器，按 T 可收起或再召出"));
    }
    private void LeaveLesson(bool home)
    {
        bool passed=lesson==6;
        QuietLesson();
        lesson=0;
        lessonReply="";
        windMark=-1;
        training=false;
        playing=false;
        bladeReady=Own(ForgeSword);
        blade.Restore(1f);
        if(home)
        {
            if((prefs&MetTeacher)==0){prefs|=MetTeacher;Save();}
            Go(new Vector3(0,.08f,0));
            Toast(passed?L("已完成入门    ·    火塘上方敲钟，左侧可自由对练"):L("已离开教程    ·    可随时点击新手牌重练"));
        }
    }
    private void EndTraining()
    {
        if(lesson>0)LeaveLesson(true);
        else if(training)trainer=0;
    }
    // Called only from the actual attack and defence resolution paths in Blade.
    // Show feedback after its own combat toast, even if both fire in one frame.
    public void LessonStrike(bool hit)
    {
        if(lesson<1 || lesson>2 || !blade.drawn || custom || blade.selecting)return;
        lesson=2;
        if(!hit)
        {
            lessonReply=Near(lessonPost.position,3.1f)?L("没有命中    ·    瞄准桩心的青色光环再试"):L("距离太远    ·    走到桩前脚印处，再瞄准桩心");
            return;
        }
        lesson=3;
        lessonNext=Time.time+1.6f;
        lessonReply=L("命中了    ·    接下来原地闪避，圆形震地无法格挡");
    }
    public void LessonDefense(int result)
    {
        if(lesson<3 || lesson>5 || lessonHitAt<=0 || Time.time<lessonHitAt || result==5)return;
        if(lesson==3)
        {
            if(result==3 || result==4)
            {
                lesson=4;
                lessonReply=L("闪避成功    ·    接下来正对鹿角桩，提前按住防御");
            }
            else lessonReply=blade.steps==0?L("闪避次数耗尽    ·    稍等回复再试"):L("没闪过    ·    白圈快重合时按一次跳跃键");
        }
        else if(lesson==4)
        {
            if(result==1)
            {
                lesson=5;
                lessonReply=L("挡住了    ·    松开防御，听到第二声铃再按下");
            }
            else lessonReply=result==2?L("这次是弹反    ·    试试第一声铃就按住，直到横扫结束"):
                result==6?L("破防了    ·    松开让盾势恢复，再提前按住"):L("没有格挡    ·    面向桩心，第一声铃就按住防御");
        }
        else if(result==2)
        {
            lesson=6;
            if((prefs&MetTeacher)==0){prefs|=MetTeacher;Save();}
            lessonReply=L("弹反成功    ·    五步完成！实战时可立刻接攻击反斩");
            Chime(3);
        }
        else lessonReply=result==1?L("举盾太早    ·    先松开，等第二声铃和星芒再按"):
            result==6?L("盾势耗尽    ·    松开防御，等盾势恢复"):L("没弹到    ·    正对桩心，星芒亮起时按下防御");
    }
    private void LessonTick()
    {
        if(lesson==0 || moveTo>=0)return;
        if(lessonReply!=""){Toast(lessonReply);lessonReply="";}
        if(lesson==6)return;
        float now=Time.time;
        Vector3 post=lessonPost.position;
        Vector3 feet=me.GetPosition();
        feet.y=post.y;
        Vector3 offset=feet-post;
        float distance=offset.magnitude;
        if(custom || blade.selecting || !blade.drawn || distance>3.88f || distance<.65f)
        {
            if(lessonHitAt>0)QuietLesson();
            lessonNext=now+.85f;
            return;
        }
        if(lesson==1)lesson=2;
        if(lesson==2 || now<lessonNext)return;
        // Match the grove's quake / sweep shape, windup and bell. Contact is
        // judged against the telegraphed footprint, not the player's new aim.
        bool quake=lesson==3;
        int index=quake?1:0;
        Transform line=lessonLines[index];
        float prep=quake?1.5f:1.21f;
        if(lessonHitAt<=0)
        {
            lessonHitAt=now+prep;
            line.SetPositionAndRotation((quake?feet:post)+Vector3.up*.052f,Quaternion.LookRotation(offset));
            line.gameObject.SetActive(true);
            voice.PlayOneShot(foes[0].sounds[index],.65f);
        }
        float left=lessonHitAt-now;
        float progress=1f-Mathf.Clamp01(left/prep);
        lessonRings[index].localScale=Vector3.one*(1.42f-.42f*progress);
        lessonArm.localRotation=Quaternion.Euler(0,quake?0:-progress*55f,quake?progress*61f:progress*13f);
        if(left>0)
        {
            if(!lessonBell && left<=.16f)
            {
                lessonBell=true;
                lessonFlash.gameObject.SetActive(true);
                voice.PlayOneShot(foes[0].sounds[0],.77f);
            }
            return;
        }
        bool inside=quake?Vector3.Distance(feet,line.position-Vector3.up*.052f)<=2.5f:
            Vector3.Dot(offset.normalized,line.forward)>=.34202f;
        voice.PlayOneShot(foes[0].sounds[2],.56f);
        if(inside && -left<=.32f)blade.Receive(post,0,quake,quake,-left);
        else lessonReply=L("已离开判定区    ·    站在桩前脚印处再试");
        QuietLesson();
        lessonNext=now+1.55f;
    }
    private void Touch(int n)
    {
        if(!restored) { Toast(L("请等船票读入后再操作")); return; }
        if(!custom && inForest && Finished() && (n==45 || n==chapter*100+8) && (v.lamps&(1<<(chapter-1)))!=0 && v.Drafts(chapter-1)>0)
        {
            Armory(chapter-1);return;
        }
        if(custom && pick==74 && n!=59){LakePress(n);return;}
        if(n==74){VisitLake();return;}
        if(n>=800 && n<900){QuayTap(n);return;}
        if(custom && pick==73 && n!=59){HallPress(n);return;}
        if(custom && pick==72 && n!=59){LanguagePress(n);return;}
        if(n==72){Open(72);return;}
        if(n==73 || n==3){berthInfo=0;Open(73);return;}
        if(n==49 && roaming){pick=74;berthInfo=0;DrawMenu();return;}
        if(n==48||n==49)
        {
            if(custom && pick==71){pick=13;DrawMenu();return;}
            ShowBook();return;
        }
        if(n==46){BeginLesson();return;}
        if(n==47){if(lesson>0)LeaveLesson(true);return;}
        if(n>=80&&n<=89){if(custom)Close();blade.Pick(n);return;}
        if(n==99){Go(new Vector3(9,.1f,88));return;}
        if(atSea && v.Deckside() && n==9){v.Touch(741);return;}
        if(n>=200){if(atSea)v.Touch(n);return;}
        if(journey && !Admits(myId) && (n==2||n==15||n>=16&&n<=21))
        {Toast(L("队伍已封 · 可漫游或另开实例"));return;}
        if(journey && chapter==0 && (n==2||n==3||n==15||n>=16&&n<=21))
        {Toast(L("同行者在夜航    ·    从行囊上方的夜航帖加入"));return;}
        if(n==8&&(v.lamps&63)==63&&!inForest)n=21;
        if(n>=16 && n<=21)
        {
            int c=n-14;
            if(inForest)return;
            if(journey && chapter!=c){Toast(L("同伴在")+v.Title(chapter)+L("    ·    点击对应灯座加入"));return;}
            if(fight || journey&&Finished()){Toast(L("等待同伴完成本轮"));return;}
            if(slot<0&&Count()==4){Toast(L("已满四人"));return;}
            string missing=v.Missing(c,v.lamps);
            if(missing!=""){Toast(L("尚缺界灯    ·    ")+missing);return;}
            for(int k=0;k<4;k++)if(!journey&&ids[k]>0&&ids[k]!=myId&&v.Missing(c,joinedLights[k])!="")
            {Toast(L("同行者尚缺    ·    ")+v.Missing(c,joinedLights[k]));return;}
            Ticket(n,v.Route(c));return;
        }
        if(n==1)
        {
            belled=true; Save(); Chime(0); birdStart=Time.time;
            Toast(L("纸鸟    你也听见底下有人敲门了？")); return;
        }
        if(n==2 || n==15)
        {
            if(journey&&chapter!=1){Toast(L("同伴在")+v.Title(chapter)+L("    ·    点击对应灯座加入"));return;}
            if(journey && fight) { Toast(L("鹿王战已开始   ·   请在驿站等候这一轮结束")); return; }
            if(journey && Has(Stag)){Toast(L("鹿王已安眠   ·   等同伴回驿后再出发"));return;}
            if(journey&&inForest) return;
            if(n==15 && !journey && resume!=0 && Time.time>tapAt)
            {
                tapAt=Time.time+5f; Toast(L("再点一次重演林庭   ·   保留收藏，重置路程")); return;
            }
            if(slot<0 && Count()==4){Toast(L("同行已满四人"));return;}
            if(n==2 && !belled && !journey){ belled=true;Save(); }
            Ticket(n,n==15?0:resume);
            return;
        }
        if(n==4)
        {
            if(v.Upgrade(blade.weapon))return;
            if(!Own(Lamp)) { Toast(L("铁匠    带回森灯，再用八份青藤纤维精炼芽纹剑。")); return; }
            if(trait==0 && Fibers()<8){Toast(L("精炼还需要 ")+(8-Fibers())+L(" 份青藤纤维"));return;}
            trait=trait==1?2:1; Save(); Chime(1); Toast(trait==1?L("铜叶剑格   ·   弱点削势提高   /   再次点击切换"):L("听铃剑格   ·   招架回复更多专注   /   再次点击切换")); return;
        }
        if(n==5 || n==14) { Open(n); return; }
        if(n==6)
        {
            blade.Pick(80);return;
        }
        if(n==7){ Help();return; }
        if(n==8)
        {
            if(Own(Lamp)){ hatchAt=Time.time+9f;Chime(2);Toast(L("木板下是弯曲的船肋……有片黄叶落了进去。")); }
            else Toast(L("树根扣住了盖板"));
            return;
        }
        if(n==9){wheelAt=Time.time;Chime(2);Toast(L("木轮空转了半圈。长屋外传来生锈铁链的回声。"));return;}
        if(n>=10 && n<=12)
        {
            if(inForest || roaming || dead || lesson>0 || IndexOf(myId)>=0)return;
            trainer=myId;trainMode=n-10;practiceRound++;
            foes[0].ResetFight();return;
        }
        if(n==13){Open(n);return;}
        if(n==22){Send(22,0);return;}
        if(n>=50) { Option(n);return; }
        if(!inForest) return;
        if(Vine(n) && n!=23 && !bladeReady){Toast(L("剑刃弹开了"));return;}
        if(n==25&&!Has(Sword)){Toast(L("先拔出卡在绞盘里的芽纹剑"));return;}
        if(n==26&&Has(Warden)){Toast(L("树壳守卫已解除侵蚀"));return;}
        if(n==27 || n==28 || n==29 || n==30)
        {
            if(!Has(Warden)){Toast(L("先解除祭所守卫身上的腐根"));return;}
            if(Has(Span)){Toast(Has(Under)?L("桥已锁定"):L("桥已锁定 · 南台有动静"));return;}
            if(motion!=0){ Toast(L("保险链正在收紧"));return; }
            if(n==30){inspectAt=Time.time;Chime(2);Toast(L("铃响，轴静"));return;}
            if(n==29 && !Has(Tilt)){Toast(L("保险链还没受力"));return;}
        }
        if(n==31)
        {
            if(Has(ForgeSword)){Toast(L("定型完成"));return;}
            if(!Has(Span|Warden|Step|Side)){Toast(L("锻台    青藤纤维 ")+Fibers()+L("/12   精粹 ")+Essence()+L("/3   ·   先固定断桥"));return;}
        }
        if(n==32){ if(Has(Tilt)) Go(new Vector3(-5,-3.91f,78)); return; }
        if(n==33){Go(new Vector3(3,.1f,84));return;}
        if(n==34){Send(n,0);return;}
        if(n==35)
        {
            if(!Has(Span)) {Toast(L("梯口卡住了"));return;}
            Go(PartyFooting.Group(new Vector3(0,-3.9f,74),ArrivalSeat(),true));Send(n,0);
            Toast(L("根道"));return;
        }
        if(n==36){Go(new Vector3(2,.1f,69));return;}
        if(n==38){Chime(0);v.BellRoom();return;}
        if(n==39&&(!Has(Under)||me.GetPosition().x<6.28f)){Toast(L("门闩在另一侧"));return;}
        if(n==40)
        {
            if(!Has(Under)){ Toast(L("根道未通"));return; }
            blade.Restore(1f); Chime(1); Toast(L("钟下圣所    生命、专注、药瓶已补满")); Send(n,0);return;
        }
        if(n==41)
        {
            if(fight || Has(Stag)) return;
            if(!Has(Under)){Toast(L("根道未通"));return;}
            if(!Has(ForgeSword))
            {
                Toast(Has(Gate)?L("剑身未定型"):L("西侧门未开"));
                return;
            }
            Send(n,0);return;
        }
        if(n==45&&!Has(Stag)){Toast(L("角灯躁动"));return;}
        Send(n,0);
    }
    // Bookkeeping is local. Only the active encounter tier is instance-wide.
    public TextMeshProUGUI menuTitle,smithTab,armorTab;
    public GameObject armorRack;
    public GameObject[] armorPieces;
    private int armPage,proposal,insignia,proposedTier,rewardPage=-1;
    private int offeredRun=-1;
    private float offerAt;
    private string[] tiers={"辅助","标准","困难","噩梦","归烬"};
    private string[] boons={"药露多恢复 8 生命","完美化影多回 5 专注","弹反多回 8 盾值","蓄力施放返还 4 专注","弹反与化影追击伤害 +4"};
    private string[] rhythms={"留出喘息，警示更长","经典招式与原版节奏","追击变招，预警缩短","多段连招，压缩走位空间","密集连段，起手最短"};
    private string[] signals={"集合","危险","有发现","需要帮助","职业轮盘","河图 / 翻页","问纸鸟"};
    public GameObject xpTrack;
    public Transform xpFill;
    private int tryHead,tryChest,rackAngle;
    private string CompareStat(int worn,int next)
    {
        if(worn==next)return next+"%";
        return worn+"% → "+(next>worn?"<color=#78F2D0>":"<color=#FFBA81>")+next+"%</color>";
    }
    private void DrawOutfit()
    {
        int level=v.Level();
        menuTitle.text=L("护  具     /     Lv.")+level;
        armorTab.text=L("返回行囊");
        int pow=v.Power(tryHead,tryChest),guard=v.GuardBonus(tryHead,tryChest);
        string info=level>=20?L("满级"):(v.xp%100)+L(" / 100 经验");
        string status=inForest&&chapter==6?L("雷塔内加成暂停"):(FightingHere()?L("战斗中仅可试穿"):L("等级与装备合计"));
        ledger.text="<color=#FFDD8B>"+info+"</color>    ·    "+status+
            L("\n攻击  ")+CompareStat(v.Power(v.helm,v.mail),pow)+L("         减伤  ")+CompareStat(v.GuardBonus(v.helm,v.mail),guard);
        xpFill.localScale=new Vector3(level>=20?1f:(v.xp%100)*.01f,1,1);
        for(int k=0;k<6;k++)
        {
            bool has=(v.gear&(1<<k))!=0;
            int id=k%3+1;
            bool tried=k<3?tryHead==id:tryChest==id;
            if(armorPieces[k].activeSelf!=tried)armorPieces[k].SetActive(tried);
            bool worn=k<3?v.helm==id:v.mail==id;
            string prefix=tried?"◆ ":worn?"◇ ":"";
            ((TMP_Text)settings[k]).fontSize=25;
            string stat=has?v.ArmorStat(k):"Lv."+v.Need(k)+(lang==0 || lang==2 || lang==3?L(" 解锁"):"+");
            settings[k].text=(tried?"<color=#FFE092>":has?"<color=#EAF8ED>":"<color=#ADBBC3>")+
                prefix+v.ArmorName(k)+"</color>\n<size=89%>"+stat+"</size>";
        }
        settings[6].text=L("卸下头盔");settings[7].text=L("卸下胸甲");
        settings[8].text=FightingHere()?L("战斗锁定"):L("穿戴保存");
        navigation[10].text=L("← 左转");navigation[11].text=L("正面");
        navigation[12].text=L("右转 →");navigation[13].text=L("重置试穿");
        navigation[14].text=L("经验来源");navigation[15].text=L("等级加成");navigation[16].text=L("收起");
        armorRack.transform.localRotation=Quaternion.Euler(0,rackAngle,0);
    }
    private void TryOn()
    {
        tryHead=v.helm;tryChest=v.mail;rackAngle=0;
    }
    private void OutfitInput(int n)
    {
        if(n>=50 && n<56)
        {
            int k=n-50;
            if(k<3)tryHead=k+1;else tryChest=k-2;
            if((v.gear&(1<<k))==0)Toast(v.ArmorName(k)+"    ·    "+v.ArmorStat(k)+"    ·    Lv."+v.Need(k)+L(" 解锁"));
        }
        else if(n==56)tryHead=0;
        else if(n==57)tryChest=0;
        else if(n==58)
        {
            if(!v.Wear(tryHead,tryChest)){
                Toast(FightingHere()?L("战斗结束后可以换装"):L("试穿中有未解锁的护具"));return;
            }
            Chime(1);Toast(L("护具已保存    ·    ")+(tryHead>0?v.ArmorName(tryHead-1):L("未戴头盔"))+"    /    "+
                (tryChest>0?v.ArmorName(tryChest+2):L("未穿胸甲")));
        }
        else if(n==60 || n==62)rackAngle=(rackAngle+(n==60?330:30))%360;
        else if(n==61)rackAngle=0;
        else if(n==63)TryOn();
        else if(n==64)Toast(L("点亮界灯 60～180 经验    ·    每关首枚饰章或新船印 +40"));
        else if(n==65)Toast(L("等级基础    攻击 +")+v.Power(0,0)+L("%    减伤 ")+v.GuardBonus(0,0)+L("%    ·    每百点升级，最高 20 级"));
        else if(n==66){Close();Toast(L("选择已保留    ·    行囊 → 武库可随时补领"));return;}
        DrawMenu();
    }
    private int ActiveTier()
    {
        return chapter==6 && difficulty>1?1:difficulty;
    }
    // Preserve the difficulty that actually beat this boss, including a
    // checkpoint taken between the kill and the end of the return voyage.
    public void StampVictory()
    {
        state=(state&0x0fffffff)|((ActiveTier()+1)<<28);
    }
    public void Reward(int c)
    {
        if(offeredRun==run || !inForest || c!=chapter || c<1 || c>7)return;
        offeredRun=run;
        int tier=(state>>28)&7;
        // Saves predating difficulty stamps can only pay a base emblem.
        tier=tier>=1 && tier<=5 ? tier-1:1;
        if(c==6 && tier>1)tier=1;
        v.Award(c-1,tier);
        rewardPage=c-1;offerAt=Time.time+1.35f;
    }
    private int Waiting()
    {
        for(int i=0;i<7;i++)if(v.Drafts(i)>0)return i;
        return -1;
    }
    private void Shelf(int w)
    {
        armPage=w;proposal=v.Style(w);insignia=v.Crest(w);
        if(v.Drafts(w)>0)
        {
            for(int j=1;j<=3;j++)if(!v.Owns(w,j)){proposal=j;return;}
        }
    }
    private void Armory(int w)
    {
        if(FightingHere()){Toast(L("战斗结束后可打开武库"));return;}
        Shelf(w);rewardPage=-1;Open(67);
    }
    private string StyleText(int w,int style)
    {
        if(style==1)return w==3?L("普攻 +4"):L("普攻 +2");
        if(style==2)return w==6?L("光域 +2 秒"):L("蓄力 +8");
        if(style==3)return L("追击 +7");
        return L("剧情原型");
    }
    private void DrawShelf()
    {
        int w=armPage;
        bool own=v.Owns(w,proposal),available=v.Drafts(w)>0;
        menuTitle.text=L("武库   /   ")+(w+1)+"  "+v.Title(w+1);
        smithTab.text=L("返回行囊");
        string guide=insignia<0?L("无饰章"):v.Mark(insignia)+"  ·  "+L(boons[insignia]);
        string tip=available?L("可选 ")+v.Drafts(w)+L(" 把"):(v.locker[w]&7)==7?L("款式已集齐"):(v.lamps&(1<<w))==0?L("通关本岸可领取"):L("重游可补齐");
        ledger.text="<color=#FFDF91>"+v.Model(w,proposal)+"    "+StyleText(w,proposal)+"</color>      "+tip+
            "\n"+guide+"     /     "+(inForest&&chapter==6||w==5?L("仅雷塔内停用加成"):L("每次通关三选一"));
        for(int j=0;j<3;j++)
        {
            int s=j+1;
            settings[j].text=(proposal==s?"◆ ":"")+v.Model(w,s);
            string status=v.Style(w)==s?L("已装备"):v.Owns(w,s)?L("已藏"):available?L("可领"):L("未得");
            settings[j+3].text=status+" "+StyleText(w,s);
            ((TMP_Text)settings[j+3]).fontSize=25;
        }
        settings[6].text=L("← 上一关");
        settings[7].text=(proposal==0?"◆ ":"")+L("剧情原型");
        settings[8].text=L("下一关 →");
        navigation[10].text=L("← 饰章");
        navigation[11].text=v.Mark(insignia);
        navigation[12].text=L("饰章 →");
        navigation[13].text=L("卸下饰章");
        navigation[14].text=L("待领武器");
        navigation[15].text=own?L("确认装备"):available?L("领取并装备"):L("通关后领取");
        navigation[16].text=L("稍后再选");
    }
    private void ShelfInput(int n)
    {
        if(FightingHere()){Close();return;}
        int w=armPage;
        if(n>=50 && n<=55)proposal=1+(n-50)%3;
        else if(n==56 || n==58)Shelf((w+(n==56?6:1))%7);
        else if(n==57)proposal=0;
        else if(n==60 || n==61 || n==62)
        {
            for(int i=0;i<6;i++){
                insignia=(insignia+(n==60?6:2))%6-1;
                if(v.Stamped(w,insignia))break;
            }
            if(insignia<0 && ((v.locker[w]>>7)&31)==0)Toast(L("通关获得当前难度的饰章"));
        }
        else if(n==63)insignia=-1;
        else if(n==64)
        {
            int next=Waiting();
            if(next<0)Toast(L("当前没有待领武器"));
            else Shelf(next);
        }
        else if(n==65)
        {
            if(!Mastered(w)){Toast(L("先在")+v.Title(w+1)+L("取得剧情武器"));return;}
            if(!v.Equip(w,proposal,insignia)){Toast(L("通关")+v.Title(w+1)+L("可任选一把"));return;}
            Close();Chime(1);blade.Pick(80+w);
            Toast(v.Model(w,proposal)+"    ·    "+StyleText(w,proposal)+"    /    "+v.Mark(insignia));
            return;
        }
        else if(n==66){Close();return;}
        else if(n==67)pick=13;
        DrawMenu();
    }
    private void DrawTiers()
    {
        int berth=SeatOf(myId);
        menuTitle.text=L("难度   /   当前 ")+L(tiers[berth<0?difficulty:crewLevel[berth/4]]);
        ledger.text="<color=#FFDF91>"+L(tiers[proposedTier])+"     "+L(rhythms[proposedTier])+"</color>\n"+
            L("通关饰章    ")+v.Mark(proposedTier)+"    ·    "+L(boons[proposedTier])+L("    /    雷塔沿用旧档");
        for(int i=0;i<5;i++)settings[i].text=(i==proposedTier?"◆ ":"")+L(tiers[i])+"\n"+v.Mark(i);
        settings[5].text=journey && SeatOf(myId)<0?L("旅途中锁定"):L("确认难度");
        settings[6].text=L("打开武库");settings[7].text=L("返回行囊");settings[8].text=L("收起");
    }
    private void TierInput(int n)
    {
        if(n<55)proposedTier=n-50;
        else if(n==55){
            int berth=SeatOf(myId);
            if(berth>=0 && berth%4!=0){Toast(L("队长选择难度"));return;}
            if(berth<0 && journey){Toast(L("全队回驿后可切换难度"));return;}
            if(berth>=0)Ticket(820+itinerary[berth/4],proposedTier);
            else Send(50,proposedTier);
            pick=13;
        }
        else if(n==56){Armory(blade.weapon);return;}
        else if(n==57)pick=13;
        else if(n==58){Close();return;}
        DrawMenu();
    }
    public void ShowBook()
    {
        if(!restored || dead || lesson>0 || training || blade.selecting)return;
        book.Page();Open(71);
    }
    public void PutAway(){if(custom && pick==71)Close();}
    public void Embark(bool longer)
    {
        if(!restored||inForest||dead||training||lesson>0)return;
        if(journey && !Admits(myId)){Toast(L("队伍已封 · 可漫游或另开实例"));return;}
        if(journey && chapter!=0){Toast(L("已有队伍出发    ·    回驿后再开夜航"));return;}
        if(slot<0 && Count()>=4){Toast(L("四人已满"));return;}
        Close();Ticket(48,longer?1:0);
    }
    public void Disembark(){Close();if(atNight)Send(22,0);}
    private bool foldSpread;
    private void Open(int n)
    {
        blade.CancelInput();
        menuLeft=blade.mainLeft;aimed=-1;
        custom=true;pick=n;page=n==5?1:0;foldSpread=false;
        var view=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Quaternion flat=Quaternion.Euler(0,view.rotation.eulerAngles.y,0);
        menu.transform.SetPositionAndRotation(view.position+flat*new Vector3(0,vr?-.135f:-.06f,vr?1.24f:1.45f),flat);
        menu.SetActive(true);
        DrawMenu();
    }
    private void DrawMenu()
    {
        string t="";
        if(pick==13)
        {
            string route=atSea?v.Title(chapter):L("青藤 ")+Fibers()+L("      精粹 ")+Essence();
            t=vr?L("任一手指向按钮扣扳机    ·    右摇杆上推收起\n松握把后换角度抓柄    /    左侧回中    /    右侧切换闪避\n")+blade.WeaponName()+"    ·    "+route:
                blade.WeaponName()+L("    ·    B 行囊    T 召唤    长按 F 换装    P 提示\n")+route;
            if(lesson>0)t=L("鹿角桩    ·    教程已暂停\n")+LessonGoal()+L("\n收起行囊继续，或点下方重练和退出");
        }
        else if(pick==14)t=v.Atlas(page);
        ((Graphic)ledger).rectTransform.sizeDelta=new Vector2(pick==13?745:1000,128);
        ledger.text=t;
        languageTab.text="语言\nLanguage";
        crewTab.text=L("组队");
        menuTitle.text=L("夜航帖   ·   讨伐与试炼");
        armorTab.text=pick==69?L("返回行囊"):L("护具  Lv.")+v.Level();
        armorTab.color=aimed>=0 && codes[aimed]==68 ? new Color(.4f,1f,.86f):new Color(1f,.85f,.55f);
        if(armorRack.activeSelf!=(pick==69))armorRack.SetActive(pick==69);
        if(xpTrack.activeSelf!=(pick==69))xpTrack.SetActive(pick==69);
        smithTab.text=Waiting()>=0?L("武库 · 待领取"):L("武库");
        settings[0].text=L(tiers[SeatOf(myId)>=0?crewLevel[SeatOf(myId)/4]:ActiveTier()])+L("难度");
        for(int j=0;j<7;j++)navigation[10+j].text=L(signals[j]);
        for(int j=0;j<9;j++)((TMP_Text)settings[j]).fontSize=31;
        settings[1].text=lightFX?L("清爽特效"):L("完整特效");
        settings[2].text=blade.leftHanded?L("首选左手"):L("首选右手");
        settings[3].text=blade.triggerOnly?L("按键攻击"):L("挥剑辅助");
        settings[4].text=blade.haptics?L("震动开启"):L("震动关闭");
        settings[5].text=blade.doubleTap?L("双扣也闪避"):L("跳跃键闪避");
        settings[6].text=(prefs&32)==0?L("林声开启"):L("林声关闭");
        if(lesson>0&&pick==13)settings[6].text=L("重练教程");
        settings[7].text=lesson>0?(lesson==6?L("教程结束"):L("跳过教程")):training?L("结束训练"):(inForest?L("返回驿站"):L("合上河图"));
        settings[8].text=L("收起");
        if(pick==67)DrawShelf();
        if(pick==68)DrawTiers();
        if(pick==69)DrawOutfit();
        if(pick==71)book.DrawMenu();
        if(pick==72)DrawLanguages();
        if(pick==73)DrawHall();
        if(roaming && pick==13){menuTitle.text=L("云栖泽");settings[7].text=L("回驿");navigation[15].text=L("游记");}
        if(foldSpread!=(pick==74))
        {
            foldSpread=pick==74;
            // Shift only on page changes. Do not tether the sheet to head motion.
            Vector3 travel=new Vector3(-.37f,0,vr?.033f:.133f);
            menu.transform.position+=menu.transform.rotation*(foldSpread?travel:-travel);
        }
        if(ramble.chart.activeSelf!=(pick==74))ramble.chart.SetActive(pick==74);
        if(pick==74)DrawLake();
        book.Icons(pick,armPage,insignia);
        if(inputTabs.activeSelf!=(pick==13))inputTabs.SetActive(pick==13);
        stepTab.text=blade.stillEvade?L("原地\n闪避"):L("滑步\n闪避");
        gripTab.text=vr?L("握姿\n回中"):L("操作\n说明");
        int code=aimed<0?-1:codes[aimed];
        gripTab.color=code==69?new Color(1f,.82f,.37f):new Color(.74f,.96f,.9f);
        stepTab.color=code==70?new Color(1f,.82f,.37f):new Color(.74f,.96f,.9f);
        TextMeshProUGUI focus=code==72?languageTab:code==73?crewTab:code==49?menuTitle:code==67?smithTab:code==68?armorTab:code==69?gripTab:code==70?stepTab:
            (code>=50 && code<=66 && code!=59?navigation[code-50]:null);
        bool lit=Utilities.IsValid(focus) && focus.gameObject.activeInHierarchy;
        if(menuFocus.gameObject.activeSelf!=lit)menuFocus.gameObject.SetActive(lit);
        if(lit)
        {
            var here=((Graphic)focus).rectTransform.anchoredPosition;
            var size=((Graphic)focus).rectTransform.sizeDelta;
            // The active highlight outlines the whole tile, icon included.
            if(code==49){here.x=0;size.x=406;}
            else if(code==67||code==68){here.x=code==67?352:-352;size.x=247;}
            else if(code>=50&&code<=58){here.x=((code-50)%3-1)*256;size.x=224;}
            else if(code>=60&&code<=63){here.x=(code-61.5f)*197;size.x=181;}
            else if(code>=64&&code<=66){here.x=(code-65)*278;size.x=246;}
            menuFocus.rectTransform.anchoredPosition=here;
            menuFocus.rectTransform.sizeDelta=new Vector2(size.x+5f,Mathf.Min(60f,size.y));
        }
        smithTab.color=aimed>=0 && codes[aimed]==67?new Color(.4f,1f,.86f):new Color(1f,.85f,.55f);
        int current=aimed<0?-1:codes[aimed]-50;
        for(int i=0;i<navigation.Length;i++)
        {
            if(i==9)continue;
            TextMeshProUGUI item=navigation[i];
            item.color=i==current?new Color(.4f,1f,.86f):(i<9?new Color(.92f,.96f,.93f):new Color(1f,.85f,.55f));
            item.transform.localScale=Vector3.one*(i==current?1.046f:1);
        }
    }
    private void Close()
    {
        blade.CancelInput();
        if(pick==67 && v.Drafts(armPage)>0)Toast(L("尚有武器待领    ·    重新打开行囊 → 武库"));
        custom=false;menu.SetActive(false);pick=-1;
    }
    private void Option(int n)
    {
        if(pick==71 && n!=59 && n!=67 && n!=68)
        {
            if(n==58){Close();return;}
            if(book.Press(n))DrawMenu();return;
        }
        if(n==69 && pick==13){
            Close();
            if(vr)blade.RecenterGrip();else Help();
            return;
        }
        if(n==70 && pick==13){
            prefs^=128;ApplyPrefs();Save();DrawMenu();
            Toast(blade.stillEvade?L("原地闪避    ·    保留无敌时间"):L("滑步闪避    ·    移动时朝输入方向闪开"));
            return;
        }
        if(n==68){
            if(pick==69)pick=13;else{TryOn();pick=69;}
            DrawMenu();return;
        }
        if(pick==69 && n!=67 && n!=59){OutfitInput(n);return;}
        if(pick==67&&n!=59){ShelfInput(n);return;}
        if(n==67){int next=Waiting();Armory(next>=0?next:blade.weapon);return;}
        if(pick==68 && n>=50 && n<=58){TierInput(n);return;}
        if(n==64){Close();blade.Pick(88);return;}
        if(n==65 && roaming && pick==13){pick=74;berthInfo=0;DrawMenu();return;}
        if(n==65){page=pick==13?0:(page+1)%9;pick=14;DrawMenu();return;}
        if(n==66){Close();Help();return;}
        if(n==56&&lesson>0&&pick==13){BeginLesson();return;}
        if(n==50)
        {
            proposedTier=SeatOf(myId)>=0?crewLevel[SeatOf(myId)/4]:difficulty;pick=68;
        }
        else if(n>=51 && n<=56){if(n==52)blade.CancelInput();prefs^=1<<(n-51);ApplyPrefs();Save();}
        else if(n==57){Close(); if(roaming)BackToQuay(true);else if(training)EndTraining();else if(inForest&&!fight) Send(22,0);else if(fight)Toast(L("首领战中请先完成本轮"));return;}
        else if(n==58){Close();return;}
        else if(n==59){blade.Heal();return;}
        else if(n>=60&&n<64){Ping(n-60); Close();return;}
        DrawMenu();
    }
    private void Help()
    {
        if(roaming){Toast(L("行囊上方打开游记    ·    金环收景，红火邀战"));return;}
        if(atNight){Toast(book.Hint());return;}
        if(lesson>0){Toast(LessonGoal());return;}
        if(atSea){v.Advice();return;}
        if(hintAt!=state){hint=0;hintAt=state;}
        if(!inForest&&v.lamps>0){Toast(v.Direction());return;}
        if(!inForest){Toast(L("纸鸟    先敲一下钟，再去尽头的青色灯门。篝火旁可以入队。"));return;}
        int n=hint%3;hint++;
        string t="";
        if(!Has(Step)) t=n==0?L("木门上怎么有一排朝天的脚印？"):(n==1?L("换个角度到西面的空心树里看。"):L("拔出绞盘里的剑，砍断短梯的吊藤。"));
        else if(!Has(Warden)) t=n==0?L("看它的盾撞到了哪里。"):(n==1?L("树杈能卡住那块大盾。"):L("砍掉悬枝，把它引向树杈。靠近拔掉腐根。"));
        else if(!Has(Span)) t=n==0?L("桥要翻下来，总有一头得留在岸上。"):(n==1?L("摇动绞盘，哪根藤吊着铜铃？"):L("留下铜轴边的铰藤，斩断吊着桥顶的外藤。歪了就拉铃。"));
        else if(!Has(Under)) t=L("从桥面回到南台，去东边找被插销打开的底梯。");
        else if(!Has(ForgeSword)) t=L("从圣所开捷径回到祭所，凑齐材料就能定型。");
        else t=L("切开种床，站到粗根前，等冲锋方向锁住再向侧面走。");
        Toast(L("纸鸟    ")+t);
    }
    // The saved value is one-based. Zero means a player has never made a choice.
    // Each player switches their local book, HUD and world labels independently.
    [HideInInspector] public int lang;
    public string[] lexicon, editions;
    [HideInInspector] public string displayGlyphs;
    public TextMeshProUGUI[] inscriptions;
    public Transform[] stationNames;
    private void NearStation(Vector3 eye)
    {
        if(stationNames==null)return;
        for(int i=0;i<stationNames.Length;i++)
        {
            Transform sign=stationNames[i];
            Vector3 delta=sign.position-eye;
            bool was=sign.gameObject.activeSelf;
            bool visible=!custom && !blade.selecting && !roaming && !dead && !atNight &&
                delta.sqrMagnitude<(was?21.16f:18.49f) &&
                !Physics.Linecast(eye,sign.position,1,QueryTriggerInteraction.Ignore);
            if(visible!=was)sign.gameObject.SetActive(visible);
            if(!visible)continue;
            delta.y=0;
            if(delta.sqrMagnitude>.01f)sign.rotation=Quaternion.LookRotation(delta,Vector3.up);
            sign.localScale=Vector3.one*(.0041f*Mathf.Clamp(delta.magnitude*.31f,.42f,1f));
        }
    }
    public string[] originals;
    private string[] pages;
    private string[] tongues={"简体中文","English","日本語","한국어","Русский","Español","Français","Deutsch"};
    private float firstLeaf=-1f;
    public string L(string key)
    {
        if(lang==0 || key==null || key=="" || pages==null)return key;
        int k=System.Array.IndexOf(lexicon,key);
        if(k<0 || k>=pages.Length)return key;
        return pages[k];
    }
    private void SetLanguage(int edition)
    {
        lang=Mathf.Clamp(edition,0,7);
        if(lang>0 && editions!=null && editions.Length==7)pages=editions[lang-1].Split('¦');
        if(inscriptions!=null)for(int i=0;i<inscriptions.Length;i++)
            if(Utilities.IsValid(inscriptions[i]))inscriptions[i].text=L(originals[i]);
        if(Utilities.IsValid(note))note.text="";
        saved="";
    }
    private void DrawLanguages()
    {
        menuTitle.text="语言    /    Language";
        armorTab.text=L("组队");
        smithTab.text=L("收起");
        ledger.text="Choose your language    ·    选择你的语言\n日本語    한국어    Русский    Español    Français    Deutsch";
        for(int i=0;i<8;i++)settings[i].text=(lang==i?"◆ ":"")+tongues[i];
        settings[8].text=L("确认");
        navigation[10].text="VR";
        navigation[11].text="←  "+tongues[lang];
        navigation[12].text="→";
        navigation[13].text="Desktop";
        navigation[14].text=L("行囊");
        navigation[15].text=L("组队大厅");
        navigation[16].text=L("漫游");
        if(berthInfo==3)ledger.text="指向按钮并扣扳机  /  Aim + Trigger\n右摇杆上推  /  Right stick up";
        if(berthInfo==4)ledger.text="瞄准后单击  /  Aim + Click\nB    行囊  /  Bag     ·     T    武器  /  Weapon";
    }
    private void LanguagePress(int n)
    {
        if(n==60 || n==63 || n==49){berthInfo=n==49?0:n==60?3:4;DrawMenu();return;}
        if(n==50 || (n>50 && n<=58) || n==61 || n==62)
        {
            int next=n==61?(lang+7)%8:n==62?(lang+1)%8:n==58?lang:n-50;
            SetLanguage(next);
            PlayerData.SetInt("ferry.language",lang+1);
            if(n==61 || n==62){DrawMenu();return;}
            Close();Chime(1);
            Toast(tongues[lang]+"    ·    "+(vr?L("右摇杆上推打开行囊"):L("B 行囊    ·    T 武器")));return;
        }
        berthInfo=0;
        if(n==67){Close();return;}
        if(n==66){VisitLake();return;}
        if(n==64){pick=13;DrawMenu();return;}
        if(n==65 || n==68){pick=73;DrawMenu();return;}
        DrawMenu();
    }

    // Six waiting parties share one owner-authoritative manifest. No array
    // index originates from a network caller, only the requested seat group.
    [UdonSynced] private int[] benches=new int[24], passes=new int[24], lightsAtPier=new int[24], trails=new int[24];
    [UdonSynced] private int crewReady,shutters;
    [UdonSynced] private bool closedTrip;
    [UdonSynced] private int[] itinerary=new int[6], crewLevel=new int[6];
    // One version per table. Keep the number through a change away and
    // back to the same destination. Other members can ready in parallel.
    [UdonSynced] private int[] planVersion=new int[6];
    private void NewPlan(int t){planVersion[t]=(planVersion[t]+1)&67108863;}
    private int SeenPlan(int pid,int action)
    {
        int seat=SeatOf(pid);
        if(seat<0)return IndexOf(pid)>=0?-1-(run&1073741823):0;
        int table=seat/4;
        int state=action==816?(crewReady>>seat)&1:action==817?(shutters>>table)&1:0;
        return (planVersion[table]*8+table+1)*2+state;
    }
    private int destination=1,seenTable,seenReady,seenLock;
    private bool PlanTable(int pid,int map,int level)
    {
        int seat=SeatOf(pid);
        if(seat<0 || seat%4!=0 || map<1 || map>9 || level<0 || level>4)return false;
        int t=seat/4;
        if(itinerary[t]==map && crewLevel[t]==level)return false;
        itinerary[t]=map;crewLevel[t]=level;NewPlan(t);
        // Consent applies to one chapter and one difficulty.
        crewReady&=~(14<<seat);
        return true;
    }
    private string MapName(int n)
    {
        return n==9?L("百面潮"):n==8?L("夜航"):v.Title(n);
    }
    public TextMeshProUGUI crewTab,languageTab;
    private int SeatOf(int pid)
    {
        if(pid>0)for(int i=0;i<24;i++)if(benches[i]==pid)return i;
        return -1;
    }
    // A table and a run are separate groups. A visitor with no seat never
    // inherits another group's pings just because they share an instance.
    public bool Mates(int a,int b)
    {
        if(a<=0 || b<=0)return false;
        if(a==b)return true;
        if(IndexOf(a)>=0)return IndexOf(b)>=0;
        int left=SeatOf(a);
        if(left<0)return false;
        int right=SeatOf(b);
        return right>=0 && left/4==right/4;
    }
    public bool FightingHere(){return roaming?ramble.hunt>=0:inForest&&fight;}
    private bool Admits(int pid)
    {
        return IndexOf(pid)>=0 || (!closedTrip && SeatOf(pid)<0);
    }
    private int Filled(int table)
    {
        int size=0;
        for(int i=table*4;i<table*4+4;i++)if(benches[i]!=0)size++;
        return size;
    }
    private void ClearSeat(int i)
    {
        benches[i]=0;passes[i]=0;lightsAtPier[i]=0;trails[i]=0;
        crewReady&=~(1<<i);
    }
    private void StandUp(int i)
    {
        if(i<0 || i>=24)return;
        int table=i/4,end=table*4+3;
        for(int j=i;j<end;j++)
        {
            benches[j]=benches[j+1];passes[j]=passes[j+1];
            lightsAtPier[j]=lightsAtPier[j+1];trails[j]=trails[j+1];
            crewReady=(crewReady&~(1<<j)) | ((crewReady>>(j+1)&1)<<j);
        }
        ClearSeat(end);NewPlan(table);
        if(benches[table*4]==0){shutters&=~(1<<table);moorings[table]=0;}
        else crewReady|=1<<(table*4);
    }
    private bool SeatAction(int pid,int action,int path,int lamps,int routes)
    {
        if(pid<=0 || action<0 || action>8 || IndexOf(pid)>=0)return false;
        int seat=SeatOf(pid);
        if(action==8)
        {
            if(seat<0)return false;
            StandUp(seat);return true;
        }
        if(action==7)
        {
            if(seat<0 || seat%4!=0)return false;
            shutters^=1<<(seat/4);return true;
        }
        if(action==6)
        {
            if(seat<0 || seat%4==0)return false;
            crewReady^=1<<seat;
        }
        else
        {
            if(seat>=0 && seat/4==action || (shutters&(1<<action))!=0)return false;
            int size=Filled(action);
            if(size==4)return false;
            StandUp(seat);
            seat=action*4+size;benches[seat]=pid;NewPlan(action);
            if(size==0)
            {
                crewReady|=1<<seat;itinerary[action]=1;crewLevel[action]=difficulty;
                moorings[action]=Random.Range(1000000,1073741824);
            }
        }
        passes[seat]=path&Route;lightsAtPier[seat]=lamps&127;trails[seat]=routes;
        return true;
    }
    private bool MayLaunch(int pid,int area)
    {
        int seat=SeatOf(pid);
        if(pid<=0 || seat<0 || seat%4!=0 || area<1 || area>9 || area!=itinerary[seat/4] ||
            journey || Count()!=0)return false;
        int need=area>=8?0:v.Required(area);
        for(int i=seat;i<seat+4;i++)if(benches[i]>0)
        {
            if((crewReady&(1<<i))==0 || (lightsAtPier[i]&need)!=need)return false;
        }
        return true;
    }
    private bool EmbarkTable(int pid,int area)
    {
        if(!MayLaunch(pid,area))return false;
        int seat=SeatOf(pid);
        for(int i=0;i<4;i++)
        {
            ids[i]=benches[seat+i];tickets[i]=passes[seat+i];
            joinedLights[i]=lightsAtPier[seat+i];joinedPaths[i]=trails[seat+i];
            ClearSeat(seat+i);
        }
        difficulty=crewLevel[seat/4];assist=difficulty==0;
        shutters&=~(1<<(seat/4));moorings[seat/4]=0;
        // A table departs with its manifest sealed. Direct solo starts at
        // the chapter gate remain open to late arrivals, as before.
        closedTrip=true;
        return true;
    }
    private bool AuthorizeDeparture(int pid,int area)
    {
        if(pid<=0 || area<1 || area>9)return false;
        if(journey)return Admits(pid);
        if(SeatOf(pid)>=0)return EmbarkTable(pid,area);
        return !closedTrip && Count()==0;
    }
    private string BenchName(int i,bool sailing)
    {
        int pid=sailing?ids[i]:benches[i];if(pid<=0)return "";
        var peer=VRCPlayerApi.GetPlayerById(pid);
        string id=Utilities.IsValid(peer)?peer.displayName:"#"+pid;
        // Display names are untrusted and may contain TMP delimiters.
        id=id.Replace("<","(").Replace(">",")").Replace("\n"," ").Replace("\r"," ");
        if(id.Length>12)id=id.Substring(0,12);
        for(int j=0;j<id.Length;j++)
            if(displayGlyphs.IndexOf(id[j])<0){id="#"+pid;break;}
        return (sailing?"":(i%4+1)+" ")+(sailing?"":i%4==0?"◆ ":(crewReady&(1<<i))!=0?"+ ":"- ")+id;
    }
    // A temporary claim only carries a table marker, chapter and tier to a
    // new instance. No names, platform IDs or lock settings.
    [UdonSynced] private int[] moorings=new int[6];
    private int passStamp,passPlan,passAt;
    private bool passLoaded;
    private float reunionAt;
    private int Moment()
    {
        return (int)((System.DateTime.UtcNow.Ticks-637134336000000000L)/10000000L);
    }
    private bool ValidSlip(int stamp,int plan,int age)
    {
        int dock=plan/100,area=plan/10%10,tier=plan%10;
        return stamp>0 && age>=0 && age<900 && dock>=1 && dock<=6 && area>=1 && area<=9 && tier>=0 && tier<=4;
    }
    private bool HasSlip()
    {
        return passStamp>0 && ValidSlip(passStamp,passPlan,Moment()-passAt);
    }
    private void ReadFerry()
    {
        passStamp=Read("ferry.moor");passPlan=Read("ferry.plan");passAt=Read("ferry.signed");
        passLoaded=HasSlip();
        if(!passLoaded && passStamp!=0)DiscardPass();
    }
    private void DiscardPass()
    {
        passStamp=0;passPlan=0;passAt=0;passLoaded=false;reunionAt=0;
        PlayerData.SetInt("ferry.moor",0);
        PlayerData.SetInt("ferry.plan",0);
        PlayerData.SetInt("ferry.signed",0);
    }
    private void Carry(int seat)
    {
        if(seat<0 || seat>=24 || inForest || lesson>0 || training){Toast(L("先点一张空桌"));return;}
        int table=seat/4;
        if(moorings[table]<=0)return;
        passStamp=moorings[table];passPlan=(table+1)*100+itinerary[table]*10+crewLevel[table];
        passAt=Moment();passLoaded=false;
        PlayerData.SetInt("ferry.moor",passStamp);
        PlayerData.SetInt("ferry.plan",passPlan);
        PlayerData.SetInt("ferry.signed",passAt);
        Chime(0);Toast(L("已存票")+"    ·    "+MapName(itinerary[table])+"    ·    15 min");
    }
    // Matching is a convenience for open tables. A marker alone grants no
    // access to a locked table, a launched voyage or chapter progression.
    private bool Rendezvous(int pid,int stamp,int plan,int path,int lamps,int routes)
    {
        if(pid<=0 || IndexOf(pid)>=0 || SeatOf(pid)>=0 || !ValidSlip(stamp,plan,0))return false;
        int table=-1,preferred=plan/100-1;
        for(int i=0;i<6;i++)
        {
            if(moorings[i]==stamp && benches[4*i]>0){table=i;break;}
            if(benches[4*i]==0 && (table<0 || i==preferred))table=i;
        }
        if(table<0 || (shutters&(1<<table))!=0 || Filled(table)>=4)return false;
        bool first=benches[4*table]==0;
        if(!SeatAction(pid,table,path,lamps,routes))return false;
        if(first)
        {
            moorings[table]=stamp;itinerary[table]=plan/10%10;crewLevel[table]=plan%10;
        }
        return true;
    }
    [NetworkCallable(maxEventsPerSecond:2)]
    public void Reunite(int stamp,int plan,int path,int lamps,int routes)
    {
        var source=NetworkCalling.CallingPlayer;
        if(Networking.IsOwner(gameObject) && Utilities.IsValid(source) &&
            Rendezvous(source.playerId,stamp,plan,path,lamps,routes))RequestSerialization();
    }
    private void Claim()
    {
        if(inForest || training || lesson>0 || SeatOf(myId)>=0 || !passLoaded || reunionAt>0)return;
        if(!HasSlip()){DiscardPass();berthInfo=0;Toast(L("船票已过期"));return;}
        reunionAt=Time.time+5f;
        if(Networking.IsOwner(gameObject))
        {
            if(Rendezvous(myId,passStamp,passPlan,resume,v.lamps,v.Passes()))RequestSerialization();
            else reunionAt=Time.time;
        }
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Reunite),passStamp,passPlan,resume,v.lamps,v.Passes());
    }
    private void CheckClaim()
    {
        int seat=SeatOf(myId);
        if(seat>=0 && moorings[seat/4]==passStamp)
        {
            DiscardPass();berthInfo=0;
            Chime(0);Toast(L("已会合")+"   ·   "+(seat/4+1));
        }
        else if(Time.time>=reunionAt)
        {
            reunionAt=0;Toast(L("暂时无法会合，请检查人数与锁队"));
        }
    }
    private void SlipPage(int table)
    {
        bool offer=table<0 && passLoaded && HasSlip();
        bool saved=table>=0 && passStamp==moorings[table] && HasSlip() &&
            passPlan==(table+1)*100+itinerary[table]*10+crewLevel[table];
        if(offer)
        {
            int t=passPlan%10,area=passPlan/10%10;
            ledger.text=L("换房继续")+"   ·   "+MapName(area)+"   ·   "+L(tiers[area==6 && t>1?1:t])+
                "\n"+L("点会合找回队友，先到者带队\n请确认关卡和难度，重新准备");
        }
        navigation[13].text=offer?reunionAt>0?L("会合中"):L("会合"):table<0?L("选队"):saved?L("已存票"):L("存船票");
        navigation[14].text=L("返回");
        navigation[15].text=offer || saved?L("弃票"):L("漫游");
    }
    private int berthInfo;
    private void DrawHall()
    {
        int seat=SeatOf(myId), table=seat<0?-1:seat/4;
        seenTable=SeenPlan(myId,0);seenReady=crewReady;seenLock=shutters;
        int code=aimed<0?-1:codes[aimed];
        int inspect=code>=50 && code<=55 ? code-50 : table;
        bool captain=seat>=0 && seat%4==0;
        if(table>=0)destination=itinerary[table];
        int area=inspect>=0?itinerary[inspect]:destination;
        if(area<=0)area=1;
        int level=inspect>=0 && Filled(inspect)>0?crewLevel[inspect]:difficulty;
        menuTitle.text=L("组队大厅");
        armorTab.text=berthInfo==2?L("返回"):L("规则");
        smithTab.text=L("收起");
        for(int i=0;i<6;i++)
        {
            int players=Filled(i);
            settings[i].text=(table==i?"◆ ":"")+(i+1)+"    "+players+"/4"+((shutters&(1<<i))!=0?"  ×":"");
        }
        settings[6].text=seat<0?L("选队"):captain?L("队长"):(crewReady&(1<<seat))!=0?L("取消准备"):L("准备");
        settings[7].text=table>=0 && (shutters&(1<<table))!=0?L("解锁"):L("锁队");
        settings[8].text=L("离队");
        string people="";
        if(inspect>=0)
        {
            for(int j=0;j<4;j++)
            {
                int s=inspect*4+j;
                if(benches[s]>0)people+=(j==2?"\n":"")+BenchName(s,false)+"   ";
            }
        }
        if(inForest && inspect<0)
        {
            int shown=0;
            for(int j=0;j<4;j++)if(ids[j]>0)
            {
                if(shown==2)people+="\n";
                people+=BenchName(j,true)+"  ";shown++;
            }
            area=chapter==0?(procession?9:8):chapter;
        }
        if(people=="")people=L("点空桌建队，点已有队伍加入");
        string status=inForest?L("同行"):journey?L("闯关中 · 可漫游"):seat<0?L("一桌至多四人"):!captain?L("准备后等队长出发"):MayLaunch(myId,destination)?L("全员就绪"):L("未准备或缺少界灯");
        ledger.text=berthInfo==1?L("队长在本世界选 New Instance → Invite\n直接邀请队员，或 Lock 后 Drop Portal（好友可见）\n每人先存船票，换房后 15 分钟内点「会合」"):
            berthInfo==2?L("每个实例同时一队，全员准备后队长出发\n锁队只限制加入，独立房间选「私人实例」\n先存船票可换房会合，保留个人存档"):
            people+"\n"+status+"   ·   "+MapName(area)+"   ·   "+L(tiers[area==6 && level>1?1:level]);
        navigation[10].text="←";
        navigation[11].text=L(tiers[table<0?difficulty:crewLevel[table]])+L(" · 难度");
        navigation[12].text="→";
        navigation[13].text=L("本局出发");
        navigation[14].text=L("私人实例");
        navigation[15].text=L("漫游");
        navigation[16].text=L("行囊");
        if(berthInfo==1)SlipPage(table);
    }
    private void HallPress(int key)
    {
        int seat=SeatOf(myId);
        if(key==67){Close();return;}
        // The page refreshes less often than the input ray. Never take a
        // click against a newer plan than the one on the visible page.
        if((key==56 || key==57 || key>=60 && key<=63) &&
           (seenTable!=SeenPlan(myId,0) || seat>=0 && (key==56 && ((seenReady^crewReady)&(1<<seat))!=0 ||
               key==57 && ((seenLock^shutters)&(1<<(seat/4)))!=0)))
        {DrawMenu();return;}
        if(berthInfo==1)
        {
            if(key==63)
            {
                if(seat>=0)Carry(seat);
                else if(passLoaded)Claim();
                else berthInfo=0;
                DrawMenu();return;
            }
            if(key==65 && HasSlip() && (seat<0 && passLoaded ||
                seat>=0 && passStamp==moorings[seat/4] && passPlan==(seat/4+1)*100+itinerary[seat/4]*10+crewLevel[seat/4]))
            {
                if(reunionAt<=0){DiscardPass();berthInfo=0;DrawMenu();}
                return;
            }
        }
        if(key==64 || key==49 || key==68)
        {
            int k=key==64?1:2;berthInfo=berthInfo==k?0:k;
            DrawMenu();return;
        }
        berthInfo=0;
        if(key==66){pick=13;DrawMenu();return;}
        if(key==65){VisitLake();return;}
        if(key>=60 && key<=62)
        {
            if(seat<0){Toast(L("先点一张空桌"));return;}
            if(seat%4!=0){Toast(L("队长选择目的地"));return;}
            int map=itinerary[seat/4],level=crewLevel[seat/4];
            if(key==61)level=(level+1)%5;else map=(map+(key==60?7:9))%9+1;
            Ticket(820+map,level);DrawMenu();return;
        }
        if(key>=50 && key<=58)
        {
            if(inForest || training || lesson>0){Toast(L("回驿后组队"));return;}
            int action=key-50;
            if(action<6)
            {
                if(seat>=0 && seat/4==action)return;
                if((shutters&(1<<action))!=0){Toast(L("已锁队"));return;}
                if(Filled(action)>=4){Toast(L("已满四人"));return;}
            }
            if(action==6 && (seat<0 || seat%4==0)){Toast(L("队长默认准备"));return;}
            if(action==7 && (seat<0 || seat%4!=0)){Toast(L("仅队长可锁队"));return;}
            Ticket(810+action,resume);
        }
        if(key==63)
        {
            if(journey){Toast(L("闯关中 · 可漫游"));return;}
            if(seat<0){Toast(L("先点一张空桌"));return;}
            if(seat%4!=0){Toast(L("等队长出发"));return;}
            if(!MayLaunch(myId,destination)){Toast(L("未准备或缺少界灯"));return;}
            if(destination>=8){Embark(destination==9);return;}
            Close();Touch(destination==1?2:destination+14);return;
        }
        DrawMenu();
    }
    [HideInInspector] public bool roaming;
    private bool quiet;
    private void VisitLake()
    {
        if(roaming){Open(74);return;}
        if(!restored || training || lesson>0 || inForest || dead || slot>=0)
        {Toast(L("回驿后漫游"));return;}
        Close();display=false;roaming=true;windMark=-1;
        camp.gameObject.SetActive(false);ramble.Stage(true);
        blade.Restore(1);Go(ramble.landing);
        Toast(L("云栖泽    ·    触碰金环收录风景，红火邀战"));
    }
    private void BackToQuay(bool home)
    {
        if(!roaming)return;
        roaming=false;ramble.Stage(false);windMark=-1;quiet=false;
        hud.gameObject.SetActive(true);
        if(!home)return;
        blade.Restore(1);v.Scene(0);
        Go(Vacant(innPads));Toast(L("余灯驿站"));
    }
    private void QuayTap(int n)
    {
        if(!roaming)return;
        if(n==800){BackToQuay(true);return;}
        if(n==865){berthInfo=1;Open(73);return;}
        if(n>=830 && n<=835)
        {
            int table=n-830;
            int seat=SeatOf(myId);
            if(seat<0 || seat/4!=table)
            {
                if((shutters&(1<<table))!=0){Toast(L("已锁队"));return;}
                if(Filled(table)>=4){Toast(L("已满四人"));return;}
                Ticket(810+table,resume);
            }
            berthInfo=0;Open(73);return;
        }
        ramble.Command(n);
    }
    // Use positions VRChat already provides, only while the local map is
    // open. Never send a separate stream of player coordinates.
    public Transform[] companionPins;
    public Transform mapSignal;
    public void PlotPals(Vector3 home)
    {
        int seat=SeatOf(myId);
        const float scale=628f/168f;
        for(int i=0;i<4;i++)
        {
            var pin=companionPins[i];
            int pid=seat<0?0:benches[(seat/4)*4+i];
            bool show=false;
            if(pid>0 && pid!=myId)
            {
                VRCPlayerApi peer=VRCPlayerApi.GetPlayerById(pid);
                if(Utilities.IsValid(peer))
                {
                    Vector3 offset=peer.GetPosition()-home;
                    show=Mathf.Abs(offset.x)<82 && Mathf.Abs(offset.z)<82;
                    if(show)pin.localPosition=new Vector3(offset.x*scale,offset.z*scale,0f);
                }
            }
            if(pin.gameObject.activeSelf!=show)pin.gameObject.SetActive(show);
        }
        Vector3 point=markerPos-home;
        bool pinHere=Time.time<markerUntil && Mates(myId,markerSource) &&
            Mathf.Abs(point.x)<82 && Mathf.Abs(point.z)<82;
        if(mapSignal.gameObject.activeSelf!=pinHere)mapSignal.gameObject.SetActive(pinHere);
        if(pinHere)
        {
            mapSignal.localPosition=new Vector3(point.x*scale,point.z*scale,0f);
            mapSignal.localScale=Vector3.one*(1+.126f*Mathf.Sin(Time.time*5f));
        }
    }
    private void DrawLake()
    {
        menuTitle.text=L("云栖泽");
        armorTab.text=L("组队");smithTab.text=L("收起");
        ledger.text=ramble.Goal()+"\n"+(berthInfo==5?L("收景后可传送  ·  粉圈是队友，青框是信号"):L("金环收景   ·   螺匣藏珍   ·   红火邀战"));
        ramble.Plot(aimed<0?-1:codes[aimed]);
        PlotPals(ramble.land.transform.position);
        for(int i=0;i<5;i++)settings[i].text=(i+1)+"  "+ramble.Landmark(i);
        settings[5].text=L("回渡口");
        settings[6].text=ramble.HourName()+" →";
        settings[7].text=L("摄影");
        settings[8].text=L("回驿");
        for(int i=0;i<4;i++)navigation[10+i].text=ramble.mapKeys[i]+"  "+ramble.Beast(i);
        int wind=Mathf.CeilToInt(wishReady-Time.time);
        navigation[14].text=L("行囊");navigation[15].text=wind>0?L("放天灯")+"  "+wind:L("放天灯");navigation[16].text=L("收起");
    }
    private void LakePress(int n)
    {
        if(n==68){berthInfo=0;pick=73;DrawMenu();return;}
        if(n==67 || n==66){Close();return;}
        if(n==64){pick=13;DrawMenu();return;}
        if(n==49){berthInfo=berthInfo==5?0:5;DrawMenu();return;}
        if(n==65){Kindle();return;}
        if(n>=60 && n<=63)
        {
            string s=n==60?L("西南浅滩"):n==61?L("西北花坡"):n==62?L("东北瀑前"):L("东南山脊");
            Toast(ramble.Beast(n-60)+"  ·  "+s);Close();return;
        }
        if(n==58){BackToQuay(true);return;}
        if(n==56){ramble.Command(855);DrawMenu();return;}
        Close();
        if(n==57){ramble.Command(856);return;}
        if(n==55){ramble.Command(857);return;}
        if(n>=50 && n<=54)ramble.Command(n+820);
    }


    private float wishReady,calmTo;
    private void Kindle()
    {
        if(!roaming || !Utilities.IsValid(me))return;
        if(ramble.hunt>=0){Toast(L("先离开猎场"));return;}
        if(Time.time<wishReady){Toast(L("风还没来")+"  "+Mathf.CeilToInt(wishReady-Time.time));return;}
        var origin=me.GetPosition();
        if(!ramble.LightSky(myId,origin,0))return;
        wishReady=Time.time+8f;calmTo=Time.time+4.8f;
        Close();Chime(4);
        if(VRCPlayerApi.GetPlayerCount()>1)
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(FloatEmber),origin,Networking.GetServerTimeInSeconds());
    }
    // Cosmetic only. Don't trust a caller-supplied name or platform position.
    [NetworkCallable(maxEventsPerSecond:1)]
    public void FloatEmber(Vector3 origin,double stamp)
    {
        if(!roaming || lightFX || ramble.hunt>=0)return;
        var peer=NetworkCalling.CallingPlayer;
        if(!Utilities.IsValid(peer) || peer.isLocal || !((origin-peer.GetPosition()).sqrMagnitude<=49f))return;
        double delay=DawnClock.Delta(Networking.GetServerTimeInSeconds(),stamp);
        if(delay>=-.64 && delay<3.5)ramble.LightSky(peer.playerId,origin,Mathf.Max(0,(float)delay));
    }

    private void Ticket(int n,int data)
    {
        if(n==2 || n==15 || n==48 || (n>=16&&n<=21))
        {
            if(journey && !Admits(myId)){Toast(L("队伍已封 · 可漫游或另开实例"));return;}
            if(!journey && SeatOf(myId)>=0 && !MayLaunch(myId,n==48?8+data:n==2?1:n==15?1:n-14))
            {Toast(L("请等全员准备后由队长出发"));return;}
        }
        if(Networking.IsOwner(gameObject))Book(myId,n,data,v.lamps,v.Passes());
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Board),n,data,v.lamps,v.Passes(),SeenPlan(myId,n));
    }
    [NetworkCallable(maxEventsPerSecond:6)]
    public void Board(int n,int data,int lights,int paths,int shown)
    {
        VRCPlayerApi p=NetworkCalling.CallingPlayer;
        if(!Networking.IsOwner(gameObject) || !Utilities.IsValid(p))return;
        // Only accept a request for the itinerary that the sender saw.
        if(shown!=SeenPlan(p.playerId,n))return;
        Book(p.playerId,n,data,lights,paths);
    }
    private void Book(int pid,int n,int data,int lights,int paths)
    {
        if(pid<=0)return;
        if(n>=821 && n<=829)
        {
            if(PlanTable(pid,n-820,data))RequestSerialization();
            return;
        }
        if(n>=810 && n<=818)
        {
            if(SeatAction(pid,n-810,data,lights,paths))RequestSerialization();
            return;
        }
        if(n==48)
        {
            if((journey && chapter!=0) || fight)return;
            if(data<0 || data>1 || !AuthorizeDeparture(pid,8+data))return;
            int seat=Register(pid);if(seat<0)return;
            joinedLights[seat]=lights&127;joinedPaths[seat]=paths;
            if(!journey)
            {
                chapter=0;state=0;shore=0;echo=0;duet=0;
                procession=data==1;
                journey=true;fight=false;down=0;beds=0;motion=0;run++;
            }
            RequestSerialization();return;
        }
        if(fight||n!=2&&(n<15||n>21))return;
        int c=n<16?1:n-14;
        int mask=lights&127, common=paths;
        int required=v.Required(c);
        if((mask&required)!=required || !AuthorizeDeparture(pid,c))return;
        if(journey)
        {
            if(chapter!=c||Finished()||v.Missing(c,mask)!="")return;
            int late=Register(pid);if(late<0)return;
            joinedLights[late]=mask;joinedPaths[late]=paths;RequestSerialization();return;
        }
        for(int k=0;k<4;k++)if(ids[k]!=0&&ids[k]!=pid){mask&=joinedLights[k];common&=joinedPaths[k];}
        int need=v.Required(c);
        if((mask&need)!=need)return;
        int join=Register(pid);if(join<0)return;
        joinedLights[join]=lights;joinedPaths[join]=paths;
        chapter=c;shore=mask;echo=0;duet=0;
        journey=true;fight=false;beds=0;down=0;motion=0;run++;
        if(c==1)
        {
            tickets[join]=data&Route;
            state=n==15?0:data&Route;
            for(int k=0;k<4;k++)if(ids[k]!=0)state&=tickets[k];
            if((state&Span)==0)state&=~(Under|Walked|Gate|ShieldWall|Shrine|ForgeSword|Stag|Lamp);
            ResetFoes(1);
        }
        else
        {
            state=v.Resume(c,data,common,Count()>1);
            v.ResetBattle(false);
        }
        RequestSerialization();
    }
    public void Send(int n,int data)
    {
        if(Networking.IsOwner(gameObject)) Resolve(myId,n,data);
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Ask),n,data);
    }
    [NetworkCallable(maxEventsPerSecond: 16)]
    public void Ask(int n,int data)
    {
        VRCPlayerApi p=NetworkCalling.CallingPlayer;
        if(Networking.IsOwner(gameObject)&&Utilities.IsValid(p)) Resolve(p.playerId,n,data);
    }
    private void Remove(int i)
    {
        if(i<0)return;
        ids[i]=0;tickets[i]=0;joinedLights[i]=0;joinedPaths[i]=0;down&=~(1<<i);expire[i]=0;recovery[i]=0;
        if(Count()==0){closedTrip=false;chapter=0;journey=false;procession=false;fight=false;motion=0;state=0;beds=0;}
    }
    private int Register(int pid)
    {
        int i=IndexOf(pid);
        if(i>=0)return i;
        for(int k=0;k<4;k++) if(ids[k]==0){ ids[k]=pid; return k; }
        return -1;
    }
    private void ResetFoes(int from)
    {
        for(int i=from;i<8;i++){rounds[i]++;foes[i].ResetFight();}
    }
    private void Resolve(int pid,int n,int data)
    {
        int i=IndexOf(pid);
        if(n==50 && SeatOf(pid)>=0)return;
        if(n==50 && !journey && data>=0 && data<5)
        {
            difficulty=data;assist=data==0;
        }
        else if(n==22&&i>=0)
        {
            Remove(i);
        }
        else if(i>=0 && journey)
        {
            if(n==71 && data==DeathStamp(i) && (down&(1<<i))==0) {
                down|=1<<i;
                expire[i]=DawnClock.After(Networking.GetServerTimeInSeconds(),20.0);
            }
            else if(n==72 && data>=0 && data<4 && data!=i && (down&(1<<i))==0 && (down&(1<<data))!=0)
            {
                VRCPlayerApi a=VRCPlayerApi.GetPlayerById(pid);
                VRCPlayerApi b=VRCPlayerApi.GetPlayerById(ids[data]);
                if(!Utilities.IsValid(a)||!Utilities.IsValid(b)||Vector3.Distance(a.GetPosition(),b.GetPosition())>3.5f)return;
                recovery[data]++;down&=~(1<<data);
            }
            else if((down&(1<<i))==0)
            {
                if(n>=90&&n<=92)ScoreBell(pid,n-90,data);
                else if(chapter==0)return;
                else if(chapter>1)v.Act(n,data);
                else if(n==23)state|=Bramble|Side;
                else if(n==24)state|=Sword|Side;
                else if(n==25&&Has(Sword)) state|=Step;
                else if(n==26&&Has(Step)) state|=Snare;
                else if((n==27||n==28||n==29)&&Has(Warden)&&!Has(Span)&&motion==0)
                {
                    if(n==27 && Has(Tilt))state|=Cut;
                    else if(n==27)motion=1;
                    else if(n==28&&!Has(Tilt))motion=2;
                    else if(n==29&&Has(Tilt))motion=3;
                    bridgeTime=Networking.GetServerTimeInSeconds();
                }
                else if(n==31 && Has(Warden|Step|Span|Side)) state|=ForgeSword;
                else if(n==34 && (Has(Tilt)||Has(Span)))state|=Chart;
                else if(n==35 && Has(Span))state|=Under|Walked;
                else if(n==37 && Has(Under))state|=ShieldWall;
                else if(n==39 && Has(Under))state|=Gate;
                else if(n==40 && Has(Under))state|=Shrine;
                else if(n==41 && Has(Under|ForgeSword)&&!Has(Stag)&&!fight)
                {
                    state|=Shrine;fight=true;wave++;beds=0;down=0;
                    for(int j=0;j<3;j++)cooldown[j]=0;
                    ResetFoes(6);
                }
                else if(n>=42 && n<=44 && fight)beds|=1<<(n-42);
                else if(n==45&&Has(Stag))state|=Lamp;
                else if(n==74) state|=Side;
                else if(n==75&&Has(Span))state|=Walked;
            }
        }
        RequestSerialization();
    }
    public int Trainer(){return trainer;}
    private int DeathStamp(int i){return run*1000003+wave*3001+wipe*101+recovery[i];}
    public void Die()
    {
        if(roaming){ramble.Retreat();return;}
        if(dead || !inForest)return;
        dead=true; blade.CancelInput();
        deathToken=DeathStamp(slot);retryDown=Time.time+1.1f;Send(71,deathToken);
    }
    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        if(!Networking.IsOwner(gameObject))return;
        StandUp(SeatOf(player.playerId));
        Remove(IndexOf(player.playerId)); RequestSerialization();
    }
    public override void OnOwnershipTransferred(VRCPlayerApi player)
    {
        if(player.isLocal) SendCustomEventDelayedSeconds(nameof(_Collect),1.5f);
    }
    public void _Collect()
    {
        if(!Networking.IsOwner(gameObject))return;
        for(int i=0;i<4;i++)if(ids[i]>0&&!Utilities.IsValid(VRCPlayerApi.GetPlayerById(ids[i])))Remove(i);
        for(int i=23;i>=0;i--)if(benches[i]>0&&!Utilities.IsValid(VRCPlayerApi.GetPlayerById(benches[i])))StandUp(i);
        RequestSerialization();
    }
    public override void OnPlayerRespawn(VRCPlayerApi p)
    {
        if(!p.isLocal)return;
        Close();blade.CancelInput();
        if(roaming)BackToQuay(true);
        else if(inForest)Go(Checkpoint());
        else if(training)EndTraining();
    }
    private bool Occupied()
    {
        for(int i=0;i<4;i++)
        {
            if(ids[i]==0)continue;
            VRCPlayerApi p=VRCPlayerApi.GetPlayerById(ids[i]);
            if(!Utilities.IsValid(p))continue;
            Vector3 pos=p.GetPosition();
            if(Mathf.Abs(pos.x)<2.1f && pos.y>-.75f && pos.z>72.35f && pos.z<80.9f)return true;
        }
        return false;
    }
    private void Direct()
    {
        if(!journey || !Networking.IsOwner(gameObject))return;
        bool dirty=false;double now=Networking.GetServerTimeInSeconds();
        if(motion!=0)
        {
            if(motion==1 && Occupied())
            {
                motion=4;dirty=true;
            }
            else if(motion==4)
            {
                if(!Occupied()){motion=1;bridgeTime=now;dirty=true;}
            }
            else if(DawnClock.Delta(now,bridgeTime)>(motion==3?3.0:1.85))
            {
                if(motion==1)state|=Span;
                if(motion==2)state|=Tilt;
                if(motion==3)state&=~(Tilt|Cut);
                motion=0;dirty=true;
            }
        }
        if(chapter>1)dirty=v.Tick()||dirty;
        else if(chapter==1 && Has(Step)&&!Has(Warden)&&foes[3].Slain()){state|=Warden;dirty=true;}
        if(chapter==1&&fight&&foes[6].Slain()){state|=Stag;StampVictory();fight=false;down=0;dirty=true;}
        if(down!=0)
        {
            int n=0;
            for(int i=0;i<4;i++)
            {
                if(ids[i]==0) continue;
                if((down&(1<<i))==0)n++;
                else if(!DawnClock.Active(now,expire[i]))
                {
                    down&=~(1<<i);recovery[i]+=2;dirty=true;
                }
            }
            if(n==0){fight=false;beds=0;down=0;wipe++; if(chapter>1)v.ResetBattle(true);else if(chapter==1)ResetFoes(Has(Shrine)?6:1);dirty=true;}
        }
        if(dirty)RequestSerialization();
    }
    // Use the seat in the running manifest. Player IDs need not be
    // contiguous, and an empty seat stays empty when a teammate leaves.
    public int ArrivalSeat(){return Count()>1?slot:-1;}
    public Vector3 DeckArrival(Vector3 solo){return Count()>1?Vacant(innPads):solo;}
    private Vector3 Checkpoint()
    {
        if(atNight)return watch.pier+new Vector3((slot%2==0?-1:1)*1.18f,.12f,-5.7f+slot/2*1.45f);
        if(chapter>1)return v.Checkpoint();
        int seat=ArrivalSeat();
        if(fight)return seat<0?new Vector3(14,.09f,106):PartyFooting.ForestFight(seat);
        if(Has(Shrine))return PartyFooting.Group(new Vector3(14,.09f,93),seat,false);
        if(Has(Under))return PartyFooting.Group(new Vector3(0,-3.9f,74),seat,true);
        if(Has(Warden))return PartyFooting.Group(new Vector3(0,.1f,85),seat,false);
        if(Has(Step))return PartyFooting.Group(new Vector3(-13,.1f,76),seat,false);
        return PartyFooting.Group(new Vector3(0,.1f,60),seat,false);
    }
    // Stagger initial arrivals and returns. Never move another player. A
    // stable first pick separates arrivals on the same network frame, then
    // one snapshot of nearby feet lets later visitors skip occupied pads.
    public Vector3[] innPads,quayPads;
    private VRCPlayerApi[] arrivalCheck=new VRCPlayerApi[80];
    private bool faceQuay;
    private Vector3 Vacant(Vector3[] spots)
    {
        int first=Mathf.Max(0,myId-1)%spots.Length;
        int size=VRCPlayerApi.GetPlayerCount();
        if(size<=1 || size>arrivalCheck.Length)return spots[first];
        VRCPlayerApi.GetPlayers(arrivalCheck);
        int used=0;
        for(int k=0;k<size;k++)
        {
            VRCPlayerApi visitor=arrivalCheck[k];
            if(!Utilities.IsValid(visitor) || visitor.isLocal)continue;
            Vector3 p=visitor.GetPosition();
            if((p-spots[0]).sqrMagnitude>17*17)continue;
            for(int j=0;j<spots.Length;j++)
                if((p-spots[j]).sqrMagnitude<1.38f*1.38f)used|=1<<j;
        }
        for(int n=0;n<spots.Length;n++)
        {
            int j=(first+n)%spots.Length;
            if((used&(1<<j))==0)return spots[j];
        }
        return spots[first];
    }
    public void Go(Vector3 p)
    {
        faceQuay=roaming && (p-ramble.landing).sqrMagnitude<.01f;
        landing=faceQuay?Vacant(quayPads):p;
        moveTo=Time.frameCount+2;
        blade.CancelInput(); Close();
    }
    private void ReceiveState()
    {
        int i=IndexOf(myId);
        bool f=i>=0 && journey;
        if(f)trainer=0;
        bool t=trainer==myId && myId>0;
        if(roaming && (t||f))BackToQuay(false);
        if(lesson>0 && (t || f))LeaveLesson(false);
        if(!journey && i!=slot)Toast(i>=0?L("已入队   ·   一同前往青色灯门"):L("已离队   ·   留在篝火旁等候"));
        slot=i;
        if(markerUntil>Time.time && (!Mates(myId,markerSource)||f!=inForest))markerUntil=0;
        if(lesson==0 && t!=training)
        {
            training=t;display=false;
            if(t){Go(new Vector3(-11,.08f,1.8f));Toast(L("鹿角桩   ·   挡、弹、闪   /   离开训练圈结束"));}
            blade.Restore(1f);
        }
        if(f!=inForest || (f&&seenRun!=run))
        {
            if(f && custom)Close();
            inForest=f; display=false;seenRun=run;
            dead=false;old=-1;seenWave=wave;seenWipe=wipe;
            if(i>=0)seenRevive=recovery[i];
            bool leaving=atNight;
            atSea=f&&chapter>=2;atNight=f&&chapter==0;
            if(leaving)watch.view.Land(false,0);
            v.Scene(f?chapter:0);
            if(atNight){camp.gameObject.SetActive(false);watch.view.Land(true,watch.epoch==run?watch.District():0);}
            blade.Restore(1f);
            if(f)
            {
                if(!atSea&&!atNight)resume=state&Route;
                Go(Checkpoint());Chime(3);
                Toast(atNight?(procession?L("百面潮    ·    九波百影，击破金枫灯震退敌群"):L("夜航    ·    七种原型可试用，连击蓄满自动爆发")):atSea?v.Title(chapter)+"    ·    "+v.Boss():L("苔铃林庭   ·   沿鹿印寻找巨钟"));
            }
            else
            {
                Go(Vacant(innPads));Toast(L("余灯驿站   ·   可从青灯续行"));
            }
        }
        if(f)
        {
            if(seenWave!=wave)
            {
                seenWave=wave;dead=false;blade.Restore(1f);
                Go(atSea?v.Battle(i):PartyFooting.ForestFight(i));
                Toast(atSea?v.Boss()+L("    ·    观察三座机关"):L("缠根鹿王    ·    先听角上的铜铃"));
            }
            if(seenWipe!=wipe)
            {
                seenWipe=wipe; dead=false;blade.Restore(1f);Go(Checkpoint());
                Toast(atNight?L("夜航翻船   ·   从本段起点再来，保留已得祝福"):L("全队倒地   ·   本轮战斗重开，材料与机关进度保留"));
            }
            if((down&(1<<i))!=0) dead=true;
            else if(dead && (seenRevive!=recovery[i]|| Finished()))
            {
                dead=false; blade.Restore(.45f);
                if(recovery[i]-seenRevive>1) Go(Checkpoint());
                Toast(L("重新起身   ·   短暂无敌"));
            }
            else if(dead && Time.time>=retryDown && deathToken==DeathStamp(i))
            {
                retryDown=Time.time+1.1f;Send(71,deathToken);
            }
            seenRevive=recovery[i];
            if(atNight)old=state;
            if(state!=old && atSea)
            {
                v.Record(old);old=state;saved=L("已记录");changeAt=Time.time+2.6f;
            }
            if(state!=old)
            {
                int changed=old<0?0:state&~old;
                int add=(state&Permanent)&~history;
                history|=state&Permanent;
                resume=state&Route;
                v.First(Own(Lamp),Own(ForgeSword),Own(Chart));maxHp=v.Health();
                if((add&Side)!=0)Toast(L("发现断桥侧路    青藤纤维  +4"));
                if((changed&Bramble)!=0)Toast(L("枯枝落下了    ·    西边露出一条小路"));
                if((changed&Sword)!=0){Chime(1);Toast(L("借得芽纹剑   ·   按住攻击蓄力，松开施放断根斩"));}
                if((changed&Step)!=0)Toast(L("短梯落锁"));
                if((changed&Warden)!=0){Chime(1);Toast(L("祭所重归安静    ·    ")+(Own(ForgeSword)?L("锻台已开放"):L("精粹 +3")));}
                if((changed&Tilt)!=0)Toast(L("桥侧透出一道光"));
                if((changed&Span)!=0){Chime(3);Toast(L("铜轴落锁 · 南台有动静"));}
                if((changed&ShieldWall)!=0)Toast(L("落枝已挡住孢子    ·    沿青色箭头上木坡"));
                if((changed&Gate)!=0)Toast(L("捷径已开"));
                if((changed&ForgeSword)!=0){Chime(1);Toast(L("定型完成"));}
                if((changed&Stag)!=0){Chime(3);Toast(L("鹿王俯首"));}
                if((changed&Lamp)!=0)
                {
                    Chime(4);blade.Restore(1f);petals.Play();Reward(1);
                    Toast(L("森灯亮了   ·   生命上限 ")+maxHp+"    /    "+v.gained);
                }
                if((changed&Chart)!=0){Chime(1);Toast(L("修理图 · 木肋弯，桥轴直"));}
                old=state; Save();
            }
        }
        cleared=chapter==1&&Has(Stag);trap=chapter==1&&Has(Snare);cover=chapter==1&&Has(ShieldWall);
        playing=f||training||display||roaming&&!ramble.photo;
        bladeReady=roaming||Own(ForgeSword)||(f&&chapter==1&&Has(Sword))||training||atSea||atNight;
        if(playing!=advancing && hasJump){advancing=playing;me.SetJumpImpulse(playing?0f:savedJump);}
    }
    private void Show(int index,bool value)
    {
        GameObject o=parts[index];
        if(Utilities.IsValid(o) && o.activeSelf!=value)o.SetActive(value);
    }
    private void Refresh()
    {
        if(roaming)
        {
            ramble.Tables(benches,crewReady,shutters,myId);
            return;
        }
        if(atNight)return;
        if(atSea){v.Paint();return;}
        if(!inForest)
        {
            v.Home(false);
            bool open=Time.time<hatchAt;
            Show(0,Own(Lamp));Show(1,open);Show(27,!open);Show(29,Own(ForgeSword));

            if(display&&!Near(new Vector3(0,0,7),19))display=false;
            return;
        }
        Show(2,!Has(Sword));Show(3,!Has(Step));Show(4,Has(Step));
        Show(5,!trap&&!Has(Warden));Show(6,trap&&!Has(Warden));
        Show(7,!Has(Cut)&&!Has(Span)&&motion!=1);
        Show(8,!Has(Tilt)&&!Has(Span)&&motion!=2);Show(9,Has(Span));Show(10,!Has(Span));
        Show(11,Has(Tilt));Show(12,!Has(Span));Show(13,Has(Span));
        Show(14,!cover);Show(15,cover);Show(16,!Has(Gate));
        Show(17,!cleared);Show(18,Has(Lamp));
        for(int i=0;i<3;i++)
        {
            bool grown=Root(i);
            Show(19+i,(beds&(1<<i))==0&&!cleared);Show(22+i,grown&&!cleared);
        }
        Show(25,!Has(Bramble));Show(26,!Has(Chart));Show(28,!fight&&!cleared);
    }
    private void Animate()
    {
        float t=Time.time;
        if(inForest && !atSea)
        {
            float tilt=Has(Tilt)?1f:0f;
            float fall=Has(Span)?1f:0f;
            if(motion>0&&motion<4)
            {
                float a=Mathf.SmoothStep(0f,1f,(float)DawnClock.Delta(Networking.GetServerTimeInSeconds(),bridgeTime)/(motion==3?3f:1.84f));
                if(motion==1)fall=a;
                if(motion==2)tilt=a;
                if(motion==3)tilt=1-a;
            }
            float shake=inspectAt>0?Mathf.Max(0f,1f-(t-inspectAt)*.65f)*Mathf.Sin((t-inspectAt)*12f)*4f:0;
            bridge.localRotation=Quaternion.Euler(90f*(1f-fall)-tilt*26f-shake,0f,tilt*18f);
        }
        if(!inForest&&Utilities.IsValid(wheel)&&wheelAt>0)wheel.localRotation=Quaternion.Euler(0,0,Mathf.SmoothStep(0f,172f,t-wheelAt));
        float b=t-birdStart;
        if(b<6f && !inForest && b>=0f)
        {
            bird.gameObject.SetActive(true);
            bird.position=new Vector3(-1.65f*Mathf.Sin(b*.52f),1.56f+.39f*Mathf.Sin(b*3f),6.15f+b*1.57f);
            bird.rotation=Quaternion.Euler(0,0,Mathf.Sin(b*9f)*21f);
        }
        else if(bird.gameObject.activeSelf)bird.gameObject.SetActive(false);
    }
    private void LocalTravel()
    {
        Vector3 p=me.GetPosition();
        if(moveTo>=0)
        {
            if(Time.frameCount>=moveTo)
            {
                me.SetVelocity(Vector3.zero);
                me.TeleportTo(landing,lesson>0 || faceQuay?Quaternion.identity:me.GetRotation());
                moveTo=-1;
            }
            return;
        }
        if(roaming){ramble.Travel(p);return;}
        if(lesson>0)
        {
            if(Vector3.Distance(p,lessonPost.position)>4.45f)
            {
                LeaveLesson(false);
                Toast(L("已离开练习圈    ·    点击新手牌可重练"));
            }
            return;
        }
        if(training && Time.time>retryExit && Vector3.Distance(p,new Vector3(-11,0,5))>6.35f){retryExit=Time.time+.7f;trainer=0;}
        if(!inForest) return;
        if(atNight)
        {
            if(p.y< -1.8f || (p-watch.pier).sqrMagnitude>154)Go(Checkpoint());
            return;
        }
        if(atSea){v.Travel(p);return;}
        if(p.y< -6.1f || p.z<40 || p.z>136 || Mathf.Abs(p.x)>35f)
        {
            blade.hp=Mathf.Max(1f,blade.hp-8f);Go(Checkpoint());Toast(L("纸鸟把你带回了安全台"));return;
        }
        if(Time.time>retryTravel)
        {
            if(p.z>=68 && !Has(Side)){Send(74,0);retryTravel=Time.time+.7f;}
            if(Has(Span)&&!Has(Walked)&&p.z<73.5f&&p.y>-.4f){Send(75,0);retryTravel=Time.time+.7f;}
        }
        if(motion==4&&Time.time>alarm){Chime(2);alarm=Time.time+1.25f;}
        if(fight && p.z<103f) Go(ArrivalSeat()<0?new Vector3(14,.1f,106):PartyFooting.ForestFight(slot));
        if(!fight&&!Has(Stag)&&p.z>104f)Go(PartyFooting.Group(new Vector3(14,.1f,99),ArrivalSeat(),false));
    }
    private int allyNear=-1;
    private void Rescue()
    {
        int target=-1;
        for(int i=0;i<4;i++)
        {
            bool on=inForest && (down&(1<<i))!=0 && i!=slot;
            if(fallen[i].gameObject.activeSelf!=on)fallen[i].gameObject.SetActive(on);
            if(!on)continue;
            VRCPlayerApi p=VRCPlayerApi.GetPlayerById(ids[i]);
            if(!Utilities.IsValid(p))continue;
            fallen[i].position=p.GetPosition()+Vector3.up*1.32f;
            if(Near(p.GetPosition(),2.8f))target=i;
        }
        allyNear=target;
        if(dead||target<0||!blade.heldUse){reviveAt=0;pending=-1;return;}
        if(pending!=target){pending=target;reviveAt=Time.time;}
        if(Time.time-reviveAt>=3f){Send(72,pending);pending=-1;blade.CancelInput();}
    }
    private int markerSource;
    private void Ping(int k)
    {
        Vector3 point=me.GetPosition();
        if(k==1||k==2)
        {
            var h=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            point+=h.rotation*Vector3.forward*3.5f;
        }
        Signal(myId,k,point);
        if(SeatOf(myId)>=0 || IndexOf(myId)>=0 && Count()>1)
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(Beacon),k,point);
    }
    [NetworkCallable(maxEventsPerSecond: 3)]
    public void Beacon(int k,Vector3 p)
    {
        var from=NetworkCalling.CallingPlayer;
        if(Utilities.IsValid(from))Signal(from.playerId,k,p);
    }
    // Local presentation only. The network entry above determines the sender.
    public void Signal(int fromId,int k,Vector3 p)
    {
        if(k<0 || k>3 || !Mates(myId,fromId) || roaming && ramble.photo)return;
        markerSource=fromId;
        markerPos=p; markerUntil=Time.time+6f;
        label.text=k==0?L("集合"):(k==1?L("危险"):(k==2?L("有发现"):L("需要帮助")));
        Chime(2);
    }
    private string LessonGoal()
    {
        if(lesson==6)return L("鹿角桩    ·    入门完成    /    左牌重练，右牌回驿");
        if(!blade.drawn || lesson==1)
            return (lesson==1?L("1 / 5    取武器"):L("重新握住武器"))+"    ·    "+(vr?L("任一手按住握把键，松开即脱手"):L("按 T 拔出武器"));
        string guard=vr?(blade.mainLeft?L("右扳机"):L("左扳机")):L("鼠标右键");
        if(lesson==2){
            string tip=blade.weapon==0?L("剑尖"):blade.weapon==2?L("杖头"):blade.weapon==5?L("枪尖"):L("瞄点");
            return L("2 / 5    命中    ·    ")+(vr?tip:L("准星"))+L("对准青色桩心，")+(vr?(blade.mainLeft?L("轻扣左扳机"):L("轻扣右扳机")):L("轻点鼠标左键"));
        }
        if(lesson==3)return L("3 / 5    闪避    ·    白圈快重合时按")+(vr?L("跳跃键（Touch 默认右手 A）"):L("空格键"));
        if(lesson==4)return L("4 / 5    格挡    ·    面向桩心，第一声铃就按住")+guard;
        return L("5 / 5    弹反    ·    先松开，第二声铃响时按")+guard;
    }
    private string LessonCue()
    {
        if(lesson==6)return L("前往火塘敲钟    ·    驿站左侧还有三种自由演练");
        if(custom || blade.selecting)return L("练习已暂停    ·    合上面板后继续");
        if(vr && lesson==1)return L("握把用中指按住    ·    食指扳机出招");
        if(vr && lesson==2 && blade.drawn){
            if(blade.weapon==2 || blade.weapon==5)return L("另一手握住前段杆身    ·    可用双手瞄准");
            return L("换手时先握住同一柄，再松开原手");
        }
        if(!Near(lessonPost.position,3.86f)||Near(lessonPost.position,.68f))return L("请回到桩前的青色脚印处");
        if(lessonHitAt>0)
        {
            if(lessonBell)return lesson==3?L("闪避！"):lesson==4?L("保持格挡"):L("弹反！");
            return lesson==3?L("震地    ·    不能格挡，等白圈收拢"):lesson==4?L("横扫    ·    现在按住防御，直到接触"):L("横扫    ·    先松开防御，等桩心闪星");
        }
        return L("练习不掉血    ·    左牌重练    /    ")+(vr?L("右牌跳过"):L("右牌或 R 跳过"));
    }
    private string Goal()
    {
        if(atNight)return book.Goal();
        if(lesson>0)return LessonGoal();
        if(atSea)return v.Goal();
        if(training)return L("鹿角桩    ·    ")+(trainMode==0?L("听铃弹反"):(trainMode==1?L("踩点闪避"):L("交替对练")))+L("    /    离开训练圈结束");
        if(!inForest)
        {
            if(journey && !Admits(myId))return L("队伍已封 · 可漫游或另开实例");
            if(journey && chapter==0)return L("同伴正在夜航    ·    点行囊上方的夜航帖加入");
            if(journey)return Finished()?L("同伴正在收灯    ·    等候回驿"):fight?L("同伴正在挑战守护者"):(L("同伴在")+v.Title(chapter)+L("    ·    点对应灯座加入"));
            if((v.lamps&1)!=0)return v.Direction();
            if(!belled&&resume==0)
            {
                if((prefs&MetTeacher)==0)return L("入门    ·    ")+(vr?L("指向右前方新手牌扣扳机"):L("瞄准右前方新手牌点左键"))+L("    /    也可直接去火塘敲钟");
                return L("余灯驿站    ·    靠近火塘，敲响头顶的钟");
            }
            return resume==0?L("沿树根走向青色灯门    ·    可在篝火旁组队"):L("青色灯门    ·    从上次的安全点继续");
        }
        if(!Has(Side))return L("林间驿站    ·    沿着鹿印走向断桥");
        if(!Has(Sword))return L("断桥南台    ·    到西侧空心树里，换个角度看看桥");
        if(!Has(Step))return L("树腹    ·    用芽纹剑砍断吊着短梯的藤");
        if(!Has(Warden))return L("荆棘祭所    ·    击败守卫，或用落枝卡住它的盾");
        if(motion==4)return L("落桥区有人    ·    请退回南台插销以外");
        if(Has(Tilt))return L("桥歪了    ·    听听侧洞的回声，拉铃复位");
        if(!Has(Span))return L("北台绞盘    ·    看清哪根藤该留在铜轴旁");
        if(!Has(Under))
        {
            if(!Has(ForgeSword)&&!Has(Walked))return L("祭所北侧    ·    点锻台定型芽纹剑，无需切换武器");
            return L("断桥南台    ·    对准发光梯牌")+(vr?L("扣扳机"):L("点左键"))+L("下到根道");
        }
        if(!Has(Stag) && !fight && Utilities.IsValid(me) && me.GetPosition().y< -1f)
            return L("桥底根道    ·    跟青色箭头走，沿木坡上圣所");
        if(!Has(ForgeSword)&&!Has(Gate))return L("钟下圣所    ·    点开西侧小门，前往荆棘锻台");
        if(!Has(ForgeSword))return L("穿过西侧捷径    ·    点锻台为全队定型，无需换武器");
        if(Has(Lamp))return L("森灯亮了    ·    从庭院回驿，看看盖板下面");
        if(Has(Stag))return L("缠根已断    ·    点亮鹿王身后的森灯");
        if(fight){
            if(foes[6].Broken())return L("鹿王失衡    ·    对准胸前灯核蓄力重击");
            if(Root(0)||Root(1)||Root(2))return L("站到粗根前诱敌冲锋    ·    鹿角逼近时向侧面闪避");
            return beds==7?L("粗根正在恢复    ·    闪开震地，格挡横扫"):L("斩开场边种床    ·    让鹿王冲锋撞上长出的粗根");
        }
        return L("钟下圣所    ·    补满药瓶，去北门唤醒鹿王");
    }
    // Hints are local, never part of the synchronized puzzle snapshot.
    public int[] wispGroup,wispLink;
    public Transform[] wispPlace;
    public float[] wispLift;
    public Mesh[] wispIcon;
    public Mesh wispDrain;
    public string[] wispName;
    public MeshFilter[] wisps;
    public TextMeshProUGUI[] whispers;
    private int[] wispChoice={-1,-1,-1,-1};
    private float[] wispScore={0,0,0,0};
    private int lastWisp;
    private void Nearby(int area,Vector3 eye,int focus)
    {
        if(area==0 && lastWisp==0)return;
        lastWisp=area;
        for(int i=0;i<4;i++){wispChoice[i]=-1;wispScore[i]=9999;}
        if(area>0 && area<=8)for(int i=wispGroup[area];i<wispGroup[area+1];i++)
        {
            Transform t=wispPlace[i];
            if(!t.gameObject.activeInHierarchy)continue;
            int link=wispLink[i];
            if(link>=0 && !targets[link].enabled)continue;
            int key=link>=0?codes[link]:-1;
            bool lit=focus==link && link>=0;
            if(area==8 && !lit)
            {
                if(key>=850 && key<=854 && (ramble.record&(128<<(key-850)))!=0)continue;
                if(key>=840 && key<=846 && (ramble.record&(1<<(key-840)))!=0)continue;
            }
            bool secret=(key>=840&&key<=846) || key==38 || key==32 || key==34 || key>100 && key%100==50;
            Vector3 delta=t.position-eye;
            float r2=delta.sqrMagnitude;
            float limit=secret?(lit?2.6f:1.36f):link<0?5.75f:lit?4.85f:3.95f;
            if(r2>limit*limit || Mathf.Abs(delta.y)>3.45f)continue;
            float score=lit?-2f:r2;
            if(score>=wispScore[3])continue;
            int slot=3;
            while(slot>0 && score<wispScore[slot-1])
            {
                wispScore[slot]=wispScore[slot-1];
                wispChoice[slot]=wispChoice[slot-1];slot--;
            }
            wispScore[slot]=score;wispChoice[slot]=i;
        }
        for(int slot=0;slot<4;slot++)
        {
            MeshFilter icon=wisps[slot];
            int i=wispChoice[slot];
            if(i<0)
            {
                if(icon.gameObject.activeSelf)icon.gameObject.SetActive(false);
                continue;
            }
            int link=wispLink[i];
            bool lit=link==focus && link>=0;
            Vector3 basePoint=wispPlace[i].position;
            Vector3 flat=basePoint-eye; flat.y=0;
            if(flat.sqrMagnitude<.0001f)flat=Vector3.forward;
            float range=flat.magnitude;
            Vector3 p=basePoint+Vector3.up*wispLift[i]-flat.normalized*Mathf.Min(.58f,range*.23f);
            if(link>=0 && (codes[link]%100==7 || codes[link]==41 || codes[link]==39))
                p-=flat.normalized*Mathf.Min(.39f,range*.19f);
            // A sliver above the target is still depth-tested. Do not project
            // signposts through the ceiling or across a locked door.
            if(!lit && Physics.Linecast(eye,p,1,QueryTriggerInteraction.Ignore))
            {
                if(icon.gameObject.activeSelf)icon.gameObject.SetActive(false);
                continue;
            }
            bool high=link>=0 && codes[link]==320 && (state&1024)!=0;
            Mesh desired=high?wispDrain:wispIcon[i];
            if(icon.sharedMesh!=desired)icon.sharedMesh=desired;
            var tr=icon.transform;
            tr.SetPositionAndRotation(p,Quaternion.LookRotation(flat,Vector3.up));
            float scale=lit?1.12f:link<0?.92f:.72f;
            scale*=Mathf.Clamp(.56f+range*.19f,.65f,1.21f);
            if(!lit)scale*=Mathf.SmoothStep(.08f,1f,Mathf.Clamp01(((link<0?5.75f:3.95f)-range)*2.4f));
            // Clamp angular size at touching distance in a headset.
            tr.localScale=Vector3.one*Mathf.Min(scale,Mathf.Max(.038f,(p-eye).magnitude*.56f));
            TextMeshProUGUI word=whispers[slot];
            bool readable=lit || link<0 || range<2.46f;
            if(word.enabled!=readable)word.enabled=readable;
            if(readable)
            {
                string wordText=area==8 && link>=0 && codes[link]>=850 && codes[link]<=854?ramble.RingWord():L(wispName[i]);
                if(word.text!=wordText)word.text=wordText;
            }
            if(!icon.gameObject.activeSelf)icon.gameObject.SetActive(true);
        }
    }
    private string Landmark()
    {
        if(roaming)return ramble.Goal();
        if(!inForest || atNight || lesson>0 || training || fight || dead)return Goal();
        if(atSea)return v.Landmark();
        if(motion==4)return L("桥下有人");
        if(Has(Lamp))return L("森灯 · 归驿");
        if(Has(Stag))return L("森灯");
        if(!Has(Step))return L("断桥");
        if(!Has(Warden))return L("荆棘祭所");
        if(!Has(Span))return Has(Tilt)?L("桥身倾斜"):L("北台");
        if(!Has(Under))return L("南台");
        if(!Has(ForgeSword))return L("荆棘锻台");
        return L("鹿王庭院");
    }
    private void Display(VRCPlayerApi.TrackingData head)
    {
        if(Time.time>messageUntil)note.text="";
        note.enabled=!blade.selecting;
        if(Time.time>changeAt)saved="";
        if(custom) DrawMenu();
        bool scenic=roaming && ramble.hunt<0 && !blade.drawn && !blade.selecting;
        bool compact=custom || scenic;
        objective.text=compact?"":Landmark();
        if(goalTrim.activeSelf==compact)goalTrim.SetActive(!compact);
        if(actionTrim.activeSelf==compact)actionTrim.SetActive(!compact);
        bool showMarks=!custom && !blade.selecting && !dead && !atNight && inForest;
        NearStation(head.position);
        Nearby(showMarks?chapter:roaming && !custom && !blade.selecting && ramble.hunt<0 &&
            (Time.time>=calmTo || aimed>=0)?8:0,head.position,aimed);
        string text="";
        if(aimed>=0)
        {
            text=custom?"":"◇    "+L(labels[aimed]);
            int n=codes[aimed];
            if(n>=22&&n<=45||n==99||n>=201&&n<900)text="";
            if(n==46)text=lesson>0?L("◇    从头重练"):L("◇    新手教程    ·    个人练习，不掉血");
            if(n==48)text=L("◇    夜航帖    ·    悬赏 / 试炼 / 镶印");
            if(n==47)text=lesson==6?L("◇    返回火塘"):L("◇    跳过教程，回到驿站");
            if(n>=16&&n<=21)
            {
                int c=n-14;int mask=v.Required(c);
                text=v.Title(c)+"    ·    "+((v.lamps&mask)!=mask?L("未开启"):(v.lamps&(1<<(c-1)))!=0?L("重游"):v.Route(c)==0?L("前往"):L("续行"));
            }
        }
        if(vr && playing && aimed<0 && text=="" && !dead)text=blade.DefenseCue();
        if(CanPull())text=L("◆   靠近胸口，点击拔出腐根");
        if(pending>=0)text=L("救援    ")+Mathf.Clamp((int)((Time.time-reviveAt)*33.34f),0,100)+" %";
        else if(allyNear>=0)text=vr?L("同伴倒地    ·    握住武器，按住主扳机 3 秒救援"):L("同伴倒地    ·    持武器长按左键 3 秒救援");
        else if(down!=0&&inForest)text=L("同伴倒地    ·    靠近救援，保持至少一人生还");
        if(dead&&slot>=0){
            int wait=Mathf.Clamp(Mathf.CeilToInt((float)DawnClock.Delta(expire[slot],Networking.GetServerTimeInSeconds())),0,20);
            text=L("倒地待援    ·    同伴存活 ")+wait+L(" 秒可自行起身    /    全队倒地重开");
        }
        prompt.text=custom||blade.selecting?"":text;
        string s="";float near=18f;
        if(roaming)s=ramble.Threat();
        else if(lesson>0)s=LessonCue();
        else if(atSea)s=v.Threat(head.position);
        else if(playing)
        {
            for(int i=0;i<8;i++)
            {
                if(!Active(i)||!foes[i].Available())continue;
                float distance=Vector3.Distance(head.position,foes[i].Center());
                if(i==6)distance*=.15f;
                if(distance<near){near=distance;s=foes[i].Status();}
            }
        }
        if(!roaming && !training && playing && !fight)
        {
            string local=book.Threat(head.position);
            if(local!="")s=local;
        }
        threat.text=s;
        int count=Count();
        string team=L("同行 ")+count+" / 4   "+L(tiers[ActiveTier()])+(chapter==6?"":"   Lv."+v.Level());
        if(roaming)team=L("云栖泽    Lv.")+v.Level();
        else if(!inForest)team=(training?L("演练    "):"")+"Lv."+v.Level();
        string stats=L("生命 ")+Mathf.CeilToInt(blade.hp)+"/"+maxHp+L("    专注 ")+(int)blade.focus+L("    盾势 ")+(int)blade.shield+L("    闪 ")+blade.steps+L("    药 ")+blade.bottles;
        if(blade.lanceReady && (!inForest || chapter!=6 && count==1))stats+=L("    <color=#7EE7FF>雷护</color>");
        string extra=vr?(blade.drawn?L("主扳机攻  副扳机挡  跳跃闪避"):L("握把持武器  另一手可握副盾")):L("左键攻击    右键格挡    空格闪避    H 药    长按 F 换装");
        if(!playing)extra=vr?L("右摇杆上推行囊  下推长按开盘"):L("B 行囊    T 召唤    长按 F 换装    火塘组队");
        if(lesson>0)extra=vr?(blade.mainLeft?L("左扳机攻  右扳机挡  跳跃闪避"):L("右扳机攻  左扳机挡  跳跃闪避")):L("T 收放    左键攻击    右键格挡    空格闪避    R 离开    B 行囊");
        string shortInfo=playing?stats:team+"    "+blade.WeaponName()+(vr?"":L("    P 提示"));
        vitals.text=vr||compact?"":(playing?"\n":shortInfo+"\n")+"<size=27>"+extra+"</size>";
        if(!vr)((Graphic)vitals).rectTransform.anchoredPosition=new Vector2(0,playing?-627:-610);
        if(!vr)
        {
            if(meters.activeSelf!=(playing && !compact))meters.SetActive(playing && !compact);
            if(playing)
            {
                healthBar.localScale=new Vector3(Mathf.Clamp01(blade.hp/maxHp),1,1);
                focusBar.localScale=new Vector3(blade.focus*.01f,1,1);
                shieldBar.localScale=new Vector3(blade.shield*.01f,1,1);
            }
        }
        if(promptBand.activeSelf!=(prompt.text!=""))promptBand.SetActive(prompt.text!="");
        bool message=note.text!=""&&!blade.selecting;
        if(noteBand.activeSelf!=message)noteBand.SetActive(message);
        if(dangerBand.activeSelf!=(s!=""))dangerBand.SetActive(s!="");
        wristText.text=shortInfo+"\n"+(playing?blade.WeaponName()+"    ":"")+extra;
        book.Hud(vr,custom || blade.selecting);
        roster.text=compact?"":(vr?"":(playing?blade.WeaponName()+"    "+team+"    ":""))+saved;
    }
    private void LateUpdate()
    {
        if(!Utilities.IsValid(me))return;
        bool dim=roaming && ramble.photo && !custom;
        if(dim!=quiet)
        {
            quiet=dim;
            hud.gameObject.SetActive(!dim);
            if(dim){wrist.gameObject.SetActive(false);pointer.gameObject.SetActive(false);Nearby(0,Vector3.zero,-1);}
        }
        if(quiet)return;
        var h=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        var hand=me.GetTrackingData(blade.mainLeft?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand);
        var off=me.GetTrackingData(blade.mainLeft?VRCPlayerApi.TrackingDataType.RightHand:VRCPlayerApi.TrackingDataType.LeftHand);
        hud.SetPositionAndRotation(h.position+h.rotation*Vector3.forward*1.8f,h.rotation);
        if(vr)
        {
            // Keep wrist buttons and their colliders clear of the line of
            // fire while supporting a shaft, blocking or following the lesson.
            Vector3 wp=off.position+Vector3.up*.16f;
            bool show=lesson==0 && !blade.braced && !blade.blocking && !blade.selecting &&
                !custom && (wp-h.position).sqrMagnitude>.055f;
            if(roaming && ramble.hunt<0 && !blade.drawn)
                show=show && wp.y>h.position.y-.385f && Time.time>=calmTo &&
                    Vector3.Dot((wp-h.position).normalized,h.rotation*Vector3.forward)>.58f;
            if(wrist.gameObject.activeSelf!=show)wrist.gameObject.SetActive(show);
            if(show)wrist.SetPositionAndRotation(wp,Quaternion.LookRotation(wp-h.position,Vector3.up));
        }
        if(Time.time<markerUntil)
        {
            marker.gameObject.SetActive(true);
            marker.position=markerPos+Vector3.up*(1.95f+.1f*Mathf.Sin(Time.time*3));
            marker.rotation=Quaternion.LookRotation(marker.position-h.position);
        }
        else if(marker.gameObject.activeSelf)marker.gameObject.SetActive(false);
        // A moving hand needs a responsive pointer even between HUD redraws.
        bool redraw=Time.time>=nextUI;
        if(!redraw && (!vr || (!custom && Time.time<nextPointer)))return;
        nextPointer=Time.time+.032f;
        if(vr && custom)
        {
            Vector3 a=hand.rotation*Vector3.forward;
            Vector3 b=off.rotation*Vector3.forward;
            aimed=blade.mainLeft==menuLeft ? HandsOnPanel(hand.position,a,off.position,b):
                                            HandsOnPanel(off.position,b,hand.position,a);
        }
        else if(vr && blade.drawn && !blade.selecting && !dead)
        {
            blade.PointAt(hand);
            aimed=Aim(blade.pointFrom,blade.pointDir);
        }
        else if(vr)aimed=Aim(hand.position,hand.rotation*Vector3.forward);
        else aimed=Aim(h.position,h.rotation*Vector3.forward);
        bool showPointer=vr && !blade.selecting && (custom?overPanel:aimed>=0);
        if(pointer.gameObject.activeSelf!=showPointer)pointer.gameObject.SetActive(showPointer);
        if(showPointer)
        {
            // Cursor is an overlay canvas, so no forward offset or parallax.
            pointer.SetPositionAndRotation(aimSurface,custom?menu.transform.rotation:h.rotation);
            float size=custom?(aimed<0?.00108f:.00132f):
                Mathf.Clamp(Vector3.Distance(h.position,aimSurface)*.00071f,.00038f,.0032f);
            pointer.localScale=Vector3.one*size;
        }
        if(!redraw)return;
        nextUI=Time.time+.08f;
        Display(h);
    }
    private void Update()
    {
        if(!Utilities.IsValid(me))return;
        Animate();
        if(!restored)return;
        if(firstLeaf>0 && Time.time>=firstLeaf)
        {
            firstLeaf=-1;
            if(!custom && !blade.selecting && !inForest && !training && lesson==0)
            {
                if(passLoaded && HasSlip()){berthInfo=1;Open(73);}
                else Open(72);
            }
        }
        if(Input.GetKeyDown(KeyCode.M)||Input.GetKeyDown(KeyCode.B))Toggle();
        if(thumbAt>0 && Time.time>=thumbAt){thumbAt=0;thumbLatch=true;Toggle();}
        if(Input.GetKeyDown(KeyCode.P)) Help();
        if(Input.GetKeyDown(KeyCode.R)&&training)EndTraining();
        if(lesson>0)LessonTick();
        if(Input.GetKeyDown(KeyCode.Alpha6))Ping(0);
        if(Input.GetKeyDown(KeyCode.Alpha7))Ping(1);
        if(Input.GetKeyDown(KeyCode.Alpha8))Ping(2);
        if(Input.GetKeyDown(KeyCode.Alpha9))Ping(3);
        if(Time.time<nextPoll)return;
        nextPoll=Time.time+.082f;
        if(reunionAt>0)CheckClaim();
        Direct(); ReceiveState(); Refresh(); LocalTravel(); Rescue(); ShowSong();
        if(rewardPage>=0 && Time.time>=offerAt && !custom && !blade.selecting && !dead){
            int w=rewardPage;rewardPage=-1;
            if(inForest && chapter==w+1 && !fight)Armory(w);
        }
    }
}
