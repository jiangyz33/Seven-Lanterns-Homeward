using System;
using System.Reflection;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

// Direct calls on a proxy, no request to VRChat. Check lock races, leave
// order, independent queues, leader-only embark and two queues competing.
public static class PierProof
{
    const BindingFlags Local=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
    static void Yes(bool ok,string message){if(!ok)throw new Exception("PIER "+message);}
    public static void Inspect()
    {
        EditorSceneManager.OpenScene(Forge.Scene);Check(Object.FindObjectOfType<Quest>());
    }
    public static void Check(Quest q)
    {
        var cls=typeof(Quest);
        int Run(string method,params object[] args)
        {
            var call=cls.GetMethod(method,Local);
            if(call==null)throw new Exception("PIER missing "+method);
            return Convert.ToInt32(call.Invoke(q,args));
        }
        int Click(int pid,int act,int lamps=127)=>Run("SeatAction",pid,act,12,lamps,0);
        int Seat(int pid)=>Run("SeatOf",pid);
        int Can(int pid,int area)=>Run("MayLaunch",pid,area);
        Yes(Click(10,0)==1 && Seat(10)==0,"captain");
        Yes(Click(11,0)==1 && Click(12,0)==1 && Click(13,0)==1,"members");
        Yes(Click(14,1)==1 && Click(14,0)==0 && Seat(14)==4,"atomic full team");
        Yes(Run("Mates",10,11)==1 && Run("Mates",11,10)==1 && Run("Mates",10,14)==0,"different tables cannot ping each other");
        Yes(Run("Mates",11,999)==0 && Run("Mates",998,999)==0 && Run("Mates",0,0)==0,"unseated signal");
        Yes(Can(10,1)==0 && Can(11,1)==0,"not ready");
        int prompt=Run("SeenPlan",11,816),bolt=Run("SeenPlan",10,817);
        Yes(Click(11,7)==0 && Click(10,7)==1,"only captain can seal");
        Yes(Run("SeenPlan",10,817)!=bolt && Run("SeenPlan",11,816)==prompt,"lock and ready inputs are independent");
        Yes(Click(11,6)==1 && Click(12,6)==1 && Click(13,6,0)==1,"ready");
        Yes(Run("SeenPlan",11,816)!=prompt && Run("SeenPlan",11,2)==Run("SeenPlan",10,2),"state-specific acknowledgement");
        Yes(Can(10,1)==1 && Can(10,7)==0 && Run("PlanTable",14,7,2)==1 && Can(14,7)==1,"common progress per table");
        Yes(Run("PlanTable",11,7,1)==0 && Run("PlanTable",10,7,4)==1 && Can(10,7)==0,"captain changes destination");
        Yes(Click(11,6)==1 && Click(12,6)==1 && Click(13,6,0)==1 && Can(10,7)==0 && Can(10,1)==0,"no wrong chapter");
        Yes(Run("PlanTable",10,1,3)==1 && Can(10,1)==0 && Click(11,6)==1 && Click(12,6)==1 && Click(13,6,0)==1,"changed plan needs consent");
        Yes(Click(10,8)==1 && Seat(11)==0 && Seat(12)==1 && Seat(13)==2,"leader transfer");
        Yes(Click(15,0)==0 && Seat(15)<0,"lock survives transfer");
        Yes(Click(11,7)==1 && Click(15,0)==1 && Can(11,1)==0,"newcomer unready");
        Yes(Click(15,6)==1 && Can(11,1)==1,"re-ready");
        for(int i=5;i<24;i++)Yes(Click(100+i,i/4)==1,"seat "+i);
        Yes(Click(456,5)==0 && Seat(456)==-1,"capacity");
        cls.GetField("trainer",Local).SetValue(q,7618);
        Yes(Run("EmbarkTable",11,1)==1 && q.Count()==4 && q.ids[0]==11 && q.ids[3]==15 && q.difficulty==3,"manifest");
        Yes(q.Trainer()==7618,"local trainer independent of departure");
        cls.GetField("trainer",Local).SetValue(q,0);
        Yes(Seat(11)==-1 && Seat(14)==4 && Seat(123)==23,"waiting groups stay put");
        Yes(Run("EmbarkTable",14,1)==0 && q.ids[0]==11,"one voyage");
        Yes(Run("Mates",11,15)==1 && Run("Mates",11,14)==0 && Run("Mates",11,999)==0,"signal follows manifest");
        Yes(Run("Mates",14,105)==1 && Run("Mates",105,109)==0,"lobby teams stay isolated");
        Yes(Run("Admits",15)==1 && Run("Admits",14)==0 && Run("Admits",999)==0,"closed run");
        for(int i=0;i<4;i++)Run("Remove",i);
        Yes(Run("Mates",11,15)==0,"former member signal");
        Yes(q.Count()==0 && Run("Admits",999)==1,"unlock empty");
        for(int i=5;i<24;i++)Click(100+i,8);
        Click(14,8);
        Yes(Click(20,3)==1 && Click(20,7)==1 && Click(20,8)==1 && Click(21,3)==1,"vacated table");
        Click(21,8);
        Yes(Run("ValidSlip",48187,672,899)==1 && Run("ValidSlip",48187,672,900)==0 &&
            Run("ValidSlip",48187,672,-1)==0 && Run("ValidSlip",0,672,2)==0 && Run("ValidSlip",48187,197,4)==0 &&
            Run("ValidSlip",48187,875,0)==0,"invalid or expired ticket");
        int Meet(int pid,int stamp,int trip)=>Run("Rendezvous",pid,stamp,trip,0,0,0);
        Yes(Click(103,2)==1 && Meet(70,88136,372)==1 && Seat(70)==0,"keep existing party and find another table");
        Yes(((int[])cls.GetField("itinerary",Local).GetValue(q))[0]==7 &&
            ((int[])cls.GetField("crewLevel",Local).GetValue(q))[0]==2,"destination restored");
        Yes(Can(70,7)==0,"ticket does not grant missing lamps");
        Yes(Meet(71,88136,121)==1 && Seat(71)==1 && Run("Mates",71,70)==1,"match by party only");
        Yes((((int)cls.GetField("crewReady",Local).GetValue(q))&3)==1,"no imported readiness");
        Yes(Click(70,7)==1 && Meet(72,88136,332)==0 && Seat(72)<0,"no lock bypass");
        Yes(Meet(71,99971,121)==0 && Seat(71)==1 && Meet(73,99123,175)==0,"do not override current seat");
        Yes(Click(70,7)==1 && Meet(72,88136,332)==1 && Meet(73,88136,191)==1 &&
            Meet(74,88136,112)==0 && Seat(74)<0,"honour capacity");
        for(int i=70;i<=73;i++)Click(i,8);
        Click(103,8);
        Yes(Meet(80,88136,372)==1 && Seat(80)==8,"original table in an empty instance");
        Click(80,8);
        Debug.Log("PIER TICKET PASS occupied=fallback lobby=restored same=linked leader=first ready=reset TTL=900 lock=checked full=checked");
        bool fighting=q.fight,inside=q.inForest,roam=q.roaming;
        int hunt=q.ramble.hunt;
        q.fight=true;q.inForest=false;q.roaming=false;
        Yes(!q.FightingHere(),"camp blocked by remote fight");
        q.roaming=true;q.ramble.hunt=-1;
        Yes(!q.FightingHere(),"lake blocked by remote fight");
        q.ramble.hunt=0;q.fight=false;
        Yes(q.FightingHere(),"lake duel loadout unlocked");
        q.roaming=false;q.inForest=true;q.fight=true;
        Yes(q.FightingHere(),"boss fight loadout unlocked");
        q.inForest=inside;q.fight=fighting;q.roaming=roam;q.ramble.hunt=hunt;
        Debug.Log("PIER CREWS PASS seats=24 groups=6 locked=1 concurrentLaunch=blocked unready=blocked succession=ok signals=isolated");
    }
}
