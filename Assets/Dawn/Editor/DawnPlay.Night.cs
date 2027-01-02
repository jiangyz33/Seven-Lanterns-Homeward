using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.ClientSim;
using VRC.SDK3.Persistence;
using VRC.Udon;

// ClientSim runs on a disposable COPY. The controller owns heading and walking.
// Combat uses the shipped Udon input events at 1x. No life, damage, AI, cooldown,
// focus, blessing or reward writes are made by this harness.
public static partial class DawnPlay
{
    public static void Night(){SessionState.SetInt(Key+".night",1);Run();}
    public static void ShortCrossing(){SessionState.SetInt(Key+".night",2);Run();}
    public static void NightWipe(){SessionState.SetInt(Key+".night",4);Run();}
    // A normal start. Play at least four full circuits and continue to the
    // next dock if a missed pursuit would leave the last charm locked.
    public static void NightMarathon(){SessionState.SetInt(Key+".night",12);Run();}
    public static void NightCircuit(){SessionState.SetInt(Key+".night",5);Run();}
    public static void NightGuide(){SessionState.SetInt(Key+".night",6);Run();}
    public static void NightCrew(){SessionState.SetInt(Key+".night",8);Run();}
    public static void NightAsh(){SessionState.SetInt(Key+".night",9);Run();}
    static float votedAt;
    static bool crewFreed;
    static VRCPlayerApi[] passengers;
    static void FillCrew()
    {
        // ClientSim has no second client or wire transport. Give the party
        // three real simulator objects as inactive peers for seat testing.
        passengers=VRCPlayerApi.GetPlayers(new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()]).
            Where(p=>Utilities.IsValid(p)&&!p.isLocal&&p.displayName.StartsWith("WatchGuest")).ToArray();
        Assert(passengers.Length==3,"three guests");
        visitors=new[]{player,passengers[0],passengers[1],passengers[2]};
        int[] Seats()=>quest.GetProgramVariable<int[]>("benches");
        Assert(Seats()[0]==player.playerId && quest.GetProgramVariable<int[]>("itinerary")[0]==8 &&
             quest.GetProgramVariable<int[]>("ids").All(id=>id==0),"captain and night itinerary");
        // Use the actual network receiver. There should be no active run
        // before the leader checks the final crew and chooses Start here.
        for(int guest=1;guest<4;guest++)ReceiveLobby(guest,"Board",810,0,0,0,0);
        int version=quest.GetProgramVariable<int[]>("planVersion")[0];
        for(int guest=1;guest<4;guest++)ReceiveLobby(guest,"Board",816,0,0,0,(version*8+1)*2);
        Assert(Seats().Take(4).SequenceEqual(visitors.Select(p=>p.playerId)) && QI("crewReady")==15 &&
               !Qb("journey"),"crew acknowledged night at the same table");
        Debug.Log("PIER NIGHT READY PASS table=1 seats=4 destination=8 ready=4");
        votedAt=-1;crewFreed=false;
    }
    static void CheckCrew(int phase,int wave)
    {
        if(nightMode!=8 || crewFreed || votedAt<0)return;
        if(phase==4)
        {
            Assert(NA("chosen")[0]!=0&&NA("chosen")[1]==0,"awaiting other seats");
            if(Time.time-votedAt>29)throw new Exception("silent peers held the dock");
            return;
        }
        float delay=Time.time-votedAt;
        Assert(wave==4 && phase==1 && NA("deck").All(d=>d!=0),"default blessing missing");
        Assert(delay>18f && delay<30f,"timeout too long or too short "+delay);
        Debug.Log($"NIGHT CREW timeout={delay:F2}s blessings={string.Join("/",NA("deck"))}");
        foreach(var p in passengers)ClientSimMain.RemovePlayer(p);
        crewFreed=true;
    }
    public static void NightHundred(){SessionState.SetInt(Key+".night",7);Run();}
    static int NightPeak()=>BI(nightMode==7?"highest":"best");
    static int reliefs,attempts,completed,visible,earnedOil,wishShows,centuryPacks;
    static float challengeNext;
    static void TallyRite()
    {
        if(nightMode!=7)return;
        if(NI("wonSeal")==NI("spawn"))
        {
            int d=((nightCast-1)/3)%3;
            completed|=1<<d;
            wishShows++;
            Debug.Log($"NIGHT RITE wave={nightCast} group={NI("squad")} type={d} solved=1 bank={NI("secrets")}");
        }
    }
    // Only move, look and tap a weapon. In particular, do not call the
    // objective, hit, healing, reward or network events directly.
    static bool TryRitual()
    {
        int wave=nightCast;
        if(nightMode!=7 || wave%3==0 || NI("wonSeal")==NI("spawn"))return false;
        int d=(wave-1)/3%3;
        bool first=(completed&(1<<d))==0;
        if(!first && NI("squad")>0)return false;
        float now=Time.time,elapsed=now-nightStart;
        if(elapsed>(d==1?7f:4f))return false;
        int w=nightWeapon;
        if(d!=1 && (w!=2 && w!=4 && w!=5))return false;
        var marks=view.GetProgramVariable<MeshFilter[]>("beacons");
        if(!marks[0].gameObject.activeInHierarchy)return false;
        int n=0;
        if(d==2)
        {
            int seed=NI("seed"),squad=NI("squad");
            int key=(seed/11+wave*2+squad*2+wave/9)%3;
            var shapes=view.GetProgramVariable<Mesh[]>("signals");
            n=Array.FindIndex(marks,value=>value.sharedMesh==shapes[30+key]);
            Assert(n>=0&&marks.All(x=>x.gameObject.activeInHierarchy),"visible answer on deck");
        }
        var spot=marks[n].transform.position;
        bool facing=LookDuel(spot);
        if(facing && (visible&(1<<d))==0)
        {
            Photo("Ritual"+(d+1));visible|=1<<d;
        }
        if(nightHeld && now>=nightPress)
        {
            Button("_inputUse",false);nightHeld=false;nightNext=now+.073f;
        }
        if(HeroFloat("attackAt")>nightHitAt){nightHitAt=HeroFloat("attackAt");nightSwings++;}
        if(HeroFloat("hp")<nightHp)nightLost+=Mathf.RoundToInt(nightHp-HeroFloat("hp"));
        nightHp=HeroFloat("hp");
        var p=Flat(spot-player.GetPosition());
        if(d==1)
        {
            if(p.sqrMagnitude>1.87f)feet.Move(Vector3.ClampMagnitude(p,Time.deltaTime*player.GetWalkSpeed()));
            return true;
        }
        if(p.magnitude>(w==5?4f:13f))
            feet.Move(Vector3.ClampMagnitude(p,Time.deltaTime*player.GetWalkSpeed()));
        if(!facing||p.magnitude>(w==5?4.52f:14f) || nightHeld || now<challengeNext || HeroFloat("nextAttack")>now)return true;
        challengeNext=now+.73f;attempts++;
        Button("_inputUse",true);nightHeld=true;nightPress=now+.084f;nightPressCount++;
        return true;
    }
    static UdonBehaviour watch,view,journal;
    static int NI(string key)=>watch.GetProgramVariable<int>(key);
    static int BI(string key)=>journal.GetProgramVariable<int>(key);
    static int[] NA(string key)=>watch.GetProgramVariable<int[]>(key);
    static bool Afloat()=>quest.GetProgramVariable<bool>("atNight");
    static bool OpenBook()=>quest.GetProgramVariable<GameObject>("menu").activeSelf&&QI("pick")==71;
    static bool Qb(string name)=>quest.GetProgramVariable<bool>(name);
    static int nightMode,nightStep,nightSpin,nightLength,nightLast,nightFrame,nightCast,nightWaves,nightDeaths,nightTotal,nightWeaponBits,nightWipe;
    static int nightPreXP,nightPreRoute,nightPulses,nightBlocks,nightEvades,nightAttacks,nightSkills,nightLost;
    static int nightPressCount,nightGuardCount,nightDefend,nightSwings,nightPrevOil,nightPrevHits,nightNextSeat;
    static float nightStart,nightNext,nightDefended,nightLift,nightPress,nightTurn,nightAge,nightHp,nightHitAt,nightField;
    static bool nightGuard,nightHeld,nightShots,nightVictory,nightMistake;
    static readonly int[] rotation={0,2,3,4,1,6,5,0,2,1,3,4,6,5};
    static int nightWeapon,nightPeak,nightTicks,nightTurns,nightTrace;
    static int nightSeal,nightSequence,nightOpportunities,nightMissed;
    static float nightTravel,nightPhotoAt;
    static void BeginNight(UdonBehaviour[] all)
    {
        sailing=SessionState.GetInt(PassageKey,0);
        nightMode=SessionState.GetInt(Key+".night",0);
        SessionState.EraseInt(Key+".night");
        watch=all.First(x=>x.name.Contains("NightWatch"));
        view=all.First(x=>x.name.Contains("NightView"));
        journal=all.First(x=>x.name.Contains("LanternBook"));
        logbook=all.First(x=>x.name.Contains("Voyage"));
        pilot=player.GetPlayerController();
        look=Resources.FindObjectsOfTypeAll<ClientSimDesktopTrackingProvider>()
            .FirstOrDefault(t=>t.gameObject.scene.IsValid()&&t.isActiveAndEnabled);
        feet=pilot.GetComponent<CharacterController>();
        Assert(feet&&look&&Mathf.Abs(Time.timeScale-1)<.0001f,"requires 1x and desktop ClientSim");
        nightStep=nightSpin=nightWaves=nightDeaths=nightTotal=nightWeaponBits=nightBlocks=nightEvades=nightLost=0;
        nightAge=Time.time;
        nightOpportunities=nightMissed=0;
        reliefs=attempts=completed=visible=earnedOil=wishShows=centuryPacks=0;
        challengeNext=0;
        nightFrame=nightLast=-1;nightPulses=nightAttacks=nightSkills=0;
        OpenReel();
        nightShots=(nightMode==1||nightMode==2)&&snapshots==null;
        nightLength=nightMode==12?36:nightMode==10?18:nightMode==2?3:nightMode==4?4:nightMode==5?14:nightMode==6?6:nightMode==7||nightMode==9?9:nightMode==8?4:10;
        nightPreXP=VoyageInt("xp");nightPreRoute=VoyageInt("lamps");
        nightWipe=QI("wipe");
        deadline=EditorApplication.timeSinceStartup+(nightMode==12?3400:nightMode==3?1550:nightMode==2?195:820);
        Debug.Log($"NIGHT START mode={nightMode} xp={nightPreXP} lamp={nightPreRoute} tier={QI("difficulty")} stage={NI("stage")} hp={HeroFloat("hp")} timescale={Time.timeScale}");
        if(sailing>=2){ReadCargo();return;}
        Assert(BI("oil")==0&&BI("best")==0,"new log on isolated scene");
        if(nightMode==11){BeginGrip();return;}
        if(nightMode==3){StartPatrol();return;}
        if(nightShots)Photo("NightStart");
    }
    static void PickWeapon(int id)
    {
        Args(blade,"n",id);blade.RunProgram("__0_Pick");
    }
    static void NightTap(int n)
    {
        Use(n);wait=Time.time+.35f;
    }
    static void ReleaseNight()
    {
        if(nightGuard)Button("_inputDrop",false);
        if(nightHeld)Button("_inputUse",false);
        nightGuard=nightHeld=false;
    }
    static void NewWave()
    {
        ReleaseNight();
        nightVictory=false;nightLast=NI("spawn");nightCast=NI("stage");
        nightStart=Time.time;nightTurn=nightStart+.34f;nightField=nightStart;
        nightPeak=NightPeak();nightTicks=nightTurns=nightTrace=0;nightTravel=0;
        nightSeal=nightSequence=0;nightPhotoAt=0;
        nightPressCount=nightGuardCount=nightSwings=0;
        nightPrevOil=BI("oil");nightPrevHits=NA("pulse")[0];
        nightDefended=HeroFloat("deflectAt");nightDefend=-1;
        nightHitAt=HeroFloat("attackAt");nightHp=HeroFloat("hp");
        nightNextSeat=-1;nightMistake=false;
        nightTotal+=NI("count");
        Debug.Log($"NIGHT ARRIVE at={NI("station")} wave={nightCast} spawn={nightLast} count={NI("count")} units={string.Join("/",NA("kind").Take(NI("count")))} hp={string.Join("/",NA("life").Take(NI("count")))} omen={NI("omen")} tier={NI("mode")} player={player.GetPosition()}");
    }
    static void NightStep()
    {
        // Editor update can be invoked more than once for a game frame.
        // Clear the common 420 ms UI wait even on the duplicate callback.
        wait=Time.time;
        if(Time.frameCount==nightFrame)return;
        nightFrame=Time.frameCount;
        float now=Time.time;
        wait=now+.305f;
        if(nightMode==11){NightHandsStep();return;}
        if(nightMode==3){PatrolStep();return;}
        if(nightStep>=90){Revisit();return;}
        switch(nightStep)
        {
        case 0:
            if(sailing==2){quest.SendCustomEvent("ShowBook");NightTap(60);nightStep=40;return;}
            Assert(Qb("restored"),"save restoration");
            NightTap(48);break;
        case 1:
            Assert(OpenBook(),"starship opens night log");
            if(nightShots)Photo("NightMenu");
            NightTap(49);break;
        case 2:
            Assert(QI("pick")==13,"title returns to inventory");
            if(nightShots)Photo("NightBag");
            NightTap(49);break;
        case 3:
            Assert(OpenBook(),"title reopens night log");
            NightTap(61);break;
        case 4:
            Assert(BI("page")==1,"weapon section");
            if(nightShots)Photo("NightProfessions");NightTap(62);break;
        case 5:
            Assert(BI("page")==2,"bestiary");
            if(nightShots)Photo("NightBestiary");NightTap(63);break;
        case 6:
            Assert(BI("page")==3,"store");
            NightTap(56);break;
        case 7:
            Assert(BI("oil")==0&&BI("charm")==0,"no oil purchase rejected");
            if(nightMode==8)
            {
                ClientSimMain.SpawnRemotePlayer("WatchGuest_A");
                ClientSimMain.SpawnRemotePlayer("WatchGuest_B");
                ClientSimMain.SpawnRemotePlayer("WatchGuest_C");
                nightStep=50;wait=now+1.35f;return;
            }
            if(nightMode==9){NightTap(49);nightStep=51;return;}
            if(nightMode==7){NightTap(60);nightStep=40;return;}
            if(nightMode==6)
            {
                NightTap(66);nightStep=30;return;
            }
            NightTap(65);wait=now+.85f;break;
        case 8:
            Assert(Qb("procession")== (nightMode==7),"selected route");
            if(nightMode==8)
                Assert(Qb("closedTrip") && quest.GetProgramVariable<int[]>("ids").SequenceEqual(visitors.Select(p=>p.playerId)) &&
                    quest.GetProgramVariable<int[]>("benches").All(id=>id==0),"night launch from table");
            Assert(Qb("journey") && Afloat() && QI("chapter")==0 && HeroFloat("hp")>0,$"start trial journey={Qb("journey")} afloat={Afloat()} count={string.Join("/",quest.GetProgramVariable<int[]>("ids"))} slot={QI("slot")} pick={QI("pick")}");
            Assert((player.GetPosition()-watch.GetProgramVariable<Vector3>("pier")).magnitude<9,"spawn on pier");
            Assert(view.GetProgramVariable<GameObject>("arena").activeInHierarchy,"arena on");
            PickWeapon(88);break;
        case 9:
            Assert(blade.GetProgramVariable<bool>("selecting"),"wheel opens");
            if(nightShots)Photo("NightWheel");
            PickWeapon(88);break;
        case 10:
            if(nightSpin<7)
            {
                PickWeapon(80+nightSpin);
                Assert(HeroInt("weapon")==nightSpin,"night loan "+nightSpin);nightSpin++;return;
            }
            PickWeapon(80);break;
        case 11:DriveWaves();return;
        case 12:
            Assert(OpenBook(),"manual log after crossing");
            NightTap(65);wait=now+.77f;break;
        case 13:
            Assert(!Qb("journey") && !Afloat() && !view.GetProgramVariable<GameObject>("arena").activeSelf,"leave trial");
            if(sailing==2){SaveCargo();return;}
            Assert(VoyageInt("lamps")==nightPreRoute && VoyageInt("xp")==nightPreXP+30*Math.Min(3,nightLength/3),"isolation and first clear XP");
            Assert(NightPeak()==nightLength,"peak");
            Assert(PlayerData.GetInt(player,nightMode==7?"oar.tide1":nightMode==9?"oar.peak4":"oar.peak1")==nightLength && PlayerData.GetInt(player,"oar.oil")==BI("oil"),"stored peak and oil");
            Assert(BI("seen")!=0 && PlayerData.GetInt(player,"oar.faces")==BI("seen"),"stored bestiary");
            if(nightMode==7)
            {
                Assert(centuryPacks>=20 && reliefs>=11 && nightTotal>=100,"companies");
                Assert(BI("best")==0 && BI("highest")==9 && BI("colors")==2 && PlayerData.GetInt(player,"oar.colors")==2,"six records isolated");
                Assert(journal.GetProgramVariable<GameObject>("decoration").activeInHierarchy,"ring lit");
                Assert(completed==7 && visible==7,"all scenic activities");
                Assert(BI("oil")==90+earnedOil,"oil math "+BI("oil")+" additional "+earnedOil);
                Debug.Log($"NIGHT HUNDRED PASS total={nightTotal} groups={centuryPacks} reinforcements={reliefs} trials={completed} successes={wishShows} attempts={attempts} bonus={earnedOil} oil={BI("oil")}");
                Photo("HundredReward");
            }
            Assert(BI("tallies")==nightLength&&PlayerData.GetInt(player,"oar.wins")==nightLength,"one victory per paid wave");
            Assert(BI("artCount")>0&&BI("flawless")<=BI("tallies")&&BI("record")<=BI("flawless"),"valid clears and arts");
            Debug.Log($"NIGHT PERSONAL PASS clears={BI("tallies")} clean={BI("flawless")} bestStreak={BI("record")} counter={BI("parries")} sidestep={BI("perfectSteps")} finishers={BI("artCount")}");
            if(nightLength>=9)Assert(BI("seen")==127&&journal.GetProgramVariable<GameObject[]>("trophies")[5].activeSelf,"gallery and seven species");
            for(int i=0;i<7;i++)if((nightWeaponBits&(1<<i))!=0)Assert(PlayerData.GetInt(player,"oar.form"+i)>0,"mastery "+i);
            PickWeapon(85);Assert(HeroInt("weapon")!=5,"loan ended");
            quest.SendCustomEvent("ShowBook");break;
        case 14:
            Assert(OpenBook(),"reopen log");
            if(nightMode==5||nightMode==12)
            {
                Assert(BI("stars")>=1&&PlayerData.GetInt(player,"oar.stars")==BI("stars"),"earned pursuit star");
                NightTap(55);nightStep=60;return;
            }
            if(nightShots)
            {
                Photo("NightRecord");NightTap(55);nightStep=43;return;
            }
            NightTap(63);break;
        case 15:
            nightPrevOil=BI("oil");
            if(nightShots)Photo("NightEtching");NightTap(56);break;
        case 16:
            Assert(BI("oil")==nightPrevOil && BI("charm")==0,"first click confirmation");
            NightTap(56);break;
        case 17:
            Assert(BI("oil")==nightPrevOil-12 && BI("charm")==1 && PlayerData.GetInt(player,"oar.ink")==1,"purchase");
            NightTap(56);break;
        case 18:
            Assert(BI("charm")==0 && BI("oil")==nightPrevOil-12,"remove free");
            NightTap(56);break;
        case 19:
            Assert(BI("charm")==1 && BI("oil")==nightPrevOil-12,"re-equip free");
            NightTap(58);break;
        case 20:
            Assert(!OpenBook(),"closed");
            if(sailing==1){nightStep=90;return;}
            if(nightMode==6)
            {
                Assert((BI("deeds")>>4&3)==3 && BI("wish")==0 && PlayerData.GetInt(player,"oar.wish")==0,"three technique clears");
                Assert(PlayerData.GetInt(player,"oar.deeds")==BI("deeds"),"technique saved");
                Assert(PlayerData.GetInt(player,"oar.form2")==6,"one mastery per wave");
                quest.SendCustomEvent("ShowBook");
                NightTap(66);nightStep=33;return;
            }
            FinishNight();return;
        case 21:
            Photo("PetReady");NightTap(57);
            Assert(BI("spirit")==3 && PlayerData.GetInt(player,"oar.spirit")==3,"adopt");
            nightStep=34;return;
        case 22:
        {
            var guide=view.GetProgramVariable<Transform>("guide");
            Assert(guide.gameObject.activeInHierarchy && (guide.position-player.GetPosition()).sqrMagnitude<9,"field guide appears");
            Assert(!guide.GetComponentInChildren<Collider>(true),"guide does not take clicks");
            Photo("PetCamp");
            quest.SendCustomEvent("ShowBook");
            NightTap(66);wait=now+.51f;break;
        }
        case 23:
            Assert(!view.GetProgramVariable<Transform>("guide").gameObject.activeInHierarchy,"hidden on menu");
            NightTap(57);
            Assert(BI("spirit")==0 && PlayerData.GetInt(player,"oar.spirit")==0,"release");
            nightStep=35;return;
        case 24:
            Assert(!view.GetProgramVariable<Transform>("guide").gameObject.activeInHierarchy,"hidden after release");
            Debug.Log("NIGHT GUIDE PASS six earned mage waves, three techniques, tracking, mastery, activation and removal");
            FinishNight();return;
        case 30:
            Assert(BI("page")==9,"spirit panel");NightTap(52);break;
        case 31:
            Assert(BI("selected")==2,"tracked job");NightTap(57);break;
        case 32:
            Assert(BI("wish")==3 && BI("spirit")==0 && PlayerData.GetInt(player,"oar.wish")==3,"tracked but locked");
            Photo("PetMission");NightTap(65);wait=now+.85f;nightStep=8;return;
        case 33:
            Assert(BI("page")==9,"reopen spirit");NightTap(52);nightStep=21;return;
        case 34:
            NightTap(58);wait=now+.94f;nightStep=22;return;
        case 35:
            NightTap(58);nightStep=24;return;
        case 60:
            Assert(BI("page")==6,"records");NightTap(56);break;
        case 61:
            Assert(BI("page")==12,"star shop");NightTap(54);break;
        case 62:
            Assert(journal.GetProgramVariable<MeshFilter>("sample").sharedMesh==blade.GetProgramVariable<Mesh[]>("jewels")[4],"preview");
            if(nightMode==12)
            {
                Assert(BI("stars")>=24&&BI("stars")<=nightLength-9,"star balance");
                Assert(BI("oil")==18+(nightLength/3)*14,"long run oil");
                Photo("DragonCase");
                NightTap(55);nightStep=74;return;
            }
            Photo("StarCase");NightTap(55);break;
        case 63:
            Assert(BI("trinket")==0,"locked trinket");
            NightTap(50);break;
        case 64:NightTap(55);break;
        case 65:
            Assert(BI("trinket")==1&&PlayerData.GetInt(player,"oar.charm")==1,"worn");
            NightTap(58);break;
        case 66:PickWeapon(80);wait=now+.71f;break;
        case 67:
            Assert(blade.GetProgramVariable<MeshFilter[]>("pendants")[0].gameObject.activeInHierarchy,"held charm");
            Photo("StarBlade");PickWeapon(82);wait=now+.67f;break;
        case 68:
            Assert(blade.GetProgramVariable<MeshFilter[]>("pendants")[0].gameObject.activeInHierarchy,"staff charm");
            Photo("StarStaff");quest.SendCustomEvent("ShowBook");break;
        case 69:NightTap(55);break;
        case 70:NightTap(56);break;
        case 71:NightTap(55);break;
        case 72:
            Assert(BI("trinket")==0&&PlayerData.GetInt(player,"oar.charm")==0,"remove charm");
            Debug.Log($"NIGHT HUNT PASS stars={BI("stars")} owned, preview and reject lock, wear on starter sword and staff, remove");
            NightTap(63);nightStep=15;return;
        case 74:
            Assert(BI("trinket")==5&&PlayerData.GetInt(player,"oar.charm")==5,"dragon equipped");
            NightTap(58);break;
        case 75:PickWeapon(80);wait=now+.71f;break;
        case 76:
        {
            var pendant=blade.GetProgramVariable<MeshFilter[]>("pendants")[0];
            Assert(pendant.gameObject.activeInHierarchy&&pendant.sharedMesh==blade.GetProgramVariable<Mesh[]>("jewels")[4],"dragon on hilt");
            Assert(BI("stars")==PlayerData.GetInt(player,"oar.stars"),"star count unchanged");
            Photo("DragonHilt");
            Debug.Log($"NIGHT MARATHON PASS wave={nightLength} stars={BI("stars")} oil={BI("oil")} trinket={BI("trinket")} jobs={string.Join("/",journal.GetProgramVariable<int[]>("mastery"))}");
            quest.SendCustomEvent("ShowBook");wait=now+.37f;break;
        }
        case 77:NightTap(63);nightStep=15;return;
        case 50:
            NightTap(49);nightStep=78;return;
        case 78:
            Assert(QI("pick")==13,"bag for four-person party");NightTap(73);break;
        case 79:
            Assert(QI("pick")==73,"open lobby");NightTap(50);break;
        case 80:NightTap(60);break;
        case 81:NightTap(60);break;
        case 82:FillCrew();break;
        case 83:NightTap(63);wait=now+.85f;nightStep=8;return;
        case 51:
            Assert(QI("pick")==13,"bag for difficulty");NightTap(50);break;
        case 52:
            Assert(QI("pick")==68,"difficulty");NightTap(54);break;
        case 53:
            Assert(QI("proposedTier")==4,"selected ash");Photo("NightAsh");NightTap(55);break;
        case 54:
            Assert(QI("difficulty")==4,"active ash");NightTap(49);break;
        case 55:
            Assert(OpenBook(),"reopen after tier");NightTap(65);wait=now+.85f;nightStep=8;return;
        case 40:
            NightTap(54);break;
        case 41:
            Assert(BI("page")==10,"century page");Photo("HundredMenu");NightTap(55);break;
        case 42:
            Assert(BI("selected")==5,"ring explanation");
            NightTap(65);wait=now+.85f;nightStep=8;return;
        case 43:
            Assert(BI("page")==6,"records menu");Photo("NightTiers");NightTap(55);break;
        case 44:
            Assert(BI("page")==11,"personal stats");Photo("NightHistory");NightTap(63);nightStep=15;return;
        }
        nightStep++;
    }
    static void FinishNight()
    {
            float now=Time.time;
            if(nightLength>=9)Assert(nightWeaponBits==127,"all seven arms used");
            if(nightMode==5)Assert(nightMissed>=2,"expected missed warnings");
            if(nightMode==4)Assert(nightDeaths>0 && NI("encore")>0,"planned defeat");
            End(true,$"NIGHT waves={nightWaves} peak={NightPeak()} masks={nightTotal} jobs={nightWeaponBits} attacks={nightAttacks} skills={nightSkills} chains={nightPulses} parries={nightBlocks} evadeInputs={nightEvades} damageTaken={nightLost} missed={nightMissed} cracks={NI("cracked")} wipes={nightDeaths} grossOil={nightPrevOil} spent=12 xp={VoyageInt("xp")-nightPreXP} seconds={now-nightAge:F2}");
    }
    static void LogWave()
    {
        if(nightVictory)return;
        ReleaseNight();
        nightVictory=true;
        TallyRite();
        bool reserve=NI("phase")==5;
        if(nightMode==7)centuryPacks++;
        if(reserve)reliefs++;
        else
        {
            nightWaves++;
            if(nightMode==7 && nightCast>nightPeak)earnedOil+=NI("secrets");
        }
        int delta=BI("oil")-nightPrevOil;
        int chain=NA("pulse")[0]-nightPrevHits;
        nightPulses+=chain;
        nightWeaponBits|=1<<nightWeapon;
        nightAttacks+=nightSwings;
        float seconds=Time.time-nightStart;
        Debug.Log($"NIGHT CLEAR road={NI("station")} wave={nightCast} crew={NI("count")} job={nightWeapon} seconds={seconds:F2} attacks={nightSwings} guard={nightGuardCount} chains={chain} hp={HeroFloat("hp"):F1} gained={delta} oil={BI("oil")} xp={VoyageInt("xp")} bookPeak={NightPeak()} wipes={nightDeaths} menu={OpenBook()}");
        if(nightCast>=10 && nightMode!=3 && nightCast>nightPeak)
        {
            Debug.Log($"NIGHT HUNT wave={nightCast} hunt={NI("hunt")} stars={BI("stars")}");
            Assert(NI("hunt")==5||NI("hunt")==6,"incomplete pursuit");
        }
        if(nightMode!=3 && nightCast%3==0)
        {
            Debug.Log($"NIGHT SEALS wave={nightCast} raised={NI("seals")} brokenTotal={NI("cracked")}");
            Assert(NI("seals")==((nightCast%9==0)?2:1)&&NI("sequence")==0&&NI("sealPower")==0,"formation not completed");
        }
        Assert(nightSwings>0 || nightGuardCount>0,"cleared without fighting");
        Assert(!NA("life").Take(NI("count")).Any(h=>h>0),"wave still occupied");
        if(reserve)Assert(delta==0&&!OpenBook(),"intermediate group must not pay");
        else if(nightMode!=3 && nightCast<=nightPeak)Assert(delta==0,"payout duplicated after wipe");
        else Assert(delta>0,"lost reward");
    }
    static void DriveWaves()
    {
        wait=0;
        Assert(Afloat(),"not aboard");
        int phase=NI("phase"),wave=NI("stage");
        CheckCrew(phase,wave);
        float now=Time.time;
        if(QI("wipe")!=nightWipe){
            nightDeaths++;nightWipe=QI("wipe");
            ReleaseNight();
            Debug.Log($"NIGHT WIPE wave={wave} hp={HeroFloat("hp")} retry={NI("encore")} oil={BI("oil")}");
            Assert(nightDeaths<=3,"retry limit");
            wait=now+.66f;return;
        }
        if(Qb("dead"))return;
        if(phase==2)
        {
            if(nightLast!=NI("spawn"))
            {
                NewWave();
                nightWeapon=nightMode==6 || (nightMode==10 && wave<=6)?2:rotation[(wave-1)%rotation.Length];
                if(nightMode==7 && wave==1 && NI("squad")==0)nightWeapon=2;
                if(nightMode==7 && wave==7 && NI("squad")==0)nightWeapon=4;
                if(nightMode==7 && wave==8 && NI("squad")==0)nightWeapon=2;
                if(nightMode==8 && wave==1)
                {
                    Assert(NA("party").All(x=>x>0) && NI("count")==4 && NA("limit")[0]==93,"four-player scaling");
                    Debug.Log("NIGHT CREW four seats, 4 starting foes, 93 HP fox");
                }
                if(nightMode==8 && wave==4)
                {
                    Assert(crewFreed && NA("party").Skip(1).All(id=>id==0)&&NA("deck").Skip(1).All(id=>id==0) &&
                        NA("chosen").All(x=>x==0) && NA("deck")[0]>0,"stale seat after removal");
                    Debug.Log("NIGHT CREW PASS four seats, timeout, three departures, owner retained blessing");
                }
                if(nightMode==9)Assert(NI("mode")==4 && NI("count")>=4,"ash mode scaled");
                int area=((wave-1)/3)%3;
                Assert(view.GetProgramVariable<GameObject[]>("shores")[area].activeInHierarchy,"venue "+area);
                PickWeapon(80+nightWeapon);
                Assert(HeroInt("weapon")==nightWeapon&&blade.GetProgramVariable<bool>("drawn"),"free choices active "+nightWeapon);
                return;
            }
            if(nightMode==4 && nightDeaths==0 && wave==2)
            {
                float alive=HeroFloat("hp");
                if(alive<nightHp)nightLost+=Mathf.RoundToInt(nightHp-alive);
                nightHp=alive;return;
            }
            if(NI("sequence")>0 && (nightSeal!=NI("seals") || nightSequence!=NI("sequence")))
            {
                nightSeal=NI("seals");nightSequence=NI("sequence");
                Debug.Log($"NIGHT WARD wave={wave} sign={nightSeal} move={NA("plan")[0]} position={nightSequence} shield={NI("sealPower")}");
                if(nightShots)nightPhotoAt=now+.27f;
            }
            if(nightPhotoAt>0 && now>nightPhotoAt)
            {
                nightPhotoAt=0;
                if(NI("sequence")>0)Photo("Ward"+wave+"-"+nightSeal+"-"+nightSequence);
            }
            if(now<nightTurn)return;
            if(TryRitual())return;
            if(nightShots && !nightMistake && now>nightStart+1.66f)
            {
                nightMistake=true;Photo("Boarding"+wave);
            }
            Engage();
            return;
        }
        if(phase==5)
        {
            if(!nightVictory)LogWave();
            return;
        }
        if(phase!=3 && phase!=4)return;
        ReleaseNight();
        if(!nightVictory)
        {
            if(NightPeak()<wave || (BI("oil")==nightPrevOil && wave>nightPeak))return;
            LogWave();
            Assert(NightPeak()==wave,"post-fight record");
            nightPhotoAt=now+.57f;
            wait=now+.64f;
            return;
        }
        if(nightPhotoAt>0)
        {
            if(wave>nightPeak)
            {
                var result=journal.GetProgramVariable<Transform>("result");
                Assert(result.gameObject.activeInHierarchy,"victory card "+wave);
                if(nightShots && (wave==1||wave==3||wave==9))Photo("NightWin"+wave);
            }
            nightPhotoAt=0;
            if(nightMode==12 && wave==nightLength && BI("stars")<24 && wave<63)nightLength+=3;
            if(wave==nightLength)
            {
                if(!OpenBook())quest.SendCustomEvent("ShowBook");
                nightStep=12;wait=now+.41f;return;
            }
        }
        if(phase==4)
        {
            if(!OpenBook())return;
            Assert(BI("page")==4,"dock selection");
            if(nightShots)Photo("Blessing"+wave);
            int old=NA("deck")[0];
            int choice=wave/3%3;
            if(nightMode==12)
            {
                // Select an unsaturated blessing when the default card is full.
                for(int n=0;n<3;n++)
                {
                    int offer=(choice+n)%3,seed=NI("seed");
                    int k=(seed+wave*17+wave/3*13+wave/9*7)%9;
                    int id=(k+offer*((wave/3+seed)%2==0?2:4))%9;
                    if((old>>(3*id)&7)<5){choice=offer;break;}
                }
            }
            NightTap(50+choice);
            if(nightMode==8)votedAt=Time.time;
            Assert(NA("deck")[0]!=old&&NA("chosen")[0]!=0,"blessing not applied");
        }
    }
    public static void NightPatrol(){SessionState.SetInt(Key+".night",3);Run();}
    static int road,segment,clears,duels,slots,bountyWins,retries,keys;
    static float roadAt,signalsAt,shotAt;
    static int[] legs={1,2,3,4,5,7};
    static Vector3 berth,area,anchor;
    static Vector3 KeepOnPath(Vector3 target,Vector3 here)
    {
        var a=target-berth;
        return berth+new Vector3(Mathf.Clamp(a.x,-area.x,area.x),0,Mathf.Clamp(a.z,-area.z,area.z));
    }
    static void StartPatrol()
    {
        road=0;segment=0;clears=duels=slots=bountyWins=retries=keys=0;
        // Only checkpoints are seeded. No party state survives a test scene.
        quest.SetProgramVariable("history",8192|256|32768);quest.SetProgramVariable("belled",true);
        foreach(string key in new[]{"lamps","records","arms","tempered"})logbook.SetProgramVariable(key,127);
        Debug.Log("NIGHT PATROLS Solo, standard, seeded chapter milestones, real aim/walk and Udon combat");
    }
    static void PatrolStep()
    {
        int c=legs[road],j=(c-1)*5+segment;
        float now=Time.time;
        var bell=watch.GetProgramVariable<Transform[]>("gongs")[c-1];
        if(nightStep>0 && nightStep<7 && now-roadAt>105)throw new Exception($"patrol timeout {j} step={nightStep} station={NI("station")} phase={NI("phase")} player={player.GetPosition()}");
        switch(nightStep)
        {
        case 0:
            Assert(!Qb("journey"),"still out");
            if(c==1){quest.SetProgramVariable("resume",0);AimTarget(2);}
            else AimTarget(c+14);
            wait=now+.92f;roadAt=now;break;
        case 1:
            Assert(Qb("journey") && QI("chapter")==c,"departure "+c);
            // Checkpoints isolate each fight from unrelated puzzle timing.
            // Setting flags alone cannot trigger any of the 30 fights.
            int flags=c==1?new[]{0,3,23,65536|151,65536|151|256|2048}[segment]:
                new[]{0,1,1,7,31}[segment];
            if(c==7 && segment>=3)flags|=511<<10;
            quest.SetProgramVariable("state",flags);
            berth=watch.GetProgramVariable<Vector3[]>("homes")[j];area=watch.GetProgramVariable<Vector3[]>("bounds")[j];
            anchor=segment<4?berth+new Vector3(.12f,0,-area.z*.72f):
                c==1?new Vector3(11.57f,0,94.67f):new Vector3(180*(c-1)+1.27f,0,66.63f);
            nightWeapon=segment==4?2:(c+segment)%3==0?4:2;
            PickWeapon(80+nightWeapon);
            Assert(HeroInt("weapon")==nightWeapon,"patrol loadout");
            player.TeleportTo(anchor+Vector3.up*.1f,Quaternion.identity);
            wait=now+.75f;signalsAt=now;roadAt=now;shotAt=0;break;
        case 2:
            if(segment<4){nightStep=4;return;}
            Assert(NI("phase")!=2,"bounty before acceptance "+j);
            if(!watch.GetProgramVariable<GameObject[]>("beacons")[c-1].activeInHierarchy)return;
            wait=0;
            if(!LookDuel(bell.position))return;
            if(shotAt==0){Photo("PatrolBell"+c);shotAt=now;return;}
            Assert(Vector3.Distance(Eye().position,bell.position)<8,"bell reach");
            Button("_inputUse",true);wait=now+.09f;break;
        case 3:
            Button("_inputUse",false);wait=now+.57f;break;
        case 4:
            if(NI("phase")!=2)
            {
                if(segment==4 && now-signalsAt<6){nightStep=2;return;}
                Assert(now-signalsAt<7,$"no trigger {j}, chapter={QI("chapter")} flags={State()} run={QI("run")} station={NI("station")} player={player.GetPosition()} hp={HeroFloat("hp")}");
                return;
            }
            Assert(NI("station")==j,"patrol mismatch "+j+" active="+NI("station"));
            NewWave();
            PickWeapon(80+nightWeapon);wait=now+.36f;break;
        case 5:
            wait=0;
            if(QI("wipe")!=nightWipe)
            {
                nightWipe=QI("wipe");ReleaseNight();
                Debug.Log($"NIGHT ROAD WIPE {j} retry={retries}");
                Assert(++retries<3,"patrol repeatedly lost "+j);
                nightStep=1;wait=now+.63f;return;
            }
            if(NI("phase")==2)
            {
                if(!nightMistake&&now-nightStart>.69f)
                {
                    nightMistake=true;
                    if(segment==4||segment==0)Photo((segment==4?"Bounty":"Patrol")+c);
                }
                Engage();return;
            }
            Assert((NI("cleared")&(1<<segment))!=0,$"patrol abandoned {j}, flags={State()}, player={player.GetPosition()}");
            ReleaseNight();wait=now+.36f;break;
        case 6:
            LogWave();
            Assert(BI("oil")>nightPrevOil,"bank "+j);
            Assert((NI("cleared")&(1<<segment))!=0,"cleared bit "+j);
            clears++;
            if(segment==4)
            {
                Assert((BI("routes")&(1<<(c-1)))!=0,"bounty collection "+c);
                Assert(journal.GetProgramVariable<GameObject[]>("trophies")[c-1].activeSelf,"trophy "+c);
                bountyWins++;duels+=NI("count");keys|=1<<(c-1);
            }
            else slots+=NI("count");
            retries=0;segment++;
            if(segment<5){nightStep=1;wait=now+1.12f;return;}
            quest.SendCustomEvent("ShowBook");wait=now+.33f;break;
        case 7:NightTap(49);break;
        case 8:NightTap(57);wait=now+.92f;break;
        case 9:
            Assert(!Qb("journey") && !Qb("atSea"),"return after patrol "+c);
            if(road<5){road++;segment=0;nightStep=0;return;}
            Assert(BI("routes")==95 && keys==95 && BI("best")==0 && clears==30 && bountyWins==6,"patrol completion");
            Assert(BI("oil")==24*2+6*15,"standard payouts");
            Assert(VoyageInt("xp")==180+nightPreXP,"first bounty xp");
            Assert(BI("seen")==127,"collection");
            End(true,$"NIGHT PATROL packs={clears-bountyWins} bounties={bountyWins} units={slots}+{duels} masks={BI("seen")} oil={BI("oil")} xp={VoyageInt("xp")-nightPreXP} skills={nightSkills} parries={nightBlocks} evades={nightEvades} seconds={now-nightAge:F1}");
            return;
        }
        nightStep++;
    }
    static void Engage()
    {
        float now=Time.time;
        if(now<nightTurn)return;
        nightTicks++;
        if(now-nightStart>nightTrace*4+.8f)
        {
            nightTrace++;
            Debug.Log($"NIGHT TICK wave={nightCast} t={now-nightStart:F2} frames={nightTicks} aimed={nightTurns} press={nightPressCount} attacks={nightSwings} hp={HeroFloat("hp"):F1} walk={nightTravel:F2} life={string.Join("/",NA("life").Take(NI("count")))}");
        }
        if(nightGuard && now>nightLift){Button("_inputDrop",false);nightGuard=false;}
        if(nightHeld && now>=nightPress)
        {
            Button("_inputUse",false);nightHeld=false;nightNext=now+.073f;
        }
        if(HeroFloat("attackAt")>nightHitAt)
        {
            nightHitAt=HeroFloat("attackAt");nightSwings++;
            if(HeroInt("move")==5){nightSkills++;nightField=now+(nightWeapon==6?8f:nightWeapon==1?4f:2.45f);}
        }
        float hp=HeroFloat("hp");
        if(hp<nightHp)nightLost+=Mathf.RoundToInt(nightHp-hp);
        nightHp=hp;
        if(HeroFloat("deflectAt")>nightDefended){nightDefended=HeroFloat("deflectAt");nightBlocks++;}
        if(hp>0 && hp<QI("maxHp")*.49f && HeroInt("bottles")>0 && !nightGuard && !nightHeld)blade.SendCustomEvent("Heal");
        int[] health=NA("life"),plan=NA("plan"),kind=NA("kind"),stepId=NA("step");
        var rigs=view.GetProgramVariable<Transform[]>("rigs");
        var roots=view.GetProgramVariable<Transform[]>("roots");
        float[] delays=watch.GetProgramVariable<float[]>("span");
        double[] starts=watch.GetProgramVariable<double[]>("start");
        int count=NI("count"),which=-1,danger=-1;
        float best=1000,eta=9;
        var here=player.GetPosition();
        double clock=Networking.GetServerTimeInSeconds();
        for(int i=0;i<count;i++)
        {
            if(health[i]<=0 || !roots[i].gameObject.activeInHierarchy)continue;
            float dist=Flat(roots[i].position-here).magnitude;
            float score=dist+(i==nightNextSeat?-1.38f:0)+(kind[i]==2?-1.72f:0)+(plan[i]==3?-.96f:0);
            if(nightCast>=10 && NI("prey")==i)score-=35f;
            if(score<best){best=score;which=i;}
            float left=(float)DawnClock.Delta(starts[i],clock)+delays[i];
            if(plan[i]<5 || plan[i]==12 || left<=-.05f||left>eta)continue;
            danger=i;eta=left;
        }
        if(which<0)return;
        if(nightMode==5 && nightCast==10 && nightTicks==42)Photo("StarHunt");
        if(now-nightStart>68)throw new Exception($"stalled at {NI("station")}:{nightCast} target={which} pos={roots[which].position} here={here} hp={health[which]} swings={nightSwings} weapon={nightWeapon} press={nightPressCount} active={roots[which].gameObject.activeInHierarchy}");
        nightNextSeat=which;
        double storm=watch.GetProgramVariable<double>("storm");
        bool lightning=storm!=0 && DawnClock.Delta(storm,clock)>-.08f&&DawnClock.Delta(storm,clock)<eta;
        if(lightning)eta=(float)DawnClock.Delta(storm,clock);
        if((lightning||danger>=0)&&eta<.406f)
        {
            int serial=lightning?-2-NI("tide"):8*stepId[danger]+danger;
            bool gold=!lightning&&(plan[danger]==5||plan[danger]==6||plan[danger]==9||plan[danger]==11||plan[danger]==14||plan[danger]==18);
            if(!lightning)LookDuel(roots[danger].position+Vector3.up*1.33f);
            if(eta>0&&eta<.137f && nightDefend!=serial)
            {
                nightDefend=serial;
                // Let every fifth incoming warning go by. Do not touch any
                // combat values. A miss can still be avoided by footwork.
                nightOpportunities++;
                if(nightMode==5 && nightOpportunities%5==3){nightMissed++;return;}
                if(gold && HeroFloat("freeDefendAt")<=now && !nightHeld)
                {
                    Button("_inputDrop",true);nightLift=now+eta+.107f;
                    nightGuard=true;nightGuardCount++;
                }
                else{
                    Button("_inputJump",true);Button("_inputJump",false);nightEvades++;
                }
            }
            return;
        }
        if(nightGuard)return;
        Vector3 target=rigs[which].position;
        var delta=Flat(target-here);
        float range=delta.magnitude;
        int w=nightWeapon;
        float ideal=w==0?2.35f:w==3?2.63f:w==5||w==6?3.85f:nightMode==3?4.7f:6.8f;
        Vector3 toward=range>.05f?delta.normalized:Vector3.forward;
        // Do not sidestep a menu collider. A combat press must work when a
        // return marker lies on the same ray as a closer living creature.
        bool occluded=Physics.Raycast(Eye().position,(target-Eye().position).normalized,
            Mathf.Max(.01f,Vector3.Distance(target,Eye().position)-.29f),1,QueryTriggerInteraction.Ignore);
        var aimAt=Flat(target)-toward*ideal;
        if(occluded)aimAt+=Vector3.Cross(toward,Vector3.up)*3.4f;
        if(nightMode!=3)
        {
            Vector3 center=watch.GetProgramVariable<Vector3>("pier");
            aimAt=center+Vector3.ClampMagnitude(aimAt-center,9.77f);
        }
        else aimAt=KeepOnPath(aimAt,here);
        if((Mathf.Abs(range-ideal)>.38 || occluded) && Flat(aimAt-here).magnitude>.08f)
            feet.Move(Vector3.ClampMagnitude(Flat(aimAt-here),Mathf.Min(.088f,Time.deltaTime)*player.GetWalkSpeed()));
        nightTravel+=Flat(player.GetPosition()-here).magnitude;
        bool aimed=LookDuel(target);
        if(!aimed)
        {
            var eye=Eye();
            float alignment=Vector3.Dot(eye.rotation*Vector3.forward,(target-eye.position).normalized);
            aimed=alignment>(w==0||w==3?.85f:w==4?.991f:.963f);
        }
        if(aimed)nightTurns++;
        if(!aimed||nightHeld || occluded || now<nightNext || now<HeroFloat("nextAttack")||now<HeroFloat("brokenTo"))return;
        if(w==1 && HeroFloat("returnAt")>0)return;
        bool counter=HeroFloat("riposteTo")>now+.05f;
        float charge=blade.GetProgramVariable<float[]>("charges")[w]+.059f;
        bool heavy=!counter && now>=nightField && HeroFloat("focus")>=blade.GetProgramVariable<int[]>("costs")[w] && eta>charge+.61f;
        float reach=w==0?(heavy?5:3.25f):w==3?(heavy?4.65f:3.51f):w==5?(heavy?9:4.89f):w==6?5.43f:w==4?18.65f:15;
        if(Vector3.Distance(Eye().position,target)>reach || (w==3 && eta<.7))return;
        Button("_inputUse",true);nightPressCount++;
        nightHeld=true;nightPress=now+(heavy?charge:.067f);
    }
}
