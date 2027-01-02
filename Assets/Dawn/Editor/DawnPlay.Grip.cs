using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.ClientSim;
using VRC.SDKBase;
using VRC.Udon.Common;

public static partial class DawnPlay
{
    // A disposable ClientSim scene with scripted controller poses. Enter the
    // VR input branches on desktop, then drive the real Udon input handlers.
    // No writes to weapon, grip, animation, aim, cooldown or combat state.
    public static void Grip()
    {
        SessionState.SetBool(Key+".grip",true);
        Run();
    }

    const HandType LeftGrip=HandType.LEFT,RightGrip=HandType.RIGHT;
    static Transform gripLeft,gripRight,gripModel;
    static Transform[] gripRack;
    static Vector3[] gripTips;
    static float gripStart,gripAttack;
    static int gripStage,gripFrame,gripRackIndex,gripSlot;
    static bool GripFlag(string name)=>blade.GetProgramVariable<bool>(name);
    static void GrabHand(HandType hand,bool down)=>blade.RunInputEvent("_inputGrab",new UdonInputEventArgs(down,hand));
    static void GripTrigger(HandType hand,bool down)=>blade.RunInputEvent("_inputUse",new UdonInputEventArgs(down,hand));
    static void GripStick(float axis)=>blade.RunInputEvent("_inputLookVertical",new UdonInputEventArgs(axis,RightGrip));
    static void GripCheck(bool ok,string message)
    {
        if(ok)return;
        throw new InvalidOperationException($"GRIP stage={gripStage} {message} weapon={HeroInt("weapon")} drawn={GripFlag("drawn")} left={GripFlag("mainLeft")} shield={GripFlag("shieldGrip")} braced={GripFlag("braced")} wheel={GripFlag("selecting")}");
    }
    static void SimulateHands()
    {
        blade.SetProgramVariable("vr",true);
        quest.SetProgramVariable("vr",true);
        quest.GetProgramVariable<GameObject>("desktop").SetActive(false);
        quest.GetProgramVariable<Transform>("hud").localScale=Vector3.one*.00123f;
        quest.GetProgramVariable<Transform>("wrist").gameObject.SetActive(true);
    }
    static void BeginGrip()
    {
        SessionState.EraseBool(Key+".grip");
        var provider=Resources.FindObjectsOfTypeAll<ClientSimDesktopTrackingProvider>()
            .FirstOrDefault(p=>p.gameObject.scene.IsValid() && p.isActiveAndEnabled);
        Assert(provider,"GRIP missing ClientSim tracking provider");
        gripLeft=provider.GetTrackingTransform(VRCPlayerApi.TrackingDataType.LeftHand);
        gripRight=provider.GetTrackingTransform(VRCPlayerApi.TrackingDataType.RightHand);
        gripModel=blade.GetProgramVariable<Transform>("hand");
        gripRack=blade.GetProgramVariable<Transform[]>("rack");
        gripTips=blade.GetProgramVariable<Vector3[]>("tips");
        Assert(gripLeft && gripRight && gripLeft!=gripRight && gripModel,"GRIP missing controller transforms");
        Assert(gripRack!=null && gripRack.Length==3 && gripRack.All(p=>p) &&
               gripTips!=null && gripTips.Length==31,"GRIP rack or tip bindings");
        Assert(Symbols(blade).Contains("vr") && Symbols(quest).Contains("vr"),"GRIP VR input switches");
        SimulateHands();
        gripStage=gripRackIndex=0;
        gripStart=Time.time;
        Debug.Log("DAWN GRIP BEGIN ClientSim desktop tracking, simulated VR hands, Udon Grab/Use/LookVertical");
        Port(0,-1.8f);
        GripNext(0,.46f);
    }

