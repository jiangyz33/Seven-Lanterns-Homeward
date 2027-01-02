using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Called on freshly built proxy objects. All dynamic tests invoke the same
// move, armour and contact predicates as gameplay, without a simulated network.
public static class FoeProof
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static void Require(bool value, string label)
    {
        if (!value) throw new InvalidOperationException("林庭敌人验收失败 · " + label);
    }

    static object Call(GroveFoe foe, string name, params object[] args)
    {
        MethodInfo method = typeof(GroveFoe).GetMethod(name, Private);
        if (method == null) throw new MissingMethodException(name);
        return method.Invoke(foe,args);
    }

    static void Put(GroveFoe foe, string field, object value)
    {
        FieldInfo property = typeof(GroveFoe).GetField(field, Private);
        if (property == null) throw new MissingFieldException(field);
        property.SetValue(foe, value);
    }

    static void SetMove(GroveFoe foe, int attack, float length)
    {
        Put(foe,"move",attack); Put(foe,"from",foe.home);
        Put(foe,"axis",Vector3.forward);
        Put(foe,"to",foe.home + Vector3.forward*length);
    }

    static bool Hit(GroveFoe foe,float x,float z,float height=0)
    {
        return (bool)Call(foe,"InDanger",foe.home+new Vector3(x,height,z));
    }

    static int Power(GroveFoe foe, int raw, bool skill, bool back=false)
    {
        return (int)Call(foe,"ImpactDamage",raw,skill,foe.transform.forward*(back?-1:1));
    }

    static int Pick(GroveFoe foe,int sequence,float distance=2)
    {
        Put(foe,"beat",sequence);
        return (int)Call(foe,"Choose",distance);
    }

    public static void Check(Quest q)
    {
        var all=q.foes;
        Require(all!=null && all.Length==8,"8 个常驻战斗控制物件");
        int triangles=0;
        var old=new Dictionary<GroveFoe,Dictionary<FieldInfo,object>>();
        foreach(var f in all)
        {
            Require(f && f.q==q && all[f.id]==f && f.gameObject.activeInHierarchy,"索引或运行引用");
            Require(f.rig && f.head && f.heart && f.trunk && f.head.IsChildOf(f.trunk),"骨架 "+f.id);
            Require(f.voice && f.sounds.Length==4 && Array.TrueForAll(f.sounds,c=>c && c.samples>0),"声部 "+f.id);
            int shapes=f.id==2 || f.id==4 ? 5 : f.id==3 || f.id==5 ? 4 : 3;
            Require(f.timers.Length==shapes && f.warnings.Length==shapes,"预警数量 "+f.id);
            for(int i=0;i<shapes;i++)
            {
                var w=f.warnings[i];
                Require(w && !w.gameObject.activeSelf && f.timers[i].parent==w,"预警初态 "+f.id);
                var b=w.GetComponent<MeshFilter>().sharedMesh.bounds;
                if(i==0) Require(b.min.z>-.1f && b.max.z>.96f,"扇形 "+f.id);
                if(i==1) Require(b.size.x>=2f && b.size.z>=.99f,"冲锋 "+f.id);
                if(i==2) Require(b.size.x>1.9f && b.size.z>1.9f,"震地 "+f.id);
            }
            foreach(var filter in f.GetComponentsInChildren<MeshFilter>(true))
            {
                var m=filter.sharedMesh;
                Require(m && m.vertexCount>0 && m.bounds.size.sqrMagnitude>0,"网格 "+filter.name);
                var renderer=filter.GetComponent<MeshRenderer>();
                Require(renderer && renderer.sharedMaterials.Length==m.subMeshCount
                    && Array.TrueForAll(renderer.sharedMaterials,s=>s), "材质 "+filter.name);
                for(int s=0;s<m.subMeshCount;s++) triangles+=(int)m.GetIndexCount(s)/3;
            }
            var snapshot=new Dictionary<FieldInfo,object>();
            foreach(string name in new[]{"move","from","axis","to","beat","ready","life","maximum","follow"})
            {
                var key=typeof(GroveFoe).GetField(name,Private);
                snapshot.Add(key,key.GetValue(f));
            }
            old.Add(f,snapshot);
        }

        var dummy=all[0]; var guard=all[3]; var spore=all[4]; var stag=all[6];
        int mode=q.trainMode; bool cover=q.cover,trap=q.trap;
        try
        {
            q.trainMode=0;
            Require(Pick(dummy,1)==2 && Pick(dummy,2)==2,"木桩听铃");
            q.trainMode=1;
            Require(Pick(dummy,0)==3 && Pick(dummy,1)==4,"木桩踩点");
            q.trainMode=2;
            Require(Pick(dummy,0)==2 && Pick(dummy,1)==4 && Pick(dummy,2)==3,"木桩对练");
            Put(stag,"ready",true); Put(stag,"maximum",1000); Put(stag,"life",501); Put(stag,"follow",false);
            Require(!stag.Enraged() && Pick(stag,0)==2 && Pick(stag,1)==3 && Pick(stag,2)==4,"鹿王首轮招序");
            Require(Pick(stag,0,8)==4,"远处冲锋");
            Put(stag,"life",500); Put(stag,"follow",true);
            Require(stag.Enraged() && Pick(stag,0)==4,"半血追撞");
            SetMove(stag,2,0);
            Require(Hit(stag,0,5) && !Hit(stag,0,5.5f) && !Hit(stag,0,-2) &&
                    Hit(stag,2,1) && !Hit(stag,3.2f,1),"140 度扇面距离与方向");
            SetMove(stag,3,4);
            Require(Hit(stag,0,4) && !Hit(stag,0,0) && !Hit(stag,0,4,4),"震地锁定与楼层隔离");
            SetMove(stag,4,7);
            Require(Hit(stag,1.4f,3) && !Hit(stag,1.6f,3) && !Hit(stag,0,9),"冲锋宽度与终点");
            Require(Power(stag,16,false)==12 && Power(stag,40,true)==40,"鹿王护甲");
            Put(stag,"move",6);
            Require(stag.Broken() && Power(stag,16,false)==24,"破绽增伤");
            Put(stag,"life",0);
            Require(stag.Slain() && !stag.Enraged() && !stag.Broken(),"结束召唤");
            SetMove(spore,5,4); q.cover=false;
            Require(Hit(spore,0,4) && !Hit(spore,0,4,4),"桥下孢弹");
            q.cover=true;
            Require(!Hit(spore,0,4),"枝条挡弹");
            Put(guard,"ready",true); Put(guard,"life",300); Put(guard,"move",2);
            Require(Power(guard,30,false)==10 && Power(guard,30,false,true)==30,"树壳侧后背");
            q.trap=true;
            Require(Power(guard,9999,true)<300,"未卡住不能拔根");
            Put(guard,"move",7);
            Require(guard.Broken() && Power(guard,9999,true)==300,"陷阱拔根");
            Debug.Log("[FoeProof] PASS · 8 actors, 24 telegraphs · "+triangles+" triangles including sleeping FX");
        }
        finally
        {
            q.trainMode=mode; q.cover=cover; q.trap=trap;
            foreach(var entry in old)
                foreach(var state in entry.Value) state.Key.SetValue(entry.Key,state.Value);
        }
    }
}

