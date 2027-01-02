using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.ClientSim;
using VRC.Udon;

// Exercise the six elite encounters through the shipped blade events.
// The chapter inventory and checkpoint are seeded on a disposable scene.
// Neither the player's nor any enemy's combat variables are assigned.
public static partial class DawnPlay
{
    static UdonBehaviour captain;
    static int rankStep,rankStage,rankSignals,rankAttacks,rankBlocks,rankEvades,rankSkills;
    static int rankHp,rankLast,rankHits,rankWeapon,rankFrame,rankGroups,rankVoc;
    static float rankPress,rankNext,rankLift,rankWait,rankStarted,rankStart,rankTrace,rankCast;
    static float rankDeflect,rankAttack,rankTravel,rankEvade;
    static bool rankPressed,rankHeld;
    static double rankCue;
    static readonly int[] rankArms={0,2,3,1,5,4};

    public static void Captains()
    {
        SessionState.SetBool(Key+".captains",true);
        Run();
    }
    public static void FilmCaptains()
    {
        SessionState.SetBool(Key+".reel",true);
        Captains();
    }
    public static void FilmArsenal()
    {
        SessionState.SetBool(Key+".reel",true);
        RankArsenal();
    }
    public static void RankArsenal()
    {
        SessionState.SetBool(Key+".rankArms",true);
        Captains();
    }
    static void MeetCaptains(UdonBehaviour[] all)
    {
        SessionState.EraseBool(Key+".captains");
        rankVoc=SessionState.GetBool(Key+".rankArms",false)?1:0;
        SessionState.EraseBool(Key+".rankArms");
        captain=all.Single(b=>b.name=="岸防 2");
        voyage=all.First(b=>b.name.Contains("Voyage"));
        pilot=player.GetPlayerController();
        look=Resources.FindObjectsOfTypeAll<ClientSimDesktopTrackingProvider>()
            .First(t=>t.gameObject.scene.IsValid()&&t.isActiveAndEnabled);
        feet=pilot.GetComponent<CharacterController>();
        Assert(feet&&look&&Mathf.Abs(Time.timeScale-1)<.0001f,"requires 1x desktop");
        quest.SetProgramVariable("history",8192|256|32768);
        quest.SetProgramVariable("belled",true);
        foreach(string k in new[]{"lamps","arms","tempered","records"})voyage.SetProgramVariable(k,127);
        rankStage=2;rankStep=rankGroups=0;rankStart=Time.time;
        Debug.Log("CAPTAIN TEST seeded journeys, tool and puzzle checkpoints, 1x ClientSim, standard damage, no elite skip or assist");
    }
    static int CapInt(string key)=>captain.GetProgramVariable<int>(key);
    static void RestHands()
    {
        if(rankHeld)Button("_inputDrop",false);
        if(rankPressed)Button("_inputUse",false);
        rankPressed=rankHeld=false;
    }
    static void CaptainStep()
    {
        int c=rankStage;
        float now=Time.time;
        switch(rankStep)
        {
        case 0:
            Assert(!Qb("journey"),"still on shore");
            AimTarget(c+14);wait=now+.92f;break;
        case 1:
            Assert(Qb("journey") && QI("chapter")==c && !Qb("assist") && !Qb("fight"),"rank departure "+c);
            quest.SetProgramVariable("state",3);
            rankWeapon=rankVoc==0?0:rankArms[c-2];
            PickWeapon(80+rankWeapon);
            Port(180*(c-1)+1.276f,30.28f);
            rankWait=now+6;wait=now+.36f;break;
        case 2:
            Assert(now<rankWait,"rank loading timeout "+c);
            if(CapInt("region")!=c||!captain.GetProgramVariable<bool>("visible"))return;
            Assert(HeroInt("weapon")==rankWeapon && blade.GetProgramVariable<bool>("drawn"),"weapon "+c);
            var models=captain.GetProgramVariable<Transform[]>("models");
            Assert(models.Count(t=>t.gameObject.activeInHierarchy)==1 && models[c-2].gameObject.activeInHierarchy,"rank selected");
            var meshes=models[c-2].GetComponentsInChildren<MeshFilter>(true);
            int detailed=meshes.Count(x=>x.sharedMesh&&x.sharedMesh.name.EndsWith(LanternSculpt.Mark,StringComparison.Ordinal));
            Assert(detailed>=4,"missing medium model "+c+" parts "+detailed);
            rankLast=rankHp=CapInt("cap");
            Assert(rankLast==CapInt("hp") && rankHp>1 && (State()&4)==0,"leader not fresh");
            rankAttacks=rankBlocks=rankSkills=rankHits=rankEvades=rankSignals=0;
            rankTravel=0;rankCue=0;rankNext=0;rankTrace=now+3;rankStarted=now;rankCast=now+2;
            rankAttack=HeroFloat("attackAt");rankDeflect=HeroFloat("deflectAt");rankEvade=HeroFloat("evadeAt");
            rankPressed=rankHeld=false;rankFrame=-1;
            Debug.Log($"CAPTAIN START shore={c} title={captain.GetProgramVariable<string[]>("titles")[c-2]} life={rankHp} tool={rankWeapon} pieces={detailed} frame={serialNumber}");
            wait=0;break;
        case 3:
            wait=0;
            if(rankFrame==Time.frameCount)return;
            rankFrame=Time.frameCount;
            CountCaptainInputs(now);
            int hp=CapInt("hp");
            if(hp!=rankLast)
            {
                Assert(hp>=0&&hp<rankLast,"unexpected recovery or reset "+rankLast+" to "+hp);
                rankLast=hp;rankHits++;
            }
            if(hp>0){RankFight(now);return;}
            RestHands();
            Assert(rankAttacks>0&&rankHits>0&&HeroFloat("hp")>0 && rankSignals!=0,"no attacks or warnings");
            wait=now+.45f;break;
        case 4:
            Has(4);
            Debug.Log(FormattableString.Invariant($"CAPTAIN WIN shore={c} weapon={rankWeapon} dealt={rankHp} damageTicks={rankHits} swings={rankAttacks} skills={rankSkills} parries={rankBlocks} dodges={rankEvades} cues={rankSignals} hp={HeroFloat("hp"):F0}/{QI("maxHp")} walk={rankTravel:F2} seconds={now-rankStarted:F2} frame={serialNumber}"));
            rankGroups++;
            quest.SendCustomEvent("ShowBook");wait=now+.4f;break;
        case 5:NightTap(49);break;
        case 6:NightTap(57);wait=now+.96f;break;
        case 7:
            Assert(!Qb("journey"),"return after "+c);
            if(c<7){rankStage++;rankStep=0;return;}
            Assert(rankGroups==6,"all six leaders required");
            End(true,$"CAPTAINS shores=6 loadout={(rankVoc==0?"sword":"mixed")} seconds={now-rankStart:F2}");
            return;
        }
        rankStep++;
    }
    // The recorder samples the actual, posed triangle surfaces. The aim
    // point and the source of damage are read from the gameplay actor,
    // not from the baked mesh centers.
    // Paired controls change this rig only for a second editor camera pass.
    // The next render records the untouched Udon pose at the same tick.
    static void RecordPassing(int id)
    {
        var actor=step==111?captain:step==101?rival:null;
        if(!actor || !actor.GetProgramVariable<bool>("visible"))return;
        int k=actor.GetProgramVariable<int>("index");
        if(k<0||k>=6)return;
        var model=actor.GetProgramVariable<Transform[]>("models")[k];
        int move=actor.GetProgramVariable<int>("move");
        float left=(float)DawnClock.Delta(actor.GetProgramVariable<double>("deadline"),Networking.GetServerTimeInSeconds());
        var at=model.localPosition;var scale=model.localScale;
        if(scale.x>=.99999f && (move!=1||left<-1.12f||left>.40f))return;
        if(!model.gameObject.activeInHierarchy)return;
        var torso=actor.GetProgramVariable<Transform[]>("torso")[k];
        var pivot=torso.position;
        var eye=stageCamera.transform.position;
        var depth=MaskSurface(model,eye).y;
        var before=depth;
        if(scale.x<.99999f)
        {
            RenderTexture prev=RenderTexture.active;
            Texture2D store=null;
            try
            {
                model.localScale=Vector3.one;
                model.localPosition=Vector3.zero;
                Assert(Vector3.Distance(pivot,torso.position)<.0004f,"shifted torso");
                before=MaskSurface(model,eye).y;
                if(before<.92f||scale.x<.67f)
                {
                    string folder=System.IO.Path.Combine(captureFolder,"Passing");
                    System.IO.Directory.CreateDirectory(folder);
                    stageCamera.Render();RenderTexture.active=surface;
                    store=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
                    store.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0);store.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,id.ToString("D6")+".jpg"),store.EncodeToJPG(93));
                }
            }
            finally
            {
                model.localPosition=at;model.localScale=scale;
                RenderTexture.active=prev;
                if(store)UnityEngine.Object.Destroy(store);
            }
        }
        string file=System.IO.Path.Combine(captureFolder,"rush.csv");
        if(!System.IO.File.Exists(file))
            System.IO.File.WriteAllText(file,"Frame,Chapter,Seat,Move,ETA,EyeToPivot,Angle,Scale,SurfaceBefore,SurfaceAfter\n");
        float distance=Vector3.Distance(eye,pivot);
        float angle=Vector3.Angle(stageCamera.transform.forward,pivot-eye);
        int seat=actor.GetProgramVariable<int>("id");
        System.IO.File.AppendAllText(file,FormattableString.Invariant($"{id},{k+2},{seat},{move},{left:F5},{distance:F5},{angle:F2},{scale.x:F5},{before:F5},{depth:F5}\n"));
    }

    static void RecordCaptain(int frame)
    {
        if(step!=111 || !captain || rankStep!=3 || rankStage<2 || rankStage>7)return;
        int c=rankStage,j=c-2;
        var model=captain.GetProgramVariable<Transform[]>("models")[j];
        if(!model||!model.gameObject.activeInHierarchy)return;
        var core=captain.GetProgramVariable<Transform[]>("emblems")[j];
        var pos=stageCamera.transform.position;
        int m=CapInt("move");
        float life=CapInt("hp");
        float gap=Vector3.Distance(pos,core.position);
        float angle=Vector3.Angle(stageCamera.transform.forward,core.position-pos);
        float eta=(float)DawnClock.Delta(captain.GetProgramVariable<double>("deadline"),Networking.GetServerTimeInSeconds());
        float closest=MaskSurface(model,pos).y;
        string file=System.IO.Path.Combine(captureFolder,"captains.csv");
        if(!System.IO.File.Exists(file))
            System.IO.File.WriteAllText(file,"Frame,Chapter,Move,ETA,EnemyHP,HeroHP,Attack,Camera,Range,YawPitch,Surface\n");
        System.IO.File.AppendAllText(file,FormattableString.Invariant($"{frame},{c},{m},{eta:F4},{life:F0},{HeroFloat("hp"):F0},{rankAttacks},{Time.frameCount},{gap:F4},{angle:F3},{closest:F5}\n"));
    }
    static void CountCaptainInputs(float now)
    {
        if(HeroFloat("attackAt")>rankAttack)
        {
            rankAttack=HeroFloat("attackAt");rankAttacks++;
            if(HeroInt("move")==5){rankSkills++;rankCast=now+4.2f;}
        }
        if(HeroFloat("deflectAt")>rankDeflect){rankBlocks++;rankDeflect=HeroFloat("deflectAt");}
        if(HeroFloat("evadeAt")>rankEvade){rankEvades++;rankEvade=HeroFloat("evadeAt");}
    }
    static void RankFight(float now)
    {
        Assert(now-rankStarted<34&&HeroFloat("hp")>0 && Qb("journey") && !Qb("fight"),"leader stalled or player down on "+rankStage);
        if(rankPressed && now>rankPress){Button("_inputUse",false);rankPressed=false;rankNext=now+.072f;}
        if(rankHeld && now>rankLift){Button("_inputDrop",false);rankHeld=false;}
        int move=CapInt("move");
        float height=captain.GetProgramVariable<float[]>("heights")[rankStage-2];
        Vector3 goal=captain.transform.position+Vector3.up*height*(move==12?.78f:1);
        var start=player.GetPosition();
        Vector3 to=Flat(goal-start);
        float ideal=rankWeapon==2||rankWeapon==4?4.23f:rankWeapon==5?3.29f:2.49f;
        if(Mathf.Abs(to.magnitude-ideal)>.22f)
        {
            feet.Move(Vector3.ClampMagnitude(to-to.normalized*ideal,Mathf.Min(.085f,Time.deltaTime)*player.GetWalkSpeed()));
            rankTravel+=Flat(player.GetPosition()-start).magnitude;
        }
        bool ready=LookDuel(goal);
        if(!ready)
        {
            var eye=Eye();
            float dot=Vector3.Dot(eye.rotation*Vector3.forward,(goal-eye.position).normalized);
            ready=dot>(rankWeapon==0||rankWeapon==3?.879f:rankWeapon==4?.991f:.968f);
        }
        double end=captain.GetProgramVariable<double>("deadline");
        float left=(float)DawnClock.Delta(end,Networking.GetServerTimeInSeconds());
        bool casting=move<=9 && left>-.12f;
        if(casting)rankSignals|=1<<move;
        if(now>rankTrace)
        {
            rankTrace=now+4;
            Debug.Log($"CAPTAIN TICK {rankStage} move={move} remaining={left:F2} hp={rankLast} aim={ready} player={Eye().position} target={goal} swings={rankAttacks} facing={Eye().rotation*Vector3.forward}");
        }
        if(casting && left<.36f)
        {
            if(left<.139f && left>0 && rankCue!=end)
            {
                rankCue=end;
                if(move==0||move==1||move==7||move==8)
                {
                    Button("_inputDrop",true);rankHeld=true;rankLift=now+left+.129f;
                }
                else {Button("_inputJump",true);Button("_inputJump",false);}
            }
            return;
        }
        if(rankSignals==0||rankHeld||rankPressed||!ready||now<rankNext||now<HeroFloat("nextAttack")||now<HeroFloat("brokenTo"))return;
        if(rankWeapon==1&&HeroFloat("returnAt")>0)return;
        float charge=blade.GetProgramVariable<float[]>("charges")[rankWeapon]+.068f;
        bool skill=now>rankCast && (!casting || left>charge+.52f) && HeroFloat("focus")>=blade.GetProgramVariable<int[]>("costs")[rankWeapon];
        if(to.magnitude>ideal+.61f)return;
        Button("_inputUse",true);rankPressed=true;rankPress=now+(skill?charge:.081f);
    }
}
