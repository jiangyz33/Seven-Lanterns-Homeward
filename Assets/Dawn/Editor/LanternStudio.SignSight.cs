using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

// The reported eighth-wave line of sight runs through a floating sign.
// Rehearse every possible answer at that location, including controls for
// walls, dead or off-axis masks and the other dock. No checkpoint is saved.
internal static partial class LanternStudio
{
    public static void SignSight()
    {
        var w=Open().watch;
        var pick=typeof(NightWatch).GetMethod("AimedBeacon",BindingFlags.Instance|BindingFlags.NonPublic);
        V receiver=new V(1263.02f,0,16.08f);
        V from=new V(1257.84f,1.755f,11.14f);
        w.stage=8;w.squad=0;w.focus=w.pier;w.count=3;w.champion=-1;
        w.kind[2]=2;w.life[0]=0;w.life[1]=0;w.life[2]=11;
        Transform t=w.view.roots[2];
        t.position=receiver;
        V center=w.Center(2);
        V ray=(center-from).normalized;
        int Hit(V dir,float reach=16,int zone=3)=>(int)pick.Invoke(w,new object[]{from,dir,reach,zone});
        int checks=0,intercept=0,through=0,correct=0,misread=0;
        void Require(bool ok,string why)
        {
            if(!ok)throw new InvalidDataException("Rune priority "+why+" seed="+w.seed);
            checks++;
        }
        float offset=V.Cross(ray,w.Beacon(1)-from).magnitude;
        Require(offset>.75f && offset<.80f,"scene coordinates");
        Require(!Physics.Linecast(from,center,1,QueryTriggerInteraction.Ignore),"clear test lane");
        for(int seed=0;seed<33;seed++)
        {
            // On this first pack every combination repeats after 33 seeds.
            w.seed=seed;
            t.position=receiver;w.life[2]=11;
            bool right=w.Rune(1)==w.Answer();
            int choice=Hit(ray);
            if(right){
                Require(choice==1,"correct sign in front");
                correct++;
            }
            else if(choice==-1)through++;
            else intercept++;
            t.position=receiver+new V(3,0,0);
            Require(Hit(ray)==1,"unrelated mask");
            t.position=receiver;
            Require(Hit(ray,6)==1,"mask beyond range");
            w.life[2]=0;
            Require(Hit(ray)==1,"no enemy behind mark");
            for(int j=0;j<3;j++)
                if(Hit((w.Beacon(j)-from).normalized)!=j)misread++;else checks++;
            w.life[2]=11;
            t.position=from+ray*3.2f-V.up*w.Height(2);
            Require(Hit(ray)==-1,"mask in front");
            t.position=receiver;
        }
        var test=new GameObject("Trial wall");
        try
        {
            var box=test.AddComponent<BoxCollider>();
            box.size=V.one*.38f;
            test.transform.position=from+ray*6.37f;
            Physics.SyncTransforms();
            Require(Physics.Linecast(from,center,1,QueryTriggerInteraction.Ignore),"wall on ray");
            for(int seed=0;seed<33;seed++){w.seed=seed;Require(Hit(ray)==1,"enemy behind wall");}
        }
        finally{UnityEngine.Object.DestroyImmediate(test);Physics.SyncTransforms();}
        w.stage=2;w.seed=1;
        V toward=(w.Beacon(0)-from).normalized;
        w.life[2]=0;
        Require(Hit(toward,16,1)==0,"maple lamp");
        t.position=from+toward*3.2f-V.up*w.Height(2);w.life[2]=9;
        Require(Hit(toward,16,1)==-1,"maple lamp, mask in front");
        Debug.Log(FormattableString.Invariant($"SCULPT SIGN TEST controls={checks} offset={offset:F4} correct={correct} through={through} blocked={intercept} wrongSymbols={misread}"));
        Require(intercept==0 && correct==11 && through==22 && misread==0,"aligned target and exact symbols");
        Debug.Log("SCULPT SIGN PASS 33 layouts, clear line of sight, optional rune, wall and range controls");
    }
}
