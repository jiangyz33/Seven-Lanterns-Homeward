using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

// Run in edit mode on the freshly built scene. Exercise the baked menu and
// the game's actual query methods. Restore all temporary poses and flags.
internal static class PointerProof
{
    const BindingFlags Local=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
    public static void Check(Quest q)
    {
        var b=q.blade;
        var quest=typeof(Quest).GetFields(Local).Where(f=>!f.IsInitOnly).ToDictionary(f=>f,f=>f.GetValue(q));
        var blade=typeof(Blade).GetFields(Local).Where(f=>!f.IsInitOnly).ToDictionary(f=>f,f=>f.GetValue(b));
        var active=q.parts.Concat(new[]{q.menu,q.grove.gameObject,q.inputTabs,q.wrist.gameObject})
            .Where(x=>x).Distinct().ToDictionary(x=>x,x=>x.activeSelf);
        var menu=q.menu.transform;
        var home=menu.localPosition;var facing=menu.localRotation;
        int total=0;
        void CheckThat(bool ok,string note)
        {
            if(!ok)throw new InvalidOperationException("Interaction test failed: "+note);
            total++;
        }
        void Put(object o,string field,object value)=>o.GetType().GetField(field,Local).SetValue(o,value);
        object Call(string method,params object[] args)=>typeof(Quest).GetMethod(method,Local).Invoke(q,args);
        object Read(string field)=>typeof(Quest).GetField(field,Local).GetValue(q);
        int Aim(Vector3 from,Vector3 target)=>(int)Call("Aim",from,(target-from).normalized);
        int Find(int code)=>Array.IndexOf(q.codes,code);
        int Bit(string field)=>(int)typeof(Quest).GetField(field,BindingFlags.NonPublic|BindingFlags.Static).GetRawConstantValue();
        try
        {
            CheckThat(q.pointer.GetComponent<Canvas>().sortingOrder>40,"overlay sorting");
            CheckThat(q.gripTab.GetComponentInParent<Canvas>(true).sortingOrder>q.ledger.GetComponentInParent<Canvas>(true).sortingOrder &&
                      q.stepTab.GetComponentInParent<Canvas>(true).sortingOrder<q.pointer.GetComponent<Canvas>().sortingOrder,"grip/step cut through page");
            CheckThat(q.pointer.GetComponentsInChildren<Image>(true).All(p=>p.material.renderQueue>4010),"overlay queue");
            Put(q,"vr",true);Put(q,"custom",true);Put(q,"inForest",true);
            Put(q,"nearby",new Collider[8]);
            q.lesson=0;q.atSea=false;q.fight=false;q.training=false;
            q.menu.SetActive(true);q.inputTabs.SetActive(true);
            menu.SetPositionAndRotation(new Vector3(2,1.21f,3.3f),Quaternion.Euler(9,-36,0));
            Vector3 from=menu.TransformPoint(new Vector3(.37f,-.32f,-1.12f));
            var blank=menu.TransformPoint(new Vector3(.21f,.19f,0));
            CheckThat(q.panelButtons.Length>=20,"missing controls");
            for(int j=0;j<q.panelButtons.Length;j++)
            {
                int i=q.panelFirst+j;
                var c=q.targets[i];
                Vector3 dir=(c.transform.position-from).normalized;
                CheckThat(Aim(from,c.transform.position)==i,"menu item "+q.codes[i]);
                CheckThat(Vector3.Distance((Vector3)Read("aimSurface"),c.transform.position)<.0001f,"screen plane "+q.codes[i]);
                CheckThat((int)Call("WorldAim",c,from,dir,1f)==-1,"world hit a panel button");
            }
            CheckThat(Aim(from,blank)<0 && (bool)Read("overPanel"),"blank panel");
            var button=(q.targets[Find(67)].transform.position-from).normalized;
            var empty=(blank-from).normalized;
            q.menuLeft=false;
            CheckThat((int)Call("HandsOnPanel",from,button,from,empty)==Find(67)&&!q.menuLeft,"prefer active hand");
            CheckThat((int)Call("HandsOnPanel",from,empty,from,button)==Find(67)&&q.menuLeft,"swap on valid target");
            CheckThat((int)Call("HandsOnPanel",from,empty,from,-button)<0 && q.menuLeft && (bool)Read("overPanel"),"keep last hand");
            q.inputTabs.SetActive(false);
            CheckThat(Aim(from,q.targets[Find(69)].transform.position)<0,"hidden control");
            Put(q,"custom",false);q.menu.SetActive(false);q.grove.gameObject.SetActive(true);
            q.wrist.gameObject.SetActive(false);
            q.state=Bit("Sword")|Bit("Step")|Bit("Side")|Bit("Warden")|Bit("Span")|Bit("Under")|Bit("Shrine");
            Call("Refresh");
            CheckThat(!q.parts[5].activeSelf&&!q.parts[8].activeSelf&&q.parts[13].activeSelf,"bridge locked");
            CheckThat(((string)Call("Goal")).Contains("西侧小门"),"resting before unlocking the shortcut");
            Physics.SyncTransforms();
            Vector3 gate=q.targets[Find(39)].bounds.center;
            CheckThat(Aim(gate+Vector3.right*1.7f,gate)==Find(39),"empty hand");
            CheckThat(Aim(gate+Vector3.right*.11f,gate)==Find(39),"inside gate volume");
            CheckThat(Aim(gate+Vector3.right*5.1f,gate)!=Find(39),"range cap");
            Put(b,"outfit",-1);Put(b,"upgraded",true);b.braced=false;
            Put(b,"gripOffset",Quaternion.identity);Put(b,"gripSlide",0f);
            foreach(int weapon in new[]{0,2,5})
            {
                b.weapon=weapon;Put(b,"model",weapon);
                var grip=new VRCPlayerApi.TrackingData(gate+Vector3.right*1.7f,Quaternion.FromToRotation(Vector3.up,Vector3.left));
                b.PointAt(grip);
                CheckThat(Vector3.Dot(b.pointDir,Vector3.left)>.9999f,"implement axis "+weapon);
                CheckThat(Aim(b.pointFrom,b.pointFrom+b.pointDir)==Find(39),"held interaction "+weapon);
            }
            CheckThat((bool)Call("Vine",37)&&!(bool)Call("Vine",39),"cut versus tap");
            q.state|=Bit("Chart")|Bit("Gate");
            Call("Refresh");
            CheckThat(!q.parts[16].activeSelf&&!q.parts[26].activeSelf,"collected chart and open gate");
            CheckThat(((string)Call("Goal")).Contains("无需换武器"),"forge guidance");
            Debug.Log("DAWN POINTER PASS "+total+" checks including both hands, contact, weapon axes and grove progression");
        }
        finally
        {
            foreach(var pair in quest)pair.Key.SetValue(q,pair.Value);
            foreach(var pair in blade)pair.Key.SetValue(b,pair.Value);
            menu.localPosition=home;menu.localRotation=facing;
            foreach(var pair in active)if(pair.Key.activeSelf!=pair.Value)pair.Key.SetActive(pair.Value);
            Physics.SyncTransforms();
        }
    }
}
