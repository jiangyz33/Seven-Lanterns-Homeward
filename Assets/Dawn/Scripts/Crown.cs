using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

// Four combat seats are shared by all six later regions. Only the active rig
// is visible. Motion is a function of the synchronized move and its deadline;
// the owner does not have to serialize a whole skeleton or stream transforms.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Crown : UdonSharpBehaviour
{
    public Quest q;
    public int id;
    public string[] titles;
    public int[] hpTable, stanceTable;
    public float[] heights;
    public Transform[] models, torso, heads, left, right, emblems, halos, skirts;
    public Transform[] surfaces, ticks, streaks, echoes;
    public Transform mirrorRing, glint, health, balance, gauge, shock, shot, lightning, fracture, tether;
    public AudioSource voice;
    public AudioClip[] notes;

    // The same numbers index the physical telegraphs and the contact tests.
    private const int Fan=0, Line=1, Circle=2, Wave=3, Heat=4, Cross=5, Mark=6,
        Thrust=7, Fire=8, Feint=9, Rest=10, Walk=11, Open=12, Bind=13, Wait=14;
    [UdonSynced] private int cycle, region, hp, cap, posture, stanceMax, move, beat, stroke;
    // Store the encounter's tier with its action and deadline. Late joiners
    // and a replacement owner see the same chain, damage and recovery.
    [UdonSynced] private int tier=1;
    [UdonSynced] private int landed, collisions, counters, hunter;
    [UdonSynced] private bool started, aid, granted;
    [UdonSynced] private double deadline, revealedUntil, slowUntil, alerted;
    [UdonSynced] private float duration;
    [UdonSynced] private Vector3 origin, target, heading, lastSpot;
    [UdonSynced] private int[] owners=new int[4], actions=new int[4], deflections=new int[4];

    private int index=-1, request, received=-1, drawn=-1, chimed=-1, lastHP, locked=-1;
    private float restCheck, searchAt, elapsed, flinch;
    private double clock;
    private bool visible, posed;
    private Vector3 baseTorso;
    private VRCPlayerApi me;
    
    // The boss owns attack order; Quest owns the two cooperative light puzzles.
    // Act and beat travel with the strike, its world-space anchors and deadline.
    [UdonSynced] private int act;
    private const int TideRing=15, Sails=16, Spokes=17, FallingLights=18, Sun=19;
    private int finalBoom=-1;
    public AudioClip[] finalNotes;
    public int FinalAct() { return region==7 && id==3 ? act : 0; }
    private bool Keeper() { return region==7 && id==3; }

    public bool AtLightGate(int percent)
    {
        return Fresh() && Keeper() && hp>0 && hp<=DamageFloor(percent);
    }
    private void NewAct(int stage)
    {
        act=stage; beat=0; posture=stanceMax; counters=0;
        searchAt=0; granted=false;
        // Give the centre of the deck back to the keeper between movements.
        // Keep pressure on melee players without dragging them across the arena.
        Vector3 rest=Anchor(7)+Vector3.ClampMagnitude(transform.position-Anchor(7),3.1f);
        if((rest-transform.position).sqrMagnitude>.16f)SetPlan(Walk,rest,heading,.92f);
        else SetPlan(Rest,transform.position,heading,.55f);
    }

    private int Passage(int stage,int turn)
    {
        // Early patterns teach each safe zone before the finale recombines them.
        int k=turn%6;
        if(stage==0)return k==0 ? FallingLights : k==1 ? Thrust : k==2 ? Fan :
                            k==3 ? Line : k==4 ? Thrust : Fire;
        if(stage==1)return k==0 ? TideRing : k==1 ? Line : k==2 ? Fan :
                            k==3 ? FallingLights : k==4 ? Wave : Thrust;
        if(stage==2)return k==0 ? Sails : k==1 ? Thrust : k==2 ? Cross :
                            k==3 ? TideRing : k==4 ? FallingLights : Line;
        if(stage==3)return k==0 ? Spokes : k==1 ? FallingLights : k==2 ? Sails :
                            k==3 ? Line : k==4 ? Spokes : Cross;
        return k==0 ? Sun : k==1 ? Sails : k==2 ? Thrust :
               k==3 ? Spokes : k==4 ? FallingLights : Line;
    }

    private float KeeperWind(int next)
    {
        if(next==Sun)return 2.15f;
        if(next==FallingLights)return act==0?1.67f:1.41f;
        if(next==TideRing)return 1.78f;
        if(next==Sails)return 1.39f;
        if(next==Spokes)return 1.56f;
        if(next==Fan)return 1.79f;
        if(next==Wave)return 1.83f;
        if(next==Thrust && act>=2)return .95f;
        return act>=3?1.04f:1.16f;
    }

    private bool InFinalZone(Vector3 feet)
    {
        Vector3 delta=feet-origin;
        float f=Vector3.Dot(delta,heading);
        float x=Mathf.Abs(Vector3.Cross(heading,delta).y);
        float radius=delta.magnitude;
        if(move==TideRing)return radius>=2.65f && radius<=6.6f;
        if(move==Sails)return Mathf.Abs(f)<=12f && (x<=.94f || Mathf.Abs(x-3.6f)<=.94f);
        if(move==Spokes)
        {
            float angle=Mathf.Atan2(x,Mathf.Abs(f))*Mathf.Rad2Deg;
            return radius<=11f && (angle<=14f || Mathf.Abs(angle-60f)<=14f);
        }
        if(move==FallingLights)
        {
            delta=feet-target;
            f=Vector3.Dot(delta,heading);
            x=Mathf.Abs(Vector3.Cross(heading,delta).y);
            float nearest=Mathf.Min(x,Mathf.Abs(x-3.6f));
            return f*f+nearest*nearest<=1.75f*1.75f;
        }
        return move==Sun && radius<=14f;
    }

    private void FinalCue()
    {
        if(elapsed<0 && elapsed>-(aid?.26f:.16f))
        {
            if(chimed!=stroke)
            {
                chimed=stroke;
                voice.PlayOneShot(notes[6],move==Sun?1f:.67f);
            }
            if(move==Sun)
            {
                if(!glint.gameObject.activeSelf)glint.gameObject.SetActive(true);
                glint.position=Center()+Vector3.up*.24f+heading*1.12f;
                glint.rotation=Quaternion.LookRotation(heading);
                glint.localScale=Vector3.one*1.36f;
            }
        }
        if(elapsed>=0 && elapsed<.48f && finalBoom!=stroke)
        {
            finalBoom=stroke;
            glint.gameObject.SetActive(false);
            voice.PlayOneShot(notes[7],.67f);
            voice.PlayOneShot(finalNotes[5],move==Sun?.97f:.52f);
            if(!q.lightFX)
            {
                Vector3 p=move==FallingLights?target+Vector3.up*.19f:Center();
                q.blade.Echo(p,7,move==Sun?36:21,false);
                if(move==FallingLights)
                {
                    Vector3 across=Vector3.Cross(Vector3.up,heading)*3.6f;
                    q.blade.Echo(p+across,7,13,false);
                    q.blade.Echo(p-across,7,13,false);
                }
            }
        }
    }

    private bool Fresh()
    {
        return started && region==q.chapter && cycle==q.Round(8+id);
    }
    public bool Slain() { return Fresh() && (hp<=0 || (id==2 && q.v.Boost(id))); }
    public bool Available() { return Fresh() && hp>0 && q.v.Active(id) && !q.v.Ward(id); }
    public int LifePercent()
    {
        if(!Fresh() || cap<1) return 100;
        return hp<=0 ? 0 : Mathf.Max(1,hp*100/cap);
    }
    public Vector3 Center()
    {
        float y=index>=0 ? heights[index] : 1.25f;
        if(move==Open) y*=.78f;
        return transform.position+Vector3.up*y;
    }
    public Vector3 Impact() { return Fresh() ? lastSpot : Vector3.zero; }
    public int Impacts() { return collisions; }
    public string Status()
    {
        if(!Fresh() || region<2 || region>7) return "";
        string msg=q.L(titles[region-2])+"  "+hp+"/"+cap+q.L("  架势 ")+posture;
        if(hp<=0)return q.L(titles[region-2])+q.L("  ·  已解封");
        if(move==Wait || q.v.Ward(id)) return msg+q.L("   解开灯印");
        if(move==Open) return msg+q.L("   ◆ 灯核暴露");
        if(move==Bind) return msg+q.L("   凝结");
        if(elapsed<0)
        {
            if(LinkedBlow())msg+=q.L("   连招");
            if(move==TideRing)return msg+q.L("   逆潮环 · 进内圈或退远");
            if(move==Sails)return msg+q.L("   千帆斩 · 走入空隙");
            if(move==Spokes)return msg+q.L("   六道日轮 · 闪向暗面");
            if(move==FallingLights)return msg+q.L("   群灯坠 · 离开三圈");
            if(move==Sun)return msg+q.L("   归昼 · 正面弹反或化影");
            if(move==Feint) return msg+q.L("   单翼虚晃");
            if(move==Fan) return msg+(region==5?q.L("   镜斩 · 看实环"):q.L("   横扫 · 可弹"));
            if(move==Line) return msg+(region==2?q.L("   双翼俯冲 · 可弹"):q.L("   突进 · 横移"));
            if(move==Circle) return msg+(region==4?q.L("   重砸 · 引向冷却区"):q.L("   震地 · 闪避"));
            if(move==Mark) return msg+(region==6?q.L("   引雷 · 躲开落点"):q.L("   落点 · 离开圆圈"));
            if(move==Thrust) return msg+q.L("   刺击 · 侧闪或弹反");
            if(move==Cross) return msg+q.L("   交叉斩 · 避开双线");
            if(move==Heat) return msg+q.L("   炉火 · 离开扇区");
            if(move==Wave) return msg+q.L("   环浪 · 走缺口");
            if(move==Fire) return msg+(region==2?q.L("   风刃 · 可弹回"):q.L("   飞矢 · 可挡"));
        }
        return msg;
    }

    private bool AtPost(int c)
    {
        return id<2 && (c==2 || c==3) && c==q.chapter && q.v.Patrol(id);
    }
    private Vector3 Anchor(int c)
    {
        if(AtPost(c))
        {
            // The west galleries are at different elevations. The other
            // patrol guards the anvil from the open side of the gateway.
            if(id==1)return q.v.Origin(c)+new Vector3(-19.5f,c==2?3f:2.4f,45.25f);
            return q.v.Origin(c)+new Vector3(c==2?-1.55f:1.55f,0,60.25f);
        }
        return new Vector3((c-1)*180+(id==0 ? -3 : id==1 ? 3 : 0),0,id<2?14:id==2?35:90);
    }
    private bool PostTarget(Vector3 feet,Vector3 post)
    {
        // Do not project a gallery telegraph onto the deck below it, or
        // pursue a player into the sanctuary through the forge gate.
        if(id==1)return Mathf.Abs(feet.y-post.y)<.6f;
        return feet.z>=53f && feet.z<63f;
    }
    private int HealthFor(int vitality,int count)
    {
        float extra=id==3 ? .65f : id==2 ? .39f : .14f;
        return Mathf.RoundToInt(vitality*(1+Mathf.Max(0,count-1)*extra));
    }
    private int CombatTier(int chapter,int seat,int choice)
    {
        // The tower keeps its authored pattern and its old assist toggle.
        if(seat!=3 || chapter==6 || choice<0 || choice>4)return 1;
        return choice;
    }
    private int BossLife(int amount)
    {
        if(tier==1)return amount;
        int percent=tier==0?90:100+4*(tier-1);
        return Mathf.Max(1,(amount*percent+50)/100);
    }
    private int BlowDamage(int amount)
    {
        // The existing assisted damage reduction is applied by Blade.Receive.
        return tier<=1 ? amount : (amount*(100+4*(tier-1))+50)/100;
    }
    private int RevealedPower(int power,int weapon)
    {
        return id==3 && region>=2 && region<=7 && region!=6 && weapon==4 ?
            power*21/20 : power+power/4;
    }
    private bool Owner() { return Networking.IsOwner(gameObject); }

    public void NewRound()
    {
        if(!Owner() || q.chapter<2 || q.chapter>7) return;
        int round=q.Round(8+id);
        if(started && round<=cycle) return;
        region=q.chapter; cycle=round; started=true; act=0; beat=0; counters=0; hunter=0; alerted=0;
        stanceMax=stanceTable[region-2];
        tier=CombatTier(region,id,q.difficulty);
        cap=BossLife(HealthFor(hpTable[region-2],q.Count())); hp=cap; posture=stanceMax;
        for(int i=0;i<4;i++){owners[i]=0; actions[i]=0; deflections[i]=-1;}
        aid=q.assist; granted=false; searchAt=0; revealedUntil=0; slowUntil=0;
        lastSpot=Vector3.zero;
        clock=Networking.GetServerTimeInSeconds();
        transform.position=Anchor(region);
        SetPlan(Rest,transform.position,Vector3.back,.86f);
    }

    // Called by the builder for region previews as well as by the local presenter.
    public void DisplayForm(int c)
    {
        ReleaseForm();
        int next=c-2;
        for(int k=0;k<6;k++) models[k].gameObject.SetActive(k==next);
        HideEffects(); gauge.gameObject.SetActive(false);
        visible=next>=0 && next<6;
        index=visible?next:-1;
        if(!visible)return;
        baseTorso=Vector3.up*heights[index];
        transform.position=Anchor(c); transform.rotation=Quaternion.Euler(0,180,0);
        PoseRest();
    }

    private void PoseRest()
    {
        torso[index].localPosition=baseTorso;
        torso[index].localRotation=Quaternion.identity;
        heads[index].localRotation=Quaternion.identity;
        left[index].localRotation=Quaternion.identity;
        right[index].localRotation=Quaternion.identity;
        halos[index].localRotation=Quaternion.identity;
        skirts[index].localRotation=Quaternion.identity;
        emblems[index].localScale=Vector3.one;
    }

    public void Strike(int damage,int stagger,bool skill)
    {
        if(!Available()) return;
        int weapon=q.blade.weapon;
        request++;
        if(Owner()) Resolve(Networking.LocalPlayer,damage,stagger,skill,weapon,stroke,cycle,request);
        else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Land),damage,stagger,skill,weapon,stroke,cycle,request);
    }

    [NetworkCallable(maxEventsPerSecond: 18)]
    public void Land(int damage,int stagger,bool skill,int weapon,int attack,int round,int sequence)
    {
        if(Owner()) Resolve(NetworkCalling.CallingPlayer,damage,stagger,skill,weapon,attack,round,sequence);
    }

    private bool Parryable(int kind)
    {
        return kind==Fan || kind==Line || kind==Thrust || kind==Cross || kind==Fire || kind==Sun;
    }

    private int DamageFloor(int threshold)
    {
        if(threshold<=0) return 0;
        return Mathf.Max(1,cap*threshold/100);
    }

    private void Resolve(VRCPlayerApi sender,int damage,int stagger,bool skill,int weapon,int attack,int round,int sequence)
    {
        if(!Utilities.IsValid(sender) || !Available() || round!=cycle || sequence<=0) return;
        int pid=sender.playerId;
        if(!q.Eligible(pid,id+8)) return;
        int slot=-1;
        for(int i=0;i<4;i++) if(q.ids[i]==pid) slot=i;
        if(slot<0) return;
        bool same=owners[slot]==pid;
        if(same && sequence<=actions[slot])return;
        Vector3 relative=sender.GetPosition()-transform.position;
        if(relative.sqrMagnitude>729f) return;
        clock=Networking.GetServerTimeInSeconds();
        bool parry=damage==0 && stagger>0;
        if(parry)
        {
            if(attack!=stroke || !Parryable(move) || (same && deflections[slot]==stroke)) return;
            double lag=DawnClock.Delta(clock,deadline);
            if(lag<-.12 || lag>.87) return;
            deflections[slot]=stroke; stagger=36;
        }
        else if(damage<=0)return;
        owners[slot]=pid;actions[slot]=sequence;
        bool elite=id>=2, boss=id==3;
        bool front=Vector3.Dot(relative.normalized,transform.forward)>.48f;
        bool special=skill && !parry;
        if(special && weapon==4) revealedUntil=DawnClock.After(clock,5.2);
        if(special && weapon==2)slowUntil=DawnClock.After(clock,4.5);
        if(!parry)
        {
            hunter=pid; alerted=DawnClock.After(clock,11); searchAt=0;
            int power=Mathf.Clamp(damage,1,128);
            if(move==Open) power+=power/2;
            else if(DawnClock.Active(clock,revealedUntil)) power=RevealedPower(power,weapon);
            else if(Armoured() && front && !special) power=Mathf.Max(1,power/2);
            else if(boss) power=Mathf.Max(1,power*4/5);
            // A conductor visibly shields its companion until it is dispatched.
            if((region==6 || region==7) && id==0 && q.v.foes[1].Available())power=Mathf.Max(1,power/2);
            int floor=region==7 && boss ? DamageFloor(q.v.GuardedThreshold()) : 0;
            hp=Mathf.Max(0,Mathf.Max(Mathf.Min(hp,floor),hp-power));
            if(hp==0){ SetPlan(Rest,transform.position,heading,1); return; }
            if(floor>0 && hp<=floor){ SetPlan(Wait,transform.position,heading,1); return; }
            if(Keeper())
            {
                if(act==0 && hp<=DamageFloor(80)){NewAct(1);return;}
                if(act==2 && hp<=DamageFloor(40)){NewAct(3);return;}
            }
        }

        if(move==Open || move==Wait){RequestSerialization(); return;}
        posture=Mathf.Max(0,posture-Mathf.Clamp(stagger,0,120));
        if(elite)
        {
            if(region==2 && ((parry && move==Fire) || (special && weapon==1))) counters++;
            if(region==3 && ((special && weapon==2) || (move==Wave && relative.magnitude<4f && skill))) counters++;
            if(region==4 && ((special && weapon==3) || (parry && move==Fan))) counters++;
            if(region==5 && (parry || (special && weapon==4))) counters++;
            if(region==6 && parry && (move==Thrust || move==Line)) counters++;
            if(region==7 && parry) counters++;
            if(counters>=(Keeper()?3:2)) posture=0;
        }
        if(posture==0)
        {
            // The new casts bank a posture break until impact. Attacks still
            // deal normal damage and can advance the phase or finish the fight.
            if(Keeper() && move>=TideRing && DawnClock.Delta(clock,deadline)<.28)
            {
                RequestSerialization();return;
            }
            float wait=boss ? 5f : elite ? 3.72f : 1.91f;
            if(Keeper())wait=counters>=3?3.45f:2.72f;
            else if(counters>=2) wait+=1.25f;
            counters=0;
            SetPlan(Open,transform.position,heading,wait); return;
        }
        if(!elite && special && (weapon==0 || weapon==2) && move!=Bind)
        {
            SetPlan(Bind,transform.position,heading,1.68f); return;
        }
        RequestSerialization();
    }

    private bool Armoured()
    {
        return region==4 || (id==0 && (region==2 || region==3 || region==6 || region==7)) ||
            (id==2 && (region==2 || region==7));
    }

    private void SetPlan(int next,Vector3 endpoint,Vector3 look,float seconds)
    {
        Plan(next,endpoint,look,seconds);
        RequestSerialization();
    }

    private void Plan(int next,Vector3 endpoint,Vector3 look,float seconds)
    {
        move=next; origin=transform.position; target=endpoint;
        heading=look.sqrMagnitude<.0001f ? Vector3.back : look.normalized;
        duration=seconds; deadline=DawnClock.After(clock,seconds); elapsed=-seconds; stroke++;
    }

    private VRCPlayerApi Focus()
    {
        VRCPlayerApi result=null;
        float best=29f;
        Vector3 post=Anchor(region);
        bool patrol=AtPost(region);
        for(int i=0;i<4;i++)
        {
            int pid=q.ids[(i+beat)%4];
            if(pid<=0 || !q.Eligible(pid,8+id))continue;
            VRCPlayerApi p=VRCPlayerApi.GetPlayerById(pid);
            if(!Utilities.IsValid(p))continue;
            Vector3 feet=p.GetPosition();
            Vector3 rel=feet-post;
            if(patrol&&!PostTarget(feet,post))continue;
            if(Mathf.Abs(rel.y)>3.4f)continue;
            if(pid==hunter && DawnClock.Active(clock,alerted) && (transform.position-feet).sqrMagnitude<=729f)return p;
            if(rel.magnitude>(id>=2?13f:10f))continue;
            if(id==3 && beat%2==0)return p;
            float d=(transform.position-feet).magnitude;
            if(d<best){result=p;best=d;}
        }
        return result;
    }

    // Phase two uses distinct sequences, not a global speed multiplier.
    private int Pattern(int c,int seat,int turn,bool second)
    {
        if(c==2 || c==3)
        {
            int k=turn%4;
            if(seat==0)
            {
                if(c==2)return k==0?Fan:k==1?Thrust:k==2?Line:second?Fire:Fan;
                return k==0?Fan:k==1?Line:k==2?Circle:Thrust;
            }
            if(seat==1)
            {
                if(c==2)return k==0?Fire:k==1?Mark:k==2?Thrust:second?Fan:Fire;
                return k==0?Mark:k==1?Thrust:k==2?Fire:second?Circle:Mark;
            }
            if(seat==2 && c==3)return k==0?Thrust:k==1?Fan:k==2?Mark:Circle;
            if(seat==2 && c==2 && second && k==1)return Thrust;
        }
        if(seat==0)
        {
            if(c==3 || c==5) return turn%2==0 ? Fan : Line;
            if(c==4) return Circle;
            if(c==6) return Thrust;
            return turn%3==2 ? Line : Fan;
        }
        if(seat==1)
        {
            if(c==3 || c==6)return Mark;
            return c==5 ? Line : turn%2==0 ? Fire : Mark;
        }
        if(seat==2)
        {
            if(c==2) return turn%3==0 ? Line : turn%3==1 ? Fan : Mark;
            if(c==3) return turn%4==3 ? Circle : Thrust;
            if(c==4) return turn%3==0 ? Fan : Circle;
            if(c==5) return turn%3==0 ? Cross : Fan;
            if(c==6) return turn%3==2 ? Line : Thrust;
            return turn%3==0 ? Fan : turn%3==1 ? Thrust : Fire;
        }
        if(c==2)
        {
            int k=turn%5;
            return k==0 || k==3 ? Fire : k==1 ? Feint : k==2 ? Line : second ? Cross : Fan;
        }
        if(c==3)
        {
            int k=turn%4;
            return k==0 ? Wave : k==1 ? Mark : k==2 ? Thrust : second ? Mark : Circle;
        }
        if(c==4)
        {
            int k=turn%(second?4:3);
            return k==0 ? Fan : k==1 ? Circle : k==2 ? Fire : Heat;
        }
        if(c==5)
        {
            int k=turn%4;
            return k<=1 ? Fan : k==2 ? Line : Cross;
        }
        if(c==6)
        {
            int k=turn%4;
            return k==0 ? Mark : k==1 ? Line : k==2 ? Mark : second ? Cross : Fan;
        }
        return Passage(act,turn);
    }

    // Each entry gets a distinct server deadline and uses the original move's
    // rig, footprint and contact test. A chain stops immediately on a break.
    private int EncounterPattern(int c,int seat,int turn,bool second)
    {
        if(seat!=3 || c==6 || tier==1)return Pattern(c,seat,turn,second);
        int k=turn%6;
        if(c==2)
        {
            // Unambiguous dives at the lowest setting. Higher tiers introduce
            // a return pass, crossing blades and a second false approach.
            if(tier==0)return k%3==0?Fire:k%3==1?Line:Fan;
            if(tier==2)return k==0?Fire:k==1?Feint:k<4?Line:k==4?Fan:second?Cross:Fire;
            if(tier==3)return k==0?Feint:k==1?Line:k==2?Cross:k==3?Fire:k==4?Line:second?Line:Fan;
            return k==0 || k==3?Feint:k==1 || k==4?Line:k==2?Cross:second?Cross:Fire;
        }
        if(c==3)
        {
            // Each well locks a fresh position. The second wave leaves its
            // gap on the opposite side of the new aim direction.
            if(tier==0)return k%3==0?Wave:k%3==1?Fire:Mark;
            if(tier==2)return k==0 || k==2?Wave:k==1 || k==4?Mark:k==3?Thrust:second?Mark:Circle;
            if(tier==3)return k==0 || k==3?Wave:k<3?Mark:k==4?Thrust:second?Cross:Circle;
            return k==0 || k==2?Wave:k==1 || k==4?Mark:k==3?Cross:second?Wave:Thrust;
        }
        if(c==4)
        {
            // Successive hammer impacts can be steered to separate valves.
            if(tier==0)return k%3==0?Fire:k%3==1?Circle:Fan;
            if(tier==2)return k==0?Fan:k<3?Circle:k==3?Heat:k==4?Fire:second?Heat:Fan;
            if(tier==3)return k==0 || k==3?Circle:k==1 || k==2?Heat:k==4?Fire:second?Heat:Fan;
            return k==0 || k==2 || k==4?Heat:k==1 || k==3?Circle:second?Cross:Fan;
        }
        if(c==5)
        {
            // The dancer can slip between reflections after each cross.
            if(tier==0)return k%3==0?Fan:k%3==1?Line:Cross;
            if(tier==2)return k==0 || k==4?Fan:k==1 || k==5?Cross:k==2?Line:second?Thrust:Fan;
            if(tier==3)return k==0 || k==3?Cross:k==1 || k==4?Line:k==2?Fan:second?Cross:Thrust;
            return k%2==0?Cross:k==1?Thrust:k==3?Line:second?Line:Fan;
        }
        // The five movements always begin with their signature technique.
        // Higher settings recall earlier acts without skipping the two wards.
        int opening=Passage(act,0);
        if(k==0)return opening;
        if(tier==0)return k==1 || k==4?Fire:k==2 || k==5?Thrust:Fan;
        int echo=Passage(Mathf.Max(0,act-1),0);
        if(tier==2)return k==2?echo:k==4?Cross:Passage(act,k);
        if(tier==3)return k==1?echo:k==2?Line:k==3?opening:k==4?Thrust:Cross;
        return k==1?echo:k==2?Thrust:k==3?Passage(Mathf.Max(0,act-2),0):k==4?opening:Line;
    }

    // A shorter pause leads into the next fully telegraphed attack. The
    // cue is attached to the current attack rather than to the next one.
    private bool LinkedBlow()
    {
        if(tier<2 || beat<1 || move==Feint || (move>Fire && move<TideRing))return false;
        int phase=(beat-1)%6;
        if(tier==2)return phase==(region==2?2:region==4 || region==7?1:0);
        if(tier==3)return phase==0 || phase==1 || phase==3;
        return phase!=2 && phase!=5;
    }
    private float TierWind(float wind,int kind)
    {
        if(tier<=1 || kind==Feint || kind==Sun)return wind;
        return Mathf.Max(.90f,wind*(1f-.03f*(tier-1)));
    }
    private float SideAngle(int kind)
    {
        if(kind==Heat)
        {
            if(tier==3)return beat%6==1?29:-29;
            if(tier==4)return (beat/2)%2==0?29:-29;
            return beat%8==3?29:-29;
        }
        if(region==3 && tier>=2)return beat%6==0?55:-55;
        return beat%8==0?55:-55;
    }
    private bool IsImpact(int kind)
    {
        return kind==Mark || kind==Circle || kind==Line || kind==Fire || kind==Thrust;
    }

    private float Recovery()
    {
        if(tier==0)return 1.30f;
        if(LinkedBlow())
        {
            if(region==5 && move==Cross)return .79f;
            return tier==2?.59f:tier==3?.51f:.45f;
        }
        if(Keeper())return move==Sun?1.12f:move>=TideRing?.74f:act>=2?.57f:.77f;
        if(move==Feint) return .18f;
        if(region==5 && id>=2 && move==Fan && beat%4==1) return .5f;
        if(region==6 && id==2 && move==Thrust) return .58f;
        return id==3 ? .98f : id==2 ? 1.25f : 1.72f;
    }

    private Vector3 Inside(Vector3 p)
    {
        Vector3 center=Anchor(region);
        Vector3 end=center+Vector3.ClampMagnitude(p-center,Keeper()?5.15f:id==3 ? 9.1f : id==2 ? 5.8f : 4.4f);
        if(id==0 && AtPost(region))end.z=Mathf.Clamp(end.z,55.5f,62.1f);
        return end;
    }

    private Vector3 ChargeStop()
    {
        // The blade continues through the entire telegraph. Only the ferryman's
        // body brakes short of the target, so a wall cannot trap a headset in it.
        if(!Keeper())return target;
        float step=Mathf.Max(0f,Vector3.Distance(target,origin)-4.25f);
        return Inside(origin+heading*step);
    }

    private void Think()
    {
        if(Time.time<searchAt || elapsed<0)return;
        if(Keeper() && move>=TideRing && elapsed>=.28f && posture==0)
        {
            float opening=counters>=3?3.45f:2.72f;
            counters=0;SetPlan(Open,transform.position,heading,opening);return;
        }
        if((move<=Feint || move>=TideRing) && elapsed<Recovery())return;
        if(move==Open) posture=stanceMax;
        VRCPlayerApi p=Focus();
        if(!Utilities.IsValid(p))
        {
            if(move!=Rest) SetPlan(Rest,transform.position,heading,.36f);
            searchAt=Time.time+.32f; return;
        }
        PlanAttack(p.GetPosition());
        RequestSerialization();
    }

    // Plan from the owner's sampled position before publishing the move.
    private void PlanAttack(Vector3 aim)
    {
        aim.y=origin.y;
        Vector3 v=aim-transform.position;
        float d=v.magnitude; Vector3 face=d<.01f ? Vector3.back : v.normalized;
        bool second=hp*2<=cap;
        int next=EncounterPattern(region,id,beat,second);
        if((region==2 || region==3) && id<3)
        {
            // Retreating from the bow or jellyfish changes its next tell.
            // Keep posted sentries on their ledges, even at knife range.
            if(id==1 && d<2.18f && next!=Mark)next=region==2 ? Fan : Circle;
            else if(id==1 && d>6.2f && next==Fan)next=Thrust;
            if(id==0 && d>5f && next==Fan && beat>0)next=region==2 ? Thrust : Fire;
            if(id==2 && d<2.05f && next==Mark)next=Fan;
        }
        bool turret=(id==3 && (region==3 || region==4)) || (id==1 && region!=5);
        bool close=next==Fan || (next==Circle && id==0);
        if(close && d>Reach()-.43f)
        {
            Vector3 destination=Inside(transform.position+face*Mathf.Min(4f,d-(Keeper()?2.75f:1.6f)));
            if(!turret && Vector3.Distance(destination,transform.position)>.35f)
            {
                Plan(Walk,destination,face,DawnClock.Active(clock,slowUntil) ? 1.55f : .95f);return;
            }
            next=id==3 ? Circle : Fire;
        }
        if(d>11 && (next==Line || next==Thrust || next==Cross || next==Heat || next==Wave)) next=Fire;
        float wind=next==Feint?.93f:next==Mark?1.34f:next==Heat?1.82f:next==Wave?1.85f:1.24f;
        if(id<3 && (region==2 || region==3) && next==Circle)wind=1.57f;
        if(Keeper())wind=KeeperWind(next);
        else if(region==7 && next==Fan && beat%5==1)wind=1.89f;
        if(region==5 && next==Fan && beat%4==1)wind=1.03f;
        wind=TierWind(wind,next);
        if(aid)wind*=1.3f;
        if(DawnClock.Active(clock,slowUntil))wind*=1.17f;
        Vector3 end=aim;
        if(next==Line)end=Keeper()?aim+face*1.7f:Inside(aim+face*1.7f);
        if(next==Thrust)
        {
            float distance=Mathf.Clamp(d+1.8f,4,12);
            end=transform.position+face*distance;
        }
        if(next==Wave || next==Heat || next==Fan || next==Cross || next==Feint || (next>=TideRing && next!=FallingLights))
            end=transform.position;
        if(next==Wave || next==Heat)face=Quaternion.Euler(0,SideAngle(next),0)*face;
        if(next==Circle && (id==0 && region==4 || id<2 && region==3))end=transform.position;
        beat++;
        Plan(next,end,face,wind);
    }


    // The shared outline is expressed in metres. Local +Z is the aimed axis;
    // a telegraph that misses the player must not consume an evade charge.
    private float Reach() { return id==3 ? 5.65f : id==2 ? 4.2f : 3.05f; }
    private float Width() { return move==Thrust ? .85f : id==3 ? 1.24f : .95f; }
    private float Blast() { return move==Fire ? 1.49f : move==Mark ? 2.16f : id==3 ? 3.19f : 2.56f; }
    private bool InZone(Vector3 feet)
    {
        if(Mathf.Abs(feet.y-origin.y)>2.75f)return false;
        if(AtPost(region) && !PostTarget(feet,origin))return false;
        feet.y=origin.y;
        if(move>=TideRing)return InFinalZone(feet);
        if(move==Circle || move==Mark || move==Fire)return Vector3.Distance(feet,target)<=Blast();
        Vector3 rel=feet-origin;
        float front=Vector3.Dot(rel,heading);
        float side=Mathf.Abs(Vector3.Cross(heading,rel).y);
        float r=rel.magnitude;
        if(move==Fan)return r<=Reach() && (r<.35f || front>=r*.34202f);
        if(move==Thrust || move==Line)
            return front>=-.16f && front<=(target-origin).magnitude+.16f && side<=Width();
        if(move==Wave)return r>=1.95f && r<=7.8f && front<=r*.88295f;
        if(move==Heat)return r<=8.65f && front>=r*.5f;
        if(move==Cross)return (side<=.84f && Mathf.Abs(front)<=8) || (side<=8 && Mathf.Abs(front)<=.84f);
        return false;
    }

    private void Receive(Vector3 pos)
    {
        if(received==stroke || elapsed<0 || elapsed>.34f || (move>=Feint && move<TideRing))return;
        received=stroke;
        if(!q.playing || q.dead || !q.Eligible(me.playerId,8+id) || !InZone(pos))return;
        int damage=id==3 ? 23+(region-2)*2 : id==2 ? 20 : 12;
        bool heavy=move==Circle || move==Line || move==Heat;
        if(move==Sun)heavy=true;
        if(heavy)damage+=4;
        if(move>=TideRing)damage=move==Sun?51:move==Spokes?38:move==FallingLights?31:35;
        int response=q.blade.Receive(origin,BlowDamage(damage),!Parryable(move),heavy,elapsed);
        if(response==2)Strike(0,36,false);
    }

    private bool CheckWard()
    {
        if(id>=2 && q.v.BoostAt(id,clock))
        {
            if(!granted)
            {
                granted=true;
                posture=0;
                if(id==2)
                {
                    hp=0;
                    SetPlan(Rest,transform.position,heading,1);
                    return true;
                }
                SetPlan(Open,transform.position,heading,6f);
            }
            return true;
        }
        if(granted) { granted=false; RequestSerialization(); }
        bool blocked=q.v.Ward(id);
        if(id==3 && region==7 && hp<=DamageFloor(q.v.GuardedThreshold()))blocked=true;
        if(blocked)
        {
            if(move!=Wait) SetPlan(Wait,transform.position,heading,1);
            return true;
        }
        if(Keeper())
        {
            if(q.phase==2 && act<2){NewAct(2);return true;}
            if(q.phase==4 && act<4){NewAct(4);return true;}
        }
        if(move==Wait) { posture=0; SetPlan(Open,transform.position,heading,5.5f); return true; }
        return false;
    }

    // Lateral mirror steps exchange the dancer and its two standing reflections.
    // Only the true position has a continuous footprint. A revealed dancer
    // cannot exchange positions until the arrow has faded.
    private Vector3 Reflection(int n)
    {
        Vector3 center=Anchor(region);
        float angle=beat*1.456f+(n==0 ? 1.64f:-1.64f);
        return center+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(id==2 ? 2.9f : 4.3f);
    }

    private void Environment()
    {
        if(move<=Feint && elapsed>=0 && landed!=stroke && IsImpact(move))
        {
            landed=stroke; collisions++; lastSpot=target;
            RequestSerialization();
        }
        if(region==5 && id>=2 && (hp*2<=cap || tier>=3) && elapsed>=.74f && move==Cross &&
           !DawnClock.Active(clock,revealedUntil) && locked!=stroke)
        {
            locked=stroke;
            Vector3 end=Reflection(beat%2);
            SetPlan(Walk,end,heading,.57f);
        }
    }

    private void Update()
    {
        if(!Utilities.IsValid(me))me=Networking.LocalPlayer;
        if(!Utilities.IsValid(me) || Time.time<restCheck)return;
        int c=q.chapter;
        if(visible && !posed && hp<=0 && c==region && q.playing && !q.lightFX && Fresh())
            q.blade.Echo(Center(),c,id==3?31:12,true);
        if(c<2 || c>7 || !q.v.Active(id))
        {
            if(c>=2 && c<=7 && id==3 && Slain() && q.playing)
            {
                if(!posed || index!=c-2)
                {
                    DisplayForm(c);
                    torso[index].localRotation=Quaternion.Euler(11,0,0);
                    heads[index].localRotation=Quaternion.Euler(27,0,0);
                    posed=true;
                }
            }
            else if(visible){ DisplayForm(0); posed=false; }
            restCheck=Time.time+.175f;return;
        }
        posed=false;
        bool own=Owner();
        int expected=q.Round(8+id);
        if(own && (!started || cycle<expected)) NewRound();
        if(!started || expected!=cycle || region!=c || hp<=0)
        {
            if(visible) DisplayForm(0);
            restCheck=Time.time+.12f;return;
        }

        Vector3 local=me.GetPosition();
        bool nearby=q.playing && (Anchor(c)-local).sqrMagnitude<1390f;
        if(nearby)
        {
            if(index!=c-2)DisplayForm(c);
        }
        else
        {
            // Do not move a simulated enemy merely because its owner moved
            // outside render distance. Only the rig is detached from view.
            if(visible)DisplayForm(0);
            if(!own){restCheck=Time.time+.16f;return;}
        }
        clock=Networking.GetServerTimeInSeconds();
        elapsed=(float)DawnClock.Delta(clock,deadline);
        float t=Mathf.Clamp01(1+elapsed/Mathf.Max(.01f,duration));
        if(move==Walk) transform.position=Vector3.Lerp(origin,target,t);
        else if(move==Line) transform.position=Vector3.Lerp(origin,ChargeStop(),Mathf.SmoothStep(0,1,(elapsed+.14f)/.31f));
        else transform.position=origin;
        if(heading.sqrMagnitude>.1f)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(heading),Time.deltaTime*(id==0?137:425));

        bool frozen=own && CheckWard();
        if(visible)
        {
            DrawMove(t);
            DrawRig(t,local);
            if(!q.v.Ward(id)) Receive(local);
        }
        if(own && hp>0 && !frozen)
        {
            Environment(); Think();
        }
    }

    // The seven layers in each group are baked in CrownFinaleArt. The floor is
    // never scaled: only a separate countdown contracts over its interior.
    public Transform[] finale;

    private void HideFinale()
    {
        if(finale==null || finale.Length<56)return;
        for(int k=0;k<56;k+=8)
        {
            Transform root=finale[k];
            if(root!=null && root.gameObject.activeSelf)root.gameObject.SetActive(false);
        }
    }

    private void LastLayer(int slot,bool show,Vector3 offset,Vector3 tilt,Vector3 size)
    {
        Transform part=finale[slot];
        if(part.gameObject.activeSelf!=show)part.gameObject.SetActive(show);
        if(!show)return;
        part.localPosition=offset;
        part.localRotation=Quaternion.Euler(tilt);
        part.localScale=size;
    }

    private void DrawFinale()
    {
        if(region!=7 || id!=3 || move<15 || move>19 || elapsed>=.62f){
            HideFinale();return;
        }
        if(finale==null || finale.Length<56)return;
        int n=(move-15)*8;
        if(finale[n]==null)return;
        bool airborne=(move==FallingLights && elapsed<0) || (move==Sun && elapsed<.089f);
        bool tracked=airborne && Utilities.IsValid(me);
        Vector3 eye=tracked ? me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position : Vector3.zero;
        DrawLastLayers(n,tracked,eye);
    }

    // Only the local falling decoration contracts around the viewer. The
    // attack centre, painted floor, countdown, contact and recovery stay put.
    private void DrawLastLayers(int n,bool tracked,Vector3 eye)
    {
        if(!finale[n].gameObject.activeSelf)HideFinale();
        Vector3 forward=heading;
        forward.y=0;
        if(forward.sqrMagnitude<.0001f)forward=Vector3.forward;
        Quaternion basis=Quaternion.LookRotation(forward);
        Vector3 centre=move==18?target:origin;
        centre.y=origin.y+.068f;
        bool wind=elapsed<0,full=!q.lightFX;
        float charge=Mathf.Clamp01(1f+elapsed/Mathf.Max(.01f,duration));
        float ease=charge*charge*(3f-2f*charge);
        float beat=Mathf.Sin(charge*28f);
        float tail=Mathf.Clamp01(elapsed/.62f);
        float blast=1f-(1f-tail)*(1f-tail)*(1f-tail);
        float end=1f-Mathf.SmoothStep(0,1,Mathf.Clamp01((tail-.61f)/.39f));
        float lift=Mathf.Sin(Mathf.PI*(.12f+.88f*tail));
        float amount=full?1f:.48f;
        Vector3 up=Vector3.up,zero=Vector3.zero,one=Vector3.one;
        int groups=move==18?3:1;
        for(int j=0;j<groups;j++)
        {
            int k=j==0?n:32+j*8;
            float side=j==1?-1f:j==2?1f:0;
            Transform root=finale[k];
            root.SetPositionAndRotation(centre+basis*Vector3.right*(3.6f*side),basis);
            LastLayer(k+1,wind,zero,zero,one);
            if(move==15)
            {
                float radius=6.43f-3.68f*ease;
                LastLayer(k+2,wind,up*.036f,up*(charge*63f),new Vector3(radius,1,radius));
                LastLayer(k+3,wind,up*.041f,up*(-ease*106f),new Vector3(1,(.16f+ease*.46f)*amount,1));
                LastLayer(k+4,wind&&full,up*.07f,up*(charge*122f),new Vector3(1,.63f+.09f*beat,1));
                LastLayer(k+5,!wind,zero,up*(blast*68f),new Vector3(1,lift*end*amount,1));
                LastLayer(k+6,!wind&&full,up*(.46f*lift),up*(-blast*38f),new Vector3(1,lift*end,1));
                float back=6.55f-3.49f*blast;
                LastLayer(k+7,!wind&&tail<.76f,up*.034f,zero,new Vector3(back,1,back));
            }
            else if(move==16)
            {
                LastLayer(k+2,wind,new Vector3(0,.026f,-5f+10f*charge),zero,one);
                LastLayer(k+3,wind,new Vector3(0,.05f,-8.6f+17f*ease),zero,
                    new Vector3(1,(.56f+.29f*ease)*amount,1));
                LastLayer(k+4,wind&&full,new Vector3(0,.096f,10.3f-19.38f*ease),
                    new Vector3(0,180,0),new Vector3(1,.68f+.073f*beat,1));
                LastLayer(k+5,!wind,zero,zero,new Vector3(1,lift*end*amount,1));
                LastLayer(k+6,!wind&&full,up*(blast*.46f),zero,new Vector3(1,lift*end,.73f+.23f*blast));
                LastLayer(k+7,!wind&&tail<.84f,up*.07f,zero,new Vector3(1,lift*amount,.26f+.74f*blast));
            }
            else if(move==17)
            {
                float scale=.096f+.9f*ease;
                LastLayer(k+2,wind,up*.028f,zero,new Vector3(scale,1,scale));
                LastLayer(k+3,wind,up*.03f,zero,new Vector3(scale,amount,scale));
                LastLayer(k+4,wind&&full,up*(2.85f+.43f*ease),up*(charge*144f),one*(.49f+.14f*ease));
                float span=.56f+.44f*blast;
                LastLayer(k+5,!wind,zero,zero,new Vector3(span,lift*end*amount,span));
                LastLayer(k+6,!wind&&full,up*(lift*.43f),zero,new Vector3(span,lift*end,span));
                LastLayer(k+7,!wind&&tail<.84f,up*.02f,zero,new Vector3(blast,lift*amount,blast));
            }
            else if(move==18)
            {
                float drop=Mathf.Clamp01((charge-j*.067f)/(1f-j*.067f));
                float height=.34f+(5.2f+.51f*j)*(1f-drop*drop*drop);
                float radius=.16f+.84f*(1f-ease);
                float spin=(side==0?1f:-1f)*drop*137f;
                LastLayer(k+2,wind,up*.032f,up*spin,new Vector3(radius,1,radius));
                float room=1f;
                if(tracked)
                {
                    float distance=Vector3.Distance(eye,root.position+up*(height-.12f));
                    room=Mathf.SmoothStep(0f,1f,(distance-.63f)/1.68f);
                }
                LastLayer(k+3,wind&&room>.002f,up*height,up*spin,one*(full?.91f:.62f)*room);
                LastLayer(k+4,wind&&full&&room>.002f,up*(height-.24f),up*(-spin*1.3f),one*(.92f+.068f*beat)*room);
                float bloom=.42f+blast*.58f;
                LastLayer(k+5,!wind,zero,up*(blast*71f),new Vector3(bloom,lift*end*amount,bloom));
                LastLayer(k+6,!wind&&full,up*(.39f*lift),up*(-blast*52f),one*(lift*end));
                LastLayer(k+7,!wind&&tail<.81f,up*.05f,up*(blast*45f),new Vector3(blast,lift*amount,blast));
            }
            else
            {
                float descent=Mathf.Clamp01((charge-.57f)/.43f);
                float y=5.69f+1.03f*Mathf.Sin(charge*Mathf.PI)-5.14f*descent*descent*descent;
                float radius=1f-.931f*charge;
                LastLayer(k+2,wind,up*.047f,up*(-96f*ease),new Vector3(radius,1,radius));
                float s=wind ? (.58f+.42f*ease+.023f*beat):Mathf.Max(.001f,1f-7f*tail);
                float room=1f;
                if(tracked)
                {
                    float distance=Vector3.Distance(eye,root.position+up*y);
                    room=Mathf.SmoothStep(0f,1f,(distance-.56f)/4.12f);
                }
                LastLayer(k+3,(wind||tail<.143f)&&room>.002f,up*y,new Vector3(0,0,charge*67f+blast*48f),one*s*(full?1f:.71f)*room);
                LastLayer(k+4,wind&&full&&room>.002f,up*y,new Vector3(-24f+12f*beat,charge*263f,19f),one*(.67f+.4f*ease)*room);
                float reach=.26f+.74f*blast;
                LastLayer(k+5,!wind,zero,up*(34f*blast),new Vector3(reach,lift*end*amount,reach));
                LastLayer(k+6,!wind&&full,up*(lift*.36f),up*(-29f*blast),one*(.24f+.76f*blast)*end);
                LastLayer(k+7,!wind&&tail<.88f,up*.042f,up*(-38f*blast),new Vector3(blast,lift*amount,blast));
            }
            if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
        }
    }
    private void HideEffects()
    {
        if(id==3)HideFinale();
        for(int i=0;i<surfaces.Length;i++)surfaces[i].gameObject.SetActive(false);
        for(int j=0;j<streaks.Length;j++)streaks[j].gameObject.SetActive(false);
        for(int j=0;j<echoes.Length;j++)echoes[j].gameObject.SetActive(false);
        glint.gameObject.SetActive(false); mirrorRing.gameObject.SetActive(false);
        shock.gameObject.SetActive(false); shot.gameObject.SetActive(false);
        lightning.gameObject.SetActive(false);fracture.gameObject.SetActive(false);
        tether.gameObject.SetActive(false);
        drawn=-1;
    }

    private void Layout()
    {
        Transform edge=surfaces[move];
        bool place=move==Circle || move==Mark || move==Fire;
        edge.position=(place?target:origin)+Vector3.up*.066f;
        edge.rotation=Quaternion.LookRotation(heading);
        if(move==Line || move==Thrust)
            edge.localScale=new Vector3(Width(),1,Mathf.Max(.1f,(target-origin).magnitude));
        else
        {
            float s=place ? Blast() : move==Fan ? Reach() : 1;
            edge.localScale=new Vector3(s,1,s);
        }
        if(!edge.gameObject.activeSelf)edge.gameObject.SetActive(true);
    }

    // A reflection can stand still while the viewer walks through it.
    // Fold just its shell into the broken floor ring. The two shells share
    // the posed meshes, but have no damage, collision or network state.
    private float MirrorRoom(Transform imprint,Vector3 eye)
    {
        Vector3 p=imprint.InverseTransformPoint(eye);
        p.y=0;
        float d2=p.sqrMagnitude;
        if(d2>=12.25f)return 1f;
        if(d2<=.81f)return 0f;
        float d=Mathf.Sqrt(d2);
        // Both copies keep a fixed pose. Intersect the support of its
        // horizontal bounds with a cylinder. Include the swaying hem.
        float lateral=id==2?1.69f:2.51f;
        float depth=p.z>=0f?.72f:1.36f;
        float radius=id==2?1.79f:2.60f;
        float reach=Mathf.Min(radius,(Mathf.Abs(p.x)*lateral+Mathf.Abs(p.z)*depth)/d);
        return Mathf.SmoothStep(0f,1f,(d-.90f)/reach);
    }

    private void PlaceShadows()
    {
        if(region!=5 || id<2)return;
        bool show=!DawnClock.Active(clock,revealedUntil) && move!=Open && move!=Wait;
        bool tracked=show && Utilities.IsValid(me);
        ArrangeMirrors(show,tracked,tracked?me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position:Vector3.zero);
    }

    private void ArrangeMirrors(bool show,bool tracked,Vector3 eye)
    {
        for(int i=0;i<2;i++)
        {
            Transform imprint=echoes[i];
            if(imprint.gameObject.activeSelf!=show)imprint.gameObject.SetActive(show);
            if(!show)continue;
            imprint.position=Reflection(i);
            imprint.rotation=transform.rotation;
            // CrownTheatre builds the ring first and the shell second.
            Transform copy=imprint.GetChild(1);
            float size=tracked?MirrorRoom(imprint,eye):1f;
            if(size>0f && copy.localScale.x!=size)copy.localScale=Vector3.one*size;
            if(copy.gameObject.activeSelf!=(size>0f))copy.gameObject.SetActive(size>0f);
        }
        if(!mirrorRing.gameObject.activeSelf)mirrorRing.gameObject.SetActive(true);
        mirrorRing.position=transform.position+Vector3.up*.093f;
        mirrorRing.localScale=Vector3.one*(show ? 1 : 1.4f);
    }

    private void DrawMove(float t)
    {
        if(drawn!=stroke)
        {
            HideEffects(); drawn=stroke;
            if(move>=TideRing && elapsed<0)voice.PlayOneShot(finalNotes[move-TideRing],.89f);
            if(move<=Feint && elapsed<0)
            {
                voice.PlayOneShot(notes[index],move==Feint?.35f:.76f);
            }
            if(move==Open || move==Bind)
            {
                fracture.gameObject.SetActive(true);
                voice.PlayOneShot(notes[8],.8f);
                if(!q.lightFX)q.blade.Echo(Center(),region,id==3?21:9,false);
            }
            if(region==6 && id==1 && q.v.foes[0].Available()) tether.gameObject.SetActive(true);
        }
        if(move>=TideRing){FinalCue();DrawFinale();return;}
        PlaceShadows();
        if(tether.gameObject.activeSelf)
        {
            if(!q.v.foes[0].Available()) tether.gameObject.SetActive(false);
            else
            {
                Vector3 end=q.v.foes[0].Center();
                Vector3 path=end-Center();
                tether.position=Center();
                if(path.sqrMagnitude>.01f)tether.rotation=Quaternion.LookRotation(path);
                tether.localScale=new Vector3(1,1,path.magnitude);
            }
        }
        if(move==Open || move==Bind)
        {
            fracture.position=transform.position+Vector3.up*.087f;
            fracture.rotation=Quaternion.Euler(0,Time.time*48,0);
            float s=(id==3?1.75f:1.06f)*(1+.061f*Mathf.Sin(Time.time*7));
            fracture.localScale=Vector3.one*s;return;
        }
        if(move>=Feint)return;
        if(elapsed<0)
        {
            Layout();
            float pulse=Mathf.Clamp01(-elapsed/duration);
            float scale=1+.41f*pulse;
            ticks[move].localScale=(move==Line || move==Thrust || move==Cross)?
                new Vector3(scale,1,1):new Vector3(scale,1,scale);
            if(move==Fire)
            {
                shot.gameObject.SetActive(true);
                shot.position=Vector3.Lerp(origin+Vector3.up*heights[index],target+Vector3.up*.67f,t)
                    +Vector3.up*Mathf.Sin(t*Mathf.PI)*1.15f;
                shot.rotation=Quaternion.Euler(0,t*485,0);
            }
            if(elapsed>-(aid?.26f:.16f))
            {
                if(chimed!=stroke)
                {
                    chimed=stroke; glint.gameObject.SetActive(true);
                    voice.PlayOneShot(notes[6],.79f);
                }
                glint.position=Center()+Vector3.up*.34f+heading*(id==3 ? 1.14f:.61f);
                glint.rotation=Quaternion.LookRotation(heading);
                glint.localScale=Vector3.one*(1+.14f*Mathf.Sin(t*67f));
            }
        }
        else if(elapsed<.52f)
        {
            float p=elapsed/.52f;
            if(!shock.gameObject.activeSelf)
            {
                surfaces[move].gameObject.SetActive(false);
                glint.gameObject.SetActive(false); shot.gameObject.SetActive(false);
                shock.gameObject.SetActive(true);voice.PlayOneShot(notes[7],.73f);
                shock.position=(move==Fan?origin+heading*Reach()*.6f:target)+Vector3.up*.07f;
                if(!q.lightFX)
                {
                    q.blade.Echo(shock.position,region,id==3?17:7,false);
                    streaks[index].gameObject.SetActive(true);
                    streaks[index].position=shock.position;
                    streaks[index].rotation=Quaternion.LookRotation(heading);
                }
                if(region==6 && move==Mark)
                {
                    lightning.gameObject.SetActive(true);
                    lightning.position=target;
                }
            }
            float s=Mathf.Sqrt(p);
            float r=s*(move==Wave ? 7.8f : move==Circle || move==Mark ? Blast() : id==3 ? 2.34f : 1.64f);
            float lift=Mathf.Sin(p*Mathf.PI);
            shock.localScale=new Vector3(r,lift,r);
            shock.rotation=Quaternion.Euler(0,p*42f,0);
            if(!q.lightFX) streaks[index].localScale=new Vector3(r,lift*(id==3?1.5f:1f),r);
            if(lightning.gameObject.activeSelf)
                lightning.localScale=new Vector3(1-p,1,1-p);
        }
        else if(shock.gameObject.activeSelf || surfaces[move].gameObject.activeSelf)
        {
            streaks[index].gameObject.SetActive(false); shock.gameObject.SetActive(false);
            lightning.gameObject.SetActive(false); surfaces[move].gameObject.SetActive(false);
            glint.gameObject.SetActive(false); shot.gameObject.SetActive(false);
        }
    }

    // During a line charge the combat root passes straight through its
    // target. Only the suit contracts into its own pivot for a near pass.
    // The telegraph, arc, contacts, hit point and gauge remain on the root.
    private bool folding;
    private int measuredForm=-1;
    private Transform[] movingShell=new Transform[7];
    private Bounds[] shellBounds=new Bounds[7];

    private void ReleaseForm()
    {
        if(!folding)return;
        models[index].localScale=Vector3.one;
        models[index].localPosition=Vector3.zero;
        folding=false;
    }

    private void PassEye(Vector3 eye)
    {
        ReleaseForm();
        Transform rig=models[index];
        Vector3 pivot=torso[index].position;
        Vector3 ray=eye-pivot;
        // No Model below can reach the outer bound. Cache each form once.
        if(ray.sqrMagnitude>(id==3?42.25f:10.24f))return;
        if(measuredForm!=index)
        {
            movingShell[0]=torso[index];
            movingShell[1]=heads[index];
            movingShell[2]=left[index];
            movingShell[3]=right[index];
            movingShell[4]=emblems[index];
            movingShell[5]=halos[index];
            movingShell[6]=skirts[index];
            for(int k=0;k<7;k++)
                shellBounds[k]=movingShell[k].GetComponent<MeshRenderer>().localBounds;
            measuredForm=index;
        }
        float distance=ray.magnitude;
        Vector3 n=ray/Mathf.Max(.0001f,distance);
        float reach=.05f;
        // Project each part in its own axes. A world-aligned box grows
        // as the wing turns and makes a charging bird shrink too early.
        for(int j=0;j<7;j++)
        {
            Transform bone=movingShell[j];
            Bounds box=shellBounds[j];
            Vector3 axis=Vector3.Scale(bone.InverseTransformDirection(n),bone.lossyScale);
            Vector3 e=new Vector3(Mathf.Abs(axis.x),Mathf.Abs(axis.y),Mathf.Abs(axis.z));
            float tip=Vector3.Dot(bone.position-pivot,n)+Vector3.Dot(box.center,axis)+Vector3.Dot(box.extents,e);
            reach=Mathf.Max(reach,tip);
        }
        // Plane between both eyes and the closest posed mesh. Round the
        // join with the unmodified silhouette before and after contact.
        float limit=(distance-.52f)/reach;
        if(limit>=1.16f)return;
        float knee=Mathf.Max(0,1-Mathf.Abs(limit-1)/.16f);
        float scale=Mathf.Max(0,Mathf.Min(limit,1)-.04f*knee*knee);
        if(scale>=1)return;
        rig.localScale=Vector3.one*scale;
        rig.localPosition=torso[index].localPosition*(1-scale);
        folding=true;
    }

    private void DrawRig(float t,Vector3 local)
    {
        if(lastHP>hp)flinch=1;
        lastHP=hp; flinch=Mathf.Max(0,flinch-Time.deltaTime*5.7f);
        bool cast=move<=Feint || move>=TideRing, down=move==Open || move==Bind;
        float breathe=Mathf.Sin(Time.time*2.63f+id), lift=Mathf.Sin(Time.time*4.42f+region);
        float stepCycle=move==Walk?Mathf.Sin(Time.time*12.3f):0;
        float force=cast ? Mathf.SmoothStep(0,1,t)*(1-Mathf.Clamp01(elapsed/.48f)) : 0;
        float impact=cast && elapsed>0 ? Mathf.Sin(Mathf.Clamp01(elapsed/.46f)*Mathf.PI) : 0;
        float tilt=down ? Mathf.Clamp01(Mathf.Min(t*12,-elapsed*2.5f)) : 0;
        float lean=move==Fan || move==Cross ? (force-impact)*42 : 0;
        float roll=14*tilt+8*flinch;
        float bow=tilt*24-impact*17+force*7;
        float hover=breathe*.045f+Mathf.Abs(stepCycle)*.06f-tilt*.28f;
        float l=-39*force+57*impact+stepCycle*21, r=-87*force+90*impact-stepCycle*21;
        if(Keeper() && move>=TideRing)
        {
            float rise=force-impact;
            float fan=move==Spokes?78:move==Sails?56:move==FallingLights?34:18;
            float liftArm=move==Sun?-151:move==TideRing?-68:-105;
            hover+=rise*(move==Sun?.91f:move==Spokes?.5f:.23f);
            lean=move==Sails?rise*47:move==Spokes?rise*24:0;
            bow=rise*(move==Sun?-18:8)+impact*34;
            left[index].localRotation=Quaternion.Euler(liftArm*rise,-lean,-fan*rise);
            right[index].localRotation=Quaternion.Euler((liftArm-9)*rise,lean,fan*rise);
        }
        else if(region==2 && (id==3 || id==1))
        {
            float wing=down ? -47 : 12*lift+force*46-impact*71;
            left[index].localRotation=Quaternion.Euler(0,-14*force,-wing);
            right[index].localRotation=Quaternion.Euler(0,14*force,move==Feint?-21:wing);
            hover+=.146f*lift+force*.63f;
            if(move==Line) bow+=17*force;
        }
        else if(region==3 && id==3)
        {
            hover+=lift*.157f+force*.18f;
            left[index].localRotation=Quaternion.Euler(22*lift+impact*48f,Time.time*19,19*breathe);
            right[index].localRotation=Quaternion.Euler(-23*lift,Time.time*-13,-17*breathe-impact*41f);
        }
        else if(region==4 && id==3)
        {
            float hammer=-force*123f+impact*81f;
            left[index].localRotation=Quaternion.Euler(beat%2==0?hammer:14,lean,0);
            right[index].localRotation=Quaternion.Euler(beat%2!=0?hammer:14,lean,0);
        }
        else
        {
            left[index].localRotation=Quaternion.Euler(l,lean,-6*breathe+roll);
            right[index].localRotation=Quaternion.Euler(r,-lean,6*breathe-roll);
        }
        torso[index].localPosition=baseTorso+Vector3.up*hover;
        torso[index].localRotation=Quaternion.Euler(bow,lean,roll);
        heads[index].localRotation=Quaternion.Euler(6*breathe+tilt*17,-lean*.43f,-roll*.5f);
        halos[index].localRotation=Quaternion.Euler(0,0,Time.time*(down?57f:Keeper()?14f+act*11f:11.3f));
        skirts[index].localRotation=Quaternion.Euler(0,region==3?Time.time*21f:-lean*.5f,breathe*4.1f);
        emblems[index].localScale=Vector3.one*(1f+force*.38f+tilt*.62f+.074f*lift);
        // A charge can end next to the viewer, especially against a
        // wall. Let distance, not the end of an attack timer, release it.
        if((folding || (move==Line && !Keeper())) && Utilities.IsValid(me))
            PassEye(me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position);
        else ReleaseForm();
        Vector3 toward=local-transform.position;toward.y=0;
        if(!gauge.gameObject.activeSelf)gauge.gameObject.SetActive(true);
        gauge.position=transform.position+Vector3.up*(id==3?4.46f:id==2?3f:2.3f);
        if(toward.sqrMagnitude>.1f)gauge.rotation=Quaternion.LookRotation(toward);
        health.localScale=new Vector3(Mathf.Max(.001f,(float)hp/cap),1,1);
        balance.localScale=new Vector3(Mathf.Max(.001f,(float)posture/stanceMax),1,1);
    }
}
