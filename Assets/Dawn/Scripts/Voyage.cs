using TMPro;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

// Chapters II through VII. All persistent team state is carried by Quest's
// single manual snapshot. This component also runs on the non-playing owner.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class Voyage : UdonSharpBehaviour
{
    public Quest q;
    // Hidden harbours use a separate shared puzzle. Exit and collection are
    // local so the rest of the company can continue exploring the main route.
    public GameObject[] coves, props, memories;
    public AudioClip[] reeds;
    private float animateUntil;
    public Vector3[] berths;
    [HideInInspector] public int stamps;
    [HideInInspector] public bool inside;
    private const int Unsealed=4096;
    private int shownEcho=-1, riddle;
    private string[] alcoves={"倒吹岩窟","船底量水间","四眼息炉","背镜小宴","失星台","袖珍渡口"};
    private string[] traces={"磨坊西崖的风往石缝里吹","经过闸门后，东面有个干燥的排水口","车桥下面的煤灰里有指印","转到东面书房的屏风背后","西侧高台有一截断开的星轨","根与风的高帆后传来橹声"};
    private string[] diaries={"那年逆风，他把船歌倒过来吹。我笑得忘了摇橹。","他给每只船留四尺水。连我削的小木船也有。","旧炉灭了。手掌上还有一点舍不得丢的暖。","客人没来。原来那两支蜡烛，留给的是我们。","他教我认北，说这样我就能自己回家。","今天我掌舵。你放心睡一会儿吧。"};
    private string[] clues={"按风管的高矮分辨，倒着读去程。","用小罐腾出一尺的空位，再灌满大罐。","扳动一处，自己和相邻一格都变。看火光，不看阀柄。","以金线为镜，从近到远数烛火。只碰右侧缺火的两席。","转动外圈会带动中圈。由外到内，依次把星转到最上方。","金色箭头是船头。礁线有两道，先走左侧缺口，再走右侧。"};
    private string[] answers={"中管 → 长管 → 短管","满大 → 倒小 → 空小 → 倒小 → 满大 → 倒小","复位后，扳动一号和三号。","从门口数，第二席与第四席。","复位后，外一、中二、内三。","复位后，右进，左进进，右进进，左进进，右进。"};
    private bool Ready(){return (q.echo&Unsealed)!=0;}
    private Vector3 Landing(){return Origin(q.chapter)+new Vector3(62,.12f,22);}
    private void LeaveCove()
    {
        for(int i=0;i<6;i++)Set(coves[i],false);
        inside=false;shownEcho=-1;
    }
    private void Visit(int n)
    {
        if(q.fight||Deckside())return;
        int j=q.chapter-2;
        if(n==50&&!inside)
        {
            inside=true;shownEcho=-1;riddle=0;
            Set(coves[j],true);PaintEcho();
            q.Go(Landing());q.Chime(3);q.Toast(q.L(alcoves[j])+q.L("    ·    转身可沿原路离开"));
            return;
        }
        if(!inside)return;
        if(n==57)
        {
            q.Go(berths[j]);LeaveCove();q.Chime(0);return;
        }
        if(n==58)
        {
            if(!Ready())return;
            bool firstStamp=(stamps&(1<<j))==0;
            stamps|=1<<j;
            PlayerData.SetInt("river.seals",stamps);campRev=-1;
            if(firstStamp)Earn(40);
            q.Chime(4);q.Toast(q.L("船印 ")+Total(stamps)+" / 6    "+(firstStamp?gained+"    ":"")+q.L(diaries[j]));
            return;
        }
        if(Ready()){q.Toast(q.L("船印已显形    ·    到亮起的铜环前领取"));return;}
        if(n==59){riddle=0;q.Toast(q.L("本室复位    ·    不影响外面的道路"));}
        else if(j==0){
            int e=q.echo;
            q.Toast(n==(e==0?52:e==1?53:51)?q.L("风声合上了"):q.L("听错了，重新起调"));
        }
        else if(j==3 && (n==51||n==53))q.Toast(q.L("这一对烛火相同。镜中的记号散了。"));
        else if(j==5 && n==52 && Sail(q.echo)==q.echo)q.Toast(q.L("船头碰到礁石了。先转舵。"));
        if(j==0&&n>=51&&n<=53)q.voice.PlayOneShot(reeds[n-51],.9f);
        else q.Chime(2);
        q.Send(q.chapter*100+n,0);
    }
    private int Sail(int e)
    {
        int dir=(e>>5)&3;
        int x=(e&31)%5,z=(e&31)/5;
        x+=dir==1?1:dir==3?-1:0;z+=dir==0?1:dir==2?-1:0;
        if(x<0||z<0||x>4||z>4||z==1&&x!=1||z==3&&x!=3)return e;
        return (dir<<5)+5*z+x;
    }
    private void Tune(int n)
    {
        if(q.fight||Deckside()||Ready())return;
        if(n==59){q.echo=0;return;}
        if(n<51||n>54)return;
        int e=q.echo,c=q.chapter;
        bool solved=false;
        if(c==2)
        {
            e=n==(e==0?52:e==1?53:51)?e+1:0;
            solved=e==3;
        }
        if(c==3)
        {
            int large=e&7,small=e>>3;
            if(n==51)large=5;
            if(n==52){int drop=Mathf.Min(large,3-small);large-=drop;small+=drop;}
            if(n==53)small=0;
            if(n==54){int amount=Mathf.Min(small,5-large);large+=amount;small-=amount;}
            e=small*8+large;solved=large==4;
        }
        if(c==4)
        {
            e^=n==51?3:n==52?7:n==53?14:12;
            solved=e==13;
        }
        if(c==5)
        {
            if(n==52||n==54)e|=1<<(n-51);
            else e=0;
            solved=e==10;
        }
        if(c==6)
        {
            int a=e&3,b=(e>>2)&3,d=(e>>4)&3;
            if(n==51)a=(a+1)%4;
            if(n==51||n==52)b=(b+1)%4;
            if(n==52||n==53)d=(d+1)%4;
            e=a+4*b+16*d;solved=a==1&&b==3&&d==1;
        }
        if(c==7)
        {
            if(n==52)e=Sail(e);
            else e=(e&31)+((((e>>5)+(n==51?3:1))&3)<<5);
            solved=(e&31)==24;
        }
        q.echo=solved?e|Unsealed:e;
    }
    private void PaintEcho()
    {
        if(!inside||shownEcho==q.echo)return;
        int prior=shownEcho;
        shownEcho=q.echo;
        int c=q.chapter,h=(c-2)*10,e=q.echo&4095;
        bool win=Ready();
        Set(props[h],win);Set(props[h+1],!win);
        if(win&&prior>=0){q.Toast(q.L("铜环解开了    ·    去取船印"));q.Chime(4);}
        if(c==2)for(int j=0;j<3;j++)Set(props[h+2+j],e>j);
        if(c==4||c==5)
        {
            int lit=c==4?e^13:e;
            for(int i=0;i<4;i++)Set(props[h+2+i],(lit&(1<<i))!=0);
        }
        if(c==3||c==6||c==7)
        {
            animateUntil=Time.time+.68f;
            if(prior<0)MovePuzzle(1);
        }
    }
    private void MovePuzzle(float dt)
    {
        int c=q.chapter,h=(c-2)*10,e=q.echo&4095;
        if(c==3)
        {
            for(int k=0;k<2;k++)
            {
                Transform fluid=props[h+2+k].transform;
                float target=Mathf.Max(.018f,k==0?e&7:e>>3);
                float y=Mathf.MoveTowards(fluid.localScale.y,target,dt*10);
                fluid.localScale=new Vector3(1,y,1);
            }
        }
        if(c==6)
        {
            for(int k=0;k<3;k++)
            {
                int turn=(((e>>(2*k))&3)+(k==1?1:3))%4;
                Transform star=props[h+2+k].transform;
                star.localRotation=Quaternion.RotateTowards(star.localRotation,Quaternion.Euler(0,0,-turn*90),dt*414);
            }
        }
        if(c==7)
        {
            Transform boat=props[h+2].transform,mark=props[h+3].transform;
            Vector3 to=new Vector3((e&31)%5*2-4,-.139f,6+(e&31)/5*2);
            float yaw=90*((e>>5)&3);
            boat.localPosition=Vector3.MoveTowards(boat.localPosition,to,dt*10.4f);
            boat.localRotation=Quaternion.RotateTowards(boat.localRotation,Quaternion.Euler(0,yaw,0),dt*510);
            mark.localPosition=new Vector3(boat.localPosition.x*.775f,4.42f+(boat.localPosition.z-6)*.775f,16.48f);
            mark.localRotation=Quaternion.Euler(0,0,-boat.localRotation.eulerAngles.y);
        }
    }
    private string CoveGoal()
    {
        int j=q.chapter-2;
        string label=q.L(alcoves[j])+"    ·    ";
        if(Ready())return label+((stamps&(1<<j))!=0?q.L("船印已藏入河图    ·    找纸鸟离开"):q.L("跟着光取走船印"));
        if(j==0)return label+q.L("逆风奏回程    ")+q.echo+" / 3";
        if(j==1)return label+q.L("大罐 ")+(q.echo&7)+q.L(" / 5    小罐 ")+(q.echo>>3)+q.L(" / 3    ·    大罐留下四尺");
        if(j==2)return label+q.L("熄灭所有炉芯    ·    还亮着 ")+Total(q.echo^13)+q.L(" 眼");
        if(j==3)return label+q.L("找出右边的缺烛席    ")+Total(q.echo)+" / 2";
        if(j==4)return label+q.L("三颗星，朝向同一个北方");
        return label+q.L("让小船穿过暗礁，驶向金灯");
    }

    public Transform[] roots;
    public Transform[] capstans;
    private float pumpStart,pumpEnd,pumpAt=-5f;
    public GameObject[] parts, keeps;
    public Crown[] foes;
    public Transform course;
    public ParticleSystem[] showers;
    public TextMeshProUGUI caption;
    public Material dawn, dusk;
    public AudioClip[] scores;
    [HideInInspector] public int lamps, records, secrets, arms, tempered, refined;
    private int[] saved = new int[8];
    private string[] names={"余灯驿","苔铃林庭","风蚀石峡","沉潮回廊","赤炉铸城","镜月行馆","雷冠高塔","归灯圣所"};
    private string[] relics={"","芽纹剑","回风环","潮汐杖","炉心锤","照影弓","雷索枪","归火灯"};
    private string[] beasts={"","缠根鹿王","裂翼石鹫","深铃水母","废炉巨匠","无面舞者","断翼雷使","最后的守灯人"};
    private string[] scrolls={
        "七张工单底下，压着一页油渍斑斑的交班簿。",
        "船肋要弯，桥轴要直。绳子认准两端再解。",
        "矿工在背风处写道，风去时磨刀，回程才开门。",
        "信纸是干的。师父把它塞进浮筒，说还不到拆信的时候。",
        "修理单缺一根销。铁匠说，徒弟一直随身带着。",
        "宴席少了一个人。杯沿的裂口，朝着那把空椅子。",
        "云底最后的电报只有三个字。你来开。",
        "票根没寄出去。背面写着，明天换我掌舵。"};
    private const int Tool=1, Solved=2, Elite=4, Bound=8, Shrine=16, Won=32, Lit=64,
        Page=128, Secret=256, Deck=512, A=1024, B=2048, C=4096, D=8192, E=16384, F=32768,
        G=65536,H=131072,I=262144,J=524288,K=1048576,L=2097152,M=4194304,N=8388608,O=16777216;
    private const int Tickets=A|B|C|D|E|F, Roads=G|H|I|J|K|L|M|N|O;
    private int displayed=-1,past=-1, wardOld=-1, campRev=-1, hintAt=-1, hint;
    private Transform shifting;
    private Vector3 slideStart,slideEnd;
    private float slideAt,slideLength;
    private bool Has(int k){return (q.state&k)==k;}
    private int Bit(int c){return 1<<(c-1);}
    private int Index(int c){return (c-2)*36;}
    public string Title(int c){return q.L(names[c]);}
    public string Boss(){return q.L(beasts[q.chapter]);}
    public bool Deckside(){return q.chapter==7&&Has(Deck);}
    public bool WonFight(){return q.chapter>1&&Has(Won);}
    public bool Learned(int id){return (arms & (1<<id))!=0 || (q.atSea && q.chapter==id+1 && Has(Tool));}
    public int Required(int c)
    {
        if(c==1)return 0;
        if(c<=3)return 1;
        if(c==4)return 7;
        if(c<=6)return 15;
        return 63;
    }
    public string Missing(int c,int mask)
    {
        string what="";
        for(int i=1;i<c;i++)if((Required(c)&~mask&Bit(i))!=0)what+=q.L(names[i])+" ";
        return what;
    }
    // The player's progress and loadout stay local. One int contains the entire
    // durable record so a restoration never mixes two different reward writes.
    [HideInInspector] public int xp,gear,helm,mail;
    [HideInInspector] public string gained="";
    private string[] plates={"芦叶盔","赤翎盔","玄岩盔","芦叶甲","赤翎甲","玄岩甲"};
    private int[] needLevel={2,7,13,4,10,16};
    private int[] attackValue={3,6,0,0,4,0};
    private int[] defenseValue={0,0,5,5,2,8};
    public int Level(){return 1+xp/100;}
    public int Need(int k){return needLevel[k];}
    public string ArmorName(int k){return q.L(plates[k]);}
    public string ArmorStat(int k)
    {
        int a=attackValue[k],d=defenseValue[k];
        return (a>0?q.L("攻 +")+a+"%":"")+(a>0 && d>0?"   ":"")+(d>0?q.L("防 +")+d+"%":"");
    }
    private int Catalog(int points)
    {
        int mask=0;
        for(int i=0;i<6;i++)if(points/100+1>=needLevel[i])mask|=1<<i;
        return mask;
    }
    private bool ValidPart(int mask,int id,int offset)
    {
        return id==0 || (id>0 && id<=3 && (mask&(1<<(offset+id-1)))!=0);
    }
    public int Power(int head,int chest)
    {
        return (Level()-1)/2 + (head==0?0:attackValue[head-1]) + (chest==0?0:attackValue[chest+2]);
    }
    public int GuardBonus(int head,int chest)
    {
        return Level()/2 + (head==0?0:defenseValue[head-1]) + (chest==0?0:defenseValue[chest+2]);
    }
    private int PackGrowth(int points,int head,int chest)
    {
        return Mathf.Clamp(points,0,1900)|(head<<11)|(chest<<13);
    }
    private void UnpackGrowth(int data)
    {
        xp=Mathf.Min(1900,data&2047);gear=Catalog(xp);
        helm=(data>>11)&3;mail=(data>>13)&3;
        if(!ValidPart(gear,helm,0))helm=0;
        if(!ValidPart(gear,mail,3))mail=0;
    }
    private void StoreGrowth()
    {
        PlayerData.SetInt("river.armor",PackGrowth(xp,helm,mail));
    }
    private void RestoreGrowth()
    {
        if(PlayerData.HasKey(Networking.LocalPlayer,"river.armor"))UnpackGrowth(Read("river.armor"));
        else
        {
            // Grant old saves standard first-clear credit once for each owned lamp.
            UnpackGrowth(PackGrowth(130*Total(lamps)+40*Total(stamps),0,0));
            StoreGrowth();
        }
    }
    public bool Wear(int head,int chest)
    {
        if(q.FightingHere() || q.dead || !ValidPart(gear,head,0) || !ValidPart(gear,chest,3))return false;
        helm=head;mail=chest;StoreGrowth();return true;
    }
    public void MeadowReward(int value){if(q.roaming && (value==6 || value==12 || value==20))Earn(value);}
    public void SongReward(){Earn(30);}
    public void OpenRelay()
    {
        if((q.chapter==2||q.chapter==3)&&!Has(Tool)&&!Has(Solved)&&!Has(C))q.state|=A;
    }
    private void Earn(int amount)
    {
        int previous=xp,oldLevel=Level(),before=gear;
        xp=Mathf.Min(1900,xp+amount);gear=Catalog(xp);
        gained=xp==previous?q.L("已满级"):q.L("经验 +")+(xp-previous);
        if(Level()>oldLevel)gained+="  ·  Lv."+Level();
        for(int i=0;i<6;i++)if(((gear&~before)&(1<<i))!=0)gained+=q.L("  新获")+q.L(plates[i]);
        if(xp!=previous)StoreGrowth();
    }
    public int Health()
    {
        int n=100;
        for(int i=0;i<6;i++)if((lamps&(1<<i))!=0)n+=10;
        return n;
    }
    private int Read(string key)
    {
        VRCPlayerApi p=Networking.LocalPlayer;
        return PlayerData.HasKey(p,key)?PlayerData.GetInt(p,key):0;
    }
    // PlayerData is personal. This record is independent from the shared run.
    // Three owned models, current model, unspent drafts, five emblems, worn emblem.
    [HideInInspector] public int[] locker=new int[7];
    private string[] designs={"赤羽长锋","青莲流光","玄龟折刃","逐风双镰","千叶浮轮","四象铜仪","白浪三叉","沧海月珠","冰晶魔眼","赤炭破城","熔星法槌","玄铁狮首","疾隼长弓","流月星弧","螳螂反曲","突雷长锥","紫电双戟","金鳞钩镰","燎原风灯","莲华天灯","金刚铜灯"};
    private string[] marks={"青叶","银月","金日","紫星","烬凰"};
    public string Mark(int level){return level<0?q.L("无饰章"):q.L(marks[level]);}
    public string Model(int w,int style){return style==0?q.L(relics[w+1]):q.L(designs[w*3+style-1]);}
    public int Style(int w){return (locker[w]>>3)&3;}
    public int Crest(int w){return ((locker[w]>>12)&7)-1;}
    public int Drafts(int w){return (locker[w]>>5)&3;}
    public bool Owns(int w,int style){return style==0 || (locker[w]&(1<<(style-1)))!=0;}
    public bool Stamped(int w,int level){return level<0 || (locker[w]&(128<<level))!=0;}
    private int Grant(int record,int level)
    {
        int tickets=(record>>5)&3;
        if(Total(record&7)+tickets<3)record+=32;
        record|=128<<level;
        if(((record>>7)&31)==(1<<level) && (record>>12)==0 && tickets==0 && (record&7)==0)
            record|=(level+1)<<12;
        return record;
    }
    public void Award(int w,int level)
    {
        if(w<0||w>6||level<0||level>4)return;
        bool first=((locker[w]>>7)&31)==0;
        Earn(60+level*30+(first?40:0));
        locker[w]=Grant(locker[w],level);
        PlayerData.SetInt("river.case"+w,locker[w]);
    }
    private int Dress(int record,int style,int mark)
    {
        if(style<0 || style>3 || mark< -1 || mark>4)return -1;
        if(mark>=0 && (record&(128<<mark))==0)return -1;
        if(style>0 && (record&(1<<(style-1)))==0)
        {
            if(((record>>5)&3)==0)return -1;
            record=(record-32)|(1<<(style-1));
        }
        return (record&~((3<<3)|(7<<12)))|(style<<3)|((mark+1)<<12);
    }
    public bool Equip(int w,int style,int mark)
    {
        if(w<0||w>6 || q.FightingHere())return false;
        int n=Dress(locker[w],style,mark);
        if(n<0)return false;
        locker[w]=n;
        PlayerData.SetInt("river.case"+w,n);
        return true;
    }
    private int CheckCase(int record)
    {
        record&=32767;
        int style=(record>>3)&3,mark=((record>>12)&7)-1;
        if(style>0 && (record&(1<<(style-1)))==0)record&=~(3<<3);
        if(mark>4 || (mark>=0 && (record&(128<<mark))==0))record&=~(7<<12);
        int free=3-Total(record&7);
        if(((record>>5)&3)>free)record=(record&~(3<<5))|(free<<5);
        return record;
    }
    public void Restore(bool forest,bool leaf,bool chart)
    {
        stamps=Read("river.seals")&63;
        lamps=Read("river.lights")&127;
        records=Read("river.pages")&127;
        secrets=Read("river.deep")&127;
        arms=Read("river.arms")&127;
        tempered=Read("river.forge")&127;
        refined=Read("river.trim")&127;
        for(int i=0;i<7;i++)locker[i]=CheckCase(Read("river.case"+i));
        if(forest)lamps|=1;
        if(leaf){arms|=1;tempered|=1;}
        if(chart)records|=1;
        RestoreGrowth();
        for(int i=2;i<=7;i++)saved[i]=Read("river.leg"+i);
    }
    private void Write()
    {
        PlayerData.SetInt("river.lights",lamps);
        PlayerData.SetInt("river.pages",records);
        PlayerData.SetInt("river.deep",secrets);
        PlayerData.SetInt("river.arms",arms);
        PlayerData.SetInt("river.forge",tempered);
        PlayerData.SetInt("river.trim",refined);
        campRev=-1;
    }
    public void First(bool forest,bool leaf,bool chart)
    {
        if(forest)lamps|=1;
        if(leaf){arms|=1;tempered|=1;}
        if(chart)records|=1;
        Write();
    }
    public void BellRoom()
    {
        if((arms&8)==0){q.Toast(q.L("墙里三声空响    ·    带炉心锤再来"));return;}
        secrets|=1;Set(keeps[23],true);Write();q.Chime(4);q.Toast(q.L("空铃室    ·    从钟腹回望你的来路"));q.Go(new Vector3(0,8.12f,89));
    }
    public int Route(int c){return saved[c];}
    public int Passes()
    {
        int code=0;
        for(int i=2;i<=7;i++)code|=((saved[i]&31)<<((i-2)*5));
        return code;
    }
    public int Resume(int c,int req,int shared,bool team)
    {
        if((req&Lit)!=0)return 0;
        if(!team)return req;
        // Only irreversible milestones common to all tickets survive grouping.
        req&=0x0fffffff;
        int done=(req&31)&(shared>>((c-2)*5));
        if((done&Tool)==0)return done&Elite;
        if((done&Solved)==0)return done&(Tool|Elite);
        if((done&Elite)==0)done&=~(Bound|Shrine);
        return done|(req&~1023);
    }
    public void Record(int before)
    {
        int c=q.chapter, k=Bit(c);
        int change=before<0?0:q.state&~before;
        if(Has(Tool))arms|=k;
        if(Has(Bound))tempered|=k;
        if(Has(Lit))lamps|=k;
        if(Has(Page))records|=k;
        if(Has(Secret))secrets|=k;
        saved[c]=q.state;
        PlayerData.SetInt("river.leg"+c,q.state);Write();
        q.maxHp=Health();
        if((change&Tool)!=0){q.Chime(1);q.Toast(q.L("获得 ")+q.L(relics[c])+q.L("    ·    长按 F 或下推视角摇杆选器"));}
        if((change&Page)!=0){q.Chime(2);q.Toast(q.L(scrolls[c]));}
        if((change&Secret)!=0){q.Chime(3);q.Toast(q.L("发现隐藏景观    ·    已记入六岸河图"));}
        if((change&Elite)!=0)q.Toast(q.L("侵蚀解除    ·    精粹 +3"));
        if((change&Solved)!=0){q.Chime(3);q.Toast(q.L("通路已接通    ·    去锻台完成定型"));}
        if((change&Bound)!=0){q.Chime(1);q.Toast(q.L(relics[c])+q.L(" 已定型    ·    余料 4    通往圣所的门已开"));}
        if((change&Won)!=0){q.Chime(3);q.Toast(c==7?q.L("守灯人让开了    ·    取回初火，回到长屋"):q.L("守护者俯首    ·    到庭院尽头修复界灯"));}
        if((change&Deck)!=0){q.Go(q.DeckArrival(new Vector3(0,.1f,-2)));q.Chime(0);q.Toast(q.L("原来长屋就是归船。把归火灯送上船尾的灯杆。"));}
        if((change&Lit)!=0)
        {
            q.Chime(4);q.blade.Restore(1);
            showers[c==7?6:c-2].Play();
            q.Reward(c);
            q.Toast((c==7?q.L("天亮了    ·    引灯者，欢迎回家"):q.L(names[c])+q.L("    ·    界灯亮起"))+"    /    "+gained);
        }
    }
    public bool Upgrade(int id)
    {
        if(id<1)return false;
        int mask=1<<id;
        if((lamps&mask)==0){q.Toast(q.L("铁匠    ·    带回")+q.L(names[id+1])+q.L("的界灯，再来精炼"));return true;}
        if((refined&mask)!=0){q.Toast(q.L(relics[id+1])+q.L("    ·    已精炼，架势伤害 +8"));return true;}
        refined|=mask;Write();q.Chime(1);q.Toast(q.L(relics[id+1])+q.L("    ·    界灯淬火，架势伤害 +8"));return true;
    }
    public string Direction()
    {
        if((lamps&6)!=6)return (lamps&6)==0?q.L("森灯点亮了两条路    ·    可选风蚀石峡或沉潮回廊"):((lamps&2)!=0?q.L("风已带动水轮    ·    前往沉潮回廊"):q.L("水退了，桅杆露出    ·    前往风蚀石峡"));
        if((lamps&8)==0)return q.L("风与水汇入赤炉    ·    前往赤炉铸城");
        if((lamps&48)!=48)return (lamps&48)==0?q.L("可选镜月行馆或雷冠高塔"):((lamps&16)!=0?q.L("镜光照出云底暗线    ·    前往雷冠高塔"):q.L("吊灯已亮    ·    前往镜月行馆"));
        return (lamps&64)==0?q.L("六盏灯齐了    ·    掀开火塘后的舱盖，前往归灯圣所"):q.L("引灯者    ·    白昼归航    /    选择任意灯座重游");
    }
    public string Atlas(int page)
    {
        string s="";
        if(page==0)
        {
            for(int i=1;i<=7;i++)
            {
                bool ok=(lamps&Bit(i))!=0;
                s+=(ok?"<color=#FFDA83>◆ ":((lamps&Required(i))==Required(i)?"<color=#96F0D1>◇ ":"<color=#8EA8AC>· "))+q.L(names[i])+"</color>   ";
                if(i==4)s+="\n";
            }
            return s;
        }
        if(page==8)return (records==127?q.L("新船长第一次独自靠岸，别急着替他系绳。"):q.L("七份工单    ·    ")+Total(records)+" / 7")+q.L("\n船印 ")+Total(stamps)+" / 6    "+(stamps==63?q.L("九条船都回来了。下次换我等你。"):q.L("把六枚船印悬回长屋，看远处的天。"));
        int k=Bit(page);
        return q.L(names[page])+"    /    "+((records&k)==0?q.L("工单未寻获"):q.L(scrolls[page]))+"\n"+q.L(relics[page])+((tempered&k)!=0?q.L("  已定型"):q.L("  待定型"))+((secrets&k)!=0?q.L("      隐景已发现"):q.L("      隐景尚待回访"))+(page>1?"\n"+((stamps&(1<<(page-2)))==0?q.L("船印    ·    ")+q.L(traces[page-2]):q.L(diaries[page-2])):"");
    }

    // One logical command per interaction. Source and chapter are checked by
    // Quest before reaching these pure transitions on the current owner.
    public bool Active(int id)
    {
        if(q.chapter<2||Deckside())return false;
        if(id==3)return q.fight&&!Has(Won);
        if(q.fight || Has(Won))return false;
        if(id==2)return !Has(Elite);
        if((q.chapter==2||q.chapter==3)&&Has(Shrine))return false;
        return true;
    }
    // Each new patrol reuses one approach seat. The same Quest snapshot
    // carries the milestone and the round, so a late hit cannot follow it.
    // Neither patrol is required for progress or grants a second reward.
    public bool Patrol(int id)
    {
        return (q.chapter==2||q.chapter==3) && (id==1?Has(Tool):id==0&&Has(Solved));
    }
    private void CallPatrol(int milestone)
    {
        if(Has(milestone))return;
        q.state|=milestone;
        q.Bump(milestone==Tool?9:8);
    }
    public int GuardedThreshold()
    {
        if(q.chapter!=7)return 0;
        if(q.phase<2)return 60;
        return q.phase<4?20:0;
    }
    public bool Ward(int id){return id==3&&q.chapter==7&&(q.phase==1||q.phase==3);}
    public bool Boost(int id)
    {
        return BoostAt(id,Networking.GetServerTimeInSeconds());
    }
    public bool BoostAt(int id,double now)
    {
        if(id==2)return Has(Elite);
        return id==3&&q.fight&&DawnClock.Active(now,q.until)&&!Ward(3);
    }
    private int Total(int n)
    {
        int count=0;
        for(int i=0;i<7;i++)if((n&(1<<i))!=0)count++;
        return count;
    }
    private int RoadMark()
    {
        if(Has(I))return 1;
        if(Has(L))return 2;
        return 4;
    }
    private void LightNode(int node,double now)
    {
        if(!q.fight || BoostAt(3,now))return;
        int k=1<<node,c=q.chapter;
        if(c==7)
        {
            if(!Ward(3))return;
            q.signal|=k;
            return;
        }
        if(c==5)
        {
            if(node!=(foes[3].LifePercent()>50?1:2)) {q.signal=0;return;}
            q.signal=7;
        }
        else q.signal|=k;
        if(Total(q.signal)<(c==6?3:2))return;
        q.until=DawnClock.After(now,6.5);
        q.signal=7;
    }
    private bool BrightEnough(int n)
    {
        if(q.phase==1)return n==7;
        int alive=0;
        for(int i=0;i<4;i++)if(q.ids[i]>0&&q.Eligible(q.ids[i],11))alive++;
        return Total(n)>=Mathf.Clamp(alive,2,3);
    }
    public bool Tick()
    {
        bool dirty=false;
        if(!Has(Elite)&&foes[2].Slain()){q.state|=Elite;dirty=true;}
        if(!q.fight)return dirty;
        if(foes[3].Slain()){q.state|=Won;q.StampVictory();q.fight=false;q.signal=0;q.until=0;q.down=0;return true;}
        double now=Networking.GetServerTimeInSeconds();
        if(q.chapter==7)
        {
            if((q.phase==0||q.phase==2) && foes[3].AtLightGate(GuardedThreshold()))
            {
                q.phase++;q.until=0;q.signal=q.phase==1?RoadMark():0;
                if(q.phase==3)q.until=DawnClock.After(now,q.assist?13:8);
                return true;
            }
            if(Ward(3))
            {
                if(q.phase==3 && !DawnClock.Active(now,q.until))
                {
                    q.signal=0;q.until=DawnClock.After(now,q.assist?13:8);q.misses++;
                    return true;
                }
                if(BrightEnough(q.signal)){q.phase++;q.signal=0;q.until=0;return true;}
                return dirty;
            }
        }
        if(q.until!=0&&!DawnClock.Active(now,q.until)){q.until=0;q.signal=0;dirty=true;}
        int count=foes[3].Impacts();
        if(count!=q.impulse)
        {
            q.impulse=count;
            Vector3 pos=foes[3].Impact()-Origin(q.chapter);
            if(q.chapter<7 && q.chapter!=5)
                for(int i=0;i<3;i++)if(Vector3.Distance(pos,Pylon(i))<3.5f)LightNode(i,now);
            dirty=true;
        }
        return dirty;
    }
    private Vector3 Pylon(int n)
    {
        if(n==2)return new Vector3(0,0,97);
        return new Vector3(n==0?-7:7,0,89);
    }
    public Vector3 Origin(int c){return new Vector3((c-1)*180,0,0);}
    public Vector3 Checkpoint()
    {
        if(Deckside())return q.DeckArrival(new Vector3(0,.12f,-2.05f));
        int seat=q.ArrivalSeat();
        if(q.fight && seat>=0)return Battle(seat);
        float z=q.fight?82:Has(Won)?(seat<0?98:99):Has(Bound)?69:Has(Solved)?56:Has(Tool)?27:0;
        // Clear the third arena ring after victory and the back edge at
        // the end of the seventh bridge. Solo checkpoints keep their Z.
        return PartyFooting.Group(Origin(q.chapter)+new Vector3(0,.12f,z),seat,z==56 || z==99);
    }
    public Vector3 Battle(int slot)
    {
        return PartyFooting.ShoreFight(Origin(q.chapter),slot);
    }
    public void Travel(Vector3 p)
    {
        if(Deckside())return;
        Vector3 at=p-Origin(q.chapter);
        if(inside)
        {
            if(q.fight||at.x<38)LeaveCove();
            else
            {
                if(at.y< -3.2f||Mathf.Abs(at.x-62)>17||at.z<15||at.z>44)q.Go(Landing());
                return;
            }
        }
        if(at.y< -4.5f||at.z< -12||at.z>120||Mathf.Abs(at.x)>43f)
        {
            q.Go(Checkpoint());q.Toast(q.L("纸鸟把你带回最近的落脚点"));return;
        }
        if(q.fight&&(at.z<77||at.z>104||Mathf.Abs(at.x)>13))q.Go(Battle(Mathf.Max(0,q.ArrivalSeat())));
        if(!q.fight&&!Has(Won)&&at.z>77.5f)q.Go(Checkpoint());
        if(!Has(Bound)&&at.z>64)q.Go(Checkpoint());
    }
    public void ResetBattle(bool boss)
    {
        q.phase=0;q.misses=0;q.until=0;q.signal=0;q.impulse=foes[3].Impacts();
        for(int i=boss?3:0;i<4;i++){q.Bump(i+8);foes[i].NewRound();}
    }
    public void Act(int command,int ability)
    {
        int c=q.chapter,n=command-c*100;
        if(n>=50&&n<60){Tune(n);return;}
        if(n<1||n>49)return;
        if(Deckside())
        {
            if(n==40)q.state|=1<<25;
            if(n==41&&Has(1<<25)&&!Has(Lit))
            {
                int pos=(q.state>>26)&3;
                q.state=(q.state&~(3<<26))|(((pos+1)%4)<<26);
            }
            if(n==42 && Has(1<<25) && ((q.state>>26)&3)==2)q.state|=Lit;
            return;
        }
        if(n>=10&&n<=12){LightNode(n-10,Networking.GetServerTimeInSeconds());return;}
        if(q.fight)return;
        if(n==2)q.state|=Page;
        if(n==3)q.state|=Secret;
        if(n==4 && Has(Tool)) q.state|=Elite;
        if(n==5 && Has(Tool|Solved|Elite))q.state|=Bound;
        if(n==6 && Has(Bound))q.state|=Shrine;
        if(n==7 && Has(Bound) && !Has(Won))
        {
            q.state|=Shrine;q.fight=true;q.wave++;q.down=0;
            ResetBattle(true);
        }
        if(n==8 && Has(Won))q.state|=c==7?Deck:Lit;
        if(Has(Solved)&&c!=7)return;
        if(n==15&&!Has(Solved))
        {
            if(c==7)q.state&=~Roads;
            else if(c==4)q.state&=~(C|D|E|F|G);
            else if(c==2)q.state&=~B;
            else q.state&=1023;
            return;
        }
        if(n<20 || n>36)return;
        if(c==2)
        {
            if(n==20)q.state|=A;
            if(n==21&&Has(A))CallPatrol(Tool);
            if(n==22&&Has(Tool))q.state|=B;
            if(n==24&&Has(B))CallPatrol(Solved);
        }
        if(c==3)
        {
            if(n==20 && !Has(C))q.state^=A;
            if(n==21&&Has(A))CallPatrol(Tool);
            if(n==22&&Has(Tool))q.state|=B;
            if(n==23&&Has(B))
            {
                if(Has(C)||Has(D))q.state&=~(C|D);
                else q.state|=Has(A)?D:C;
            }
            if(n==24 && Has(D)&& !Has(A))CallPatrol(Solved);
        }
        if(c==4)
        {
            if(n==20)q.state|=A;
            if(n==21&&Has(A))q.state|=B;
            if(n==22&&Has(B))q.state|=Tool;
            if(!Has(Tool))return;
            if(n==23)q.state|=C;
            if(n==24)q.state|=D;
            if(n==25){q.state&=~(E|F);q.state|=Has(D)?F:E;}
            if(n==26&&Has(F))q.state|=G|Solved;
        }
        if(c==5)
        {
            if(n==20)q.state|=Tool;
            if(n==21)q.state^=A;
            if(n==27&&Has(Tool))q.state|=G;
            if(n>=22&&n<=24 && Has(Tool|A))q.state=(q.state&~(B|C|D|E))|(B<<(n-22));
            if(n==25&&!Has(A)&&Has(C))q.state|=E;
            if(n==26&&!Has(A)&&Has(E))q.state|=Solved;
        }
        if(c==6)
        {
            if(n==20)q.state|=Tool;
            if(n==21)q.state^=A;
            if(n==22&&Has(Tool))q.state|=B;
            if(n==23&&Has(B))q.state=(q.state&~D)|C;
            if(n==24&&Has(B))q.state=(q.state&~C)|D;
            if(n==25&&Has(Tool|A|C))q.state|=Solved;
        }
        if(c==7)
        {
            if(n>=20&&n<=25)q.state|=A<<(n-20);
            if(n==26&&Has(Tickets))q.state|=Tool;
            if(!Has(Tool))return;
            if(n>=27&&n<=34 || n==36)
            {
                int step=n==36?8:n-27;
                int mask=G<<step;
                if(step%3==0||Has(mask>>1))q.state|=mask;
                if(Has(I)||Has(L)||Has(O))q.state|=Solved;
            }
        }
    }

    public void Touch(int code)
    {
        int c=q.chapter,n=code-c*100;
        if(n>=50&&n<60){Visit(n);return;}
        if(inside)return;
        if(n<1||n>49)return;
        if(n==1||n==9||n==44){if(!q.fight)q.Send(22,0);return;}
        if(n==13){Advice();return;}
        if(n==2){q.Toast(q.L(scrolls[c]));}
        if(n==3)
        {
            int key=c<4?4:c==4?5:6;
            if(c==7&&!Has(Roads)){q.Toast(q.L("从反面看六张旧票    ·    先贯通三条登台路"));return;}
            if(!q.Mastered(key)){q.Toast(q.L("石壁留下了")+q.L(relics[key+1])+q.L("的刻痕    ·    取得它再回来"));return;}
            q.Toast(c==2?q.L("碎石背后有一座风琴洞"):c==3?q.L("月纹窗外    ·    水下观潮窗"):c==4?q.L("铁皮帆船又转起来了"):c==5?q.L("窗台上    ·    两个人的手叠在一起"):c==6?q.L("针孔之下    ·    旧星路"):q.L("他们第一次渡河时，两人都站着。"));
        }
        if(n==4&&!Has(Tool)){q.Toast(q.L("先找回本区旧器    ·    或从侧面打破精英的架势"));return;}
        if(n==5)
        {
            if(Has(Bound)){q.Toast(q.L(relics[c])+q.L(" 已定型    ·    余料 ")+(Has(Won)?12:4));return;}
            int stock=4+(Has(Tool)?4:0)+(Has(Elite)?4:0)+(Has(Solved)?4:0);
            if(!Has(Tool|Elite|Solved)){q.Toast(q.L("定型    材料 ")+stock+q.L("/12    精粹 ")+(Has(Elite)?3:0)+"/3    ·    "+(!Has(Elite)?q.L("先解决精英"):q.L("先打通主路")));return;}
        }
        if(n==6&&Has(Bound)){q.Chime(1);q.blade.Restore(1);q.Toast(q.L("圣所记录    ·    药瓶和体力已补满"));}
        if(n==7&&!Has(Bound)){q.Toast(q.L("锻台尚未为旧器定型"));return;}
        if(n==8&&!Has(Won)){q.Toast(q.L("守护者的灯核尚未熄灭"));return;}
        if(n==14 || n==16)
        {
            if(!Has(Solved)){q.Toast(q.L("捷径从锻台一侧开启"));return;}
            q.Go(PartyFooting.Group(Origin(c)+new Vector3(0,.12f,n==14?0:58),q.ArrivalSeat(),false));return;
        }
        if(n==15){q.Toast(Has(Solved)?q.L("道路已锁定，保留通行"):q.L("机关复位    ·    已取得的旧器保留"));}
        if(n>=10&&n<=12)
        {
            if(!q.fight)return;
            if(c==5 && n!=(foes[3].LifePercent()>50?11:12))q.Toast(q.L("脚印在这里断开了    ·    再看看别的环"));
        }
        if(n>=20&&n<40)
        {
            if(Has(Solved)&&c!=7){q.Toast(q.L("道路已经开启    ·    从锻台前往圣所"));return;}
            Explain(c,n);
        }
        if(n==41&&!Has(1<<25)){q.Toast(q.L("把归火灯挂在船尾，再转舵。"));return;}
        if(n==42 && ((q.state>>26)&3)!=2){q.Toast(q.L("水尺与船环没有对齐，先别解缆。"));return;}
        if(n==43){q.Chime(0);q.Toast(q.L("钟绳动了一下。    ·    顺着另一根绳看看。"));return;}
        q.Send(code,q.blade.weapon);
        if(n>=10 || n==4)q.Chime(2);
    }
    // Tell the player what moved, not which control to use next. Explicit
    // solutions stay behind the paper bird / P / Help buttons.
    private void Explain(int c,int n)
    {
        string s="";
        if(c==2)
        {
            if(n==20)s=q.L("停转");
            if(n==21&&!Has(A))s=q.L("转速过快");
            if(n==22)s=Has(Tool)?q.L("驻环"):q.L("缺环");
            if(n==23)s=q.L("背风面");
            if(n==24&&!Has(B))s=q.L("空槽");
        }
        if(c==3)
        {
            if(n==20)s=Has(C)?q.L("冻结"):Has(A)?(Has(D)?q.L("水落 · 门开"):q.L("水落")):q.L("水涨");
            if(n==21&&!Has(A))s=q.L("太低");
            if(n==22)s=Has(Tool)?q.L("冰桥"):q.L("缺杖");
            if(n==23)s=!Has(B)?q.L("喷流"):Has(C)||Has(D)?q.L("融化"):Has(A)?q.L("锁高"):q.L("锁低");
            if(n==24&&(!Has(D)||Has(A)))s=q.L("水下");
        }
        if(c==4)
        {
            if(n==20)s=q.L("脱销");
            if(n==21)s=Has(A)?q.L("冷却"):q.L("锁定");
            if(n==22&&!Has(B))s=q.L("灼热");
            if(n>=23&&!Has(Tool))s=q.L("缺锤");
            else if(n==23||n==24)s=n==23?q.L("近挡"):q.L("远挡");
            else if(n==25)s=Has(D)?q.L("到位"):q.L("半开");
            else if(n==26&&!Has(F))s=q.L("未咬合");
            else if(n==27)s=q.L("空响");
        }
        if(c==5)
        {
            if(n==21)s=Has(A)?q.L("今日"):q.L("昨日");
            if(n>=22&&n<=24)s=!Has(Tool)?q.L("缺弓"):n==23?q.L("重合"):q.L("偏移");
            if(n==25)s=Has(C)?q.L("窗闩"):q.L("暗");
            if(n==27)s=q.L("月影");
        }
        if(c==6)
        {
            if(n==21)s=Has(A)?"A → ↓":"A → B";
            if(n==22)s=Has(Tool)?"B → ?":q.L("缺杆");
            if(n==23||n==24)s=!Has(B)?q.L("断路"):n==23?"B → C":"B → ↓";
            if(n==25&&!Has(A|C))s=q.L("漏电");
        }
        if(c==7)
        {
            if(n<=25)s=q.L(names[n-19])+"  ·  "+Total(((q.state|A<<(n-20))>>10)&63)+" / 6";
            if(n==26&&!Has(Tickets))s=q.L("船票 ")+Total((q.state>>10)&63)+" / 6";
            if(n>=27)
            {
                int step=n==36?8:n-27;
                if(!Has(Tool))s=q.L("缺灯");
                else if(step%3!=0&&!Has((G<<step)>>1))s=q.L("断开");
                else s=step<3?q.L("起帆"):step<6?q.L("落锤"):q.L("显影");
            }
        }
        if(s!="")q.Toast(s);
    }
    public void Advice()
    {
        if(inside)
        {
            int i=q.chapter-2;
            q.Toast(Ready()?CoveGoal():riddle++%2==0?q.L(clues[i]):q.L(answers[i]));return;
        }
        if(hintAt!=q.state){hintAt=q.state;hint=0;}
        int c=q.chapter;
        string s=Goal();
        if(!q.fight && !Has(Solved) && hint++%2==1)
        {
            if(c==2)s=q.L("停轮取环 → 西台驻环 → 南台召回。");
            if(c==3)s=q.L("升水 → 浮仓取杖 → 冻西井 → 锁高齿 → 退水 → 推门闩。");
            if(c==4)s=q.L("取销冷却，破壳得锤。砸远挡，发车，再冷却制动。");
            if(c==5)s=q.L("取弓，在昨日射中窗。回今日移画，拉开旧闩。");
            if(c==6)s=q.L("拿枪，甲转向乙。依次接乙、丙，再合闸。");
            if(c==7)s=q.L("六张票点亮后取灯。三条路，任意一条沿岸依次完成。");
        }
        q.Toast(q.L("纸鸟    ")+s);
    }
    public string Landmark()
    {
        if(inside)return Ready()?q.L("船印"):q.L(alcoves[q.chapter-2]);
        if(Deckside())return Has(Lit)?q.L("黎明渡口"):q.L("归船");
        if(Has(Lit))return q.L("归驿");
        if(Has(Won))return q.L("界灯");
        if(Has(Bound))return Boss();
        if(Has(Solved))return Has(Elite)?q.L("锻台"):q.L("精粹");
        if(q.chapter==7 && !Has(Tool))return q.L("旧票  ")+Total((q.state>>10)&63)+" / 6";
        return Title(q.chapter);
    }
    public string Goal()
    {
        if(inside)return CoveGoal();
        int c=q.chapter;
        if(Has(Lit))return c==7?q.L("黎明渡口    ·    轻触船灯靠岸，自由合影"):q.L("界灯已点亮    ·    到庭院侧边归驿");
        if(Deckside())return !Has(1<<25)?q.L("归船    ·    把初火挂在船尾的灯杆上"):((q.state>>26)&3)==2?q.L("水尺和铜环对齐了    ·    解开连向岸桩的缆绳"):q.L("转动长屋里的木轮    ·    把金色航线对准铜环");
        if(Has(Won))return c==7?q.L("最后的守灯人    ·    取回初火，回到最初的铜钟"):q.L("守护者俯首    ·    去北面的界灯");
        if(q.fight)
        {
            if(Ward(3))
            {
                if(q.phase==1)return q.L("失序    ·    补亮余下两座灯台    ")+Total(q.signal)+" / 3";
                return q.L("熄灯    ·    近身或隔空点亮灯座    ")+Total(q.signal)+" / "+Mathf.Clamp(q.Living(),2,3)+"    "+(q.until==0?0:Mathf.Max(0,Mathf.CeilToInt((float)DawnClock.Delta(q.until,Networking.GetServerTimeInSeconds()))))+q.L(" 秒");
            }
            if(Boost(3))return q.L("灯核暴露    ·    趁破绽施放蓄力技");
            if(c==2)return q.L("裂翼石鹫    ·    用两座风闸截住真俯冲");
            if(c==3)return q.L("深铃水母    ·    封住两条吸水沟槽");
            if(c==4)return q.L("废炉巨匠    ·    引它砸进冷却区，或手动开阀");
            if(c==5)return q.L("无面舞者    ·    脚印成环的才是真身    ")+(foes[3].LifePercent()>50?q.L("东侧"):q.L("北侧"));
            if(c==6)return q.L("断翼雷使    ·    诱雷或接通三柱    ")+Total(q.signal)+" / 3";
            int stage=foes[3].FinalAct();
            if(stage==0)return q.L("一 · 守渡    群灯锁定后向前走");
            if(stage==1)return q.L("二 · 逆潮    靠近灯核，躲过环浪");
            if(stage==2)return q.L("三 · 断帆    千帆落下前横移到暗处");
            if(stage==3)return q.L("四 · 蚀月    找到日轮六道光隙");
            return q.L("五 · 归昼    金日落下时迎击，或化影");
        }
        if(Has(Bound))return q.L("圣所    ·    补充药瓶，前往")+q.L(beasts[c])+q.L("的庭院");
        if(Has(Solved))return Has(Elite)?q.L("道路已通    ·    材料 16 / 12    精粹 3 / 3    前往锻台"):q.L("还缺 3 份精粹    ·    回头解决精英或使用侧边机关");
        if(!Has(Tool))
        {
            if(c==2)return Has(A)?q.L("从停下来的磨坊取下回风环"):q.L("风蚀石峡    ·    先让磨坊停下来");
            if(c==3)return Has(A)?q.L("升起来的东浮仓里藏着一根杖"):q.L("沉潮回廊    ·    去北面泵房升水，回望东浮仓");
            if(c==4)return Has(B)?q.L("铸模已冷却    ·    借长柄破壳"):Has(A)?q.L("潮汐杖    ·    冷却通红的铸模"):q.L("赤炉铸城    ·    先用回风环取出脱模销");
            if(c==5)return q.L("镜月行馆    ·    先去镜框背面找弓");
            if(c==6)return q.L("雷冠高塔    ·    取下东侧的导杆");
            return Has(Tickets)?q.L("把六岸的初火装入归火灯"):q.L("舱底旧船票    ·    从票孔照出六岸    ")+Total((q.state>>10)&63)+" / 6";
        }
        if(c==2)return Has(B)?q.L("去程上劲，回程解锁    ·    看清叶片的背面"):q.L("从西台把环送到峡心风印");
        if(c==3)return Has(C)?q.L("卡齿冻在了底部    ·    解冻重试"):!Has(B)?q.L("西井喷流下能看见什么？"):!Has(D)?q.L("浮筒与闸门，谁应该留下？"):Has(A)?q.L("止回齿咬住了    ·    回泵房"):q.L("穿过退水的通道，推上门栓");
        if(c==4)return Has(F)?q.L("远端的制动器还在发红"):q.L("让矿车停在离支点最远的地方");
        if(c==5)return Has(E)?q.L("移开的画后，找昨天留下的窗闩"):Has(C)?q.L("回到今天    ·    追踪箭光"):q.L("借昨日的月光，在旧窗留下一箭");
        if(c==6)return Has(A|C)?q.L("桥锁持续发光    ·    合闸"):q.L("从甲追到丙，找出偷走电流的支路");
        return q.L("任选一岸登台    ·    根与风    /    潮与炉    /    镜与雷");
    }

    private void Set(GameObject o,bool yes)
    {
        if(Utilities.IsValid(o)&&o.activeSelf!=yes)o.SetActive(yes);
    }
    private void Part(int n,bool yes) { Set(parts[Index(q.chapter)+n],yes); }
    public void Scene(int c)
    {
        EndSlide();LeaveCove();
        for(int i=0;i<6;i++)Set(roots[i].gameObject,c==i+2);
        Set(q.camp.gameObject,c==0);Set(q.grove.gameObject,c==1);
        past=-1;displayed=c;wardOld=-1;campRev=-1;
        RenderSettings.skybox=c==0&&(lamps&64)!=0?dawn:dusk;
        if(c>1)q.ambient.clip=scores[c-2];
        else q.ambient.clip=q.sounds[5];
        q.ambient.Play();
        Set(keeps[18],false);
        Set(keeps[23],false);
    }
    public void Home(bool finale)
    {
        int key=lamps+(finale?128:0);
        if(key!=campRev)
        {
            for(int i=0;i<6;i++)
            {
                bool done=(lamps&Bit(i+2))!=0;
                int lockMask=Required(i+2);
                Set(memories[i],(stamps&(1<<i))!=0);
                Set(keeps[i],done);
                Set(keeps[6+i],(lamps&lockMask)==lockMask);
                Set(keeps[12+i],done);
            }
            for(int m=0;m<7;m++)Set(q.mapMarks[m],(lamps&(1<<m))!=0);
            Set(memories[6],stamps==63);
            Set(keeps[18],finale);Set(keeps[23],(secrets&1)!=0);
            RenderSettings.skybox=(lamps&64)!=0?dawn:dusk;
            campRev=key;
        }
        if(!finale)return;
        bool hung=Has(1<<25);
        int pos=(q.state>>26)&3;
        Set(keeps[19],hung);
        Set(keeps[20],hung&&pos==2);
        Set(keeps[21],!Has(Lit));Set(keeps[22],Has(Lit));
        q.wheel.localRotation=Quaternion.Euler(0,0,90*pos);
        course.localRotation=Quaternion.Euler(0,(pos-2)*18,0);
        if(hung)caption.text=Has(Lit)?q.L("天   已   亮     ·     引   灯   者"):pos==2?q.L("水尺  ◆  铜环    ·    第三声钟"):q.L("水尺在岸边    ·    舵偏 ")+(pos-2)*18+"°";
        else caption.text=q.L("把初火挂到灯杆上");
    }
    public void Paint()
    {
        int c=q.chapter;
        if(Deckside())
        {
            if(displayed==7)Scene(0);
            Home(true);return;
        }
        if(inside)
        {
            if(q.fight)LeaveCove();
            else PaintEcho();
        }
        int beat=q.signal+q.phase*8+q.misses*64+(q.fight?2048:0);
        if(past==q.state && wardOld==beat)return;
        if(q.fight && wardOld!=beat)
        {
            if(q.phase==1)q.Toast(q.L("你的来路仍亮着    ·    去守住另两岸的灯"));
            if(q.phase==3)q.Toast(q.misses==0?(q.assist?q.L("十三秒内，点亮不同的船灯"):q.L("八秒内，点亮不同的船灯")):q.L("灯火又灭了    ·    从这轮重新点亮"));
            if(c==7 && wardOld>=0 && (q.phase==2 || q.phase==4) && (wardOld/8)%8==q.phase-1)
                q.Toast(q.phase==2?q.L("三灯齐明    ·    留意扑来的帆影"):q.L("灯阵已破    ·    看金日下落时机"));
            if(Boost(3))q.Toast(q.L("机关共鸣    ·    趁现在攻击灯核"));
        }
        beat=q.signal+q.phase*8+q.misses*64+(q.fight?2048:0);
        int previous=past;
        wardOld=beat;past=q.state;
        Part(0,!Has(Bound));Part(1,!q.fight&&!Has(Won));Part(2,Has(Lit));
        Part(3,Has(Elite));Part(4,Has(Secret));
        for(int i=0;i<3;i++)Part(5+i,(q.signal&(1<<i))!=0);
        bool neighbor=c==2?(q.shore&4)!=0:c==3?(q.shore&2)!=0:c==4?Has(Secret):c==5?(q.shore&32)!=0:c==6?(q.shore&16)!=0:(q.shore&63)==63;
        Part(8,neighbor);Part(34,!neighbor);Part(9,Has(Solved));Part(35,!Has(Solved));
        if(c==2)
        {
            Part(16,!Has(B)&&!Has(Solved));Part(10,!Has(A));Part(11,Has(A));Part(12,!Has(Tool));
            Part(13,Has(B)&&!Has(Solved));Part(14,!Has(Solved));Part(15,Has(Solved));
        }
        if(c==3)
        {
            Part(18,!Has(B));Part(10,Has(A));Part(11,!Has(A));Part(12,!Has(Tool));
            Part(13,Has(B));Part(14,Has(D));Part(15,Has(C));
            Part(16,!Has(A)&&!Has(D)&&!Has(Solved));Part(17,Has(A)&&!Has(Solved));
            if(previous>=0 && ((previous^q.state)&A)!=0)
            {
                Slide(Has(A)?10:11,Vector3.up*(Has(A)?-2.238f:2.238f),1.12f);
                pumpStart=PumpAngle();
                pumpEnd=Has(A)?-171f:0f;
                pumpAt=Time.time;
            }
            else if(previous<0)
            {
                pumpStart=pumpEnd=Has(A)?-171f:0;
                pumpAt=-5f;
                TurnPump(pumpEnd);
            }
            parts[Index(c)+12].transform.localPosition=Vector3.up*(Has(A)?0:-1.24f);
        }
        if(c==4)
        {
            Part(18,!Has(F)&&!Has(Solved));Part(10,!Has(Tool));Part(11,Has(B)&&!Has(Tool));Part(12,Has(Tool));
            Part(13,!Has(E)&&!Has(F));Part(14,Has(E));Part(15,Has(F));Part(16,Has(G));Part(17,Has(Solved));
            if(previous>=0 && ((previous^q.state)&(E|F))!=0)
            {
                int a=(previous&F)!=0?2:(previous&E)!=0?1:0;
                int b=Has(F)?2:Has(E)?1:0;
                Slide(13+b,Vector3.forward*(a-b)*4,.58f*Mathf.Abs(a-b));
            }
        }
        if(c==5)
        {
            Part(10,!Has(Tool));Part(11,Has(A));Part(12,!Has(A));
            for(int i=0;i<3;i++)Part(13+i,Has(B<<i));
            Part(16,!Has(A)&&!Has(E));Part(17,!Has(A)&&Has(E));Part(18,!Has(Solved));Part(19,Has(Solved));Part(32,Has(G));
        }
        if(c==6)
        {
            Part(18,!Has(C));Part(10,!Has(Tool));Part(11,!Has(A));Part(12,Has(A));Part(13,Has(B));
            Part(14,Has(C));Part(15,Has(D));Part(16,!Has(Solved));Part(17,Has(Solved));
        }
        if(c==7)
        {
            for(int i=0;i<6;i++)Part(10+i,Has(A<<i));
            Part(16,!Has(Tool));
            for(int i=0;i<9;i++)Part(17+i,Has(G<<i));
            for(int i=0;i<3;i++){Part(26+i,Has(I<<(i*3)));Part(29+i,!Has(I<<(i*3)));}
        }
    }
    public string Threat(Vector3 pos)
    {
        if(Deckside()||inside)return "";
        if(q.fight)return foes[3].Status();
        float nearest=18;string result="";
        for(int i=0;i<3;i++)
        {
            if(!foes[i].Available())continue;
            float d=Vector3.Distance(pos,foes[i].Center());
            if(d<nearest){nearest=d;result=foes[i].Status();}
        }
        return result;
    }
    private void EndSlide()
    {
        if(Utilities.IsValid(shifting))shifting.localPosition=slideEnd;
        shifting=null;
    }
    private void Slide(int part,Vector3 offset,float seconds)
    {
        EndSlide();
        shifting=parts[Index(q.chapter)+part].transform;
        slideEnd=shifting.localPosition;
        slideStart=slideEnd+offset;
        slideAt=Time.time;slideLength=seconds;
        shifting.localPosition=slideStart;
    }
    // Only the last courtyard has a moving skyline. These are editor-bound
    // stage roots. No skybox, fog or scene-wide material is changed here.
    public GameObject[] eclipseActs;
    public Transform[] eclipseMotion;
    private int eclipseStage=-1;
    private float eclipsePoll,eclipseFrame;
    private void SkyAct()
    {
        if(!Utilities.IsValid(q))return;
        if(q.chapter!=7 || !q.fight)
        {
            if(eclipseStage>=0){
                Set(eclipseActs[eclipseStage],false);
                eclipseStage=-1;
                eclipsePoll=0f;
            }
            return;
        }
        float now=Time.time;
        if(now>=eclipsePoll)
        {
            eclipsePoll=now+.1f;
            if(eclipseActs==null || eclipseMotion==null || eclipseActs.Length!=5 || eclipseMotion.Length!=5 ||
               foes==null || foes.Length<4 || !Utilities.IsValid(foes[3]))return;
            int n=foes[3].FinalAct();
            if(n<0||n>4)n=-1;
            if(n!=eclipseStage)
            {
                if(eclipseStage>=0)Set(eclipseActs[eclipseStage],false);
                eclipseStage=n;
                if(n>=0)Set(eclipseActs[n],true);
                eclipseFrame=0f;
            }
        }
        if(eclipseStage<0||now<eclipseFrame)return;
        eclipseFrame=now+.024f;
        Transform motion=eclipseMotion[eclipseStage];
        if(!Utilities.IsValid(motion))return;
        // The server clock keeps the slow cycle aligned for late joiners.
        // Its 120-second period is common to all five motions.
        float t=(float)(Networking.GetServerTimeInSeconds()%120.0);
        float a=t*.052359878f;
        if(eclipseStage==1)motion.localRotation=Quaternion.Euler(0,0,3f*t);
        else if(eclipseStage==3)motion.localRotation=Quaternion.Euler(0,0,-3f*t);
        else if(eclipseStage==0)motion.localPosition=new Vector3(.37f*Mathf.Sin(6*a),.48f*Mathf.Sin(9*a),0f);
        else if(eclipseStage==2)motion.localPosition=new Vector3(.47f*Mathf.Sin(11*a),.25f*Mathf.Cos(17*a),.31f*Mathf.Sin(8*a));
        else motion.localPosition=new Vector3(1.54f*Mathf.Sin(4*a),.35f*Mathf.Sin(8*a),0f);
    }
    private float PumpAngle(){return Mathf.SmoothStep(pumpStart,pumpEnd,Mathf.Clamp01((Time.time-pumpAt)/1.12f));}
    private void TurnPump(float angle)
    {
        Quaternion pose=Quaternion.Euler(0,0,angle);
        capstans[0].localRotation=pose;
        capstans[1].localRotation=pose;
    }
    private void Update()
    {
        SkyAct();
        if(displayed==3 && pumpAt>=0)
        {
            TurnPump(PumpAngle());
            if(Time.time-pumpAt>=1.12f)pumpAt=-5f;
        }
        if(inside&&Time.time<animateUntil)MovePuzzle(Time.deltaTime);
        if(Utilities.IsValid(shifting))
        {
            float progress=(Time.time-slideAt)/slideLength;
            if(progress>=1)EndSlide();
            else shifting.localPosition=Vector3.Lerp(slideStart,slideEnd,Mathf.SmoothStep(0,1,progress));
        }
        if(displayed==2&&!Has(A)&&Utilities.IsValid(parts[10]))
            parts[10].transform.localRotation=Quaternion.Euler(0,0,Time.time*78);
    }
}

