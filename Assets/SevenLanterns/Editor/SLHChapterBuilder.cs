#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.UI;

public static partial class SevenLanternsWorldBuilder
{
    // The rooms as they were first drawn for each chapter, in the chapter's own coordinates: eight rooms a side, the
    // eighth the guardian's. `Layouts` is these pushed apart where a wider room now meets a neighbour; every builder
    // and the validator read `Layouts`, never the seeds. Four of the seeds were moved three metres when the fighting
    // rooms were widened, so that a room and the one beyond its neighbour clear each other as well.
    private static readonly Vector3[][] LayoutSeeds = {
        new[]{ new Vector3(-22,0,0),new Vector3(-22,0,22),new Vector3(-22,0,46),new Vector3(0,0,46),new Vector3(22,0,46),new Vector3(22,0,73),new Vector3(0,0,73),new Vector3(0,0,107) },
        new[]{ new Vector3(0,0,0),new Vector3(-22,0,22),new Vector3(-22,1,46),new Vector3(2,1,46),new Vector3(26,1,46),new Vector3(26,2,73),new Vector3(2,2,73),new Vector3(2,2,109) },
        new[]{ new Vector3(0,0,0),new Vector3(-24,0,24),new Vector3(0,0,48),new Vector3(24,0,48),new Vector3(24,0,76),new Vector3(0,0,76),new Vector3(-24,0,76),new Vector3(-24,0,112) },
        new[]{ new Vector3(0,0,0),new Vector3(-22,0,27),new Vector3(2,0,27),new Vector3(2,0,50),new Vector3(26,0,50),new Vector3(26,0,77),new Vector3(2,0,77),new Vector3(2,0,113) },
        new[]{ new Vector3(0,0,0),new Vector3(0,0,24),new Vector3(-26,0,24),new Vector3(-26,0,50),new Vector3(0,0,50),new Vector3(26,0,50),new Vector3(26,0,78),new Vector3(26,0,114) },
        new[]{ new Vector3(0,0,0),new Vector3(0,0,24),new Vector3(24,1.2f,24),new Vector3(24,1.2f,48),new Vector3(0,2.4f,48),new Vector3(0,2.4f,75),new Vector3(24,3.6f,75),new Vector3(24,3.6f,108) },
        new[]{ new Vector3(0,0,0),new Vector3(-24,0,24),new Vector3(0,0,48),new Vector3(24,0,48),new Vector3(24,0,80),new Vector3(0,0,104),new Vector3(-24,0,104),new Vector3(-24,0,140) }
    };
    private static readonly Vector3[][] Layouts = {
        SpaceOut(LayoutSeeds[0]), SpaceOut(LayoutSeeds[1]), SpaceOut(LayoutSeeds[2]), SpaceOut(LayoutSeeds[3]),
        SpaceOut(LayoutSeeds[4]), SpaceOut(LayoutSeeds[5]), SpaceOut(LayoutSeeds[6])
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
    private static readonly string[] BossNames = { "缠根鹿王", "裂翼石鹫", "深铃水母", "废炉巨匠", "无面舞者", "断翼雷使", "最后的守灯人" };

    private static void BuildChapter(int chapter)
    {
        Vector3 origin = ChapterOrigin(chapter);
        basins.Clear(); basinFloors.Clear();
        Transform region = Group(world.transform, "Region_" + chapter + "_" + ChapterNames[chapter], origin); regions[chapter] = region.gameObject;
        Vector3[] p = Layouts[chapter - 1];
        Material accent = SLHGeneratedArt.Material("Chapter" + chapter + "_Accent", RegionColors[chapter], .12f);
        Material floor = FloorFor(chapter);
        Material scenery = SLHGeneratedArt.Material("Chapter" + chapter + "_Scenery", Color.Lerp(RegionColors[chapter], Color.black, .23f));
        Color spine = RegionColors[chapter];
        bool[,] doors = new bool[8,4];
        for(int i=0;i<7;i++) MarkDoors(doors,i,i+1,p[i],p[i+1]);
        // Shortcuts are fixed teleport stations; do not cut unused rail openings.
        Transform[] rooms = new Transform[8];
        for (int i=0;i<8;i++)
        {
            rooms[i] = Group(region, "Room_" + i + "_" + RoomNames[chapter-1][i], p[i]);
            Vector2 size = RoomSize(i);
            BuildRoom(rooms[i], chapter, i, size, doors, floor, accent, EntrySide(i, p));
            FurnishRoom(rooms[i],chapter,i,doors,accent,scenery);
        }
        for (int i=0;i<7;i++)
            Connect(region, "MainRoute_"+i+"_"+(i+1), chapter, i, p[i],p[i+1], floor,accent);
        // The ground, the grass and the woods around every room and path are one merged set per region.
        BuildOuter(region, chapter, 1f);
        BuildGround(region, chapter);
        // The sanctuary's shortcut gate faces the room centre. Its barrier stands between the visitor and the press
        // until the mechanism is solved.
        Transform shortcut = Group(rooms[6], "Shortcut_FixedTeleport", new Vector3(5,0,-4));
        shortcut.localRotation = Quaternion.Euler(0, 129f, 0);
        shortcuts[chapter-1] = Barrier(shortcut, "ShortcutBarrier", new Vector3(0,1.5f,-1.1f), Vector3.forward, accent);
        gates[(chapter-1)*3] = Barrier(region,"Gate_CombatToForge",RouteGatePosition(p[3],p[4],RoomHalf(3,Mathf.Abs(p[4].x-p[3].x)>.01f)),RouteGateDirection(p[3],p[4]),accent);
        gates[(chapter-1)*3+1] = Barrier(region,"Gate_PuzzleToSanctuary",RouteGatePosition(p[5],p[6],RoomHalf(5,Mathf.Abs(p[6].x-p[5].x)>.01f)),RouteGateDirection(p[5],p[6]),accent);
        gates[(chapter-1)*3+2] = Barrier(region,"Gate_BossEntry",RouteGatePosition(p[6],p[7],RoomHalf(6,Mathf.Abs(p[7].x-p[6].x)>.01f)),RouteGateDirection(p[6],p[7]),accent);

        // Where the authority spawns the party, where it counts an encounter as won, and where the guardian is fought.
        checkpoints[(chapter-1)*3] = Group(rooms[0],"Checkpoint_Entrance",new Vector3(0,.18f,-4));
        checkpoints[(chapter-1)*3+1] = Group(rooms[4],"Checkpoint_Forge",new Vector3(0,.18f,-3.5f));
        checkpoints[(chapter-1)*3+2] = Group(rooms[6],"Checkpoint_Sanctuary",new Vector3(0,.18f,-4));
        arenas[chapter-1] = Group(rooms[7],"BossArenaCenter",new Vector3(0,.1f,0));
        encounters[(chapter-1)*3] = Group(rooms[2],"EncounterCenter_Ordinary",new Vector3(0,.1f,0));
        encounters[(chapter-1)*3+1] = Group(rooms[3],"EncounterCenter_Elite",new Vector3(0,.1f,0));
        encounters[(chapter-1)*3+2] = arenas[chapter-1];

        // Nothing in a chapter stands on a board or a slab any more: what there is to press is a volume that takes the
        // press and words in the air over it, what there is to read is words in the air (SLHPrompts turns them to the
        // reader and shows them within reach). The words over the shortcut's two ends name a way that is shut until
        // the mechanism is solved; the authority rewrites them when it opens.
        SLHInteraction toForge = Prompt(shortcut, "ShortcutToForge", new Vector3(0,1.3f,0f), new Vector3(2.4f,2.6f,2f), new Vector3(0,2.1f,0f),
            "近路 · 修好机关后开启", 22, 0, chapter, 5f, 2.8f, 1, IvoryText);
        ShortcutCaptions[chapter-1] = toForge.caption;
        SLHInteraction toSanctuary = Prompt(rooms[4], "ShortcutToSanctuary", new Vector3(-5,1.3f,-3), new Vector3(2.4f,2.6f,2.4f), new Vector3(-5,2.1f,-3),
            "近路 · 修好机关后开启", 22, 0, chapter, 5f, 2.8f, 1, IvoryText);
        ShortcutBackCaptions[chapter-1] = toSanctuary.caption;
        // The shortcut back from the forge lands on the sanctuary's spawn point.
        Required(toSanctuary,"destination",checkpoints[(chapter-1)*3+2]);
        Required(toForge,"destination",checkpoints[(chapter-1)*3+1]);

        // Arrival: the chapter's riddle in the air over the way onward, the one word that starts the route where the
        // party leaves by, and the way home behind. The departure zone takes the press wherever the eye rests on the
        // way out; the arriving party starts 7.5 m away, and walking out starts the route too.
        Vector2 size0 = RoomSize(0); int onward = ExitSide(0, p);
        HintNote(rooms[0], "ArrivalBriefing", BySide(onward, size0, 5.8f, 3f, 0f), 2, chapter, Tint(spine), NoteReach);
        Prompt(rooms[0], "StartEncounter", BySide(onward, size0, 5.8f, 1.5f, 0f), SizeAlong(onward, 1.4f, 2.4f, 3.6f), BySide(onward, size0, 5.8f, 1.9f, 0f),
            "» 出发", 3, 0, chapter, 9f, 2.4f, 1, Jade);
        ClickZone(rooms[0], "StartEncounter_ClickZone", BySide(onward, size0, 5.9f, 2.75f, 0f), SizeAlong(onward, 7.4f, 5.2f, 4.4f), 3, 0,
            "» 出发", chapter, 9f);
        Trigger(rooms[0],"EncounterEntryTrigger",BySide(onward, size0, 5f, 1.1f, 0f),SizeAlong(onward, 1f, 2.2f, 4f),3,chapter);
        Prompt(rooms[0], "ReturnCamp_Entrance", BySide(onward, size0, 8f, 1.3f, -4.2f), new Vector3(2.2f,2.4f,2.2f), BySide(onward, size0, 8f, 1.7f, -4.2f),
            "» 回营地", 8, 0, chapter, 5f, 2.2f, 1, Slate);

        // The forge: the anvil and its fire, and the words over them. Out of it, the way on to the mechanism is
        // walked and not pressed: a word at its door had to be found and pressed first, and in a headset nobody
        // found it. The party's leader stepping into the mechanism's room brings it on, as the departure's walk-in
        // does, and the first node pressed does too (SLHGame.RequestNode). The last chapter lays its mechanism over
        // rooms the party crosses before the forge, so there the nodes alone do it. The walk-in is the way on from the
        // forge's stage only: crossed again at the sanctuary's stage, the same request would wake the guardian.
        BuildForge(rooms[4],Vector3.zero,chapter);
        if (chapter != 7)
        {
            Vector2 size5 = RoomSize(5); int wayIn = EntrySide(5, p);
            Trigger(rooms[5], "PuzzleEntryTrigger", BySide(wayIn, size5, 5f, 1.1f, 0f), SizeAlong(wayIn, 1f, 2.2f, 4f), 3, chapter, 4);
        }

        BuildMechanisms(chapter,rooms,accent,scenery);
        BuildSecret(chapter,rooms,accent,false);
        BuildSecret(chapter,rooms,accent,true);

        // Sanctuary: everything refilled, equipment may change, and the guardian waits past the gate. The zone at the
        // gate takes the press wherever the eye rests on the way through.
        Vector2 size6 = RoomSize(6); int toBoss = ExitSide(6, p);
        HintNote(rooms[6], "SanctuaryRules", BySide(toBoss, size6, 7f, 2.8f, 0f), 5, chapter, Tint(spine), NoteReach);
        Prompt(rooms[6], "BeginBoss", BySide(toBoss, size6, 6f, 1.5f, 0f), SizeAlong(toBoss, 1.2f, 2.6f, 3.6f), BySide(toBoss, size6, 6f, 2f, 0f),
            "» 挑战守护者", 3, 0, chapter, 7f, 3f, 1, Jade);
        ClickZone(rooms[6], "BeginBoss_ClickZone", BySide(toBoss, size6, 7.6f, 2.65f, 0f), SizeAlong(toBoss, 5.8f, 5.2f, 4.4f), 3, 0,
            "» 挑战守护者", chapter, 7f);
        Prompt(rooms[6], "ReturnCamp_Sanctuary", BySide(toBoss, size6, 8f, 1.3f, -5f), new Vector3(2.2f,2.4f,2.2f), BySide(toBoss, size6, 8f, 1.7f, -5f),
            "» 回营地", 8, 0, chapter, 5f, 2.2f, 1, Slate);

        // Arena: the guardian's riddle in the air a little way in from where the party comes in, and the lamp's two
        // words by the lamp. Those two are pressable only once the guardian is quiet: their volumes stay out of the
        // arena until then, so that no swing at the guardian is swallowed by them (SLHGame.lampZones brings them in).
        Vector2 size7 = RoomSize(7);
        HintNote(rooms[7],"BossRiddle",BySide(EntrySide(7, p), size7, 9f, 3.4f, 0f),6,chapter,Tint(spine),TitleReach);
        Transform lamp=Group(rooms[7],"BoundaryLamp_Repair",new Vector3(0,0,10));
        Part(lamp,"LampPedestal","HexColumn",new Vector3(0,.4f,0),new Vector3(2.4f,.8f,2.4f),stone,true);
        // The core of the lamp is two, one shown at a time. Unlit, the crystal is cold: a dull shadow of the chapter's own
        // colour. Lit, a flame of gold stands in the crown with a halo about it, embers rising and a wide pool of warm light
        // on the ground, for as long as someone in the party has lit this lamp (SLHRegionMood). Before, the lit lamp looked
        // exactly the unlit one, a green top that nothing told was burning (2026-12-26).
        Color own = RegionColors[chapter];
        Transform unlit=Group(lamp,"LampUnlit"); UnlitLamps[chapter-1]=unlit.gameObject;
        Part(unlit,"BoundaryLampCore","Crystal",new Vector3(0,2,0),new Vector3(1.2f,2.3f,1.2f),SLHGeneratedArt.Material("LampCold_C"+chapter,new Color(own.r*.38f+.1f,own.g*.38f+.1f,own.b*.38f+.12f),.12f));
        Transform lit=Group(lamp,"LampLit"); lit.gameObject.SetActive(false); LitLamps[chapter-1]=lit.gameObject;
        // The flame burns gold and no whiter: at two and a half times its light it burned out to white in the
        // photograph (2026-12-26), with a paler core standing in it. Two halos about it: a close bright one, wide
        // enough to show beyond the flame (one of five metres and a half was hidden behind the flame), and a wide
        // soft one; and a pool of gold light on the ground, in a material of its own, for the braziers' red-orange was
        // too dim to be seen on the tiles.
        Part(lit,"BoundaryLampFlame","Crystal",new Vector3(0,2.25f,0),new Vector3(1.6f,3.1f,1.6f),SLHGeneratedArt.Material("LampFlame_Glow",new Color(1f,.62f,.24f),1.2f,0f,.3f));
        Part(lit,"BoundaryLampCore","Crystal",new Vector3(0,2.2f,0),new Vector3(.9f,2f,.9f),SLHGeneratedArt.Material("LampCore_Glow",new Color(1f,.9f,.6f),1.7f,0f,.3f));
        SLHGeneratedArt.Prop(lit,"HaloQuad",new Vector3(0,2.3f,0),Vector3.zero,Vector3.one*9.5f,SLHGeneratedArt.Halo("LampHalo",new Color(1f,.72f,.36f,1f)),false);
        SLHGeneratedArt.Prop(lit,"HaloQuad",new Vector3(0,2.3f,0),Vector3.zero,Vector3.one*20f,SLHGeneratedArt.Halo("LampHaloWide",new Color(1f,.6f,.26f,.36f)),false);
        Embers(lit,new Vector3(0,1.5f,0),2.6f);
        SLHGeneratedArt.Prop(lit,"PoolQuad",new Vector3(0,.05f,0),Vector3.zero,new Vector3(20f,1f,20f),SLHGeneratedArt.Overlay("GroundLight_Lamp",SLHGeneratedArt.AdditiveShaderName,new Color(.74f,.45f,.17f),"LightPool"),false);
        Part(lamp,"BoundaryLampCrown","Ring",new Vector3(0,3.2f,0),new Vector3(2.1f,1.2f,2.1f),gold);
        Transform lampUse=Group(lamp,"LampUse"); lampUse.gameObject.SetActive(false); LampZones[chapter-1]=lampUse.gameObject;
        // The lamp is struck as well as pressed: the blade's blow on it is the repair, in VR.
        Prompt(lampUse,"RepairBoundaryLamp",new Vector3(0,1.6f,-.4f),new Vector3(3.2f,3.4f,3.8f),new Vector3(0,1.8f,-2.6f),"» 修复界灯",7,0,chapter,6f,2.6f,1,Jade,null,true);
        Prompt(lampUse,"ReturnAfterVictory",new Vector3(3.6f,1.1f,-1.6f),new Vector3(2f,2.2f,2f),new Vector3(3.6f,1.7f,-1.6f),"» 回营地",8,0,chapter,5f,2.2f,1,Slate);
    }

    // The sides of a room: 0 east, 1 west, 2 north, 3 south. The way onward leaves a room by the side that faces the
    // next room, by east or west first where the walk turns (as MarkDoors cuts the rail), and a room is entered by the
    // side that faces the one before it. The arrival room is entered where the party stands, at its south.
    private static int ExitSide(int index, Vector3[] p)
    {
        Vector3 d = p[index + 1] - p[index];
        if (Mathf.Abs(d.x) > .01f) return d.x > 0 ? 0 : 1;
        return d.z > 0 ? 2 : 3;
    }
    private static int EntrySide(int index, Vector3[] p)
    {
        if (index == 0) return 3;
        Vector3 d = p[index] - p[index - 1];
        if (Mathf.Abs(d.z) > .01f) return d.z > 0 ? 3 : 2;
        return d.x > 0 ? 1 : 0;
    }
    // A point of a room on one of its sides: `inset` metres in from that side's rail, `up` from the floor, and `lateral`
    // to the right of the side's middle seen from the room's centre.
    private static Vector3 BySide(int side, Vector2 size, float inset, float up, float lateral)
    {
        Vector3 f = side == 0 ? Vector3.right : side == 1 ? Vector3.left : side == 2 ? Vector3.forward : Vector3.back;
        Vector3 r = new Vector3(f.z, 0f, -f.x);
        float half = side < 2 ? size.x * .5f : size.y * .5f;
        return f * (half - inset) + r * lateral + Vector3.up * up;
    }
    // A box's size for a thing that stands on a side of a room: `along` the way that side faces, and `across` it.
    private static Vector3 SizeAlong(int side, float along, float height, float across)
    {
        return side < 2 ? new Vector3(along, height, across) : new Vector3(across, height, along);
    }

    private static void MarkDoors(bool[,] doors,int a,int b,Vector3 p,Vector3 q)
    {
        Vector3 d=q-p;
        if(Mathf.Abs(d.x)>.01f) { doors[a,d.x>0?0:1]=true; doors[b,Mathf.Abs(d.z)>.01f?(d.z>0?3:2):(d.x>0?1:0)]=true; }
        else { doors[a,d.z>0?2:3]=true; doors[b,d.z>0?3:2]=true; }
    }
    private static void BuildRoom(Transform room,int chapter,int index,Vector2 size,bool[,] doors,Material floor,Material accent,int entry)
    {
        float width = size.x, depth = size.y;
        Box(room,"Floor_C"+chapter+"_R"+index,new Vector3(0,-.4f,0),new Vector3(width,.8f,depth),floor);
        // The chapter's seal is painted on the floor, well inside the rails whatever the room's size.
        Part(room,"ChapterFloorSeal","ThinRing",new Vector3(0,.022f,0),new Vector3(Mathf.Min(width,depth)*.6f,.1f,Mathf.Min(width,depth)*.6f),accent);
        for(int side=0;side<4;side++)
        {
            bool x=side<2; float edge=(x?width:depth)*.5f-.16f;
            float sign=side==0||side==2?1:-1, span=x?depth:width;
            float segment=(span-7f)*.5f;
            // The collision wall stays 1.2 m tall and invisible; what is seen is a low parapet with lamp posts.
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 a=x?new Vector3(sign*edge,0,s*3.5f):new Vector3(s*3.5f,0,sign*edge);
                Vector3 b=x?new Vector3(sign*edge,0,s*span*.5f):new Vector3(s*span*.5f,0,sign*edge);
                ColliderBox(room,(a+b)*.5f+Vector3.up*.6f,x?new Vector3(.3f,1.2f,segment):new Vector3(segment,1.2f,.3f));
                Parapet(room,a,b,.34f);
            }
            if(!doors[index,side])
            {
                Vector3 c=x?new Vector3(sign*edge,0,0):new Vector3(0,0,sign*edge);
                ColliderBox(room,c+Vector3.up*.6f,x?new Vector3(.3f,1.2f,7):new Vector3(7,1.2f,.3f));
                Parapet(room,c+(x?Vector3.back*3.5f:Vector3.left*3.5f),c+(x?Vector3.forward*3.5f:Vector3.right*3.5f),.34f);
            }
        }
        // The room's name in the air over the way in, in no frame, turning to whoever comes in.
        FloatText(room,"RoomTitle",BySide(entry, size, 1.8f, 3f, 0f),(index+1)+" / 8  "+RoomNames[chapter-1][index],6.4f,20f/80f+.06f,20,GoldText,TitleReach);
        for(int s=-1;s<=1;s+=2) Lamp(room,new Vector3(s*(width*.5f-1.3f),0,-depth*.5f+1.3f),accent,2.5f);
    }

