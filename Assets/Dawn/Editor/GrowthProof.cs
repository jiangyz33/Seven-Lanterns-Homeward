using TMPro;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

// Exercise the save codec directly. Never call Wear, Earn, RestoreGrowth or
// any save method. The encounter probes use the same local solver as Blade.
public static class GrowthProof
{
    const BindingFlags Local=BindingFlags.DeclaredOnly|BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static T Bind<T>(object host,string name) where T:Delegate
    {
        MethodInfo method=host.GetType().GetMethod(name,Local);
        if(method==null)throw new MissingMethodException(host.GetType().Name,name);
        return (T)Delegate.CreateDelegate(typeof(T),host,method);
    }

    public static void Check(Quest q)
    {
        int checks=0;
        void Expect(bool ok,string label)
        {
            if(!ok)throw new InvalidOperationException("Growth check failed: "+label);
            checks++;
        }
        Expect(q && q.blade && q.v && q.v.q==q && q.blade.q==q,"scene links");
        Voyage v=q.v;
        Blade b=q.blade;
        var pack=Bind<Func<int,int,int,int>>(v,"PackGrowth");
        var unpack=Bind<Action<int>>(v,"UnpackGrowth");
        var valid=Bind<Func<int,int,int,bool>>(v,"ValidPart");
        var outgoing=Bind<Func<int,int>>(q,"Outgoing");
        var incoming=Bind<Func<float,int,int>>(b,"TakeBlow");
        var resolve=Bind<Func<float,float,Vector3,Vector3,int,bool,bool,int>>(b,"Resolve");
        var raise=Bind<Action<float,bool>>(b,"Raise");
        var step=Bind<Func<float,bool>>(b,"SpendStep");
        var solo=Bind<Func<bool>>(b,"SoloLance");
        var gearDamage=Bind<Func<int,int,int>>(b,"GearDamage");
        var snapshot=new List<(object target,FieldInfo field,object value)>();
        foreach(object host in new object[]{q,v,b})
            foreach(FieldInfo field in host.GetType().GetFields(Local))
                if(!field.IsInitOnly)snapshot.Add((host,field,field.GetValue(host)));
        GameObject sink=null;
        try
        {
            int[] thresholds={2,7,13,4,10,16};
            int[] headAttack={0,3,6,0},bodyAttack={0,0,4,0};
            int[] headDefense={0,0,0,5},bodyDefense={0,5,2,8};
            for(int i=0;i<6;i++)Expect(v.Need(i)==thresholds[i],"unlock level "+i);
            foreach(int offset in new[]{0,3})
                Expect(valid(63,0,offset) && !valid(63,-1,offset) && !valid(63,4,offset) &&
                       !valid(63,32,offset),"invalid armor index "+offset);
            Expect(pack(int.MinValue,0,0)==0 && pack(int.MaxValue,0,0)==1900,"XP clamp");
            unpack(2047);
            Expect(v.xp==1900 && v.Level()==20 && v.gear==63,"raw XP overflow");
            q.chapter=7;q.inForest=true;q.assist=false;q.training=false;q.playing=true;q.dead=false;q.trait=0;
            q.maxHp=160;q.ids=new[]{1,0,0,0};
            v.locker=new int[7];
            b.lanceReady=false;b.selecting=false;

            // Only 320 records. Check every combination at each level, including
            // locked equipment and records with only one valid slot.
            for(int level=1;level<=20;level++)
            {
                int xp=(level-1)*100,mask=0;
                for(int k=0;k<6;k++)if(level>=thresholds[k])mask|=1<<k;
                if(level>1)
                {
                    unpack(pack(xp-1,0,0));
                    Expect(v.Level()==level-1 && v.xp==xp-1,"XP boundary "+level);
                }
                for(int h=0;h<=3;h++)
                for(int m=0;m<=3;m++)
                {
                    string slot=$"level {level} helmet {h} chest {m}";
                    int data=pack(xp,h,m);
                    Expect(data==(xp|(h<<11)|(m<<13)),"save bits "+slot);
                    unpack(data);
                    int head=h==0 || level>=thresholds[h-1]?h:0;
                    int chest=m==0 || level>=thresholds[m+2]?m:0;
                    Expect(v.xp==xp && v.Level()==level && v.gear==mask &&
                           v.helm==head && v.mail==chest,"restore "+slot);
                    int attack=(level-1)/2+headAttack[head]+bodyAttack[chest];
                    int defense=level/2+headDefense[head]+bodyDefense[chest];
                    Expect(v.Power(head,chest)==attack && v.GuardBonus(head,chest)==defense,"bonuses "+slot);
                    Expect(outgoing(100)==100+attack && incoming(100f,0)==100-defense,"combat "+slot);
                }
            }

            unpack(pack(900,1,1));
            Expect(v.Level()==10 && v.gear==27 && v.Power(1,1)==7 && v.GuardBonus(1,1)==10,"level 10 reed set");
            Expect(outgoing(0)==0 && outgoing(50)==54 && outgoing(49)==52 && outgoing(100)==107,"attack rounding");
            Expect(incoming(0f,0)==0 && incoming(.5f,0)==1 && incoming(15f,0)==13 &&
                   incoming(15.1f,0)==14 && incoming(100f,0)==90,"defense rounding");

            // Resolve uses contact timestamps. Isolate Pick from audio, player
            // tracking and the scene's live HUD when testing a real weapon swap.
            sink=new GameObject("GrowthProof HUD",typeof(RectTransform)){hideFlags=HideFlags.HideAndDontSave};
            sink.SetActive(false);
            q.menu=sink;q.note=sink.AddComponent<TextMeshProUGUI>();
            b.sfx=null;b.haptics=false;
            typeof(Blade).GetField("me",Local).SetValue(b,null);
            typeof(Blade).GetField("inField",Local).SetValue(b,false);
            typeof(Blade).GetField("lastSpentStep",Local).SetValue(b,-20f);
            float t=Time.time+10f;
            int Hit(float seconds,bool red=false,int damage=20)
            {
                float at=t+seconds;
                return resolve(at,at,Vector3.forward,Vector3.forward,damage,red,false);
            }
            void Fresh()
            {
                b.Restore(1f);b.weapon=5;b.drawn=true;t+=4f;
                Expect(!b.lanceReady && b.lanceSaves==0 && b.lanceSaved==0 && b.hp==160,"restore lance");
            }
            Fresh();
            raise(t,true);
            Expect(solo() && Hit(.10f)==2 && b.lanceReady && b.hp==160,"solo parry charges");
            Expect(Hit(.30f)==1 && b.lanceReady && b.hp==156 && b.lanceSaves==0,"chip preserves charge");
            Expect(Hit(.42f,true)==0 && !b.lanceReady && b.hp==145 &&
                   b.lanceSaves==1 && b.lanceSaved==7,"consume after defense");
            Expect(Hit(.55f,true)==0 && b.hp==127 && b.lanceSaves==1 && b.lanceSaved==7,"single use");

            Fresh();
            Expect(step(t) && Hit(.10f,true)==4 && b.lanceReady,"perfect step charges");
            raise(t+.4f,true);
            Expect(Hit(.5f)==2 && b.lanceReady,"refresh without stacking");
            b.shield=10;
            Expect(Hit(.8f)==6 && b.hp==155 && !b.lanceReady && b.lanceSaved==4 && b.lanceSaves==1,"guard break");
            Expect(Hit(1f,true)==0 && b.hp==137 && b.lanceSaves==1,"no spare charge");
            Fresh();
            Expect(step(t) && Hit(.25f,true)==3 && !b.lanceReady,"ordinary dodge");
            raise(t+.5f,true);
            Expect(Hit(.6f)==2 && b.lanceReady,"charge before switch");
            b.Pick(80);
            Expect(b.weapon==0 && !b.lanceReady && !solo() && incoming(20,0)==18,"switch clears charge");
            Fresh();
            raise(t,true);
            Expect(Hit(.10f)==2 && b.lanceReady,"charge before sheathing");
            b.Pick(87);
            Expect(!b.drawn && !b.lanceReady && !solo(),"sheathe clears charge");

            foreach(int count in new[]{2,3,4})
            {
                Fresh();
                for(int i=0;i<count;i++)q.ids[i]=i+1;
                raise(t,true);
                Expect(!solo() && Hit(.10f)==2 && !b.lanceReady,"party parry "+count);
                Expect(step(t+.5f) && Hit(.6f,true)==4 && !b.lanceReady,"party dodge "+count);
                b.lanceReady=true;
                Expect(Hit(1f,true)==0 && b.hp==142 && b.lanceSaves==0,"party ignores old charge "+count);
            }
            q.ids=new[]{1,0,0,0};Fresh();
            v.locker[5]=4|(3<<3)|(128<<1)|(2<<12);
            raise(t,true);
            Expect(Hit(.10f)==2 && b.lanceReady && gearDamage(5,3)==7,"charged tower entry");
            q.chapter=6;
            Expect(!solo() && outgoing(50)==50 && outgoing(100)==100 && gearDamage(5,3)==0,"tower offense");
            Expect(Hit(.35f,true)==0 && b.hp==140 && b.lanceSaves==0 && b.lanceSaved==0,"tower ignores defense and charge");
            Fresh();
            raise(t,true);
            Expect(Hit(.1f)==2 && !b.lanceReady && step(t+.4f) && Hit(.5f,true)==4 && !b.lanceReady,"tower cannot charge");
            // Test held buttons independently of VR tracking, plus the hit
            // solver's single-target and shot cadence boundaries.
            var recovery=Bind<Func<int,bool,float>>(b,"RecoveryTime");
            var arrows=Bind<Func<int,float,int>>(b,"ArrowFalloff");
            var flow=Bind<Func<Vector3,bool>>(b,"FlowingCast");
            var charge=Bind<Func<float>>(b,"ChargeTime");
            var follows=Bind<Func<int,int,float,bool>>(q,"GuideWind");
            void Set(object host,string key,object value)=>host.GetType().GetField(key,Local).SetValue(host,value);
            bool Held(string key)=>(bool)typeof(Blade).GetField(key,Local).GetValue(b);
            void StartStaff(float age)
            {
                b.Restore(1f);t+=10f;b.weapon=2;b.drawn=true;
                Set(b,"holdingKey",true);Set(b,"pressing",true);Set(b,"pressTime",t-age);
                Set(b,"queued",true);Set(b,"flowing",true);Set(b,"castStart",Vector3.zero);
            }
            q.chapter=7;
            Set(b,"previousArrow",2f);
            Expect(arrows(0,3.499f)==2 && arrows(1,3.499f)==2 && arrows(2,3.5f)==0,"rapid arrow boundary");
            for(int i=3;i<6;i++)Expect(arrows(i,2.2f)==0,"counter and charge "+i);
            Expect(Mathf.Approximately(recovery(4,false),.76f) && Mathf.Approximately(recovery(4,true),.84f),"bow cadence");
            Expect(Mathf.Approximately(recovery(6,false),.52f) && Mathf.Approximately(recovery(6,true),.72f),"lamp cadence");
            Set(q,"windMark",3);Set(q,"windRound",17);
            Expect(follows(3,17,2.6f) && !follows(3,17,2.61f) && !follows(3,18,1f) && !follows(0,17,1f),"return radius, id, spawn");
            StartStaff(.2f);
            Expect(flow(Vector3.right*.21f) && !flow(Vector3.right*.19f) && !flow(Vector3.up),"horizontal body travel");
            Expect(Mathf.Approximately(charge(),.34f),"moving charge");
            Expect(step(t) && Held("pressing") && !Held("queued") && b.flowEvades==1,"hold through step without buffered shot");
            Expect(Hit(.45f,true)==0 && !Held("pressing"),"taking damage breaks held charge");
            StartStaff(.3f);
            Set(b,"holdingKey",false);
            Expect(step(t) && !Held("pressing") && b.flowEvades==0,"release cannot auto cast");
            StartStaff(5.01f);
            Expect(step(t) && !Held("pressing") && b.flowEvades==0,"expired cast does not resume");
            q.chapter=6;
            StartStaff(.2f);
            Set(b,"previousArrow",2f);
            Expect(arrows(0,2.6f)==0 && Mathf.Approximately(recovery(4,false),.64f),"tower bow baseline");
            Expect(!follows(3,17,1f),"tower wind baseline");
            Expect(!flow(Vector3.right) && Mathf.Approximately(charge(),.44f) &&
                   step(t) && !Held("pressing") && b.flowEvades==0,"tower staff baseline");
            // A visitor can spar in camp while a full party is in the tower.
            q.inForest=false;q.training=true;q.ids=new[]{1,2,3,4};q.assist=true;
            Fresh();raise(t,true);
            Expect(solo() && gearDamage(5,3)==7 && outgoing(100)==107 && incoming(100f,0)==90,"camp keeps solo kit during tower");
            Expect(Hit(.21f)==1 && !b.lanceReady,"camp has its own parry window");
            Expect(follows(3,17,1f) && Mathf.Approximately(recovery(4,false),.76f),"camp wind and bow during tower");
            q.training=false;q.roaming=true;
            StartStaff(.3f);
            Expect(flow(Vector3.right) && outgoing(100)==107,"marsh keeps mobile cast during tower");
            Debug.Log("PIER SEPARATION PASS camp kit, practice timing, marsh during tower");
            Debug.Log("[PeakProof] PASS bow interval, wind target and generation, moving staff, held dodge, lamp cadence, Tower exclusions");
            Debug.Log($"[GrowthProof] PASS {checks} checks, 320 level/armor records, reed set, solo lance and Tower");
        }
        finally
        {
            foreach(var entry in snapshot)entry.field.SetValue(entry.target,entry.value);
            if(sink)UnityEngine.Object.DestroyImmediate(sink);
        }
    }
}
