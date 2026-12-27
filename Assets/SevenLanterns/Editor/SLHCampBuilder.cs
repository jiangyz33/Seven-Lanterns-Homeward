#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.PostProcessing;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common;
using VRCStationComponent = VRC.SDK3.Components.VRCStation;

public static partial class SevenLanternsWorldBuilder
{
    private static readonly string[] ChapterNames = { "余灯驿站", "苔铃林庭", "风蚀石峡", "沉潮回廊", "赤炉铸城", "镜月行馆", "雷冠高塔", "归灯圣所" };
    // Weapon ids in catalogue order: the traveller's set, the seven chapter weapons, the twelve crafted pieces. The
    // traveller's round shield is no longer part of the sword: it has its own place on the left (the shield rack).
    private static readonly string[] GearNames = { "旅者剑", "芽纹剑", "回风环", "潮汐杖", "炉心锤", "照影弓", "雷索枪", "归火灯",
        "守誓大剑", "裂岳大剑", "冲撞盾", "双子盾", "浮游三盾", "猎弓", "双刃", "战斧", "投枪", "塔盾", "刺盾", "链盾",
        /* 20 */ "旅者圆盾", /* 21 */ "爆裂法杖" };
    private static readonly string[] Numerals = { "一", "二", "三", "四", "五", "六", "七", "八" };
    private static readonly string[] Symbols = { "营火", "枝叶", "三翼", "水滴", "双锤", "实心月", "折雷", "七芒灯" };
    private static readonly Color[] RegionColors = {
        new Color(.24f,.45f,.31f), new Color(.28f,.54f,.29f), new Color(.75f,.57f,.30f),
        new Color(.19f,.53f,.66f), new Color(.69f,.30f,.16f), new Color(.43f,.34f,.65f),
        new Color(.30f,.47f,.70f), new Color(.65f,.62f,.40f)
    };