    // The walk from one room to the next. It begins just inside the first room's rail and ends just inside the next
    // one's, each measured by that room's own extent along the way the walk goes.
    private static Transform Connect(Transform parent,string name,int chapter,int first,Vector3 a,Vector3 b,Material floor,Material accent)
    {
        Transform route=Group(parent,name); Vector3 d=b-a;
        if(Mathf.Abs(d.x)>.01f&&Mathf.Abs(d.z)>.01f)
        {
            Vector3 elbow=new Vector3(b.x,a.y,b.z==a.z?a.z:a.z);
            Vector3 start=a+Vector3.right*Mathf.Sign(d.x)*(RoomHalf(first,true)-.2f);
            Vector3 end=b-Vector3.forward*Mathf.Sign(d.z)*(RoomHalf(first+1,false)-.2f);
            // A floor's surface lies exactly on the top of its slab, and a corridor's reaches 0.2 m into the room at
            // each end: lifted a finger's width over the room's floor (and the second leg of a turning route over the
            // first), the two never lie in one plane where they overlap, for two surfaces in one plane shimmer.
            WalkSegment(route,chapter,start,elbow,floor,accent,.015f);
            WalkSegment(route,chapter,elbow,end,floor,accent,.03f);
        }
        else
        {
            Vector3 flat=new Vector3(d.x,0,d.z).normalized;
            bool across=Mathf.Abs(d.x)>.01f;
            WalkSegment(route,chapter,a+flat*(RoomHalf(first,across)-.2f),b-flat*(RoomHalf(first+1,across)-.2f),floor,accent,.015f);
        }
        return route;
    }
    private static void WalkSegment(Transform parent,int chapter,Vector3 a,Vector3 b,Material floor,Material accent,float lift)
    {
        Vector3 flat=new Vector3(b.x-a.x,0,b.z-a.z); float length=flat.magnitude;
        if(length<.1f) return;
        Vector3 center=(a+b)*.5f; Transform segment=Group(parent,"WalkableSegment_"+serial++,center);
        segment.localRotation=Quaternion.LookRotation(flat.normalized,Vector3.up);
        float rise=b.y-a.y;
        if(Mathf.Abs(rise)<.01f) Box(segment,"Floor_Corridor",new Vector3(0,-.28f+lift,0),new Vector3(5f,.56f,length+.4f),floor);
        else
        {
            // Constant-thickness tilted solid. Its upper plane passes through a and b, a finger's width higher.
            float slope=Mathf.Atan2(rise,length);
            float thickness=.56f;
            GameObject ramp=Box(segment,"Floor_AccessibleRamp",new Vector3(0,-thickness/(2f*Mathf.Cos(slope))+lift,0),new Vector3(5f,thickness,Mathf.Sqrt(length*length+rise*rise)+.4f),floor);
            ramp.transform.localRotation=Quaternion.Euler(-slope*Mathf.Rad2Deg,0,0);
        }
        float tilt=Mathf.Atan2(rise,length)*Mathf.Rad2Deg;
        for(int s=-1;s<=1;s+=2)
        {
            ColliderBox(segment,new Vector3(s*2.4f,.6f,0),new Vector3(.22f,1.2f,length+.3f),new Vector3(-tilt,0,0));
            Parapet(segment,new Vector3(s*2.4f,-rise*.5f,-length*.5f),new Vector3(s*2.4f,rise*.5f,length*.5f),.26f);
            // A lantern at each end of longer corridors, its arm turned toward the path.
            if(length>5f)
                for(int end=-1;end<=1;end+=2)
                {
                    Vector3 foot=new Vector3(s*2.05f,rise*end*(.5f-1.2f/length),end*(length*.5f-1.2f));
                    LanternPost(segment,foot,s>0?-90f:90f);
                    Blocker(segment,foot,.26f,2.6f);
                }
        }
        // Grass and trees line both sides of the causeway, out on the terrain.
        DressPath(segment,chapter,length,rise);
        if(length>5f) Arrow(segment,new Vector3(0,.055f,0),Vector3.forward,accent);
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

    private static void FurnishRoom(Transform room,int chapter,int index,bool[,] doors,Material accent,Material scenery)
    {
        if(index==7) FurnishArena(room,chapter,accent,scenery);
        Vector2 measure = RoomSize(index);
        float width = measure.x, depth = measure.y, hx=width*.5f, hz=depth*.5f;
        System.Random rng=new System.Random(chapter*311+index*29+5);
        // Themed extras beyond the corner heroes. All of it sits outside the walking cross.
        if(chapter==2&&(index==1||index==3))
        {
            // A quarry crane with a warning flag is the landmark of the mining floors.
            Vector3 mast=new Vector3(hx-2.4f,0,-hz+2.4f);
            Prop(room,"Crane",mast,Vector3.zero,Vector3.one);
            Blocker(room,mast,.42f,7.6f);
        }
        if(chapter==3&&index!=7)
            for(int i=0;i<2;i++)
            {
                float sx=rng.Next(2)==0?-1:1, sz=rng.Next(2)==0?-1:1;
                Water(room,new Vector3(sx*(hx-3f),0,sz*(hz-3f)),new Vector2(Roll(rng,3f,4.4f),Roll(rng,2.6f,3.8f)),tideWater);
            }
        if(chapter==5&&index!=7)
            for(int side=0;side<4;side++)
            {
                if(doors[index,side]) continue;
                bool xAxis=side<2; float sign=side==0||side==2?1:-1;
                Vector3 at=xAxis?new Vector3(sign*(hx-1.3f),0,-4f):new Vector3(4f,0,sign*(hz-1.3f));
                Mirror(room,at,xAxis?90f:0f);
                Blocker(room,at+Vector3.up,.55f,3.2f);
            }
        if(chapter==6&&index==5)
            for(int i=0;i<3;i++) Prop(room,"Pylon",new Vector3((i-1)*7f,0,-hz+2.4f),Vector3.zero,Vector3.one*.72f);
        if(index==6) { Bench(room,new Vector3(-6,0,3)); Bench(room,new Vector3(6,0,3)); }
        DressRoom(room,chapter,index,width,depth,doors);
    }

    private static void FurnishArena(Transform room,int chapter,Material accent,Material scenery)
    {
        // The arena's own half extents: its ring and its skyline landmarks are placed from them, so they stay inside
        // the rails or beyond them however wide the arena is made.
        float hx = RoomHalf(7, true), hz = RoomHalf(7, false);
        Part(room,"ArenaOuterReadabilityRing","ThinRing",new Vector3(0,.032f,0),new Vector3(Mathf.Min(hx,hz)*1.68f,.2f,Mathf.Min(hx,hz)*1.68f),gold);
        if(chapter==1)
        {
            // Each seedbed tree stands behind the vine node that belongs to it.
            for(int i=0;i<3;i++) { float a=BossNodeAngle[i]*Mathf.Deg2Rad; Vector3 p=new Vector3(Mathf.Sin(a)*11.5f,0,Mathf.Cos(a)*11.5f); Part(room,"RootSeedbed","Ring",p+Vector3.up*.15f,new Vector3(3,1,3),wood); Woodland(room,1,p,new System.Random(31+i),.72f,true); }
            Part(room,"DistantForestBell","Bell",new Vector3(12,5,10),new Vector3(3,4,3),gold);
        }
        // Perches, streams and rods line up with the guardian nodes that work on them.
        if(chapter==2) for(int i=0;i<3;i++) { float a=BossNodeAngle[4+i]*Mathf.Deg2Rad; Part(room,"GryphonFixedPerch","HexColumn",new Vector3(Mathf.Sin(a)*11.5f,1,Mathf.Cos(a)*11.5f),new Vector3(2.4f,2,2.4f),scenery,true); }
        if(chapter==3) for(int i=0;i<3;i++) { float a=BossNodeAngle[i]*Mathf.Deg2Rad; Box(room,"ReadableWaterStream",new Vector3(Mathf.Sin(a)*8.5f,.035f,0),new Vector3(1.2f,.07f,20),accent,false); }
        if(chapter==4) for(int i=0;i<4;i++) { float a=i*Mathf.PI*.5f; Box(room,"HeatSectorInset",new Vector3(Mathf.Sin(a)*7,.02f,Mathf.Cos(a)*7),new Vector3(5,.04f,5),i%2==0?scenery:accent,false); }
        if(chapter==5) for(int i=0;i<3;i++) { float x=(i-1)*7; Part(room,i==1?"TrueSolidFootprint":"FalseBrokenFootprint",i==1?"Ring":"BrokenRing",new Vector3(x,.05f,2),new Vector3(2,.2f,2),white); }
        if(chapter==6) for(int i=0;i<3;i++) { float a=BossNodeAngle[i]*Mathf.Deg2Rad; Vector3 p=new Vector3(Mathf.Sin(a)*10.5f,0,Mathf.Cos(a)*10.5f); Part(room,"LightningRod","Column",p+Vector3.up*2.5f,new Vector3(.35f,5,.35f),gold,true); Part(room,"RodCrown","Crystal",p+Vector3.up*5,new Vector3(.9f,1.2f,.9f),accent); }
        if(chapter==7) for(int i=0;i<7;i++) { float a=i*Mathf.PI*2/7; Vector3 p=new Vector3(Mathf.Sin(a)*12,0,Mathf.Cos(a)*12); Lamp(room,p,SLHGeneratedArt.Material("FinalEcho"+i,RegionColors[Mathf.Min(7,i+1)],.35f),3.5f); }
        // A landmark beyond the north rail gives each arena its own skyline, seven to nine metres out from it,
        // standing on the bank as the bank lies (half a metre under the room, and swaying half a metre more), never
        // on the room's level: a floor's surface once ran out under them all, and hid that they floated.
        if(chapter==1) for(int s=-1;s<=1;s+=2) for(int t=-1;t<=1;t+=2) Prop(room,"Tree_C1_"+(s*t>0?"B":"C"),OnBank(room,chapter,new Vector3(s*(hx+7f),0,t*(hz+7f)),.4f),Vector3.up*(s*71f+t*40f),Vector3.one*2.5f);
        if(chapter==2)
        {
            Prop(room,"Rock_C2_A",OnBank(room,chapter,new Vector3(0,0,hz+9f),.3f),Vector3.zero,new Vector3(7f,3.2f,5f));
            Prop(room,"Rock_C2_B",OnBank(room,chapter,new Vector3(-5f,0,hz+10f),.3f),Vector3.up*70f,new Vector3(4.4f,2.4f,3.8f));
            Prop(room,"Rock_C2_B",OnBank(room,chapter,new Vector3(5f,0,hz+10f),.3f),Vector3.up*190f,new Vector3(4.4f,2.4f,3.8f));
        }
        if(chapter==3)
        {
            // The tide bell the hall is named after: a bronze bell in a stone frame, lit from below, over a hollow in
            // the bank with a flat floor that the light lies on.
            Vector3 bell=new Vector3(0,Hollow(3,room.localPosition+new Vector3(0,0,hz+9f),14f)-room.localPosition.y,hz+9f);
            Transform frame=Group(room,"TideBellLandmark",bell);
            for(int s=-1;s<=1;s+=2) Part(frame,"BellPier","Column",new Vector3(s*3.2f,3.6f,0),new Vector3(1f,7.2f,1f),stone,true);
            Box(frame,"BellBeam",new Vector3(0,7.2f,0),new Vector3(7.6f,.7f,1f),gold);
            Part(frame,"TideBell","Bell",new Vector3(0,5f,0),new Vector3(4.6f,4f,4.6f),gold);
            Part(frame,"BellClapper","Orb",new Vector3(0,3.2f,0),Vector3.one*.9f,dark);
            SLHGeneratedArt.Prop(room,"PoolQuad",bell+Vector3.up*.05f,Vector3.zero,new Vector3(18f,1f,18f),poolTide,false);
        }
    }

    // A place beyond a room's rails, set down on the bank as the bank lies: its height in the room's own coordinates,
    // `sink` into the bank so that nothing floats where the bank falls away from it.
    private static Vector3 OnBank(Transform room,int chapter,Vector3 local,float sink)
    {
        return new Vector3(local.x,TerrainHeight(chapter,room.localPosition+new Vector3(local.x,0f,local.z))-room.localPosition.y-sink,local.z);
    }

    private static void BuildMechanisms(int chapter,Transform[] rooms,Material accent,Material scenery)
    {
        // The mechanism's riddle hangs in the air over the middle of the room the nodes stand in; the nodes say only
        // what they are. Plain wording names the order.
        HintNote(chapter==7?rooms[1]:rooms[5],"PuzzleRiddle",new Vector3(0,2.8f,0f),4,chapter,Tint(RegionColors[chapter]),NoteReach);
        for(int n=0;n<8;n++)
        {
            // Six nodes in a ring about the middle of the room, the first south-west and the rest round clockwise.
            // Chapter six keeps its three rods in a row, left, middle and right, with the spare seals behind them;
            // chapter seven spreads its six over three rooms, two each. The secret and the old echo stand on anchors
            // of their own, in the encounter room and at the arrival.
            Transform room=rooms[5]; Vector3 position=RingPlace(n);
            if(chapter==6) position=n<3?new Vector3((n-1)*3.3f,.1f,2.5f):new Vector3((n-4)*3.3f,.1f,-3f);
            if(chapter==7&&n<6) { room=rooms[1+n/2]; position=new Vector3(n%2==0?-4:4,.1f,0); }
            if(n==6) { room=rooms[2]; position=new Vector3(-5,.1f,-4); }
            if(n==7) { room=rooms[0]; position=new Vector3(5,.1f,0); }
            Transform anchor=Group(room,"PuzzleNodeAnchor_"+n,position); nodes[(chapter-1)*8+n]=anchor;
            int symbol=chapter==7?n+1:chapter;
            // Six nodes a chapter are pressed; the last two anchors carry the secret and the old echo (BuildSecret).
            if (n < 6) NodeCaptions[(chapter-1)*8+n]=BuildNodeObject(anchor,chapter,n,symbol,accent,scenery,false).caption;
            // Only the guardian stations this chapter's fight uses are built, south-west first, then west, then east;
            // the seventh perch of the second chapter stands on the sixth place.
            if (!BossNodeUsed(chapter,n)) continue;
            float a=BossNodeAngle[n]*Mathf.Deg2Rad;
            Transform bossAnchor=Group(rooms[7],"BossNodeAnchor_"+n,new Vector3(Mathf.Sin(a)*8.5f,.1f,Mathf.Cos(a)*8.5f));
            bossNodes[(chapter-1)*8+n]=bossAnchor;
            BossNodeCaptions[(chapter-1)*8+n]=BuildNodeObject(bossAnchor,chapter,n,symbol,accent,scenery,true).caption;
        }
    }

    // Where the n-th of six nodes stands about a room's middle: a ring five metres out, starting south-west and going
    // round clockwise.
    private static Vector3 RingPlace(int n)
    {
        float a=(-150f+n*60f)*Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(a)*5f,.1f,Mathf.Cos(a)*5f);
    }

