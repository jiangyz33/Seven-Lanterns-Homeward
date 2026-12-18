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
        Check.Equal(26, f.Game.PackSlot(0).Split('|').Length, "Persisted record has version and 25 values");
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
        string[] bad = { "2|" + string.Join("|", Enumerable.Repeat("0", 25)), "1|broken", Record((3, 1)), Record((9, 7)), Record((19, 512)), Record((12, -1)) };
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

    [Scenario("Owner spectator region, chapter board mapping, and forge gate threshold")]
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
        f.Game.globalBoards = new UnityEngine.UI.Text[3];
        for (int i = 0; i < f.Game.globalBoards.Length; i++)
            f.Game.globalBoards[i] = new GameObject("Board " + i).AddComponent<UnityEngine.UI.Text>();
        f.Game.globalBoardChapters = new[] { 2, 0, 1 };
        f.Game.worldBoard = f.Game.globalBoards[1];
        f.Game.chapter = 1; f.Game.stage = 3;
        f.Step(0.3);
        Check.True(f.Game.regionRoots[1].activeSelf, "Authority outside the roster still renders the active chapter");
        Check.True(!f.Game.regionRoots[2].activeSelf, "Unrelated chapter stays hidden");
        Check.True(f.Game.progressionGates[0].activeSelf, "Elite-to-forge gate remains closed during elite stage");
        Check.True(f.Game.globalBoards[0].text.StartsWith("风蚀石峡"), "Reordered chapter-two board retains its explicit chapter id");
        Check.True(f.Game.globalBoards[1].text.StartsWith("苔铃林庭"), "Camp board follows active party state through chapter-zero mapping");
        Check.True(f.Game.globalBoards[2].text.StartsWith("苔铃林庭"), "Reordered chapter-one board follows the active chapter");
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
        Check.Equal(8, f.Game.materials[0], "Online participant receives the clear material");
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
            Check.Equal(3, f.Game.essence[0], "Mandatory elite supplies 3 essence ch" + chapter);
            Check.Equal(511, f.Game.receipts[p], "Mandatory receipts recorded ch" + chapter);
            f.Action(f.Owner, 3);
            Check.Equal(4, f.Game.stage, "Cannot proceed before this chapter weapon is forged");
            f.Action(f.Owner, 5, chapter);
            Check.Equal(0, f.Game.refineMasks[0] & (1 << p), "Refine unavailable before first clear");
            f.Action(f.Owner, 4, chapter);
            Check.True(f.Game.HasWeapon(0, chapter), "Chapter weapon forged before boss");
            Check.Equal(4, f.Game.materials[p], "Forge consumes exactly 12 material");
            Check.Equal(0, f.Game.essence[0], "Forge consumes exactly 3 essence");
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
            Check.Equal(12, f.Game.materials[p], "First clear adds 8 material");
            f.Action(f.Owner, 7);
            Check.Equal(12, f.Game.materials[p], "Repeated repair cannot duplicate first reward");
            f.Action(f.Owner, 5, chapter);
            Check.Equal(4, f.Game.materials[p], "Refine consumes exactly 8 material");
            Check.True((f.Game.refineMasks[0] & (1 << p)) != 0, "Weapon refined");
            f.Action(f.Owner, 5, chapter);
            Check.Equal(4, f.Game.materials[p], "Refine only charges once");
            f.Action(f.Owner, 19, chapter * 10 + 1);
            Check.True((f.Game.traitMasks[0] & (1 << p)) != 0, "Refined trait switches at safety");
            Check.Near(100 + 10 * Math.Min(chapter, 6), f.Game.MaxHealth(0), "First six clears increase max health");
            f.Action(f.Owner, 8);
            Check.Equal(0, f.Game.stage, "Return to camp after repair");
        }
        Check.Equal(127, f.Game.unlockMasks[0], "All seven permanent weapons");
        Check.Equal(127, f.Game.refineMasks[0], "All seven one-time refinements");
        Check.Equal(0, f.Game.savedCheckpoints[0], "Ending clears resume checkpoint");
        f.Accept(f.Owner); f.Step(0.5); f.Accept(f.Owner); f.Clients[1].FlushSave();
        Check.Equal(f.Game.PackSlot(0), PlayerData.Strings[(1, f.Clients[1].saveKey)], "Ending is saved from actual runtime");
    }

    private static void ExerciseBossMechanic(RuntimeFixture f, int chapter)
    {
        if (chapter == 1)
        {
            f.Node(f.Owner, 0);
            Check.True((f.Game.bossMechanicMask & 1) != 0, "Cut seedbed root via actual node");
            f.Owner.Position = f.Game.NodePosition(0) + Vector3.forward * 3;
            f.Step(3.5);
            Check.True(f.Game.enemyBreakUntil[6] > HeadlessWorld.Now, "Deer charge hits prepared root and exposes core");
        }
        else if (chapter == 2)
        {
            f.Node(f.Owner, 0);
            f.RetreatAndStep(0.5);
            f.Owner.Position = f.Game.ArenaPosition() + Vector3.forward * 8;
            f.Step(3);
            Check.True(f.Game.bossTrial > 0 && f.Game.enemyBreakUntil[6] > HeadlessWorld.Now, "Closing wind gate drops gryphon");
        }
        else if (chapter == 3)
        {
            f.Owner.Position = f.Game.ArenaPosition() + Vector3.forward * 8;
            f.Step(2.2);
            Check.True(f.Game.bossMechanicUntil > HeadlessWorld.Now, "Jellyfish starts water draw");
            f.Node(f.Owner, 0); f.Node(f.Owner, 1);
            Check.True(f.Game.enemyBreakUntil[6] > HeadlessWorld.Now, "Freeze two streams exposes jellyfish");
        }
        else if (chapter == 4)
        {
            foreach (int n in new[] { 0, 1, 2, 3 }) f.Node(f.Owner, n);
            Check.True(f.Game.enemyBreakUntil[6] > HeadlessWorld.Now, "Cool and break both armor sides exposes furnace");
        }
        else if (chapter == 5)
        {
            int trueNode = f.Game.bossTrueIndex;
            f.Node(f.Owner, trueNode);
            f.Node(f.Owner, f.Game.bossTrueIndex);
            Check.True(f.Game.enemyMarkedUntil[6] > HeadlessWorld.Now, "Identify real dancer marks true body");
            Check.True(f.Game.enemyBreakUntil[6] > HeadlessWorld.Now, "Two true identifications expose dancer");
        }
        else if (chapter == 6)
        {
            foreach (int n in new[] { 0, 1, 2 }) f.Node(f.Owner, n);
            Check.True(f.Game.enemyBreakUntil[6] > HeadlessWorld.Now, "Three energized rods expose thunder boss");
        }
        else
        {
            FightToFraction(f, 0.665f);
            Check.Equal(2, f.Game.bossPhase, "Final boss enters six-lamp phase");
            for (int pair = 0; pair < 3; pair++)
            {
                f.Node(f.Owner, pair * 2); f.Node(f.Owner, pair * 2 + 1);
                Check.Equal(pair + 1, f.Game.bossTrial, "Final sequential echo pair completed");
                Check.True(f.Game.enemyBreakUntil[6] > HeadlessWorld.Now, "Echo pair exposes core");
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
            Check.True(f.Game.enemyBreakUntil[6] > HeadlessWorld.Now, "Final output window after blackout");
        }
    }
    private static void FightToFraction(RuntimeFixture f, float fraction)
    {
        int budget = 4000;
        while (f.Game.enemyHealth[6] / f.Game.enemyMaxHealth[6] > fraction && --budget > 0)
        { f.Attack(f.Owner, 6); f.RetreatAndStep(1.25); }
        Check.True(budget > 0, "Boss reaches required fraction via actual attack damage");
    }
    private static string Record(params (int index, int value)[] values)
    {
        int[] data = new int[26]; data[0] = 1;
        foreach (var value in values) data[value.index] = value.value;
        return string.Join("|", data);
    }
}
