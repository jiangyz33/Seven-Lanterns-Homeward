using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEditor;
using VRC.SDKBase;
using VRC.SDK3.Persistence;
using VRC.Udon;

public static partial class DawnPlay
{
    public static void Pier(){SessionState.SetBool(Key+".pier",true);Run();}
    static UdonBehaviour lake;
    static int tourBeat,offsetLake,huntSwings,duelTimer,firstHits;
    static float wildNext,untilWild,wildLow;
    static int LakeInt(string name)=>lake.GetProgramVariable<int>(name);
    static bool AtLake()=>quest.GetProgramVariable<bool>("roaming");
    static void Dock(int id,float x=0,float z=-2.57f)
    {
        var keys=quest.GetProgramVariable<int[]>("codes");
        var targets=quest.GetProgramVariable<Collider[]>("targets");
        var tag=targets[Array.IndexOf(keys,id)];
        var spot=tag.transform.position+new Vector3(x,0,z);
        if(!Physics.Raycast(spot+Vector3.up*.47f,Vector3.down,out var floor,5f,1,QueryTriggerInteraction.Ignore))throw new Exception("No floor near "+id);
        Port(spot.x,spot.z,floor.point.y+.04f);
    }
    static void DepartForPier(UdonBehaviour[] all)
    {
        lake=all.Single(b=>b.name.Contains("Ramble"));
        int phase=SessionState.GetInt(Key+".ferryReturn",0);
        tourBeat=phase==1?51:phase==2?53:0;offsetLake=0;huntSwings=0;
        step=107;
        Debug.Log("PIER LIVE pick="+QI("pick")+" restored="+quest.GetProgramVariable<bool>("restored"));
    }
    static void PierStep()
    {
        float now=Time.time;
        int Page()=>QI("pick");
        bool Menu()=>quest.GetProgramVariable<GameObject>("menu").activeSelf;
        void Verify(bool ok,string reason)=>Assert(ok,$"PIER {tourBeat} {reason} page={Page()} {Reply()} position={player.GetPosition()}");
        void Across(int id){Use(id);Debug.Log($"PIER TAP step={tourBeat} id={id} next={Page()}");}
        wait=now+.361f;
        switch(tourBeat)
        {
            case 0:Verify(Menu() && Page()==72,"first language sheet");Photo("Choose");Across(50);break;
            case 1:Verify(!Menu() && PlayerData.GetInt(player,"ferry.language")==1,"Chinese persisted");Port(1.98f,3.17f);break;
            case 2:Across(13);break;
            case 3:Verify(Page()==13,"bag");Photo("TravelBag");Across(73);break;
            case 4:Verify(Page()==73,"tables");Photo("Crews");Across(50);break;
            case 5:Verify(quest.GetProgramVariable<int[]>("benches")[0]==player.playerId,"reserved");Across(68);tourBeat=34;return;
            case 34:Verify(QI("berthInfo")==2,"show party rules");Photo("TableRules");Across(68);tourBeat=35;return;
            case 35:Verify(QI("berthInfo")==0,"back to the benches");Across(57);tourBeat=6;return;
            case 6:Verify((QI("shutters")&1)==1,"locked");Across(62);break;
            case 7:Verify(quest.GetProgramVariable<int[]>("itinerary")[0]==2,"chosen route");Across(60);break;
            case 8:Verify(quest.GetProgramVariable<int[]>("itinerary")[0]==1,"reset route");Across(64);break;
            case 9:Verify(quest.GetProgramVariable<TextMeshProUGUI>("ledger").text.Contains("Invite"),"private directions");Photo("Invite");Across(63);tourBeat=49;return;
            case 49:
                Verify(PlayerData.GetInt(player,"ferry.moor")>0 && PlayerData.GetInt(player,"ferry.plan")==111,"save temporary ticket");
                Verify(!quest.GetProgramVariable<bool>("passLoaded") && QI("shutters")==1,"nothing forced on old table");
                SessionState.SetInt(Key+".ferryReturn",1);
                End(true,"CARRY");return;
            case 51:
                Verify(QI("shutters")==0 && quest.GetProgramVariable<int[]>("benches").All(s=>s==0),"no transient table data in new scene");
                Verify(quest.GetProgramVariable<bool>("passLoaded") && Page()==73 &&
                    quest.GetProgramVariable<TextMeshProUGUI>("ledger").text.Contains("换房继续"),"restore requires selection");
                Verify(QI("lang")==0 && PlayerData.GetInt(player,"ferry.language")==1,"language restored before ticket");
                Photo("Rejoin");Across(63);break;
            case 52:
                Verify(quest.GetProgramVariable<int[]>("benches")[0]==player.playerId &&
                    PlayerData.GetInt(player,"ferry.moor")==0 && QI("shutters")==0,"ticket consumed, table open");
                Debug.Log("PIER REJOIN PASS lease=single-use restore=yes captain=first locked=no");
                Across(58);tourBeat=10;return;
            case 10:Verify(QI("shutters")==0,"empty bench reopened");Across(65);wait+=.76f;break;
            case 11:Verify(AtLake() && player.GetPosition().x>1750 && !Menu(),"delta");Photo("LiveLake");Dock(855,0,-2.31f);break;
            case 12:Across(855);break;
            case 13:Verify(LakeInt("cycle")==1,"sunset");Across(855);break;
            case 14:Verify(LakeInt("cycle")==2,"moon");Dock(850);break;
            case 15:Across(850);break;
            case 16:Verify((LakeInt("record")&128)>0,"view saved");Dock(840+offsetLake);break;
            case 17:Across(840+offsetLake);break;
            case 18:
                Verify((LakeInt("record")&(1<<offsetLake))>0,"cache "+offsetLake);
                if(offsetLake==0){firstHits=LakeInt("record");Across(840);tourBeat=19;return;}
                if(++offsetLake<7){tourBeat=16;return;}
                offsetLake=0;tourBeat=20;return;
            case 19:Verify(firstHits==LakeInt("record"),"repeat cache");offsetLake=1;tourBeat=16;return;
            case 20:
            {
                var call=lake.GetProgramVariable<Transform[]>("calls")[offsetLake];
                var m=lake.GetProgramVariable<Vector3[]>("meadows")[offsetLake];
                var p=Vector3.MoveTowards(call.position,m,2.74f);
                Port(p.x,p.z,m.y);break;
            }
            case 21:Across(860+offsetLake);untilWild=now+35;wildNext=now+.067f;duelTimer=0;wildLow=HeroFloat("hp");break;
            case 22:
            {
                wildLow=Mathf.Min(wildLow,HeroFloat("hp"));
                if(LakeInt("hunt")!=offsetLake)
                {
                    Verify((LakeInt("record")&(1<<(12+offsetLake)))!=0,"clear "+offsetLake);
                    Debug.Log($"PIER HUNT PASS species={offsetLake} inputs={duelTimer} sampledMinHp={wildLow}");
                    if(++offsetLake<4){tourBeat=20;return;}
                    break;
                }
                Verify(now<untilWild,"duel timeout");
                var spot=lake.GetProgramVariable<Transform[]>("actors")[offsetLake].position;
                var target=spot-Vector3.forward*2.16f;var pos=player.GetPosition();
                if((pos-target).sqrMagnitude>.435f){Port(target.x,target.z,spot.y);wait=now+.102f;return;}
                if(now<wildNext){wait=now+.069f;return;}
                if(duelTimer==0 && offsetLake==3)Photo("WildGuard");
                Button("_inputUse",true);Button("_inputUse",false);
                if(HeroFloat("hp")<44)blade.SendCustomEvent("Heal");
                wildNext=now+.517f;huntSwings++;duelTimer++;
                wait=now+.106f;return;
            }
            case 23:Verify((LakeInt("record")&0xf0ff)==0xf0ff,"finds");offsetLake=1;tourBeat=37;return;
            case 37:Dock(850+offsetLake);break;
            case 38:Across(850+offsetLake);break;
            case 39:
                Verify((LakeInt("record")&(128<<offsetLake))!=0,"view "+offsetLake);
                if(++offsetLake<5){tourBeat=37;return;}
                Verify(LakeInt("record")==65535 && PlayerData.GetInt(player,"river.clouds")==65535,"all journal entries saved");
                Verify((PlayerData.GetInt(player,"river.armor")&2047)==194,"exploration XP");
                Verify(lake.GetProgramVariable<bool>("performing") && !quest.GetProgramVariable<AudioSource>("ambient").loop &&
                    quest.GetProgramVariable<AudioSource>("ambient").clip==lake.GetProgramVariable<AudioClip>("fiveViews"),"unlocked five-view music");
                Across(854);tourBeat=54;return;
            case 54:
                Verify(!lake.GetProgramVariable<bool>("performing") && quest.GetProgramVariable<AudioSource>("ambient").loop,"stop music");
                Across(854);break;
            case 55:
                Verify(lake.GetProgramVariable<bool>("performing"),"replay music");
                Debug.Log("PIER SCORE PASS unlock=5 stop=ok replay=ok");
                Dock(830,2.4f,0);tourBeat=24;return;
            case 24:Across(830);break;
            case 25:Verify(Page()==73 && quest.GetProgramVariable<int[]>("benches")[0]==player.playerId,"physical table");Across(65);break;
            case 26:
            {
                Verify(Page()==74 && lake.GetProgramVariable<GameObject>("chart").activeInHierarchy,"field journal");
                var pins=lake.GetProgramVariable<Transform[]>("pins");
                var r=lake.GetProgramVariable<GameObject>("land").transform;
                var pos=player.GetPosition()-r.position;
                var dot=lake.GetProgramVariable<Transform>("needle").localPosition;
                Verify((dot-new Vector3(pos.x,pos.z,0)*(628f/168f)).sqrMagnitude<.25f,"map location");
                Verify(pins.Length==9 && lake.GetProgramVariable<GameObject[]>("progress").Count(x=>x.activeSelf)==9,"known locations");
                Photo("LakeJournal");Across(50);tourBeat=40;wait=now+.83f;return;
            }
            case 40:
                Verify(!Menu() && (player.GetPosition()-lake.GetProgramVariable<Vector3[]>("landings")[0]).magnitude<.43f,"travel to known location");
                SimulateHands();GripBag(1);wait=now+.68f;break;
            case 41:
                GripBag(0);Verify(Page()==13,"field bag");
                Verify(lake.GetProgramVariable<GameObject>("soundscape").GetComponentsInChildren<AudioSource>().Length==5,"live spatial environment");
                Across(56);break;
            case 42:
                Verify(!lake.GetProgramVariable<GameObject>("soundscape").activeInHierarchy &&
                    !lake.GetProgramVariable<bool>("performing"),"mute water and ring song");
                Across(56);break;
            case 43:
                Verify(lake.GetProgramVariable<GameObject>("soundscape").activeInHierarchy,"resume water");
                Across(65);break;
            case 44:Verify(Page()==74,"back to map");Across(65);wait=now+1.46f;break;
            case 45:
                Verify(!Menu() && LakeInt("inSky")==1 && lake.GetProgramVariable<MeshRenderer[]>("lanterns").Count(x=>x.gameObject.activeInHierarchy)==1,"lantern flight");
                Verify(!quest.GetProgramVariable<GameObject>("goalTrim").activeSelf &&
                    !quest.GetProgramVariable<Transform>("wrist").gameObject.activeInHierarchy &&
                    !quest.GetProgramVariable<MeshFilter[]>("wisps").Any(t=>t.gameObject.activeInHierarchy) &&
                    !blade.GetProgramVariable<bool>("drawn"),"clear view after sending lanterns");
                Photo("SkyWishes",-13);GripBag(1);wait=now+.68f;break;
            case 46:GripBag(0);Across(65);break;
            case 47:Across(65);break;
            case 48:
                Verify(Menu() && LakeInt("inSky")==1 && QI("pick")==74 && Reply().Contains("风还没来"),"wind cooldown");
                Verify((PlayerData.GetInt(player,"river.armor")&2047)==194,"no repeated XP");
                Debug.Log("PIER LIGHTS PASS slots=24 antiRepeat=ok soundscape=5 toggles=ok");
                Across(57);tourBeat=27;return;
            case 27:Verify(lake.GetProgramVariable<bool>("photo") && !quest.GetProgramVariable<Transform>("hud").gameObject.activeSelf,"photo");Photo("CleanPhoto");GripBag(1);wait=now+.69f;break;
            case 28:GripBag(0);Verify(!lake.GetProgramVariable<bool>("photo"),"unhide via stick");GripBag(1);wait=now+.68f;break;
            case 29:GripBag(0);Verify(Page()==13,"bag after photo");Across(73);break;
            case 30:Verify(Page()==73,"tables after photo");Across(65);tourBeat=32;return;
            case 32:
                Verify(Page()==74 && lake.GetProgramVariable<GameObject>("chart").activeInHierarchy,"VR journal");
                Photo("LakeHands");Across(68);tourBeat=33;return;
            case 33:Verify(Page()==73,"back from VR journal");Across(63);wait=now+1.26f;tourBeat=31;return;
            case 31:
                Verify(!AtLake() && QI("chapter")==1 && quest.GetProgramVariable<bool>("closedTrip"),"private team enters");
                Verify(player.GetPosition().x<30 && !lake.GetProgramVariable<GameObject>("land").activeSelf,"lake sleeps");
                Verify(quest.GetProgramVariable<int[]>("ids")[0]==player.playerId,"captain in slot");
                Verify(LakeInt("inSky")==0,"no lingering effects after departure");
                Debug.Log($"PIER JOURNEY PASS treasures=7 vistas=5 xp=194 hunts=4 swings={huntSwings} table=1 controls=both");
                SessionState.SetInt(Key+".ferryReturn",2);
                End(true,"QUAY");return;
            case 53:
                Verify(!AtLake() && !Menu() && !quest.GetProgramVariable<bool>("passLoaded"),"consumed ticket absent on reload");
                Verify(LakeInt("record")==65535 && PlayerData.GetInt(player,"river.clouds")==65535 &&
                    (PlayerData.GetInt(player,"river.armor")&2047)==194,"journal and XP restore");
                SessionState.EraseInt(Key+".ferryReturn");SessionState.EraseBool(Key+".pier");
                Debug.Log("PIER RESTORE PASS sessions=3 ticket=spent language=saved journal=65535 xp=194");
                End(true,"PIER");return;
        }
        tourBeat++;
    }
}
