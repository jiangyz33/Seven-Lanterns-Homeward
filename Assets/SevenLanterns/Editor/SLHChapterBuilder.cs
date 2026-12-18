#if UNITY_EDITOR
using System;
using UnityEngine;

public static partial class SevenLanternsWorldBuilder
{
    private static readonly Vector3[][] Layouts = {
        new[]{ new Vector3(-22,0,0),new Vector3(-22,0,22),new Vector3(-22,0,46),new Vector3(0,0,46),new Vector3(22,0,46),new Vector3(22,0,70),new Vector3(0,0,70),new Vector3(0,0,104) },
        new[]{ new Vector3(0,0,0),new Vector3(-22,0,22),new Vector3(-22,1,46),new Vector3(2,1,46),new Vector3(26,1,46),new Vector3(26,2,70),new Vector3(2,2,70),new Vector3(2,2,106) },
        new[]{ new Vector3(0,0,0),new Vector3(-24,0,24),new Vector3(0,0,48),new Vector3(24,0,48),new Vector3(24,0,76),new Vector3(0,0,76),new Vector3(-24,0,76),new Vector3(-24,0,112) },
        new[]{ new Vector3(0,0,0),new Vector3(-22,0,24),new Vector3(2,0,24),new Vector3(2,0,50),new Vector3(26,0,50),new Vector3(26,0,76),new Vector3(2,0,76),new Vector3(2,0,112) },
        new[]{ new Vector3(0,0,0),new Vector3(0,0,24),new Vector3(-26,0,24),new Vector3(-26,0,50),new Vector3(0,0,50),new Vector3(26,0,50),new Vector3(26,0,78),new Vector3(26,0,114) },
        new[]{ new Vector3(0,0,0),new Vector3(0,0,24),new Vector3(24,1.2f,24),new Vector3(24,1.2f,48),new Vector3(0,2.4f,48),new Vector3(0,2.4f,72),new Vector3(24,3.6f,72),new Vector3(24,3.6f,108) },
        new[]{ new Vector3(0,0,0),new Vector3(-24,0,24),new Vector3(0,0,48),new Vector3(24,0,48),new Vector3(24,0,80),new Vector3(0,0,104),new Vector3(-24,0,104),new Vector3(-24,0,140) }
    };
    private static readonly string[][] RoomNames = {
        new[]{"林间驿站","树穴小径","三叉林道","荆棘祭所","守根锻台","根系地道","森灯圣所","鹿王庭院"},
        new[]{"峡口","低层采石场","吊臂工地","废弃吊桥","风闸工坊","去回风廊","避风圣所","石鹫巢台"},
        new[]{"潮门前庭","左翼水闸","中央泵房","右翼水闸","潮纹锻台","凝潮水道","静潮圣所","潮钟大厅"},
        new[]{"废料入口","拆解场","装配车间","冷却水道","主锻炉","破壳管廊","熄火圣所","巨匠平台"},
        new[]{"月影前庭","迎宾厅","镜廊","月光书房","银月锻台","现实镜影厅","静月圣所","无面宴会厅"},
        new[]{"下层继电室","导电外廊","中层机房","追雷回廊","雷纹锻台","三柱导雷庭","避雷圣所","塔顶平台"},
        new[]{"入口长廊","植物风闸试炼","潮水熔炉试炼","镜影导电试炼","初火锻台","六能回响廊","归途圣所","中央灯台"}
    };
    private static readonly string[] PuzzleInstructions = {
        "断根斩：切断藤结 0 → 1。藤线连接石门，实心叶片是可切位置。",
        "回风环：风闸 0 → 去程开关 1 → 回程开关 2。三翼与箭头同时指示顺序。",
        "凝潮：水道 0 → 1，二十秒内完成；冰面有固定安全底板，不要求跳跃。",
        "冷却—破壳：节点 0 用凝潮降温，再节点 1 用重锤破开矿渣。旧能力可由护符调用。",
        "看完整实心月环：0 → 镜门 3 → 对应实心月纹 2。断裂环印是假身。",
        "墙上导线：0 → 2 → 1。操作错误仅重置本段线路，无伤害惩罚。",
        "回访三间试炼：0断根、1驻风、2凝潮、3裂炉、4照影、5跃雷。六种护符依次响应。"
    };
    private static readonly string[] BossInstructions = {
        "缠根鹿王：切三处种床藤结，利用粗根打断冲撞。胸口灯核低位可近战；也可格挡削架势。",
        "裂翼石鹫：三座固定栖点与风闸。关闭风闸使起飞失败；真俯冲双翼全展，假动作仅单翼。",
        "深铃水母：抽水时三道水流，凝结其中两道。环形水波留步行缺口；不要求跳跃。",
        "废炉巨匠：冷却节点与双侧装甲。两侧破裂才打开胸核；观察地面轮流过热的顺序。",
        "无面舞者：完整实心脚印＋稳定面具裂纹是真身，断环是假。照影标记或格挡突进制造破绽。",
        "断翼雷使：三根避雷柱。引导1.2秒落雷充能，或用雷索枪补充；三柱充能后露出灯核。",
        "最后的守灯人：先基础格挡，后按三组双能力回响破局；熄灯时8秒内点安全灯（1/2/3盏随人数）。"
    };

