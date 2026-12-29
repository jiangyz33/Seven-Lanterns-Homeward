using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

// Exercise the runtime math against the actual serialized model bank, including
// curved tips, vertical poses, wrist roll, support grips and assisted trajectories.
public static class GripProof
{
    const BindingFlags Local=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
    public static void Check(Quest q)
    {
        var b=q.blade;
        object Call(string name,params object[] args)=>typeof(Blade).GetMethod(name,Local).Invoke(b,args);
        void Set(string name,object value)=>typeof(Blade).GetField(name,Local).SetValue(b,value);
        int checks=0;
        void Verify(bool test,string name){if(!test)throw new InvalidOperationException("Grip test failed "+name);checks++;}
        var state=typeof(Blade).GetFields(Local).Where(f=>!f.IsInitOnly).ToDictionary(f=>f,f=>f.GetValue(b));
        try
        {
            Verify(q.codes.Contains(46) && q.codes.Contains(47) && q.lessonPost && q.lessonArm && q.lessonFlash,"lesson");
            Verify(q.lessonLines.Length==2 && q.lessonRings.Length==2 && q.lessonLines.All(x=>x) && q.lessonRings.All(x=>x),"telegraphs");
            Verify(b.rack.Length==3 && b.rack.All(x=>x),"rack");
            for(int j=0;j<3;j++)
                Verify((int)Call("StandWeapon",b.rack[j].position)==new[]{4,0,2}[j],"physical grip "+j);
            Verify((int)Call("StandWeapon",Vector3.zero)==-1,"outside stand");
            Vector3 pos=new Vector3(1.43f,1.21f,-.37f);
            var turns=new[]{Quaternion.identity,Quaternion.Euler(90,0,0),Quaternion.Euler(90,90,0),
                Quaternion.Euler(90,-90,0),Quaternion.Euler(-41,25,153),Quaternion.Euler(68,160,27)};
            for(int i=0;i<31;i++)
            {
                b.weapon=i<7?i:i<28?(i-7)/3:(i-28)*2;
                Set("outfit",i>=7 && i<28?i-7:-1);Set("upgraded",i<28);
                Verify((int)Call("TipIndex")==i,"loadout "+i);
                foreach(var rotation in turns)
                {
                    var tip=(Vector3)Call("TipAt",pos,rotation);
                    var axis=(Vector3)Call("CastAxis",rotation);
                    var ray=(Vector3)Call("SightOrigin",pos,tip,axis);
                    Verify(Vector3.Distance(tip,pos+rotation*b.tips[i])<.0001f,"tip "+i);
                    Verify(Vector3.Dot(axis,rotation*BladeSockets.Axis(i))>.99999f,"axis "+i);
                    Verify(Vector3.Cross(axis,tip-ray).magnitude<.0001f && Mathf.Abs(Vector3.Dot(ray-pos,axis))<.0001f,"ray budget "+i);
                }
            }
            foreach(int pole in new[]{2,5})
            {
                b.weapon=pole;b.braced=true;
                Verify((bool)Call("OnShaft",new Vector3(.03f,.34f,0)) && !(bool)Call("OnShaft",new Vector3(.2f,.34f,0)),"support radius");
                var held=(Quaternion)Call("Steer",Quaternion.identity,Vector3.right*.4f);
                Verify(Vector3.Dot(held*Vector3.up,Vector3.right)>.9999f,"two-hand aim");
                Verify((Quaternion)Call("Steer",Quaternion.identity,Vector3.zero)==Quaternion.identity,"collapsed span");
            }
            Set("launchAt",new[]{pos});Set("trajectory",new[]{new Vector3(1.55f,1f,8f)});Set("departure",new[]{Vector3.forward});
            foreach(int w in new[]{1,2,4,5,6})
            {
                var p=(Vector3)Call("FlightPoint",w,0,.001f);
                var z=(Vector3)Call("FlightPoint",w,0,1f);
                Verify(Vector3.Dot((p-pos).normalized,Vector3.forward)>.9999f,"starts along weapon "+w);
                Verify(Vector3.Distance(z,pos+new Vector3(1.55f,1f,8f))<.0001f,"contact "+w);
            }
            Debug.Log("DAWN GRIP geometry PASS "+checks+" checks / 31 sockets / 6 poses");
        }
        finally{foreach(var pair in state)pair.Key.SetValue(b,pair.Value);}
    }
}
