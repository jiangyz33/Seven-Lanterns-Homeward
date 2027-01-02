using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using V=UnityEngine.Vector3;

// Isolated final-arena rehearsal. Exercises the real layer animator in editor
// mode without changing the scene, timers or the Udon networking state.
internal static partial class LanternStudio
{
    public static void Falling()
    {
        var q=Open();
        var boss=q.v.foes[3];
        boss.DisplayForm(7);
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var draw=typeof(Crown).GetMethod("DrawLastLayers",flags);
        void Set(string key,object value){typeof(Crown).GetField(key,flags).SetValue(boss,value);}
        V deck=new V(1080,0,90);
        Set("region",7);Set("origin",deck);Set("heading",V.back);
        Set("target",deck);Set("duration",1.67f);
        int tests=0,checks=0,far=0,close=0;
        float nearest=100;
        var table=new StringBuilder("Move,Reduced,Eye,Observations,ReducedLayers,LowestMargin,PeakAngularRatio\n");
        foreach(int action in new[]{18,19})
        {
            int n=(action-15)*8;
            Set("move",action);
            int[] groups=action==18?new[]{n,40,48}:new[]{n};
            int[] sky=groups.SelectMany(k=>new[]{k+3,k+4}).ToArray();
            int[] fixedLayers=groups.SelectMany(k=>new[]{k+1,k+2,k+5,k+6,k+7}).ToArray();
            var tr=boss.finale;
            var radii=sky.Select(i=>tr[i].GetComponent<MeshFilter>().sharedMesh.vertices.Max(p=>p.magnitude)).ToArray();
            foreach(bool reduced in new[]{false,true})
            foreach(float y in new[]{.72f,1.05f,1.60f,1.755f,2.05f,2.45f})
            {
                q.lightFX=reduced;
                int frames=0,shrunk=0;
                float worst=100,largest=0;
                for(int frame=0;frame<126;frame++)
                {
                    float elapsed=(frame-120)*(1.67f/120);
                    Set("elapsed",elapsed);
                    draw.Invoke(boss,new object[]{n,false,V.zero});
                    Matrix4x4[] paint=fixedLayers.Select(i=>tr[i].localToWorldMatrix).ToArray();
                    bool[] enabled=fixedLayers.Select(i=>tr[i].gameObject.activeSelf).ToArray();
                    bool[] defaults=sky.Select(i=>tr[i].gameObject.activeSelf).ToArray();
                    V[] sizes=sky.Select(i=>tr[i].localScale).ToArray();
                    foreach(float x in new[]{-3.6f,-1.25f,0,.31f,.87f,1.6f,3.6f,9.5f})
                    {
                        V eye=deck+new V(x,y,0);
                        draw.Invoke(boss,new object[]{n,true,eye});
                        for(int i=0;i<fixedLayers.Length;i++)
                        {
                            Transform layer=tr[fixedLayers[i]];
                            if(enabled[i]!=layer.gameObject.activeSelf||
                                (enabled[i]&&paint[i]!=layer.localToWorldMatrix))
                                throw new InvalidDataException("Telegraph shifted: "+fixedLayers[i]);
                            checks++;
                        }
                        for(int i=0;i<sky.Length;i++)
                        {
                            Transform layer=tr[sky[i]];
                            bool active=layer.gameObject.activeSelf;
                            if(active&&!defaults[i])throw new InvalidDataException("Unexpected effect");
                            if(!defaults[i])continue;
                            if(!active || layer.localScale!=sizes[i])
                            {
                                if(x>9)throw new InvalidDataException("Remote animation changed");
                                shrunk++;
                            }
                            if(!active)continue;
                            if(x>9)far++;
                            float radius=radii[i]*Mathf.Abs(layer.lossyScale.x);
                            float distance=V.Distance(eye,layer.position);
                            // Reserve an additional 45 mm on either side of the tracked head.
                            float margin=distance-.045f-radius;
                            largest=Mathf.Max(largest,radius/(distance-.045f));
                            worst=Mathf.Min(worst,margin);
                            if(margin<.32f)
                                throw new InvalidDataException($"Eye intersection move={action} layer={i} radius={radius:F3} distance={distance:F3} y={y} x={x}");
                        }
                        frames++;
                    }
                }
                if(shrunk<=0)throw new InvalidDataException("No responsive layer sampled");
                nearest=Mathf.Min(nearest,worst);tests+=frames;close+=shrunk;
                table.AppendLine(FormattableString.Invariant($"{action},{reduced},{y:F3},{frames},{shrunk},{worst:F4},{largest:F4}"));
            }
        }
        if(far==0 || close==0)throw new InvalidDataException("Insufficient samples");
        Directory.CreateDirectory(Home+"Melee");
        File.WriteAllText(Home+"Melee/EyeRoom.csv",table.ToString(),new UTF8Encoding(true));
        Debug.Log(FormattableString.Invariant($"SCULPT EYE PASS positions={tests} fixedLayers={checks} contracted={close} distant={far} minimum={nearest:F4}"));
    }
}
