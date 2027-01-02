using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

// Record the two false targets separately from the combatant. Restore the
// full-sized duplicate only for a second view of the same animation tick.
public static partial class DawnPlay
{
    static void RecordMirrorViews(int frame)
    {
        var unit=step==111?captain:step==101?rival:null;
        if(!unit || !unit.GetProgramVariable<bool>("visible") || unit.GetProgramVariable<int>("index")!=3)return;
        var ring=unit.GetProgramVariable<Transform>("mirrorRing");
        if(!ring || !ring.gameObject.activeInHierarchy)return;
        var roots=unit.GetProgramVariable<Transform[]>("echoes");
        var eye=stageCamera.transform.position;
        int seat=unit.GetProgramVariable<int>("id");
        string file=Path.Combine(captureFolder,"mirrors.csv");
        if(!File.Exists(file))
            File.WriteAllText(file,"Frame,Seat,Copy,Horizontal,Angle,Scale,Before,After,RingDrift,TrueDrift\n");
        for(int n=0;n<roots.Length;n++)
        {
            Transform root=roots[n];
            if(!root.gameObject.activeInHierarchy)continue;
            Transform shell=root.GetChild(1);
            Transform clue=root.GetChild(0);
            var shift=root.position-eye;
            shift.y=0;
            float range=shift.magnitude;
            float angle=V.Angle(stageCamera.transform.forward,root.position+V.up*(seat==2?1.28f:1.53f)-eye);
            float moved=V.Distance(clue.position,root.position+V.up*.092f);
            float trueMoved=V.Distance(ring.position,unit.transform.position+V.up*.093f);
            Assert(moved<.0005f && trueMoved<.0005f,"Moving reflection clue");
            V size=shell.localScale;
            bool active=shell.gameObject.activeSelf;
            float ratio=active?size.x:0f;
            float before=-1f,after=-1f;
            if(ratio<.99999f)
            {
                if(active)after=MaskSurface(shell,eye).y;
                var prior=RenderTexture.active;
                Texture2D scratch=null;
                try
                {
                    shell.localScale=V.one;
                    if(!active)shell.gameObject.SetActive(true);
                    before=MaskSurface(shell,eye).y;
                    if((ratio<.75f || before<.77f) && angle<124f)
                    {
                        string folder=Path.Combine(captureFolder,"Mirrors");
                        Directory.CreateDirectory(folder);
                        stageCamera.Render();
                        RenderTexture.active=surface;
                        scratch=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
                        scratch.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0);
                        scratch.Apply();
                        File.WriteAllBytes(Path.Combine(folder,frame.ToString("D6")+"-"+n+".jpg"),scratch.EncodeToJPG(93));
                    }
                }
                finally
                {
                    shell.localScale=size;
                    if(!active)shell.gameObject.SetActive(false);
                    RenderTexture.active=prior;
                    if(scratch)UnityEngine.Object.Destroy(scratch);
                }
            }
            File.AppendAllText(file,FormattableString.Invariant($"{frame},{seat},{n},{range:F6},{angle:F2},{ratio:F7},{before:F6},{after:F6},{moved:F7},{trueMoved:F7}\n"));
        }
    }
}
