using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.ClientSim;
using VRC.SDKBase;
using VRC.Udon;

public static partial class DawnPlay
{
    // Start at the saved shrine on a disposable scene. A single chapter can be
    // selected with Logs/DawnDuel.txt (one decimal number from 2 to 7).
    // Logs/DawnLoadout.txt takes precedence, e.g. 0,3,4 runs one final duel
    // with each of sword, hammer and bow, starting from identical milestones.
    // Logs/DawnHigh.txt overrides the other filters with tier/weapon/error triples.
    // Logs/DawnPeak.txt runs level 20 with tier/weapon/profile triples.
    // Profiles 0/1 use normal range maintenance. 2/3 add strafing.
    // The odd profile of each pair includes early and missed inputs.
    // Logs/DawnDuelPhotos.txt optionally captures the five new telegraphs.
    // Logs/DawnImperfect.txt enables one missed and one early response per
    // cycle. An integer from 4 through 16 sets its length (default 4).
    // During the encounter no program variables are set, including input args.
    // The desktop look controller turns toward the node or enemy; the standard
    // CharacterController moves at walk speed. All contact and timing decisions
    // are made by the running Udon programs, including return hits and counters.
    sealed class DuelRecord
    {
        internal int chapter,attempt,wipe,maxHP,bossHP,cap,weapon,frame=-1;
        internal int lanceSaves,lanceSaved,windThrows,windReturns,windRescues,flowCasts,flowEvades;
        internal int inputs,swings,skills,heals,hits,casts,contacts,blocks,guards;
        internal int dodges,evades,perfect,parries,ripostes,uses,nodes,opens,taken,healing;
        internal int defended=-1,seen=-1,checkedHit=-1,lastPhase=-1,openAt=-1;
        internal int decision=-1,opportunities,response,skipped,early;
        internal int act=-1,actMask,signaturePhotos,wardOne,wardTwo;
        internal float actStamp;
        internal readonly float[] actSeconds=new float[5];
        internal readonly int[] signatures=new int[5];
        internal float captureAt,closest=99f;
        internal int clipped;
        internal float start,wall,prevHP,prevShield,lastParry,lastEvade,report,lastProgress;
        internal float releaseAt,nextInput,guardUntil,nextNode,nextField,distance;
        internal int node=-1;
        internal bool guarding,press,contactPhoto;
        internal Collider[] points=new Collider[3];
        internal string weaponName,name;
    }
    static DuelRecord dr;
    static ClientSimPlayerController pilot;
    static CharacterController feet;
    static ClientSimDesktopTrackingProvider look;
    static UdonBehaviour rival,logbook;
    static int duelStage,duelChapter,duelEnd,duelRetry,duelWins,duelFailures,duelRetries;
    static double duelBegin;
    static bool imperfect,photoFinal;
    static int[] loadouts;
    static int[] highRows;
    static readonly int[] highStyles={3,1,2,1,2,3,2},highMarks={2,1,3,0,3,1,0};
    static readonly int[] peakStyles={3,3,2,1,2,3,2},peakMarks={4,4,3,0,3,0,0};
    static readonly int[] peakHelms={2,2,2,3,2,2,3},peakMail={3,2,2,3,2,3,3};
    static bool peak;
    static bool Strafe=>peak && HighRow%10>=2;
    static int StyleFor(int w)=>peak?peakStyles[w]:highStyles[w];
    static int MarkFor(int w)=>peak?peakMarks[w]:highMarks[w];
    static bool High=>highRows!=null;
    static int HighRow=>highRows[loadoutIndex];
    static int VoyageInt(string key)=>logbook.GetProgramVariable<int>(key);
    static int HighLocker(int w)
    {
        int s=StyleFor(w),m=MarkFor(w);
        return (1<<(s-1))|(s<<3)|(128<<m)|((m+1)<<12);
    }
    static void SeedHigh()
    {
        imperfect=HighRow%2==1;
        quest.SetProgramVariable("difficulty",HighRow/100);
        quest.SetProgramVariable("assist",false);
        logbook.SetProgramVariable("locker",Enumerable.Range(0,7).Select(HighLocker).ToArray());
        logbook.SetProgramVariable("xp",peak?1900:900);
        logbook.SetProgramVariable("gear",peak?63:27);
        logbook.SetProgramVariable("helm",peak?peakHelms[ChosenWeapon]:1);
        logbook.SetProgramVariable("mail",peak?peakMail[ChosenWeapon]:1);
    }
    static string highSnapshot;
    static string HighStats()=>highSnapshot+$" lanceSaves={dr?.lanceSaves??0} lanceSaved={dr?.lanceSaved??0}"+
        (peak?$" windThrows={dr?.windThrows??0} windReturns={dr?.windReturns??0} windRescues={dr?.windRescues??0} flowCasts={dr?.flowCasts??0} flowEvades={dr?.flowEvades??0}":"");
    static string CaptureHigh()
    {
        int record=logbook.GetProgramVariable<int[]>("locker")[ChosenWeapon];
        // Victory pays XP and can grant more armor before the final log line.
        return $" code={HighRow} tier={QI("difficulty")} style={(record>>3)&3} emblem={((record>>12)&7)-1} level={1+VoyageInt("xp")/100} helm={VoyageInt("helm")} mail={VoyageInt("mail")} gear={VoyageInt("gear")}";
    }
    static void VerifyHigh()
    {
        int w=ChosenWeapon,style=w*3+StyleFor(w)-1,mark=w*5+MarkFor(w);
        Assert(QI("difficulty")==HighRow/100 && VoyageInt("xp")== (peak?1900:900) && VoyageInt("gear")== (peak?63:27) &&
               VoyageInt("helm")== (peak?peakHelms[w]:1) && VoyageInt("mail")== (peak?peakMail[w]:1),"high tier save mismatch "+HighRow);
        if(peak)Assert(HeroInt("windThrows")==0 && HeroInt("windReturns")==0 && HeroInt("windRescues")==0 &&
                       HeroInt("flowCasts")==0 && HeroInt("flowEvades")==0,"stale profile counters");
        Assert(VoyageInt("lamps")==63 && State()==(31|(511<<10)),"high tier shrine mismatch");
        Assert(logbook.GetProgramVariable<int[]>("locker")[w]==HighLocker(w) &&
               HeroInt("model")==w && HeroInt("outfit")==style && HeroInt("markIndex")==mark &&
               blade.GetProgramVariable<GameObject[]>("styles")[style].activeSelf &&
               blade.GetProgramVariable<GameObject[]>("crests")[mark].activeSelf,"high tier weapon mismatch "+HighRow);
        Assert(HeroInt("lanceSaves")==0 && HeroInt("lanceSaved")==0,"stale lance counters");
        highSnapshot=CaptureHigh();
    }
    static string[] trialResults;
    static int loadoutIndex,defenseCycle,previousRound;
    static bool Comparing=>loadouts!=null;
    static int ChosenWeapon=>Comparing?loadouts[loadoutIndex]:duelChapter-1;
    static bool AttackMove(int move)=>(move>=0 && move<9)||(move>=15 && move<=19);
    static int photographed;
    static int EnemyInt(string key)=>rival.GetProgramVariable<int>(key);
    static float HeroFloat(string key)=>blade.GetProgramVariable<float>(key);
    static int HeroInt(string key)=>blade.GetProgramVariable<int>(key);
    static bool Fighting()=>quest.GetProgramVariable<bool>("fight");
    static VRCPlayerApi.TrackingData Eye()=>player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);

    public static void CoastPair()
    {
        SessionState.SetBool(Key+".coastPair",true);
        Duels();
    }
    static void BeginDuels(UdonBehaviour[] all)
    {
        SessionState.EraseBool(Key+".duels");
        logbook=all.First(b=>b.name.Contains("Voyage"));
        rival=all.First(b=>b.name=="岸防 3");
        pilot=player.GetPlayerController();
        look=Resources.FindObjectsOfTypeAll<ClientSimDesktopTrackingProvider>()
            .FirstOrDefault(t=>t.gameObject.scene.IsValid() && t.isActiveAndEnabled);
        feet=pilot.GetComponent<CharacterController>();
        Assert(look && feet,"desktop ClientSim controller missing");
        duelChapter=2;duelEnd=7;duelWins=duelFailures=duelRetries=duelStage=duelRetry=0;
        const string errorFile="Logs/DawnImperfect.txt";
        imperfect=File.Exists(errorFile);
        defenseCycle=4;
        if(imperfect && int.TryParse(File.ReadAllText(errorFile).Trim(),out int interval) && interval>=4 && interval<=16)
            defenseCycle=interval;
        photoFinal=File.Exists("Logs/DawnDuelPhotos.txt");
        photographed=0;
        loadouts=null;trialResults=null;loadoutIndex=0;previousRound=-1;
        const string filter="Logs/DawnDuel.txt";
        const string weapons="Logs/DawnLoadout.txt";
        highRows=null;
        peak=File.Exists("Logs/DawnPeak.txt");
        string highFile=peak?"Logs/DawnPeak.txt":"Logs/DawnHigh.txt";
        if(File.Exists(highFile))
        {
            highRows=File.ReadAllText(highFile).Split(',').Select(token=>{
                token=token.Trim();
                if(token.Length!=3 || !int.TryParse(token,out int code) || code<(peak?300:200) || code>(peak?463:461) ||
                   code/10%10>6 || code%10>(peak?3:1))throw new ArgumentException("Invalid trial "+token+" in "+highFile);
                return code;
            }).ToArray();
            Assert(highRows.Distinct().Count()==highRows.Length,"duplicate DawnHigh trial");
            defenseCycle=8;imperfect=HighRow%2==1;photoFinal=false;
            Debug.Log($"DAWN DUEL {(peak?"PEAK":"HIGH")} order={string.Join(",",highRows)} cycle=8");
        }
        if(High || File.Exists(weapons))
        {
            loadouts=High?highRows.Select(code=>code/10%10).ToArray():File.ReadAllText(weapons).Trim().Split(',').Select(token=>{
                if(!int.TryParse(token.Trim(),out int id) || id<0 || id>6)
                    throw new ArgumentException("DawnLoadout.txt expects comma-separated weapon IDs 0..6");
                return id;
            }).ToArray();
            trialResults=(High?highRows:loadouts).Select(w=>w+":PENDING").ToArray();
            duelChapter=duelEnd=7;
            // This only extends the editor watchdog. Simulation runs at 1x.
            deadline=Math.Max(deadline,EditorApplication.timeSinceStartup+330.0*loadouts.Length+60);
            Debug.Log($"DAWN DUEL LOADOUT order={string.Join(",",loadouts)} attemptsPerEntry=1 maxSeconds=300 photos={photoFinal}");
        }
        else if(File.Exists(filter))
        {
            int single=int.Parse(File.ReadAllText(filter).Trim());
            Assert(single>=2 && single<=7,"DawnDuel.txt expects one chapter 2..7");
            duelChapter=duelEnd=single;
        }
        if(SessionState.GetBool(Key+".coastPair",false))
        {
            SessionState.EraseBool(Key+".coastPair");
            Assert(!Comparing,"coast pair needs an isolated test project");
            duelChapter=2;duelEnd=3;
        }
        Assert(!quest.GetProgramVariable<bool>("assist"),"duels require standard difficulty");
        Assert(Mathf.Approximately(Time.timeScale,1f),"duels require normal play clock");
        // Seed only completion milestones. Quest and Voyage derive loadout, max
        // health, resources and the fresh boss encounter from ordinary entry.
        int mask=(1<<(duelChapter-1))-1;
        quest.SetProgramVariable("history",8192|256|32768);
        quest.SetProgramVariable("belled",true);
        foreach(string key in new[]{"lamps","records","arms","tempered"})logbook.SetProgramVariable(key,mask);
        var legs=new int[8];
        for(int c=duelChapter;c<=duelEnd;c++)legs[c]=31|(c==7?511<<10:0);
        logbook.SetProgramVariable("saved",legs);
        duelBegin=EditorApplication.timeSinceStartup;
        Debug.Log($"DAWN DUEL RUN {duelChapter}..{duelEnd} solo normal shrine checkpoints; scripted walking, aiming, guard timing; Udon InputUse/Drop/Jump and Heal; imperfect={imperfect} cycle={(imperfect?defenseCycle:0)} timeScale={Time.timeScale}");
        wait=Time.time+.65f;
    }
    static void DuelStep()
    {
        int c=duelChapter;
        wait=Time.time+.48f;
        switch(duelStage)
        {
            case 0:
                Assert(QI("chapter")==0 && !Fighting(),"duel route must depart camp");
                if(Comparing)
                {
                    dr=null;
                    int[] save=new int[8];
                    save[7]=31|(511<<10); // Tool, route, elite, forge, shrine, six tickets and one path.
                    foreach(string key in new[]{"lamps","records","arms","tempered"})
                        logbook.SetProgramVariable(key,63);
                    logbook.SetProgramVariable("saved",save);
                    if(High)SeedHigh();
                    Assert(QI("trait")==0 && logbook.GetProgramVariable<int>("refined")==0,"fresh unrefined save required");
                    Assert(logbook.GetProgramVariable<int>("lamps")==63,"six prior lamps required");
                    Debug.Log($"DAWN DUEL CHECKPOINT trial={loadoutIndex+1}/{loadouts.Length} chapter=7 requested={ChosenWeapon} lamps=63 shrine={save[7]} refined=0");
                }
                else if(duelFailures>0)
                {
                    // Losing all three attempts must not be logged as a lamp
                    // earned in battle. Start an independent next checkpoint.
                    int previous=(1<<(c-1))-1;
                    if((logbook.GetProgramVariable<int>("lamps")&previous)!=previous)
                    {
                        foreach(string key in new[]{"lamps","records","arms","tempered"})
                            logbook.SetProgramVariable(key,previous);
                        var fresh=logbook.GetProgramVariable<int[]>("saved").ToArray();
                        fresh[c]=31|(c==7?511<<10:0);
                        logbook.SetProgramVariable("saved",fresh);
                        Debug.Log($"DAWN DUEL CHECKPOINT chapter={c} independent shrine after failed prior battle");
                    }
                }
                AimTarget(c+14);
                wait+=.4f;duelStage=1;break;
            case 1:
                Assert(QI("chapter")==c && quest.GetProgramVariable<bool>("atSea"),"duel departure "+c);
                Has(31);
                AimTarget(c*100+6);
                duelStage=2;break;
            case 2:
                Args(blade,"n",80+ChosenWeapon);blade.RunProgram("__0_Pick");
                duelStage=3;break;
            case 3:
                Assert(HeroInt("weapon")==ChosenWeapon && blade.GetProgramVariable<bool>("drawn"),"relic missing "+ChosenWeapon);
                Assert(!Fighting(),"duel gate already active");
                if(Comparing)CheckLoadout();
                AimTarget(c*100+7);
                StartDuel(c);
                duelStage=4;wait=Time.time;break;
            case 4:
                wait=Time.time;
                if(dr.frame==Time.frameCount)return;
                dr.frame=Time.frameCount;
                PlayDuel();
                break;
            case 5:
                AimTarget(c*100+8);
                wait+=.24f;duelStage=6;break;
            case 6:
                if(c<7)Has(64);else Has(512);
                NextDuel();
                break;
            case 7:
                NextDuel();
                break;
        }
    }
    static void CheckLoadout()
    {
        var team=quest.GetProgramVariable<int[]>("ids");
        Assert(team.Count(id=>id>0)==1 && team.Contains(player.playerId),"expected one local fighter");
        Assert(QI("maxHp")==160 && HeroFloat("hp")==160 && HeroFloat("focus")==100 &&
               HeroFloat("shield")==100 && HeroInt("bottles")==2 && HeroInt("steps")==2,"shrine resources differ");
        Assert(logbook.GetProgramVariable<int>("arms")==127 && logbook.GetProgramVariable<int>("tempered")==127 &&
               quest.GetProgramVariable<bool>("bladeReady") && blade.GetProgramVariable<bool>("upgraded"),"incomplete weapon unlock");
        if(High)VerifyHigh();
        else Assert(QI("difficulty")==1 && logbook.GetProgramVariable<int[]>("locker").All(n=>n==0),"standard prototype required");
        Assert(Mathf.Approximately(Time.timeScale,1f) && QI("trait")==0 &&
               logbook.GetProgramVariable<int>("refined")==0 && !quest.GetProgramVariable<bool>("assist"),"unfair loadout");
        Debug.Log($"DAWN DUEL VERIFY trial={loadoutIndex+1} player={player.playerId} requested={ChosenWeapon} equipped={HeroInt("weapon")} hp={HeroFloat("hp")} focus={HeroFloat("focus")} shield={HeroFloat("shield")} potions={HeroInt("bottles")} steps={HeroInt("steps")} refined=0 timeScale={Time.timeScale}"+(High?HighStats():" difficulty=1 style=0 emblem=none"));
    }
    static void NextDuel()
    {
        if(Comparing && loadoutIndex+1<loadouts.Length)
        {
            // Exit through the arena return marker before taking the flame.
            // Boarding the ferry would change the save used by the next trial.
            if(QI("chapter")==7)AimTarget(709);
            loadoutIndex++;duelRetry=0;duelStage=0;wait=Time.time+1f;return;
        }
        if(duelChapter==duelEnd)
        {
            if(Comparing)
                Debug.Log($"DAWN DUEL TOTAL requested={loadouts.Length} completed={duelWins+duelFailures} wins={duelWins} losses={duelFailures} results={string.Join(",",trialResults)}");
            string totals=$"DAWN DUEL COMPLETE wins={duelWins} failed={duelFailures} retries={duelRetries} total={duelWins+duelFailures} wallSec={EditorApplication.timeSinceStartup-duelBegin:F1}";
            Debug.Log(totals);End(High?trialResults.All(t=>t.EndsWith(":WIN")||t.EndsWith(":WIPE")):duelFailures==0,totals);return;
        }
        AimTarget(duelChapter*100+9);
        duelChapter++;duelRetry=0;duelStage=0;wait=Time.time+.82f;
    }
    static void StartDuel(int c)
    {
        Assert(Fighting() && !quest.GetProgramVariable<bool>("assist") && !rival.GetProgramVariable<bool>("aid"),"duel start or difficulty "+c);
        dr=new DuelRecord {
            chapter=c,attempt=duelRetry+1,wipe=QI("wipe"),maxHP=QI("maxHp"),
            weapon=HeroInt("weapon"),weaponName=blade.GetProgramVariable<string[]>("names")[HeroInt("weapon")],
            name=rival.GetProgramVariable<string[]>("titles")[c-2],
            cap=EnemyInt("cap"),bossHP=EnemyInt("hp"),checkedHit=EnemyInt("received"),
            start=Time.time,wall=Time.realtimeSinceStartup,report=Time.time+15,lastProgress=Time.time,
            prevHP=HeroFloat("hp"),prevShield=HeroFloat("shield"),lastParry=-1,lastEvade=HeroFloat("lastSpentStep"),actStamp=Time.time
        };
        Assert(dr.cap==dr.bossHP && dr.cap>0,"fresh boss");
        if(High)Assert(EnemyInt("tier")==HighRow/100 && dr.cap==(HighRow/100==2?2912:HighRow/100==3?3024:3136),"boss tier or HP "+HighRow);
        if(Comparing)
        {
            int round=EnemyInt("cycle");
            Assert(round>previousRound && QI("phase")==0 && QI("signal")==0 && EnemyInt("act")==0,"expected new final encounter");
            previousRound=round;
        }
        var codes=quest.GetProgramVariable<int[]>("codes");
        var cols=quest.GetProgramVariable<Collider[]>("targets");
        for(int i=0;i<3;i++)
        {
            int slot=Array.IndexOf(codes,c*100+10+i);
            Assert(slot>=0,"node missing "+i);
            dr.points[i]=cols[slot];
        }
        Debug.Log($"DAWN DUEL START chapter={c} boss={dr.name} attempt={dr.attempt} weapon={dr.weaponName} weaponId={dr.weapon} trial={loadoutIndex+1} bossHP={dr.cap} maxPlayerHP={dr.maxHP} walk={player.GetWalkSpeed():F2}"+(High?HighStats():""));
        // Log the gate frame as well. Do not wait for the spawn animation
        // before observing the first scripted attack.
        ObserveDuel(EnemyInt("move"),EnemyInt("stroke"));
    }
    static void DuelLog(string result)
    {
        var d=dr;
        if(Comparing && (result=="WIN" || result=="WIPE" || result=="TIMEOUT"))
            trialResults[loadoutIndex]=(High?HighRow:d.weapon)+":"+result;
        string final=d.chapter==7
            ?$" act={d.act} actMask={d.actMask} minGap={d.closest:F2} under1m30={d.clipped} actSeconds0to4={string.Join(",",d.actSeconds.Select(v=>v.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)))} casts15to19={string.Join(",",d.signatures)} lamps1={d.wardOne} lamps2={d.wardTwo}"
            :"";
        Debug.Log($"DAWN DUEL {result} chapter={d.chapter} boss={d.name} weapon={d.weaponName} attempt={d.attempt} retries={d.attempt-1} seconds={Time.time-d.start:F2} wallSec={Time.realtimeSinceStartup-d.wall:F2} "+
            $"enemyHP={d.bossHP}/{d.cap} dealt={d.cap-d.bossHP} playerHP={d.prevHP:F0}/{d.maxHP} taken={d.taken} healed={d.healing} potions={d.heals} "+
            $"attackInputs={d.inputs} attacks={d.swings} skills={d.skills} damageTicks={d.hits} ripostes={d.ripostes} guardInputs={d.guards} blocks={d.blocks} parries={d.parries} "+
            $"dodgeInputs={d.dodges} dodged={d.evades} perfect={d.perfect} windups={d.casts} resolves={d.contacts} openings={d.opens} nodeInputs={d.uses} nodeActivations={d.nodes} phase={QI("phase")} metres={d.distance:F1} "+
            $"imperfect={imperfect} opportunities={d.opportunities} intentionalMiss={d.skipped} earlyInputs={d.early} weaponId={d.weapon} trial={loadoutIndex+1}"+final+(High?HighStats():d.weapon==5?$" lanceSaves={d.lanceSaves} lanceSaved={d.lanceSaved}":""));
    }

    static void DuelAction(string detail)
    {
        if(!Comparing)return;
        Debug.Log($"DAWN DUEL ACTION trial={loadoutIndex+1} weaponId={dr.weapon} t={Time.time-dr.start:F3} act={dr.act} phase={QI("phase")} enemyHP={EnemyInt("hp")} hp={HeroFloat("hp"):F0} {detail}");
    }
    static void ObserveAct(int move)
    {
        var d=dr;
        if(d.chapter!=7)return;
        int act=d.act<0 || (Fighting() && QI("wipe")==d.wipe) ? EnemyInt("act") : d.act;
        Assert(act>=0 && act<5,"invalid guardian act "+act);
        // Attribute each interval to the act visible at its start. Include
        // charge, stagger, lantern puzzles and movement in the real duration.
        d.actSeconds[d.act<0?act:d.act]+=Time.time-d.actStamp;
        d.actStamp=Time.time;
        if(d.act!=act)
        {
            d.act=act;d.actMask|=1<<act;
            DuelLog("ACT");
        }
        if(photoFinal && player.GetPosition().z>=77 && move>=15 && move<=19 && (d.signaturePhotos&(1<<move))==0)
        {
            double until=rival.GetProgramVariable<double>("deadline")-Networking.GetServerTimeInSeconds();
            if(until>.48 && until<=.7)
            {
                d.signaturePhotos|=1<<move;
                string code="FinalMove"+move+"_W"+d.weapon;
                Photo(code);
                Debug.Log($"DAWN DUEL PHOTO name={code} act={act} move={move} before={until:F3}");
            }
        }
    }
    static void ObserveDuel(int move,int serial)
    {
        var d=dr;
        ObserveAct(move);
        float hp=HeroFloat("hp"),shield=HeroFloat("shield");
        int rivalHP=EnemyInt("hp");
        if(d.chapter==7 && player.GetPosition().z>=77 && Fighting() && QI("wipe")==d.wipe && hp>0)
        {
            float gap=Flat(Eye().position-rival.transform.position).magnitude;
            d.closest=Mathf.Min(d.closest,gap);
            if(gap<1.3f)d.clipped++;
        }
        if(High || d.weapon==5)
        {
            d.lanceSaves=Math.Max(d.lanceSaves,HeroInt("lanceSaves"));
            d.lanceSaved=Math.Max(d.lanceSaved,HeroInt("lanceSaved"));
        }
        if(peak && d.weapon==1)
        {
            d.windThrows=Math.Max(d.windThrows,HeroInt("windThrows"));
            d.windReturns=Math.Max(d.windReturns,HeroInt("windReturns"));
            d.windRescues=Math.Max(d.windRescues,HeroInt("windRescues"));
        }
        if(peak && d.weapon==2)
        {
            d.flowCasts=Math.Max(d.flowCasts,HeroInt("flowCasts"));
            d.flowEvades=Math.Max(d.flowEvades,HeroInt("flowEvades"));
        }
        if(QI("wipe")!=d.wipe)return; // Already restored. Do not count the respawn as healing.
        int loss=Mathf.RoundToInt(d.prevHP-hp);
        if(loss>0)d.taken+=loss;
        if(loss<0)d.healing-=loss;
        if(shield<d.prevShield && shield>0)d.blocks++;
        d.prevHP=hp;d.prevShield=shield;
        if(rivalHP<d.bossHP){d.hits++;d.bossHP=rivalHP;d.lastProgress=Time.time;}
        float riposte=HeroFloat("riposteTo");
        if(riposte>0 && riposte!=d.lastParry)
        {
            d.lastParry=riposte;
            if(HeroInt("riposte")==3)d.parries++;
            if(HeroInt("riposte")==4)d.perfect++;
        }
        float dodge=HeroFloat("lastSpentStep");
        if(dodge>d.lastEvade){d.lastEvade=dodge;d.evades++;}
        if(serial!=d.seen)
        {
            d.seen=serial;
            if(AttackMove(move))
            {
                d.casts++;
                if(move>=15)d.signatures[move-15]++;
                DuelAction($"bossMove={move} stroke={serial} windup={rival.GetProgramVariable<float>("duration"):F3}");
            }
            if(move==12){d.opens++;d.openAt=d.contacts;d.node=-1;}
        }
        int landed=rival.GetProgramVariable<int>("received");
        // An on-contact parry can immediately replace the active stroke with
        // the Open pose. Count the actual received serial even in that frame.
        if(landed>0 && d.checkedHit!=landed)
        {
            d.checkedHit=landed;d.contacts++;
        }
        if(QI("phase")!=d.lastPhase)
        {
            d.lastPhase=QI("phase");d.node=-1;
            if(d.lastPhase>0)DuelLog("PHASE");
        }
    }


    static Vector3 Flat(Vector3 v){v.y=0f;return v;}
    static void WalkDuel(Vector3 goal)
    {
        Vector3 before=player.GetPosition();
        Vector3 stepTo=Flat(goal-before);
        if(stepTo.magnitude<.08f)return;
        feet.Move(Vector3.ClampMagnitude(stepTo,Mathf.Min(.1f,Time.deltaTime)*player.GetWalkSpeed()));
        dr.distance+=Flat(player.GetPosition()-before).magnitude;
    }
    static bool LookDuel(Vector3 target)
    {
        var e=Eye();
        Vector3 aim=(target-e.position).normalized;
        if(aim.sqrMagnitude<.1f)return false;
        Vector3 facing=e.rotation*Vector3.forward;
        if(Vector3.Dot(facing,aim)<.99998f)
        {
            // Desktop tracking controls pitch. Out of a station ClientSim's
            // body controller, rather than its tracking provider, owns yaw.
            Vector3 turn=Vector3.RotateTowards(facing,aim,Time.deltaTime*5.3f,0);
            if(Flat(turn).sqrMagnitude>.001f)pilot.LookTowardsPoint(player.GetPosition()+Flat(turn));
            look.LookTowardsPoint(Eye().position+turn*5f);
        }
        return Vector3.Dot(Eye().rotation*Vector3.forward,aim)>.998f;
    }
    static bool UseDuelNode(bool ward,int move)
    {
        var d=dr;int current=QI("signal");
        if(!ward && (d.chapter==7 || current==7 || move==12 || d.contacts<=Mathf.Max(0,d.openAt)))return false;
        if(d.press || Time.time<d.nextNode || Time.time<d.nextInput)return false;
        if(d.chapter==5)d.node=d.bossHP*100/d.cap>50?1:2;
        else if(d.node<0 || (current&(1<<d.node))!=0)
        {
            d.node=-1;float nearest=float.MaxValue;
            for(int i=0;i<3;i++)
            {
                float dist=Vector3.Distance(Eye().position,d.points[i].bounds.center);
                if((current&(1<<i))==0 && dist<nearest){nearest=dist;d.node=i;}
            }
        }
        if(d.node<0)return false;
        Collider col=d.points[d.node];
        var spot=col.bounds.center;
        float reach=ward?22f:4.4f;
        if(Vector3.Distance(Eye().position,spot)>reach-.15f)
        {
            WalkDuel(spot);LookDuel(spot);return true;
        }
        if(!LookDuel(spot))return true;
        var e=Eye();
        if(!Physics.Raycast(e.position,e.rotation*Vector3.forward,out var hit,reach,1<<28,QueryTriggerInteraction.Collide)||hit.collider!=col)
        {
            WalkDuel(spot);return true;
        }
        Button("_inputUse",true);Button("_inputUse",false);
        d.uses++;d.nextNode=Time.time+.31f;d.nextInput=d.nextNode;
        if(QI("signal")!=current)
        {
            d.nodes++;
            if(ward && QI("phase")==1)d.wardOne++;
            if(ward && QI("phase")==3)d.wardTwo++;
        }
        DuelAction($"lamp={d.node+1} before={current} after={QI("signal")}");
        d.node=-1;
        return true;
    }
    static void EndDuelInputs()
    {
        // A wipe cancels Blade input itself. At victory, release any remaining
        // held controls after the game has already closed the encounter.
        if(dr.guarding)Button("_inputDrop",false);
        if(dr.press)Button("_inputUse",false);
        dr.guarding=dr.press=false;
    }
    static void ReleaseDuelAttack()
    {
        float old=HeroFloat("attackAt");
        Button("_inputUse",false);
        dr.press=false;dr.nextInput=Time.time+.083f;
        if(HeroFloat("attackAt")<=old)return;
        dr.swings++;
        int attack=HeroInt("move");
        DuelAction($"swing={dr.swings} attack={attack} focus={HeroFloat("focus"):F1}");
        if(attack==5)
        {
            if(!Comparing && dr.skills==0 && (photographed&(1<<dr.chapter))==0)dr.captureAt=Time.time+.217f;
            dr.skills++;dr.nextField=Time.time+(dr.weapon==6?15f:dr.weapon==1?6f:2.3f);
        }
        if(attack==3 || attack==4)dr.ripostes++;
    }
    static void PlayDuel()
    {
        var d=dr;
        int move=EnemyInt("move"),serial=EnemyInt("stroke");
        float now=Time.time,age=now-d.start;
        ObserveDuel(move,serial);
        // Inspect the real, local impact pool while the flash is on screen.
        // The first lantern move can be a ward with no hit. Wait for a strike.
        if(!Comparing && !imperfect && !d.contactPhoto && d.swings>0)
        {
            float strike=HeroFloat("knockAt");
            if(strike>=d.start && now-strike>=.058f && now-strike<=.139f)
            {
                int j=1-HeroInt("localLand");
                if(blade.GetProgramVariable<int[]>("flower")[j]==d.weapon)
                {
                    var origin=quest.GetProgramVariable<Vector3>("impact");
                    var place=blade.GetProgramVariable<Vector3[]>("landAt")[j];
                    var factor=blade.GetProgramVariable<float[]>("flashScale")[j];
                    float depth=Vector3.Distance(origin,place);
                    float gap=Vector3.Distance(Eye().position,place);
                    var ps=blade.GetProgramVariable<ParticleSystem[]>("scatter")[d.weapon];
                    Debug.Log($"WEAVE CONTACT chapter={d.chapter} offset={depth:F3} eye={gap:F2} scale={factor:F2} sparks={ps.particleCount}");
                    Assert(factor>0 && factor<=1f && ps.particleCount>0 && depth>.01f && depth<1.5f,
                        "bad hit plane "+d.chapter);
                    Photo("AtelierImpact"+d.chapter);
                    d.contactPhoto=true;
                }
            }
        }
        if(d.captureAt>0 && now>=d.captureAt)
        {
            d.captureAt=0;photographed|=1<<d.chapter;
            Photo("Cast"+d.chapter);
            Debug.Log($"DAWN DUEL PHOTO chapter={d.chapter} delay={now-HeroFloat("attackAt"):F3}");
        }
        if(!Fighting())
        {
            EndDuelInputs();
            wait=now+.61f;
            if((State()&32)!=0)
            {
                DuelLog("WIN");
                Assert(d.bossHP==0 && d.swings>0 && d.contacts>0,"duel completion evidence");
                if(d.chapter==7)Assert(QI("phase")==4,"both final wards");
                if(Comparing)Assert(d.wardOne>=2 && d.wardTwo>=2,"both lantern sequences require two activations");
                duelWins++;duelStage=Comparing?7:5;return;
            }
            Assert(QI("wipe")>d.wipe,"duel interrupted");
            DuelLog("WIPE");
            if(!Comparing && duelRetry<2){duelRetry++;duelRetries++;duelStage=1;wait+=.8f;return;}
            duelFailures++;duelStage=7;return;
        }
        if(age>=300)
        {
            DuelLog("TIMEOUT");
            duelFailures++;
            if(!Comparing){End(false,"duel timeout after 300 seconds");return;}
            // Record the loss first. Only if another trial remains, leave the
            // party via Quest's normal departure command to reset the match.
            if(loadoutIndex+1<loadouts.Length)
            {
                Debug.Log("DAWN DUEL CLEANUP after timeout: leave party");
                Args(quest,"n",22);Args(quest,"data",0);quest.RunProgram("__0_Send");
            }
            duelStage=7;wait=now+1;return;
        }
        if(d.prevHP<=0 || d.bossHP<=0 || quest.GetProgramVariable<bool>("dead"))
        {
            Assert(now-d.lastProgress<36,"duel resolution timeout");return;
        }
        if(age<.38f || player.GetPosition().z<77)
        {
            Assert(age<4,"duel spawn timeout");return;
        }
        if(now>=d.report)
        {
            DuelLog("TICK");
            d.report=now+15;
            var eye=Eye();
            Debug.Log($"DAWN DUEL TRACE player={eye.position} look={eye.rotation*Vector3.forward} enemy={rival.transform.position} move={move} node={d.node} mask={QI("signal")} attackReady={HeroFloat("nextAttack")-now:F2} focus={HeroFloat("focus")} held={d.press}");
        }
        Assert(!quest.GetProgramVariable<bool>("assist") && HeroInt("weapon")==d.weapon &&
               Mathf.Approximately(Time.timeScale,1f),"unexpected combat settings");
        if(d.prevHP<=d.maxHP*.55f && HeroInt("bottles")>0)
        {
            int before=HeroInt("bottles");
            blade.SendCustomEvent("Heal"); // Same public handler as desktop H.
            if(HeroInt("bottles")<before)
            {
                d.heals++;
                d.healing+=Mathf.RoundToInt(HeroFloat("hp")-d.prevHP);
                d.prevHP=HeroFloat("hp");
                DuelAction($"heal={d.heals} potions={HeroInt("bottles")}");
            }
        }
        bool ward=d.chapter==7 && (QI("phase")==1 || QI("phase")==3);
        double eta=rival.GetProgramVariable<double>("deadline")-Networking.GetServerTimeInSeconds();
        bool threat=AttackMove(move) && eta>-.12 && !ward;
        Vector3 spot=rival.transform.position;
        Vector3 chest=spot+Vector3.up*rival.GetProgramVariable<float[]>("heights")[d.chapter-2]*(move==12?.78f:1);
        if(d.guarding && now>=d.guardUntil)
        {
            Button("_inputDrop",false);d.guarding=false;
        }
        if(d.press && now>=d.releaseAt)
        {
            if(Strafe && d.weapon==2 && blade.GetProgramVariable<bool>("pressing") &&
               !blade.GetProgramVariable<bool>("flowing") && now-HeroFloat("pressTime")>=.34f &&
               now-HeroFloat("pressTime")<.44f)d.releaseAt=HeroFloat("pressTime")+.46f;
            else ReleaseDuelAttack();
        }
        if(threat && eta<.44)
        {
            // The telegraph deadline is read only. Defend on a real frame;
            // Blade judges late and early inputs with the live contact time.
            LookDuel(rival.GetProgramVariable<Vector3>("origin")+Vector3.up*1.4f);
            if(eta>0 && d.defended!=serial)
            {
                if(d.decision!=serial)
                {
                    d.decision=serial;
                    d.response=imperfect?d.opportunities%defenseCycle:0;
                    d.opportunities++;
                }
                if(d.response==2)
                {
                    d.skipped++;d.defended=serial;
                    DuelAction($"skip stroke={serial} move={move}");
                    return;
                }
                bool early=d.response==1;
                bool block=move==0 || move==1 || move==5 || move==7 || move==8 || move==19;
                bool canGuard=block && HeroFloat("shield")>46 && HeroFloat("freeDefendAt")<=now;
                if(canGuard && eta<=(early?.325:.138))
                {
                    if(early)d.early++;
                    Button("_inputDrop",true);d.guards++;
                    d.guarding=true;d.guardUntil=now+(float)eta+.10f;
                    d.defended=serial;
                    DuelAction($"guard stroke={serial} move={move} eta={eta:F3} early={early}");
                }
                else if(!canGuard && eta<=(early?.325:.15))
                {
                    if(early)d.early++;
                    Button("_inputJump",true);Button("_inputJump",false);
                    d.dodges++;d.defended=serial;
                    DuelAction($"dodge stroke={serial} move={move} eta={eta:F3} early={early}");
                }
            }
            return;
        }
        if(d.guarding)return;
        if(!d.press && (!threat || eta>.74) && UseDuelNode(ward,move))return;
        if(ward || move==14)return;

        Vector3 here=player.GetPosition();
        Vector3 delta=Flat(spot-here);
        float dist=delta.magnitude;
        float ideal=d.weapon==0?2.56f:d.weapon==3?2.87f:d.weapon==5?3.86f:d.weapon==6?3.9f:6.2f;
        Vector3 center=new Vector3((d.chapter-1)*180f,0,90);
        Vector3 radial=dist>.04f?-delta.normalized:Vector3.back;
        var goal=center+Vector3.ClampMagnitude(Flat(spot+radial*ideal-center),9.85f);
        bool blocked=d.chapter!=7 && Physics.Raycast(Eye().position,(chest-Eye().position).normalized,
            4.4f,1<<28,QueryTriggerInteraction.Collide);
        // The use ray takes priority over attacks, including a device behind
        // the target. Step sideways to get a clear line through the arena.
        if(blocked)goal=center+Vector3.ClampMagnitude(Flat(goal-center+Vector3.Cross(radial,Vector3.up)*3.65f),9.9f);
        // Use the real CharacterController; motion stays inside the same arena leash.
        if(Strafe && Mathf.Abs(dist-ideal)<1.20f)
        {
            float side=Mathf.FloorToInt(age/2.6f)%2==0?1f:-1f;
            goal=center+Vector3.ClampMagnitude(Flat(goal-center+Vector3.Cross(radial,Vector3.up)*side*1.6f),9.85f);
        }
        if(Strafe || Mathf.Abs(dist-ideal)>.24f || blocked)WalkDuel(goal);
        bool aimed=LookDuel(chest);
        if(!aimed || d.press || blocked || now<d.nextInput || now<HeroFloat("nextAttack") || now<HeroFloat("brokenTo"))return;
        if(d.weapon==1 && HeroFloat("returnAt")>0)return;
        float reach=blade.GetProgramVariable<float[]>("reach")[d.weapon]+.75f;
        if(Vector3.Distance(Eye().position,chest)>reach)return;
        bool counter=HeroFloat("riposteTo")>now+.08f;
        float charge=blade.GetProgramVariable<float[]>("charges")[d.weapon]+.04f;
        float focus=HeroFloat("focus");
        bool skill=!counter && now>=d.nextField && focus>=blade.GetProgramVariable<int[]>("costs")[d.weapon];
        if(d.weapon==6 && move==12)skill=false;
        // On mobile staff runs, attempt the shorter release, holding to the
        // original threshold if movement was interrupted or blocked.
        bool mobileStaff=Strafe && d.weapon==2;
        if(mobileStaff)charge=.38f;
        bool carry=mobileStaff && skill && threat && eta>=.48 && eta<=1.05 &&
                   !(move==0 || move==1 || move==5 || move==7 || move==8 || move==19);
        float wind=d.weapon==3?.50f:.33f;
        if(threat && !carry && eta<charge+wind+.23f)skill=false;
        if(threat && eta<(d.weapon==3?.80f:.48f))return;
        Button("_inputUse",true);
        d.inputs++;d.press=true;d.releaseAt=now+(carry?(float)eta+.19f:skill?charge:.064f);
        if(carry)DuelAction($"staffCarry stroke={serial} eta={eta:F3}");
    }
}
