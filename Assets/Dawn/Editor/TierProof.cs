using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Exercises the same selectors used by the two combat owners, without
// advancing Quest, publishing to the network, or changing the scene's rigs.
public static class TierProof
{
    const BindingFlags Local=BindingFlags.NonPublic|BindingFlags.Instance;
    static T Run<T>(object host,string name,params object[] args)
    {
        MethodInfo method=host.GetType().GetMethod(name,Local);
        if(method==null)throw new MissingMethodException(host.GetType().Name,name);
        return (T)method.Invoke(host,args);
    }
    static void Require(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("难度验收失败 · "+detail);
    }
    sealed class Probe:IDisposable
    {
        readonly object host;
        readonly Dictionary<FieldInfo,object> original=new Dictionary<FieldInfo,object>();
        internal Probe(object actor){host=actor;}
        internal void Set(string name,int value)
        {
            FieldInfo field=host.GetType().GetField(name,Local);
            if(field==null)throw new MissingFieldException(host.GetType().Name,name);
            if(!original.ContainsKey(field))original.Add(field,field.GetValue(host));
            field.SetValue(host,value);
        }
        public void Dispose()
        {
            foreach(var entry in original)entry.Key.SetValue(host,entry.Value);
        }
    }
    public static void Check(Quest q)
    {
        Require(q && q.v && q.v.foes.Length==4 && q.foes.Length==8,"战斗席位");
        CheckStag(q);
        for(int c=2;c<=7;c++)CheckCoast(q,c);
        Debug.Log("DAWN TIER PASS · 5 distinct boss patterns on I–V and VII, all 5 movements, original VI and non-boss turns, archer reveal, damage and telegraph limits");
    }

    static void CheckStag(Quest q)
    {
        GroveFoe king=q.foes[6];
        string[] expected={"254254","234234","542325","445325","435443"};
        int[] life={900,1000,1040,1080,1120};
        using(var state=new Probe(king))
        {
            for(int t=0;t<5;t++)
            {
                foreach(var f in q.foes)
                    Require(Run<int>(f,"StagTier",t)==(f.id==6?t:1),"林庭非首领 "+f.id);
                state.Set("tier",t);
                Require(Run<int>(king,"StagLife",1000)==life[t] &&
                        Run<int>(king,"StagPower",25)==25+Math.Max(0,t-1),"鹿王生命或伤害 "+t);
                bool tail=false;
                string order="";
                for(int i=0;i<6;i++)
                {
                    int next=Run<int>(king,"StagTurn",i,2f,tail);
                    order+=next.ToString();
                    tail=Run<bool>(king,"StagChain",next,tail,false);
                }
                Require(order==expected[t],"鹿王开局 "+t+" · "+order);
                Require(Run<bool>(king,"StagChain",4,false,true)==(t>0),"半血连击 "+t);
                Require(!Run<bool>(king,"StagChain",4,true,true),"连击必须有终点 "+t);
                if(t==1)Require(Run<int>(king,"StagTurn",0,8f,false)==4,"原版远程冲锋");
                if(t==4)Require(Run<int>(king,"StagTurn",1,2f,true)==3 &&
                                Run<int>(king,"StagTurn",4,2f,true)==4,"归烬两种追击");
            }
        }
    }

    static void CheckCoast(Quest q,int c)
    {
        var boss=q.v.foes[3];
        foreach(var foe in q.v.foes)
        {
            using(var state=new Probe(foe))
            {
                state.Set("region",c);
                for(int weapon=0;weapon<7;weapon++)
                {
                    bool self=weapon==4 && foe.id==3 && c!=6;
                    foreach(int power in new[]{16,20,36,83})
                        Require(Run<int>(foe,"RevealedPower",power,weapon)==(self?power*21/20:power+power/4),
                                "显形 "+c+" / "+foe.id+" / "+weapon);
                }
                for(int t=0;t<5;t++)
                {
                    int rank=Run<int>(foe,"CombatTier",c,foe.id,t);
                    Require(rank==(foe.id==3 && c!=6?t:1),"难度映射 "+c+" / "+foe.id);
                    if(foe.id==3)continue;
                    state.Set("tier",rank);
                    Require(Run<int>(foe,"BossLife",1000)==1000 && Run<int>(foe,"BlowDamage",25)==25,"普通敌人与精英的数值");
                    for(int turn=0;turn<6;turn++)
                        Require(Run<int>(foe,"EncounterPattern",c,foe.id,turn,false)==
                                Run<int>(foe,"Pattern",c,foe.id,turn,false),"普通敌人与精英的招式");
                }
            }
        }
        using(var state=new Probe(boss))
        {
            state.Set("region",c);
            for(int act=0;act<(c==7?5:1);act++)
            {
                state.Set("act",act);
                var rotations=new HashSet<string>();
                for(int t=0;t<5;t++)
                {
                    int rank=Run<int>(boss,"CombatTier",c,3,t);
                    state.Set("tier",rank);
                    int raw=Run<int>(boss,"HealthFor",boss.hpTable[c-2],1);
                    int scaled=Run<int>(boss,"BossLife",raw);
                    int expectedPercent=rank==0?90:100+4*(rank-1);
                    Require(scaled==(raw*expectedPercent+50)/100,"生命 "+c+" / "+t);
                    Require(Run<int>(boss,"BlowDamage",25)==25+Math.Max(0,rank-1),"伤害 "+c+" / "+t);
                    string order="";
                    for(int turn=0;turn<12;turn++)
                    {
                        bool second=turn>=6;
                        int attack=Run<int>(boss,"EncounterPattern",c,3,turn,second);
                        int original=Run<int>(boss,"Pattern",c,3,turn,second);
                        Require((attack>=0&&attack<=9)||(c==7&&attack>=15&&attack<=19),"预警索引 "+attack);
                        if(t==1 || c==6)Require(attack==original,"标准招序 "+c+" / "+turn);
                        if(c==7 && turn%6==0)
                            Require(attack==new[]{18,15,16,17,19}[act],"终章阶段首招 "+act);
                        state.Set("beat",turn+1);state.Set("move",attack);
                        float baseWind=c==7?Run<float>(boss,"KeeperWind",attack):1.24f;
                        float wind=Run<float>(boss,"TierWind",baseWind,attack);
                        float recovery=Run<float>(boss,"Recovery");
                        Require(wind>=.9f && (attack==9 || recovery>=.4f),"攻击预警或间隔 "+attack);
                        if(c==6)
                        {
                            int[] sequence={6,1,6,second?5:0};
                            Require(attack==sequence[turn%4] && scaled==1904 &&
                                    Mathf.Approximately(wind,baseWind) && Mathf.Approximately(recovery,.98f),
                                    "断翼雷使保留原版 "+t+" / "+turn);
                        }
                        if(attack==19 || rank<=1) Require(Mathf.Approximately(wind,baseWind),"基础起手时间");
                        order+=attack+",";
                    }
                    rotations.Add(order);
                }
                Require(rotations.Count==(c==6?1:5),"招序重复 "+c+" / "+act);
            }
        }
    }
}
