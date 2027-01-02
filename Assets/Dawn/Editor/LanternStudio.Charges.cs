using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using V=UnityEngine.Vector3;

// Editor only. Exercise complete straight-line passes of the soldiers,
// captains and bosses. The seventh boss brakes before reaching the viewer
// and has a separate close-up test. No scene is saved here.
internal static partial class LanternStudio
{
    public static void Charges()
    {
        var q=Open();
        LanternSculpt.Verify(q);
        var table=new StringBuilder("Form,Eye,Probes,Reduced,Folded,Distant,OldIntrusions,NewIntrusions,MinimumPlane,MaxPivotDrift\n");
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var draw=typeof(Crown).GetMethod("DrawRig",flags);
        var pass=typeof(Crown).GetMethod("PassEye",flags);
        var release=typeof(Crown).GetMethod("ReleaseForm",flags);
        int count=0,oldNear=0,still=0,dipped=0,folded=0;
        float worst=100,drift=0;
        foreach(var code in new[]{"S20","S30","S50","S51","S70","S22","S62","B2","B5","B6"})
        {
            int c=code[1]-'0',index=c-2,seat=code[0]=='B'?3:code[2]-'0';
            var unit=q.v.foes[seat];
            void Set(string key,object value){typeof(Crown).GetField(key,flags).SetValue(unit,value);}
            Set("region",c);Set("hp",250);Set("lastHP",250);Set("cap",250);
            Set("stanceMax",110);Set("posture",110);Set("duration",1.5f);
            unit.DisplayForm(c);
            var model=unit.models[index];
            var root=unit.transform;
            V anchor=root.position;
            // Validate the footprint independently. Its flat receiver is
            // on the floor, not one of the seven parts that pass the eye.
            var foot=LanternShade.Quad(code,model,false);
            var parts=model.GetComponentsInChildren<MeshFilter>(true)
                .Where(p=>p.gameObject!=foot).ToArray();
            if(parts.Length!=7)throw new InvalidDataException(code+" expected seven animated parts");
            foreach(float h in new[]{.72f,1.05f,1.6f,1.755f,2.05f,2.45f})
            {
                int probes=0,before=0,after=0,changed=0,hidden=0,far=0;
                float margin=100,alignment=0;
                foreach(int yaw in new[]{0,31,72})
                foreach(float tick in new[]{-.14f,-.06f,0,.065f,.17f,.259f,.337f,.56f,.97f})
                {
                    root.rotation=Quaternion.Euler(0,yaw,0);
                    Set("move",1);Set("elapsed",tick);
                    draw.Invoke(unit,new object[]{Mathf.Clamp01(1+tick/1.5f),anchor+V.forward*2});
                    release.Invoke(unit,null);
                    V center=unit.torso[index].position;
                    var points=new List<V>();
                    foreach(var part in parts)
                    {
                        Matrix4x4 m=part.transform.localToWorldMatrix;
                        foreach(V p in part.sharedMesh.vertices)points.Add(m.MultiplyPoint3x4(p)-center);
                    }
                    V[] verts=points.ToArray();
                    float speed=verts.Max(p=>p.magnitude);
                    foreach(float side in new[]{-.81f,0,.81f})
                    foreach(float ahead in new[]{-8,-4,-2.7f,-1.85f,-1.17f,-.64f,-.3f,0,.3f,.64f,1.17f,1.85f,2.7f,4,8})
                    {
                        V eye=anchor+V.up*h+root.right*side+root.forward*ahead;
                        float reach=V.Distance(eye,center);
                        V n=(eye-center).normalized;
                        pass.Invoke(unit,new object[]{eye});
                        float ratio=model.localScale.x;
                        float error=V.Distance(unit.torso[index].position,center);
                        if(!(ratio>=0&&ratio<=1) || root.position!=anchor || error>.00041f)
                            throw new InvalidDataException(code+" bad root or scale");
                        alignment=Mathf.Max(error,alignment);
                        if(Mathf.Abs(ahead)==8)
                        {
                            if(ratio!=1)throw new InvalidDataException("Distant pass "+code);
                            far++;
                        }
                        probes++;
                        if(ratio<1)changed++;
                        if(ratio==0)hidden++;
                        // Independent of renderer bounds. Start at the actual
                        // vertices and test the support plane for both eyes.
                        if(reach>speed+1.65f)continue;
                        float support=0;
                        for(int i=0;i<verts.Length;i++)support=Mathf.Max(support,V.Dot(n,verts[i]));
                        if(reach-support<.045f)before++;
                        if(ratio==0)continue;
                        float gap=reach-ratio*support-.045f;
                        if(gap<0)after++;
                        margin=Mathf.Min(margin,gap);
                        if(gap<.474f)
                            throw new InvalidDataException(FormattableString.Invariant($"{code} proximity {gap:F5}, eye={h} yaw={yaw} ahead={ahead} side={side} time={tick} scale={ratio}"));
                    }
                    pass.Invoke(unit,new object[]{center});
                    Set("move",10);
                    draw.Invoke(unit,new object[]{0f,anchor+V.right*2});
                    if(model.localScale!=V.one||model.localPosition!=V.zero)throw new InvalidDataException("Restoration "+code);
                }
                table.AppendLine(FormattableString.Invariant($"{code},{h:F3},{probes},{changed},{hidden},{far},{before},{after},{margin:F5},{alignment:F7}"));
                count+=probes;oldNear+=before;still+=far;dipped+=changed;folded+=hidden;
                worst=Mathf.Min(margin,worst);drift=Mathf.Max(drift,alignment);
            }
            unit.DisplayForm(0);
        }
        Directory.CreateDirectory(Home+"Melee");
        File.WriteAllText(Home+"Melee/Charges.csv",table.ToString(),new UTF8Encoding(true));
        Debug.Log(FormattableString.Invariant($"SCULPT CHARGE PASS forms=10 poses={count} reduced={dipped} folded={folded} far={still} priorPlanes={oldNear} minMargin={worst:F4} drift={drift:F6}"));
    }
}
