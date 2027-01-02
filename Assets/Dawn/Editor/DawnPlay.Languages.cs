using System;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Persistence;

public static partial class DawnPlay
{
    public static void Languages(){SessionState.SetBool(Key+".languages",true);Run();}
    static int editionIndex,editionStep,measured,clipped;
    static readonly string[] codesText={"ZH","EN","JA","KO","RU","ES","FR","DE"};
    static string[][] rows;
    static string Term(string literal)=>rows.First(r=>r[0]==literal)[editionIndex];
    static void BeginLanguages()
    {
        lake=UnityEngine.Object.FindObjectsOfType<VRC.Udon.UdonBehaviour>().Single(b=>b.name.Contains("Ramble"));
        editionIndex=editionStep=measured=clipped=0;
        rows=Forge.LocaleRows();
        step=108;
    }
    static void CheckWords(string page)
    {
        var menu=quest.GetProgramVariable<GameObject>("menu");
        Canvas.ForceUpdateCanvases();
        foreach(var label in menu.GetComponentsInChildren<TextMeshProUGUI>())
        {
            if(!label.enabled || string.IsNullOrEmpty(label.text))continue;
            if(page=="journal" || page=="lake hints")
            {
                // Map pins have fixed glyphs and deliberately nested outlines.
                if(label.transform.IsChildOf(lake.GetProgramVariable<GameObject>("chart").transform))continue;
            }
            label.ForceMeshUpdate();
            string value=label.text;
            if(editionIndex!=0 && editionIndex!=2 && !value.Contains("Language"))
                Assert(!Regex.IsMatch(value,"[\u3400-\u9fff]"),"left Chinese on "+page+" · "+value);
            Vector2 size=label.rectTransform.rect.size;
            var ink=label.textBounds.size;
            // Catch a valid text rectangle which still obscures the neighbouring icon.
            if(page=="bag")
            {
                var signed=quest.GetProgramVariable<TextMeshProUGUI[]>("navigation");
                int slot=Array.IndexOf(signed,label);
                if(slot>=0)
                {
                    float right=slot<9?(slot%3-1)*256-60:slot<14?(slot-11.5f)*197-49:(slot-15)*278-65;
                    Assert(label.rectTransform.anchoredPosition.x-ink.x*label.transform.localScale.x*.5f>right,
                        $"icon overlap in {codesText[editionIndex]} {slot} {label.text}");
                }
            }
            if(ink.x>size.x+3 || ink.y>size.y+4)
                {clipped++;Debug.Log($"POLYGLOT OVERFLOW {page} {codesText[editionIndex]} {label.name} {ink} / {size} · "+value.Replace("\n"," / "));}
            measured++;
        }
    }
    static void LanguageStep()
    {
        wait=Time.time+.35f;
        int id=editionIndex;
        string code=codesText[id];
        string ReadLabel(string key)=>quest.GetProgramVariable<TextMeshProUGUI>(key).text;
        string Heading()=>ReadLabel("menuTitle");
        bool Menu()=>quest.GetProgramVariable<GameObject>("menu").activeSelf;
        switch(editionStep)
        {
            case 0:
                Assert(Menu() && QI("pick")==72,"language selector "+id);
                Use(50+id);
                break;
            case 1:
                Assert(!Menu() && QI("lang")==id,"selected "+code);
                Assert(PlayerData.GetInt(player,"ferry.language")==1+id,"save "+code);
                var old=quest.GetProgramVariable<string[]>("originals");
                var scene=quest.GetProgramVariable<TextMeshProUGUI[]>("inscriptions");
                int sign=Array.IndexOf(old,"新手教程");
                Assert(sign>=0 && scene[sign].text==Term("新手教程"),"tutorial sign "+code);
                if(id==0)Port(1.98f,3.17f);
                break;
            case 2:
                var signs=quest.GetProgramVariable<Transform[]>("stationNames");
                Assert(signs.Length>=7 && signs.Any(t=>t.gameObject.activeInHierarchy),"local captions in reach");
                Use(13);break;
            case 3:
                Assert(QI("pick")==13 && ReadLabel("crewTab")==Term("组队"),"bag "+code);
                Assert(!quest.GetProgramVariable<Transform[]>("stationNames").Any(t=>t.gameObject.activeInHierarchy),"station captions covered the page");
                CheckWords("bag");
                if(id==1 || id==3 || id==7)Photo("Bag"+code);
                Use(73);break;
            case 4:
                Assert(QI("pick")==73 && Heading()==Term("组队大厅"),"hall "+code);
                Assert(ReadLabel("armorTab")==Term("规则"),"rules label "+code);
                CheckWords("hall");
                Photo("Locale"+code);
                Use(64);break;
            case 5:
                Assert(ReadLabel("ledger").Contains("Invite"),"native invite directions "+code);
                CheckWords("private");
                if(id==1 || id==4 || id==7)Photo("Private"+code);
                Debug.Log("POLYGLOT LIVE "+code+" · "+Heading()+" saved="+(id+1));
                Use(49);editionStep=9;return;
            case 9:
                Assert(QI("berthInfo")==2,"lobby rules");
                CheckWords("rules");Use(50);break;
            case 10:
                Assert(quest.GetProgramVariable<int[]>("benches")[0]==player.playerId,"chosen seat");Use(68);break;
            case 11:
                Assert(QI("berthInfo")==2 && ReadLabel("armorTab")==Term("返回"),"rules from the corner");
                CheckWords("table rules");Use(68);editionStep=25;return;
            case 25:
                Assert(QI("berthInfo")==0 && ReadLabel("armorTab")==Term("规则"),"back to table list");
                Use(64);editionStep=22;return;
            case 22:
                CheckWords("ticket");Use(63);break;
            case 23:
                Assert(PlayerData.GetInt(player,"ferry.moor")>0,"ticket saved");CheckWords("saved");
                Use(65);break;
            case 24:
                Assert(PlayerData.GetInt(player,"ferry.moor")==0,"discard ticket");
                Use(58);editionStep=26;return;
            case 26:
                Assert(PlayerData.GetInt(player,"ferry.moor")==0,"discard");
                Use(65);wait+=.54f;break;
            case 27:
                Assert(AtLake(),"roaming");Dock(830,2.4f,0);break;
            case 28: Use(830);break;
            case 29: Use(65);break;
            case 30:
                Assert(QI("pick")==74 && ReadLabel("menuTitle")==Term("云栖泽"),"journal");
                CheckWords("journal");if(id==4 || id==7)Photo("LakeBook"+code);
                Use(49);break;
            case 31:
                CheckWords("lake hints");Use(68);break;
            case 32: Use(58);break;
            case 33: Use(65);break;
            case 34: Use(58);wait+=.6f;break;
            case 35:
                Assert(!AtLake(),"home from lake");
                Port(1.98f,3.17f);break;
            case 36: Use(13);break;
            case 37: Use(73);editionStep=12;return;
            case 12:
                Assert(quest.GetProgramVariable<int[]>("benches")[0]==0,"seat released");
                Use(66);break;
            case 13: Use(50);break;
            case 14:
                Assert(QI("pick")==68,"tier");CheckWords("tier");if(id==1)Photo("TiersEN");Use(57);break;
            case 15: Use(68);break;
            case 16:
                Assert(QI("pick")==69,"armor");CheckWords("armor");Use(68);break;
            case 17: Use(49);break;
            case 18:
                Assert(QI("pick")==71,"voyage");CheckWords("voyage");Use(49);break;
            case 19: Use(65);break;
            case 20:
                Assert(QI("pick")==14,"atlas");CheckWords("atlas");Use(57);break;
            case 21: Use(13);editionStep=6;return;
            case 6:
                Assert(QI("pick")==13,"back from hall");
                Use(72);break;
            case 7:
                if(++editionIndex<8){editionStep=0;return;}
                editionIndex=0;Use(50);break;
            case 8:
                Assert(!Menu() && QI("lang")==0 && PlayerData.GetInt(player,"ferry.language")==1,"reset Chinese");
                Assert(clipped==0,"overflow count "+clipped);
                Assert(measured>=1320,"too few UI controls checked");
                Debug.Log("POLYGLOT PASS switches=9 measured="+measured+" signs=8 save=8");
                End(true,"LANGUAGES");return;
        }
        editionStep++;
    }
}
