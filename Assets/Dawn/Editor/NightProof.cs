using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using UnityEngine;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class NightProof
{
    // Prints floor coverage relative to each shore for placing road encounters.
    // '.' is a walkable point on the requested plane, '+' is a trigger.
    public static void Survey()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        var text=new StringBuilder();
        for(int c=0;c<=7;c++)
        {
            q.camp.gameObject.SetActive(c==0);
            q.grove.gameObject.SetActive(c==1);
            for(int j=0;j<6;j++)q.v.roots[j].gameObject.SetActive(c==j+2);
            Physics.SyncTransforms();
            for(int h=0;h<=(c==1?1:0);h++)
            {
                text.AppendLine("@ "+c+" / "+h+"   -20      -10        0         10        20");
                for(int z=c==1?57:-2;z<=(c==0?18:c==1?102:76);z++)
                {
                    text.Append(z.ToString("000")+"        ");
                    for(int x=-20;x<=20;x++)
                    {
                        var p=new Vector3(x+Math.Max(0,c-1)*180,h*-4,z);
                        var available=Free(p);
                        bool tag=Physics.CheckCapsule(p+Vector3.up*.5f,p+Vector3.up*1.5f,.2f,1<<28,QueryTriggerInteraction.Collide);
                        if(available)text.Append(tag?'+':x%10==0?':':'.');
                        else if(Physics.Raycast(p+Vector3.up*5,Vector3.down,out var found,5.15f,1,QueryTriggerInteraction.Ignore))text.Append(Mathf.RoundToInt(found.point.y-p.y));
                        else text.Append(' ');
                    }
                    text.AppendLine();
                }
            }
        }
        Directory.CreateDirectory("Logs/Nightwatch");
        File.WriteAllText("Logs/Nightwatch/Survey.txt",text.ToString());
    }
    static void Require(bool value,string label)
    {
        if(!value)throw new Exception("Night proof failed · "+label);
    }
    public static void Check(Quest q)
    {
        var w=q.watch;
        Require(w && w.q==q && q.book && w.book==q.book && q.book.q==q,"watch");
        var v=w.view;
        Require(v && v.q==q && v.watch==w && q.book.watch==w,"view");
        Require(v.arena && !v.arena.activeSelf && v.arena.transform.position==w.pier && v.shores.All(t=>t) && v.boats.All(t=>t),"stage");
        Require(v.shores.Length==3 && v.nights.All(t=>t && t.shader.name=="Dawn/Starfall") && v.nights.Length==3,"sky");
        Require(v.voice && v.scores.Length==3 && v.scores.All(t=>t&&t.length>=24) && v.sounds.Length==9 && v.sounds.All(t=>t && t.length>.22f),"sound");
        Require(v.bodies.Length==35 && v.bodies.All(t=>t&&t.vertexCount>0) && v.joints.Length==25 && v.joints.All(t=>t),"actors");
        Require(v.flames.Length==7 && v.flames.All(t=>t&&t.vertexCount>0) && v.signals.Length>=36 && v.signals.All(t=>t&&t.vertexCount>0),"fx");
        var armament=q.blade;
        Require(armament.jewels.Length==5&&armament.jewels.All(x=>x&&x.vertexCount>0)&&armament.pendants.Length==4&&
            armament.pendants.All(x=>x&&!x.gameObject.activeSelf&&!x.GetComponent<Collider>()),"cosmetic sockets");
        Require(v.badge && v.starBadge && !v.badge.gameObject.activeSelf && v.shower.GetComponent<MeshRenderer>().sharedMaterial.shader.name=="Dawn/Glimmer","close clearance");
        Require(v.carrier&&v.targetStar&&q.book.sample&&!q.book.sample.gameObject.activeSelf,"carrier and 3D sample");
        Require(v.veil&&v.clocks.Length==5&&v.clocks.All(t=>t),"ward sockets");
        Require(v.beacons.Length==3&&v.beacons.All(x=>x&&!x.gameObject.activeSelf)&&v.swell&&v.wishBurst&&v.halo&&q.book.decoration&&!q.book.decoration.activeSelf,"ritual beacons");
        Require(v.guide&&!v.guide.gameObject.activeSelf&&v.friendParts.Length==5&&v.friendParts.All(x=>x)&&
            v.starCrown&&v.plumes&&!v.guide.GetComponentInChildren<Collider>(true),"companion");
        Require(v.roots.Length==5 && v.roots.All(t=>t&&!t.gameObject.activeSelf) && v.health.All(t=>t) && v.ashes.All(t=>t) && v.aura.All(t=>t) && v.timers.All(t=>t),"sockets");
        Require(q.codes.Contains(48)&&q.codes.Contains(49)&&q.codes[q.panelFirst]==49,"entrances");
        var b=q.book;
        Require(b.stones.Length==6 && b.stones.All(t=>t) && b.values.All(t=>t) && b.pearls.Length==5 && b.pearls.All(t=>t) && b.result && b.laurel && b.verdict && b.recap && b.portrait && b.streak && b.comboHud,"hud");
        var page=b.portrait.texture;
        Require(page && page.width==1024 && page.height==1536 && b.labels.Length==18 && b.labels.All(t=>t && t.texture==page && t.material.GetFloat("_ColorPage")>0)
            && q.blade.dialIcons.Length==8 && q.blade.dialIcons.All(t=>t && t.texture==page) && v.crests.All(t=>t && t.texture==page),"atlas");
        Require(b.trophies.Length==7 && b.trophies.All(t=>t&&!t.activeSelf),"trophies");
        int packs=0,actors=0,elites=0,bounty=0,bits=0;
        Require(w.homes.Length==35 && w.bounds.Length==35 && w.formations.Length==35,"lengths");
        for(int c=1;c<=7;c++)
        {
            Require(c==6? !w.gongs[5]&&!w.beacons[5]:w.gongs[c-1]&&w.beacons[c-1]&&!w.beacons[c-1].activeSelf,"bounty "+c);
            for(int j=0;j<5;j++){
                int key=(c-1)*5+j,n=w.formations[key];
                if(c==6){Require(n==0,"tower");continue;}
                int slots=0;
                while(n>0){
                    int m=n%10;
                    Require(m>0&&m<=7,"mask "+key);
                    bits|=1<<(m-1);n/=10;slots++;
                }
                Require(slots>=1 && slots<=5 && !string.IsNullOrWhiteSpace(w.encounters[key]) && w.bounds[key].x>1 && w.bounds[key].z>1,"pack "+key);
                if(j==4){elites++;bounty+=slots;}else{packs++;actors+=slots;}
            }
        }
        Require(packs==24 && elites==6 && bits==127,"census");
        Logic(q);
        Debug.Log($"NIGHT CHECK {packs} patrols ({actors} masks), {elites} bounties ({bounty} masks), {v.bodies.Length} parts, 3 venues, 7 flares, personal log, HUD, atlas");
    }
    const BindingFlags Data=BindingFlags.Instance|BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic;
    // These edit-mode checks exercise the actual attack and event selectors.
    // They do not need a logged-in SDK, body pose, random rolls or a clock.
    static void Logic(Quest q)
    {
        var w=q.watch;
        var fields=typeof(NightWatch).GetFields(Data).Where(f=>!f.IsLiteral&&!f.IsInitOnly).ToArray();
        var values=fields.Select(f=>f.GetValue(w)).ToArray();
        var ids=q.ids;int chapter=q.chapter,bits=q.state;
        bool fighting=q.fight,journey=q.journey,longRoute=q.procession;
        object Call(string method,params object[] args)=>typeof(NightWatch).GetMethod(method,Data).Invoke(w,args);
        try
        {
            foreach(var field in fields)if(field.GetValue(w) is Array a)field.SetValue(w,a.Clone());
            bool Moves(int job,int move,int contacts,float distance)=>(bool)Call("Technique",job,move,contacts,distance);
            Require(Moves(0,7,1,2)&&Moves(0,2,1,2)&&!Moves(0,5,1,2),"blade marks");
            Require(Moves(1,6,1,8)&&!Moves(1,0,1,8),"return marks");
            Require(Moves(2,5,1,6)&&!Moves(2,0,1,6)&&Moves(6,5,1,4),"ice and light marks");
            Require(Moves(3,5,2,1)&&!Moves(3,5,1,1)&&Moves(5,5,2,1)&&!Moves(5,5,1,1),"hammer and lance marks");
            Require(Moves(4,1,1,5.01f)&&!Moves(4,1,1,4.99f)&&!Moves(4,7,1,7),"archer marks");
            var book=q.book;var skills=book.mastery;int marks=book.deeds;
            try
            {
                book.mastery=new int[7];
                var variants=Enumerable.Range(0,7).Select(i=>book.Avatar(i)).ToArray();
                Require(variants.Distinct().Count()==7 && variants.Min()==0 && variants.Max()==6,"unique guides");
                for(int i=0;i<7;i++)
                {
                    book.deeds=3<<(2*i);book.mastery[i]=4;
                    Require(!book.Befriended(i),"needs five");
                    book.mastery[i]=5;Require(book.Befriended(i),"five and three");
                    book.deeds=2<<(2*i);Require(!book.Befriended(i),"needs three");
                    book.mastery[i]=15;Require(book.Rank(i)==3,"plumes");
                    book.mastery[i]=32;Require(book.Rank(i)==4,"crown");
                }
            }
            finally{book.mastery=skills;book.deeds=marks;}
            bool Touch(int id,float x,float z)
            {
                w.feet[0]=Vector3.zero;w.aim[0]=new Vector3(0,0,6);w.plan[0]=id;
                return w.Contact(0,new Vector3(x,0,z));
            }
            Require(Touch(5,.90f,2)&&!Touch(5,.96f,2)&&Touch(6,.67f,1)&&!Touch(6,.7f,1),"lane widths");
            Require(Touch(7,2.38f,6)&&!Touch(7,2.42f,6)&&Touch(8,3.59f,0)&&!Touch(8,3.61f,0),"impact radii");
            Require(Touch(9,.7f,6.1f)&&!Touch(9,1.13f,6.1f)&&Touch(9,2.83f,8.83f)&&!Touch(9,3.15f,9.15f),"cross");
            Require(!Touch(10,0,1.99f)&&Touch(10,0,2.01f)&&Touch(10,6.39f,0)&&!Touch(10,6.43f,0),"hollow shock");
            Require(Touch(11,1.8f,1)&&!Touch(11,1.8f,-1)&&!Touch(11,0,3.73f),"paw sweep");
            Require(!Touch(12,0,0)&&!Touch(12,0,3)&&Touch(13,1,3)&&!Touch(13,1.7f,3)&&!Touch(13,0,10.1f),"healing and breath");
            Require(Touch(14,0,17.98f)&&!Touch(14,0,18.02f)&&!Touch(14,1.04f,4)&&Touch(14,3.01f,5)&&!Touch(14,-4.7f,1),"trident");
            Require(!Touch(15,0,1.94f)&&Touch(15,0,2.03f)&&Touch(15,4.38f,0)&&!Touch(15,5.6f,0)&&Touch(15,0,6.84f)&&!Touch(15,0,10.55f),"two tides");
            Require(Touch(16,-3.4f,0)&&!Touch(16,0,-4.71f)&&Touch(16,0,-5.96f)&&!Touch(16,8.51f,0),"undertow");
            Require(Touch(17,1,4)&&!Touch(17,2.5f,4)&&Touch(17,6,4)&&!Touch(17,-6.2f,1)&&!Touch(17,1,15),"three fans");
            Require(Touch(18,.64f,14.9f)&&!Touch(18,.73f,14.76f)&&Touch(18,6,12)&&!Touch(18,6.43f,12.43f)&&!Touch(18,-1.82f,10),"eight arms");
            Require(!w.Contact(0,new Vector3(0,2,1)),"vertical separation");
            w.focus=Vector3.zero;w.shore=0;w.count=1;w.champion=-1;
            int approaches=0;
            foreach(int k in new[]{0,3,4,6})for(int a=0;a<360;a+=15)for(int d=1;d<30;d++)
            {
                w.kind[0]=k;
                var victim=Quaternion.Euler(0,a,0)*Vector3.forward*(d*.31f);
                var stop=(Vector3)Call("Landing",0,Vector3.zero,victim,9f);
                float expected=k==0?1.36f:k==3?1.72f:k==4?1.54f:1.88f;
                // A rotated unit vector has a small normalisation error.
                // Use its measured length, and check the full stopping radius.
                float distance=victim.magnitude;
                if(distance<=expected)Require(stop.sqrMagnitude<.00000001f,"no move inside personal space");
                else Require(Mathf.Abs(Vector3.Distance(stop,victim)-expected)<.0001f&&
                    Vector3.Dot(stop,victim)>=0&&stop.magnitude<=9.001f,$"safe landing k={k} a={a} d={d} stop={stop}");
                w.feet[0]=Vector3.zero;w.aim[0]=victim+victim.normalized*.42f;w.goal[0]=stop;w.plan[0]=5;
                Require(w.Contact(0,victim),"lane reaches target after stop");
                approaches++;
            }
            w.champion=0;w.kind[0]=3;
            Require(Mathf.Abs(((Vector3)Call("Landing",0,Vector3.zero,Vector3.forward*5,9f)).z-3.05f)<.0001f,"large lion clearance");
            Require(Mathf.Abs(((Vector3)Call("Landing",0,Vector3.zero,Vector3.forward*16,9f)).z-9f)<.0001f,"limit long charge");
            w.champion=-1;
            w.count=2;w.kind[0]=0;w.life[1]=34;w.plan[1]=4;w.feet[1]=Vector3.forward*3.64f;
            var next=(Vector3)Call("Landing",0,Vector3.zero,Vector3.forward*5,9f);
            Require(next.z>2.61f&&next.z<2.79f,"stagger identical landings");
            w.count=0;
            Debug.Log("NIGHT LANDING PASS "+approaches+" trajectories retain full contact, split stacked attackers");
            w.hazard=Vector3.right;w.focus=Vector3.zero;w.omen=3;w.stage=5;w.shore=0;
            Require(w.InStorm(new Vector3(.9f,0,7))&&!w.InStorm(new Vector3(.95f,0,7))&&!w.InStorm(new Vector3(5.2f,0,4)),"single lane");
            w.stage=7;
            Require(w.InStorm(new Vector3(-5.23f,0,1))&&!w.InStorm(new Vector3(6.2f,0,4)),"triple lane");
            w.omen=5;
            Require(w.InStorm(new Vector3(1,0,2.3f))&&!w.InStorm(new Vector3(1,0,2.4f)),"thunder");
            q.journey=true;q.chapter=0;q.fight=false;w.epoch=q.run;w.broken=q.wipe;
            Require(w.Current(),"active");
            q.fight=true;Require(!w.Current(),"boss excludes patrol");
            q.fight=false;w.epoch++;Require(!w.Current(),"late run");
            w.epoch--;w.broken++;Require(!w.Current(),"late wipe");
            w.broken--;q.chapter=w.shore=6;Require(!w.Current(),"tower excluded");
            for(int c=1;c<=7;c++)
            {
                if(c==6)continue;
                for(int j=0;j<5;j++)
                {
                    q.chapter=w.shore=c;
                    int key=(c-1)*5+j;
                    w.cleared=0;
                    q.state=0;
                    if(w.requires[key]!=0)Require(!(bool)Call("Road",key),"before "+key);
                    q.state=w.requires[key];Require((bool)Call("Road",key),"ready "+key);
                    w.cleared|=1<<j;Require(!(bool)Call("Road",key),"once "+key);
                    w.cleared=0;q.state|=w.expires[key];
                    if(w.expires[key]!=0)Require(!(bool)Call("Road",key),"expired "+key);
                }
            }
            int cases=0;q.procession=false;
            q.chapter=w.shore=0;
            for(int n=1;n<=4;n++)
            {
                q.ids=Enumerable.Range(0,4).Select(i=>i<n?31+i:0).ToArray();
                for(int mode=0;mode<5;mode++)
                {
                    w.mode=mode;
                    int[] peaks=new int[7];
                    for(int wave=1;wave<=90;wave++)
                    {
                        w.stage=wave;w.seed=wave*137;
                        int group=(int)Call("Company",wave);
                        int digits=0;
                        while(group!=0)
                        {
                            int unit=group%10;
                            Require(unit>=1&&unit<=7,"composition");
                            if(wave%9==0 && group<10)Require(unit==7,"ninth crown");
                            group/=10;digits++;
                        }
                        Require(digits>=3&&digits<=5,"visible seats");
                        w.omen=0;
                        for(int type=0;type<7;type++)
                        {
                            int hp=(int)Call("Health",type,n,false);
                            Require(hp>=peaks[type],"enemy scaling "+type);
                            peaks[type]=hp;
                        }
                        if(wave%3==0)
                        {
                            var choices=new[]{w.Choice(wave,0),w.Choice(wave,1),w.Choice(wave,2)};
                            Require(choices.Distinct().Count()==3&&choices.Min()>=0&&choices.Max()<=8,"blessing draws");
                        }
                        cases++;
                    }
                }
            }
            q.procession=true;
            int revisits=0;
            w.focus=w.pier;w.wonSeal=-1;w.phase=2;w.count=5;
            for(int seed=0;seed<30;seed++)
            {
                w.seed=seed*727;w.mode=seed%5;
                int tally=0;
                for(int wave=1;wave<=18;wave++)
                {
                    w.stage=wave;
                    Require(w.Squads()>=1&&w.Squads()<=4,"bounded groups");
                    for(int j=0;j<w.Squads();j++)
                    {
                        w.squad=j;
                        int n=(int)Call("Company",wave);
                        Require(n>=11111&&n<=77777,"extra crew");
                        while(n>0){Require(n%10!=0&&n%10<=7,"extra roster");n/=10;}
                        for(int i=0;i<5;i++)w.life[i]=9;
                        Require(w.Progress()==tally,"crew entry "+wave);
                        for(int i=0;i<5;i++)w.life[i]=0;
                        tally+=5;
                        Require(w.Progress()==tally,"progress "+wave);
                        int found=0;
                        int act=wave%3==0?0:1+((wave-1)/3)%3;
                        Require(w.Riddle()==act,"ritual");
                        for(int k=0;k<3;k++)
                        {
                            if(w.Rune(k)==w.Answer())found++;
                            Require((w.Beacon(k)-w.focus).sqrMagnitude<49,"reachable sign");
                        }
                        Require(found==1,"unique star");
                        revisits++;
                    }
                    if(wave==9 || wave==18)Require(tally==wave/9*100,"century");
                }
            }
            Debug.Log("NIGHT RUSH PASS "+revisits+" companies and placements, unique symbols, 100 masks per circuit");
            q.procession=false;w.squad=0;
            w.champion=0;
            for(int stage=3;stage<=18;stage+=3)
            {
                w.stage=stage;
                w.kind[0]=stage%9==0?6:stage%9==3?3:5;
                w.seals=0;Require(w.Threshold()==(stage%9==0?71:59),"first seal");
                w.seals++;Require(w.Threshold()==(stage%9==0?35:0),"late seal");
                w.seals++;Require(w.Threshold()==0,"formation end");
                w.sealPower=53;w.sequence=1;w.omen=0;w.life[0]=121;w.plan[0]=4;
                int cracks=w.cracked;
                Call("Formation",20,false,false,false);
                Require(w.life[0]==121&&w.sealPower==38,"pressure");
                Call("Formation",21,false,true,false);
                Require(w.life[0]==105&&w.sealPower==0&&w.plan[0]==3&&w.cracked==cracks+1&&w.sequence==0,"break and spill");
            }
            w.shore=0;w.stage=10;w.peak=9;w.count=5;
            for(int i=0;i<5;i++)w.life[i]=120;
            Call("StartHunt");
            int first=w.prey;
            Require(first>=0&&first<5&&w.hunt==1,"carrier assignment");
            Call("TraceStar",1<<first);Require(w.hunt==1,"must finish the carrier");
            w.life[first]=0;Call("TraceStar",1<<first);Require(w.hunt==5&&w.prey==-1,"carrier finish");
            w.stage=11;w.life[first]=90;Call("StartHunt");first=w.prey;
            Call("TraceStar",31);
            Require(w.hunt==3&&w.prey>=0&&w.prey!=first,"one relay per swing");
            Call("TraceStar",1<<first);Require(w.hunt==3,"no double tap on same carrier");
            Call("TraceStar",1<<w.prey);Require(w.hunt==5,"direct relay");
            Call("StartHunt");w.starUntil=-4;Call("TraceStar",31);
            Require(w.hunt==6&&w.prey==-1,"expired objective");
            w.stage=12;Call("StartHunt");w.seals=1;Call("Unseal",false);
            Require(w.hunt==6,"missed seal");
            w.stage=18;Call("StartHunt");Call("Unseal",true);
            Require(w.hunt==4,"second seal required");
            w.seals=2;Call("Unseal",true);Require(w.hunt==5,"both seals");
            w.peak=18;Call("StartHunt");Require(w.hunt==0&&w.prey<0,"no replay stars");
            w.shore=1;w.stage=19;Call("StartHunt");Require(w.hunt==0,"no pursuit in campaign");
            Debug.Log("NIGHT HUNT RULES PASS carriers, relay, deadline, seal pairs, no repeats, 5 charms and 4 sockets");
            Debug.Log("NIGHT RULES PASS "+cases+" wave/party/tier cases, deadlines, 14 action volumes, 3 storms and 30 road gates");
        }
        finally
        {
            for(int i=0;i<fields.Length;i++)fields[i].SetValue(w,values[i]);
            q.ids=ids;q.journey=journey;q.procession=longRoute;q.chapter=chapter;q.state=bits;q.fight=fighting;
        }
    }
    public static void Walk()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();var w=q.watch;var v=w.view;
        Check(q);q.camp.gameObject.SetActive(false);
        int total=0,spawn=0,miss=0;
        var issues=new StringBuilder();
        for(int c=0;c<=7;c++)
        {
            v.arena.SetActive(c==0);
            q.grove.gameObject.SetActive(c==1);
            for(int j=0;j<6;j++)q.v.roots[j].gameObject.SetActive(j+2==c);
            Physics.SyncTransforms();
            if(c==0)
            {
                for(int i=0;i<3;i++)
                {
                    v.shores[i].SetActive(true);Physics.SyncTransforms();
                    for(int x=-21;x<=21;x++)for(int z=-21;z<=21;z++)
                    {
                        var tile=new Vector3(x*.5f,0,z*.5f);
                        if(tile.sqrMagnitude>110.25f)continue;
                        Require(Free(w.pier+tile),"deck "+i+" "+tile);
                        total++;
                    }
                    v.shores[i].SetActive(false);
                }
                continue;
            }
            if(c==6)continue;
            for(int j=0;j<5;j++)
            {
                int key=5*(c-1)+j;
                var home=w.homes[key];var area=w.bounds[key];
                var pattern=w.formations[key];
                int slots=pattern.ToString().Length;
                var span=new Vector3(Mathf.Min(2.37f,area.x*.78f),0,Mathf.Min(1.33f,area.z*.81f));
                for(int i=0;i<slots;i++)
                {
                    float line=i%2==1?-(i+1)*.5f:i*.5f;
                    if(slots==2)line=i==0?-.62f:.62f;
                    float k=slots>3?line*.62f:line;
                    var point=home+new Vector3(Mathf.Clamp(k*span.x,-area.x,area.x),0,(i==0?-.47f:.55f)*span.z);
                    if(!Free(point)){issues.AppendLine("spawn "+key+"."+i+" "+point);miss++;}
                    spawn++;
                }
                int bad=0,n=0;
                string cells="";
                int a=Mathf.CeilToInt(area.x/.44f),b=Mathf.CeilToInt(area.z/.44f);
                for(int x=-a;x<=a;x++)for(int z=-b;z<=b;z++)
                {
                    var p=home+new Vector3(x*area.x/a,0,z*area.z/b);
                    if(!Free(p))
                    {
                        if(bad<3)cells+=" "+(p-Vector3.right*((c-1)*180)).ToString("F2");
                        bad++;
                    }
                    n++;
                }
                if(bad>0)issues.AppendLine($"rect {key} {bad}/{n}"+cells);
                total+=n;
            }
        }
        Directory.CreateDirectory("Logs/Nightwatch");
        File.WriteAllText("Logs/Nightwatch/Clearance.txt",issues.ToString());
        Debug.Log($"NIGHT WALK samples={total} starts={spawn} blocked={miss} issues={issues.Length}");
        Require(miss==0 && issues.Length==0 && spawn==91,"blocked patrol ground — see Clearance.txt");
    }
    // Offline viewer reads only the authored triangles, never a scene,
    // account, player profile or script. Data is outside Assets, so the
    // reference gallery adds zero bytes to the VRChat bundle.
    static void Shelf(Quest q)
    {
        var b=q.blade;
        var v=q.watch.view;
        int count=0;
        var result=new StringBuilder();
        result.AppendLine("// Generated by NightProof.Frames. One flat-colour triangle per 21 bytes.");
        result.AppendLine("window.DawnShelf={");
        void Write(string key,Mesh[] pieces,Transform cord=null)
        {
            var points=new System.Collections.Generic.List<Vector3>();
            var pigments=new System.Collections.Generic.List<Color32>();
            void Part(Mesh mesh,Matrix4x4 matrix)
            {
                var vertices=mesh.vertices;var colors=mesh.colors32;
                var tris=mesh.triangles;
                Require(colors.Length==vertices.Length&&tris.Length%3==0,"folio mesh "+key);
                for(int i=0;i<tris.Length;i++)
                {
                    int n=tris[i];
                    points.Add(matrix.MultiplyPoint3x4(vertices[n]));
                    if(i%3==0)pigments.Add(colors[n]);
                }
            }
            foreach(var piece in pieces)Part(piece,Matrix4x4.identity);
            if(cord)Part(cord.GetComponent<MeshFilter>().sharedMesh,Matrix4x4.TRS(cord.localPosition,cord.localRotation,cord.localScale));
            var bounds=new Bounds(points[0],Vector3.zero);
            foreach(var p in points)bounds.Encapsulate(p);
            float radius=Mathf.Max(bounds.extents.x,Mathf.Max(bounds.extents.y,bounds.extents.z));
            using(var buffer=new MemoryStream())
            using(var writer=new BinaryWriter(buffer))
            {
                for(int i=0;i<points.Count;i++)
                {
                    var p=(points[i]-bounds.center)*(32760/radius);
                    writer.Write((short)Mathf.RoundToInt(p.x));
                    writer.Write((short)Mathf.RoundToInt(p.y));
                    writer.Write((short)Mathf.RoundToInt(p.z));
                    if(i%3!=2)continue;
                    var c=pigments[i/3];
                    writer.Write(c.r);writer.Write(c.g);writer.Write(c.b);
                }
                result.Append(key).Append(":'").Append(Convert.ToBase64String(buffer.ToArray())).AppendLine("',");
                count++;
            }
        }
        for(int i=0;i<31;i++)
            Write("w"+i,new[]{b.companionModels[i]},BladeSockets.Family(i)==4?b.companionStrings[0].transform:null);
        for(int i=0;i<7;i++)Write("m"+i,v.bodies.Skip(5*i).Take(5).ToArray());
        for(int i=0;i<5;i++)Write("j"+i,new[]{b.jewels[i]});
        result.AppendLine("};");
        File.WriteAllText("Docs/Preview/Collection.js",result.ToString(),new UTF8Encoding(false));
        Require(count==43,"collection");
        Debug.Log("NIGHT SHELF PASS 31 arms, 7 creatures, 5 trinkets, "+result.Length+" chars");
    }
    public static void Frames()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        var w=q.watch;
        var v=w.view;
        Directory.CreateDirectory("Docs/Preview");
        Shelf(q);
        var go=new GameObject("Framing 夜航");
        var cam=go.AddComponent<Camera>();cam.enabled=false;
        var rt=new RenderTexture(1600,900,24){antiAliasing=4};cam.targetTexture=rt;
        cam.nearClipPlane=.035f;cam.farClipPlane=170;
        var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        q.hud.gameObject.SetActive(false);
        Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        void Capture(string name,Vector3 from,Vector3 at,float fov)
        {
            cam.transform.position=from;cam.transform.LookAt(at);cam.fieldOfView=fov;
            Canvas.ForceUpdateCanvases();
            DawnAtelier.Settle(q);
            cam.Render();RenderTexture.active=rt;
            t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();RenderTexture.active=null;
            if(name!="_")File.WriteAllBytes("Docs/Preview/"+name+".jpg",t.EncodeToJPG(94));
        }
        Capture("NightEntrance",P(.04f,1.62f,-2.05f),P(0,1.42f,4),61);
        foreach(var trophy in q.book.trophies)trophy.SetActive(true);
        q.book.decoration.SetActive(true);
        Capture("Starship",P(-.85f,1.37f,.66f),P(-1.37f,1.22f,2.51f),56);
        v.guide.gameObject.SetActive(true);
        v.guide.position=P(-1.44f,1.55f,1.82f);
        v.guide.rotation=Quaternion.Euler(0,171,0);
        v.plumes.SetActive(true);v.starCrown.SetActive(true);v.halo.SetActive(true);
        Capture("Companion",P(-1.49f,1.61f,.66f),v.guide.position+P(0,.05f,0),52);
        v.guide.gameObject.SetActive(false);
        q.camp.gameObject.SetActive(false);q.grove.gameObject.SetActive(true);w.beacons[0].SetActive(true);
        Capture("Gong",P(10.68f,1.62f,93.25f),w.gongs[0].position,49);
        q.grove.gameObject.SetActive(false);
        v.arena.SetActive(true);
        for(int k=0;k<3;k++)
        {
            foreach(var shore in v.shores)shore.SetActive(false);
            v.shores[k].SetActive(true);
            v.boats[k].localRotation=Quaternion.identity;
            RenderSettings.skybox=v.nights[k];
            Vector3 origin=w.pier;
            Capture("Dock"+(k+1),origin+P(-1.17f,1.68f,-5.7f),origin+P(0,3.24f,6.54f),64);
            Capture("Passage"+(k+1),origin+P(4.3f,6.9f,-10.8f),origin+P(-1,.65f,.4f),66);
            void Cast(Vector3 from,int[] cast,int[] moves,int champion)
            {
                w.spawn++;w.count=cast.Length;w.champion=champion;
                q.hud.position=from+Vector3.forward*1.8f;
                for(int n=0;n<cast.Length;n++)
                {
                    w.kind[n]=cast[n];w.life[n]=w.limit[n]=72;w.poise[n]=w.Guard(n);
                    w.step[n]++;w.plan[n]=moves[n];w.start[n]=22;w.span[n]=1;
                    var x=(n-(cast.Length-1)*.5f)*(cast.Length==3?3.18f:2.37f);
                    w.feet[n]=w.goal[n]=origin+P(x,0,-.12f*Mathf.Abs(x));
                    w.aim[n]=origin+P(.67f*x,0,-5.48f);
                }
                typeof(NightView).GetField("nextDraw",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(v,-1f);
                v.Draw(22.48,from);
            }
            var eye=origin+P(.11f,1.8f,-7.14f);
            var trio=k==0?new[]{0,3,1}:k==1?new[]{2,5,4}:new[]{4,6,0};
            Cast(eye,trio,new[]{4,4,4},1);
            Capture("Masks"+(k+1),eye,origin+P(.11f,1.54f,0),42);
            // With a full group on screen, count actually enabled meshes before
            // frustum/occlusion culling. This is geometry, not a VR frame rate.
            var party=new[]{trio[1],1,0,4,2};
            Cast(eye,party,new[]{k==0?14:k==1?15:17,4,4,4,4},0);
            Require(v.roots.Count(r=>r.gameObject.activeInHierarchy)==5&&
                v.shores.Count(r=>r.activeInHierarchy)==1,"pooled five-mask scene");
            var renderers=Object.FindObjectsOfType<MeshRenderer>().Where(r=>r.enabled&&
                r.GetComponent<MeshFilter>()&&r.GetComponent<MeshFilter>().sharedMesh).ToArray();
            long faces=0;
            foreach(var visible in renderers)
            {
                Mesh mesh=visible.GetComponent<MeshFilter>().sharedMesh;
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                    if(mesh.GetTopology(sub)==MeshTopology.Triangles)faces+=(long)mesh.GetIndexCount(sub)/3;
            }
            Debug.Log($"NIGHT SCENE venue={k+1} visibleShores=1 pool=5 renderers={renderers.Length} triangles={faces} preCull");
            Capture("Company"+(k+1),origin+P(.01f,2.28f,-8.85f),origin+P(.02f,1.04f,.46f),58);
            if(k==0)
            {
                q.atNight=true;w.prey=1;
                Cast(eye,trio,new[]{4,4,4},-1);
                Require(v.badge.gameObject.activeInHierarchy,"visible pursuit badge");
                Capture("Carrier",eye,origin+P(.11f,1.54f,0),42);
                // Render an actual sword finisher against a real group at two
                // distances. Compare pixel changes against the old solid pass.
                var effect=v.shower.GetComponent<MeshRenderer>();
                var shaded=effect.sharedMaterial;
                var solid=v.cues[0].GetComponent<MeshRenderer>().sharedMaterial;
                var at=origin+P(.11f,1.54f,0);
                var clear=t.GetPixels32();
                long Difference()
                {
                    var data=t.GetPixels32();
                    long total=0;
                    for(int i=0;i<data.Length;i++)total+=Math.Abs(data[i].r-clear[i].r)+Math.Abs(data[i].g-clear[i].g)+Math.Abs(data[i].b-clear[i].b);
                    return total;
                }
                v.shower.gameObject.SetActive(true);v.flash.sharedMesh=v.flames[0];
                float LightFraction(float range,string name)
                {
                    v.shower.position=eye+P(0,-.054f,1)*range;
                    v.shower.localScale=Vector3.one*(range*.387f);
                    effect.sharedMaterial=solid;Capture("_",eye,at,42);
                    long before=Difference();
                    effect.sharedMaterial=shaded;Capture(name,eye,at,42);
                    long after=Difference();
                    Require(before>2000000 && after>20000,"weapon colour samples");
                    return (float)after/before;
                }
                float near=LightFraction(.66f,"BurstClose");
                float far=LightFraction(4.15f,"BurstFar");
                Debug.Log($"NIGHT CLEARANCE near={near:F3} far={far:F3} solid=1.000");
                Require(near<.54f && far>.72f && far<1.18f,"close transparency vs distant legibility");
                v.shower.gameObject.SetActive(false);
                w.prey=-1;q.atNight=false;
            }
            var zone=origin+P(.02f,3.33f,-8.65f);
            Cast(zone,trio,k==0?new[]{5,4,6}:k==1?new[]{12,10,4}:new[]{4,13,4},1);
            Capture("Signs"+(k+1),zone,origin+P(0,.87f,-1.5f),57);
            var high=origin+P(3.45f,10.4f,-12.48f);
            w.stage=(k+1)*3;
            w.sealLimit=100;w.sealPower=67;w.sequence=1;w.seals=1;
            for(int j=0;j<(k==0?1:2);j++)
            {
                int id=k==0?14:k==1?15+j:17+j;
                Cast(high,new[]{trio[1]},new[]{id},0);
                Capture("Formation"+id,high,origin+P(0,.6f,-2.7f),id==15?84:70);
                if(j==0)
                {
                    Cast(eye,new[]{trio[1]},new[]{id},0);
                    Capture("Crown"+(k+1),eye,origin+P(0,1.65f,0),38);
                }
            }
            if(k==2)
            {
                // Drive the real local view once in flight and once on arrival.
                // No hit of the second projectile is applied to HP.
                var contact=(float[])typeof(NightView).GetField("arrive",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(v);
                void DrawShield(bool early)
                {
                    contact[0]=Time.time+(early?1f:-1f);
                    typeof(NightView).GetField("nextDraw",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(v,-1f);
                    v.Draw(22.48,high);
                }
                Require(v.veil.gameObject.activeSelf&&Mathf.Abs(v.stance[0].localScale.x-.67f)<.001f,"full shield baseline");
                w.sealPower=42;
                DrawShield(true);
                Require(!v.amounts[0].gameObject.activeSelf&&Mathf.Abs(v.stance[0].localScale.x-.67f)<.001f,"hold shield while projectile flies");
                DrawShield(false);
                Require(v.amounts[0].text=="护印  -25"&&v.amounts[0].gameObject.activeSelf&&Mathf.Abs(v.stance[0].localScale.x-.42f)<.001f,"show absorbed damage at contact");
                w.sequence=0;w.sealPower=0;w.cracked++;
                DrawShield(true);
                Require(v.veil.gameObject.activeSelf&&v.amounts[0].text=="护印  -25","hold shatter until impact");
                DrawShield(false);
                Require(!v.veil.gameObject.activeSelf&&v.amounts[0].text=="破 印","break on impact");
                Debug.Log("NIGHT CONTACT PASS shield 67/100 -> 42/100 -> break, no early text, bar or shatter");
            }
            w.seals=0;w.sequence=0;w.sealPower=0;
            v.Hide();
            q.journey=true;q.procession=true;w.shore=q.chapter=0;
            w.focus=origin;w.phase=2;w.stage=k*3+1;w.seed=221;w.spawn++;w.squad=0;
            Vector3 position=k==1?origin+P(-.53f,2.94f,-4.4f):k==2?origin+P(.94f,1.72f,1.24f):origin+P(1.94f,1.72f,.14f);
            v.DrawPuzzle(32.0,position,1.54f);
            Capture("Tide"+(k+1),position,k==1?w.Beacon(0):w.Beacon(k==0?0:1),k==2?55:k==1?56:40);
            v.Hide();q.procession=false;q.journey=false;
            if(k==2)
            {
                // Display real meshes together at a single plane for visual review.
                for(int j=0;j<5;j++)
                {
                    var gem=Object.Instantiate(q.book.sample,v.transform);
                    gem.transform.position=origin+P((j-2)*.72f,2.23f,0);
                    gem.transform.rotation=Quaternion.identity;
                    gem.transform.localScale=Vector3.one*.331f;
                    gem.sharedMesh=q.blade.jewels[j];
                    gem.gameObject.SetActive(true);
                }
                Capture("Trinkets",origin+P(0,1.75f,-3.83f),origin+P(0,1.75f,0),33);
            }
        }
        cam.targetTexture=null;rt.Release();
        Object.DestroyImmediate(t);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);
        Debug.Log("NIGHT FRAMES READY");
    }
    static bool Free(Vector3 p)
    {
        return Physics.Raycast(p+Vector3.up*.18f,Vector3.down,out var ground,.32f,1,QueryTriggerInteraction.Ignore) &&
          ground.normal.y>.90f && !Physics.CheckCapsule(p+Vector3.up*.41f,p+Vector3.up*1.67f,.31f,1,QueryTriggerInteraction.Ignore);
    }
}
