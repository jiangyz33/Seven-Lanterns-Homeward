using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// EditMode regression for the unarmed timer which used to hold both guardians
// open for an entire negative-clock instance. No network or clock overrides.
public static class ClockProof
{
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic;
    static void Require(bool pass,string label)
    {
        if(!pass)throw new InvalidOperationException("时钟验收失败 · "+label);
    }
    sealed class Save : IDisposable
    {
        readonly object target;
        readonly Dictionary<FieldInfo,object> snapshot=new Dictionary<FieldInfo,object>();
        internal Save(object instance)
        {
            target=instance;
            foreach(var field in target.GetType().GetFields(Fields))
                if(!field.IsInitOnly && (field.FieldType.IsValueType||field.Name=="ids"||field.Name=="rounds"))
                    snapshot.Add(field,field.GetValue(target));
        }
        internal void Set(string key,object value)=>target.GetType().GetField(key,Fields).SetValue(target,value);
        internal T Get<T>(string key)=>(T)target.GetType().GetField(key,Fields).GetValue(target);
        internal object Call(string key,params object[] args)=>target.GetType().GetMethod(key,Fields).Invoke(target,args);
        public void Dispose()
        {
            foreach(var pair in snapshot)pair.Key.SetValue(target,pair.Value);
        }
    }
    static double Advance(double now,double seconds)
    {
        double at=now+seconds;
        return at>=2147483.648?at-4294967.296:at;
    }
    public static void Check(Quest q)
    {
        Require(q && q.v && q.v.foes.Length==4 && q.v.foes[3] && q.v.foes[3].id==3,"首领绑定");
        Crown boss=q.v.foes[3];
        using(var party=new Save(q))
        using(var sea=new Save(q.v))
        using(var actor=new Save(boss))
        {
            q.journey=true;q.fight=true;q.state=0;q.down=0;q.phase=0;q.ids=new[]{21,22,0,0};
            q.difficulty=1;q.assist=false;
            foreach(double start in new[]{-18000.25,-6.5,-.55,0.0,1234.0,2147483.35})
            {
                Require(!DawnClock.Active(start,0),"空计时器 "+start);
                foreach(double seconds in new[]{4.5,5.2,6.5,8.0,11.0,13.0,20.0})
                {
                    double end=DawnClock.After(start,seconds);
                    Require(DawnClock.Active(Advance(start,seconds-.01),end) &&
                           !DawnClock.Active(Advance(start,seconds+.01),end),"倒计时跨界 "+seconds);
                    Require(Math.Abs(DawnClock.Delta(end,start)-seconds)<.00001 &&
                            Math.Abs(DawnClock.Delta(Advance(start,seconds+.1),end)-.1)<.00001,"时差 "+seconds);
                }
                for(int c=2;c<=3;c++)
                {
                    q.chapter=c;q.signal=0;q.until=0;
                    actor.Set("started",true);actor.Set("region",c);actor.Set("cycle",q.Round(11));
                    actor.Set("tier",1);actor.Set("aid",false);actor.Set("beat",0);actor.Set("move",10);
                    actor.Set("granted",false);actor.Set("clock",start);actor.Set("slowUntil",0.0);
                    int life=(int)actor.Call("HealthFor",boss.hpTable[c-2],q.Count());
                    actor.Set("hp",life);actor.Set("cap",life);actor.Set("posture",boss.stanceTable[c-2]);
                    actor.Set("origin",boss.transform.position);
                    Require(boss.Available() && q.Eligible(21,11) && q.Eligible(22,11),"双人激活 "+c);
                    Require(!q.v.BoostAt(3,start) && !(bool)actor.Call("CheckWard"),"开局误触发灯核暴露 "+c);
                    Vector3 feet=boss.transform.position+Vector3.back*5;
                    actor.Call("PlanAttack",feet);
                    Require(actor.Get<int>("move")== (c==2?8:3) && actor.Get<int>("beat")==1,"风刃 / 环浪 "+c);
                    double wind=c==2?1.24:1.85;
                    double strike=actor.Get<double>("deadline");
                    Require(Math.Abs(DawnClock.Delta(Advance(start,wind),strike))<.00001 &&
                            (bool)actor.Call("InZone",feet) && !(bool)actor.Call("InZone",feet+Vector3.up*4),
                            "预警、未减速与命中范围 "+c);
                    sea.Call("LightNode",0,start);
                    Require(q.signal==1 && q.until==0,"第一座机关 "+c);
                    sea.Call("LightNode",1,start);
                    Require(q.signal==7 && q.v.BoostAt(3,Advance(start,6.49)) &&
                           !q.v.BoostAt(3,Advance(start,6.51)),"机关暴露窗口 "+c);
                    actor.Set("clock",Advance(start,6.51));
                    Require(!(bool)actor.Call("CheckWard"),"暴露结束可继续攻击 "+c);
                }
            }
            q.chapter=7;q.phase=3;q.until=DawnClock.After(-30,8);
            Require(q.v.Ward(3) && !q.v.BoostAt(3,-29),"灯阵倒计时不能算作暴露");
            for(int c=2;c<=3;c++)CheckPatrol(q,party,c);
        }
        Debug.Log("DAWN CLOCK PASS · 2-player II/III opening attacks, contact, 6.5s exposure, signed time, zero, wrap, VII ward");
        Debug.Log("DAWN PATROL PASS · II/III west gallery and forge, floor, one wave per milestone, optional, no XP, clear before boss");
    }

