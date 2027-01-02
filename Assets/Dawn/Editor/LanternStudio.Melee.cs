using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using V=UnityEngine.Vector3;

// Editor-only first-person rehearsal. No camera, recording or measurement
// code is included in the VRChat world. Only the staged Stag duel is sampled.
public static partial class DawnPlay
{
    static StreamWriter stagPositions;
    static void RecordStag(int frame)
    {
        if(step!=40 || !boss || boss.GetProgramVariable<int>("life")<=0)return;
        if(stagPositions==null)
            stagPositions=new StreamWriter(Path.Combine(captureFolder,"poses.txt"),false,new UTF8Encoding(false));
        var poses=new List<Transform>{stageCamera.transform,boss.transform,
            boss.GetProgramVariable<Transform>("trunk"),boss.GetProgramVariable<Transform>("head"),
            boss.GetProgramVariable<Transform>("heart")};
        poses.AddRange(boss.GetProgramVariable<Transform[]>("limbs"));
        var line=new StringBuilder();
        line.Append(frame).Append(" ").Append(step).Append(" ").Append(boss.GetProgramVariable<int>("move")).Append(" ");
        double remaining=boss.GetProgramVariable<double>("deadline")-VRC.SDKBase.Networking.GetServerTimeInSeconds();
        line.Append(remaining.ToString("F5",CultureInfo.InvariantCulture));
        foreach(Transform pose in poses)
        {
            Matrix4x4 m=pose.localToWorldMatrix;
            for(int i=0;i<16;i++)line.Append(" ").Append(m[i].ToString("R",CultureInfo.InvariantCulture));
        }
        stagPositions.WriteLine(line);
    }
    static void FinishStag()
    {
        stagPositions?.Dispose();stagPositions=null;
    }
}

internal static partial class LanternStudio
{
    // The other six joints stay at the exact matrices recorded by ClientSim.
    // Remove just the two local offsets applied in GroveFoe.Animate, so that
    // the baseline sees the same camera, phase, pose, light and hit reaction.
    static Matrix4x4 PriorStagHead(Matrix4x4 body,Matrix4x4 head,V rest,int action)
    {
        if(action!=2 && action!=4)return head;
        var neck=body.inverse*head;
        V relative=(V)neck.GetColumn(3)-rest;
        float tuck=Mathf.Clamp01(relative.y/.13f);
        float lead=action==4?tuck:0;
        if(tuck<.0001f)return head;
        var angles=neck.rotation.eulerAngles+new V(8*tuck,-25*lead,-11*lead);
        return body*Matrix4x4.TRS(rest,Quaternion.Euler(angles),neck.lossyScale);
    }

    // A directed depth test of the chest opening, independent of the HUD.
    // Counts the visible area of the glowing inlay, not the gold surround.
    public static void Melee()
    {
        var q=Open();
        var stag=LanternSculpt.Models(q).Single(f=>f.key=="B1");
        var files=Directory.Exists("Logs/Nightwatch")?
            Directory.GetFiles("Logs/Nightwatch","poses.txt",SearchOption.AllDirectories):new string[0];
        var folder=Home+"Melee/";
        string path=files.OrderByDescending(f=>File.GetLastWriteTimeUtc(f)).FirstOrDefault()??folder+"poses.txt";
        var parts=stag.parts.Where(p=>!p.kind.StartsWith("extra")).ToArray();
        string order=string.Join(",",parts.Select(p=>p.kind));
        if(order!="body,head,core,limb0,limb1,limb2,limb3")throw new InvalidDataException(order);
        V rest=(parts[0].toBody.inverse*parts[1].toBody).GetColumn(3);
        var shells=parts.Select(p=>new Shell(p)).ToArray();
        var local=parts.Select(p=>p.mesh.vertices).ToArray();
        var index=parts[2].mesh.bounds;
        var table=new StringBuilder("Frame,Move,SecondsToHit,Range,EyeHeight,OldVisible,NewVisible,OldBlocked,NewBlocked,HeadOffset\n");
        int measured=0,before=0,after=0,different=0;
        double oldArea=0,newArea=0;
        var glow=new float[Side*Side];var surface=new float[Side*Side];
        var headA=new float[Side*Side];var headB=new float[Side*Side];
        var matrices=new Matrix4x4[9];
        foreach(string line in File.ReadLines(path))
        {
            string[] fields=line.Split(' ');
            if(fields.Length!=4+16*9)throw new InvalidDataException("Pose matrix format");
            if(fields[1]!="40")continue;
            int action=int.Parse(fields[2]);
            for(int p=0;p<9;p++)
                for(int i=0;i<16;i++)
                    matrices[p][i]=float.Parse(fields[4+p*16+i],CultureInfo.InvariantCulture);
            V eye=matrices[0].GetColumn(3);
            V gap=(V)matrices[1].GetColumn(3)-eye;
            float range=new Vector2(gap.x,gap.z).magnitude;
            if(range<1.7f||range>3.1f)continue;
            V center=matrices[4].MultiplyPoint3x4(index.center);
            V look=center-eye,axis=look.normalized;
            if(V.Dot(axis,matrices[0].MultiplyVector(V.forward).normalized)<.819152f)continue;
            V right=V.Cross(V.up,axis).normalized,up=V.Cross(axis,right);
            float focus=Side*look.magnitude/(index.size.y*matrices[4].lossyScale.y*1.28f);
            Array.Clear(glow,0,glow.Length);Array.Clear(surface,0,surface.Length);
            Array.Clear(headA,0,headA.Length);Array.Clear(headB,0,headB.Length);
            void Draw(int k,Matrix4x4 at,float[] depth)
            {
                var shell=shells[k];
                for(int v=0;v<shell.points.Length;v++)shell.points[v]=at.MultiplyPoint3x4(local[k][v]);
                Project(shell,eye,axis,right,up,focus,depth);
            }
            for(int k=0;k<parts.Length;k++)
                if(k!=1)Draw(k,matrices[k+2],k==2?glow:surface);
            var previous=PriorStagHead(matrices[2],matrices[3],rest,action);
            float travel=V.Distance(previous.GetColumn(3),matrices[3].GetColumn(3));
            Draw(1,previous,headA);Draw(1,matrices[3],headB);
            int reference=0,old=0,current=0;
            for(int i=0;i<glow.Length;i++)
            {
                if(glow[i]<=0)continue;
                reference++;
                if(glow[i]+.000001f<surface[i])continue;
                if(glow[i]+.000001f>=headA[i])old++;
                if(glow[i]+.000001f>=headB[i])current++;
            }
            if(reference<16)throw new InvalidDataException("Insufficient coverage in "+fields[0]);
            float a=100f*old/reference,b=100f*current/reference;
            if(a<1)before++;if(b<1)after++;
            if(travel>.0001f)different++;
            measured++;oldArea+=a;newArea+=b;
            table.AppendLine(FormattableString.Invariant($"{fields[0]},{action},{fields[3]},{range:F4},{eye.y:F4},{a:F3},{b:F3},{(a<1?1:0)},{(b<1?1:0)},{travel:F5}"));
        }
        Directory.CreateDirectory(folder);
        File.WriteAllText(folder+"Melee.csv",table.ToString(),new UTF8Encoding(true));
        if(measured<100 || different<10)throw new InvalidDataException("Record a complete first chapter with DawnPlay.FilmJourney.");
        Debug.Log(FormattableString.Invariant($"SCULPT MELEE frames={measured} modified={different} old={oldArea/measured:F2} new={newArea/measured:F2} oldHidden={before} newHidden={after}"));
    }
}