    // The guardian nodes SLHCombat.UseBossNode answers for each chapter; the other stations are never built.
    private static bool BossNodeUsed(int chapter,int n)
    {
        if (chapter==2) return n<3||(n>=4&&n<=6);
        if (chapter==7) return n<6;
        if (chapter==4) return n<4;
        return n<3;
    }

    // Degrees from north, clockwise: two on the south side, then west and east, then north-west and north-east.
    // The lamp and the riddle keep the north of the arena; the entrance keeps the south.
    private static readonly float[] BossNodeAngle = { -140f, -80f, 140f, 80f, -35f, 35f, -110f, 110f };

    // A puzzle or guardian node: a flagstone, on it what the node shows about itself, and its name in the air over
    // it. When it is solved, a ring of light comes up out of the stone and a crystal with it. Returns the press,
    // whose words the authority rewrites in the reader's wording.
    private static SLHInteraction BuildNodeObject(Transform anchor,int chapter,int n,int symbol,Material accent,Material scenery,bool boss)
    {
        Part(anchor,"NodeStone","HexColumn",new Vector3(0,.05f,0),new Vector3(1.1f,.1f,1.1f),stone,true);
        Transform off=Group(anchor,"Unsolved_"+n);
        // Chapter three's two channels differ in light: the dark one and the bright one.
        bool dark = chapter == 3 && n == 0;
        Part(off,"UnsolvedSeal",chapter==5&&n!=0&&n!=2?"BrokenRing":"Ring",new Vector3(0,.13f,0),new Vector3(1f,.06f,1f),dark ? scenery : chapter == 3 && n == 1 ? accent : scenery);
        NodeCue(off,chapter,n,accent,scenery);
        Transform on=Group(anchor,"Solved_"+n);
        Part(on,"LitSeal","Ring",new Vector3(0,.14f,0),new Vector3(1.2f,.08f,1.2f),glow);
        Part(on,"LitCrystal","Crystal",new Vector3(0,.9f,0),new Vector3(.4f,.7f,.4f),glow);
        on.gameObject.SetActive(false);
        int visualIndex=(chapter-1)*8+n;
        if(boss) { bossNodeOff[visualIndex]=off.gameObject; bossNodeOn[visualIndex]=on.gameObject; }
        else { nodeOff[visualIndex]=off.gameObject; nodeOn[visualIndex]=on.gameObject; }
        // The volume that takes the press belongs to the unsolved look, and goes away with it: a swing at an enemy
        // standing over the solved node is not swallowed by it. The name hangs under the anchor, and stays. The node
        // is struck as well as pressed: in VR the blade's blow on it is the press, and the volume gone with the
        // unsolved look takes no second blow.
        return Prompt(off,(boss?"BossNode_":"PuzzleNode_")+n,new Vector3(0,1.1f,0),new Vector3(1.8f,2.2f,1.8f),new Vector3(0,2.05f,0),
            game.NodeCaption(chapter,n,boss,false),6,n,chapter,5f,2.2f,1,IvoryText,anchor,true);
    }

