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
    [HideInInspector] public Vector3 impact;
    [HideInInspector] public bool atSea;
    [UdonSynced] public int chapter, shore, signal, phase, impulse, misses, echo;
    [UdonSynced] public double until;
    [UdonSynced] private int[] joinedLights=new int[4], joinedPaths=new int[4];
    private float thumbAt;
    private bool thumbLatch;
    private int page;
    public bool Mastered(int id)
    {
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
    private void Toggle(){if(custom)Close();else if(!blade.selecting)Open(13);}
    public override void InputLookVertical(float value,VRC.Udon.Common.UdonInputEventArgs args)
    {
        if(!vr)return;
        if(value<.55f){thumbAt=0;thumbLatch=false;}
        else if(value>.80f && !thumbLatch && thumbAt==0)thumbAt=Time.time+.46f;
    }
    public Collider[] targets;
    public int[] codes;
    public string[] labels;
    public Text objective, prompt, note, vitals, threat, wristText, label, ledger, roster;
    public Text[] settings,navigation;
    public GameObject dangerBand, promptBand, noteBand, desktop, meters;
    public Transform healthBar, focusBar, shieldBar;
    public AudioSource voice, ambient;
    public AudioClip[] sounds;
    public ParticleSystem petals;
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
    [UdonSynced] public int trainMode;
    [UdonSynced] private int trainer;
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
    private bool restored, vr, inForest, belled, display, custom, advancing, hasJump;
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
        if(!restored) Toast("余灯驿站   ·   正在取回你的船票");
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
        restored=true;
        ApplyPrefs();
        v.Restore(Own(Lamp),Own(ForgeSword),Own(Chart));maxHp=v.Health();
        old=-1;
        Toast(Own(Lamp)?"森灯已亮   ·   掀开火塘边的盖板看看":(resume!=0?"船票已找回   ·   林庭灯可续行":"七 灯 归 途    /    一座没有河的渡口"));
    }
    private int Read(string key)
    {
        if(PlayerData.HasKey(me,key)) return PlayerData.GetInt(me,key);
        return 0;
    }
    private void ApplyPrefs()
    {
        lightFX=(prefs&1)!=0;
        blade.leftHanded=(prefs&2)!=0;
        blade.triggerOnly=(prefs&4)!=0;
        blade.haptics=(prefs&8)==0;
        blade.doubleTap=(prefs&16)!=0;
        ambient.volume=(prefs&32)==0?.27f:0f;
    }
    private void Save()
    {
        if(!restored) return;
        PlayerData.SetInt("ferry.book",history);
        PlayerData.SetInt("ferry.path",resume);
        PlayerData.SetInt("ferry.edge",trait);
        PlayerData.SetInt("ferry.options",prefs);
        PlayerData.SetInt("ferry.bell",belled?1:0);
        saved="已记录";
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
        return n>=0 && n<3 && (beds&(1<<n))!=0 && Networking.GetServerTimeInSeconds()>=cooldown[n];
    }
    public int Round(int id) { return rounds[id]; }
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
        cooldown[n]=Networking.GetServerTimeInSeconds()+13.0;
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

    // Local pointer tests use one layer of non-solid hit volumes. These can be
    // larger than a rope, even while the visible rope is only a few cm thick.
    private int Aim(Vector3 from,Vector3 dir)
    {
        // The overlay is drawn in front of the world. Resolve its buttons
        // separately so nearby lanterns, weapons and wrist triggers cannot
        // steal a pointer hit when their colliders sit in front of the panel.
        if(custom)
        {
            RaycastHit[] hits=Physics.RaycastAll(from,dir,4.4f,1<<28,QueryTriggerInteraction.Collide);
            int closest=-1;
            float distance=4.41f;
            for(int h=0;h<hits.Length;h++)
            {
                Collider button=hits[h].collider;
                if(hits[h].distance>=distance || !button.transform.IsChildOf(menu.transform))continue;
                for(int m=0;m<targets.Length;m++)if(targets[m]==button){
                    closest=m;distance=hits[h].distance;break;
                }
            }
            return closest;
        }
        RaycastHit hit;
        float reach=4.4f;
        if(atSea && (chapter==5||chapter==6||chapter==7))reach=chapter==7 && fight?22f:9f;
        if(!Physics.Raycast(from,dir,out hit,reach,1<<28,QueryTriggerInteraction.Collide)) return -1;
        Collider c=hit.collider;
        for(int i=0;i<targets.Length;i++) if(c==targets[i])
        {
            int id=codes[i];
            if(id==47 && lesson==0)return -1;
            if(lesson>0 && id!=46 && id!=47 && id!=13 && id!=59)return -1;
            if(atSea&&id>=200)
            {
                int n=id%100;
                if(v.inside&&(n<51||n>=60))return -1;
                if((n>=20&&n<=36||n>=50&&n<60) && hit.distance>.06f && Physics.Raycast(from,dir,hit.distance-.05f,1,QueryTriggerInteraction.Ignore))return -1;
            }
            if(atSea&&fight&&id>=200 && (id%100<10 || id%100>12 || chapter==7&&!v.Ward(3)))return -1;
            if(id>=50 && id<=69 && id!=59)return -1;
            if(hit.distance>4.4f && !(id>=522&&id<=524||id==623||id==624||id>=710&&id<=712))return -1;
            if((id==33 || id==34 || id==36 || id==37 || id==38) && me.GetPosition().y> -2f)return -1;
            if((id==35||id==32)&&me.GetPosition().y< -1f)return -1;
            return i;
        }
        return -1;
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
        if(custom&&i<0){if(!slash)Close();return true;}
        if(!custom && !slash && CanPull() && Vector3.Dot(dir,(foes[3].Center()-origin).normalized)>.45f)
        {
            foes[3].Strike(9999,9999,true); Toast("腐根已拔出   ·   树壳守卫终于安静下来"); return true;
        }
        if(i<0) return false;
        int n=codes[i];
        if(slash!=Vine(n)) return false;
        if(slash && Vector3.Distance(origin,targets[i].ClosestPoint(origin))>3.25f)
        { Toast("靠近藤结再挥剑"); return true; }
        if(Time.time>=nextAction)
        {
            nextAction=Time.time+.22f;
            Touch(n);
        }
        return true;
    }
    private int Outgoing(int damage)
    {
        if(chapter==6 || damage<=0)return damage;
        return damage+(damage*v.Power(v.helm,v.mail)+50)/100;
    }
    public bool Strike(Vector3 origin,Vector3 dir,int damage,int poise,int move)
    {
        if(!playing || dead) return false;
        impact=Vector3.zero;
        // The personal aiming exercise must actually face the post, even
        // for broad sword sweeps and ground slams. Live combat is unchanged.
        if(lesson>0 && Vector3.Dot(dir.normalized,(Target(0)-origin).normalized)<.96f)return false;
        damage=Outgoing(damage);
        if(blade.weapon!=0||atSea)return Fire(origin,dir,damage,poise,move);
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
                    Chime(1);Toast("胸藤斩断    ·    灯核重创");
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
        if(who==0) Toast("训练命中   "+damage+" 伤害    ·    "+poise+" 架势");
        return true;
    }
    private bool CanHit(int id)
    {
        if(lesson>0)return id==0;
        if(atSea)return v.foes[id].Available();
        return Active(id)&&Eligible(myId,id)&&foes[id].Available();
    }
    private Vector3 Target(int id)
    {
        if(lesson>0)return lessonPost.position+Vector3.up*1.16f;
        return atSea?v.foes[id].Center():foes[id].Center();
    }
    private void Damage(int i,int amount,int stagger,bool skill)
    {
        if(lesson>0)return;
        if(atSea)v.foes[i].Strike(amount,stagger,skill);
        else foes[i].Strike(amount,stagger,skill);
    }
    // Remember only the outbound point of aim, scoped to this enemy spawn.
    // The return still passes through the original single damage loop.
    private int windMark=-1,windRound;
    private bool GuideWind(int enemy,int round,float distance)
    {
        return chapter!=6 && enemy==windMark && round==windRound && distance<=2.6f;
    }
    private bool Fire(Vector3 from,Vector3 dir,int damage,int poise,int move)
    {
        int w=blade.weapon,total=atSea?4:8;
        bool skill=move==5;
        bool ring=w==1||move==6;
        bool returning=w==1 && move==6 && chapter!=6;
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
        for(int i=0;i<total;i++)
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
            bool follow=returning && GuideWind(i,Round(i+(atSea?8:0)),dist);
            if(facing<arc && !follow)continue;
            if((dist>3.4f || (follow && dist>.35f)) &&
               Physics.Raycast(from,d.normalized,dist-.35f,1,QueryTriggerInteraction.Ignore))continue;
            float rating=follow?-100f:dist-facing*(w==4?18:4);
            if(rating<score){score=rating;who=i;guided=follow && facing<arc;}
        }
        if(returning)windMark=-1;
        if(who<0)return false;
        if(w==1 && !returning && chapter!=6)
        {
            windMark=who;windRound=Round(who+(atSea?8:0));
        }
        if(guided)blade.windRescues++;
        impact=Target(who);
        int sparks=0;
        for(int i=0;i<total;i++)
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
            if(i==who && chapter!=6)
            {
                if(w==2 && Mastered(2))power+=skill?9:2;
                if(w==1 && move==6)power+=5;
            }
            if(!atSea&&i==6&&skill&&foes[i].Broken())power+=22;
            Damage(i,power,poise+bonus,skill);
        }
        if(training)Toast("演练    "+blade.WeaponName()+"    伤害 "+damage+"    削势 "+poise);
        return true;
    }
    public void Flash(int move,Vector3 point,Vector3 dir)
    {
        if(lesson>0)return;
        if(Count()>1 || training) SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(Spark),move,point,dir);
    }
    [NetworkCallable(maxEventsPerSecond: 14)]
    public void Spark(int move,Vector3 point,Vector3 dir)
    {
        if(lesson==0 && Utilities.IsValid(me) && Near(point,24f) && move>=0 && move<=46) blade.Remote(move,point,dir);
    }
    // Target assist can bend a flight towards a nearby hit. Send the
    // initial socket direction separately so other players see the same cast.
    public void FlashAimed(int move,Vector3 point,Vector3 delta,Vector3 axis)
    {
        if(lesson==0 && (Count()>1 || training))
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(SparkAimed),move,point,delta,axis);
    }
    [NetworkCallable(maxEventsPerSecond: 14)]
    public void SparkAimed(int move,Vector3 point,Vector3 delta,Vector3 axis)
    {
        if(!Utilities.IsValid(me) || !Near(point,24f) || lesson>0)return;
        if(!((move>=8 && move<=19)||(move>=21 && move<=32)||(move>=34 && move<=39)))return;
        if(axis.sqrMagnitude>.98f && axis.sqrMagnitude<1.02f && delta.sqrMagnitude<900f)
            blade.RemoteAimed(move,point,delta,axis.normalized);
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
        Toast(vr?"鹿角桩    ·    任一手按住握把键召出武器，松开脱手":"鹿角桩    ·    自动拔出武器，按 T 可收起或再召出");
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
            Toast(passed?"已完成入门    ·    火塘上方敲钟，左侧可自由对练":"已离开教程    ·    可随时点击新手牌重练");
        }
    }
    private void EndTraining()
    {
        if(lesson>0)LeaveLesson(true);
        else if(training)Send(73,0);
    }
    // Called only from the actual attack and defence resolution paths in Blade.
    // Show feedback after its own combat toast, even if both fire in one frame.
    public void LessonStrike(bool hit)
    {
        if(lesson<1 || lesson>2 || !blade.drawn || custom || blade.selecting)return;
        lesson=2;
        if(!hit)
        {
            lessonReply=Near(lessonPost.position,3.1f)?"没有命中    ·    瞄准桩心的青色光环再试":"距离太远    ·    走到桩前脚印处，再瞄准桩心";
            return;
        }
        lesson=3;
        lessonNext=Time.time+1.6f;
        lessonReply="命中了    ·    接下来原地闪避，圆形震地无法格挡";
    }
    public void LessonDefense(int result)
    {
        if(lesson<3 || lesson>5 || lessonHitAt<=0 || Time.time<lessonHitAt || result==5)return;
        if(lesson==3)
        {
            if(result==3 || result==4)
            {
                lesson=4;
                lessonReply="闪避成功    ·    接下来正对鹿角桩，提前按住防御";
            }
            else lessonReply=blade.steps==0?"闪避次数耗尽    ·    稍等回复再试":"没闪过    ·    白圈快重合时按一次跳跃键";
        }
        else if(lesson==4)
        {
            if(result==1)
            {
                lesson=5;
                lessonReply="挡住了    ·    松开防御，听到第二声铃再按下";
            }
            else lessonReply=result==2?"这次是弹反    ·    试试第一声铃就按住，直到横扫结束":
                result==6?"破防了    ·    松开让盾势恢复，再提前按住":"没有格挡    ·    面向桩心，第一声铃就按住防御";
        }
        else if(result==2)
        {
            lesson=6;
            if((prefs&MetTeacher)==0){prefs|=MetTeacher;Save();}
            lessonReply="弹反成功    ·    五步完成！实战时可立刻接攻击反斩";
            Chime(3);
        }
        else lessonReply=result==1?"举盾太早    ·    先松开，等第二声铃和星芒再按":
            result==6?"盾势耗尽    ·    松开防御，等盾势恢复":"没弹到    ·    正对桩心，星芒亮起时按下防御";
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
            if(!lessonBell && left<=(assist?.26f:.16f))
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
        else lessonReply="已离开判定区    ·    站在桩前脚印处再试";
        QuietLesson();
        lessonNext=now+1.55f;
    }
    private void Touch(int n)
    {
        if(!restored) { Toast("请等船票读入后再操作"); return; }
        if(n==46){BeginLesson();return;}
        if(n==47){if(lesson>0)LeaveLesson(true);return;}
        if(n>=80&&n<=89){if(custom)Close();blade.Pick(n);return;}
        if(n==99){Go(new Vector3(9,.1f,88));return;}
        if(atSea && v.Deckside() && n==9){v.Touch(741);return;}
        if(n>=200){if(atSea)v.Touch(n);return;}
        if(n==8&&(v.lamps&63)==63&&!inForest)n=21;
        if(n>=16 && n<=21)
        {
            int c=n-14;
            if(inForest)return;
            if(journey && chapter!=c){Toast("同伴在"+v.Title(chapter)+"    ·    点击对应灯座加入");return;}
            if(fight || journey&&Finished()){Toast("等待同伴完成本轮");return;}
            if(trainer>0&&trainer!=myId){Toast("请等同伴结束演练");return;}
            if(slot<0&&Count()==4){Toast("已满四人");return;}
            string missing=v.Missing(c,v.lamps);
            if(missing!=""){Toast("尚缺界灯    ·    "+missing);return;}
            for(int k=0;k<4;k++)if(!journey&&ids[k]>0&&ids[k]!=myId&&v.Missing(c,joinedLights[k])!="")
            {Toast("同行者尚缺    ·    "+v.Missing(c,joinedLights[k]));return;}
            Ticket(n,v.Route(c));return;
        }
        if(n==1)
        {
            belled=true; Save(); Chime(0); birdStart=Time.time;
            Toast("纸鸟    你也听见底下有人敲门了？"); return;
        }
        if(n==2 || n==15)
        {
            if(journey&&chapter!=1){Toast("同伴在"+v.Title(chapter)+"    ·    点击对应灯座加入");return;}
            if(journey && fight) { Toast("鹿王战已开始   ·   请在驿站等候这一轮结束"); return; }
            if(journey && Has(Stag)){Toast("鹿王已安眠   ·   等同伴回驿后再出发");return;}
            if(!journey && trainer!=0 && trainer!=myId){Toast("请等同伴结束鹿角桩训练");return;}
            if(journey&&inForest) return;
            if(n==15 && !journey && resume!=0 && Time.time>tapAt)
            {
                tapAt=Time.time+5f; Toast("再点一次重演林庭   ·   保留收藏，重置路程"); return;
            }
            if(slot<0 && Count()==4){Toast("同行已满四人");return;}
            if(n==2 && !belled && !journey){ belled=true;Save(); }
            Ticket(n,n==15?0:resume);
            return;
        }
        if(n==3)
        {
            if(journey) { Toast("本队正在林庭   ·   点击森灯中途登记"); return; }
            Ticket(n,resume); return;
        }
        if(n==4)
        {
            if(v.Upgrade(blade.weapon))return;
            if(!Own(Lamp)) { Toast("铁匠    带回森灯，再用八份青藤纤维精炼芽纹剑。"); return; }
            if(trait==0 && Fibers()<8){Toast("精炼还需要 "+(8-Fibers())+" 份青藤纤维");return;}
            trait=trait==1?2:1; Save(); Chime(1); Toast(trait==1?"铜叶剑格   ·   弱点削势提高   /   再次点击切换":"听铃剑格   ·   招架回复更多专注   /   再次点击切换"); return;
        }
        if(n==5 || n==14) { Open(n); return; }
        if(n==6)
        {
            blade.Pick(80);return;
        }
        if(n==7){ Help();return; }
        if(n==8)
        {
            if(Own(Lamp)){ hatchAt=Time.time+9f;Chime(2);Toast("木板下是弯曲的船肋……有片黄叶落了进去。"); }
            else Toast("树根从地板下扣住了盖板。沿树根去找林庭的钟。");
            return;
        }
        if(n==9){wheelAt=Time.time;Chime(2);Toast("木轮空转了半圈。长屋外传来生锈铁链的回声。");return;}
        if(n>=10 && n<=12)
        {
            if(journey){Toast("等林庭队伍回驿后再开启演练");return;}
            if(trainer!=0 && trainer!=myId){Send(70,n-10);Toast("已为同伴拨动训练铜牌");return;}
            Send(n,0); return;
        }
        if(n==13){Open(n);return;}
        if(n==22){Send(22,0);return;}
        if(n>=50) { Option(n);return; }
        if(!inForest) return;
        if(Vine(n) && n!=23 && !bladeReady){Toast("剑刃弹开了   ·   去西侧树腹找一把能断根的剑");return;}
        if(n==25&&!Has(Sword)){Toast("先拔出卡在绞盘里的芽纹剑");return;}
        if(n==26&&Has(Warden)){Toast("树壳守卫已解除侵蚀");return;}
        if(n==27 || n==28 || n==29 || n==30)
        {
            if(!Has(Warden)){Toast("先解除祭所守卫身上的腐根");return;}
            if(Has(Span)){Toast("铜轴已锁定   ·   从桥面回南台，留意右侧底梯");return;}
            if(motion!=0){ Toast("保险链正在收紧");return; }
            if(n==30){inspectAt=Time.time;Chime(2);Toast("桥顶的铜铃动了，底下那排铜轴却没动。");return;}
            if(n==29 && !Has(Tilt)){Toast("保险链还没受力");return;}
        }
        if(n==31)
        {
            if(Has(ForgeSword)){ Toast("芽纹剑已定型   ·   青藤纤维 "+Fibers());return; }
            if(!Has(Span|Warden|Step|Side)){Toast("锻台    青藤纤维 "+Fibers()+"/12   精粹 "+Essence()+"/3   ·   先固定断桥");return;}
        }
        if(n==32){ if(Has(Tilt)) Go(new Vector3(-5,-3.91f,78)); return; }
        if(n==33){Go(new Vector3(3,.1f,84));return;}
        if(n==34){Toast("船工的修理图    木肋要弯，桥轴要直。绳子认准两端再解。");Send(n,0);return;}
        if(n==35)
        {
            if(!Has(Span)) {Toast("梯口被卡住了，桥的插销还没到位。");return;}
            Go(new Vector3(0,-3.9f,74));Send(n,0);return;
        }
        if(n==36){Go(new Vector3(2,.1f,69));return;}
        if(n==38){Chime(0);v.BellRoom();return;}
        if(n==39&&(!Has(Under)||me.GetPosition().x<6.28f)){Toast("门闩在圣所那一侧   ·   从南台底梯绕过去");return;}
        if(n==40)
        {
            if(!Has(Under)){ Toast("从南台底梯穿过根道，先打开圣所来路");return; }
            blade.Restore(1f); Chime(1); Toast("钟下圣所    生命、专注、药瓶已补满"); Send(n,0);return;
        }
        if(n==41)
        {
            if(fight || Has(Stag)) return;
            if(!Has(Under|ForgeSword)){Toast("先从根道进圣所，再经捷径回锻台定型。");return;}
            Send(n,0);return;
        }
        if(n==45&&!Has(Stag)){Toast("鹿角上的灯还没有安静下来");return;}
        Send(n,0);
    }
    // Bookkeeping is local. Only the active encounter tier is instance-wide.
    public Text menuTitle,smithTab,armorTab;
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
        menuTitle.text="护  具     /     Lv."+level;
        armorTab.text="返回行囊";
        int pow=v.Power(tryHead,tryChest),guard=v.GuardBonus(tryHead,tryChest);
        string info=level>=20?"满级":(v.xp%100)+" / 100 经验";
        string status=chapter==6?"雷塔内加成暂停":(fight?"战斗中仅可试穿":"等级与装备合计");
        ledger.text="<color=#FFDD8B>"+info+"</color>    ·    "+status+
            "\n攻击  "+CompareStat(v.Power(v.helm,v.mail),pow)+"         减伤  "+CompareStat(v.GuardBonus(v.helm,v.mail),guard);
        xpFill.localScale=new Vector3(level>=20?1f:(v.xp%100)*.01f,1,1);
        for(int k=0;k<6;k++)
        {
            bool has=(v.gear&(1<<k))!=0;
            int id=k%3+1;
            bool tried=k<3?tryHead==id:tryChest==id;
            if(armorPieces[k].activeSelf!=tried)armorPieces[k].SetActive(tried);
            bool worn=k<3?v.helm==id:v.mail==id;
            string prefix=tried?"◆ ":worn?"◇ ":"";
            settings[k].fontSize=25;
            string stat=has?v.ArmorStat(k):"Lv."+v.Need(k)+" 解锁";
            settings[k].text=(tried?"<color=#FFE092>":has?"<color=#EAF8ED>":"<color=#ADBBC3>")+
                prefix+v.ArmorName(k)+"</color>\n<size=20>"+stat+"</size>";
        }
        settings[6].text="卸下头盔";settings[7].text="卸下胸甲";
        settings[8].text=fight?"战斗锁定":"穿戴保存";
        navigation[10].text="← 左转";navigation[11].text="正面";
        navigation[12].text="右转 →";navigation[13].text="重置试穿";
        navigation[14].text="经验来源";navigation[15].text="等级加成";navigation[16].text="收起";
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
            if((v.gear&(1<<k))==0)Toast(v.ArmorName(k)+"    ·    "+v.ArmorStat(k)+"    ·    Lv."+v.Need(k)+" 解锁");
        }
        else if(n==56)tryHead=0;
        else if(n==57)tryChest=0;
        else if(n==58)
        {
            if(!v.Wear(tryHead,tryChest)){
                Toast(fight?"战斗结束后可以换装":"试穿中有未解锁的护具");return;
            }
            Chime(1);Toast("护具已保存    ·    "+(tryHead>0?v.ArmorName(tryHead-1):"未戴头盔")+"    /    "+
                (tryChest>0?v.ArmorName(tryChest+2):"未穿胸甲"));
        }
        else if(n==60 || n==62)rackAngle=(rackAngle+(n==60?330:30))%360;
        else if(n==61)rackAngle=0;
        else if(n==63)TryOn();
        else if(n==64)Toast("点亮界灯 60～180 经验    ·    每关首枚饰章或新船印 +40");
        else if(n==65)Toast("等级基础    攻击 +"+v.Power(0,0)+"%    减伤 "+v.GuardBonus(0,0)+"%    ·    每百点升级，最高 20 级");
        else if(n==66){Close();return;}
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
        if(fight){Toast("战斗结束后可打开武库");return;}
        Shelf(w);rewardPage=-1;Open(67);
    }
    private string StyleText(int w,int style)
    {
        if(style==1)return w==3?"普攻 +4":"普攻 +2";
        if(style==2)return w==6?"光域 +2 秒":"蓄力 +8";
        if(style==3)return "追击 +7";
        return "剧情原型";
    }
    private void DrawShelf()
    {
        int w=armPage;
        bool own=v.Owns(w,proposal),available=v.Drafts(w)>0;
        menuTitle.text="武库   /   "+(w+1)+"  "+v.Title(w+1);
        smithTab.text="返回行囊";
        string guide=insignia<0?"无饰章":v.Mark(insignia)+"  ·  "+boons[insignia];
        string tip=available?"可选 "+v.Drafts(w)+" 把":(v.locker[w]&7)==7?"款式已集齐":(v.lamps&(1<<w))==0?"通关本岸可领取":"重游可补齐";
        ledger.text="<color=#FFDF91>"+v.Model(w,proposal)+"    "+StyleText(w,proposal)+"</color>      "+tip+
            "\n"+guide+"     /     "+(chapter==6||w==5?"仅雷塔内停用加成":"每次通关三选一");
        for(int j=0;j<3;j++)
        {
            int s=j+1;
            settings[j].text=(proposal==s?"◆ ":"")+v.Model(w,s);
            string status=v.Style(w)==s?"已装备":v.Owns(w,s)?"已藏":available?"可领":"未得";
            settings[j+3].text=status+" "+StyleText(w,s);
            settings[j+3].fontSize=25;
        }
        settings[6].text="← 上一关";
        settings[7].text=(proposal==0?"◆ ":"")+"剧情原型";
        settings[8].text="下一关 →";
        navigation[10].text="← 饰章";
        navigation[11].text=v.Mark(insignia);
        navigation[12].text="饰章 →";
        navigation[13].text="卸下饰章";
        navigation[14].text="待领武器";
        navigation[15].text=own?"确认装备":available?"领取并装备":"通关后领取";
        navigation[16].text="稍后再选";
    }
    private void ShelfInput(int n)
    {
        if(fight){Close();return;}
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
            if(insignia<0 && ((v.locker[w]>>7)&31)==0)Toast("通关获得当前难度的饰章");
        }
        else if(n==63)insignia=-1;
        else if(n==64)
        {
            int next=Waiting();
            if(next<0)Toast("当前没有待领武器");
            else Shelf(next);
        }
        else if(n==65)
        {
            if(!Mastered(w)){Toast("先在"+v.Title(w+1)+"取得剧情武器");return;}
            if(!v.Equip(w,proposal,insignia)){Toast("通关"+v.Title(w+1)+"可任选一把");return;}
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
        menuTitle.text="难度   /   当前 "+tiers[difficulty];
        ledger.text="<color=#FFDF91>"+tiers[proposedTier]+"     "+rhythms[proposedTier]+"</color>\n"+
            "通关饰章    "+v.Mark(proposedTier)+"    ·    "+boons[proposedTier]+"    /    雷塔沿用旧档";
        for(int i=0;i<5;i++)settings[i].text=(i==proposedTier?"◆ ":"")+tiers[i]+" "+v.Mark(i);
        settings[5].text=journey?"旅途中锁定":"确认难度";
        settings[6].text="打开武库";settings[7].text="返回行囊";settings[8].text="收起";
    }
    private void TierInput(int n)
    {
        if(n<55)proposedTier=n-50;
        else if(n==55){
            if(journey){Toast("全队回驿后可切换难度");return;}
            Send(50,proposedTier);pick=13;
        }
        else if(n==56){Armory(blade.weapon);return;}
        else if(n==57)pick=13;
        else if(n==58){Close();return;}
        DrawMenu();
    }
    private void Open(int n)
    {
        blade.CancelInput();
        custom=true;pick=n;page=n==5?1:0;
        var view=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Quaternion flat=Quaternion.Euler(0,view.rotation.eulerAngles.y,0);
        menu.transform.SetPositionAndRotation(view.position+flat*new Vector3(0,-.06f,1.45f),flat);
        menu.SetActive(true);
        DrawMenu();
    }
    private void DrawMenu()
    {
        string t="";
        if(pick==13)
        {
            string route=atSea?v.Title(chapter):"青藤 "+Fibers()+"      精粹 "+Essence();
            t=vr?"握把持武器    主扳机攻击    副扳机格挡    跳跃键闪避\n右摇杆上推行囊    下推长按开盘    武器手指向后松杆\n"+blade.WeaponName()+"    ·    "+route:
                blade.WeaponName()+"    ·    B 行囊    T 召唤    长按 F 换装    P 提示\n"+route;
            if(lesson>0)t="鹿角桩    ·    教程已暂停\n"+LessonGoal()+"\n收起行囊继续，或点下方重练和退出";
        }
        else t=v.Atlas(page);
        ledger.text=t;
        menuTitle.text="七 灯 归 途    /    行 囊";
        armorTab.text=pick==69?"返回行囊":"护具  Lv."+v.Level();
        armorTab.color=aimed>=0 && codes[aimed]==68 ? new Color(.4f,1f,.86f):new Color(1f,.85f,.55f);
        if(armorRack.activeSelf!=(pick==69))armorRack.SetActive(pick==69);
        if(xpTrack.activeSelf!=(pick==69))xpTrack.SetActive(pick==69);
        smithTab.text=Waiting()>=0?"武库 · 待领取":"武库";
        settings[0].text=tiers[ActiveTier()]+"难度";
        for(int j=0;j<7;j++)navigation[10+j].text=signals[j];
        for(int j=0;j<9;j++)settings[j].fontSize=31;
        settings[1].text=lightFX?"清爽特效":"完整特效";
        settings[2].text=blade.leftHanded?"首选左手":"首选右手";
        settings[3].text=blade.triggerOnly?"按键攻击":"挥剑辅助";
        settings[4].text=blade.haptics?"震动开启":"震动关闭";
        settings[5].text=blade.doubleTap?"双扣也闪避":"跳跃键闪避";
        settings[6].text=(prefs&32)==0?"林声开启":"林声关闭";
        if(lesson>0&&pick==13)settings[6].text="重练教程";
        settings[7].text=lesson>0?(lesson==6?"教程结束":"跳过教程"):training?"结束训练":(inForest?"返回驿站":"合上河图");
        settings[8].text="收起";
        if(pick==67)DrawShelf();
        if(pick==68)DrawTiers();
        if(pick==69)DrawOutfit();
        smithTab.color=aimed>=0 && codes[aimed]==67?new Color(.4f,1f,.86f):new Color(1f,.85f,.55f);
        int current=aimed<0?-1:codes[aimed]-50;
        for(int i=0;i<navigation.Length;i++)
        {
            if(i==9)continue;
            Text item=navigation[i];
            item.color=i==current?new Color(.4f,1f,.86f):(i<9?new Color(.92f,.96f,.93f):new Color(1f,.85f,.55f));
            item.transform.localScale=Vector3.one*(i==current?1.095f:1);
        }
    }
    private void Close()
    {
        blade.CancelInput();
        custom=false;menu.SetActive(false);pick=-1;
    }
    private void Option(int n)
    {
        if(n==68){
            if(pick==69)pick=13;else{TryOn();pick=69;}
            DrawMenu();return;
        }
        if(pick==69 && n!=67 && n!=59){OutfitInput(n);return;}
        if(pick==67&&n!=59){ShelfInput(n);return;}
        if(n==67){int next=Waiting();Armory(next>=0?next:blade.weapon);return;}
        if(pick==68 && n>=50 && n<=58){TierInput(n);return;}
        if(n==64){Close();blade.Pick(88);return;}
        if(n==65){page=pick==13?0:(page+1)%9;pick=14;DrawMenu();return;}
        if(n==66){Close();Help();return;}
        if(n==56&&lesson>0&&pick==13){BeginLesson();return;}
        if(n==50)
        {
            proposedTier=difficulty;pick=68;
        }
        else if(n>=51 && n<=56){if(n==52)blade.CancelInput();prefs^=1<<(n-51);ApplyPrefs();Save();}
        else if(n==57){Close(); if(training)EndTraining();else if(inForest&&!fight) Send(22,0);else if(fight)Toast("首领战中请先完成本轮");return;}
        else if(n==58){Close();return;}
        else if(n==59){blade.Heal();return;}
        else if(n>=60&&n<64){Ping(n-60); Close();return;}
        DrawMenu();
    }
    private void Help()
    {
        if(lesson>0){Toast(LessonGoal());return;}
        if(atSea){v.Advice();return;}
        if(hintAt!=state){hint=0;hintAt=state;}
        if(!inForest&&v.lamps>0){Toast(v.Direction());return;}
        if(!inForest){Toast("纸鸟    先敲一下钟，再去尽头的青色灯门。篝火旁可以入队。");return;}
        int n=hint%3;hint++;
        string t="";
        if(!Has(Step)) t=n==0?"木门上怎么有一排朝天的脚印？":(n==1?"换个角度到西面的空心树里看。":"拔出绞盘里的剑，砍断短梯的吊藤。");
        else if(!Has(Warden)) t=n==0?"看它的盾撞到了哪里。":(n==1?"树杈能卡住那块大盾。":"砍掉悬枝，把它引向树杈。靠近拔掉腐根。");
        else if(!Has(Span)) t=n==0?"桥要翻下来，总有一头得留在岸上。":(n==1?"摇动绞盘，哪根藤吊着铜铃？":"留下铜轴边的铰藤，斩断吊着桥顶的外藤。歪了就拉铃。");
        else if(!Has(Under)) t="从桥面回到南台，去东边找被插销打开的底梯。";
        else if(!Has(ForgeSword)) t="从圣所开捷径回到祭所，凑齐材料就能定型。";
        else t="切开种床，站到粗根前，等冲锋方向锁住再向侧面走。";
        Toast("纸鸟    "+t);
    }
    private void Ticket(int n,int data)
    {
        if(Networking.IsOwner(gameObject))Book(myId,n,data,v.lamps,v.Passes());
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Board),n,data,v.lamps,v.Passes());
    }
    [NetworkCallable(maxEventsPerSecond:6)]
    public void Board(int n,int data,int lights,int paths)
    {
        VRCPlayerApi p=NetworkCalling.CallingPlayer;
        if(Networking.IsOwner(gameObject)&&Utilities.IsValid(p))Book(p.playerId,n,data,lights,paths);
    }
    private void Book(int pid,int n,int data,int lights,int paths)
    {
        if(n==3&&!journey)
        {
            int seat=IndexOf(pid);
            if(seat>=0)Remove(seat);
            else
            {
                seat=Register(pid);
                if(seat<0)return;
                tickets[seat]=data&Route;joinedLights[seat]=lights&127;joinedPaths[seat]=paths;
            }
            RequestSerialization();return;
        }
        if(fight||trainer!=0&&trainer!=pid||n!=2&&(n<15||n>21))return;
        int c=n<16?1:n-14;
        int mask=lights&127, common=paths;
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
        trainer=0;chapter=c;shore=mask;echo=0;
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
        if(trainer==ids[i])trainer=0;
        ids[i]=0;tickets[i]=0;joinedLights[i]=0;joinedPaths[i]=0;down&=~(1<<i);expire[i]=0;recovery[i]=0;
        if(Count()==0){chapter=0;journey=false;fight=false;motion=0;state=0;beds=0;}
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
        if(n==50 && !journey && data>=0 && data<5)
        {
            difficulty=data;assist=data==0;
        }
        else if(n>=10&&n<=12&&!journey)
        {
            if(trainer!=0 && trainer!=pid) return;
            trainer=pid;trainMode=n-10;rounds[0]++;foes[0].ResetFight();
        }
        else if(n==70&&trainer!=0&&data>=0&&data<=2){trainMode=data;rounds[0]++;foes[0].ResetFight();}
        else if(n==73 && trainer==pid){trainer=0;}
        else if(n==22&&i>=0)
        {
            Remove(i);
        }
        else if(i>=0 && journey)
        {
            if(n==71 && data==DeathStamp(i) && (down&(1<<i))==0) {
                down|=1<<i;
                expire[i]=Networking.GetServerTimeInSeconds()+20.0;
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
                if(chapter>1)v.Act(n,data);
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
        if(dead || !inForest)return;
        dead=true; blade.CancelInput();
        deathToken=DeathStamp(slot);retryDown=Time.time+1.1f;Send(71,deathToken);
    }
    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        if(!Networking.IsOwner(gameObject))return;
        if(trainer==player.playerId)trainer=0;
        Remove(IndexOf(player.playerId)); RequestSerialization();
    }
    public override void OnOwnershipTransferred(VRCPlayerApi player)
    {
        if(player.isLocal) SendCustomEventDelayedSeconds(nameof(_Collect),1.5f);
    }
    public void _Collect()
    {
        if(!Networking.IsOwner(gameObject))return;
        if(trainer!=0&&!Utilities.IsValid(VRCPlayerApi.GetPlayerById(trainer)))trainer=0;
        for(int i=0;i<4;i++)if(ids[i]>0&&!Utilities.IsValid(VRCPlayerApi.GetPlayerById(ids[i])))Remove(i);
        RequestSerialization();
    }
    public override void OnPlayerRespawn(VRCPlayerApi p)
    {
        if(!p.isLocal)return;
        Close();blade.CancelInput();
        if(inForest)Go(Checkpoint());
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
            else if(now-bridgeTime>(motion==3?3.0:1.85))
            {
                if(motion==1)state|=Span;
                if(motion==2)state|=Tilt;
                if(motion==3)state&=~(Tilt|Cut);
                motion=0;dirty=true;
            }
        }
        if(chapter>1)dirty=v.Tick()||dirty;
        else if(Has(Step)&&!Has(Warden)&&foes[3].Slain()){state|=Warden;dirty=true;}
        if(chapter==1&&fight&&foes[6].Slain()){state|=Stag;StampVictory();fight=false;down=0;dirty=true;}
        if(down!=0)
        {
            int n=0;
            for(int i=0;i<4;i++)
            {
                if(ids[i]==0) continue;
                if((down&(1<<i))==0)n++;
                else if(now>expire[i])
                {
                    down&=~(1<<i);recovery[i]+=2;dirty=true;
                }
            }
            if(n==0){fight=false;beds=0;down=0;wipe++; if(chapter>1)v.ResetBattle(true);else ResetFoes(Has(Shrine)?6:1);dirty=true;}
        }
        if(dirty)RequestSerialization();
    }
    private Vector3 Checkpoint()
    {
        if(chapter>1)return v.Checkpoint();
        if(fight)return new Vector3(14,.09f,106);
        if(Has(Shrine))return new Vector3(14,.09f,93);
        if(Has(Under))return new Vector3(0,-3.9f,74);
        if(Has(Warden))return new Vector3(0,.1f,85);
        if(Has(Step))return new Vector3(-13,.1f,76);
        return new Vector3(0,.1f,60);
    }
    public void Go(Vector3 p)
    {
        landing=p;
        moveTo=Time.frameCount+2;
        blade.CancelInput(); Close();
    }
    private void ReceiveState()
    {
        int i=IndexOf(myId);
        bool t=trainer==myId && myId>0;
        bool f=i>=0 && journey;
        if(lesson>0 && (t || f))LeaveLesson(false);
        if(!journey && i!=slot)Toast(i>=0?"已入队   ·   一同前往青色灯门":"已离队   ·   留在篝火旁等候");
        slot=i;
        if(lesson==0 && t!=training)
        {
            training=t;display=false;
            if(t){Go(new Vector3(-11,.08f,1.8f));Toast("鹿角桩   ·   挡、弹、闪   /   离开训练圈结束");}
            blade.Restore(1f);
        }
        if(f!=inForest || (f&&seenRun!=run))
        {
            inForest=f; display=false;seenRun=run;
            dead=false;old=-1;seenWave=wave;seenWipe=wipe;
            if(i>=0)seenRevive=recovery[i];
            atSea=f&&chapter>=2;
            v.Scene(f?chapter:0);
            blade.Restore(1f);
            if(f)
            {
                if(!atSea)resume=state&Route;
                Go(Checkpoint());Chime(3);
                Toast(atSea?v.Title(chapter)+"    ·    "+v.Boss():"苔铃林庭   ·   沿鹿印寻找巨钟");
            }
            else
            {
                Go(new Vector3(0,.1f,-2.05f));Toast("余灯驿站   ·   可从青灯续行");
            }
        }
        if(f)
        {
            if(seenWave!=wave)
            {
                seenWave=wave;dead=false;blade.Restore(1f);
                Go(atSea?v.Battle(i):new Vector3(14+((i%2)*2-1)*.96f,.12f,106+(i/2)*1.6f));
                Toast(atSea?v.Boss()+"    ·    观察三座机关":"缠根鹿王    ·    先听角上的铜铃");
            }
            if(seenWipe!=wipe)
            {
                seenWipe=wipe; dead=false;blade.Restore(1f);Go(Checkpoint());
                Toast("纸鸟带你回到安全点   ·   材料与机关进度已保留");
            }
            if((down&(1<<i))!=0) dead=true;
            else if(dead && (seenRevive!=recovery[i]|| Finished()))
            {
                dead=false; blade.Restore(.45f);
                if(recovery[i]-seenRevive>1) Go(Checkpoint());
                Toast("重新起身   ·   短暂无敌");
            }
            else if(dead && Time.time>=retryDown && deathToken==DeathStamp(i))
            {
                retryDown=Time.time+1.1f;Send(71,deathToken);
            }
            seenRevive=recovery[i];
            if(state!=old && atSea)
            {
                v.Record(old);old=state;saved="已记录";changeAt=Time.time+2.6f;
            }
            if(state!=old)
            {
                int changed=old<0?0:state&~old;
                int add=(state&Permanent)&~history;
                history|=state&Permanent;
                resume=state&Route;
                v.First(Own(Lamp),Own(ForgeSword),Own(Chart));maxHp=v.Health();
                if((add&Side)!=0)Toast("发现断桥侧路    青藤纤维  +4");
                if((changed&Bramble)!=0)Toast("枯枝落下了    ·    西边露出一条小路");
                if((changed&Sword)!=0){Chime(1);Toast("借得芽纹剑   ·   按住攻击蓄力，松开施放断根斩");}
                if((changed&Step)!=0)Toast("短梯已落锁   ·   从侧面看看断桥");
                if((changed&Warden)!=0){Chime(1);Toast("祭所重归安静    ·    "+(Own(ForgeSword)?"锻台已开放":"精粹 +3   试试桥边的绞盘"));}
                if((changed&Tilt)!=0)Toast("保险链接住了桥   ·   侧面透出一束光");
                if((changed&Span)!=0){Chime(3);Toast("铜轴落锁   ·   南台有了新路，锻台可定型");}
                if((changed&ForgeSword)!=0){Chime(1);Toast("芽纹剑已定型   ·   前往南台底梯");}
                if((changed&Gate)!=0)Toast("锻台捷径   ·   已从圣所一侧推开");
                if((changed&Stag)!=0){Chime(3);Toast("鹿王俯首   ·   去点亮森灯");}
                if((changed&Lamp)!=0)
                {
                    Chime(4);blade.Restore(1f);petals.Play();Reward(1);
                    Toast("森灯亮了   ·   生命上限 "+maxHp+"    /    "+v.gained);
                }
                if((add&Chart)!=0)Toast("船工记录    木肋要弯，桥轴要直。认准绳子两端再解。");
                old=state; Save();
            }
        }
        cleared=chapter==1&&Has(Stag);trap=chapter==1&&Has(Snare);cover=chapter==1&&Has(ShieldWall);
        playing=f||training||display;
        bladeReady=Own(ForgeSword)||(f&&chapter==1&&Has(Sword))||training||atSea;
        if(playing!=advancing && hasJump){advancing=playing;me.SetJumpImpulse(playing?0f:savedJump);}
    }
    private void Show(int index,bool value)
    {
        GameObject o=parts[index];
        if(Utilities.IsValid(o) && o.activeSelf!=value)o.SetActive(value);
    }
    private void Refresh()
    {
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
        Show(5,!trap);Show(6,trap);
        Show(7,!Has(Cut)&&!Has(Span)&&motion!=1);
        Show(8,!Has(Tilt)&&motion!=2);Show(9,Has(Span));Show(10,!Has(Span));
        Show(11,Has(Tilt));Show(12,!Has(Span));Show(13,Has(Span));
        Show(14,!cover);Show(15,cover);Show(16,!Has(Gate));
        Show(17,!cleared);Show(18,Has(Lamp));
        for(int i=0;i<3;i++)
        {
            bool grown=Root(i);
            Show(19+i,(beds&(1<<i))==0&&!cleared);Show(22+i,grown&&!cleared);
        }
        Show(25,!Has(Bramble));Show(26,true);Show(28,!fight&&!cleared);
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
                float a=Mathf.SmoothStep(0f,1f,(float)(Networking.GetServerTimeInSeconds()-bridgeTime)/(motion==3?3f:1.84f));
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
                me.TeleportTo(landing,lesson>0?Quaternion.identity:me.GetRotation());
                moveTo=-1;
            }
            return;
        }
        if(lesson>0)
        {
            if(Vector3.Distance(p,lessonPost.position)>4.45f)
            {
                LeaveLesson(false);
                Toast("已离开练习圈    ·    点击新手牌可重练");
            }
            return;
        }
        if(training && Time.time>retryExit && Vector3.Distance(p,new Vector3(-11,0,5))>6.35f){retryExit=Time.time+.7f;Send(73,0);}
        if(!inForest) return;
        if(atSea){v.Travel(p);return;}
        if(p.y< -6.1f || p.z<40 || p.z>136 || Mathf.Abs(p.x)>35f)
        {
            blade.hp=Mathf.Max(1f,blade.hp-8f);Go(Checkpoint());Toast("纸鸟把你带回了安全台");return;
        }
        if(Time.time>retryTravel)
        {
            if(p.z>=68 && !Has(Side)){Send(74,0);retryTravel=Time.time+.7f;}
            if(Has(Span)&&!Has(Walked)&&p.z<73.5f&&p.y>-.4f){Send(75,0);retryTravel=Time.time+.7f;}
        }
        if(motion==4&&Time.time>alarm){Chime(2);alarm=Time.time+1.25f;}
        if(fight && p.z<103f) Go(new Vector3(14,.1f,106));
        if(!fight&&!Has(Stag)&&p.z>104f)Go(new Vector3(14,.1f,99));
    }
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
        if(dead||target<0||!blade.heldUse){reviveAt=0;pending=-1;return;}
        if(pending!=target){pending=target;reviveAt=Time.time;}
        if(Time.time-reviveAt>=3f){Send(72,pending);pending=-1;blade.CancelInput();}
    }
    private void Ping(int k)
    {
        Vector3 point=me.GetPosition();
        if(k==1||k==2)
        {
            var h=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            point+=h.rotation*Vector3.forward*3.5f;
        }
        SendCustomNetworkEvent(NetworkEventTarget.All,nameof(Beacon),k,point);
    }
    [NetworkCallable(maxEventsPerSecond: 3)]
    public void Beacon(int k,Vector3 p)
    {
        if(k<0||k>3)return;
        markerPos=p; markerUntil=Time.time+6f;
        label.text=k==0?"集合":(k==1?"危险":(k==2?"有发现":"需要帮助"));
        Chime(2);
    }
    private string LessonGoal()
    {
        if(lesson==6)return "鹿角桩    ·    入门完成    /    左牌重练，右牌回驿";
        if(!blade.drawn || lesson==1)
            return (lesson==1?"1 / 5    取武器":"重新握住武器")+"    ·    "+(vr?"任一手按住握把键，松开即脱手":"按 T 拔出武器");
        string guard=vr?(blade.mainLeft?"右扳机":"左扳机"):"鼠标右键";
        if(lesson==2){
            string tip=blade.weapon==0?"剑尖":blade.weapon==2?"杖头":blade.weapon==5?"枪尖":"瞄点";
            return "2 / 5    命中    ·    "+(vr?tip:"准星")+"对准青色桩心，"+(vr?(blade.mainLeft?"轻扣左扳机":"轻扣右扳机"):"轻点鼠标左键");
        }
        if(lesson==3)return "3 / 5    闪避    ·    白圈快重合时按"+(vr?"跳跃键（Touch 默认右手 A）":"空格键");
        if(lesson==4)return "4 / 5    格挡    ·    面向桩心，第一声铃就按住"+guard;
        return "5 / 5    弹反    ·    先松开，第二声铃响时按"+guard;
    }
    private string LessonCue()
    {
        if(lesson==6)return "前往火塘敲钟    ·    驿站左侧还有三种自由演练";
        if(custom || blade.selecting)return "练习已暂停    ·    合上面板后继续";
        if(vr && lesson==1)return "握把用中指按住    ·    食指扳机出招";
        if(vr && lesson==2 && blade.drawn){
            if(blade.weapon==2 || blade.weapon==5)return "另一手握住前段杆身    ·    可用双手瞄准";
            return "换手时先握住同一柄，再松开原手";
        }
        if(!Near(lessonPost.position,3.86f)||Near(lessonPost.position,.68f))return "请回到桩前的青色脚印处";
        if(lessonHitAt>0)
        {
            if(lessonBell)return lesson==3?"闪避！":lesson==4?"保持格挡":"弹反！";
            return lesson==3?"震地    ·    不能格挡，等白圈收拢":lesson==4?"横扫    ·    现在按住防御，直到接触":"横扫    ·    先松开防御，等桩心闪星";
        }
        return "练习不掉血    ·    左牌重练    /    "+(vr?"右牌跳过":"右牌或 R 跳过");
    }
    private string Goal()
    {
        if(lesson>0)return LessonGoal();
        if(atSea)return v.Goal();
        if(training)return "鹿角桩    ·    "+(trainMode==0?"听铃弹反":(trainMode==1?"踩点闪避":"交替对练"))+"    /    离开训练圈结束";
        if(!inForest)
        {
            if(journey)return Finished()?"同伴正在收灯    ·    等候回驿":fight?"同伴正在挑战守护者":("同伴在"+v.Title(chapter)+"    ·    点对应灯座加入");
            if((v.lamps&1)!=0)return v.Direction();
            if(!belled&&resume==0)
            {
                if((prefs&MetTeacher)==0)return "入门    ·    "+(vr?"指向右前方新手牌扣扳机":"瞄准右前方新手牌点左键")+"    /    也可直接去火塘敲钟";
                return "余灯驿站    ·    靠近火塘，敲响头顶的钟";
            }
            return resume==0?"沿树根走向青色灯门    ·    可在篝火旁组队":"青色灯门    ·    从上次的安全点继续";
        }
        if(!Has(Side))return "林间驿站    ·    沿着鹿印走向断桥";
        if(!Has(Sword))return "断桥南台    ·    到西侧空心树里，换个角度看看桥";
        if(!Has(Step))return "树腹    ·    用芽纹剑砍断吊着短梯的藤";
        if(!Has(Warden))return "荆棘祭所    ·    击败守卫，或用落枝卡住它的盾";
        if(motion==4)return "落桥区有人    ·    请退回南台插销以外";
        if(Has(Tilt))return "桥歪了    ·    听听侧洞的回声，拉铃复位";
        if(!Has(Span))return "北台绞盘    ·    看清哪根藤该留在铜轴旁";
        if(!Has(ForgeSword)&&!Has(Under))return "祭所锻台    ·    用 12 份纤维和 3 份精粹定型";
        if(!Has(Under))return "走过落桥    ·    从南台东侧的底梯下到桥底";
        if(!Has(Gate)&&!Has(Shrine)&&!Has(Stag))return "沿根道上坡    ·    推开钟下圣所通往锻台的捷径";
        if(!Has(ForgeSword))return "经捷径回祭所锻台    ·    给芽纹剑定型";
        if(Has(Lamp))return "森灯亮了    ·    从庭院回驿，看看盖板下面";
        if(Has(Stag))return "缠根已断    ·    点亮鹿王身后的森灯";
        if(fight)return "鹿王庭院    ·    切开种床，诱导冲锋撞上粗根";
        return "钟下圣所    ·    补满药瓶，去北门唤醒鹿王";
    }
    private void Display(VRCPlayerApi.TrackingData head)
    {
        if(Time.time>messageUntil)note.text="";
        note.enabled=!blade.selecting;
        if(Time.time>changeAt)saved="";
        if(custom) DrawMenu();
        objective.text=Goal();
        string text="";
        if(aimed>=0)
        {
            text="◇    "+labels[aimed];
            int n=codes[aimed];
            if(n==46)text=lesson>0?"◇    从头重练":"◇    新手教程    ·    个人练习，不掉血";
            if(n==47)text=lesson==6?"◇    返回火塘":"◇    跳过教程，回到驿站";
            if(n>=16&&n<=21)
            {
                int c=n-14;int mask=v.Required(c);
                text=v.Title(c)+"    ·    "+((v.lamps&mask)!=mask?"未开启":(v.lamps&(1<<(c-1)))!=0?"重游":v.Route(c)==0?"前往":"续行");
            }
        }
        if(vr && playing && text=="" && !dead)text=blade.DefenseCue();
        if(CanPull())text="◆   靠近胸口，点击拔出腐根";
        if(pending>=0)text="救援    "+Mathf.Clamp((int)((Time.time-reviveAt)*33.34f),0,100)+" %";
        if(dead&&slot>=0)text="倒地待援    "+Mathf.Max(0,(int)(expire[slot]-Networking.GetServerTimeInSeconds()))+" 秒";
        prompt.text=custom||blade.selecting?"":text;
        string s="";float near=18f;
        if(lesson>0)s=LessonCue();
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
        threat.text=s;
        int count=Count();
        string team="同行 "+count+" / 4   "+tiers[ActiveTier()]+(chapter==6?"":"   Lv."+v.Level());
        string stats="生命 "+Mathf.CeilToInt(blade.hp)+"/"+maxHp+"    专注 "+(int)blade.focus+"    盾势 "+(int)blade.shield+"    闪 "+blade.steps+"    药 "+blade.bottles;
        if(blade.lanceReady && chapter!=6 && count==1)stats+="    <color=#7EE7FF>雷护</color>";
        string extra=vr?(blade.drawn?"主扳机攻  副扳机挡  跳跃闪避":"握把持武器  另一手可握副盾"):"左键攻击    右键格挡    空格闪避    H 药    长按 F 换装";
        if(!playing)extra=vr?"右摇杆上推行囊  下推长按开盘":"B 行囊    T 召唤    长按 F 换装    点击火塘入队";
        if(lesson>0)extra=vr?(blade.mainLeft?"左扳机攻  右扳机挡  跳跃闪避":"右扳机攻  左扳机挡  跳跃闪避"):"T 收放    左键攻击    右键格挡    空格闪避    R 离开    B 行囊";
        string shortInfo=playing?stats:team+"    "+blade.WeaponName()+(vr?"":"    P 提示");
        vitals.text=vr?"":shortInfo+"\n<size=27>"+extra+"</size>";
        if(!vr)
        {
            if(meters.activeSelf!=playing)meters.SetActive(playing);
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
        roster.text=(vr?"":(playing?blade.WeaponName()+"    "+team+"    ":""))+saved;
    }
    private void LateUpdate()
    {
        if(!Utilities.IsValid(me))return;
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
        if(Time.time<nextUI)return;
        nextUI=Time.time+.08f;
        Vector3 at=vr?hand.position:h.position;
        Vector3 dir=(vr?hand.rotation:h.rotation)*Vector3.forward;
        aimed=Aim(at,dir);
        if(vr&&!blade.selecting&&aimed>=0)
        {
            pointer.gameObject.SetActive(true);
            pointer.position=targets[aimed].bounds.center-dir*.19f;
        }
        else if(pointer.gameObject.activeSelf)pointer.gameObject.SetActive(false);
        Display(h);
    }
    private void Update()
    {
        if(!Utilities.IsValid(me))return;
        Animate();
        if(!restored)return;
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
        Direct(); ReceiveState(); Refresh(); LocalTravel(); Rescue();
        if(rewardPage>=0 && Time.time>=offerAt && !custom && !blade.selecting && !dead){
            int w=rewardPage;rewardPage=-1;
            if(inForest && chapter==w+1 && !fight)Armory(w);
        }
    }
}
