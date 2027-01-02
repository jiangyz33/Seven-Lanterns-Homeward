using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Linq;
using UnityEngine;
using V = UnityEngine.Vector3;

// Test the two copies independently from the real opponent. The real actor
// and all three floor marks must survive every close pass unchanged.
internal static partial class LanternStudio
{
    const int Bearings=36;
    static float[] MirrorExtent(Transform shell,int seat)
    {
        var edge=new float[Bearings];
        V[] rays=new V[Bearings];
        for(int n=0;n<Bearings;n++)rays[n]=Quaternion.Euler(0,n*360f/Bearings,0)*V.forward;
        foreach(var part in shell.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh=part.sharedMesh;
            var relative=shell.worldToLocalMatrix*part.transform.localToWorldMatrix;
            int times=mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3)?120:1;
            for(int f=0;f<times;f++)
            {
                V[] vertices=mesh.vertices;
                Bend(mesh,vertices,f/30f);
                foreach(var point in vertices)
                {
                    V p=relative.MultiplyPoint3x4(point);
                    p.y=0;
                    if(Mathf.Abs(p.x)>(seat==2?1.69f:2.51f) || p.z< -1.36f || p.z>.72f ||
                       p.magnitude>(seat==2?1.79f:2.60f))
                        throw new InvalidDataException(part.name+" exceeds reflection envelope: "+p.ToString("F4"));
                    for(int k=0;k<Bearings;k++)edge[k]=Mathf.Max(edge[k],V.Dot(rays[k],p));
                }
            }
        }
        return edge;
    }

    public static void Mirrors()
    {
        var q=Open();
        LanternSculpt.Verify(q);
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var arrange=typeof(Crown).GetMethod("ArrangeMirrors",flags);
        var place=typeof(Crown).GetMethod("PlaceShadows",flags);
        var table=new StringBuilder("Key,Copy,Eye,Probes,Reduced,Folded,Distant,PriorNear,NowNear,FloorChecks,MinClearance\n");
        int samples=0,shrunk=0,vanished=0,prior=0,clear=0,restored=0,distant=0;
        float margin=100;
        float[] distances={0,.3f,.68f,.87f,.9f,.96f,1.11f,1.4f,1.72f,1.9f,2.13f,2.46f,2.66f,2.9f,3.16f,3.45f,3.67f,4.1f,6.75f};
        foreach(int seat in new[]{2,3})
        {
            var unit=q.v.foes[seat];
            string key=seat==2?"S52":"B5";
            void Set(string name,object v)=>typeof(Crown).GetField(name,flags).SetValue(unit,v);
            void Mark(bool value,string why)
            {
                if(!value)throw new InvalidDataException("Mirror "+key+" "+why);
            }
            void Show(bool on,bool tracking,V pos)=>arrange.Invoke(unit,new object[]{on,tracking,pos});
            Set("region",5);Set("move",0);Set("clock",100d);
            Set("revealedUntil",90d);Set("beat",1);
            unit.DisplayForm(5);
            var core=unit.models[3];
            var basePoint=unit.transform.position;
            for(int copy=0;copy<2;copy++)
            {
                var root=unit.echoes[copy];
                var ring=root.GetChild(0);
                var image=root.GetChild(1);
                var other=unit.echoes[1-copy].GetChild(1);
                Show(true,false,V.zero);
                var reach=MirrorExtent(image,seat);
                foreach(float height in new[]{.72f,1.05f,1.60f,1.755f,2.05f,2.45f})
                {
                    int folds=0,smaller=0,full=0,old=0,probes=0;
                    float worst=100;
                    for(int turn=0;turn<3;turn++)
                    {
                        Set("beat",turn*5+1);
                        unit.transform.rotation=Quaternion.Euler(0,turn*73,0);
                        Show(true,false,V.zero);
                        var at=root.position;
                        var floor=ring.position;
                        var real=unit.mirrorRing.position;
                        var spot=unit.emblems[3].position;
                        var face=root.rotation;
                        for(int n=0;n<Bearings;n++)
                        {
                            V axis=face*Quaternion.Euler(0,n*360f/Bearings,0)*V.forward;
                            float previous=-1;
                            foreach(float distance in distances)
                            {
                                V eye=at+axis*distance+V.up*height;
                                Show(true,true,eye);
                                probes++;
                                float size=image.gameObject.activeSelf?image.localScale.x:0;
                                Mark(size>=previous-.00001f && size<=1 && image.localPosition==V.zero,"non-monotonic");
                                previous=size;
                                Mark(core.localPosition==V.zero && core.localScale==V.one && unit.transform.position==basePoint
                                    && unit.emblems[3].position==spot && unit.mirrorRing.position==real && ring.position==floor
                                    && root.position==at && root.rotation==face && ring.localScale==V.one && ring.gameObject.activeSelf
                                    && unit.mirrorRing.gameObject.activeSelf && unit.mirrorRing.localScale==V.one,"moved clue");
                                if(distance>=3.67f)
                                {
                                    Mark(size==1,"lost distant image");
                                    full++;
                                }
                                if(distance<=1.72f)
                                    Mark(other.gameObject.activeSelf && other.localScale==V.one,"other reflection");
                                if(distance-reach[n]<.045f)old++;
                                if(size==0){folds++;continue;}
                                if(size<1)smaller++;
                                float gap=distance-size*reach[n]-.045f;
                                Mark(gap>.598f,"viewing distance");
                                worst=Mathf.Min(worst,gap);
                            }
                        }
                        Show(true,true,at+V.up*height);
                        Mark(!image.gameObject.activeSelf,"at pivot");
                        Show(false,false,V.zero);
                        Mark(!root.gameObject.activeSelf && unit.mirrorRing.localScale==V.one*1.4f,"reveal");
                        Show(true,false,at+V.up*height);
                        Mark(image.gameObject.activeSelf && image.localScale==V.one,"tracking recovery");
                        restored++;
                    }
                    table.AppendLine(FormattableString.Invariant($"{key},{copy},{height:F3},{probes},{smaller},{folds},{full},{old},0,{3*probes},{worst:F6}"));
                    samples+=probes;shrunk+=smaller;vanished+=folds;prior+=old;clear+=3*probes;
                    distant+=full;margin=Mathf.Min(margin,worst);
                }
            }
            foreach(int m in new[]{0,12,14,10})
            {
                Set("move",m);
                place.Invoke(unit,null);
                Mark(unit.echoes.All(i=>i.gameObject.activeSelf==(m==0||m==10)),"phase "+m);
            }
            Set("revealedUntil",120d);
            place.Invoke(unit,null);
            Mark(unit.echoes.All(i=>!i.gameObject.activeSelf),"revealed");
            unit.DisplayForm(0);
            Mark(!unit.mirrorRing.gameObject.activeSelf && unit.echoes.All(i=>!i.gameObject.activeSelf),"cleanup");
        }
        Directory.CreateDirectory(Home+"Melee");
        File.WriteAllText(Home+"Melee/Mirrors.csv",table.ToString());
        Debug.Log(FormattableString.Invariant($"SCULPT MIRROR PASS copies=4 samples={samples} reduced={shrunk} folded={vanished} distant={distant} priorNear={prior} nowNear=0 floors={clear} reset={restored} minPlane={margin:F6}"));
    }
}