    static void CheckPatrol(Quest q,Save party,int c)
    {
        var v=q.v;
        int xp=v.xp,cmd=c*100;
        q.chapter=c;q.fight=false;q.phase=q.state=q.signal=0;q.until=0;
        party.Set("rounds",new int[12]);
        var root=v.roots[c-2].gameObject;
        bool active=root.activeSelf;
        try
        {
            root.SetActive(true);
            Physics.SyncTransforms();
            Require(!v.Patrol(0)&&!v.Patrol(1),"入口不叠加 "+c);
            v.Act(cmd+20,0);
            v.Act(cmd+21,0);
            v.Act(cmd+21,0);
            Require(v.Patrol(1)&&!v.Patrol(0)&&q.Round(9)==1&&q.Round(8)==0,"高台只增援一次 "+c);
            CheckPost(q,c,1);
            v.Act(cmd+22,0);
            if(c==3){v.Act(cmd+23,0);v.Act(cmd+20,0);}
            v.Act(cmd+24,0);
            v.Act(cmd+24,0);
            Require(v.Patrol(0)&&v.Patrol(1)&&q.Round(9)==1&&q.Round(8)==1,"锻台只增援一次 "+c);
            CheckPost(q,c,0);
            q.fight=true;
            Require(!v.Active(1)&&!v.Active(0)&&v.Active(3),"首领战收尾 "+c);
            q.fight=false;
            v.Act(cmd+4,0);
            v.Act(cmd+5,0);
            v.Act(cmd+6,0);
            Require(!v.Active(1)&&!v.Active(0)&&v.xp==xp && q.Round(10)==0&&q.Round(11)==0,
                    "可绕过普通敌人前往圣所，无额外奖励 "+c);
        }
        finally
        {
            root.SetActive(active);
            Physics.SyncTransforms();
        }
    }
    static void CheckPost(Quest q,int chapter,int id)
    {
        var f=q.v.foes[id];
        using(var actor=new Save(f))
        {
            actor.Set("region",chapter);
            Vector3 post=(Vector3)actor.Call("Anchor",chapter);
            string name=f.titles[chapter-2];
            Require(post.z>40 && Physics.Raycast(post+Vector3.up*.35f,Vector3.down,out var hit,.5f,1,QueryTriggerInteraction.Ignore) &&
                    Mathf.Abs(hit.point.y-post.y)<.08f && !Physics.CheckCapsule(post+Vector3.up*.4f,post+Vector3.up*1.7f,.3f,1,QueryTriggerInteraction.Ignore),
                    "增援落脚点 "+name);
            Vector3 off=id==1 ? post-Vector3.up*post.y : post+Vector3.forward*4;
            Require((bool)actor.Call("PostTarget",post,post)&&!(bool)actor.Call("PostTarget",off,post),"跨层或穿门攻击 "+name);
            int attack=(int)actor.Call("Pattern",chapter,id,0,false);
            Require(f.surfaces[attack]&&f.ticks[attack]&&f.notes[chapter-2],"首击预警 "+name);
        }
    }
}
