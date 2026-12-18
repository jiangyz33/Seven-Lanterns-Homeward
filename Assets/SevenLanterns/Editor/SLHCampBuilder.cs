#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common;
using VRCStationComponent = VRC.SDK3.Components.VRCStation;

public static partial class SevenLanternsWorldBuilder
{
    private static readonly string[] ChapterNames = { "余灯驿站", "苔铃林庭", "风蚀石峡", "沉潮回廊", "赤炉铸城", "镜月行馆", "雷冠高塔", "归灯圣所" };
    private static readonly string[] WeaponNames = { "旅者短剑", "芽纹剑", "回风环", "潮汐杖", "炉心锤", "照影弓", "雷索枪", "归火灯" };
    private static readonly string[] Symbols = { "营火", "枝叶", "三翼", "水滴", "双锤", "实心月", "折雷", "七芒灯" };
    private static readonly Color[] RegionColors = {
        new Color(.24f,.45f,.31f), new Color(.28f,.54f,.29f), new Color(.75f,.57f,.30f),
        new Color(.19f,.53f,.66f), new Color(.69f,.30f,.16f), new Color(.43f,.34f,.65f),
        new Color(.30f,.47f,.70f), new Color(.65f,.62f,.40f)
    };

    private static void BuildCamp()
    {
        Transform camp = Group(world.transform, "Region_0_Camp_余灯驿站"); regions[0] = camp.gameObject;
        Box(camp, "Floor_Camp_Main", new Vector3(0, -.4f, 7), new Vector3(78, .8f, 74), stone);
        Box(camp, "Inlay_MainWalk", new Vector3(0, .014f, 7), new Vector3(4.5f, .028f, 69), dark, false);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(camp, "Rail_Camp_Side", new Vector3(side * 38.5f, .65f, 7), new Vector3(.35f, 1.3f, 73), gold);
            Box(camp, "Rail_Camp_End", new Vector3(0, .65f, 7 + side * 36.5f), new Vector3(77, 1.3f, .35f), gold);
        }
        Transform spawn = Group(camp, "Spawn_Camp_Safe", new Vector3(0, .18f, -19)); game.campSpawn = spawn;
        VRCSceneDescriptor descriptor = world.AddComponent<VRCSceneDescriptor>();
        PipelineManager pipeline = world.GetComponent<PipelineManager>();
        if (pipeline == null) pipeline = world.AddComponent<PipelineManager>();
        SerializedObject pipelineData = new SerializedObject(pipeline);
        SerializedProperty contentType = pipelineData.FindProperty("contentType");
        if (contentType == null)
            throw new InvalidOperationException("PipelineManager.contentType is missing from the SDK component.");
        contentType.intValue = (int)PipelineManager.ContentType.world;
        pipelineData.ApplyModifiedPropertiesWithoutUndo();
        pipeline.blueprintId = string.Empty;
        EditorUtility.SetDirty(pipeline);
        descriptor.spawns = new[] { spawn }; descriptor.RespawnHeightY = -15f;
        Transform reference = Group(world.transform, "ReferenceCamera", spawn.position + Vector3.up * 1.6f);
        Camera referenceCamera = reference.gameObject.AddComponent<Camera>();
        referenceCamera.clearFlags = CameraClearFlags.SolidColor;
        referenceCamera.backgroundColor = new Color(.14f, .22f, .2f);
        referenceCamera.farClipPlane = 210f;
        descriptor.ReferenceCamera = reference.gameObject;
        // Keep entering orientation at the landing; no camera animation, forced turning, or jump requirement.
        descriptor.spawnOrientation = VRC_SceneDescriptor.SpawnOrientation.Default;
        Box(camp, "ArrivalMat", new Vector3(0, .025f, -19), new Vector3(5f, .05f, 4f), green, false);
        Arrow(camp, new Vector3(0, .06f, -15), Vector3.forward);
        AddBoard(0, Label(camp, "GlobalPartyBoard", new Vector3(0, 3.1f, 10.5f), "七灯归途\n加入冒险队 → 选择章节 → 准备出发\n1—4人 · PCVR / 桌面 · 单人可完成所有机关", 9f, 2.6f, 36));
        Button(camp, "JoinParty", new Vector3(-4, 1.1f, -12), "加入冒险队 / JOIN", 0);
        Button(camp, "LeaveParty", new Vector3(-1.5f, 1.1f, -12), "退出队伍 / LEAVE", 1);
        Button(camp, "ResumeCheckpoint", new Vector3(1.5f, 1.1f, -12), "继续共同检查点", 3);
        Button(camp, "AssistMode", new Vector3(4, 1.1f, -12), "主机：标准 / 辅助", 16);
        Label(camp, "PartyRules", new Vector3(0, 2.1f, -10.5f), "先加入，再由主机选择章节。最低进度决定可进入地区。\n晚加入者在安全检查点登记；Boss 开始后等待本轮结束。", 9f, 1.2f, 28);

