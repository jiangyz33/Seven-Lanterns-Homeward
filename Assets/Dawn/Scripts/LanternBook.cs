using TMPro;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

// Personal purchases and records are isolated from the campaign quest flags.
// No journey grants a loan weapon, an extra story draft or a permanent blessing.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class LanternBook : UdonSharpBehaviour
{
    public Quest q;
    public NightWatch watch;
    public Transform result;
    public RawImage laurel;
    public TextMeshProUGUI verdict,recap;
    private float showScore=-10f,firstCast;
    private int wounds,blocks,dodges,attacksByArt;
    private int tallies,flawless,parries,perfectSteps,artCount,runs,record;
    public void Injury(float amount)
    {
        if(amount>0)wounds+=Mathf.CeilToInt(amount);
    }
    private void SaveCard(bool active,bool ferry)
    {
        if(!active || !ferry)return;
        bool unhurt=wounds==0&&!q.dead;
        tallies=Mathf.Min(999999,tallies+1);
        if(unhurt)flawless=Mathf.Min(999999,flawless+1);
        runs=unhurt?runs+1:0;
        if(runs>record){record=runs;PlayerData.SetInt("oar.streak",record);}
        parries=Mathf.Min(9999999,parries+blocks);
        perfectSteps=Mathf.Min(9999999,perfectSteps+dodges);
        artCount=Mathf.Min(9999999,artCount+attacksByArt);
        PlayerData.SetInt("oar.wins",tallies);
        if(unhurt)PlayerData.SetInt("oar.clear",flawless);
        if(blocks>0)PlayerData.SetInt("oar.parry",parries);
        if(dodges>0)PlayerData.SetInt("oar.evade",perfectSteps);
        if(attacksByArt>0)PlayerData.SetInt("oar.art",artCount);
        if(q.dead)return;
        string header=unhurt?(runs<2?q.L("无 伤"):q.L("无伤连胜  ")+runs):wounds<q.maxHp*.3f?q.L("制 胜"):q.L("逆 风 破 浪");
        int at=Mathf.Max(1,Mathf.RoundToInt((Time.time-firstCast)*10));
        string clock=(at/10)+"."+(at%10)+q.L(" 秒");
        verdict.text=header+"      ·      "+(watch.stage%9==0?q.L("三渡全清"):q.L("第 ")+watch.stage+(q.lang==0||q.lang==2||q.lang==3?q.L(" 波"):""));
        recap.text=clock+q.L("     弹反 ")+blocks+q.L("     极闪 ")+dodges+q.L("     绝技 ")+attacksByArt;
        Art(laurel,watch.stage%9==0?68:unhurt?66:65);
        showScore=Time.time+.29f;
    }
    private void History()
    {
        q.ledger.text=q.L("夜航战绩    /   通关 ")+tallies+q.L(" 波    ·    无伤 ")+flawless+q.L(" 波\n")+
            q.L("只记录有命中且结算的波次，含百面潮\n")+q.L(reviews[selected]);
        Button(0,q.L("连胜 ")+record,47);Button(1,q.L("弹反 ")+parries,10);Button(2,q.L("极闪 ")+perfectSteps,11);
        Button(3,q.L("绝技 ")+artCount,84);Button(4,q.L("百面 ")+highest,38);Button(5,q.L("星环 ")+Stars(colors)+"/5",63);
        Button(6,q.L("普通纪录"),93);
    }
    [HideInInspector] public int stars,trinket;
    public MeshFilter sample;
    private string[] jewels={"辰砂","双鲤","六出","丹凤","游龙"};
    private int[] pricesInStars={1,3,6,12,24};
    private int[] jewelArt={43,41,86,68,38};
    private void StarLocker()
    {
        int j=selected;
        bool wearing=trinket==j+1;
        int left=pricesInStars[j]-stars;
        string state=wearing?q.L("已挂上"):left>0?q.L("还差 ")+left+q.L(" 星"):q.L("可挂上");
        q.ledger.text=q.L("追星令    /    ")+stars+q.L(" 星    ·    ")+q.L(jewels[j])+"    "+state+"\n"+
            q.L("第十波起，追猎、接力、破印轮替。达成后结算一星。\n")+
            q.L("本波亲手命中过即可。星数永久累计，挂饰不加属性。");
        for(int i=0;i<5;i++)Button(i,q.L(jewels[i])+(trinket==i+1?q.L(" 已戴"):stars<pricesInStars[i]?" "+pricesInStars[i]:""),jewelArt[i]);
        Button(5,wearing?q.L("卸下挂饰"):left>0?q.L("未解锁"):q.L("挂上兵器"),wearing?24:left>0?60:59);
        Button(6,q.L("难度纪录"),93);
        sample.sharedMesh=q.blade.jewels[j];
    }
    private void Wear()
    {
        if(stars<pricesInStars[selected])
        {
            q.Toast(q.L("第十波后，完成可选追星目标。两种夜航均可。"));return;
        }
        trinket=trinket==selected+1?0:selected+1;
        PlayerData.SetInt("oar.charm",trinket);
        q.Toast(trinket==0?q.L("已收好挂饰"):q.L(jewels[selected])+q.L("    ·    召唤任一兵器即可看见"));
    }
    private string HuntLabel()
    {
        int h=watch.hunt;
        if(h==4)return q.L("追星  ·  击破每道护印");
        if(h==5)return q.L("追星达成");
        if(h==6)return q.L("追星结束");
        if(h==0||watch.prey<0)return "";
        return (h==1?q.L("击倒"):h==2?q.L("接力命中"):q.L("再击中"))+q.L(watch.names[watch.kind[watch.prey]])+" "+watch.SecondsLeft()+q.L(" 秒");
    }

    private string[] reviews={
        "单次出航中，连续无伤过波的个人最高纪录",
        "蓝条即将耗尽，迎向金光按格挡可弹反",
        "在即将中招时闪避，能触发极限闪避",
        "普攻积一段，蓄力两段，弹反三段，满段触发",
        "百面潮每九波一百只，可在总览中出发",
        "在同一轮百面潮中每波都有命中，打完九波获得"};
    public GameObject[] trophies;
    public GameObject comboHud;
    public TextMeshProUGUI streak;
    public Image[] pearls;
    public RawImage portrait;
    public RawImage[] labels,stones;
    public TextMeshProUGUI[] values;
    public int[] symbols;
    [HideInInspector] public int charm,oil,best,routes,seen,unlocked;
    [HideInInspector] public int[] mastery=new int[7];
    // Lamp spirits are personal field guides. Neither progress nor the
    // selected model can modify campaign stats or party membership.
    [HideInInspector] public int deeds,spirit,wish;
    private string[] spiritNames={"小烛","长翎","听雨","团墨","镜花","霁雷","阿响"};
    private string[] taskLines={
        "第三剑命中，或成功弹反、反击",
        "让回程风环命中异兽",
        "蓄力水弹命中异兽",
        "一次蓄力锤击中两只异兽",
        "在五米外用箭命中异兽",
        "一次蓄力雷枪串起两只异兽",
        "在异兽附近展开光域"};
    public int Avatar(int w){return w==5?6:w==6?5:w;}
    public int Marks(int w){return (deeds>>(w*2))&3;}
    public bool Befriended(int w){return w>=0 && w<7 && Rank(w)>=2 && Marks(w)>=3;}
    public string Contract(int w)
    {
        return q.L(jobs[w])+q.L("    ·    参战 ")+Mathf.Min(5,mastery[w])+q.L("/5    ·    招式 ")+Marks(w)+"/3";
    }
    private void Retinue(int index)
    {
        if(!loaded)return;
        if(!Befriended(index))
        {
            wish=wish==index+1?0:index+1;
            PlayerData.SetInt("oar.wish",wish);
            q.Toast(wish==0?q.L("取消追踪"):q.L(jobs[index])+"   ·   "+q.L(taskLines[index]));
            return;
        }
        spirit=spirit==index+1?0:index+1;
        PlayerData.SetInt("oar.spirit",spirit);
        q.Toast(spirit==0?q.L("灯灵已回船"):q.L(spiritNames[index])+q.L(" 已同行   ·   附近巡怪与锣台会引它带路"));
        q.Chime(1);
    }
    private void Contracts()
    {
        int w=selected;
        bool found=Befriended(w);
        int n=Rank(w);
        string name=q.L(spiritNames[w])+(n==4?q.L("  ·  星冠"):n==3?q.L("  ·  金翎"):"");
        string message=found?(n==4?q.L("已满阶   ·   遇敌时自动藏起"):n==3?q.L("参战 32 场可戴星冠"):q.L("参战 15 场可获金翎")):q.L("每场至多计一次，巡岸、悬赏和夜航均可");
        q.ledger.text=name+"    "+Contract(w)+"\n"+(found?q.L("在营地随行，靠近巡怪或悬赏锣时带路"):q.L(taskLines[w]))+"\n"+message;
        for(int i=0;i<7;i++)
        {
            string state=spirit==i+1?q.L(" 同行"):Befriended(i)?q.L(" 可唤"):wish==i+1?q.L(" 追踪"):" "+Marks(i)+"/3";
            Button(i,q.L(jobs[i])+state,32+Avatar(i));
        }
        Button(7,found?(spirit==w+1?q.L("收回灯灵"):q.L("召唤同行")):wish==w+1?q.L("取消追踪"):q.L("追踪委托"),found?91:92);
    }
    // Hundred-mask records are separate from the normal ferry peak.
    public GameObject decoration;
    [HideInInspector] public int colors,highest;
    private int[] flood=new int[5];
    private int lived,activeSet=-1;
    private string[] rubric={
        "九波共一百只异兽，每批五只。\n每三波靠岸选祝福。清完九波可继续下一个百面潮。\n队友从同一入口加入。准备好再点击下方出发。",
        "绯叶渡   ·   用武器击破金枫灯。\n冲击波会削去本批敌人近四分之一生命并使其失衡。\n剑、锤、灯需要靠近，弓和杖可以远射。",
        "鲸落湾    ·    站进碧色潮眼约一秒。\n圈内有人即可。全员回复血量、专注，异兽失衡。\n可以边站边施法或弹反。",
        "千灯台    ·    击中提示中的日、月或星。\n看轮廓辨识。命中后敌人失衡并损失 35% 生命。\n选择错了可以再试。",
        "机关为可选挑战，每解一次加一灯油。\n每波额外加两灯油。整波打完再记一次熟练和委托。\n同一渡失败后，重复波次不再结算。",
        "完整参与同一轮九波，解锁百面星环。\n星环会挂到营地灯船上，灯灵也能戴。\n每档首次完成可额外获得十二灯油。"};
    private void TidePage()
    {
        int d=q.difficulty;
        if(selected==6)
        {
            string a="",b="";
            for(int i=0;i<5;i++)
            {
                string name=q.L(tiers[i])+" "+flood[i]+((colors&(1<<i))!=0?" ◆   ":"    ");
                if(i<3)a+=name;else b+=name;
            }
            q.ledger.text=q.L("百面潮   ·   最高波次    /    ◆ 已得星环\n")+a+"\n"+b;
        }
        else q.ledger.text=q.L(rubric[selected]);
        Button(0,q.L("九波百面"),38);Button(1,q.L("击枫灯"),69);Button(2,q.L("踏潮眼"),71);
        Button(3,q.L("辨星象"),73);Button(4,q.L("灯油结算"),39);Button(5,q.L("百面星环"),47);
        Button(6,q.L(tiers[d])+" "+flood[d]+q.L(" 波"),64+d);
    }
    public void Relieve(int type)
    {
        if(q.dead || !q.playing || !q.atNight)return;
        int aid=type==2?21:type==0?8:0;
        if(aid>0)q.blade.hp=Mathf.Min(q.maxHp,q.blade.hp+aid);
        q.blade.focus=Mathf.Min(100,q.blade.focus+(type==2?36:type==0?12:22));
        if(type>0)
        {
            q.Chime(1);
            q.Toast(type==1?q.L("枫灯破    ·    敌群失衡"):type==2?q.L("鲸歌    ·    全员回复，敌群失衡"):q.L("群星共鸣    ·    追击失衡敌人"));
        }
    }
    private string ClockFace(Vector3 at)
    {
        Vector3 diff=at-(q.hud.position-q.hud.forward*1.8f);
        diff.y=0;
        float x=Vector3.Dot(q.hud.right,diff);
        float z=Vector3.Dot(q.hud.forward,diff);
        if(diff.sqrMagnitude<3.4f)return q.L("脚下");
        if(Mathf.Abs(x)<Mathf.Abs(z)*.43f)return z>0?q.L("前方"):q.L("身后");
        return x>0?(z<-.37f?q.L("右后"):q.L("右侧")):(z<-.37f?q.L("左后"):q.L("左侧"));
    }
    private string Challenge()
    {
        int task=watch.Riddle();
        if(task==0)return q.L("余 ")+watch.Remaining()+"    ·    "+watch.TideName();
        if(task==1)return ClockFace(watch.Beacon(0))+q.L("击枫灯");
        if(task==2)return watch.chargeAt!=0?q.L("保持站定"):q.L("进")+ClockFace(watch.Beacon(0))+q.L("潮眼");
        int n=watch.Answer();
        int target=watch.Rune(0)==n?0:watch.Rune(1)==n?1:2;
        return ClockFace(watch.Beacon(target))+q.L("击")+watch.RuneName(n);
    }
    private int[] medals=new int[5];
    private string[] tricks={"穿林斩","回风聚","寒潮锁","开山震","流星雨","奔雷网","归火祷"};
    private string[] jobs={"剑卫","御风者","法师","重卫","射手","枪士","守灯者"};
    private string[] craft={
        "第三刀会扫到邻敌，蓄满连击追加扇斩",
        "回程命中追加伤害，连击把敌群牵到一起",
        "蓄力水弹冻结敌人，连击延长冰封",
        "蓄力打穿前甲，连击震碎周围敌人的架势",
        "蓄力箭波及相邻目标，连击引落流星",
        "蓄力电弧跳向邻敌，连击扩大导电范围",
        "光域展开时推散近敌，连击为自己恢复生命"};
    private string[] notes={
        "爪印亮起后会直扑。横移，或迎面弹反再追斩。",
        "短暂悬停后放出贯穿箭。看金线，快抵达时举盾。",
        "伞面朝上时会连线救治同伴。蓄力一击能打断。",
        "正面硬甲削减普通伤害。用重击破甲，红圈外避震。",
        "双翼在你的落脚点画叉。往四个缺口走，或弹反。",
        "敲鼓震出一圈空心浪。贴近鼓心，或跳步穿过浪头。",
        "张口吐出红色锥形焰。横移靠近，等它回身再打。"};
    private string[] names={"松针","流火","听雷","引星","铁木","汲光","碎浪","长明","连珠"};
    private string[] effects={"普攻 +5","蓄力 +11","反击 +14","追击一敌","承伤 −8%","回专注","削势 +8","战后 +8 血","四段爆发"};
    private string[] gems={"原木","照胆","长风","聚炎","抢先","裂岩","返春"};
    private string[] lines={"不附加效果","弹反与追击伤害 +12","连击时限延长至 4.4 秒","蓄力命中伤害 +6","满血敌人额外受到 8 点伤害","连击爆发多削 28 架势","每次连击爆发恢复 8 生命"};
    private int[] prices={0,12,24,36,48,70,96};
    private string[] tiers={"辅助","标准","困难","噩梦","归烬"};
    private string[] augments={"无额外天象","起手更快","强化护甲","焰线横扫","敌群缓慢回血","脚下降雷"};
    private int page,selected,warning=-1,firstNight,restPage=-1,lastDock=-1,before=-1;
    private int[] cache=new int[22];
    private float warnUntil,flashTo;
    private bool loaded;
    private int Read(string key)
    {
        if(PlayerData.HasKey(Networking.LocalPlayer,key))return PlayerData.GetInt(Networking.LocalPlayer,key);
        return 0;
    }
    public void Restore()
    {
        if(loaded)return;
        oil=Mathf.Clamp(Read("oar.oil"),0,999999);
        unlocked=(Read("oar.seals")&127)|1;
        charm=Mathf.Clamp(Read("oar.ink"),0,6);
        if((unlocked&(1<<charm))==0)charm=0;
        routes=Read("oar.road")&95;
        seen=Read("oar.faces")&127;
        firstNight=Read("oar.trip")&7;
        colors=Read("oar.colors")&31;
        stars=Mathf.Clamp(Read("oar.stars"),0,999999);
        trinket=Mathf.Clamp(Read("oar.charm"),0,5);
        if(trinket>0 && stars<pricesInStars[trinket-1])trinket=0;
        tallies=Mathf.Clamp(Read("oar.wins"),0,999999);
        flawless=Mathf.Clamp(Read("oar.clear"),0,tallies);
        parries=Mathf.Clamp(Read("oar.parry"),0,9999999);
        perfectSteps=Mathf.Clamp(Read("oar.evade"),0,9999999);
        artCount=Mathf.Clamp(Read("oar.art"),0,9999999);
        record=Mathf.Clamp(Read("oar.streak"),0,flawless);
        for(int w=0;w<7;w++)mastery[w]=Mathf.Clamp(Read("oar.form"+w),0,999999);
        deeds=Read("oar.deeds")&16383;
        spirit=Mathf.Clamp(Read("oar.spirit"),0,7);
        wish=Mathf.Clamp(Read("oar.wish"),0,7);
        if(!Befriended(spirit-1))spirit=0;
        if(Befriended(wish-1))wish=0;
        for(int j=0;j<5;j++){
            flood[j]=Mathf.Clamp(Read("oar.tide"+j),0,9999);
            highest=Mathf.Max(highest,flood[j]);
            medals[j]=Mathf.Clamp(Read("oar.peak"+j),0,9999);
            best=Mathf.Max(best,medals[j]);
        }
        for(int j=0;j<cache.Length;j++)cache[j]=-2;
        loaded=true;Gallery();
    }
    public int Rank(int weapon)
    {
        if(weapon<0 || weapon>6)return 0;
        int s=mastery[weapon];
        return s>=32?4:s>=15?3:s>=5?2:s>0?1:0;
    }
    private int Stars(int bits)
    {
        int n=0;for(int j=0;j<7;j++)if((bits&(1<<j))!=0)n++;
        return n;
    }
    private void Gallery()
    {
        if(decoration.activeSelf!=(colors!=0))decoration.SetActive(colors!=0);
        for(int j=0;j<7;j++)
        {
            bool on=j==5?Mathf.Max(best,highest)>=9:(routes&(1<<j))!=0;
            if(trophies[j].activeSelf!=on)trophies[j].SetActive(on);
        }
    }
    public void ResetTrip()
    {
        restPage=-1;lastDock=-1;before=-1;flashTo=0;lived=0;activeSet=-1;
        runs=0;lastFall=watch.broken;showScore=-10;
    }
    private int Mine(){return watch.Seat(Networking.LocalPlayer.playerId);}
    public void Reward(int road,int wave,int weapons,int faces)
    {
        if(q.roaming || !loaded || !q.playing || q.chapter==6 || q.training || q.fight)return;
        bool ferry=road<0;
        bool named=ferry?wave%3==0:road%5==4;
        int gain=(ferry?(named?8:3):named?9:2)+Mathf.Max(0,watch.mode-1);
        bool first=false;
        bool bright=false;
        if(ferry)
        {
            if(!q.atNight || wave<1)return;
            int mode=watch.mode;
            if(watch.Hundred())
            {
                gain+=2+watch.secrets;
                if(wave>flood[mode])
                {
                    flood[mode]=wave;highest=Mathf.Max(highest,wave);
                    PlayerData.SetInt("oar.tide"+mode,wave);
                }
                int chapter=(wave-1)/9;
                if(activeSet!=chapter){activeSet=chapter;lived=0;}
                if((weapons&127)!=0)lived|=1<<((wave-1)%9);
                if(wave%9==0 && lived==511 && (colors&(1<<mode))==0)
                {
                    colors|=1<<mode;gain+=12;bright=true;
                    PlayerData.SetInt("oar.colors",colors);
                }
            }
            else if(wave>medals[mode])
            {
                medals[mode]=wave;best=Mathf.Max(best,wave);
                PlayerData.SetInt("oar.peak"+mode,wave);
            }
            if(named && wave<=9)
            {
                int flag=1<<(wave/3-1);
                if((firstNight&flag)==0){firstNight|=flag;first=true;PlayerData.SetInt("oar.trip",firstNight);}
            }
        }
        else if(named)
        {
            int bit=1<<(road/5);
            if((routes&bit)==0){routes|=bit;first=true;PlayerData.SetInt("oar.road",routes);}
        }
        bool hunting=ferry && wave>=10 && (weapons&16384)!=0 && (weapons&127)!=0;
        if(hunting)
        {
            stars=Mathf.Min(999999,stars+1);PlayerData.SetInt("oar.stars",stars);
        }
        SaveCard((weapons&127)!=0,ferry);
        if(first)
        {
            q.v.SongReward();
            gain+=6;
        }
        if(named)Gallery();
        if((faces&~seen)!=0){seen|=faces;PlayerData.SetInt("oar.faces",seen);}
        int newRank=-1,newFriend=-1,oldMarks=deeds;
        for(int w=0;w<7;w++)
        {
            if((weapons&(1<<w))==0)continue;
            bool friend=Befriended(w);
            if((weapons&(1<<(w+7)))!=0 && Marks(w)<3)deeds+=1<<(w*2);
            int r=Rank(w);
            mastery[w]=Mathf.Min(999999,mastery[w]+1);
            if(r<Rank(w))newRank=w;
            if(!friend && Befriended(w))
            {
                if(wish==w+1){wish=0;PlayerData.SetInt("oar.wish",0);}
                newFriend=w;
            }
            PlayerData.SetInt("oar.form"+w,mastery[w]);
        }
        if(oldMarks!=deeds)PlayerData.SetInt("oar.deeds",deeds);
        oil=Mathf.Min(999999,oil+gain);
        PlayerData.SetInt("oar.oil",oil);
        if(!q.dead)
        {
            int aid=ferry?(named?32:11)+8*watch.Rank(Mine(),7):named?27:8;
            q.blade.hp=Mathf.Min(q.maxHp,q.blade.hp+aid);
            q.blade.focus=Mathf.Min(100,q.blade.focus+(named?44:17));
            if(named)q.blade.bottles=Mathf.Min(2,q.blade.bottles+1);
        }
        string result=ferry?(watch.Hundred()?q.L("百面潮 · "):q.L("夜航 · "))+q.L("第 ")+wave+(q.lang==0||q.lang==2||q.lang==3?q.L(" 波"):""):q.L(watch.encounters[road]);
        string line=first?q.L("首胜  ")+q.v.gained:newRank>=0?q.L(jobs[newRank])+q.L(" 熟练 ")+Rank(newRank)+q.L(" 阶"):named?q.L("药瓶补充"):q.L("生命与专注回复");
        if(wish>0&&!first && (weapons&(1<<(wish-1)))!=0)line=Contract(wish-1);
        if(newFriend>=0)line=q.L("灯灵 ")+q.L(spiritNames[newFriend])+q.L("    ·    夜航帖里可召唤");
        if(bright)line=q.L("百面星环已点亮");
        if(hunting)
        {
            line=q.L("追星 +1   ·   累计 ")+stars;
            for(int j=0;j<5;j++)if(pricesInStars[j]==stars)line=q.L("解锁 ")+q.L(jewels[j])+q.L("    ·    难度纪录 / 追星令");
        }
        q.Toast(result+q.L("    灯油 +")+gain+"    ·    "+line);
        q.Chime(named?4:1);
    }
    public void AtSea(int slot)
    {
        if(!q.atNight || slot<0)return;
        int district=watch.District();
        if(before!=district){before=district;watch.view.Land(true,district);}
        if(watch.phase==4)
        {
            if(DawnClock.Delta(watch.change,Networking.GetServerTimeInSeconds())>.23)return;
            if(lastDock!=watch.spawn && !q.dead && !q.blade.selecting && !q.menu.activeSelf && !watch.Ready(slot))
            {
                lastDock=watch.spawn;
                q.ShowBook();
            }
        }
        else if(restPage>=0 && watch.phase!=4)
        {
            restPage=-1;q.PutAway();
        }
    }
    private int lastFall;
    public void Alert()
    {
        if(watch.squad==0)
        {
            if(lastFall!=watch.broken){lastFall=watch.broken;runs=0;}
            wounds=0;blocks=0;dodges=0;attacksByArt=0;firstCast=Time.time;
        }
        showScore=-10;
        if(q.atNight && watch.stage>=10 && watch.squad==0 && watch.hunt>0)
        {
            q.Toast(watch.hunt==1?q.L("追星令    ·    九秒内击倒金星标记的异兽"):
                watch.hunt==2?q.L("追星令    ·    命中金星目标，再于五秒内命中下一只"):q.L("追星令    ·    击碎魁首的每一道护印"));
        }
        else if(q.atNight && watch.Hundred() && watch.Squads()>1)
        {
            int d=watch.District();
            string help=d==0?q.L("击碎枫灯可震退敌群"):d==1?q.L("踏住潮眼可全队回血"):q.L("击中指定星象可破势");
            q.Toast(watch.TideName()+"    ·    "+help);
        }
        else if(q.atNight)q.Toast(q.L("第 ")+watch.stage+q.L(" 波    ·    ")+watch.TideName()+"   "+q.L(augments[watch.omen]));
        else if(watch.station>=0)
            q.Toast(q.L(watch.encounters[watch.station])+"    ·    "+watch.count+q.L(" 影    /    ")+(watch.champion==0?q.L(augments[watch.omen]):q.L("金色可弹   红色闪避")));
    }
    public void Flare(int w,Vector3 at)
    {
        if(q.roaming || !q.playing || q.training || q.dead||q.fight)return;
        attacksByArt++;
        int aid=(w==6?12:0)+(charm==6?8:0);
        if(aid>0)q.blade.hp=Mathf.Min(q.maxHp,q.blade.hp+aid);
        q.blade.focus=Mathf.Min(100,q.blade.focus+9+watch.Rank(Mine(),5)*7);
        flashTo=Time.time+1.12f;
        watch.view.Finish(w,at);
    }
    public void Defence(bool parry)
    {
        if(parry)blocks++;else dodges++;
        q.blade.focus=Mathf.Min(100,q.blade.focus+(parry?5:4));
    }
    public string Goal()
    {
        if(!watch.Current())return q.L("夜 航    /    等待同伴登船");
        string area=watch.Harbor()+q.L("    ·    第 ")+watch.stage+(q.lang==0||q.lang==2||q.lang==3?q.L(" 波"):"");
        if(watch.phase==4)
        {
            if(watch.Ready(Mine()))return q.L("已选祝福   ·   等同行者    ")+watch.Countdown()+q.L(" 秒");
            int seconds=watch.Countdown();
            return (watch.stage==9?q.L("三渡已过    ·    继续深航"):q.L("靠岸    ·    选择祝福"))+q.L("    /    行囊上方 · 夜航帖")+(seconds>0?"   "+seconds+q.L(" 秒"):"");
        }
        if(watch.Hundred() && watch.phase==5)
            return q.L("百面潮    ")+watch.Progress()+q.L(" 只   ·   增援将至    /    ")+watch.Countdown()+q.L(" 秒");
        if(watch.phase==2 && watch.hunt>0 && watch.hunt<=4)
        {
            if(watch.Hundred() && watch.hunt!=4)return q.L("第 ")+watch.stage+q.L(" 波   ·   ")+HuntLabel()+"   /   "+Challenge();
            return area+"    /    "+HuntLabel()+q.L("   ·   余 ")+watch.Remaining();
        }
        if(watch.Hundred() && watch.phase==2)
            return q.L("百面潮 ")+watch.Progress()+q.L(" 只    ·    ")+watch.stage+q.L(" 波  ")+(watch.squad+1)+"/"+watch.Squads()+q.L(" 队    /    ")+Challenge();
        if(watch.phase==3)return area+q.L(" 已清    /    下一波 ")+watch.Countdown()+q.L(" 秒");
        if(watch.phase==1)return area+"    /    "+watch.Countdown()+q.L(" 秒后迎战    ·    可换七职业");
        if(watch.hunt==5)return area+q.L("    ·    追星达成   /   余 ")+watch.Remaining();
        return area+"    ·    "+watch.TideName()+q.L("    余 ")+watch.Remaining()+q.L("    /    积分 ")+watch.score;
    }
    public string Hint()
    {
        if(watch.phase==4)return q.L("打开行囊，点夜航帖选祝福。随时可回驿，已得灯油保留。");
        return q.L("夜航    ·    金色可弹，红色闪避。快速连击可放")+q.L(tricks[q.blade.weapon])+q.L("，蓄力算两段。");
    }
    public string Threat(Vector3 eye)
    {
        int c=q.chapter;
        if(c==6 || !watch.Current())return "";
        if(!q.atNight && c>0 && watch.beacons[c-1].activeInHierarchy &&
            Vector3.Distance(eye,watch.gongs[c-1].position)<5.7f)
            return q.L("悬赏锣  ·  用武器击中金心应战   /   可绕开");
        if(watch.Seats()==0)return "";
        if(q.atNight && watch.sequence>0 && watch.Alive(0))
        {
            int plan=watch.plan[0];
            string tip=plan==14?q.L("弹反狮袭或站线间"):plan==15?q.L("贴身或站碧玉环"):plan==16?q.L("离开中央，站碧玉环"):
                plan==17?q.L("移到焰扇之间"):plan==18?q.L("弹反八芒或避开金线"):q.L("离开红圈");
            return watch.FormationName()+q.L("  护印 ")+watch.sealPower+"    ·    "+tip;
        }
        float nearest=14.4f;int index=-1;
        for(int j=0;j<watch.count;j++)
        {
            if(!watch.Alive(j))continue;
            float d=Vector3.Distance(watch.Center(j),eye);
            if(d>15)continue;
            int action=watch.plan[j];
            if(action>=5)d*=.52f;
            if(action==12)d*=.5f;
            if(d<nearest){nearest=d;index=j;}
        }
        if(index<0)return "";
        int kind=watch.kind[index],m=watch.plan[index];
        string cue=m==12?q.L("正在治愈同伴 · 蓄力打断"):m==3?q.L("破势   ·   趁机追击"):m==10?q.L("震环   ·   贴身或离开"):m==13?q.L("吐焰   ·   横移"):m==7||m==8?q.L("离开红圈"):m==9?q.L("交叉斩   ·   弹反或走空隙"):m>=5?q.L("金光相合时弹反"):kind==3?q.L("重击破甲"):kind==2?q.L("优先击破"):q.L("连击蓄势");
        return watch.Name(index)+"  "+watch.life[index]+"/"+watch.limit[index]+"    ·    "+cue;
    }

    public void Page()
    {
        page=q.atNight && watch.phase==4?4:0;
        selected=0;warning=-1;
        if(page==4)restPage=watch.spawn;
    }
    private void Pick(int n)
    {
        if(n<1||n>6)return;
        if(q.playing || q.journey && q.chapter==0){q.Toast(q.L("请回到余灯驿再镶印"));return;}
        if((unlocked&(1<<n))==0)
        {
            if(oil<prices[n]){q.Toast(q.L("灯油还差 ")+(prices[n]-oil)+q.L("    ·    迎战路敌或参加夜航"));return;}
            if(warning!=n||Time.time>warnUntil)
            {
                warning=n;warnUntil=Time.time+5;
                q.Toast(q.L("再点一次确认   ·   ")+q.L(gems[n])+q.L("   花费 ")+prices[n]+q.L(" 灯油"));return;
            }
            oil-=prices[n];unlocked|=1<<n;
            PlayerData.SetInt("oar.oil",oil);PlayerData.SetInt("oar.seals",unlocked);
        }
        charm=charm==n?0:n;warning=-1;
        PlayerData.SetInt("oar.ink",charm);
        q.Chime(1);q.Toast(q.L(gems[charm])+"    ·    "+q.L(lines[charm]));
    }
    public bool Press(int n)
    {
        if(n==64){q.PutAway();q.blade.Pick(88);return false;}
        if(n==66)
        {
            if(page==9)Page();
            else {page=9;selected=wish>0?wish-1:spirit>0?spirit-1:q.blade.weapon;warning=-1;}
            return true;
        }
        if(n==65)
        {
            if(q.atNight){q.Disembark();return false;}
            if(q.journey && q.chapter!=0 || q.playing){q.Toast(q.L("请先从关卡返回驿站"));return false;}
            q.Embark(page==10);return false;
        }
        if(n>=60 && n<=63)
        {
            page=n-60;warning=-1;
            selected=page==1?q.blade.weapon:page==3?Mathf.Max(1,charm):0;
            return true;
        }
        if(n<50 || n>57)return true;
        int index=n-50;
        if(page==9){if(n==57)Retinue(selected);else selected=index;return true;}
        if(n==57){if(page==0 && (!q.atNight || watch.phase!=4)){page=7;selected=0;}else Page();return true;}
        if(page==0)
        {
            if(index==0){page=5;selected=0;}
            else if(index==1){page=1;selected=q.blade.weapon;}
            else if(index==2){page=2;selected=0;}
            else if(index==3){page=3;selected=Mathf.Max(1,charm);}
            else if(index==4){page=q.atNight?4:10;selected=0;}
            else if(index==5){page=6;selected=q.difficulty;}
            else if(index==6){page=7;selected=2;}
        }
        else if(page==1||page==2||page==5)selected=index;
        else if(page==3)
        {
            if(index<6)
            {
                if(selected==index+1 && (unlocked&(1<<selected))!=0)Pick(selected);
                else selected=index+1;
            }
            else Pick(selected);
        }
        else if(page==4)
        {
            if(index==6)
            {
                if(watch.phase==4&&!watch.Ready(Mine())){page=8;selected=0;}
                else{page=7;selected=2;}
            }
            else if(watch.phase==4 && !watch.Ready(Mine()))
            {
                if(index<3)
                {
                    watch.Vote(index);
                    q.PutAway();return false;
                }
                int id=watch.Choice(watch.stage,index-3);
                q.Toast(q.L(names[id])+"    "+q.L(effects[id])+q.L("    ·    点击上方祝福选取"));
            }
            else q.Toast(q.L(names[6+index%3])+"    "+q.L(effects[6+index%3]));
        }
        else if(page==6)
        {
            if(index<5)selected=index;
            else {page=index==5?11:12;selected=index==5?0:Mathf.Max(0,trinket-1);}
        }
        else if(page==12)
        {
            if(index<5)selected=index;
            else if(index==5)Wear();
            else {page=6;selected=q.difficulty;}
        }
        else if(page==11)
        {
            if(index==6){page=6;selected=q.difficulty;}
            else selected=index;
        }
        else if(page==7 || page==10)selected=index;
        else if(page==8)q.Toast(q.L(names[index])+"    "+q.L(effects[index]));
        return true;
    }
    private void Button(int i,string text,int id)
    {
        var slot=q.settings[i];
        slot.text=text;
        ((TMP_Text)slot).fontSize=text.Length>=8?22:text.Length>=7?24:text.Length>=6?26:29;
        symbols[i]=id;
    }
    public void DrawMenu()
    {
        int w=q.blade.weapon;
        q.menuTitle.text=q.L("夜 航 帖    /    返回行囊");
        q.navigation[10].text=q.L("总览");
        q.navigation[11].text=q.L("武艺");
        q.navigation[12].text=q.L("异兽");
        q.navigation[13].text=q.L("镶印");
        q.navigation[14].text=q.L("切换兵器");
        q.navigation[15].text=q.atNight?q.L("结束并回驿"):q.playing?q.L("回驿后启航"):q.journey&&q.chapter==0?(q.procession?q.L("加入百面潮"):q.L("加入夜航")):page==10?q.L("出发百面潮"):q.L("开启夜航");
        q.navigation[16].text=page==9?q.L("返回总览"):q.L("灯灵委托");
        string text=q.L("灯油 ")+oil+"    ·    "+q.L(gems[charm])+q.L("印    ·    最高 ")+best+q.L(" 波    ·    悬赏 ")+Stars(routes)+" / 6";
        for(int j=0;j<7;j++)Button(j,"",-1);
        Button(7,q.atNight&&watch.phase==4?q.L("选取祝福"):page==0?q.L("如何启航"):q.L("夜航总览"),13);Button(8,q.L("合上"),24);
        if(page==10)TidePage();
        if(page==11)History();
        if(page==12)StarLocker();
        if(page==9)Contracts();
        if(page==0)
        {
            q.ledger.text=text+"\n"+(q.atNight?q.L("击败每三波魁首后选择祝福，九波后可继续深航"):q.L("七种武器随意试用   ·   每三波择一祝福，随时回驿"));
            Button(0,q.L("巡夜悬赏"),46);Button(1,q.L("武器熟练"),w);Button(2,q.L("异兽图录"),32);
            Button(3,q.L("灯油镶印"),39);Button(4,q.atNight?q.L("本轮祝福"):q.L("百面潮"),q.atNight?48:38);Button(5,q.L("难度纪录"),64+q.difficulty);
            Button(6,q.L("连击说明"),51);
        }
        if(page==1)
        {
            int r=Rank(selected),n=mastery[selected];
            string next=r==4?q.L("大成"):n+" / "+(r==3?32:r==2?15:r==1?5:1);
            q.ledger.text=q.L(jobs[selected])+"    "+q.L(tricks[selected])+q.L("    ·    熟练 ")+r+q.L(" 阶    ")+next+"\n"+q.L(craft[selected])+q.L("\n参战结算提升熟练，每阶对夜行异兽伤害 +1");
            for(int i=0;i<7;i++)Button(i,q.L(jobs[i])+" "+Rank(i)+q.L(" 阶"),84+i);
        }
        if(page==2)
        {
            q.ledger.text=q.L("图录    ")+Stars(seen)+" / 7     ·     "+q.L(watch.names[selected])+((seen&(1<<selected))!=0?q.L("   已遇见"):q.L("   未讨伐"))+"\n"+q.L(notes[selected]);
            for(int i=0;i<7;i++)Button(i,q.L(watch.names[i])+((seen&(1<<i))!=0?" ◆":""),32+i);
        }
        if(page==3)
        {
            int price=prices[selected];bool have=(unlocked&(1<<selected))!=0;
            q.ledger.text=q.L("灯油 ")+oil+"    ·    "+q.L(gems[selected])+q.L("印    ")+q.L(lines[selected])+q.L("\n仅对巡路与夜航异兽生效，回驿可换印");
            for(int i=1;i<=6;i++)
            {
                string own=(charm==i?q.L(" 已戴"):(unlocked&(1<<i))!=0?q.L(" 已藏"):" "+prices[i]);
                Button(i-1,q.L(gems[i])+own,39+i);
            }
            Button(6,have?(charm==selected?q.L("取下"):q.L("佩戴")):warning==selected&&Time.time<warnUntil?q.L("确认 ")+price:q.L("购入 ")+price,39);
        }
        if(page==4)
        {
            int slot=Mine();
            bool choose=watch.phase==4&&!watch.Ready(slot);
            if(choose)
            {
                q.ledger.text=q.L("靠岸   ·   第一行选一项，队员各自选择\n祝福可叠至五层    ·    全员选好即出发");
                for(int i=0;i<3;i++)
                {
                    int id=watch.Choice(watch.stage,i);
                    Button(i,q.L(names[id])+" "+watch.Rank(slot,id)+q.L(" 阶"),48+id);
                    Button(i+3,q.L(effects[id]),-1);
                }
                Button(6,q.L("已获祝福"),43);
            }
            else
            {
                string a="",b="",c="";
                for(int i=0;i<9;i++)
                {
                    string row=q.L(names[i])+" "+watch.Rank(slot,i)+"    ";
                    if(i<3)a+=row;else if(i<6)b+=row;else c+=row;
                }
                q.ledger.text=q.L("本轮祝福   ·   仅在本轮生效\n")+a+"\n"+b;
                for(int i=0;i<3;i++){Button(i,q.L(names[i+6])+" "+watch.Rank(slot,i+6),54+i);Button(i+3,q.L(effects[i+6]),-1);}
                Button(6,q.L("连击说明"),51);
            }
        }
        if(page==5)
        {
            bool tower=selected==5;
            int start=selected*5;
            q.ledger.text=tower?q.L("雷冠高塔    ·    维持原有阵容\n夜航第九波可点亮余灯驿的第六盏悬灯"):
                q.L(watch.encounters[start+4])+"    ·    "+((routes&(1<<selected))!=0?q.L("已完成"):q.L("未讨伐"))+q.L("\n主线中去圣所旁用武器敲锣，挑战可选强敌\n")+q.L(watch.encounters[start])+"    "+q.L(watch.encounters[start+1])+"    "+q.L(watch.encounters[start+2])+"    "+q.L(watch.encounters[start+3]);
            for(int i=0;i<7;i++)Button(i,q.v.Title(i+1),69+i);
        }
        if(page==6)
        {
            q.ledger.text=q.L("最高波次    ·    ")+q.L(tiers[selected])+"   "+medals[selected]+q.L(" 波    /    当前难度  ")+q.L(tiers[q.difficulty])+q.L("\n单波灯油 +")+(3+Mathf.Max(0,selected-1))+q.L("    魁首 +")+(8+Mathf.Max(0,selected-1))+q.L("    ·    回驿在行囊可调难度");
            for(int j=0;j<5;j++)Button(j,q.L(tiers[j])+" "+medals[j]+q.L(" 波"),64+j);
            Button(5,q.L("个人战绩"),93);Button(6,q.L("追星令 ")+stars,43);
        }
        if(page==8)
        {
            int s=Mine();
            q.ledger.text=q.L("本轮已获祝福    /    已叠加的层数\n")+q.L(names[7])+"  "+watch.Rank(s,7)+"      "+q.L(names[8])+"  "+watch.Rank(s,8);
            for(int j=0;j<7;j++)Button(j,q.L(names[j])+"  "+watch.Rank(s,j),48+j);
        }
        if(page==7)
        {
            q.ledger.text=q.L(tips[selected]);
            for(int i=0;i<7;i++)Button(i,q.L(questions[i]),guideArt[i]);
        }
    }
    private string[] questions={"如何启航","通关奖励","连击说明","破势反击","失利重试","临时祝福","离船回驿"};
    private int[] guideArt={13,47,51,10,8,43,23};
    private string[] tips={
        "从余灯驿启航    ·    1 至 4 人\n点击下方开启夜航。每三波一渡，九波后可继续。\n在夜航里可用轮盘试遍七种武器。",
        "每波获取灯油，回驿可购买和佩戴刻印。\n首次击败三渡魁首或完成各岸悬赏，可领额外经验。\n驿站灯桅会为六次悬赏和第九波各亮一盏。",
        "命中异兽即可积累连击    ·    五段触发职业绝技\n普攻积一段，蓄力积两段，弹反积三段。\n用下方武艺页查看七种绝技。",
        "蓝条将尽时落招，金色招可弹反，红色招闪避。\n金条是架势或护印。用蓄力或弹反抢先破印。\n打断后的两秒内追击魁首，有额外伤害。",
        "夜航中全员倒下会从本渡第一波重试。\n同一次夜航只结算首过的波次，已得灯油保留。",
        "每三波靠岸，自选一项祝福，只在本轮有效。\n首人选好后开始倒计时，全队选好可提前出发。",
        "打开行囊，点上方夜航帖，再选回驿。\n已领取的灯油、熟练度和最高波次都会保留。"};
    public void Art(RawImage icon,int id)
    {
        if(id<0){if(icon.enabled)icon.enabled=false;return;}
        if(!icon.enabled)icon.enabled=true;
        icon.uvRect=new Rect((id%8)*.125f+.001f,1f-(1+id/8)/12f+.00066f,.123f,.082f);
    }
    public void Icons(int menu,int w,int crest)
    {
        sample.gameObject.SetActive(menu==71 && page==12);
        for(int i=0;i<labels.Length;i++)
        {
            int id=-1;
            if(menu==71)
            {
                if(i<9)id=symbols[i];
                else id=i==9?13:i==10?q.blade.weapon:i==11?32:i==12?39:i==13?29:i==14?(q.atNight?23:page==10?38:13):page==9?13:91;
            }
            else if(menu==13 || menu==14)id=i==0?64+q.difficulty:16+i;
            else if(menu==67)id=i<3?w:i==7?w:i==10 && crest>=0?64+crest:i==13?15:i==14?59:i==15?24:-1;
            else if(menu==68)id=i<5?64+i:i==5?59:i==6?15:i==7?61:i==8?24:16+i;
            else if(menu==69)id=i<6?76+i:i==6?57:i==7?58:i==8?59:i==12?82:i==13?47:i==14?62:i==15?24:-1;
            if(i>=16)id=menu>=72 && menu<=74?-1:i==16?14:15;
            if(cache[i]!=id)
            {
                Art(labels[i],id);cache[i]=id;
                if(i>=16)continue;
                var slot=q.navigation[i<9?i:i+1];
                float x=i<9?(i%3-1)*256:i<13?(i-10.5f)*197:(i-14)*278;
                var pos=((Graphic)slot).rectTransform.anchoredPosition;
                pos.x=x+(id<0?0:i<9?25:i<13?22:26);
                var tile=((Graphic)slot).rectTransform;
                tile.anchoredPosition=pos;
                var size=tile.sizeDelta;
                size.x=i<9?(id<0?208f:148f):i<13?(id<0?171f:124f):(id<0?230f:164f);
                tile.sizeDelta=size;
            }
        }
    }
    public void Hud(bool vr,bool hidden)
    {
        float age=Time.time-showScore;
        bool award=q.atNight&&!hidden&&!q.dead && age>=0 && age<1.95f;
        if(result.gameObject.activeSelf!=award)result.gameObject.SetActive(award);
        if(award)result.localScale=Vector3.one*(q.lightFX?1f:.94f+.06f*Mathf.Min(1f,age*6f)+.09f*Mathf.Sin(Mathf.Min(1f,age*3)*Mathf.PI));
        bool show=!hidden && !q.roaming && q.playing && !q.training && !q.fight && !q.dead && watch.Seats()>0;
        if(comboHud.activeSelf!=show)comboHud.SetActive(show);
        if(show)
        {
            int s=Mine(),n=watch.Chain(s),w=q.blade.weapon;
            bool burst=Time.time<flashTo;
            int max=watch.Rank(s,8)>0?4:5;
            streak.text=burst?q.L(tricks[w]):q.L("连击  ")+n+" / "+max;
            Art(portrait,burst?84+w:w);
            for(int i=0;i<5;i++)
            {
                pearls[i].enabled=i<max;
                pearls[i].color=burst||i<n?new Color(1,.84f,.36f):new Color(.25f,.48f,.53f);
            }
        }
        if(!q.playing || vr)return;
        var b=q.blade;
        values[0].text=Mathf.CeilToInt(b.hp)+" / "+q.maxHp;
        values[1].text=""+(int)b.focus;
        values[2].text=""+(int)b.shield;
        values[3].text=""+b.steps;
        values[4].text=""+b.bottles;
        values[5].text=b.lanceReady&&q.chapter!=6&&q.Count()==1?q.L("雷护"):"";
        Art(stones[5],q.blade.weapon);
    }
}