    private static void BuildChapter(int chapter)
    {
        Vector3 origin = new Vector3(((chapter - 1) % 4) * 220f, 0, 220f + ((chapter - 1) / 4) * 230f);
        Transform region = Group(world.transform, "Region_" + chapter + "_" + ChapterNames[chapter], origin); regions[chapter] = region.gameObject;
        Vector3[] p = Layouts[chapter - 1];
        Material accent = SLHGeneratedArt.Material("Chapter" + chapter + "_Accent", RegionColors[chapter], .12f);
        Material floor = SLHGeneratedArt.Material("Chapter" + chapter + "_Floor", Color.Lerp(RegionColors[chapter], new Color(.25f,.29f,.27f), .55f));
        Material scenery = SLHGeneratedArt.Material("Chapter" + chapter + "_Scenery", Color.Lerp(RegionColors[chapter], Color.black, .23f));
        bool[,] doors = new bool[8,4];
        for (int i=0;i<7;i++) MarkDoors(doors,i,i+1,p[i],p[i+1]);
        // Shortcuts are fixed teleport stations; do not cut unused rail openings.
        Transform[] rooms = new Transform[8];
        for (int i=0;i<8;i++)
        {
            rooms[i] = Group(region, "Room_" + i + "_" + RoomNames[chapter-1][i], p[i]);
            BuildRoom(rooms[i], chapter, i, i==7 ? 32f:20f, i==7 ? 30f:20f, doors, floor, accent);
            FurnishRoom(rooms[i],chapter,i,accent,scenery);
        }
        for (int i=0;i<7;i++) Connect(region, "MainRoute_"+i+"_"+(i+1), p[i],p[i+1],i==7?16f:10f,i+1==7?15f:10f, floor,accent);
        Transform shortcut = Group(rooms[6], "Shortcut_FixedTeleport", new Vector3(5,0,-4));
        Transform destination = Group(rooms[4], "ShortcutDestination_Forge", new Vector3(0,.18f,-4));
        shortcuts[chapter-1] = Barrier(shortcut, "ShortcutBarrier", new Vector3(0,1.5f,1.2f), Vector3.forward, accent);
        SLHInteraction toForge = Button(shortcut,"ShortcutToForge",new Vector3(0,1.05f,0),"机关完成后：捷径返回锻台",22,0,chapter);
        Required(toForge,"destination",destination);
        SLHInteraction toSanctuary = Button(rooms[4],"ShortcutToSanctuary",new Vector3(-5,1.05f,-3),"机关完成后：捷径返回圣所",22,0,chapter);
        Required(toSanctuary,"destination",checkpoints[(chapter-1)*3+2] == null ? Group(rooms[6],"ShortcutDestination_Sanctuary",new Vector3(0,.18f,-4)) : checkpoints[(chapter-1)*3+2]);
        Label(rooms[6],"ShortcutHint",new Vector3(5,2.1f,-4),"固定捷径灯台\n机关完成后，安全阶段可往返锻台",5.2f,1.1f,28);
        gates[(chapter-1)*3] = Barrier(region,"Gate_CombatToForge",RouteGatePosition(p[3],p[4],10),RouteGateDirection(p[3],p[4]),accent);
        gates[(chapter-1)*3+1] = Barrier(region,"Gate_PuzzleToSanctuary",RouteGatePosition(p[5],p[6],10),RouteGateDirection(p[5],p[6]),accent);
        gates[(chapter-1)*3+2] = Barrier(region,"Gate_BossEntry",RouteGatePosition(p[6],p[7],10),RouteGateDirection(p[6],p[7]),accent);

        checkpoints[(chapter-1)*3] = Group(rooms[0],"Checkpoint_Entrance",new Vector3(0,.18f,-4));
        checkpoints[(chapter-1)*3+1] = Group(rooms[4],"Checkpoint_Forge",new Vector3(0,.18f,-5));
        checkpoints[(chapter-1)*3+2] = Group(rooms[6],"Checkpoint_Sanctuary",new Vector3(0,.18f,-4));
        arenas[chapter-1] = Group(rooms[7],"BossArenaCenter",new Vector3(0,.1f,0));
        encounters[(chapter-1)*3] = Group(rooms[2],"EncounterCenter_Ordinary",new Vector3(0,.1f,0));
        encounters[(chapter-1)*3+1] = Group(rooms[3],"EncounterCenter_Elite",new Vector3(0,.1f,0));
        encounters[(chapter-1)*3+2] = arenas[chapter-1];
        Label(rooms[0],"ArrivalBriefing",new Vector3(0,2.5f,7),chapter+"  "+ChapterNames[chapter]+" · "+Symbols[chapter]+"\n清理普通敌人 → 精英 → 锻造 → 能力机关 → 圣所 → Boss → 修复界灯\n本关武器："+WeaponNames[chapter],8.7f,2.4f,31);
        Button(rooms[0],"StartEncounter",new Vector3(0,1.1f,3.5f),"准备完毕：开始必经遭遇",3,0,chapter);
        Trigger(rooms[0],"EncounterEntryTrigger",new Vector3(0,1.1f,5),new Vector3(4,2.2f,1),3,chapter);
        Button(rooms[0],"ReturnCamp_Entrance",new Vector3(-5,1.1f,-4),"返回余灯驿站（安全时）",8,0,chapter);
        BuildForge(rooms[4],Vector3.zero,chapter);
        BuildMechanisms(chapter,rooms,accent,scenery);
        BuildSecret(chapter,rooms,accent,false);
        BuildSecret(chapter,rooms,accent,true);
        Label(rooms[6],"SanctuaryRules",new Vector3(0,2.6f,5),"Boss 前安全圣所\n生命、专注、两瓶药已补满；可更换武器与特性\n主机开始Boss后名单锁定。失败回这里，材料与解锁保留。",9f,2f,30);
        Button(rooms[6],"BeginBoss",new Vector3(0,1.1f,2),"队伍准备：挑战守护者",3,0,chapter);
        Button(rooms[6],"ReturnCamp_Sanctuary",new Vector3(-5,1.1f,-2),"安全返回营地",8,0,chapter);
        for(int s=0;s<3;s++) Button(rooms[6],"QuickSlot_"+s,new Vector3(-2.3f+s*2.3f,1.1f,-5),"快捷位 "+(s+1),13,s);
        Label(rooms[7],"BossMechanicGuide",new Vector3(0,3.2f,13),BossInstructions[chapter-1]+"\n长条=直线 · 扇面=横扫 · 环形=范围；普通武器均可积累架势破绽。",15f,2f,32);
        Transform lamp=Group(rooms[7],"BoundaryLamp_Repair",new Vector3(0,0,10));
        Part(lamp,"LampPedestal","HexColumn",new Vector3(0,.4f,0),new Vector3(2.4f,.8f,2.4f),stone,true);
        Part(lamp,"BoundaryLampCore","Crystal",new Vector3(0,2,0),new Vector3(1.2f,2.3f,1.2f),accent);
        Part(lamp,"BoundaryLampCrown","Ring",new Vector3(0,3.2f,0),new Vector3(2.1f,1.2f,2.1f),gold);
        Button(lamp,"RepairBoundaryLamp",new Vector3(0,1.05f,-1.2f),"击败Boss后：修复界灯",7,0,chapter);
        Button(lamp,"ReturnAfterVictory",new Vector3(3,1.05f,-1.2f),"结算后返回营地",8,0,chapter);
        AddBoard(chapter, Label(rooms[0],"RegionStatusBoard",new Vector3(6.7f,2.2f,2),"当前目标与队伍状态",5f,2.3f,28));
        AddBoard(chapter, Label(rooms[4],"ForgeStatusBoard",new Vector3(6.5f,2.4f,3),"材料与精粹进度",5f,2.5f,28));
        AddBoard(chapter, Label(rooms[6],"SanctuaryStatusBoard",new Vector3(6.5f,2.4f,3),"Boss 状态与队伍准备",5f,2.5f,28));
        AddBoard(chapter, Label(rooms[7],"BossHealthBoard",new Vector3(-11,3.2f,9),"Boss 生命、架势与机制",8f,2.7f,30));
    }

