using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

// One authoritative encounter for the party. The same five puppets serve
// both the roadside and the night ferry. Only changes of plan are networked.
// The owner may be standing in camp with all the expedition scenery hidden.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class NightWatch : UdonSharpBehaviour
{
    public Quest q;
    public NightView view;
    public LanternBook book;
    public Vector3[] homes, bounds;
    public int[] formations, requires, expires;
    public string[] encounters;
    public Transform[] gongs;
    public GameObject[] beacons;
    public string[] names={"衔火狐","风弦鸢","织潮伞","铜甲狮","镜刃蝶","催阵鼓","噬灯螭"};
    public Vector3 pier;
    // In the story each shore has four optional patrols and one challenge.
    // The tower has no entries. A chapter of zero during a journey is the
    // night ferry. It never borrows a main-story checkpoint or marks a lamp.
    [UdonSynced] public int epoch,shore,broken,cleared,station=-1,spawn,phase,stage,peak,seed;
    [UdonSynced] public int count,mode,champion=-1,omen,encore,score;
    [UdonSynced] public Vector3 focus;
    [UdonSynced] public double change,litAt;
    [UdonSynced] public int seals,sequence,sealPower,sealLimit,cracked;
    [UdonSynced] public int squad,wonSeal,secrets,registry;
    [UdonSynced] public double chargeAt;
    [UdonSynced] public Vector3[] hits=new Vector3[4];
    [UdonSynced] public int[] arts=new int[4];
    [UdonSynced] public int[] kind=new int[5],life=new int[5],limit=new int[5],poise=new int[5];
    [UdonSynced] public int[] plan=new int[5],step=new int[5],cycle=new int[5],mark=new int[5];
    [UdonSynced] public Vector3[] feet=new Vector3[5],goal=new Vector3[5],aim=new Vector3[5];
    [UdonSynced] public double[] start=new double[5];
    [UdonSynced] public float[] span=new float[5];
    [UdonSynced] private int[] party=new int[4],last=new int[4],moves=new int[4],pulse=new int[4],chosen=new int[4];
    [UdonSynced] private int[] deck=new int[4],effort=new int[4],parried=new int[4];
    [UdonSynced] private double[] linked=new double[4];
    [UdonSynced] private int[] paidTo=new int[4],credit=new int[4];
    [UdonSynced] public int receipt,prize=-1,grade,wonType;
    [UdonSynced] private double lockUntil,emptySince,readyAt;
    [UdonSynced] public int tide;
    [UdonSynced] public Vector3 hazard;
    [UdonSynced] public double storm;

    // Optional after the first circuit. One shared target, even in the
    // twenty-squad route. Only the first squad can carry it. The award travels
    // with its wave receipt, so neither reconnects nor retries can pay it twice.
    [UdonSynced] public int hunt,prey=-1;
    [UdonSynced] public double starUntil;
    // 1 hunt a carrier, 2/3 direct relay, 4 break all seals, 5 won, 6 missed.
    private void StartHunt()
    {
        hunt=0;prey=-1;starUntil=0;
        if(shore!=0 || stage<10 || stage<=peak || count<1)return;
        int part=(stage-1)%3;
        if(part==2){hunt=4;return;}
        hunt=part+1;
        prey=(seed/19+stage*7)%count;
        starUntil=DawnClock.After(now,hunt==1?9.0:10.0);
    }
    private void EndHunt(bool captured)
    {
        if(hunt<1 || hunt>4)return;
        hunt=captured?5:6;prey=-1;starUntil=0;
        if(captured)score+=80;
        changed=true;
    }
    public int SecondsLeft()
    {
        if(starUntil==0)return 0;
        return Mathf.Max(0,Mathf.CeilToInt((float)DawnClock.Delta(starUntil,Networking.GetServerTimeInSeconds())));
    }
    private void TraceStar(int mask)
    {
        if(prey<0 || hunt<1 || hunt>3)return;
        if(!DawnClock.Active(now,starUntil)){EndHunt(false);return;}
        if(hunt==1){if(life[prey]<=0)EndHunt(true);return;}
        if((mask&(1<<prey))==0)
        {
            if(life[prey]<=0)EndHunt(false);
            return;
        }
        if(hunt==3){EndHunt(true);return;}
        // Re-target once per swing, after all its cleaves have resolved.
        // Overkill on a whole squad must not forge a second direct strike.
        for(int offset=1;offset<count;offset++)
        {
            int other=(prey+offset)%count;
            if(life[other]<=0)continue;
            hunt=3;prey=other;starUntil=DawnClock.After(now,5.0);changed=true;return;
        }
        EndHunt(false);
    }

    // Commands. 1 arrival, 2 tracking, 3 stagger, 4 rest.
    // Orange shapes can be parried. Red shapes require movement.
    private const int Rise=1, Walk=2, Dazed=3, Wait=4, Leap=5, Arrow=6,
        Blast=7, Smash=8, Scissor=9, Ring=10, Sweep=11, Mend=12, Breath=13,
        Trident=14, DoubleTide=15, Undertow=16, ThreeBreaths=17, Starfall=18;
    private const int Sailing=1, Duel=2, Pause=3, Dock=4, Relief=5;
    private int[] baseLife={42,39,54,80,49,64,128};
    private int[] guards={28,23,36,53,26,40,76};
    private int[] hurts={10,9,11,15,12,11,17};
    private int[] patterns={211,132,414,352,221,345,515,312,424,322,166,551,443,242,361,543};
    private double now;
    private float nextThink,nextShare;
    private int request;
    private bool changed;
    private VRCPlayerApi me;
    private int[] seenCast=new int[5];
    private int seenStorm;
    private bool close;
    private float quietAt,lingerUntil;
    private int beacon=-1;
    private Vector3 chosenFeet;
    private string[] modifiers={"静浪","疾风","铁衣","焰潮","回春","暗雷"};
    public bool Current()
    {
        return q.journey && q.chapter!=6 && !q.fight && epoch==q.run && broken==q.wipe && shore==q.chapter &&
            (q.chapter==0 || (q.chapter==1 ? (q.state&4096)==0 : (q.state&32)==0));
    }
    public bool Fighting(){return Current() && phase==Duel && count>0;}
    public bool Ready(int seat){return seat>=0 && seat<4 && chosen[seat]!=0;}
    public int Seats(){return Fighting() && (q.atNight || close)?count:0;}
    public int Seat(int pid)
    {
        if(pid<=0)return -1;
        for(int j=0;j<4;j++)if(q.ids[j]==pid)return j;
        return -1;
    }
    public int Guard(int i){return guards[kind[i]]*(champion==i?2:1);}
    public bool Alive(int i){return i>=0 && i<count && life[i]>0;}
    public float Height(int i)
    {
        int k=kind[i];
        return (k==0?.8f:k==1?1.52f:k==2?1.27f:k==3?.98f:k==4?1.42f:k==5?1.05f:1.48f)*(i==champion?1.22f:1f);
    }
    public Vector3 Center(int i){return view.roots[i].position+Vector3.up*Height(i);}
    public int Rank(int seat,int id){return seat<0||seat>3||id<0||id>9?0:(deck[seat]>>(3*id))&7;}
    public int Chain(int seat)
    {
        return seat>=0 && seat<4 && DawnClock.Active(Networking.GetServerTimeInSeconds(),linked[seat])?moves[seat]:0;
    }
    public string TideName(){return q.L(modifiers[omen]);}
    public int District(){return stage<1?0:((stage-1)/3)%3;}
    public string Harbor(){return District()==0?q.L("绯叶渡"):District()==1?q.L("鲸落湾"):q.L("千灯台");}
    public int Choice(int round,int option)
    {
        int k=(seed+round*17+round/3*13+round/9*7)%9;
        return (k+option*((round/3+seed)%2==0?2:4))%9;
    }
    public string Name(int i)
    {
        if(i!=champion)return q.L(names[kind[i]]);
        return (shore==0?q.L("魁首 · "): q.L("悬赏 · "))+q.L(names[kind[i]]);
    }
    private bool Open()
    {
        if(!q.journey||q.fight||q.chapter==6)return false;
        if(q.chapter==1)return (q.state&4096)==0;
        return q.chapter==0 || (q.state&32)==0;
    }
    private void SetParty(int j,int pid)
    {
        party[j]=pid;
        last[j]=0;moves[j]=0;linked[j]=0;pulse[j]=0;
        deck[j]=0;chosen[j]=0;effort[j]=0;parried[j]=-1;
        paidTo[j]=0;credit[j]=0;
        changed=true;
    }
    private void Drift(int state,float seconds)
    {
        phase=state;change=DawnClock.After(now,seconds);changed=true;
    }
    private void Begin()
    {
        epoch=q.run;shore=q.chapter;broken=q.wipe;mode=Mathf.Clamp(q.difficulty,0,4);
        cleared=0;prize=-1;grade=0;station=-1;stage=0;peak=0;score=0;tide=0;storm=0;
        champion=-1;count=0;omen=0;encore=0;emptySince=0;readyAt=0;
        squad=0;wonSeal=-1;secrets=0;registry=0;chargeAt=0;
        hunt=0;prey=-1;starUntil=0;
        seed=Random.Range(0,30000);
        seals=0;sequence=0;sealPower=0;sealLimit=0;cracked=0;
        for(int j=0;j<4;j++)SetParty(j,q.ids[j]);
        if(shore==0){stage=1;focus=pier;Drift(Sailing,5);}
        else Drift(0,.1f);
    }
    private void Rewind()
    {
        broken=q.wipe;hunt=0;prey=-1;starUntil=0;
        squad=0;wonSeal=-1;secrets=0;registry=0;chargeAt=0;
        for(int j=0;j<4;j++){linked[j]=0;moves[j]=0;effort[j]=0;}
        count=0;station=-1;storm=0;tide=0;
        seals=0;sequence=0;sealPower=0;sealLimit=0;
        if(shore>0){Drift(0,4);return;}
        // Keep previously banked blessings, but replay the current crossing
        // from its first wave. Peak prevents farming its first two payouts.
        stage=1+((Mathf.Max(stage,1)-1)/3)*3;
        encore++;score=0;
        Drift(Sailing,5);
    }
    private bool Road(int key)
    {
        if(key<0 || key>=homes.Length || formations[key]==0)return false;
        int bits=q.state;
        if((bits&requires[key])!=requires[key] || (bits&expires[key])!=0)return false;
        return (cleared&(1<<(key%5)))==0;
    }
    private bool Within(Vector3 pos,int key,float extra)
    {
        Vector3 d=pos-homes[key],r=bounds[key];
        return Mathf.Abs(d.y)<1.45f && Mathf.Abs(d.x)<r.x+extra && Mathf.Abs(d.z)<r.z+extra;
    }
    private bool IsNear(int key,float extra)
    {
        for(int j=0;j<4;j++)
        {
            if(q.ids[j]<=0 || (q.down&(1<<j))!=0)continue;
            VRCPlayerApi p=VRCPlayerApi.GetPlayerById(q.ids[j]);
            if(Utilities.IsValid(p)&&Within(p.GetPosition(),key,extra))return true;
        }
        return false;
    }
    private void Highway()
    {
        if(phase==Duel)
        {
            if(!Road(station)){count=0;station=-1;Drift(0,.5f);return;}
            if(IsNear(station,5.7f))emptySince=0;
            else if(emptySince==0)emptySince=DawnClock.After(now,2.1);
            else if(!DawnClock.Active(now,emptySince)){count=0;station=-1;Drift(0,.35f);}
            return;
        }
        if(DawnClock.Active(now,change))return;
        int at=(shore-1)*5;
        for(int j=0;j<4;j++)
        {
            int key=at+j;
            if(Road(key) && IsNear(key,bounds[key].y)){Spawn(key);return;}
        }
    }
    // A world-space trigger behind a mask (notably the shortcut by the
    // forge) must not eat an attack. An empty hand still targets the device.
    public bool Aiming(Vector3 from,Vector3 dir)
    {
        if(!q.playing || q.training || q.atNight || q.dead || !q.blade.drawn || Seats()==0)return false;
        int w=q.blade.weapon;
        float reach=w==0||w==3||w==6?6:w==5?10:w==4?24:20;
        for(int i=0;i<count;i++)
        {
            if(!Alive(i))continue;
            Vector3 d=Center(i)-from;
            float depth=Vector3.Dot(dir,d);
            if(depth<0f||depth>reach)continue;
            float r=(i==champion?1.12f:.86f)+Mathf.Min(.28f,depth*.024f);
            if((d-dir*depth).sqrMagnitude>r*r)continue;
            if(d.sqrMagnitude<.16f || !Physics.Raycast(from,d.normalized,d.magnitude-.32f,1,QueryTriggerInteraction.Ignore))return true;
        }
        return false;
    }
    // Nine waves in the optional procession. There are exactly twenty
    // five-mask companies in a circuit, with at most one company visible.
    private int[] bands={2,2,1,3,3,1,3,4,1};
    private int[] prior={0,10,20,25,40,55,60,75,95};
    public bool Hundred(){return shore==0 && q.chapter==0 && q.journey && q.procession;}
    public int Squads(){return Hundred()&&stage>0?bands[(stage-1)%9]:1;}
    public int Progress()
    {
        if(!Hundred()||stage<1)return 0;
        int group=(stage-1)%9;
        int done=(stage-1)/9*100+prior[group]+squad*5;
        if(phase==Duel)done+=count-Remaining();
        else if(phase!=Sailing)done+=5;
        return done;
    }
    public string RuneName(int id)
    {
        return id==0?q.L("金日"):id==1?q.L("银月"):q.L("紫星");
    }
    public int Rune(int n){return (n+seed+stage+squad)%3;}
    public int Answer(){return (seed/11+stage*2+squad*2+stage/9)%3;}
    public int Riddle()
    {
        if(!Hundred() || stage<1 || stage%3==0 || phase!=Duel || wonSeal==spawn)return 0;
        return District()+1;
    }
    // Collectible positions are derived from the same seed as the spawn,
    // allowing late arrivals to see the same signs without moving colliders.
    public float Bearing()
    {
        if(squad==0)return 0;
        return (seed%80+stage*61+squad*137)%360;
    }
    public Vector3 Beacon(int n)
    {
        int c=District();
        float deg=c==1?Bearing()+(squad%2==1?-58:58):Bearing()+156+(c==2?32*(n-1):0);
        float distance=c==1?3.96f:6.04f;
        return focus+Quaternion.Euler(0,deg,0)*new Vector3(0,c==1?.056f:1.44f,distance);
    }
    public bool Ritual(Vector3 from,Vector3 dir,int weapon,bool heavy)
    {
        int act=Riddle();
        if((act!=1&&act!=3) || !Current() || !q.atNight || q.dead || !Utilities.IsValid(me))return false;
        float reach=weapon==0?(heavy?5.4f:3.38f):weapon==3?(heavy?4.8f:3.7f):weapon==5?(heavy?10:5):
            weapon==6?6:weapon==4?24:weapon==2&&heavy?20:16;
        int n=AimedBeacon(from,dir,reach,act);
        if(n<0)return false;
        q.impact=Beacon(n);
        if(act==3 && Rune(n)!=Answer())
        {
            q.Toast(q.L("此刻要击中   ·   ")+RuneName(Answer())+q.L("   /   看符号再出手"));
            return true;
        }
        if(Networking.IsOwner(gameObject))Command(me,epoch,spawn,n+4);
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Decide),epoch,spawn,n+4);
        return true;
    }
    private int AimedBeacon(Vector3 from,Vector3 dir,float reach,int act)
    {
        int n=-1;
        float nearest=reach;
        float best=-1;
        for(int i=0;i<(act==1?1:3);i++)
        {
            Vector3 rp=Beacon(i)-from;
            float range=rp.magnitude;
            if(range>=reach || range<.02f)continue;
            float alignment=Vector3.Dot(dir,rp.normalized);
            if(alignment<.55f || Vector3.Cross(dir,rp).sqrMagnitude>.726f)continue;
            // The signs can overlap from the side of the deck. Prefer the
            // one under the reticle. Resolve angular ties by distance.
            if(alignment<best-.00001f || (Mathf.Abs(alignment-best)<=.00001f && range>=nearest))continue;
            if(Physics.Raycast(from,rp.normalized,Mathf.Max(.01f,range-.32f),1,QueryTriggerInteraction.Ignore))continue;
            n=i;nearest=range;best=alignment;
        }
        if(n<0)return -1;
        // An optional puzzle must not soak up every cast at a visible
        // target behind a wrong sign. Keep correct runes, the maple lamp
        // and closer enemies on their original priority rules.
        bool wrong=act==3 && Rune(n)!=Answer();
        for(int j=0;j<count;j++)
        {
            if(!Alive(j))continue;
            Vector3 d=Center(j)-from;
            float z=Vector3.Dot(d,dir);
            if(z<=0 || (d-dir*z).sqrMagnitude>=.37f)continue;
            if(z<nearest-.51f)return -1;
            if(!wrong || d.sqrMagnitude>reach*reach)continue;
            // Let Quest.Fire make the normal arc, wall and damage checks.
            float length=d.magnitude;
            if(length<=.35f || !Physics.Raycast(from,d.normalized,length-.35f,1,QueryTriggerInteraction.Ignore))return -1;
        }
        return n;
    }
    private void Occupy()
    {
        Vector3 toward=Beacon(0);
        bool stood=false;
        for(int i=0;i<4;i++)
        {
            if(q.ids[i]<=0 || (q.down&(1<<i))!=0)continue;
            var p=VRCPlayerApi.GetPlayerById(q.ids[i]);
            if(!Utilities.IsValid(p))continue;
            if((p.GetPosition()-toward).sqrMagnitude<3.61f){stood=true;break;}
        }
        if(stood && chargeAt==0){chargeAt=DawnClock.After(now,.92);changed=true;}
        if(!stood && chargeAt!=0){chargeAt=0;changed=true;}
        if(stood && !DawnClock.Active(now,chargeAt))Solve(2);
    }
    private void Solve(int type)
    {
        if(Riddle()!=type)return;
        wonSeal=spawn;chargeAt=0;secrets++;score+=35;
        // A spark weakens and stops the group, without awarding a free kill
        // or cancelling a companion's weapon quest.
        for(int k=0;k<count;k++)
        {
            if(!Alive(k))continue;
            if(type!=2)
            {
                int loss=limit[k]*(type==1?24:35)/100;
                life[k]=Mathf.Max(1,life[k]-loss);
            }
            poise[k]=0;
            Set(k,Dazed,Place(k,now),aim[k],type==2?1.35f:1.78f);
        }
        lockUntil=DawnClock.After(now,1.1);
        if(storm!=0)StormPlan();
        changed=true;
    }
    public bool Bell(Vector3 from,Vector3 dir)
    {
        int c=q.chapter;
        if(!q.inForest || c<1 || c>7 || c==6 || q.fight || !q.playing || !q.journey || q.dead || q.v.inside)return false;
        int key=c*5-1;
        if(!Current()||!Road(key))return false;
        Vector3 center=gongs[c-1].position;
        Vector3 d=center-from;
        float range=d.magnitude;
        if(range>8 || range<.05f || Vector3.Dot(dir,d.normalized)<.69f ||
            Vector3.Cross(dir,d).sqrMagnitude>.68f || Physics.Raycast(from,d.normalized,range-.14f,1,QueryTriggerInteraction.Ignore))return false;
        if(phase==Duel){if(station!=key)q.Toast(q.L("先结束路上的遭遇，或离开那片区域"));return false;}
        q.impact=center;
        if(Networking.IsOwner(gameObject))Command(me,epoch,spawn,0);
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Decide),epoch,spawn,0);
        return true;
    }
    public void Vote(int option)
    {
        if(!q.atNight || !Current() || option<0 || option>2 || phase!=Dock)return;
        if(Networking.IsOwner(gameObject))Command(me,epoch,spawn,option+1);
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Decide),epoch,spawn,option+1);
    }
    [NetworkCallable(maxEventsPerSecond: 6)]
    public void Decide(int record,int stamp,int vote)
    {
        if(Networking.IsOwner(gameObject))Command(NetworkCalling.CallingPlayer,record,stamp,vote);
    }
    private void Command(VRCPlayerApi player,int record,int stamp,int vote)
    {
        if(!Utilities.IsValid(player)||!Current() || record!=epoch || stamp!=spawn || q.fight)return;
        int j=Seat(player.playerId);
        if(j<0 || (q.down&(1<<j))!=0)return;
        now=Networking.GetServerTimeInSeconds();
        if(shore!=0 && vote==0 && phase==0)
        {
            int key=shore*5-1;
            if(Road(key) && Vector3.Distance(player.GetPosition(),gongs[shore-1].position)<11f)Spawn(key);
        }
        else if(shore==0 && phase==Duel && vote>=4 && vote<=6)
        {
            int act=Riddle();
            int n=vote-4;
            if((act==1 && n==0 || act==3 && Rune(n)==Answer()) &&
               (player.GetPosition()-Beacon(n)).sqrMagnitude<=27*27)Solve(act);
        }
        else if(shore==0 && phase==Dock && !Ready(j) && vote>0 && vote<=3)
        {
            Pick(j,vote-1);
            if(readyAt==0)readyAt=DawnClock.After(now,22);
        }
    }
    private void Pick(int j,int n)
    {
        int id=Choice(stage,n);
        if(Rank(j,id)<5)deck[j]+=1<<(3*id);
        chosen[j]=id+1;changed=true;
    }
    private void Cross()
    {
        if(phase==Dock)
        {
            bool waiting=false;
            for(int j=0;j<4;j++)if(q.ids[j]>0 && !Ready(j))waiting=true;
            if(waiting && (readyAt==0 || DawnClock.Active(now,readyAt)))return;
            for(int j=0;j<4;j++)if(q.ids[j]>0&&!Ready(j))Pick(j,0);
            if(DawnClock.Active(now,change))return;
            stage++;squad=0;Drift(Sailing,4.3f);
        }
        else if(phase==Relief)
        {
            if(DawnClock.Active(now,change))return;
            squad++;Spawn(-1);
        }
        else if(phase==Sailing || phase==Pause)
        {
            if(DawnClock.Active(now,change))return;
            if(phase==Pause){stage++;squad=0;}
            Spawn(-1);
        }
    }
    private int Company(int wave)
    {
        int part=(wave-1)%3;
        int slot=(seed+wave*5+wave/3*2+squad*7)%patterns.Length;
        int pattern=patterns[slot];
        if(wave==1&&squad==0)pattern=121;
        if(wave==2&&squad==0)pattern=132;
        if(part==2)pattern=wave%9==0?715:wave%9==3?412:653;
        if(Hundred())
        {
            pattern=pattern*10+1+(seed+wave*3+squad*2)%5;
            return pattern*10+1+(seed/3+wave+squad*5)%6;
        }
        if(wave>3 || q.Count()>=3)pattern=pattern*10+1+((seed+wave*2)%5);
        if(wave>7 || (q.Count()>=2 && wave>3) || mode>=3)pattern=pattern*10+1+((seed+wave)%6);
        return pattern;
    }
    private int Health(int k,int players,bool elite)
    {
        int lifeBase=baseLife[k];
        float scale=shore==0?.94f+.042f*Mathf.Min(33,stage-1):.86f+.046f*(shore-1);
        if(shore>0&&shore<4 && !elite)scale*=.91f;
        if(shore==0 && stage>33)scale+=.012f*(Mathf.Min(stage,150)-33);
        if(mode==0)scale*=.78f;
        if(mode>=2)scale*=1f+.10f*(mode-1);
        if(omen==2)scale*=1.14f;
        scale*=1+(players-1)*.45f;
        if(elite)scale*=shore==0?(k==6?3.48f:k==5?3.75f:2.72f):k==6?1.8f:2.35f;
        return Mathf.Max(18,Mathf.RoundToInt(lifeBase*scale));
    }
    private Vector3 Confine(Vector3 p)
    {
        Vector3 d=p-focus;
        if(shore==0){d.y=0;return focus+Vector3.ClampMagnitude(d,9.85f);}
        Vector3 r=bounds[station];
        return focus+new Vector3(Mathf.Clamp(d.x,-r.x,r.x),0,Mathf.Clamp(d.z,-r.z,r.z));
    }
    private void Spawn(int key)
    {
        spawn++;phase=Duel;station=key;count=0;champion=-1;emptySince=0;litAt=now;
        seals=0;sequence=0;sealPower=0;sealLimit=0;
        lockUntil=DawnClock.After(now,.84f);
        storm=0;tide=0;
        focus=key<0?pier:homes[key];
        bool major=key<0?stage%3==0:key%5==4;
        int pattern=key<0?Company(stage):formations[key];
        omen=key<0?(stage<=2?0:1+(seed+stage*3+stage/3)%5):major?1+(shore+epoch)%5:0;
        int total=pattern,players=Mathf.Max(1,q.Count());
        while(total>0 && count<5){count++;total/=10;}
        if(major)champion=0;
        chargeAt=0;
        if(squad==0)
        {
            StartHunt();
            registry=0;secrets=0;
            for(int j=0;j<4;j++){effort[j]=0;chosen[j]=0;}
        }
        for(int n=count-1;n>=0;n--){kind[n]=Mathf.Clamp(pattern%10-1,0,6);pattern/=10;}
        for(int i=0;i<count;i++)
        {
            int k=kind[i];
            registry|=1<<k;
            life[i]=Health(k,players,i==champion);limit[i]=life[i];poise[i]=Guard(i);mark[i]=0;
            float line=i%2==1?-(i+1)*.5f:i*.5f;
            if(count==2)line=i==0?-.62f:.62f;
            Vector3 r=key<0?new Vector3(3.18f,0,4.32f):new Vector3(Mathf.Min(2.37f,bounds[key].x*.78f),0,Mathf.Min(1.33f,bounds[key].z*.81f));
            float lateral=key<0?line:count>3?line*.62f:line;
            Vector3 p=Confine(focus+new Vector3(lateral*r.x,0,(key<0?1f:(i==0?-.47f:.55f))*r.z-(key<0?Mathf.Abs(line)*2.2f:0f)));
            if(key<0 && squad>0)p=focus+Quaternion.Euler(0,Bearing(),0)*(p-focus);
            feet[i]=p;goal[i]=p;aim[i]=p+Vector3.back;cycle[i]=0;
            Set(i,Rise,p,key<0?focus:p+Vector3.back,.83f+i*.17f);
        }
        if(omen==3 || omen==5 || (key<0 && stage>=4))StormPlan();
        changed=true;
    }

    // Resolving positions from stamped actions keeps melee, indicators and
    // remote models in the same coordinate system without streamed movement.
    public Vector3 Place(int i,double stamp)
    {
        if(plan[i]!=Walk && plan[i]!=Leap && plan[i]!=Trident)return feet[i];
        float age=(float)DawnClock.Delta(stamp,start[i]);
        float t=plan[i]==Trident?(age-span[i]+.34f)/.34f:plan[i]==Leap?(age-span[i]+.24f)/.24f:age/span[i];
        return Vector3.Lerp(feet[i],goal[i],Mathf.SmoothStep(0,1,t));
    }
    private void Set(int i,int action,Vector3 to,Vector3 target,float length)
    {
        if(action!=Rise)feet[i]=Place(i,now);
        start[i]=now;plan[i]=action;goal[i]=to;aim[i]=target;
        step[i]++;span[i]=length;changed=true;
    }
    private bool Acquire(int i)
    {
        float closest=9999;
        Vector3 here=Place(i,now);
        for(int j=0;j<4;j++)
        {
            if(q.ids[j]<=0 || (q.down&(1<<j))!=0)continue;
            VRCPlayerApi p=VRCPlayerApi.GetPlayerById(q.ids[j]);
            if(!Utilities.IsValid(p))continue;
            Vector3 pos=p.GetPosition();
            if(shore==0 && (pos-focus).sqrMagnitude>190)continue;
            if(shore>0 && !Within(pos,station,4.8f))continue;
            float score=(pos-here).sqrMagnitude+(j==(cycle[i]+i)%4?-6f:0);
            if(score>=closest)continue;
            closest=score;chosenFeet=new Vector3(pos.x,focus.y,pos.z);
        }
        return closest<9998;
    }
    private int WeakFriend(int i)
    {
        int pick=-1;
        float least=.8f;
        for(int j=0;j<count;j++)
        {
            if(j==i||life[j]<=0)continue;
            float frac=(float)life[j]/limit[j];
            if(frac<least){least=frac;pick=j;}
        }
        return pick;
    }
    // Same owner, cooldown, contact rules and coloured tells as the ferry.
    // Only ordinary patrols in the first three regions use this decision tree.
    private int RoadMove(int coast,int k,int turn,float range,bool main)
    {
        if(coast<1 || coast>3 || main)return Pattern(k,turn,range,main);
        int part=turn%3;
        if(k==0)
        {
            if(range>3.3f)return part==1 && coast==2 ? Arrow : Leap;
            return part==0 ? Sweep : part==1 ? Leap : Smash;
        }
        if(k==1)return range<2.34f?Sweep:part==1?Scissor:Arrow;
        if(k==2)return range<2f?Sweep:range<5.8f && part==1?Ring:Blast;
        if(k==3)return range>3.48f ? Leap : part==0 ? Smash : part==1 ? Sweep : Blast;
        if(k==4)return range<2.25f ? Leap : part==2 ? Arrow : Scissor;
        if(k==5)return range<2f ? Smash : range>5.8f || part==1 ? Blast : Ring;
        return Pattern(k,turn,range,main);
    }
    private int Pattern(int k,int beat,float dist,bool boss)
    {
        if(k==0)return dist>2.9f||beat%2==0?Leap:Sweep;
        if(k==1)return boss && beat%2==1?Scissor:Arrow;
        if(k==2)return Blast;
        if(k==3)return dist>3.35f?Leap:beat%2==0?Smash:Sweep;
        if(k==4)return beat%3==1?Leap:Scissor;
        if(k==5)return beat%2==0?Ring:Blast;
        int n=beat%4;
        return n==0?Breath:n==1?Leap:n==2?Ring:Smash;
    }
    // The three ferry champions each have a different breakable formation.
    // Depleting it cancels the next contact. Excess damage carries through.
    public int Threshold()
    {
        if(shore!=0 || champion!=0 || stage<3)return 0;
        if(kind[0]==6)return seals==0?71:seals==1?35:0;
        return seals==0?59:0;
    }
    public string FormationName()
    {
        int d=District();
        return d==0?q.L("赤枫狩"):d==1?q.L("鲸落鼓"):seals==1?q.L("焚潮"):q.L("吞月");
    }
    // The gold lane carries the hit all the way to the telegraphed point.
    // Stop the body short of that point so the face and the player's eyes
    // never share a landing socket. Use the same goal on every client.
    private Vector3 Landing(int i,Vector3 from,Vector3 victim,float travel)
    {
        Vector3 line=victim-from;line.y=0;
        float range=line.magnitude;
        int k=kind[i];
        float radius=(k==0?1.36f:k==4?1.54f:k==3?1.72f:1.88f)+(i==champion?.23f:0);
        if(range<=radius)return from;
        Vector3 axis=line/range;
        float reach=Mathf.Min(travel,range-radius);
        Vector3 result=Confine(from+axis*reach);
        // A second fox charging along the same lane can land a pace behind
        // its companion. Never extend the path or push a player to make room.
        for(int j=0;j<count;j++)
        {
            if(j==i || !Alive(j))continue;
            Vector3 other=plan[j]==Leap || plan[j]==Trident || plan[j]==Walk?goal[j]:feet[j];
            if((other-result).sqrMagnitude<.83f)
                return Confine(from+axis*Mathf.Max(0,reach-.94f));
        }
        return result;
    }
    private void CallSeal(int n)
    {
        Vector3 at=Place(0,now);
        bool face=Acquire(0);
        Vector3 dir=face?chosenFeet-at:Vector3.zero;
        dir=dir.sqrMagnitude<.01f?Vector3.back:dir.normalized;
        int district=District();
        int m=district==0?(n==1?Trident:n==2?Smash:Trident):
            district==1?(n==2?Undertow:DoubleTide):
            seals==1?(n==2?Starfall:ThreeBreaths):(n==2?ThreeBreaths:Starfall);
        Vector3 to=at,point=at+dir;
        float duration=n==1?2.03f:1.62f;
        if(m==Trident){point=at+dir*18;to=face?Landing(0,at,chosenFeet,9f):Confine(at+dir*5);}
        else if(m==Starfall){point=face?Confine(chosenFeet):focus;duration+=.136f;}
        else if(m==ThreeBreaths){point=at+dir*15;duration+=.173f;}
        else duration+=.221f;
        if(mode==0)duration*=1.15f;
        if(mode>=3)duration*=.935f;
        sequence=n;
        Set(0,m,to,point,duration);
        lockUntil=DawnClock.After(now,duration+.21f);
    }
    private void Unseal(bool shattered)
    {
        sequence=0;sealPower=0;
        Vector3 p=Place(0,now);
        if(hunt==4 && (!shattered || seals>=(stage%9==0?2:1)))EndHunt(shattered);
        if(shattered)
        {
            cracked++;poise[0]=0;score+=25;
            Set(0,Dazed,p,aim[0],2.12f);
        }
        else
        {
            poise[0]=Guard(0);
            Set(0,Wait,p,aim[0],.85f);
        }
        if(omen==3||omen==5||stage>=4)StormPlan();
    }
    private bool Formation(int amount,bool skill,bool reflect,bool burst)
    {
        if(sealPower>0)
        {
            int pressure=reflect?amount+33:skill?amount+16:burst?amount:Mathf.Max(1,amount*3/4);
            int excess=pressure-sealPower;
            sealPower=Mathf.Max(0,sealPower-pressure);
            if(sealPower==0)
            {
                Unseal(true);
                if(excess>0)life[0]=Mathf.Max(0,life[0]-excess);
            }
            return true;
        }
        int pct=Threshold();
        if(pct==0)return false;
        int threshold=Mathf.Max(1,limit[0]*pct/100);
        if(life[0]-amount>threshold)return false;
        int carry=Mathf.Max(0,amount-(life[0]-threshold));
        life[0]=threshold;
        seals++;
        sealLimit=64+Mathf.Min(42,stage*3)+mode*9+(q.Count()-1)*37;
        if(mode==0)sealLimit=sealLimit*3/4;
        sealPower=Mathf.Max(0,sealLimit-carry);
        storm=0;
        if(sealPower<=0)
        {
            life[0]=Mathf.Max(0,life[0]-(carry-sealLimit));
            Unseal(true);
        }
        else CallSeal(1);
        return true;
    }
    private void Brain(int i)
    {
        int k=kind[i],action=plan[i];
        float elapsed=(float)DawnClock.Delta(now,start[i])-span[i];
        if(elapsed<0)return;
        Vector3 at=Place(i,now);
        if(action>=Leap)
        {
            // Allow late parry acknowledgements even on a fast route.
            if(elapsed<.59f)return;
            if(i==0 && sequence>0 && sealPower>0)
            {
                if(sequence<(mode>=3?3:2))CallSeal(sequence+1);
                else Unseal(false);
                return;
            }
            if(action==Mend)
            {
                int j=mark[i]-1;
                if(Alive(j)&&(j!=champion||sequence==0))life[j]=Mathf.Min(limit[j],life[j]+Mathf.CeilToInt(limit[j]*.18f));
            }
            float rest=i==champion?.44f:k==1?.94f:.68f;
            if(omen==1)rest*=.69f;
            Set(i,Wait,at,aim[i],rest);
            return;
        }
        if(action==Dazed)poise[i]=Guard(i);
        if(!Acquire(i))return;
        Vector3 d=chosenFeet-at;
        float length=d.magnitude;
        Vector3 front=length<.05f?Vector3.back:d.normalized;
        float range=k==0?5.3f:k==1?13:k==2?9:k==3?4.1f:k==4?9:k==5?6.3f:10;
        if(length>range)
        {
            Vector3 end=Confine(at+front*Mathf.Min(4.7f,length-(k==0||k==3?1.55f:range*.68f)));
            if((end-at).sqrMagnitude>.08f)
            {
                float speed=k==0?5.85f:k==3?3.1f:4.18f;
                Set(i,Walk,end,chosenFeet,Mathf.Max(.32f,(end-at).magnitude/speed));return;
            }
        }
        if(action==Wait && ((k==1 || k==4) || k==2&&length<3))
        {
            Vector3 s=Vector3.Cross(front,Vector3.up)*(cycle[i]%2==0?1:-1);
            Vector3 end=Confine(at+s*2.85f-front*(length<4?1.6f:0));
            if((end-at).sqrMagnitude>.34f){Set(i,Walk,end,chosenFeet,k==4?.49f:.86f);return;}
        }
        if(DawnClock.Active(now,lockUntil)||sequence>0)return;
        int attack=RoadMove(shore,k,cycle[i],length,i==champion);
        int ally=k==2 && cycle[i]%2==1?WeakFriend(i):-1;
        if(ally>=0)attack=Mend;
        mark[i]=ally+1;cycle[i]++;
        Vector3 target=chosenFeet;
        Vector3 to=at;
        float speedMod=mode==0?1.25f:mode>=3?.91f:1;
        if(omen==1)speedMod*=.94f;
        float seconds=1.24f;
        if(attack==Leap){to=Landing(i,at,chosenFeet,12f);target=Confine(chosenFeet+front*.42f);seconds=1.18f;}
        if(attack==Arrow){target=at+front*14f;seconds=1.36f;}
        if(attack==Blast){target=Confine(target);seconds=1.54f;}
        if(attack==Smash){target=at;seconds=1.46f;}
        if(attack==Scissor){target=Confine(target);seconds=1.33f;}
        if(attack==Ring){target=at;seconds=1.72f;}
        if(attack==Sweep){target=at+front*3.7f;seconds=1.04f;}
        if(attack==Mend){target=Place(ally,now);seconds=2.08f;}
        if(attack==Breath){target=at+front*10;seconds=1.69f;}
        Set(i,attack,to,target,seconds*speedMod);
        float gap=mode==0?1.26f:mode==1?.94f:mode==2?.83f:.72f;
        if(shore>0 && station%5!=4)gap+=.25f;
        if(q.Count()>1)gap*=.82f;
        lockUntil=DawnClock.After(now,gap);
    }
    private void StormPlan()
    {
        tide++;
        float a=(seed+stage*23+tide*113)%360;
        Vector3 dir=Quaternion.Euler(0,a,0)*Vector3.forward;
        hazard=focus+dir;
        if(omen==5 && Acquire(0))hazard=Confine(chosenFeet);
        storm=DawnClock.After(now,4.85f);
        changed=true;
    }
    private float Rail(Vector3 point,Vector3 a,Vector3 b)
    {
        Vector3 axis=b-a;
        float fraction=Mathf.Clamp01(Vector3.Dot(point-a,axis)/Mathf.Max(.00001f,axis.sqrMagnitude));
        return Vector3.Distance(point,a+axis*fraction);
    }
    public bool Contact(int i,Vector3 pos)
    {
        int action=plan[i];Vector3 a=feet[i],b=aim[i];
        if(Mathf.Abs(pos.y-a.y)>1.6f)return false;
        pos.y=a.y;
        if(action==Leap || action==Arrow)return Rail(pos,a,b)<=(action==Arrow?.68f:.92f);
        if(action==Blast)return (pos-b).sqrMagnitude<5.76f;
        if(action==Smash)return (pos-a).sqrMagnitude<12.96f;
        if(action==Scissor)
        {
            Vector3 d=pos-b;
            return Mathf.Abs(d.x)+Mathf.Abs(d.z)<=5.763f && Mathf.Abs(Mathf.Abs(d.x)-Mathf.Abs(d.z))<.97f;
        }
        if(action==Ring)
        {
            float range=(pos-a).sqrMagnitude;
            return range>=4f && range<=40.96f;
        }
        if(action==Trident)
        {
            Vector3 line=(b-a).normalized;
            Vector3 diff=pos-a;
            float x=Mathf.Abs(Vector3.Dot(Vector3.Cross(line,Vector3.up),diff));
            float z=Vector3.Dot(line,diff);
            return z>=-.4f && z<=18 && (x<=.92f || Mathf.Abs(x-3.72f)<=.92f);
        }
        if(action==DoubleTide||action==Undertow)
        {
            float r2=(pos-a).sqrMagnitude;
            if(action==DoubleTide)return (r2>=4 && r2<=19.36f) || (r2>=46.24f && r2<=110.25f);
            return r2<=12.25f || (r2>=34.81f && r2<=72.25f);
        }
        if(action==ThreeBreaths)
        {
            Vector3 d=pos-a;
            if(d.sqrMagnitude>225)return false;
            if(d.sqrMagnitude<.25f)return true;
            float facing=Vector3.Dot(d.normalized,(b-a).normalized);
            // Three 32 degree fans centred at -58, 0, 58.
            return facing>=.961262f || (facing>=.275637f&&facing<=.743145f);
        }
        if(action==Starfall)
        {
            Vector3 d=pos-b;
            float x=Mathf.Abs(d.x),z=Mathf.Abs(d.z);
            return (Mathf.Max(x,z)<=9 && Mathf.Min(x,z)<=.68f) ||
                    (x+z<=12.728f && Mathf.Abs(x-z)<=.9617f);
        }
        if(action==Sweep||action==Breath)
        {
            Vector3 diff=pos-a;
            if(diff.sqrMagnitude<.22f)return true;
            return diff.sqrMagnitude<=(action==Sweep?13.69f:100f) &&
                Vector3.Dot(diff.normalized,(b-a).normalized)>=(action==Sweep?.34202f:.90631f);
        }
        return false;
    }
    public bool InStorm(Vector3 pos)
    {
        if(Mathf.Abs(pos.y-focus.y)>1.6f)return false;
        pos.y=focus.y;
        if(omen==5)return Vector3.Distance(pos,hazard)<=2.35f;
        Vector3 d=pos-focus;
        float x=Mathf.Abs(Vector3.Dot(d,(hazard-focus).normalized));
        return d.sqrMagnitude<=121f && (x<.91f || (shore==0 && stage>=7 && Mathf.Abs(x-5.2f)<.91f));
    }
    private bool Parry(int action)
    {
        return action==Leap || action==Arrow || action==Scissor || action==Sweep || action==Trident || action==Starfall;
    }
    private int Harm(int i)
    {
        float strength=hurts[kind[i]]*(champion==i?1.19f:1f);
        if(plan[i]>=Trident)strength*=1.14f;
        if(mode>1)strength*=1f+.12f*(mode-1);
        if(shore==0)strength*=1f+Mathf.Min(24,stage-1)*.022f;
        else if(station%5!=4)strength*=shore<4?.73f:.89f;
        return Mathf.RoundToInt(strength);
    }
    private bool ClearRay(Vector3 from,Vector3 to)
    {
        return !Physics.Linecast(from+Vector3.up*.9f,to+Vector3.up*.9f,1,QueryTriggerInteraction.Ignore);
    }
    private void Defend(Vector3 pos)
    {
        if(q.dead || !q.playing || q.training)return;
        int seat=Seat(me.playerId);
        if(seat<0)return;
        float percent=1f-.08f*Rank(seat,4);
        for(int i=0;i<count;i++)
        {
            if(life[i]<=0 || plan[i]<Leap || seenCast[i]==step[i])continue;
            float elapsed=(float)DawnClock.Delta(now,start[i])-span[i];
            if(elapsed<0)continue;
            seenCast[i]=step[i];
            if(elapsed>.41f || !Contact(i,pos) || !ClearRay(feet[i],pos) || q.dead)continue;
            bool block=Parry(plan[i]);
            float lifeBefore=q.blade.hp;
            int result=q.blade.Receive(feet[i],Mathf.RoundToInt(Harm(i)*percent),!block,i==champion,elapsed);
            if(q.blade.hp<lifeBefore)book.Injury(lifeBefore-q.blade.hp);
            if(result==2)
            {
                Attack(1<<i,i,0,0,q.blade.weapon,7,step[i]);
                book.Defence(true);
            }
            else if(result==4)book.Defence(false);
        }
        if(storm==0 || seenStorm==tide || q.dead)return;
        float age=(float)DawnClock.Delta(now,storm);
        if(age<0)return;
        seenStorm=tide;
        if(age<.41f && InStorm(pos))
        {
            float before=q.blade.hp;
            int result=q.blade.Receive(hazard,Mathf.RoundToInt(14*percent),true,false,age);
            if(q.blade.hp<before)book.Injury(before-q.blade.hp);
            if(result==4)book.Defence(false);
        }
    }

    // Send one packet per swing, even if all five masks are hit. The owner
    // rejects a repeated serial, an obsolete wave or a late parry.
    public void Strike(int mask,int target,int power,int stagger,int weapon,int move)
    {
        if(!Fighting() || mask==0 || !Utilities.IsValid(me))return;
        view.Arrival(mask,move==6?0:q.blade.ContactTime(weapon,move==5));
        Attack(mask,target,power,stagger,weapon,move,0);
    }
    public void Lantern(Vector3 pos)
    {
        if(!Fighting() || !q.playing || q.dead || !Utilities.IsValid(me))return;
        int mask=0,first=-1;
        for(int i=0;i<count;i++)
        {
            if(!Alive(i)||Vector3.Distance(Center(i),pos)>5.6f||!ClearRay(pos,view.roots[i].position))continue;
            mask|=1<<i;if(first<0)first=i;
        }
        if(first>=0)Attack(mask,first,28,29,6,5,0);
    }
    private void Attack(int mask,int target,int power,int stagger,int weapon,int move,int counter)
    {
        int code=(mask&31)|(target<<5)|(weapon<<8)|(move<<11)|(book.charm<<15)|(book.Rank(weapon)<<19);
        request++;
        if(Networking.IsOwner(gameObject))Resolve(me,epoch,spawn,request,code,power,stagger,counter);
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Blow),epoch,spawn,request,code,power,stagger,counter);
    }
    [NetworkCallable(maxEventsPerSecond: 18)]
    public void Blow(int record,int stamp,int serial,int code,int power,int stagger,int counter)
    {
        if(Networking.IsOwner(gameObject))Resolve(NetworkCalling.CallingPlayer,record,stamp,serial,code,power,stagger,counter);
    }
    // One mark per weapon per encounter, set only for a confirmed strike.
    // Low seven bits in effort record participation. The next seven carry
    // the signature moves through the same authoritative payout.
    private bool Technique(int weapon,int move,int contacts,float distance)
    {
        if(weapon==0)return move==2 || move==3 || move==4 || move==7;
        if(weapon==1)return move==6;
        if(weapon==2 || weapon==6)return move==5;
        if(weapon==4)return move!=7 && distance>=5f;
        return move==5 && contacts>=2;
    }
    public int Trail(Vector3 point)
    {
        if(!Current() || shore<=0 || shore==6 || phase!=0)return -1;
        int index=-1;
        float closest=16*16;
        for(int j=0;j<5;j++)
        {
            int key=(shore-1)*5+j;
            if(!Road(key))continue;
            var target=j==4?gongs[shore-1].position:homes[key]+Vector3.up*.88f;
            float range=(point-target).sqrMagnitude;
            if(range>closest || range<2.25f || Mathf.Abs(target.y-point.y)>2.2f)continue;
            if(Physics.Linecast(point,target,1,QueryTriggerInteraction.Ignore))continue;
            index=key;closest=range;
        }
        return index;
    }
    private void Resolve(VRCPlayerApi player,int record,int stamp,int serial,int code,int power,int stagger,int counter)
    {
        if(!Utilities.IsValid(player) || record!=epoch || stamp!=spawn || !Fighting() || serial<=0)return;
        int s=Seat(player.playerId);
        if(s<0 || (q.down&(1<<s))!=0)return;
        if(party[s]!=player.playerId)SetParty(s,player.playerId);
        if(last[s]>=serial)return;
        int main=(code>>5)&7,mask=code&31,w=(code>>8)&7,m=(code>>11)&15,etch=(code>>15)&15,rank=(code>>19)&7;
        if(w>6||m>7||etch>6||rank>4 || main>=count || (mask&(1<<main))==0)return;
        bool countered=m==7;
        if(!Alive(main))
        {
            if(countered)return;
            main=-1;
            for(int p=0;p<count;p++)if(Alive(p)&&(mask&(1<<p))!=0){main=p;break;}
            if(main<0)return;
        }
        now=Networking.GetServerTimeInSeconds();
        Vector3 playerPos=player.GetPosition();
        if((playerPos-Place(main,now)).sqrMagnitude>729f)return;
        if(countered)
        {
            if(counter!=step[main]||!Parry(plan[main])||parried[s]==counter*8+main)return;
            double late=DawnClock.Delta(now,start[main])-span[main];
            if(late<-.11 || late>.66)return;
            parried[s]=counter*8+main;mask=1<<main;power=18;stagger=44;
        }
        else if(power<1||power>240||stagger<0||stagger>160)return;
        last[s]=serial;
        bool charged=m==5;
        bool riposte=m==3||m==4||countered;
        if(!DawnClock.Active(now,linked[s]))moves[s]=0;
        moves[s]+=riposte?3:charged?2:1;
        int threshold=Rank(s,8)>0?4:5;
        bool finish=moves[s]>=threshold;
        if(finish)
        {
            moves[s]=0;
            pulse[s]++;
            arts[s]=w;
            hits[s]=Place(main,now)+Vector3.up*Height(main);
            if(etch==5)stagger+=28;
        }
        linked[s]=DawnClock.After(now,etch==2?4.4:3.1);
        effort[s]|=1<<w;
        int damage=power+(charged?Rank(s,1)*11:Rank(s,0)*5)+rank;
        if(riposte)damage+=Rank(s,2)*14+(etch==1?12:0);
        if(etch==3 && charged)damage+=6;
        int shake=stagger+Rank(s,6)*8;
        Vector3 center=Place(main,now);
        int extra=0,contacts=0;
        for(int j=0;j<count;j++)
        {
            int i=(main+j)%count;
            if(!Alive(i))continue;
            Vector3 p=Place(i,now);
            bool direct=(mask&(1<<i))!=0;
            if((playerPos-p).sqrMagnitude>784f)continue;
            if(direct)contacts++;
            float d=Vector3.Distance(center,p);
            bool echo=false;
            if(!direct && d<=5.8f && extra<Rank(s,3)){extra++;echo=true;}
            // Charged shots and the third sword stroke find nearby masks.
            // The return pass of the ring and a deflected blow count too.
            bool arc=!direct && ((charged && w==4 && d<4f) || (w==0 && m==2 && d<2.6f));
            float radius=w==4||w==5?8.6f:w==1?6.8f:5.15f;
            bool burst=finish && (d<=radius || i==main);
            if(!direct&&!arc&&!burst&&!echo)continue;
            int hit=direct?damage:arc?Mathf.Max(1,damage*2/3):0;
            int stress=direct?shake:arc?shake/2:0;
            if(etch==4&&life[i]==limit[i])hit+=8;
            if(echo)hit+=13;
            if(burst)
            {
                hit+=(w==0?38:w==1?23:w==2?22:w==3?39:w==4?26:w==5?29:22)+Rank(s,8)*3;
                stress+=w==3?86:w==0?42:24;
            }
            if(w==1 && m==6 && direct)hit+=7;
            if(w==5 && charged && direct)hit+=5;
            if(plan[i]==Dazed)hit+=Mathf.Max(3,hit/4);
            else if(kind[i]==3 && !charged && !riposte && !burst && poise[i]>0 &&
                    Vector3.Dot((playerPos-p).normalized,(aim[i]-feet[i]).normalized)>.37f)hit=Mathf.Max(1,hit*2/3);
            if(shore==0 && i==champion && Formation(hit,charged,riposte,burst))continue;
            life[i]=Mathf.Max(0,life[i]-hit);
            poise[i]=Mathf.Max(0,poise[i]-stress);
            if(life[i]==0)continue;
            bool chill=w==2 && (charged&&direct || burst);
            if(plan[i]!=Dazed && (poise[i]==0 || chill || (burst&&w==1) || (plan[i]==Mend&&charged)))
            {
                float length=chill?(burst?2.45f:1.42f):1.62f;
                if(i==champion)length*=.72f;
                if(w==1 && burst)
                {
                    Vector3 tug=Confine(Vector3.Lerp(p,center,.47f));
                    Set(i,Walk,tug,center,.35f);
                }
                else Set(i,Dazed,p,aim[i],length);
            }
        }
        if(prey>=0)TraceStar(mask);
        if(Technique(w,m,contacts,Vector3.Distance(playerPos,center)))effort[s]|=1<<(w+7);
        changed=true;
    }
    private void Bank()
    {
        if(shore==0 && stage<=peak)return;
        receipt++;
        prize=shore==0?-1:station;
        grade=stage;
        wonType=registry;
        for(int j=0;j<4;j++)
        {
            int pid=q.ids[j];
            paidTo[j]=0;credit[j]=0;
            if(pid<=0||party[j]!=pid)continue;
            var p=VRCPlayerApi.GetPlayerById(pid);
            if(!Utilities.IsValid(p))continue;
            if(shore>0 && effort[j]==0 && !Within(p.GetPosition(),station,7f))continue;
            paidTo[j]=pid;
            credit[j]=effort[j];
            if(shore==0 && hunt==5 && (effort[j]&127)!=0)credit[j]|=16384;
        }
    }
    private void Victory()
    {
        if(hunt>0&&hunt<5)EndHunt(false);
        score+=count*(10+mode*3)+(champion>=0?55:0);
        storm=0;chargeAt=0;
        if(squad+1<Squads())
        {
            Drift(Relief,2.24f);
            return;
        }
        Bank();
        if(shore!=0)
        {
            cleared|=1<<(station%5);Drift(0,1.25f);
        }
        else
        {
            peak=Mathf.Max(peak,stage);
            if(stage%3==0){readyAt=0;Drift(Dock,2);}
            else Drift(Pause,3.65f);
        }
    }
    private void Direct()
    {
        if(epoch!=q.run || shore!=q.chapter)Begin();
        if(broken!=q.wipe)Rewind();
        for(int j=0;j<4;j++)if(q.ids[j]!=party[j])SetParty(j,q.ids[j]);
        if(phase==Duel && count>0 && Remaining()==0){Victory();return;}
        if(shore==0)Cross();
        else Highway();
        if(phase!=Duel)return;
        if(prey>=0 && !DawnClock.Active(now,starUntil))EndHunt(false);
        if(Riddle()==2)Occupy();
        for(int i=0;i<count;i++)if(Alive(i))Brain(i);
        if(storm!=0 && DawnClock.Delta(now,storm)>.67f)StormPlan();
        if(omen==4 && DawnClock.Delta(now,litAt)>6.8f)
        {
            litAt=now;
            for(int i=0;i<count;i++)if(Alive(i)&&plan[i]!=Dazed&&(i!=champion||sequence==0))life[i]=Mathf.Min(limit[i],life[i]+4);
            changed=true;
        }
    }
    private int recorded,sourceRun=-1,savedPulse,notice=-1,solved=-1,recovered=-1;
    private void Collect(int j)
    {
        if(sourceRun!=epoch)
        {
            sourceRun=epoch;savedPulse=0;notice=-1;solved=-1;recovered=-1;book.ResetTrip();
        }
        if(j<0)return;
        if(pulse[j]!=savedPulse)
        {
            savedPulse=pulse[j];
            if(savedPulse>0)book.Flare(arts[j],hits[j]);
        }
        if(phase==Duel && notice!=spawn)
        {
            notice=spawn;seenStorm=0;
            if(shore==0 || (me.GetPosition()-focus).sqrMagnitude<245)
                book.Alert();
        }
        if(Hundred() && j>=0)
        {
            if(solved!=spawn&&wonSeal==spawn&&spawn>0)
            {
                solved=spawn;
                book.Relieve(District()+1);
            }
            if(phase==Relief && recovered!=spawn)
            {
                recovered=spawn;
                book.Relieve(0);
            }
        }
        if(receipt==recorded)return;
        recorded=receipt;
        if(paidTo[j]==me.playerId)book.Reward(prize,grade,credit[j],wonType);
    }
    public int Remaining()
    {
        int alive=0;
        for(int i=0;i<count;i++)if(life[i]>0)alive++;
        return alive;
    }
    public int Countdown()
    {
        double end=phase==Dock?readyAt:change;
        if(end==0)return 0;
        return Mathf.Max(0,Mathf.CeilToInt((float)DawnClock.Delta(end,Networking.GetServerTimeInSeconds())));
    }
    private void Light(int index)
    {
        if(beacon==index)return;
        if(beacon>=0)beacons[beacon].SetActive(false);
        beacon=index;
        if(beacon>=0)beacons[beacon].SetActive(true);
    }
    private void Update()
    {
        float t=Time.time;
        if(t<quietAt)return;
        if(!Utilities.IsValid(me))me=Networking.LocalPlayer;
        if(!Utilities.IsValid(me))return;
        bool live=Open();
        if(!live)
        {
            Light(-1);lingerUntil=0;
            if(close){view.Hide();close=false;}
            if(q.atNight)view.Land(false,0);
            if(q.fight && Networking.IsOwner(gameObject) && epoch==q.run && phase==Duel)
            {
                phase=0;station=-1;count=0;changed=true;
            }
            if(changed && Networking.IsOwner(gameObject)){RequestSerialization();changed=false;}
            quietAt=t+.16f;return;
        }
        now=Networking.GetServerTimeInSeconds();
        bool own=Networking.IsOwner(gameObject);
        if(own && t>=nextThink)
        {
            nextThink=t+(phase==Duel?.058f:.128f);Direct();
        }
        if(own && changed && t>=nextShare)
        {
            RequestSerialization();changed=false;// Coalesce changes to the five actors (especially co-op burst hits).
            nextShare=t+.138f;
        }
        if(!Current() || !q.inForest || !q.playing || q.training || (shore==0&&!q.atNight))
        {
            Light(-1);lingerUntil=0;
            if(close)view.Hide();
            close=false;quietAt=t+.08f;return;
        }
        Vector3 p=me.GetPosition();
        if(t>=nextCollect)
        {
            nextCollect=t+.092f;
            int seat=Seat(me.playerId);
            Collect(seat);
            if(shore==0){Light(-1);book.AtSea(seat);}
            else Light(shore!=6 && Road(shore*5-1) && phase==0 ? shore-1:-1);
        }
        bool nearby=phase==Duel && (shore==0 || (p-focus).sqrMagnitude<31f*31f);
        if(nearby)
        {
            lingerUntil=t+.94f;
            Defend(p);
            view.Draw(now,p);
        }
        // The last hit can be observed after the network snapshot has already
        // entered intermission. Finish the burst but stop all contact checks.
        else if(close && t<lingerUntil && count>0 && phase!=Duel && Remaining()==0)
        {
            view.Draw(now,p);return;
        }
        else if(close)view.Hide();
        close=nearby;
        if(!nearby && !own)quietAt=t+.074f;
    }
    private float nextCollect;
}
