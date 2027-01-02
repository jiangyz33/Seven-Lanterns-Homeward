using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

// Follow the night entrance without calling a single game menu, damage,
// reward or weapon selection method. ClientSim hands are scripted. The
// actual menu, trigger, shield and damage paths remain the world programs.
public static partial class DawnPlay
{
    public static void FilmHands()
    {
        SessionState.SetBool(Key+".reel",true);
        NightHands();
    }
    public static void NightHands()
    {
        SessionState.SetInt(Key+".night",11);
        Run();
    }
    static int defendedBy,handShots,handHits;
    static float spellGrip;
    static Vector3 AimHand(int index)
    {
        var bodies=view.GetProgramVariable<Transform[]>("roots");
        int kind=NA("kind")[index];
        float lift=kind==0?.8f:kind==1?1.52f:1.27f;
        var spot=bodies[index].position+Vector3.up*lift;
        var h=Eye();
        var axis=Flat(spot-h.position).normalized;
        var hand=h.position+Vector3.down*.24f+axis*.26f+Vector3.Cross(Vector3.up,axis)*.17f;
        var tip=(spot-hand).normalized;
        var laser=Vector3.ProjectOnPlane(Vector3.down,tip).normalized;
        if(laser.sqrMagnitude<.5f)laser=Vector3.right;
        gripRight.SetPositionAndRotation(hand,Quaternion.LookRotation(laser,tip));
        return tip;
    }
    static int ClosestMask()
    {
        var roots=view.GetProgramVariable<Transform[]>("roots");
        var eye=Eye().position;
        int[] life=NA("life");
        int k=-1;
        float nearest=float.PositiveInfinity;
        for(int i=0;i<NI("count");i++)
        {
            if(life[i]<=0||!roots[i].gameObject.activeInHierarchy)continue;
            float r=Vector3.Distance(roots[i].position,eye);
            if(r<nearest){k=i;nearest=r;}
        }
        return k;
    }
    static void NightHandsStep()
    {
        float now=Time.time;
        wait=now;
        if(Time.frameCount<gripFrame)return;
        GripCheck(now-gripStart<48,"night hands timeout");
        GripCheck(!Qb("dead")&&QI("wipe")==nightWipe,"did not survive the trial");
        switch(gripStage)
        {
            case 0:
                GripRestPose();GripBag(1);GripNext(1,.68f);break;
            case 1:
                GripBag(0);
                GripPanelClick(LeftGrip,49);GripNext(2,.13f);break;
            case 2:
                GripCheck(OpenBook()&&BI("page")==0,"night log via inventory");
                GripPanelClick(RightGrip,49,71);
                GripCheck(OpenBook(),"same header bounce must not close log");
                Debug.Log("NIGHT HANDS same key suppressed inside double-tap window");
                GripNext(17,.17f);break;
            case 17:
                if(snapshots==null)GripPhoto("NightLog");
                GripPanelClick(RightGrip,65,71);GripNext(3,.86f);break;
            case 3:
                GripCheck(Afloat()&&!GripPanel().activeSelf&&!GripFlag("drawn"),"spawn with hands free");
                GripRestPose();
                GrabHand(LeftGrip,true);GripNext(4,.27f);break;
            case 4:
                GripHeld(0,true);GrabHand(RightGrip,true);GripNext(5,.17f);break;
            case 5:
                GripHeld(0,true);
                GripCheck(GripFlag("shieldGrip")&&!GripFlag("braced"),"separate shield hand");
                if(NI("phase")!=2)return;
                if(snapshots==null)GripPhoto("NightReady");
                defendedBy=-1;handHits=handShots=0;
                GripNext(6,.08f);break;
            case 6:
            {
                int[] plan=NA("plan");
                double[] start=watch.GetProgramVariable<double[]>("start");
                float[] span=watch.GetProgramVariable<float[]>("span");
                for(int i=0;i<NI("count");i++)
                {
                    if(plan[i]!=5&&plan[i]!=6)continue;
                    float eta=(float)DawnClock.Delta(start[i],Networking.GetServerTimeInSeconds())+span[i];
                    if(eta<.02f||eta>.135f)continue;
                    GripTrigger(RightGrip,true);
                    GripCheck(GripFlag("blocking"),"free-hand trigger did not defend");
                    defendedBy=i;
                    GripNext(7,eta+.12f);return;
                }
                break;
            }
            case 7:
                GripTrigger(RightGrip,false);
                GripCheck(HeroFloat("deflectAt")>gripStart&&(NA("effort")[0]&1)!=0,"parry did not count as a sword strike");
                Debug.Log($"NIGHT HANDS parry={defendedBy} hp={HeroFloat("hp")} remaining={NA("life")[defendedBy]}");
                if(snapshots==null)GripPhoto("NightDeflect");
                GrabHand(RightGrip,false);GrabHand(LeftGrip,false);GripNext(8,.12f);break;
            case 8:
                GripRestPose();
                GripCheck(!GripFlag("drawn")&&!GripFlag("shieldGrip"),"release both");
                GripStick(-1f);GripNext(9,.61f);break;
            case 9:
            {
                GripCheck(GripFlag("selecting"),"night wheel");
                var tile=blade.GetProgramVariable<RectTransform[]>("dialTiles")[2];
                gripRight.rotation=Quaternion.LookRotation(tile.position-gripRight.position,Vector3.up);
                GripNext(10,.19f);break;
            }
            case 10:
                GripStick(0);GripNext(11,.12f);break;
            case 11:
                GripCheck(HeroInt("weapon")==2&&!GripFlag("drawn"),"loan forced onto hand");
                GripRestPose();
                GrabHand(RightGrip,true);GripNext(12,.29f);break;
            case 12:
            {
                GripHeld(2,false);
                if(NI("phase")!=2)
                {
                    if(BI("tallies")==0)return;
                    GripCheck(handHits>=1&&BI("oil")==3&&BI("best")==1&&BI("tallies")==1,"missing first wave credit");
                    GripCheck(PlayerData.GetInt(player,"oar.form0")==1&&PlayerData.GetInt(player,"oar.form2")==1,"split mastery");
                    GrabHand(RightGrip,false);GripBag(1);GripNext(14,.66f);return;
                }
                if(now<HeroFloat("nextAttack")+.025f||now<HeroFloat("brokenTo"))return;
                int k=ClosestMask();
                if(k<0)return;
                AimHand(k);
                gripAttack=HeroFloat("attackAt");
                GripTrigger(RightGrip,true);
                GripCheck(GripFlag("pressing"),"staff trigger was intercepted");
                spellGrip=now+(handHits==0?.72f:.10f);
                GripNext(13,.05f);break;
            }
            case 13:
            {
                int k=ClosestMask();
                if(k<0){GripTrigger(RightGrip,false);GripNext(12,.1f);return;}
                var axis=AimHand(k);
                if(now<spellGrip)return;
                int slot=HeroInt("localShot");
                var expected=gripRight.position+gripRight.rotation*gripTips[2];
                int life=NA("life").Take(NI("count")).Sum();
                GripTrigger(RightGrip,false);
                if(HeroFloat("attackAt")>gripAttack)
                {
                    handShots++;
                    var from=blade.GetProgramVariable<Vector3[]>("launchAt")[slot];
                    var dir=blade.GetProgramVariable<Vector3[]>("departure")[slot];
                    float gap=(expected-from).magnitude,angle=Vector3.Angle(dir,axis);
                    int lost=life-NA("life").Take(NI("count")).Sum();
                    if(lost>0)handHits++;
                    GripCheck(gap<.025f&&Vector3.Dot(dir,axis)>.997f,"off-tip night staff "+gap+" / "+angle);
                    Debug.Log($"NIGHT HANDS shot={handShots} tipGap={gap:F4} axisError={angle:F2} damage={lost} move={HeroInt("move")}");
                    if(handHits==1 && snapshots==null)GripPhoto("NightBolt");
                }
                GripNext(12,.065f);break;
            }
            case 14:
                GripBag(0);GripPanelClick(RightGrip,49);GripNext(15,.15f);break;
            case 15:
                Debug.Log($"NIGHT HANDS switching panels after {now-quest.GetProgramVariable<float>("nextAction")+.22f:F3}s");
                GripPanelClick(LeftGrip,65,71);
                Debug.Log($"NIGHT HANDS exit sent: opened={GripPanel().activeSelf} pick={QI("pick")} trip={Qb("journey")}");
                GripNext(16,.78f);break;
            case 16:
                if(GripPanel().activeSelf&&gripRackIndex==0)
                {
                    gripRackIndex++;
                    Debug.Log("NIGHT HANDS ignored fast click, retrying same ray");
                    GripPanelClick(LeftGrip,65,71);GripNext(16,.62f);return;
                }
                GripCheck(!Afloat()&&!Qb("journey")&&!GripPanel().activeSelf,"return via opposite hand");
                GripCheck(gripRackIndex==0,"required a second click after the menu delay");
                End(true,$"NIGHT HANDS simulated VR left sword, right parry, empty wheel, right staff {handHits}/{handShots}, mastery 1+1, both menu hands");
                break;
        }
    }
}
