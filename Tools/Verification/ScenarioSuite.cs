using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

internal static class ScenarioSuite
{
    [Scenario("Persistence restore boundary, missing key default, and acknowledgement")]
    private static void RestoreBoundary()
    {
        var f = new RuntimeFixture();
        f.Action(f.Owner, 0); f.Clients[1].FlushSave(); f.Step(0.5);
        Check.Equal(0, HeadlessWorld.PersistenceReads, "No PlayerData reads before OnPlayerRestored");
        Check.Equal(0, HeadlessWorld.PersistenceWrites, "No PlayerData writes before OnPlayerRestored");
        Check.Equal(-1, f.Slot(f.Owner), "Pre-restore join is not admitted");
        VRCPlayerApi remote = HeadlessWorld.AddPlayer(2);
        f.Use(f.Owner); f.Clients[1].OnPlayerRestored(remote);
        Check.True(!f.Clients[1].restored, "Remote restoration does not unlock local save");
        f.Restore(f.Owner); f.Step(0.5);
        Check.True(f.Clients[1].restored && !f.Clients[1].storageError, "Missing key restores a new player");
        Check.Equal(0, f.Slot(f.Owner), "Deferred join executes after restore");
        Check.True(f.Clients[1].accepted, "Authority token acknowledges local actor");
        Check.True(f.Clients[1].ValidRecord(f.Clients[1].DefaultRecord()), "Default record is valid");
        Check.Equal(31, f.Game.PackSlot(0).Split('|').Length, "Persisted record has version 5 and 30 values");
        Check.Equal(0, f.Game.clearMasks[0], "New player clear mask starts empty");
        Check.Equal(0, f.Game.unlockMasks[0], "New player starts with traveller weapon only");
        Check.Near(100, f.Game.health[0], "New player max health");
        Check.Near(100, f.Game.focus[0], "New player focus");
        Check.Equal(2, f.Game.potions[0], "New player potion count");
        f.Action(f.Owner, 2, 1); f.Accept(f.Owner); f.Clients[1].FlushSave();
        Check.True(HeadlessWorld.PersistenceWrites > 0, "Acknowledged checkpoint is persisted");
        string saved = PlayerData.Strings[(1, f.Clients[1].saveKey)];
        Check.Equal(f.Game.PackSlot(0), saved, "Persist actual authoritative checkpoint record");
    }

    [Scenario("Malformed and future saves remain protected without overwrite")]
    private static void ProtectedSaves()
    {
        string[] bad = { "2|" + string.Join("|", Enumerable.Repeat("0", 25)), "1|broken", Record((3, 1)), Record((9, 7)), Record((19, 512)), Record((12, -1)),
            Record2((9, 19)), Record2((26, 4096)), Record2((27, -1)), Record2((0, 3)) };
        foreach (string value in bad)
        {
            var f = new RuntimeFixture();
            PlayerData.Strings[(1, f.Clients[1].saveKey)] = value;
            f.Restore(f.Owner); f.Join(f.Owner); f.Step(0.5); f.Clients[1].FlushSave();
            Check.True(f.Clients[1].restored && f.Clients[1].storageError, "Invalid save is recognized and protected");
            Check.Equal(-1, f.Slot(f.Owner), "Invalid save cannot join");
            Check.Equal(0, HeadlessWorld.PersistenceWrites, "Invalid save never writes");
            Check.Equal(value, PlayerData.Strings[(1, f.Clients[1].saveKey)], "Original corrupt/future data is retained");
        }
    }

    [Scenario("Sender identity, owner authority, token validation, and party cap")]
    private static void SenderAndCap()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        int delivered = HeadlessWorld.DeliveredCalls;
        f.Use(f.Owner); f.Game.RequestChapter(1);
        Check.Equal(0, f.Game.stage, "Direct invocation outside network context is rejected");
        VRCPlayerApi other = f.AddActor(2);
        f.Action(other, 2, 1);
        Check.Equal(0, f.Game.stage, "Non-host cannot choose chapter");
        f.AddActor(3); f.AddActor(4); VRCPlayerApi fifth = f.AddActor(5);
        Check.Equal(4, f.Game.PartyCount(), "Formal roster capped at four");
        Check.Equal(-1, f.Slot(fifth), "Fifth actor waits in camp");
        f.Use(f.Owner);
        HeadlessWorld.Deliver(f.Game, fifth, other, "RequestJoin", f.Clients[5].DefaultRecord(), 15);
        Check.Equal(-1, f.Slot(fifth), "Non-owner execution cannot accept a join");
        Check.True(HeadlessWorld.DeliveredCalls > delivered, "RPCs were actually dispatched and executed");
        Check.Equal(null, VRC.SDK3.UdonNetworkCalling.NetworkCalling.CallingPlayer, "Sender context cleared after RPC");
    }

    [Scenario("Mechanism by walking: nothing to press on the way from the forge; the way into the mechanism's room, or the first node pressed, brings the party on once every one has forged")]
    private static void MechanismByWalking()
    {
        // A word at the forge's door had to be found and pressed before any node would answer, and in a headset
        // nobody found it. The way is walked now.
        var f = new RuntimeFixture(); f.StartSolo();
        f.ReachForge(1);
        f.Node(f.Owner, 0);
        Check.Equal(4, f.Game.stage, "With nobody forged, a node pressed does not bring the party on");
        Check.Equal("还有人没在锻台锻造本章的武器。", f.Game.notice, "And says what it waits for");
        Check.Equal(0, f.Game.puzzleStep, "Nothing of the press is remembered");
        Check.Equal("锻台 · 锻造芽纹剑", f.Game.Objective(), "While nobody is armed the objective is still the forge's");
        f.Action(f.Owner, 4, 1);
        // The word at the forge's door is gone, so the forge itself says where the road goes next.
        Check.Equal("芽纹剑 已锻造。往下一间房走，去触发机关。", f.Game.notice, "Forged, with the whole party armed: the forge's word points on to the next room");
        Check.Equal("锻台 · 都已锻造，去触发机关", f.Game.Objective(), "And the objective no longer asks for a weapon that is made");
        f.Step(0.5);
        f.Node(f.Owner, 0);
        Check.Equal(5, f.Game.stage, "Once the weapon is forged, the first node pressed brings the party on");
        Check.Equal(1, f.Game.puzzleStep, "And that press counts as the first of the mechanism");
        Check.Equal(1, f.Game.puzzleMask, "Its node is lit");

        // The way into the mechanism's room is a walk-in that carries the leader's continue.
        var g = new RuntimeFixture(); g.StartSolo();
        SLHPlayer leader = g.Clients[g.Owner.playerId];
        g.ReachForge(1);
        var wayIn = new GameObject("PuzzleEntryTrigger").AddComponent<SLHInteraction>();
        wayIn.game = g.Game; wayIn.player = leader; wayIn.action = 3; wayIn.argument = 0; wayIn.chapter = 1; wayIn.triggerOnEnter = true; wayIn.interactionRadius = 4f; wayIn.onlyStage = 4;
        wayIn.transform.position = g.Owner.Position;
        wayIn.OnPlayerTriggerEnter(g.Owner);
        Check.Equal(4, g.Game.stage, "Walking into the mechanism's room with nobody forged changes nothing");
        Check.Equal("还有人没在锻台锻造本章的武器。", g.Game.notice, "And says what it waits for");
        g.Action(g.Owner, 4, 1);
        g.Step(0.5);
        wayIn.transform.position = g.Owner.Position;
        wayIn.OnPlayerTriggerEnter(g.Owner);
        Check.Equal(5, g.Game.stage, "Walking into the mechanism's room brings the party on");
        Check.Equal(0, g.Game.puzzleStep, "With nothing of the mechanism done yet");
        g.SolvePuzzle(1);
        Check.Equal(6, g.Game.stage, "And the mechanism is solved from there as before");
        // Crossed again later, as the leader walks back from the forge through that room: nothing, for the same
        // request would wake the guardian from the sanctuary's stage.
        g.Step(0.5);
        wayIn.transform.position = g.Owner.Position;
        wayIn.OnPlayerTriggerEnter(g.Owner);
        Check.Equal(6, g.Game.stage, "Walking into the mechanism's room again, from the sanctuary's stage, wakes nobody");

        // With a party: one who has not forged holds the rest, whoever reaches the mechanism first; the walk-in is
        // the leader's alone, a node is anyone's.
        var h = new RuntimeFixture(); h.StartSolo();
        VRCPlayerApi mate = h.AddActor(2);
        h.ReachForge(1);
        h.Action(h.Owner, 4, 1);
        Check.Equal("芽纹剑 已锻造。", h.Game.notice, "With a member still unarmed the forge does not point on");
        Check.Equal("锻台 · 锻造芽纹剑", h.Game.Objective(), "And the objective still names the forge");
        h.Game.materials[7] = 0; h.Game.essence[1] = 0;
        h.Step(0.5);
        h.Node(h.Owner, 0);
        Check.Equal(4, h.Game.stage, "A member who has not forged holds the party at the forge's stage");
        Check.Equal("还有人没在锻台锻造本章的武器。", h.Game.notice, "And the one at the node is told why");
        h.Game.materials[7] = 12; h.Game.essence[1] = 3;
        h.Action(mate, 4, 1);
        Check.True(h.Game.HasWeapon(1, 1), "The member forges the chapter's weapon");
        Check.Equal("芽纹剑 已锻造。往下一间房走，去触发机关。", h.Game.notice, "The last of the party armed, the forge points on");
        SLHPlayer member = h.Clients[mate.playerId];
        var membersWayIn = new GameObject("PuzzleEntryTrigger").AddComponent<SLHInteraction>();
        membersWayIn.game = h.Game; membersWayIn.player = member; membersWayIn.action = 3; membersWayIn.argument = 0; membersWayIn.chapter = 1; membersWayIn.triggerOnEnter = true; membersWayIn.interactionRadius = 4f; membersWayIn.onlyStage = 4;
        h.Step(0.5);
        membersWayIn.transform.position = mate.Position;
        membersWayIn.OnPlayerTriggerEnter(mate);
        Check.Equal(4, h.Game.stage, "A member walking into the room does not bring the party on: the walk-in is the leader's");
        h.Step(0.5);
        h.Node(mate, 0);
        Check.Equal(5, h.Game.stage, "But a member's node does, once every one has forged");
        Check.Equal(1, h.Game.puzzleStep, "And counts");
    }

    [Scenario("Owner spectator region, the camp's status board, and forge gate threshold")]
    private static void SceneProjection()
    {
        var f = new RuntimeFixture();
        f.Game.regionRoots = new GameObject[8];
        for (int i = 0; i < f.Game.regionRoots.Length; i++)
        {
            f.Game.regionRoots[i] = new GameObject("Region " + i);
            f.Game.regionRoots[i].SetActive(i == 0);
        }
        f.Game.progressionGates = new GameObject[21];
        for (int i = 0; i < f.Game.progressionGates.Length; i++) f.Game.progressionGates[i] = new GameObject("Gate " + i);
        f.Game.worldBoard = new GameObject("The camp's board").AddComponent<UnityEngine.UI.Text>();
        f.Game.chapter = 1; f.Game.stage = 3;
        f.Step(0.3);
        Check.True(f.Game.regionRoots[1].activeSelf, "Authority outside the roster still renders the active chapter");
        Check.True(!f.Game.regionRoots[2].activeSelf, "Unrelated chapter stays hidden");
        Check.True(f.Game.progressionGates[0].activeSelf, "Elite-to-forge gate remains closed during elite stage");
        Check.Equal(f.Game.Objective() + "\n" + f.Game.notice, f.Game.worldBoard.text, "The camp's one status board follows the party's state, whichever chapter is active");
        f.Game.stage = 4; f.Step(0.3);
        Check.True(!f.Game.progressionGates[0].activeSelf, "Elite-to-forge gate opens at forge stage");
    }

    [Scenario("Disconnected Boss member is not credited without a local persistence writer")]
    private static void OfflineBossClearReward()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        VRCPlayerApi departing = f.AddActor(2);
        int departingSlot = f.Slot(departing);
        f.Game.chapter = 1; f.Game.stage = 7; f.Game.checkpoint = 2; f.Game.lampLit = false;
        for (int i = 0; i < 4; i++) f.Game.bossRosterIds[i] = f.Game.rosterIds[i];
        string snapshot = f.Game.PackSlot(departingSlot);
        f.Use(f.Owner); f.Game.OnPlayerLeft(departing);
        departing.valid = false;
        Check.Equal(snapshot, f.Game.departedRecords[departingSlot], "Disconnect preserves the last authoritative personal record");
        f.Game.stage = 8;
        f.Action(f.Owner, 7);
        Check.True((f.Game.clearMasks[0] & 1) != 0, "Online Boss participant receives the first clear");
        Check.Equal(13, f.Game.materials[0], "Online participant receives the first clear 8 plus the guardian's tribute 5");
        Check.Equal(0, f.Game.clearMasks[departingSlot], "Offline participant is not credited without a local save writer");
        Check.Equal(0, f.Game.materials[departingSlot * 7], "Offline participant does not receive an unsavable material award");
        f.Step(1.1);
        Check.Equal(-1, f.Slot(departing), "Disconnected roster entry is released after safe settlement");
        Check.Equal(snapshot, f.Game.departedRecords[departingSlot], "Departed snapshot remains available for the local client");
    }

    [Scenario("Entire seven chapter solo campaign, forge gates, mechanisms, first rewards and refine")]
    private static void SevenChapterSolo()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        for (int chapter = 1; chapter <= 7; chapter++)
        {
            f.ReachForge(chapter);
            int p = chapter - 1;
            Check.Equal(16, f.Game.materials[p], "Mandatory route supplies 16 material before forge ch" + chapter);
            // Each guardian leaves one essence, so carried essence grows by one per cleared chapter.
            Check.Equal(3 + (chapter - 1), f.Game.essence[0], "Mandatory elite supplies 3 essence ch" + chapter);
            Check.Equal(511, f.Game.receipts[p], "Mandatory receipts recorded ch" + chapter);
            f.Action(f.Owner, 3);
            Check.Equal(4, f.Game.stage, "Cannot proceed before this chapter weapon is forged");
            f.Action(f.Owner, 5, chapter);
            Check.Equal(0, f.Game.refineMasks[0] & (1 << p), "Refine unavailable before first clear");
            f.Action(f.Owner, 4, chapter);
            Check.True(f.Game.HasWeapon(0, chapter), "Chapter weapon forged before boss");
            Check.Equal(f.Game.WeaponName(chapter) + " 已锻造。" + (chapter == 7 ? "机关在来时的路上，回去触发它。" : "往下一间房走，去触发机关。"), f.Game.notice,
                "The forge's word, once the whole party is armed, points on to the mechanism, which is walked to");
            Check.Equal("锻台 · 都已锻造，去触发机关", f.Game.Objective(), "And so does the objective");
            Check.Equal(4, f.Game.materials[p], "Forge consumes exactly 12 material");
            Check.Equal(chapter - 1, f.Game.essence[0], "Forge consumes exactly 3 essence");
            f.Action(f.Owner, 4, chapter);
            Check.Equal(4, f.Game.materials[p], "Repeated forge is idempotent");
            f.Action(f.Owner, 3); f.SolvePuzzle(chapter);
            f.Action(f.Owner, 3);
            Check.Equal(7, f.Game.stage, "Sanctuary enters actual boss");
            Check.Near((chapter == 7 ? 3200 : 1200 + chapter * 130), f.Game.enemyMaxHealth[6], "Solo boss HP");
            ExerciseBossMechanic(f, chapter);
            f.FightUntilStage(8);
            Check.True(!f.Game.lampLit, "Boss death waits for lamp repair");
            Check.Equal(0, f.Game.clearMasks[0] & (1 << p), "No clear before lamp");
            f.Action(f.Owner, 7);
            Check.True(f.Game.lampLit, "Lamp repair completes chapter");
            Check.Equal((1 << chapter) - 1, f.Game.clearMasks[0], "Contiguous campaign clear mask");
            Check.Equal(17, f.Game.materials[p], "First clear adds 8 material and the guardian drops 5 on normal");
            Check.Equal(chapter, f.Game.essence[0], "Guardian tribute adds one essence on normal");
            f.Action(f.Owner, 7);
            Check.Equal(17, f.Game.materials[p], "Repeated repair cannot duplicate first reward or tribute");
            f.Action(f.Owner, 5, chapter);
            Check.Equal(9, f.Game.materials[p], "Refine consumes exactly 8 material");
            Check.True((f.Game.refineMasks[0] & (1 << p)) != 0, "Weapon refined");
            f.Action(f.Owner, 5, chapter);
            Check.Equal(9, f.Game.materials[p], "Refine only charges once");
            f.Action(f.Owner, 19, chapter * 10 + 1);
            Check.True((f.Game.traitMasks[0] & (1 << p)) != 0, "Refined trait switches at safety");
            Check.Near(100 + 10 * Math.Min(chapter, 6) + 6 * f.Game.Attr(0), f.Game.MaxHealth(0), "First six clears increase max health, and the level's 体魄 by six a point");
            f.Action(f.Owner, 8);
            Check.Equal(0, f.Game.stage, "Return to camp after repair");
        }
        Check.Equal(127, f.Game.unlockMasks[0], "All seven permanent weapons");
        Check.Equal(127, f.Game.refineMasks[0], "All seven one-time refinements");
        Check.Equal(0, f.Game.savedCheckpoints[0], "Ending clears resume checkpoint");
        f.Accept(f.Owner); f.Step(0.5); f.Accept(f.Owner); f.Clients[1].FlushSave();
        Check.Equal(f.Game.PackSlot(0), PlayerData.Strings[(1, f.Clients[1].saveKey)], "Ending is saved from actual runtime");
    }

    [Scenario("Server clock: VRChat's negative, wrapping counter is read on the game's own clock")]
    private static void NegativeAndWrappingClock()
    {
        // VRChat's server time is a signed 32-bit counter of milliseconds. For weeks it is negative, and every 49.7
        // days it wraps from its largest value to its smallest. With 0 standing for "never", a negative clock made
        // every enemy read as broken for a huge count of seconds, so none acted; every attack was refused as still
        // cooling; nobody could be hurt. Across the wrap every pending deadline stuck for good.
        double[] clocks = { -1234567.5, 2147482.0 };
        for (int run = 0; run < clocks.Length; run++)
        {
            string on = " on run " + run;
            var f = new RuntimeFixture(clocks[run]); f.StartSolo();
            f.Step(1);
            f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3);
            Check.Equal(2, f.Game.stage, "Depart starts the route" + on);
            // Kinds 0 and 1 walk to the player, kind 2 shoots from where it stands.
            Vector3[] atSpawn = (Vector3[])f.Game.enemyPositions.Clone();
            Vector3 player = f.Owner.GetPosition();
            // The counter wraps 1.65 s after the world was entered on the second run. A guard and a break are raised
            // before it, and the enemies' first seconds run across it.
            f.Rpc(f.Owner, "RequestBlock", true);
            Check.True(f.Game.blockUntil[0] > Clock(f), "The guard is up" + on);
            f.Combat.BreakEnemy(0, 5f, Clock(f));
            double then = Clock(f);
            f.Step(3);
            Check.True(!(f.Game.blockUntil[0] > Clock(f)), "The guard came down after its four fifths of a second" + on);
            Check.True(f.Game.enemyBreakUntil[0] > Clock(f), "A five-second break is still on" + on);
            Check.Near(0, Vector3.Distance(f.Game.enemyPositions[0], atSpawn[0]), "A broken enemy stands still" + on);
            // The chapter's second creature is the spore sac, which keeps its place and throws; the first walks.
            Check.Near(0, Vector3.Distance(f.Game.enemyPositions[1], atSpawn[1]), "The spore sac keeps its place while it throws" + on);
            Check.True(Vector3.Distance(f.Game.enemyPositions[3], player) < Vector3.Distance(atSpawn[3], player) - 0.2f, "The other walking enemy closes in" + on);
            Check.True(f.Game.enemyCastSerials[2] > 0, "The archer has cast" + on);
            f.Step(3.5);
            Check.True(!(f.Game.enemyBreakUntil[0] > Clock(f)), "The break is over after five seconds" + on);
            Check.True(Vector3.Distance(f.Game.enemyPositions[0], player) < Vector3.Distance(atSpawn[0], player) - 1f, "Enemy 0 acts again once its break is over" + on);
            // Attacks: the first lands, the second waits for the weapon's cooldown, and a blow still wounds.
            int target = 1;
            float before = f.Game.enemyHealth[target];
            f.Attack(f.Owner, target);
            Check.True(f.Game.enemyHealth[target] < before, "An attack lands" + on);
            float after = f.Game.enemyHealth[target];
            f.Attack(f.Owner, target);
            Check.Near(after, f.Game.enemyHealth[target], "The next attack waits for the cooldown" + on);
            f.RetreatAndStep(1.3); f.Step(0.6);
            float health = f.Game.health[0];
            f.Game.Hurt(0, 10f, f.Owner.GetPosition() + Vector3.forward, -1);
            Check.Near(health - 10, f.Game.health[0], "A blow wounds the player" + on);
            Check.Near(8.4, Clock(f) - then, "The clock kept its own pace throughout" + on, 0.02);
            Check.True(Clock(f) > 0, "And it counts up from zero" + on);
        }
    }

    // The clock the game's deadlines are read on.
    private static double Clock(RuntimeFixture f)
    {
        SLHGame game = f.Game;
        return game.Now();
    }

    [Scenario("Interface wording: riddles by default, plain on request, node names, difficulty lamps")]
    private static void InterfaceWording()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        // Every node of every chapter has a name in both wordings, and only the plain one carries an order.
        int named = 0;
        for (int c = 1; c <= 7; c++)
            for (int n = 0; n < 8; n++)
                for (int boss = 0; boss <= 1; boss++)
                {
                    string riddle = f.Game.NodeCaption(c, n, boss == 1, false), plain = f.Game.NodeCaption(c, n, boss == 1, true);
                    Check.True(riddle.StartsWith("» ") && riddle.Length > 2, "A riddle node name carries the mark of a thing to press, and is not empty");
                    Check.True(plain.Length > 0 && plain != riddle, "Plain node name differs from the riddle name");
                    named += 2;
                }
        Check.Equal(224, named, "All 112 nodes resolve in both wordings");
        Check.Equal("» 细藤结", f.Game.NodeCaption(1, 0, false, false), "A riddle names only what the node looks like");
        Check.Equal("藤结 二 · 粗", f.Game.NodeCaption(1, 1, false, true), "Plain wording adds the order");
        Check.Equal("» 环印", f.Game.NodeCaption(5, 1, true, false), "The guardian's ring nodes give nothing away");
        Check.Equal("环印 二", f.Game.NodeCaption(5, 1, true, true), "Plain wording numbers the guardian's ring nodes");
        Check.Equal("» 印记", f.Game.NodeCaption(6, 5, false, false), "Unused nodes keep a neutral name");
        Check.Equal("印记 3 · 无关", f.Game.NodeCaption(1, 2, false, true), "In plain wording an unused node says that it is");
        Check.Equal("灯序 三 · 潮", f.Game.NodeCaption(7, 2, false, true), "The echo lamps are numbered in plain wording");

        // Wire the boards and captions the generator registers, then read what the authority writes into them.
        var hintBoard = new GameObject("Hint board").AddComponent<UnityEngine.UI.Text>();
        f.Game.hintBoards = new[] { hintBoard }; f.Game.hintKinds = new[] { 4 }; f.Game.hintChapters = new[] { 1 }; f.Game.hintCount = 1;
        // As the generator wires them: words over six puzzle nodes in every chapter, and over only the guardian
        // stations a chapter's fight uses. The other places stay empty.
        bool Used(int chapter, int node) { return chapter == 2 ? node < 3 || (node >= 4 && node <= 6) : chapter == 7 ? node < 6 : chapter == 4 ? node < 4 : node < 3; }
        f.Game.nodeCaptions = new UnityEngine.UI.Text[56]; f.Game.bossNodeCaptions = new UnityEngine.UI.Text[56];
        for (int i = 0; i < 56; i++)
        {
            int node = i % 8;
            if (node < 6) f.Game.nodeCaptions[i] = new GameObject("Node " + i).AddComponent<UnityEngine.UI.Text>();
            if (Used(1 + i / 8, node)) f.Game.bossNodeCaptions[i] = new GameObject("Boss node " + i).AddComponent<UnityEngine.UI.Text>();
        }
        f.Game.difficultyCaptions = new UnityEngine.UI.Text[3]; f.Game.difficultyLamps = new GameObject[3];
        for (int d = 0; d < 3; d++)
        {
            f.Game.difficultyCaptions[d] = new GameObject("Difficulty " + d).AddComponent<UnityEngine.UI.Text>();
            f.Game.difficultyLamps[d] = new GameObject("Lamp " + d);
        }
        f.Game.hintCaption = new GameObject("Hint toggle").AddComponent<UnityEngine.UI.Text>();
        // The boards above are wired after the first frames; the scene generator wires them before play.
        typeof(SLHGame).GetField("lastHintMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(f.Game, -1);
        f.Step(0.3);
        Check.Equal("» 细藤结", f.Game.nodeCaptions[0].text, "The words over a node carry its riddle name");
        Check.Equal("» 种床藤结", f.Game.bossNodeCaptions[0].text, "The words over a guardian's node carry its riddle name");
        Check.Equal("» 避雷柱 · 右", f.Game.nodeCaptions[5 * 8 + 2].text, "Rod nodes are named by where they stand");
        Check.True(f.Game.nodeCaptions[6] == null && f.Game.nodeCaptions[7] == null && f.Game.nodeCaptions[8] != null, "Six nodes a chapter have words; the anchors of the secret and of the old echo have none");
        Check.True(f.Game.bossNodeCaptions[2] != null && f.Game.bossNodeCaptions[3] == null && f.Game.bossNodeCaptions[8] != null && f.Game.bossNodeCaptions[8 + 3] == null && f.Game.bossNodeCaptions[8 + 6] != null && f.Game.bossNodeCaptions[8 + 7] == null,
            "Only the stations a chapter's fight uses have words: three in the first chapter, six in the second, the seventh perch among them");
        Check.Equal(f.Game.PuzzleRiddle(1), hintBoard.text, "A mechanism board shows the riddle");
        Check.Equal("» 提示 · 谜语", f.Game.hintCaption.text, "The hint toggle names the current wording");
        Check.True(f.Game.difficultyLamps[1].activeSelf && !f.Game.difficultyLamps[0].activeSelf && !f.Game.difficultyLamps[2].activeSelf, "Only the chosen difficulty's lamp is lit");
        Check.True(f.Game.difficultyCaptions[1].text.Contains("#F5C95C") && f.Game.difficultyCaptions[1].text.Contains("普通"), "The chosen difficulty is written in gold");
        Check.True(f.Game.difficultyCaptions[2].text.Contains("#9AA39A") && f.Game.difficultyCaptions[2].text.Contains("困难"), "Other difficulties stay muted");

        // One press on the paper bird turns every board and button to plain wording for this reader alone.
        f.Action(f.Owner, 26); f.Step(0.3);
        Check.Equal(f.Game.PuzzleTeaching(1), hintBoard.text, "The same board now teaches the order");
        Check.Equal("藤结 一 · 细", f.Game.nodeCaptions[0].text, "Node buttons now carry the order");
        Check.Equal("种床 一", f.Game.bossNodeCaptions[0].text, "Guardian node buttons now carry the order");
        Check.True(f.Game.hintCaption.text.Contains("明示"), "The toggle now offers to go back to riddles");
        f.Action(f.Owner, 26); f.Step(0.3);
        Check.Equal(f.Game.PuzzleRiddle(1), hintBoard.text, "A second press restores the riddle");
        Check.Equal("» 细藤结", f.Game.nodeCaptions[0].text, "Node names return to what can be seen");

        // Two failed runs in a row relax the wording for the whole party, whatever the reader chose.
        f.Game.wipes = 2; f.Step(0.3);
        Check.Equal(f.Game.PuzzleTeaching(1), hintBoard.text, "After two wipes the board teaches");
        Check.Equal("藤结 一 · 细", f.Game.nodeCaptions[0].text, "After two wipes the nodes carry the order");
        Check.True(f.Game.hintCaption.text.Contains("明示"), "The toggle reflects the relaxed wording");
        f.Game.wipes = 0; f.Step(0.3);
        Check.Equal(f.Game.PuzzleRiddle(1), hintBoard.text, "A fresh run returns to riddles");

        // The host's difficulty choice moves the lamp and the gold caption.
        f.Action(f.Owner, 25, 2); f.Step(0.3);
        Check.Equal(2, f.Game.difficulty, "Host selects hard");
        Check.True(f.Game.difficultyLamps[2].activeSelf && !f.Game.difficultyLamps[1].activeSelf, "The hard lamp is lit now");
        Check.True(f.Game.difficultyCaptions[2].text.Contains("#F5C95C") && f.Game.difficultyCaptions[1].text.Contains("#9AA39A"), "Gold follows the new choice");

        // Enemy labels name the attack in one word plus its ground mark; plain wording adds the dodge.
        f.Game.enemyKinds[0] = 1;
        var view = new GameObject("Enemy view").AddComponent<SLHEnemyView>(); view.game = f.Game; view.enemyIndex = 0;
        Check.Equal("披铁守卫", view.EnemyName(false), "Riddle wording names the heavy guard by its look");
        Check.Equal("重甲守卫 · 绕到侧后", view.EnemyName(true), "Plain wording names the heavy guard by its answer");
        f.Game.enemyKinds[0] = 2;
        Check.Equal("远程守卫 · 离开落点", view.EnemyName(true), "Plain wording names the ranged guard by its answer");
        f.Game.enemyKinds[0] = 3;
        Check.Equal("精英守卫 · " + f.Game.ChapterName(f.Game.chapter), view.EnemyName(true), "Plain wording names the elite guard and where it stands");
        f.Game.enemyKinds[0] = 1;
        Check.Equal("无面舞者", view.GuardianName(5, false), "The dancer's riddle name hides the tell");
        Check.Equal("无面舞者 · 完整环印", view.GuardianName(5, true), "The dancer's plain name gives the tell");
        Check.Equal("最后的守灯人", view.GuardianName(7, false), "The last keeper's riddle name carries no phase");
        f.Game.bossPhase = 2;
        Check.Equal("最后的守灯人 · 第二相", view.GuardianName(7, true), "Plain wording names the keeper's phase in words");
        f.Game.bossPhase = 1;
        Check.Equal("落点 ●", view.Tell(false, 3), "A riddle tell pairs one word with the ground mark");
        Check.Equal("落点 · 快离开", view.Tell(true, 3), "A plain tell says where to go");
        for (int shape = 1; shape <= 7; shape++)
        {
            Check.True(!view.Tell(true, shape).Contains("：") && !view.Tell(true, shape).Contains("="), "A plain tell reads as a dodge, not a legend");
            Check.True(!view.Tell(true, shape).Contains("（") && !view.EnemyName(true).Contains("（"), "No bracketed aside survives in an enemy label");
        }

        // Nothing written for players still reads like a design note.
        for (int kind = 0; kind <= 18; kind++)
        {
            if (kind == 16) continue;
            for (int wording = 0; wording <= 1; wording++)
            {
                f.Game.localPlayer.explicitHints = wording == 1;
                string board = f.Game.Hint(kind, 1, 0) + f.Game.Hint(kind, 4, 0) + f.Game.Hint(kind, 7, 0);
                foreach (string gone in new[] { "（", "）", "主机", "名单", "本区", "本关", "关代", "PCVR", "=" })
                    Check.True(!board.Contains(gone), "Hint kind " + kind + " no longer contains '" + gone + "'");
            }
        }
        f.Game.localPlayer.explicitHints = false;
    }

    private static UnityEngine.UI.Text HudLine()
    {
        return new GameObject("HUD line").AddComponent<UnityEngine.UI.Text>();
    }

    [Scenario("HUD wording: no save or restore talk, no roster of one, and the plate only once joined")]
    private static void HudWording()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer reader = f.Clients[f.Owner.playerId];
        reader.hudText = HudLine(); reader.slotText = HudLine(); reader.lootText = HudLine();
        reader.objectiveText = HudLine(); reader.partyText = HudLine();
        reader.hudPlate = new GameObject("HUD plate");
        reader.weaponText = HudLine();
        f.Step(0.3);
        Check.True(reader.hudPlate.activeSelf, "The plate shows once the player has joined");
        string hud = reader.hudText.text + reader.slotText.text + reader.lootText.text + reader.objectiveText.text + reader.partyText.text;
        foreach (string gone in new[] { "存档", "恢复", "Local", "★[", "入队后", "已恢复" })
            Check.True(!hud.Contains(gone), "The joined HUD never shows the development wording '" + gone + "'");
        Check.True(reader.slotText.text.Contains("一 旅者剑") && reader.slotText.text.Contains("三 旅者剑"), "Quick slots are numbered in words");
        // Nothing is summoned on joining: the weapon line says so, and names how to call it.
        Check.True(reader.weaponText.text.Contains("未召唤武器"), "On joining the weapon line says that no weapon is summoned");
        Check.True(reader.partyText.text.Contains("F 召唤") && reader.partyText.text.Contains("Tab / B 行囊") && reader.partyText.text.Contains("1 2 3 快捷位"),
            "The control line names how the weapon is called and the backpack opened");
        f.Summon(f.Owner, 0); f.Step(0.3);
        // The weapon line names what is in hand and what the left hand carries instead of it; the summoned slot is marked.
        Check.True(reader.weaponText.text.Contains("旅者剑") && reader.weaponText.text.Contains("左手") && reader.weaponText.text.Contains("圆盾"),
            "The weapon line names the weapon and the shield in the left hand");
        Check.True(reader.slotText.text.Contains("» 一 旅者剑"), "The summoned quick slot is the marked one");
        f.Game.weaponSlots[0] = 13; f.Step(0.3);
        Check.True(reader.weaponText.text.Contains("猎弓") && reader.weaponText.text.Contains("持弓") && !reader.weaponText.text.Contains("圆盾"),
            "A bow takes the left hand, and the line says so instead of naming a shield");
        f.Game.weaponSlots[0] = 0; f.Game.offHands[0] = 0; f.Step(0.3);
        Check.True(reader.weaponText.text.Contains("空手"), "A bare left hand is named as well");
        f.Game.offHands[0] = SLHGame.RoundShield;
        Check.True(reader.hudText.text.Contains("生命") && reader.hudText.text.Contains("专注") && reader.hudText.text.Contains("药"), "Vitals stay on the first line");
        Check.True(reader.partyText.text.Contains("J 攻击"), "The control line is spaced and complete");

        // Materials nobody holds are not named: the line starts at the essence instead of with a blank token.
        Check.True(reader.lootText.text.StartsWith("<color=#EFE6CC>精粹 "), "With no materials the loot line starts at the essence");
        f.Game.materials[0] = 5; f.Game.materials[2] = 2; f.Step(0.3);
        Check.True(reader.lootText.text.Contains("<color=#FF9E52>● 青藤纤维 5　● 凝潮珠 2</color>　<color=#EFE6CC>精粹"),
            "Materials in hand are named once each, inside one coloured token");

        // Someone who has not joined yet sees only the first step: no plate, no slots, no loot.
        var g = new RuntimeFixture(); g.Restore(g.Owner);
        SLHPlayer visitor = g.Clients[g.Owner.playerId];
        visitor.hudText = HudLine(); visitor.slotText = HudLine(); visitor.lootText = HudLine();
        visitor.objectiveText = HudLine(); visitor.partyText = HudLine();
        visitor.hudPlate = new GameObject("HUD plate");
        g.Step(0.3);
        Check.True(!visitor.hudPlate.activeSelf, "Before joining the plate stays hidden");
        Check.Equal("", visitor.slotText.text, "Before joining no slots are listed");
        Check.Equal("", visitor.hudText.text, "Before joining no vitals are listed");
        Check.True(visitor.objectiveText.text.Contains("加入"), "Before joining the first step is the only line");
    }

    // Width of a line in 30 em characters, as the boards measure them: CJK, full-width marks and arrows are one
    // character, Latin letters and digits about half, spaces a third. Rich-text tags take no room.
    private static float TextWidth(string line)
    {
        float width = 0f;
        bool tag = false;
        foreach (char ch in line)
        {
            if (ch == '<') { tag = true; continue; }
            if (ch == '>') { tag = false; continue; }
            if (tag) continue;
            width += ch == ' ' ? .34f : ch >= 0x2e80 || (ch >= 0x2190 && ch <= 0x21ff) ? 1f : .56f;
        }
        return width;
    }

    [Scenario("Board fit: every hint, in both wordings, stays whole on its board or in its note in the air")]
    private static void BoardFit()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        // The camp's boards, as the camp builder's HintBoard calls give them: kind, width and height in tenths of a
        // metre. Kind 1 is the teaser over each of the seven gates, for each chapter; the rest are the camp's own.
        // Kinds 3, 10, 11, 13, 14 and 18 stand on no board: the pages of the backpack close with lines of their own,
        // measured in BackpackWording, and the forge's costs and the shortcut's rule are summed up by words that
        // change with what the reader carries (FloatingWords).
        int[][] boards = { new[] { 0, 70, 19 }, new[] { 1, 44, 19 }, new[] { 7, 110, 19 }, new[] { 8, 64, 19 }, new[] { 9, 60, 19 }, new[] { 15, 60, 19 } };
        foreach (int[] board in boards)
        {
            // Measured off the built boards in ClientSim: the body is 88% of the board wide less 10 cm of padding, a
            // line of 30 em is 46 canvas units (0.36 m), a title takes .70 m and the padding .05 m. A 1.5 m board
            // holds two lines, a 1.9 m board three, a 2.3 m board four.
            float characters = board[1] / 10f * .88f * 4f - .4f;
            int lines = (int)(((board[2] / 10f - .70f) - .05f) / .36f);
            int kind = board[0];
            for (int chapter = kind == 1 ? 1 : 0; chapter <= (kind == 1 ? 7 : 0); chapter++)
            {
                foreach (int wording in new[] { 0, 1 })
                {
                    f.Game.localPlayer.explicitHints = wording == 1;
                    string text = f.Game.Hint(kind, chapter, -1);
                    int wrapped = 0;
                    foreach (string line in text.Split('\n'))
                    {
                        float width = TextWidth(line);
                        Check.True(width <= characters, "Hint kind " + kind + " chapter " + chapter + (wording == 1 ? " plain" : " riddle")
                            + " line '" + line + "' is " + width.ToString("0.0") + " characters on a board " + characters.ToString("0.0") + " wide");
                        wrapped += (int)Math.Ceiling(width / Math.Max(characters, 1f) - .001f);
                    }
                    Check.True(wrapped <= lines, "Hint kind " + kind + " chapter " + chapter + (wording == 1 ? " plain" : " riddle")
                        + " needs " + wrapped + " lines; the board holds " + lines);
                }
            }
        }

        // The notes in the air, one of each kind in every chapter: the arrival's riddle, the mechanism's, the
        // sanctuary's, the guardian's, the secret's and the old echo's. Each is sized to the wider and the longer of
        // its two wordings as the generator measures them (TextWidth's counts, an eighth to spare and 20 cm, less the
        // 10 cm of padding on the text), in words of 30 em that hold one line to a row. Laid out with the font's own
        // advances, read from the font file, no row of either wording may run past its box: a row that did would wrap
        // into the row below it, and the last row would be cut off whole.
        foreach (int kind in new[] { 2, 4, 5, 6, 12, 17 })
            for (int chapter = 1; chapter <= 7; chapter++)
            {
                string[] wordings = new string[2];
                for (int wording = 0; wording <= 1; wording++)
                {
                    f.Game.localPlayer.explicitHints = wording == 1;
                    wordings[wording] = f.Game.Hint(kind, chapter, -1);
                }
                float widest = 0f;
                foreach (string wording in wordings) foreach (string row in wording.Split('\n')) widest = Math.Max(widest, TextWidth(row));
                float box = (widest * 30f / 120f * 1.12f + .2f - .1f) * 120f / 30f;
                for (int wording = 0; wording <= 1; wording++)
                    foreach (string row in wordings[wording].Split('\n'))
                        Check.True(FontMap.Width(row) <= box, "Note " + kind + " chapter " + chapter + (wording == 1 ? " plain" : " riddle") + " row '" + row + "' is "
                            + FontMap.Width(row).ToString("0.00") + " ems wide as the font sets it; its box is " + box.ToString("0.0") + " ems");
            }
        f.Game.localPlayer.explicitHints = false;
    }

    // A moment passes and the panel rewrites its cards, as it does about three times a second while it is open.
    private static void Browse(RuntimeFixture f, SLHBackpack bag) { f.Step(0.35); HeadlessWorld.Invoke(bag, "Update"); }

    // A backpack with its cards, as the generator wires one, out of plain test objects: every card is a GameObject
    // carrying its press, so that showing and hiding it can be seen.
    private static SLHInteraction BackpackCard(RuntimeFixture f, SLHPlayer player, string name, int argument)
    {
        var card = new GameObject(name).AddComponent<SLHInteraction>();
        card.game = f.Game; card.player = player; card.action = 29; card.argument = argument; card.clickZone = true;
        return card;
    }
    private static SLHBackpack Backpack(RuntimeFixture f, SLHPlayer player)
    {
        var bag = new GameObject("Backpack").AddComponent<SLHBackpack>();
        bag.game = f.Game; bag.player = player;
        bag.panel = new GameObject("Panel");
        for (int i = 0; i < bag.cards.Length; i++) { bag.cards[i] = BackpackCard(f, player, "Card " + i, i); bag.cardCaptions[i] = HudLine(); bag.cardNames[i] = HudLine(); bag.cardStates[i] = HudLine(); }
        for (int t = 0; t < bag.tabCaptions.Length; t++) bag.tabCaptions[t] = HudLine();
        for (int q = 0; q < bag.quickCards.Length; q++) { bag.quickCards[q] = BackpackCard(f, player, "Quick " + q, SLHBackpack.Quick + q); bag.quickCaptions[q] = HudLine(); }
        bag.previousCard = BackpackCard(f, player, "Previous", SLHBackpack.Previous); bag.previousCaption = HudLine();
        bag.nextCard = BackpackCard(f, player, "Next", SLHBackpack.Next); bag.nextCaption = HudLine();
        bag.closeCard = BackpackCard(f, player, "Close", SLHBackpack.Close); bag.closeCaption = HudLine();
        bag.dismissCard = BackpackCard(f, player, "Dismiss", SLHBackpack.Dismiss); bag.dismissCaption = HudLine();
        bag.info = HudLine();
        // The readout and the toast, out of the world as they are built: the readout's bars and lines, and the toast's line.
        bag.readout = new GameObject("Readout"); bag.readout.SetActive(false);
        bag.readoutHealthFill = new GameObject("ReadoutHealthFill").AddComponent<UnityEngine.UI.Image>();
        bag.readoutFocusFill = new GameObject("ReadoutFocusFill").AddComponent<UnityEngine.UI.Image>();
        bag.readoutDashFill = new GameObject("ReadoutDashFill").AddComponent<UnityEngine.UI.Image>();
        bag.readoutXpFill = new GameObject("ReadoutXpFill").AddComponent<UnityEngine.UI.Image>();
        bag.readoutHealthText = HudLine(); bag.readoutFocusText = HudLine(); bag.readoutPotionText = HudLine(); bag.readoutLine = HudLine();
        bag.toast = new GameObject("Toast"); bag.toast.SetActive(false); bag.toastText = HudLine();
        return bag;
    }

    // A line in the air, as the generator hangs one: words on a canvas of their own, with their reach.
    private static UnityEngine.UI.Text FloatingLine(string words, Vector3 at)
    {
        UnityEngine.UI.Text line = HudLine();
        line.transform.position = at; line.text = words;
        return line;
    }
    private static UnityEngine.UI.Text[] Lines(int count)
    {
        var lines = new UnityEngine.UI.Text[count];
        for (int i = 0; i < count; i++) lines[i] = HudLine();
        return lines;
    }
    // A moment passes and the driver turns its lines, as it does ten times a second.
    private static void Turn(RuntimeFixture f, SLHPrompts prompts) { f.Step(0.1); HeadlessWorld.Invoke(prompts, "Update"); }

    [Scenario("Floating words: each shows within its reach and turns to the eye about the upright only; the forge's, the refining's and the shortcuts' words follow what the reader carries and how far the party has come; the pack's hints page holds the rest")]
    private static void FloatingWords()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPrompts prompts = new GameObject("LocalPrompts").AddComponent<SLHPrompts>();
        UnityEngine.UI.Text departure = FloatingLine("» 出发", new Vector3(4, 2, 0)), riddle = FloatingLine("歇口气。", new Vector3(-3, 5, -3)),
            title = FloatingLine("3 / 8  三叉林道", new Vector3(0, 3, -12)), edge = FloatingLine("At the reach", new Vector3(0, 1.6f, 6)), over = FloatingLine("Just past it", new Vector3(0, 1.6f, 6.02f));
        prompts.lines = new[] { departure, riddle, title, edge, over, null };
        prompts.reach = new[] { 6f, 9f, 10f, 6f, 6f, 6f };
        // The traveller stands at the origin, the eye 1.6 m up.
        f.Owner.Position = Vector3.zero;
        Check.True(prompts.interval > 0f && prompts.interval <= .25f, "The lines are turned a few times a second, not every frame: every " + prompts.interval + " s");
        Turn(f, prompts);
        Check.True(departure.enabled, "The words of a control four metres off show within their reach of six");
        Check.True(!title.enabled, "A room's name twelve metres off is hidden within its reach of ten");
        Check.True(edge.enabled && !over.enabled, "The reach is the line's own: six metres shows, and a step past it does not");
        Check.Position(new Vector3(4, 2, 0), departure.transform.position, "A line turns where it hangs; it never moves to the reader");
        Check.Position(Vector3.right, departure.transform.forward, "Its face turns to the eye");
        Check.Position(new Vector3(-.7071068f, 0, -.7071068f), riddle.transform.forward, "A line high above the eye turns to it without tipping: the eye below reads it level");
        Check.Position(Vector3.forward, title.transform.forward, "A line out of reach keeps the turn it had");

        // Between turns nothing changes: the driver looks once an interval, not every frame.
        f.Owner.Position = new Vector3(100, 0, 0);
        HeadlessWorld.Invoke(prompts, "Update");
        Check.True(departure.enabled, "Before the next turn the lines stay as they were");
        Turn(f, prompts);
        Check.True(!departure.enabled && !riddle.enabled && !edge.enabled && !title.enabled, "A turn hides every line now out of reach, the empty place among them notwithstanding");

        // It is the eye that reads, not the feet: in VR the tracked head is what the lines are measured from and turned to.
        f.Owner.Position = Vector3.zero;
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, new Vector3(0, 3, -8), Quaternion.identity);
        Turn(f, prompts);
        Check.True(title.enabled, "Measured from the tracked head, the room's name four metres off shows");
        Check.True(!departure.enabled, "And the departure's words, nine metres from that head, do not");
        Check.Position(Vector3.back, title.transform.forward, "The name turns to where the head is, north of it");

        // A line straight at the eye keeps the turn it had: there is no side of it to face.
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, riddle.transform.position, Quaternion.identity);
        Vector3 faced = riddle.transform.forward;
        Turn(f, prompts);
        Check.True(riddle.enabled, "A line at the eye's own place shows");
        Check.Position(faced, riddle.transform.forward, "And is not turned: there is no side of it to face the eye");

        // Nobody there to read: nothing turns, nothing is hidden, nothing fails.
        HeadlessWorld.Advance(0.1); Networking.LocalPlayer = null;
        HeadlessWorld.Invoke(prompts, "Update");
        Check.True(riddle.enabled && title.enabled && !departure.enabled, "With no one in the world the lines stay as they were");
        f.Use(f.Owner);

        // The words over the forge, the refining and the two shortcuts of every chapter, as the generator wires them.
        var forge = new RuntimeFixture(); forge.StartSolo();
        SLHGame g = forge.Game;
        g.forgeCaptions = Lines(7); g.refineCaptions = Lines(7); g.shortcutCaptions = Lines(7); g.shortcutBackCaptions = Lines(7);
        g.forgeCaptions[1].text = "as built"; g.refineCaptions[1].text = "as built"; g.shortcutCaptions[1].text = "as built";
        g.chapter = 1; g.stage = 4; g.checkpoint = 1; forge.Step(0.3);
        Check.Equal("» 锻造 芽纹剑\n青藤纤维 0/12 · 精粹 0/3", g.forgeCaptions[0].text, "The forge's words name the weapon and count what the reader carries of what it costs");
        Check.Equal("精炼 · 点亮本章的灯后", g.refineCaptions[0].text, "The refining's words say what they wait for");
        Check.Equal("近路 · 修好机关后开启", g.shortcutCaptions[0].text, "The shortcut on from the sanctuary says what it waits for");
        Check.Equal("近路 · 修好机关后开启", g.shortcutBackCaptions[0].text, "And the one back from the forge");
        Check.True(g.forgeCaptions[1].text == "as built" && g.refineCaptions[1].text == "as built" && g.shortcutCaptions[1].text == "as built", "Another chapter's words are left as they were built");
        g.materials[0] = 15; g.essence[0] = 5; forge.Step(0.3);
        Check.Equal("» 锻造 芽纹剑\n青藤纤维 12/12 · 精粹 3/3", g.forgeCaptions[0].text, "The count stops at what the forging costs");
        forge.Action(forge.Owner, 4, 1); forge.Step(0.3);
        Check.True(g.HasWeapon(0, 1), "The weapon is forged");
        Check.Equal("<color=#F5C95C>芽纹剑</color>\n已锻造", g.forgeCaptions[0].text, "Once forged, its words say so, in gold");
        Check.Equal("精炼 · 点亮本章的灯后", g.refineCaptions[0].text, "The refining still waits for the lamp");
        g.clearMasks[0] |= 1; forge.Step(0.3);
        Check.Equal("» 精炼 芽纹剑\n8 青藤纤维 · 你带着 3", g.refineCaptions[0].text, "With the lamp lit the refining's words name its price and what is carried");
        g.materials[0] = 10; forge.Action(forge.Owner, 5, 1); forge.Step(0.3);
        Check.Equal("<color=#F5C95C>芽纹剑</color>\n已精炼", g.refineCaptions[0].text, "Once refined, in gold");
        g.checkpoint = 2; forge.Step(0.3);
        Check.Equal("» 去锻台", g.shortcutCaptions[0].text, "With the mechanism solved the shortcut's words name where it goes");
        Check.Equal("» 去圣所", g.shortcutBackCaptions[0].text, "And the way back names the sanctuary");
        // A new run shuts them again, until its own mechanism is solved.
        forge.Action(forge.Owner, 8); forge.Step(0.3);
        Check.Equal(0, g.stage, "The party is back in the camp");
        forge.Action(forge.Owner, 2, 1); forge.Step(0.3);
        Check.Equal("近路 · 修好机关后开启", g.shortcutCaptions[0].text, "In a new run the shortcut on is shut again");
        Check.Equal("近路 · 修好机关后开启", g.shortcutBackCaptions[0].text, "And the way back");

        // The lamp's two words are pressable only once the guardian is quiet: their volumes stay out of the arena
        // until then, so that no swing at the guardian is swallowed by them.
        var lampUse = new GameObject[7];
        for (int i = 0; i < 7; i++) lampUse[i] = new GameObject("LampUse " + i);
        g.lampZones = lampUse;
        g.stage = 7; forge.Step(0.3);
        Check.True(!lampUse[0].activeSelf && !lampUse[6].activeSelf, "While the guardian is awake the lamp's volumes are out of every arena");
        g.stage = 8; forge.Step(0.3);
        Check.True(lampUse[0].activeSelf && !lampUse[6].activeSelf, "Once it is quiet they are in, in that chapter alone");
        g.chapter = 0; g.stage = 0; forge.Step(0.3);
        Check.True(!lampUse[0].activeSelf, "And out again when the party is in the camp");
        g.chapter = 1; g.stage = 4; forge.Step(0.3);
        Check.True(!lampUse[0].activeSelf, "And in the forge's stage of a new run");

        // Someone who has not joined reads a price, and carries nothing the words would count.
        var outside = new RuntimeFixture();
        outside.Game.forgeCaptions = Lines(7); outside.Game.refineCaptions = Lines(7);
        outside.Game.chapter = 1; outside.Game.stage = 4; outside.Step(0.3);
        Check.Equal("» 锻造 芽纹剑\n12 青藤纤维 · 3 精粹", outside.Game.forgeCaptions[0].text, "Outside the party the forge's words are only its price");
        Check.Equal("精炼 · 点亮本章的灯后", outside.Game.refineCaptions[0].text, "And the refining's words say what they wait for");

        // The forge's whole rule is a page of the pack, with the reader's own stock at the end; every other kind reads
        // on the page as it does in the world.
        Check.Equal("路上的守卫留下材料，精英留下精粹。\n锻造 12 材料 · 3 精粹；点灯后 8 材料可精炼。\n你带着 青藤纤维 2 份 · 精粹 2", g.HintPage(3, 1, 0), "The forge's page holds its rule in three lines");
        foreach (int kind in new[] { 0, 1, 2, 4, 5, 6, 7, 8, 9, 11, 12, 13, 15, 17 })
            Check.Equal(g.Hint(kind, 4, 0), g.HintPage(kind, 4, 0), "Hint kind " + kind + " reads the same on the page as in the world");
        Check.True(!g.HintPage(3, 1, -1).Contains("你带着"), "Whoever carries nothing is told nothing about carrying");

        // The hints page: a card to a topic, the one in use marked and held whole in the closing line. Until the reader
        // chooses, the topic is the stage's.
        SLHPlayer holder = forge.Clients[forge.Owner.playerId];
        SLHBackpack pack = Backpack(forge, holder);
        pack.Open(true); pack.Select(4, SLHBackpack.Tab);
        g.stage = 4; Browse(forge, pack);
        Check.Equal(5, pack.tabCaptions.Length, "The pack has five pages");
        Check.Equal("<color=#F5C95C>提示</color>", pack.tabCaptions[4].text, "The page in use is named in gold");
        Check.Equal("<color=#9AA39A>武器</color>", pack.tabCaptions[0].text, "And the others in the muted grey");
        Check.Equal("<color=#F5C95C>» 锻台</color>\n<color=#9AA39A>费用与你带着的</color>", pack.cardCaptions[2].text, "At the forge the page opens on the forge's card, marked as the one in use");
        Check.Equal("路线\n<color=#9AA39A>本章怎么走</color>", pack.cardCaptions[1].text, "The other cards name their topic, unmarked");
        Check.Equal(g.HintPage(3, 1, 0), pack.info.text, "The closing line holds the whole of the topic in use");
        Check.Equal("<color=#9AA39A>提示 · 改为明示</color>\n<color=#9AA39A>纸鸟也可以</color>", pack.cardCaptions[11].text, "The twelfth card offers the other wording");
        for (int card = 0; card < 12; card++) Check.True(pack.cards[card].gameObject.activeSelf, "Card " + card + " of the hints page shows");
        g.stage = 5; Browse(forge, pack);
        Check.Equal("<color=#F5C95C>» 机关</color>\n<color=#9AA39A>谜语或顺序</color>", pack.cardCaptions[3].text, "At the mechanism the mechanism's card is the one in use");
        g.stage = 6; Browse(forge, pack);
        Check.Equal("<color=#F5C95C>» 圣所</color>\n<color=#9AA39A>开战前的准备</color>", pack.cardCaptions[4].text, "In the sanctuary, the sanctuary's");
        g.stage = 7; Browse(forge, pack);
        Check.Equal("<color=#F5C95C>» 守护者</color>\n<color=#9AA39A>它的弱点</color>", pack.cardCaptions[5].text, "At the guardian, the guardian's");
        g.stage = 8; Browse(forge, pack);
        Check.True(pack.cardCaptions[5].text.StartsWith("<color=#F5C95C>»"), "At the lamp, still the guardian's");
        g.stage = 2; Browse(forge, pack);
        Check.Equal("<color=#F5C95C>» 路线</color>\n<color=#9AA39A>本章怎么走</color>", pack.cardCaptions[1].text, "On the road, the road's");
        Check.Equal(g.HintPage(2, 1, 0), pack.info.text, "And its whole rule is the closing line");

        // A topic the reader chooses stays chosen, whatever the stage; and the twelfth card turns the wording.
        g.stage = 5; Browse(forge, pack);
        pack.Select(4, 5); Browse(forge, pack);
        Check.Equal("<color=#F5C95C>» 守护者</color>\n<color=#9AA39A>它的弱点</color>", pack.cardCaptions[5].text, "Pressing a card makes its topic the one in use");
        Check.Equal("机关\n<color=#9AA39A>谜语或顺序</color>", pack.cardCaptions[3].text, "And the one that was in use is named plainly again");
        Check.Equal(g.BossRiddle(1), pack.info.text, "The closing line holds the guardian's riddle");
        g.stage = 6; Browse(forge, pack);
        Check.True(pack.cardCaptions[5].text.StartsWith("<color=#F5C95C>»"), "A topic the reader chose stays chosen, whatever the stage");
        pack.Select(4, 11); Browse(forge, pack);
        Check.True(holder.explicitHints, "The twelfth card turns the wording for this reader, as the camp's paper bird does");
        Check.Equal(g.BossTeaching(1), pack.info.text, "The topic in use now teaches");
        Check.Equal("<color=#9AA39A>提示 · 改为谜语</color>\n<color=#9AA39A>纸鸟也可以</color>", pack.cardCaptions[11].text, "And the card offers to turn it back");
        pack.Select(4, 0); Browse(forge, pack);
        Check.True(pack.info.text.StartsWith("本章武器：芽纹剑"), "The chapter's weapon card reads as its teaser does");
        Check.Equal("守护者\n<color=#9AA39A>它的弱点</color>", pack.cardCaptions[5].text, "And the guardian's card gives up the mark");

        // In the camp the page opens on the chapter's weapon, and reads of the first chapter; and a sheet past the
        // last page is the last page.
        var camp = new RuntimeFixture(); camp.StartSolo();
        SLHBackpack rest = Backpack(camp, camp.Clients[camp.Owner.playerId]);
        rest.Open(true); rest.Select(9, SLHBackpack.Tab); Browse(camp, rest);
        Check.Equal("<color=#F5C95C>提示</color>", rest.tabCaptions[4].text, "A sheet past the last page is the last page");
        Check.Equal("<color=#F5C95C>» 本章武器</color>\n<color=#9AA39A>本章的武器</color>", rest.cardCaptions[0].text, "In the camp the page opens on the chapter's weapon");
        Check.Equal(camp.Game.Hint(1, 1, 0), rest.info.text, "And reads of the first chapter");
    }

    [Scenario("Backpack: its cards follow what the authority holds, and every choice goes through the same entries")]
    private static void BackpackWording()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        FieldInfo localMessage = typeof(SLHPlayer).GetField("localMessage", BindingFlags.NonPublic | BindingFlags.Instance);
        SLHBackpack bag = Backpack(f, me);
        // It opens for a party member, and before the one-time choice its weapons page offers the three starting
        // weapons and nothing else.
        bag.Open(true); Browse(f, bag);
        Check.True(bag.IsOpen() && bag.panel.activeSelf, "The backpack opens for a party member");
        Check.Equal("<color=#F5C95C>起步 · 旅者剑</color>\n<color=#9AA39A>可格挡</color>", bag.cardCaptions[0].text, "The first starting weapon is named as a starting choice");
        Check.Equal("<color=#F5C95C>起步 · 猎弓</color>\n<color=#9AA39A>不能格挡</color>", bag.cardCaptions[1].text, "So is the bow, with a word on its guard");
        Check.True(bag.cardCaptions[2].text.Contains("双刃") && !bag.cards[3].gameObject.activeSelf, "The third choice is the twin blades, and nothing else is offered");
        Check.True(bag.info.text.Contains("三选一"), "The page says that the choice is made once");
        bag.Select(0, 1); f.Step(0.2);
        Check.True(f.Game.HasWeapon(0, 13) && f.Game.weaponSlots[0] == 13, "Choosing a starter puts it in the first quick slot");
        Check.True(f.Game.weaponOut[0] && f.Game.EquippedWeapon(0) == 13, "And summons it at once");

        // The weapons page lists what is owned, in id order: the one summoned in gold, a quick slot named under its weapon.
        Browse(f, bag);
        Check.Equal("<color=#F5C95C>猎弓</color>\n<color=#F5C95C>召唤中</color>", bag.cardCaptions[1].text, "The summoned weapon is named in gold");
        Check.Equal("旅者剑\n<color=#9AA39A>快捷位 二</color>", bag.cardCaptions[0].text, "A weapon in a quick slot names the first slot that holds it");
        Check.Equal("<color=#F5C95C>» 一 猎弓</color>", bag.quickCaptions[0].text, "The quick bar names the slot by its number and its weapon, the summoned one in gold with its mark");
        Check.Equal("<color=#9AA39A>二 旅者剑</color>", bag.quickCaptions[1].text, "And the others in the muted grey");
        Check.True(bag.dismissCard.gameObject.activeSelf && bag.closeCaption.text == "<color=#9AA39A>收起</color>", "A summoned weapon can be put away, and the panel closed");
        bag.Select(0, 0); f.Step(0.2);
        Check.True(f.Game.weaponSlots[0] == 13 && f.Game.selectedSlots[0] == 1 && f.Game.EquippedWeapon(0) == 0 && f.Game.weaponOut[0], "Pressing a weapon that sits in a quick slot summons it from there");
        Check.True(f.Game.HasWeapon(0, 13), "The starter is still owned, and still in its own slot");
        bag.Select(0, SLHBackpack.Quick + 2); f.Step(0.2);
        Check.Equal(2, f.Game.selectedSlots[0], "Pressing a quick slot summons that slot");
        Check.True(((string)localMessage.GetValue(me)).Contains("快捷位 三"), "And says which one, in a word");
        bag.Select(0, SLHBackpack.Dismiss); f.Step(0.2); Browse(f, bag);
        Check.True(!f.Game.weaponOut[0] && !f.Game.weaponHeld[0], "The weapon is put away, and the world holds none for this player");
        Check.True(!bag.dismissCard.gameObject.activeSelf, "With nothing summoned there is nothing to put away");

        // In a fight only what is already in a quick slot can be called: the quick slots themselves wait for safety.
        f.Game.unlockMasks[0] = 1; f.Game.stage = 2; Browse(f, bag);
        int forged = Array.FindIndex(Enumerable.Range(0, bag.cards.Length).ToArray(), i => bag.cards[i].gameObject.activeSelf && bag.cardCaptions[i].text.Contains("芽纹剑"));
        Check.True(forged >= 0, "A weapon owned but in no quick slot has its card");
        bag.Select(0, forged); f.Step(0.2);
        Check.True(f.Game.weaponSlots[0] == 13 && f.Game.weaponSlots[1] == 0 && f.Game.weaponSlots[2] == 0, "In a fight a card does not change what the quick slots hold");
        Check.True(((string)localMessage.GetValue(me)).Contains("交战中"), "It refuses with a word that says why");
        f.Game.stage = 0;

        // The left hand: one card per choice, the worn one marked, the uncrafted ones saying so.
        bag.Select(1, SLHBackpack.Tab); Browse(f, bag);
        Check.Equal("空手\n<color=#9AA39A>可选</color>", bag.cardCaptions[0].text, "The first choice is a bare left hand");
        Check.Equal("<color=#F5C95C>» 圆盾</color>\n<color=#9AA39A>左手戴着</color>", bag.cardCaptions[1].text, "The round shield is the one worn by default");
        Check.Equal("<color=#9AA39A>冲撞盾</color>\n<color=#9AA39A>尚未解锁</color>", bag.cardCaptions[2].text, "A shield not crafted yet says so in muted text");
        Check.True(bag.info.text.Contains("左手：圆盾") && bag.info.text.Contains("减伤七成"), "The page names the shield worn and what it does");
        bag.Select(1, 2); f.Step(0.2);
        Check.Equal(SLHGame.RoundShield, f.Game.OffHand(0), "Choosing a shield the player does not own changes nothing");
        Check.True(((string)localMessage.GetValue(me)).Contains("冲撞盾") && ((string)localMessage.GetValue(me)).Contains("打造"), "A shield not crafted yet is refused with a word that says where to get it");
        f.Game.gearMasks[0] |= 1 << (10 - 8); Browse(f, bag);
        Check.Equal("冲撞盾\n<color=#9AA39A>可选</color>", bag.cardCaptions[2].text, "Once crafted, the shield reads as a plain choice");
        bag.Select(1, 2); f.Step(0.2); Browse(f, bag);
        Check.Equal(10, f.Game.OffHand(0), "Choosing it puts the basher shield in the left hand");
        Check.Equal("<color=#F5C95C>» 冲撞盾</color>\n<color=#9AA39A>左手戴着</color>", bag.cardCaptions[2].text, "The worn shield is the marked one");
        Check.Equal("圆盾\n<color=#9AA39A>可选</color>", bag.cardCaptions[1].text, "The round shield is no longer marked");
        bag.Select(1, 0); f.Step(0.2);
        Check.Equal(0, f.Game.OffHand(0), "The bare-hand choice empties the left hand");

        // Refinement and traits: a weapon not forged says so, one forged can be refined once its lamp is lit, and
        // its two traits are then switched freely.
        bag.Select(2, SLHBackpack.Tab); bag.Select(2, 0); Browse(f, bag);
        Check.Equal("<color=#9AA39A>潮汐杖</color>\n<color=#9AA39A>未锻造</color>", bag.cardCaptions[2].text, "A chapter weapon not forged yet says so");
        Check.Equal("<color=#F5C95C>» 芽纹剑</color>\n<color=#9AA39A>可精炼</color>", bag.cardCaptions[0].text, "A forged weapon is named as the one chosen");
        Check.Equal("<color=#9AA39A>特性一</color>\n<color=#9AA39A>弱点削架势</color>", bag.cardCaptions[7].text, "Before refinement a trait is named with what it does, in the muted grey");
        Check.Equal("<color=#9AA39A>精炼</color>\n<color=#9AA39A>点灯后可炼</color>", bag.cardCaptions[9].text, "And what refinement waits for is said in two words");
        bag.Select(2, 9); f.Step(0.2);
        Check.Equal(0, f.Game.refineMasks[0], "Refining waits for the chapter's lamp");
        f.Game.clearMasks[0] |= 1; f.Game.materials[0] = 20; bag.Select(2, 9); f.Step(0.2); Browse(f, bag);
        Check.Equal(1, f.Game.refineMasks[0], "Once the lamp is lit the weapon is refined for its material");
        Check.Equal("<color=#F5C95C>» 特性一</color>\n弱点削架势", bag.cardCaptions[7].text, "The first trait is chosen to begin with, and says what it does");
        Check.Equal("特性二\n格挡回专注", bag.cardCaptions[8].text, "The second is offered beside it");
        Check.Equal("<color=#7FD9A6>已精炼</color>\n<color=#7FD9A6>免费切换</color>", bag.cardCaptions[9].text, "And the weapon says it is refined");
        bag.Select(2, 8); f.Step(0.2); Browse(f, bag);
        Check.Equal(1, f.Game.traitMasks[0], "Pressing the second trait chooses it");
        Check.Equal("<color=#F5C95C>» 特性二</color>\n格挡回专注", bag.cardCaptions[8].text, "And the mark moves to it");

        // Crafting: what can be paid is named in ember with its cost, what is locked or owned says so, and pressing
        // an affordable piece crafts it.
        f.Game.essence[0] = 3; bag.Select(3, SLHBackpack.Tab); Browse(f, bag);
        Check.Equal("<color=#FF9E52>双刃</color>\n<color=#9AA39A>藤纤维×10·精1</color>", bag.cardCaptions[0].text, "An affordable piece is named in ember, with its cost in short under it");
        Check.Equal("<color=#9AA39A>守誓大剑</color>\n<color=#9AA39A>尚未解锁</color>", bag.cardCaptions[1].text, "A piece from a chapter not reached yet says so");
        Check.Equal("<color=#7FD9A6>» 猎弓</color>\n<color=#7FD9A6>已持有</color>", bag.cardCaptions[4].text, "An owned piece says so");
        Check.True(bag.info.text.Contains("回响越险"), "The page keeps the riddle");
        bag.Select(3, 0); f.Step(0.2); Browse(f, bag);
        Check.True(f.Game.HasWeapon(0, 14) && f.Game.materials[0] == 2 && f.Game.essence[0] == 2, "Pressing an affordable piece crafts it for exactly its recipe");
        Check.Equal("<color=#7FD9A6>» 双刃</color>\n<color=#7FD9A6>已持有</color>", bag.cardCaptions[0].text, "And its card says it is owned");
        Check.True(bag.info.text.Contains("精粹 2"), "The page counts the essence that is left");

        // With more weapons than cards, the page turns.
        f.Game.unlockMasks[0] = 127; f.Game.gearMasks[0] = 4095; bag.Select(0, SLHBackpack.Tab); Browse(f, bag);
        Check.Equal("<color=#9AA39A>»</color>", bag.nextCaption.text, "Twenty weapons need a second page: the mark that turns it forward shows");
        Check.True(!bag.previousCard.gameObject.activeSelf, "And nothing to turn back on the first page");
        Check.True(bag.cards[9].gameObject.activeSelf && bag.cardCaptions[9].text.Contains("裂岳大剑"), "The first page shows twelve, in id order");
        bag.Select(0, SLHBackpack.Next); Browse(f, bag);
        Check.Equal("<color=#9AA39A>«</color>", bag.previousCaption.text, "On the second page the mark that turns back shows");
        Check.True(!bag.nextCard.gameObject.activeSelf, "The second page is the last");
        Check.True(bag.cards[7].gameObject.activeSelf && bag.cardCaptions[7].text.Contains("链盾") && !bag.cards[8].gameObject.activeSelf, "It shows the eight that remain");

        // The panel closes from its own card, and by itself for someone who has left the party.
        bag.Select(0, SLHBackpack.Close);
        Check.True(!bag.IsOpen() && !bag.panel.activeSelf, "The close card closes the panel");
        bag.Open(true); f.Action(f.Owner, 1); f.Step(0.4); Browse(f, bag);
        Check.True(!bag.IsOpen(), "Leaving the party closes the backpack");
        var g = new RuntimeFixture(); g.Restore(g.Owner);
        SLHBackpack stranger = Backpack(g, g.Clients[g.Owner.playerId]);
        stranger.Open(true);
        Check.True(!stranger.IsOpen(), "It does not open for someone outside the party");

        // On desktop the board stands before the body at its built size of millimetres, a little further off than in VR,
        // and turns after the eye only once the eye has turned well away: the eye runs over its cards by turning, and a
        // board that turned with every glance could never be read. Walking, it walks too: it is never left behind.
        var h = new RuntimeFixture(); h.StartSolo();
        SLHPlayer desk = h.Clients[h.Owner.playerId];
        SLHBackpack laid = Backpack(h, desk);
        laid.panel.transform.localScale = Vector3.one * SLHBackpack.Unit;
        h.Owner.Position = new Vector3(3f, 0f, 4f); h.Owner.Rotation = Quaternion.Euler(0f, 90f, 0f);
        UnityEngine.Time.deltaTime = .1f;
        laid.Open(true); HeadlessWorld.Invoke(laid, "PostLateUpdate");
        Check.Near(SLHBackpack.Unit * laid.boardScale, laid.panel.transform.localScale.x, "The board keeps its built scale of millimetres: 40 by 34 cm, as it was built", .0000001);
        Vector3 head = h.Owner.Position + Vector3.up * 1.6f;
        Vector3 way = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;
        Check.Position(head + way * laid.boardDistanceDesk - Vector3.up * laid.boardDrop, laid.panel.transform.position, "It stands before the eye, on the way the body faces, a little further off than in VR and a little under the level of the eye");
        Check.True(laid.boardDistanceDesk > laid.boardDistance && laid.boardDrop > 0f && laid.boardDrop < .1f, "Further off than in VR, whose view is wider, and a little under the level of the eye");
        Check.True(Vector3.Dot(laid.panel.transform.rotation * Vector3.back, way) < -.95f && Vector3.Dot(laid.panel.transform.rotation * Vector3.up, way) > 0f, "Turned the way the body faces, its face to the eye and its top leaning away from it");
        // Every edge of it lies inside a desktop view at that distance, without turning: a desktop view takes in about
        // 100 degrees across and 60 up and down.
        Check.True(.2f < laid.boardDistanceDesk * Mathf.Tan(50f * Mathf.Deg2Rad) && .17f < laid.boardDistanceDesk * Mathf.Tan(30f * Mathf.Deg2Rad), "Its edges lie inside the view without turning");
        Vector3 put = laid.panel.transform.position;
        // On desktop the eye is the pointer, and the board keeps still only while the eye stays near it: a card the eye
        // has turned to must still be in the view. It once stood 44 degrees to one side at the edge of VR's wide
        // leeway, and the card the pointer was aimed at was off the screen (ClientSim, 2026-12-25).
        h.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, head, Quaternion.Euler(0f, 90f + laid.boardTurnDesk - 5f, 0f));
        HeadlessWorld.Invoke(laid, "PostLateUpdate");
        Check.Position(put, laid.panel.transform.position, "The eye turns " + (laid.boardTurnDesk - 5f).ToString("0") + " degrees, inside the desktop leeway, and the board keeps still");
        Check.True(laid.boardTurnDesk < laid.boardTurn && laid.boardTurnDesk + 17f < 46f, "The desktop leeway is small enough that the board's far edge stays inside a 60-degree view before the board follows");
        // Past the desktop's own leeway, though still inside VR's wider one, the board already swings: the two leeways
        // are not one.
        h.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, head, Quaternion.Euler(0f, 90f + laid.boardTurnDesk + 12f, 0f));
        HeadlessWorld.Invoke(laid, "PostLateUpdate");
        Check.True(Vector3.Distance(put, laid.panel.transform.position) > .0001f, "The eye turns " + (laid.boardTurnDesk + 12f).ToString("0") + " degrees, past the desktop leeway and still inside VR's, and the board already swings");
        h.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, head, Quaternion.Euler(0f, 90f + laid.boardTurnDesk + 40f, 0f));
        HeadlessWorld.Invoke(laid, "PostLateUpdate");
        Check.True(Vector3.Distance(put, laid.panel.transform.position) > .01f, "The eye turns past the leeway, and the board swings after it");
        for (int i = 0; i < 10; i++) HeadlessWorld.Invoke(laid, "PostLateUpdate");
        Check.Near(0, Vector3.Distance(head + Quaternion.Euler(0f, 90f + laid.boardTurnDesk + 40f, 0f) * Vector3.forward * laid.boardDistanceDesk - Vector3.up * laid.boardDrop, laid.panel.transform.position), "And stands before the eye again", .02f);
        h.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, head, Quaternion.Euler(0f, 170f, 0f));
        HeadlessWorld.Invoke(laid, "PostLateUpdate");
        Check.True(Vector3.Distance(head + Quaternion.Euler(0f, 90f + laid.boardTurnDesk + 40f, 0f) * Vector3.forward * laid.boardDistanceDesk - Vector3.up * laid.boardDrop, laid.panel.transform.position) > .01f, "The eye turns well away, and the board swings after the body");
        for (int i = 0; i < 10; i++) HeadlessWorld.Invoke(laid, "PostLateUpdate");
        Check.Near(0, Vector3.Distance(head + Quaternion.Euler(0f, 170f, 0f) * Vector3.forward * laid.boardDistanceDesk - Vector3.up * laid.boardDrop, laid.panel.transform.position), "And stands before the body again", .02f);
        h.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.Head);
        for (int i = 0; i < 10; i++) HeadlessWorld.Invoke(laid, "PostLateUpdate");
        h.Owner.Position += way * .5f;
        HeadlessWorld.Invoke(laid, "PostLateUpdate");
        Check.Position(h.Owner.Position + Vector3.up * 1.6f + way * laid.boardDistanceDesk - Vector3.up * laid.boardDrop, laid.panel.transform.position, "Its owner walks, and the board walks with them: it is never left behind to be walked back to");
        laid.Select(0, SLHBackpack.Close);
        Check.True(!laid.IsOpen(), "Its own card closes it");

        // The line that closes the board is 382 mm wide at 11 em: 34 characters and a little to spare.
        foreach (int kind in new[] { 13 })
            foreach (int wording in new[] { 0, 1 })
            {
                f.Game.localPlayer.explicitHints = wording == 1;
                foreach (string line in f.Game.Hint(kind, 0, -1).Split('\n'))
                    Check.True(TextWidth(line) <= 34f, "Hint kind " + kind + " line '" + line + "' fits the backpack's closing line");
            }
        f.Game.localPlayer.explicitHints = false;
    }

    [Scenario("Left hand: the shield is equipment of its own, saved with the record and honoured by the guard")]
    private static void OffHand()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        // Every traveller starts with the round shield in the left hand; the sword itself only catches blows. The
        // shield is worn whether or not a weapon is summoned, and with nothing summoned it is all there is.
        Check.Equal(SLHGame.RoundShield, f.Game.OffHand(0), "A new traveller carries the round shield in the left hand");
        Check.True(f.Game.OffHandShown(0) && !f.Game.weaponOut[0], "The shield is worn while no weapon is summoned");
        Check.Equal(SLHGame.RoundShield, f.Game.GuardItem(0), "The round shield is what stops a blow");
        f.Summon(f.Owner, 0); f.Step(0.2);
        Check.Equal(SLHGame.RoundShield, f.Game.GuardItem(0), "The round shield, not the sword, is what stops a blow once the sword is out too");
        Check.Equal(2, f.Game.GuardQuality(0), "Sword and round shield guard like a shield");
        Check.Equal(1, f.Game.BlockQuality(0), "On its own the sword only catches a blow");
        Check.Equal(2, f.Game.BlockQuality(SLHGame.RoundShield), "The round shield's own guard value");

        // The shield can be left off; the sword then catches blows with its blade alone. With nothing summoned and
        // the left hand bare, there is nothing to catch a blow at all.
        f.Action(f.Owner, 28, 0);
        Check.Equal(0, f.Game.OffHand(0), "The left hand can be left bare");
        Check.Equal(0, f.Game.GuardItem(0), "Without a shield the sword is its own guard");
        Check.Equal(1, f.Game.GuardQuality(0), "A bare-handed swordsman catches blows with the blade");
        f.Action(f.Owner, 30); f.Step(0.2);
        Check.Equal(-1, f.Game.GuardItem(0), "With the sword put away and the left hand bare nothing guards");
        Check.Equal(0, f.Game.GuardQuality(0), "So no guard can be raised");
        f.Action(f.Owner, 28, SLHGame.RoundShield);
        Check.Equal(SLHGame.RoundShield, f.Game.OffHand(0), "The round shield goes back on, and guards on its own");
        f.Summon(f.Owner, 0);

        // Weapons that take both hands, or already are a shield, leave no room for it.
        f.Game.weaponSlots[0] = 13;
        Check.True(!f.Game.OffHandShown(0), "A bow needs the left hand; the shield stays off");
        Check.Equal(0, f.Game.GuardQuality(0), "A bow cannot block, shield or no shield");
        f.Game.weaponSlots[0] = 14;
        Check.True(!f.Game.OffHandShown(0) && f.Game.GuardQuality(0) == 0, "Twin blades leave no hand for a shield and cannot block");
        f.Game.weaponSlots[0] = 8;
        Check.True(!f.Game.OffHandShown(0) && f.Game.GuardQuality(0) == 1, "A greatsword takes both hands and catches blows with its blade");
        f.Game.weaponSlots[0] = 10;
        Check.True(!f.Game.OffHandShown(0), "A shield held as a weapon is not worn twice");
        Check.Equal(10, f.Game.GuardItem(0), "The weapon-shield is its own guard");
        f.Game.weaponSlots[0] = 15;
        Check.True(f.Game.OffHandShown(0) && f.Game.GuardQuality(0) == 2, "The one-handed war axe leaves room for the shield");
        f.Game.weaponSlots[0] = 0;

        // A crafted shield belongs to the left hand only once it has been crafted.
        f.Action(f.Owner, 28, 17);
        Check.Equal(SLHGame.RoundShield, f.Game.OffHand(0), "A tower shield the player does not own cannot be worn");
        f.Action(f.Owner, 28, 21);
        Check.Equal(SLHGame.RoundShield, f.Game.OffHand(0), "No other kind of item goes in the left hand");
        f.Game.gearMasks[0] |= 1 << (17 - 8);
        f.Action(f.Owner, 28, 17);
        Check.Equal(17, f.Game.OffHand(0), "Once crafted, the tower shield can go to the left hand");
        Check.Equal(3, f.Game.GuardQuality(0), "The tower shield guards like a heavy shield from the left hand");

        // The tower shield in the left hand stops blows from every direction; the guard is counted for its owner.
        f.Step(3.5);
        f.Rpc(f.Owner, "RequestBlock", true);
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "A sword with a shield in the left hand can raise a guard");
        f.Step(0.4);
        float health = f.Game.health[0];
        f.Use(f.Owner); f.Game.Hurt(0, 40, f.Owner.Position + new Vector3(0, 0, -4), -1);
        Check.Near(health - 40 * 0.12f, f.Game.health[0], "The tower shield covers every direction from the left hand");
        Check.Equal(1, f.Game.guardStops[0], "The stopped blow is counted for the player to hear and feel");
        f.Rpc(f.Owner, "RequestBlock", false);

        // Floating shields on the left arm still stop one hit each.
        f.Game.gearMasks[0] |= 1 << (12 - 8); f.Action(f.Owner, 28, 12);
        f.Game.shieldCharges[0] = 3; health = f.Game.health[0];
        f.Step(0.6);
        f.Use(f.Owner); f.Game.Hurt(0, 40, f.Owner.Position + new Vector3(0, 0, -4), -1);
        Check.Near(health, f.Game.health[0], "A floating shield on the left arm stops a hit from behind");
        Check.Equal(2, f.Game.shieldCharges[0], "One charge spent");
        f.Action(f.Owner, 28, SLHGame.RoundShield);
        f.Game.shieldCharges[0] = 0;

        // The record carries the choice, older records start with the round shield, and a record naming a shield
        // its owner never crafted is refused.
        string packed = f.Game.PackSlot(0);
        Check.Equal(31, packed.Split('|').Length, "Record keeps version 5 with 31 fields");
        Check.Equal("20", packed.Split('|')[28], "The left-hand shield is the last field");
        Check.True(f.Clients[1].ValidRecord(packed), "Own packed record validates locally");
        Check.True(!f.Clients[1].ValidRecord(Record3((28, 18))), "A record naming a shield its owner never crafted is refused");
        Check.True(f.Clients[1].ValidRecord(Record3((28, 0))), "A record with a bare left hand is valid");
        Check.True(f.Clients[1].ValidRecord(Record2((26, 1 << (17 - 8)))), "A version 2 record is still valid");
        VRCPlayerApi friend = f.AddActor(2, restore: false, join: false);
        PlayerData.Strings[(2, f.Clients[2].saveKey)] = Record3((28, 17), (26, 1 << (17 - 8)));
        f.Restore(friend); f.Join(friend);
        Check.Equal(17, f.Game.OffHand(f.Slot(friend)), "The left-hand shield comes back from the record");
        VRCPlayerApi elder = f.AddActor(3, restore: false, join: false);
        PlayerData.Strings[(3, f.Clients[3].saveKey)] = Record2();
        f.Restore(elder); f.Join(elder);
        Check.Equal(SLHGame.RoundShield, f.Game.OffHand(f.Slot(elder)), "An older record starts with the round shield");
        VRCPlayerApi stranger = f.AddActor(4, restore: false, join: false);
        PlayerData.Strings[(4, f.Clients[4].saveKey)] = Record3((28, 19));
        f.Restore(stranger); f.Join(stranger);
        Check.Equal(-1, f.Slot(stranger), "A record that claims a shield never crafted does not join");
        Check.True(f.Clients[4].storageError, "The impossible record is reported and left untouched");
    }

    [Scenario("Hand readout: in VR it comes over the left hand raised before the chest, wherever the controller points, goes when the hand leaves, keeps out of the guard's way and of the board's, and carries the bars, the flask and the objective; the board stands half a metre before the body and turns after it; a notice stands before the body for a few seconds; nothing follows the head")]
    private static void HandReadout()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        SLHBackpack bag = Backpack(f, me); me.backpack = bag;
        me.hudRoot = new GameObject("HUD").transform;
        bag.panel.transform.localScale = Vector3.one * SLHBackpack.Unit;
        // Desktop keeps its HUD, and has no hand to raise a readout over.
        f.Owner.inVR = false; f.Step(0.1);
        HeadlessWorld.Invoke(me, "LateUpdate"); HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(me.hudRoot.gameObject.activeSelf && !bag.readout.activeSelf && !bag.toast.activeSelf, "On desktop the HUD shows, and neither the readout nor the toast is in the world");
        // VR: nothing stands before the traveller until the left hand is raised before the chest. A strip once stood
        // always at the waist, where the eye had to look 58 degrees down to read a line one degree high and a hand's
        // ray had to be aimed from the far side of it; and before that it lay along the wrist by a guess at the
        // controller's axes, and sat in the palm of whoever held one the usual way.
        f.Owner.inVR = true;
        f.Owner.Position = new Vector3(2f, 0f, 3f); f.Owner.Rotation = Quaternion.identity;
        UnityEngine.Time.deltaTime = .1f;
        bag.panel.transform.localScale = Vector3.one * SLHBackpack.Unit;
        Vector3 feet = f.Owner.Position; const float eye = 1.6f;
        Vector3 headAt = feet + Vector3.up * eye;
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, headAt, Quaternion.identity);
        HeadlessWorld.Invoke(me, "LateUpdate");
        Check.True(!me.hudRoot.gameObject.activeSelf, "In VR the HUD is put away: nothing follows the head");
        // A hand hanging by the side brings nothing.
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, feet + new Vector3(-.3f, .8f, .1f), Quaternion.Euler(0f, 0f, 90f));
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(!bag.readout.activeSelf, "With the left hand down by the side, nothing stands before the traveller");
        // The hand raised before the chest: a forearm held across the body, a third of a metre from the eye and a
        // hand's width under its level.
        Vector3 raised = headAt + new Vector3(-.2f, -.28f, .22f);
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, raised, Quaternion.Euler(0f, 0f, 90f));
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(!bag.readout.activeSelf, "The hand has only just come up: the readout waits a moment, so that a hand passing by does not flash it");
        HeadlessWorld.Advance(.2f); UnityEngine.Time.deltaTime = .1f; HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(bag.readout.activeSelf, "Raised before the chest, the readout comes over the hand");
        Vector3 over = raised + Vector3.up * bag.readoutUp;
        Check.Position(over, bag.readout.transform.position, "Over the hand, a hand's width above it: not in the palm");
        // Which way the controller points is nothing to it: only where the hand is decides. And it is turned about the
        // upright to the eye, never nodding with the hand.
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, raised, Quaternion.Euler(160f, 40f, 120f));
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.Position(over, bag.readout.transform.position, "Turn the controller as it will, the readout stays over the hand");
        Vector3 toEye = headAt - over; toEye.y = 0f;
        Check.True(Vector3.Dot(bag.readout.transform.rotation * Vector3.back, toEye.normalized) > .95f, "Its face is turned to the eye");
        Check.Position(Vector3.up, bag.readout.transform.rotation * Vector3.up, "Turned about the upright only: a slate that nodded with the hand would swim");
        Check.Near(SLHBackpack.Unit * bag.readoutScale, bag.readout.transform.localScale.x, "Drawn at its built size of millimetres", .0000001);
        // The eye looks elsewhere: the readout stays by the hand, for it is the hand that brought it.
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, headAt, Quaternion.Euler(0f, 30f, 0f));
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.Position(over, bag.readout.transform.position, "The eye turns, and the readout stays over the hand");
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, headAt, Quaternion.identity);
        // Out of the zone, one way at a time: too far, too near, level with the eye, or round to the side of the body.
        Vector3[] away = { headAt + new Vector3(-.2f, -.28f, .66f), headAt + new Vector3(-.08f, -.1f, .06f), headAt + new Vector3(-.2f, -.02f, .22f), headAt + new Vector3(-.42f, -.28f, -.1f) };
        string[] why = { "too far from the eye", "too close to the face", "level with the eye, as a hand raised to it is", "round to the side of the body" };
        for (int i = 0; i < away.Length; i++)
        {
            f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, raised, Quaternion.identity);
            HeadlessWorld.Invoke(bag, "PostLateUpdate"); HeadlessWorld.Advance(.2f); UnityEngine.Time.deltaTime = .1f; HeadlessWorld.Invoke(bag, "PostLateUpdate");
            Check.True(bag.readout.activeSelf, "Back before the chest, it comes again (" + why[i] + ")");
            f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, away[i], Quaternion.identity);
            HeadlessWorld.Invoke(bag, "PostLateUpdate");
            Check.True(bag.readout.activeSelf, "The hand leaves the zone, and the readout stays a moment, so that it does not flicker at the edge (" + why[i] + ")");
            HeadlessWorld.Advance(.5f); UnityEngine.Time.deltaTime = .1f; HeadlessWorld.Invoke(bag, "PostLateUpdate");
            Check.True(!bag.readout.activeSelf, "Then it goes: the hand is " + why[i]);
        }
        // The guard comes up in that hand, a shield before the player: the readout keeps out of its way, and comes back
        // with the guard down.
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, raised, Quaternion.identity);
        HeadlessWorld.Invoke(bag, "PostLateUpdate"); HeadlessWorld.Advance(.2f); UnityEngine.Time.deltaTime = .1f; HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(bag.readout.activeSelf, "The hand back before the chest brings the readout again");
        System.Reflection.FieldInfo held = typeof(SLHPlayer).GetField("guardHeld", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        held.SetValue(me, true);
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(!bag.readout.activeSelf, "The guard comes up in that hand, and the readout goes at once");
        held.SetValue(me, false);
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(!bag.readout.activeSelf, "The guard down, it waits its moment again");
        HeadlessWorld.Advance(.2f); UnityEngine.Time.deltaTime = .1f; HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(bag.readout.activeSelf, "Then it comes back");
        // The shield is in that hand, the guard down: the readout still comes, and stands above the shield's rim. With
        // the shield in that hand it stood behind the shield's face, and whoever held the shield saw nothing
        // (2026-12-26, in a headset).
        var shieldObject = new GameObject("Shield"); SLHShield shield = shieldObject.AddComponent<SLHShield>();
        shield.game = f.Game; shield.player = me; me.shield = shield;
        shield.OnPickup();
        Check.True(me.ShieldInHand(), "The shield is in the hand, as the player's own pickup says");
        Check.True(!me.GuardUp(), "And the guard is down");
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(bag.readout.activeSelf, "With the shield in that hand and the guard down, the readout comes");
        Check.Position(raised + Vector3.up * (bag.readoutUp + bag.readoutShieldUp), bag.readout.transform.position, "And stands higher: above the shield's rim, whose top is 0.28 m over the hand");
        Check.True(bag.readout.transform.position.y - raised.y - SLHBackpack.Unit * 33f > .28f, "Its lower edge is clear of a shield held upright");
        shield.OnDrop();
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.Position(over, bag.readout.transform.position, "The shield out of the hand, it stands over the hand again");
        me.shield = null;
        // The board opens before the body, and the readout goes: the board is what the raised hand would be under.
        bag.Open(true); HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(bag.IsOpen() && bag.panel.activeSelf && !bag.readout.activeSelf, "The board opens, and the readout goes");
        Vector3 boardAt = headAt + new Vector3(0f, -bag.boardDrop, bag.boardDistance);
        Check.Position(boardAt, bag.panel.transform.position, "The board stands half a metre before the eye, a little under its level");
        Check.True(Vector3.Dot(bag.panel.transform.rotation * Vector3.back, Vector3.back) > .95f && Vector3.Dot(bag.panel.transform.rotation * Vector3.up, Vector3.forward) > 0f, "Turned the way the body faces, its top leaning away from it");
        Check.Near(SLHBackpack.Unit * bag.boardScale, bag.panel.transform.localScale.x, "Drawn at its built size of millimetres: 40 by 34 cm", .0000001);
        // The eye looks about within its leeway: the board keeps still. Turned well away, it swings after the body, one
        // step of its swing at a time.
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, headAt, Quaternion.Euler(0f, 40f, 0f));
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.Position(boardAt, bag.panel.transform.position, "The eye turns 40 degrees, and the board keeps still");
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, headAt, Quaternion.Euler(0f, 120f, 0f));
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(Vector3.Distance(boardAt, bag.panel.transform.position) > .01f && Vector3.Distance(headAt + Quaternion.Euler(0f, 120f, 0f) * new Vector3(0f, -bag.boardDrop, bag.boardDistance), bag.panel.transform.position) > .05f, "It does not jump: one step of its swing at a time");
        for (int i = 0; i < 10; i++) HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.Near(0, Vector3.Distance(headAt + Quaternion.Euler(0f, 120f, 0f) * new Vector3(0f, -bag.boardDrop, bag.boardDistance), bag.panel.transform.position), "The eye turns 120 degrees, and the board swings round after the body", .02f);
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, headAt, Quaternion.identity);
        for (int i = 0; i < 10; i++) HeadlessWorld.Invoke(bag, "PostLateUpdate");
        // Its owner walks, and the board walks with them, at its distance from the eye whatever the player's height: a
        // shorter traveller has it as near as a tall one.
        f.Owner.Position += new Vector3(0f, 0f, 2f); headAt += new Vector3(0f, 0f, 2f);
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, headAt - Vector3.up * .3f, Quaternion.identity);
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.Position(headAt - Vector3.up * .3f + new Vector3(0f, -bag.boardDrop, bag.boardDistance), bag.panel.transform.position, "It walks with its owner, and hangs as near for a shorter traveller");
        bag.Open(false);
        // What the readout says: the authority's bars and numbers, the flask, and the objective; life under a third in red.
        Vector3 raised2 = headAt - Vector3.up * .3f + new Vector3(-.2f, -.28f, .22f);
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, raised2, Quaternion.identity);
        HeadlessWorld.Invoke(bag, "PostLateUpdate"); HeadlessWorld.Advance(.2f); UnityEngine.Time.deltaTime = .1f; HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(bag.readout.activeSelf, "The board closed, the readout comes back over the hand");
        bag.RefreshReadout();
        Check.Near(1, bag.readoutHealthFill.fillAmount, "The bars read the authority's: life whole");
        Check.True(bag.readoutPotionText.text.StartsWith("药 "), "And the flask is counted: " + bag.readoutPotionText.text);
        Check.True(bag.readoutLine.text.StartsWith("<color=#F5C95C>" + f.Game.Objective()), "The objective is on the readout, as it was on the strip and on the HUD");
        Check.Equal("" + Mathf.CeilToInt(f.Game.health[0]), bag.readoutHealthText.text, "Life whole is a plain number");
        float life = f.Game.health[0]; f.Game.health[0] = f.Game.MaxHealth(0) * .2f; bag.RefreshReadout();
        Check.Equal("<color=#FF7366>" + Mathf.CeilToInt(f.Game.health[0]) + "</color>", bag.readoutHealthText.text, "Life under a third is named in red: the one number a traveller must not have to look for");
        f.Game.health[0] = life; bag.RefreshReadout();
        // Before joining it says how to start.
        bool joined = me.accepted; int slot = me.localSlot;
        me.accepted = false; me.localSlot = -1; bag.RefreshReadout();
        string first = string.IsNullOrEmpty(f.Game.notice) ? "加入队伍，开始归途" : f.Game.notice;
        Check.Equal("<color=#F5C95C>" + first + "</color>", bag.readoutLine.text, "Before joining, the readout's line is the first step, as the HUD's was");
        me.accepted = joined; me.localSlot = slot;
        // A notice in VR stands before the body for a few seconds, and ticks the left hand to say so; on desktop it is
        // only read, on the HUD.
        int pulses = HeadlessWorld.Pulses.Count;
        me.LocalNotice("试试看。");
        Check.Equal(pulses + 1, HeadlessWorld.Pulses.Count, "A notice in VR ticks the left hand");
        Check.True(bag.toast.activeSelf && bag.toastText.text == "试试看。", "And stands before the body: " + bag.toastText.text);
        HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.Position(headAt - Vector3.up * .3f + new Vector3(0f, -bag.toastDistance * Mathf.Tan(bag.toastAngle * Mathf.Deg2Rad), bag.toastDistance), bag.toast.transform.position, "On the way the body faces, a little below the level of the eye");
        Check.True(bag.toast.transform.position.y < headAt.y - .3f - .1f && bag.toast.transform.position.y > headAt.y - .3f - .3f, "Low enough to be under the eye's line, and not so low that the eye must look down for it");
        HeadlessWorld.Advance(bag.toastSeconds - 1f); HeadlessWorld.Invoke(bag, "Update");
        Check.True(bag.toast.activeSelf, "It stays a few seconds");
        HeadlessWorld.Advance(1.5f); HeadlessWorld.Invoke(bag, "Update");
        Check.True(!bag.toast.activeSelf, "Then it goes");
        // A new word from the authority stands there too, once: the same word, standing on, brings nothing more.
        f.Game.notice = "风向变了。"; HeadlessWorld.Invoke(bag, "Update");
        Check.True(bag.toast.activeSelf && bag.toastText.text == "风向变了。", "A new word from the authority stands before the body");
        HeadlessWorld.Advance(bag.toastSeconds + 1f); HeadlessWorld.Invoke(bag, "Update"); HeadlessWorld.Invoke(bag, "Update");
        Check.True(!bag.toast.activeSelf, "The same word, said once, is not said again while it stands");
        f.Owner.inVR = false; pulses = HeadlessWorld.Pulses.Count;
        me.LocalNotice("桌面。");
        Check.Equal(pulses, HeadlessWorld.Pulses.Count, "On desktop a notice ticks nothing");
        HeadlessWorld.Invoke(me, "LateUpdate"); HeadlessWorld.Invoke(bag, "PostLateUpdate");
        Check.True(me.hudRoot.gameObject.activeSelf && !bag.readout.activeSelf && !bag.toast.activeSelf, "Back on desktop, the HUD returns, and the readout and the toast go out of the world");
        f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.LeftHand); f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.Head);
    }

    [Scenario("The backpack's buckle: a grip on the fourth item of the belt opens the board and a second grip closes it; the other three keep to their own work")]
    private static void BagBuckle()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        SLHBackpack bag = Backpack(f, me); me.backpack = bag;
        SLHGear buckle = new GameObject("BagBuckle").AddComponent<SLHGear>();
        buckle.game = f.Game; buckle.player = me; buckle.kind = 3;
        Check.True(!bag.IsOpen(), "The board is closed to begin with");
        buckle.OnPickup();
        Check.True(bag.IsOpen() && bag.panel.activeSelf, "A grip on the buckle opens the board");
        buckle.OnPickup();
        Check.True(!bag.IsOpen(), "A second grip closes it");
        buckle.OnPickup();
        Check.True(bag.IsOpen(), "And a third opens it again");
        buckle.Release();
        SLHGear bottle = new GameObject("PotionBottle").AddComponent<SLHGear>();
        bottle.game = f.Game; bottle.player = me; bottle.kind = 0;
        HeadlessWorld.Advance(.5f);
        bottle.OnPickup();
        Check.True(bag.IsOpen(), "The potion bottle keeps to its own work: the board stays as it was");
    }

    [Scenario("Hovering a card: the line under the backpack's grid explains the card the pointer rests on, by VRChat's own pointer or by the eye on desktop, and the page's own words when it rests on nothing")]
    private static void BackpackHover()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        SLHBackpack bag = Backpack(f, me); me.backpack = bag;
        bag.Open(true); HeadlessWorld.Advance(.4f); HeadlessWorld.Invoke(bag, "Update");
        // A fresh traveller's weapons page is the one-time choice of three.
        string page = bag.info.text;
        Check.True(page.Contains("三选一"), "The page says what it has to say of itself: " + page);
        // The card's two lines are drawn by two labels of its own, the name above and the state under it.
        Check.Equal("<color=#F5C95C>起步 · " + f.Game.WeaponName(0) + "</color>", bag.cardNames[0].text, "The name line goes to the label that draws it the larger");
        Check.Equal("<color=#9AA39A>可格挡</color>", bag.cardStates[0].text, "And the state line to the label under it");
        // Every line the runtime writes on a card fits its label, on every page: a name 92 mm at 12 em, a state 92 mm at
        // 10 em. A line too long would wrap, and the wrapped half of a one-line box is dropped without a word.
        for (int sheet = 0; sheet < 5; sheet++)
        {
            bag.Select(sheet, SLHBackpack.Tab);
            for (int c = 0; c < 12; c++)
            {
                if (!bag.cards[c].gameObject.activeSelf || bag.cardCaptions[c] == null) continue;
                string[] lines = bag.cardCaptions[c].text.Split(new char[] { (char)10 });
                Check.True(TextWidth(lines[0]) * 12f <= 92f, "The name of card " + c + " on page " + sheet + " fits its label: 「" + lines[0] + "」 is " + (TextWidth(lines[0]) * 12f).ToString("0") + " mm of 92");
                if (lines.Length > 1) Check.True(TextWidth(lines[1]) * 10f <= 92f, "The state of card " + c + " on page " + sheet + " fits its label: 「" + lines[1] + "」 is " + (TextWidth(lines[1]) * 10f).ToString("0") + " mm of 92");
                // What the pointer rests on a card reads in the line under the grid, four lines deep and 382 mm wide at
                // 11 em: the forge's card carries four, and a fifth, or a line too long, would be cut without a word.
                bag.cards[c].PointAt();
                string[] note = bag.info.text.Split(new char[] { (char)10 });
                Check.True(note.Length <= 4, "The note of card " + c + " on page " + sheet + " is " + note.Length + " lines deep, where the line under the grid holds four");
                foreach (string noteLine in note) Check.True(TextWidth(noteLine) * 11f <= 382f, "A line of the note of card " + c + " on page " + sheet + " fits the line under the grid: 「" + noteLine + "」 is " + (TextWidth(noteLine) * 11f).ToString("0") + " mm of 382");
            }
        }
        bag.Select(0, SLHBackpack.Tab);
        // VRChat's pointer comes to rest on the second card: the press's own event for that, as the generator wires it.
        bag.cards[1].PointAt();
        Check.Equal("<color=#F5C95C>起步武器 · " + f.Game.WeaponName(13) + "</color>\n<color=#9AA39A>" + f.Game.WeaponNote(13) + "。只能选一次，之后随时从行囊召唤。</color>", bag.info.text,
            "The line under the grid explains the card the pointer rests on");
        bag.cards[0].PointAt();
        Check.True(bag.info.text.StartsWith("<color=#F5C95C>起步武器 · " + f.Game.WeaponName(0) + "</color>"), "And the next one it rests on");
        // A quick slot, and the card that closes.
        bag.quickCards[1].PointAt();
        Check.Equal("<color=#F5C95C>快捷位 二：" + f.Game.WeaponName(f.Game.weaponSlots[1]) + "</color>\n<color=#9AA39A>点一下召唤它。左腰的换位扣是轮流换。</color>", bag.info.text, "A quick slot names its weapon and what a press does");
        bag.closeCard.PointAt();
        Check.True(bag.info.text.StartsWith("<color=#F5C95C>收起</color>") && bag.info.text.Contains("行囊扣"), "The card that closes says how else the board is closed");
        // On desktop the eye points, as the hand's ray does in VR.
        UnityEngine.Collider card = bag.cards[2].gameObject.AddComponent<UnityEngine.Collider>();
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = card };
        me.HoverAimed();
        UnityEngine.Physics.RaycastResult = null;
        Check.True(bag.info.text.StartsWith("<color=#F5C95C>起步武器 · " + f.Game.WeaponName(14) + "</color>"), "The eye rests on a card, and the line explains it");
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => null;
        me.HoverAimed();
        UnityEngine.Physics.RaycastResult = null;
        Check.Equal(page, bag.info.text, "The eye rests on nothing, and the page's own words come back");
        // The hints page: a topic's card carries the whole of that topic, before it is pressed.
        bag.Select(4, SLHBackpack.Tab);
        Check.True(bag.info.text == f.Game.HintPage(1, 1, 0), "The hints page opens on the stage's topic");
        bag.cards[2].PointAt();
        Check.Equal("<color=#F5C95C>锻台</color>\n" + f.Game.HintPage(3, 1, 0), bag.info.text, "Resting on the forge's card reads the forge's whole rule");
        bag.Hover(-1);
        Check.Equal(f.Game.HintPage(1, 1, 0), bag.info.text, "The pointer leaves, and the topic in use is read again");
        // The twelfth card turns the wording, and says so; a tab says nothing the page does not.
        bag.cards[11].PointAt();
        Check.Equal("<color=#F5C95C>改为明示</color>\n<color=#9AA39A>把世界里的谜语换成直白的说明，或换回去。营地的纸鸟也是它。</color>", bag.info.text, "The card that turns the wording says what it does");
        bag.tabs[3] = BackpackCard(f, me, "Tab 3", 300 + SLHBackpack.Tab);
        bag.tabs[3].PointAt();
        Check.Equal(f.Game.HintPage(1, 1, 0), bag.info.text, "The pointer rests on a tab, and the page's own words stand");
        bag.cards[2].PointAt(); bag.cards[2].PointLeft();
        Check.Equal(f.Game.HintPage(1, 1, 0), bag.info.text, "The pointer leaves a card, and the page's own words come back");
        // A word from the authority, changing, stands before the body once; the word there was to begin with does not.
        string standing = f.Game.notice; f.Owner.inVR = true; bag.Open(false); bag.Open(true); HeadlessWorld.Advance(.4f); HeadlessWorld.Invoke(bag, "Update");
        Check.True(!bag.toast.activeSelf, "The word the party already stood under brings no toast of its own");
        f.Game.notice = standing + " 风向变了。"; HeadlessWorld.Invoke(bag, "Update");
        Check.True(bag.toast.activeSelf && bag.toastText.text == f.Game.notice, "A new word from the authority stands before the body");
        f.Game.notice = standing; HeadlessWorld.Invoke(bag, "Update");
        Check.True(bag.toastText.text == standing, "And the next one takes its place");
        f.Owner.inVR = false;
        // In VR nothing runs the eye over the board: what the pointer rested on before the board was closed would
        // still be explained when it opened again, unless the board forgot it as it closed.
        f.Owner.inVR = true;
        bag.Hover(2); bag.Select(0, SLHBackpack.Close);
        bag.Open(true); HeadlessWorld.Advance(.4f); HeadlessWorld.Invoke(bag, "Update");
        Check.True(bag.info.text == f.Game.HintPage(1, 1, 0), "The board opens again on the page's own words, not on what was rested on before");
        bag.Open(false); f.Owner.inVR = false;
    }

    [Scenario("Feedback: swings, hits, guards, wounds, loot and buttons reach the player's own ears and hands")]
    private static void Feedback()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        // A teammate keeps the party going when the owner goes down, so that the fall can be heard at all.
        f.AddActor(2);
        SLHPlayer me = f.Clients[1];
        UnityEngine.AudioSource audio = Feedback(me);
        Check.Equal("5|", me.DefaultRecord().Substring(0, 2), "A fresh record is version 5");
        Check.Equal(31, me.DefaultRecord().Split('|').Length, "A fresh record has 31 fields");
        // The shield, a pickup of its own now: worn the moment its owner is in the party, it ticks the left hand itself.
        var shieldObject = new GameObject("Shield and its pickup");
        shieldObject.AddComponent<VRC.SDK3.Components.VRCPickup>(); shieldObject.AddComponent<UnityEngine.Collider>();
        SLHShield shield = shieldObject.AddComponent<SLHShield>();
        shield.game = f.Game; shield.player = me; me.shield = shield;
        HeadlessWorld.Invoke(shield, "Tick");
        // Joining ticked the hand that took up the shield. Calling the weapon ticks the other.
        int right = Felt(1, VRC_Pickup.PickupHand.Right), left = Felt(1, VRC_Pickup.PickupHand.Left);
        Check.True(right == 0 && left == 1, "Joining ticks the shield hand once, and no weapon hand: nothing is summoned yet");
        f.Summon(f.Owner, 0); f.Step(0.3);
        right = Felt(1, VRC_Pickup.PickupHand.Right);
        Check.Equal(1, right, "Calling the weapon to hand ticks the weapon hand once");

        // In camp a practice swing is heard and felt in the weapon hand, as the weapon answering: it lands on nothing.
        // Without a summoned weapon a swing is only answered by a word.
        f.Action(f.Owner, 30); f.Step(0.3); f.Action(f.Owner, 11); f.Step(0.1);
        Check.Equal(0, Heard(audio, "Swing"), "Nothing swings while no weapon is summoned");
        Check.Equal("还没有召唤武器：按 F，或按 1 2 3 召唤快捷位。", (string)typeof(SLHPlayer).GetField("localMessage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(me), "A swing without a weapon says how to call one");
        f.Summon(f.Owner, 0); f.Step(0.3);
        right = Felt(1, VRC_Pickup.PickupHand.Right);
        f.Action(f.Owner, 11); f.Step(0.1);
        Check.Equal(1, Heard(audio, "Swing"), "In camp the practice swing sounds like air");
        Check.Equal(right + left + 1, HeadlessWorld.Pulses.Count, "In camp the practice swing shakes the weapon hand once");
        Check.Equal(0, Heard(audio, "Hit"), "In camp nothing is hit");
        right++;

        // A skill held in camp, with no enemy before the striker, is refused in a word to the one who held it. The
        // authority would have refused it without a word, after the sound and the light of a cast had said otherwise.
        f.Step(0.4); f.Action(f.Owner, 12); f.Step(0.4);
        Check.Equal("技能要对着附近的敌人放。", (string)typeof(SLHPlayer).GetField("localMessage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(me), "A skill with nothing before it says what it needs");
        Check.Equal(0, Heard(audio, "Skill"), "And is not heard as a cast");
        Check.Equal(right, Felt(1, VRC_Pickup.PickupHand.Right), "Nor felt as one");

        // In a chapter a swing sounds at once, and a swing that finds an enemy adds the hit.
        f.Action(f.Owner, 2, 1);
        int target = FaceRouteEnemy(f);
        f.Step(0.2);
        f.Use(f.Owner); me.Attack(false);
        Check.Equal(2, Heard(audio, "Swing"), "A swing sounds in the player's own ears");
        Check.Equal(1, Heard(audio, "Hit"), "A swing that finds an enemy sounds the hit at once");
        Check.Equal(right + 2, Felt(1, VRC_Pickup.PickupHand.Right), "The weapon hand ticks twice for a swing that lands: softly, then hard");
        Check.Equal(left, Felt(1, VRC_Pickup.PickupHand.Left), "The other hand is left alone by a swing");
        right += 2;
        f.Step(0.4);
        me.Attack(true);
        Check.Equal(1, Heard(audio, "Skill"), "The skill has its own sound");
        Check.Equal(2, Heard(audio, "Swing"), "A cast is not also a swing");
        right++;

        // A wound sounds in both hands; loot rings in the weapon hand. The owner steps back first, so that the
        // route's own enemies add no wounds of their own.
        f.RetreatAndStep(3.6);
        f.Game.invulnerableUntil[0] = 0;
        f.Use(f.Owner); f.Game.Hurt(0, 20, f.Owner.Position + new Vector3(0, 0, -4), -1);
        f.Step(0.1);
        Check.Equal(1, Heard(audio, "Hurt"), "A wound sounds");
        Check.Equal(left + 1, Felt(1, VRC_Pickup.PickupHand.Left), "A wound shakes both hands, left");
        Check.Equal(right + 1, Felt(1, VRC_Pickup.PickupHand.Right), "A wound shakes both hands, right");
        left++; right++;
        f.Game.materials[0] += 5; f.Step(0.1);
        Check.Equal(1, Heard(audio, "Collect"), "New material rings");
        Check.Equal(right + 1, Felt(1, VRC_Pickup.PickupHand.Right), "Loot ticks the weapon hand");
        right++;

        // Raising the guard and having it stop a blow each sound once, each in the shield hand.
        f.Use(f.Owner); me.HoldBlock(true, false);
        Check.Equal(1, Heard(audio, "Block"), "The guard comes up with a sound");
        Check.Equal(left + 1, Felt(1, VRC_Pickup.PickupHand.Left), "Raising the shield ticks the hand that holds it");
        left++;
        f.Step(0.4);
        f.Owner.Rotation = Quaternion.identity;
        f.Use(f.Owner); f.Game.Hurt(0, 20, f.Owner.Position + new Vector3(0, 0, 3), -1);
        f.Step(0.1);
        Check.Equal(2, Heard(audio, "Block"), "A blow the guard stops sounds again");
        Check.Equal(1, f.Game.guardStops[0], "The guard is counted once per stopped blow");
        Check.Equal(left + 1, Felt(1, VRC_Pickup.PickupHand.Left), "The stopped blow pulses in the hand that holds the shield");
        Check.Equal(right, Felt(1, VRC_Pickup.PickupHand.Right), "The stopped blow leaves the weapon hand alone");
        f.Rpc(f.Owner, "RequestBlock", false);

        // A world button answers with a click and is remembered, so the same click is not also a swing.
        SLHInteraction button = new GameObject("JoinParty").AddComponent<SLHInteraction>();
        button.game = f.Game; button.player = me; button.action = 11; button.transform.position = f.Owner.Position;
        f.Use(f.Owner); button.Interact();
        Check.Equal(1, Heard(audio, "Click"), "A world button clicks");
        Check.Near(UnityEngine.Time.time, me.lastInteract, "The press is remembered for the click that made it");

        // Falling rings out longer than a wound, and the lamp that closes a chapter rings in both hands.
        f.Step(1.2);
        f.Game.invulnerableUntil[0] = 0;
        left = Felt(1, VRC_Pickup.PickupHand.Left); right = Felt(1, VRC_Pickup.PickupHand.Right);
        f.Use(f.Owner); f.Game.Hurt(0, 500, f.Owner.Position + new Vector3(0, 0, 3), -1);
        f.Step(0.1);
        Check.Equal(1, Heard(audio, "Down"), "Going down has its own sound");
        Check.Equal(left + 1, Felt(1, VRC_Pickup.PickupHand.Left), "Going down shakes the left hand");
        Check.Equal(right + 1, Felt(1, VRC_Pickup.PickupHand.Right), "Going down shakes the right hand");
        f.Game.health[0] = f.Game.MaxHealth(0); f.Game.chapter = 1; f.Game.lampLit = true; f.Step(0.1);
        Check.Equal(1, Heard(audio, "Lamp"), "A lamp relit rings");
    }

    [Scenario("Desktop: the left button presses what it points at, swings on anything else, and casts when it is held")]
    private static void DesktopClick()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Owner.inVR = false;
        SLHPlayer me = f.Clients[1];
        UnityEngine.AudioSource audio = Feedback(me);
        // The weapon has to be called for before there is anything to swing.
        f.Summon(f.Owner, 0); f.Step(0.3);

        // Something under the eye that is not a button is nothing to press: the click swings, in camp too, where the
        // swing lands on nothing. It is the weapon answering the hand.
        var ground = new GameObject("Open ground under the eye");
        UnityEngine.Collider groundCollider = ground.AddComponent<UnityEngine.Collider>();
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = groundCollider };
        int swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(swings + 1, Heard(audio, "Swing"), "A click on open ground swings, in camp as well");
        Check.Near(0, f.Game.lastAttack[0], "Nothing comes of a swing in camp");

        // Pointing at one of the world's buttons, the same click presses the button and is not also a swing.
        var aimed = new GameObject("Aimed button");
        UnityEngine.Collider aimedCollider = aimed.AddComponent<UnityEngine.Collider>();
        SLHInteraction button = aimed.AddComponent<SLHInteraction>();
        button.game = f.Game; button.player = me; button.action = 13; button.argument = 1; button.interactionRadius = 3f;
        aimed.transform.position = f.Owner.Position;
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = aimedCollider };
        f.Step(0.3);
        Check.Equal(0, f.Game.selectedSlots[0], "The first slot is selected to begin with");
        int clicks = Heard(audio, "Click");
        swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(1, f.Game.selectedSlots[0], "A click that points at a button presses it");
        Check.Equal(clicks + 1, Heard(audio, "Click"), "The pressed button answers with its click");
        Check.Equal(swings, Heard(audio, "Swing"), "The click that pressed a button does not swing the weapon");
        UnityEngine.Physics.RaycastResult = null;

        // A hit can name a collider that is already gone. Read as it was, it is a null reference, and in the client
        // VRChat answered that by halting the player's behaviour for the rest of the visit (output log of 2026-12-20
        // 21:26:01). Such a hit is passed over: the click still swings, and a button among the other hits is found.
        UnityEngine.Physics.RaycastAllResult = (origin, direction, reach) => new[] { new UnityEngine.RaycastHit { collider = null, distance = .5f } };
        f.Step(0.3); swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(swings + 1, Heard(audio, "Swing"), "A click whose only hit is a collider that is gone still swings");
        UnityEngine.Physics.RaycastAllResult = (origin, direction, reach) => new[]
        {
            new UnityEngine.RaycastHit { collider = null, distance = .5f }, new UnityEngine.RaycastHit { collider = aimedCollider, distance = 2f },
        };
        f.Step(0.3); clicks = Heard(audio, "Click"); swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(clicks + 1, Heard(audio, "Click"), "The button behind a hit whose collider is gone is still pressed");
        Check.Equal(swings, Heard(audio, "Swing"), "And that click does not also swing");
        UnityEngine.Physics.RaycastAllResult = null;

        // A click zone, the invisible trigger that stands for a whole chapter gate, is pressed like a button.
        var gate = new GameObject("Gate");
        UnityEngine.Collider gateCollider = gate.AddComponent<UnityEngine.Collider>();
        gateCollider.isTrigger = true;
        SLHInteraction zone = gate.AddComponent<SLHInteraction>();
        zone.game = f.Game; zone.player = me; zone.action = 13; zone.argument = 2; zone.clickZone = true; zone.interactionRadius = 4.5f;
        gate.transform.position = f.Owner.Position;
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = gateCollider };
        f.Step(0.3);
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(2, f.Game.selectedSlots[0], "A click that points at a click zone presses it");

        // The left button read directly from the mouse presses like its event does, and one press that both report
        // counts once.
        zone.argument = 1;
        f.Step(0.3);
        int presses = Heard(audio, "Click");
        UnityEngine.Input.MouseDownQueued = true;
        f.Step(0.05);
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        UnityEngine.Input.MouseUpQueued = true;
        f.Step(0.05);
        Check.Equal(1, f.Game.selectedSlots[0], "The left button, read directly from the mouse, presses what it points at");
        Check.Equal(presses + 1, Heard(audio, "Click"), "The event reporting the same press does not press twice");
        zone.argument = 2;

        // Keeping the button down on a button is still only a press: it never grows into a cast.
        f.Step(0.3);
        UnityEngine.Input.MouseDownQueued = true;
        f.Step(0.05);
        for (int i = 0; i < 9; i++) f.Step(0.1);
        UnityEngine.Input.MouseUpQueued = true;
        f.Step(0.05);
        Check.Equal(0, Heard(audio, "Skill"), "A press on a button that is held casts nothing");

        // Any other trigger volume is an entrance: a click that points at it presses nothing and swings instead.
        var entrance = new GameObject("Entrance trigger");
        UnityEngine.Collider entranceCollider = entrance.AddComponent<UnityEngine.Collider>();
        entranceCollider.isTrigger = true;
        SLHInteraction trip = entrance.AddComponent<SLHInteraction>();
        trip.game = f.Game; trip.player = me; trip.action = 13; trip.argument = 0; trip.triggerOnEnter = true;
        entrance.transform.position = f.Owner.Position;
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = entranceCollider };
        f.Step(0.3);
        int trips = Heard(audio, "Click");
        swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(2, f.Game.selectedSlots[0], "A click that points at an ordinary trigger volume does not press it");
        Check.Equal(trips, Heard(audio, "Click"), "The entrance trigger answers nothing");
        Check.Equal(swings + 1, Heard(audio, "Swing"), "That click swings instead");
        UnityEngine.Physics.RaycastResult = null;
        f.Step(0.3);
        swings = Heard(audio, "Swing");

        f.Action(f.Owner, 2, 1);
        FaceRouteEnemy(f);
        f.Step(0.2);
        int delivered = HeadlessWorld.DeliveredCalls;
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(swings + 1, Heard(audio, "Swing"), "A click swings");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        f.Step(0.8);
        Check.Equal(0, Heard(audio, "Skill"), "A click released at once does not cast");
        f.Step(1.2);
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        f.Step(0.8);
        Check.Equal(1, Heard(audio, "Skill"), "Keeping the button down casts once the hold is long enough");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(delivered + 3, HeadlessWorld.DeliveredCalls, "Click, and click-plus-hold: three attacks were sent");

        // In a chapter too, a wall under the eye is nothing to press: the click swings.
        f.Step(1.2);
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = groundCollider };
        swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        UnityEngine.Physics.RaycastResult = null;
        Check.Equal(swings + 1, Heard(audio, "Swing"), "A click on something that is no button swings, in a chapter as well");

        // A click that just used a world button is not also a swing.
        f.Step(1.2);
        me.lastInteract = UnityEngine.Time.time;
        swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(swings, Heard(audio, "Swing"), "The click that pressed a button does not swing the weapon");

        // The bow's skill waits longer than its swing: the authority lets it follow a swing only after 1.1 s (0.75 s
        // with its second trait), and the caster's own clock must say the same. It said 0.85 s, the bow's cooldown as a
        // weapon, so the skill left once, was refused in silence, and no hold ever cast it. Found in ClientSim.
        f.Step(1.2); FaceRouteEnemy(f); f.Step(0.2);
        int drawn = f.Game.selectedSlots[0]; f.Game.weaponSlots[drawn] = 5; f.Step(0.3);
        double swingAt = f.Game.lastAttack[0], skillAt = f.Game.lastSkill[0];
        int skillsBefore = Heard(audio, "Skill");
        Check.Equal(5, f.Game.WeaponInHand(0), "The bow is in hand");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        f.Step(0.9);
        Check.True(f.Game.lastAttack[0] > swingAt, "The press swings");
        Check.True(!me.SkillReady(), "0.9 s after its swing the bow is not ready for its skill: that waits 1.1 s");
        Check.Equal(skillsBefore, Heard(audio, "Skill"), "So nothing is cast that the authority would refuse");
        f.Step(0.35);
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(skillsBefore + 1, Heard(audio, "Skill"), "Once the wait is over, while the button is still down, the hold casts it");
        Check.True(f.Game.lastSkill[0] > skillAt && f.Game.castWeapon[0] == 5, "The authority takes the cast: it is the bow's own skill, on the record");
        f.Game.unlockMasks[0] |= 1 << 4; f.Game.refineMasks[0] |= 1 << 4; f.Game.traitMasks[0] |= 1 << 4; f.Step(0.3);
        Check.Near(.75f, f.Game.combat.SkillCooldown(0, 5), "With the bow's second trait the wait is three quarters of a second", .0001f);

        // The words in the air over the route are pressed the same way. Under them lies a trigger volume that is a
        // click zone and carries the words as its caption; the eye that points at it presses what they say. Pointing
        // at the departure's words starts the route, and that click is not also a swing.
        var route = new RuntimeFixture(); route.StartSolo(); route.Owner.inVR = false;
        SLHPlayer traveller = route.Clients[1];
        UnityEngine.AudioSource ear = Feedback(traveller);
        route.Summon(route.Owner, 0); route.Step(0.3);
        route.Action(route.Owner, 2, 1);
        Check.Equal(1, route.Game.stage, "The chapter begins at its entrance, where the departure's words hang");
        var departure = new GameObject("StartEncounter");
        UnityEngine.Collider departureCollider = departure.AddComponent<UnityEngine.Collider>();
        departureCollider.isTrigger = true;
        SLHInteraction words = departure.AddComponent<SLHInteraction>();
        words.game = route.Game; words.player = traveller; words.action = 3; words.argument = 0; words.chapter = 1;
        words.clickZone = true; words.interactionRadius = 9f; words.caption = HudLine(); words.caption.text = "» 出发";
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = departureCollider };
        route.Step(0.3);
        // Words out of reach take no press: the press is measured from where the traveller stands, as every press is.
        departure.transform.position = route.Owner.Position + Vector3.forward * 30f;
        int routeSwings = Heard(ear, "Swing"), routeClicks = Heard(ear, "Click");
        traveller.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        traveller.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(1, route.Game.stage, "Words thirty metres off take no press");
        Check.Equal(routeClicks, Heard(ear, "Click"), "And answer nothing");
        // Where they hang, four steps from where the party arrived, they do.
        departure.transform.position = route.Owner.Position + Vector3.forward * 4f;
        route.Step(0.3);
        traveller.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        traveller.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(2, route.Game.stage, "A click that points at the departure's words starts the route");
        Check.Equal(routeClicks + 1, Heard(ear, "Click"), "The words answer with their click");
        Check.Equal(routeSwings, Heard(ear, "Swing"), "And that click does not swing the weapon");
        UnityEngine.Physics.RaycastResult = null;

        // In a fight an enemy under the eye is struck, whatever there is to press before it: the volumes of the route
        // are invisible, and one before an enemy would swallow every blow aimed at it. The guardian of the first
        // chapter comes to rest on the root it was lured into, and the root's volume took the blow meant for its core.
        var fight = new RuntimeFixture(); fight.StartSolo(); fight.Owner.inVR = false;
        SLHPlayer fighter = fight.Clients[1];
        UnityEngine.AudioSource fightEar = Feedback(fighter);
        fight.Summon(fight.Owner, 0); fight.Step(0.3);
        fight.Game.enemyActive[0] = true; fight.Game.enemyPositions[0] = fight.Owner.Position + Vector3.forward * 2f;
        var volume = new GameObject("A volume before an enemy");
        UnityEngine.Collider volumeCollider = volume.AddComponent<UnityEngine.Collider>();
        volumeCollider.isTrigger = true;
        SLHInteraction press = volume.AddComponent<SLHInteraction>();
        press.game = fight.Game; press.player = fighter; press.action = 13; press.argument = 1; press.clickZone = true; press.interactionRadius = 9f;
        volume.transform.position = fight.Owner.Position + Vector3.forward * 1.5f;
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = volumeCollider };
        fight.Step(0.3);
        int slotBefore = fight.Game.selectedSlots[0], swingCount = Heard(fightEar, "Swing"), clickCount = Heard(fightEar, "Click");
        fighter.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        fighter.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(slotBefore, fight.Game.selectedSlots[0], "A click that meets a volume to press with an enemy under the eye presses nothing");
        Check.Equal(swingCount + 1, Heard(fightEar, "Swing"), "And swings at the enemy instead");
        Check.Equal(clickCount, Heard(fightEar, "Click"), "No click of a button answers it");

        // The enemy aside, the same volume is pressed as any button is.
        fight.Game.enemyPositions[0] += Vector3.right * 3f;
        fight.Step(0.3);
        fighter.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        fighter.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(slotBefore + 1, fight.Game.selectedSlots[0], "With the enemy no longer under the eye, the volume is pressed");

        // An enemy above the reach of the press is not under the eye for it.
        fight.Game.selectedSlots[0] = 0; press.argument = 2;
        fight.Game.enemyPositions[0] = fight.Owner.Position + Vector3.forward * 8f;
        fight.Step(0.3);
        fighter.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        fighter.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(2, fight.Game.selectedSlots[0], "An enemy beyond the reach of a press does not keep the volume from being pressed");

        // A card of the pack is not passed over: the pack is read with the eye, and no swing may come of a click
        // that meets a card.
        press.action = 29; press.argument = 105;
        fight.Game.enemyPositions[0] = fight.Owner.Position + Vector3.forward * 2f;
        fight.Step(0.3);
        swingCount = Heard(fightEar, "Swing"); clickCount = Heard(fightEar, "Click");
        fighter.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        fighter.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(clickCount + 1, Heard(fightEar, "Click"), "A card of the pack is pressed with an enemy under the eye");
        Check.Equal(swingCount, Heard(fightEar, "Swing"), "And that click swings nothing");
        UnityEngine.Physics.RaycastResult = null;
    }

    [Scenario("Refined hammer: its second trait makes the heavy blow cost 30 focus instead of 40")]
    private static void HammerTrait()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        f.Game.unlockMasks[0] |= 1 << 3; f.Game.refineMasks[0] |= 1 << 3;
        f.Game.weaponSlots[0] = 4; f.Game.selectedSlots[0] = 0;
        int target = Array.FindIndex(f.Game.enemyActive, active => active);
        Check.True(target >= 0, "Route enemies are active");
        f.Game.enemyHealth[target] = 5000f; f.Game.focus[0] = 100f;
        f.Attack(f.Owner, target, true); f.Step(0.1);
        Check.Near(60, f.Game.focus[0], "A refined hammer without its second trait still pays 40 focus");
        f.Step(1.5);
        if (!f.Game.enemyActive[target]) target = Array.FindIndex(f.Game.enemyActive, active => active);
        Check.True(target >= 0, "An enemy is still standing for the second blow");
        f.Game.enemyHealth[target] = 5000f; f.Game.focus[0] = 100f; f.Game.traitMasks[0] |= 1 << 3;
        f.Attack(f.Owner, target, true); f.Step(0.1);
        Check.Near(70, f.Game.focus[0], "With the second trait the heavy blow pays 30 focus");
    }

    // A private integer field of a runtime behaviour, read without adding test hooks to the runtime.
    private static int PrivateInt(object target, string field)
    {
        object value = target.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(target);
        return value is int ? (int)value : -1;
    }

    // Runs the physics step a few times, as the engine would between two frames.
    private static void Physics(SLHPlayer client, int steps)
    {
        for (int i = 0; i < steps; i++) { HeadlessWorld.Advance(.02); HeadlessWorld.Invoke(client, "FixedUpdate"); }
    }

    [Scenario("Dash and pace: the party's walk and run, and a dodge along the movement")]
    private static void DashAndPace()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        // VRChat's own defaults are a walk of 2, a strafe of 2 and a run of 4; the party raises each where it was lower.
        Check.Near(SLHPlayer.WalkPace, f.Owner.WalkSpeed, "Joining raises the walk to the party's pace");
        Check.Near(SLHPlayer.WalkPace, f.Owner.StrafeSpeed, "Strafing keeps up with the walk");
        Check.Near(SLHPlayer.RunPace, f.Owner.RunSpeed, "Running is raised for the party");

        me.feedbackAudio = new GameObject("Feedback").AddComponent<AudioSource>();
        me.soundDash = new AudioClip("Dash");
        me.dashFill = new GameObject("HUD dash bar").AddComponent<UnityEngine.UI.Image>();
        me.partyText = HudLine();
        f.Step(.3);
        Check.Near(1, me.dashFill.fillAmount, "The dash bar is full while no dash is spent");
        Check.True(me.partyText.text.Contains("空格 闪避"), "On desktop the HUD names the dash key");
        f.Owner.inVR = true; f.Step(.3);
        Check.True(me.partyText.text.Contains("跳跃键 闪避"), "In VR the HUD names the jump binding as the dash");
        f.Owner.inVR = false; f.Step(.3);

        f.Owner.Position = new Vector3(0, 0, 10f); f.Owner.Rotation = Quaternion.identity;
        f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.Head);
        // Space, read directly on desktop. With no stick pushed the dodge is a step back from where the eye looks,
        // carried for one physics step at a time until its fifth of a second is over.
        float reach = SLHPlayer.DashSpeed * .02f * 9;
        int pulses = HeadlessWorld.Pulses.Count;
        UnityEngine.Input.KeysDown.Add(KeyCode.Space); f.Step(.01);
        Check.Near(0, me.DashReady(), "The dash is spent the moment it starts");
        Physics(me, 12);
        Check.Position(new Vector3(0, 0, 10f - reach), f.Owner.Position, "A dash back covers nine physics steps");
        Check.True(me.feedbackAudio.Played.Contains("Dash@0.90"), "The dash is heard");
        Check.Equal(pulses + 2, HeadlessWorld.Pulses.Count, "The dash is felt in both hands");
        Check.True(me.DashReady() > .1f && me.DashReady() < .2f, "The dash recovers along its pause");
        // The same press reported again by the jump event is the same dash, not another.
        int spent = f.Owner.VelocitySets; Vector3 rested = f.Owner.Position;
        me.InputJump(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT)); Physics(me, 12);
        Check.Equal(spent, f.Owner.VelocitySets, "A second report of the press adds nothing");
        Check.Position(rested, f.Owner.Position, "The player stays where the dash left them");
        // Still inside the pause, a new press does nothing.
        UnityEngine.Input.KeysDown.Add(KeyCode.Space); f.Step(.01); Physics(me, 12);
        Check.Equal(spent, f.Owner.VelocitySets, "The dash does not answer again before its pause is over");
        Check.Position(rested, f.Owner.Position, "A press inside the pause moves nobody");
        Check.True(me.DashReady() < .5f, "Less than half the pause has run");
        f.Step(1.2);
        Check.Near(1, me.DashReady(), "The dash is ready again after a second and a half");
        // Looking along +X with the stick forward: the dash runs forward.
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, f.Owner.Position + Vector3.up * 1.6f, Quaternion.Euler(0, 90, 0));
        me.InputMoveVertical(1f, new VRC.Udon.Common.UdonInputEventArgs(1f, VRC.Udon.Common.HandType.LEFT));
        Vector3 before = f.Owner.Position;
        me.InputJump(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT)); Physics(me, 12);
        Check.Position(before + new Vector3(reach, 0, 0), f.Owner.Position, "With the stick forward the dash runs where the eye looks");
        // Pushed to the right, it dodges to the eye's right.
        f.Step(1.6);
        me.InputMoveVertical(0f, new VRC.Udon.Common.UdonInputEventArgs(0f, VRC.Udon.Common.HandType.LEFT));
        me.InputMoveHorizontal(1f, new VRC.Udon.Common.UdonInputEventArgs(1f, VRC.Udon.Common.HandType.LEFT));
        before = f.Owner.Position;
        me.InputJump(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT)); Physics(me, 12);
        Check.Position(before + new Vector3(0, 0, -reach), f.Owner.Position, "With the stick to the right the dash goes to the right");
        me.InputMoveHorizontal(0f, new VRC.Udon.Common.UdonInputEventArgs(0f, VRC.Udon.Common.HandType.LEFT));
        // Downed, there is no dodge to make.
        f.Step(1.6); f.Game.health[0] = 0f; spent = f.Owner.VelocitySets;
        me.Dash(); Physics(me, 12);
        Check.Equal(spent, f.Owner.VelocitySets, "A downed traveller cannot dash");
        f.Game.health[0] = 100f;
        // In VR the jump binding alone is the dash; the desktop key is not read there.
        f.Step(.3); f.Owner.inVR = true;
        UnityEngine.Input.KeysDown.Add(KeyCode.Space); f.Step(.01); Physics(me, 12);
        Check.Equal(spent, f.Owner.VelocitySets, "Space is not read in VR");
        UnityEngine.Input.KeysDown.Clear();
        before = f.Owner.Position;
        me.InputJump(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT)); Physics(me, 12);
        Check.Equal(spent + 9, f.Owner.VelocitySets, "The jump binding dashes in VR");
        // The eye still looks along +X from the step before: with the stick at rest the dodge is back along it.
        Check.Position(before + new Vector3(-reach, 0, 0), f.Owner.Position, "With the stick at rest it is a step back from where the eye looks");
        f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.Head);
        f.Owner.inVR = false; f.Step(1.6);

        // A dash reports itself to the authority, which lets no blow land while it lasts and counts the dodge.
        Check.Near(1, me.DashReady(), "The dash is ready again");
        int dodges = f.Game.dodgeStops[0];
        me.Dash();
        f.Game.Hurt(0, 30f, f.Owner.Position + Vector3.forward, -1);
        Check.Near(100, f.Game.health[0], "No blow lands while the dodge lasts");
        Check.Equal(dodges + 1, f.Game.dodgeStops[0], "The authority counts the blow the dodge carried the traveller past");
        f.Step(.1);
        Check.True(me.feedbackAudio.Played.Contains("Dash@0.50"), "The dodge is heard as a blow going past");
        // Inside the authority's own pause a second report buys nothing: the window is not moved.
        double until = f.Game.dodgeUntil[0];
        f.Rpc(f.Owner, "RequestDodge");
        Check.Near(until, f.Game.dodgeUntil[0], "A report inside the pause does not extend the window");
        // Once the window is over, blows land again.
        f.Step(.4);
        f.Game.Hurt(0, 30f, f.Owner.Position + Vector3.forward, -1);
        Check.Near(70, f.Game.health[0], "After the window a blow lands again");
        // A downed traveller's report is not taken.
        f.Game.health[0] = 0f; until = f.Game.dodgeUntil[0];
        f.Rpc(f.Owner, "RequestDodge");
        Check.Near(until, f.Game.dodgeUntil[0], "A downed traveller cannot buy a dodge");
        f.Game.health[0] = 100f;

        // Leaving the party puts the traveller's own pace back.
        f.Action(f.Owner, 1); f.Step(.4);
        Check.True(!me.accepted, "The traveller has left the party");
        Check.Near(2, f.Owner.WalkSpeed, "Their own walk returns when they leave");
        Check.Near(4, f.Owner.RunSpeed, "So does their own run");
        Check.Near(2, f.Owner.StrafeSpeed, "And their own strafe");
        Check.Near(0, f.Game.dodgeUntil[0], "Their dodge is forgotten with the rest of their combat state");

        // A traveller who chose more than the party's pace keeps what they chose. A second world, since the first is
        // the one the checks above have been reading.
        var quick = new RuntimeFixture();
        quick.Owner.WalkSpeed = 3.2f; quick.Owner.RunSpeed = 6.5f; quick.Owner.StrafeSpeed = 3.4f; quick.StartSolo();
        Check.Near(3.2f, quick.Owner.WalkSpeed, "A faster walk is the traveller's own and stays");
        Check.Near(6.5f, quick.Owner.RunSpeed, "A faster run stays too");
        Check.Near(3.4f, quick.Owner.StrafeSpeed, "So does a faster strafe");
    }

    // A view with a plate built as the generator builds one, out of plain test objects.
    private static SLHEnemyView PlateView(RuntimeFixture f, int e)
    {
        var view = new GameObject("Enemy view " + e).AddComponent<SLHEnemyView>();
        view.game = f.Game; view.enemyIndex = e;
        for (int m = 0; m < view.chapterModels.Length; m++) view.chapterModels[m] = new GameObject("Model " + m);
        view.plate = new GameObject("EnemyPlate").transform; view.plate.gameObject.SetActive(false);
        view.label = HudLine(); view.healthText = HudLine(); view.postureText = HudLine(); view.tellTime = HudLine();
        view.healthFill = new GameObject("HealthFill").AddComponent<UnityEngine.UI.Image>();
        view.postureFill = new GameObject("PostureFill").AddComponent<UnityEngine.UI.Image>();
        view.castFill = new GameObject("CastFill").AddComponent<UnityEngine.UI.Image>();
        view.spine = new GameObject("Spine").AddComponent<UnityEngine.UI.Image>();
        view.healthRow = new GameObject("HealthRow"); view.postureRow = new GameObject("PostureRow");
        view.statusRow = new GameObject("Status"); view.statusRow.SetActive(false);
        for (int i = 0; i < view.castIcons.Length; i++) { view.castIcons[i] = new GameObject("Mark " + i); view.castIcons[i].SetActive(false); }
        // Every drawing of the plate, and the material that ignores depth, as the generator wires them.
        view.plateGraphics = new UnityEngine.UI.Graphic[] { view.label, view.healthText, view.healthFill, view.spine };
        view.overMaterial = new UnityEngine.Material();
        return view;
    }

    private static bool SameColour(UnityEngine.Color a, UnityEngine.Color b) { return Math.Abs(a.r - b.r) < .001 && Math.Abs(a.g - b.g) < .001 && Math.Abs(a.b - b.b) < .001; }
    private static UnityEngine.Color Gold = new UnityEngine.Color(.96f, .79f, .36f), Ember = new UnityEngine.Color(1f, .62f, .32f);
    private static int MarksShowing(SLHEnemyView view)
    {
        int shown = -1, count = 0;
        for (int i = 0; i < view.castIcons.Length; i++)
            if (view.castIcons[i].activeSelf) { shown = i; count++; }
        return count == 1 ? shown : -count;
    }

    [Scenario("Enemy plate: one row with the bars, the marks and the running ring follows what the authority holds, and is drawn over the world near the reader")]
    private static void EnemyPlate()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(.2);
        int e = Array.FindIndex(f.Game.enemyActive, active => active);
        Check.True(e >= 0, "Route enemies are active");
        SLHEnemyView view = PlateView(f, e);
        HeadlessWorld.Invoke(view, "Update");
        Check.True(view.plate.gameObject.activeSelf, "An active enemy shows its plate");
        Check.Near(1, view.healthFill.fillAmount, "The life bar starts full");
        Check.Equal(Mathf.CeilToInt(f.Game.enemyHealth[e]) + "/" + Mathf.CeilToInt(f.Game.enemyMaxHealth[e]), view.healthText.text, "The numbers at the end of the bar are the enemy's own");
        Check.Equal("0/55", view.postureText.text, "A regular guard's posture starts empty out of fifty-five");
        Check.Near(0, view.postureFill.fillAmount, "The posture bar starts empty");
        Check.True(view.healthRow.activeSelf && view.postureRow.activeSelf, "A real enemy shows both bars");
        Check.True(!view.statusRow.activeSelf && view.postureText.gameObject.activeSelf, "While the enemy stands idle the cast's place is hidden, and the posture's numbers shown");
        Check.True(view.label.text.StartsWith(view.SpeciesNames[f.Combat.SpeciesOf(e)]), "The name is the enemy's own, by its species: " + view.label.text);
        // The plate is its built size whatever the distance, and keeps its upright whatever the height of the eye.
        view.plate.position = new Vector3(0, 2.9f, 0);
        f.Owner.Position = new Vector3(0, 0, -3f); HeadlessWorld.Invoke(view, "Update");
        Check.Position(Vector3.one, view.plate.localScale, "Close to the reader the plate keeps its built size");
        f.Owner.Position = new Vector3(0, 0, -30f); HeadlessWorld.Invoke(view, "Update");
        Check.Position(Vector3.one, view.plate.localScale, "Far off it is no larger: it is part of the world, not a sign held to the eye");
        Vector3 facing = view.plate.rotation * Vector3.forward;
        Check.True(Vector3.Dot(new Vector3(facing.x, 0f, facing.z).normalized, Vector3.forward) > .999f, "The plate turns to the reader");
        Check.Near(1, Vector3.Dot(view.plate.up, Vector3.up), "About its upright only: the eye stands below it, and it does not tip", .001f);
        // Near the reader it is drawn over trees and walls; far off it is tested against the world as it was built.
        f.Owner.Position = new Vector3(0, 0, -3f); HeadlessWorld.Invoke(view, "Update");
        Check.True(view.label.material == view.overMaterial && view.healthFill.material == view.overMaterial, "Within fifteen metres every drawing of the plate ignores depth");
        f.Owner.Position = new Vector3(0, 0, -14.5f); HeadlessWorld.Invoke(view, "Update");
        Check.True(view.label.material == view.overMaterial, "Almost fifteen metres off, still over the world");
        f.Owner.Position = new Vector3(0, 0, -15.5f); HeadlessWorld.Invoke(view, "Update");
        Check.True(view.label.material == null && view.healthFill.material == null, "Beyond fifteen metres it is tested against the world again");
        f.Owner.Position = new Vector3(0, 0, -3f); HeadlessWorld.Invoke(view, "Update");

        // A wound and a stance nearly spent.
        f.Game.enemyHealth[e] = f.Game.enemyMaxHealth[e] * .5f; f.Game.enemyPosture[e] = 45f;
        HeadlessWorld.Invoke(view, "Update");
        Check.Near(.5, view.healthFill.fillAmount, "The life bar follows the wound");
        Check.Equal(Mathf.CeilToInt(f.Game.enemyMaxHealth[e] * .5f) + "/" + Mathf.CeilToInt(f.Game.enemyMaxHealth[e]), view.healthText.text, "So do the numbers");
        Check.Near(45f / 55f, view.postureFill.fillAmount, "The posture bar fills with the stance");
        Check.True(SameColour(Gold, view.postureFill.color), "A posture about to give way turns gold");

        // A cast: the posture's numbers give way to the ring and the mark, and the name to the move.
        double now = f.Game.Now();
        string name = view.label.text;
        f.Game.enemyShapes[e] = 1; f.Game.enemyCastEnds[e] = now + 1.3;
        HeadlessWorld.Invoke(view, "Update");
        Check.True(view.statusRow.activeSelf && !view.postureText.gameObject.activeSelf, "The cast's place shows while the enemy casts, over the posture's numbers");
        Check.Equal(1, MarksShowing(view), "The mark of a straight drive is the line");
        Check.True(view.label.text.EndsWith("长驱 ――</color>"), "Riddle wording names the move, where the name was: " + view.label.text);
        Check.Equal("2", view.tellTime.text, "The seconds left round up");
        Check.Near(1, view.castFill.fillAmount, "The ring is whole when the cast begins");
        Check.True(SameColour(Ember, view.castFill.color), "The cast ring is ember");
        Check.Equal(Mathf.CeilToInt(f.Game.enemyHealth[e]) + "/" + Mathf.CeilToInt(f.Game.enemyMaxHealth[e]), view.healthText.text, "A cast does not rewrite the life numbers");
        HeadlessWorld.Advance(.65); HeadlessWorld.Invoke(view, "Update");
        Check.Near(.5, view.castFill.fillAmount, "The ring runs out with the cast");
        Check.Equal("1", view.tellTime.text, "So do the seconds");
        f.Game.localPlayer.explicitHints = true; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.label.text.EndsWith("直线 · 往旁躲</color>"), "Plain wording names the dodge");
        f.Game.localPlayer.explicitHints = false;
        for (int shape = 2; shape <= 7; shape++)
        {
            f.Game.enemyShapes[e] = shape; HeadlessWorld.Invoke(view, "Update");
            Check.Equal(shape, MarksShowing(view), "Each attack shape has its own mark");
        }
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.True(!view.statusRow.activeSelf && view.postureText.gameObject.activeSelf, "The cast's place goes when the cast is over, and the posture's numbers come back");
        Check.Equal(name, view.label.text, "And so does the name");

        // A broken core: the broken ring, the seconds of the break, and gold where the posture was.
        now = f.Game.Now(); f.Game.enemyBreakUntil[e] = now + 3;
        HeadlessWorld.Invoke(view, "Update");
        Check.True(view.statusRow.activeSelf, "The cast's place shows while the enemy stands broken");
        Check.Equal(0, MarksShowing(view), "The mark of a break is the broken core");
        Check.True(view.label.text.EndsWith("灯核</color>"), "Riddle wording names the core");
        Check.Equal("3秒", view.tellTime.text, "The seconds of the break round up");
        Check.True(SameColour(Gold, view.castFill.color), "The break ring is gold");
        Check.True(SameColour(Gold, view.postureFill.color), "The posture bar keeps its gold through the break");
        f.Game.localPlayer.explicitHints = true; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.label.text.EndsWith("灯核暴露</color>"), "Plain wording says the core is exposed");
        f.Game.localPlayer.explicitHints = false;
        f.Game.enemyBreakUntil[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.True(!view.statusRow.activeSelf, "The cast's place goes when the enemy is whole again");

        // An illusion is only named.
        f.Game.enemyKinds[e] = 6; HeadlessWorld.Invoke(view, "Update");
        Check.True(!view.healthRow.activeSelf && !view.postureRow.activeSelf, "An illusion has no bars to read");
        Check.Equal("<color=#C3A6FF>断环之影</color>", view.label.text, "The illusion is named for what it is, in violet");

        // An elite's name is written in violet; the spine is tinted by what the enemy is.
        f.Game.enemyKinds[e] = 3; f.Game.enemySpecies[e] = f.Game.chapter * 4 + 3; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.label.text.StartsWith("<color=#C3A6FF>" + view.SpeciesNames[f.Combat.SpeciesOf(e)]), "An elite's name is violet, and its species' own");
        Check.True(SameColour(new UnityEngine.Color(.76f, .65f, 1f), view.spine.color), "So is its spine");
        f.Game.enemyKinds[e] = 0; f.Game.enemySpecies[e] = f.Game.chapter * 4;

        // The last keeper's charge takes the same place, in the third phase of the seventh chapter.
        SLHEnemyView keeper = PlateView(f, 6);
        f.Game.enemyActive[6] = true; f.Game.chapter = 7; f.Game.bossPhase = 3; now = f.Game.Now(); f.Game.bossChargeUntil = now + 8;
        HeadlessWorld.Invoke(keeper, "Update");
        Check.True(keeper.statusRow.activeSelf && MarksShowing(keeper) == 8, "While the charge runs its mark stands in the cast's place");
        Check.True(keeper.label.text.EndsWith("灯灭</color>"), "Riddle wording names the charge where the name was");
        Check.Equal("8秒", keeper.tellTime.text, "And its seconds");
        Check.Near(1, keeper.castFill.fillAmount, "The ring is whole when the charge begins");
        Check.Equal("0/120", keeper.postureText.text, "A guardian's posture is read out of a hundred and twenty");
        // Grown in a moment from the third of its size it comes in at: half again as large as it was built, with its
        // plate as much the higher (2026-12-26).
        Check.Near(SLHEnemyView.GuardianScale * .3f, keeper.chapterModels[34].transform.localScale.x, "A guardian comes in from a third of its size", .001f);
        HeadlessWorld.Advance(.6f); HeadlessWorld.Invoke(keeper, "Update");
        Check.Near(SLHEnemyView.GuardianScale, keeper.chapterModels[34].transform.localScale.x, "And stands half again as large as it was built: the height of a boss, not of the trees in the beds", .001f);
        Check.Near(4.6f * SLHEnemyView.GuardianScale, keeper.plate.localPosition.y, "With its plate as much the higher", .001f);
        f.Game.enemyActive[6] = false; f.Game.chapter = 1; f.Game.bossPhase = 1; f.Game.bossChargeUntil = 0;

        // A beaten enemy takes its plate with it.
        f.Game.enemyActive[e] = false; HeadlessWorld.Invoke(view, "Update");
        Check.True(!view.plate.gameObject.activeSelf && !view.statusRow.activeSelf, "An inactive enemy shows nothing above it");
    }

    [Scenario("Controller scheme: trigger tap and hold, the guard hand, and the three belt items")]
    private static void ControllerInput()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        var weaponObject = new GameObject("Actual SLHWeapon and its pickup");
        VRC.SDK3.Components.VRCPickup pickup = weaponObject.AddComponent<VRC.SDK3.Components.VRCPickup>();
        SLHWeapon weapon = weaponObject.AddComponent<SLHWeapon>();
        weapon.player = me; weapon.pickup = pickup; me.weapon = weapon;
        weaponObject.AddComponent<UnityEngine.Collider>();
        HeadlessWorld.Invoke(weapon, "Start");
        me.partyText = new GameObject("HUD party line").AddComponent<UnityEngine.UI.Text>();

        // Belt items are ordinary one-shot pickups: each one is a VRC_Pickup next to an SLHGear, hung where the
        // generator hangs them: the bottle on the right hip, the buckles on the left.
        SLHGear[] belt = new SLHGear[3];
        Vector3[] hangs = { new Vector3(.3f, .8f, .22f), new Vector3(-.44f, .8f, 0f), new Vector3(-.3f, .8f, -.22f) };
        for (int kind = 0; kind < 3; kind++)
        {
            var itemObject = new GameObject("Belt item " + kind);
            VRC.SDK3.Components.VRCPickup itemPickup = itemObject.AddComponent<VRC.SDK3.Components.VRCPickup>();
            SLHGear item = itemObject.AddComponent<SLHGear>();
            item.game = f.Game; item.player = me; item.pickup = itemPickup; item.kind = kind; item.hangOffset = hangs[kind];
            belt[kind] = item;
        }

        // The bottle hangs at hip height on the right, on the body's yaw. Turning only the head does not pull it up or
        // around. It hung at the front of the left hip, within the reach of the grip that was meant for the buckle that
        // opens the backpack (2026-12-26, in a headset).
        f.Owner.Position = new Vector3(2f, 0f, 3f); f.Owner.Rotation = Quaternion.identity;
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, f.Owner.Position + Vector3.up * 1.6f, Quaternion.Euler(0f, 90f, 0f));
        HeadlessWorld.Invoke(belt[0], "Update");
        Check.Position(f.Owner.Position + new Vector3(.3f, .8f, .22f), belt[0].transform.position, "The potion hangs at the body's right hip");
        Check.True(belt[0].transform.position.x > f.Owner.Position.x, "On the right, where a left hand at the left hip cannot take it by mistake");
        HeadlessWorld.Invoke(belt[2], "Update"); HeadlessWorld.Invoke(belt[1], "Update");
        Check.True(belt[2].transform.position.x < f.Owner.Position.x && belt[1].transform.position.x < f.Owner.Position.x, "The buckles stay on the left hip");
        Check.True(Vector3.Distance(belt[0].transform.position, belt[1].transform.position) > .7f, "The bottle is a hip's width and more from the buckles");
        f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.Head);

        // Camp: a full health bar means the bottle stays corked.
        belt[0].pickup.IsHeld = true; belt[0].OnPickup(); f.Step(0.1);
        Check.Equal(2, f.Game.potions[0], "The bottle is not drunk at full health");
        Check.True(!belt[0].pickup.IsHeld, "A belt item lets go of the hand at once");

        // The rescue buckle lifts a downed teammate nearby; the bottle heals; the buckle steps through the slots.
        VRCPlayerApi mate = f.AddActor(2);
        int mateSlot = f.Slot(mate);
        Check.Equal(1, mateSlot, "The second player takes roster slot one");
        // Spawn protection wears off after a few seconds, as it does for a player who just arrived.
        f.Step(3.6);
        f.Use(f.Owner); f.Game.Hurt(mateSlot, 500, f.Owner.Position + new Vector3(1, 0, 0), -1);
        Check.Near(0, f.Game.health[mateSlot], "A heavy blow leaves the teammate downed");
        mate.Position = f.Owner.Position + new Vector3(1, 0, 0);
        belt[2].pickup.IsHeld = true; belt[2].OnPickup(); f.Step(0.1);
        Check.Equal(mateSlot, PrivateInt(me, "reviveTarget"), "The rescue buckle starts helping the downed teammate");
        f.Step(3.4);
        Check.True(f.Game.health[mateSlot] > 0, "Staying close for three seconds lifts the teammate");
        f.Game.health[0] = 40f;
        int potions = f.Game.potions[0];
        belt[0].pickup.IsHeld = true; belt[0].OnPickup(); f.Step(0.1);
        Check.Equal(potions - 1, f.Game.potions[0], "Gripping the bottle drinks one potion");
        Check.True(f.Game.health[0] > 40f, "The potion heals");
        Check.Equal(0, f.Game.selectedSlots[0], "The first slot is selected to begin with");
        for (int step = 1; step <= 3; step++)
        {
            belt[1].pickup.IsHeld = true; belt[1].OnPickup(); f.Step(0.1);
            Check.Equal(step % 3, f.Game.selectedSlots[0], "The quick-slot buckle steps to the next slot");
        }
        belt[2].pickup.IsHeld = true; belt[2].OnPickup(); f.Step(0.1);
        Check.Equal(-1, PrivateInt(me, "reviveTarget"), "The rescue buckle finds nobody down and does nothing");

        // The HUD names the controls of the device in hand.
        f.Step(0.3);
        Check.True(me.partyText.text.Contains("J 攻击"), "On desktop the HUD line lists the keys");
        f.Owner.inVR = true; f.Step(0.3);
        Check.True(me.partyText.text.Contains("扳机") && !me.partyText.text.Contains("J 攻击"), "In VR the HUD line lists the trigger and belt controls");
        f.Owner.inVR = false;

        // Chapter one route, standing in reach of a live enemy.
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        int target = Array.FindIndex(f.Game.enemyActive, active => active);
        Check.True(target >= 0, "Route enemies are active");
        f.Owner.Position = f.Game.enemyPositions[target] + new Vector3(0, 0, 2); f.Owner.Rotation = Quaternion.Euler(0, 180, 0);
        float healthBefore = f.Game.enemyHealth[target];

        // The right controller points along local +Y. Its +Z axis is the back of the hand, so a deliberately rolled
        // tracking pose makes a wrong-axis ray easy to catch here.
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.RightHand, f.Owner.Position + Vector3.up,
            Quaternion.Euler(90f, 0f, 0f));
        Vector3 aimedDirection = Vector3.zero;

        // The trigger of the weapon hand presses a button the hand points at, and is not also a swing or the start
        // of a held cast.
        var aimed = new GameObject("Aimed button");
        UnityEngine.Collider aimedCollider = aimed.AddComponent<UnityEngine.Collider>();
        SLHInteraction button = aimed.AddComponent<SLHInteraction>();
        button.game = f.Game; button.player = me; button.action = 13; button.argument = 2; button.interactionRadius = 3f;
        aimed.transform.position = f.Owner.Position;
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => { aimedDirection = direction; return new UnityEngine.RaycastHit { collider = aimedCollider }; };
        weapon.OnPickup(); weapon.OnPickupUseDown(); weapon.OnPickupUseUp();
        Check.Near(0, Vector3.Distance(f.Owner.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).rotation * Vector3.up, aimedDirection),
            "The button ray follows the controller's pointing axis");
        Check.Equal(2, f.Game.selectedSlots[0], "A trigger pulled while the weapon hand points at a button presses the button");
        Check.Near(healthBefore, f.Game.enemyHealth[target], "That trigger is not also a swing");
        f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.RightHand);
        double skillBeforePress = f.Game.lastSkill[0];
        for (int i = 0; i < 8; i++) { f.Step(0.1); HeadlessWorld.Invoke(weapon, "Update"); }
        Check.Near(skillBeforePress, f.Game.lastSkill[0], "A trigger that pressed a button does not start a held cast");
        // The same button, pointing at it again after its short pause, puts the first slot back.
        UnityEngine.Physics.RaycastResult = null;
        f.Step(0.4);
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = aimedCollider };
        button.argument = 0;
        weapon.OnPickupUseDown(); weapon.OnPickupUseUp();
        UnityEngine.Physics.RaycastResult = null;
        Check.Equal(0, f.Game.selectedSlots[0], "Pressing the button again selects the first slot");
        f.Step(1.0);

        // Pointing at the enemy, the same trigger attacks at once.
        healthBefore = f.Game.enemyHealth[target];
        weapon.OnPickup(); weapon.OnPickupUseDown();
        f.Step(0.1);
        Check.True(f.Game.enemyHealth[target] < healthBefore, "A tap of the trigger attacks at once");

        // Keeping the trigger down casts once; it does not repeat until the trigger is pressed again.
        f.Step(0.9);
        if (f.Game.enemyActive[target]) { f.Owner.Position = f.Game.enemyPositions[target] + new Vector3(0, 0, 2); f.Owner.Rotation = Quaternion.Euler(0, 180, 0); }
        double skillBefore = f.Game.lastSkill[0];
        weapon.OnPickupUseDown();
        for (int i = 0; i < 7; i++) { f.Step(0.1); HeadlessWorld.Invoke(weapon, "Update"); }
        Check.True(f.Game.lastSkill[0] > skillBefore, "A hold of the trigger casts the skill");
        double skillAt = f.Game.lastSkill[0];
        for (int i = 0; i < 6; i++) { f.Step(0.2); HeadlessWorld.Invoke(weapon, "Update"); }
        Check.Near(skillAt, f.Game.lastSkill[0], "One cast per hold");
        weapon.OnPickupUseUp();
        f.Step(0.9);
        if (f.Game.enemyActive[target]) { f.Owner.Position = f.Game.enemyPositions[target] + new Vector3(0, 0, 2); f.Owner.Rotation = Quaternion.Euler(0, 180, 0); }
        skillBefore = f.Game.lastSkill[0];
        weapon.OnPickupUseDown(); weapon.OnPickupUseUp();
        for (int i = 0; i < 7; i++) { f.Step(0.1); HeadlessWorld.Invoke(weapon, "Update"); }
        Check.Near(skillBefore, f.Game.lastSkill[0], "A tap that is released at once does not cast");

        // The local shield is a pickup of its own now; its ways are in the scenario of the shield itself. Here only
        // that it is worn, for the guard tests below.
        f.Game.offHands[0] = SLHGame.RoundShield;
        f.Owner.inVR = true;

        // Remote weapon and shield models use the same hand-axis mapping while the shield is in its owner's hand.
        me.remoteWeaponRoots[1] = new GameObject("Remote weapon root").transform;
        me.remoteOffHandRoots[1] = new GameObject("Remote shield root").transform;
        f.Game.offHands[1] = SLHGame.RoundShield; f.Game.offHandHeld[1] = true;
        mate.SetTrackingData(VRCPlayerApi.TrackingDataType.RightHand, mate.Position, Quaternion.Euler(90f, 0f, 0f));
        mate.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, mate.Position, Quaternion.Euler(90f, 0f, 0f));
        HeadlessWorld.Invoke(me, "UpdateRemoteWeapons");
        Check.Near(0, Vector3.Distance(me.remoteWeaponRoots[1].forward,
            mate.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).rotation * Vector3.up), "Remote weapon model follows the right hand's pointing axis");
        Check.Near(0, Vector3.Distance(me.remoteOffHandRoots[1].forward,
            mate.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).rotation * Vector3.up), "A remote shield held in the hand follows the left hand's pointing axis");
        mate.ClearTrackingData(VRCPlayerApi.TrackingDataType.RightHand); mate.ClearTrackingData(VRCPlayerApi.TrackingDataType.LeftHand);

        // The guard follows the free hand's trigger in VR: with the shield waiting on the back and not in that hand,
        // it is the sword's own guard that comes up.
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "The free hand's trigger raises the guard");
        double raised = f.Game.blockUntil[0];
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT));
        Check.Near(raised, f.Game.blockUntil[0], "The weapon hand's trigger does not raise the guard");
        f.Step(0.5);
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "Holding the trigger keeps the guard up");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Near(0, f.Game.blockUntil[0], "Releasing the trigger lowers the guard");

        // Attacking drops the guard for the swing; it comes back while the trigger is still held.
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        f.Step(0.9);
        if (f.Game.enemyActive[target]) { f.Owner.Position = f.Game.enemyPositions[target] + new Vector3(0, 0, 2); f.Owner.Rotation = Quaternion.Euler(0, 180, 0); }
        weapon.OnPickupUseDown(); f.Step(0.05);
        Check.Near(0, f.Game.blockUntil[0], "An attack drops the guard for the swing");
        weapon.OnPickupUseUp();
        f.Step(0.7);
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "The guard comes back while the trigger is still held");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));

        // Left-handed use: when the weapon sits in the left hand, the right trigger guards.
        pickup.currentHand = VRC.SDKBase.VRC_Pickup.PickupHand.Left;
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT));
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "With the weapon in the left hand the right trigger guards");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.RIGHT));
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        Check.Near(0, f.Game.blockUntil[0], "With the weapon in the left hand the left trigger does not guard");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        pickup.currentHand = VRC.SDKBase.VRC_Pickup.PickupHand.Right;

        // When it is let go during the chapter, the weapon stays exactly where the hand left it, standing upright and
        // turned to face its owner; it does not follow the body or the turned head. The authority is told where.
        f.Accept(f.Owner);
        Check.True(weapon.IsSummoned(), "The weapon summoned through the quick-slot buttons has arrived in front of its owner");
        f.Owner.inVR = true;
        f.Owner.Position = new Vector3(4f, 0f, -7f);
        f.Owner.Rotation = Quaternion.Euler(0f, 180f, 0f);
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, f.Owner.Position + Vector3.up * 1.6f, Quaternion.Euler(0f, 90f, 0f));
        Vector3 leftAt = f.Owner.Position + new Vector3(.6f, 1.1f, -.4f);
        weapon.transform.position = leftAt; weapon.transform.rotation = Quaternion.Euler(35f, 10f, 0f);
        f.Step(0.3);
        weapon.OnDrop(); HeadlessWorld.Invoke(weapon, "Update"); f.Step(0.1); HeadlessWorld.Invoke(weapon, "Update");
        Check.Near(0, Vector3.Distance(new Vector3(leftAt.x, 0f, leftAt.z), new Vector3(weapon.transform.position.x, 0f, weapon.transform.position.z)), "The let-go weapon stays where it was left");
        Check.True(Mathf.Abs(weapon.transform.position.y - leftAt.y) <= 0.021f, "It only rises and falls a little where it hangs");
        Check.True(Vector3.Angle(Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-108f, 0f, 0f) * Vector3.forward, weapon.transform.forward) <= 19f, "It stands with its blade up, turned to face its owner's body");
        Check.True(!f.Game.weaponHeld[0] && Vector3.Distance(f.Game.weaponRest[0], weapon.transform.position) < 0.03f, "The others are shown where it floats");
        Check.True(weapon.GetComponent<UnityEngine.Collider>().enabled, "The floating weapon's grab collider is live in VR");
        // The owner walks on and turns: the weapon stays.
        f.Owner.Position += new Vector3(3f, 0f, 0f); f.Owner.Rotation = Quaternion.identity;
        HeadlessWorld.Invoke(weapon, "Update"); f.Step(0.1); HeadlessWorld.Invoke(weapon, "Update");
        Check.Near(0, Vector3.Distance(new Vector3(leftAt.x, 0f, leftAt.z), new Vector3(weapon.transform.position.x, 0f, weapon.transform.position.z)), "It does not follow its owner");
        // Calling it brings it to float in front of them: an arm's length ahead, a little to the right, at chest height.
        Vector3 before = weapon.transform.position;
        f.Step(0.3);
        f.Use(f.Owner); me.RecallWeapon(); f.Step(0.1); HeadlessWorld.Invoke(weapon, "Update");
        Vector3 expected = f.Owner.Position + new Vector3(SLHWeapon.Side, SLHWeapon.Height, SLHWeapon.Reach);
        Check.Near(0, Vector3.Distance(new Vector3(expected.x, 0f, expected.z), new Vector3(weapon.transform.position.x, 0f, weapon.transform.position.z)), "The called weapon floats in front of its owner");
        Check.True(Mathf.Abs(weapon.transform.position.y - SLHWeapon.Height) <= 0.021f, "At chest height");
        Check.True(Vector3.Distance(before, weapon.transform.position) > 2f, "It left the place where it had been left");
        Check.True(Vector3.Angle(Quaternion.Euler(-108f, 0f, 0f) * Vector3.forward, weapon.transform.forward) <= 19f, "Turned to the way its owner faces");
        Check.True(!f.Game.weaponHeld[0] && Vector3.Distance(f.Game.weaponRest[0], weapon.transform.position) < 0.03f, "And the others are shown it there");
        // Taken up, the authority hears that it is in a hand.
        f.Step(0.3);
        weapon.OnPickup();
        Check.True(f.Game.weaponHeld[0], "Taking the weapon up is told to the others");
        f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.Head);

        // A weapon without a guard cannot raise one; the trigger press simply does nothing.
        int held = f.Game.weaponSlots[0];
        f.Game.weaponSlots[0] = 14;
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        f.Step(0.3);
        Check.Near(0, f.Game.blockUntil[0], "Twin blades cannot raise a guard");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        f.Game.weaponSlots[0] = held;

        // Desktop keeps its keys: the same trigger events change nothing there.
        f.Owner.inVR = false;
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        Check.Near(0, f.Game.blockUntil[0], "Outside VR a trigger event does not raise the guard");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));

        // On desktop the right button holds the guard up for as long as it is down and lowers it when released. Its
        // event and the direct read of the mouse both report it.
        UnityEngine.Input.RightHeld = true;
        HeadlessWorld.Invoke(me, "Update");
        me.InputDrop(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT));
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "On desktop the right button raises the guard");
        f.Step(0.3); HeadlessWorld.Invoke(me, "Update");
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "Holding the right button keeps the guard up");
        UnityEngine.Input.RightHeld = false;
        HeadlessWorld.Invoke(me, "Update");
        me.InputDrop(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.RIGHT));
        Check.Near(0, f.Game.blockUntil[0], "Releasing the right button lowers the guard");

        // Either report alone is enough, and neither cancels the other while the other still says the button is down.
        me.InputDrop(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT));
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "The right button's event raises the guard by itself");
        HeadlessWorld.Invoke(me, "Update");
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "A mouse read that reports nothing does not lower it");
        f.Step(0.3); HeadlessWorld.Invoke(me, "Update");
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "It stays up while the event's button is down");
        UnityEngine.Input.RightHeld = true;
        HeadlessWorld.Invoke(me, "Update");
        me.InputDrop(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.RIGHT));
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "Nor does the event's release lower a guard the mouse still holds");
        UnityEngine.Input.RightHeld = false;
        HeadlessWorld.Invoke(me, "Update");
        Check.Near(0, f.Game.blockUntil[0], "Only when both reports say the button is up does the guard come down");
        UnityEngine.Input.RightHeld = true;
        HeadlessWorld.Invoke(me, "Update");
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "The mouse read alone raises the guard as well");
        UnityEngine.Input.RightHeld = false;
        HeadlessWorld.Invoke(me, "Update");
        Check.Near(0, f.Game.blockUntil[0], "And alone lowers it again");

        // In VR the same event is a grip button and leaves the guard alone.
        f.Owner.inVR = true;
        me.InputDrop(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.RIGHT));
        Check.Near(0, f.Game.blockUntil[0], "In VR a grip event does not raise the guard");
        me.InputDrop(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.RIGHT));
        f.Owner.inVR = false;
    }

    [Scenario("Shield as a pickup: in VR it waits on the back behind the left shoulder, guards only while held, comes back when let go, and is shown to others")]
    private static void ShieldPickup()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        // A teammate, in the party before the route begins, to be seen carrying a shield.
        VRCPlayerApi mate = f.AddActor(2);
        int mateSlot = f.Slot(mate);
        Check.Equal(1, mateSlot, "The second player takes roster slot one");
        SLHPlayer me = f.Clients[f.Owner.playerId];
        var shieldObject = new GameObject("Shield and its pickup");
        VRC.SDK3.Components.VRCPickup pickup = shieldObject.AddComponent<VRC.SDK3.Components.VRCPickup>();
        SLHShield shield = shieldObject.AddComponent<SLHShield>();
        UnityEngine.Collider grip = shieldObject.AddComponent<UnityEngine.Collider>();
        GameObject[] models = new GameObject[7];
        for (int i = 0; i < 7; i++) { models[i] = new GameObject("Shield model " + i); models[i].transform.parent = shieldObject.transform; models[i].SetActive(false); }
        shield.game = f.Game; shield.player = me; shield.pickup = pickup; shield.models = models; me.shield = shield;
        shieldObject.SetActive(false);
        HeadlessWorld.Invoke(shield, "Start");
        // Before joining nothing is worn.
        bool accepted = me.accepted; me.accepted = false;
        HeadlessWorld.Invoke(shield, "Tick");
        Check.True(!shieldObject.activeSelf, "Before joining no shield is in the world");
        me.accepted = accepted;

        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        // On desktop it is the view model at the lower left of the view, as it always was, and not a pickup.
        f.Owner.inVR = false;
        HeadlessWorld.Invoke(shield, "Tick");
        Check.True(shieldObject.activeSelf && models[0].activeSelf && !models[1].activeSelf, "Joined, the round shield every traveller owns is worn");
        Check.True(!pickup.pickupable && !grip.enabled, "On desktop it is a view model, not offered for grabbing");
        Check.Equal(SLHGame.RoundShield, f.Game.GuardItem(0), "And stops blows, as it always did on desktop");

        // In VR it is a pickup: waiting on the back, behind the left shoulder, at the height of the player's own eyes,
        // its face turned out from the back. It waited beside the left hip, over the belt's buckles, and a grip meant
        // for the backpack's buckle took the shield (2026-12-26, in a headset).
        f.Owner.inVR = true;
        f.Owner.Position = new Vector3(3f, 0f, -2f); f.Owner.Rotation = Quaternion.Euler(0f, 90f, 0f);
        f.Step(0.3); HeadlessWorld.Invoke(shield, "Tick"); f.Step(0.3);
        Check.True(pickup.pickupable && grip.enabled, "In VR it is offered for grabbing");
        Quaternion facing = Quaternion.Euler(0f, 90f, 0f);
        Vector3 back = f.Owner.Position + Vector3.up * 1.6f + facing * shield.waitOffset;
        Check.Position(back, shieldObject.transform.position, "It waits behind the left shoulder, at the height of the eyes, on the way the body faces");
        // Measured from the player's own eyes along the way they face: to their left, a little down, and behind.
        Check.True(shield.waitOffset.x < -.15f && shield.waitOffset.x > -.35f, "To the left of the head, about a shoulder's width: a hand reached over the left shoulder finds it");
        Check.True(shield.waitOffset.z < -.15f, "Behind the body, past the back: nothing before the chest is within reach of it");
        Check.True(shield.waitOffset.y < -.08f && shield.waitOffset.y > -.25f, "A little under the level of the eyes: between the shoulders");
        Vector3 fromEyes = shieldObject.transform.position - (f.Owner.Position + Vector3.up * 1.6f);
        Check.True(Vector3.Dot(fromEyes, facing * Vector3.forward) < -.15f, "Which is behind the body, the way it faces");
        Check.True(Vector3.Dot(fromEyes, facing * Vector3.right) < -.15f, "And on its left, where the left shoulder is");
        Check.Near(1, Vector3.Dot(shieldObject.transform.forward, facing * Quaternion.Euler(shield.waitTurn.x, shield.waitTurn.y, shield.waitTurn.z) * Vector3.forward),
            "Turned as it is built to stand", .01f);
        Check.Near(-1, Vector3.Dot(shieldObject.transform.forward, facing * Vector3.forward), "With its face turned out from the back, as a shield slung there is worn", .05f);
        Check.Near(1, Vector3.Dot(shieldObject.transform.up, Vector3.up), "Upright, only leaning a little", .05f);
        Check.True(!f.Game.offHandHeld[0] && Vector3.Distance(f.Game.offHandRest[0], back) < .01f, "The others are told where it waits");
        Check.Equal(-1, f.Game.GuardItem(0), "Waiting on the back, it stops nothing");
        // The empty left hand's trigger raises nothing, and says where the shield is.
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        Check.Near(0, f.Game.blockUntil[0], "An empty left hand cannot raise the shield's guard");
        Check.True(((string)typeof(SLHPlayer).GetField("localMessage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(me)).Contains("拿起盾"), "And is told to take it up");
        Check.True(((string)typeof(SLHPlayer).GetField("localMessage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(me)).Contains("左肩后面"), "Behind the left shoulder, where it is: " + ((string)typeof(SLHPlayer).GetField("localMessage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(me)));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        // Taken up with the grip: the authority hears it, and the guard is that hand's trigger.
        f.Step(0.3);
        pickup.IsHeld = true; pickup.currentHand = VRC.SDKBase.VRC_Pickup.PickupHand.Left; shield.OnPickup();
        Check.True(f.Game.offHandHeld[0], "Taking the shield up is told to the others");
        Check.Equal(SLHGame.RoundShield, f.Game.GuardItem(0), "And it is what stops a blow");
        shield.OnPickupUseDown();
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "The trigger of the hand that holds it raises the guard");
        shield.OnPickupUseUp();
        Check.Near(0, f.Game.blockUntil[0], "Letting the trigger go lowers it");
        // The same trigger presses what the hand points at first.
        var aimed = new GameObject("Aimed button");
        UnityEngine.Collider aimedCollider = aimed.AddComponent<UnityEngine.Collider>();
        SLHInteraction button = aimed.AddComponent<SLHInteraction>();
        button.game = f.Game; button.player = me; button.action = 13; button.argument = 2; button.interactionRadius = 3f;
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = aimedCollider };
        shield.OnPickupUseDown(); shield.OnPickupUseUp();
        UnityEngine.Physics.RaycastResult = null;
        Check.Equal(2, f.Game.selectedSlots[0], "The trigger presses the button the hand points at");
        Check.Near(0, f.Game.blockUntil[0], "And raises no guard while it does");
        // Let go: the others see where it was left, it stays there for a moment, then comes back to the back by itself.
        Vector3 leftAt = back + new Vector3(0f, 0f, .6f);
        f.Step(0.3);
        shieldObject.transform.position = leftAt; pickup.IsHeld = false; shield.OnDrop();
        Check.True(!f.Game.offHandHeld[0] && Vector3.Distance(f.Game.offHandRest[0], leftAt) < .01f, "The others are shown where it was left");
        f.Step(1); HeadlessWorld.Invoke(shield, "Tick");
        Check.Position(leftAt, shieldObject.transform.position, "It stays where it was left for a moment");
        f.Step(0.6);
        for (int i = 0; i < 8; i++) { f.Step(0.1); HeadlessWorld.Invoke(shield, "Tick"); }
        Check.Position(back, shieldObject.transform.position, "Then it comes back to the back by itself");
        // From there it follows its owner, and at the height of their own eyes: a short traveller carries it between
        // the shoulders as a tall one does.
        f.Owner.Position += new Vector3(0f, 0f, 2f);
        for (int i = 0; i < 8; i++) { f.Step(0.1); HeadlessWorld.Invoke(shield, "Tick"); }
        Check.Position(f.Owner.Position + Vector3.up * 1.6f + facing * shield.waitOffset, shieldObject.transform.position, "And follows its owner from there");
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, f.Owner.Position + Vector3.up * 1.25f, Quaternion.identity);
        for (int i = 0; i < 8; i++) { f.Step(0.1); HeadlessWorld.Invoke(shield, "Tick"); }
        Check.Position(f.Owner.Position + Vector3.up * 1.25f + facing * shield.waitOffset, shieldObject.transform.position, "At the height of the eyes of whoever wears it, not of an average one");
        f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.Head);
        // Where it waits is kept near its owner, as the weapon's place is.
        f.Step(0.3);
        me.ReportOffHandRest(false, f.Owner.GetPosition() + new Vector3(20f, 0f, 0f));
        Check.True(Vector3.Distance(f.Game.offHandRest[0], f.Owner.GetPosition()) < 4f, "A place reported from far away is kept near its owner");
        // A bow takes the left hand: the shield goes out of the world, and of the hand.
        f.Step(0.3);
        pickup.IsHeld = true; shield.OnPickup();
        Check.True(f.Game.offHandHeld[0], "Taken up again");
        f.Game.selectedSlots[0] = 0; f.Game.weaponSlots[0] = 5; f.Game.weaponOut[0] = true;
        HeadlessWorld.Invoke(shield, "Tick");
        Check.True(!shieldObject.activeSelf && !pickup.IsHeld, "A bow takes the left hand: the shield is put away, out of the hand too");
        f.Game.weaponSlots[0] = 0;
        HeadlessWorld.Invoke(shield, "Tick");
        Check.True(shieldObject.activeSelf && Vector3.Distance(shieldObject.transform.position, f.Owner.Position + Vector3.up * 1.6f + facing * shield.waitOffset) < .01f, "Back to the sword, it comes again to the back");
        Check.True(f.Game.offHandHeld[0], "Taken up and put away within a moment, the authority has not yet heard the last of it");
        f.Step(0.3);
        Check.True(!f.Game.offHandHeld[0], "And soon does: the report held back goes when it may");

        // Another player's shield: on their back behind the left shoulder while they do not hold it, in their left hand
        // while they do.
        me.remoteWeaponRoots[mateSlot] = new GameObject("Remote weapon root").transform;
        me.remoteOffHandRoots[mateSlot] = new GameObject("Remote shield root").transform;
        me.remoteOffHandRoots[mateSlot].gameObject.SetActive(false);
        me.remoteOffHandModels = new GameObject[28];
        f.Game.offHands[mateSlot] = SLHGame.RoundShield;
        mate.Position = new Vector3(-4f, 0f, 6f); mate.Rotation = Quaternion.identity;
        f.Game.offHandHeld[mateSlot] = false;
        f.Use(f.Owner);
        HeadlessWorld.Invoke(me, "UpdateRemoteWeapons");
        Check.True(me.remoteOffHandRoots[mateSlot].gameObject.activeSelf, "Another's shield is shown");
        Check.True(Vector3.Distance(mate.Position + Vector3.up * 1.6f + shield.waitOffset, me.remoteOffHandRoots[mateSlot].position) < .03f, "On their back, behind the left shoulder, the way they face");
        Check.Near(-1, Vector3.Dot(me.remoteOffHandRoots[mateSlot].forward, Vector3.forward), "Its face turned out from their back", .05f);
        f.Game.offHandHeld[mateSlot] = true;
        mate.SetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand, mate.Position + Vector3.up, Quaternion.Euler(90f, 0f, 0f));
        f.Use(f.Owner);
        HeadlessWorld.Invoke(me, "UpdateRemoteWeapons");
        Check.Position(mate.Position + Vector3.up, me.remoteOffHandRoots[mateSlot].position, "In their left hand while they hold it");
        // A desktop player's shield never leaves their hand, whatever was last said of it.
        f.Game.offHandHeld[mateSlot] = false; mate.inVR = false;
        Check.Equal(SLHGame.RoundShield, f.Game.GuardItem(mateSlot), "A desktop player's shield guards without being picked up");
    }

    [Scenario("Teammates' plates: over each teammate's head stand their name, their life bar and one word of how they are, turned to the reader and grown with the distance; never over the reader's own head, an empty slot, or someone out of range")]
    private static void PartyPlates()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        // Four plates as the generator builds them: a root in millimetres, its name, its state and its numbers under it,
        // and its life bar. In VR nothing else tells the reader how the party is: the HUD's own line is desktop's.
        Func<Transform, string, UnityEngine.UI.Text> line = (parent, name) => { var go = new GameObject(name); go.transform.parent = parent; return go.AddComponent<UnityEngine.UI.Text>(); };
        Transform[] plates = new Transform[4];
        UnityEngine.UI.Text[] names = new UnityEngine.UI.Text[4], states = new UnityEngine.UI.Text[4], values = new UnityEngine.UI.Text[4];
        UnityEngine.UI.Image[] fills = new UnityEngine.UI.Image[4];
        for (int s = 0; s < 4; s++)
        {
            var plateObject = new GameObject("PartyPlate_" + s);
            plates[s] = plateObject.transform; plates[s].localScale = Vector3.one * SLHPlayer.PartyPlateUnit;
            names[s] = line(plates[s], "Name"); states[s] = line(plates[s], "State"); values[s] = line(plates[s], "Value");
            fills[s] = line(plates[s], "Fill").gameObject.AddComponent<UnityEngine.UI.Image>();
            plateObject.SetActive(false);
        }
        me.partyPlates = plates; me.partyNames = names; me.partyStates = states; me.partyHealthFills = fills; me.partyHealthTexts = values;
        f.Owner.Position = new Vector3(2f, 0f, 3f); f.Owner.Rotation = Quaternion.identity;
        Vector3 eyes = f.Owner.Position + Vector3.up * 1.6f;
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, eyes, Quaternion.identity);
        // Alone, nothing stands over anyone's head.
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.True(!plates[0].gameObject.activeSelf && !plates[1].gameObject.activeSelf && !plates[2].gameObject.activeSelf && !plates[3].gameObject.activeSelf, "Alone, no plate is in the world");
        // A teammate two and a half metres to the reader's right, a shorter one whose eyes are lower; and one at the edge
        // of the range; and an empty slot.
        VRCPlayerApi mate = f.AddActor(2); int mateSlot = f.Slot(mate);
        VRCPlayerApi far = f.AddActor(3); int farSlot = f.Slot(far);
        Check.Equal(1, mateSlot, "The second player takes roster slot one"); Check.Equal(2, farSlot, "The third, slot two");
        mate.Position = new Vector3(4.5f, 0f, 3f); mate.Rotation = Quaternion.identity;
        Vector3 mateEyes = mate.Position + Vector3.up * 1.5f;
        mate.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, mateEyes, Quaternion.identity);
        far.Position = new Vector3(2f, 0f, 3f + me.partyPlateRange - .1f); far.Rotation = Quaternion.identity;
        Vector3 farEyes = far.Position + Vector3.up * 1.7f;
        far.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, farEyes, Quaternion.identity);
        HeadlessWorld.Invoke(me, "LateUpdate");
        Check.True(!plates[0].gameObject.activeSelf, "The reader's own head carries no plate: their bars are on the readout or the HUD");
        Check.True(!plates[3].gameObject.activeSelf, "Nor does an empty slot");
        Check.True(plates[1].gameObject.activeSelf && plates[2].gameObject.activeSelf, "A plate stands over each teammate's head");
        Check.Position(mateEyes + Vector3.up * me.partyPlateUp, plates[1].position, "Over the teammate's own eyes, a head's width above them");
        Check.Position(farEyes + Vector3.up * me.partyPlateUp, plates[2].position, "Over the far one's, at its own height");
        // Turned about the upright to the reader: its face to the eye, never tipping.
        Vector3 across = plates[1].position - eyes; across.y = 0f;
        Check.Near(1, Vector3.Dot(plates[1].rotation * Vector3.back, -across.normalized), "Its face is turned to the reader", .001f);
        Check.Position(Vector3.up, plates[1].rotation * Vector3.up, "Turned about the upright only: one that tipped with the eye read aslant");
        // Near, its built size of millimetres; at the edge of the range, as large as it grows.
        Check.Near(SLHPlayer.PartyPlateUnit, plates[1].localScale.x, "Within three metres it keeps its built size: 76 by 14 cm", .0000001);
        Check.Near(SLHPlayer.PartyPlateUnit * me.partyPlateMax, plates[2].localScale.x, "At forty metres it has grown to three times", .0000001);
        Check.True(plates[2].localScale.x > plates[1].localScale.x * 2f, "So that its numbers take up much the same of the view far off as near");
        // Six metres off, twice its size, and at nine metres three times: a name takes up as much of the view at one
        // as at the other.
        far.Position = new Vector3(2f, 0f, 9f); farEyes = far.Position + Vector3.up * 1.7f;
        far.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, farEyes, Quaternion.identity);
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Near(SLHPlayer.PartyPlateUnit * 2f, plates[2].localScale.x, "At six metres it has grown to twice its size", .000002);
        float atSix = (44f * plates[2].localScale.x) / Vector3.Distance(eyes, plates[2].position);
        far.Position = new Vector3(2f, 0f, 12f); farEyes = far.Position + Vector3.up * 1.7f;
        far.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, farEyes, Quaternion.identity);
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Near(SLHPlayer.PartyPlateUnit * 3f, plates[2].localScale.x, "At nine metres it has grown to three times", .000003);
        // (measured to the plate itself, which stands a little above the level of the eye: so not exactly equal)
        Check.Near(atSix, (44f * plates[2].localScale.x) / Vector3.Distance(eyes, plates[2].position), "So a name takes up as much of the view at nine metres as at six, to within a seventh of a percent", .0001f);
        // A step past the range, it goes; at ten metres it has grown its most.
        far.Position = new Vector3(2f, 0f, 3f + me.partyPlateRange + .2f); farEyes = far.Position + Vector3.up * 1.7f;
        far.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, farEyes, Quaternion.identity);
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.True(!plates[2].gameObject.activeSelf, "Out of range, the plate goes");
        far.Position = new Vector3(2f, 0f, 13f); farEyes = far.Position + Vector3.up * 1.7f;
        far.SetTrackingData(VRCPlayerApi.TrackingDataType.Head, farEyes, Quaternion.identity);
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.True(plates[2].gameObject.activeSelf && Mathf.Abs(plates[2].localScale.x - SLHPlayer.PartyPlateUnit * 3f) < .0000001f, "At ten metres it has grown to three times, and no further");
        // What the mate's plate says: the name (the host's with its star, as the HUD gives it), the life and its
        // numbers, and, while nothing ails them, the weapon in their hand or nothing.
        float most = f.Game.MaxHealth(mateSlot);
        Check.Equal("<color=#F5C95C></color>" + mate.displayName, names[1].text, "The teammate's name, with no star: they are not the host");
        Check.Equal(Mathf.CeilToInt(f.Game.health[mateSlot]) + "/" + (int)most, values[1].text, "Their life, out of its most");
        Check.Near(1, fills[1].fillAmount, "The bar is whole at full life");
        Check.True(SameColour(new UnityEngine.Color(.86f, .27f, .3f), fills[1].color), "In red");
        Check.Equal("", states[1].text, "With nothing ailing them and no weapon out, no word");
        f.Game.hostId = mate.playerId;
        f.Game.weaponOut[mateSlot] = true; f.Game.weaponSlots[mateSlot * 3] = 6;
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Equal("<color=#F5C95C>★ </color>" + mate.displayName, names[1].text, "The host's name carries its star");
        Check.Equal("<color=#9AA39A>" + f.Game.WeaponName(6) + "</color>", states[1].text, "The weapon in their hand is named");
        double now = f.Game.Now();
        f.Game.blockUntil[mateSlot] = now + 2;
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Equal("<color=#74D6EA>格挡</color>", states[1].text, "Their guard up is named before their weapon");
        f.Game.blockUntil[mateSlot] = 0;
        f.Game.health[mateSlot] = most * .25f;
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Near(.25, fills[1].fillAmount, "The bar follows the authority's life");
        Check.True(SameColour(new UnityEngine.Color(1f, .45f, .4f), fills[1].color), "And is the brighter under a third");
        Check.Equal("25/100", values[1].text, "The numbers with it");
        // Down: the seconds they have left, in red; being raised: that instead.
        f.Game.health[mateSlot] = 0f; f.Game.downUntil[mateSlot] = now + 20;
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Equal("<color=#FF7366>倒地 20 秒</color>", states[1].text, "A teammate down is named, with the seconds left to raise them");
        Check.Near(0, fills[1].fillAmount, "And their bar is empty");
        f.Game.reviveBy[mateSlot] = 1;
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Equal("<color=#F5C95C>扶起中</color>", states[1].text, "Being raised is named before the seconds");
        f.Game.reviveBy[mateSlot] = 0; f.Game.downUntil[mateSlot] = now - 1;
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Equal("<color=#FF7366>倒地 0 秒</color>", states[1].text, "No negative seconds once the time is past");
        f.Game.health[mateSlot] = most; f.Game.downUntil[mateSlot] = 0;
        // A name that would make rich text of the plate loses its marks, and one too long for its line is cut to
        // eleven characters of the plate's size, a narrow one counting for half.
        mate.displayName = "<b>Verifer</b> 2";
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.Equal("<color=#F5C95C>★ </color>bVerifer/b 2", names[1].text, "The marks that make rich text are left out");
        mate.displayName = "ABCDEFGHIJKLMNOPQRSTUV";
        Check.Equal("ABCDEFGHIJKLMNOPQRSTUV", me.PlateName(mate), "Twenty-two narrow ones are eleven characters, and fit whole");
        mate.displayName = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        Check.Equal("ABCDEFGHIJKLMNOPQRSTUV…", me.PlateName(mate), "The twenty-third narrow one is cut");
        mate.displayName = "一二三四五六七八九十甲乙丙丁";
        Check.Equal("一二三四五六七八九十甲…", me.PlateName(mate), "Eleven wide ones, and the twelfth is cut");
        mate.displayName = "短名字";
        Check.Equal("短名字", me.PlateName(mate), "A short name is whole");
        Check.Equal("", me.PlateName(null), "A player who is gone has no name");
        // The reader on desktop sees the plates too: the HUD's line is only a list of names.
        f.Owner.inVR = false;
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.True(plates[1].gameObject.activeSelf && names[1].text == "<color=#F5C95C>★ </color>短名字", "On desktop the plates stand as in VR");
        // One who has left takes their plate with them.
        mate.valid = false;
        HeadlessWorld.Invoke(me, "UpdatePartyPlates");
        Check.True(!plates[1].gameObject.activeSelf, "A player who has gone has no plate");
    }

    [Scenario("Font: every character the world writes is in the font file's own character map")]
    private static void FontCoverage() { FontMap.Run(); }

    [Scenario("Starting weapon, crafted equipment, guard rules, replay farming and difficulty tiers")]
    private static void EquipmentAndReplay()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        // A new traveller picks one starter: twin blades, fast but without any guard.
        f.Action(f.Owner, 27, 14);
        Check.True(f.Game.HasWeapon(0, 14), "Starter twin blades are granted");
        Check.Equal(14, f.Game.EquippedWeapon(0), "The starter sits in the selected slot");
        Check.True(!f.Game.weaponOut[0], "And is not summoned until its owner calls for it");
        f.Action(f.Owner, 27, 13);
        Check.True(!f.Game.HasWeapon(0, 13), "A second starter is refused");
        f.Action(f.Owner, 13, 0); f.Step(0.2);
        f.Action(f.Owner, 10); f.Step(0.1);
        Check.Near(0, f.Game.blockUntil[0], "Twin blades cannot enter a block");
        Check.Equal(0, f.Game.BlockQuality(9), "The greatsword without a guard cannot block");
        Check.Equal(1, f.Game.BlockQuality(8), "The warded greatsword catches blows with its blade");
        Check.Equal(3, f.Game.BlockQuality(10), "The basher shield guards like a heavy shield");

        // First clear of chapter 1 on normal: the guardian pays its tribute besides the first-clear bonus.
        f.ReachForge(1);
        Check.Equal(16, f.Game.materials[0], "First route still guarantees 16 material");
        Check.Equal(3, f.Game.essence[0], "First elite still guarantees 3 essence");
        f.Action(f.Owner, 4, 1);
        Check.Equal(4, f.Game.materials[0], "Chapter weapon forged for 12");
        f.Action(f.Owner, 3); f.SolvePuzzle(1); f.Action(f.Owner, 3);
        f.FightUntilStage(8); f.Action(f.Owner, 7);
        Check.Equal(17, f.Game.materials[0], "4 left + 8 first clear + 5 tribute");
        Check.Equal(1, f.Game.essence[0], "One essence of tribute");
        Check.Equal(0, f.Game.crystals[0], "No echo crystals on normal");

        // Crafting is a choice: the basher shield costs 12 vine fibre and 1 essence.
        f.Action(f.Owner, 23, 10);
        Check.True(f.Game.HasWeapon(0, 10), "Basher shield crafted");
        Check.Equal(5, f.Game.materials[0], "Crafting consumes exactly the recipe");
        Check.Equal(0, f.Game.essence[0], "Crafting consumes the essence");
        Check.Equal(10, f.Game.weaponSlots[1], "The new piece fills the first slot still holding the starter");
        f.Action(f.Owner, 23, 10);
        Check.Equal(5, f.Game.materials[0], "Owned equipment cannot be crafted twice");
        f.Action(f.Owner, 23, 13);
        Check.True(!f.Game.HasWeapon(0, 13), "A recipe from a later chapter stays locked");
        f.Action(f.Owner, 23, 19);
        Check.True(!f.Game.HasWeapon(0, 19), "A crystal recipe cannot be paid without crystals");
        f.Action(f.Owner, 18, 2 * 100 + 10); f.Action(f.Owner, 13, 2);
        Check.Equal(10, f.Game.EquippedWeapon(0), "Crafted shield equipped through the loadout request");

        // Guard values: the heavy shield turns a blocked 100 into 12.
        f.Step(3.5);
        f.Rpc(f.Owner, "RequestBlock", true);
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "Blocking weapon raises a guard");
        f.Step(0.4);
        // A guard only covers the front, and earlier attacks turned the actor around: face the blow again.
        f.Owner.Rotation = Quaternion.identity;
        f.Use(f.Owner); f.Game.Hurt(0, 100, f.Owner.Position + new Vector3(0, 0, 3), -1);
        // 坚韧 takes three percent off every blow a point, a guarded one too.
        int tough = f.Game.Attr(0);
        Check.Near(110 + 6 * tough - 12 * (1 - 0.03 * tough), f.Game.health[0], "Heavy shield guard leaves 12 percent of a blocked hit, less 坚韧's share");
        f.Step(0.6);
        f.Use(f.Owner); f.Game.Hurt(0, 40, f.Owner.Position + new Vector3(0, 0, -3), -1);
        Check.Near(110 + 6 * tough - (12 + 40) * (1 - 0.03 * tough), f.Game.health[0], "A blow from behind is not guarded by a shield");
        f.Rpc(f.Owner, "RequestBlock", false);

        // A floating shield stops a hit regardless of facing; three charges, then nothing.
        f.Game.weaponSlots[2] = 12; f.Game.shieldCharges[0] = 3;
        f.Step(0.6);
        f.Use(f.Owner); f.Game.Hurt(0, 40, f.Owner.Position + new Vector3(0, 0, -3), -1);
        Check.Near(110 + 6 * tough - (12 + 40) * (1 - 0.03 * tough), f.Game.health[0], "Floating shield negates a hit from behind");
        Check.Equal(2, f.Game.shieldCharges[0], "One charge spent");
        f.Game.weaponSlots[2] = 10; f.Game.shieldCharges[0] = 0;

        // Chapter 2 first clear supplies wind stone for a crystal recipe later.
        f.Action(f.Owner, 8); f.ReachForge(2);
        f.Action(f.Owner, 4, 2); f.Action(f.Owner, 3); f.SolvePuzzle(2); f.Action(f.Owner, 3);
        f.FightUntilStage(8); f.Action(f.Owner, 7); f.Action(f.Owner, 8);
        Check.Equal(17, f.Game.materials[1], "Chapter 2 first clear leaves 17 wind stone");
        f.Action(f.Owner, 23, 19);
        Check.True(!f.Game.HasWeapon(0, 19), "Chain shield still waits for an echo crystal");

        // Hard is a replay challenge: closed for uncleared chapters, richer drops and tougher numbers.
        int clears = f.Game.Progress(f.Game.clearMasks[0]);
        f.Action(f.Owner, 25, 2);
        Check.Equal(2, f.Game.difficulty, "Host selects hard");
        f.Action(f.Owner, 2, 3);
        Check.Equal(0, f.Game.stage, "Hard is closed for a chapter the party has not cleared");
        f.Action(f.Owner, 2, 1);
        Check.Equal(1, f.Game.stage, "Cleared chapter 1 can be replayed on hard");
        f.Action(f.Owner, 3);
        Check.Near((52 + 6) * f.Combat.speciesLife[f.Combat.SpeciesOf(0)] * 1.45, f.Game.enemyMaxHealth[0], "Hard scales enemy health by 1.45, the species' own life with it");
        f.Step(3.5);
        f.Game.invulnerableUntil[0] = 0; float beforeHard = f.Game.health[0];
        f.Use(f.Owner); f.Game.Hurt(0, 20, f.Owner.Position + new Vector3(0, 0, -4), -1);
        Check.Near(beforeHard - 26 * (1 - 0.03 * f.Game.Attr(0)), f.Game.health[0], "Hard scales damage taken by 1.3");
        f.FightUntilStage(4);
        Check.Equal(5 + 16, f.Game.materials[0], "Replay route drops 2 per already-credited enemy on hard");
        Check.Equal(3, f.Game.essence[0], "Replay elite drops 2 essence on hard");
        f.Action(f.Owner, 3); f.SolvePuzzle(1); f.Action(f.Owner, 3);
        f.FightUntilStage(8); f.Action(f.Owner, 7);
        Check.Equal(21 + 8, f.Game.materials[0], "Hard guardian drops 8 more");
        Check.Equal(4, f.Game.essence[0], "Hard guardian drops one essence");
        Check.Equal(2, f.Game.crystals[0], "Hard guardian drops two echo crystals");
        Check.Equal(clears, f.Game.Progress(f.Game.clearMasks[0]), "A replay does not change the clear mask");

        // The crystal recipe is now payable: 12 wind stone and 1 crystal, no essence.
        f.Action(f.Owner, 23, 19);
        Check.True(f.Game.HasWeapon(0, 19), "Chain shield crafted with an echo crystal");
        Check.Equal(5, f.Game.materials[1], "Crystal recipe consumes 12 wind stone");
        Check.Equal(1, f.Game.crystals[0], "One echo crystal spent");
        f.Action(f.Owner, 8);

        // Easy: gentler numbers, thinner drops, and no hard-mode gate.
        f.Action(f.Owner, 25, 0);
        f.Action(f.Owner, 2, 2);
        Check.Equal(2, f.Game.chapter, "Chapter 2 starts on easy");
        f.Action(f.Owner, 3);
        Check.Near((52 + 12) * f.Combat.speciesLife[f.Combat.SpeciesOf(0)] * 0.8, f.Game.enemyMaxHealth[0], "Easy scales enemy health by 0.8, the species' own life with it");
        f.Step(3.5);
        // The chapter's creatures may have reached the traveller where they stand; what is measured is the one blow below.
        f.Game.invulnerableUntil[0] = 0; float beforeEasy = f.Game.health[0];
        f.Use(f.Owner); f.Game.Hurt(0, 20, f.Owner.Position + new Vector3(0, 0, -4), -1);
        Check.Near(beforeEasy - 13 * (1 - 0.03 * f.Game.Attr(0)), f.Game.health[0], "Easy scales damage taken by 0.65");
        int before = f.Game.materials[1];
        f.FightUntilStage(4);
        Check.Equal(before + 8, f.Game.materials[1], "Replay route drops 1 per enemy on easy");
        Check.Equal(4 + 1, f.Game.essence[0], "Replay elite drops 1 essence on easy");

        // Records carry the new fields, version 1 records still join, and a crafted piece survives the round trip.
        f.Action(f.Owner, 8);
        string packed = f.Game.PackSlot(0);
        Check.Equal(31, packed.Split('|').Length, "Record keeps version 5 with 31 fields");
        Check.True(f.Clients[1].ValidRecord(packed), "Own packed record validates locally");
        VRCPlayerApi friend = f.AddActor(2, restore: false, join: false);
        PlayerData.Strings[(2, f.Clients[2].saveKey)] = packed;
        f.Restore(friend); f.Join(friend);
        int friendSlot = f.Slot(friend);
        Check.Equal(1, friendSlot, "Returning player rejoins from a version 2 record");
        Check.True(friendSlot >= 0 && f.Game.HasWeapon(friendSlot, 10) && f.Game.HasWeapon(friendSlot, 19), "Crafted equipment restored from the record");
        Check.True(friendSlot >= 0 && f.Game.crystals[friendSlot] == 1, "Echo crystals restored from the record");
        string legacy = "1|0|1|0|0|0|0|0|0|1|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0";
        VRCPlayerApi old = f.AddActor(3, restore: false, join: false);
        PlayerData.Strings[(3, f.Clients[3].saveKey)] = legacy;
        f.Restore(old); f.Join(old);
        int oldSlot = f.Slot(old);
        Check.True(oldSlot >= 0 && f.Game.HasWeapon(oldSlot, 1) && f.Game.weaponSlots[oldSlot * 3] == 1, "A version 1 record still joins with its forged sword");
        Check.True(oldSlot >= 0 && !f.Game.HasWeapon(oldSlot, 10), "A version 1 record owns no crafted equipment");
    }

    // A thing a press or a blow may take, as the generator builds one: an invisible trigger with the adapter on it, a
    // click zone; `strike` says whether a held blade strikes it (SLHWeapon.StrikeFromBlade).
    private static UnityEngine.Collider Volume(string name, int action, int argument, int chapter, Vector3 at, SLHPlayer me, RuntimeFixture f, bool strike, out SLHInteraction interaction)
    {
        var thing = new GameObject(name);
        UnityEngine.Collider collider = thing.AddComponent<UnityEngine.Collider>();
        collider.isTrigger = true;
        interaction = thing.AddComponent<SLHInteraction>();
        interaction.game = f.Game; interaction.player = me; interaction.action = action; interaction.argument = argument;
        interaction.chapter = chapter; interaction.clickZone = true; interaction.strike = strike; interaction.interactionRadius = 5f;
        thing.transform.position = at;
        collider.bounds = new UnityEngine.Bounds { center = at, size = Vector3.one * 2f };
        return collider;
    }

    // The blade laid as a test wants it, its guard and its tip where given, and its tip having come `travelled` metres
    // since the frame before, from behind it.
    private static void LayBlade(SLHWeapon weapon, Vector3 guard, Vector3 tip, float travelled)
    {
        weapon.transform.position = guard;
        weapon.bladeTip.position = tip;
        typeof(SLHWeapon).GetField("previousTip", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(weapon, tip + Vector3.back * travelled);
    }

    // What the world answers the blade: `collider` met by whatever stretch of it is asked about, or nothing. The
    // test may read back what was asked: each stretch, from where to where.
    private static void WorldAnswers(UnityEngine.Collider collider, float distance, System.Collections.Generic.List<Vector3> froms = null, System.Collections.Generic.List<Vector3> tos = null)
    {
        UnityEngine.Physics.OverlapResult = (from, to, radius) =>
        {
            if (froms != null) froms.Add(from);
            if (tos != null) tos.Add(to);
            return collider != null ? new[] { collider } : null;
        };
    }

    [Scenario("Striking with the blade: in VR what a held weapon touches at speed is pressed — a mechanism node, the anvil, the fire, a lamp, a cache — and nothing else is")]
    private static void BladeStrike()
    {
        // In a headset the traveller swings at a vine knot and nothing happens: a node was reached by pointing the
        // controller at it and pulling the trigger (2026-12-27, in a headset). Now the blade's blow is the press.
        var f = new RuntimeFixture(); f.StartSolo();
        f.Owner.inVR = true;
        SLHPlayer me = f.Clients[f.Owner.playerId];
        UnityEngine.AudioSource audio = Feedback(me);
        var weaponObject = new GameObject("The held weapon");
        VRC.SDK3.Components.VRCPickup pickup = weaponObject.AddComponent<VRC.SDK3.Components.VRCPickup>();
        SLHWeapon weapon = weaponObject.AddComponent<SLHWeapon>();
        weapon.player = me; weapon.pickup = pickup; me.weapon = weapon;
        weaponObject.AddComponent<UnityEngine.Collider>();
        weapon.bladeTip = new GameObject("Tip").transform; weapon.bladeTip.parent = weaponObject.transform;
        HeadlessWorld.Invoke(weapon, "Start");
        me.partyText = new GameObject("HUD party line").AddComponent<UnityEngine.UI.Text>();
        f.Summon(f.Owner, 0); f.Step(0.3);
        VRC_Pickup.PickupHand right = VRC_Pickup.PickupHand.Right, left = VRC_Pickup.PickupHand.Left;

        // The route as far as the forge, and the chapter's weapon forged: from here the first node pressed brings the
        // party on. The traveller stands a step from the first node, the blade reaching into it. A weapon comes to
        // float before its owner when it is called for, and is taken up by a hand: so here, after the fights.
        f.ReachForge(1);
        f.Action(f.Owner, 4, 1);
        f.Step(0.5);
        Check.Equal(4, f.Game.stage, "The party waits at the forge's stage until a node is pressed");
        SLHInteraction node;
        UnityEngine.Collider nodeCollider = Volume("PuzzleNode_0", 6, 0, 1, f.Game.NodePosition(0), me, f, true, out node);
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, 1.2f);
        Vector3 guard = f.Owner.Position + Vector3.up, tip = guard + Vector3.forward;
        pickup.IsHeld = true; weapon.OnPickup();

        // A cut: the tip came twelve centimetres this frame (six metres a second). It is the press of the node.
        WorldAnswers(nodeCollider, .4f);
        f.Step(0.02);
        LayBlade(weapon, guard, tip, .12f);
        int clicks = Heard(audio, "Click"), hits = Heard(audio, "Hit"), rights = Felt(f.Owner.playerId, right), lefts = Felt(f.Owner.playerId, left);
        weapon.StrikeFromBlade();
        Check.Equal(5, f.Game.stage, "A cut that meets the first node brings the party on, as a press does");
        Check.Equal(1, f.Game.puzzleStep, "And counts as the first of the mechanism");
        Check.Equal(1, f.Game.puzzleMask, "Its node is lit");
        Check.Equal("机关响应了。", f.Game.notice, "With the authority's own word for a node that answered");
        Check.Equal(clicks + 1, Heard(audio, "Click"), "The blow is the thing's own press: its click answers");
        Check.Equal(hits + 1, Heard(audio, "Hit"), "And the bite of a hit");
        Check.Equal(rights + 1, Felt(f.Owner.playerId, right), "Felt in the hand that holds the weapon");
        Check.Equal(lefts, Felt(f.Owner.playerId, left), "And not in the other");
        Check.Near(UnityEngine.Time.time, me.lastInteract, "The press is remembered, so the same instant is not also a swing");

        // One blow is one press: a blade that stays in the thing and shakes about strikes no more.
        f.Step(0.6);
        LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 1, Heard(audio, "Click"), "A blade that stays in the thing and shakes presses nothing more");
        Check.Equal(1, f.Game.puzzleStep, "And the mechanism is where it was");

        // Laid to rest on the thing, it presses nothing; and coming to rest arms it again, so the next cut presses.
        LayBlade(weapon, guard, tip, .01f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 1, Heard(audio, "Click"), "A blade laid to rest on the thing presses nothing");
        f.Step(0.5);
        LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 2, Heard(audio, "Click"), "Coming to rest on it arms the blade again: the next cut presses");
        Check.Equal("这里没有响应。换个节点试试。", f.Game.notice, "What the authority makes of a second blow on a node out of turn is its own, as of a second press");
        Check.Equal(1, f.Game.puzzleStep, "Nothing of the mechanism is undone by it");

        // Leaving the thing arms it too. Then a blade that moves, but slower than a cut, waits where it is, armed:
        // neither pressing nor forgetting; and a cut that follows presses.
        WorldAnswers(null, 0f);
        LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 2, Heard(audio, "Click"), "A blade in the air presses nothing");
        WorldAnswers(nodeCollider, .4f);
        f.Step(0.5);
        LayBlade(weapon, guard, tip, .04f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 2, Heard(audio, "Click"), "A blade that moves slower than a cut, four tenths of a metre a second, presses nothing");
        LayBlade(weapon, guard, tip, .061f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 3, Heard(audio, "Click"), "And still armed: the cut that follows, without leaving, presses");

        // The rays that were asked: one along the blade as it stands, from the guard to a little past the tip.
        var froms = new System.Collections.Generic.List<Vector3>(); var tos = new System.Collections.Generic.List<Vector3>();
        WorldAnswers(null, 0f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        WorldAnswers(nodeCollider, .4f, froms, tos);
        f.Step(0.5);
        LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(1, froms.Count, "With the thing under the blade as it stands, one stretch of it is asked about");
        Check.Position(guard, froms[0], "From the guard");
        Check.Position(tip, tos[0], "To the tip");
        Check.Equal(clicks + 4, Heard(audio, "Click"), "And it presses");

        // A cut that passes through between two frames: the blade as it stands has gone by the thing, but the way the
        // tip came since the frame before is asked too.
        WorldAnswers(null, 0f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        froms.Clear(); tos.Clear();
        // The tip came thirty centimetres: its way starts at tip − 0.3, which is past the guard by 0.7 m. Only that
        // stretch is answered: the blade as it stands has gone by the thing.
        UnityEngine.Physics.OverlapResult = (from, to, radius) =>
        {
            froms.Add(from); tos.Add(to);
            return from.z > guard.z + .5f ? new[] { nodeCollider } : null;
        };
        f.Step(0.5);
        LayBlade(weapon, guard, tip, .3f); weapon.StrikeFromBlade();
        Check.Equal(2, froms.Count, "Two stretches are asked about: the blade as it stands, then the way the tip came");
        Check.Position(tip, tos[0], "The blade's stretch ends at the tip");
        Check.Position(tip + Vector3.back * .3f, froms[1], "The way's stretch starts where the tip was");
        Check.Position(tip, tos[1], "And ends where it is");
        Check.Equal(clicks + 5, Heard(audio, "Click"), "A cut that passes through between two frames presses");

        // Of two things under the blade, the nearer is pressed. And a hit that names a collider already gone is passed over.
        // The traveller between the two nodes, within the four and a half metres the authority allows each.
        SLHInteraction second;
        UnityEngine.Collider secondCollider = Volume("PuzzleNode_1", 6, 1, 1, f.Game.NodePosition(1), me, f, true, out second);
        f.Owner.Position = (f.Game.NodePosition(0) + f.Game.NodePosition(1)) * .5f;
        // Both lie under the blade; the second's bounds hold the tip, the first's are a little off it.
        secondCollider.bounds = new UnityEngine.Bounds { center = tip, size = Vector3.one };
        UnityEngine.Physics.OverlapResult = (from, to, radius) => new[] { null, nodeCollider, secondCollider };
        f.Step(0.5);
        LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(2, f.Game.puzzleStep, "Of two things under the blade the nearer is pressed: the second node, in its turn");
        Check.Equal(6, f.Game.stage, "So the mechanism is done and the sanctuary opens");
        Check.Equal("近路和圣所已开启。", f.Game.notice, "With the authority's word for it");
        UnityEngine.Physics.OverlapResult = null;

        // It is the thing's own press, with every check a click has: from seven metres off, past the six the node's
        // press allows, the blade in the thing presses nothing. (The party is led to the sanctuary as the mechanism
        // is done, so the traveller is set down at that distance after, not before.)
        f.Step(0.5);
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, 7f);
        WorldAnswers(nodeCollider, .4f);
        LayBlade(weapon, f.Owner.Position + Vector3.up, f.Owner.Position + Vector3.up + Vector3.forward, .12f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 6, Heard(audio, "Click"), "Seven metres from the thing, the blade's blow is no press: the press's own reach holds");
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, 1.2f);
        WorldAnswers(null, 0f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, 1.2f);

        // Not in the hand, it is no blade: let go, the same cut presses nothing.
        weapon.OnDrop(); f.Step(0.5);
        WorldAnswers(nodeCollider, .4f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 6, Heard(audio, "Click"), "A weapon let go strikes nothing, wherever it lies");
        WorldAnswers(null, 0f); pickup.IsHeld = true; weapon.OnPickup(); f.Step(0.5);

        // Nor without a summoned weapon, nor downed, nor with the backpack open: the hand is choosing, not striking.
        // A weapon put away is let go too; the hand is forced onto it here, a state the runtime never makes by itself,
        // so that the guard on the summoned state is the one examined.
        f.Rpc(f.Owner, "RequestDismiss"); f.Step(0.3);
        Check.True(!f.Game.weaponOut[0], "The weapon is put away");
        pickup.IsHeld = true; weapon.OnPickup();
        WorldAnswers(nodeCollider, .4f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 6, Heard(audio, "Click"), "With no weapon out nothing is struck");
        // Out of the thing for a moment, the blade is armed again.
        WorldAnswers(null, 0f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        f.Summon(f.Owner, 0); f.Step(0.3);
        // Called for, the weapon comes to float before its owner: taken up again.
        pickup.IsHeld = true; weapon.OnPickup(); f.Step(0.3);
        f.Game.health[0] = 0; f.Step(0.5);
        WorldAnswers(nodeCollider, .4f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 6, Heard(audio, "Click"), "A downed traveller strikes nothing");
        // Out of the thing for a moment, the blade is armed again.
        WorldAnswers(null, 0f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        f.Game.health[0] = f.Game.MaxHealth(0); f.Step(0.5);
        SLHBackpack bag = Backpack(f, me); me.backpack = bag;
        typeof(SLHBackpack).GetField("open", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(bag, true);
        WorldAnswers(nodeCollider, .4f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(clicks + 6, Heard(audio, "Click"), "With the backpack open the blade presses nothing");
        typeof(SLHBackpack).GetField("open", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(bag, false);
        WorldAnswers(null, 0f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();

        // What is only words, a seat, a key, a card or a board is pressed, never struck: the blade through each presses nothing.
        int[] pressedOnly = { 3, 8, 22, 21, 31, 29, 25, 0, 2, 13 };
        f.Step(0.5);
        for (int i = 0; i < pressedOnly.Length; i++)
        {
            SLHInteraction words;
            UnityEngine.Collider wordsCollider = Volume("Pressed only " + pressedOnly[i], pressedOnly[i], 0, 1, f.Game.NodePosition(0), me, f, false, out words);
            WorldAnswers(wordsCollider, .3f);
            LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
            Check.Equal(clicks + 6, Heard(audio, "Click"), "The blade through a thing that is only pressed (action " + pressedOnly[i] + ") presses nothing");
            WorldAnswers(null, 0f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
            f.Step(0.4);
        }

        // A cache is struck open: the secret of the chapter, standing on its own anchor, within the five metres its press allows.
        SLHInteraction cache;
        UnityEngine.Collider cacheCollider = Volume("CollectCurrent", 17, 0, 1, f.Game.PuzzleNodePosition(6), me, f, true, out cache);
        f.Owner.Position = f.Game.PuzzleNodePosition(6) + new Vector3(0, 0, 1.2f);
        guard = f.Owner.Position + Vector3.up; tip = guard + Vector3.forward;
        // Frame by frame, as the runtime runs it: the weapon's own Update finds the blade in the thing and presses.
        WorldAnswers(cacheCollider, .4f);
        f.Step(0.02);
        LayBlade(weapon, guard, tip, .12f);
        HeadlessWorld.Invoke(weapon, "Update");
        Check.Equal(1, f.Game.collectibleMasks[0] & 1, "Frame by frame, the blade in the cache opens it");
        Check.Equal("守灯手记已记录。", f.Game.notice, "With the authority's word for a cache taken");
        Check.Equal(clicks + 7, Heard(audio, "Click"), "One press");
        HeadlessWorld.Invoke(weapon, "Update");
        Check.Equal(clicks + 7, Heard(audio, "Click"), "And the frame after, with the blade at rest in it, no second");

        // With the trigger held, for a cast: the blade still presses what it strikes. The trigger itself points at
        // nothing here: its press is no press.
        SLHInteraction echo;
        UnityEngine.Collider echoCollider = Volume("CollectReturn", 17, 1, 1, f.Game.PuzzleNodePosition(7), me, f, true, out echo);
        WorldAnswers(null, 0f);
        weapon.OnPickupUseDown();
        f.Step(0.5);
        f.Owner.Position = f.Game.PuzzleNodePosition(7) + new Vector3(0, 0, 1.2f);
        guard = f.Owner.Position + Vector3.up; tip = guard + Vector3.forward;
        WorldAnswers(echoCollider, .4f);
        LayBlade(weapon, guard, tip, .12f);
        HeadlessWorld.Invoke(weapon, "Update");
        Check.Equal("这处回响还锁着，需要 炉心锤 才能打开。", f.Game.notice, "With the trigger held the blade still presses: the old echo answers as a press does, and the authority says what it waits for");
        Check.Equal(clicks + 8, Heard(audio, "Click"), "One press");
        weapon.OnPickupUseUp();

        // On desktop the blade is a view model that follows the eye: nothing is struck frame by frame, whatever the hand is taken to hold.
        f.Owner.inVR = false;
        WorldAnswers(null, 0f); f.Step(0.5); LayBlade(weapon, guard, tip, .12f);
        f.Game.collectibleMasks[0] = 0;
        WorldAnswers(cacheCollider, .4f);
        HeadlessWorld.Invoke(weapon, "Update");
        Check.Equal(0, f.Game.collectibleMasks[0] & 1, "On desktop the view model strikes nothing");
        Check.True(me.partyText.text.Contains("左键 / J 攻击") && !me.partyText.text.Contains("攻击打着机关"), "And the HUD line names the keys, not the blade's press");
        f.Owner.inVR = true; f.Step(0.3);
        Check.True(me.partyText.text.Contains("刀刃碰到或攻击打着机关 · 铁砧 · 界灯 · 秘藏"), "In VR the HUD line says that the blade, or an attack, presses what it strikes");

        // Held in the left hand, the bite is felt in the left.
        pickup.currentHand = VRC_Pickup.PickupHand.Left; f.Step(0.5);
        WorldAnswers(null, 0f); LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        WorldAnswers(echoCollider, .4f); rights = Felt(f.Owner.playerId, right); lefts = Felt(f.Owner.playerId, left);
        LayBlade(weapon, guard, tip, .12f); weapon.StrikeFromBlade();
        Check.Equal(lefts + 1, Felt(f.Owner.playerId, left), "Held in the left hand, the blow is felt in the left");
        Check.Equal(rights, Felt(f.Owner.playerId, right), "And not in the right");
        pickup.currentHand = VRC_Pickup.PickupHand.Right;
        UnityEngine.Physics.OverlapResult = null;

        // The anvil and the fire: a blow on the anvil forges, a blow on the fire refines, as the words over them do.
        var g = new RuntimeFixture(); g.StartSolo();
        g.Owner.inVR = true;
        SLHPlayer mine = g.Clients[g.Owner.playerId];
        var anvilWeapon = new GameObject("The held weapon at the anvil");
        VRC.SDK3.Components.VRCPickup anvilPickup = anvilWeapon.AddComponent<VRC.SDK3.Components.VRCPickup>();
        SLHWeapon hammer = anvilWeapon.AddComponent<SLHWeapon>();
        hammer.player = mine; hammer.pickup = anvilPickup; mine.weapon = hammer;
        anvilWeapon.AddComponent<UnityEngine.Collider>();
        hammer.bladeTip = new GameObject("Tip").transform; hammer.bladeTip.parent = anvilWeapon.transform;
        HeadlessWorld.Invoke(hammer, "Start");
        g.ReachForge(1);
        g.Summon(g.Owner, 0); g.Step(0.3);
        anvilPickup.IsHeld = true; hammer.OnPickup();
        g.Step(0.5);
        Vector3 anvilGuard = g.Owner.Position + Vector3.up, anvilTip = anvilGuard + Vector3.forward;
        SLHInteraction anvil, fire;
        UnityEngine.Collider anvilCollider = Volume("ForgeWeapon", 4, 1, 0, g.Owner.Position, mine, g, true, out anvil);
        UnityEngine.Collider fireCollider = Volume("RefineWeapon", 5, 1, 0, g.Owner.Position, mine, g, true, out fire);
        UnityEngine.AudioSource anvilAudio = Feedback(mine);
        int forged = Heard(anvilAudio, "Click");
        WorldAnswers(fireCollider, .4f); LayBlade(hammer, anvilGuard, anvilTip, .12f); hammer.StrikeFromBlade();
        Check.True(!g.Game.HasWeapon(0, 1), "A blow on the fire forges nothing: it is the fire's, and waits for the lamp");
        Check.Equal(forged + 1, Heard(anvilAudio, "Click"), "But it is a press all the same");
        WorldAnswers(null, 0f); g.Step(0.5); LayBlade(hammer, anvilGuard, anvilTip, .12f); hammer.StrikeFromBlade();
        WorldAnswers(anvilCollider, .4f);
        LayBlade(hammer, anvilGuard, anvilTip, .12f); hammer.StrikeFromBlade();
        Check.True(g.Game.HasWeapon(0, 1), "A blow on the anvil forges the chapter's weapon, as its word does");
        Check.Equal("芽纹剑 已锻造。往下一间房走，去触发机关。", g.Game.notice, "With the forge's own word");
        UnityEngine.Physics.OverlapResult = null;
        // Forging puts the new weapon where the old one was: it comes to float before its owner, and is taken up again.
        g.Step(0.5);
        anvilPickup.IsHeld = true; hammer.OnPickup();
        // The lamp of the chapter lit for this traveller, and fibre enough on them: the fire's own conditions.
        g.Game.clearMasks[0] |= 1; g.Game.materials[0] += 20;
        WorldAnswers(null, 0f); LayBlade(hammer, anvilGuard, anvilTip, .12f); hammer.StrikeFromBlade();
        WorldAnswers(fireCollider, .4f);
        LayBlade(hammer, anvilGuard, anvilTip, .12f); hammer.StrikeFromBlade();
        Check.Equal("芽纹剑 已精炼。", g.Game.notice, "With the lamp lit, a blow on the fire refines it, as its word does");

        // The boundary lamp, once the guardian is quiet: a blow on it relights it.
        g.Game.stage = 8; g.Game.lampLit = false;
        SLHInteraction lamp;
        UnityEngine.Collider lampCollider = Volume("RepairBoundaryLamp", 7, 0, 1, g.Owner.Position, mine, g, true, out lamp);
        UnityEngine.Physics.OverlapResult = null;
        g.Step(0.5);
        anvilPickup.IsHeld = true; hammer.OnPickup();
        WorldAnswers(null, 0f); LayBlade(hammer, anvilGuard, anvilTip, .12f); hammer.StrikeFromBlade();
        WorldAnswers(lampCollider, .4f);
        LayBlade(hammer, anvilGuard, anvilTip, .12f); hammer.StrikeFromBlade();
        Check.True(g.Game.lampLit, "A blow on the boundary lamp relights it, as its word does");
        Check.True(g.Game.notice.StartsWith("界灯重燃。", StringComparison.Ordinal), "With the authority's own word");
        UnityEngine.Physics.OverlapResult = null;
    }

    // What the world answers a ray with: the thing `collider` met at `distance` metres, when the ray is long enough to
    // reach it, and `before` standing at `beforeDistance`, when it is given.
    private static void RayMeets(UnityEngine.Collider collider, float distance, UnityEngine.Collider before = null, float beforeDistance = 0f)
    {
        UnityEngine.Physics.RaycastAllResult = (origin, direction, reach) =>
        {
            var hits = new System.Collections.Generic.List<UnityEngine.RaycastHit>();
            if (before != null && reach >= beforeDistance) hits.Add(new UnityEngine.RaycastHit { collider = before, distance = beforeDistance, point = origin + direction * beforeDistance });
            if (collider != null && reach >= distance) hits.Add(new UnityEngine.RaycastHit { collider = collider, distance = distance, point = origin + direction * distance });
            return hits.ToArray();
        };
    }

    [Scenario("An attack meets what a blow presses: with a blade the swing strikes the thing within its reach, with a bow the shot strikes it where it lands; an enemy, a word, a button or a skill is answered as before")]
    private static void AttackMeets()
    {
        // A click on a vine knot pressed it without a swing when the eye was on it within four and a half metres, and
        // did nothing at all when the eye was a little off it; a bow could not shoot it from further off, for the
        // authority held every press to that reach (2026-12-27, in a headset). Now an attack meets what a blow presses:
        // a blade with its swing, a bow with its shot.
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        UnityEngine.AudioSource audio = Feedback(me);
        SLHCombatFX fx = SignatureKit(f); me.combatFX = fx;
        var weaponObject = new GameObject("The weapon");
        SLHWeapon weapon = weaponObject.AddComponent<SLHWeapon>();
        weapon.player = me; me.weapon = weapon;
        weapon.bladeTip = new GameObject("Tip").transform; weapon.bladeTip.parent = weaponObject.transform;
        HeadlessWorld.Invoke(weapon, "Start");
        f.ReachForge(1); f.Action(f.Owner, 4, 1); f.Step(0.5);
        SLHInteraction node;
        UnityEngine.Collider nodeCollider = Volume("PuzzleNode_0", 6, 0, 1, f.Game.NodePosition(0), me, f, true, out node);

        // Facing the first node from a step and a half off, the forged sword in hand: the eye's ray meets it.
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, 1.5f); f.Owner.Rotation = Quaternion.identity;
        RayMeets(nodeCollider, 1.5f);
        int clicks = Heard(audio, "Click"), hits = Heard(audio, "Hit"), swings = Heard(audio, "Swing");
        double attackBefore = f.Game.lastAttack[0];
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(5, f.Game.stage, "A click on a node within the sword's reach is an attack that strikes it: the party comes on");
        Check.Equal(1, f.Game.puzzleStep, "And the first of the mechanism is done");
        Check.Equal("机关响应了。", f.Game.notice, "With the authority's word");
        Check.Equal(swings + 1, Heard(audio, "Swing"), "The swing plays");
        Check.Equal(hits + 1, Heard(audio, "Hit"), "And the bite of the blow");
        Check.Equal(clicks + 1, Heard(audio, "Click"), "The press is the thing's own");
        Check.Near(attackBefore, f.Game.lastAttack[0], "Nothing is asked of the fight: no enemy was before the striker");
        Check.Near(UnityEngine.Time.time, me.lastInteract, "And it is remembered as a press");

        // The eye off it, the node still before the striker and within reach: the sword takes it as it takes an enemy.
        f.Step(0.5);
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(1.2f, 0, -1.2f);
        RayMeets(null, 0f);
        UnityEngine.Physics.OverlapSphereResult = (centre, radius) => new[] { nodeCollider };
        clicks = Heard(audio, "Click"); swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(clicks + 1, Heard(audio, "Click"), "A thing within reach and before the striker is struck, the eye off it");
        Check.Equal(swings + 1, Heard(audio, "Swing"), "With its swing");
        Check.Equal("这里没有响应。换个节点试试。", f.Game.notice, "And what the authority makes of a node out of turn is its own, as of a press");
        UnityEngine.Physics.OverlapSphereResult = null;

        // Four metres and a little off: beyond the sword's reach, within the press's own. The click presses it as a
        // button, as before, and does not swing.
        f.Step(0.5);
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, 4.3f);
        RayMeets(nodeCollider, 4.3f);
        clicks = Heard(audio, "Click"); swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(clicks + 1, Heard(audio, "Click"), "Beyond the sword's reach and within the press's, the click presses");
        Check.Equal(swings, Heard(audio, "Swing"), "And does not swing");

        // The bow in hand, the second node ten metres off under the eye: a shot is loosed at it, and presses it where
        // it lands.
        f.Game.weaponSlots[0] = 13; f.Step(0.5);
        SLHInteraction second;
        UnityEngine.Collider secondCollider = Volume("PuzzleNode_1", 6, 1, 1, f.Game.NodePosition(1), me, f, true, out second);
        f.Owner.Position = f.Game.NodePosition(1) + new Vector3(0, 0, -10f);
        RayMeets(secondCollider, 10f);
        clicks = Heard(audio, "Click"); hits = Heard(audio, "Hit"); swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(clicks, Heard(audio, "Click"), "A shot is loosed, and nothing is pressed before it lands");
        Check.Equal(swings + 1, Heard(audio, "Swing"), "With the air of the attack, as a shot at an enemy");
        int flying = ShotAt(fx);
        Check.True(flying >= 0 && fx.ShotFlying(flying), "The shot is on its way");
        Check.True(fx.ShotPress(flying) == second, "Carrying the thing it is to press");
        Check.Equal(SLHCombatFX.ShotArrow, fx.ShotKindOf(flying), "An arrow, from a bow");
        // A tenth of a second on its way: past the least time a shot takes, and short of the most, as its way is long.
        HeadlessWorld.Advance(.1f); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.ShotFlying(flying), "A tenth of a second on its way it is still flying");
        Check.Equal(clicks, Heard(audio, "Click"), "And nothing is pressed before it lands");
        HeadlessWorld.Advance(fx.shotMost + .1f); HeadlessWorld.Invoke(fx, "Update");
        Check.Equal(clicks + 1, Heard(audio, "Click"), "The shot presses the thing where it lands");
        Check.Equal(hits + 1, Heard(audio, "Hit"), "With the bite of the blow");
        Check.Equal(2, f.Game.puzzleStep, "Ten metres off: the second node in its turn, and the mechanism is done by a shot");
        Check.Equal(6, f.Game.stage, "The sanctuary opens");
        Check.Equal("近路和圣所已开启。", f.Game.notice, "With the authority's word");
        Check.True(fx.ShotPress(flying) == null, "And the shot carries nothing more");

        // Sixteen metres off: beyond the fifteen a shot presses, whatever the bow's range. The thing is not met, and
        // neither the press nor the authority will have it from there; from fourteen, both will.
        SLHInteraction cache;
        UnityEngine.Collider cacheCollider = Volume("CollectCurrent", 17, 0, 1, f.Game.PuzzleNodePosition(6), me, f, true, out cache);
        f.Step(0.3);
        f.Owner.Position = f.Game.PuzzleNodePosition(6) + new Vector3(0, 0, -16f);
        RayMeets(cacheCollider, 16f);
        clicks = Heard(audio, "Click");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(clicks, Heard(audio, "Click"), "Sixteen metres off the thing is not met: the attack is a shot at nothing");
        Check.Equal(0, f.Game.collectibleMasks[0], "And nothing is pressed");
        Check.True(Enumerable.Range(0, SLHCombatFX.ShotCount).All(place => fx.ShotPress(place) != cache), "And no shot is loosed at it: sixteen metres is past what a shot presses");
        me.Struck(cache, f.Owner.Position + Vector3.forward * 16f, true);
        Check.Equal(clicks, Heard(audio, "Click"), "Nor does a shot's blow from there reach it: the press of a shot is held to fifteen metres");
        f.Action(f.Owner, 17, 0, 1);
        Check.Equal(0, f.Game.collectibleMasks[0], "And the authority holds it to the same reach");
        f.Owner.Position = f.Game.PuzzleNodePosition(6) + new Vector3(0, 0, -14f);
        me.Struck(cache, f.Owner.Position + Vector3.forward * 14f, true);
        Check.Equal(1, f.Game.collectibleMasks[0] & 1, "Fourteen metres off, the press of a shot reaches it, and the authority agrees");

        // A wall before the thing takes the shot: nothing is struck.
        var wall = new GameObject("Wall"); UnityEngine.Collider wallCollider = wall.AddComponent<UnityEngine.Collider>();
        f.Step(0.3);
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, -8f);
        RayMeets(nodeCollider, 8f, wallCollider, 2f);
        clicks = Heard(audio, "Click"); swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(clicks, Heard(audio, "Click"), "With a wall before it the thing is not struck");
        Check.True(Enumerable.Range(0, SLHCombatFX.ShotCount).All(place => fx.ShotPress(place) != node), "And no shot is loosed at the thing: what the bow looses goes at nothing");
        Check.Equal(swings + 1, Heard(audio, "Swing"), "The click was an attack all the same: its air is heard");

        // A thing that is only pressed is pressed by the click as before, without a swing.
        SLHInteraction words;
        UnityEngine.Collider wordsCollider = Volume("Pressed only", 6, 0, 1, f.Game.NodePosition(0), me, f, false, out words);
        f.Step(0.3);
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, -1.5f);
        RayMeets(wordsCollider, 1.5f);
        clicks = Heard(audio, "Click"); swings = Heard(audio, "Swing");
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Equal(clicks + 1, Heard(audio, "Click"), "A thing that is only pressed is pressed by the click, as before");
        Check.Equal(swings, Heard(audio, "Swing"), "Without a swing");

        // A skill strikes nothing: it is for enemies.
        f.Step(0.5);
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, 1.5f);
        RayMeets(nodeCollider, 1.5f);
        clicks = Heard(audio, "Click");
        me.Attack(true);
        HeadlessWorld.Advance(1f); HeadlessWorld.Invoke(fx, "Update");
        Check.Equal(clicks, Heard(audio, "Click"), "A skill strikes nothing");
        Check.True(Enumerable.Range(0, SLHCombatFX.ShotCount).All(place => fx.ShotPress(place) != node), "And looses no shot at a thing");

        // The trigger of the weapon hand in VR: the same rule, read along the hand.
        f.Step(0.5);
        f.Owner.inVR = true;
        VRC.SDK3.Components.VRCPickup pickup = weaponObject.AddComponent<VRC.SDK3.Components.VRCPickup>();
        weapon.pickup = pickup; pickup.IsHeld = true;
        f.Game.weaponSlots[0] = 1; f.Step(0.5);
        SLHInteraction lamp;
        UnityEngine.Collider lampCollider = Volume("RepairBoundaryLamp", 7, 0, 1, f.Game.NodePosition(0), me, f, true, out lamp);
        f.Owner.Position = f.Game.NodePosition(0) + new Vector3(0, 0, -2f);
        f.Owner.SetTrackingData(VRCPlayerApi.TrackingDataType.RightHand, f.Owner.Position + Vector3.up, Quaternion.Euler(90f, 0f, 0f));
        RayMeets(lampCollider, 2f);
        clicks = Heard(audio, "Click"); swings = Heard(audio, "Swing");
        weapon.OnPickup(); weapon.OnPickupUseDown(); weapon.OnPickupUseUp();
        Check.Equal(clicks + 1, Heard(audio, "Click"), "The trigger of the weapon hand, pointing at a thing within reach, strikes it");
        Check.Equal(swings + 1, Heard(audio, "Swing"), "With its swing");
        f.Owner.ClearTrackingData(VRCPlayerApi.TrackingDataType.RightHand);

        // The J key strikes as the click does.
        f.Owner.inVR = false; f.Step(0.5);
        UnityEngine.Input.KeysDown.Add(UnityEngine.KeyCode.J);
        f.Step(0.05);
        Check.Equal(clicks + 2, Heard(audio, "Click"), "The J key strikes as the click does");
        UnityEngine.Physics.RaycastAllResult = null;

        // An enemy under the eye is struck before any thing, as before: in a fight the blow goes to the enemy, and the
        // thing beside it is left alone.
        var g = new RuntimeFixture(); g.StartSolo();
        SLHPlayer mine = g.Clients[g.Owner.playerId];
        UnityEngine.AudioSource audioG = Feedback(mine);
        g.Action(g.Owner, 2, 1); g.Action(g.Owner, 3); g.Step(0.2);
        g.Summon(g.Owner, 0); g.Step(0.3);
        int enemy = Array.FindIndex(g.Game.enemyActive, active => active);
        g.Owner.Position = g.Game.enemyPositions[enemy] + new Vector3(0, 0, 2); g.Owner.Rotation = Quaternion.Euler(0, 180, 0);
        SLHInteraction byTheEnemy;
        UnityEngine.Collider byCollider = Volume("Node by the enemy", 6, 0, 1, g.Game.enemyPositions[enemy], mine, g, true, out byTheEnemy);
        RayMeets(byCollider, 2f);
        float before = g.Game.enemyHealth[enemy]; int gClicks = Heard(audioG, "Click");
        mine.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        mine.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.True(g.Game.enemyHealth[enemy] < before, "An enemy under the eye is struck before any thing, as before");
        Check.Equal(gClicks, Heard(audioG, "Click"), "And the thing beside it is not pressed");
        Check.Equal(0, g.Game.puzzleStep, "Nor brought on");
        UnityEngine.Physics.RaycastAllResult = null;
    }

    [Scenario("Experience and levels: experience is won by the whole party at each kill, by the guardian's fall and by the lamp's first mending, saved in the record; the level raises the four attributes a point each, and is seen and heard")]
    private static void ExperienceAndLevels()
    {
        // The traveller who plays it asked for a way to grow with the road: experience, and a level that raises the
        // character's attributes (2026-12-27). The growth is automatic: no point is placed by hand.
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        UnityEngine.AudioSource audio = Feedback(me);
        SLHCombatFX fx = SignatureKit(f); me.combatFX = fx;
        SLHBackpack bag = Backpack(f, me); me.backpack = bag;
        me.hudText = HudLine(); me.xpFill = new GameObject("HudXpFill").AddComponent<UnityEngine.UI.Image>();
        me.partyText = HudLine();
        // The table: a level at a time, the first at nought and the last at its entry, and no level past it.
        Check.Equal(1, f.Game.Level(0), "A traveller begins at the first level");
        Check.Equal(2, f.Game.Level(100), "The second at a hundred");
        Check.Equal(2, f.Game.Level(239), "And not before the third's two hundred and forty");
        Check.Equal(3, f.Game.Level(240), "The third at two hundred and forty");
        Check.Equal(15, f.Game.Level(5400), "The last at five thousand four hundred");
        Check.Equal(15, f.Game.Level(999999), "And no level past the last, however much is won");
        Check.Equal(5400, f.Game.XpForLevel(16), "A level past the last asks what the last asks");
        Check.Equal(0, f.Game.Attr(0), "So a new traveller's attributes stand at nought");
        Check.Near(100, f.Game.MaxHealth(0), "Life 100 to begin with");
        Check.Near(100, f.Game.MaxFocus(0), "Focus 100 to begin with");
        Check.Equal("5|", f.Game.PackSlot(0).Substring(0, 2), "The record is version 5");
        Check.Equal(31, f.Game.PackSlot(0).Split('|').Length, "Of 31 fields");
        Check.Equal("0", f.Game.PackSlot(0).Split('|')[30], "With experience as its last field, nought to begin with");

        // The road: a guard's fall is worth 8 to every member of the party, downed or standing; to one who has left, nothing.
        VRCPlayerApi mate = f.AddActor(2);
        VRCPlayerApi gone = f.AddActor(3);
        int mateSlot = f.Slot(mate), goneSlot = f.Slot(gone);
        // One leaves while the party still stands in camp: mid-fight, leaving is refused.
        f.Action(gone, 1); f.Step(0.2);
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        f.Game.health[mateSlot] = 0;
        int first = Array.FindIndex(f.Game.enemyActive, active => active);
        f.Game.enemyHealth[first] = 1f; f.Attack(f.Owner, first);
        Check.Equal(8, f.Game.xp[0], "A guard's fall is worth 8 to the striker");
        Check.Equal(8, f.Game.xp[mateSlot], "And 8 to a mate who is down");
        Check.Equal(0, f.Game.xp[goneSlot], "And nothing to one who has left the party");
        f.Game.health[mateSlot] = f.Game.MaxHealth(mateSlot);
        f.FightUntilStage(4);
        Check.Equal(94, f.Game.xp[0], "Eight guards and the elite (30) are 94 on the road");
        Check.Equal(94, f.Game.xp[mateSlot], "To the mate as much");

        // The guardian's fall: 120 the first time that traveller's chapter is won, to those in at its beginning.
        f.Action(f.Owner, 4, 1); f.Action(mate, 4, 1); f.Step(0.5); f.Node(f.Owner, 0); f.Node(f.Owner, 1); f.Action(f.Owner, 3); f.Step(0.3);
        f.Game.enemyHealth[6] = 1f; f.Attack(f.Owner, 6);
        Check.Equal(8, f.Game.stage, "The guardian is quiet");
        Check.Equal(214, f.Game.xp[0], "Its fall is worth 120 the first time: 214");
        Check.Equal(214, f.Game.xp[mateSlot], "To the mate who was in at its beginning");
        // The lamp's first mending: 40.
        int levels = Heard(audio, "Level");
        f.Step(0.3);
        Check.Equal(levels + 1, Heard(audio, "Level"), "The second level was won at the guardian's fall: the chime is heard once");
        f.Action(f.Owner, 7);
        Check.Equal(254, f.Game.xp[0], "The lamp's first mending is worth 40: 254 for a chapter won");
        Check.Equal(1, f.Game.clearMasks[0] & 1, "With the chapter marked as won");
        // The third level at 240: seen and heard.
        f.Step(0.3);
        Check.Equal(levels + 2, Heard(audio, "Level"), "And the third at the lamp's: twice in a chapter");
        Check.Equal(2, f.Game.Attr(0), "The third level is two points of every attribute");
        Check.Near(100 + 10 + 12, f.Game.MaxHealth(0), "体魄: life 100, 10 for the chapter, and 6 a point");
        Check.Near(110, f.Game.MaxFocus(0), "专精: focus 100 and 5 a point");
        bag.RefreshReadout();
        Check.Equal("药 2　Lv 3", bag.readoutPotionText.text, "The readout names the level by the flask");
        Check.Near(14f / 180f, bag.readoutXpFill.fillAmount, "And its experience rule: 14 of the 180 the fourth level asks");
        f.Step(0.25);
        Check.True(me.hudText.text.Contains("Lv 3") && me.hudText.text.Contains("经验 +40"), "The HUD shows the level, and for a moment what was won: " + me.hudText.text);
        Check.Near(14f / 180f, me.xpFill.fillAmount, "And its experience rule");
        f.Step(2.6);
        Check.True(me.hudText.text.Contains("Lv 3") && me.hudText.text.Contains("经验 14 / 180"), "Then the experience towards the next: " + me.hudText.text);
        Check.True(me.hudText.text.Contains("</color> 122/122"), "With the life grown: " + me.hudText.text);
        // 专精 again: focus returns six percent faster a point.
        f.Game.focus[0] = 100; f.Game.lastSkill[0] = f.Game.Now() - 5; f.Step(0.5);
        Check.Near(100 + 5 * 1.12f, f.Game.focus[0], "Focus returns at 10 a second and six percent a point");
        // 坚韧: three percent off every blow a point.
        f.Game.invulnerableUntil[0] = 0; float before = f.Game.health[0];
        f.Use(f.Owner); f.Game.Hurt(0, 100, f.Owner.Position + new Vector3(0, 0, 3), -1);
        Check.Near(before - 94, f.Game.health[0], "坚韧: a blow of 100 lands 94 at two points");

        // The record: experience is the last field, saved with the rest.
        f.Action(f.Owner, 8); f.Accept(f.Owner); me.FlushSave();
        string saved = PlayerData.Strings[(1, me.saveKey)];
        Check.Equal("254", saved.Split('|')[30], "The record carries the experience");
        Check.Equal("5", saved.Split('|')[0], "In its fifth version");
        // The last level: no attribute rises past fourteen points, and the HUD says the level is full.
        f.Game.xp[0] = 6000; f.Step(0.3);
        Check.Equal(14, f.Game.Attr(0), "At the last level every attribute stands at fourteen points");
        Check.Near(100 + 10 + 84, f.Game.MaxHealth(0), "Life 194");
        Check.Near(170, f.Game.MaxFocus(0), "Focus 170");
        // The chime of the last level, and what was won said for a moment; then the level itself.
        f.Step(0.25);
        Check.True(me.hudText.text.Contains("Lv 15") && me.hudText.text.Contains("经验 +"), "On the way to the last level the win is said: " + me.hudText.text);
        f.Step(2.6);
        Check.True(me.hudText.text.Contains("Lv 15（满）"), "The HUD says the last level is won: " + me.hudText.text);
        Check.Near(1f, me.xpFill.fillAmount, "And its rule is full");
        f.Game.invulnerableUntil[0] = 0; before = f.Game.health[0];
        f.Use(f.Owner); f.Game.Hurt(0, 100, f.Owner.Position + new Vector3(0, 0, 3), -1);
        Check.Near(before - 58, f.Game.health[0], "坚韧 at fourteen points: a blow of 100 lands 58");

        // A chapter won again: the road and the elite again, the guardian 60, the lamp nothing.
        f.Game.xp[0] = 254; f.Step(0.3);
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        f.FightUntilStage(4); f.Action(f.Owner, 4, 1); f.Action(mate, 4, 1); f.Step(0.5); f.Node(f.Owner, 0); f.Node(f.Owner, 1); f.Action(f.Owner, 3); f.Step(0.3);
        f.Game.enemyHealth[6] = 1f; f.Attack(f.Owner, 6); f.Step(0.3);
        Check.Equal(254 + 94 + 60, f.Game.xp[0], "A chapter won again is worth the road, the elite and 60 for the guardian");
        f.Action(f.Owner, 7);
        Check.Equal(254 + 94 + 60, f.Game.xp[0], "And nothing for a lamp mended before");

        // 力量: four percent more of every blow a point, read off the same blow struck twice.
        var g = new RuntimeFixture(); g.StartSolo();
        g.Action(g.Owner, 2, 1); g.Action(g.Owner, 3); g.Step(0.2);
        g.Creature(0, 4, g.Game.ArenaPosition() + new Vector3(20f, 0f, 20f));
        float life = g.Game.enemyHealth[0];
        g.Strike(g.Owner, 0, true);
        float bare = life - g.Game.enemyHealth[0];
        g.Creature(0, 4, g.Game.ArenaPosition() + new Vector3(20f, 0f, 20f));
        g.Game.xp[0] = 254;
        life = g.Game.enemyHealth[0];
        g.Strike(g.Owner, 0, true);
        Check.Near(bare * 1.08f, life - g.Game.enemyHealth[0], "力量: the same blow at two points lands eight percent more");
        // The difficulty: easy is worth seven tenths of a win and hard half again, at the kill's credit.
        g.Game.difficulty = 2; g.Game.CreditKill(0, 1);
        Check.Equal(254 + 12, g.Game.xp[0], "On hard a guard's fall is worth 12");
        g.Game.difficulty = 0; g.Game.CreditKill(0, 1);
        Check.Equal(254 + 12 + 6, g.Game.xp[0], "And on easy 6");
        g.Game.difficulty = 1; g.Game.CreditKill(0, 256);
        Check.Equal(254 + 12 + 6 + 30, g.Game.xp[0], "And on normal the elite's 30");

        // A returning traveller comes back with it.
        var h = new RuntimeFixture();
        PlayerData.Strings[(1, h.Clients[1].saveKey)] = saved;
        h.Restore(h.Owner); h.Join(h.Owner); h.Step(0.3);
        Check.Equal(254, h.Game.xp[0], "A returning traveller comes back with the experience");
        Check.Equal(2, h.Game.Attr(0), "And the level read off it");
        Check.Near(122, h.Game.MaxHealth(0), "With the life it raised");
        Check.Equal(110, (int)h.Game.MaxFocus(0), "And the focus");
        // Older records still join, with no experience; one that claims more than a number holds is refused.
        Check.True(h.Clients[1].ValidRecord(Record4()), "A version 4 record is still valid");
        Check.True(h.Clients[1].ValidRecord(Record()), "And a version 1 record");
        Check.True(h.Clients[1].ValidRecord(Record5((30, 5400))), "A version 5 record with its experience");
        Check.True(!h.Clients[1].ValidRecord(Record5((30, 1000000))), "But not with more experience than a field holds");
        Check.Equal("5|", h.Clients[1].DefaultRecord().Substring(0, 2), "A fresh record is version 5");
        Check.Equal("0", h.Clients[1].DefaultRecord().Split('|')[30], "With no experience");
        VRCPlayerApi old = h.AddActor(2, restore: false, join: false);
        PlayerData.Strings[(2, h.Clients[2].saveKey)] = Record4();
        h.Restore(old); h.Join(old); h.Step(0.3);
        Check.Equal(0, h.Game.xp[h.Slot(old)], "One who returns from a version 4 record begins with no experience");
    }

    [Scenario("Summon: one weapon at a time, called for by its owner, and nothing struck until it is")]
    private static void SummonAndQuickBar()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        // Nothing is summoned on joining, and there is nothing to strike with.
        Check.True(!f.Game.weaponOut[0] && !f.Game.weaponHeld[0], "On joining no weapon is summoned");
        Check.Equal(-1, f.Game.WeaponInHand(0), "So nothing is in hand");
        VRCPlayerApi mate = f.AddActor(2);
        mate.Position = f.Game.ArenaPosition();
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        int target = Array.FindIndex(f.Game.enemyActive, active => active);
        f.Owner.Position = f.Game.enemyPositions[target] + new Vector3(0, 0, 2); f.Owner.Rotation = Quaternion.Euler(0, 180, 0);
        float before = f.Game.enemyHealth[target];
        f.Rpc(f.Owner, "RequestAttack", target, false);
        Check.Near(before, f.Game.enemyHealth[target], "Without a summoned weapon an attack request strikes nothing");
        Check.Near(0, f.Game.lastAttack[0], "And is not counted as a swing");
        // A quick slot is called through its own request: the weapon is out, not yet in a hand, and now the request strikes.
        f.Rpc(f.Owner, "RequestSummon", 1);
        Check.True(f.Game.weaponOut[0] && !f.Game.weaponHeld[0] && f.Game.selectedSlots[0] == 1, "Calling a quick slot brings its weapon out, not yet in a hand");
        Check.Equal(f.Game.weaponSlots[1], f.Game.WeaponInHand(0), "What is in hand is the weapon of the slot called");
        f.Rpc(f.Owner, "RequestAttack", target, false);
        Check.True(f.Game.enemyHealth[target] < before, "With the weapon out the same request lands");
        // One player keeps one weapon: calling another quick slot replaces it.
        f.Game.weaponSlots[2] = 5; f.Step(0.3);
        f.Rpc(f.Owner, "RequestSummon", 2);
        Check.Equal(5, f.Game.WeaponInHand(0), "The weapon out is the one in the slot called last");
        f.Rpc(f.Owner, "RequestDismiss");
        Check.True(!f.Game.weaponOut[0] && !f.Game.weaponHeld[0], "A weapon can be put away");
        // Where it is left is kept for the others, as long as it is near its owner; further away is not believed.
        f.Step(0.3);
        f.Rpc(f.Owner, "RequestSummon", 0);
        Vector3 leftAt = f.Owner.Position + new Vector3(1f, 1.2f, 0f);
        f.Rpc(f.Owner, "RequestWeaponRest", false, leftAt);
        Check.True(!f.Game.weaponHeld[0] && Vector3.Distance(leftAt, f.Game.weaponRest[0]) < .01f, "Where the weapon is left is kept, for the others to see");
        f.Step(0.3);
        f.Rpc(f.Owner, "RequestWeaponRest", true, Vector3.zero);
        Check.True(f.Game.weaponHeld[0], "Taking it up is kept too");
        f.Step(0.3);
        f.Rpc(f.Owner, "RequestWeaponRest", false, f.Owner.Position + new Vector3(40f, 0f, 0f));
        Check.True(Vector3.Distance(f.Game.weaponRest[0], f.Owner.Position) <= 1.01f, "A place far from its owner is not believed: it is shown near them instead");
        // Downed, a traveller cannot call a weapon; and there is no seventh quick slot.
        f.Game.weaponOut[0] = false; f.Game.health[0] = 0; f.Step(0.3);
        f.Rpc(f.Owner, "RequestSummon", 0);
        Check.True(!f.Game.weaponOut[0], "A downed traveller cannot call a weapon");
        f.Game.health[0] = f.Game.MaxHealth(0); f.Step(0.3);
        f.Rpc(f.Owner, "RequestSummon", 7);
        Check.True(!f.Game.weaponOut[0], "There is no seventh quick slot");
        // Another player's weapon is their own.
        f.Rpc(f.Owner, "RequestSummon", 0);
        Check.True(f.Game.weaponOut[0] && !f.Game.weaponOut[f.Slot(mate)], "One traveller's weapon is not another's");
        f.Step(0.3);
        f.Rpc(mate, "RequestSummon", 2);
        Check.True(f.Game.weaponOut[f.Slot(mate)] && f.Game.selectedSlots[f.Slot(mate)] == 2 && f.Game.selectedSlots[0] == 0, "Each calls their own slot");

        // The party moves on: a summoned weapon stays summoned, but comes to its owner again instead of staying where
        // it was left. In a fresh world, where the way is open.
        var g = new RuntimeFixture(); g.StartSolo();
        g.Summon(g.Owner, 0);
        g.Rpc(g.Owner, "RequestWeaponRest", false, g.Owner.Position + new Vector3(1f, 1.2f, 0f));
        Check.True(Vector3.Distance(g.Game.weaponRest[0], g.Owner.Position + new Vector3(1f, 1.2f, 0f)) < .01f, "The weapon is left somewhere in camp");
        g.Action(g.Owner, 2, 1); g.Step(0.3);
        Check.True(g.Game.weaponOut[0] && !g.Game.weaponHeld[0] && g.Game.weaponRest[0].sqrMagnitude < 0.0001f, "Travelling on, the weapon is summoned still and comes to hand again");
        // Leaving the party puts it away.
        g.Action(g.Owner, 1); g.Step(0.3);
        Check.True(!g.Game.weaponOut[0] && !g.Game.weaponHeld[0], "Leaving the party leaves no weapon out");
    }

    [Scenario("Stick gesture: the right stick held down calls the weapon and held up opens the backpack, and only in VR")]
    private static void StickGesture()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        SLHPlayer me = f.Clients[f.Owner.playerId];
        SLHBackpack bag = Backpack(f, me); me.backpack = bag;
        // On desktop the look events are the mouse: nothing comes of them, however long they last.
        f.Owner.inVR = false;
        me.InputLookVertical(-1f, new VRC.Udon.Common.UdonInputEventArgs(-1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(3);
        Check.True(!f.Game.weaponOut[0] && !bag.IsOpen(), "On desktop the look events are the mouse, and call nothing");
        // In VR. A look event comes only when the stick's value changes (VRChat's own ClientSim sends them so, and the
        // client likewise): a stick pushed to its stop and held still says nothing more for as long as it is held. It
        // used to be read as let go after a third of a second, so that no push ever lasted the two seconds: that is
        // why the gesture never worked in a headset.
        f.Owner.inVR = true;
        me.InputLookVertical(-1f, new VRC.Udon.Common.UdonInputEventArgs(-1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(1);
        me.InputLookVertical(0f, new VRC.Udon.Common.UdonInputEventArgs(0f, VRC.Udon.Common.HandType.RIGHT)); f.Step(0.1);
        Check.True(!f.Game.weaponOut[0], "A push held for a second is not long enough");
        me.InputLookVertical(-1f, new VRC.Udon.Common.UdonInputEventArgs(-1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(1.9);
        Check.True(!f.Game.weaponOut[0], "And not before two seconds");
        f.Step(0.3);
        Check.True(f.Game.weaponOut[0], "Pushed down and held still for two seconds, with no report after the first, the weapon is called");
        me.InputLookVertical(0f, new VRC.Udon.Common.UdonInputEventArgs(0f, VRC.Udon.Common.HandType.RIGHT)); f.Step(0.1);
        // A push that eases off without coming back to the middle is still held.
        me.InputLookVertical(1f, new VRC.Udon.Common.UdonInputEventArgs(1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(0.8);
        me.InputLookVertical(0.5f, new VRC.Udon.Common.UdonInputEventArgs(0.5f, VRC.Udon.Common.HandType.RIGHT)); f.Step(1.4);
        Check.True(bag.IsOpen(), "A push that eases off short of the middle is still held: the backpack opens");
        f.Step(2);
        Check.True(bag.IsOpen(), "Holding it up does not close it again: one push is one deed");
        me.InputLookVertical(0f, new VRC.Udon.Common.UdonInputEventArgs(0f, VRC.Udon.Common.HandType.RIGHT)); f.Step(0.1);
        // Let go and push up again: it closes.
        me.InputLookVertical(1f, new VRC.Udon.Common.UdonInputEventArgs(1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(2.3);
        Check.True(!bag.IsOpen(), "Pushed up again, it closes");
        me.InputLookVertical(0f, new VRC.Udon.Common.UdonInputEventArgs(0f, VRC.Udon.Common.HandType.RIGHT)); f.Step(0.1);
        // A push that turns round on its way is let go, not counted.
        me.InputLookVertical(1f, new VRC.Udon.Common.UdonInputEventArgs(1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(1.5);
        me.InputLookVertical(-1f, new VRC.Udon.Common.UdonInputEventArgs(-1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(1.5);
        Check.True(!bag.IsOpen(), "A push that turns round on its way does not open the backpack");
        me.InputLookVertical(0f, new VRC.Udon.Common.UdonInputEventArgs(0f, VRC.Udon.Common.HandType.RIGHT)); f.Step(0.1);
        // The left stick is for walking: it calls nothing.
        me.InputLookVertical(1f, new VRC.Udon.Common.UdonInputEventArgs(1f, VRC.Udon.Common.HandType.LEFT)); f.Step(3);
        Check.True(!bag.IsOpen(), "The left stick opens nothing");
        // A push followed by silence is held, as a stick held still is: it opens the backpack in its own two seconds.
        bag.Open(false);
        me.InputLookVertical(1f, new VRC.Udon.Common.UdonInputEventArgs(1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(2.3);
        Check.True(bag.IsOpen(), "A push whose reports then fall silent is held, and opens the backpack in its two seconds");
        // A stick let go without a word (a menu opened and let every input go, and no report said so) is given up after
        // a long silence, so that the next push is counted from its own start.
        f.Step(7);
        me.InputLookVertical(1f, new VRC.Udon.Common.UdonInputEventArgs(1f, VRC.Udon.Common.HandType.RIGHT)); f.Step(1);
        Check.True(bag.IsOpen(), "The next push is counted from its own start: a second of it does nothing");
        f.Step(1.3);
        Check.True(!bag.IsOpen(), "And closes the backpack in its own two seconds");

        // With the backpack open, the free hand's trigger presses the card it points at before it does anything else;
        // pointing at nothing, it raises the guard as always.
        bag.Open(true);
        UnityEngine.Collider cardCollider = bag.cards[0].gameObject.AddComponent<UnityEngine.Collider>();
        cardCollider.isTrigger = true;
        UnityEngine.Physics.RaycastResult = (origin, direction, reach) => new UnityEngine.RaycastHit { collider = cardCollider };
        float interact = me.lastInteract;
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        Check.True(me.lastInteract > interact && !(f.Game.blockUntil[0] > f.Game.Now()), "The free hand's trigger pressed the card and raised no guard");
        UnityEngine.Physics.RaycastResult = null;
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        f.Step(0.3);
        me.InputUse(true, new VRC.Udon.Common.UdonInputEventArgs(true, VRC.Udon.Common.HandType.LEFT));
        Check.True(f.Game.blockUntil[0] > f.Game.Now(), "Pointing at nothing, the same trigger raises the guard");
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        Check.Near(0, f.Game.blockUntil[0], "Letting the trigger go lowers it again");
        // While it is open nothing is struck; the hand is choosing.
        me.InputUse(false, new VRC.Udon.Common.UdonInputEventArgs(false, VRC.Udon.Common.HandType.LEFT));
        f.Step(0.3);
        f.Action(f.Owner, 11); f.Step(0.1);
        Check.Near(0, f.Game.lastAttack[0], "With the backpack open the attack key strikes nothing");
    }

    [Scenario("New skill rules: the sword's wave passes on, vines hold, the tide throws back and the hammer shakes the ground")]
    private static void NewSkillMechanics()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        f.Summon(f.Owner, 0);
        Vector3 centre = f.Game.EncounterPosition();
        f.Owner.Position = centre + new Vector3(0, 0, -3); f.Owner.Rotation = Quaternion.identity;
        f.Game.enemyActive[1] = true; f.Game.enemyActive[2] = true; f.Game.enemyActive[3] = true;
        for (int e = 0; e < 4; e++) { f.Game.enemyKinds[e] = 0; f.Game.enemySpecies[e] = 4; f.Game.enemyHealth[e] = f.Game.enemyMaxHealth[e] = 1000; f.Game.enemyCastEnds[e] = 0; f.Game.enemyNextAttacks[e] = 1e9; }
        // Held where they are laid, so that only the skill moves them; the vines below are the one test of walking.
        for (int e = 0; e < 4; e++) f.Game.enemyRootUntil[e] = f.Game.Now() + 100;
        // The traveller's sword: the wave passes through the enemy it struck and the two nearest behind it.
        f.Game.enemyPositions[0] = centre; f.Game.enemyPositions[1] = centre + new Vector3(.5f, 0, 2.5f);
        f.Game.enemyPositions[2] = centre + new Vector3(-1f, 0, 2.9f); f.Game.enemyPositions[3] = centre + new Vector3(0, 0, 6.5f);
        f.Game.enemyForwards[0] = Vector3.back;
        int serial = f.Game.castSerial[0];
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Near(988, f.Game.enemyHealth[0], "The enemy struck takes the wave in full");
        Check.Near(992.8f, f.Game.enemyHealth[1], "The first one behind it takes the wave's passing");
        Check.Near(992.8f, f.Game.enemyHealth[2], "So does the second");
        Check.Near(1000, f.Game.enemyHealth[3], "The third, further on, is out of the wave's reach");
        Check.Equal(serial + 1, f.Game.castSerial[0], "The cast is numbered, for everyone to draw");
        Check.Equal(0, f.Game.castWeapon[0], "With its weapon");
        Check.Equal(0, f.Game.castTarget[0], "Its target");
        Check.Equal(1 | 2 | 4, f.Game.castHits[0], "And every enemy it touched");
        Check.Position(f.Game.enemyPositions[0], f.Game.castPoint[0], "Where it landed");
        f.Step(1.3);
        // A wave off to the side reaches nobody behind its target.
        f.Game.enemyPositions[1] = centre + new Vector3(2.5f, 0, 2f);
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Near(992.8f, f.Game.enemyHealth[1], "An enemy standing well to the side of the line is not reached");
        Check.Near(985.6f, f.Game.enemyHealth[2], "The one on the line is reached again");
        f.Step(1.3);

        f.Game.focus[0] = 100;
        // The bud sword's vines: the guard held cannot walk for a second and a half, and walks again after.
        f.Game.unlockMasks[0] |= 1; f.Game.weaponSlots[0] = 1;
        f.Game.enemyActive[1] = f.Game.enemyActive[2] = f.Game.enemyActive[3] = false;
        f.Game.enemyPositions[0] = centre; f.Game.enemyNextAttacks[0] = 1e9;
        f.Game.enemyHealth[0] = 1000; f.Game.enemySlowUntil[0] = 0; f.Game.enemyRootUntil[0] = 0;
        f.Game.enemyPosture[0] = 0; f.Game.enemyBreakUntil[0] = 0;
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.True(f.Game.enemyRootUntil[0] > f.Game.Now() && f.Game.enemyRootUntil[0] <= f.Game.Now() + 1.5, "The enemy struck is held by vines for a second and a half");
        f.Step(1);
        Check.Near(0, Vector3.Distance(f.Game.enemyPositions[0], centre), "A held guard does not walk, though its target stands further off than it likes");
        f.Step(1.2);
        Check.True(Vector3.Distance(f.Game.enemyPositions[0], centre) > .3f, "Once the vines let go it walks again");
        f.Game.weaponSlots[0] = 0; f.Step(1.3);

        f.Game.focus[0] = 100;
        // The tide staff: everything gathered near the enemy struck is thrown back from it, but not the enemy itself.
        f.Game.weaponSlots[0] = 3;
        f.Game.enemyActive[1] = f.Game.enemyActive[2] = f.Game.enemyActive[3] = true;
        f.Game.enemyPositions[0] = centre; f.Game.enemyPositions[1] = centre + new Vector3(1f, 0, 0);
        f.Game.enemyPositions[2] = centre + new Vector3(-2f, 0, 1); f.Game.enemyPositions[3] = centre + new Vector3(3f, 0, 5);
        f.Game.enemyPosture[0] = 0; f.Game.enemyBreakUntil[0] = 0;
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Position(centre, f.Game.enemyPositions[0], "The enemy struck is not moved");
        Check.Position(centre + new Vector3(3f, 0, 0), f.Game.enemyPositions[1], "A guard beside it is thrown two metres away from it");
        Check.True(Vector3.Distance(f.Game.enemyPositions[2], f.Game.enemyPositions[0]) > 4.2f, "So is one further off, along the same way");
        Check.Position(centre + new Vector3(3f, 0, 5), f.Game.enemyPositions[3], "One beyond four metres is out of the burst");
        // At the edge of the ground a guard keeps to, the throw stops there.
        f.Game.enemyPositions[0] = centre + new Vector3(-9.5f, 0, 0); f.Game.enemyPositions[1] = centre + new Vector3(-10.6f, 0, 0);
        f.Game.enemyPosture[0] = 0; f.Game.enemyBreakUntil[0] = 0; f.Game.focus[0] = 100;
        f.Step(1.3);
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.True(Vector3.Distance(f.Game.enemyPositions[1], centre) < 12.5f, "A guard thrown towards the edge of its ground stops inside it");
        Check.True(Vector3.Distance(f.Game.enemyPositions[1], centre + new Vector3(-10.6f, 0, 0)) > 1f, "But it is thrown as far as the edge allows");
        // A guardian is too heavy to throw.
        f.Game.enemyPositions[0] = centre;
        f.Game.enemyActive[6] = true; f.Game.enemyKinds[6] = 4; f.Game.enemyPositions[6] = centre + new Vector3(1f, 0, 0);
        f.Game.enemyHealth[6] = f.Game.enemyMaxHealth[6] = 1000; f.Game.enemyNextAttacks[6] = 1e9;
        f.Game.enemyPosture[0] = 0; f.Game.enemyBreakUntil[0] = 0; f.Game.focus[0] = 100;
        f.Step(1.3);
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Position(centre + new Vector3(1f, 0, 0), f.Game.enemyPositions[6], "A guardian is too heavy for the tide to throw");
        f.Game.enemyActive[6] = false;
        f.Game.weaponSlots[0] = 0; f.Step(1.3);

        // The hammer: its blow breaks the ground, and the guards standing near the one it struck are shaken too.
        f.Game.unlockMasks[0] |= 1 << 3; f.Game.weaponSlots[0] = 4;
        f.Game.enemyPositions[0] = centre; f.Game.enemyPositions[1] = centre + new Vector3(2f, 0, 2f);
        f.Game.enemyPositions[2] = centre + new Vector3(0, 0, 2.9f); f.Game.enemyPositions[3] = centre + new Vector3(0, 0, 3.3f);
        for (int e = 0; e < 4; e++) { f.Game.enemyPosture[e] = 0; f.Game.enemyBreakUntil[e] = 0; }
        f.Game.focus[0] = 100;
        float[] before = new float[4]; for (int e = 0; e < 4; e++) before[e] = f.Game.enemyHealth[e];
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Near(52, before[0] - f.Game.enemyHealth[0], "The enemy struck takes the whole blow");
        Check.Near(26, before[1] - f.Game.enemyHealth[1], "A guard within three metres of it takes half");
        Check.Near(26, before[2] - f.Game.enemyHealth[2], "So does one just inside");
        Check.Near(0, before[3] - f.Game.enemyHealth[3], "One further away takes nothing");
    }

    [Scenario("Enemy charge: the strike carries the guard to where it aimed, and stops at walls and at the edge of its ground")]
    private static void EnemyLunge()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        VRCPlayerApi inLine = f.AddActor(2), beside = f.AddActor(3);
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.05);
        Vector3 centre = f.Game.EncounterPosition();
        inLine.Position = beside.Position = centre + new Vector3(0, 0, 40);
        int e = 0;
        // One melee guard in the middle of its ground, the owner straight in front of it, far enough to be charged.
        for (int other = 1; other < 7; other++) f.Game.enemyActive[other] = false;
        f.Game.enemyPositions[e] = centre; f.Game.enemyKinds[e] = 0; f.Game.enemySpecies[e] = 6; f.Game.enemyHealth[e] = f.Game.enemyMaxHealth[e] = 500;
        f.Game.enemyNextAttacks[e] = 0; f.Game.enemyCastEnds[e] = 0; f.Game.enemyLungeUntil[e] = 0;
        f.Owner.Position = centre + new Vector3(0, 0, 4);
        // The charge is told as long as the rush will be: past where its target stands, and no further than seven metres.
        int waited = 0;
        while (f.Game.enemyShapes[e] != 1 && waited++ < 40) f.Step(0.05);
        Check.Equal(1, f.Game.enemyShapes[e], "The guard charges");
        Vector3 origin = f.Game.enemyOrigins[e], direction = f.Game.enemyForwards[e];
        float told = Vector3.Distance(f.Game.enemyLungeTo[e], origin);
        float toTarget = Vector3.Distance(f.Game.enemyAims[e], origin);
        Check.Near((float)Math.Floor(Mathf.Min(toTarget + 1.2f, 7f) / 0.5f) * 0.5f, told, "The rush is told to just past where the target stands, in half-metre steps", .01f);
        Check.True(toTarget > 2f && told > 3f, "And it is a real rush");
        // Through the wind-up the guard stands where it is; the owner steps aside, out of the line.
        f.Owner.Position = origin + new Vector3(6f, 0, 0);
        f.Step(0.4);
        Check.Near(0, Vector3.Distance(f.Game.enemyPositions[e], origin), "Through the wind-up the guard does not move");
        // The blow is judged from where it stood, along the line it told; then it is carried to the mark.
        int lineSlot = f.Slot(inLine), besideSlot = f.Slot(beside);
        inLine.Position = origin + direction * 3; beside.Position = origin + direction * 3 + new Vector3(3f, 0, 0);
        f.Game.invulnerableUntil[lineSlot] = 0; f.Game.invulnerableUntil[besideSlot] = 0;
        waited = 0;
        while (!(f.Game.enemyLungeUntil[e] > 0) && waited++ < 40) f.Step(0.05);
        Check.True(f.Game.enemyLungeUntil[e] > 0, "The strike begins the rush");
        Check.True(Vector3.Distance(f.Game.enemyPositions[e], origin) < 2f, "It begins from where the guard stood");
        Check.True(f.Game.health[lineSlot] < f.Game.MaxHealth(lineSlot), "Someone standing in the line when it lands is hurt");
        Check.Near(f.Game.MaxHealth(besideSlot), f.Game.health[besideSlot], "Someone beside it is not");
        float travelled = 0; Vector3 last = f.Game.enemyPositions[e];
        while (f.Game.enemyLungeUntil[e] > 0 && waited++ < 80) { f.Step(0.02); travelled += Vector3.Distance(last, f.Game.enemyPositions[e]); last = f.Game.enemyPositions[e]; }
        Check.Near(0, Vector3.Distance(f.Game.enemyLungeTo[e], f.Game.enemyPositions[e]), "The guard arrives where the strike was aimed", .01f);
        Check.Near(told, travelled, "And it covered the whole way", .3f);
        // The ground it told is the ground it crossed: the warning line is as long as the rush.
        Check.Near(told, Vector3.Distance(f.Game.enemyLungeTo[e], f.Game.enemyOrigins[e]), "The line told and the rush are one length", .01f);
        inLine.Position = beside.Position = centre + new Vector3(0, 0, 40);

        // A guard charging outwards stops at the edge of the ground it keeps to.
        f.Step(1);
        f.Game.enemyActive[1] = true; f.Game.enemyKinds[1] = 0; f.Game.enemySpecies[1] = 6; f.Game.enemyPositions[1] = centre + new Vector3(-10f, 0, 0);
        f.Game.enemyNextAttacks[1] = 0; f.Game.enemyCastEnds[1] = 0;
        inLine.Position = centre + new Vector3(-14f, 0, 0);
        waited = 0;
        while (f.Game.enemyShapes[1] != 1 && waited++ < 40) f.Step(0.05);
        Check.Equal(1, f.Game.enemyShapes[1], "The guard charges towards the edge");
        f.Step(2);
        Check.True(Vector3.Distance(f.Game.enemyPositions[1], centre) < 12.5f, "The rush stops inside the edge of its ground");
        Check.True(Vector3.Distance(f.Game.enemyPositions[1], centre) > 11f, "But only there");
        f.Game.enemyActive[1] = false;

        // A wall stops it short.
        f.Step(1);
        f.Game.enemyPositions[e] = centre;
        inLine.Position = centre + new Vector3(0, 0, 40);
        f.Owner.Position = centre + new Vector3(0, 0, 4);
        // A wall across the way, three metres ahead of the guard. The owner, standing four metres ahead on the same
        // line, is still seen through it: the test names the wall by the probes the guard sends along its charge.
        UnityEngine.Physics.LinecastResult = (a, b) => b.z > centre.z + 2.8f && Mathf.Abs(b.z - (centre.z + 4f)) > 0.05f;
        f.Game.enemyNextAttacks[e] = 0;
        waited = 0;
        while (f.Game.enemyShapes[e] != 1 && waited++ < 40) f.Step(0.05);
        UnityEngine.Physics.LinecastResult = null;
        float walled = Vector3.Distance(f.Game.enemyLungeTo[e], f.Game.enemyOrigins[e]);
        Check.True(walled <= 3f && walled >= 1.5f, "A wall three metres ahead caps the rush before it: " + walled.ToString("0.0") + " m");
        // A guard broken while it is still winding up has its charge called off altogether.
        f.Step(2.5);
        UnityEngine.Physics.LinecastResult = null;
        f.Game.enemyPositions[e] = centre; f.Game.enemyNextAttacks[e] = 0;
        f.Owner.Position = centre + new Vector3(0, 0, 4);
        waited = 0;
        while (f.Game.enemyShapes[e] != 1 && waited++ < 40) f.Step(0.05);
        f.Step(1.0);
        f.Use(f.Owner); f.Combat.BreakEnemy(e, 3, f.Game.Now());
        f.Step(2);
        Check.Equal(0, f.Game.enemyShapes[e], "The charge is called off");
        Check.Near(0, Vector3.Distance(f.Game.enemyPositions[e], f.Game.enemyOrigins[e]), "A guard broken before its blow lands does not rush");
        f.Step(2.5);

        // A sweep steps in a short way, and a shot from a distance carries nobody.
        f.Game.enemyKinds[e] = 1; f.Game.enemySpecies[e] = 8; f.Game.enemyPositions[e] = centre + new Vector3(8f, 0, 0);
        f.Game.enemyNextAttacks[e] = 0; f.Game.enemyBreakUntil[e] = 0;
        inLine.Position = f.Game.enemyPositions[e] + new Vector3(2f, 0, 0);
        waited = 0;
        while (f.Game.enemyShapes[e] != 2 && waited++ < 60) f.Step(0.05);
        Check.Equal(2, f.Game.enemyShapes[e], "The shield-bearer sweeps");
        Check.Near(SLHCombat.StepReach, Vector3.Distance(f.Game.enemyLungeTo[e], f.Game.enemyOrigins[e]), "Its rush is a short step", .01f);
        Check.True(SLHCombat.StepReach <= 1.2f, "A step, and not a charge");
        f.Step(2.5);
        f.Game.enemyKinds[e] = 2; f.Game.enemySpecies[e] = 5; f.Game.enemyPositions[e] = centre + new Vector3(8f, 0, 0);
        f.Game.enemyNextAttacks[e] = 0; f.Game.enemyBreakUntil[e] = 0;
        waited = 0;
        while (f.Game.enemyShapes[e] != 3 && waited++ < 60) f.Step(0.05);
        Check.Equal(3, f.Game.enemyShapes[e], "The spore sac shoots");
        Check.Near(0, Vector3.Distance(f.Game.enemyLungeTo[e], f.Game.enemyOrigins[e]), "And is carried nowhere", .01f);
    }

    [Scenario("Vines stop a charge: a guard held while it winds up strikes nobody and moves nowhere, and starts nothing until let go")]
    private static void VinesStopCharge()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        VRCPlayerApi inLine = f.AddActor(2);
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.05);
        f.Summon(f.Owner, 0);
        Vector3 centre = f.Game.EncounterPosition();
        int e = 0;
        for (int other = 1; other < 7; other++) f.Game.enemyActive[other] = false;
        f.Game.enemyPositions[e] = centre; f.Game.enemyKinds[e] = 0; f.Game.enemySpecies[e] = 6; f.Game.enemyHealth[e] = f.Game.enemyMaxHealth[e] = 1000;
        f.Game.enemyPosture[e] = 0; f.Game.enemyBreakUntil[e] = 0; f.Game.enemyCastEnds[e] = 0; f.Game.enemyLungeUntil[e] = 0;
        f.Game.enemyNextAttacks[e] = 0;
        // The owner, with the bud sword, stands three metres in front of the guard: near enough to reach it, far enough
        // to be charged.
        f.Owner.Position = centre + new Vector3(0, 0, -3); f.Owner.Rotation = Quaternion.identity;
        int waited = 0;
        while (f.Game.enemyShapes[e] != 1 && waited++ < 40) f.Step(0.05);
        Check.Equal(1, f.Game.enemyShapes[e], "The guard winds up a charge at the owner");
        Vector3 origin = f.Game.enemyOrigins[e], direction = f.Game.enemyForwards[e];
        inLine.Position = origin + direction * 2;
        int lineSlot = f.Slot(inLine);
        f.Game.invulnerableUntil[lineSlot] = 0;
        float health = f.Game.health[lineSlot], own = f.Game.health[0];
        // The vines take the guard while it winds up, and the charge with them.
        f.Game.unlockMasks[0] |= 1; f.Game.weaponSlots[0] = 1; f.Game.focus[0] = 100; f.Game.enemyPosture[e] = 0;
        f.Rpc(f.Owner, "RequestAttack", e, true);
        Check.Equal(0, f.Game.enemyShapes[e], "The charge is called off at once");
        Check.Equal(0, f.Game.enemyCastEnds[e], "Nothing is left to run out");
        Check.Near(0, Vector3.Distance(f.Game.enemyLungeTo[e], f.Game.enemyPositions[e]), "And nowhere is left for it to rush to", .001f);
        Check.Equal(1, f.Game.enemyCancels[e], "And it is counted, so that no view draws a strike for it");
        f.Step(1);
        Check.Equal(0, f.Game.enemyShapes[e], "Held, it starts nothing new");
        f.Step(1.2);
        Check.Equal(0, f.Game.enemyShapes[e], "Nor the instant the vines let go");
        Check.Near(health, f.Game.health[lineSlot], "Nobody in the line of the charge is hurt");
        Check.Near(own, f.Game.health[0], "Nor the owner");
        Check.Near(0, Vector3.Distance(f.Game.enemyPositions[e], origin), "And the guard has not moved", .01f);

        // Let go, it charges again; the vines take it part of the way through its rush, and it stops where it is.
        waited = 0;
        while (f.Game.enemyShapes[e] != 1 && waited++ < 60) f.Step(0.05);
        Check.Equal(1, f.Game.enemyShapes[e], "Let go, it charges again");
        f.Owner.Position = origin + direction * 3 + new Vector3(6f, 0, 0); inLine.Position = centre + new Vector3(0, 0, 40);
        waited = 0;
        while (!(f.Game.enemyLungeUntil[e] > 0) && waited++ < 80) f.Step(0.05);
        Check.True(f.Game.enemyLungeUntil[e] > 0, "The rush begins");
        f.Step(0.1);
        float gone = Vector3.Distance(origin, f.Game.enemyPositions[e]);
        Check.True(gone > .5f && gone < 5f, "And gets part of the way: " + gone.ToString("0.00") + " m");
        f.Combat.HoldEnemy(e, 1.5, f.Game.Now());
        f.Step(0.4);
        Check.Near(0, Vector3.Distance(f.Game.enemyPositions[e], origin) - gone, "The vines stop it where it had got to", .01f);
        Check.Equal(0, f.Game.enemyLungeUntil[e], "The rush is over");
        Check.Equal(2, f.Game.enemyCancels[e], "And the stop is counted too, so that the views stop with it");

        // A guardian is too heavy for the vines: it is slowed, not held, and its cast runs on.
        f.Game.enemyActive[6] = true; f.Game.enemyKinds[6] = 4; f.Game.enemyHealth[6] = f.Game.enemyMaxHealth[6] = 1000;
        f.Game.enemyPositions[6] = centre + new Vector3(20, 0, 0); f.Game.enemyCastEnds[6] = f.Game.Now() + 1; f.Game.enemyShapes[6] = 1;
        double root = f.Game.enemyRootUntil[6]; int cancels = f.Game.enemyCancels[6];
        f.Combat.HoldEnemy(6, 1.5, f.Game.Now());
        Check.True(f.Game.enemyRootUntil[6] == root, "A guardian is not held");
        Check.Equal(1, f.Game.enemyShapes[6], "Its cast runs on");
        Check.Equal(cancels, f.Game.enemyCancels[6], "And nothing of it is called off");
        Check.True(f.Game.enemySlowUntil[6] > f.Game.Now(), "It is only slowed");
        f.Game.enemyActive[6] = false;
    }

    // A guardian awake in its arena in the chapter given, as the seventh stage has it.
    private static void Guardian(RuntimeFixture f, int chapter)
    {
        // Every lamp lit for everyone in the party: a later chapter is entered only as far as the least of them has come.
        for (int s = 0; s < 4; s++) { f.Game.clearMasks[s] = 127; f.Game.unlockMasks[s] = 127; }
        f.Action(f.Owner, 2, chapter); f.Action(f.Owner, 3); f.Step(0.05);
        Check.Equal(chapter, f.Game.chapter, "The guardian's chapter is entered: " + chapter);
        // The seventh stage, with its guardian begun as the authority begins it.
        f.Game.stage = 7;
        f.Combat.BeginBoss();
        f.Game.enemyNextAttacks[6] = 0;
        f.Owner.Position = f.Game.ArenaPosition() + new Vector3(0, 0, 8);
    }

    [Scenario("Creatures of the first two chapters: each species its own blows, its pace and its one rule, from the puppet's slow sweep to the captain's open back")]
    private static void CreaturesOneAndTwo()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.05);
        f.Summon(f.Owner, 0);
        Vector3 centre = f.Game.EncounterPosition();
        float told = f.Game.TelegraphScale();
        int e = 0;

        // 枝偶, the puppet: its arm goes up for nine tenths of a second before the sweep, and then it rests.
        f.Creature(e, 4, centre); f.Owner.Position = centre + new Vector3(0, 0, 4);
        Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0), "The puppet begins a blow");
        Check.Equal(2, f.Game.enemyShapes[e], "The puppet sweeps");
        Check.Near(.9f * told, f.Game.enemyCastEnds[e] - f.Game.Now(), "Its arm is up for nine tenths of a second", .07f);

        // 孢囊, the spore sac: three shots in a row, a second in the telling of each and half a second between, from
        // its own place, and then two and a half seconds of rest.
        f.Creature(e, 5, centre); f.Owner.Position = centre + new Vector3(0, 0, 6);
        Vector3 place = f.Game.enemyPositions[e];
        int serial = f.Game.enemyCastSerials[e];
        double[] begun = new double[4]; int wrong = 0, waited = 0;
        while (f.Game.enemyCastSerials[e] - serial < 3 && waited++ < 200)
        {
            f.Step(0.05);
            int count = f.Game.enemyCastSerials[e] - serial;
            if (count >= 1 && count <= 3 && begun[count] == 0) begun[count] = f.Game.Now();
            if (f.Game.enemyShapes[e] != 0 && f.Game.enemyShapes[e] != 3) wrong++;
        }
        Check.Equal(serial + 3, f.Game.enemyCastSerials[e], "The sac throws three shots in a row");
        Check.Equal(0, wrong, "And each is a shot");
        Check.Near(0, Vector3.Distance(place, f.Game.enemyPositions[e]), "And it never leaves its place", .01f);
        Check.Near(1.5f * told, begun[2] - begun[1], "The second comes a second and a half after the first", .25f);
        Check.Near(1.5f * told, begun[3] - begun[2], "And the third as much again", .25f);
        f.Step((1f + 2.2f) * told);
        Check.Equal(serial + 3, f.Game.enemyCastSerials[e], "After the third it rests");
        f.Step(.8f);
        Check.Equal(serial + 4, f.Game.enemyCastSerials[e], "And only then throws again");

        // 苔甲兽, the beast in a shell: its front turns a blow to a third, its back takes it whole, and it comes round
        // slowly to whoever has crossed behind it.
        f.Creature(e, 6, centre); f.Game.enemyNextAttacks[e] = 1e9;
        f.Strike(f.Owner, e, false);
        Check.Near(14f * .3f, 500f - f.Game.enemyHealth[e], "A blow from before it is turned to a third", .01f);
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, true);
        Check.Near(14f * 1.3f, 500f - f.Game.enemyHealth[e], "A blow from behind it is taken whole", .01f);
        f.Game.enemyForwards[e] = Vector3.forward; f.Game.enemyHealth[e] = 500f;
        f.Owner.Position = f.Game.enemyPositions[e] - Vector3.forward * 10f;
        f.Step(0.5);
        float turned = Vector3.Angle(Vector3.forward, f.Game.enemyForwards[e]);
        Check.True(turned > 55f && turned < 85f, "In half a second it has come round by about seventy degrees, no faster: " + turned.ToString("0"));
        f.Step(1.2);
        Check.True(Vector3.Angle(f.Game.enemyForwards[e], f.Owner.Position - f.Game.enemyPositions[e]) < 5f, "And in another second it faces whoever stands behind it");
        // Crossed behind twice in three seconds, it whips its tail over the ground behind it, and nowhere else.
        f.Creature(e, 6, centre); f.Game.enemyNextAttacks[e] = f.Game.Now() - 1;
        f.Strike(f.Owner, e, true);
        Check.Equal(0, f.Game.enemyShapes[e], "Crossed behind once, it does not whip yet");
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, true);
        Check.Equal(SLHCombat.Tail, f.Game.enemyShapes[e], "Crossed behind twice, it whips its tail");
        // The ground it tells is the ground behind it, two metres back and no further than four, and none before it.
        Vector3 back = f.Game.enemyOrigins[e], facing = f.Game.enemyForwards[e]; Vector3 aim = f.Game.enemyAims[e];
        float reach = f.Game.enemyMeasure[e];
        Check.True(f.Combat.InHazard(back - facing * 2f, SLHCombat.Tail, back, aim, facing, 0f, -1, reach), "Two metres behind it is struck");
        Check.True(!f.Combat.InHazard(back - facing * (reach + 1f), SLHCombat.Tail, back, aim, facing, 0f, -1, reach), "Beyond its reach is not");
        Check.True(!f.Combat.InHazard(back + facing * 3f, SLHCombat.Tail, back, aim, facing, 0f, -1, reach), "Nor three metres before it");
        f.Game.invulnerableUntil[0] = 0;
        float own = f.Game.health[0];
        Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 2), "The whip lands");
        Check.True(own - f.Game.health[0] > 5f, "Whoever crossed behind it, and stands there, is struck: " + (own - f.Game.health[0]).ToString("0.0"));

        // 树壳守卫, the tree-shell guard: a bash with its shield, then a sweep of its arm; and a blow stood with a
        // guard up opens its belly to whoever stood it, for four seconds.
        f.Creature(e, 7, centre); f.Owner.Position = centre + new Vector3(0, 0, 5);
        Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 3), "The tree-shell guard begins a blow");
        Check.Equal(1, f.Game.enemyShapes[e], "It bashes with its shield first");
        f.Owner.Position = f.Game.enemyOrigins[e] + new Vector3(6f, 0, 6f);
        Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "The bash lands");
        Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 3), "It begins its second blow");
        Check.Equal(2, f.Game.enemyShapes[e], "And then sweeps with its arm");
        f.Game.enemyCastEnds[e] = 0; f.Game.enemyShapes[e] = 0; f.Game.enemyNextAttacks[e] = 1e9;
        f.Strike(f.Owner, e, false);
        float life = f.Game.enemyHealth[e];
        f.Game.blockUntil[0] = f.Game.Now() + 2;
        f.Game.Hurt(0, 20f, f.Game.enemyPositions[e], e);
        Check.Equal(5, f.Game.enemyStance[e], "A blow of it stood with a guard up opens its belly");
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, false);
        Check.Near(14f * 2f, life - f.Game.enemyHealth[e], "And while its belly is open it takes double", .01f);
        f.Step(4.2);
        Check.Equal(0, f.Game.enemyStance[e], "Four seconds, and its belly is closed again");
        life = f.Game.enemyHealth[e];
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, false);
        Check.Near(14f, life - f.Game.enemyHealth[e], "And it takes a blow as any other does", .01f);

        // 碎石矿偶, the shield-bearer: its shield is up as it walks, down while it blows and in the moment after.
        f.Creature(e, 8, centre); f.Game.enemyNextAttacks[e] = 1e9; f.Game.lastAttack[0] = -1e9;
        f.Step(0.2);
        Check.Equal(2, f.Game.enemyStance[e], "The shield-bearer walks with its shield up");
        f.Strike(f.Owner, e, false);
        Check.Near(14f * .15f, 500f - f.Game.enemyHealth[e], "A blow from before its shield gets through a seventh", .01f);
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, true);
        Check.Near(14f * 1.15f, 500f - f.Game.enemyHealth[e], "A blow from behind it is taken whole", .01f);
        float before = f.Game.enemyHealth[e];
        f.Game.enemyNextAttacks[e] = 0;
        Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 3), "It begins to sweep");
        Check.Equal(2, f.Game.enemyShapes[e], "With a sweep");
        Check.Equal(0, f.Game.enemyStance[e], "And its shield down for it");
        f.Strike(f.Owner, e, false);
        Check.Near(14f, before - f.Game.enemyHealth[e], "Mid-blow, a blow from before it lands whole", .01f);
        Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "The sweep lands");
        Check.Equal(0, f.Game.enemyStance[e], "Its shield stays down a moment after the blow");
        before = f.Game.enemyHealth[e];
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, false);
        Check.Near(14f, before - f.Game.enemyHealth[e], "And in that moment a blow lands whole", .01f);
        f.Step(0.8);
        Check.Equal(2, f.Game.enemyStance[e], "Then the shield is up again");

        // 风翼哨鸟, the sentinel bird: it keeps its perch, and struck takes another; three thrusts, then a dive; after
        // the dive it is on the ground for two and a half seconds.
        f.Creature(e, 9, centre + new Vector3(3f, 0, 0)); f.Game.enemyNextAttacks[e] = 1e9;
        f.Owner.Position = centre + new Vector3(0, 0, 6);
        place = f.Game.enemyPositions[e];
        f.Step(1.5);
        Check.Near(0, Vector3.Distance(place, f.Game.enemyPositions[e]), "The sentinel bird keeps its perch", .01f);
        f.Strike(f.Owner, e, false);
        Check.True(Vector3.Distance(place, f.Game.enemyPositions[e]) > 1f, "Struck, it takes another perch");
        f.Game.enemyHealth[e] = 500f; f.Game.health[0] = f.Game.MaxHealth(0);
        f.Owner.Position = f.Game.enemyPositions[e] + new Vector3(0, 0, 6);
        f.Game.enemyNextAttacks[e] = 0;
        serial = f.Game.enemyCastSerials[e];
        int[] thrown = new int[5]; int blows = 0;
        waited = 0;
        while (blows < 4 && waited++ < 240)
        {
            f.Step(0.05);
            if (f.Game.enemyCastSerials[e] - serial > blows && f.Game.enemyShapes[e] != 0) thrown[blows++] = f.Game.enemyShapes[e];
        }
        Check.Equal(4, blows, "The bird throws four blows in a row: " + string.Join(",", thrown));
        Check.Equal(8, thrown[0], "A thrust");
        Check.Equal(8, thrown[1], "A thrust");
        Check.Equal(8, thrown[2], "A thrust");
        Check.Equal(1, thrown[3], "And a dive");
        Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "The dive lands");
        Check.Equal(6, f.Game.enemyStance[e], "And the bird is on the ground");
        place = f.Game.enemyPositions[e];
        f.Strike(f.Owner, e, false);
        Check.Near(0, Vector3.Distance(place, f.Game.enemyPositions[e]), "Struck on the ground, it stays on the ground", .01f);
        Check.True(f.Wait(() => f.Game.enemyStance[e] == 0, 4), "Two and a half seconds, and it is off the ground again");

        // 采石偶, the thrower: it backs off from whoever comes within seven metres, closes on whoever stands beyond
        // twelve, and holds its range between; after its throw it stands spent for two seconds, its back open.
        f.Creature(e, 10, centre); f.Game.enemyNextAttacks[e] = 1e9;
        f.Owner.Position = f.Game.enemyPositions[e] + new Vector3(0, 0, 4);
        f.Step(1);
        Check.True(Vector3.Distance(f.Owner.Position, f.Game.enemyPositions[e]) > 5f, "Too close, it backs away");
        f.Owner.Position = f.Game.enemyPositions[e] + new Vector3(0, 0, 15);
        f.Step(1);
        Check.True(Vector3.Distance(f.Owner.Position, f.Game.enemyPositions[e]) < 14f, "Too far, it closes");
        f.Owner.Position = f.Game.enemyPositions[e] + new Vector3(0, 0, 9);
        place = f.Game.enemyPositions[e];
        f.Step(1);
        Check.Near(0, Vector3.Distance(place, f.Game.enemyPositions[e]), "At nine metres it holds its ground", .01f);
        f.Game.enemyNextAttacks[e] = 0;
        Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 3), "It begins a throw");
        Check.Equal(3, f.Game.enemyShapes[e], "A throw");
        Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "The throw lands");
        Check.Equal(4, f.Game.enemyStance[e], "And it stands spent");
        before = f.Game.enemyHealth[e];
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, true);
        Check.Near(14f * 1.5f, before - f.Game.enemyHealth[e], "Spent, its back takes half as much again", .01f);
        f.Step(2.2);
        Check.Equal(0, f.Game.enemyStance[e], "Two seconds, and it is itself again");

        // 巡矿卫长, the captain of the quarry: its front turns a blow to a third; after its sweep its back is open
        // for two and a half seconds.
        f.Creature(e, 11, centre); f.Game.enemyNextAttacks[e] = 1e9;
        f.Strike(f.Owner, e, false);
        Check.Near(14f * .3f, 500f - f.Game.enemyHealth[e], "A blow from before the captain is turned to a third", .01f);
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, true);
        Check.Near(14f * 1.3f, 500f - f.Game.enemyHealth[e], "A blow from behind it is taken whole", .01f);
        f.Game.enemyNextAttacks[e] = 0;
        Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 3), "It begins a sweep");
        Check.Equal(2, f.Game.enemyShapes[e], "A sweep");
        Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "The sweep lands");
        Check.Equal(4, f.Game.enemyStance[e], "And its back is open");
        before = f.Game.enemyHealth[e];
        f.Game.lastAttack[0] = -1e9;
        f.Strike(f.Owner, e, true);
        Check.Near(14f * 2.5f, before - f.Game.enemyHealth[e], "While it is, a blow from behind takes two and a half times", .01f);
    }

    [Scenario("The stag and the griffin: their own blows in turn — the charge, the sweep of horns and the stamp that shakes the ground about the stag, and the charge twice over below half its life; the griffin's dives and its blades of wind in three lanes with a gap to stand in, and its false dive")]
    private static void StagAndGriffin()
    {
        // 鹿王, the stag.
        var f = new RuntimeFixture(); f.StartSolo();
        Guardian(f, 1);
        Check.True(f.Wait(() => f.Game.enemyShapes[6] != 0, 4), "The stag begins a blow");
        Check.Equal(1, f.Game.enemyShapes[6], "It charges first");
        Vector3 origin = f.Game.enemyOrigins[6], line = f.Game.enemyForwards[6];
        f.Owner.Position = origin + new Vector3(line.z, 0, -line.x) * 6;
        Check.True(f.Wait(() => f.Game.enemyShapes[6] == 0, 3), "The charge lands");
        Check.True(f.Wait(() => f.Game.enemyShapes[6] != 0, 4), "It begins its second blow");
        Check.Equal(2, f.Game.enemyShapes[6], "Then sweeps with its horns");
        f.Owner.Position = f.Game.enemyOrigins[6] - f.Game.enemyForwards[6] * 6;
        Check.True(f.Wait(() => f.Game.enemyShapes[6] == 0, 3), "The sweep lands");
        Check.True(f.Wait(() => f.Game.enemyShapes[6] != 0, 4), "It begins its third blow");
        Check.Equal(SLHCombat.Burst, f.Game.enemyShapes[6], "And then stamps");
        Check.Near(4.5f, f.Game.enemyMeasure[6], "The stamp shakes the ground four and a half metres about it", .01f);
        origin = f.Game.enemyOrigins[6];
        Vector3 horns = f.Game.enemyForwards[6];
        Check.True(!f.Combat.InHazard(origin + new Vector3(0, 0, 6.5f), SLHCombat.Burst, origin, f.Game.enemyAims[6], horns, 0f, -1, f.Game.enemyMeasure[6]), "Six and a half metres off, the ground is still");
        f.Owner.Position = origin + new Vector3(3f, 0, 0); f.Game.invulnerableUntil[0] = 0;
        float own = f.Game.health[0];
        Check.True(f.Wait(() => f.Game.enemyShapes[6] == 0, 3), "The stamp lands");
        Check.True(own - f.Game.health[0] > 10f, "Someone three metres off is shaken: " + (own - f.Game.health[0]).ToString("0.0"));
        // Below half its life it charges twice one after the other.
        f.Game.bossPhase = 2; f.Game.enemyNextAttacks[6] = 0;
        int waited = 0; double first = 0; bool doubled = false;
        while (!doubled && waited++ < 8)
        {
            if (!f.Wait(() => f.Game.enemyShapes[6] != 0, 6)) break;
            first = f.Game.Now();
            bool firstOfTwo = f.Game.enemyShapes[6] == 1 && f.Game.bossCycle % 4 == 1;
            f.Owner.Position = f.Game.enemyOrigins[6] + new Vector3(f.Game.enemyForwards[6].z, 0, -f.Game.enemyForwards[6].x) * 6;
            Check.True(f.Wait(() => f.Game.enemyShapes[6] == 0, 3), "The blow lands");
            if (!firstOfTwo) continue;
            Check.True(f.Game.enemyNextAttacks[6] - f.Game.Now() <= .5, "The first of two charges is followed at once by the second: " + (f.Game.enemyNextAttacks[6] - f.Game.Now()).ToString("0.00") + " s");
            Check.True(f.Wait(() => f.Game.enemyShapes[6] != 0, 2), "The second charge comes");
            Check.Equal(1, f.Game.enemyShapes[6], "And is a charge");
            Check.True(f.Game.Now() - first < 3f, "Soon after the first");
            doubled = true;
        }
        Check.True(doubled, "Below half its life, the stag charges twice in a row");

        // 石鹫, the griffin.
        var g = new RuntimeFixture(); g.StartSolo();
        Guardian(g, 2);
        Check.True(g.Wait(() => g.Game.enemyShapes[6] != 0, 4), "The griffin begins a blow");
        Check.Equal(1, g.Game.enemyShapes[6], "It dives first");
        Check.True(g.Wait(() => g.Game.enemyShapes[6] == 0, 3), "The dive lands");
        Check.True(g.Wait(() => g.Game.enemyShapes[6] != 0, 4), "It begins its second blow");
        Check.Equal(1, g.Game.enemyShapes[6], "And dives again");
        Check.True(g.Wait(() => g.Game.enemyShapes[6] == 0, 3), "The dive lands");
        Check.True(g.Wait(() => g.Game.enemyShapes[6] != 0, 4), "It begins its third blow");
        Check.Equal(SLHCombat.Lanes, g.Game.enemyShapes[6], "And then sends blades of wind down three lanes");
        Check.Near(16f, g.Game.enemyMeasure[6], "Sixteen metres long", .01f);
        int gap = g.Game.enemyLane[6];
        Check.True(gap >= 0 && gap <= 2, "With a gap in one of the three lanes: " + gap);
        // The gap is the ground to stand on; the lanes beside it are struck.
        for (int lane = -1; lane <= 1; lane++)
        {
            bool struck = g.Combat.InHazard(g.Game.enemyOrigins[6] + LaneSide(g, lane), SLHCombat.Lanes, g.Game.enemyOrigins[6], g.Game.enemyAims[6], g.Game.enemyForwards[6], 0f, gap, g.Game.enemyMeasure[6]);
            Check.Equal(lane + 1 != gap, struck, "The lane " + (lane + 1) + " is " + (lane + 1 == gap ? "the gap, and struck by nothing" : "struck"));
        }
        g.Game.health[0] = g.Game.MaxHealth(0); g.Game.invulnerableUntil[0] = 0;
        g.Owner.Position = g.Game.enemyOrigins[6] + LaneSide(g, gap - 1);
        float safe = g.Game.health[0];
        Check.True(g.Wait(() => g.Game.enemyShapes[6] == 0, 4), "The blades pass");
        Check.Near(safe, g.Game.health[0], "Whoever stands in the gap is not struck: " + (safe - g.Game.health[0]).ToString("0.0"));
        // The next volley, with the traveller standing in a lane this time.
        Check.True(g.Wait(() => g.Game.enemyShapes[6] == SLHCombat.Lanes, 20), "It sends its blades again");
        g.Game.health[0] = g.Game.MaxHealth(0); g.Game.invulnerableUntil[0] = 0;
        // A lane beside the gap of this volley: the gap's own number counts the lanes from the striker's left.
        g.Owner.Position = g.Game.enemyOrigins[6] + LaneSide(g, g.Game.enemyLane[6] == 2 ? 0 : g.Game.enemyLane[6] + 1);
        float struckAt = g.Game.health[0];
        Check.True(g.Wait(() => g.Game.enemyShapes[6] == 0, 4), "The blades pass");
        Check.True(struckAt - g.Game.health[0] > 10f, "Whoever stands in a lane is: " + (struckAt - g.Game.health[0]).ToString("0.0"));
        // Below half its life, every other blow of two is a false dive: told, and striking nobody.
        g.Game.bossPhase = 2; g.Game.enemyNextAttacks[6] = 0;
        waited = 0; bool feinted = false;
        while (!feinted && waited++ < 8)
        {
            if (!g.Wait(() => g.Game.enemyShapes[6] != 0, 6)) break;
            int shape = g.Game.enemyShapes[6];
            g.Game.health[0] = g.Game.MaxHealth(0); g.Game.downUntil[0] = 0;
            g.Owner.Position = g.Game.enemyOrigins[6] + g.Game.enemyForwards[6] * 3;
            g.Game.invulnerableUntil[0] = 0;
            float health = g.Game.health[0];
            Check.True(g.Wait(() => g.Game.enemyShapes[6] == 0, 4), "The blow lands");
            if (shape != 7) continue;
            Check.Near(health, g.Game.health[0], "A false dive strikes whoever stands in its line");
            feinted = true;
        }
        Check.True(feinted, "Below half its life, the griffin tells a dive it does not make");
    }

    // A point eight metres down the griffin's line, so many lanes over from its middle: the lanes' centres are 3.2 m apart.
    private static Vector3 LaneSide(RuntimeFixture g, int lanes)
    {
        Vector3 forward = g.Game.enemyForwards[6], side = new Vector3(forward.z, 0, -forward.x);
        return forward * 8 + side * lanes * 3.2f;
    }

    [Scenario("Creatures of the third, fourth and fifth chapters: the crab's front and its sidling, the fog spirit's bubbles, the drowned guard's two thrusts, the sluice guard's ordered channels, the cinder's burst, the rivet man's plate, the vent's fire, the foreman's stuck hammer, the fencer's answer, the hound's circling, the candle's copies and the mirror fencer's two")]
    private static void CreaturesThreeToFive()
    {
        for (int chapter = 3; chapter <= 5; chapter++)
        {
            var f = new RuntimeFixture(); f.StartSolo();
            f.Game.clearMasks[0] = 127;
            f.Action(f.Owner, 2, chapter); f.Action(f.Owner, 3); f.Step(0.05);
            f.Summon(f.Owner, 0);
            Vector3 centre = f.Game.EncounterPosition();
            int e = 0;
            int[] hazards = f.Game.hazardKind;
            Vector3 place = Vector3.zero, from = Vector3.zero, aside = Vector3.zero, gone = Vector3.zero;
            float own = 0f, before = 0f, turned = 0f; int serial = 0, waited = 0, blows = 0;
            if (chapter == 3)
            {
                // 潮壳蟹, the crab: its front is shell, and it comes on sideways.
                f.Creature(e, 12, centre); f.Game.enemyNextAttacks[e] = 1e9;
                f.Strike(f.Owner, e, false);
                Check.Near(14f * .3f, 500f - f.Game.enemyHealth[e], "A blow from before the crab is turned to a third", .01f);
                f.Strike(f.Owner, e, true);
                Check.Near(14f * 1.3f, 500f - f.Game.enemyHealth[e], "A blow from behind it is taken whole", .01f);
                f.Game.enemyHealth[e] = 500f;
                f.Owner.Position = centre + new Vector3(0, 0, 8);
                from = f.Game.enemyPositions[e]; aside = new Vector3(1, 0, 0);
                f.Step(1);
                gone = f.Game.enemyPositions[e] - from;
                Check.True(Vector3.Dot(gone, aside) > .5f && Vector3.Dot(gone, aside) > Vector3.Dot(gone, new Vector3(0, 0, 1)), "It comes on crabwise, more across than straight: " + gone.ToString("F2"));

                // 雾泡灵, the fog spirit: it strikes nothing, but every three seconds leaves a bubble by its feet that
                // bursts under a foot, hurts and slows; each lasts eight seconds.
                f.Creature(e, 13, centre); f.Game.enemyNextAttacks[e] = 0;
                f.Owner.Position = centre + new Vector3(0, 0, 9);
                place = f.Game.enemyPositions[e];
                f.Step(3.4);
                int bubbles = 0; for (int h = 0; h < 16; h++) if (hazards[h] == SLHCombat.HazardBubble) bubbles++;
                Check.Equal(1, bubbles, "Three seconds in, one bubble stands by the fog spirit");
                f.Step(3);
                int again = 0; for (int h = 0; h < 16; h++) if (hazards[h] == SLHCombat.HazardBubble) again++;
                Check.True(again >= 2, "And every three seconds another: " + again);
                Check.Equal(0, f.Game.enemyCastSerials[e], "And throws no blow of its own");
                int bubble = -1; for (int h = 0; h < 16; h++) if (hazards[h] == SLHCombat.HazardBubble) bubble = h;
                f.Owner.Position = f.Game.hazardPos[bubble]; f.Game.invulnerableUntil[0] = 0; f.Game.health[0] = f.Game.MaxHealth(0);
                own = f.Game.health[0];
                f.Step(0.2);
                Check.Near(10f, own - f.Game.health[0], "Whoever steps on a bubble is hurt a little", .01f);
                Check.True(f.Game.slowUntil[0] > f.Game.Now(), "And slowed for a moment");
                Check.True(hazards[bubble] != SLHCombat.HazardBubble, "And the bubble is gone with the step");
                f.Game.slowUntil[0] = 0;
                for (int h = 0; h < 16; h++) if (hazards[h] == SLHCombat.HazardBubble) { bubble = h; break; }
                double until = f.Game.hazardUntil[bubble];
                f.Step(8.4);
                // The spirit has dropped more by then, maybe into the same place of the pool: what is asked is that the one
                // watched is gone.
                Check.True(hazards[bubble] != SLHCombat.HazardBubble || f.Game.hazardUntil[bubble] > until + 1, "A bubble nobody stepped on is gone in eight seconds");

                // 淹卫, the drowned guard: two thrusts, one after the other.
                f.Creature(e, 14, centre); f.Owner.Position = centre + new Vector3(0, 0, 5);
                serial = f.Game.enemyCastSerials[e];
                int[] thrown = new int[3]; blows = 0; waited = 0;
                while (blows < 2 && waited++ < 160)
                {
                    f.Step(0.05);
                    if (f.Game.enemyCastSerials[e] - serial > blows && f.Game.enemyShapes[e] != 0) thrown[blows++] = f.Game.enemyShapes[e];
                }
                Check.Equal(2, blows, "The drowned guard throws two thrusts in a row: " + string.Join(",", thrown));
                Check.Equal(SLHCombat.Thrust, thrown[0], "A thrust");
                Check.Equal(SLHCombat.Thrust, thrown[1], "And another at once");

                // 潮闸守卫, the sluice guard: it tells the order of three channels, then strikes them one by one in it.
                f.Creature(e, 15, centre); f.Owner.Position = centre + new Vector3(0, 0, 6);
                f.Game.health[0] = f.Game.MaxHealth(0);
                serial = f.Game.enemyCastSerials[e];
                int[] order = new int[5]; int[] lanes = new int[5]; blows = 0; waited = 0;
                while (blows < 4 && waited++ < 240)
                {
                    f.Step(0.05);
                    if (f.Game.enemyCastSerials[e] - serial > blows && f.Game.enemyShapes[e] != 0)
                    {
                        order[blows] = f.Game.enemyShapes[e]; lanes[blows] = f.Game.enemyLane[e]; blows++;
                        if (blows == 1)
                        {
                            // While the order is told, nobody is struck, and the three channels are named.
                            f.Game.invulnerableUntil[0] = 0; own = f.Game.health[0];
                        }
                        else
                        {
                            // Each channel, as it is struck: who stands in it is hurt, and who stands in another is not.
                            Vector3 origin = f.Game.enemyOrigins[e], forward = f.Game.enemyForwards[e], side = new Vector3(forward.z, 0, -forward.x);
                            Check.True(f.Combat.InHazard(origin + forward * 8 + side * (lanes[blows - 1] - 1) * 3.2f, SLHCombat.Thrust, origin, f.Game.enemyAims[e], forward, 0f, lanes[blows - 1], f.Game.enemyMeasure[e]), "Channel " + (blows - 1) + " of the order is struck");
                            Check.True(!f.Combat.InHazard(origin + forward * 8 + side * (lanes[blows - 1] == 2 ? 0 : lanes[blows - 1] + 1) * 3.2f, SLHCombat.Thrust, origin, f.Game.enemyAims[e], forward, 0f, lanes[blows - 1], f.Game.enemyMeasure[e]), "And the next channel over is not");
                        }
                    }
                }
                Check.Equal(4, blows, "The sluice guard tells its order and strikes three channels: " + string.Join(",", order));
                Check.Equal(SLHCombat.Order, order[0], "First the order is told");
                Check.Equal(SLHCombat.Thrust, order[1], "Then a channel");
                Check.Equal(SLHCombat.Thrust, order[2], "Then another");
                Check.Equal(SLHCombat.Thrust, order[3], "Then the last");
                Check.True(lanes[1] >= 0 && lanes[2] >= 0 && lanes[3] >= 0 && lanes[1] != lanes[2] && lanes[2] != lanes[3] && lanes[1] != lanes[3], "Each channel once, in the order told: " + lanes[1] + "," + lanes[2] + "," + lanes[3]);
            }
            else if (chapter == 4)
            {
                // 炉渣团, the cinder: it swells for a second and a third, then bursts; killed as it swells, it bursts not.
                // A bystander far off keeps the wave from being thought over when the cinder goes: another would be
                // spawned into its place at once.
                f.Creature(1, 13, centre + new Vector3(14f, 0, 0)); f.Creature(e, 16, centre, 500f, false); f.Game.enemyNextAttacks[1] = 1e9;
                f.Owner.Position = centre + new Vector3(0, 0, 3.4f);
                Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 3), "The cinder begins to swell");
                Check.Equal(SLHCombat.Burst, f.Game.enemyShapes[e], "Its blow is a burst");
                Check.Equal(1, f.Game.enemyStance[e], "And it swells as it tells it");
                f.Game.enemyHealth[e] = 1f;
                f.Strike(f.Owner, e, false);
                Check.True(!f.Game.enemyActive[e], "Struck down as it swells, it is down");
                f.Game.invulnerableUntil[0] = 0; f.Game.health[0] = f.Game.MaxHealth(0);
                own = f.Game.health[0];
                f.Step(1.6);
                Check.Near(own, f.Game.health[0], "And bursts not: whoever stood by it is unharmed");
                f.Creature(e, 16, centre, 500f, false); f.Owner.Position = centre + new Vector3(0, 0, 2.4f);
                f.Game.invulnerableUntil[0] = 0; f.Game.health[0] = f.Game.MaxHealth(0);
                own = f.Game.health[0];
                Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 4), "Left alone, it swells again");
                Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "Left to swell, it bursts");
                Check.True(!f.Game.enemyActive[e], "And the burst is its end");
                Check.True(own - f.Game.health[0] > 10f, "Whoever stood within its reach is hurt: " + (own - f.Game.health[0]).ToString("0.0"));
                f.Owner.Position = centre + new Vector3(0, 0, 9);
                f.Game.invulnerableUntil[0] = 0;
                f.Creature(e, 16, centre + new Vector3(0, 0, 6));
                Check.True(f.Combat.RangeOf(e) < f.Combat.speciesRadius[16] + 1f, "It comes close before it swells: it bursts from inside its own reach");

                // 铆甲兵, the rivet man: a plate before it that lets a quarter through, a slow turn, and a heavy stamp
                // where its target stood.
                f.Creature(e, 17, centre); f.Game.enemyNextAttacks[e] = 1e9;
                f.Strike(f.Owner, e, false);
                Check.Near(14f * .25f, 500f - f.Game.enemyHealth[e], "A blow from before the rivet man gets a quarter through", .01f);
                f.Game.enemyForwards[e] = Vector3.forward;
                f.Owner.Position = centre - Vector3.forward * 10;
                f.Step(0.5);
                turned = Vector3.Angle(Vector3.forward, f.Game.enemyForwards[e]);
                Check.True(turned > 55f && turned < 85f, "It turns slowly: about seventy-five degrees in half a second, by its ticks: " + turned.ToString("0"));
                f.Game.enemyForwards[e] = Vector3.forward; f.Owner.Position = centre + Vector3.forward * 4;
                f.Game.enemyNextAttacks[e] = 0;
                Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 3), "It begins its stamp");
                Check.Equal(6, f.Game.enemyShapes[e], "A stamp of its hammer");
                Vector3 aim = f.Game.enemyAims[e];
                f.Owner.Position = aim + new Vector3(5f, 0, 0);
                f.Game.invulnerableUntil[0] = 0; f.Game.health[0] = f.Game.MaxHealth(0);
                own = f.Game.health[0];
                Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "The stamp lands");
                Check.Near(own, f.Game.health[0], "Whoever has stepped aside is unharmed");
                Check.True(f.Combat.InHazard(aim, 6, f.Game.enemyOrigins[e], aim, f.Game.enemyForwards[e], 0f), "The ground it told is where its target stood");

                // 炉口机关, the vent: built into the wall, it never moves, and every five seconds fires a line seven
                // metres long; the line burns for a moment after.
                f.Creature(e, 18, centre + new Vector3(6f, 0, 0)); f.Game.enemyNextAttacks[e] = 0;
                f.Owner.Position = f.Game.enemyPositions[e] + new Vector3(0, 0, 5);
                place = f.Game.enemyPositions[e];
                Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 3), "The vent fires");
                Check.Equal(SLHCombat.Thrust, f.Game.enemyShapes[e], "A line of fire");
                Check.Near(0, Vector3.Distance(place, f.Game.enemyPositions[e]), "And it never moves", .01f);
                Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "The fire passes");
                double landed = f.Game.Now(), again = f.Game.enemyNextAttacks[e];
                int flames = 0; for (int h = 0; h < 16; h++) if (hazards[h] == SLHCombat.HazardFlame) flames++;
                Check.Equal(3, flames, "And three flames stand along the line");
                f.Owner.Position = place + new Vector3(0, 0, 4.4f); f.Game.invulnerableUntil[0] = 0; f.Game.health[0] = f.Game.MaxHealth(0);
                own = f.Game.health[0];
                f.Step(0.3);
                Check.True(own - f.Game.health[0] > 0f, "Whoever stands in a flame is burned");
                Check.Near(landed + 5, again, "It fires again five seconds later", .2);

                // 熔铠监工, the foreman of the forge: two hammers, and the second sticks in the ground for three
                // seconds, its back open meanwhile.
                f.Creature(e, 19, centre); f.Owner.Position = centre + new Vector3(0, 0, 4);
                serial = f.Game.enemyCastSerials[e];
                int[] hammers = new int[3]; blows = 0; waited = 0;
                while (blows < 2 && waited++ < 160)
                {
                    f.Step(0.05);
                    if (f.Game.enemyCastSerials[e] - serial > blows && f.Game.enemyShapes[e] != 0) hammers[blows++] = f.Game.enemyShapes[e];
                }
                Check.Equal(2, blows, "The foreman swings twice in a row: " + string.Join(",", hammers));
                Check.Equal(2, hammers[0], "A hammer");
                Check.Equal(2, hammers[1], "And another");
                Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 3), "The second lands");
                Check.Equal(4, f.Game.enemyStance[e], "And it sticks in the ground");
                before = f.Game.enemyHealth[e];
                f.Strike(f.Owner, e, true);
                Check.Near(14f * 2f, before - f.Game.enemyHealth[e], "While it is stuck, its back takes double", .01f);
                f.Step(3.2);
                Check.Equal(0, f.Game.enemyStance[e], "Three seconds, and it is free");
            }
            else
            {
                // 面具剑客, the masked fencer: struck three times in two seconds it holds its guard, and the next blow
                // that lands on its guard is answered with a thrust at once.
                f.Creature(e, 20, centre); f.Game.enemyNextAttacks[e] = 1e9;
                f.Strike(f.Owner, e, false); f.Strike(f.Owner, e, false);
                Check.Equal(0, f.Game.enemyStance[e], "Struck twice, it holds no guard yet");
                f.Strike(f.Owner, e, false);
                Check.Equal(3, f.Game.enemyStance[e], "Struck three times in two seconds, it holds its guard");
                f.Game.enemyHealth[e] = 500f;
                f.Strike(f.Owner, e, false);
                Check.Equal(SLHCombat.Thrust, f.Game.enemyShapes[e], "And a blow on its guard is answered with a thrust");
                Check.True(f.Game.enemyCastEnds[e] - f.Game.Now() <= .5f, "Told for less than half a second");
                Check.Equal(0, f.Game.enemyStance[e], "Its guard spent on the answer");

                // 影犬, the hound: it circles its quarry and pounces when it is near enough.
                f.Creature(e, 21, centre); f.Game.enemyNextAttacks[e] = 1e9;
                f.Owner.Position = centre + new Vector3(0, 0, 7);
                from = f.Game.enemyPositions[e]; aside = new Vector3(1, 0, 0);
                f.Step(1);
                gone = f.Game.enemyPositions[e] - from;
                Check.True(gone.magnitude > .5f && Vector3.Dot(gone, aside) > Vector3.Dot(gone, new Vector3(0, 0, 1)) * .5f, "It circles as it closes: " + gone.ToString("F2"));
                f.Game.enemyNextAttacks[e] = 0;
                Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 5), "Near enough, it pounces");
                Check.Equal(1, f.Game.enemyShapes[e], "A pounce is a rush");

                // 烛灵, the candle spirit: every six seconds it makes a hollow copy of itself; a blow on the copy lays
                // the copy and costs the body nothing, and the copy strikes nothing.
                f.Creature(e, 22, centre); f.Owner.Position = centre + new Vector3(0, 0, 8);
                f.Step(6.4);
                Check.Equal(1, f.Combat.GhostsOf(e), "Six seconds in, the candle spirit has made one copy of itself");
                int copy = -1; for (int i = 0; i < 6; i++) if (f.Game.enemyActive[i] && f.Game.enemyGhostOf[i] == e) copy = i;
                Check.True(copy >= 0 && f.Game.enemyKinds[copy] == 6 && f.Game.enemySpecies[copy] == 22, "The copy is a hollow thing of the spirit's own species");
                Check.True(f.Game.enemyNextAttacks[copy] > f.Game.Now() + 1000, "And strikes nothing");
                float spirit = f.Game.enemyHealth[e];
                f.Strike(f.Owner, copy, false);
                Check.True(!f.Game.enemyActive[copy], "One blow lays the copy");
                Check.Near(spirit, f.Game.enemyHealth[e], "And the body loses nothing");

                // 镜中剑客, the mirror fencer: it comes with two copies, and its blows are two cuts and a rush.
                f.Creature(e, 23, centre);
                Check.Equal(2, f.Combat.GhostsOf(e), "The mirror fencer brings two copies");
                f.Game.enemyNextAttacks[e] = 0; f.Owner.Position = centre + new Vector3(0, 0, 5);
                serial = f.Game.enemyCastSerials[e];
                int[] cuts = new int[4]; blows = 0; waited = 0;
                while (blows < 3 && waited++ < 240)
                {
                    f.Step(0.05);
                    if (f.Game.enemyCastSerials[e] - serial > blows && f.Game.enemyShapes[e] != 0) cuts[blows++] = f.Game.enemyShapes[e];
                }
                Check.Equal(3, blows, "The mirror fencer throws three blows in a row: " + string.Join(",", cuts));
                Check.Equal(2, cuts[0], "A cut");
                Check.Equal(2, cuts[1], "A second");
                Check.Equal(1, cuts[2], "And a rush");
            }
        }
    }

    [Scenario("The jellyfish, the foreman and the dancer: their own blows — the ring with a gap, the jet that leaves dangerous water and the tentacles' cross; the sweep, the bolt, the slam and the line of fire, and below half its life four stamps that leave their plates too hot; the dancer's blows as they were")]
    private static void JellyfishForemanDancer()
    {
        // 水母, the jellyfish.
        var f = new RuntimeFixture(); f.StartSolo();
        Guardian(f, 3);
        f.Wait(() => f.Game.enemyShapes[6] != 0, 4);
        Check.Equal(4, f.Game.enemyShapes[6], "The jellyfish begins with its ring");
        f.Game.health[0] = f.Game.MaxHealth(0);
        f.Wait(() => f.Game.enemyShapes[6] == 0, 4);
        f.Wait(() => f.Game.enemyShapes[6] != 0, 5);
        Check.Equal(3, f.Game.enemyShapes[6], "Then its jet");
        Vector3 aim = f.Game.enemyAims[6];
        f.Owner.Position = aim + new Vector3(6f, 0, 0);
        f.Wait(() => f.Game.enemyShapes[6] == 0, 4);
        int water = -1; for (int h = 0; h < 16; h++) if (f.Game.hazardKind[h] == SLHCombat.HazardFoam && Vector3.Distance(f.Game.hazardPos[h], aim) < .5f) water = h;
        Check.True(water >= 0, "The jet leaves a stretch of dangerous water where it was aimed");
        Check.Near(6, f.Game.hazardUntil[water] - f.Game.Now(), "For six seconds", .3);
        f.Game.invulnerableUntil[0] = 0; f.Game.health[0] = f.Game.MaxHealth(0);
        float own = f.Game.health[0];
        f.Owner.Position = aim; f.Game.slowUntil[0] = 0;
        f.Step(0.2);
        Check.True(own - f.Game.health[0] > 0f && f.Game.slowUntil[0] > f.Game.Now(), "Whoever stands in it is hurt and slowed");
        f.Owner.Position = f.Game.ArenaPosition() + new Vector3(0, 0, 9);
        f.Game.slowUntil[0] = 0;
        f.Wait(() => f.Game.enemyShapes[6] != 0, 5);
        Check.Equal(5, f.Game.enemyShapes[6], "Then the cross of its tentacles");
        // Below half its life the ground turns to water in turn, one of the three ways round its arena, two left dry.
        f.Game.bossPhase = 2;
        int wet = 0; for (int h = 0; h < 16; h++) if (f.Game.hazardKind[h] == SLHCombat.HazardFoam) wet++;
        int was = wet;
        f.Wait(() => f.Game.enemyShapes[6] == 4, 14);
        f.Game.invulnerableUntil[0] = 0;
        f.Wait(() => f.Game.enemyShapes[6] == 0, 4);
        for (int h = 0; h < 16; h++) if (f.Game.hazardKind[h] == SLHCombat.HazardFoam) wet++;
        Check.Equal(was + 1, wet, "Below half its life, each ring turns one more stretch of the ground to water");
        Vector3 way = f.Game.ArenaPosition();
        int ways = 0;
        for (int h = 0; h < 16; h++) if (f.Game.hazardKind[h] == SLHCombat.HazardFoam && Vector3.Distance(f.Game.hazardPos[h], way) > 3f && Vector3.Distance(f.Game.hazardPos[h], way) < 5f) ways++;
        Check.Equal(1, ways, "One of the three ways round its arena: the other two stay dry");

        // 巨匠, the foreman.
        var g = new RuntimeFixture(); g.StartSolo();
        Guardian(g, 4);
        int[] blows = new int[5]; int count = 0; int waited = 0;
        g.Game.health[0] = g.Game.MaxHealth(0);
        int serial = g.Game.enemyCastSerials[6];
        while (count < 4 && waited++ < 400)
        {
            g.Step(0.05);
            g.Game.invulnerableUntil[0] = g.Game.Now() + 1;
            if (g.Game.enemyCastSerials[6] - serial > count && g.Game.enemyShapes[6] != 0) blows[count++] = g.Game.enemyShapes[6];
        }
        Check.Equal(4, count, "The foreman throws four blows in turn: " + string.Join(",", blows));
        Check.Equal(2, blows[0], "A sweep of its left arm");
        Check.Equal(3, blows[1], "A bolt from its chest");
        Check.Equal(6, blows[2], "A slam of its right arm");
        Check.Equal(SLHCombat.Thrust, blows[3], "A line of fire");
        // The line of fire leaves three flames along it.
        g.Wait(() => g.Game.enemyShapes[6] == 0, 4);
        int flames = 0; for (int h = 0; h < 16; h++) if (g.Game.hazardKind[h] == SLHCombat.HazardFlame) flames++;
        Check.Equal(3, flames, "Three flames stand along the line of fire");
        // Below half its life, every fourth blow begins a run of four stamps, one on each plate, in a told order.
        g.Game.bossPhase = 2;
        serial = g.Game.enemyCastSerials[6];
        int[] stamped = new int[8]; int stamps = 0, lastSerial = serial; waited = 0;
        // Its blows go on as before until the one that begins a run of stamps: four in a row then, each on a plate.
        while (stamps < 4 && waited++ < 900)
        {
            g.Step(0.05);
            g.Game.invulnerableUntil[0] = g.Game.Now() + 1;
            if (g.Game.enemyShapes[6] == 6 && g.Game.enemyLane[6] >= 0 && g.Game.enemyCastSerials[6] != lastSerial) { stamped[stamps++] = g.Game.enemyLane[6]; lastSerial = g.Game.enemyCastSerials[6]; }
        }
        Check.Equal(4, stamps, "Below half its life, four stamps in a row: " + string.Join(",", stamped));
        Check.Equal(4, new System.Collections.Generic.HashSet<int>(stamped).Count, "One on each of the four plates: " + string.Join(",", stamped));
        g.Wait(() => g.Game.enemyShapes[6] == 0, 3);
        int hot = 0; for (int h = 0; h < 16; h++) if (g.Game.hazardKind[h] == SLHCombat.HazardOverheat) hot++;
        Check.True(hot >= 1, "The plate it stamped is too hot to stand on");
        Vector3 hotAt = Vector3.zero;
        for (int h = 0; h < 16; h++) if (g.Game.hazardKind[h] == SLHCombat.HazardOverheat) hotAt = g.Game.hazardPos[h];
        g.Owner.Position = hotAt; g.Game.invulnerableUntil[0] = 0; g.Game.health[0] = g.Game.MaxHealth(0);
        float ownHot = g.Game.health[0];
        g.Step(0.2);
        Check.True(ownHot - g.Game.health[0] >= 12f, "Whoever stands on the hot plate is burned: " + (ownHot - g.Game.health[0]).ToString("0.0"));

        // 舞者, the dancer: its blows are as they were.
        var d = new RuntimeFixture(); d.StartSolo();
        Guardian(d, 5);
        int[] dance = new int[3]; int steps = 0; waited = 0;
        int mark = d.Game.enemyCastSerials[6];
        while (steps < 3 && waited++ < 300)
        {
            d.Step(0.05);
            d.Game.invulnerableUntil[0] = d.Game.Now() + 1;
            if (d.Game.enemyCastSerials[6] - mark > steps && d.Game.enemyShapes[6] != 0) dance[steps++] = d.Game.enemyShapes[6];
        }
        Check.Equal(3, steps, "The dancer throws three blows in turn: " + string.Join(",", dance));
        Check.Equal(2, dance[0], "Its sweep");
        Check.Equal(1, dance[1], "Its rush");
        Check.Equal(5, dance[2], "Its turning cross");
    }

    [Scenario("Creatures of the sixth and seventh chapters: the charged guard's two quick thrusts, the storm bird's perch and long bolt, the storm orb's shell, the thunder knight's three thrusts, and the last chapter's faded companies with their echo; the thunderer's and the last keeper's blows")]
    private static void CreaturesSixAndSeven()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Game.clearMasks[0] = 127;
        f.Action(f.Owner, 2, 6); f.Action(f.Owner, 3); f.Step(0.05);
        f.Summon(f.Owner, 0);
        Vector3 centre = f.Game.EncounterPosition();
        int e = 0, waited = 0, blows = 0, serial = 0;
        // The wave, as the authority lays it for the sixth chapter: its three creatures in turn, and one orb among four.
        int[] speciesOf = (int[])f.Game.enemySpecies;
        Check.Equal(24, speciesOf[0], "The road begins with the chapter's first creature");
        Check.Equal(25, speciesOf[1], "Then its second");
        Check.Equal(26, speciesOf[2], "Then the storm orb");
        Check.Equal(24, speciesOf[3], "And its first again");
        int orbs = 0; for (int i = 0; i < 6; i++) if (f.Game.enemyActive[i] && speciesOf[i] == 26) orbs++;
        Check.True(orbs <= 2, "At most two storm orbs walk one road: " + orbs);

        // 带电守卫, the charged guard: two thrusts told for little more than half a second each, one after the other.
        f.Creature(e, 24, centre); f.Owner.Position = centre + new Vector3(0, 0, 5); f.Game.health[0] = f.Game.MaxHealth(0);
        serial = f.Game.enemyCastSerials[e]; blows = 0; waited = 0;
        double[] left = new double[3]; int[] thrown = new int[4]; float[] reach = new float[4];
        while (blows < 2 && waited++ < 200)
        {
            f.Step(0.05);
            if (f.Game.enemyCastSerials[e] - serial > blows && f.Game.enemyShapes[e] != 0) { left[blows] = f.Game.enemyCastEnds[e] - f.Game.Now(); thrown[blows] = f.Game.enemyShapes[e]; reach[blows] = f.Game.enemyMeasure[e]; blows++; }
        }
        Check.Equal(2, blows, "The charged guard throws two thrusts in a row: " + string.Join(",", thrown));
        Check.Equal(SLHCombat.Thrust, thrown[0], "A thrust");
        Check.Equal(SLHCombat.Thrust, thrown[1], "And another at once");
        Check.True(left[0] > .45f && left[0] <= .61 && left[1] > .45f && left[1] <= .61, "Each told for six tenths of a second, and no longer: " + left[0].ToString("0.00") + ", " + left[1].ToString("0.00"));
        Check.Near(5f, reach[0], "Each five metres long", .01f);

        // 风暴鸟, the storm bird: it keeps a perch and is gone to another when struck; its bolt is long.
        f.Creature(e, 25, centre + new Vector3(2f, 0, 0)); f.Game.enemyNextAttacks[e] = 1e9;
        f.Owner.Position = f.Game.enemyPositions[e] + new Vector3(0, 0, 9);
        Vector3 place = f.Game.enemyPositions[e];
        f.Step(1);
        Check.Near(0, Vector3.Distance(place, f.Game.enemyPositions[e]), "The storm bird keeps its perch", .01f);
        f.Strike(f.Owner, e, false);
        Check.True(Vector3.Distance(place, f.Game.enemyPositions[e]) > 1f, "Struck, it takes another perch");
        f.Game.enemyHealth[e] = 500f;
        f.Game.enemyNextAttacks[e] = 0;
        Check.True(f.Wait(() => f.Game.enemyShapes[e] != 0, 4), "It looses its bolt");
        Check.Equal(SLHCombat.Thrust, f.Game.enemyShapes[e], "A bolt is a thrust of lightning");
        Check.Near(18f, f.Game.enemyMeasure[e], "Eighteen metres long", .01f);

        // 导电珠, the storm orb: it strikes nothing, and halves what its neighbours within six metres take.
        f.Creature(e, 26, centre); f.Creature(1, 24, centre + new Vector3(3f, 0, 0), 500f, false);
        f.Game.enemyNextAttacks[e] = 1e9; f.Game.enemyNextAttacks[1] = 1e9;
        f.Owner.Position = centre + new Vector3(0, 0, 9);
        int orbSerial = f.Game.enemyCastSerials[e];
        f.Step(2);
        Check.Equal(orbSerial, f.Game.enemyCastSerials[e], "The orb strikes nothing");
        Check.True(f.Combat.ShieldedBy(1, f.Game.Now()), "A creature within six metres of an orb is under its shell");
        float neighbour = f.Game.enemyHealth[1];
        f.Strike(f.Owner, 1, false);
        Check.Near(14f * .5f, neighbour - f.Game.enemyHealth[1], "And takes half", .01f);
        f.Strike(f.Owner, e, false);
        Check.Near(14f, 500f - f.Game.enemyHealth[e], "The orb itself takes its blows whole", .01f);
        f.Game.enemyPositions[1] = centre + new Vector3(8f, 0, 0);
        Check.True(!f.Combat.ShieldedBy(1, f.Game.Now()), "Beyond six metres the shell does not reach");
        neighbour = f.Game.enemyHealth[1];
        f.Strike(f.Owner, 1, false);
        Check.Near(14f, neighbour - f.Game.enemyHealth[1], "And the blow lands whole", .01f);

        // 追雷骑士, the thunder knight: three thrusts in a row, the third nine metres long; then it rests.
        f.Creature(e, 27, centre); f.Owner.Position = centre + new Vector3(0, 0, 8); f.Game.health[0] = f.Game.MaxHealth(0);
        serial = f.Game.enemyCastSerials[e]; blows = 0; waited = 0;
        while (blows < 3 && waited++ < 400)
        {
            f.Step(0.05);
            if (f.Game.enemyCastSerials[e] - serial > blows && f.Game.enemyShapes[e] != 0) { thrown[blows] = f.Game.enemyShapes[e]; reach[blows] = f.Game.enemyMeasure[e]; blows++; }
        }
        Check.Equal(3, blows, "The thunder knight throws three thrusts in a row: " + string.Join(",", thrown));
        Check.Equal(SLHCombat.Thrust, thrown[2], "The third a thrust");
        Check.Near(4f, reach[0], "The first reaches four metres", .01f);
        Check.Near(4f, reach[1], "The second four", .01f);
        Check.Near(9f, reach[2], "And the third nine", .01f);
        Check.True(f.Wait(() => f.Game.enemyShapes[e] == 0, 4), "The third lands");
        Check.Near(f.Game.Now() + 2.5, f.Game.enemyNextAttacks[e], "And then it rests two and a half seconds", .2);

        // 第七章, the last chapter: the faded road, the earlier chapters' creatures in fixed companies, with the echo.
        var g = new RuntimeFixture(); g.StartSolo();
        g.Game.clearMasks[0] = 127;
        g.Action(g.Owner, 2, 7); g.Action(g.Owner, 3); g.Step(0.05);
        g.Summon(g.Owner, 0);
        centre = g.Game.EncounterPosition();
        speciesOf = (int[])g.Game.enemySpecies;
        Check.Equal(8, speciesOf[0], "The last chapter's road begins with the shield-bearer");
        Check.Equal(9, speciesOf[1], "Then the sentinel bird");
        Check.Equal(26, speciesOf[2], "Then a storm orb over the rest");
        Check.Equal(17, speciesOf[3], "Then the rivet man");
        for (int i = 0; i < 4; i++) Check.Equal(speciesOf[i] % 4, g.Game.enemyKinds[i], "And each keeps its kind: place " + i);
        // 守灯残像, the echo of the lamp-keeper: thrust, sweep, and one bolt; its front is armoured.
        g.Creature(e, 31, centre); g.Game.enemyNextAttacks[e] = 1e9;
        g.Strike(g.Owner, e, false);
        Check.Near(14f * .3f, 500f - g.Game.enemyHealth[e], "A blow from before the echo is turned to a third", .01f);
        g.Game.enemyHealth[e] = 500f; g.Game.enemyNextAttacks[e] = 0; g.Owner.Position = centre + new Vector3(0, 0, 7);
        serial = g.Game.enemyCastSerials[e]; blows = 0; waited = 0;
        while (blows < 3 && waited++ < 400)
        {
            g.Step(0.05);
            if (g.Game.enemyCastSerials[e] - serial > blows && g.Game.enemyShapes[e] != 0) thrown[blows++] = g.Game.enemyShapes[e];
        }
        Check.Equal(3, blows, "The echo throws three blows in a row: " + string.Join(",", thrown));
        Check.Equal(SLHCombat.Thrust, thrown[0], "A thrust");
        Check.Equal(2, thrown[1], "A sweep");
        Check.Equal(3, thrown[2], "And one bolt");

        // 雷使, the thunderer: a rush with its spear, an arc of lightning, and a bolt marked for a second and a fifth.
        var t = new RuntimeFixture(); t.StartSolo();
        Guardian(t, 6);
        t.Game.health[0] = t.Game.MaxHealth(0);
        serial = t.Game.enemyCastSerials[6]; blows = 0; waited = 0;
        double toldFor = 0;
        while (blows < 3 && waited++ < 300)
        {
            t.Step(0.05);
            t.Game.invulnerableUntil[0] = t.Game.Now() + 1;
            if (t.Game.enemyCastSerials[6] - serial > blows && t.Game.enemyShapes[6] != 0)
            {
                thrown[blows] = t.Game.enemyShapes[6];
                if (blows == 2) toldFor = t.Game.enemyCastEnds[6] - t.Game.Now();
                blows++;
            }
        }
        Check.Equal(3, blows, "The thunderer throws three blows in turn: " + string.Join(",", thrown));
        Check.Equal(1, thrown[0], "A rush with its spear");
        Check.Equal(2, thrown[1], "An arc of lightning");
        Check.Equal(3, thrown[2], "And a bolt from the sky");
        Check.True(toldFor > 1f, "The bolt is marked for a second and a fifth before it falls: " + toldFor.ToString("0.00"));

        // 守灯人, the last keeper: in its first phase a stroke of its sword six metres long, a sweep, and a rush.
        var k = new RuntimeFixture(); k.StartSolo();
        Guardian(k, 7);
        k.Game.health[0] = k.Game.MaxHealth(0);
        serial = k.Game.enemyCastSerials[6]; blows = 0; waited = 0; toldFor = 0;
        while (blows < 3 && waited++ < 300)
        {
            k.Step(0.05);
            k.Game.invulnerableUntil[0] = k.Game.Now() + 1;
            if (k.Game.enemyCastSerials[6] - serial > blows && k.Game.enemyShapes[6] != 0)
            {
                thrown[blows] = k.Game.enemyShapes[6];
                if (blows == 0) toldFor = k.Game.enemyMeasure[6];
                blows++;
            }
        }
        Check.Equal(3, blows, "The last keeper throws three blows in turn: " + string.Join(",", thrown));
        Check.Equal(SLHCombat.Thrust, thrown[0], "A stroke of its sword");
        Check.Near(6f, toldFor, "Six metres long", .01f);
        Check.Equal(2, thrown[1], "A sweep");
        Check.Equal(1, thrown[2], "And a rush");
    }

    // An enemy view with the kit of a strike, out of plain test objects: a flash, dust, fire, a shot, a line, vines and
    // a voice with its five sounds.
    private static SLHEnemyView StrikeView(RuntimeFixture f, int e)
    {
        SLHEnemyView view = PlateView(f, e);
        view.strikeFlash = new GameObject("StrikeFlash").transform; view.strikeFlash.gameObject.SetActive(false);
        view.strikeFlashShape = view.strikeFlash.gameObject.AddComponent<UnityEngine.MeshFilter>();
        view.strikeFlash.gameObject.AddComponent<UnityEngine.MeshRenderer>();
        view.strikeDust = new GameObject("StrikeDust").AddComponent<ParticleSystem>();
        view.strikeFire = new GameObject("StrikeFire").AddComponent<ParticleSystem>();
        view.strikeShot = new GameObject("StrikeShot").transform; view.strikeShot.gameObject.SetActive(false);
        view.strikeLine = new GameObject("StrikeLine").AddComponent<UnityEngine.LineRenderer>();
        view.vines = new GameObject("StrikeVines").AddComponent<UnityEngine.MeshRenderer>();
        view.voice = new GameObject("StrikeVoice").AddComponent<AudioSource>();
        view.soundRush = new UnityEngine.AudioClip("Rush"); view.soundSweep = new UnityEngine.AudioClip("Sweep"); view.soundSlam = new UnityEngine.AudioClip("Slam");
        view.soundBlast = new UnityEngine.AudioClip("Blast"); view.soundBurn = new UnityEngine.AudioClip("Burn");
        return view;
    }


    private static bool HeardOf(UnityEngine.AudioSource voice, string clip) { return voice.Played.Any(entry => entry.StartsWith(clip + "@", StringComparison.Ordinal)); }

    [Scenario("Enemy strike view: a charge is drawn as a rush to its mark, and each attack shows itself when it lands")]
    private static void EnemyStrikeView()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(.2);
        int e = Array.FindIndex(f.Game.enemyActive, active => active);
        SLHEnemyView view = StrikeView(f, e);
        // The authority's state of one charge, laid out by hand: the guard at the origin, aimed four metres ahead of
        // itself, to be carried five. The authority's own position stays where it was throughout, as it does on a
        // client that is not the authority until its next snapshot arrives.
        Vector3 origin = f.Game.enemyPositions[e];
        f.Game.enemyOrigins[e] = origin; f.Game.enemyForwards[e] = Vector3.forward; f.Game.enemyAims[e] = origin + Vector3.forward * 4;
        f.Game.enemyLungeTo[e] = origin + Vector3.forward * 5;
        f.Game.enemyShapes[e] = 1; f.Game.enemyCastEnds[e] = f.Game.Now() + 1.3;
        HeadlessWorld.Invoke(view, "Update");
        Check.Position(origin, view.transform.position, "The view stands where the authority has the guard");
        Check.Equal(0, view.strikeDust.emitted, "Nothing is thrown while the charge winds up");
        HeadlessWorld.Advance(.5); f.Game.enemyCastEnds[e] = f.Game.Now() + .8; HeadlessWorld.Invoke(view, "Update");
        Check.Position(origin, view.transform.position, "Through the wind-up the view stands still");
        // The cast runs out: the view sets off at once, on its own, not waiting for the authority's position to move.
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0;
        HeadlessWorld.Invoke(view, "Update");
        Check.Equal(40, view.strikeDust.emitted, "Dust bursts from under the guard as it sets off");
        Check.True(HeardOf(view.voice, "Rush"), "The rush is heard");
        Check.True(!view.strikeFlash.gameObject.activeSelf, "Nothing has landed yet, so nothing shows on the ground");
        HeadlessWorld.Advance(.14); HeadlessWorld.Invoke(view, "Update");
        float part = Vector3.Distance(origin, view.transform.position);
        Check.True(part > .5f && part < 4f, "A seventh of a second in, it is part of the way: " + part.ToString("0.00") + " m");
        Check.True(view.strikeDust.emitted > 40, "It throws up more dust all along its rush: " + view.strikeDust.emitted + " grains so far");
        HeadlessWorld.Advance(.05); HeadlessWorld.Invoke(view, "Update");
        Check.True(Vector3.Distance(origin, view.transform.position) > part, "Gathering speed as it goes");
        for (int i = 0; i < 6; i++) { HeadlessWorld.Advance(.05); HeadlessWorld.Invoke(view, "Update"); }
        Check.Position(f.Game.enemyLungeTo[e], view.transform.position, "It arrives where the strike was aimed, and waits there for the authority to catch up");
        Check.True(view.strikeFlash.gameObject.activeSelf, "A flash shows where it landed");
        Check.True(HeardOf(view.voice, "Slam"), "And the landing is heard");
        Check.True(view.strikeDust.emitted >= 40 + 46, "In a cloud of its own dust: " + view.strikeDust.emitted + " grains in all");
        // The next snapshot says the same thing, a little apart: the view eases over to it.
        f.Game.enemyPositions[e] = f.Game.enemyLungeTo[e] + Vector3.right * .3f;
        HeadlessWorld.Advance(.8); HeadlessWorld.Invoke(view, "Update");
        Check.True(Vector3.Distance(f.Game.enemyPositions[e], view.transform.position) < .2f, "Once the hold is over the view follows the authority again");
        // The flash fades and goes.
        for (int i = 0; i < 12; i++) { HeadlessWorld.Advance(.1); HeadlessWorld.Invoke(view, "Update"); }
        Check.True(!view.strikeFlash.gameObject.activeSelf, "The flash does not stay");

        // A sweep: a fan of light on the ground in front of the guard, swung across the way it faces.
        f.Game.enemyShapes[e] = 2; f.Game.enemyCastEnds[e] = f.Game.Now() + .3; HeadlessWorld.Invoke(view, "Update");
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.strikeFlash.gameObject.activeSelf && view.strikeFlashShape.sharedMesh == view.strikeFan, "A sweep shows itself as a fan");
        Check.Near(1, Vector3.Dot(view.strikeFlash.up, Vector3.up), "Laid flat on the ground, its face turned up", .01f);
        Check.True(HeardOf(view.voice, "Sweep"), "A sweep is heard as air");
        Check.Equal(f.Game.enemyOrigins[e] + Vector3.up * .06f, view.strikeFlash.position, "Where the guard stood");

        // A shot: a lump of light leaves the guard's hand the moment the cast begins, and lands on the mark as it ends.
        view.strikeFlash.gameObject.SetActive(false);
        SLHCombatFX fx = SignatureKit(f); f.Clients[f.Owner.playerId].combatFX = fx;
        f.Game.enemyShapes[e] = 3; f.Game.enemyCastEnds[e] = f.Game.Now() + 1; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.strikeShot.gameObject.activeSelf, "The shot is in flight from the first moment of the cast");
        Check.Position(f.Game.enemyOrigins[e] + Vector3.up * 1.4f, view.strikeShot.position, "It leaves from the guard's hand");
        // Behind it, for every client alike, a bolt of light with its ribbon and its sparks (2026-12-26: a line stood
        // from the hand to the mark for a moment instead).
        Check.True(ShotsFlying(fx) == 1 && fx.ShotKindOf(ShotAt(fx)) == SLHCombatFX.ShotBolt, "A ribbon of light and a trail of sparks follow it");
        Check.Position(f.Game.enemyOrigins[e] + Vector3.up * 1.4f, fx.shots[ShotAt(fx)].position, "The bolt sets out from the same hand");
        Check.True(fx.shotRibbons[ShotAt(fx)].enabled, "With its ribbon begun");
        HeadlessWorld.Advance(.5); f.Game.enemyCastEnds[e] = f.Game.Now() + .5; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.strikeShot.position.y > f.Game.enemyOrigins[e].y + 1.5f, "Halfway, it is at the top of its lob");
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.True(!view.strikeShot.gameObject.activeSelf, "The shot is gone once it has landed");
        Check.True(view.strikeFlash.gameObject.activeSelf && view.strikeFlashShape.sharedMesh == view.strikeDisc && HeardOf(view.voice, "Blast"), "And it bursts where the mark stood");
        Check.Position(f.Game.enemyAims[e] + Vector3.up * .06f, view.strikeFlash.position, "On the mark");

        // A ring: the ring of the ground shows itself, whole, and the blow is felt near by.
        f.Game.enemyShapes[e] = 4; f.Game.enemyCastEnds[e] = f.Game.Now() + .3; HeadlessWorld.Invoke(view, "Update");
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.strikeFlashShape.sharedMesh == view.strikeRing && HeardOf(view.voice, "Slam"), "A ring shows itself as the ring of the ground, and lands with a heavy blow");
        int before = HeadlessWorld.Pulses.Count;
        f.Owner.Position = f.Game.enemyOrigins[e] + Vector3.right * 3; f.Game.enemyShapes[e] = 4; f.Game.enemyCastEnds[e] = f.Game.Now() + .3; HeadlessWorld.Invoke(view, "Update");
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; f.Use(f.Owner); HeadlessWorld.Invoke(view, "Update");
        Check.Equal(before + 2, HeadlessWorld.Pulses.Count, "A blow that breaks the ground near the local player is felt in both hands");
        f.Owner.Position = f.Game.enemyOrigins[e] + Vector3.right * 30;

        // A cross, a burn and a feint: cracks and lines, fire that outlasts the cast, and only a breath for a feint.
        f.Game.enemyShapes[e] = 5; f.Game.enemyCastEnds[e] = f.Game.Now() + .3; HeadlessWorld.Invoke(view, "Update");
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.strikeFlashShape.sharedMesh == view.strikeCracks && view.strikeLine.enabled, "A cross shows itself as cracks and lines of light");
        view.strikeFlash.gameObject.SetActive(false); view.strikeLine.enabled = false;
        f.Game.enemyShapes[e] = 6; f.Game.enemyCastEnds[e] = f.Game.Now() + .3; HeadlessWorld.Invoke(view, "Update"); HeadlessWorld.Invoke(view, "Update"); HeadlessWorld.Invoke(view, "Update");
        int embers = view.strikeFire.emitted;
        Check.True(embers > 0, "Fire rises from the mark while the ground burns");
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; int bursts = view.strikeDust.emitted; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.strikeFlashShape.sharedMesh == view.strikeDisc && view.strikeDust.emitted > bursts && HeardOf(view.voice, "Burn"), "A burn leaves its scorch, grit and its roar");
        view.strikeFlash.gameObject.SetActive(false); view.strikeDust.emitted = 0; view.strikeLine.enabled = false; view.voice.Played.Clear();
        f.Game.enemyShapes[e] = 7; f.Game.enemyCastEnds[e] = f.Game.Now() + .3; HeadlessWorld.Invoke(view, "Update");
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.True(!view.strikeFlash.gameObject.activeSelf && view.strikeDust.emitted == 0 && !view.strikeLine.enabled && !HeardOf(view.voice, "Slam") && !HeardOf(view.voice, "Blast"),
            "A feint lands nothing: no flash, no grit, no heavy sound");
        Check.True(HeardOf(view.voice, "Sweep") && view.voice.Played.Last().EndsWith("@0.30"), "Only a breath of air, quietly");

        // Held by vines: the shoots stand about the enemy for exactly as long as the authority holds it.
        HeadlessWorld.Advance(.4); f.Game.enemyRootUntil[e] = f.Game.Now() + 1; HeadlessWorld.Invoke(view, "Update");
        Check.True(view.vines.enabled, "The vines show while the enemy is held");
        f.Game.enemyRootUntil[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.True(!view.vines.enabled, "And go when it is let go");

        // Called off: the vines take the guard while it winds up a charge. The authority counts it; the view sets no
        // rush going, throws no dust, lands nothing, and stays where it is.
        Vector3 stood = view.transform.position;
        f.Game.enemyPositions[e] = stood; f.Game.enemyOrigins[e] = stood; f.Game.enemyAims[e] = stood + Vector3.forward * 4; f.Game.enemyLungeTo[e] = stood + Vector3.forward * 5;
        f.Game.enemyShapes[e] = 1; f.Game.enemyCastEnds[e] = f.Game.Now() + 1.3; HeadlessWorld.Invoke(view, "Update");
        int dust = view.strikeDust.emitted; view.voice.Played.Clear(); view.strikeFlash.gameObject.SetActive(false);
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; f.Game.enemyLungeTo[e] = stood; f.Game.enemyCancels[e]++; HeadlessWorld.Invoke(view, "Update");
        Check.Equal(dust, view.strikeDust.emitted, "A charge called off throws no dust");
        Check.True(!HeardOf(view.voice, "Rush") && !HeardOf(view.voice, "Slam"), "And is heard neither rushing nor landing");
        Check.True(!view.strikeFlash.gameObject.activeSelf, "And lands nothing");
        HeadlessWorld.Advance(.5); HeadlessWorld.Invoke(view, "Update");
        Check.Position(stood, view.transform.position, "The view stays where the guard stood");

        // A rush in motion, stopped by the vines: the view stops with the authority where it has got to, and lands
        // nothing there.
        f.Game.enemyAims[e] = stood + Vector3.forward * 4; f.Game.enemyLungeTo[e] = stood + Vector3.forward * 5;
        f.Game.enemyShapes[e] = 1; f.Game.enemyCastEnds[e] = f.Game.Now() + 1.3; HeadlessWorld.Invoke(view, "Update");
        f.Game.enemyShapes[e] = 0; f.Game.enemyCastEnds[e] = 0; HeadlessWorld.Invoke(view, "Update");
        Check.Equal(dust + 40, view.strikeDust.emitted, "A charge that runs its course sets off");
        HeadlessWorld.Advance(.1); HeadlessWorld.Invoke(view, "Update");
        float reached = Vector3.Distance(stood, view.transform.position);
        Check.True(reached > .5f && reached < 4f, "And is part of the way");
        f.Game.enemyPositions[e] = view.transform.position; f.Game.enemyLungeTo[e] = view.transform.position; f.Game.enemyLungeUntil[e] = 0;
        f.Game.enemyRootUntil[e] = f.Game.Now() + 1; f.Game.enemyCancels[e]++;
        HeadlessWorld.Invoke(view, "Update");
        int thrown = view.strikeDust.emitted; view.strikeFlash.gameObject.SetActive(false);
        HeadlessWorld.Advance(.4); HeadlessWorld.Invoke(view, "Update");
        Check.Equal(thrown, view.strikeDust.emitted, "The view stops rushing with the authority: no more dust");
        Check.True(!view.strikeFlash.gameObject.activeSelf && !HeardOf(view.voice, "Slam"), "And lands nothing where it stopped");
        Check.Position(f.Game.enemyPositions[e], view.transform.position, "And waits there for the authority");
    }

    // The kit of the skill signatures, out of plain test objects.
    // The kit of the skill signatures out of plain test objects: every shape, line, streak, burst, light and number
    // the runtime can reach, so that what it draws can be counted.
    private static SLHCombatFX SignatureKit(RuntimeFixture f)
    {
        SLHCombatFX fx = new GameObject("CombatFX").AddComponent<SLHCombatFX>();
        fx.game = f.Game; fx.player = f.Clients[1];
        for (int i = 0; i < fx.flashes.Length; i++)
        {
            fx.flashes[i] = new GameObject("Flash " + i).AddComponent<UnityEngine.MeshRenderer>();
            fx.flashes[i].gameObject.AddComponent<UnityEngine.MeshFilter>(); fx.flashes[i].gameObject.SetActive(false);
        }
        fx.discShapes = new UnityEngine.Mesh[] { new UnityEngine.Mesh("Disc"), new UnityEngine.Mesh("Ring"), new UnityEngine.Mesh("ThinRing"), new UnityEngine.Mesh("Cracks"), new UnityEngine.Mesh("Vines"), new UnityEngine.Mesh("Arc") };
        fx.pillars = new UnityEngine.MeshRenderer[3];
        for (int i = 0; i < fx.pillars.Length; i++) { fx.pillars[i] = new GameObject("Pillar " + i).AddComponent<UnityEngine.MeshRenderer>(); fx.pillars[i].gameObject.SetActive(false); }
        fx.dome = new GameObject("Dome").AddComponent<UnityEngine.MeshRenderer>(); fx.dome.gameObject.SetActive(false);
        for (int i = 0; i < fx.lines.Length; i++)
        {
            fx.lines[i] = new GameObject("Line " + i).AddComponent<UnityEngine.LineRenderer>();
            fx.halos[i] = new GameObject("Halo " + i).AddComponent<UnityEngine.LineRenderer>();
        }
        for (int i = 0; i < fx.travellers.Length; i++)
        {
            fx.travellers[i] = new GameObject("Traveller " + i).transform;
            fx.travellers[i].gameObject.AddComponent<UnityEngine.MeshFilter>();
            fx.travellerSkins[i] = fx.travellers[i].gameObject.AddComponent<UnityEngine.MeshRenderer>();
            fx.trails[i] = new GameObject("Trail " + i).AddComponent<UnityEngine.LineRenderer>();
            fx.travellers[i].gameObject.SetActive(false);
        }
        fx.travellerShapes = new UnityEngine.Mesh[] { new UnityEngine.Mesh("Orb"), new UnityEngine.Mesh("Bow"), new UnityEngine.Mesh("Arrow"), new UnityEngine.Mesh("ThinRing"), new UnityEngine.Mesh("Ring"), new UnityEngine.Mesh("Arc") };
        for (int i = 0; i < fx.sparks.Length; i++)
        {
            fx.sparks[i] = new GameObject("Sparks " + i).AddComponent<ParticleSystem>();
            fx.orbs[i] = new GameObject("Orbs " + i).AddComponent<ParticleSystem>();
            fx.motes[i] = new GameObject("Motes " + i).AddComponent<ParticleSystem>();
        }
        fx.whiteSparks = new GameObject("White sparks").AddComponent<ParticleSystem>();
        fx.smoke = new GameObject("Smoke").AddComponent<ParticleSystem>();
        fx.glows = new UnityEngine.Light[] { new GameObject("Glow 0").AddComponent<UnityEngine.Light>(), new GameObject("Glow 1").AddComponent<UnityEngine.Light>() };
        fx.burst = new GameObject("Burst light").AddComponent<UnityEngine.Light>();
        for (int i = 0; i < fx.numberTexts.Length; i++)
        {
            fx.numbers[i] = new GameObject("Number " + i).transform;
            fx.numbers[i].localScale = Vector3.one * .01f;
            fx.numberTexts[i] = fx.numbers[i].gameObject.AddComponent<UnityEngine.UI.Text>();
            fx.numbers[i].gameObject.SetActive(false);
        }
        fx.huntMark = new GameObject("Hunt mark").transform;
        fx.huntMark.gameObject.AddComponent<UnityEngine.MeshFilter>(); fx.huntMark.gameObject.AddComponent<UnityEngine.MeshRenderer>();
        fx.huntMark.gameObject.SetActive(false);
        fx.voice = new GameObject("Voice").AddComponent<UnityEngine.AudioSource>(); fx.soundBurst = new UnityEngine.AudioClip("Burst");
        // What flies from the weapons that strike at a distance, twelve shots as the generator builds them.
        for (int i = 0; i < SLHCombatFX.ShotCount; i++)
        {
            fx.shots[i] = new GameObject("Shot " + i).transform; fx.shots[i].gameObject.SetActive(false);
            fx.shotArrows[i] = new GameObject("Arrow"); fx.shotArrows[i].transform.parent = fx.shots[i]; fx.shotArrows[i].SetActive(false);
            fx.shotBolts[i] = new GameObject("Bolt"); fx.shotBolts[i].transform.parent = fx.shots[i]; fx.shotBolts[i].SetActive(false);
            fx.shotDiscs[i] = new GameObject("Disc"); fx.shotDiscs[i].transform.parent = fx.shots[i]; fx.shotDiscs[i].SetActive(false);
            fx.shotRibbons[i] = new GameObject("Ribbon").AddComponent<UnityEngine.LineRenderer>(); fx.shotRibbons[i].transform.parent = fx.shots[i];
            fx.shotSparks[i] = new GameObject("Sparks").AddComponent<ParticleSystem>(); fx.shotSparks[i].transform.parent = fx.shots[i];
            fx.shotHalos[i] = new GameObject("Halo").transform; fx.shotHalos[i].transform.parent = fx.shots[i]; fx.shotHalos[i].gameObject.SetActive(false);
            fx.shotSkins[i] = new UnityEngine.Material(); fx.shotGlows[i] = new UnityEngine.Material();
        }
        return fx;
    }
    private static int Showing(Transform[] shapes) { return shapes.Count(shape => shape.gameObject.activeSelf); }
    private static int Showing(UnityEngine.MeshRenderer[] shapes) { return shapes.Count(shape => shape.gameObject.activeSelf); }
    private static UnityEngine.Mesh Flying(SLHCombatFX fx) { return fx.travellers.First(shape => shape.gameObject.activeSelf).GetComponent<UnityEngine.MeshFilter>().sharedMesh; }
    private static UnityEngine.Mesh[] Flashes(SLHCombatFX fx) { return fx.flashes.Where(shape => shape.gameObject.activeSelf).Select(shape => shape.GetComponent<UnityEngine.MeshFilter>().sharedMesh).ToArray(); }
    // Every grain every burst has let go of.
    private static int Light(SLHCombatFX fx) { return fx.sparks.Sum(burst => burst.emitted) + fx.orbs.Sum(burst => burst.emitted) + fx.motes.Sum(burst => burst.emitted) + fx.whiteSparks.emitted + fx.smoke.emitted; }
    private static int Lines(SLHCombatFX fx) { return fx.lines.Count(line => line.enabled); }
    // The brightest light on the ground, from the pooled lights and the burst's own.
    private static float Glowing(SLHCombatFX fx) { return Mathf.Max(fx.glows.Max(lamp => lamp.intensity), fx.burst.intensity); }
    // The light left in the shapes still showing: a flash goes out by losing it, not by being switched off.
    private static float Power(SLHCombatFX fx) { return fx.flashes.Where(shape => shape.gameObject.activeSelf).Select(shape => shape.sharedMaterial.GetFloat("_Power")).Concat(new[] { 0f }).Max(); }
    // Long enough for everything showing to have faded, so that each signature is read on its own.
    private static void Settle(SLHCombatFX fx) { for (int i = 0; i < 9; i++) { HeadlessWorld.Advance(.2); HeadlessWorld.Invoke(fx, "Update"); } }
    private static int ShotsFlying(SLHCombatFX fx) { return Enumerable.Range(0, SLHCombatFX.ShotCount).Count(i => fx.ShotFlying(i)); }
    // The one shot on its way, by its place: the next shot takes the next place round, never the first.
    private static int ShotAt(SLHCombatFX fx) { return Enumerable.Range(0, SLHCombatFX.ShotCount).First(i => fx.ShotFlying(i)); }

    [Scenario("Shots: a bow's arrow, a staff's bolt and a thrown shield fly from the tip to the mark as things, with a ribbon and sparks behind them, and break where they land; others' and enemies' shots too; the traveller's own wound, healing, guard and lamp are seen as well as heard")]
    private static void Shots()
    {
        var f = new RuntimeFixture(); f.StartSolo(); f.Step(0.5);
        SLHCombatFX fx = SignatureKit(f);
        Vector3 from = new Vector3(2f, 1.4f, 3f), to = new Vector3(2f, 1f, 13f);
        // A bow's shot is an arrow in the bow's own green; it is the only thing of the three that shows.
        fx.Loose(13, from, to);
        Check.Equal(SLHCombatFX.ShotArrow, fx.ShotKindOf(0), "A bow looses an arrow");
        Check.Equal(5, fx.ShotHueOf(0), "In the bow's own hue, violet");
        Check.True(fx.shotArrows[0].activeSelf && !fx.shotBolts[0].activeSelf && !fx.shotDiscs[0].activeSelf, "The arrow is shown, and neither bolt nor shield");
        Check.True(fx.shots[0].gameObject.activeSelf && fx.ShotFlying(0) && ShotsFlying(fx) == 1, "The shot is in the world and on its way");
        Check.True(fx.shotRibbons[0].enabled && fx.shotRibbons[0].positionCount == 10, "With a ribbon of ten points behind it, begun at the hand");
        Check.Position(from, fx.shotRibbons[0].GetPosition(9), "The ribbon's far end gathers where the shot was loosed");
        Check.True(fx.shotHalos[0].gameObject.activeSelf, "And a halo about it");
        Check.Position(from, fx.shots[0].position, "It starts where it was loosed from");
        // Ten metres at the speed the script holds: on its way a sixth of a second, and no line standing from the tip.
        float flight = 10.2f / fx.shotSpeed;
        HeadlessWorld.Advance(flight * .5f); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.ShotFlying(0), "Half of that time later it is still on its way");
        Check.Near(8f, fx.shots[0].position.z, "Halfway", .2f);
        Check.True(fx.shots[0].position.y > from.y, "An arrow rises on its way");
        Check.True(fx.shots[0].forward.z > .95f, "And points the way it goes");
        Check.True(fx.shotSparks[0].emitted > 0, "It drops sparks as it goes");
        Check.True(Vector3.Distance(fx.shotRibbons[0].GetPosition(0), fx.shotRibbons[0].GetPosition(9)) > 2f, "Its ribbon is drawn out behind it");
        int before = Light(fx);
        HeadlessWorld.Advance(flight * .7f); HeadlessWorld.Invoke(fx, "Update");
        Check.True(!fx.ShotFlying(0) && !fx.shotArrows[0].activeSelf && !fx.shotHalos[0].gameObject.activeSelf, "Arrived, the arrow goes");
        Check.True(Light(fx) > before && Glowing(fx) > 0f, "And breaks where it landed: sparks and a light, not where it was loosed");
        Check.True(fx.sparks[5].emitted > 0, "In its own hue");
        Check.True(flight < .2f, "A shot is quick: ten metres in " + flight.ToString("F2") + " s");
        Check.True(fx.shotRibbons[0].enabled, "Its ribbon lingers a moment");
        HeadlessWorld.Advance(.3f); HeadlessWorld.Invoke(fx, "Update");
        Check.True(!fx.shotRibbons[0].enabled, "And then goes");
        // A staff's shot is a bolt of crimson that flies straight; a near shot is still seen to leave the hand, and a
        // far one is not long on the way.
        fx.Loose(SLHGame.Staff, from, to);
        Check.Equal(SLHCombatFX.ShotBolt, fx.ShotKindOf(1), "A staff looses a bolt");
        Check.Equal(6, fx.ShotHueOf(1), "In crimson");
        Check.True(fx.shotBolts[1].activeSelf && !fx.shotArrows[1].activeSelf, "The bolt is shown, and no arrow");
        Check.True(SameColour(new UnityEngine.Color(1f, .24f, .16f), fx.shotSkins[1].color), "The bolt's skin takes the hue of the shot");
        HeadlessWorld.Advance(flight * .5f); HeadlessWorld.Invoke(fx, "Update");
        Check.Near((from.y + to.y) * .5f, fx.shots[1].position.y, "A bolt flies straight: no rise", .01f);
        Settle(fx);
        fx.LooseShot(SLHCombatFX.ShotBolt, 0, from, from + Vector3.forward, 0f, 0f);
        int near = ShotAt(fx);
        HeadlessWorld.Advance((float)fx.shotLeast * .8); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.ShotFlying(near), "A shot at a mark a metre off is still seen to leave the hand");
        HeadlessWorld.Advance((float)fx.shotLeast * .4); HeadlessWorld.Invoke(fx, "Update");
        Check.True(!fx.ShotFlying(near), "And is there in the least time a shot may take");
        Settle(fx);
        fx.LooseShot(SLHCombatFX.ShotBolt, 0, from, from + Vector3.forward * 60f, 0f, 0f);
        int far = ShotAt(fx);
        HeadlessWorld.Advance((float)fx.shotMost * .9); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.ShotFlying(far), "A shot at a mark far off is still on its way at nine tenths of the most");
        HeadlessWorld.Advance((float)fx.shotMost * .3); HeadlessWorld.Invoke(fx, "Update");
        Check.True(!fx.ShotFlying(far), "And is there in the most, however far");
        Settle(fx);
        // The floating shields' strike is the traveller's shield thrown, spinning; an enemy's shot is a bolt loosed
        // over the time of its cast, lobbed.
        fx.Loose(12, from, to);
        int thrown = ShotAt(fx);
        Check.Equal(SLHCombatFX.ShotDisc, fx.ShotKindOf(thrown), "The floating shields throw a shield");
        Check.True(fx.shotDiscs[thrown].activeSelf, "The shield is shown");
        HeadlessWorld.Advance(.05f); HeadlessWorld.Invoke(fx, "Update");
        Check.True(Vector3.Angle(fx.shots[thrown].rotation * Vector3.up, Vector3.up) > 10f, "It spins as it flies: its own upright is turned off the world's");
        Settle(fx);
        fx.Loose(16, from, from + Vector3.forward * 9f);
        Check.Equal(SLHCombatFX.ShotArrow, fx.ShotKindOf(ShotAt(fx)), "The thrown spear flies as an arrow does");
        Settle(fx);
        fx.Loose(2, from, from + Vector3.forward * 9f);
        Check.Equal(SLHCombatFX.ShotDisc, fx.ShotKindOf(ShotAt(fx)), "The returning ring flies as a shield does, spinning");
        Settle(fx);
        fx.LooseShot(SLHCombatFX.ShotBolt, 4, from, to, 1.2f, 2.2f);
        int lobbed = ShotAt(fx);
        Check.Equal(4, fx.ShotHueOf(lobbed), "An enemy's shot is loosed in the hue given it");
        HeadlessWorld.Advance(.6f); HeadlessWorld.Invoke(fx, "Update");
        Check.Near(2.2f + (from.y + to.y) * .5f, fx.shots[lobbed].position.y, "Halfway over its cast, it is at the top of its lob", .01f);
        Settle(fx);
        // A shot aimed at an enemy names it, until it gets there.
        fx.LooseAt(13, from, to, 3);
        Check.True(fx.ShotArrival(3) > 0f && fx.ShotArrival(2) == 0f, "A shot aimed at an enemy tells when it gets there, and says nothing of any other");
        Settle(fx);
        Check.Near(0f, fx.ShotArrival(3), "And nothing once it has arrived");
        // Twelve shots, and the thirteenth takes the first's place.
        for (int i = 0; i < SLHCombatFX.ShotCount; i++) fx.Loose(3, from, to);
        Check.Equal(SLHCombatFX.ShotCount, ShotsFlying(fx), "Twelve shots may be in the air at once");
        fx.Loose(3, from, to);
        Check.Equal(SLHCombatFX.ShotCount, ShotsFlying(fx), "A thirteenth takes the first's place, and no more");
        Settle(fx);
        // The traveller's own weapon: a bow's normal attack looses a shot from its tip to the enemy and draws no
        // ribbon from a tip that only kicks back; a sword's swings its ribbon and strikes its sparks at once.
        SLHPlayer me = f.Clients[f.Owner.playerId]; me.combatFX = fx;
        var weaponObject = new GameObject("Weapon"); SLHWeapon weapon = weaponObject.AddComponent<SLHWeapon>();
        weapon.player = me;
        Transform tip = new GameObject("Tip").transform; tip.parent = weaponObject.transform; tip.position = from; weapon.bladeTip = tip;
        var trail = new GameObject("Slash").AddComponent<UnityEngine.LineRenderer>(); trail.transform.parent = weaponObject.transform; weapon.slashTrail = trail;
        weapon.weaponModels = new GameObject[SLHGame.WeaponCount];
        typeof(SLHWeapon).GetField("summoned", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(weapon, true);
        typeof(SLHWeapon).GetField("shownWeapon", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(weapon, 13);
        f.Game.enemyPositions[0] = to; f.Game.enemyActive[0] = true;
        HeadlessWorld.Invoke(weapon, "PlayAttack", false, 0);
        Check.True(ShotsFlying(fx) == 1, "A bow's normal attack looses a shot");
        int loosed = Enumerable.Range(0, SLHCombatFX.ShotCount).First(i => fx.ShotFlying(i));
        Check.True(fx.ShotKindOf(loosed) == SLHCombatFX.ShotArrow && fx.ShotHueOf(loosed) == 5, "An arrow, in the bow's own hue");
        Check.Position(from, fx.shots[loosed].position, "From the tip");
        Check.Near(10f, Vector3.Distance(fx.shots[loosed].position, to), "On its way to the enemy", 2f);
        Check.True(!trail.enabled, "No ribbon follows a tip that only kicks back");
        int sparksBefore = Light(fx);
        HeadlessWorld.Invoke(weapon, "PlayAttack", false, 0);
        Check.Equal(sparksBefore, Light(fx), "And no sparks rise at the mark before the shot is there");
        Settle(fx);
        typeof(SLHWeapon).GetField("shownWeapon", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(weapon, 0);
        var hit = new GameObject("Hit").AddComponent<ParticleSystem>(); weapon.hitEffect = hit;
        HeadlessWorld.Invoke(weapon, "PlayAttack", false, 0);
        Check.True(ShotsFlying(fx) == 0 && trail.enabled, "A sword's attack is a swing: no shot, its ribbon follows the tip");
        Check.True(hit.emitted == 12, "And its sparks rise at the mark at once");
        // Another's shot: a bow held in a VR hand, loosed as the authority timed their attack; a skill sets the time of
        // its last skill to the same moment and looses nothing.
        VRCPlayerApi mate = f.AddActor(2); int slot = f.Slot(mate);
        me.remoteWeaponRoots[slot] = new GameObject("Remote weapon").transform;
        me.remoteWeaponModels = new GameObject[4 * SLHGame.WeaponCount];
        f.Game.weaponOut[slot] = true; f.Game.weaponHeld[slot] = true; f.Game.weaponSlots[slot * 3] = 13;
        // Their body faces back the way; their hand points on along the way to the enemy: the hand's way is the shot's.
        mate.Position = new Vector3(4f, 0f, 2f); mate.Rotation = Quaternion.Euler(0f, 180f, 0f); mate.inVR = true;
        mate.SetTrackingData(VRCPlayerApi.TrackingDataType.RightHand, new Vector3(4f, 1.3f, 2f), Quaternion.Euler(90f, 0f, 0f));
        f.Game.enemyPositions[1] = new Vector3(4f, 0f, 14f); f.Game.enemyActive[1] = true; f.Game.enemyKinds[1] = 0;
        f.Use(f.Owner);
        double now = f.Game.Now();
        f.Game.lastSkill[slot] = now; f.Game.lastAttack[slot] = now;
        HeadlessWorld.Invoke(me, "UpdateRemoteWeapons");
        Check.Equal(0, ShotsFlying(fx), "A skill looses no shot: the authority's record of casts draws it");
        f.Game.lastAttack[slot] = now + 1;
        HeadlessWorld.Invoke(me, "UpdateRemoteWeapons");
        Check.True(ShotsFlying(fx) == 1, "A normal attack with a bow looses a shot");
        int flying = Enumerable.Range(0, SLHCombatFX.ShotCount).First(i => fx.ShotFlying(i));
        Check.True(fx.ShotKindOf(flying) == SLHCombatFX.ShotArrow, "An arrow");
        Check.Position(new Vector3(4f, 1.3f, 2f), fx.shots[flying].position, "From the weapon in their hand");
        Check.Near(12f, Vector3.Distance(fx.shots[flying].position, new Vector3(4f, 1f, 14f)), "Towards the enemy their hand points at", .5f);
        Settle(fx);
        // What the traveller feels is drawn about them too: a wound a breath of red, a healing green motes and light, a
        // blow stopped white sparks, the lamp relit a pillar of gold.
        HeadlessWorld.Invoke(me, "SenseFeedback");
        f.Game.health[0] = 80f; HeadlessWorld.Invoke(me, "SenseFeedback");
        Check.True(fx.dome.gameObject.activeSelf, "A wound is a breath of red about the traveller");
        Settle(fx);
        f.Game.health[0] = 90f; HeadlessWorld.Invoke(me, "SenseFeedback");
        Check.True(fx.motes[1].emitted > 0 && fx.dome.gameObject.activeSelf, "A wound closed is green motes about them and a soft light");
        Settle(fx);
        int white = fx.whiteSparks.emitted;
        f.Game.guardStops[0]++; HeadlessWorld.Invoke(me, "SenseFeedback");
        Check.True(fx.whiteSparks.emitted > white, "A blow stopped is white sparks from before them");
        f.Game.chapter = 1; f.Game.lampLit = true; f.Game.lampZones = new GameObject[7]; f.Game.lampZones[0] = new GameObject("Lamp");
        f.Game.lampZones[0].transform.position = new Vector3(9f, 0f, 40f);
        HeadlessWorld.Invoke(me, "SenseFeedback");
        Check.True(fx.pillars.Any(pillar => pillar.gameObject.activeSelf) && Glowing(fx) >= 7f, "The lamp relit is a pillar of gold and a light over the arena");
        f.Game.chapter = 0; f.Game.lampLit = false; f.Game.lampZones = null;
        Settle(fx);
        // The lamp itself burns for whoever has lit it: each stands cold until someone in the party has lit that chapter,
        // and the one lit in the chapter the party stands in burns from the moment it is repaired.
        SLHRegionMood mood = new GameObject("Mood").AddComponent<SLHRegionMood>(); mood.game = f.Game;
        mood.litLamps = new GameObject[7]; mood.unlitLamps = new GameObject[7];
        for (int c = 0; c < 7; c++)
        {
            mood.litLamps[c] = new GameObject("Lamp lit " + c); mood.litLamps[c].SetActive(false);
            mood.unlitLamps[c] = new GameObject("Lamp cold " + c);
        }
        HeadlessWorld.Invoke(mood, "LightLamps");
        Check.True(mood.unlitLamps.All(lamp => lamp.activeSelf) && mood.litLamps.All(lamp => !lamp.activeSelf), "With nobody having lit a lamp, all seven stand cold");
        f.Game.clearMasks[0] = 1 | (1 << 3);
        HeadlessWorld.Advance(.3f); HeadlessWorld.Invoke(mood, "LightLamps");
        Check.True(mood.litLamps[0].activeSelf && mood.litLamps[3].activeSelf && !mood.unlitLamps[0].activeSelf && mood.unlitLamps[1].activeSelf, "The chapters someone has lit burn, their cold crystals go, and the others stand cold still");
        f.Game.lampLit = true; f.Game.chapter = 2;
        HeadlessWorld.Advance(.3f); HeadlessWorld.Invoke(mood, "LightLamps");
        Check.True(mood.litLamps[1].activeSelf && !mood.unlitLamps[1].activeSelf, "The lamp of the chapter the party stands in burns from the moment it is repaired");
        Check.True(mood.LampLit(2) && mood.LampLit(4) && !mood.LampLit(3) && !mood.LampLit(0) && !mood.LampLit(8), "And only those");
    }


    [Scenario("Skill signatures: every client draws the cast the authority recorded, each weapon in its own layers of light")]
    private static void SkillSignatures()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Step(0.5);
        SLHCombatFX fx = SignatureKit(f);
        // The family of each weapon: what its skill looks like.
        int[][] families = { new[] { 0, 8 }, new[] { 1 }, new[] { 2, 12, 19 }, new[] { 3, 11, 17, 18 }, new[] { 4, 9, 15 }, new[] { 5, 13, 16 }, new[] { 6 }, new[] { 7, 10 }, new[] { 14 }, new[] { SLHGame.Staff } };
        for (int family = 0; family < families.Length; family++)
            foreach (int weapon in families[family]) Check.Equal(family, fx.Family(weapon), "Weapon " + weapon + " draws the signature of its family " + family);
        Check.True(!SameColour(fx.Element(1), fx.Element(0)) && !SameColour(fx.Element(4), fx.Element(5)) && !SameColour(fx.Element(6), fx.Element(3)), "Each element has its own colour");
        Check.True(!SameColour(fx.Element(SLHGame.Staff), fx.Element(4)), "The staff's crimson is not the hammer's orange");
        Vector3 point = new Vector3(3f, 0f, 3f);
        Action<int, int, int> cast = (weapon, target, hits) =>
        {
            f.Game.castSerial[0]++; f.Game.castWeapon[0] = weapon; f.Game.castTarget[0] = target; f.Game.castHits[0] = hits; f.Game.castPoint[0] = point;
            HeadlessWorld.Invoke(fx, "Update");
        };

        // The sword's wave: a crescent flies to the mark with a streak behind it, and a line of light runs on through
        // what stood behind it.
        int light = Light(fx);
        cast(0, 1, 1 | 4);
        Check.Equal("Arc", Flying(fx).name, "The sword's skill flies as a crescent");
        Check.Equal(1, fx.trails.Count(trail => trail.enabled), "With a streak behind it");
        Check.Equal(1, Lines(fx), "And a line running on through the enemies behind its mark");
        Check.Equal(1, fx.halos.Count(line => line.enabled), "Each line a bright core in a soft halo");
        Check.Equal(light, Light(fx), "Nothing has burst yet: the wave is still flying");
        HeadlessWorld.Advance(.3); HeadlessWorld.Invoke(fx, "Update");
        Check.Equal(0, Showing(fx.travellers), "The crescent is gone once it has arrived");
        UnityEngine.Mesh[] broke = Flashes(fx);
        Check.True(broke.Any(mesh => mesh.name == "Disc") && broke.Any(mesh => mesh.name == "Ring"), "It breaks in a white-hot core and a ring on the ground");
        Check.True(broke.All(mesh => mesh.name != "Cracks"), "And leaves the ground whole: that is the hammer's");
        Check.True(Light(fx) > light + 100, "In a burst of gold sparks, orbs and motes");
        Check.True(Glowing(fx) > 2f, "And the ground is lit where it landed");
        float bright = Power(fx);
        HeadlessWorld.Advance(.2); HeadlessWorld.Invoke(fx, "Update");
        Check.True(Power(fx) < bright && Power(fx) > 0f, "The shapes go out by losing their light, a little at a time");
        Settle(fx);
        Check.Equal(0, Showing(fx.flashes), "Until none is showing");
        Check.Equal(0f, Glowing(fx), "And the light on the ground with them");
        cast(0, 1, 1 << 1);
        Check.Equal(0, Lines(fx), "With nothing behind its mark, the wave runs on no further");
        Settle(fx);

        // The lance: lightning from the hand to the enemy in three strokes, and a leap to each enemy it chained to,
        // each bolt a bright core in a soft halo.
        f.Game.enemyActive[2] = true; f.Game.enemyActive[3] = true; f.Game.enemyActive[5] = true;
        cast(6, 2, (1 << 2) | (1 << 5) | (1 << 3));
        Check.Equal(5, Lines(fx), "Five bolts: three to the enemy struck, and one leap to each it chained to");
        Check.Equal(5, fx.halos.Count(line => line.enabled), "Each in a core and a halo");
        Settle(fx);
        Check.Equal(0, Lines(fx), "The lightning does not stay");

        // The hammer: the ground cracks, a ring and a pillar stand up out of it, dust rises, and the blow is felt by a
        // player standing near.
        int pulses = HeadlessWorld.Pulses.Count;
        f.Owner.Position = point + Vector3.right * 3;
        light = Light(fx);
        cast(4, 0, 1);
        broke = Flashes(fx);
        Check.True(broke.Any(mesh => mesh.name == "Cracks") && broke.Any(mesh => mesh.name == "Ring"), "The hammer cracks the ground and sends a ring out from it");
        Check.Equal(1, Showing(fx.pillars), "And stands a pillar of light on it");
        Check.True(Light(fx) > light + 180, "In a burst of orange with a white-hot core");
        Check.True(fx.smoke.emitted > 0, "And dust");
        Check.Equal(pulses + 2, HeadlessWorld.Pulses.Count, "And the local player feels it in both hands when they stand near");
        HeadlessWorld.Advance(.15); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.pillars.First(pillar => pillar.gameObject.activeSelf).transform.localScale.y > 3f, "The pillar is a tall one");
        f.Owner.Position = point + Vector3.right * 30; pulses = HeadlessWorld.Pulses.Count;
        Settle(fx);
        cast(4, 0, 1);
        Check.Equal(pulses, HeadlessWorld.Pulses.Count, "And not when they stand far off");
        Settle(fx);

        // Vines: shoots grow out of the ground under the enemy, and the ground glows green.
        cast(1, 0, 1);
        broke = Flashes(fx);
        Check.True(broke.Any(mesh => mesh.name == "Vines") && broke.Any(mesh => mesh.name == "Disc"), "The vines stand in a green glow");
        Check.True(Glowing(fx) > 1f, "That lights the ground");
        Settle(fx);

        // The tide: two ripples run out one after the other, a short pillar of spray stands, and the ground is lit blue.
        cast(3, 0, 1);
        broke = Flashes(fx);
        Check.Equal(2, broke.Count(mesh => mesh.name == "Ring"), "Two ripples");
        Check.True(broke.Any(mesh => mesh.name == "Disc") && Showing(fx.pillars) == 1, "A pool of water and a pillar of spray");
        Settle(fx);

        // The bow: an arrow flies to the mark, and the hunter's ring hangs over the enemy while the mark lasts.
        f.Game.enemyActive[1] = true; f.Game.enemyPositions[1] = point;
        f.Game.enemyMarkedUntil[1] = f.Game.Now() + 8;
        cast(5, 1, 1 << 1);
        Check.Equal("Arrow", Flying(fx).name, "The bow's skill flies as an arrow");
        HeadlessWorld.Advance(.3); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.huntMark.gameObject.activeSelf, "The hunter's ring hangs over the marked enemy");
        Check.True(Vector3.Distance(fx.huntMark.transform.position, f.Game.enemyPositions[1] + Vector3.up * 2.6f) < .2f, "Just over its head");
        Settle(fx);
        f.Game.enemyMarkedUntil[1] = 0; HeadlessWorld.Invoke(fx, "Update");
        Check.True(!fx.huntMark.gameObject.activeSelf, "And is gone with the mark");
        Settle(fx);

        // The ring: it flies out, strikes, and comes back to the hand, leaving ghosts of itself where it struck.
        cast(2, 0, 1 << 0);
        Check.Equal("Ring", Flying(fx).name, "The ring flies out as a ring");
        HeadlessWorld.Advance(.3); HeadlessWorld.Invoke(fx, "Update");
        Check.Equal(1, Showing(fx.travellers), "It is on its way back");
        broke = Flashes(fx);
        Check.True(broke.Count(mesh => mesh.name == "ThinRing") >= 2, "Leaving ghosts of itself where it struck");
        Settle(fx);

        // The lantern: a dome of warm light over the spot, out to its edge.
        cast(7, 0, 1);
        Check.True(fx.dome.gameObject.activeSelf, "A dome stands over the spot");
        HeadlessWorld.Advance(.15); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.dome.transform.localScale.x > 6f, "Growing to cover the ward");
        Check.True(Glowing(fx) > 2f, "Lit from inside");
        Settle(fx);
        Check.True(!fx.dome.gameObject.activeSelf, "And gone with the moment");

        // The hidden staff's burst: a streak to the mark, a white-hot core, three rings out to eighteen metres, a
        // pillar fourteen metres tall, a cloud of embers and smoke, the whole arena lit, and the sound of it.
        pulses = HeadlessWorld.Pulses.Count;
        f.Owner.Position = point + Vector3.right * 12;
        light = Light(fx);
        cast(SLHGame.Staff, 0, 1 | 2 | 4);
        broke = Flashes(fx);
        Check.Equal(3, broke.Count(mesh => mesh.name == "Ring"), "Three rings run out");
        Check.True(broke.Any(mesh => mesh.name == "Disc") && Showing(fx.pillars) == 1, "On a white-hot core, with a pillar standing");
        Check.True(Light(fx) > light + 300, "In a cloud of crimson embers and sparks");
        Check.True(fx.burst.intensity > 6f, "The burst's own light, felt across the arena");
        Check.Equal(pulses + 2, HeadlessWorld.Pulses.Count, "Felt in both hands twelve metres off");
        Check.True(fx.voice.Played.Any(entry => entry.StartsWith("Burst@", StringComparison.Ordinal)), "And heard where it landed");
        HeadlessWorld.Advance(.2); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.pillars.First(pillar => pillar.gameObject.activeSelf).transform.localScale.y > 10f, "The pillar is twelve metres tall");
        Settle(fx);
        Check.Equal(0f, Glowing(fx), "The burst's light goes out");

        // Numbers: a plain blow in ivory, a skill's in ember and larger, one struck home in gold with a mark, several
        // blows in one number that says how many, a big one larger still; each rises and goes, and the ten are reused.
        fx.Number(1, point, 36, 0, 1);
        Check.Equal("36", fx.numberTexts[0].text, "A plain blow is its number");
        Check.True(SameColour(fx.numberTexts[0].color, new Color(.94f, .9f, .8f)), "In ivory");
        fx.Number(1, point, 48, 1, 1);
        Check.Equal("48", fx.numberTexts[1].text, "A skill's blow is its number");
        Check.True(fx.numberTexts[1].color.r > fx.numberTexts[1].color.g, "In ember");
        fx.Number(2, point, 20, 2, 3);
        Check.Equal("20 ×3!", fx.numberTexts[2].text, "Three blows between two snapshots are one number, saying how many, and marked as struck home");
        // Past the first instant, when each stands at its size.
        HeadlessWorld.Advance(.3); HeadlessWorld.Invoke(fx, "Update");
        float plain = fx.numbers[0].transform.localScale.x, skill = fx.numbers[1].transform.localScale.x;
        Check.True(skill > plain, "A skill's number is larger than a plain one's");
        fx.Number(3, point, 400, 1, 1);
        HeadlessWorld.Invoke(fx, "Update");
        Vector3 born = fx.numbers[3].transform.position;
        HeadlessWorld.Advance(.3); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.numbers[3].transform.localScale.x > skill, "A very large number is larger still");
        HeadlessWorld.Advance(.5); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.numbers[3].transform.position.y > born.y + .3f && fx.numbers[3].transform.position.y < born.y + .5f, "Each rises a little: up the front of the body, and no further than a plate's underside");
        HeadlessWorld.Advance(.5); HeadlessWorld.Invoke(fx, "Update");
        Check.Equal(0, Showing(fx.numbers), "And goes");
        for (int i = 0; i < 14; i++) fx.Number(1, point, 10, 0, 1);
        Check.True(Showing(fx.numbers) <= 10, "Ten numbers, used in turn");
        fx.Word(point, "部位破坏", 2);
        Check.True(fx.numberTexts.Any(text => text.text == "部位破坏"), "A word over a mark");
        Settle(fx);

        // A plain strike for the striker's own client: a small ring facing them, sparks, and a breath of light.
        light = Light(fx);
        fx.Strike(0, point + Vector3.up);
        Check.True(Flashes(fx).Any(mesh => mesh.name == "ThinRing"), "A ring where it landed");
        Check.True(Light(fx) > light, "Sparks");
        Check.True(Glowing(fx) > 0f, "And a breath of light");
        Settle(fx);

        // An enemy beaten: a cloud of light where it stood.
        int motes = fx.motes[0].emitted;
        fx.Motes(point, 70);
        Check.Equal(motes + 70, fx.motes[0].emitted, "In motes of gold");
        Settle(fx);

        // In VR the same look with two fifths fewer sparks.
        f.Owner.inVR = true;
        HeadlessWorld.Invoke(fx, "Update");
        light = Light(fx);
        cast(4, 0, 1);
        int desktop = 120 + 30 + 40 + 60, inVR = Light(fx) - light;
        Check.True(inVR < desktop && inVR >= (int)(desktop * .6f) - 4, "Fewer grains, the same signature: " + inVR + " against " + desktop);
        f.Owner.inVR = false;
    }

    private static void ExerciseBossMechanic(RuntimeFixture f, int chapter)
    {
        if (chapter == 1)
        {
            f.Node(f.Owner, 0);
            Check.True((f.Game.bossMechanicMask & 1) != 0, "Cut seedbed root via actual node");
            f.Owner.Position = f.Game.NodePosition(0) + Vector3.forward * 3;
            f.Step(3.5);
            Check.True(f.Game.enemyBreakUntil[6] > f.Game.Now(), "Deer charge hits prepared root and exposes core");
        }
        else if (chapter == 2)
        {
            f.Node(f.Owner, 0);
            f.RetreatAndStep(0.5);
            f.Owner.Position = f.Game.ArenaPosition() + Vector3.forward * 8;
            f.Step(3);
            Check.True(f.Game.bossTrial > 0 && f.Game.enemyBreakUntil[6] > f.Game.Now(), "Closing wind gate drops gryphon");
        }
        else if (chapter == 3)
        {
            f.Owner.Position = f.Game.ArenaPosition() + Vector3.forward * 8;
            f.Step(2.2);
            Check.True(f.Game.bossMechanicUntil > f.Game.Now(), "Jellyfish starts water draw");
            f.Node(f.Owner, 0); f.Node(f.Owner, 1);
            Check.True(f.Game.enemyBreakUntil[6] > f.Game.Now(), "Freeze two streams exposes jellyfish");
        }
        else if (chapter == 4)
        {
            foreach (int n in new[] { 0, 1, 2, 3 }) f.Node(f.Owner, n);
            Check.True(f.Game.enemyBreakUntil[6] > f.Game.Now(), "Cool and break both armor sides exposes furnace");
        }
        else if (chapter == 5)
        {
            int trueNode = f.Game.bossTrueIndex;
            f.Node(f.Owner, trueNode);
            f.Node(f.Owner, f.Game.bossTrueIndex);
            Check.True(f.Game.enemyMarkedUntil[6] > f.Game.Now(), "Identify real dancer marks true body");
            Check.True(f.Game.enemyBreakUntil[6] > f.Game.Now(), "Two true identifications expose dancer");
        }
        else if (chapter == 6)
        {
            foreach (int n in new[] { 0, 1, 2 }) f.Node(f.Owner, n);
            Check.True(f.Game.enemyBreakUntil[6] > f.Game.Now(), "Three energized rods expose thunder boss");
        }
        else
        {
            FightToFraction(f, 0.665f);
            Check.Equal(2, f.Game.bossPhase, "Final boss enters six-lamp phase");
            for (int pair = 0; pair < 3; pair++)
            {
                f.Node(f.Owner, pair * 2); f.Node(f.Owner, pair * 2 + 1);
                Check.Equal(pair + 1, f.Game.bossTrial, "Final sequential echo pair completed");
                Check.True(f.Game.enemyBreakUntil[6] > f.Game.Now(), "Echo pair exposes core");
            }
            FightToFraction(f, 0.333f);
            Check.Equal(3, f.Game.bossPhase, "Final boss enters blackout phase");
            Check.Equal(0, f.Game.bossMechanicMask, "Final echo markers clear before safety lamps light");
            f.Node(f.Owner, 0);
            Check.Equal(1, f.Game.bossLights, "Solo lights one safety node");
            f.Owner.Position = f.Game.NodePosition(0);
            f.Step(8.5);
            Check.Equal(4, f.Game.bossTrial, "Blackout resolved by safety lamp");
            Check.Near(0, f.Game.bossChargeUntil, "Successful blackout does not schedule another long phase");
            Check.True(f.Game.enemyBreakUntil[6] > f.Game.Now(), "Final output window after blackout");
        }
    }
    private static void FightToFraction(RuntimeFixture f, float fraction)
    {
        int budget = 4000;
        while (f.Game.enemyHealth[6] / f.Game.enemyMaxHealth[6] > fraction && --budget > 0)
        { f.Attack(f.Owner, 6); f.RetreatAndStep(1.25); }
        Check.True(budget > 0, "Boss reaches required fraction via actual attack damage");
    }
    [Scenario("Redeem code: the stele gives the hidden staff only to the one who cuts the right code, once, and it is saved with them")]
    private static void RedeemCode()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        VRCPlayerApi mate = f.AddActor(2);
        SLHPlayer me = f.Clients[f.Owner.playerId];
        SLHRedeemStele stele = new GameObject("Stele").AddComponent<SLHRedeemStele>();
        stele.game = f.Game; stele.player = me; me.stele = stele;
        stele.places = new UnityEngine.UI.Text[6];
        for (int i = 0; i < 6; i++) stele.places[i] = new GameObject("Place" + i).AddComponent<UnityEngine.UI.Text>();
        stele.answer = new GameObject("Answer").AddComponent<UnityEngine.UI.Text>();
        HeadlessWorld.Invoke(stele, "Start"); HeadlessWorld.Invoke(stele, "Update");
        f.Game.steleAt = f.Owner.Position;
        // Nobody starts with the staff, and nothing in the catalogue gives it: not forged, not crafted, not a starting weapon.
        Check.True(!f.Game.HasWeapon(0, SLHGame.Staff) && !f.Game.HasWeapon(f.Slot(mate), SLHGame.Staff), "Nobody starts with the staff");
        Check.Equal("爆裂法杖", f.Game.WeaponName(SLHGame.Staff), "It has a name of its own, not the traveller sword's");
        Check.Equal(6, f.Game.WeaponFamily(SLHGame.Staff), "And a family of its own, not the shields'");
        Check.Equal("秘藏", f.Game.FamilyName(6), "Which is called the hidden");
        string[] fields = f.Game.PackSlot(0).Split('|');
        Check.Equal("20", fields[28], "The record's left-hand field is still where it was");
        Check.Equal("0", fields[29], "And its last field says: no staff");
        // The keys cut digits into the places, six at most; the wipe clears them.
        foreach (int key in new[] { 2, 4, 5, 2, 0, 7, 9 }) f.Action(f.Owner, 31, key);
        Check.Equal("245207", Cut(stele), "Six digits are cut, in order, and a seventh is not taken");
        Check.Equal(0, f.Game.redeemSerial[0], "Nothing has been asked yet");
        f.Action(f.Owner, 31, 10);
        Check.Equal("", Cut(stele), "The wipe clears the places");
        // The stele asks only about a whole code.
        f.Action(f.Owner, 31, 1); f.Action(f.Owner, 31, 11);
        Check.Equal(0, f.Game.redeemSerial[0], "A digit short of a code, nothing is asked");
        Check.Equal("刻满六个数字。", stele.answer.text, "And the stele says why");
        // A wrong code is taken to the authority, answered, and gives nothing.
        foreach (int key in new[] { 1, 1, 1, 1, 1, 1 }) f.Action(f.Owner, 31, key);
        f.Action(f.Owner, 31, 11);
        Check.Equal(1, f.Game.redeemSerial[0], "The wrong code was taken to the authority");
        HeadlessWorld.Invoke(stele, "Update");
        Check.Equal(1, f.Game.redeemAnswer[0], "And answered: no");
        Check.Equal("石碑没有回应。", stele.answer.text, "In the stele's own words");
        Check.True(!f.Game.HasWeapon(0, SLHGame.Staff), "Nothing is given for a wrong code");
        // The stele takes one code in four seconds.
        foreach (int key in new[] { 2, 4, 5, 2, 0, 7 }) f.Action(f.Owner, 31, key);
        f.Action(f.Owner, 31, 11);
        Check.Equal(1, f.Game.redeemSerial[0], "The right code, cut too soon, is not even asked");
        f.Step(4.1);
        f.Action(f.Owner, 31, 11);
        Check.Equal(2, f.Game.redeemSerial[0], "Cut again once the stele woke, it is asked");
        HeadlessWorld.Invoke(stele, "Update");
        Check.Equal(3, f.Game.redeemAnswer[0], "And answered: given");
        Check.True(f.Game.HasWeapon(0, SLHGame.Staff), "The staff is this traveller's now");
        Check.Equal("", Cut(stele), "The places are wiped of the code that worked");
        Check.True(stele.answer.text.Contains("爆裂法杖"), "And the stele says what it gave");
        Check.Equal("爆裂法杖已收入行囊：打开行囊，把它放进快捷位。", (string)typeof(SLHPlayer).GetField("localMessage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(me), "In the traveller's own ear, where to find it");
        // It is saved with the record.
        f.Accept(f.Owner); me.FlushSave();
        string saved = PlayerData.Strings[(1, me.saveKey)];
        Check.Equal("1", saved.Split('|')[29], "The record says the staff was redeemed");
        Check.Equal("5", saved.Split('|')[0], "In the record's fifth version");
        Check.True(me.ValidRecord(saved), "Which this build reads back");
        // Once given, it is not given again.
        f.Step(4.1);
        foreach (int key in new[] { 2, 4, 5, 2, 0, 7 }) f.Action(f.Owner, 31, key);
        f.Action(f.Owner, 31, 11);
        HeadlessWorld.Invoke(stele, "Update");
        Check.Equal(2, f.Game.redeemAnswer[0], "The right code again is answered: already yours");
        Check.Equal(1, f.Game.staffOwned[0], "And nothing is given twice");
        // It is theirs alone. Another traveller has to cut the code for themselves, and only from beside the stele.
        Check.True(!f.Game.HasWeapon(f.Slot(mate), SLHGame.Staff), "The staff does not pass to a neighbour");
        mate.Position = f.Owner.Position + new Vector3(30, 0, 0);
        int mateSerial = f.Game.redeemSerial[f.Slot(mate)];
        f.Rpc(mate, "RequestRedeem", 245207);
        Check.Equal(mateSerial, f.Game.redeemSerial[f.Slot(mate)], "A code sent from away from the stele is not taken");
        f.Game.steleAt = mate.Position;
        f.Rpc(mate, "RequestRedeem", 245207);
        Check.Equal(mateSerial + 1, f.Game.redeemSerial[f.Slot(mate)], "Sent from beside it, the code is taken");
        Check.Equal(3, f.Game.redeemAnswer[f.Slot(mate)], "And answered for them");
        Check.True(f.Game.HasWeapon(f.Slot(mate), SLHGame.Staff), "The staff is theirs too now, each by their own code");
        // Five wrong codes in a row shut the stele for a minute.
        var g = new RuntimeFixture(); g.StartSolo(); g.Game.steleAt = g.Owner.Position;
        for (int attempt = 0; attempt < 5; attempt++) { g.Rpc(g.Owner, "RequestRedeem", 100000 + attempt); g.Step(4.1); }
        Check.Equal(5, g.Game.redeemSerial[0], "Five wrong codes were each taken");
        Check.Equal(1, g.Game.redeemAnswer[0], "And each refused");
        g.Rpc(g.Owner, "RequestRedeem", 245207);
        Check.Equal(5, g.Game.redeemSerial[0], "The sixth, the right one, is not taken: the stele is shut for a minute");
        g.Step(61);
        g.Rpc(g.Owner, "RequestRedeem", 245207);
        Check.Equal(6, g.Game.redeemSerial[0], "A minute later it is taken");
        Check.True(g.Game.HasWeapon(0, SLHGame.Staff), "And it gives the staff");
        // Records: a staff in a quick slot needs the flag, and the flag needs the record's fourth version.
        var h = new RuntimeFixture();
        VRCPlayerApi stranger = h.AddActor(3, restore: false, join: false);
        PlayerData.Strings[(3, h.Clients[3].saveKey)] = Record3((9, SLHGame.Staff));
        h.Restore(stranger);
        Check.True(h.Clients[3].storageError, "A version 3 record with the staff in a quick slot is refused");
        var j = new RuntimeFixture();
        VRCPlayerApi other = j.AddActor(4, restore: false, join: false);
        PlayerData.Strings[(4, j.Clients[4].saveKey)] = Record4((9, SLHGame.Staff));
        j.Restore(other);
        Check.True(j.Clients[4].storageError, "So is a version 4 record with the staff in a slot but no flag");
        Check.True(!j.Clients[4].ValidRecord(Record4((29, 2))), "And a flag that is neither yes nor no");
        var k = new RuntimeFixture();
        VRCPlayerApi keeper = k.AddActor(5, restore: false, join: false);
        PlayerData.Strings[(5, k.Clients[5].saveKey)] = Record4((9, SLHGame.Staff), (29, 1));
        k.Restore(keeper); k.Join(keeper);
        Check.True(!k.Clients[5].storageError && k.Slot(keeper) >= 0, "The flag with the staff in a slot is a good record");
        Check.True(k.Game.HasWeapon(k.Slot(keeper), SLHGame.Staff) && k.Game.EquippedWeapon(k.Slot(keeper)) == SLHGame.Staff, "And the staff comes back in its quick slot");
        Check.True(k.Game.StarterOpen(k.Slot(keeper)), "Owning the staff does not close the choice of a starting weapon");
        var m = new RuntimeFixture();
        VRCPlayerApi old = m.AddActor(6, restore: false, join: false);
        PlayerData.Strings[(6, m.Clients[6].saveKey)] = Record3();
        m.Restore(old); m.Join(old);
        Check.True(!m.Clients[6].storageError && m.Slot(old) >= 0 && !m.Game.HasWeapon(m.Slot(old), SLHGame.Staff), "A version 3 record still joins, without the staff");
    }
    private static string Cut(SLHRedeemStele stele)
    {
        string cut = "";
        foreach (UnityEngine.UI.Text place in stele.places) if (place.text != "·") cut += place.text;
        return cut;
    }

    [Scenario("Burst staff: the hidden staff's spell levels everything within six metres of where it lands, for 60 focus and a ten-second wait")]
    private static void BurstStaff()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        // Without the staff redeemed it is nobody's: it cannot even be put in a quick slot.
        f.Action(f.Owner, 18, SLHGame.Staff);
        Check.True(f.Game.weaponSlots[0] != SLHGame.Staff, "The staff cannot be chosen by anyone who has not redeemed it");
        f.Game.staffOwned[0] = 1;
        f.Game.weaponSlots[0] = SLHGame.Staff; f.Summon(f.Owner, 0); f.Step(0.3);
        Check.Equal(SLHGame.Staff, f.Game.WeaponInHand(0), "Redeemed, the staff can be called for");
        Check.True(f.Game.combat.IsRanged(SLHGame.Staff) && f.Game.OffHandAllowed(SLHGame.Staff), "It strikes at a distance, in one hand, so a shield may go in the other");
        Check.Near(20f, f.Game.combat.WeaponRange(SLHGame.Staff), "Twenty metres");
        Check.Near(.8f, f.Game.combat.WeaponCooldown(SLHGame.Staff), "Its bolt every 0.8 s");
        Check.Near(SLHCombat.BurstAgain, f.Game.combat.SkillRepeat(SLHGame.Staff), "Its burst once in ten seconds");
        Check.Near(.8f, f.Game.combat.SkillCooldown(0, SLHGame.Staff), "And a hold may send it 0.8 s after its swing");
        Check.Near(1.2f, f.Game.combat.SkillRepeat(0), "Every other weapon still repeats in 1.2 s");
        Check.Equal(1, f.Game.BlockQuality(SLHGame.Staff), "It catches a blow like a blade");
        // In a chapter, standing ten metres before a guard, with two more near it and one further on.
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        Vector3 centre = f.Game.EncounterPosition();
        Vector3 stand = centre + new Vector3(0, 0, -10);
        f.Owner.Position = stand; f.Owner.Rotation = Quaternion.identity;
        for (int e = 0; e < 7; e++) f.Game.enemyActive[e] = false;
        for (int e = 0; e < 3; e++) { f.Game.enemyActive[e] = true; f.Game.enemyKinds[e] = 0; f.Game.enemyHealth[e] = f.Game.enemyMaxHealth[e] = 1000; f.Game.enemyCastEnds[e] = 0; f.Game.enemyNextAttacks[e] = 1e9; f.Game.enemyRootUntil[e] = f.Game.Now() + 100; }
        f.Game.enemyPositions[0] = centre; f.Game.enemyPositions[1] = centre + new Vector3(2, 0, 1); f.Game.enemyPositions[2] = centre + new Vector3(0, 0, 7.5f);
        f.Game.focus[0] = 100; int serial = f.Game.castSerial[0];
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Near(600, f.Game.enemyHealth[0], "The guard aimed at takes the burst");
        Check.Near(600, f.Game.enemyHealth[1], "So does everything within six metres of it");
        Check.Near(1000, f.Game.enemyHealth[2], "Nothing beyond that");
        Check.Equal(serial + 1, f.Game.castSerial[0], "The cast is on record");
        Check.Equal(SLHGame.Staff, f.Game.castWeapon[0], "As the staff's");
        Check.Equal(0, f.Game.castTarget[0], "On the guard aimed at");
        Check.Equal(1 | 2, f.Game.castHits[0], "Touching both");
        Check.Position(centre, f.Game.castPoint[0], "Where it landed");
        Check.Near(40, f.Game.focus[0], "For sixty focus");
        Check.True(f.Game.enemyBreakUntil[0] > f.Game.Now() && f.Game.enemyBreakUntil[1] > f.Game.Now(), "The burst breaks whatever it does not kill");
        // Ten seconds before it may be cast again.
        f.Game.focus[0] = 100; f.Step(1);
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Near(600, f.Game.enemyHealth[0], "A second burst inside the ten seconds strikes nothing");
        Check.Equal(serial + 1, f.Game.castSerial[0], "And is not on record");
        Check.Near(100, f.Game.focus[0], "Nor does it cost anything");
        f.Step(9.2);
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Near(200, f.Game.enemyHealth[0], "After the ten seconds it is cast again");
        // It takes its focus.
        f.Step(10.1); f.Game.focus[0] = 59;
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Near(200, f.Game.enemyHealth[0], "With less than sixty focus the burst is not cast");
        Check.Near(59, f.Game.focus[0], "And costs nothing");
        // Cast at the ground: it lands eight metres ahead, as far as the way is clear, and bursts there.
        f.Game.enemyActive[0] = f.Game.enemyActive[1] = f.Game.enemyActive[2] = false;
        f.Game.enemyActive[3] = true; f.Game.enemyKinds[3] = 0; f.Game.enemyHealth[3] = f.Game.enemyMaxHealth[3] = 1000; f.Game.enemyCastEnds[3] = 0; f.Game.enemyNextAttacks[3] = 1e9;
        f.Game.enemyActive[4] = true; f.Game.enemyKinds[4] = 0; f.Game.enemyHealth[4] = f.Game.enemyMaxHealth[4] = 1000; f.Game.enemyCastEnds[4] = 0; f.Game.enemyNextAttacks[4] = 1e9;
        f.Game.enemyPositions[3] = stand + new Vector3(1, 0, 8); f.Game.enemyPositions[4] = stand + new Vector3(0, 0, 16.5f);
        f.Game.enemyRootUntil[3] = f.Game.enemyRootUntil[4] = f.Game.Now() + 100;
        f.Game.focus[0] = 100; f.Step(10.1); serial = f.Game.castSerial[0];
        f.Rpc(f.Owner, "RequestAttack", -1, true);
        Check.Near(600, f.Game.enemyHealth[3], "The guard standing where the burst lands takes it");
        Check.Near(1000, f.Game.enemyHealth[4], "The one further on does not");
        Check.Equal(-1, f.Game.castTarget[0], "No guard was aimed at");
        Check.Position(stand + new Vector3(0, 0, SLHCombat.BurstReach), f.Game.castPoint[0], "It landed eight metres ahead");
        // Armour is nothing to it.
        f.Game.enemyActive[3] = f.Game.enemyActive[4] = false;
        f.Game.enemyActive[5] = true; f.Game.enemyKinds[5] = 1; f.Game.enemyHealth[5] = f.Game.enemyMaxHealth[5] = 1000; f.Game.enemyCastEnds[5] = 0; f.Game.enemyNextAttacks[5] = 1e9;
        f.Game.enemyPositions[5] = stand + new Vector3(0, 0, 12); f.Game.enemyForwards[5] = Vector3.back; f.Game.enemyRootUntil[5] = f.Game.Now() + 100;
        f.Game.focus[0] = 100; f.Step(10.1);
        f.Rpc(f.Owner, "RequestAttack", 5, true);
        Check.Near(600, f.Game.enemyHealth[5], "A heavy guard's front takes the burst in full");
        // The last chapter's guardian keeps the floor of its phase, as against everything.
        f.Game.enemyActive[5] = false; f.Game.chapter = 7; f.Game.bossPhase = 1;
        f.Game.enemyActive[6] = true; f.Game.enemyKinds[6] = 0; f.Game.enemyHealth[6] = f.Game.enemyMaxHealth[6] = 3200; f.Game.enemyCastEnds[6] = 0; f.Game.enemyNextAttacks[6] = 1e9;
        f.Game.enemyPositions[6] = stand + new Vector3(0, 0, 12); f.Game.enemyHealth[6] = 2300; f.Game.enemyRootUntil[6] = f.Game.Now() + 100;
        f.Game.focus[0] = 100; f.Step(10.1);
        f.Rpc(f.Owner, "RequestAttack", 6, true);
        Check.Near(3200 * 0.666f, f.Game.enemyHealth[6], "It takes the guardian to the floor of its first phase, and no further", .01f);
    }

    [Scenario("Damage record and part breaks: every blow is on record for all to draw, and a break knocks a part off the enemy")]
    private static void DamageRecord()
    {
        var f = new RuntimeFixture(); f.StartSolo();
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(0.2);
        f.Summon(f.Owner, 0);
        Vector3 centre = f.Game.EncounterPosition();
        // The wave's others keep their hands still: what is measured is the traveller's blows on one creature. They stay
        // on their feet, so that the wave is not thought over when that one falls.
        for (int other = 1; other < 6; other++) f.Game.enemyNextAttacks[other] = 1e9;
        // The beast in a shell (it carries the shield), facing the traveller two metres away.
        f.Owner.Position = centre + new Vector3(0, 0, -2); f.Owner.Rotation = Quaternion.identity;
        f.Game.enemyActive[0] = true; f.Game.enemyKinds[0] = 1; f.Game.enemySpecies[0] = 6; f.Game.enemyHealth[0] = f.Game.enemyMaxHealth[0] = 1000; f.Game.enemyCastEnds[0] = 0; f.Game.enemyNextAttacks[0] = 1e9;
        f.Game.enemyPositions[0] = centre; f.Game.enemyForwards[0] = Vector3.back;
        int serial = f.Game.enemyHitSerial[0];
        f.Rpc(f.Owner, "RequestAttack", 0, false);
        Check.Equal(serial + 1, f.Game.enemyHitSerial[0], "The blow is counted");
        Check.Near(1000 - 14 * 0.3f, f.Game.enemyHealth[0], "Its shield turns a blow from before it to a third");
        Check.Near(14 * 0.3f, f.Game.enemyHitAmount[0], "And what got through is on record");
        Check.Equal(0, f.Game.enemyHitKind[0], "A plain blow");
        Check.Equal(0, f.Game.combat.NextPart(0), "Its shield is the part it will lose first");
        // A break knocks the shield off.
        f.Game.combat.BreakEnemy(0, 5f, f.Game.Now());
        Check.Equal(1, f.Game.enemyPartLost[0], "The shield is off");
        Check.Equal(1, f.Game.enemyPartSerial[0], "Which is on record too");
        Check.Equal(-1, f.Game.combat.NextPart(0), "And it has nothing left to lose");
        // With the shield gone its front is like any other's, once the break is over.
        f.Step(5.1);
        f.Rpc(f.Owner, "RequestAttack", 0, false);
        Check.Near(1000 - 14 * 0.3f - 14, f.Game.enemyHealth[0], "The next blow takes the front in full: the shield that blunted it is gone");
        Check.Near(14, f.Game.enemyHitAmount[0], "On record at the amount it hurt");
        Check.Equal(0, f.Game.enemyHitKind[0], "A plain blow again");
        // A blow on a broken enemy is struck home harder, and marked so.
        f.Game.combat.BreakEnemy(0, 5f, f.Game.Now());
        f.Step(0.7);
        f.Rpc(f.Owner, "RequestAttack", 0, false);
        Check.Near(1000 - 14 * 0.3f - 14 - 14 * 1.45f, f.Game.enemyHealth[0], "It takes nearly half again as much");
        Check.Equal(2, f.Game.enemyHitKind[0], "And marked as struck while broken");
        f.Step(5.1);
        // Every kind loses what it carries, in order; a plain guard carries nothing.
        f.Game.enemySpecies[1] = 5; f.Game.enemySpecies[2] = 7; f.Game.enemySpecies[3] = 4;
        Check.Equal(1, f.Game.combat.NextPart(1), "A caster loses its rod");
        Check.Equal(2, f.Game.combat.NextPart(2), "An elite its crest");
        Check.Equal(-1, f.Game.combat.NextPart(3), "A plain guard has nothing to knock off");
        Check.Equal(3, f.Game.combat.NextPart(6), "A guardian its outer ornament");
        f.Game.enemyPartLost[6] = 8;
        Check.Equal(4, f.Game.combat.NextPart(6), "Then its inner one");
        f.Game.enemyPartLost[6] = 24;
        Check.Equal(-1, f.Game.combat.NextPart(6), "Then nothing");
        f.Game.enemyPartLost[6] = 0;
        // A skill is marked as one.
        f.Game.focus[0] = 100; f.Step(1.3);
        f.Rpc(f.Owner, "RequestAttack", 0, true);
        Check.Equal(1, f.Game.enemyHitKind[0], "A skill's blow is marked as a skill's");
        f.Game.enemyHealth[0] = 5; f.Step(1.3);
        serial = f.Game.enemyHitSerial[0];
        f.Rpc(f.Owner, "RequestAttack", 0, false);
        Check.True(!f.Game.enemyActive[0] && f.Game.enemyHitSerial[0] == serial + 1, "The blow that kills is counted");
        // An enemy spawned again is whole.
        f.Game.combat.SpawnElite();
        Check.Equal(0, f.Game.enemyPartLost[0], "A guard spawned again carries its parts");
        Check.Equal(2, f.Game.combat.NextPart(0), "Here an elite, which loses its crest first");
    }

    // An enemy view with the kit of damage, out of plain test objects: eight joints of a biped, the three kits a
    // regular carries, its skin, the cracks, shards, sparks and smoke, and the marks it draws with.
    private static SLHEnemyView WoundView(RuntimeFixture f, int e, out GameObject[] kits)
    {
        SLHEnemyView view = StrikeView(f, e);
        view.model = new GameObject("Visuals");
        for (int i = 0; i < view.limbs.Length; i++)
        {
            view.limbs[i] = new GameObject("Limb " + i).transform;
            view.limbRest[i] = view.limbs[i].localPosition; view.limbTurn[i] = view.limbs[i].localRotation;
        }
        view.limbGait[0] = 0;
        kits = new GameObject[3];
        for (int k = 0; k < 3; k++) { kits[k] = new GameObject("Kit " + k); view.kits[k] = kits[k]; }
        view.skin = new UnityEngine.Material();
        view.wound = new GameObject("Wound").AddComponent<UnityEngine.MeshRenderer>();
        view.shards = new GameObject("Shards").AddComponent<ParticleSystem>();
        view.hurtSparks = new GameObject("HurtSparks").AddComponent<ParticleSystem>();
        view.hurtSmoke = new GameObject("HurtSmoke").AddComponent<ParticleSystem>();
        view.soundShatter = new UnityEngine.AudioClip("Shatter");
        return view;
    }
    // A number of frames of the view and the marks it draws with.
    private static void Frames(SLHEnemyView view, SLHCombatFX fx, int count, float step)
    {
        for (int i = 0; i < count; i++) { HeadlessWorld.Advance(step); HeadlessWorld.Invoke(view, "Update"); HeadlessWorld.Invoke(fx, "Update"); }
    }
    private static UnityEngine.Vector3 Down(Quaternion turn) { return turn * new UnityEngine.Vector3(0f, -1f, 0f); }

    [Scenario("Enemy damage stages: a worn enemy shows its wear, a blow lights it up and numbers it, a break knocks a part off it")]
    private static void EnemyDamageStages()
    {
        var f = new RuntimeFixture(); f.StartSolo(); f.Step(.3);
        f.Action(f.Owner, 2, 1); f.Action(f.Owner, 3); f.Step(.2);
        int e = 1;
        GameObject[] kits;
        SLHEnemyView view = WoundView(f, e, out kits);
        // A whole guard, posed by the same frames: what the worn one does differently from it is its wear and nothing
        // else (both sway as they stand, by the same clock).
        GameObject[] spare;
        SLHEnemyView whole = WoundView(f, 3, out spare);
        SLHCombatFX fx = SignatureKit(f); f.Clients[1].combatFX = fx;
        f.Game.enemySpecies[e] = 4; f.Game.enemySpecies[3] = 4; f.Game.enemyMaxHealth[e] = f.Game.enemyMaxHealth[3] = 1000;
        f.Game.enemyHealth[e] = f.Game.enemyHealth[3] = 1000;
        f.Game.enemyCastEnds[e] = 0; f.Game.enemyNextAttacks[e] = 1e9; f.Game.enemyRootUntil[e] = f.Game.Now() + 100;
        f.Game.enemyCastEnds[3] = 0; f.Game.enemyNextAttacks[3] = 1e9; f.Game.enemyRootUntil[3] = f.Game.Now() + 100;
        f.Game.enemyPositions[3] = f.Game.enemyPositions[e] + new UnityEngine.Vector3(20f, 0f, 0f);
        Check.Equal(0, view.Stage(e), "Whole at full strength");
        Action<int> both = count =>
        {
            for (int i = 0; i < count; i++) { HeadlessWorld.Advance(.2); HeadlessWorld.Invoke(view, "Update"); HeadlessWorld.Invoke(whole, "Update"); HeadlessWorld.Invoke(fx, "Update"); }
        };
        both(4);
        Check.True(!view.wound.enabled, "A whole enemy shows no cracks");
        Check.Near(1.5f, view.skin.GetFloat("_Emission"), "Its core burns as it always did", .001f);
        Check.Near(0f, view.skin.GetFloat("_Flash"), "And nothing flashes", .001f);
        Check.True(!kits[0].activeSelf && !kits[1].activeSelf && !kits[2].activeSelf, "The puppet carries no part to knock off");
        Check.Near(1f, view.chapterModels[0].transform.localScale.x, "At its own size", .001f);
        float droop = UnityEngine.Vector3.Distance(Down(view.limbs[1].localRotation), Down(whole.limbs[1].localRotation));
        Check.True(droop < .01f, "Standing as the whole one stands: " + droop.ToString("0.000"));
        // A blow struck by a shot on its way: the authority counts it the moment the shot is loosed, and the enemy shows
        // it when the shot arrives (2026-12-26: before, the body flashed and the number rose while the arrow was still
        // in the air).
        {
            int shown = fx.numbers.Count(number => number.gameObject.activeSelf), sparksBefore = view.hurtSparks.emitted;
            fx.LooseAt(13, f.Game.enemyPositions[e] + new UnityEngine.Vector3(0f, 1f, 6f), f.Game.enemyPositions[e] + UnityEngine.Vector3.up, e);
            f.Game.enemyHitSerial[e]++; f.Game.enemyHitAmount[e] = 8f; f.Game.enemyHealth[e] = 992;
            HeadlessWorld.Invoke(view, "Update");
            Check.True(view.hurtSparks.emitted == sparksBefore && fx.numbers.Count(number => number.gameObject.activeSelf) == shown && view.skin.GetFloat("_Flash") == 0f, "The blow is counted at once, and nothing shows of it while the arrow is on its way");
            HeadlessWorld.Advance(.02); HeadlessWorld.Invoke(view, "Update"); HeadlessWorld.Invoke(fx, "Update");
            Check.True(view.hurtSparks.emitted == sparksBefore, "Still nothing a twentieth of a second on");
            for (int i = 0; i < 3; i++) { HeadlessWorld.Advance(.04f); HeadlessWorld.Invoke(fx, "Update"); HeadlessWorld.Invoke(view, "Update"); }
            Check.True(view.hurtSparks.emitted > sparksBefore && fx.numbers.Count(number => number.gameObject.activeSelf) > shown && view.skin.GetFloat("_Flash") > 0f, "And the flash, the sparks and the number come with the arrow, a seventh of a second after the shot was loosed");
            for (int i = 0; i < 4; i++) { HeadlessWorld.Advance(.1); HeadlessWorld.Invoke(fx, "Update"); HeadlessWorld.Invoke(view, "Update"); }
        }
        // Killed by a shot on its way: the enemy stands until the arrow lands, then falls.
        {
            int clouds = fx.motes[0].emitted;
            fx.LooseAt(13, f.Game.enemyPositions[e] + new UnityEngine.Vector3(0f, 1f, 6f), f.Game.enemyPositions[e] + UnityEngine.Vector3.up, e);
            f.Game.enemyHitSerial[e]++; f.Game.enemyHitAmount[e] = 992f; f.Game.enemyHealth[e] = 0f; f.Game.enemyActive[e] = false;
            HeadlessWorld.Invoke(view, "Update");
            Check.True(view.chapterModels[0].activeSelf && fx.motes[0].emitted == clouds, "Killed by an arrow still on its way, it stands: nothing of its fall shows yet");
            for (int i = 0; i < 3; i++) { HeadlessWorld.Advance(.05); HeadlessWorld.Invoke(fx, "Update"); HeadlessWorld.Invoke(view, "Update"); }
            Check.True(fx.motes[0].emitted > clouds, "And it falls as the arrow lands");
            f.Game.enemyActive[e] = true; f.Game.enemyHealth[e] = 1000;
            for (int i = 0; i < 5; i++) { HeadlessWorld.Advance(.1); HeadlessWorld.Invoke(fx, "Update"); HeadlessWorld.Invoke(view, "Update"); }
            // The numbers these blows wrote are gone, and the next is written where the rest of this look expects it.
            Settle(fx);
            typeof(SLHCombatFX).GetField("numberNext", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(fx, 0);
        }
        // Wounded: under 60% of its life.
        f.Game.enemyHealth[e] = 550;
        Check.Equal(1, view.Stage(e), "Wounded under 60%");
        both(12);
        Check.True(view.wound.enabled, "Cracks of light stand on a wounded enemy");
        float size = view.wound.transform.localScale.x;
        Check.True(size > .3f && size < .6f, "Small ones to begin with: " + size.ToString("0.00"));
        UnityEngine.Color crack = view.wound.sharedMaterial.color;
        Check.True(crack.r > crack.g && crack.g > crack.b, "In orange");
        Check.True(view.skin.GetFloat("_Emission") > 1.9f, "Its core burns hotter");
        UnityEngine.Color skin = view.skin.color;
        Check.True(skin.r > skin.b, "And it is singed");
        droop = UnityEngine.Vector3.Distance(Down(view.limbs[1].localRotation), Down(whole.limbs[1].localRotation));
        Check.True(droop > .08f && droop < .2f, "It carries its head a little low: " + droop.ToString("0.000"));
        // Battered: under 30%.
        f.Game.enemyHealth[e] = 200;
        Check.Equal(2, view.Stage(e), "Battered under 30%");
        int embers = view.hurtSparks.emitted, smoke = view.hurtSmoke.emitted;
        both(14);
        size = view.wound.transform.localScale.x;
        Check.True(size > .8f, "The cracks have spread: " + size.ToString("0.00"));
        float reddest = 0f;
        for (int i = 0; i < 12; i++) { HeadlessWorld.Advance(.03); HeadlessWorld.Invoke(view, "Update"); reddest = Mathf.Max(reddest, view.wound.sharedMaterial.color.r); }
        crack = view.wound.sharedMaterial.color;
        Check.True(reddest > .9f && crack.g < .45f, "And turned red");
        droop = UnityEngine.Vector3.Distance(Down(view.limbs[1].localRotation), Down(whole.limbs[1].localRotation));
        Check.True(droop > .2f, "Its head hangs: " + droop.ToString("0.000"));
        droop = UnityEngine.Vector3.Distance(Down(view.limbs[2].localRotation), Down(whole.limbs[2].localRotation));
        Check.True(droop > .12f, "And its arm with it: " + droop.ToString("0.000"));
        Check.True(view.skin.color.b < skin.b, "It is charred");
        Check.True(view.hurtSparks.emitted > embers + 8, "It throws sparks");
        Check.True(view.hurtSmoke.emitted > smoke + 4, "And smokes");
        // A blow, as the authority records it: a flash through the whole body, a puff of size, sparks, and a number.
        int sparks = view.hurtSparks.emitted;
        f.Game.enemyHitSerial[e]++; f.Game.enemyHitAmount[e] = 36; f.Game.enemyHitKind[e] = 1;
        HeadlessWorld.Advance(.01); HeadlessWorld.Invoke(view, "Update");
        Check.Near(1f, view.skin.GetFloat("_Flash"), "The blow lights the body white", .001f);
        Check.Near(1.05f, view.chapterModels[0].transform.localScale.x, "And puffs it up for a moment", .001f);
        Check.Equal(sparks + 22, view.hurtSparks.emitted, "With sparks where it landed");
        Check.Equal("36", fx.numberTexts[0].text, "And its number over its head");
        // Placed where it can be read from its first frame: clear of the body, on the reader's side of it, so that
        // neither the head nor the plate above it hides it, and under the plate.
        HeadlessWorld.Invoke(fx, "Update");
        UnityEngine.Vector3 floated = fx.numbers[0].transform.position - f.Game.enemyPositions[e]; floated.y = 0f;
        Check.True(floated.magnitude > .35f, "The number floats clear of the body, on the reader's side: " + floated.magnitude.ToString("0.00"));
        Check.True(fx.numbers[0].transform.position.y - f.Game.enemyPositions[e].y < 1.8f, "And starts below the plate");
        HeadlessWorld.Advance(.5); HeadlessWorld.Invoke(fx, "Update");
        Check.True(fx.numbers[0].transform.position.y - f.Game.enemyPositions[e].y < 1.6f, "And rises no further than the plate's underside: " + (fx.numbers[0].transform.position.y - f.Game.enemyPositions[e].y).ToString("0.00"));
        floated = fx.numbers[0].transform.position - f.Game.enemyPositions[e]; floated.y = 0f;
        Check.True(floated.magnitude > .35f, "Still clear of the body as it rises: " + floated.magnitude.ToString("0.00"));
        HeadlessWorld.Advance(.2); HeadlessWorld.Invoke(view, "Update");
        Check.Near(0f, view.skin.GetFloat("_Flash"), "The flash is over in a moment", .001f);
        Check.Near(1f, view.chapterModels[0].transform.localScale.x, "And the body settles", .001f);
        // Several blows between two snapshots are one number, saying how many; one struck home is marked.
        f.Game.enemyHitSerial[e] += 3; f.Game.enemyHitAmount[e] = 20; f.Game.enemyHitKind[e] = 2;
        HeadlessWorld.Advance(.01); HeadlessWorld.Invoke(view, "Update");
        Check.Equal("20 ×3!", fx.numberTexts[1].text, "Three blows between two snapshots, the last struck home");
        // A part knocked off: the shield flies, spins and drops out of sight, in shards, and stays off.
        int shards = view.shards.emitted;
        UnityEngine.Vector3 home = kits[0].transform.localPosition;
        f.Game.enemyPartLost[e] = 1; f.Game.enemyPartSerial[e]++;
        HeadlessWorld.Advance(.01); HeadlessWorld.Invoke(view, "Update");
        Check.True(kits[0].activeSelf, "The shield is in flight");
        Check.Equal(shards + 36, view.shards.emitted, "In a shower of shards");
        Check.True(HeardOf(view.voice, "Shatter"), "Heard");
        Check.True(fx.numberTexts.Any(text => text.text == "部位破坏"), "And a word over its head");
        HeadlessWorld.Advance(.4); HeadlessWorld.Invoke(view, "Update");
        Check.True(kits[0].activeSelf && UnityEngine.Vector3.Distance(kits[0].transform.localPosition, home) > .2f, "It flies out and falls");
        HeadlessWorld.Advance(.5); HeadlessWorld.Invoke(view, "Update");
        Check.True(!kits[0].activeSelf, "Then drops out of sight");
        Check.Near(0f, UnityEngine.Vector3.Distance(kits[0].transform.localPosition, home), "Put back where it belongs, out of sight", .001f);
        HeadlessWorld.Advance(.2); HeadlessWorld.Invoke(view, "Update");
        Check.True(!kits[0].activeSelf, "And stays off while the guard lives");
        Check.True(!kits[1].activeSelf && !kits[2].activeSelf, "It carried only the one");
        // Beaten: shards and light, and the body goes white-hot before it folds.
        shards = view.shards.emitted;
        f.Game.enemyActive[e] = false;
        HeadlessWorld.Advance(.01); HeadlessWorld.Invoke(view, "Update");
        Check.Equal(shards + 60, view.shards.emitted, "It comes apart in shards");
        Check.Near(1f, view.skin.GetFloat("_Flash"), "White-hot", .001f);
        // Spawned again, it is whole: its shield back, its cracks gone, nothing flashing.
        f.Game.enemyActive[e] = true; f.Game.enemyPartLost[e] = 0; f.Game.enemyHealth[e] = f.Game.enemyMaxHealth[e];
        both(4);
        Check.True(!view.wound.enabled, "Its cracks are gone");
        Check.Near(0f, view.skin.GetFloat("_Flash"), "Nothing flashing", .001f);
        Check.Equal(0, view.Stage(e), "Whole");
        // A beast in a shell does carry a part: its shield hangs from its left arm at its own model's place, shows
        // while it is whole, and not once it is knocked off.
        GameObject shield = new GameObject("Kit 6"); shield.SetActive(false); view.kits[6] = shield;
        f.Game.enemySpecies[e] = 6; HeadlessWorld.Invoke(view, "Update");
        Check.True(shield.activeSelf, "The beast in a shell carries its shield");
        f.Game.enemyPartLost[e] = 1; HeadlessWorld.Invoke(view, "Update");
        Check.True(!shield.activeSelf, "And shows it not once it is knocked off");
        f.Game.enemySpecies[e] = 4; f.Game.enemyPartLost[e] = 0; HeadlessWorld.Invoke(view, "Update");
    }

    private static string Record4(params (int index, int value)[] values)
    {
        int[] data = new int[30]; data[0] = 4; data[28] = SLHGame.RoundShield;
        foreach (var value in values) data[value.index] = value.value;
        return string.Join("|", data);
    }
    // Version 5: experience is the last field.
    private static string Record5(params (int index, int value)[] values)
    {
        int[] data = new int[31]; data[0] = 5; data[28] = SLHGame.RoundShield;
        foreach (var pair in values) data[pair.index] = pair.value;
        return string.Join("|", data);
    }
    private static string Record(params (int index, int value)[] values)
    {
        int[] data = new int[26]; data[0] = 1;
        foreach (var value in values) data[value.index] = value.value;
        return string.Join("|", data);
    }
    private static string Record2(params (int index, int value)[] values)
    {
        int[] data = new int[28]; data[0] = 2;
        foreach (var value in values) data[value.index] = value.value;
        return string.Join("|", data);
    }
    private static string Record3(params (int index, int value)[] values)
    {
        int[] data = new int[29]; data[0] = 3; data[28] = SLHGame.RoundShield;
        foreach (var value in values) data[value.index] = value.value;
        return string.Join("|", data);
    }
    private static UnityEngine.AudioSource Feedback(SLHPlayer reader)
    {
        reader.feedbackAudio = new GameObject("Feedback audio").AddComponent<UnityEngine.AudioSource>();
        reader.soundSwing = new UnityEngine.AudioClip("Swing"); reader.soundHit = new UnityEngine.AudioClip("Hit");
        reader.soundSkill = new UnityEngine.AudioClip("Skill"); reader.soundBlock = new UnityEngine.AudioClip("Block");
        reader.soundHurt = new UnityEngine.AudioClip("Hurt"); reader.soundDown = new UnityEngine.AudioClip("Down");
        reader.soundPickup = new UnityEngine.AudioClip("Pickup"); reader.soundCollect = new UnityEngine.AudioClip("Collect");
        reader.soundClick = new UnityEngine.AudioClip("Click"); reader.soundLamp = new UnityEngine.AudioClip("Lamp");
        reader.soundLevel = new UnityEngine.AudioClip("Level");
        return reader.feedbackAudio;
    }
    private static int Heard(UnityEngine.AudioSource audio, string clip)
    {
        return audio.Played.Count(entry => entry.StartsWith(clip + "@", StringComparison.Ordinal));
    }
    private static int Felt(int playerId, VRC_Pickup.PickupHand hand)
    {
        string prefix = playerId.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + hand + " ";
        return HeadlessWorld.Pulses.Count(entry => entry.StartsWith(prefix, StringComparison.Ordinal));
    }
    // The first enemy of the chapter's route, with the owner standing in front of it.
    private static int FaceRouteEnemy(RuntimeFixture f)
    {
        f.Action(f.Owner, 3);
        Check.Equal(2, f.Game.stage, "The route begins");
        int target = Array.FindIndex(f.Game.enemyActive, active => active);
        Check.True(target >= 0, "The route has an enemy");
        f.Owner.Position = f.Game.enemyPositions[target] + new Vector3(0, 0, 2); f.Owner.Rotation = Quaternion.Euler(0, 180, 0);
        return target;
    }
}
