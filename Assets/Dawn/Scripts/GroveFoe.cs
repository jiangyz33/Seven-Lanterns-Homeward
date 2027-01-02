using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

// An owner publishes a choreography, not a transform every frame. The start and
// end of the move, target, server deadline and beat survive a change of owner.
// The practice dummy uses the same choreography but hits only the trainee.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class GroveFoe : UdonSharpBehaviour
{
    public Quest q;
    public int id;
    public string title;
    public Vector3 home;
    public int vitality, resistance;
    public float zone, height;
    public GameObject rig;
    [HideInInspector] public GameObject footing;
    public Transform trunk, head, heart, twin, flare, bolt, slam;
    public Transform[] limbs;
    public Transform[] warnings, timers;
    public AudioSource voice;
    public AudioClip[] sounds;
    public Transform healthBar, poiseBar, panel;
    public Transform[] seeds, splashes, shins;
    public Transform tuft;

    // Matched by the sculptor and the two lake copies of this rig.
    public const float CarryAngle=22f;
    const int Rest=0, Step=1, Arc=2, Quake=3, Rush=4, Spore=5, Break=6, Snared=7, Rooted=8, FanSeed=9, Brambles=10;
    [UdonSynced] private int life, maximum, poise, move, serial, beat;
    [UdonSynced] private int tier=1;
    [UdonSynced] private bool ready, follow;
    [UdonSynced] private double deadline;
    [UdonSynced] private float prep;
    [UdonSynced] private Vector3 from, to, axis;
    // Keep the replay cursor in the same snapshot as the health it changed.
    [UdonSynced] private int roundId, cracked=-1;
    [UdonSynced] private int[] attackers=new int[4], accepted=new int[4], reflected=new int[4];
    private int outgoing;

    private int touched=-1, started=-1, sounded=-1, shown=-1;
    private float poll, recoil, restUntil;
    private double clock;
    private float age;
    private bool wasActive, watching;
    private Vector3 startTrunk,restHead;
    private float noticeRange;

    void Start()
    {
        startTrunk=trunk.localPosition;
        restHead=head.localPosition;
        noticeRange = id==6 ? 28 : 16;
    }

    private bool Current() { return ready && roundId==q.Round(id); }
    public bool Slain() { return id!=0 && Current() && life<=0; }
    public bool Enraged() { return id==6 && Current() && life>0 && life*2<=maximum; }
    public bool Broken() { return Current() && life>0 && (move==Break || move==Snared); }
    public bool Pinned() { return Current() && life>0 && move==Snared; }
    public bool Available() { return Current() && life>0 && q.Active(id) && (id==0 ? q.training : q.inForest && q.playing); }
    public Vector3 Center() { return transform.position+Vector3.up*height; }

    public string Status()
    {
        if(Slain()) return q.L(title)+q.L("  ·  已净化");
        if(!ready) return q.L(title);
        string cue="";
        if(Broken()) cue = move==Snared ? q.L("  卡住 · 拔出腐根") : q.L("  破绽 · 攻击灯核");
        else if(age<0)
        {
            if(move==Arc) cue=q.L("  横扫 · 可弹");
            if(move==Quake) cue=q.L("  震地 · 闪避");
            if(move==Rush) cue=follow ? (StagFollow(beat)==Quake?q.L("  冲后震地 · 留闪避"):q.L("  双冲 · 尚有一击")) : q.L("  冲锋 · 横移");
            if(move==FanSeed) cue=q.L("  三孢 · 可挡");
            if(move==Brambles) cue=q.L("  棘环 · 内圈安全");
            if(move==Spore) cue=q.L("  孢弹 · 可挡");
            if(move==Rooted) cue=q.L("  缠足");
        }
        if(id==0) return q.L(title)+cue;
        return q.L(title)+"  "+life+"/"+maximum+q.L("   架势 ")+poise+cue;
    }

    private bool Attacking() { return (move>=Arc && move<=Spore) || move==Brambles || move==FanSeed; }
    private bool Unblockable() { return move==Quake || move==Brambles; }
    private bool Authority() { return id==0 || Networking.IsOwner(gameObject); }
    private void Publish() { if(id!=0)RequestSerialization(); }
    private int StagTier(int choice)
    {
        return id==6 && choice>=0 && choice<=4 ? choice : 1;
    }
    private int StagLife(int baseLife)
    {
        if(tier==1)return baseLife;
        int percent=tier==0?90:100+4*(tier-1);
        return Mathf.Max(1,(baseLife*percent+50)/100);
    }
    private int StagPower(int damage)
    {
        return tier<=1?damage:(damage*(100+4*(tier-1))+50)/100;
    }

    public void ResetFight()
    {
        if(!Authority()) return;
        int targetRound=q.Round(id);
        if(ready && targetRound<=roundId) return;
        roundId=targetRound;
        for(int k=0;k<4;k++)
        {
            attackers[k]=0; accepted[k]=0; reflected[k]=-1;
        }
        poll=0;
        int count=0;
        if(id==6) for(int i=0;i<4;i++) if(q.ids[i]>0) count++;
        tier=StagTier(q.difficulty);
        maximum=StagLife(Mathf.RoundToInt(vitality*(1f+.65f*Mathf.Max(0,count-1))));
        life=maximum; poise=resistance; ready=true; beat=0; follow=false;
        transform.position=home;
        clock=Networking.GetServerTimeInSeconds();
        Plan(Rest,home,Vector3.back,.65f);
    }

    // Public strikes are local requests. Only the enemy owner spends health,
    // including parry stance damage, to avoid racing synchronized writes.
    public void Strike(int damage,int stagger,bool skill)
    {
        if(!Available()) return;
        outgoing++;
        if(Authority()) Apply(Networking.LocalPlayer,damage,stagger,skill,serial,roundId,outgoing);
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Hit),damage,stagger,skill,serial,roundId,outgoing);
    }

    [NetworkCallable(maxEventsPerSecond: 12)]
    public void Hit(int damage,int stagger,bool skill,int token,int round,int sequence)
    {
        if(id==0 || !Networking.IsOwner(gameObject)) return;
        Apply(NetworkCalling.CallingPlayer,damage,stagger,skill,token,round,sequence);
    }

    private int ImpactDamage(int damage,bool skill,Vector3 attacker)
    {
        if(id==3 && q.trap && damage==9999 && Pinned()) return life;
        int power=Mathf.Clamp(damage,1,100);
        if(Broken()) return power+power/2;
        if(!skill && (id==3 || id==5) && Vector3.Dot(transform.forward,attacker.normalized)>.48f)
            return Mathf.Max(1,power/3);
        if(id==6 && !skill) return Mathf.Max(1,power*3/4);
        return power;
    }

    private void Apply(VRCPlayerApi player,int damage,int stagger,bool skill,int token,int round,int sequence)
    {
        if(!Utilities.IsValid(player) || round!=roundId || !Current() || life<=0 || !q.Active(id)) return;
        if(!q.Eligible(player.playerId,id)) return;
        int slot=-1;
        for(int i=0;i<4;i++) if(q.ids[i]==player.playerId) slot=i;
        if(id==0)slot=0;
        if(slot<0 || sequence<=0) return;
        bool same=attackers[slot]==player.playerId;
        if(same && sequence<=accepted[slot]) return;
        clock=Networking.GetServerTimeInSeconds();
        float offset=(float)DawnClock.Delta(clock,deadline);
        bool reflect=damage==0 && stagger>0;
        Vector3 vector=player.GetPosition()-transform.position;
        if(reflect)
        {
            if(same && reflected[slot]==token) return;
            if(token!=serial || !Attacking() || Unblockable() || offset<-.14f || offset>.88f) return;
            stagger=36;
        }
        else
        {
            if(vector.sqrMagnitude>729f || damage<=0) return;
            damage=ImpactDamage(damage,skill,vector);
            stagger=Mathf.Clamp(stagger,0,80);
            if(id!=0) life=Mathf.Max(0,life-damage);
        }
        attackers[slot]=player.playerId; accepted[slot]=sequence;
        if(!same) reflected[slot]=-1;
        if(reflect) reflected[slot]=token;
        if(id==0) recoil=1;
        if(life<=0)
        {
            follow=false; Plan(Rest,transform.position,axis,1); return;
        }
        if(!Broken())
        {
            poise=Mathf.Max(0,poise-stagger);
            if(reflect && move==Rush && id==6)
            {
                int root=NearRoot();
                if(root>=0) { q.Crush(root); poise=0; }
                else if(!follow && Enraged()) poise=0;
            }
            if(poise==0)
            {
                follow=false;
                Plan(Break,transform.position,axis,id==6 || id==3 ? 5 : 1.65f);
                return;
            }
            if(skill && (id==1 || id==5 || id==7) && move!=Rooted)
            {
                Plan(Rooted,transform.position,axis,1.3f); return;
            }
        }
        Publish();
    }

    private int lastLife;
    public override void OnDeserialization()
    {
        if(lastLife>life) recoil=1;
        lastLife=life;
    }

    private void Plan(int next,Vector3 end,Vector3 direction,float duration)
    {
        move=next; from=transform.position; to=end;
        axis=direction.sqrMagnitude>.001f ? direction.normalized : Vector3.back;
        deadline=DawnClock.After(clock,duration); prep=duration; age=-duration; serial++;
        Publish();
    }

    private Vector3 Seed(int k)
    {
        return home + (k==0 ? new Vector3(-5,0,3) : k==1 ? new Vector3(5,0,3) : new Vector3(0,0,-6));
    }

    private int NearRoot()
    {
        for(int i=0;i<3;i++)
            if(q.Root(i) && (transform.position-Seed(i)).sqrMagnitude<10f) return i;
        return -1;
    }

    private float SegmentDistance(Vector3 p)
    {
        Vector3 ray=to-from;
        return Vector3.Distance(p,Vector3.Lerp(from,to,Mathf.Clamp01(Vector3.Dot(p-from,ray)/Mathf.Max(.001f,ray.sqrMagnitude))));
    }

    // Terrain resolves once per charge, before another charge can be queued.
    private void Collision()
    {
        if(id==2 && (move==Spore || move==FanSeed) && age>=0 && cracked!=serial)
        {
            cracked=serial;
            q.SporeFall(to);
            if(move==FanSeed) { q.SporeFall(Pod(-1)); q.SporeFall(Pod(1)); }
            Publish();
            return;
        }
        if(move!=Rush || age<.20f || cracked==serial) return;
        cracked=serial;
        if(id==3 && q.trap && SegmentDistance(new Vector3(-9,0,84))<=1.8f)
        {
            poise=0; Plan(Snared,transform.position,axis,12); return;
        }
        if(id==6)
        {
            for(int i=0;i<3;i++)
            {
                if(!q.Root(i) || SegmentDistance(Seed(i))>1.65f) continue;
                q.Crush(i); follow=false; poise=0;
                Plan(Break,transform.position,axis,5);
                return;
            }
        }
    }

    private VRCPlayerApi Target()
    {
        if(id==0) return VRCPlayerApi.GetPlayerById(q.Trainer());
        VRCPlayerApi nearest=null;
        float best=10000f;
        for(int i=0;i<4;i++)
        {
            int index=(i+beat)%4;
            int pid=q.ids[index];
            if(pid<=0 || !q.Eligible(pid,id)) continue;
            VRCPlayerApi p=VRCPlayerApi.GetPlayerById(pid);
            if(!Utilities.IsValid(p)) continue;
            Vector3 feet=p.GetPosition();
            if(Mathf.Abs(home.y-feet.y)>2.1f || Vector3.Distance(home,feet)>zone) continue;
            if(id==6 && beat%3==2) return p;
            float d=(feet-transform.position).sqrMagnitude;
            if(d<best) { nearest=p; best=d; }
        }
        return nearest;
    }

    // 'beat' is the next move index. Both the twin-bell cue and the incoming
    // move read that same value. Root collisions and breaks cancel the follow.
    private int StagFollow(int turn)
    {
        return tier==4 && turn%6==1 ? Quake : Rush;
    }
    private bool StagChain(int next,bool quick,bool furious)
    {
        return id==6 && !quick && next==Rush && tier!=0 && (tier>=3 || furious);
    }
    private int StagTurn(int turn,float distance,bool queued)
    {
        if(queued)return StagFollow(turn);
        if(tier==1)return turn%3==2 || distance>5.2f ? Rush : turn%3==0 ? Arc : Quake;
        int k=turn%6;
        int next;
        // Single charges and a blockable seed teach the seedbed interaction.
        if(tier==0)next=k%3==0?Arc:k%3==1?Spore:Rush;
        else if(tier==2)next=k==0 || k==5?Spore:k==1?Rush:k==3?Quake:Arc;
        else if(tier==3)next=k==0?Rush:k==2 || k==5?Spore:k==3?Quake:Arc;
        else next=k==0 || k==3?Rush:k==2?Spore:k==5?Quake:Arc;
        // A broken chain returns to the same attack clock. Keep ranged
        // players in play without moving the stag beyond the three beds.
        if(next==Arc && distance>5.2f)return tier==0?Rush:Spore;
        return next;
    }
    private float StagRecovery()
    {
        if(follow)return tier==4?.47f:.53f;
        if(tier==0)return 1.35f;
        if(tier>=2 && move==Spore)return tier==2?.82f:tier==3?.67f:.54f;
        return 1.12f;
    }
    private int Choose(float distance)
    {
        if(id==0)
        {
            if(q.trainMode==1) return beat%2==0 ? Quake : Rush;
            if(q.trainMode==2) return beat%3==0 ? Arc : beat%3==1 ? Rush : Quake;
        }
        // A player can always bait the first seed into the thorn gate or
        // the first ram into the snare. Later beats react to spacing.
        if(id==1)
        {
            if(beat==0)return distance>3.35f ? Rush : Arc;
            if(distance<2.05f)return beat%3==1 ? Quake : Arc;
            return beat%2==0 ? Rush : Arc;
        }
        if(id==2 || id==4)
        {
            if(beat==0)return Spore;
            if(distance<1.94f && beat%2==1)return id==4 && q.cover ? Spore : Arc;
            return beat%3==2 ? Spore : FanSeed;
        }
        if(id==3)
        {
            if(beat%2==0)return Rush;
            if(distance>4.1f)return beat%4==3 ? Rush : Spore;
            return beat%4==3 || distance>3.2f ? Brambles : Arc;
        }
        if(id==5)
        {
            if(distance>3.65f)return Rush;
            if(distance>1.47f && beat%3==1)return Brambles;
            return beat%3==2 ? Quake : Arc;
        }
        if(id==6) return StagTurn(beat,distance,follow);
        return Arc;
    }

    private void Decide()
    {
        if(Time.time<poll || age<0) return;
        float recover=id==6 ? StagRecovery() : id==7 ? 2.35f : 1.32f;
        if(Attacking() && age<recover) return;
        if(move==Break || move==Snared) poise=resistance;
        VRCPlayerApi target=Target();
        if(!Utilities.IsValid(target))
        {
            if(move!=Rest) { follow=false; transform.position=home; Plan(Rest,home,Vector3.back,.65f); }
            poll=Time.time+.38f; return;
        }
        Vector3 aim=target.GetPosition();
        aim.y=home.y;
        Vector3 diff=aim-transform.position;
        Vector3 face=diff.sqrMagnitude<.001f ? Vector3.back : diff.normalized;
        float distance=diff.magnitude;
        if(id==0 && distance>4.5f) { poll=Time.time+.25f; return; }
        int next=Choose(distance);
        // A branch puppet can cut across the path once after a swing. Moving
        // keeps the original target facing; the next wind-up re-evaluates it.
        if((id==1 || id==5) && move==Arc && beat%2==1 && distance<3.2f)
        {
            Vector3 step=Vector3.Cross(Vector3.up,face)*(beat%4==1?1.16f:-1.16f);
            Vector3 flank=Grounded(transform.position+step-face*.46f);
            if((flank-transform.position).sqrMagnitude>.3f)
            {
                Plan(Step,flank,face,.48f);return;
            }
        }
        // At a leash boundary do not ram the same wall indefinitely.
        if(next==Rush && (id==1 || id==5 || id==3 && !q.trap) &&
            Vector3.Dot(transform.position-home,face)>3.66f)
            next=distance>2.5f ? Spore : Arc;

        if(next==Arc && id!=0 && distance>Range()-.65f)
        {
            float walk=Mathf.Min(distance-1.25f,3f);
            Vector3 foot=transform.position+face*walk;
            if(id==1 || id==5 || id==3)foot=Grounded(foot);
            if((foot-transform.position).sqrMagnitude>.04f)
            {
                Plan(Step,foot,face,walk/(id==5 ? 1.85f : 2.85f)); return;
            }
            next=Spore;
        }
        bool quick=follow;
        follow=StagChain(next,quick,Enraged());
        float wind=quick ? 1f : next==Quake ? 1.5f : next==Rush ? 1.32f : next==Spore ? 1.55f : 1.21f;
        if(next==Brambles)wind=1.72f;
        if(next==FanSeed)wind=1.68f;
        if(quick && next==Quake)wind=1.33f;
        if(tier>=2)wind*=1f-.03f*(tier-1);
        if(id==0 && q.trainMode==2 && beat%4==2) wind+=.41f;
        if(id!=0 && q.assist) wind*=1.3f;
        Vector3 end=transform.position;
        if(next==Spore || next==Quake || next==FanSeed) end=aim;
        if(next==Quake && (id==1 || id==5))end=transform.position;
        if(next==Rush)
        {
            float reach=id==6 ? 17 : id==0 ? 4 : 6;
            end=transform.position+face*Mathf.Min(distance+2.9f,reach);
            if(id!=0)
            {
                // Clip along the aimed ray to preserve telegraph and direction.
                Vector3 rel=transform.position-home;
                float dot=Vector3.Dot(rel,face);
                float rad=id==6 ? 8.1f : 4.15f;
                float limit=-dot+Mathf.Sqrt(Mathf.Max(0,dot*dot+rad*rad-rel.sqrMagnitude));
                end=transform.position+face*Mathf.Max(0,Mathf.Min(limit,Vector3.Distance(end,transform.position)));
            }
        }
        if(next==Rush && (id==1 || id==5))end=Grounded(end);
        if(next==Rush && (id==1 || id==5 || id==3) && (end-transform.position).sqrMagnitude<.36f)
        {
            next=distance<Range() ? Arc : Spore;
            end=next==Spore?aim:transform.position;
            wind=(next==Spore?1.55f:1.21f)*(q.assist?1.3f:1f);
        }
        if(next==Rush && (id==1 || id==5))face=(end-transform.position).normalized;
        beat++; Plan(next,end,face,wind);
    }

    // Ownership remains valid if this client stays at the quay. Keep the
    // hidden grove asleep and expose only the local collision patch for
    // the synchronous trace. Nothing is rendered and no triggers are copied.
    private Vector3 Grounded(Vector3 goal)
    {
        bool remote=!q.grove.gameObject.activeInHierarchy && Utilities.IsValid(footing);
        if(remote)footing.SetActive(true);
        Vector3 result=TraceFoot(goal);
        if(remote)footing.SetActive(false);
        return result;
    }
    private Vector3 TraceFoot(Vector3 goal)
    {
        Vector3 step=Vector3.ClampMagnitude(goal-home,4.12f);
        if(id==1)step.z=Mathf.Min(3.14f,step.z);
        if(id==5)step.x=Mathf.Max(-1.81f,step.x);
        Vector3 start=transform.position, delta=home+step-start;
        float length=delta.magnitude;
        if(length<.01f)return start;
        RaycastHit hit;
        Vector3 flank=Vector3.Cross(Vector3.up,delta.normalized)*.36f;
        for(int i=-1;i<=1;i++)
        {
            Vector3 p=start+Vector3.up*.52f+flank*i;
            if(Physics.Raycast(p,delta.normalized,out hit,length+.46f,1,QueryTriggerInteraction.Ignore))
                length=Mathf.Max(0,hit.distance-.46f);
        }
        Vector3 landing=start+delta.normalized*length;
        if(!Physics.Raycast(landing+Vector3.up*.61f,Vector3.down,out hit,1.04f,1,QueryTriggerInteraction.Ignore))return start;
        return landing;
    }
    private Vector3 Pod(int side) { return to+Vector3.Cross(Vector3.up,axis)*(2.15f*side); }
    private float Range() { return id==6 ? 5.25f : id==3 || id==0 ? 4f : 2.55f; }
    private float Radius() { return move==FanSeed ? .91f : move==Brambles ? 3.65f : move==Spore ? 1.27f : id==6 ? 3.17f : 2.5f; }
    private float Width() { return id==6 ? 1.46f : 1.12f; }

    private bool InDanger(Vector3 feet)
    {
        if(Mathf.Abs(home.y-feet.y)>2.1f) return false;
        feet.y=home.y;
        Vector3 delta=feet-from;
        if(move==Arc) return delta.sqrMagnitude<=Range()*Range() &&
            (delta.sqrMagnitude<=.25f || Vector3.Dot(delta.normalized,axis)>=.34202f);
        if(move==Rush) return SegmentDistance(feet)<=Width();
        if((move==Spore || move==FanSeed) && id==4 && q.cover) return false;
        if(move==Brambles)return delta.magnitude>=1.35f && delta.magnitude<=Radius();
        if(move==FanSeed)return Vector3.Distance(to,feet)<=Radius() ||
            Vector3.Distance(Pod(-1),feet)<=Radius() || Vector3.Distance(Pod(1),feet)<=Radius();
        return (move==Spore || move==Quake) && Vector3.Distance(to,feet)<=Radius();
    }

    private void Contact(Vector3 feet)
    {
        if(touched==serial || age<0 || age>.32f || !Attacking()) return;
        touched=serial;
        if(id==0 ? !q.training : (!q.playing || q.dead || !q.Eligible(Networking.LocalPlayer.playerId,id))) return;
        if(!InDanger(feet)) return;
        int power=id==6 ? (move==Arc ? 21 : 28) : id==3 ? 19 : id==0 ? 0 : 12;
        int result=q.blade.Receive(from,StagPower(power),Unblockable(),move==Rush || Unblockable(),age);
        if(result==2) Strike(0,36,false);
    }

    private void Update()
    {
        if(!Utilities.IsValid(Networking.LocalPlayer)) return;
        if(!wasActive && Time.time<restUntil) return;
        if(watching && id>0 && life<=0 && q.inForest && q.playing && !q.lightFX && Current())
            q.blade.Echo(Center(),1,id==6?30:14,true);
        bool active=q.Active(id);
        bool statue=(id==6 && q.cleared) || (id==0 && !active);
        if(!active || statue)
        {
            if(wasActive || watching || rig.activeSelf!=statue)
            {
                rig.SetActive(statue);
                panel.gameObject.SetActive(false);
                Quiet();
                if(statue)
                {
                    transform.position=home;
                    transform.rotation=Quaternion.Euler(0,180,0);
                    trunk.localPosition=startTrunk;
                    trunk.localRotation=Quaternion.Euler(id==6?14:0,0,0);
                    head.localPosition=restHead;
                    head.localRotation=Quaternion.Euler(id==6?32:0,0,0);
                    heart.localScale=Vector3.one*.72f;
                    for(int i=0;i<limbs.Length;i++) limbs[i].localRotation=Quaternion.identity;
                }
                watching=false;
            }
            wasActive=false; restUntil=Time.time+.22f; return;
        }
        bool own=Authority();
        // Quest and enemy ownership can migrate independently. The enemy owner
        // catches up after receiving Quest, never rolling back a newer snapshot.
        int expected=q.Round(id);
        if(own && (!ready || roundId<expected)) ResetFight();
        wasActive=true;
        if(!ready || roundId!=expected || life<=0)
        {
            if(watching || rig.activeSelf) { rig.SetActive(false); panel.gameObject.SetActive(false); Quiet(); }
            watching=false; return;
        }
        Vector3 local=Networking.LocalPlayer.GetPosition();
        bool visible=(id==0 || q.inForest && q.playing) && (home-local).sqrMagnitude<noticeRange*noticeRange;
        if(visible!=watching || rig.activeSelf!=visible)
        {
            rig.SetActive(visible); panel.gameObject.SetActive(visible);
            if(!visible) Quiet();
            watching=visible;
        }
        clock=Networking.GetServerTimeInSeconds();
        age=(float)DawnClock.Delta(clock,deadline);
        if(!visible && !own) return;
        float fraction=Mathf.Clamp01(1+age/Mathf.Max(.01f,prep));
        if(move==Step) transform.position=Vector3.Lerp(from,to,fraction);
        else if(move==Rush && id!=0) transform.position=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,Mathf.Clamp01((age+.115f)/.31f)));
        else transform.position=from;
        if(axis.sqrMagnitude>.001f) transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(axis),
            Time.deltaTime*(id==5 ? 110 : 420));
        if(visible)
        {
            ShowMove(fraction);
            Animate(fraction,local);
            Contact(local);
        }
        if(own && life>0) { Collision(); Decide(); }
    }


    private void Quiet()
    {
        for(int i=0;i<warnings.Length;i++) warnings[i].gameObject.SetActive(false);
        if(id==2 || id==4)for(int i=0;i<2;i++)
        {
            seeds[i].gameObject.SetActive(false);splashes[i].gameObject.SetActive(false);
        }
        flare.gameObject.SetActive(false); bolt.gameObject.SetActive(false);
        slam.gameObject.SetActive(false); twin.gameObject.SetActive(false); shown=-1;
    }

    private void ShowMove(float t)
    {
        bool attack=Attacking();
        int index=move==Arc ? 0 : move==Rush ? 1 : move==Brambles ? 3 : 2;
        if(shown!=serial)
        {
            Quiet(); shown=serial;
            if(attack && age<0)
            {
                int form=index;
                Transform line=warnings[form];
                Vector3 point=form==2 ? to : from;
                line.position=point+Vector3.up*.049f;
                line.rotation=Quaternion.LookRotation(axis);
                line.localScale=form==0 ? Vector3.one*Range() :
                    form==1 ? new Vector3(Width(),1,Mathf.Max(.15f,Vector3.Distance(to,from))) :
                    Vector3.one*Radius();
                line.gameObject.SetActive(true);
                twin.gameObject.SetActive(follow);
                if(move==FanSeed)for(int i=0;i<2;i++)
                {
                    Transform w=warnings[i+3];
                    w.localScale=Vector3.one*Radius();
                    w.gameObject.SetActive(true);seeds[i].gameObject.SetActive(true);
                }
                voice.PlayOneShot(sounds[Unblockable() ? 1 : 0],.65f);
            }
            else if(Broken())
            {
                voice.PlayOneShot(sounds[3],.83f);
                if(id>0 && !q.lightFX)q.blade.Echo(id==6?heart.position:Center(),1,id==6?24:12,false);
            }
        }
        if(!attack) return;
        if(age<0)
        {
            // The actor continues turning during wind-up. Keep the decal on
            // its committed world socket even if the actor has turned 180°.
            if(id>0 && id<6)
                warnings[index].SetPositionAndRotation((index==2?to:from)+Vector3.up*.049f,Quaternion.LookRotation(axis));
            float scale=1.42f-.42f*t;
            timers[index].localScale=move==Rush ? new Vector3(scale,1,1) : Vector3.one*scale;
            if(move==FanSeed)
            {
                for(int i=0;i<2;i++)
                {
                    Vector3 landing=Pod(i*2-1);
                    warnings[3+i].position=landing+Vector3.up*.049f;
                    timers[3+i].localScale=Vector3.one*scale;
                    seeds[i].position=Vector3.Lerp(from+Vector3.up*1.2f,landing+Vector3.up*.38f,t)
                        +Vector3.up*Mathf.Sin(t*Mathf.PI)*1.19f;
                    seeds[i].Rotate(0,Time.deltaTime*280,0);
                }
            }
            if(move==Spore || move==FanSeed)
            {
                bolt.gameObject.SetActive(true);
                bolt.position=Vector3.Lerp(from+Vector3.up*1.2f,to+Vector3.up*.38f,t)
                    +Vector3.up*Mathf.Sin(t*Mathf.PI)*1.58f;
                bolt.Rotate(0,Time.deltaTime*230,0);
            }
            if(age>-(id!=0 && q.assist ? .26f : .16f))
            {
                flare.gameObject.SetActive(true);
                flare.localScale=Vector3.one*(.8f+Mathf.Sin((age+.2f)*15)*.44f);
                if(started!=serial) { started=serial; voice.PlayOneShot(sounds[0],.77f); }
            }
        }
        else if(age<.4f)
        {
            if(sounded!=serial)
            {
                sounded=serial; voice.PlayOneShot(sounds[2],.56f);
                warnings[index].gameObject.SetActive(false);
                if(move==FanSeed)for(int i=0;i<2;i++)
                {
                    warnings[i+3].gameObject.SetActive(false);seeds[i].gameObject.SetActive(false);
                    splashes[i].position=Pod(i*2-1)+Vector3.up*.065f;
                    splashes[i].gameObject.SetActive(true);
                }
                flare.gameObject.SetActive(false); twin.gameObject.SetActive(false);
                bolt.gameObject.SetActive(false); slam.gameObject.SetActive(true);
                slam.position=(move==Arc ? from+axis*Range()*.59f : to)+Vector3.up*.065f;
                if(id>0 && !q.lightFX)q.blade.Echo(slam.position,1,id==6?19:7,false);
            }
            float u=age/.4f, r=(Unblockable() || move==FanSeed ? Radius() : 1.38f)*Mathf.Sqrt(u);
            if(move==Brambles)r=Mathf.Lerp(2.08f,Radius(),Mathf.Sqrt(u));
            slam.localScale=new Vector3(r,Mathf.Sin(u*Mathf.PI)*1.1f,r);
            if(move==FanSeed)for(int i=0;i<2;i++)splashes[i].localScale=slam.localScale;
        }
        else if(slam.gameObject.activeSelf || warnings[index].gameObject.activeSelf)
        {
            Quiet(); shown=serial;
        }
    }

    private Quaternion SwordArm(float pitch,float t)
    {
        var pose=Quaternion.Euler(pitch,0,0);
        if(!Attacking())return pose;
        // Restore the unmodified cut before the parry cue and throughout
        // the whole contact interval. Relax only once that interval closes.
        float turn=Mathf.SmoothStep(0,1,t/.54f);
        turn*=1-Mathf.SmoothStep(0,1,(age-.33f)/.36f);
        return pose*Quaternion.Euler(0,CarryAngle*turn,0);
    }
    private void Animate(float t,Vector3 local)
    {
        if(lastLife>life) recoil=1;
        lastLife=life;
        recoil=Mathf.Max(0,recoil-Time.deltaTime*4.4f);
        bool topple=Broken();
        float sway=0, rise=0, bow=0;
        float idle=Mathf.Sin(Time.time*2.45f+id);
        float release=age<=0 ? 0 : Mathf.Clamp01(age/.32f);
        float tension=Mathf.Sin(t*1.57f)*(1-release);
        if(move==Arc)
        {
            sway=age<0 ? tension : -Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.57f));
            bow=8*release;
            if(id==6)
            {
                // Recover before the next normal or chained swing. Leaving the
                // neck extended here would snap it back on the next move.
                float settle=follow ? (age-.19f)/.23f : (age-.34f)/.49f;
                bow*=1f-Mathf.SmoothStep(0f,1f,settle);
            }
        }
        if(Unblockable())rise=tension;
        if(move==FanSeed || (move==Spore && (id==2 || id==4)))bow=-19*tension+12*Mathf.Sin(release*Mathf.PI);
        if(move==Brambles)sway=.59f*Mathf.Sin(t*6.28f)*(1-release);
        if(move==Rush) bow=tension*17;
        if(topple) bow=24*Mathf.Clamp01(Mathf.Min(t*15,-age*3));
        float walk=move==Step ? Mathf.Sin(Time.time*11) : 0;
        bool dancer=id==1 || id==3 || id==7;
        float stride=move==Step ? Mathf.Sin(t*Mathf.PI*4) : 0;
        if(dancer)
        {
            float split=move==Rush ? tension*28f:0;
            shins[0].localRotation=Quaternion.Euler(-stride*32+split+rise*13,0,-5*stride);
            shins[1].localRotation=Quaternion.Euler(stride*32-split-rise*13,0,5*stride);
        }
        if(id==2 || id==4)
        {
            float pulse=move==Spore || move==FanSeed ? tension : 0;
            tuft.localRotation=Quaternion.Euler(0,Time.time*42f+180*pulse,0);
            tuft.localScale=Vector3.one*(1+.14f*idle+pulse*.67f);
            head.localScale=new Vector3(1+pulse*.133f,1-.149f*pulse,1+.086f*pulse);
        }
        if(id==5)tuft.localRotation=Quaternion.Euler(-9+rise*55,idle*27+sway*31,0);
        float lean=id==6 && topple ? Mathf.SmoothStep(0f,1f,bow/24f):0f;
        // Sit back on the hind legs. Keep the lamp near the target height
        // so a player at melee range can see it over the raised forelegs.
        float dip=topple ? (id==6?.113f*lean:.28f):0f;
        trunk.localPosition=startTrunk+Vector3.up*(.023f*idle+.29f*rise+.041f*Mathf.Abs(walk)-dip)
            -Vector3.forward*(.766f*lean);
        float pitchBack=bow*.65f-29.8f*lean;
        trunk.localRotation=Quaternion.Euler(-rise*24+pitchBack-recoil*(11-7*lean),sway*25,-sway*7);
        if(id==6)
        {
            // Fold the stag's neck to the side during the existing opening.
            // The targeting and damage tests still use the original fixed Center().
            // Pull the leading antler aside as the stag lowers its head.
            // Keep the muzzle clear of the chest light at sword range.
            float lead=move==Rush ? tension : 0;
            float tuck=move==Arc ? bow*.125f : lead;
            head.localPosition=restHead+new Vector3(.381f*lean+.219f*lead,
                .008f*lean+.13f*tuck,-.216f*lean-.175f*tuck);
            head.localRotation=Quaternion.Euler(bow*(1-.43f*lean)-idle*3-8f*tuck,
                sway*18+lean*68+lead*25,-sway*18+lean*14+lead*11);
        }
        else head.localRotation=Quaternion.Euler(bow-idle*3,sway*18,-sway*18);
        heart.localScale=Vector3.one*(1+.105f*Mathf.Sin(Time.time*5)+(topple ? .62f-.362f*lean : 0));
        for(int i=0;i<limbs.Length;i++)
        {
            float sign=(i==0 || i==3) ? -1 : 1;
            float pitch=walk*sign*25;
            if(id==6)
                pitch+=i<2 ? -rise*65+33*lean : rise*18+51*lean;
            else if(id!=5) pitch+=-rise*95+(i==0 ? -1 : .36f)*sway*77+idle*4;
            limbs[i].localRotation=dancer && i==0 ? SwordArm(pitch,t) : Quaternion.Euler(pitch,0,0);
        }
        panel.position=transform.position+Vector3.up*(id==6 ? 3.39f : id==3 ? 3.82f : id==5 ? 1.84f : dancer?2.41f:2.06f);
        Vector3 dir=local-panel.position; dir.y=0;
        if(dir.sqrMagnitude>.01f) panel.rotation=Quaternion.LookRotation(dir);
        healthBar.localScale=new Vector3(Mathf.Max(.001f,(float)life/maximum),1,1);
        poiseBar.localScale=new Vector3(Mathf.Max(.001f,(float)poise/resistance),1,1);
    }
}


