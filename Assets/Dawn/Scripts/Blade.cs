using UnityEngine;
using UnityEngine.UI;
using UdonSharp;
using VRC.SDKBase;
using VRC.Udon.Common;

// Local, responsive combat. Networked encounters originate in GroveFoe.
// Quest routes targeting, world actions and ephemeral FX to the other players.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class Blade : UdonSharpBehaviour
{
    public Quest q;
    public Transform hand,buckler,focusBar,cue;
    public Transform[] rack;
    public Vector3[] tips;
    [HideInInspector] public bool mainLeft,shieldGrip,braced;
    private bool passing;
    private float looseUntil;
    public Transform[] buds,arcs,bits;
    public GameObject shortSword,sprout;
    public GameObject[] gauges;
    public AudioSource sfx;
    public AudioClip[] tones;

    [HideInInspector] public float hp=100f,focus=100f,shield=100f;
    [HideInInspector] public int steps=2,bottles=2;
    [HideInInspector] public bool blocking,heldUse;
    public bool haptics=true, leftHanded, triggerOnly, doubleTap;

    private VRCPlayerApi me;
    private bool vr,visible,hadBud,pressing,charged,guardHeld;
    private float pressTime=-10f,lastPress=-10f;
    private float guardFrom=-10f,guardTo=-10f,guardReleased=-10f,parryTo=-10f;
    private float brokenTo,freeDefendAt,guardUp,shieldReset,stepReset,focusReset;
    private float evadeAt=-10f,healAt,invulnTo;
    private float nextAttack,attackAt=-10f,comboExpires,riposteTo;
    private int combo,move,riposte;
    private bool swingArmed=true,tipValid;
    private Vector3 prevTip,arcStart;
    private float arcTime;

    private int[] active = new int[] { -1,-1,-1,-1 };
    private float[] birth = new float[4];
    private Vector3[] startPoint = new Vector3[4];
    private Quaternion[] alignment = new Quaternion[4];
    private int nearSlot,farSlot;

    // The seven lanterns use fixed IDs. The starter bow and staff never require
    // a mastery flag; the same choice becomes the regional relic as soon as earned.
    [HideInInspector] public int weapon;
    public GameObject[] styles,crests;
    [HideInInspector] public bool lanceReady;
    [HideInInspector] public int lanceSaves,lanceSaved;
    [HideInInspector] public int windThrows,windReturns,windRescues,flowCasts,flowEvades;
    private Vector3 castStart;
    private bool flowing;
    private float previousArrow=-10f;
    private int stopped;
    private bool SoloLance()
    {
        return weapon==5 && q.chapter!=6 && q.Count()==1 && q.playing && drawn;
    }
    private void ChargeGuard()
    {
        if(SoloLance())lanceReady=true;
    }
    private int TakeBlow(float loss,int result)
    {
        stopped=0;
        int actual=Mathf.CeilToInt(loss);
        if(q.chapter==6 || actual<=0)return actual;
        int defense=q.v.GuardBonus(q.v.helm,q.v.mail);
        actual=Mathf.Max(1,actual-(actual*defense+50)/100);
        // Spend one charge on a missed defence or a broken guard. Ordinary
        // blocked chip damage does not consume it. Switching never banks it.
        if((result==0 || result==6) && lanceReady && SoloLance())
        {
            stopped=Mathf.Min(actual-1,(actual*40+50)/100);
            if(stopped>0)
            {
                lanceReady=false;lanceSaves++;lanceSaved+=stopped;
                actual-=stopped;
            }
        }
        return actual;
    }
    private int outfit=-1,markIndex=-1;
    private int Sigil()
    {
        return q.chapter==6 ? -1 : q.v.Crest(weapon);
    }
    private int Temper(int w,int action,int style)
    {
        if(style==1 && action<=2)return w==3?4:2;
        if(style==2 && action==5)return 8;
        if(style==3 && (action==3 || action==4))return 7;
        return 0;
    }
    // Every offensive bonus is suppressed in the Tower, even on replays.
    private int GearDamage(int w,int action)
    {
        if(q.chapter==6)return 0;
        bool counter=action==3 || action==4;
        int plus=Temper(w,action,q.v.Style(w));
        if(counter && Sigil()==4)plus+=4;
        if(w==6 && q.Count()==1){
            if(counter)plus+=7;
            if(inField && Time.time<fieldEnd)plus+=4;
        }
        return plus;
    }
    [HideInInspector] public bool drawn,selecting;
    public GameObject[] kit;
    public GameObject starterBow,starterStaff;
    public Transform[] bowLine,shots,bursts;
    public Transform aimPoint,attune,wardRing;
    public RectTransform dial,dialCursor;
    public RectTransform[] dialTiles;
    public Image[] dialRims;
    public Text[] dialNames,dialHints;
    public Text dialTitle,dialNote,dialKey;
    public Mesh[] forms,wakes,petals;
    public MeshFilter bloom,orbit,ripple;
    public MeshFilter[] pathsFX,impacts;

    // Two alternating local contacts stay independent of two remote ones.
    // All meshes and PCM are baked in the editor. A contact is a visual cue
    // only. It never calls Strike or changes the combat clock.
    private int[] flower={-1,-1,-1,-1};
    private float[] appears=new float[4];
    private Vector3[] landAt=new Vector3[4];
    private Quaternion[] facingFX=new Quaternion[4];
    private bool[] chargedFX=new bool[4],solid=new bool[4];
    private int localLand,otherLand,formShown=-1;
    private float knockAt=-9f,blockAt=-9f,deflectAt=-9f,fieldAt=-9f,wardAt=-9f;
    private float knock,windup;
    private bool connected,queued,queuedSkill,lowFocus;
    private float queueUntil;
    private Vector3 queueOrigin,queueDir;

    private string[] names={"芽纹剑","回风环","潮汐杖","炉心锤","照影弓","雷索枪","归火灯","收起"};
    private string[] arts={"断根斩","驻风","凝潮","裂炉重砸","照影箭","跃雷","守灯光域"};
    private string[] paths={"剑卫 · 弹反追斩","御风者 · 去回双击","法师 · 水弹控场","重卫 · 撼地破甲","射手 · 远距显形","枪士 · 连锁导电","守灯者 · 减伤护持"};
    private string[] keys={"1","4","3","5","2","Z","X","T"};
    private string[] gates={"林庭","风峡","水殿","炉城","镜馆","雷塔","圣所"};
    private float[] recovery={.48f,.83f,.52f,.96f,.64f,.56f,.52f};
    private float[] charges={.48f,.47f,.44f,.69f,.53f,.46f,.52f};
    private int[] costs={25,25,30,40,20,30,40};
    private int[] power={16,11,14,32,20,18,16};
    private int[] special={42,18,30,64,36,32,0};
    private int[] pressure={8,6,6,19,9,10,7};
    private int[] crush={44,13,23,58,25,25,0};
    private float[] reach={3.38f,16f,16f,3.7f,20f,5f,6f};
    private float[] highReach={5.4f,18f,20f,4.8f,24f,10f,0f};
    private float[] carry={1,.85f,.87f,.72f,.72f,.77f,.77f};
    private int seenChapter=-1,model=-1,hover=-1;
    private bool upgraded,wasPlaying,gripDown,releasePick,stickDown,stickUsed;
    private float gripTime,stickTime,summonTime=-1,quietUntil;
    private float fieldEnd,returnAt,catchAt;
    private Vector3 fieldCenter,windAnchor;
    private bool inField,fieldSpent,windHeld;
    private int[] volley=new int[]{-1,-1,-1,-1};
    private float[] fired=new float[4];
    private Vector3[] launchAt=new Vector3[4],trajectory=new Vector3[4];
    private Vector3[] departure=new Vector3[4];
    private int localShot,foreignShot;

    private bool CanDraw(int id)
    {
        return id==0 || id==2 || id==4 || q.Weapon(id);
    }
    private string Relic(int id)
    {
        if(id==0 && !q.bladeReady) return "旅者短剑";
        if(id==2 && !q.Mastered(2)) return "溪流杖";
        if(id==4 && !q.Mastered(4)) return "练习弓";
        if(id<7 && q.v.Style(id)>0)return q.v.Model(id,q.v.Style(id));
        return names[id];
    }
    public string WeaponName()
    {
        return Relic(weapon);
    }

    // Selecting a type never presses a VR grip. When selected bare-handed
    // the new type is ready to be summoned with either controller.
    // 80..86 select a form, 87 sheathe, 88 wheel, 89 cycle.
    public void Pick(int n)
    {
        if(q.dead || q.menu.activeSelf || n<80 || n>89) return;
        int id=n-80;
        if(id==8)
        {
            if(selecting) CloseDial();
            else OpenDial(false);
            return;
        }
        if(id==9)
        {
            id=weapon;
            for(int i=0;i<7;i++){
                id=(id+1)%7;
                if(CanDraw(id))break;
            }
        }
        if(id<7 && !CanDraw(id)){
            q.Toast("前往"+gates[id]+"取得"+names[id]);CloseDial();return;
        }
        if(WeaponLocked())return;
        looseUntil=0;
        if(vr && (id!=weapon || id==7)){braced=false;passing=false;}
        bool held=guardHeld;
        CancelInput();
        float now=Time.time;
        if(held) guardReleased=now;
        quietUntil=now+.23f;
        if(id!=weapon && q.chapter!=6)returnAt=0;
        if(id==7)
        {
            lanceReady=false;drawn=false;Sound(7);q.Toast("已收起兵器");return;
        }
        if(id!=weapon) { lanceReady=false;combo=0; comboExpires=0; riposteTo=0; attackAt=-10;catchAt=0; }
        weapon=id;
        if(!vr)drawn=true;
        model=-1;tipValid=false;summonTime=now;
        Sound(9);Pulse(true,.14f);
        if(vr && !drawn){q.Toast(WeaponName()+"    ·    任一手按住握把键取用");return;}
        if(Utilities.IsValid(me)){
            var h=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Launch(8,h.position+h.rotation*new Vector3((vr?mainLeft:leftHanded)?-.29f:.29f,-.19f,.62f),h.rotation*Vector3.forward,false);
        }
        q.Toast(WeaponName()+"   ·   "+paths[id]+"   /   长按 "+arts[id]);
    }
    private bool WeaponLocked()
    {
        if(Time.time>=brokenTo) return false;
        CloseDial();q.Toast("破防中 · 稍后再换");return true;
    }
    private void ToggleWeapon(){Pick(drawn?87:80+weapon);}
    private void OpenDial(bool releaseToPick)
    {
        if(!Utilities.IsValid(me) || q.dead || q.menu.activeSelf)return;
        CancelInput();
        selecting=true;releasePick=releaseToPick;
        var h=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        dial.SetPositionAndRotation(h.position+h.rotation*Vector3.forward*1.16f,h.rotation);
        dial.gameObject.SetActive(true);
        for(int i=0;i<8;i++){
            bool usable=i==7 || CanDraw(i);
            dialNames[i].text=Relic(i);
            dialHints[i].text=!usable?"未得":(i==weapon && drawn?"在手":(vr?"◇":keys[i]));
            dialNames[i].color=usable?new Color(1f,.94f,.75f):new Color(.49f,.58f,.55f);
        }
        hover=-2;
        AimDial();Sound(9);
    }
    private void CloseDial()
    {
        if(!selecting)return;
        selecting=false;releasePick=false;
        quietUntil=Time.time+.24f;
        dial.gameObject.SetActive(false);
    }
    private int Sector(float x,float y)
    {
        if(x*x+y*y<138f*138f)return -1;
        float a=Mathf.Atan2(x,y)*Mathf.Rad2Deg;
        return Mathf.FloorToInt((a+382.5f)/45f)%8;
    }
    private void AimDial()
    {
        var a=Pose(true);
        Vector3 ray=a.rotation*Vector3.forward;
        float cos=Vector3.Dot(ray,dial.forward);
        Vector3 xy=Vector3.zero;
        if(cos>.25f){
            float dist=Vector3.Dot(dial.position-a.position,dial.forward)/cos;
            if(dist>0f)xy=dial.InverseTransformPoint(a.position+ray*dist);
        }
        xy.z=0;
        int n=Sector(xy.x,xy.y);
        if(xy.magnitude>432f)xy=xy.normalized*432f;
        dialCursor.anchoredPosition=new Vector2(xy.x,xy.y);
        if(n==hover)return;
        hover=n;
        for(int j=0;j<8;j++)
        {
            dialTiles[j].localScale=Vector3.one*(j==n?1.16f:1f);
            Color c=new Color(.49f,.39f,.25f);
            if(j==weapon && drawn)c=new Color(.43f,1f,.87f);
            if(j==n)c=new Color(1f,.87f,.44f);
            dialRims[j].color=c;
        }
        dialTitle.text=n<0?"七 灯 盘":Relic(n);
        string accept=releasePick?(vr?"摇杆回中选取":"松开选取"):(vr?"扣扳机选取":"点击选取");
        if(n<0){
            dialNote.text=vr?"主手指向兵器\n"+accept:"视线对准兵器\n"+accept;
            dialKey.text=releasePick?(vr?"指向中心回杆取消":"居中松开取消"):"点击中心关闭";
        }
        else if(n==7){
            dialNote.text="兵器归鞘\n保留当前选择"; dialKey.text=accept;
        }
        else if(!CanDraw(n)){
            dialNote.text=paths[n]+"\n前往"+gates[n]+"取得";dialKey.text="尚未解锁";
        }
        else{
            dialNote.text=paths[n]+"\n"+(n==0&&!q.bladeReady?"拔出芽纹剑解锁技能":arts[n]+"  ·  "+costs[n]+" 专注");
            dialKey.text=accept;
        }
    }
    private void ConfirmDial()
    {
        if(!selecting)return;
        AimDial();
        int n=hover;
        CloseDial();
        if(n>=0)Pick(80+n);
    }
    private void Grip(bool value)
    {
        if(q.dead||q.menu.activeSelf)return;
        if(value)
        {
            if(selecting){ConfirmDial();return;}
            if(!gripDown){gripDown=true;gripTime=Time.time;}
        }
        else if(selecting&&releasePick) ConfirmDial();
        else if(gripDown)
        {
            gripDown=false;ToggleWeapon();
        }
    }
    private int StandWeapon(Vector3 at)
    {
        if(!q.camp.gameObject.activeInHierarchy)return -1;
        float best=.14f*.14f;
        int choice=-1;
        for(int i=0;i<3;i++)
        {
            float d=(at-rack[i].position).sqrMagnitude;
            if(d<best){best=d;choice=i==0?4:i==1?0:2;}
        }
        return choice;
    }
    private bool OnShaft(Vector3 local)
    {
        return (weapon==2 || weapon==5) && local.y>=.18f && local.y<=(weapon==2?.49f:.59f)
            && local.x*local.x+local.z*local.z<.115f*.115f;
    }
    // A second grip at the hilt is a hand-off. Higher up a pole it steers
    // the shaft. An independent grip elsewhere takes the buckler.
    private void Hold(bool left,Vector3 at,Vector3 other,Quaternion otherRotation)
    {
        if(q.dead || q.menu.activeSelf || selecting)return;
        if(drawn)
        {
            if(left==mainLeft || shieldGrip || braced || passing)return;
            Vector3 separation=at-other;
            passing=separation.sqrMagnitude<.16f*.16f;
            braced=!passing && OnShaft(Quaternion.Inverse(otherRotation)*separation);
            shieldGrip=!passing && !braced;
            tipValid=false;Pulse(false,.16f);
            return;
        }
        if(shieldGrip && left!=mainLeft)return;
        mainLeft=left;
        int offered=StandWeapon(at);
        if(offered>=0 && offered!=weapon && Time.time>=brokenTo)
        {
            drawn=true;Pick(80+offered);
            return;
        }
        drawn=true;looseUntil=0;model=-1;tipValid=false;
        quietUntil=Time.time+.19f;summonTime=Time.time;
        Pulse(true,.18f);Sound(9);
    }
    private void LetGo(bool left)
    {
        if(left!=mainLeft)
        {
            passing=false;braced=false;shieldGrip=false;tipValid=false;
            if(!drawn && guardHeld)Guard(false);
            return;
        }
        if(!drawn)return;
        float now=Time.time;
        bool transfer=passing || braced;
        passing=false;braced=false;
        // Releasing a grip must never release a charged spell. A queued
        // attack, rescue or live trigger also cannot move to the new hand.
        queued=false;pressing=false;charged=false;heldUse=false;holdingKey=false;tipValid=false;
        if(guardHeld && (!shieldGrip || transfer))Guard(false);
        if(transfer && !q.dead && !selecting && !q.menu.activeSelf)
        {
            mainLeft=!left;quietUntil=now+.22f;Pulse(true,.19f);return;
        }
        drawn=false;lanceReady=false;
        looseUntil=visible && !q.dead && !selecting && !q.menu.activeSelf?now+1.25f:0f;
        if(!shieldGrip)mainLeft=leftHanded;
    }
    public override void InputGrab(bool value,UdonInputEventArgs args)
    {
        if(!vr || !Utilities.IsValid(me))return;
        bool left=args.handType==HandType.LEFT;
        // Release events must still work while a menu hides the models.
        if(!value){LetGo(left);return;}
        var a=Pose(left==mainLeft);
        var b=Pose(left!=mainLeft);
        Hold(left,a.position,b.position,b.rotation);
    }
    public override void InputLookVertical(float value,UdonInputEventArgs args)
    {
        if(!vr)return;
        if(value>-.38f){
            if(stickDown && selecting && releasePick)ConfirmDial();
            stickDown=false;stickUsed=false;
            return;
        }
        if(value<-.77f&&!stickDown)
        {
            stickDown=true;stickTime=Time.time;
            stickUsed=selecting||gripDown||q.menu.activeSelf||q.dead;
        }
    }
    private void Shortcuts(float now)
    {
        if(q.dead||q.menu.activeSelf){if(selecting||gripDown)CancelInput();return;}
        if(!vr)
        {
            if(Input.GetKeyDown(KeyCode.F))Grip(true);
            if(Input.GetKeyUp(KeyCode.F))Grip(false);
            if(Input.GetKeyDown(KeyCode.T))ToggleWeapon();
            if(Input.GetKeyDown(KeyCode.Alpha1))Pick(80);
            if(Input.GetKeyDown(KeyCode.Alpha2))Pick(84);
            if(Input.GetKeyDown(KeyCode.Alpha3))Pick(82);
            if(Input.GetKeyDown(KeyCode.Alpha4))Pick(81);
            if(Input.GetKeyDown(KeyCode.Alpha5))Pick(83);
            if(Input.GetKeyDown(KeyCode.Z))Pick(85);
            if(Input.GetKeyDown(KeyCode.X))Pick(86);
        }
        if(stickDown&&!stickUsed)
        {
            if(gripDown||selecting)stickUsed=true;
            else if(now-stickTime>=.38f){stickUsed=true;OpenDial(true);}
        }
        if(!vr && gripDown && now-gripTime>=.32f)OpenDial(true);
        if(selecting)AimDial();
    }

    private void Start()
    {
        me=Networking.LocalPlayer;
        if (Utilities.IsValid(me)) vr=me.IsUserInVR();
        mainLeft=leftHanded;
    }

    private void Sound(int id)
    {
        if (Utilities.IsValid(sfx)) sfx.PlayOneShot(tones[id]);
    }
    private void Pulse(bool main,float power)
    {
        if (!haptics || !vr || !Utilities.IsValid(me)) return;
        bool left=main==mainLeft;
        me.PlayHapticEventInHand(left ? VRC_Pickup.PickupHand.Left : VRC_Pickup.PickupHand.Right,
            .032f,power,.57f);
    }

    private VRCPlayerApi.TrackingData Pose(bool main)
    {
        if (!vr) return me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        return me.GetTrackingData(main==mainLeft
            ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand);
    }
    public void CancelInput()
    {
        CloseDial();gripDown=false;looseUntil=0;
        queued=false;
        if(stickDown)stickUsed=true;
        holdingKey=false;
        heldUse=false;pressing=false;charged=false;
        guardHeld=false;blocking=false;
        guardFrom=-10f;guardTo=-10f;guardReleased=-10f;parryTo=-10f;
        tipValid=false;
    }
    public void Restore(float fraction)
    {
        CancelInput();
        float now=Time.time;
        hp=Mathf.Max(1,Mathf.Ceil(q.maxHp*Mathf.Clamp01(fraction)));
        lanceReady=false;stopped=0;
        if(q.chapter!=6)returnAt=0;
        previousArrow=-10f;
        if (fraction>=1f){
            bottles=2;lanceSaves=0;lanceSaved=0;
            windThrows=0;windReturns=0;windRescues=0;flowCasts=0;flowEvades=0;
        }
        focus=100f; shield=100f; steps=2;
        nextAttack=now;freeDefendAt=now;brokenTo=now;guardUp=0;
        combo=0;comboExpires=0;riposte=0;riposteTo=0;evadeAt=-10;attackAt=-10;
        connected=false;knockAt=-9f;blockAt=-9f;deflectAt=-9f;
        invulnTo=now+(fraction<1f?2f:.25f);
    }

    public void Heal()
    {
        float now=Time.time;
        if (!q.playing || q.dead || hp<=0 || now<healAt) return;
        if (q.training) {q.Toast("演练不消耗药瓶");return;}
        if (hp>=q.maxHp){q.Toast("生命已满");return;}
        if (bottles<=0){q.Toast("药瓶已空，前往圣所补充");return;}
        bottles--;
        hp=Mathf.Min(q.maxHp,hp+q.maxHp*.4f+(Sigil()==0?8f:0f));
        healAt=now+.8f;
        Sound(12);Pulse(false,.19f);
        if(Utilities.IsValid(me)) Launch(9,me.GetPosition()+Vector3.up*.3f,Vector3.up,false);
        q.Toast("饮下药露 · 余 "+bottles+" 瓶");
    }

    // Only body movement during this press counts. Hand tremor, aiming and
    // vertical motion cannot start the shorter charge. Latch until release.
    private bool FlowingCast(Vector3 here)
    {
        Vector3 delta=here-castStart;
        return weapon==2 && q.chapter!=6 && delta.x*delta.x+delta.z*delta.z>=.04f;
    }
    private float ChargeTime()
    {
        if(weapon!=2 || q.chapter==6)return charges[weapon];
        if(!flowing && FlowingCast(me.GetPosition()))flowing=true;
        return flowing?.34f:charges[2];
    }
    private bool holdingKey;
    private void MainPress(bool value)
    {
        if (!Utilities.IsValid(me))return;
        if(selecting){if(value)ConfirmDial();return;}
        if(value==holdingKey || gripDown)return;
        holdingKey=value;heldUse=false;
        float now=Time.time;
        var a=Pose(true);
        Vector3 dir=a.rotation*Vector3.forward;
        if (value)
        {
            if (now-lastPress<.045f) return;
            lastPress=now;pressing=false;charged=false;queued=false;
            if(q.Use(a.position,dir,false))return;
            if(q.menu.activeSelf || q.dead || hp<=0) return;
            if(!drawn){
                if(vr)q.Toast("按住任一手握把键取用"+WeaponName()+"    ·    扣扳机攻击");
                else if(q.playing)Pick(80+weapon);
                return;
            }
            // Only a combat press may start rescue. Healing requires the wrist
            // button or desktop H, even when seated with both hands together.
            heldUse=true;
            pressing=true;pressTime=now;flowing=false;
            if(weapon==2 && q.chapter!=6)castStart=me.GetPosition();
        }
        else if (pressing)
        {
            pressing=false;
            if(now-pressTime<5f)
            {
                bool skill=now-pressTime>=ChargeTime() && (weapon!=0 || q.bladeReady);
                // Only a button release can buffer the next attack. A tracked
                // swing never hits anything after the player's hand stops.
                if(CanQueue(now))
                {
                    queued=true;queuedSkill=skill;queueUntil=now+.155f;
                    queueOrigin=a.position;queueDir=dir;
                }
                else Attack(a.position,dir,skill);
            }
        }
    }
    private bool CanQueue(float now)
    {
        return nextAttack>now && nextAttack-now<=.12f && now>=brokenTo && !guardHeld && !selecting;
    }
    public override void InputUse(bool value,UdonInputEventArgs args)
    {
        if (!Utilities.IsValid(me)) return;
        if (!vr || (args.handType==HandType.LEFT)==mainLeft) MainPress(value);
        else if(q.menu.activeSelf || selecting)return;
        else if(q.playing && (drawn || shieldGrip || guardHeld))Guard(value);
        else if(value){
            var p=Pose(false);
            q.Use(p.position,p.rotation*Vector3.forward,false);
        }
    }
    public override void InputJump(bool value,UdonInputEventArgs args)
    {
        if(value) Evade();
    }
    public override void InputDrop(bool value,UdonInputEventArgs args)
    {
        if(!vr) Guard(value);
    }
    private void Guard(bool up)
    {
        if (up && (q.menu.activeSelf || selecting || (!drawn && !shieldGrip))) return;
        float now=Time.time;
        if (up==guardHeld) return;
        if (up && (!q.playing || q.dead || hp<=0)) return;
        guardHeld=up;
        if(!up)
        {
            guardReleased=now;
            if (blocking) Lower(now);
            return;
        }
        queued=false;
        if(doubleTap && vr && now-guardReleased<.24f && steps>0 && now-evadeAt>=.42f)
        {
            Evade();return;
        }
        if(now>=freeDefendAt && now>=brokenTo) Raise(now,now-guardReleased>=.28f);
    }
    private void Raise(float now,bool precise)
    {
        blocking=true;guardFrom=now;guardTo=now+3600f;
        parryTo=precise?now+(q.assist ? .26f:.16f):now-1f;
    }
    private void Lower(float now)
    {
        blocking=false;guardTo=now;
        shieldReset=now+.6f;
    }
    private bool SpendStep(float now)
    {
        if(now-evadeAt<.42f || steps<=0) return false;
        if(steps==2)stepReset=now+1.7f;
        steps--;evadeAt=now;queued=false;
        // A dodge can carry a held staff cast, never a queued release.
        if(weapon==2 && q.chapter!=6 && pressing && holdingKey && now-pressTime<5f)
            flowEvades++;
        else pressing=false;
        return true;
    }
    private void Recover(float now,float dt)
    {
        if(!blocking && now>shieldReset && shield<100f)shield=Mathf.Min(100f,shield+32f*dt);
        if(focus<100f && now>=focusReset)focus=Mathf.Min(100f,focus+12f*dt);
        if(steps<2 && now>=stepReset){steps++;stepReset+=1.7f;}
    }
    private void Evade()
    {
        if (q.menu.activeSelf || selecting || !q.playing || q.dead || hp<=0 || !Utilities.IsValid(me)) return;
        if(!SpendStep(Time.time)){
            if(steps==0 && q.training)q.Toast("闪避次数用完了    ·    等蓝灯恢复");
            return;
        }
        Vector3 p=me.GetPosition()+Vector3.up*.27f;
        Launch(7,p,Vector3.up,false);q.Flash(7,p,Vector3.up);
        Pulse(false,.11f);Sound(7);
        if(q.training)q.Toast("化影    ·    剩余 "+steps+" 次    /    原地避开一击");
    }

    // Only show a short acknowledgement for an accepted action. Do not
    // obscure interaction targets, or label the entire animation invulnerable.
    public string DefenseCue()
    {
        float now=Time.time;
        if(now<brokenTo)return "<color=#FFBCA5>破防   ·   暂时不能格挡</color>";
        if(now<evadeAt+.42f)return "化影    ·    剩余 "+steps+" / 2";
        if(blocking && now<guardFrom+.64f)return "格挡中    ·    盾势 "+Mathf.CeilToInt(shield);
        return "";
    }

    private float lastSpentStep=-20f;
    // Solve against the contact timestamp. 0 damage, 1 block, 2 parry, 3 dodge,
    // 4 precise dodge, 5 ignore, 6 guard break (mapped to 0 for the attacker).
    private int Resolve(float now,float hit,Vector3 from,Vector3 face,int damage,bool unblockable,bool heavy)
    {
        if(!q.playing || hp<=0 || q.dead || hit<invulnTo)return 5;
        from.y=0;face.y=0;
        bool front=from.sqrMagnitude<.01f || Vector3.Dot(face.normalized,from.normalized)>=.42261f;
        if(lastSpentStep!=evadeAt && hit>=evadeAt+.04f && hit<=evadeAt+.30f)
        {
            lastSpentStep=evadeAt;
            if(hit<=evadeAt+(q.assist ? .24f : .16f))
            {
                focus=Mathf.Min(100f,focus+(Sigil()==1?15f:10f));
                ChargeGuard();
                riposte=4;riposteTo=now+.85f;nextAttack=now;
                return 4;
            }
            return 3;
        }
        float loss=damage*(q.assist ? .7f : 1f);
        int result=0;
        if(!unblockable && front && hit>=guardFrom && hit<=guardTo && hit>=brokenTo)
        {
            if(hit<=parryTo)
            {
                parryTo=-10; // One counter per raise.
                ChargeGuard();
                riposte=3;riposteTo=now+.85f;
                focus=Mathf.Min(100f,focus+(weapon==0 && q.trait==2?27f:15f));
                shield=Mathf.Min(100f,shield+(Sigil()==2?28f:20f));
                nextAttack=now;
                return 2;
            }
            shield=Mathf.Max(0f,shield-(heavy?45f:28f));
            if(shield<=0)
            {
                brokenTo=now+1.1f;Lower(now);shieldReset=brokenTo;
                loss*=.5f;result=6;
            }
            else
            {
                loss*=.2f;result=1;
            }
        }
        pressing=false;queued=false;
        if(inField && !fieldSpent && hit<fieldEnd && loss>0f)
        {
            fieldSpent=true;loss*=.5f;wardAt=now;
        }
        if(!q.training)hp=Mathf.Max(0f,hp-TakeBlow(loss,result));
        return result;
    }
    public int Receive(Vector3 origin,int damage,bool unblockable,bool heavy,float late)
    {
        if(!Utilities.IsValid(me))return 5;
        float now=Time.time,hit=now-Mathf.Max(0f,late);
        var head=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 look=head.rotation*Vector3.forward;
        int result=Resolve(now,hit,origin-head.position,look,damage,unblockable,heavy);
        if(result==5)return 5;
        if(q.lesson>0)q.LessonDefense(result);
        if(result==4)
        {
            Sound(8); Pulse(true,.18f); q.Toast(lanceReady?"极限闪避    ·    雷护已就绪":"极限闪避 · 出剑追斩");
            Launch(4,head.position+look*.88f-Vector3.up*.43f,look,false);
            return 4;
        }
        if(result==3){q.Toast("闪过");return 3;}
        if(result>0)
        {
            blockAt=now;
            Vector3 contact=vr?Pose(false).position+look*.16f:head.position+look*.79f-Vector3.up*.18f;
            if(result==2)
            {
                deflectAt=now;
                Sound(6);Pulse(false,.54f);Pulse(true,.19f);
                Contact(7,contact,look,.042f,true,false);
                Launch(6,contact,look,false);q.Flash(6,contact,look);
                q.Toast(lanceReady?"精准招架    ·    雷护已就绪":"精准招架 · 出剑反斩");return 2;
            }
            if(result==6)
            {
                Sound(5);q.Toast("盾势耗尽 · 暂时破防");
            }
            else
            {
                Sound(4);
                if(q.training)
                {
                    int early=Mathf.Max(0,Mathf.RoundToInt((hit-guardFrom-(q.assist ? .26f : .16f))*1000f));
                    q.Toast(early>0?"格挡 · 早了约 "+early+" 毫秒":"格挡 · 等铜铃再举盾");
                }
                else q.Toast("格挡");
            }
            Pulse(false,.28f);
            Launch(8,contact,look,false);
        }
        else
        {
            Sound(11); Pulse(false,.37f);
            Launch(10,head.position+look*.74f-Vector3.up*.35f,look,false);
            if(q.training || unblockable)
                q.Toast(unblockable?"震地不可挡 · 走开或闪避":"迎向鹿角，碰盾前按下防御");
        }
        if(stopped>0 && !q.training && hp>0){
            q.Toast("雷护    ·    抵消 "+stopped+" 点伤害"+(result==6?"    /    破防":""));
            Sound(8);Pulse(false,.2f);
            Contact(5,head.position+look*.79f-Vector3.up*.27f,look,.03f,true,false);
        }
        if (hp<=0f){CancelInput();q.Die();}
        return result==6?0:result;
    }
    private int NextMove(float now,bool skill)
    {
        if(skill)return 5;
        if(now<riposteTo)return riposte;
        return now>comboExpires?0:combo;
    }

    private int Damage(int id,int type,bool master)
    {
        int value=type==5?special[id]:power[id];
        if(type==2&&id==0)value=22;
        if(!master)
        {
            if(id==0)value-=3;
            if(id==2)value-=type==5?6:2;
            if(id==4)value-=type==5?6:3;
        }
        if(type==3)value+=22;
        if(type==4)value+=16;
        return value;
    }

    private float Flight(int id,float length,bool high)
    {
        if(id==0)return high?.112f:.073f;
        if(id==1)return .36f;
        if(id==3)return high?.176f:.138f;
        if(id==5)return .074f;
        return Mathf.Clamp(length*(id==4 ? .014f:.024f),.09f,.32f);
    }
    // A brief catch at the contact pose only affects the desktop prop.
    // No player, input, enemy, animation or simulation clock is stopped.
    private float HeldFrame(int id,bool high,bool hit,float elapsed)
    {
        if(!hit || (id!=0 && id!=3 && id!=5))return elapsed;
        float at=Flight(id,0f,high);
        float stop=id==3 ? .085f:id==0 ? .047f:.036f;
        return elapsed-Mathf.Clamp(elapsed-at,0f,stop+(high?.014f:0f));
    }
    private float Kick(float elapsed,float span)
    {
        if(elapsed<=0f || elapsed>=span)return 0;
        float phase=elapsed/span;
        return Mathf.Sin(phase*6.283185f)*(1f-phase)*(1f-phase)*1.64f;
    }
    private void Contact(int id,Vector3 point,Vector3 dir,float delay,bool high,bool other)
    {
        if(other && q.lightFX)return;
        int slot=localLand;
        if(other){slot=2+otherLand;otherLand=1-otherLand;}
        else localLand=1-localLand;
        if(dir.sqrMagnitude<.0001f)dir=Vector3.forward;
        else dir=dir.normalized;
        var f=impacts[slot];
        if(f.gameObject.activeSelf)f.gameObject.SetActive(false);
        f.sharedMesh=petals[id];
        flower[slot]=id;chargedFX[slot]=high;
        appears[slot]=Time.time+delay;
        float setback=Mathf.Min(.49f,Vector3.Distance(point,hand.position)*.17f);
        landAt[slot]=point-dir*(id==7 ? 0:setback);
        facingFX[slot]=Quaternion.LookRotation(dir,Mathf.Abs(dir.y)>.96f?Vector3.right:Vector3.up);
    }
    private void ContactFrame(int slot,float now)
    {
        int id=flower[slot];
        float age=now-appears[slot];
        if(age<0)return;
        bool high=chargedFX[slot];
        bool foreign=slot>1;
        var f=impacts[slot];
        float life=q.lightFX ? .122f:(id==7 ? .325f:high ? .382f:.23f);
        float t=age/life;
        if(t>=1f || (q.lightFX && foreign)){
            f.gameObject.SetActive(false);flower[slot]=-1;return;
        }
        if(!f.gameObject.activeSelf)
        {
            f.gameObject.SetActive(true);
            if(!foreign && id!=7)
            {
                knockAt=now;knock=high ? 1f:.67f;
                sfx.PlayOneShot(tones[20+id],high ? .94f:.71f);
                Pulse(true,id==3 ? .73f:high ? .56f:.33f);
            }
        }
        var tr=f.transform;
        float fly=1f-(1f-t)*(1f-t)*(1f-t);
        float expansion=(.28f+fly*.86f)*(1f-t*t*t);
        float power=(id==7?.67f:high ? 1.25f:.76f);
        if(!foreign && (id==1 || id==2 || id==4))
            power*=Mathf.Clamp(Vector3.Distance(landAt[slot],hand.position)*.126f,1,2.36f);
        if(foreign)power*=.68f;
        if(q.lightFX)power*=.51f;
        float twist=id==1?196f:id==2?44f:id==4?-46f:id==5?-85f:id==7?-28f:17f;
        Vector3 drift=Vector3.up*((id==3?.66f:.26f)*fly-(id==3?.82f:.29f)*t*t);
        if(id==7)drift=Vector3.zero;
        if(id==6)drift=Vector3.up*fly*.41f;
        float extent=power*expansion;
        tr.SetPositionAndRotation(landAt[slot]+drift,facingFX[slot]*Quaternion.AngleAxis(twist*fly,Vector3.forward));
        tr.localScale=new Vector3(extent,extent,extent*(.43f+fly));
    }

    // q.Strike is a deterministic target query and damage request. A landed
    // ranged attack carries the selected point to every player for rendering.
    private float RecoveryTime(int w,bool skill)
    {
        if(w==4 && !skill && q.chapter!=6)return .76f;
        return recovery[w]+(skill?.20f:0f);
    }
    private int ArrowFalloff(int action,float now)
    {
        return q.chapter!=6 && action<=2 && now-previousArrow<1.5f?2:0;
    }
    private bool AlongHandle()
    {
        return weapon==0 || weapon==2 || weapon==3 || weapon==5;
    }
    private int TipIndex()
    {
        if(outfit>=0)return 7+outfit;
        if(!upgraded){
            if(weapon==0)return 28;
            if(weapon==2)return 29;
            if(weapon==4)return 30;
        }
        return weapon;
    }
    private Quaternion Steer(Quaternion grip,Vector3 span)
    {
        if(!braced || (weapon!=2 && weapon!=5) || span.sqrMagnitude<.01f)return grip;
        return Quaternion.FromToRotation(grip*Vector3.up,span.normalized)*grip;
    }
    private Quaternion WeaponRotation(VRCPlayerApi.TrackingData grip)
    {
        if(!braced)return grip.rotation;
        return Steer(grip.rotation,Pose(false).position-grip.position);
    }
    private Vector3 CastAxis(Quaternion rotation)
    {
        return rotation*(AlongHandle()?Vector3.up:Vector3.forward);
    }
    private Vector3 TipAt(Vector3 at,Quaternion rotation)
    {
        return at+rotation*tips[TipIndex()];
    }
    // Preserve the original range budget, measured from the grip. For a
    // bow/lantern the ray is offset to the arrow or wick, parallel to +Z.
    private Vector3 SightOrigin(Vector3 grip,Vector3 tip,Vector3 dir)
    {
        return tip-dir*Vector3.Dot(tip-grip,dir);
    }
    private void Attack(Vector3 origin, Vector3 dir,bool skill)
    {
        float now=Time.time;
        if(selecting || !drawn || q.menu.activeSelf || q.dead || hp<=0 || now<nextAttack || now<brokenTo) return;
        if(weapon==1 && returnAt>0) return;
        Vector3 socket=origin;
        if(vr)
        {
            // Take a single live pose at the moment of firing. PostLateUpdate
            // may still hold last frame's pose, especially on a queued cast.
            bool trained=weapon==0?q.bladeReady:q.Mastered(weapon);
            if(model!=weapon || upgraded!=trained)Mount(trained);
            var grip=Pose(true);
            Quaternion turn=WeaponRotation(grip);
            dir=CastAxis(turn);
            socket=TipAt(grip.position,turn);
            origin=SightOrigin(grip.position,socket,dir);
        }
        bool vine=q.Use(origin,dir,true);
        int w=weapon;
        if(skill && !vine && focus<costs[w] && !q.training)
        {
            if(!charged)Sound(34);
            q.Toast(arts[w]+"需要 "+costs[w]+" 专注");return;
        }
        move=NextMove(now,skill);
        int dmg=Damage(w,move,w==0?q.bladeReady:upgraded)+GearDamage(w,move);
        if(w==4 && !vine && q.chapter!=6)
        {
            dmg-=ArrowFalloff(move,now);
            previousArrow=now;
        }
        if(w==2 && skill && !vine && flowing && q.chapter!=6)flowCasts++;
        int stagger=move==5?crush[w]:pressure[w];
        if(move==2&&w==0)stagger=15;
        if(move==3)stagger+=16;
        if(move==4)stagger+=10;
        if(skill && !vine && !q.training && q.playing)
        {
            focus-=costs[w]-(Sigil()==3?4:0);focusReset=now+1.5f;
        }
        if(blocking) Lower(now);
        attackAt=now;nextAttack=now+RecoveryTime(w,skill);
        freeDefendAt=now+(w==3 ? .49f:(move==2&&w==0 ? .45f:(skill ? .32f:.18f)));
        combo=move<2?move+1:0;comboExpires=now+recovery[w]+.60f;
        riposteTo=0;
        swingArmed=false;arcStart=prevTip;
        connected=false;knockAt=-9f;
        if(w==6 && skill && !vine)
        {
            Vector3 p=me.GetPosition()+Vector3.up*.08f;
            bool lasting=q.chapter!=6 && q.v.Style(6)==2;
            Field(p,lasting);q.Flash(lasting?46:45,p,Vector3.up);
            Sound(12);Pulse(false,.36f);
            q.Toast((lasting?"七秒光域":"五秒光域")+"  ·  下一击减半"+(q.Count()==1&&q.chapter!=6?"  /  独行灯火 +4":""));
            return;
        }
        bool hit=vine || (q.playing && q.Strike(origin,dir,dmg,stagger,move));
        if(q.lesson>0)q.LessonStrike(hit && !vine);
        connected=hit;
        Vector3 contact=vr?socket:origin+dir*1.15f;
        if (!vr) contact-=Vector3.up*.14f;
        if(w==0 || vine)
        {
            Launch(move,contact,dir,false);
            if(hit){
                Vector3 target=vine ? contact+dir*.63f:q.impact;
                Contact(0,target,dir,Flight(0,0,skill),move>=2,false);
                if(vr)q.FlashAimed(34+move,contact,target-contact,dir);
                else q.Flash(34+move,contact,target-contact);
            }
            else q.Flash(move,contact,dir);
            Sound(move<3?move:(move==5?10:13));
        }
        else
        {
            float distance=skill?highReach[w]:reach[w];
            Vector3 end=hit?q.impact:origin+dir*distance;
            if(!hit)
            {
                RaycastHit wall;
                if(Physics.Raycast(origin,dir,out wall,distance,1,QueryTriggerInteraction.Ignore))
                    end=wall.point;
            }
            if(w==3)
            {
                end=me.GetPosition()+Vector3.ProjectOnPlane(dir,Vector3.up).normalized*1.47f+Vector3.up*.13f;
            }
            Vector3 muzzle=socket;
            if(!vr){
                muzzle=hand.position+hand.up*.21f+dir*.32f;
                if(w==2 || w==5)muzzle=hand.position+hand.up*(w==2 ? .654f:.83f);
                if(w==6)muzzle=hand.position-hand.up*.24f;
                if(w==4)muzzle=hand.position+dir*.34f+hand.up*.063f;
            }
            // A close wall or an overlapping target can be behind the tip.
            // Collapse its trail to a flash instead of firing backwards.
            if(vr && w!=3 && Vector3.Dot(dir,end-muzzle)<.015f)end=muzzle+dir*.015f;
            int code=8+(w-1)*2+(skill?1:0);
            Bolt(code,muzzle,end-muzzle,false,hit,vr?dir:Vector3.zero);
            if(hit)Contact(w,q.impact,dir,Flight(w,(end-muzzle).magnitude,skill),move>=3,false);
            if(vr)q.FlashAimed(hit?code+13:code,muzzle,end-muzzle,dir);
            else q.Flash(hit?code+13:code,muzzle,end-muzzle);
            Sound(13+w);
            if(w==1)
            {
                if(q.chapter!=6)windThrows++;
                windAnchor=end;windHeld=skill;returnAt=now+(skill?1.26f:.44f);
                nextAttack=Mathf.Max(nextAttack, returnAt+.29f);
            }
        }
        if(skill)Pulse(true,.17f);
    }

    private void WindBack()
    {
        returnAt=0;
        if(q.dead || weapon!=1 || !drawn || !Utilities.IsValid(me))return;
        Vector3 p=vr?hand.TransformPoint(tips[TipIndex()]):hand.position+hand.up*.18f;
        Vector3 d=p-windAnchor;
        bool hit=d.sqrMagnitude>.001f && q.playing &&
            q.Strike(windAnchor,d.normalized,windHeld?18:11,windHeld?13:6,6);
        if(hit){
            if(q.chapter!=6)windReturns++;
            float frac=Mathf.Clamp01(Vector3.Distance(q.impact,windAnchor)/d.magnitude);
            Contact(1,q.impact,-d,frac*.36f,windHeld,false);
        }
        Bolt(20,windAnchor,d,false,hit,Vector3.zero);q.Flash(hit?33:20,windAnchor,d);
        catchAt=Time.time+.36f;
        Sound(1);
    }
    private void Field(Vector3 p,bool lasting)
    {
        float now=Time.time;
        if(fieldEnd<=now)fieldSpent=false;
        fieldCenter=p;fieldEnd=now+(lasting?7f:5f);fieldAt=now;
        wardRing.SetPositionAndRotation(p,Quaternion.Euler(90,0,0));
        wardRing.localScale=Vector3.one*3.2f;
        wardRing.gameObject.SetActive(true);
    }

    // Codes 8..19 encode one of six non-sword weapon families and charge.
    // A fourth independent channel is reserved for a second remote caster.
    private void Bolt(int code,Vector3 from,Vector3 delta,bool remote,bool hit,Vector3 axis)
    {
        if(code<8||code>20)return;
        int slot=localShot;
        if(remote){slot=2+foreignShot;foreignShot=1-foreignShot;}
        else localShot=1-localShot;
        ClearBolt(slot);
        volley[slot]=code;launchAt[slot]=from;trajectory[slot]=delta;fired[slot]=Time.time;
        int id=code==20?1:1+(code-8)/2;
        departure[slot]=id==3?Vector3.zero:axis;
        solid[slot]=hit;
        pathsFX[slot].sharedMesh=wakes[id-1];
        var shot=shots[slot*6+id-1];
        shot.position=from;shot.gameObject.SetActive(true);
        DrawBolt(slot,0f);
    }
    private void ClearBolt(int slot)
    {
        int old=volley[slot];if(old<0)return;
        int idx=6*slot+(old==20?0:(old-8)/2);
        shots[idx].gameObject.SetActive(false);
        bursts[idx].gameObject.SetActive(false);
        pathsFX[slot].gameObject.SetActive(false);
        volley[slot]=-1;
    }
    private Vector3 FlightPoint(int id,int slot,float u)
    {
        Vector3 pos=launchAt[slot]+trajectory[slot]*(id==3 ? u*u:u);
        float arc=4f*u*(1f-u);
        // Leave the socket tangent to the weapon before blending into the
        // assisted hit. Existing arcs and the final impact remain intact.
        if(departure[slot].sqrMagnitude>.5f)
        {
            Vector3 d=trajectory[slot];
            pos+=(departure[slot]*d.magnitude-d)*(u*(1f-u)*(1f-u));
            arc*=arc;
        }
        if(id==1){
            Vector3 side=Vector3.Cross(Vector3.up,trajectory[slot]).normalized;
            pos+=arc*(Vector3.up*.37f+side*(volley[slot]==20 ? -.46f:.68f));
        }
        if(id==2)pos+=Vector3.up*(arc*.29f);
        if(id==3)pos+=Vector3.up*(.62f*arc);
        if(id==4)pos+=Vector3.up*(arc*.067f);
        if(id==6)pos+=Vector3.up*(arc*.17f);
        return pos;
    }
    private void Wake(int id,int slot,float u,float time,bool high,bool hanging)
    {
        var trail=pathsFX[slot];
        bool spark=id==5;
        float spread=high ? .52f:.32f;
        bool visibleTrail=!q.lightFX && (slot<2 || high) && (hanging || (u>.018f && u<1f+spread));
        if(!visibleTrail){
            if(trail.gameObject.activeSelf)trail.gameObject.SetActive(false);
            return;
        }
        Vector3 a=FlightPoint(id,slot,Mathf.Clamp01(u-spread));
        Vector3 z=FlightPoint(id,slot,Mathf.Clamp01(u));
        if(spark)a=launchAt[slot];
        if(hanging)a=z-Vector3.up*(.69f+.26f*Mathf.Sin(time*9f));
        Vector3 path=z-a;
        float length=path.magnitude;
        if(length<.021f){
            if(trail.gameObject.activeSelf)trail.gameObject.SetActive(false);
            return;
        }
        Vector3 dir=path/length;
        Quaternion rot=Quaternion.LookRotation(dir,Mathf.Abs(dir.y)>.97f ? Vector3.right:Vector3.up);
        float spin=time*(spark?1670f:id==3?184f:id==1?581f:-342f);
        float width=high ? 1.19f:.68f;
        if(slot>1)width*=.59f;
        if(hanging)width*=1.28f;
        else width*=1f-Mathf.Clamp01((u-1f)/spread);
        if(!trail.gameObject.activeSelf)trail.gameObject.SetActive(true);
        trail.transform.SetPositionAndRotation(a,rot*Quaternion.AngleAxis(spin,Vector3.forward));
        trail.transform.localScale=new Vector3(width,width,length);
    }
    private void DrawBolt(int slot,float age)
    {
        int code=volley[slot];
        int id=code==20?1:1+(code-8)/2;
        bool skill=code%2==1;
        int idx=6*slot+id-1;
        Transform shot=shots[idx],burst=bursts[idx];
        Vector3 delta=trajectory[slot];
        float len=Mathf.Max(delta.magnitude,.01f);
        Vector3 dir=delta/len;
        if(dir.sqrMagnitude<.1f)dir=Vector3.forward;
        Quaternion rot=Quaternion.LookRotation(dir,Mathf.Abs(dir.y)>.97f?Vector3.right:Vector3.up);
        float size=skill ? 1.32f+.092f*Mathf.Sin(age*22f):1;
        if(q.lightFX || slot>1)size*=.77f;
        float duration=Flight(id,len,skill);
        float k=Mathf.Clamp01(age/duration);
        if(departure[slot].sqrMagnitude>.5f && k<1f){
            Vector3 tangent=Vector3.Lerp(departure[slot],dir,Mathf.Clamp01(k*3f));
            if(tangent.sqrMagnitude>.0001f)
                rot=Quaternion.LookRotation(tangent,Mathf.Abs(tangent.normalized.y)>.97f?Vector3.right:Vector3.up);
        }
        Vector3 to=launchAt[slot]+delta;
        bool hanging=id==1 && skill && age<1.23f && k>=1f;
        Wake(id,slot,age/duration,age,skill,hanging);
        if(k<1 || hanging || (id==5 && age<.151f))
        {
            Vector3 p=FlightPoint(id,slot,k);
            if(id==1){
                if(hanging)p.y+=.088f*Mathf.Sin((age-duration)*9.6f);
                rot=rot*Quaternion.Euler(62f+12f*Mathf.Sin(age*13f),0,age*974f);
            }
            if(id==2)rot*=Quaternion.AngleAxis(age*610f,Vector3.forward);
            if(id==3)rot*=Quaternion.AngleAxis(k*53f,Vector3.forward);
            if(id==4)rot*=Quaternion.AngleAxis(age*470f,Vector3.forward);
            if(id==5)
            {
                p=launchAt[slot];
                rot*=Quaternion.AngleAxis(age*2210f,Vector3.forward);
                size*=1f-.66f*Mathf.Clamp01((age-.071f)/.08f);
                shot.localScale=new Vector3(size,size,len*Mathf.Clamp01(k*2f+.16f));
            }
            else shot.localScale=Vector3.one*size;
            shot.SetPositionAndRotation(p,rot);
        }
        else if(shot.gameObject.activeSelf)shot.gameObject.SetActive(false);
        if(k<1 || hanging)return;
        if(code==20){
            if(slot<2 && weapon==1 && drawn && returnAt<=0)Pulse(true,.14f);
            ClearBolt(slot);return;
        }
        // Whiffs dissipate without the target seal. Heavy ground smashes
        // always displace dust but have no fragments or impact percussion.
        if(!solid[slot] && id!=3){
            if(age>=duration*1.55f && (id!=5 || age>=.151f))ClearBolt(slot);
            return;
        }
        float time=(age-(id==1&&skill?1.23f:duration))/(skill ? .48f:.23f);
        if(time>=1){ClearBolt(slot);return;}
        if(!burst.gameObject.activeSelf)burst.gameObject.SetActive(true);
        bool ground=id==3 || (id==2 && skill);
        if(ground)
        {
            rot=Quaternion.Euler(90f,0,0);
            if(id==2)to.y-=.66f;
        }
        float radius=ground?(skill?2.68f:1.32f):(skill ? .89f:.46f);
        if(!solid[slot])radius*=.60f;
        if(q.lightFX)radius*=.61f;
        if(slot>1)radius*=.7f;
        float r=Mathf.Max(.01f,Mathf.Sin(Mathf.Pow(Mathf.Clamp01(time),.6f)*Mathf.PI));
        float lift=ground ? Mathf.Clamp01(time*3.9f)*(1f-time*time):r;
        float twist=id==3 ? 0f : id==2 ? 17f:id==1 ? -112f:62f;
        burst.SetPositionAndRotation(to,rot*Quaternion.AngleAxis(time*twist,Vector3.forward));
        burst.localScale=new Vector3(radius*r,radius*r,radius*lift*(skill?1f:.48f));
    }
    private void TickBolts(float now)
    {
        if(returnAt>0 && now>=returnAt)WindBack();
        for(int i=0;i<4;i++)
        {
            if(volley[i]>=0)DrawBolt(i,now-fired[i]);
            if(flower[i]>=0)ContactFrame(i,now);
        }
        inField=false;
        if(fieldEnd>now)
        {
            inField=(me.GetPosition()-fieldCenter).sqrMagnitude<=10.24f;
            wardRing.rotation=Quaternion.Euler(90f,(fieldEnd-now)*23f,0);
            wardRing.localScale=Vector3.one*Mathf.Min(3.2f,(fieldEnd-now)*10f);
            float age=now-fieldAt,spent=now-wardAt;
            bool show=!q.lightFX && !fieldSpent;
            if(orbit.gameObject.activeSelf!=show)orbit.gameObject.SetActive(show);
            if(show){
                float extent=Mathf.Min(age*49f,Mathf.Min(16f,(fieldEnd-now)*32f));
                orbit.transform.SetPositionAndRotation(fieldCenter+Vector3.up*(.17f+Mathf.Sin(age*5f)*.058f),
                    Quaternion.Euler(0f,-age*39f,0f));
                orbit.transform.localScale=new Vector3(extent,1.35f,extent);
            }
            bool echo=!q.lightFX && (spent<.48f || age<.48f);
            if(ripple.gameObject.activeSelf!=echo)ripple.gameObject.SetActive(echo);
            if(echo)
            {
                float t=Mathf.Min(age,spent)/.48f;
                float radius=4.52f*Mathf.Sin(Mathf.PI*t);
                ripple.transform.SetPositionAndRotation(fieldCenter+Vector3.up*t*.41f,
                    Quaternion.Euler(90f,t*92f,0));
                ripple.transform.localScale=new Vector3(radius,radius,.98f);
            }
        }
        else if(wardRing.gameObject.activeSelf){
            wardRing.gameObject.SetActive(false);orbit.gameObject.SetActive(false);ripple.gameObject.SetActive(false);
        }
    }

    // The VR sample is measured relative to the player's root, so locomotion
    // and moving to another spawn cannot repeatedly hit a stationary target.
    private void TrackEdge()
    {
        var grip=Pose(true);
        var tip=TipAt(grip.position,WeaponRotation(grip))-me.GetPosition();
        float now=Time.time;
        if(!tipValid)
        {
            tipValid=true; prevTip=tip; arcStart=tip; arcTime=now;swingArmed=true;return;
        }
        float ds=(tip-prevTip).magnitude;
        float speed=ds/Mathf.Max(.006f,Time.deltaTime);
        if(ds>.64f || pressing || holdingKey || blocking || speed<.47f)
        {
            arcStart=tip;arcTime=now;
            if(speed<.47f && now-attackAt>.19f)swingArmed=true;
        }
        else if(!swingArmed)
        {
            if((tip-arcStart).magnitude>.30f && now-attackAt>.24f)
            {
                swingArmed=true;arcStart=tip;arcTime=now;
            }
        }
        else if(now-arcTime>.23f)
        {
            arcStart=prevTip;arcTime=now;
        }
        else if((tip-arcStart).sqrMagnitude>.085f && speed>1.32f && now>=nextAttack)
        {
            Attack(grip.position,CastAxis(WeaponRotation(grip)),false);
        }
        prevTip=tip;
    }

    private void Update()
    {
        if(!Utilities.IsValid(me))return;
        float now=Time.time;
        if(seenChapter!=q.chapter || wasPlaying!=q.playing)
        {
            CancelInput();
            lanceReady=false;wasPlaying=q.playing;seenChapter=q.chapter;
            if(!CanDraw(weapon))weapon=0;
            if(!vr)drawn=q.playing && !q.dead;
            if(weapon!=2 && weapon!=5)braced=false;
            model=-1;returnAt=0;catchAt=0;fieldEnd=0;inField=false;
            for(int s=0;s<4;s++){
                ClearBolt(s);
                impacts[s].gameObject.SetActive(false);flower[s]=-1;
                if(active[s]>=0){
                    int index=s*11+active[s];
                    arcs[index].gameObject.SetActive(false);bits[index].gameObject.SetActive(false);
                    active[s]=-1;
                }
            }
        }
        if(vr && q.dead){drawn=false;braced=false;passing=false;shieldGrip=false;looseUntil=0;}
        if(!vr || (!drawn && !shieldGrip && !selecting))mainLeft=leftHanded;
        Shortcuts(now);
        // Mouse and jump use Udon events only. Raw Unity inputs can be pressed
        // again when a VRChat menu closes while a physical button is held.
        if(!vr)
        {
            if(Input.GetKeyDown(KeyCode.J))MainPress(true);
            if(Input.GetKeyUp(KeyCode.J))MainPress(false);
            if(Input.GetKeyDown(KeyCode.L))Guard(true);
            if(Input.GetKeyUp(KeyCode.L))Guard(false);
            if(Input.GetKeyDown(KeyCode.Q))Evade();
            if(Input.GetKeyDown(KeyCode.H) && !q.menu.activeSelf && !selecting) Heal();
        }
        bool ready=!q.dead && hp>0 && !selecting && !q.menu.activeSelf;
        bool need=drawn && ready;
        if(visible!=need)
        {
            visible=need;
            aimPoint.gameObject.SetActive(false);
            model=-1;tipValid=false;
        }
        bool loose=vr && !drawn && ready && now<looseUntil;
        if(hand.gameObject.activeSelf!=(visible||loose))hand.gameObject.SetActive(visible||loose);
        if(loose)
        {
            hand.localScale=Vector3.one*Mathf.SmoothStep(0,1,(looseUntil-now)/.27f);
            if(bloom.gameObject.activeSelf)bloom.gameObject.SetActive(false);
            if(attune.gameObject.activeSelf)attune.gameObject.SetActive(false);
            for(int i=0;i<3;i++)buds[i].localScale=Vector3.zero;
        }
        if(ready && guardHeld && !blocking && now>=freeDefendAt && now>=brokenTo) Raise(now,false);
        bool haveShield=ready && (vr ? (shieldGrip || blocking) : (drawn && (weapon==0 || weapon==1)));
        if(buckler.gameObject.activeSelf!=haveShield)buckler.gameObject.SetActive(haveShield);
        TickFX(now);
        TickBolts(now);
        Recover(now,Time.deltaTime);
        if(haveShield)ShieldLights();
        if(!visible)return;
        bool master=weapon==0?q.bladeReady:q.Mastered(weapon);
        if(model!=weapon || upgraded!=master) Mount(master);
        if(queued && now>=nextAttack)
        {
            queued=false;
            if(now<queueUntil && !pressing && !guardHeld){
                if(weapon==2 && q.chapter!=6 && queuedSkill && !vr)queueOrigin=Pose(true).position;
                Attack(queueOrigin,queueDir,queuedSkill);
            }
        }
        if(pressing && now-pressTime>=5f)pressing=false;
        windup=pressing && (weapon!=0 || hadBud)?Mathf.Clamp01((now-pressTime)/ChargeTime()):0f;
        bool shortfall=focus<costs[weapon] && !q.training;
        if(windup>=1f && (!charged || (lowFocus && !shortfall)))
        {
            charged=true;lowFocus=shortfall;
            Sound(shortfall?34:27+weapon);Pulse(true,shortfall?.08f:.19f);
        }
        guardUp=Mathf.MoveTowards(guardUp,blocking?1f:0f,Time.deltaTime*10f);
        if(vr && !triggerOnly && (weapon==0||weapon==3||weapon==5) && now>=quietUntil) TrackEdge();
        else tipValid=false;
        Instruments(now);
    }
    private void Mount(bool master)
    {
        if(outfit>=0)styles[outfit].SetActive(false);
        if(markIndex>=0)crests[markIndex].SetActive(false);
        int style=q.v.Style(weapon),emblem=q.v.Crest(weapon);
        outfit=master && style>0 ? weapon*3+style-1 : -1;
        markIndex=master && emblem>=0 ? weapon*5+emblem : -1;
        if(outfit>=0)styles[outfit].SetActive(true);
        if(markIndex>=0)crests[markIndex].SetActive(true);
        upgraded=master;hadBud=weapon==0 && upgraded;
        model=weapon;tipValid=false;
        for(int i=0;i<7;i++)
        {
            bool activeModel=i==weapon && outfit<0 && ((i!=0&&i!=2&&i!=4)||master);
            kit[i].SetActive(activeModel);
        }
        shortSword.SetActive(weapon==0&&!master);
        starterBow.SetActive(weapon==4&&!master);
        starterStaff.SetActive(weapon==2&&!master);
        for(int i=0;i<2;i++)bowLine[i].gameObject.SetActive(weapon==4);
        focusBar.gameObject.SetActive(weapon==0);
        cue.gameObject.SetActive(weapon==0);
        for(int i=0;i<3;i++)buds[i].gameObject.SetActive(weapon==0);
        attune.gameObject.SetActive(weapon!=0);
    }
    private void WindupShape(float now)
    {
        bool denied=windup>0 && charged && lowFocus;
        bool show=windup>.015f && (!q.lightFX || denied || weapon==4);
        if(bloom.gameObject.activeSelf!=show)bloom.gameObject.SetActive(show);
        if(!show)return;
        int id=denied?7:weapon;
        if(formShown!=id){
            formShown=id;bloom.sharedMesh=forms[id];
        }
        var t=bloom.transform;
        float elapsed=now-pressTime;
        float beat=charged?Kick(elapsed-(weapon==2 && flowing && q.chapter!=6?.34f:charges[weapon]),.29f):0;
        float s=Mathf.SmoothStep(0f,1f,windup)*(1f+.23f*beat);
        if(charged)s+=.046f*Mathf.Sin(elapsed*11.3f);
        float y=weapon==0?.536f:weapon==1?.18f:weapon==2?.719f:weapon==3?.674f:weapon==5?1.072f:weapon==6?-.24f:.067f;
        if(id==7)
        {
            t.localPosition=new Vector3(0,weapon==6?-.225f:.174f,-.143f);
            t.localRotation=Quaternion.identity;
            t.localScale=Vector3.one*(.58f+.09f*Mathf.Sin(18f*elapsed));
            return;
        }
        if(id==4)
        {
            t.localPosition=new Vector3(-.052f,.04f,-.207f-.196f*windup);
            t.localRotation=Quaternion.AngleAxis(elapsed*145f,Vector3.forward);
            t.localScale=new Vector3(s,s,Mathf.Clamp01(windup*2f));
            return;
        }
        t.localPosition=vr && (id==2 || id==6)?tips[TipIndex()]:Vector3.up*y;
        if(id==1 || id==2){
            t.localRotation=Quaternion.Euler(0,0,(id==1?1:-1)*(elapsed*174f+windup*141f));
            if(vr && id==2)t.localRotation=Quaternion.Euler(-90,0,0)*t.localRotation;
        }
        else if(id==5 || id==6)
            t.localRotation=Quaternion.Euler(0,elapsed*(id==5?818f:117f),0);
        else t.localRotation=Quaternion.identity;
        if(id==3)t.localScale=new Vector3(.94f+.06f*s,s,s);
        else if(id==5 || id==0)t.localScale=new Vector3(s,Mathf.Min(1f,s),s);
        else t.localScale=Vector3.one*s;
    }
    private int shown=-1;
    private void ShieldLights()
    {
        int links=Mathf.CeilToInt(shield*.03f);
        int stage=links+steps*4;
        if(shown!=stage)
        {
            shown=stage;
            for(int j=0;j<5;j++)gauges[j].SetActive(j<3?j<links:j-3<steps);
        }
    }
    private void Instruments(float now)
    {
        WindupShape(now);
        float opening=Mathf.Clamp01((riposteTo-now)/.85f);
        if(weapon==0)
        {
            focusBar.localScale=new Vector3(1f,Mathf.Max(.0001f,focus*.01f),1f);
            cue.localScale=new Vector3(opening,opening,1f);
            for(int j=0;j<3;j++)
            {
                float f=pressing && hadBud?Mathf.Clamp01((now-pressTime-.10f-j*.117f)*8f):0f;
                buds[j].localScale=Vector3.one*f;
            }
        }
        else
        {
            float k=windup;
            attune.localPosition=Vector3.up*(weapon==2 ? .714f:weapon==3 ? .671f:weapon==6?-.236f:.178f);
            if(vr && (weapon==2 || weapon==5 || weapon==6))attune.localPosition=tips[TipIndex()];
            attune.localScale=Vector3.one*Mathf.Max(k*(1.25f+.12f*Mathf.Sin(now*16f)),Mathf.Max(opening,guardUp*.64f));
            attune.localRotation=Quaternion.Euler(0,0,now*99f);
            if(vr && (weapon==2 || weapon==5))attune.localRotation=Quaternion.Euler(-90,0,0)*attune.localRotation;
            if(weapon==1){
                bool caught=returnAt<=0 && now>=catchAt;
                if(outfit<0 && kit[1].activeSelf!=caught)kit[1].SetActive(caught);
                if(outfit>=0 && styles[outfit].activeSelf!=caught)styles[outfit].SetActive(caught);
                if(markIndex>=0 && crests[markIndex].activeSelf!=caught)crests[markIndex].SetActive(caught);
            }
            if(weapon==4)
            {
                // Anchor both halves to the nock. Draw distance is capped to
                // avoid pulling geometry through the local player's head.
                float snap=Kick(now-attackAt,.114f);
                Vector3 nock=new Vector3(-.052f,.04f,-.207f-.196f*k+.043f*snap);
                for(int i=0;i<2;i++)
                {
                    Vector3 start=new Vector3(-.052f,i==0 ? .615f:-.615f,-.207f);
                    bowLine[i].localPosition=start;
                    bowLine[i].localRotation=Quaternion.LookRotation(nock-start,Vector3.right);
                    bowLine[i].localScale=new Vector3(1,1,Vector3.Distance(nock,start));
                }
            }
        }
    }

    // Activation, draw string and windup are visible to the player, but the
    // camera and avatar are never rotated by combat or weapon switching.
    public override void PostLateUpdate()
    {
        if(!Utilities.IsValid(me))return;
        if(vr && buckler.gameObject.activeSelf){
            var off=Pose(false);
            buckler.SetPositionAndRotation(off.position,off.rotation);
        }
        if(!visible || !drawn)return;
        float now=Time.time;
        int w=weapon;
        float fade=.12f+.88f*Mathf.SmoothStep(0,1,(now-summonTime)/.19f);
        bool ranged=w==1||w==2||w==4||w==6;
        bool dot=vr && (pressing || q.playing || ranged);
        if(aimPoint.gameObject.activeSelf!=dot)aimPoint.gameObject.SetActive(dot);
        if(vr)
        {
            var a=Pose(true);
            Quaternion turn=WeaponRotation(a);
            hand.localScale=Vector3.one;
            hand.SetPositionAndRotation(a.position,turn);
            if(dot)
            {
                Vector3 aim=CastAxis(turn);
                Vector3 tip=TipAt(a.position,turn);
                Vector3 ray=SightOrigin(a.position,tip,aim);
                float dist=3.3f+Vector3.Dot(tip-ray,aim);
                RaycastHit wall;
                if(Physics.Raycast(ray,aim,out wall,dist,1,QueryTriggerInteraction.Ignore))
                    dist=Mathf.Max(.05f,wall.distance-.03f);
                if(q.lesson>0 && aim.z>.15f){
                    float plane=(q.lessonPost.position.z-.396f-ray.z)/aim.z;
                    if(plane>.05f && plane<dist)dist=plane;
                }
                aimPoint.position=ray+aim*dist;
                aimPoint.rotation=Quaternion.LookRotation(aim,Mathf.Abs(aim.y)>.96f?Vector3.right:Vector3.up);
                aimPoint.localScale=Vector3.one*(dist*(windup>=1f ? .18f:.11f));
            }
            return;
        }
        var h=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        float elapsed=now-attackAt;
        float display=HeldFrame(w,move==5,connected,elapsed);
        float duration=w==3?(move==5?.84f:.69f):(move==5?.568f:.415f);
        float k=Mathf.Clamp01(display/duration);
        float swing=Mathf.Sin(k*Mathf.PI);
        float prep=windup;
        float hitKick=Kick(now-knockAt,w==3?.29f:.176f)*knock;
        float shieldKick=Kick(now-blockAt,.224f);
        float counter=Kick(now-deflectAt,.297f);
        float release=Kick(elapsed,.24f);
        float side=leftHanded?-1f:1f;
        float scale=Mathf.Clamp((h.position.y-me.GetPosition().y)/1.62f,.5f,1.2f);
        float g=guardUp;
        float dx=.216f,dy=-.228f,dz=.354f,pitch=44f,yaw=-7f,roll=-17f;
        if(w==0||w==3)
        {
            float slash=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(k*(w==3?2.54f:2.94f)));
            float sign=move==1||move==3?-1f:1f;
            float travel=sign*(1f-2f*slash)*swing;
            if(w==0&&!hadBud)prep=0;
            dx+=travel*.275f+prep*.061f;
            dy+=swing*(move==1 ? .042f:.115f)-g*.013f;
            dz+=swing*.144f-prep*.026f;
            pitch+=swing*(move==1?32f:54f)-20f*prep-g*9f;
            yaw+=travel*57f+prep*8f;
            roll-=travel*46f+prep*12f;
            if(w==3){dz+=.12f;dx-=g*.14f;roll+=g*69f;dy-=.067f*slash*swing;pitch+=14f*swing;}
        }
        if(w==1)
        {
            dx=.32f-.09f*prep;dy=-.26f;dz=.57f;
            pitch=39f+63f*swing;yaw=-25f;roll=-14f+61f*prep;
        }
        if(w==2)
        {
            dx=.235f-.065f*swing;dy=-.27f;dz=.418f;
            pitch=38f-13f*prep+29f*swing;yaw=-4f;roll=-14f+g*54f;
        }
        if(w==4)
        {
            dx=.16f-.093f*prep;dy=-.104f+.037f*prep;dz=.63f+.11f*swing;
            yaw=-12f+9f*prep;roll=-15f+g*59f;pitch=3f;
        }
        if(w==5)
        {
            dx=.22f-.079f*swing;dy=-.25f;dz=.36f+.24f*swing;
            pitch=65f+13f*swing-12f*prep;yaw=-5f;roll=-18f+g*71f;
        }
        if(w==6)
        {
            dx=.266f-.11f*prep;dy=.005f+.13f*prep;dz=.51f+.084f*swing;
            yaw=7f;roll=-5f+g*18f;pitch=-12f;
        }
        if(ranged){
            pitch-=release*(w==2?8f:4f);
            dz-=release*(w==4?.047f:.025f);
            roll+=release*(w==1?15f:4f);
        }
        else
        {
            dz-=hitKick*(w==3?.056f:.035f);
            pitch-=hitKick*(w==3?8f:4f);
            roll-=hitKick*4f;
        }
        if(w>=2){
            dz-=.047f*shieldKick;
            roll+=13f*counter;
        }
        Vector3 pos=h.position+h.rotation*new Vector3(dx*side,dy,dz)*scale;
        hand.localScale=Vector3.one*(scale*carry[w]*fade);
        hand.SetPositionAndRotation(pos,h.rotation*Quaternion.Euler(pitch,side*yaw,side*roll));
        if(w==0||w==1)
        {
            float shift=.045f*shieldKick+.011f*counter;
            var shieldPos=new Vector3((-.378f+.112f*g)*side,-.322f+.113f*g,.422f+.105f*g-shift);
            buckler.localScale=Vector3.one*scale*(.94f-.15f*g)*fade;
            buckler.SetPositionAndRotation(h.position+h.rotation*shieldPos*scale,
                h.rotation*Quaternion.Euler(-23f+g*13f,(37f-29f*g)*side,side*(-12f+14f*g)));
        }
    }

    public void Remote(int action,Vector3 point,Vector3 dir)
    {
        RemoteAimed(action,point,dir,Vector3.zero);
    }
    public void RemoteAimed(int action,Vector3 point,Vector3 dir,Vector3 axis)
    {
        if(action==45 || action==46){if(q.playing)Field(point,action==46 && q.chapter!=6);return;}
        if(action>=8 && action<=33){
            bool hit=action>=21;
            int code=hit?action-13:action;
            Bolt(code,point,dir,true,hit,axis);
            if(hit && code!=20)
            {
                int id=1+(code-8)/2;
                bool high=code%2==1;
                Contact(id,point+dir,dir,Flight(id,dir.magnitude,high),high,true);
            }
            return;
        }
        if(action>=34 && action<=39){
            int strike=action-34;
            Contact(0,point+dir,dir,Flight(0,0,strike==5),strike>=2,true);
            if(axis.sqrMagnitude>.5f)Launch(strike,point,axis,true);
            else if(dir.sqrMagnitude>.001f)Launch(strike,point,dir.normalized,true);
            return;
        }
        if(action<0 || action>7 || dir.sqrMagnitude<.0001f)return;
        if(action==6)Contact(7,point,dir,.042f,true,true);
        Launch(action,point,dir,true);
    }
    private void Launch(int action,Vector3 point,Vector3 dir,bool other)
    {
        int i=nearSlot;
        if(other){i=2+farSlot;farSlot=1-farSlot;}
        else nearSlot=1-nearSlot;
        int old=active[i];
        if(old>=0)
        {
            arcs[i*11+old].gameObject.SetActive(false);
            bits[i*11+old].gameObject.SetActive(false);
        }
        active[i]=action;
        birth[i]=Time.time;
        startPoint[i]=point;
        if(action==7 || action==9)alignment[i]=Quaternion.Euler(90f,0f,0f);
        else
        {
            Vector3 up=Vector3.up;
            if(Mathf.Abs(dir.y)>.96f) up=Vector3.right;
            alignment[i]=Quaternion.LookRotation(dir,up);
        }
        int idx=i*11+action;
        arcs[idx].gameObject.SetActive(true);
        bits[idx].gameObject.SetActive(!q.lightFX);
        Animate(i,0f);
    }
    private void TickFX(float now)
    {
        for(int i=0;i<4;i++)
        {
            int id=active[i];if(id<0)continue;
            float life=.27f;
            if(id==5)life=.50f;
            if(id==7 || id==9)life=.47f;
            if(id==8)life=.16f;
            float t=(now-birth[i])/life;
            if(t<1f)Animate(i,t);
            else
            {
                int idx=i*11+id;
                arcs[idx].gameObject.SetActive(false);
                bits[idx].gameObject.SetActive(false);
                active[i]=-1;
            }
        }
    }
    private void Animate(int slot,float t)
    {
        int id=active[slot],idx=slot*11+id;
        Vector3 at=startPoint[slot];
        Quaternion orientation=alignment[slot];
        float distance=0f;
        float v=1f-(1f-t)*(1f-t);
        float rotation=-8f+23f*v;
        float extent=(.38f+v*.74f)*(1f-Mathf.SmoothStep(0f,1f,t*t));
        float width=extent;
        if(id<6)
        {
            distance=id==5?Mathf.Min(t*1.65f,1f)*2.31f:.12f+.58f*v;
            rotation=id==5?8f-13f*v:rotation;
            width=.39f+v*.77f;
            extent=(1f-t*t)*width;
        }
        if(id==7 || id==9)
        {
            at+=Vector3.up*v*(id==9 ? .9f:.43f);
            rotation=140f*v;
        }
        if(id==8){extent*=.75f;width=extent;}
        if(slot>=2){extent*=.71f;width*=.71f;}
        if(q.lightFX){extent*=.78f;width*=.78f;}
        Vector3 p=at+orientation*Vector3.forward*distance;
        Transform a=arcs[idx];
        a.SetPositionAndRotation(p,orientation*Quaternion.AngleAxis(rotation,Vector3.forward));
        a.localScale=new Vector3(width,extent,extent);
        if(!q.lightFX)
        {
            Transform b=bits[idx];
            Vector3 lift=Vector3.up*(.58f*v-.93f*t*t);
            if(id==7||id==9)lift=Vector3.up*t*.47f;
            b.SetPositionAndRotation(p+lift,orientation*Quaternion.AngleAxis(v*73f,Vector3.forward));
            b.localScale=Vector3.one*((.07f+1.05f*v)*(1f-Mathf.Pow(t,5f))*(slot>=2 ? .68f:1f));
        }
    }
}