    // What a node shows about itself before it is touched, grown from its stone. The mechanism's riddle points at these cues.
    private static void NodeCue(Transform off,int chapter,int n,Material accent,Material scenery)
    {
        if(chapter==1)
        {
            // Two vines grow from the stone: one thin, one thick. Only the order is left to work out.
            if(n<2)
                for(int s=-1;s<=1;s+=2)
                {
                    float girth=n==0?.07f:.18f;
                    Box(off,"ConnectedRoot",new Vector3(s*.2f,.75f,.22f),new Vector3(girth,1.4f,girth),wood,false).transform.localRotation=Quaternion.Euler(0,0,s*16);
                    Part(off,"RootLeaf","Crystal",new Vector3(s*.4f,1.5f,.22f),new Vector3(n==0?.14f:.22f,.42f,.05f),green,false,new Vector3(0,0,s*-38));
                }
        }
        else if(chapter==2)
        {
            // The gate wears no arrow; the two switches show which way the wind took it: out, and back.
            if(n==1||n==2)
            {
                GameObject mark=Part(off,"WindArrow","Arrow",new Vector3(0,1.35f,0),new Vector3(.5f,.5f,.8f),accent);
                mark.transform.localRotation=Quaternion.Euler(0,n==1?0f:180f,0);
            }
        }
        else if(chapter==4)
        {
            // A drop and a hammer: the two old abilities this mechanism asks for, on a plate of armour.
            if(n==0) Emblem(off,new Vector3(0,.95f,.1f),3,accent,.6f);
            if(n==1) Emblem(off,new Vector3(0,.95f,.1f),4,accent,.6f);
            Box(off,"MarkedArmorPlate",new Vector3(0,.6f,.3f),new Vector3(1.2f,1.1f,.25f),gold,false);
        }
        else if(chapter==5&&n==3) Part(off,"MirrorDoor","Block",new Vector3(0,.75f,.1f),new Vector3(.9f,1.3f,.06f),mirror);
        else if(chapter==6)
        {
            // A rod of the tower, with the crystal at its tip.
            Part(off,"RodShaft","Column",new Vector3(0,.7f,0),new Vector3(.14f,1.3f,.14f),gold,false);
            Part(off,"RodTip","Crystal",new Vector3(0,1.5f,0),new Vector3(.5f,.8f,.5f),accent);
        }
    }

