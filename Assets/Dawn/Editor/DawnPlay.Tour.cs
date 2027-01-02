using TMPro;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Persistence;
using VRC.Udon;

public static partial class DawnPlay
{
    // Second, isolated simulation, starting with the first lantern already recovered.
    public static void Tour()
    {
        SessionState.SetBool(Key+".tour",true);
        Run();
    }
    static UdonBehaviour voyage,guardian;
    static int cursor,hpBefore;
    static readonly List<int> route=new List<int>();
    static void BeginTour(UdonBehaviour[] all)
    {
        voyage=all.First(b=>b.name.Contains("Voyage"));guardian=all.First(b=>b.name=="岸防 3");
        quest.SetProgramVariable("history",8192|256|32768);
        quest.SetProgramVariable("belled",true);
        foreach(string key in new[]{"lamps","records","arms","tempered"})voyage.SetProgramVariable(key,1);
        var puzzles=new[]{
            new[]{20,21,4,22,23,24}, new[]{20,21,4,22,23,20,24}, new[]{20,21,22,4,23,25,24,25,26},
            new[]{20,4,27,21,22,23,21,25,26},new[]{20,4,21,22,24,23,25},
            new[]{20,21,22,23,24,25,26,4,27,28,29,30,31,32,33,34,36,3}};
        var hidden=new[]{
            new[]{52,53,51}, new[]{51,52,53,52,51,52}, new[]{51,53},
            new[]{52,54}, new[]{51,52,52,53,53,53},
            new[]{53,52,51,52,52,53,52,52,51,52,52,53,52}};
        for(int c=2;c<=7;c++){
            route.Add(c+14);
            route.Add(100*c+2);
            if(c==2)route.AddRange(new[]{-30,-84,-32,-31,-32,-33,-31,-34});
            if(c==3)route.AddRange(new[]{-30,-82,-31,-31,-32,-34});
            // The two shooting puzzles replace the first stop/raise interaction.
            foreach(int id in puzzles[c-2].Skip(c<=3?1:0))route.Add(100*c+id);
            route.Add(100*c+50);
            route.Add(-14);
            route.Add(100*c+51);
            route.Add(100*c+59);
            route.Add(-15);
            foreach(int id in hidden[c-2])route.Add(100*c+id);
            route.Add(100*c+58);
            route.Add(100*c+57);
            route.Add(-16);
            route.Add(-80-c+1);
            route.AddRange(new[]{100*c+5,100*c+6,100*c+7});
            if(c==3||c==5)route.AddRange(new[]{-9,-10,-11});
            if(c<7)route.AddRange(new[]{100*c+10,100*c+11,100*c+12});
            route.Add(-1);
            if(c==7)route.AddRange(new[]{711,712,-2,-1,710,711,-3,-1});
            route.Add(100*c+8);
            if(c<7)route.AddRange(new[]{-17,-18,65,-19,100*c+9});
        }
        route.AddRange(new[]{740,9,9,743,742,-4,-17,-18,65,-19,744,-12,68,50,53,-20,58,-21,51,54,-22,58,-23,52,55,-24,58,-25,63,50,58,-26,68,-13,64,-5,-84,-6,-82,-7,-87,-8});
        Debug.Log("DAWN tour initiating "+route.Count+" actions");
    }
    static void Args(UdonBehaviour instance,string field,object value){
        foreach(string sym in Symbols(instance))
            if(sym.EndsWith("_"+field+"__param",StringComparison.Ordinal))instance.SetProgramVariable(sym,value);
    }
    // Simulate the aim ray from a point in front of each active collider.
    // Character traversal is checked independently in IsleProof.
    static void AimTarget(int id)
    {
        var tags=quest.GetProgramVariable<int[]>("codes");
        var colliders=quest.GetProgramVariable<Collider[]>("targets");
        Physics.SyncTransforms();
        for(int n=0;n<tags.Length;n++){
            var col=colliders[n];
            if(tags[n]!=id||!col.gameObject.activeInHierarchy||!col.enabled)continue;
            var target=col.bounds.center;
            for(int a=0;a<16;a++){
                var d=Quaternion.Euler(0,22.5f*a,0)*Vector3.forward;
                var eye=target-d*2.85f+Vector3.up*.35f;
                d=(target-eye).normalized;
                if(!Physics.Raycast(eye,d,out var hit,4.4f,1<<28,QueryTriggerInteraction.Collide)||hit.collider!=col)continue;
                if(id>=200&&id%100>=20&&hit.distance>.06f&&Physics.Raycast(eye,d,hit.distance-.05f,1,QueryTriggerInteraction.Ignore))continue;
                Args(quest,"origin",eye);Args(quest,"dir",d);Args(quest,"slash",false);
                quest.RunProgram("__0_Use");return;
            }
        }
        throw new Exception("No active sight line to "+id+" / "+State());
    }
    static int QI(string k)=>quest.GetProgramVariable<int>(k);
    static int BonusXP(int chapter)=>Math.Min(chapter-1,2)*30;
    static void CheckChoice(int w,int style)
    {
        int record=PlayerData.GetInt(player,"river.case"+w);
        Assert(record==((1<<(style-1))|(style<<3)|256|(2<<12)),"personal weapon "+w+" got "+record);
        Assert(HeroInt("weapon")==w && !quest.GetProgramVariable<GameObject>("menu").activeSelf,"equipped reward "+w);
        var kit=blade.GetProgramVariable<GameObject[]>("kit");
        var styles=blade.GetProgramVariable<GameObject[]>("styles");
        var crests=blade.GetProgramVariable<GameObject[]>("crests");
        Assert(styles[w*3+style-1].activeInHierarchy && !kit[w].activeSelf &&
               crests[w*5+1].activeInHierarchy,"reward silhouette "+w);
        Debug.Log("DAWN CASE PASS family="+w+" style="+style+" silver record="+record);
    }
    static void TourStep()
    {
        int action=route[cursor++], chapter=QI("chapter");
        string note=quest.GetProgramVariable<TextMeshProUGUI>("note").text;
        int phase=QI("phase");
        Debug.Log("DAWN tour "+cursor+" action "+action+" chapter "+chapter+" state "+State()+" phase "+phase+" hp "+guardian.GetProgramVariable<int>("hp")+" / "+note);
        wait=Time.time+.305f;
        if(action>0){
            if(action>=200)Assert(chapter==action/100 && quest.GetProgramVariable<bool>("atSea"),"entry "+action);
            if(action>=200&&action%100==5)Has(7|128);
            if(action>=200&&action%100==7)Has(31);
            if(action>=200&&action%100==8)Has(32);
            if(action>=200&&action%100==9 || action==744)Has(64);
            if(action>=200&&action%100==58)Assert((QI("echo")&4096)!=0,"seal locked "+chapter+" state="+QI("echo"));
            if(action>=50 && action<=68)Use(action);else AimTarget(action);
            if(action%100==50 || action%100==57)wait+=.44f;
            if(action<22 || action%100==7 || action%100==8 || action%100==9)wait+=.42f;
        }else if(action==-30){
            Assert(QI("duet")==0,"unexpected initial song");
            Port(180*(chapter-1)-4.8f,9.9f);
            wait+=.19f;
        }else if(action==-34){
            Assert((QI("duet")&7)==7 && (State()&1024)!=0,"song failed to operate mechanism");
            Assert(quest.GetProgramVariable<Transform[]>("chimePrizes")[chapter-2].gameObject.activeInHierarchy,"no visible discovery");
            Assert(voyage.GetProgramVariable<int>("xp")==170*(chapter-2)+BonusXP(chapter),"song XP "+chapter);
            Debug.Log("DAWN CHIMES PASS chapter="+chapter+" synchronized score="+QI("duet")+" relay and XP");
            Port(180*(chapter-1),0);
        }else if(action<=-31 && action>=-33){
            int idx=(chapter==2?0:3)-31-action;
            var target=quest.GetProgramVariable<Transform[]>("chimeFaces")[idx];
            Vector3 from=Eye().position;
            Assert(target.gameObject.activeInHierarchy && Vector3.Distance(from,target.position)<12,"unreachable bell "+idx);
            int previous=QI("duet");
            Args(quest,"origin",from);Args(quest,"dir",(target.position-from).normalized);
            Args(quest,"damage",1);Args(quest,"poise",0);Args(quest,"move",0);
            quest.RunProgram("__0_Strike");
            Assert(QI("duet")/8==previous/8+1,"bell shot "+idx+" from "+from+" to "+target.position);
            if(chapter==2 && previous==9)Assert((QI("duet")&7)==0,"wrong note must reset wind sequence");
            if(chapter==3 && previous==10)Assert((QI("duet")&7)==4,"overfill should remain reversible");
        }else if(action<=-80){
            Args(blade,"n",-action);blade.RunProgram("__0_Pick");wait+=.18f;
            if(action<=-80&&action>=-86)Assert(blade.GetProgramVariable<int>("weapon")==-action-80 && blade.GetProgramVariable<bool>("drawn"),"weapon "+action);
        }else if(action<=-20 && action>=-26){
            Assert(QI("pick")==69 && quest.GetProgramVariable<GameObject>("armorRack").activeInHierarchy,"outfit screen");
            int record=PlayerData.GetInt(player,"river.armor");
            Assert((record&2047)==1080 && voyage.GetProgramVariable<int>("xp")==1080,"unexpected clear + 6 seals + 2 songs XP "+record);
            var kit=quest.GetProgramVariable<GameObject[]>("armorPieces");
            int head=-1,chest=-1;
            if(action==-20||action==-21){head=1;chest=1;}
            if(action==-22||action==-23){head=2;chest=2;}
            if(action==-24||action==-25){head=3;chest=3;}
            if(action==-26){head=1;chest=2;}
            for(int i=0;i<6;i++)Assert(kit[i].activeInHierarchy==(i==head-1||i==chest+2),"mannequin piece "+i+" / "+action);
            if(action==-20)Photo("Reed");
            if(action==-22)Photo("Feather");
            if(action==-24)Photo("Rock");
            if(action==-21||action==-23||action==-25||action==-26){
                int equippedHead=action==-25?2:head,equippedChest=action==-25?2:chest;
                Assert((record>>11)==equippedHead+4*equippedChest && voyage.GetProgramVariable<int>("helm")==equippedHead &&
                    voyage.GetProgramVariable<int>("mail")==equippedChest,"armor save mismatch "+record+" / "+action);
                if(action==-26){
                    Photo("ArmorMix");
                    Debug.Log("DAWN GROWTH PASS six shores and two songs 1080 XP, level 11, six previews, chest and helmet, locked set refused, mixed kit persisted");
                }
            }
        }else if(action==-17){
            wait+=1.35f;
        }else if(action==-18){
            Assert(QI("pick")==67 && QI("armPage")==chapter-1,"reward open "+chapter);
            Assert(PlayerData.GetInt(player,"river.case"+(chapter-1))==8480,"draft earned "+chapter);
            if(chapter==7)Photo("Locker");
            Use(50+(chapter-1)%3);
        }else if(action==-19){
            CheckChoice(chapter-1,(chapter-1)%3+1);
            Assert((PlayerData.GetInt(player,"river.armor")&2047)==(chapter-1)*170+BonusXP(chapter),"clear XP "+chapter);
            Photo("Prize"+chapter);
        }else if(action==-9){
            hpBefore=guardian.GetProgramVariable<int>("hp");
            Button("_inputUse",true);wait+=.38f;
        }else if(action==-10){
            Button("_inputUse",false);wait=Time.time+.155f;
        }else if(action==-11){
            int dealt=hpBefore-guardian.GetProgramVariable<int>("hp");
            Assert(dealt>0 && blade.GetProgramVariable<float>("focus")<90,"charged hit "+chapter+" dealt "+dealt);
            Debug.Log("DAWN charged "+chapter+" hit "+dealt+" damage via InputUse");
            Photo(chapter==3?"TideCast":"MoonShot");
        }else if(action==-14){
            Assert(voyage.GetProgramVariable<bool>("inside") && Mathf.Abs(player.GetPosition().x-180*(chapter-1)-62)<1,"secret entry");
            Assert((QI("echo")&4096)==0,"claimed before solving");
        }else if(action==-15){
            Assert(QI("echo")==0,"room reset");
        }else if(action==-16){
            int stamps=PlayerData.GetInt(player,"river.seals");
            Assert(!voyage.GetProgramVariable<bool>("inside") && stamps==(1<<(chapter-1))-1,"room return or save");
            Assert((PlayerData.GetInt(player,"river.armor")&2047)==(chapter-2)*170+40+BonusXP(chapter),"exact seal XP "+chapter);
            Vector3 back=voyage.GetProgramVariable<Vector3[]>("berths")[chapter-2];
            Assert(Vector3.Distance(player.GetPosition(),back)<.8f,"bad return point "+back+" now "+player.GetPosition());
            Debug.Log("DAWN SECRET PASS chapter="+chapter+" seals="+stamps+" reset, solved, saved, returned");
        }else if(action==-12){
            AimTarget(13);
        }else if(action==-13){
            Assert(quest.GetProgramVariable<GameObject>("menu").activeSelf,"menu");
            Photo("Menu");
            AimTarget(65);
        }else if(action==-1){
            Assert(quest.GetProgramVariable<bool>("fight") && player.GetPosition().z>=77,"boss gate");
            if(chapter<7)Assert(QI("signal")==7,"arena mechanisms");
            Args(guardian,"damage",115);Args(guardian,"stagger",18);Args(guardian,"skill",true);
            for(int i=0;i<30;i++)guardian.RunProgram("__0_Strike");
            wait+=.46f;
        }else if(action==-2)Assert(phase==2,"first ward");
        else if(action==-3)Assert(phase==4,"safety lights");
        else if(action==-4){
            Has(64);Photo("Morning");
            foreach(string k in new[]{"lights","pages","arms","forge"})Assert(PlayerData.GetInt(player,"river."+k)==127,"save "+k);
        }else if(action==-5){
            Assert(chapter==0&&!quest.GetProgramVariable<bool>("playing")&&blade.GetProgramVariable<bool>("selecting"),"wheel");
            Photo("Wheel");
        }else if(action==-6 ||action==-7){
            Button("_inputUse",true);Button("_inputUse",false);Photo(action==-6?"Bow":"Staff");wait+=.66f;
        }else if(action==-8){
            Assert(!blade.GetProgramVariable<bool>("drawn"),"sheathe");
            End(true,"II-VII active rays, six accelerated boss battles, 2 wards, deck, 7 lights / weapons / pages / forge and quick draw");
        }
    }
}