        // Seven readable, differently shaped portal pedestals. Chapter locks are checked by Runtime.
        for (int c = 1; c <= 7; c++)
        {
            float a = (-72f + (c - 1) * 24f) * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(a) * 29f, 0, 9f + Mathf.Cos(a) * 24f);
            Transform portal = Group(camp, "Portal_" + c + "_" + ChapterNames[c], p);
            portal.localRotation = Quaternion.Euler(0, -(-72f + (c - 1) * 24f), 0);
            Material accent = SLHGeneratedArt.Material("Chapter" + c + "_Accent", RegionColors[c], .12f);
            Part(portal, "Pedestal", "HexColumn", new Vector3(0, .17f, 0), new Vector3(4.1f, .34f, 3.5f), dark, true);
            for (int s = -1; s <= 1; s += 2)
                Part(portal, "PortalColumn", "HexColumn", new Vector3(s * 1.5f, 1.8f, .4f), new Vector3(.48f, 3.6f, .48f), accent, true);
            Box(portal, "Lintel", new Vector3(0, 3.6f, .4f), new Vector3(3.6f, .45f, .65f), gold);
            Emblem(portal, new Vector3(0, 2.7f, .32f), c, accent, 1.1f);
            Label(portal, "PortalTitle", new Vector3(0, 4.3f, .4f), c + "  " + ChapterNames[c] + "\n" + Symbols[c], 4.5f, 1.05f, 30);
            Button(portal, "SelectChapter_" + c, new Vector3(0, 1.05f, -.1f), "进入第" + c + "灯域\n" + WeaponNames[c], 2, c);
            Lamp(portal, new Vector3(2.2f, 0, .4f), accent, 2f);
        }

        // Landmark bell is visible over the portal ring.
        Transform bell = Group(camp, "Landmark_HomewardBell", new Vector3(0, 0, 21));
        for (int s = -1; s <= 1; s += 2)
            Part(bell, "BellTowerLeg", "Column", new Vector3(s * 2.3f, 3.5f, 0), new Vector3(.6f, 7f, .6f), wood, true);
        Box(bell, "BellTowerBeam", new Vector3(0, 7f, 0), new Vector3(6.1f, .6f, .75f), gold);
        Part(bell, "GiantBell", "Bell", new Vector3(0, 5.1f, 0), new Vector3(3.8f, 3.3f, 3.8f), gold);
        Part(bell, "Clapper", "Orb", new Vector3(0, 3.7f, 0), Vector3.one * .5f, dark);
        Label(bell, "BellInscription", new Vector3(0, 2f, -1.7f), "变化是归途的光\n每修复一盏界灯，世界便重新生长", 4.8f, 1.1f, 28);

        Transform fire = Group(camp, "Campfire_Rest", new Vector3(0, 0, -.5f));
        Part(fire, "StoneHearth", "Ring", new Vector3(0, .2f, 0), new Vector3(2.7f, 1.5f, 2.7f), stone, true);
        for (int i = 0; i < 3; i++)
            Part(fire, "OriginalFlame", "Crystal", new Vector3((i - 1) * .35f, .7f + (i == 1 ? .25f : 0), 0), new Vector3(.65f, 1.25f, .65f), glow);
        BuildCampSeat(camp, new Vector3(-5, 0, -.5f), 90f, 0);
        BuildCampSeat(camp, new Vector3(5, 0, -.5f), -90f, 1);
        BuildCampSeat(camp, new Vector3(-5, 0, 5), 40f, 2);
        BuildCampSeat(camp, new Vector3(5, 0, 5), -40f, 3);
        BuildForge(camp, new Vector3(-25, 0, -10), 0);
        BuildLoadoutAndTraits(camp);
        BuildTraining(camp);
        BuildHelp(camp);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2f / 12f;
            Vector3 p = new Vector3(Mathf.Sin(a) * 35f, 0, 7 + Mathf.Cos(a) * 31f);
            Tree(camp, p, green, .85f + (i % 3) * .12f);
            if (i % 2 == 0) Lamp(camp, p * .86f, glow);
        }
        // Fountain geometry remains shallow and stable, with a solid bottom.
        Transform pool = Group(camp, "RestoredTidePool", new Vector3(-15, 0, 7));
        Part(pool, "Basin", "Ring", new Vector3(0, .18f, 0), new Vector3(5.3f, 1.6f, 5.3f), stone, true);
        Part(pool, "ShallowWater", "Column", new Vector3(0, .1f, 0), new Vector3(4.4f, .08f, 4.4f), SLHGeneratedArt.Material("CampWater", new Color(.15f,.5f,.53f), .1f));
    }

    private static void BuildCampSeat(Transform parent, Vector3 position, float yaw, int index)
    {
        Transform seat = Group(parent, "VRCStation_Seat_" + index, position); seat.localRotation = Quaternion.Euler(0, yaw, 0);
        Bench(seat, Vector3.zero);
        VRCStationComponent station = seat.gameObject.AddComponent<VRCStationComponent>(); station.seated = true;
        station.stationEnterPlayerLocation = Group(seat, "StationEnter", new Vector3(0, .5f, 0));
        station.stationExitPlayerLocation = Group(seat, "StationExit", new Vector3(0, .15f, -1.5f));
        AbstractUdonProgramSource stationProgram = AssetDatabase.LoadAssetAtPath<AbstractUdonProgramSource>("Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCChair/StationGraph.asset");
        if (stationProgram == null || stationProgram.SerializedProgramAsset == null)
            throw new InvalidOperationException("Missing SDK station program at Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCChair/StationGraph.asset");
        UdonBehaviour stationBehaviour = seat.gameObject.AddComponent<UdonBehaviour>();
        stationBehaviour.programSource = stationProgram;
        stationBehaviour.AssignProgramAndVariables(stationProgram.SerializedProgramAsset, new UdonVariableTable());
        stationBehaviour.interactText = "Sit";
        EditorUtility.SetDirty(stationBehaviour);
        SLHInteraction button = Button(seat, "Sit", new Vector3(0, .9f, -.6f), "坐下休息 / SIT", 21);
        Required(button, "station", station);
    }

    private static void BuildForge(Transform parent, Vector3 position, int chapter)
    {
        Transform forge = Group(parent, "ForgeStation_" + chapter, position);
        Box(forge, "ForgeFloor", new Vector3(0, .04f, 0), new Vector3(8f, .08f, 6f), dark, false);
        Part(forge, "AnvilBase", "HexColumn", new Vector3(0, .45f, 1.1f), new Vector3(1.35f, .9f, 1.1f), stone, true);
        Box(forge, "AnvilWaist", new Vector3(0, 1f, 1.1f), new Vector3(.55f, .55f, .6f), gold);
        Box(forge, "AnvilTop", new Vector3(0, 1.36f, 1.1f), new Vector3(2f, .24f, .9f), gold);
        Part(forge, "AnvilHorn", "Cone", new Vector3(1.1f, 1.35f, 1.1f), new Vector3(.5f, 1f, .5f), gold, false, new Vector3(0, 0, -90));
        Box(forge, "CoalBrazier", new Vector3(-2.8f, .45f, 1.5f), new Vector3(1.5f, .9f, 1.5f), stone);
        Part(forge, "ForgeGlow", "Crystal", new Vector3(-2.8f, 1.1f, 1.5f), new Vector3(1.1f, 1.2f, 1.1f), glow);
        Button(forge, "ForgeWeapon", new Vector3(-1.2f, 1.05f, -1.4f), "制造 " + (chapter == 0 ? "当前章节武器" : WeaponNames[chapter]) + "\n12本区材料＋3精粹", 4, chapter);
        Button(forge, "RefineWeapon", new Vector3(1.2f, 1.05f, -1.4f), "精炼当前武器\n首通后 · 8材料", 5, chapter);
        if (chapter > 0) Button(forge, "ContinueToPuzzle", new Vector3(0, 1.05f, -2.6f), "全员已锻造 → 启动机关", 3, 0, chapter);
        Label(forge, "ForgeCostsAndReceipts", new Vector3(0, 2.5f, 2.1f), "锻造台 · 主线保底\n8只普通敌人 × 2材料 = 16；精英 = 3精粹\n首次制造12＋3；Boss首通再给8；精炼消耗8\n每位正式成员独立获得完整奖励，不分摊", 7.6f, 2f, 30);
        Lamp(forge, new Vector3(3.3f, 0, 1.5f));
    }

    private static void BuildLoadoutAndTraits(Transform camp)
    {
        Label(camp, "LoadoutHelp", new Vector3(22, 2.8f, -18), "个人收藏与三个快捷位\n仅安全地点可配装；战斗可切换三槽；固定节点可调用已记录旧能力", 27f, 1.35f, 31);
        for (int slot = 0; slot < 3; slot++)
        {
            Transform board = Group(camp, "LoadoutSlot_" + slot, new Vector3(12 + slot * 10, 0, -21));
            Label(board, "SlotTitle", new Vector3(0, 2.15f, .3f), "快捷位 " + (slot + 1), 8.2f, .6f, 32);
            for (int w = 0; w <= 7; w++)
                Button(board, "Equip_" + slot + "_" + w, new Vector3(-3.15f + (w % 4) * 2.1f, w < 4 ? 1.45f : .65f, 0), WeaponNames[w], 18, slot * 10 + w);
            Button(board, "Switch_" + slot, new Vector3(0, 1.1f, -2), "使用快捷位 " + (slot + 1), 13, slot);
        }
        string[] traitsA = { "弱点削架势", "回程穿透", "延长减速", "重击架势", "延长显形", "多目标连锁", "延长光域" };
        string[] traitsB = { "格挡回专注", "快速回收", "水弹穿透", "技能30专注", "快速蓄力", "单体架势", "显形弱点" };
        Transform traits = Group(camp, "TraitAndRefinementBoard", new Vector3(-22, 0, -22));
        Label(traits, "TraitTitle", new Vector3(0, 2.75f, .5f), "首通精炼与免费特性切换\n先制造、通关、精炼；圣所/营地选 A 或 B", 17f, 1.2f, 30);
        for (int w = 1; w <= 7; w++)
        {
            float x = (w - 4) * 2.3f;
            Button(traits, "TraitA_" + w, new Vector3(x, 1.65f, 0), w + " A\n" + traitsA[w - 1], 19, w * 10);
            Button(traits, "TraitB_" + w, new Vector3(x, .85f, 0), w + " B\n" + traitsB[w - 1], 19, w * 10 + 1);
            Button(traits, "Refine_" + w, new Vector3(x, .85f, -2.4f), "精炼" + WeaponNames[w] + "\n8材料", 5, w);
        }
        // Display-only copies; just one physical pickup is active per local player.
        for (int w = 0; w <= 7; w++)
        {
            Transform plinth = Group(camp, "WeaponDisplay_" + w, new Vector3(-17.5f + w * 5, 0, 40));
            Part(plinth, "DisplayPlinth", "HexColumn", new Vector3(0, .6f, 0), new Vector3(2f, 1.2f, 2f), dark, true);
            BuildWeaponModel(Group(plinth, "OriginalWeaponModel", new Vector3(0, 1.8f, 0)), w, .9f);
            Label(plinth, "WeaponName", new Vector3(0, .8f, -1.05f), w + " " + WeaponNames[w], 4.4f, .65f, 27);
        }
    }

    private static void BuildTraining(Transform parent)
    {
        Transform training = Group(parent, "TrainingDummies", new Vector3(24, 0, -4));
        Label(training, "TrainingGuide", new Vector3(0, 3f, 2f), "训练区\n直线、扇形、圆形 = 三种预警；步行侧移即可避开\n桌面/坐姿VR可用按键；有效挥击有命中间隔", 16f, 1.8f, 30);
        for (int i = 0; i < 3; i++)
        {
            Transform dummy = Group(training, "TrainingDummy_" + i, new Vector3((i - 1) * 4.5f, 0, 0));
            Part(dummy, "Foot", "Column", new Vector3(0, .12f, 0), new Vector3(1.7f, .24f, 1.7f), stone, true);
            Box(dummy, "Body", new Vector3(0, 1.15f, 0), new Vector3(.7f, 1.7f, .5f), wood);
            Part(dummy, "Head", "Orb", new Vector3(0, 2.3f, 0), Vector3.one * .7f, white);
            Box(dummy, "Arms", new Vector3(0, 1.75f, 0), new Vector3(2.2f, .2f, .2f), wood, false);
            Emblem(dummy, new Vector3(0, 1.4f, -.3f), i + 1, gold, .65f);
            Button(dummy, "Practice", new Vector3(0, .85f, -1.5f), i == 0 ? "练习普通攻击" : i == 1 ? "练习格挡 / 完美格挡" : "练习武器技能", i == 0 ? 11 : i == 1 ? 10 : 12);
            Part(dummy, "TelegraphShape", i == 0 ? "Block" : i == 1 ? "Fan" : "ThinRing", new Vector3(0, .025f, -3.8f), i == 0 ? new Vector3(1.2f,.03f,3f) : new Vector3(2f,.03f,2f), warning);
        }
    }

    private static void BuildHelp(Transform parent)
    {
        Transform help = Group(parent, "HelpAndPaperBird", new Vector3(-25, 0, 1));
        Part(help, "BirdBody", "Crystal", new Vector3(0, 2.2f, 0), new Vector3(.5f, .7f, .6f), white, false, new Vector3(0, 0, 90));
        for (int s = -1; s <= 1; s += 2)
            Part(help, "PaperWing", "Crystal", new Vector3(s * .5f, 2.3f, 0), new Vector3(.9f, .15f, .6f), gold);
        Label(help, "ControlsChinese", new Vector3(0, 3.5f, 1), "纸鸟 · 操作与舒适性\n拿起武器：VR 扳机 / 桌面交互键；攻击：使用键或有效挥击\n桌面：左键普通攻击，右键格挡；技能/药瓶/切换见腕部提示\n交互按钮适用于坐姿VR。机关不要求跳跃、高举或语音。\n倒地：靠近队友持续救援3秒；失败回最近检查点，不丢已得材料。", 15f, 3f, 30);
        string[] pings = { "集合", "危险", "这里有机关", "需要帮助" };
        for (int i = 0; i < 4; i++) Button(help, "Ping_" + i, new Vector3(-3.3f + i * 2.2f, 1.1f, -1.1f), "标记：" + pings[i], 20, i);
        Button(help, "RecallWeapon", new Vector3(-2.3f, 1.1f, -3), "召回当前武器", 15);
        Button(help, "Potion", new Vector3(0, 1.1f, -3), "治疗瓶：恢复40%", 9);
        Button(help, "Block", new Vector3(2.3f, 1.1f, -3), "格挡开关", 10);
        Label(help, "Credits", new Vector3(0, 1.6f, 3f), "原创程序化低多边形灰盒 · Seven Lanterns Homeward\n中文字体：Noto Sans CJK SC / SIL Open Font License 1.1\n字体许可证随项目 Art/Fonts 提供；无付费资产或外部AI服务", 14f, 1.1f, 25, new Vector3(0,180,0));
    }

    private static void Emblem(Transform parent, Vector3 position, int chapter, Material material, float size)
    {
        Transform root = Group(parent, "ShapeSymbol_" + chapter, position); root.localScale = Vector3.one * size;
        if (chapter == 1)
        {
            for (int s = -1; s <= 1; s += 2) Part(root, "Leaf", "Crystal", new Vector3(s*.22f,0,0), new Vector3(.32f,.8f,.12f), material, false, new Vector3(0,0,s*-35));
        }
        else if (chapter == 2)
        {
            for (int i = 0; i < 3; i++) Part(root, "WindWing", "Crystal", Quaternion.Euler(0,0,i*120)*Vector3.up*.25f, new Vector3(.2f,.8f,.13f), material, false, new Vector3(0,0,i*120+30));
        }
        else if (chapter == 3) Part(root, "WaterDrop", "Crystal", Vector3.zero, new Vector3(.65f,1f,.15f), material);
        else if (chapter == 4)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Transform hammer = Group(root, "Hammer", new Vector3(s*.22f,0,0)); hammer.localRotation = Quaternion.Euler(0,0,s*30);
                Box(hammer,"Shaft",Vector3.zero,new Vector3(.12f,.9f,.12f),material,false);
                Box(hammer,"Head",new Vector3(0,.35f,0),new Vector3(.5f,.23f,.2f),material,false);
            }
        }
        else if (chapter == 5) Part(root,"TrueMoon","Ring",Vector3.zero,new Vector3(.9f,.12f,.9f),material,false,new Vector3(90,0,0));
        else if (chapter == 6)
        {
            for (int i=0;i<3;i++) Box(root,"Lightning",new Vector3((i%2)*.25f-.12f,.34f-i*.32f,0),new Vector3(.2f,.6f,.12f),material,false).transform.localRotation=Quaternion.Euler(0,0,-32);
        }
        else
        {
            for(int i=0;i<7;i++) Part(root,"LampRay","Crystal",Quaternion.Euler(0,0,i*360f/7)*Vector3.up*.35f,new Vector3(.16f,.6f,.12f),material,false,new Vector3(0,0,i*360f/7));
        }
    }
}
#endif
