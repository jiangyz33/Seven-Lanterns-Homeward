using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using V=UnityEngine.Vector3;

// Test the actual UdonSharp pose math in the editor, including the lake
// copies. The player, targets, health, contact timings and scene are untouched.
internal static partial class LanternStudio
{
    public static void Carry()
    {
        var q=Open();
        LanternSculpt.Verify(q);
        var cast=LanternSculpt.Models(q);
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var sword=typeof(GroveFoe).GetMethod("SwordArm",flags);
        var move=typeof(GroveFoe).GetField("move",flags);
        var age=typeof(GroveFoe).GetField("age",flags);
        var lakeside=typeof(Ramble).GetMethod("Carry",flags);
        var result=new StringBuilder("Unit,Reach,StrikeSamples,MaxDeltaMetres,RestSamples,MaxRestDeltaMetres\n");
        int samples=0,rests=0;
        float maximum=0;
        foreach(int id in new[]{1,3,7,11,13})
        {
            int index=id%10,meadow=index==1?0:3;
            var actor=q.foes[index];
            var blade=cast.Single(f=>f.key=="F"+index).parts.Single(p=>p.kind=="limb0");
            if(id>10&&q.ramble.left[meadow].GetComponent<MeshFilter>().sharedMesh!=blade.mesh)
                throw new InvalidDataException("Mixed-up lakeside hand "+id);
            V[] points=blade.mesh.vertices;
            // A vertex is already turned by -22 degrees in its baked mesh.
            var baked=Quaternion.Euler(0,-22f,0);
            float extent=points.Max(p=>p.magnitude)*blade.toBody.lossyScale.x;
            float max=0,rest=0;
            int count=0,parked=0;
            // Every vertex lies within extent of the socket. The Frobenius
            // norm bounds the movement of every point, including the tip.
            void Measure(Quaternion actual,Quaternion previous,bool combat)
            {
                var relative=actual*(combat?baked:Quaternion.identity);
                float d=0;
                foreach(var n in new[]{V.right,V.up,V.forward})d+=(relative*n-previous*n).sqrMagnitude;
                float bound=Mathf.Sqrt(d)*extent;
                if(!(bound<.00005f))throw new InvalidDataException("Changed blade contact "+id+" "+bound);
                if(combat){max=Mathf.Max(max,bound);count++;}
                else{rest=Mathf.Max(rest,bound);parked++;}
            }
            if(id<10)
            {
                foreach(int skill in new[]{2,3,4,10})
                foreach(float wind in new[]{1f,1.21f,1.32f,1.72f})
                foreach(float dt in new[]{-.26f,-.16f,0,.045f,.18f,.32f})
                foreach(float pitch in new[]{-125f,-95f,-74f,-25f,0,25,78})
                {
                    move.SetValue(actor,skill);age.SetValue(actor,dt);
                    var hand=(Quaternion)sword.Invoke(actor,new object[]{pitch,Mathf.Clamp01(1+dt/wind)});
                    Measure(hand,Quaternion.Euler(pitch,0,0),true);
                }
                foreach(int skill in new[]{0,1,6,7,8})
                foreach(float pitch in new[]{-29f,-4f,0,4,29})
                {
                    move.SetValue(actor,skill);age.SetValue(actor,-.1f);
                    var hand=(Quaternion)sword.Invoke(actor,new object[]{pitch,.46f});
                    Measure(hand,Quaternion.Euler(pitch,0,0),false);
                }
            }
            else
            {
                foreach(float swing in new[]{0,.6f,.85f,1})
                foreach(float sway in new[]{-1,-.5f,0,.5f,1})
                {
                    var p=Quaternion.Euler(17*sway-64*swing,0,9*sway);
                    var hand=(Quaternion)lakeside.Invoke(q.ramble,new object[]{meadow,p,swing});
                    Measure(hand,p,swing>0);
                }
            }
            result.AppendLine(FormattableString.Invariant($"{id},{extent:F4},{count},{max:F8},{parked},{rest:F8}"));
            samples+=count;rests+=parked;maximum=Mathf.Max(maximum,max);
        }
        Directory.CreateDirectory(Home+"Melee");
        File.WriteAllText(Home+"Melee/Carry.csv",result.ToString(),new UTF8Encoding(true));
        Debug.Log(FormattableString.Invariant($"SCULPT CARRY PASS arms=5 contacts={samples} rests={rests} maxShift={maximum:F8}"));
    }
}