    private static void BuildCamp()
    {
        Transform camp = Group(world.transform, "Region_0_Camp_余灯驿站"); regions[0] = camp.gameObject;
        System.Random campRng = new System.Random(777);
        Box(camp, "Floor_Camp_Main", new Vector3(0, -.4f, 7), new Vector3(78, .8f, 74), FloorFor(0));
        Box(camp, "Inlay_MainWalk", new Vector3(0, .014f, 7), new Vector3(4.5f, .028f, 69), dark, false);
        for (int side = -1; side <= 1; side += 2)
        {
            ColliderBox(camp, new Vector3(side * 38.5f, .65f, 7), new Vector3(.35f, 1.3f, 73));
            Parapet(camp, new Vector3(side * 38.5f, 0, -29.5f), new Vector3(side * 38.5f, 0, 43.5f), .4f);
            ColliderBox(camp, new Vector3(0, .65f, 7 + side * 36.5f), new Vector3(77, 1.3f, .35f));
            Parapet(camp, new Vector3(-38.5f, 0, 7 + side * 36.5f), new Vector3(38.5f, 0, 7 + side * 36.5f), .4f);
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
        // A world ID is only ever carried over from the previous generated scene; the generator never assigns one.
        pipeline.blueprintId = carriedBlueprint ?? string.Empty;
        if (!string.IsNullOrEmpty(pipeline.blueprintId))
            Debug.Log("[Seven Lanterns] Keeping the world ID VRChat assigned to the previous build of this scene.");
        EditorUtility.SetDirty(pipeline);
        descriptor.spawns = new[] { spawn }; descriptor.RespawnHeightY = -15f;
        Transform reference = Group(world.transform, "ReferenceCamera", spawn.position + Vector3.up * 1.6f);
        Camera referenceCamera = reference.gameObject.AddComponent<Camera>();
            referenceCamera.clearFlags = CameraClearFlags.Skybox;
            referenceCamera.backgroundColor = new Color(.14f, .22f, .2f);
            referenceCamera.farClipPlane = 320f;
            referenceCamera.allowHDR = true;
            descriptor.ReferenceCamera = reference.gameObject;
            SLHGeneratedArt.ConfigurePostLayer(referenceCamera.gameObject.AddComponent<PostProcessLayer>());
        // Keep entering orientation at the landing; no camera animation, forced turning, or jump requirement.
        descriptor.spawnOrientation = VRC_SceneDescriptor.SpawnOrientation.Default;
        Box(camp, "ArrivalMat", new Vector3(0, .025f, -19), new Vector3(5f, .05f, 4f), green, false);
        Arrow(camp, new Vector3(0, .06f, -15), Vector3.forward);

        // The paper bird's controls stand beside the mat on the east, facing it: turn right to read them. Nothing
        // stands between the mat and the party row ahead. Eight lines, at 22 em so each stays inside the body: how
        // the weapon is called and the backpack opened comes first on each device, then the hand controls and keys.
        // In VR the readout over the raised left hand and the buckle on the belt are the way to both; the shield is a
        // pickup waiting on the back, behind the left shoulder, and the potion bottle hangs on the right hip, apart
        // from the buckles the left hand reaches for. And what the blade itself presses in VR: a mechanism node, an
        // anvil, a lamp, a cache; the board grew by that line.
        Board(camp, "Controls", new Vector3(3.5f, 3f, -18.2f), new Vector3(0, 90f, 0), "纸鸟 · 操作",
            "<color=#F5C95C>VR</color>　左手抬到胸前　看生命与目标　左腰行囊扣　开行囊\n"
            + "<color=#F5C95C>VR</color>　持武器的手　扳机点按攻击，按住放技能\n"
            + "<color=#F5C95C>VR</color>　拿着武器　刀刃砍机关 · 铁砧 · 界灯 · 秘藏　等于按下\n"
            + "<color=#F5C95C>VR</color>　背后的盾握姿拿起　手伸到左肩后　拿着它扣扳机格挡\n"
            + "<color=#F5C95C>VR</color>　右腰　药瓶　左腰　换位扣 · 扶起扣 · 行囊扣　跳跃键　闪避\n"
            + "<color=#F5C95C>桌面</color>　武器在手　左键点按钮或攻击，按住放技能\n"
            + "<color=#F5C95C>桌面</color>　J 攻击　K 技能　右键 / L 格挡　H 药　R 扶起\n"
            + "<color=#F5C95C>桌面</color>　F 召唤武器　Tab / B 行囊　1 2 3 快捷位\n"
            + "<color=#F5C95C>桌面</color>　空格　闪避，冲出时无敌",
            6.4f, 3.3f, Tide, true, 22);

        // Party row: hint wording, join, leave, resume, then the host's three difficulties. Each half has its board.
        SLHInteraction hintToggle = Button(camp, "HintWording", new Vector3(-8.6f, 1.1f, -12), "» 提示 · 谜语", 26, 0, 0, default(Vector3), 2, 2.8f);
        game.hintCaption = hintToggle.caption;
        Button(camp, "JoinParty", new Vector3(-5.8f, 1.1f, -12), "» 加入", 0, 0, 0, default(Vector3), 0, 2.4f);
        Button(camp, "LeaveParty", new Vector3(-3.1f, 1.1f, -12), "» 离开", 1, 0, 0, default(Vector3), 2, 2.4f);
        Button(camp, "ResumeCheckpoint", new Vector3(-.4f, 1.1f, -12), "» 继续", 3, 0, 0, default(Vector3), 0, 2.4f);
        HintBoard(camp, "CampRiddle", new Vector3(-4.5f, 3f, -10.6f), Vector3.zero, "归途", 0, 0, 8f, 1.9f, GoldText, true);
        string[] difficulties = { "简单", "普通", "困难" };
        for (int d = 0; d < 3; d++)
        {
            float x = 3.6f + d * 2.2f;
            SLHInteraction choice = Button(camp, "Difficulty_" + d, new Vector3(x, 1.1f, -12), "  " + difficulties[d], 25, d, 0, default(Vector3), 2, 2f);
            DifficultyCaptions.Add(choice.caption);
            // A small lamp on a brass stem above each choice; the authority lights the one the host picked.
            Transform lamp = Group(camp, "DifficultyLamp_" + d, new Vector3(x, 1.78f, -12));
            Box(lamp, "LampStem", new Vector3(0, -.17f, 0), new Vector3(.05f, .16f, .05f), gold, false);
            Part(lamp, "LampCore", "Crystal", Vector3.zero, new Vector3(.22f, .34f, .22f), glow);
            DifficultyLamps.Add(lamp.gameObject);
        }
        HintBoard(camp, "DifficultyRules", new Vector3(5.8f, 3f, -10.6f), Vector3.zero, "难度", 9, 0, 6f, 1.9f, Danger, true);

        // The first weapon is a choice of three, made once, in the backpack that opens on it when a new traveller
        // joins. The sign that describes the three stands on the east side, where the choice used to be laid out.
        HintBoard(camp, "StarterRules", new Vector3(10.2f, 3.55f, -16f), Vector3.zero, "初选兵器", 15, 0, 6f, 1.9f, Jade, true);

        // Seven readable, differently shaped portal pedestals. Chapter locks are checked by Runtime.
        for (int c = 1; c <= 7; c++)
        {
            float a = (-72f + (c - 1) * 24f) * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(a) * 29f, 0, 9f + Mathf.Cos(a) * 24f);
            // The arc is an ellipse, so each gate is turned along its normal there; every sign faces the fire.
            float yaw = Mathf.Atan2(24f * Mathf.Sin(a), 29f * Mathf.Cos(a)) * Mathf.Rad2Deg;
            Transform portal = Group(camp, "Portal_" + c + "_" + ChapterNames[c], p);
            portal.localRotation = Quaternion.Euler(0, yaw, 0);
            Material accent = SLHGeneratedArt.Material("Chapter" + c + "_Accent", RegionColors[c], .12f);
            Part(portal, "Pedestal", "HexColumn", new Vector3(0, .17f, 0), new Vector3(4.1f, .34f, 3.5f), dark, true);
            for (int s = -1; s <= 1; s += 2)
                Part(portal, "PortalColumn", "HexColumn", new Vector3(s * 1.5f, 1.8f, .4f), new Vector3(.48f, 3.6f, .48f), accent, true);
            Box(portal, "Lintel", new Vector3(0, 3.6f, .4f), new Vector3(3.6f, .45f, .65f), gold);
            Emblem(portal, new Vector3(0, 2.7f, .32f), c, accent, 1.1f);
            // A smaller lamp-lit copy in front of the relief so each gate reads from across the camp.
            Emblem(portal, new Vector3(0, 2.7f, .2f), c, SLHGeneratedArt.Material("Chapter" + c + "_Glow", RegionColors[c], 1.5f, 0f, .3f), .72f);
            HintBoard(portal, "PortalTeaser", new Vector3(0, 4.8f, .4f), Vector3.zero, "第" + Numerals[c - 1] + "灯 · " + ChapterNames[c], 1, c, 4.4f, 1.9f, RegionColors[c]);
            Button(portal, "SelectChapter_" + c, new Vector3(0, 1.05f, -.1f), "» " + Symbols[c], 2, c, 0, default(Vector3), 3, 2.6f);
            // The whole gate answers the press, and not only the button low on its pedestal: whoever stands before the
            // tall gate looks at its emblem or its sign. One invisible trigger fills the gate from the pedestal to the
            // top of the sign and stands just behind the button, which stays the nearer of the two. It blocks nothing,
            // so the gate can still be walked through, and it is never set off by being walked into.
            ClickZone(portal, "Gate_" + c, new Vector3(0, 3.05f, .3f), new Vector3(4.4f, 5.4f, .7f), 2, c,
                "前往 第" + Numerals[c - 1] + "灯 · " + ChapterNames[c]);
            LanternPost(camp, p + Quaternion.Euler(0, yaw, 0) * new Vector3(2.6f, 0, .5f), yaw, .84f);
        }

        // Landmark bell is visible over the portal ring.
        Transform bell = Group(camp, "Landmark_HomewardBell", new Vector3(0, 0, 21));
        for (int s = -1; s <= 1; s += 2)
            Part(bell, "BellTowerLeg", "Column", new Vector3(s * 2.3f, 3.5f, 0), new Vector3(.6f, 7f, .6f), wood, true);
        Box(bell, "BellTowerBeam", new Vector3(0, 7f, 0), new Vector3(6.1f, .6f, .75f), gold);
        Part(bell, "GiantBell", "Bell", new Vector3(0, 5.1f, 0), new Vector3(3.8f, 3.3f, 3.8f), gold);
        Part(bell, "Clapper", "Orb", new Vector3(0, 3.7f, 0), Vector3.one * .5f, dark);
        Label(bell, "BellInscription", new Vector3(0, 2f, -1.7f), "变化是归途的光\n每修复一盏界灯，世界便重新生长", 4.8f, 1.1f, 30, default(Vector3), true, null, GoldText);

        // The camp's own status board stands across the walk beyond the fire: objective and the latest notice.
        CampBoard = Board(camp, "GlobalPartyBoard", new Vector3(0, 3.1f, 10.5f), Vector3.zero, "七灯归途", "", 7f, 1.9f, GoldText, true);
        // Who may go where is settled at the gates, so the party's rule hangs on the way to them.
        HintBoard(camp, "PartyRules", new Vector3(0, 3.1f, 15), Vector3.zero, "同行", 8, 0, 6.4f, 1.9f, GoldText, true);

        Transform fire = Group(camp, "Campfire_Rest", new Vector3(0, 0, -.5f));
        Part(fire, "StoneHearth", "Ring", new Vector3(0, .2f, 0), new Vector3(2.7f, 1.5f, 2.7f), stone, true);
        for (int i = 0; i < 3; i++)
            Part(fire, "OriginalFlame", "Crystal", new Vector3((i - 1) * .35f, .7f + (i == 1 ? .25f : 0), 0), new Vector3(.65f, 1.25f, .65f), glow);
        BuildCampSeat(camp, new Vector3(-5, 0, -.5f), 90f, 0);
        BuildCampSeat(camp, new Vector3(5, 0, -.5f), -90f, 1);
        BuildCampSeat(camp, new Vector3(-5, 0, 5), 40f, 2);
        BuildCampSeat(camp, new Vector3(5, 0, 5), -40f, 3);

        // West: the old anvil is a landmark now, and the paper bird keeps the comfort controls. East: the training
        // posts. The loadout desk, the trait desk, the shield rack and the crafting gallery stood here once; all four
        // are pages of the floating backpack now (SLHActorBuilder.BuildBackpack), and the ground they stood on is open.
        BuildForge(camp, new Vector3(-25, 0, -10), 0);
        BuildHelp(camp);
        BuildTraining(camp);
        BuildStele(camp);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2f / 12f;
            Vector3 p = new Vector3(Mathf.Sin(a) * 35f, 0, 7 + Mathf.Cos(a) * 31f);
            // The two southern trees step out to the side rails: their trunks would otherwise stand in the camp menus.
            if (i == 5) p = new Vector3(35.5f, 0, -12);
            if (i == 7) p = new Vector3(-35.5f, 0, -12);
            Woodland(camp, 0, p, campRng, .98f + (i % 3) * .15f, true);
            if (i % 2 == 0) Lamp(camp, new Vector3(p.x * .86f, 0, 7 + (p.z - 7) * .86f), glow);
        }
        // Lanterns line the main walk; braziers light the arrival mat.
        for (int z = -6; z <= 39; z += 9)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 post = new Vector3(side * 3.8f, 0, z);
                LanternPost(camp, post, side > 0 ? -90f : 90f);
                Blocker(camp, post, .28f, 2.6f);
            }
        Brazier(camp, new Vector3(-3.8f, 0, -21.5f)); Brazier(camp, new Vector3(3.8f, 0, -21.5f));
        Embers(camp, new Vector3(0, 1f, -.5f), 1.7f);
        SLHGeneratedArt.Prop(camp, "PoolQuad", new Vector3(0, .03f, -.5f), Vector3.zero, new Vector3(14f, 1f, 14f), poolFire, false);
        RegionMotes(camp, 0, new Vector3(0, 4f, 7), new Vector3(70, 9, 66), 2.6f);
        CampVerdure(camp, campRng);
        BuildOuter(camp, 0, .9f);
        BuildGround(camp, 0);
        // Fountain geometry remains shallow and stable, with a solid bottom.
        Transform pool = Group(camp, "RestoredTidePool", new Vector3(-15, 0, 7));
        Part(pool,"Basin","Ring",new Vector3(0,.18f,0),new Vector3(5.3f,1.6f,5.3f),stone,true);
        Water(pool, new Vector3(0,.52f,0), new Vector2(3.4f,3.4f), campWater);
    }

    // The stele in the camp's south-east corner, where nothing else stands: a blank slab in a nook of three rocks,
    // its face turned away from the camp so that only someone who walks round finds it. Six places for a code, twelve
    // keys to cut it with, a line for the answer, and a strip of dull red light that wakes when it has given the staff
    // away. Nothing in the camp tells of it: where it is and what it takes are for the world's owner to give out.
    private static void BuildStele(Transform camp)
    {
        Transform nook = Group(camp, "SteleNook", new Vector3(35.6f, 0f, -25.6f));
        // The rocks stand south and east of the slab, so that the way in faces north-west, towards the camp.
        Part(nook, "NookRock_S", "HexColumn", new Vector3(-1.2f, .75f, -2.2f), new Vector3(1.7f, 1.5f, 1.7f), stone, true, new Vector3(0f, 23f, 0f));
        Part(nook, "NookRock_E", "HexColumn", new Vector3(2.3f, 1.1f, -.8f), new Vector3(1.9f, 2.2f, 1.9f), stone, true, new Vector3(0f, -31f, 0f));
        Part(nook, "NookRock_SE", "HexColumn", new Vector3(1f, .6f, -2.8f), new Vector3(1.4f, 1.2f, 1.4f), stone, true, new Vector3(8f, 9f, 0f));
        // The slab, facing the camp's centre.
        Transform stele = Group(nook, "Stele");
        stele.localRotation = Quaternion.Euler(0f, 132.5f, 0f);
        Box(stele, "SteleFoot", new Vector3(0f, .08f, 0f), new Vector3(1.9f, .16f, .6f), stone, true);
        Box(stele, "SteleSlab", new Vector3(0f, 1.5f, 0f), new Vector3(1.8f, 3f, .26f), dark, true);
        SLHRedeemStele proxy = Proxy<SLHRedeemStele>(stele.gameObject);
        proxy.game = game; proxy.player = player;
        // Its light: a dull ember along the top until it has answered.
        GameObject strip = Part(stele, "SteleGlow", "Block", new Vector3(0f, 2.92f, -.14f), new Vector3(1.5f, .04f, .02f), SLHGeneratedArt.Fx("SteleGlow"), false);
        MeshRenderer stripSkin = strip.GetComponent<MeshRenderer>();
        stripSkin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; stripSkin.receiveShadows = false;
        proxy.glow = stripSkin.sharedMaterial;
        proxy.glow.color = new Color(.5f, .1f, .08f, 1f); proxy.glow.SetFloat("_Mode", 2f); proxy.glow.SetFloat("_Power", 1.6f);
        // The answer takes two lines of 20 em at the top, over the places.
        proxy.answer = TextBlock(stele, "SteleAnswer", new Vector3(0f, 2.62f, -.16f), "", 1.64f, .56f, 20, IvoryText, TextAnchor.MiddleCenter);
        proxy.places = new Text[6];
        for (int i = 0; i < 6; i++)
        {
            // A place holds one character of 16 em: the box is 60 canvas units across (a quarter of a metre at that
            // size), of which the padding takes 24, and the character needs 32.
            float x = -.6625f + i * .265f;
            Box(stele, "SteleSlot_" + i, new Vector3(x, 2.28f, -.145f), new Vector3(.25f, .26f, .012f), PanelMaterial("InkPanel", InkBack), false);
            proxy.places[i] = TextBlock(stele, "StelePlace_" + i, new Vector3(x, 2.28f, -.16f), "·", .25f, .33f, 16, new Color(.55f, .5f, .42f), TextAnchor.MiddleCenter);
        }
        // The keys stand up and to the left of the slab: the HUD hangs over the lower right of whoever faces it, and
        // nothing that has to be pressed may lie under it. The digits in three columns, nought under them, and the two
        // words on the right at eye level. Each stands a hand's depth before the slab.
        Color digit = new Color(.31f, .35f, .41f);
        for (int d = 1; d <= 9; d++)
        {
            int row = (d - 1) / 3, column = (d - 1) % 3;
            SteleKey(stele, "SteleKey_" + d, new Vector3(-.6f + column * .3f, 1.9f - row * .3f, -.2f), .28f, d.ToString(), d, digit);
        }
        SteleKey(stele, "SteleKey_0", new Vector3(-.3f, 1f, -.2f), .28f, "0", 0, digit);
        SteleKey(stele, "SteleKey_10", new Vector3(.46f, 1.6f, -.2f), .56f, "抹去", 10, new Color(.66f, .21f, .17f));
        SteleKey(stele, "SteleKey_11", new Vector3(.46f, 1.9f, -.2f), .56f, "刻下", 11, new Color(.24f, .58f, .37f));
        AudioSource voice = stele.gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false; voice.loop = false; voice.spatialBlend = 1f; voice.volume = .9f; voice.minDistance = 1.5f; voice.maxDistance = 14f;
        proxy.voice = voice;
        AudioClip[] sounds = Sounds();
        proxy.keySound = sounds[17]; proxy.deniedSound = sounds[18]; proxy.givenSound = sounds[19];
        Required(proxy, "game", game); Required(proxy, "player", player); Required(proxy, "places", proxy.places); Required(proxy, "answer", proxy.answer);
        Required(proxy, "glow", proxy.glow); Required(proxy, "voice", voice); Required(proxy, "keySound", proxy.keySound);
        Required(proxy, "deniedSound", proxy.deniedSound); Required(proxy, "givenSound", proxy.givenSound);
        player.stele = proxy; Required(player, "stele", proxy);
        game.steleAt = stele.position;
    }

    // A key of the stele: a slab of stone in the colour of what it does, a dark inlay and its one character, and the
    // press of it (action 31; the argument is the digit, 10 to wipe, 11 to cut in).
    private static SLHInteraction SteleKey(Transform stele, string name, Vector3 at, float width, string caption, int argument, Color colour)
    {
        Transform root = Group(stele, name, at);
        Box(root, "UseSurface", Vector3.zero, new Vector3(width, .24f, .12f), PanelMaterial("SteleKey", colour), true);
        Box(root, "UseRim", new Vector3(0, 0, -.067f), new Vector3(width + .04f, .28f, .03f), buttonRim, false);
        Box(root, "UseInlay", new Vector3(0, 0, -.078f), new Vector3(width - .05f, .19f, .02f), PanelMaterial("Inlay", Color.Lerp(InkBack, colour, .3f)), false);
        // A line of 24 em is 36 hundredths of a metre: the box gives it 37; the key is wide enough for a digit, or for two.
        Text text = TextBlock(root, "Label", new Vector3(0, 0, -.1f), caption, width - .02f, .37f, 24, IvoryText, TextAnchor.MiddleCenter);
        GameObject surface = root.Find("UseSurface").gameObject;
        SLHInteraction interaction = Proxy<SLHInteraction>(surface);
        interaction.game = game; interaction.player = player; interaction.action = 31; interaction.argument = argument;
        interaction.interactionRadius = 3f; interaction.caption = text;
        return interaction;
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
        stationBehaviour.interactText = "坐下";
        EditorUtility.SetDirty(stationBehaviour);
        SLHInteraction button = Button(seat, "Sit", new Vector3(0, .9f, -.6f), "» 坐下", 21);
        Required(button, "station", station);
    }

    // The anvil of a chapter forge. In camp (chapter 0) it is only a landmark: nothing is forged here. In a chapter
    // the words over the anvil and over its fire are what is pressed; the authority rewrites them with what the reader
    // carries. The costs at length are in the pack's hints page.
    private static void BuildForge(Transform parent, Vector3 position, int chapter)
    {
        Transform forge = Group(parent, "ForgeStation_" + chapter, position);
        if (chapter == 0) Box(forge, "ForgeFloor", new Vector3(0, .04f, 0), new Vector3(8f, .08f, 6f), dark, false);
        Part(forge, "AnvilBase", "HexColumn", new Vector3(0, .45f, 1.1f), new Vector3(1.35f, .9f, 1.1f), stone, true);
        Box(forge, "AnvilWaist", new Vector3(0, 1f, 1.1f), new Vector3(.55f, .55f, .6f), gold);
        Box(forge, "AnvilTop", new Vector3(0, 1.36f, 1.1f), new Vector3(2f, .24f, .9f), gold);
        Part(forge, "AnvilHorn", "Cone", new Vector3(1.1f, 1.35f, 1.1f), new Vector3(.5f, 1f, .5f), gold, false, new Vector3(0, 0, -90));
        Box(forge, "CoalBrazier", new Vector3(-2.8f, .45f, 1.5f), new Vector3(1.5f, .9f, 1.5f), stone);
        Part(forge, "ForgeGlow", "Crystal", new Vector3(-2.8f, 1.1f, 1.5f), new Vector3(1.1f, 1.2f, 1.1f), glow);
        Lamp(forge, new Vector3(-3.5f, 0, -.6f));
        if (chapter == 0) return;
        // The anvil and the fire are struck as well as pressed: in VR the blade's blow on the anvil is the forging,
        // and on the fire the refining.
        ForgeCaptions[chapter - 1] = Prompt(forge, "ForgeWeapon", new Vector3(0, 1.1f, 1.1f), new Vector3(2.6f, 2.4f, 2.2f), new Vector3(-.1f, 2.3f, 1.1f),
            "» 锻造 " + GearNames[chapter] + "\n12 " + ShortMaterial(chapter) + " · 3 精粹", 4, chapter, 0, 6f, 2.8f, 2, Ember, null, true).caption;
        RefineCaptions[chapter - 1] = Prompt(forge, "RefineWeapon", new Vector3(-2.8f, 1f, 1.5f), new Vector3(1.8f, 2.2f, 1.8f), new Vector3(-2.8f, 2.3f, 1.5f),
            "精炼 · 点亮本章的灯后", 5, chapter, 0, 6f, 2.4f, 1, IvoryText, null, true).caption;
    }

    private static void BuildTraining(Transform parent)
    {
        // West of the fire: three training posts and the legend that teaches what the ground is saying.
        Transform training = Group(parent, "TrainingDummies", new Vector3(-15, 0, 0));
        HintBoard(training, "TrainingGuide", new Vector3(0, 3f, 2.9f), Vector3.zero, "演武场", 7, 0, 11f, 1.9f, Danger, true);
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 5f;
            Transform dummy = Group(training, "TrainingDummy_" + i, new Vector3(x, 0, -7.5f));
            Part(dummy, "Foot", "Column", new Vector3(0, .12f, 0), new Vector3(1.7f, .24f, 1.7f), stone, true);
            Box(dummy, "Body", new Vector3(0, 1.15f, 0), new Vector3(.7f, 1.7f, .5f), wood);
            Part(dummy, "Head", "Orb", new Vector3(0, 2.3f, 0), Vector3.one * .7f, white);
            Box(dummy, "Arms", new Vector3(0, 1.75f, 0), new Vector3(2.2f, .2f, .2f), wood, false);
            Emblem(dummy, new Vector3(0, 1.4f, -.3f), i + 1, gold, .65f);
            Button(dummy, "Practice", new Vector3(0, .85f, -1.5f), i == 0 ? "» 练攻击" : i == 1 ? "» 练格挡" : "» 练技能", i == 0 ? 11 : i == 1 ? 10 : 12, 0, 0, default(Vector3), i == 1 ? 2 : 3, 2f);
            Part(dummy, "TelegraphShape", i == 0 ? "Block" : i == 1 ? "Fan" : "ThinRing", new Vector3(0, .025f, -3.8f), i == 0 ? new Vector3(1.2f,.03f,3f) : new Vector3(2f,.03f,2f), warning);
        }
    }

    private static void BuildHelp(Transform parent)
    {
        Transform help = Group(parent, "HelpAndPaperBird", new Vector3(-25, 0, 1));
        // The bird perches above its board, out of the text.
        Part(help, "BirdBody", "Crystal", new Vector3(0, 4.25f, .2f), new Vector3(.5f, .7f, .6f), white, false, new Vector3(0, 0, 90));
        for (int s = -1; s <= 1; s += 2)
            Part(help, "PaperWing", "Crystal", new Vector3(s * .5f, 4.35f, .2f), new Vector3(.9f, .15f, .6f), gold);
        Part(help, "BirdPerch", "Column", new Vector3(0, 3.75f, .2f), new Vector3(.08f, .5f, .08f), wood);
        Board(help, "Comfort", new Vector3(0, 2.5f, .2f), Vector3.zero, "纸鸟 · 提醒",
            "队友倒下时，靠近停留 <color=#F5C95C>3 秒</color>把他扶起。\n全队倒下，回到上一个休息处重来。\n<color=#F5C95C>材料不会丢</color>；全程不用跳跃或说话。", 5.4f, 2.3f, Tide, true);
        string[] pings = { "集合", "危险", "这里有机关", "需要帮助" };
        for (int i = 0; i < 4; i++) Button(help, "Ping_" + i, new Vector3(-3.3f + i * 2.2f, 1.1f, -1.1f), "» " + pings[i], 20, i, 0, default(Vector3), 5, 2.1f);
        // For whoever has not found the stick or the key yet: the same call for the weapon.
        Button(help, "CallWeapon", new Vector3(-2.4f, 1.1f, -3), "» 召唤武器", 15, 0, 0, default(Vector3), 2, 2.4f);
        Button(help, "Potion", new Vector3(0, 1.1f, -3), "» 治疗瓶", 9, 0, 0, default(Vector3), 0, 2.4f);
        Button(help, "Block", new Vector3(2.4f, 1.1f, -3), "» 格挡", 10, 0, 0, default(Vector3), 2, 2.4f);
        // A plain colophon: the world's name and the one credit the font licence asks for in public.
        Label(help, "Credits", new Vector3(0, 1.6f, 3f), "七灯归途 · Seven Lanterns Homeward\n字体 Noto Sans CJK SC · SIL Open Font License 1.1", 14f, 1.4f, 24, new Vector3(0,180,0), true, null, GoldText);
    }

    private static string ShortMaterial(int chapter)
    {
        // Material names as the HUD shows them, kept short for a two-line button.
        string[] names = { "藤纤维", "石屑", "凝潮珠", "铁片", "镜银", "晶片", "星烬" };
        return names[Mathf.Clamp(chapter, 1, 7) - 1];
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
