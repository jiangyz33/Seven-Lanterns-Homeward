using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.ClientSim;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon;

// An isolated, single-process ClientSim scene. A real local ClientSim owner
// stays at the lake while 23 simulated visitors swap tables, launch, signal,
// light lanterns and leave. Use SDK network event metadata, including caller
// context. This exercises receiver logic, not network delivery or latency.
public static partial class DawnPlay
{
    static int queueStep,deliveries,partyStamp;
    static UdonBehaviour branch,cliffSentry;
    static VRCPlayerApi[] visitors;
    static ClientSimPlayer[] guests;
    public static void Lobby()
    {
        SessionState.SetBool(Key+".lobby",true);
        Run();
    }
    static void BeginLobby(UdonBehaviour[] all)
    {
        SessionState.EraseBool(Key+".lobby");
        Assert(Application.isBatchMode && ClientSimMain.HasInstance(),"simulation required");
        queueStep=deliveries=partyStamp=0;
        watch=all.Single(b=>b.name.Contains("NightWatch"));
        cliffSentry=all.Single(b=>b.name=="岸防 0");
        lake=all.Single(b=>b.name.Contains("Ramble"));
        branch=all.First(b=>b.name.EndsWith("· 1") && b.name.Contains("枝偶"));
        for(int i=1;i<24;i++)ClientSimMain.SpawnRemotePlayer("Crew"+i.ToString("D2"));
        Port(5.77f,-2.07f);wait=Time.time+1.28f;
    }
    static void ReceiveLobby(int i,string method,params object[] args)
    {
        // Run the same typed receiver used by the SDK's local simulation.
        var info=quest.GetNetworkCallingMetadata().Single(e=>e.Name==method || e.Name.EndsWith("_"+method,StringComparison.Ordinal));
        Assert(info.Parameters.Length==args.Length,"wrong metadata "+method);
        Assert(ClientSimMain.HasInstance() && Application.isBatchMode && Utilities.IsValid(visitors[i]),"offline visitor");
        (string,object) Pair(int j)=>(info.Parameters[j].Name,args[j]);
        // The SDK exposes this callback to its ClientSim assembly only. Like
        // the program symbol inspection in DawnPlay, this is an editor test
        // dependency. No helper or simulated identity goes into the world.
        var invoke=typeof(NetworkCalling).GetMethod("WithNetworkCallingContext",
            System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic,
            null,new[]{typeof(VRCPlayerApi),typeof(Action)},null);
        Assert(invoke!=null,"ClientSim caller fixture unavailable");
        Action receive=()=>{
            bool accepted=args.Length==2
                ? quest.RunEventAdvanced<object,object>(info.Name,false,true,Pair(0),Pair(1))
                : quest.RunEventAdvanced<object,object,object,object,object>(info.Name,false,true,Pair(0),Pair(1),Pair(2),Pair(3),Pair(4));
            Assert(accepted,"receiver "+method);
        };
        invoke.Invoke(null,new object[]{visitors[i],receive});
        deliveries++;
    }
    // Read the same party manifest once as each passenger. Relay bookings
    // to the local owner, then hand the object to a simulated spectator
    // before the next Udon poll. This exercises the receiving non-owner's
    // own gear, room change and teleport. It does not emulate a network.
    static int passengerTrial,startingWipe;
    static bool battlePass;
    public static void Regroup()
    {
        SessionState.SetBool(Key+".regroup",true);Passage();
    }
    static Vector3[] footprints;
    public static void Passage()
    {
        SessionState.SetBool(Key+".passage",true);Lobby();
    }
    static void LobbyStep()
    {
        int Id(int i)=>visitors[i].playerId;
        int[] Seats()=>quest.GetProgramVariable<int[]>("benches");
        int[] Passengers()=>quest.GetProgramVariable<int[]>("ids");
        int Seen(int i,int key)
        {
            int s=Array.IndexOf(Seats(),Id(i));
            if(s<0)return Passengers().Contains(Id(i))?-1-(QI("run")&1073741823):0;
            int t=s/4;
            int version=quest.GetProgramVariable<int[]>("planVersion")[t];
            int state=key==816?(QI("crewReady")>>s)&1:key==817?(QI("shutters")>>t)&1:0;
            return (version*8+t+1)*2+state;
        }
        void Board(int i,int key,int n=0,int seen=int.MinValue)=>
            ReceiveLobby(i,"Board",key,n,0,0,seen==int.MinValue?Seen(i,key):seen);
        void Position(int i,Vector3 point)
        {
            guests[i-1].transform.position=point;
            Assert((visitors[i].GetPosition()-point).sqrMagnitude<.04f,"visitor placement "+i);
        }
        bool Flag(string s)=>quest.GetProgramVariable<bool>(s);
        switch(queueStep++)
        {
            case 0:
                visitors=VRCPlayerApi.GetPlayers(new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()])
                    .Where(p=>Utilities.IsValid(p)).OrderBy(p=>p.isLocal?-1:p.playerId).ToArray();
                guests=visitors.Skip(1).Select(p=>p.GetClientSimPlayer()).ToArray();
                Assert(guests.All(g=>g!=null),"ClientSim guest objects");
                Assert(guests.Length==23 && VRCPlayerApi.GetPlayerCount()==24 && Networking.IsOwner(quest.gameObject),
                    "simulated lobby count="+guests.Length+" players="+VRCPlayerApi.GetPlayerCount());
                // ClientSim puts every remote on the first spawn by default.
                // Put them on the actual authored pads for this local test,
                // then leave one guest standing at the central lake arrival.
                var inn=quest.GetProgramVariable<Vector3[]>("innPads");
                var jetty=quest.GetProgramVariable<Vector3[]>("quayPads");
                for(int k=1;k<24;k++)Position(k,inn[k]);
                Position(22,jetty[0]);
                Use(74);wait=Time.time+1.04f;return;
            case 1:
                Assert(AtLake() && !Flag("inForest"),"owner at lake");
                var dock=quest.GetProgramVariable<Vector3[]>("quayPads");
                Assert((player.GetPosition()-dock[1]).sqrMagnitude<.072f &&
                     (visitors[22].GetPosition()-dock[0]).sqrMagnitude<.001f,"occupied boarding space");
                Debug.Log("PIER ARRIVAL LIVE PASS occupied=0 chosen=1 other=stationary");
                if(SessionState.GetBool(Key+".passage",false))
                {
                    SessionState.EraseBool(Key+".passage");
                    battlePass=SessionState.GetBool(Key+".regroup",false);SessionState.EraseBool(Key+".regroup");
                    passengerTrial=0;footprints=new Vector3[4];queueStep=50;return;
                }
                for(int i=0;i<24;i++)Board(i,810+i/4);
                Assert(Seats().SequenceEqual(visitors.Select(p=>p.playerId)),"24 unique seats");
                var oldLock=Seen(4,817);
                Board(4,817);Board(4,817,0,oldLock);Board(3,811);Board(0,817);Board(1,816);Board(3,816);
                Assert((QI("shutters")&2)!=0 && Seats()[3]==Id(3),"sealed seat and full queue");
                Board(4,2);
                Assert(!Flag("journey"),"unready launch");
                int oldReady=Seen(5,816),oldStart=Seen(4,2),oldEdit=Seen(4,822);
                int beforeTier=quest.GetProgramVariable<int[]>("crewLevel")[1];
                for(int i=5;i<=7;i++)Board(i,816,0,oldReady);
                Board(5,816,0,oldReady);
                Assert((QI("crewReady")&224)==224,"duplicate ready cleared another acknowledgement");
                Board(4,822,1);Board(4,2);
                Board(5,816,0,oldReady);Board(4,823,2,oldEdit);
                Assert(!Flag("journey") && (QI("crewReady")&224)==0 &&
                    quest.GetProgramVariable<int[]>("itinerary")[1]==2,"changed plan");
                Board(4,821,beforeTier);
                Board(5,816,0,oldReady);
                Assert((QI("crewReady")&224)==0,"old ready after same destination restored");
                for(int i=5;i<=7;i++)Board(i,816);
                Board(4,2,0,oldStart);
                Assert(!Flag("journey") && (QI("crewReady")&224)==224,"old departure after same destination restored");
                Board(4,821,(beforeTier+1)%5);
                Board(5,816,0,oldReady);
                Assert((QI("crewReady")&224)==0,"tier-only change");
                Board(4,821,1);
                for(int i=5;i<=7;i++)Board(i,816);
                Debug.Log("PIER REORDER PASS delayed=ready/plan/launch duplicate=ready/lock samePlanRestored=yes concurrentReady=3");
                Debug.Log("PIER CROWD PASS seats=24 tables=6 ready=reset captain=checked");
                SimulateHands();GripBag(1);wait=Time.time+.69f;return;
            case 2:
                GripBag(0);
                Assert(QI("pick")==13,"lobby accessible from VR bag");
                Use(73);return;
            case 3:
                Assert(QI("pick")==73,"lobby panel");
                var sockets=lake.GetProgramVariable<MeshFilter[]>("flotilla");
                var lamps=lake.GetProgramVariable<Mesh[]>("fires");
                var locks=lake.GetProgramVariable<GameObject[]>("clasps");
                var flags=lake.GetProgramVariable<GameObject[]>("burgees");
                Assert(locks[1].activeInHierarchy && locks.Count(g=>g.activeSelf)==2 &&
                    flags[0].activeInHierarchy && flags.Count(g=>g.activeSelf)==1 &&
                    sockets[1].sharedMesh==lamps[15] && sockets[0].sharedMesh==lamps[13],"physical group emblems");
                var list=quest.GetProgramVariable<TMPro.TextMeshProUGUI>("ledger");
                list.ForceMeshUpdate();
                Assert(list.textBounds.size.x<=1002 && list.textBounds.size.y<=132,"table names exceed banner "+list.textBounds.size);
                Photo("FullHall");
                Use(65);return;
            case 4:
                Assert(QI("pick")==74,"journal after lobby");
                var home=lake.GetProgramVariable<GameObject>("land").transform.position;
                for(int i=1;i<24;i++)
                {
                    var p=home+new Vector3(((i*7)%23-11)*1.15f,5.1f,-45.9f-(i%4)*.81f);
                    if(i<=3)p=home+new Vector3(-10+i*19,5.1f,7+i*7);
                    Position(i,p);
                }
                ReceiveLobby(5,"Beacon",1,visitors[5].GetPosition());
                Assert(quest.GetProgramVariable<float>("markerUntil")<=Time.time,"wrong table ping");
                ReceiveLobby(1,"Beacon",2,visitors[1].GetPosition());
                Assert(QI("markerSource")==Id(1) && quest.GetProgramVariable<float>("markerUntil")>Time.time,"matching ping");
                wait=Time.time+.51f;return;
            case 5:
                Assert(quest.GetProgramVariable<Transform[]>("companionPins").Count(p=>p.gameObject.activeInHierarchy)==3,
                    "three visible friends");
                Photo("FullLake");Use(65);
                // Delay and range are part of the network admission checks.
                ReceiveLobby(7,"FloatEmber",visitors[7].GetPosition(),Networking.GetServerTimeInSeconds()-10);
                ReceiveLobby(9,"FloatEmber",Vector3.one,Networking.GetServerTimeInSeconds());
                Assert(LakeInt("inSky")==1,"stale or distant lantern");
                for(int i=1;i<24;i++)ReceiveLobby(i,"FloatEmber",visitors[i].GetPosition(),Networking.GetServerTimeInSeconds());
                Assert(LakeInt("inSky")==24,"all lamps received "+LakeInt("inSky"));
                Debug.Log("PIER CROWD LIGHTS PASS senders=24 stale=ignored distance=ignored pings=isolated");
                wait=Time.time+1.89f;return;
            case 6:
                Photo("FullLights",-9);
                partyStamp=quest.GetProgramVariable<int[]>("moorings")[1];
                Assert(partyStamp>0,"table stamp");
                Position(4,new Vector3(2,0,70.02f));
                Board(4,2);
                for(int k=9;k<12;k++)Board(k,816);
                Board(8,2);Board(12,2);
                Assert(Flag("journey") && Flag("closedTrip") && QI("chapter")==1 &&
                    Passengers().SequenceEqual(visitors.Skip(4).Take(4).Select(p=>p.playerId)) &&
                    Seats().Count(x=>x>0)==20,"sealed departure and simultaneous attempts");
                wait=Time.time+1.42f;return;
            case 7:
                Assert(AtLake() && !Flag("inForest") && !quest.GetProgramVariable<Transform>("grove").gameObject.activeInHierarchy,
                    "world owner stayed at lake");
                Vector3 target=branch.GetProgramVariable<Vector3>("to");
                int move=branch.GetProgramVariable<int>("move");
                Assert(move==4 && target.z>68.5f && target.z<=69.16f && !branch.GetProgramVariable<GameObject>("rig").activeInHierarchy,
                    "visitor can bait hidden branch charge move="+move+" to="+target);
                Debug.Log("PIER CROWD TRIP PASS active=4 waiting=20 owner=lake charge="+target+" simultaneous=blocked");
                ClientSimMain.RemovePlayer(visitors[4]);ClientSimMain.RemovePlayer(visitors[8]);
                wait=Time.time+.75f;return;
            case 8:
                Assert(Passengers().Count(x=>x!=0)==3 && Seats()[8]==Id(9) && Seats()[11]==0,"disconnect and succession");
                for(int i=5;i<=7;i++)ReceiveLobby(i,"Ask",22,0);
                Assert(!Flag("journey") && !Flag("closedTrip"),"cleanup on return");
                Board(9,2);
                Assert(Passengers()[0]==Id(9) && Passengers().Count(x=>x!=0)==3 && QI("chapter")==1,"second crew departure");
                Assert(Seats()[0]==Id(0) && Seats()[1]==Id(1) && Flag("roaming"),"unaffected by both trips");
                Debug.Log("PIER CROWD HANDOVER PASS departing=2 remaining=22 next=3 receiverCalls="+deliveries);
                // Let a waiting captain own the manifest. A teammate goes
                // offline before the owner, so the original local client
                // must reconcile both seats on regaining ownership even
                // though it missed the first removal as a non-owner.
                Networking.SetOwner(visitors[12],quest.gameObject);
                Assert(Networking.IsOwner(visitors[12],quest.gameObject) && !Networking.IsOwner(quest.gameObject),"transfer to remote captain");
                ClientSimMain.RemovePlayer(visitors[1]);
                wait=Time.time+.38f;return;
            case 9:
                Assert(VRCPlayerApi.GetPlayerCount()==21 && !Networking.IsOwner(quest.gameObject),"remote owns manifest after departure");
                ClientSimMain.RemovePlayer(visitors[12]);
                wait=Time.time+2.4f;return;
            case 10:
                Assert(Networking.IsOwner(quest.gameObject) && VRCPlayerApi.GetPlayerCount()==20,"owner fallback");
                Assert(Seats()[1]==Id(2) && Seats()[2]==Id(3) && Seats()[3]==0 && Seats()[12]==Id(13) && Seats()[15]==0 &&
                    Seats().Count(x=>x>0)==14 && (QI("crewReady")&15)==5,
                    "vacated seats and readiness on re-acquire: seats="+string.Join(",",Seats())+" ready="+QI("crewReady"));
                // The three returning players of the first crew are no longer at a table.
                for(int i=5;i<=7;i++)Assert(!Seats().Contains(Id(i)) && !Passengers().Contains(Id(i)),"former traveller in manifest "+i);
                Assert(Flag("journey") && Flag("closedTrip") && Passengers().SequenceEqual(new[]{Id(9),Id(10),Id(11),0}) &&
                    !Flag("inForest") && AtLake(),"uninterrupted voyage after ownership transfer");
                Board(13,817);Board(13,826,2);Board(14,816);
                Assert((QI("shutters")&8)==8 && (QI("crewReady")&12288)==12288 &&
                    quest.GetProgramVariable<int[]>("itinerary")[3]==6,"new table leader can act");
                ReceiveLobby(11,"Ask",22,0);
                Assert(Passengers()[2]==0 && Flag("journey"),"active crew can still act");
                Debug.Log("PIER OWNER PASS owners=local-remote-local lost=2 waiting=14 unseated=3 remaining=20 nextLeader=yes active=3→2 calls="+deliveries);
                wait=Time.time+.34f;return;
            case 11:
                ReceiveLobby(10,"Ask",22,0);ReceiveLobby(9,"Ask",22,0);
                Assert(!Flag("journey") && Seats().Count(id=>id>0)==14,"previous table closed");
                // Replay the ferry event on free seats. The persisted local
                // player path runs across actual scene reloads in Pier().
                int[] travellers={7,5,6,11};
                ReceiveLobby(7,"Reunite",partyStamp,281,0,0,0);
                Assert(Seats()[4]==Id(7),"new first arrival takes seat two");
                Board(7,817);
                ReceiveLobby(5,"Reunite",partyStamp,281,0,0,0);
                Assert(Seats()[5]==0,"ticket cannot bypass the lock");
                Board(7,817);
                for(int i=1;i<4;i++)ReceiveLobby(travellers[i],"Reunite",partyStamp,281,0,0,0);
                Assert((QI("crewReady")&240)==16,"new crew needs explicit readiness");
                foreach(int k in travellers.Skip(1))Board(k,816);
                var pier=watch.GetProgramVariable<Vector3>("pier");
                for(int i=0;i<4;i++)Position(travellers[i],pier+new Vector3(i%2*2-1,0,-5.7f+i/2*1.45f));
                Board(7,48);
                Assert(Flag("journey") && QI("chapter")==0 && Flag("closedTrip") && !Flag("procession") &&
                    Passengers().SequenceEqual(travellers.Select(k=>Id(k))),"reassembled night crew");
                wait=Time.time+6.42f;return;
            case 12:
                Assert(AtLake() && !Flag("atNight") && NI("phase")==2 && NI("stage")==1 && NI("count")==4 &&
                    NA("party").SequenceEqual(Passengers()) && NA("limit")[0]==93,"authoritative night from lake");
                Debug.Log("PIER REUNION PASS events=5 party=4 first=7 locked=blocked active=night wave=1 foes=4 owner=lake");
                foreach(int i in new[]{7,5,6,11})ReceiveLobby(i,"Ask",22,0);
                Assert(!Flag("journey"),"night return");
                // Only one passenger initially has the first lantern. Their
                // per-player progress comes from the simulated booking data.
                ReceiveLobby(9,"Board",812,0,1,0,0);
                Board(10,812);Board(9,822,1);Board(10,816);
                ReceiveLobby(9,"Board",16,0,1,0,Seen(9,16));
                Assert(!Flag("journey") && Seats()[8]==Id(9) && Seats()[9]==Id(10),"blocked by missing lantern");
                Board(10,818);
                ReceiveLobby(11,"Board",812,0,1,0,0);
                ReceiveLobby(11,"Board",816,0,1,0,Seen(11,816));
                Position(9,new Vector3(177,0,11.82f));Position(11,new Vector3(182,0,11.7f));
                ReceiveLobby(9,"Board",16,0,1,0,Seen(9,16));
                Assert(Flag("journey") && QI("chapter")==2 && Flag("closedTrip"),"unlocked duo departure");
                wait=Time.time+2.2f;return;
            case 13:
                Assert(AtLake() && !Flag("inForest") && cliffSentry.GetProgramVariable<int>("region")==2 &&
                    cliffSentry.GetProgramVariable<int>("beat")>=1 && !cliffSentry.GetProgramVariable<bool>("visible"),
                    "sentry at second shore must attack while its owner stays at the lake");
                ReceiveLobby(9,"Ask",22,0);ReceiveLobby(11,"Ask",22,0);
                Assert(!Flag("journey") && !Flag("closedTrip") && AtLake() && Seats().Count(id=>id>0)==14 &&
                    Seats()[0]==Id(0) && Passengers().All(id=>id==0),"spectator table survives final return");
                Debug.Log("PIER SHORE PASS chapter=2 progressGate=checked duo=active enemy=attacking owner=lake waiting=14 calls="+deliveries);
                End(true,"LOBBY players=24 one process, owner at lake, 6 tables, signals, flights, transfer, reunion, night and chapter II");return;
            case 50:
            {
                int seat=passengerTrial%4,route=passengerTrial/4;
                int chapter=route==7?1:route==8?7:route+1;
                int path=route==7?65536|128:route==8?3:0;
                int trail=route==8?3<<25:0;
                if(battlePass)
                {
                    path=chapter==1?65536|128|256|2048:31;
                    trail=chapter==1?0:31<<((chapter-2)*5);
                }
                Assert(Networking.IsOwner(quest.gameObject) && !Flag("journey") && !Flag("inForest"),"new departure");
                Assert(passengerTrial!=0 || AtLake(),"first departure from the lake");
                var crew=new[]{1,2,3,4};crew[seat]=0;
                void Plan(int who,int key,int val)=>ReceiveLobby(who,"Board",key,val,127,trail,Seen(who,key));
                foreach(int member in crew)Plan(member,810,path);
                Plan(crew[0],820+chapter,1);
                foreach(int member in crew.Skip(1))Plan(member,816,path);
                Plan(crew[0],chapter==1?2:14+chapter,path);
                Assert(Flag("journey") && Passengers()[seat]==Id(0) && QI("chapter")==chapter &&
                    Passengers().Count(x=>x>0)==4,"manifest for passage "+passengerTrial);
                Networking.SetOwner(visitors[12],quest.gameObject);
                wait=Time.time+.8f;return;
            }
            case 51:
            {
                int seat=passengerTrial%4,route=passengerTrial/4;
                Vector3 anchor=route==7?new Vector3(0,-4,74):route==8?new Vector3(1080,0,56):
                    route==0?new Vector3(0,0,60):new Vector3(180*route,0,0);
                if(battlePass)anchor=route==0?new Vector3(14,0,93):new Vector3(180*route,0,69);
                Assert(!Networking.IsOwner(quest.gameObject) && !AtLake() && Flag("inForest") && QI("slot")==seat,
                       "receiving passenger "+passengerTrial);
                Vector3 foot=player.GetPosition();
                Assert(Mathf.Abs(foot.y-anchor.y)<.36f && (foot-anchor).sqrMagnitude<4f,
                       "arrival "+passengerTrial+" expected near "+anchor+" got "+foot+" state="+QI("state"));
                Assert(Physics.Raycast(foot+Vector3.up*.4f,Vector3.down,.85f,1,QueryTriggerInteraction.Ignore),"footing "+passengerTrial);
                for(int prev=0;prev<seat;prev++)
                    Assert(Vector3.Distance(footprints[prev],foot)>1.5f,
                           $"overlapping seats {prev} and {seat} route={route+1} at {foot:F2}");
                footprints[seat]=foot;
                if(!battlePass && seat==3)Debug.Log($"PIER PASSAGE route={route+1} seats="+string.Join(" / ",footprints.Select(p=>p.ToString("F2"))));
                Networking.SetOwner(player,quest.gameObject);
                wait=Time.time+.24f;return;
            }
            case 52:
            {
                Assert(Networking.IsOwner(quest.gameObject),"return to simulated receiver");
                if(battlePass)
                {
                    int chapter=QI("chapter");
                    ReceiveLobby(0,"Ask",chapter==1?41:chapter*100+7,0);
                    Assert(Flag("fight"),"did not cross the battle gate "+chapter+" state="+QI("state"));
                    Networking.SetOwner(visitors[12],quest.gameObject);
                    queueStep=55;wait=Time.time+.82f;return;
                }
                goto case 54;
            }
            case 54:
            {
                foreach(int id in Passengers().ToArray())ReceiveLobby(Array.FindIndex(visitors,p=>p.playerId==id),"Ask",22,0);
                Assert(!Flag("journey") && Passengers().All(x=>x==0),"vacated passenger list");
                queueStep=53;wait=Time.time+.67f;return;
            }
            case 53:
            {
                Assert(!Flag("inForest") && !AtLake() && player.GetPosition().sqrMagnitude<160,"return pad after passage");
                if(++passengerTrial<(battlePass?28:36)){queueStep=50;wait=Time.time+.1f;return;}
                if(battlePass)
                {
                    Debug.Log($"PIER REGROUP PASS chapters=7 battle=28 forcedWipes=28 shrineReturns=28 calls={deliveries}");
                    End(true,"REGROUP seven arenas, four seats, deliberate falls and return to shrine");return;
                }
                Debug.Log($"PIER PASSAGE PASS nonOwner=36 arrivals=28 resumes=8 returns=36 minSpacing>1.5 calls={deliveries}");
                End(true,"PASSAGE seven chapters, four seats, two shared checkpoints, visitor and return");return;
            }
            case 55:
            {
                int seat=passengerTrial%4,chapter=QI("chapter");
                var destination=chapter==1?PartyFooting.ForestFight(seat):
                    PartyFooting.ShoreFight(new Vector3((chapter-1)*180,0,0),seat);
                var foot=player.GetPosition();
                Assert(!Networking.IsOwner(quest.gameObject) && Flag("fight") && Flag("inForest") &&
                       Vector3.Distance(foot,destination)<.35f,"battle position "+passengerTrial+" at "+foot+" expected "+destination);
                var overhead=Physics.OverlapCapsule(foot+.47f*Vector3.up,foot+1.85f*Vector3.up,.39f,
                                  1|(1<<28),QueryTriggerInteraction.Collide);
                Assert(overhead.Length==0,"arena obstruction "+string.Join(", ",overhead.Select(c=>c.name)));
                Networking.SetOwner(player,quest.gameObject);
                wait=Time.time+.22f;return;
            }
            case 56:
            {
                // A deliberate full-party fall. Replay the same messages sent
                // on death so this test need not damage any boss or player.
                Assert(Networking.IsOwner(quest.gameObject),"missing local receiver");
                startingWipe=QI("wipe");
                for(int i=0;i<4;i++)
                {
                    int stamp=QI("run")*1000003+QI("wave")*3001+startingWipe*101+quest.GetProgramVariable<int[]>("recovery")[i];
                    int uid=Passengers()[i];
                    ReceiveLobby(Array.FindIndex(visitors,p=>p.playerId==uid),"Ask",71,stamp);
                }
                Assert(QI("down")==15,"four falls");
                wait=Time.time+.91f;return;
            }
            case 57:
            {
                int seat=passengerTrial%4,chapter=QI("chapter");
                Assert(Flag("inForest") && !Flag("fight") && QI("down")==0 && QI("wipe")==startingWipe+1 &&
                    Vector3.Distance(player.GetPosition(),footprints[seat])<.39f,
                    "restore after wipe "+passengerTrial+" at "+player.GetPosition()+" expected "+footprints[seat]);
                if(seat==3)Debug.Log($"PIER REGROUP chapter={chapter} battle=4 shrine=4 gaps=ok");
                queueStep=54;wait=Time.time+.08f;return;
            }
            default:throw new Exception("unexpected crowd test step");
        }
    }
}
