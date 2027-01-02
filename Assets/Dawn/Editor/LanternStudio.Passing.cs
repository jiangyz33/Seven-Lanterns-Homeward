using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// This test reads the real night meshes and invokes NightView's display
// adjustment. It does not need a server, change the hit test or save a scene.
internal static partial class LanternStudio
{
    public static void Passing()
    {
        var game=Open();
        // All deforming night vertices are axial rolls. Their local radius
        // and Z extent are invariant, so the following sphere/tube tests
        // also cover the unsampled phases between poses.
        CheckBreeze(LanternSculpt.Models(game),false);
        var view=game.watch.view;
        var rig=view.rigs[0];
        var root=view.roots[0];
        var tail=view.tails[0];
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var observer=typeof(NightView).GetField("eye",flags);
        var pose=typeof(NightView).GetMethod("ClosePose",flags);
        var sizes=new[]{1.38f,1.48f,1.11f,1.49f,1.41f,1.25f,1.51f};
        var heights=new[]{.72f,1.05f,1.60f,1.755f,2.05f,2.45f};
        var distances=new[]{0f,.05f,.2f,.35f,.5f,.83f,1.16f,1.45f,1.9f,2.2f,2.6f,3.2f,4f,4.67f,5f,7f};
        var states=new[]{new V(-18,0,4),new V(24,0,-4),new V(14,0,14)};
        var report=new StringBuilder("Kind,Champion,Seal,Samples,Retreat,Fold,Hidden,Far,MaxMove,MinimumBound,MaxAngularError\n");
        float minimum=10,angle=0,maxMove=0;
        int total=0,changed=0,full=0,invisible=0;
        void Check(bool valid,string message){if(!valid)throw new InvalidDataException("Mask clearance "+message);}
        Check(pose!=null && observer!=null,"missing transform adjustment");
        float Radius(Mesh m)=>m.vertices.Max(v=>v.magnitude);
        for(int j=0;j<5;j++)
        {
            var piece=view.joints[j].transform;
            Check((piece==rig||piece.parent==rig&&piece.localPosition.sqrMagnitude<1e-7f)&&
                (piece.localScale-V.one).sqrMagnitude<1e-7f,"hinge "+j);
        }
        var crown=view.circlets[0].transform;
        var veil=view.veil.transform;
        Check(crown.localPosition.sqrMagnitude<1e-7f&&veil.localPosition.sqrMagnitude<1e-7f&&
              crown.parent==rig&&veil.parent==rig&&Radius(view.signals[15])<=1.11f,"crown");
        float ring=Enumerable.Range(23,3).Max(j=>Radius(view.signals[j]))*1.052f;
        Check(ring<=1.51f,"seal pulse");
        foreach(var v in view.bodies[34].vertices)
            Check(new Vector2(v.x,v.y).magnitude<=1.62f&&v.z<=.012f&&v.z>=-2.69f&&v.magnitude<=2.89f,"tail support");
        root.SetPositionAndRotation(new V(1300,0,91),Q.identity);
        var fixedRoot=root.localToWorldMatrix;
        var ground=view.markers[0].localToWorldMatrix;
        var clock=view.meters[0].localToWorldMatrix;
        for(int k=0;k<7;k++)
        {
            // Every joint rotates around the pivot. A sphere bounds all
            // vertices and triangle interiors in every animation, including
            // rotations between samples. The dragon tail is treated separately.
            float outer=Enumerable.Range(5*k,k==6?4:5).Max(j=>Radius(view.bodies[j]));
            Check(outer<=sizes[k],"surface "+k);
            for(int mode=0;mode<3;mode++)
            {
                bool champion=mode>0,seal=mode==2;
                float size=champion?1.22f:1;
                float height=(new[]{.8f,1.52f,1.27f,.98f,1.42f,1.05f,1.48f})[k]*size;
                float shell=Mathf.Max(outer,champion?Radius(view.signals[15]):0);
                if(seal)shell=Mathf.Max(shell,ring);
                float lowest=20,offset=0,drift=0;
                int tests=0,back=0,fold=0,hidden=0,far=0;
                var args=new object[]{0,k,size,seal};
                foreach(var tilt in states)
                foreach(var h in heights)
                foreach(float r in distances)
                for(int a=0;a<8;a++)
                {
                    var eye=root.position+V.up*h+Q.Euler(0,a*45,0)*V.forward*r;
                    var home=root.position+V.up*height;
                    rig.SetPositionAndRotation(home,Q.Euler(tilt));
                    rig.localScale=V.one*size;
                    tail.localRotation=Q.Euler(9,17*((a%3)-1),3);
                    tail.localScale=V.one;
                    observer.SetValue(view,eye);
                    pose.Invoke(view,args);
                    var delta=rig.position-eye;
                    float body=rig.localScale.x,tip=tail.localScale.x;
                    float distance=delta.magnitude;
                    float moved=V.Distance(home,rig.position);
                    Check(body>=0&&body<=size&&tip>=0&&tip<=1.00001f,"invalid scale");
                    Check(moved<=.7002f,"displacement");
                    if(moved>.0002f)back++;
                    if(body<size-.0001f||tip<.9999f)fold++;
                    if(r>=5f){
                        Check(moved==0&&body==size&&tip==1,"distant figure");
                        far++;
                    }
                    tests++;offset=Mathf.Max(offset,moved);
                    if(body==0)
                    {
                        Check(distance<=.471f,"unexpected vanishing");
                        hidden++;continue;
                    }
                    var ray=delta.normalized;
                    float error=V.Cross(ray,(home-eye).normalized).magnitude;
                    Check(error<.0005f,"camera alignment");
                    drift=Mathf.Max(drift,error);
                    float margin=distance-.045f-body*shell;
                    if(k==6)
                    {
                        // A supporting plane bounds the dragon's hinged tail.
                        var v=Q.Inverse(tail.rotation)*ray;
                        float axial=Mathf.Max(2.69f*v.z,-.012f*v.z);
                        float span=Mathf.Min(2.89f,1.62f*new Vector2(v.x,v.y).magnitude+axial);
                        margin=Mathf.Min(margin,distance-.045f-body*tip*span);
                    }
                    Check(margin>=.4245f,"bound "+k+" "+margin+" d="+distance);
                    lowest=Mathf.Min(lowest,margin);
                }
                Check(far>0&&fold>0&&back>0,"incomplete samples");
                minimum=Mathf.Min(minimum,lowest);maxMove=Mathf.Max(maxMove,offset);
                angle=Mathf.Max(drift,angle);
                total+=tests;changed+=back;invisible+=hidden;full+=far;
                report.AppendLine(FormattableString.Invariant($"{k},{champion},{seal},{tests},{back},{fold},{hidden},{far},{offset:F5},{lowest:F5},{drift:F7}"));
            }
        }
        Check(root.localToWorldMatrix==fixedRoot && view.markers[0].localToWorldMatrix==ground &&
              view.meters[0].localToWorldMatrix==clock,"nonvisual pivot moved");
        Directory.CreateDirectory(Home+"Melee");
        File.WriteAllText(Home+"Melee/Passing.csv",report.ToString(),new UTF8Encoding(true));
        Debug.Log(FormattableString.Invariant($"SCULPT MASK PASS masks=7 heights=6 poses={total} retreat={changed} collapsed={invisible} distant={full} nearest={minimum:F4} maxShift={maxMove:F4} maxSine={angle:F6}"));
    }
}
