using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Run from the scene builder. The actual runtime solver is invoked on the
// existing proxy without executing any network, particle or player API calls.
public static class BladeProof
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
    public static void Check(Quest q)
    {
        var b=q.blade;
        int count=0;
        void Expect(bool ok,string check)
        {
            if(!ok)throw new InvalidOperationException("Blade check failed: "+check);
            count++;
        }
        Expect(b && b.q==q,"linked controller");
        Expect(b.hand && b.buckler && b.cue && b.focusBar && b.sprout && b.shortSword,"arms");
        Expect(b.buds.Length==3 && b.gauges.Length==5,"charge and defensive indicators");
        Expect(b.sfx && b.tones.Length==35,"audio bank");
        foreach(var clip in b.tones) Expect(clip && clip.samples>1200,"PCM sample");
        Expect(b.arcs.Length==44 && b.bits.Length==44,"four FX channels");
        foreach(var pieces in new[]{b.arcs,b.bits})
            foreach(var t in pieces)
            {
                var mesh=t.GetComponent<MeshFilter>().sharedMesh;
                Expect(mesh && mesh.vertexCount>=12 && t.GetComponent<MeshRenderer>().sharedMaterial,"baked "+t.name);
            }

        Expect(b.dial && !b.dial.gameObject.activeSelf && b.dialCursor,"wheel closed on startup");
        Expect(b.kit.Length==7 && b.starterBow && b.starterStaff,"two starter armaments");
        Expect(b.shots.Length==24 && b.bursts.Length==24 && b.wardRing,"trajectory pool and lantern ward");
        Expect(b.bowLine.Length==2 && b.aimPoint && b.attune,"bowstring and sight");
        for(int j=0;j<8;j++)
        {
            Expect(b.dialNames[j] && b.dialHints[j] && b.dialRims[j] && b.dialRims[j].sprite && b.dialTiles[j],"wheel slot "+j);
            if(j<7)Expect(b.kit[j] && b.kit[j].GetComponent<MeshFilter>().sharedMesh.vertexCount>80,"weapon "+j);
        }
        for(int i=0;i<24;i++)
        {
            Expect(b.shots[i].GetComponent<MeshFilter>().sharedMesh.vertexCount>8 &&
                   b.bursts[i].GetComponent<MeshFilter>().sharedMesh.vertexCount>8,"projectile "+i);
        }

        var saved=new Dictionary<FieldInfo,object>();
        foreach(var f in typeof(Blade).GetFields(Flags))if(!f.IsInitOnly)saved.Add(f,f.GetValue(b));
        bool inside=q.inForest,playing=q.playing,dead=q.dead,assist=q.assist,training=q.training;
        int trait=q.trait,max=q.maxHp;
        object Call(string name,params object[] args) => typeof(Blade).GetMethod(name,Flags).Invoke(b,args);
        bool Step(float t) => (bool)Call("SpendStep",t);
        int Choice(float t) => (int)Call("NextMove",t,false);
        int Hit(float at,float yaw=0,bool quake=false,bool heavy=false,float delay=0)
        {
            Vector3 incoming=Quaternion.AngleAxis(yaw,Vector3.up)*Vector3.forward;
            return (int)Call("Resolve",at+delay,at,incoming,Vector3.forward,20,quake,heavy);
        }
        try
        {
            q.maxHp=100;q.inForest=true;q.playing=true;q.assist=false;q.dead=false;q.training=false;q.trait=0;
            Expect((int)Call("Sector",0f,0f)==-1,"neutral release closes without changing weapons");
            for(int j=0;j<8;j++)
            {
                Vector3 c=b.dialTiles[j].localPosition;
                Expect((int)Call("Sector",c.x,c.y)==j,"wheel direction "+j);
            }
            for(int j=0;j<7;j++)
            {
                int basic=(int)Call("Damage",j,0,true);
                Expect(basic>0 && (int)Call("Damage",j,3,true)>basic,"parry benefit "+j);
                if(j!=6)Expect((int)Call("Damage",j,5,true)>basic,"charged hit "+j);
            }
            foreach(int j in new[]{0,2,4})
            {
                Expect((bool)Call("CanDraw",j),"starter can equip "+j);
                Expect((int)Call("Damage",j,0,false)<(int)Call("Damage",j,0,true),"mastery upgrade "+j);
            }
            b.Restore(1f);
            float start=Time.time+10f;
            typeof(Blade).GetField("nextAttack",Flags).SetValue(b,start);
            Expect(!(bool)Call("CanQueue",start-.14f) && (bool)Call("CanQueue",start-.11f)
                && !(bool)Call("CanQueue",start),"one input may buffer only in the last 120 ms of recovery");
            typeof(Blade).GetField("queued",Flags).SetValue(b,true);
            b.CancelInput();
            Expect(!(bool)typeof(Blade).GetField("queued",Flags).GetValue(b),"cancel removes queued attacks");
            Call("Raise",start,true);
            b.shield=45;b.focus=50;
            Expect(Hit(start+.15f,58,false,false,.16f)==2,"parry uses contact time, not arrival time");
            Expect(b.hp==100 && b.focus==65 && b.shield==65,"parry rewards");
            Expect(Choice(start+.8f)==3 && Choice(start+1.18f)==0,"counter expires");
            Expect(Hit(start+.16f)==1 && b.shield==37 && b.hp==96,"shield edge cannot parry twice");
            Expect(Hit(start+.32f,0,false,true)==6 && b.shield==0 && b.hp==86,"heavy break");
            Expect(!b.blocking,"break lowers shield");
            b.Restore(1f);
            Call("Raise",start+2f,true);
            Expect(Hit(start+2.1f,72)==0 && b.hp==80,"outside front arc");
            Expect(Hit(start+2.12f,0,true)==0 && b.hp==60,"unblockable stomp");
            Expect(Hit(start+2.21f)==1 && b.shield==72,"early guard");
            Call("Lower",start+2.4f);
            Call("Recover",start+2.8f,.2f);
            Expect(b.shield==72,"guard recovery wait");
            Call("Recover",start+3.2f,.25f);
            Expect(b.shield==80,"guard rate");
            Call("Raise",start+3.25f,false);
            Expect(Hit(start+3.3f)==1,"repeated taps block but cannot parry");
            b.Restore(1f); b.focus=55;
            Expect(Step(start+4f) && !Step(start+4.2f) && b.steps==1,"dodge cooldown");
            Expect(Hit(start+4.02f)==0,"startup is vulnerable");
            Expect(Hit(start+4.1f,0,true)==4 && b.focus==65 && Choice(start+4.2f)==4,"precise step against stomp");
            Expect(Hit(start+4.14f)==0,"one hit per dodge");
            Expect(Step(start+4.6f) && b.steps==0,"second step");
            Expect(Hit(start+4.86f)==3,"normal dodge");
            Expect(!Step(start+5.3f),"step pool exhausted");
            Call("Recover",start+5.8f,.1f); Expect(b.steps==1,"first pip");
            Call("Recover",start+7.5f,.1f); Expect(b.steps==2,"second pip");
            q.assist=true;q.trait=2;b.focus=40;
            Call("Raise",start+8f,true);
            Expect(Hit(start+8.22f)==2 && b.focus==67,"assist and blade refinement");
            q.assist=false;
            typeof(Blade).GetField("inField",Flags).SetValue(b,true);
            typeof(Blade).GetField("fieldSpent",Flags).SetValue(b,false);
            typeof(Blade).GetField("fieldEnd",Flags).SetValue(b,start+12f);
            float beforeWard=b.hp;
            Hit(start+8.36f,0,true);
            Expect(b.hp==beforeWard-10,"ward halves the first hit");
            Hit(start+8.4f,0,true);
            Expect(b.hp==beforeWard-30,"ward does not stack");
            q.training=true;
            float health=b.hp;
            Expect(Hit(start+8.55f,0,true)==0 && b.hp==health,"sparring is safe");
            q.training=false;q.dead=true;
            Expect(Hit(start+9f)==5 && b.hp==health,"no hits while downed");
            b.Restore(.45f);
            Expect(b.hp==45 && b.steps==2,"revive");
            Debug.Log("[BladeProof] PASS "+count+" checks");
        }
        finally
        {
            foreach(var pair in saved)pair.Key.SetValue(b,pair.Value);
            q.inForest=inside;q.playing=playing;q.assist=assist;q.dead=dead;q.training=training;q.trait=trait;q.maxHp=max;
        }
    }
}
