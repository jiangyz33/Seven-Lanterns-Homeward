using UnityEngine;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using V=UnityEngine.Vector3;

// Reuse the lamp rasterizer with one depth buffer per character.
// Weight every pixel the same. Ignore colors, glow, floating rank icons,
// and the height difference between a captain and an ordinary soldier.
internal static partial class LanternStudio
{
    static Shell[] Outline(LanternSculpt.Figure f)
    {
        var h=f.parts.Single(p=>p.kind=="head").toBody.MultiplyPoint3x4(V.zero).y;
        if(h<1||h>3)throw new InvalidDataException("Head pivot "+f.key);
        var shells=f.parts.Where(p=>p.kind!="core" && p.kind!="halo" &&
            !p.kind.StartsWith("extra",StringComparison.Ordinal)).Select(p=>new Shell(p)).ToArray();
        foreach(var s in shells)
            for(int j=0;j<s.points.Length;j++)s.points[j]=s.points[j]/h;
        return shells;
    }
    static float[] OutlineAt(Shell[] actor,int bearing,int pitch)
    {
        var look=Quaternion.Euler(-pitch,bearing,0)*V.back;
        var eye=.66f*V.up-4*look;
        var right=V.Cross(V.up,look).normalized;
        var top=V.Cross(look,right).normalized;
        var outline=new float[Side*Side];
        foreach(var piece in actor)Project(piece,eye,look,right,top,156f,outline);
        for(int p=0;p<Side;p++)
            if(outline[p]!=0||outline[Side*Side-1-p]!=0||
                outline[Side*p]!=0||outline[Side*p+Side-1]!=0)
                throw new InvalidDataException("Cropped rank profile");
        return outline;
    }
    public static void Profiles()
    {
        var q=Open();
        var a=LanternSculpt.Models(q);
        var b=LanternSculpt.Models(q);
        LanternSculpt.Verify(q);
        Snapshots("Before",a,true);
        var lines=new StringBuilder("Stage,Rank,Heading,Pitch,Regular,Leader,Both,Union,DistinctPercent\n");
        var variants=new StringBuilder("Stage,Left,Right,Heading,Pitch,First,Second,Both,Union,DistinctPercent\n");
        void Compare(string set,List<LanternSculpt.Figure> figures)
        {
            void Pair(string firstId,string secondId,bool variant)
            {
                var unit=Outline(figures.Single(f=>f.key==firstId));
                var elite=Outline(figures.Single(f=>f.key==secondId));
                int total=0;double percent=0;
                foreach(int pitch in new[]{-18,0,18})
                for(int heading=0;heading<360;heading+=15)
                {
                    var x=OutlineAt(unit,heading,pitch);
                    var y=OutlineAt(elite,heading,pitch);
                    int first=0,second=0,both=0;
                    for(int j=0;j<x.Length;j++)
                    {
                        if(x[j]>0)first++;
                        if(y[j]>0)second++;
                        if(x[j]>0&&y[j]>0)both++;
                    }
                    int union=first+second-both;
                    if(Math.Min(first,second)<100)throw new InvalidDataException("Empty profile "+firstId+"/"+secondId);
                    double diff=100d*(union-both)/union;
                    string labels=variant?firstId+","+secondId:secondId;
                    (variant?variants:lines).AppendLine(FormattableString.Invariant($"{set},{labels},{heading},{pitch},{first},{second},{both},{union},{diff:F4}"));
                    total++;percent+=diff;
                }
                Debug.Log(FormattableString.Invariant($"SCULPT RANK {secondId} {set} first={firstId} views={total} distance={percent/total:F3}"));
            }
            foreach(int k in new[]{2,5,6,7})Pair("S"+k+"0","S"+k+"2",false);
            // Shared foundations across different shores. Neither model
            // in either pair is a promoted version of the other.
            Pair("S32","S42",true);
            Pair("S61","S71",true);
        }
        Compare("Before",a);
        Compare("After",b);
        File.WriteAllText(Home+"Profiles.csv",lines.ToString(),new UTF8Encoding(true));
        File.WriteAllText(Home+"Twins.csv",variants.ToString(),new UTF8Encoding(true));
        Debug.Log("SCULPT VARIANTS PASS pairs=2 headings=24 pitch=3 views=288");
        Debug.Log("SCULPT PROFILES PASS pairs=4 headings=24 pitch=3 views=576");
    }
}