    private static void MarkDoors(bool[,] doors,int a,int b,Vector3 p,Vector3 q)
    {
        Vector3 d=q-p;
        if(Mathf.Abs(d.x)>.01f) { doors[a,d.x>0?0:1]=true; doors[b,Mathf.Abs(d.z)>.01f?(d.z>0?3:2):(d.x>0?1:0)]=true; }
        else { doors[a,d.z>0?2:3]=true; doors[b,d.z>0?3:2]=true; }
    }
    private static void BuildRoom(Transform room,int chapter,int index,float width,float depth,bool[,] doors,Material floor,Material accent)
    {
        Box(room,"Floor_C"+chapter+"_R"+index,new Vector3(0,-.4f,0),new Vector3(width,.8f,depth),floor);
        Part(room,"ChapterFloorSeal","ThinRing",new Vector3(0,.022f,0),new Vector3(index==7?20:8,.1f,index==7?20:8),accent);
        for(int side=0;side<4;side++)
        {
            bool x=side<2; float edge=(x?width:depth)*.5f-.16f;
            float sign=side==0||side==2?1:-1, span=x?depth:width;
            float segment=(span-7f)*.5f;
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 p=x?new Vector3(sign*edge,.6f,s*(3.5f+segment*.5f)):new Vector3(s*(3.5f+segment*.5f),.6f,sign*edge);
                Box(room,"Rail_RoomEdge",p,x?new Vector3(.3f,1.2f,segment):new Vector3(segment,1.2f,.3f),dark);
                Box(room,"GoldRailCap",p+Vector3.up*.63f,x?new Vector3(.34f,.1f,segment):new Vector3(segment,.1f,.34f),gold,false);
            }
            if(!doors[index,side]) Box(room,"Rail_UnusedDoor",x?new Vector3(sign*edge,.6f,0):new Vector3(0,.6f,sign*edge),x?new Vector3(.3f,1.2f,7):new Vector3(7,1.2f,.3f),dark);
        }
        Label(room,"RoomTitle",new Vector3(-5.8f,2.8f,-7.7f),(index+1)+" / 8  "+RoomNames[chapter-1][index],7f,.8f,28,new Vector3(0,180,0));
        for(int s=-1;s<=1;s+=2) Lamp(room,new Vector3(s*(width*.5f-1.3f),0,-depth*.5f+1.3f),accent,2.5f);
    }

    private static Transform Connect(Transform parent,string name,Vector3 a,Vector3 b,float radiusA,float radiusB,Material floor,Material accent)
    {
        Transform route=Group(parent,name); Vector3 d=b-a;
        if(Mathf.Abs(d.x)>.01f&&Mathf.Abs(d.z)>.01f)
        {
            Vector3 elbow=new Vector3(b.x,a.y,b.z==a.z?a.z:a.z);
            Vector3 start=a+Vector3.right*Mathf.Sign(d.x)*(radiusA-.2f);
            Vector3 end=b-Vector3.forward*Mathf.Sign(d.z)*(radiusB-.2f);
            WalkSegment(route,start,elbow,floor,accent);
            WalkSegment(route,elbow,end,floor,accent);
        }
        else
        {
            Vector3 flat=new Vector3(d.x,0,d.z).normalized;
            WalkSegment(route,a+flat*(radiusA-.2f),b-flat*(radiusB-.2f),floor,accent);
        }
        return route;
    }
    private static void WalkSegment(Transform parent,Vector3 a,Vector3 b,Material floor,Material accent)
    {
        Vector3 flat=new Vector3(b.x-a.x,0,b.z-a.z); float length=flat.magnitude;
        if(length<.1f) return;
        Vector3 center=(a+b)*.5f; Transform segment=Group(parent,"WalkableSegment_"+serial++,center);
        segment.localRotation=Quaternion.LookRotation(flat.normalized,Vector3.up);
        float rise=b.y-a.y;
        if(Mathf.Abs(rise)<.01f) Box(segment,"Floor_Corridor",new Vector3(0,-.28f,0),new Vector3(5f,.56f,length+.4f),floor);
        else
        {
            // Constant-thickness tilted solid. Its upper plane passes exactly through a and b.
            float slope=Mathf.Atan2(rise,length);
            float thickness=.56f;
            GameObject ramp=Box(segment,"Floor_AccessibleRamp",new Vector3(0,-thickness/(2f*Mathf.Cos(slope)),0),new Vector3(5f,thickness,Mathf.Sqrt(length*length+rise*rise)+.4f),floor);
            ramp.transform.localRotation=Quaternion.Euler(-slope*Mathf.Rad2Deg,0,0);
        }
        for(int s=-1;s<=1;s+=2)
        {
            GameObject rail=Box(segment,"Rail_Corridor",new Vector3(s*2.4f,.64f,0),new Vector3(.22f,1.28f,length+.3f),dark);
            rail.transform.localRotation=Quaternion.Euler(-Mathf.Atan2(rise,length)*Mathf.Rad2Deg,0,0);
        }
        Arrow(segment,new Vector3(0,.055f,0),Vector3.forward,accent);
    }
    private static Vector3 RouteGateDirection(Vector3 a,Vector3 b)
    { return Mathf.Abs(b.x-a.x)>.01f?Vector3.right*Mathf.Sign(b.x-a.x):Vector3.forward*Mathf.Sign(b.z-a.z); }
    private static Vector3 RouteGatePosition(Vector3 a,Vector3 b,float radius)
    { return a+RouteGateDirection(a,b)*(radius+1f)+Vector3.up*1.5f; }
    private static GameObject Barrier(Transform parent,string name,Vector3 position,Vector3 direction,Material accent)
    {
        Transform root=Group(parent,name,position); root.localRotation=Quaternion.LookRotation(direction,Vector3.up);
        Box(root,"GateCollider",Vector3.zero,new Vector3(5.4f,3f,.45f),dark);
        for(int i=-2;i<=2;i++) Box(root,"GateLanternBar",new Vector3(i,0,-.27f),new Vector3(.12f,2.8f,.12f),accent,false);
        Emblem(root,new Vector3(0,.3f,-.4f),7,gold,.65f);
        return root.gameObject;
    }

    private static void FurnishRoom(Transform room,int chapter,int index,Material accent,Material scenery)
    {
        if(index==7) { FurnishArena(room,chapter,accent,scenery); return; }
        // Props stay on the edges: every main path retains at least a4m clear walking band.
        if(chapter==1)
        {
            Tree(room,new Vector3(-7,0,6),scenery,.9f); Tree(room,new Vector3(7,0,5),accent,.75f);
            for(int i=0;i<3;i++) Box(room,"RootConnection",new Vector3(-7+i*.7f,.18f,-4),new Vector3(.22f,.36f,5),wood,false).transform.localRotation=Quaternion.Euler(0,i*18,0);
            if(index==1) Part(room,"TreeHollowArch","Ring",new Vector3(0,3,0),new Vector3(6,1,6),wood,false,new Vector3(90,0,0));
            if(index==3) for(int s=-1;s<=1;s+=2) Part(room,"ThornPillar","Crystal",new Vector3(s*6,1.2f,2),new Vector3(1.2f,2.4f,1.2f),scenery,true);
        }
        else if(chapter==2)
        {
            for(int i=0;i<3;i++) Part(room,"QuarryRock","Crystal",new Vector3(-7+i*.5f,1.3f,-5+i*3.5f),new Vector3(2.5f,3+i*.6f,2.2f),scenery,true);
            Part(room,"CraneMast","Column",new Vector3(6,3.6f,5),new Vector3(.5f,7.2f,.5f),gold,true);
            Box(room,"CraneBoom",new Vector3(3.5f,7.2f,5),new Vector3(6,.3f,.4f),wood,false);
            Box(room,"WindFlag",new Vector3(6,5.7f,3.8f),new Vector3(.08f,1.4f,2.2f),accent,false);
            if(index==3) for(int s=-1;s<=1;s+=2) Box(room,"BridgeCable",new Vector3(s*3,2.4f,0),new Vector3(.12f,.12f,16),gold,false);
        }
        else if(chapter==3)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Part(room,"TidePillar","Column",new Vector3(s*7,2.5f,5),new Vector3(.9f,5,.9f),stone,true);
                Box(room,"ShallowWaterChannel",new Vector3(s*7,.025f,-1),new Vector3(2,.05f,10),accent,false);
            }
            Part(room,"PumpFlywheel","Ring",new Vector3(6,1.5f,-5),new Vector3(2.2f,.4f,2.2f),gold,false,new Vector3(90,0,0));
            if(index==2) Label(room,"PumpMap",new Vector3(0,2.4f,7),"左翼水闸 ← 中央泵房 → 右翼水闸\n水面浅底，沿岸边白色水滴路线前行",7f,1.3f,30);
        }
        else if(chapter==4)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Part(room,"CoolingPipe","Column",new Vector3(s*7,1.3f,0),new Vector3(.7f,13,.7f),gold,false,new Vector3(90,0,0));
                Box(room,"FoundryVat",new Vector3(s*7,.8f,5.7f),new Vector3(2.8f,1.6f,3),scenery);
                Box(room,"ContainedFurnaceGlow",new Vector3(s*7,1.65f,5.7f),new Vector3(2.4f,.1f,2.6f),glow,false);
            }
            Part(room,"StationaryGear","Ring",new Vector3(-6,2.5f,-5),new Vector3(3.1f,.7f,3.1f),gold,false,new Vector3(90,0,0));
        }
        else if(chapter==5)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Box(room,"LibraryShelf",new Vector3(s*7,1.5f,3),new Vector3(1.1f,3,7),wood);
                for(int j=0;j<6;j++) Box(room,"StylizedBook",new Vector3(s*6.4f,.8f+(j%2)*1.2f,0+(j/2)*2),new Vector3(.18f,.8f,1.1f),j%2==0?accent:white,false);
                Box(room,"StaticMirrorFrame",new Vector3(s*7,2,-5),new Vector3(2.5f,3.5f,.22f),gold);
                Box(room,"StaticMirror_NoRealtimeReflection",new Vector3(s*7,2,-5.14f),new Vector3(2.1f,3.1f,.05f),scenery,false);
                Part(room,"MoonWindow","Ring",new Vector3(s*7,3.5f,6.5f),new Vector3(2.5f,.2f,2.5f),white,false,new Vector3(90,0,0));
            }
        }
        else if(chapter==6)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Part(room,"TowerButtress","HexColumn",new Vector3(s*7,3.5f,6),new Vector3(1.2f,7,1.2f),scenery,true);
                Part(room,"Capacitor","Column",new Vector3(s*7,1.25f,-4),new Vector3(1.3f,2.5f,1.3f),accent,true);
                for(int j=0;j<3;j++) Part(room,"CapacitorRing","Ring",new Vector3(s*7,.5f+j*.7f,-4),new Vector3(1.6f,.7f,1.6f),gold);
            }
            if(index==5) Label(room,"ThreeRodCircuit",new Vector3(0,2.8f,7),"导雷线路\n① 0 ━━━ ③ 2 ━━━ ② 1\n按顺序充能；错误只重置本段",8f,2f,34);
        }
        else
        {
            for(int s=-1;s<=1;s+=2)
            {
                Part(room,"ReassembledAncientColumn","HexColumn",new Vector3(s*7,2.5f,5),new Vector3(1.1f,5,1.1f),stone,true);
                Emblem(room,new Vector3(s*7,2.5f,4.3f),Mathf.Clamp(index*2+s+1,1,7),accent,1.2f);
            }
            if(index==1) { Tree(room,new Vector3(-6,0,-4),green,.65f); Part(room,"WindEcho","Ring",new Vector3(6,2,-4),new Vector3(2,.3f,2),gold,false,new Vector3(90,0,0)); }
            if(index==2) { Box(room,"WaterEcho",new Vector3(-7,.06f,-3),new Vector3(3,.1f,7),SLHGeneratedArt.Material("EchoWater",RegionColors[3]),false); Box(room,"FurnaceEcho",new Vector3(7,.8f,-3),new Vector3(2,1.6f,2),gold); }
            if(index==3) { Emblem(room,new Vector3(-7,2,-3),5,white,2); Emblem(room,new Vector3(7,2,-3),6,gold,2); }
        }
        if(index==6) { Bench(room,new Vector3(-6,0,3)); Bench(room,new Vector3(6,0,3)); }
    }

    private static void FurnishArena(Transform room,int chapter,Material accent,Material scenery)
    {
        Part(room,"ArenaOuterReadabilityRing","ThinRing",new Vector3(0,.032f,0),new Vector3(26,.2f,26),gold);
        if(chapter==1)
        {
            for(int i=0;i<3;i++) { float a=i*Mathf.PI*2/3; Vector3 p=new Vector3(Mathf.Sin(a)*11,0,Mathf.Cos(a)*11); Part(room,"RootSeedbed","Ring",p+Vector3.up*.15f,new Vector3(3,1,3),wood); Tree(room,p,scenery,.65f); }
            Part(room,"DistantForestBell","Bell",new Vector3(12,5,10),new Vector3(3,4,3),gold);
        }
        if(chapter==2) for(int i=0;i<3;i++) { float a=i*Mathf.PI*2/3; Part(room,"GryphonFixedPerch","HexColumn",new Vector3(Mathf.Sin(a)*12,1,Mathf.Cos(a)*10),new Vector3(2.4f,2,2.4f),scenery,true); }
        if(chapter==3) for(int i=0;i<3;i++) { float x=(i-1)*7; Box(room,"ReadableWaterStream",new Vector3(x,.035f,0),new Vector3(1.2f,.07f,20),accent,false); }
        if(chapter==4) for(int i=0;i<4;i++) { float a=i*Mathf.PI*.5f; Box(room,"HeatSectorInset",new Vector3(Mathf.Sin(a)*7,.02f,Mathf.Cos(a)*7),new Vector3(5,.04f,5),i%2==0?scenery:accent,false); }
        if(chapter==5) for(int i=0;i<3;i++) { float x=(i-1)*7; Part(room,i==1?"TrueSolidFootprint":"FalseBrokenFootprint",i==1?"Ring":"BrokenRing",new Vector3(x,.05f,2),new Vector3(2,.2f,2),white); }
        if(chapter==6) for(int i=0;i<3;i++) { float a=i*Mathf.PI*2/3; Vector3 p=new Vector3(Mathf.Sin(a)*9,0,Mathf.Cos(a)*9); Part(room,"LightningRod","Column",p+Vector3.up*2.5f,new Vector3(.35f,5,.35f),gold,true); Part(room,"RodCrown","Crystal",p+Vector3.up*5,new Vector3(.9f,1.2f,.9f),accent); }
        if(chapter==7) for(int i=0;i<7;i++) { float a=i*Mathf.PI*2/7; Vector3 p=new Vector3(Mathf.Sin(a)*12,0,Mathf.Cos(a)*12); Lamp(room,p,SLHGeneratedArt.Material("FinalEcho"+i,RegionColors[Mathf.Min(7,i+1)],.35f),3.5f); }
    }

    private static void BuildMechanisms(int chapter,Transform[] rooms,Material accent,Material scenery)
    {
        Label(rooms[5],"PuzzleInstructions",new Vector3(0,3.2f,7.7f),PuzzleInstructions[chapter-1]+"\n手持特色武器或在固定印记用回响护符；所有按钮均在正常伸手高度。",10f,2f,31);
        for(int n=0;n<8;n++)
        {
            Transform room=chapter==7&&n<6?rooms[1+n/2]:rooms[5];
            Vector3 position=new Vector3(-5+(n%4)*3.3f,.1f,n<4?2.5f:-3f);
            if(chapter==7&&n<6) position=new Vector3(n%2==0?-4:4,.1f,0);
            if(n==6) { room=rooms[2]; position=new Vector3(-5,.1f,-4); }
            if(n==7) { room=rooms[0]; position=new Vector3(5,.1f,0); }
            Transform anchor=Group(room,"PuzzleNodeAnchor_"+n,position); nodes[(chapter-1)*8+n]=anchor;
            int symbol=chapter==7&&n<6?n+1:chapter;
            BuildNodeObject(anchor,chapter,n,symbol,accent,scenery,false);
            float a=(-130+n*37)*Mathf.Deg2Rad;
            Transform bossAnchor=Group(rooms[7],"BossNodeAnchor_"+n,new Vector3(Mathf.Sin(a)*8.5f,.1f,Mathf.Cos(a)*8.5f));
            bossNodes[(chapter-1)*8+n]=bossAnchor;
            BuildNodeObject(bossAnchor,chapter,n,symbol,accent,scenery,true);
        }
    }
    private static void BuildNodeObject(Transform anchor,int chapter,int n,int symbol,Material accent,Material scenery,bool boss)
    {
        Part(anchor,"NodePedestal","HexColumn",new Vector3(0,.25f,0),new Vector3(.8f,.5f,.8f),stone,true);
        Transform off=Group(anchor,"Unsolved_"+n);
        Part(off,"UnsolvedSeal",chapter==5&&n!=0&&n!=2?"BrokenRing":"Ring",new Vector3(0,.62f,0),new Vector3(.9f,.3f,.9f),scenery);
        Emblem(off,new Vector3(0,1.3f,.1f),symbol,accent,.7f);
        Transform on=Group(anchor,"Solved_"+n);
        Part(on,"LitSeal","Ring",new Vector3(0,.65f,0),new Vector3(1f,.3f,1f),glow);
        Part(on,"LitCrystal","Crystal",new Vector3(0,1.15f,0),new Vector3(.45f,.8f,.45f),glow);
        on.gameObject.SetActive(false);
        int visualIndex=(chapter-1)*8+n;
        if(boss) { bossNodeOff[visualIndex]=off.gameObject; bossNodeOn[visualIndex]=on.gameObject; }
        else { nodeOff[visualIndex]=off.gameObject; nodeOn[visualIndex]=on.gameObject; }
        string caption=(boss?"Boss机关 ":"护符节点 ")+n+"\n"+NodeVerb(chapter,n,boss);
        Button(anchor,(boss?"BossNode_":"PuzzleNode_")+n,new Vector3(0,1,-.55f),caption,6,n,chapter);
        if(chapter==1) for(int s=-1;s<=1;s+=2) Box(off,"ConnectedRoot",new Vector3(s*.35f,.4f,.4f),new Vector3(.12f,.8f,.12f),wood,false).transform.localRotation=Quaternion.Euler(0,0,s*25);
        if(chapter==4) Box(off,"MarkedArmorPlate",new Vector3(0,.6f,.3f),new Vector3(1.2f,1.1f,.25f),gold,false);
        if(chapter==6) Part(off,"RodTip","Crystal",new Vector3(0,1.8f,0),new Vector3(.5f,.8f,.5f),accent);
    }
    private static string NodeVerb(int chapter,int n,bool boss)
    {
        if(n>=6) return boss?"安全灯 / 回响":"秘宝回响印记";
        if(chapter==7) return new[]{"断根","驻风","凝潮","裂炉","照影","跃雷"}[n];
        if(chapter==1) return "切断藤结 / 种床";
        if(chapter==2) return "关闭风闸 / 回风";
        if(chapter==3) return "凝结水道 / 冻流";
        if(chapter==4) return n==0?"凝潮冷却":"重锤破壳";
        if(chapter==5) return n==3?"切换镜门":(n==0||n==2?"实心真月纹":"断环假月纹");
        return "导电柱（0→2→1）";
    }
    private static void BuildSecret(int chapter,Transform[] rooms,Material accent,bool returning)
    {
        int n=returning?7:6; Transform anchor=nodes[(chapter-1)*8+n];
        Transform visual=Group(anchor,returning?"ReturnCollectibleVisual":"CurrentSecretVisual"); collectibles[(chapter-1)*2+(returning?1:0)]=visual.gameObject;
        Part(visual,"StoryReliquary","Crystal",new Vector3(0,1.9f,1.4f),new Vector3(.7f,1.2f,.7f),glow);
        if(returning)
        {
            for(int s=-1;s<=1;s+=2) Box(visual,"CrackedDoorFrame",new Vector3(s*1.2f,1.1f,1.2f),new Vector3(.45f,2.2f,.45f),stone);
            Box(visual,"AbilityLockLintel",new Vector3(0,2.4f,1.2f),new Vector3(2.9f,.4f,.5f),accent);
        }
        int required=returning?(chapter==1?4:chapter==3?5:chapter==5?6:Mathf.Min(7,chapter+1)):chapter;
        Label(visual,"SecretHint",new Vector3(0,2.9f,1.3f),returning?"回访收藏 · 暂不可取\n需要 "+WeaponNames[required]+" 的回响":"当场秘宝 · 守灯手记\n支路不消耗主线材料",4.8f,1.1f,26);
        Button(visual,returning?"CollectReturn":"CollectCurrent",new Vector3(0,.8f,-1.5f),returning?"回访收藏：调用回响":"打开秘宝 / 阅读手记",17,returning?1:0,chapter);
    }
}
#endif