// Server seconds are signed. Use the SDK's short-interval difference, with
// the same 32-bit millisecond wrap in editor/ClientSim implementations that
// simply subtract. Only optional deadlines use zero for "not armed".
public static class DawnClock
{
    public static double Delta(double now,double stamp)
    {
        double d=Networking.CalculateServerDeltaTime(now,stamp);
        if(d>2147483.648)return d-4294967.296;
        if(d< -2147483.648)return d+4294967.296;
        return d;
    }

    public static bool Active(double now,double until)
    {
        return until!=0.0 && Delta(now,until)<0.0;
    }

    public static double After(double now,double seconds)
    {
        double end=now+seconds;
        // A real expiry at t=0 must not be mistaken for an unarmed timer.
        return end==0.0 ? -0.000001 : end;
    }
}

public static class PartyFooting
{
    // Keep the centre for a lone player. Other seats land to either side
    // and one row behind. Some exits have a ledge behind their threshold.
    public static Vector3 Group(Vector3 centre,int seat,bool ahead)
    {
        if(seat==1)return centre+Vector3.left*1.6f;
        if(seat==2)return centre+Vector3.right*1.6f;
        if(seat==3)return centre+Vector3.forward*(ahead?1.6f:-1.6f);
        return centre;
    }
    public static Vector3 ForestFight(int seat)
    {
        return new Vector3(14+((seat%2)*2-1)*.96f,.12f,106-(seat/2)*1.6f);
    }
    public static Vector3 ShoreFight(Vector3 origin,int seat)
    {
        return origin+new Vector3(seat%2==0?-1:1,.1f,82+seat/2*1.5f);
    }
}
