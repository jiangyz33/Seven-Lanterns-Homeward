using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Persistence;

// Three separate play sessions, one unique, disposable PlayProbe scene.
// SessionState carries the expected results only. All actual values must
// come back through ClientSim's PlayerData and the game's restore handlers.
public static partial class DawnPlay
{
    const string PassageKey=Key+".returnTrip";
    static int sailing;
    static int oilAtPort;
    public static void NightReturn()
    {
        SessionState.SetInt(PassageKey,1);
        SessionState.SetInt(Key+".night",10);
        Run();
    }
    static bool AnotherPass(string path)
    {
        if(SessionState.GetBool(Key+".pier",false) && SessionState.GetInt(Key+".ferryReturn",0)>0 && SessionState.GetInt(Key+".ok",1)==0)
        {
            SessionState.SetInt(Key+".ok",1);
            EditorApplication.delayCall+=()=>{
                if(EditorSceneManager.GetActiveScene().path!=path)EditorSceneManager.OpenScene(path);
                EditorApplication.EnterPlaymode();
            };
            return true;
        }
        int passage=SessionState.GetInt(PassageKey,0);
        if(passage<1||passage>=3||SessionState.GetInt(Key+".ok",1)!=0)return false;
        SessionState.SetInt(PassageKey,passage+1);
        SessionState.SetInt(Key+".night",passage==1?7:10);
        SessionState.SetInt(Key+".ok",1);
        EditorApplication.delayCall+=()=>{
            if(EditorSceneManager.GetActiveScene().path!=path)EditorSceneManager.OpenScene(path);
            EditorApplication.EnterPlaymode();
        };
        return true;
    }
    static readonly string[] Cargo={
        "oil","unlocked","charm","routes","seen","firstNight","colors","stars","trinket",
        "tallies","flawless","parries","perfectSteps","artCount","record","deeds","spirit",
        "wish","best","highest"
    };
    static string Contents()
    {
        var a=string.Join(",",Cargo.Select(n=>n+"="+BI(n)));
        foreach(var key in new[]{"mastery","flood","medals"})
            a+=";"+key+"="+string.Join(",",journal.GetProgramVariable<int[]>(key));
        return a+";xp="+VoyageInt("xp")+";lamps="+VoyageInt("lamps");
    }
    static void ReadCargo()
    {
        Assert(Qb("restored")&&journal.GetProgramVariable<bool>("loaded"),"restore never arrived");
        string saved=SessionState.GetString(PassageKey+".cargo","");
        string actual=Contents();
        Assert(saved==actual,"PlayerData mismatch. Before "+saved+" after "+actual);
        Assert(BI("charm")==1&&BI("spirit")==3&&BI("trinket")==1&&BI("stars")>=1,"equipment did not survive restore");
        Assert(!Afloat()&&!Qb("journey")&&NA("deck").All(i=>i==0),"temporary powers carried over");
        Assert(BI("best")==18 && BI("highest")== (sailing==2?0:9),"records at restore");
        Assert(VoyageInt("xp")==90 && VoyageInt("lamps")==0,"main quest altered");
        Assert(journal.GetProgramVariable<GameObject[]>("trophies")[5].activeSelf,"ninth-wave lantern missing");
        Assert(journal.GetProgramVariable<GameObject>("decoration").activeSelf==(sailing==3),"ring glow");
        oilAtPort=BI("oil");
        Debug.Log($"NIGHT RETURN restore={sailing-1} normal={BI("best")} hundred={BI("highest")} oil={oilAtPort} xp={VoyageInt("xp")} stars={BI("stars")} wins={BI("tallies")} ink=1 guide=3 charm=1");
        if(sailing==2){nightStep=0;return;}
        nightStep=99;
    }
    static void SaveCargo()
    {
        Assert(BI("spirit")==3&&BI("trinket")==1&&BI("charm")==1,"equip all three before exiting");
        Assert(BI("oil")==PlayerData.GetInt(player,"oar.oil"),"PlayerData oil");
        int count=0;
        foreach(int marks in journal.GetProgramVariable<int[]>("mastery"))count+=marks;
        Assert(BI("tallies")== (sailing==1?18:27)&&count>=BI("tallies"),"total paid waves");
        Assert(VoyageInt("xp")==90&&VoyageInt("lamps")==0,"only once per original first clear");
        Assert(BI("firstNight")==7,"all three first wins");
        if(sailing==1)
        {
            Assert(nightWeaponBits==127&&BI("best")==18&&BI("highest")==0,"18 wave loop");
            Assert(BI("oil")==90,"18 standard waves, three first rewards, one seal");
        }
        else
        {
            Assert(BI("best")==18&&BI("highest")==9&&BI("colors")==2,"two sets of scores");
            Assert(BI("oil")==oilAtPort+72+earnedOil,"shared first-clear reward reapplied");
            Assert(centuryPacks>=20&&reliefs>=11&&completed==7,"hundred replay");
        }
        SessionState.SetString(PassageKey+".cargo",Contents());
        Debug.Log($"NIGHT RETURN bank={sailing} waves={nightWaves} bodies={nightTotal} oil={BI("oil")} bonus={earnedOil} xp={VoyageInt("xp")} stars={BI("stars")} wins={BI("tallies")} mastery={count} wipes={nightDeaths}");
        End(true,"NIGHT RETURN checkpoint "+sailing);
    }
    static void Revisit()
    {
        switch(nightStep)
        {
        case 90:quest.SendCustomEvent("ShowBook");break;
        case 91:NightTap(66);break;
        case 92:NightTap(52);break;
        case 93:
            Assert(BI("page")==9&&BI("selected")==2,"mage spirit selection");
            NightTap(57);break;
        case 94:
            Assert(BI("spirit")==3,"earned mage spirit before close");
            NightTap(60);break;
        case 95:NightTap(55);break;
        case 96:NightTap(56);break;
        case 97:
            Assert(BI("page")==12&&BI("stars")>0,"no successful pursuit");
            NightTap(55);wait=Time.time+1.4f;break;
        case 98:SaveCargo();return;
        case 99:
            Assert(BI("tallies")==27,"expected 27 victories");
            PickWeapon(82);wait=Time.time+1.1f;break;
        case 100:
            Assert(blade.GetProgramVariable<MeshFilter[]>("pendants")[0].gameObject.activeInHierarchy,"equipped pendant absent after restart");
            Assert(view.GetProgramVariable<Transform>("guide").gameObject.activeInHierarchy,"restored spirit absent after restart");
            Photo("ReturnCompanion");
            End(true,"NIGHT RETURN restores=2 normal=18 hundred=9 wins=27 xp=90 ink, charm, guide, mastery, stars, ring");
            return;
        }
        nightStep++;
    }
}