    // The secret of the chapter (a story the traveller may miss) in the encounter room, and the old echo at the
    // arrival that waits for a later weapon: a crystal over a stone, its note in the air, and the word that opens it.
    // The whole of it goes once the reader has taken it.
    private static void BuildSecret(int chapter,Transform[] rooms,Material accent,bool returning)
    {
        int n=returning?7:6; Transform anchor=nodes[(chapter-1)*8+n];
        Part(anchor,"NodeStone","HexColumn",new Vector3(0,.05f,0),new Vector3(1.1f,.1f,1.1f),stone,true);
        Transform visual=Group(anchor,returning?"ReturnCollectibleVisual":"CurrentSecretVisual"); collectibles[(chapter-1)*2+(returning?1:0)]=visual.gameObject;
        Part(visual,"StoryReliquary","Crystal",new Vector3(0,1.5f,1.4f),new Vector3(.7f,1.2f,.7f),glow);
        if(returning)
        {
            for(int s=-1;s<=1;s+=2) Box(visual,"CrackedDoorFrame",new Vector3(s*1.2f,1.1f,1.2f),new Vector3(.45f,2.2f,.45f),stone);
            Box(visual,"AbilityLockLintel",new Vector3(0,2.4f,1.2f),new Vector3(2.9f,.4f,.5f),accent);
        }
        HintNote(visual,returning?"ReturnSecretHint":"SecretHint",new Vector3(0,3.25f,1.3f),returning?17:12,chapter,Violet,NoteReach);
        Prompt(visual,returning?"CollectReturn":"CollectCurrent",new Vector3(0,1.1f,0f),new Vector3(2.4f,2.4f,2.4f),new Vector3(0,1.7f,-.4f),returning?"» 开启":"» 打开",17,returning?1:0,chapter,6f,2.2f,1,Violet,null,true);
    }
}
#endif
