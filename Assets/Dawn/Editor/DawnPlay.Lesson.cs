using TMPro;
using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.ClientSim;
using VRC.Udon.Common;

// A real ClientSim rehearsal. Only the tracking poses and input events are
// scripted. The lesson and combat states are read back from the Udon VM.
public static partial class DawnPlay
{
    public static void Lesson()
    {
        SessionState.SetBool(Key+".lesson",true);
        Run();
    }
    static int lessonStep;
    static float lessonStart,lessonHealth;
    static int LStage()=>quest.GetProgramVariable<int>("lesson");
    static float LessonTime()=>quest.GetProgramVariable<float>("lessonHitAt");
    static string Reply()=>quest.GetProgramVariable<TextMeshProUGUI>("note").text;
    static void BeginLesson()
    {
        SessionState.EraseBool(Key+".lesson");
        var tracking=Resources.FindObjectsOfTypeAll<ClientSimDesktopTrackingProvider>()
            .First(t=>t.gameObject.scene.IsValid() && t.isActiveAndEnabled);
        gripLeft=tracking.GetTrackingTransform(VRCPlayerApi.TrackingDataType.LeftHand);
        gripRight=tracking.GetTrackingTransform(VRCPlayerApi.TrackingDataType.RightHand);
        SimulateHands();
        lessonStep=0;lessonStart=Time.time;
        Port(0,0);wait=Time.time+.45f;
    }
    static bool AtCue(float t)
    {
        float left=LessonTime()-Time.time;
        return left>0 && left<t;
    }
    static void LessonStep()
    {
        float now=Time.time;
        wait=now;
        void Require(bool ok,string check)
        {
            if(!ok)throw new Exception("LESSON "+lessonStep+" "+check+" phase="+LStage()+" note="+Reply());
        }
        Require(now-lessonStart<44,"timeout");
        switch(lessonStep)
        {
            case 0:
                Use(46); wait=now+.62f;break;
            case 1:
                Require(LStage()==1 && !GripFlag("drawn"),"wait for grip");
                lessonHealth=HeroFloat("hp");
                GripRestPose();
                PlaceGrip(gripLeft,gripLeft.position,Vector3.right);
                GrabHand(LeftGrip,true);wait=now+.45f;break;
            case 2:
                Require(LStage()==2 && GripFlag("mainLeft"),"left grip");
                GripTrigger(LeftGrip,true);lessonStep=20;wait=now+.1f;return;
            case 20:
                GripTrigger(LeftGrip,false);wait=now+.27f;break;
            case 21:
                Require(LStage()==2 && Reply().Contains("没有命中"),"retry after aiming away");
                var core=quest.GetProgramVariable<Transform>("lessonPost").position+Vector3.up*1.16f;
                gripLeft.rotation=Quaternion.FromToRotation(Vector3.up,(core-gripLeft.position).normalized);
                wait=now+.46f;break;
            case 22:
                lessonStep=2;
                GripTrigger(LeftGrip,true);wait=now+.58f;break;
            case 3:
                int slot=HeroInt("nearSlot");
                var tip=blade.GetProgramVariable<Transform>("hand").TransformPoint(blade.GetProgramVariable<Vector3[]>("tips")[0]);
                GripTrigger(LeftGrip,false);
                var source=blade.GetProgramVariable<Vector3[]>("startPoint")[slot];
                var facing=blade.GetProgramVariable<Quaternion[]>("alignment")[slot]*Vector3.forward;
                Require(HeroInt("move")==5 && (source-tip).magnitude<.001f &&
                    Vector3.Dot(facing,gripLeft.up)>.9999f,"charged sword at tip");
                Debug.Log("DAWN LESSON left-hand charged sword tip error="+(source-tip).magnitude+" angle="+Vector3.Angle(facing,gripLeft.up));
                wait=now+.28f;break;
            case 4:
                Require(LStage()==3 && quest.GetProgramVariable<int>("trainer")==0,"offline target");
                if(!AtCue(.68f))return;
                Photo("LessonDodge");wait=LessonTime()+.25f;break;
            case 5:
                Require(LStage()==3 && Reply().Contains("没闪过") && HeroFloat("hp")==lessonHealth,"safe miss");
                Debug.Log("DAWN LESSON missed safely "+Reply());break;
            case 6:
                if(!AtCue(.155f))return;
                Button("_inputJump",true);Button("_inputJump",false);
                Require(HeroInt("steps")==1,"spent dodge");wait=LessonTime()+.23f;break;
            case 7:
                Require(LStage()==4,"dodge");
                if(!AtCue(.75f))return;
                GripTrigger(RightGrip,true);wait=now+.25f;break;
            case 8:
                Require(GripFlag("blocking"),"sustained guard");
                Require(quest.GetProgramVariable<TextMeshProUGUI>("prompt").text.Contains("格挡中"),"guard cue");
                Photo("LessonGuard");wait=LessonTime()+.23f;break;
            case 9:
                Require(LStage()==5 && HeroFloat("shield")<100,"early guard");
                GripTrigger(RightGrip,false);break;
            case 10:
                if(!AtCue(.69f))return;
                GripTrigger(RightGrip,true);wait=LessonTime()+.25f;break;
            case 11:
                Require(LStage()==5 && Reply().Contains("太早"),"early retry");
                Debug.Log("DAWN LESSON early feedback "+Reply());
                GripTrigger(RightGrip,false);break;
            case 12:
                if(!AtCue(.112f))return;
                GripTrigger(RightGrip,true);wait=LessonTime()+.23f;break;
            case 13:
                Require(LStage()==6 && HeroFloat("hp")==lessonHealth && HeroInt("riposte")==3,"parry");
                GripTrigger(RightGrip,false);Photo("LessonComplete");Use(46);wait=now+.54f;break;
            case 14:
                Require(LStage()==2,"repeat");
                GrabHand(LeftGrip,false);Use(47);wait=now+.6f;break;
            case 15:
                Require(LStage()==0 && LessonTime()==0 && !quest.GetProgramVariable<bool>("training") &&
                    !quest.GetProgramVariable<bool>("playing") && player.GetPosition().magnitude<.45f,"leave");
                End(true,"LESSON left hand, actual hit, missed and successful dodge, block, early guard, parry, restart, exit");return;
        }
        Debug.Log("DAWN LESSON action "+lessonStep+" stage "+LStage()+" note="+Reply());
        lessonStep++;
    }
}