    static void GripNext(int stage,float delay=.11f)
    {
        gripStage=stage;
        gripFrame=Time.frameCount+2;
        wait=Time.time+delay;
    }
    static void PlaceGrip(Transform controller,Vector3 pos,Vector3 axis)
    {
        // The model points along the handle's +Y. Deliberately make the
        // controller laser (+Z) perpendicular to it to expose axis mixups.
        controller.SetPositionAndRotation(pos,Quaternion.LookRotation(Vector3.down,axis));
    }
    static void GripRestPose()
    {
        var eye=Eye().position;
        PlaceGrip(gripRight,eye+new Vector3(.25f,-.20f,.49f),Vector3.forward);
        PlaceGrip(gripLeft,eye+new Vector3(-.31f,-.24f,.47f),Vector3.forward);
    }
    static void GripHeld(int weapon,bool left)
    {
        GripCheck(GripFlag("drawn") && GripFlag("mainLeft")==left &&
            HeroInt("weapon")==weapon && !GripFlag("selecting"),"unexpected equip state");
        GripCheck(gripModel.gameObject.activeInHierarchy,"missing visible weapon");
        var p=player.GetTrackingData(left?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand);
        GripCheck(Vector3.Distance(gripModel.position,p.position)<.035f,"model detached from hand");
    }
    static void GripShotStart(bool staff,bool left,Vector3 axis)
    {
        GripHeld(staff?2:0,left);
        GripCheck(Vector3.Dot(gripModel.up,axis)>.997f,"wrong aim axis "+gripModel.up);
        GripCheck(!quest.GetProgramVariable<GameObject>("menu").activeSelf,"menu consumed attack");
        gripSlot=HeroInt(staff?"localShot":"nearSlot");
        gripAttack=HeroFloat("attackAt");
        GripCheck(Time.time>=HeroFloat("nextAttack"),"unexpected cooldown before trigger");
        GripTrigger(left?LeftGrip:RightGrip,true);
        GripCheck(GripFlag("pressing"),"trigger down did not start attack");
    }
    static void GripShotEnd(bool staff,bool left,Vector3 axis,bool charged=false)
    {
        var tip=gripModel.TransformPoint(gripTips[staff?29:28]);
        var aim=blade.GetProgramVariable<Transform>("aimPoint");
        float aimGap=Vector3.Cross(aim.position-tip,axis).magnitude;
        GripCheck(aim.gameObject.activeInHierarchy && Vector3.Dot(aim.forward,axis)>.997f &&
            Vector3.Dot(aim.position-tip,axis)>0 && aimGap<.025f,"aim bead off weapon axis "+aimGap);
        if(staff && charged)GripPhoto("Staff");
        if(!staff && left)GripPhoto("Blade");
        GripTrigger(left?LeftGrip:RightGrip,false);
        GripCheck(HeroFloat("attackAt")>gripAttack && !GripFlag("pressing"),"no attack on release");
        GripCheck(charged==(HeroInt("move")==5),"unexpected move "+HeroInt("move"));
        GripCheck(HeroInt(staff?"localShot":"nearSlot")==1-gripSlot,"missing local effect");
        var source=blade.GetProgramVariable<Vector3[]>(staff?"launchAt":"startPoint")[gripSlot];
        Vector3 direction=staff?blade.GetProgramVariable<Vector3[]>("trajectory")[gripSlot].normalized:
            blade.GetProgramVariable<Quaternion[]>("alignment")[gripSlot]*Vector3.forward;
        float gap=Vector3.Distance(source,tip),angle=Vector3.Angle(direction,axis);
        string report=$"weapon={HeroInt("weapon")} side={(left?"L":"R")} braced={GripFlag("braced")} charged={charged} source={source:F3} tip={tip:F3} axis={direction:F3} gap={gap:F4} aimGap={aimGap:F4} angle={angle:F2}";
        GripCheck(gap<.025f && Vector3.Dot(direction,axis)>.997f,"tip or trajectory "+report);
        Debug.Log("DAWN GRIP ATTACK "+report);
    }
    static void GripPhoto(string tag)
    {
        if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)Photo("Grip"+tag);
    }
    static Vector3 gripFrozen,gripBlank,gripBeforeStep,gripStepDir;
    static Quaternion gripFrozenTurn;
    static bool gripWasStill;
    static GameObject GripPanel()=>quest.GetProgramVariable<GameObject>("menu");
    static void GripBag(float axis)=>quest.RunInputEvent("_inputLookVertical",new UdonInputEventArgs(axis,RightGrip));
    static void GripPanelClick(HandType side,int code,int menu=13)
    {
        var panel=GripPanel();
        GripCheck(panel.activeSelf && QI("pick")==menu,"expected panel "+menu);
        GripRestPose();
        Transform controller=side==LeftGrip?gripLeft:gripRight;
        Vector3 target;
        if(code<0)
        {
            // The ledger above the button grid is visible but not clickable.
            target=panel.transform.TransformPoint(new Vector3(side==LeftGrip?-.12f:.12f,.19f,0));
            gripBlank=target;
        }
        else
        {
            int index=Array.IndexOf(quest.GetProgramVariable<int[]>("codes"),code,QI("panelFirst"));
            GripCheck(index>=0,"no panel button "+code);
            var button=quest.GetProgramVariable<Collider[]>("targets")[index];
            GripCheck(button.gameObject.activeInHierarchy && button.transform.IsChildOf(panel.transform),"hidden button "+code);
            target=button.transform.position;
        }
        controller.rotation=Quaternion.LookRotation(target-controller.position,Vector3.up);
        GripTrigger(side,true);GripTrigger(side,false);
    }
    static void CheckGripBlank(bool left)
    {
        var dot=quest.GetProgramVariable<Transform>("pointer");
        GripCheck(GripPanel().activeSelf && QI("aimed")==-1 && quest.GetProgramVariable<bool>("menuLeft")==left &&
            dot.gameObject.activeInHierarchy && Vector3.Distance(dot.position,gripBlank)<.018f,
            "blank click closed bag or lost "+(left?"left":"right")+" cursor");
        GripCheck(!GripFlag("pressing") && !GripFlag("blocking") && !GripFlag("heldUse"),"UI leaked into combat");
    }
    static void GripStep()
    {
        if(Time.frameCount<gripFrame){wait=Time.time;return;}
        GripCheck(GripFlag("vr") && quest.GetProgramVariable<bool>("vr"),"VR mode lost");
        switch(gripStage)
        {
            case 0:
                GripRestPose();GripNext(1);break;
            case 1:
                GrabHand(RightGrip,true);GripNext(2,.58f);break;
            case 2:
                GripHeld(0,false);
                GrabHand(LeftGrip,true);GripNext(3);break;
            case 3:
                GripHeld(0,false);
                GripCheck(GripFlag("shieldGrip") && !GripFlag("braced"),"distant grip did not take shield");
                var shield=blade.GetProgramVariable<Transform>("buckler");
                GripCheck(shield.gameObject.activeInHierarchy &&
                    Vector3.Distance(shield.position,gripLeft.position)<.035f,"shield not on free hand");
                GripPhoto("Guard");
                GrabHand(LeftGrip,false);GripNext(4);break;
            case 4:
                GripCheck(!GripFlag("shieldGrip") && !blade.GetProgramVariable<Transform>("buckler").gameObject.activeSelf,"shield did not release");
                GripShotStart(false,false,Vector3.forward);GripNext(5,.08f);break;
            case 5:
                GripShotEnd(false,false,Vector3.forward);GripNext(6,.56f);break;
            case 6:
                PlaceGrip(gripLeft,gripRight.position+Vector3.left*.08f,Vector3.forward);
                GripNext(7);break;
            case 7:
                GrabHand(LeftGrip,true);GripNext(8);break;
            case 8:
                GrabHand(RightGrip,false);GripNext(9,.21f);break;
            case 9:
                GripHeld(0,true);
                GripCheck(!GripFlag("shieldGrip"),"handoff left a shield");
                PlaceGrip(gripRight,Eye().position+new Vector3(.32f,-.43f,.28f),Vector3.forward);
                PlaceGrip(gripLeft,Eye().position+new Vector3(-.35f,-.15f,.72f),Vector3.right);
                GripNext(10,.24f);break;
            case 10:
                GripShotStart(false,true,Vector3.right);GripNext(11,.08f);break;
            case 11:
                GripShotEnd(false,true,Vector3.right);GripNext(12,.59f);break;
            case 12:
                gripAttack=HeroFloat("attackAt");
                GripTrigger(LeftGrip,true);GripNext(13,.14f);break;
            case 13:
                GripCheck(GripFlag("pressing"),"missing held trigger before drop");
                GrabHand(LeftGrip,false);GripNext(14);break;
            case 14:
                GripCheck(!GripFlag("pressing") && !GripFlag("queued"),"drop left attack armed");
                GripCheck(!GripFlag("drawn") && gripModel.gameObject.activeInHierarchy,"missing loose weapon before recall");
                GripTrigger(LeftGrip,false);GripNext(15,1.38f);break;
            case 15:
                GripCheck(!GripFlag("drawn") && !gripModel.gameObject.activeSelf &&
                    HeroFloat("attackAt")==gripAttack,"released weapon not recalled or fired after drop");
                Debug.Log("DAWN GRIP HANDS PASS hold, separate shield, transfer, cancellation, recall");
                GripNext(16);break;
            case 16:
                var rack=gripRack[gripRackIndex].position;
                Port(rack.x+.69f,rack.z-.30f);GripNext(17,.34f);break;
            case 17:
                GripRestPose();
                PlaceGrip(gripRight,gripRack[gripRackIndex].position+Vector3.back*.05f,Vector3.forward);
                GripNext(18);break;
            case 18:
                GrabHand(RightGrip,true);GripNext(19,.27f);break;
            case 19:
                int expected=gripRackIndex==0?4:gripRackIndex==1?0:2;
                GripHeld(expected,false);
                Debug.Log($"DAWN GRIP RACK slot={gripRackIndex} weapon={expected} distance={Vector3.Distance(gripRight.position,gripRack[gripRackIndex].position):F3}");
                if(++gripRackIndex<3){
                    GrabHand(RightGrip,false);GripNext(16,1.38f);break;
                }
                Port(0,-1.8f);GripNext(20,.42f);break;
            case 20:
                GripRestPose();GripNext(21,.24f);break;
            case 21:
                GripShotStart(true,false,Vector3.forward);GripNext(22,.08f);break;
            case 22:
                GripShotEnd(true,false,Vector3.forward);
                PlaceGrip(gripLeft,gripRight.position+gripModel.up*.34f,Vector3.forward);
                GripNext(23);break;
            case 23:
                GrabHand(LeftGrip,true);GripNext(24,.14f);break;
            case 24:
                GripCheck(GripFlag("braced") && !GripFlag("shieldGrip"),"staff not braced");
                PlaceGrip(gripLeft,gripRight.position+Vector3.left*.36f,Vector3.forward);
                GripNext(25,.39f);break;
            case 25:
                GripCheck(GripFlag("braced"),"brace lost on turn");
                GripCheck(!quest.GetProgramVariable<Transform>("wrist").gameObject.activeSelf,"wrist in firing line");
                GripShotStart(true,false,Vector3.left);GripNext(26,.59f);break;
            case 26:
                GripShotEnd(true,false,Vector3.left,true);
                GrabHand(LeftGrip,false);GripNext(27,.20f);break;
            case 27:
                GripHeld(2,false);
                GripCheck(!GripFlag("braced") && !GripFlag("shieldGrip"),"support hand still latched");
                GripStick(-1f);GripNext(28,.59f);break;
            case 28:
                GripCheck(GripFlag("selecting"),"stick did not open wheel");
                var sword=blade.GetProgramVariable<RectTransform[]>("dialTiles")[0];
                gripRight.rotation=Quaternion.LookRotation(sword.position-gripRight.position,Vector3.up);
                GripNext(29,.17f);break;
            case 29:
                GripCheck(HeroInt("hover")==0,"wheel not pointing to sword");
                GripStick(0f);GripNext(30,.19f);break;
            case 30:
                GripHeld(0,false);
                GrabHand(RightGrip,false);
                GripNext(31,.1f);break;
            case 31:
                // An empty-handed wheel choice must not lock an item to either hand.
                GripStick(-1f);GripNext(32,.57f);break;
            case 32:
                GripCheck(GripFlag("selecting"),"bare handed menu");
                var staff=blade.GetProgramVariable<RectTransform[]>("dialTiles")[2];
                gripRight.rotation=Quaternion.LookRotation(staff.position-gripRight.position,Vector3.up);
                GripNext(33,.15f);break;
            case 33:
                GripStick(0f);GripNext(34,.16f);break;
            case 34:
                GripCheck(!GripFlag("drawn") && !GripFlag("selecting") && HeroInt("weapon")==2,"menu forcibly equipped");
                GripRestPose();GrabHand(LeftGrip,true);GripNext(35,.28f);break;
            case 35:
                GripHeld(2,true);
                GrabHand(RightGrip,true);GripNext(36,.20f);break;
            case 36:
                GrabHand(LeftGrip,false);GripNext(37,.12f);break;
            case 37:
                GripCheck(!GripFlag("drawn") && GripFlag("shieldGrip") && blade.GetProgramVariable<Transform>("buckler").gameObject.activeInHierarchy,"independent shield after sword release");
                GrabHand(RightGrip,false);
                // Catch the suspended staff above its old grip with the other
                // controller turned around, before its 1.25 s recall timer.
                gripFrozen=gripModel.position;gripFrozenTurn=gripModel.rotation;
                gripRight.SetPositionAndRotation(gripFrozen+gripModel.up*.19f,
                    gripFrozenTurn*Quaternion.AngleAxis(135f,Vector3.forward));
                GripNext(38);break;
            case 38:
                GripCheck(gripModel.gameObject.activeInHierarchy && Time.time<HeroFloat("looseUntil") &&
                    Vector3.Distance(gripModel.position,gripFrozen)<.015f,"staff did not hover");
                GrabHand(RightGrip,true);GripNext(39,.18f);break;
            case 39:
                var correction=blade.GetProgramVariable<Quaternion>("gripOffset");
                GripCheck(GripFlag("drawn") && !GripFlag("mainLeft") && !GripFlag("shieldGrip") &&
                    Mathf.Abs(HeroFloat("gripSlide")-.19f)<.015f &&
                    Quaternion.Angle(gripRight.rotation*correction,gripFrozenTurn)<1f &&
                    Quaternion.Angle(gripFrozenTurn,gripModel.rotation)<1f &&
                    Vector3.Distance(gripModel.position,gripFrozen)<.025f,"regrip changed the staff pose");
                gripRight.rotation=Quaternion.AngleAxis(28f,Vector3.up)*gripRight.rotation;
                GripNext(40,.19f);break;
            case 40:
                var expectedTurn=Quaternion.AngleAxis(28f,Vector3.up)*gripFrozenTurn;
                var staffTip=gripModel.TransformPoint(gripTips[29]);
                var aimDir=blade.GetProgramVariable<Vector3>("pointDir");
                var aimFrom=blade.GetProgramVariable<Vector3>("pointFrom");
                GripCheck(Quaternion.Angle(gripModel.rotation,expectedTurn)<1f &&
                    Vector3.Distance(gripModel.position+gripModel.up*.19f,gripRight.position)<.025f &&
                    Vector3.Dot(aimDir,expectedTurn*Vector3.up)>.998f &&
                    Vector3.Cross(staffTip-aimFrom,aimDir).magnitude<.025f,"regripped staff tip or sight axis");
                Debug.Log($"DAWN GRIP REGRIP PASS slide={HeroFloat("gripSlide"):F3} angle={Quaternion.Angle(gripRight.rotation,gripModel.rotation):F1} tip={staffTip:F3}");
                gripWasStill=GripFlag("stillEvade");
                GripBag(1f);GripNext(41,.65f);break;
            case 41:
                GripBag(0f);GripPanelClick(LeftGrip,-1);GripNext(42,.15f);break;
            case 42:
                CheckGripBlank(true);GripPanelClick(RightGrip,-1);GripNext(43,.15f);break;
            case 43:
                CheckGripBlank(false);GripPhoto("Panel");GripPanelClick(RightGrip,70);GripNext(44,.30f);break;
            case 44:
                GripCheck(GripFlag("stillEvade")!=gripWasStill,"step option ignored");
                GripPanelClick(LeftGrip,70);GripNext(45,.30f);break;
            case 45:
                GripCheck(GripFlag("stillEvade")==gripWasStill,"step option not restored");
                GripPanelClick(LeftGrip,69);GripNext(46,.28f);break;
            case 46:
                GripHeld(2,false);
                GripCheck(!GripPanel().activeSelf && Mathf.Abs(HeroFloat("gripSlide"))<.001f &&
                    Quaternion.Angle(blade.GetProgramVariable<Quaternion>("gripOffset"),Quaternion.identity)<.1f &&
                    Quaternion.Angle(gripModel.rotation,gripRight.rotation)<1f,"recenter button");
                Debug.Log("DAWN GRIP PANEL PASS both blank cursors, step toggle and restore, grip recentered");
                GrabHand(RightGrip,false);Port(-6,1);GripNext(47,.42f);break;
            case 47:
                GripRestPose();Use(10);GripNext(48,.86f);break;
            case 48:
                GripCheck(quest.GetProgramVariable<bool>("training") && player.IsPlayerGrounded() &&
                    Vector3.Distance(player.GetPosition(),new Vector3(-11,0,1.8f))<.4f,"not grounded at training start");
                gripBeforeStep=player.GetPosition();
                gripStepDir=Quaternion.Euler(0,player.GetRotation().eulerAngles.y,0)*Vector3.right;
                blade.RunInputEvent("_inputMoveHorizontal",new UdonInputEventArgs(1f,LeftGrip));
                Button("_inputJump",true);Button("_inputJump",false);
                blade.RunInputEvent("_inputMoveHorizontal",new UdonInputEventArgs(0f,LeftGrip));
                GripCheck(HeroInt("steps")==1 && GripFlag("stepping")!=gripWasStill,"directional step input");
                GripNext(49,.44f);break;
            case 49:
                var movement=player.GetPosition()-gripBeforeStep;
                float travel=Vector3.Dot(gripStepDir,movement);
                GripCheck(!GripFlag("stepping") && (gripWasStill?movement.magnitude<.08f:
                    travel>.68f && travel<1.08f && (movement-travel*gripStepDir).magnitude<.12f),
                    "unexpected training step "+movement);
                Debug.Log($"DAWN GRIP STEP PASS still={gripWasStill} displacement={movement:F3} forwardAlongInput={travel:F3}");
                End(true,$"GRIP simulated VR, four attacks, shield, handoff, recall, three rack grips, brace, stick wheel seconds={Time.time-gripStart:F2}");
                break;
            default:throw new InvalidOperationException("Bad grip test stage");
        }
    }
}
