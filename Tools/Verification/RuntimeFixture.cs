using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using VRC.SDKBase;

// This fixture supplies clock, positions, callbacks and owner-RPC delivery only.
// All economy, party, save, progression and combat behavior is linked production code.
internal sealed class RuntimeFixture
{
    public SLHGame Game;
    public SLHCombat Combat;
    public readonly Dictionary<int, SLHPlayer> Clients = new Dictionary<int, SLHPlayer>();
    public VRCPlayerApi Owner;

    public RuntimeFixture(double clock = 100)
    {
        HeadlessWorld.Reset();
        // Where VRChat's server counter stands when the world is entered: negative on some days, near its wrap on others.
        HeadlessWorld.Now = clock;
        Owner = HeadlessWorld.AddPlayer(1);
        BuildAuthority();
        AddClient(Owner);
        Use(Owner);
        HeadlessWorld.Invoke(Game, "Start");
    }
    private void BuildAuthority()
    {
        var root = new GameObject("Actual SLHGame and SLHCombat");
        Game = root.AddComponent<SLHGame>();
        Combat = root.AddComponent<SLHCombat>();
        Game.combat = Combat; Combat.game = Game;
        Networking.SetOwner(Owner, root);
        Game.campSpawn = Point("Camp", Vector3.zero);
        for (int chapter = 1; chapter <= 7; chapter++)
        {
            Vector3 center = new Vector3(chapter * 100f, 0, 100f);
            Game.arenaCenters[chapter - 1] = Point("Boss " + chapter, center);
            for (int checkpoint = 0; checkpoint < 3; checkpoint++)
                Game.checkpointSpawns[(chapter - 1) * 3 + checkpoint] = Point("Checkpoint", center + new Vector3(0, 0, -40 + 12 * checkpoint));
            for (int node = 0; node < 8; node++)
            {
                float angle = node * Mathf.PI / 4;
                Vector3 nodePosition = center + new Vector3(Mathf.Sin(angle) * 7, 0, Mathf.Cos(angle) * 7);
                Game.nodeAnchors[(chapter - 1) * 8 + node] = Point("Node", nodePosition);
                SetTransformArrayElement(Game, "bossNodeAnchors", (chapter - 1) * 8 + node, Point("Boss node", nodePosition));
            }
            for (int area = 0; area < 3; area++)
                SetTransformArrayElement(Game, "encounterCenters", (chapter - 1) * 3 + area, Point("Encounter", center + new Vector3(0, 0, area == 0 ? -32 : area == 1 ? -20 : 0)));
        }
    }
    private static void SetTransformArrayElement(object target, string name, int index, Transform value)
    {
        FieldInfo field = target.GetType().GetField(name);
        if (field != null && field.GetValue(target) is Transform[] values && index < values.Length) values[index] = value;
    }
    private static Transform Point(string name, Vector3 position) { var go = new GameObject(name); go.transform.position = position; return go.transform; }
    public VRCPlayerApi AddActor(int id, bool restore = true, bool join = true)
    {
        VRCPlayerApi actor = HeadlessWorld.AddPlayer(id);
        AddClient(actor);
        if (restore) Restore(actor);
        if (join) Join(actor);
        return actor;
    }
    private void AddClient(VRCPlayerApi actor)
    {
        var client = new GameObject("Local SLHPlayer " + actor.playerId).AddComponent<SLHPlayer>();
        client.game = Game;
        Clients[actor.playerId] = client;
        Use(actor);
        HeadlessWorld.Invoke(client, "Start");
    }
    public void Restore(VRCPlayerApi actor)
    {
        Use(actor);
        HeadlessWorld.Restored.Add(actor.playerId);
        Clients[actor.playerId].OnPlayerRestored(actor);
    }
    public void Use(VRCPlayerApi actor)
    {
        Networking.LocalPlayer = actor;
        if (Clients.TryGetValue(actor.playerId, out SLHPlayer client)) Game.localPlayer = client;
    }
    public int Slot(VRCPlayerApi actor) { return Game.FindSlot(actor.playerId); }
    public void Join(VRCPlayerApi actor) { Action(actor, 0); Step(0.1); }
    public void Action(VRCPlayerApi actor, int action, int argument = 0, int chapter = 0)
    {
        Use(actor); Game.LocalAction(action, argument, chapter);
    }
    public void Rpc(VRCPlayerApi actor, string method, params object[] arguments)
    {
        Use(actor); HeadlessWorld.Deliver(Game, actor, Owner, method, arguments);
    }
    public void Accept(VRCPlayerApi actor) { Use(actor); Clients[actor.playerId].AcceptSnapshot(); }
    public void Step(double seconds)
    {
        double remaining = seconds;
        while (remaining > 0.0000001)
        {
            double delta = Math.Min(0.1, remaining); remaining -= delta;
            HeadlessWorld.Advance(delta);
            Use(Owner); HeadlessWorld.Invoke(Game, "Update");
            foreach (VRCPlayerApi actor in HeadlessWorld.Players.Values.Where(p => p.valid).ToArray())
            {
                if (!Clients.ContainsKey(actor.playerId)) continue;
                Use(actor); HeadlessWorld.Invoke(Clients[actor.playerId], "Update");
            }
        }
        Use(Owner);
    }
    public void StartSolo()
    {
        Restore(Owner); Join(Owner);
        Check.Equal(0, Slot(Owner), "Local restored actor joins first roster slot");
        Check.Equal(1, Game.PartyCount(), "One active actor");
    }
    public void ReachForge(int chapter)
    {
        Action(Owner, 2, chapter);
        Check.Equal(chapter, Game.chapter, "Requested accessible chapter begins");
        Check.Equal(1, Game.stage, "Chapter starts at entrance");
        Action(Owner, 3);
        Check.Equal(2, Game.stage, "Continue starts mandatory route");
        FightUntilStage(4);
        Check.Equal(8, Game.routeKilled, "Eight mandatory ordinary enemies defeated");
        Check.Equal(511, Game.encounterMask, "Ordinary plus elite mandatory receipt coverage");
        Check.Equal(1, Game.checkpoint, "Forge checkpoint reached");
    }
    public void SolvePuzzle(int chapter)
    {
        int[][] paths = { new[] { 0, 1 }, new[] { 0, 1, 2 }, new[] { 0, 1 }, new[] { 0, 1 }, new[] { 0, 3, 2 }, new[] { 0, 2, 1 }, new[] { 0, 1, 2, 3, 4, 5 } };
        Check.Equal(5, Game.stage, "Puzzle started");
        foreach (int node in paths[chapter - 1])
        {
            Check.Equal(node, Game.ExpectedPuzzleNode(), "Puzzle order matches the design route");
            Node(Owner, node);
        }
        Check.Equal(6, Game.stage, "Actual node calls open sanctuary");
        Check.Equal(2, Game.checkpoint, "Sanctuary checkpoint stored");
    }
    public void Node(VRCPlayerApi actor, int node)
    {
        Step(0.5);
        actor.Position = Game.NodePosition(node);
        Action(actor, 6, node, Game.chapter);
    }
    public void Attack(VRCPlayerApi actor, int target, bool skill = false)
    {
        Vector3 targetPosition = Game.enemyPositions[target];
        actor.Position = targetPosition + new Vector3(0, 0, 2);
        actor.Rotation = Quaternion.Euler(0, 180, 0);
        // Nothing strikes without a summoned weapon. As a player would before a fight, the weapon in the quick slot
        // in use is called for first; the rule that it has to be is examined in SummonAndQuickBar.
        int slot = Slot(actor);
        if (slot >= 0 && !Game.weaponOut[slot]) Summon(actor, Game.selectedSlots[slot]);
        Rpc(actor, "RequestAttack", target, skill);
    }
    // A quick slot summoned through the same local action as the keys, the buckle and the backpack's cards.
    public void Summon(VRCPlayerApi actor, int slot) { Action(actor, 13, slot); }
    public void RetreatAndStep(double seconds)
    {
        // Explicit positional input, not Unity navigation/locomotion simulation.
        // Keeping actors out of pending hazard bounds avoids granting invincibility
        // or overwriting production health while testing real damage/state logic.
        foreach (VRCPlayerApi actor in HeadlessWorld.Players.Values.Where(p => p.valid))
            if (Slot(actor) >= 0) actor.Position = Game.ArenaPosition() + new Vector3(24, 0, 24);
        Step(seconds);
    }
    // A blow of the traveller's sword struck at an enemy at once, from before it or from behind it by the enemy's own
    // facing: the striker stands two metres off, turned to it, and asks the authority as a player does.
    public void Strike(VRCPlayerApi actor, int target, bool behind)
    {
        Vector3 facing = Game.enemyForwards[target]; facing.y = 0f;
        if (facing.sqrMagnitude < .01f) facing = Vector3.forward;
        actor.Position = Game.enemyPositions[target] + facing * (behind ? -2f : 2f);
        actor.Rotation = Quaternion.LookRotation(Game.enemyPositions[target] - actor.Position);
        int slot = Slot(actor);
        if (slot >= 0 && !Game.weaponOut[slot]) Summon(actor, Game.selectedSlots[slot]);
        // The weapon's own cooldown is not what these strikes are about: each one lands.
        if (slot >= 0) Game.lastAttack[slot] = -1e9;
        Rpc(actor, "RequestAttack", target, false);
    }
    // A creature of a species standing where it is put, as the authority spawns it, facing the way of the world, and
    // nothing else on the ground: its next blow is due at once.
    public void Creature(int e, int species, Vector3 at, float life = 500f, bool alone = true)
    {
        if (alone) for (int other = 0; other < 7; other++) Game.enemyActive[other] = false;
        Combat.Spawn(e, species % 4, life, -1, species);
        Game.enemyPositions[e] = at; Game.enemyForwards[e] = Vector3.forward; Game.enemyNextAttacks[e] = 0;
    }
    // Time passes until something is so, or a while has gone by: whether it came to be.
    public bool Wait(Func<bool> until, double seconds = 4)
    {
        double limit = HeadlessWorld.Now + seconds;
        while (!until() && HeadlessWorld.Now < limit) Step(0.05);
        return until();
    }
    public void FightUntilStage(int desired)
    {
        int budget = 12000;
        while (Game.stage != desired && --budget > 0)
        {
            Check.True(Game.IsCombat(), "Battle did not unexpectedly restart at stage " + Game.stage + " chapter=" + Game.chapter + " boss=" + Game.enemyHealth[6] + "/" + Game.enemyMaxHealth[6] + " health=" + string.Join(",", Game.health));
            int target = Array.FindIndex(Game.enemyActive, active => active);
            Check.True(target >= 0, "Active combat has a target");
            float healthBefore = Game.health[0];
            Attack(Owner, target);
            RetreatAndStep(1.25);
            if (Game.stage != desired && !Game.IsCombat())
                throw new InvalidOperationException("Combat left unexpectedly after target=" + target + " health=" + healthBefore + "->" + Game.health[0] + " now=" + HeadlessWorld.Now + " notice=" + Game.notice + " phase=" + Game.bossPhase + " trial=" + Game.bossTrial + " lights=" + Game.bossLights);
        }
        Check.True(budget > 0, "Actual attack methods eventually reach target stage " + desired);
    }
    public void TransferTo(VRCPlayerApi newOwner, bool copySnapshot)
    {
        SLHGame old = Game;
        if (copySnapshot)
        {
            Owner = newOwner;
            BuildAuthority();
            HeadlessWorld.CopySyncedFields(old, Game);
            foreach (SLHPlayer client in Clients.Values) client.game = Game;
        }
        else
        {
            Owner = newOwner;
            Networking.SetOwner(newOwner, Game.gameObject);
        }
        Use(newOwner); Game.OnOwnershipTransferred(newOwner);
    }
}
