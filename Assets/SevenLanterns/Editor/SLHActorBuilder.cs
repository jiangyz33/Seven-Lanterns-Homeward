#if UNITY_EDITOR
using UnityEngine;
using VRC.SDK3.Components;

public static partial class SevenLanternsWorldBuilder
{
    private static void BuildLocalEquipment()
    {
        Transform pickupRoot=Group(persistent.transform,"LocalPhysicalWeapon",new Vector3(.5f,1,-17));
        SetLayer(pickupRoot,13); // VRChat Pickup layer; combat line tests only include Default.
        Rigidbody body=pickupRoot.gameObject.AddComponent<Rigidbody>(); body.isKinematic=true; body.useGravity=false;
        BoxCollider grip=pickupRoot.gameObject.AddComponent<BoxCollider>(); grip.size=new Vector3(.16f,.22f,.16f); grip.isTrigger=false;
        VRCPickup pickup=pickupRoot.gameObject.AddComponent<VRCPickup>();
        pickup.pickupable=true; pickup.proximity=1.5f;
        pickup.InteractionText="拿起武器 / Pick up"; pickup.UseText="轻按攻击 / 按住蓄力";
        weapon=Proxy<SLHWeapon>(pickupRoot.gameObject); weapon.player=player; weapon.pickup=pickup;
        weapon.bladeTip=Group(pickupRoot,"BladeTip",new Vector3(0,0,1.05f));
        weapon.swingSpeed=1.1f; weapon.swingDistance=.12f;
        GameObject[] models=new GameObject[8];
        for(int w=0;w<8;w++)
        {
            Transform m=Group(pickupRoot,"WeaponModel_"+w+"_"+WeaponNames[w]); BuildWeaponModel(m,w,1f);
            SetLayer(m,2); models[w]=m.gameObject; models[w].SetActive(w==0);
        }
        Required(weapon,"weaponModels",models);
        Transform shield=Group(pickupRoot,"RoundShield",new Vector3(-.22f,.05f,-.08f));
        Part(shield,"ShieldDisk","Column",Vector3.zero,new Vector3(.48f,.09f,.48f),green,false,new Vector3(90,0,0));
        Part(shield,"ShieldRim","Ring",new Vector3(0,0,-.055f),new Vector3(.51f,.7f,.51f),gold,false,new Vector3(90,0,0));
        Part(shield,"ShieldBoss","Orb",new Vector3(0,0,-.11f),Vector3.one*.15f,gold);
        SetLayer(shield,2); Required(weapon,"shieldModel",shield.gameObject);
        Required(weapon,"attackBeam",MakeTrail(pickupRoot,"AttackBeam",gold,.035f));
        ParticleSystem effect=Group(pickupRoot,"SkillEffect").gameObject.AddComponent<ParticleSystem>();
        var main=effect.main; main.playOnAwake=false; main.duration=.4f; main.startLifetime=.3f; main.startSpeed=.8f;
        main.startSize=.065f; main.startColor=new Color(1,.8f,.3f); main.maxParticles=18; main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=effect.emission; emission.rateOverTime=0; emission.SetBursts(new[]{new ParticleSystem.Burst(0,12)});
        var shape=effect.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=25f; shape.radius=.15f;
        ParticleSystemRenderer pr=effect.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial=glow;
        pr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows=false;
        effect.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear); Required(weapon,"skillEffect",effect);
        player.weapon=weapon;
        // Player's Recall uses this only outside a registered chapter; during adventure it recalls by the local hand.
        player.weaponHome=Group(persistent.transform,"WeaponHome_Camp",new Vector3(.5f,1,-17));
        Transform hud=Group(persistent.transform,"LocalHUD_HeadFollow"); hud.localScale=Vector3.one*.22f;
        player.hudRoot=hud;
        player.hudText=Label(hud,"HealthFocusLoadout",new Vector3(0,0,0),"生命 100 / 100　专注100\n治疗瓶2　快捷位1/2/3\nJ攻击 K技能 L格挡 H治疗\nQ/E切换 F召回 R持续救援",5.2f,1.55f,25);
        player.objectiveText=Label(hud,"CurrentObjective",new Vector3(0,-1.23f,0),"加入队伍后开始归途",5.2f,.8f,25);
        player.partyText=Label(hud,"PartyAndMessages",new Vector3(0,-2.55f,0),"等待存档恢复",5.2f,1.7f,24);
        Transform[] remoteRoots=new Transform[4]; GameObject[] remoteModels=new GameObject[32];
        for(int slot=0;slot<4;slot++)
        {
            Transform root=Group(persistent.transform,"RemoteWeapon_"+slot); remoteRoots[slot]=root;
            for(int w=0;w<8;w++)
            {
                Transform m=Group(root,"RemoteModel_"+w); BuildWeaponModel(m,w,1f); remoteModels[slot*8+w]=m.gameObject; m.gameObject.SetActive(w==0);
            }
            SetLayer(root,2); root.gameObject.SetActive(false);
        }
        player.remoteWeaponRoots=remoteRoots; player.remoteWeaponModels=remoteModels;
    }

    private static void BuildWeaponModel(Transform parent,int w,float scale)
    {
        parent.localScale=Vector3.one*scale;
        Material accent=w==0?white:SLHGeneratedArt.Material("Chapter"+w+"_Accent",RegionColors[w],.12f);
        // Grip at origin; weapon points along local+Z, matching hand tracking and desktop aiming.
        if(w==0||w==1)
        {
            Part(parent,"SwordGrip","Column",new Vector3(0,0,-.12f),new Vector3(.09f,.28f,.09f),wood,false,new Vector3(90,0,0));
            Box(parent,"SwordGuard",new Vector3(0,0,.06f),new Vector3(.32f,.06f,.08f),gold,false);
            Part(parent,"SwordBlade","Crystal",new Vector3(0,0,.55f),new Vector3(w==1?.18f:.13f,.055f,.92f),accent,false,new Vector3(90,0,0));
            if(w==1) for(int s=-1;s<=1;s+=2) Part(parent,"SproutLeaf","Crystal",new Vector3(s*.1f,0,.22f),new Vector3(.18f,.045f,.35f),green,false,new Vector3(0,s*30,0));
        }
        else if(w==2)
        {
            Part(parent,"ReturningRingBlade","Ring",new Vector3(0,0,.3f),new Vector3(.64f,.5f,.64f),gold);
            for(int i=0;i<3;i++) Part(parent,"WindBlade","Crystal",new Vector3(Mathf.Sin(i*2.0944f)*.31f,0,.3f+Mathf.Cos(i*2.0944f)*.31f),new Vector3(.2f,.06f,.32f),accent,false,new Vector3(0,i*120,0));
        }
        else if(w==3||w==6)
        {
            Part(parent,"LongShaft","Column",new Vector3(0,0,.35f),new Vector3(.08f,1.8f,.08f),w==3?wood:gold,false,new Vector3(90,0,0));
            Part(parent,w==3?"TideCrystal":"LightningSpearHead","Crystal",new Vector3(0,0,1.3f),new Vector3(w==3?.3f:.2f,.1f,w==3?.4f:.65f),accent,false,new Vector3(90,0,0));
            if(w==3) Part(parent,"TideCrown","Ring",new Vector3(0,0,1.1f),new Vector3(.42f,.5f,.42f),gold,false,new Vector3(90,0,0));
            if(w==6) for(int s=-1;s<=1;s+=2) Box(parent,"ConductorFork",new Vector3(s*.14f,0,1.08f),new Vector3(.05f,.05f,.4f),gold,false);
        }
        else if(w==4)
        {
            Part(parent,"HammerHaft","Column",new Vector3(0,0,.3f),new Vector3(.12f,1.15f,.12f),wood,false,new Vector3(90,0,0));
            Box(parent,"MassiveHammerHead",new Vector3(0,0,.86f),new Vector3(.72f,.38f,.35f),gold,false);
            for(int s=-1;s<=1;s+=2) Box(parent,"HammerFace",new Vector3(s*.37f,0,.86f),new Vector3(.06f,.42f,.39f),accent,false);
        }
        else if(w==5)
        {
            Part(parent,"MoonBowLimbs","Bow",new Vector3(0,0,.3f),new Vector3(.7f,.7f,1.5f),gold,false,new Vector3(0,0,90));
            Box(parent,"BowString",new Vector3(.09f,0,.3f),new Vector3(.025f,.025f,1.3f),white,false);
            Box(parent,"EnergyArrow",new Vector3(0,0,.6f),new Vector3(.035f,.035f,.9f),accent,false);
            Part(parent,"ArrowPoint","Crystal",new Vector3(0,0,1.08f),new Vector3(.12f,.12f,.2f),white,false,new Vector3(90,0,0));
        }
        else
        {
            Part(parent,"LanternHandle","Ring",new Vector3(0,.15f,.05f),new Vector3(.34f,.5f,.34f),gold,false,new Vector3(90,0,0));
            Part(parent,"LanternBody","HexColumn",new Vector3(0,-.16f,.12f),new Vector3(.36f,.48f,.36f),accent);
            Part(parent,"HomefireCore","Crystal",new Vector3(0,-.16f,.12f),new Vector3(.2f,.38f,.2f),glow);
            Part(parent,"LanternRoof","Cone",new Vector3(0,.12f,.12f),new Vector3(.52f,.18f,.52f),gold);
            for(int i=0;i<4;i++) Box(parent,"Cage",new Vector3(Mathf.Sin(i*Mathf.PI*.5f)*.18f,-.16f,.12f+Mathf.Cos(i*Mathf.PI*.5f)*.18f),new Vector3(.035f,.48f,.035f),gold,false);
        }
    }

    private static void BuildEnemyPool()
    {
        SLHEnemyView[] views=new SLHEnemyView[7];
        for(int e=0;e<7;e++)
        {
            Transform root=Group(persistent.transform,"EnemyView_"+e,e==6?new Vector3(0,-30,0):new Vector3(e*2,-30,0));
            SLHEnemyView view=Proxy<SLHEnemyView>(root.gameObject); view.game=game; view.enemyIndex=e; views[e]=view;
            Transform visuals=Group(root,"ActorVisuals"); view.model=visuals.gameObject;
            GameObject[] chapterModels=new GameObject[7];
            for(int c=1;c<=7;c++)
            {
                Transform model=BuildEnemyModel(visuals,c,e); chapterModels[c-1]=model.gameObject;
                model.gameObject.SetActive(c==1);
            }
            view.chapterModels=chapterModels; view.bodyRenderer=chapterModels[0].GetComponent<Renderer>();
            Transform weak=Group(visuals,"LowChestWeakpoint",new Vector3(0,e==6?1.4f:.95f,-.52f));
            Part(weak,"LampCore_UniversalMeleeHeight","Crystal",Vector3.zero,new Vector3(e==6?.65f:.32f,e==6?.8f:.4f,.22f),glow);
            view.solidMarker=Part(visuals,"TrueSolidFootprint","Ring",new Vector3(0,.045f,0),new Vector3(e==6?2.8f:1.5f,.2f,e==6?2.8f:1.5f),gold);
            view.brokenMarker=Part(visuals,"FalseBrokenFootprint","BrokenRing",new Vector3(0,.05f,0),new Vector3(e==6?2.8f:1.5f,.2f,e==6?2.8f:1.5f),white);
            CapsuleCollider target=root.gameObject.AddComponent<CapsuleCollider>(); target.center=Vector3.up*(e==6?1.3f:.9f);
            target.height=e==6?2.6f:1.8f; target.radius=e==6?.8f:.4f; target.isTrigger=true;
            Transform telegraph=Group(persistent.transform,"Telegraph_"+e); view.telegraph=telegraph;
            view.telegraphLine=Box(telegraph,"Line_MinusHalfTo14",new Vector3(0,0,6.75f),new Vector3(2.7f,.035f,14.5f),warning,false);
            view.telegraphFan=Part(telegraph,"Fan_Radius7_120deg","Fan",Vector3.zero,new Vector3(7,.035f,7),warning);
            view.telegraphCircle=Part(telegraph,"Circle_AimedRadius2_5","Column",Vector3.zero,new Vector3(5,.045f,5),warning);
            // InHazard shape4: r4..6.2, forward dot>=.55 is safe. acos(.55)=56.63299deg.
            view.telegraphRing=Part(telegraph,"Ring_R4To6_2_ForwardGap","HazardRing",Vector3.zero,Vector3.one,warning,false,new Vector3(0,56.633f,0));
            Transform cross=Group(telegraph,"Cross_Length16_Width2_2");
            Box(cross,"CrossX",Vector3.zero,new Vector3(16,.035f,2.2f),warning,false);
            Box(cross,"CrossZ",Vector3.zero,new Vector3(2.2f,.035f,16),warning,false); view.telegraphCross=cross.gameObject;
            view.rangedTrail=MakeTrail(root,"RangedAttackTrail",warning,.06f);
            view.label=Label(root,"EnemyNameHealthPosture",new Vector3(0,e==6?4.1f:2.9f,0),e==6?"守护者 · 灯核暴露时进攻":"侵蚀守卫",e==6?6:4,e==6?2.2f:1.5f,28,default(Vector3),false);
            SetLayer(root,2); SetLayer(telegraph,2); telegraph.gameObject.SetActive(false); visuals.gameObject.SetActive(false);
        }
        game.enemyViews=views;
    }

    private static Transform BuildEnemyModel(Transform parent,int c,int index)
    {
        bool boss=index==6; float s=boss?1.75f:1f;
        Material accent=SLHGeneratedArt.Material("Chapter"+c+"_Accent",RegionColors[c],.12f);
        // Root itself has a renderer so Runtime tint feedback always hits the actual silhouette.
        GameObject body=Part(parent,"ChapterModel_"+c,"HexColumn",new Vector3(0,boss?1.4f:1.05f,0),new Vector3((boss?1.6f:.75f),(boss?2.3f:1.3f),(boss?1f:.6f)),accent);
        Transform model=body.transform;
        // Parent scale is deliberately unit; the center body uses a child-like renderer offset through vertices' transform.
        // Detail coordinates below are local to its scaled body and therefore normalized for a low-cost silhouette.
        if(c==1)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Box(model,"RootLeg",new Vector3(side*.3f,-.75f,.1f),new Vector3(.18f,.6f,.2f),wood,false);
                Box(model,"BranchArm",new Vector3(side*.65f,.15f,0),new Vector3(.6f,.16f,.16f),wood,false);
                if(boss)
                {
                    Box(model,"Antler",new Vector3(side*.4f,.8f,0),new Vector3(.12f,.7f,.12f),gold,false).transform.localRotation=Quaternion.Euler(0,0,-side*30);
                    for(int j=0;j<2;j++) Box(model,"AntlerTine",new Vector3(side*(.4f+j*.15f),1+j*.18f,0),new Vector3(.35f,.08f,.1f),gold,false);
                }
            }
            Part(model,boss?"StagHead":"BranchMask","Crystal",new Vector3(0,.55f,-.2f),new Vector3(.65f,.55f,.6f),white);
        }
        else if(c==2)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Part(model,"StoneWing","Crystal",new Vector3(side*.85f,.2f,.1f),new Vector3(boss?1.6f:.8f,.22f,.65f),gold,false,new Vector3(0,0,side*-10));
                Box(model,"StoneTalon",new Vector3(side*.25f,-.7f,-.2f),new Vector3(.13f,.5f,.5f),stone,false);
            }
            Part(model,"HookBeak","Cone",new Vector3(0,.6f,-.55f),new Vector3(.3f,.6f,.3f),white,false,new Vector3(-90,0,0));
        }
        else if(c==3)
        {
            Part(model,"BellDome","Orb",new Vector3(0,.4f,0),new Vector3(1.8f,.9f,1.8f),accent);
            for(int i=0;i<6;i++) Part(model,"ReadableTentacle","Column",new Vector3(Mathf.Sin(i*Mathf.PI/3)*.65f,-.55f,Mathf.Cos(i*Mathf.PI/3)*.65f),new Vector3(.1f,1.1f,.1f),white);
            Part(model,"InnerBell","Bell",new Vector3(0,-.15f,0),new Vector3(.7f,.8f,.7f),gold);
        }
        else if(c==4)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Box(model,"JointArmor",new Vector3(side*.68f,.12f,0),new Vector3(.55f,.6f,.6f),gold,false);
                Box(model,"ForgeArm",new Vector3(side*.84f,-.3f,0),new Vector3(.35f,.9f,.4f),wood,false);
                Box(model,"HammerFist",new Vector3(side*.84f,-.75f,-.15f),new Vector3(.62f,.35f,.65f),gold,false);
                Part(model,"ExhaustStack","Column",new Vector3(side*.35f,.8f,.3f),new Vector3(.18f,.8f,.18f),dark);
            }
            Box(model,"ChestFurnace",new Vector3(0,.05f,-.55f),new Vector3(.5f,.6f,.1f),glow,false);
        }
        else if(c==5)
        {
            Part(model,"DancerSkirt","Cone",new Vector3(0,-.6f,0),new Vector3(1.7f,.9f,1.7f),dark);
            Part(model,"UnfacedMask","Orb",new Vector3(0,.72f,-.08f),new Vector3(.6f,.55f,.3f),white);
            Box(model,"StableMaskCrack",new Vector3(.09f,.72f,-.25f),new Vector3(.045f,.35f,.03f),gold,false);
            for(int side=-1;side<=1;side+=2) Part(model,"DancerBlade","Crystal",new Vector3(side*.8f,0,-.2f),new Vector3(.12f,1.3f,.12f),gold,false,new Vector3(0,0,side*50));
        }
        else if(c==6)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Part(model,"BrokenWing","Crystal",new Vector3(side*.65f,.4f,.3f),new Vector3(.8f,.7f,.18f),gold,false,new Vector3(0,0,-side*35));
                Box(model,"ChargedGreave",new Vector3(side*.25f,-.7f,0),new Vector3(.25f,.6f,.35f),white,false);
            }
            Part(model,"LongSpear","Column",new Vector3(.75f,0,-.1f),new Vector3(.08f,2.6f,.08f),gold,false,new Vector3(0,0,-18));
            Part(model,"SpearTip","Crystal",new Vector3(1.1f,1.25f,-.1f),new Vector3(.2f,.5f,.2f),glow);
        }
        else
        {
            Part(model,"KeeperCloak","Cone",new Vector3(0,-.5f,.1f),new Vector3(1.6f,1.4f,1.2f),dark);
            Part(model,"KeeperMask","HexColumn",new Vector3(0,.72f,-.08f),new Vector3(.45f,.5f,.4f),gold);
            Part(model,"KeeperSword","Crystal",new Vector3(.8f,0,-.2f),new Vector3(.16f,1.8f,.12f),white,false,new Vector3(0,0,-25));
            Part(model,"KeeperLantern","HexColumn",new Vector3(-.7f,-.2f,-.1f),new Vector3(.45f,.6f,.45f),glow);
            for(int i=0;i<7;i++) Part(model,"SevenRayHalo","Crystal",new Vector3(Mathf.Sin(i*Mathf.PI*2/7)*.65f,.8f+Mathf.Cos(i*Mathf.PI*2/7)*.65f,.3f),new Vector3(.08f,.4f,.08f),gold,false,new Vector3(0,0,-i*360f/7));
        }
        return model;
    }

    private static LineRenderer MakeTrail(Transform parent,string name,Material material,float width)
    {
        LineRenderer line=Group(parent,name).gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial=material; line.positionCount=2; line.startWidth=width; line.endWidth=width*.5f;
        line.useWorldSpace=true; line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows=false;
        line.enabled=false; return line;
    }
    private static void SetLayer(Transform root,int layer)
    { foreach(Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=layer; }
}
#endif
