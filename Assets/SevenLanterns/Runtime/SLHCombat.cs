using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// Runs only on SLHGame's owner. Visuals never resolve damage. All pending casts
// and boomerang returns are stored in SLHGame, including their server deadlines.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SLHCombat : UdonSharpBehaviour
{
    public SLHGame game;
    public LayerMask obstructionMask = 1;
    // How far from the encounter's centre a guard still takes notice of a traveller, and how far a walking guard
    // follows them: both measured from the centre, both widened with the fighting rooms.
    public const float AggroReach = 20f, EnemyLeash = 12.5f;
    // How far a charge carries an enemy, and how long the rush takes; a sweep steps a metre in behind the blow.
    public const float LungeReach = 7f, LungeSeconds = 0.28f, StepReach = 1f;
    private double nextTick;
    // While a player's skill is being resolved: which enemies it has touched.
    private bool recording;
    private int recorded;

    // Weapon tables, indexed by weapon id 0..21. Order: 旅者剑, 芽纹剑, 回风环, 潮汐杖, 炉心锤, 照影弓, 雷索枪, 归火灯,
    // 守誓大剑, 裂岳大剑, 冲撞盾, 双子盾, 浮游三盾, 猎弓, 双刃, 战斧, 投枪, 塔盾, 刺盾, 链盾, (the round shield's id,
    // which no weapon fills), 爆裂法杖.
    private float[] damages = { 14, 16, 12, 14, 32, 20, 18, 16, 26, 34, 12, 8, 14, 15, 9, 22, 20, 6, 10, 13, 14, 26 };
    private float[] cooldowns = { .65f, .55f, 1.15f, .7f, 1.2f, .85f, .7f, .65f, 1f, 1.1f, .7f, .6f, .9f, .55f, .32f, .85f, .9f, .9f, .6f, 1f, .65f, .8f };
    private float[] ranges = { 3.3f, 3.3f, 17, 20, 3.3f, 28, 4.8f, 7, 3.8f, 3.8f, 3, 2.8f, 3.4f, 24, 2.6f, 3.4f, 15, 2.6f, 2.8f, 13, 3.3f, 20 };
    private float[] postures = { 7, 7, 7, 7, 15, 7, 7, 7, 14, 12, 12, 8, 10, 5, 4, 12, 9, 8, 9, 9, 7, 10 };
    private float[] skillCosts = { 20, 20, 20, 30, 40, 20, 30, 40, 25, 30, 20, 30, 20, 25, 20, 25, 25, 30, 20, 25, 20, 60 };
    // How much of an armoured enemy's front reduction a weapon ignores.
    private float[] pierce = { 0, 0, 0, 0, 1, 0, 0, 0, .4f, .75f, .3f, 0, 0, 0, 0, .6f, 0, 0, 0, 0, 0, 1 };
    // The hidden staff's burst: what it reaches from where it lands, and how long before it may be cast again.
    public const float BurstRadius = 6f, BurstReach = 8f, BurstAgain = 10f;

    // ---------------------------------------------------------------- creatures
    // Every chapter has creatures of its own (2026-12-25): a species for each of its four places, ordinary 0..2 and the
    // elite 3, laid out flat as chapter × 4 + place, the last chapter's elite among them. Before this the same three
    // guards stood in every chapter with another model and other numbers, which read as one enemy seven times. What a
    // species does is a sequence of blows, each a shape; a few numbers; and one trait, the thing it does that no other
    // does and that its chapter teaches the traveller to answer. The tables are public: the views read the trait and the
    // kit to draw a creature, and never a rule of their own.
    public const int SpeciesCount = 32;
    // The shapes a creature may throw, beyond the guardian's seven: a thrust is a line with no rush behind it; lanes are
    // three lines side by side with a gap between two of them; an order is told, and strikes nothing; a burst is a
    // circle about the creature that grows as it swells; a tail is the ground behind it.
    public const int Thrust = 8, Lanes = 9, Order = 10, Burst = 11, Tail = 12;
    // Traits. None is 0; 1 was the volley, which every blow of a sequence does now.
    public const int TraitTail = 2, TraitBelly = 3, TraitShieldUp = 4, TraitPerched = 5, TraitThrower = 6, TraitBackOpen = 7, TraitStrafe = 8,
        TraitBubbles = 9, TraitChannels = 11, TraitBomber = 12, TraitJet = 14, TraitStuck = 15, TraitCounter = 16, TraitHound = 17, TraitCandle = 18,
        TraitMirror = 19, TraitStormBird = 21, TraitOrb = 22;
    // Ground that harms: a bubble of foam that bursts under a foot and slows it, a stretch of dangerous water that a
    // jet leaves where it lands, a flame that stands where a vent or a forge-heart fired, and a floor plate gone too hot.
    public const int HazardBubble = 1, HazardFoam = 2, HazardFlame = 3, HazardOverheat = 4;
    // The last chapter's road: earlier chapters' creatures, faded, in fixed companies. A shield-bearer before a far
    // striker, a storm orb over armour, a spear over a hound.
    public int[] FadedRoad = { 8, 9, 26, 17, 14, 24, 8, 21 };
    // A species' blows in order, each a shape packed lowest first in twenties (four at most); how far each reaches in
    // thirty-twos (a thrust's length, a rush's); and each blow's wind-up in tenths of a second in sixteens.
    public int[] speciesBeats = { 0, 0, 0, 0,  2, 1263, 1, 41,  2, 11368, 3, 2,  8, 0, 168, 67370,  11, 6, 8, 42,  8, 1, 3, 442,  168, 8, 0, 3368,  0, 0, 0, 1248 };
    public int[] speciesReach = { 0, 0, 0, 0,  5, 0, 4, 229,  6, 206121, 0, 8,  5, 0, 229, 473550,  0, 0, 7, 7,  6, 5, 0, 7398,  165, 18, 0, 9348,  0, 0, 0, 230 };
    public int[] speciesTells = { 0, 0, 0, 0,  9, 2730, 11, 187,  11, 43417, 12, 13,  8, 0, 119, 43695,  13, 11, 10, 187,  7, 6, 10, 2952,  102, 8, 0, 1877,  0, 0, 0, 2952 };
    // The pause between two blows of a sequence, and after the last, in seconds; the radius of a shot or a burst.
    public float[] speciesGap = { 0, 0, 0, 0,  0, .5f, 0, .8f,  0, .8f, 0, 0,  0, 0, .35f, .35f,  0, 0, 0, .5f,  0, 0, 0, .8f,  .3f, 0, 0, .4f,  0, 0, 0, .8f };
    public float[] speciesRest = { 2.5f, 2.5f, 2.5f, 2.5f,  2.5f, 2.5f, 2.5f, 2.2f,  2.5f, 2.5f, 2f, 2.2f,  2.2f, 2.5f, 2.2f, 2.2f,  2.5f, 2.5f, 5f, 2f,  2.2f, 2f, 2.5f, 2.2f,  2.2f, 2.5f, 2.5f, 2.5f,  2.5f, 2.5f, 2.5f, 2.2f };
    public float[] speciesRadius = { 2.5f, 2.5f, 2.5f, 2.5f,  2.5f, 2f, 2.5f, 2.5f,  2.5f, 2.5f, 2.5f, 2.5f,  2.5f, 2.5f, 2.5f, 2.5f,  3f, 2.6f, 2.5f, 2.5f,  2.5f, 2.5f, 1.8f, 2.5f,  2.5f, 2.5f, 2.5f, 2.5f,  2.5f, 2.5f, 2.5f, 2.5f };
    // How fast it walks (0: it keeps its place); its life against the chapter's ordinary guard; how much of a blow from
    // the front gets through (1: all of it), and how much more the back takes while its back is open; how fast it turns,
    // in degrees a second (720: at once); how far off it may begin its next blow; the trait; and the part it loses at a
    // break (-1 none, 0 the shield, 1 the focus, 2 the crest).
    public float[] speciesSpeed = { 1.9f, 1.9f, 1.9f, 1.9f,  1.5f, 0, 1.4f, 1.7f,  1.3f, 0, 1.9f, 1.5f,  1.9f, .9f, 1.7f, 1.6f,  3.2f, 1f, 0, 1.3f,  1.9f, 3.6f, .9f, 1.8f,  1.8f, 0, 0, 2.2f,  1.9f, 1.9f, 1.9f, 1.8f };
    public float[] speciesLife = { 1, 1, 1, 1,  .9f, .7f, 1.2f, 1,  1.1f, .8f, 1, 1,  1, .6f, 1, 1,  .8f, 1.3f, .8f, 1,  .9f, .8f, .6f, 1,  1, .8f, .5f, 1,  1, 1, 1, 1 };
    public float[] speciesFront = { 1, 1, 1, 1,  1, 1, .3f, 1,  .15f, 1, 1, .3f,  .3f, 1, 1, .3f,  1, .25f, 1, .3f,  1, 1, 1, .3f,  1, 1, 1, .3f,  1, 1, 1, .3f };
    public float[] speciesBack = { 1, 1, 1, 1,  1, 1, 1, 1,  1, 1, 1.5f, 2.5f,  1, 1, 1, 1,  1, 1, 1, 2f,  1, 1, 1, 1,  1, 1, 1, 1,  1, 1, 1, 1 };
    public float[] speciesTurn = { 720, 720, 720, 720,  720, 720, 140, 720,  720, 720, 720, 220,  180, 720, 720, 160,  720, 150, 720, 200,  720, 720, 720, 720,  720, 720, 720, 300,  720, 720, 720, 720 };
    public float[] speciesDamage = { 1, 1, 1, 1,  1, .8f, 1, 1,  1, 1, 1, 1,  1, 0, 1, 1,  1, 1, 1, 1,  1, 1, .7f, 1,  1, 1, 0, 1,  1, 1, 1, 1 };
    public int[] speciesKit = { -1, -1, -1, -1,  -1, 1, 0, 2,  0, 1, 1, 2,  0, 1, 1, 2,  -1, 0, -1, 2,  -1, -1, 1, 2,  1, 1, 1, 2,  -1, -1, -1, 0 };
    public int[] speciesTrait = { 0, 0, 0, 0,  0, 0, TraitTail, TraitBelly,  TraitShieldUp, TraitPerched, TraitThrower, TraitBackOpen,  TraitStrafe, TraitBubbles, 0, TraitChannels,  TraitBomber, 0, TraitJet, TraitStuck,  TraitCounter, TraitHound, TraitCandle, TraitMirror,  0, TraitStormBird, TraitOrb, 0,  0, 0, 0, 0 };
    // The six orders three lanes can be struck in, as digits in threes: 012, 021, 102, 120, 201, 210.
    public int[] LaneOrders = { 5, 7, 11, 15, 19, 21 };
    // The foreman's run of stamps, below half its life: how many are left, and the blow it was begun on, which says
    // the order of the plates.
    private int heatLeft, heatFrom;

    // What the authority alone keeps of each enemy: when it next drops a bubble or makes a copy, how often it has been
    // struck behind or in a run, when it last took a perch.
    private double[] nextBubble = new double[7], nextGhost = new double[7], backAt = new double[7], hitAt = new double[7];
    private int[] backStrikes = new int[7], hitStrikes = new int[7], hops = new int[7];
    // Which blow of its sequence each enemy makes next, counted from the start of its life: a creature spawned into a
    // place whose last occupant had struck twice does not begin at the third blow.
    private int[] beat = new int[7];

    public void TickOwner(double now, float dt)
    {
        if (game == null || !Networking.IsOwner(game.gameObject)) return;
        if (now < nextTick) return;
        nextTick = now + 0.08;
        if (!game.IsCombat()) return;
        for (int s = 0; s < 4; s++)
        {
            if (game.ringReturnAt[s] <= 0 || now < game.ringReturnAt[s]) continue;
            game.ringReturnAt[s] = 0;
            VRCPlayerApi p = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
            if (!Utilities.IsValid(p) || game.health[s] <= 0) continue;
            int thrown = game.returnWeapon[s] % 100;
            bool thrownSkill = game.returnWeapon[s] >= 100;
            // The returning ring sweeps several enemies; a returning shield clips at most two.
            int limit = thrown == 2 ? (RefinedTrait(s, 2, 0) ? 4 : 2) : thrown == 19 && thrownSkill ? 3 : 2;
            int hits = 0;
            for (int e = 0; e < 7; e++)
            {
                if (!game.enemyActive[e] || hits >= limit) continue;
                if (SegmentDistance(game.enemyPositions[e], game.ringReturnOrigins[s], p.GetPosition()) > 1.8f) continue;
                DamageEnemy(s, e, thrown == 2 ? 12f : 10f, 8f, thrownSkill, now); hits++;
            }
            game.Dirty();
        }
        if (game.stage == 7) TickBoss(now);
        for (int i = 0; i < 7; i++)
        {
            if (!game.enemyActive[i] || game.enemyKinds[i] == 6) continue;
            if (game.bossPhase == 3 && game.bossChargeUntil > now) continue;
            // A strike that carries the enemy: it races to where the strike was aimed and does nothing else on the
            // way. It arrives exactly when the rush ends, whatever the tick.
            if (now < game.enemyLungeUntil[i])
            {
                // Held by vines: the rush stops where it has got to.
                if (now < game.enemyRootUntil[i]) { game.enemyLungeUntil[i] = 0; game.enemyLungeTo[i] = game.enemyPositions[i]; continue; }
                Vector3 left = game.enemyLungeTo[i] - game.enemyPositions[i]; left.y = 0;
                float remaining = (float)(game.enemyLungeUntil[i] - now);
                if (left.magnitude < 0.05f || remaining <= 0.02f) { game.enemyPositions[i] = game.enemyLungeTo[i]; game.enemyLungeUntil[i] = 0; }
                else game.enemyPositions[i] += left * Mathf.Clamp01(0.08f / remaining);
                continue;
            }
            if (now < game.enemyBreakUntil[i]) continue;
            if (game.enemyCastEnds[i] > 0)
            {
                // Held by vines: a cast being wound up is taken out of the enemy, and never lands.
                if (now < game.enemyRootUntil[i]) CancelCast(i);
                else if (now >= game.enemyCastEnds[i]) ResolveCast(i, now);
                continue;
            }
            int target = NearestPlayer(game.enemyPositions[i]);
            if (target < 0) continue;
            VRCPlayerApi player = VRCPlayerApi.GetPlayerById(game.rosterIds[target]);
            if (!Utilities.IsValid(player)) continue;
            Vector3 position = player.GetPosition();
            Vector3 delta = position - game.enemyPositions[i]; delta.y = 0;
            float distance = delta.magnitude;
            // No navigation through earlier rooms: enemies stay on their flat,
            // furnished encounter arena, with a readable aggro boundary. The fighting rooms were made wider, so the
            // boundary and the leash below were widened with them: a melee guard still reaches most of the floor.
            if (Vector3.Distance(position, game.EncounterPosition()) > AggroReach) continue;
            if (i == 6)
            {
                // A guardian turns at once and may begin a blow from across its arena; it does not walk, as it never
                // did, its blows and its own mechanic being what carry it.
                if (delta.sqrMagnitude > 0.1f) game.enemyForwards[i] = delta.normalized;
                if (now >= game.enemyRootUntil[i] && now >= game.enemyNextAttacks[i] && distance <= 24f && ClearLine(game.enemyPositions[i], position))
                    ScheduleBoss(position, now);
                continue;
            }
            int species = SpeciesOf(i), trait = i == 6 ? 0 : speciesTrait[species];
            // Turned towards its target at its own rate: a beast in a shell takes the better part of two seconds to come
            // round, and is outflanked while it does.
            if (delta.sqrMagnitude > 0.1f)
            {
                Vector3 wanted = delta.normalized, facing = game.enemyForwards[i]; facing.y = 0f;
                if (facing.sqrMagnitude < 0.01f) facing = Vector3.back;
                float angle = Vector3.Angle(facing, wanted), step = speciesTurn[species] * 0.08f;
                if (angle > step)
                {
                    float sign = Vector3.Dot(Vector3.Cross(facing, wanted), Vector3.up) < 0f ? -1f : 1f;
                    game.enemyForwards[i] = Quaternion.Euler(0f, sign * step, 0f) * facing;
                }
                else game.enemyForwards[i] = wanted;
            }
            // A stance kept for its time is let go when its time is past.
            int stance = game.enemyStance[i];
            if (stance != 0 && stance != 2 && game.enemyStanceUntil[i] > 0 && now >= game.enemyStanceUntil[i]) { SetStance(i, 0, 0); stance = 0; }
            // The shield-bearer's shield is up whenever it is not mid-blow, nor in the moment after one.
            if (trait == TraitShieldUp && game.enemyStance[i] == 0 && game.enemyCastEnds[i] <= 0 && now >= game.enemyStanceUntil[i]) SetStance(i, 2, 0);
            // Walking, each species its own way: straight on; crabwise, closing; round and round at a hound's distance;
            // back to a thrower's range; on to bursting range.
            float pace = now < game.enemySlowUntil[i] ? 0.65f : speciesSpeed[species];
            if (pace > 0f && stance != 6 && game.enemyCastEnds[i] <= 0 && now >= game.enemyRootUntil[i])
            {
                Vector3 toward = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector3.forward;
                Vector3 side = new Vector3(toward.z, 0f, -toward.x) * (i % 2 == 0 ? 1f : -1f);
                Vector3 heading = toward; float keep = 2.6f;
                if (trait == TraitBomber) keep = 2.9f;
                else if (trait == TraitThrower) { if (distance < 7f) heading = -toward; else if (distance > 12f) heading = toward; else heading = Vector3.zero; }
                else if (trait == TraitHound) { keep = 4f; heading = (toward * (distance > 5f ? 1f : .3f) + side * .9f).normalized; }
                else if (trait == TraitStrafe) { keep = 3f; heading = (toward * .55f + side * .85f).normalized; }
                if (heading.sqrMagnitude > 0.01f && distance > keep)
                {
                    Vector3 candidate = game.enemyPositions[i] + heading * pace * 0.08f;
                    if (Vector3.Distance(candidate, game.EncounterPosition()) < EnemyLeash && ClearLine(game.enemyPositions[i], candidate)) game.enemyPositions[i] = candidate;
                }
            }
            // What a species does of its own accord between blows.
            if (game.enemyBreakUntil[i] <= now && game.enemyCastEnds[i] <= 0 && now >= game.enemyRootUntil[i])
            {
                if (trait == TraitBubbles && now >= nextBubble[i])
                {
                    nextBubble[i] = now + 3;
                    float angle = hops[i] * 0.9f; hops[i]++;
                    PlaceHazard(HazardBubble, game.enemyPositions[i] + new Vector3(Mathf.Sin(angle) * 1.5f, 0f, Mathf.Cos(angle) * 1.5f), 1.2f, now + 8, i);
                }
                if (trait == TraitCandle && now >= nextGhost[i] && GhostsOf(i) == 0) { nextGhost[i] = now + 6; MakeGhost(i); }
                if (trait == TraitMirror && now >= nextGhost[i]) { nextGhost[i] = now + 8; while (GhostsOf(i) < 2 && MakeGhost(i) >= 0) { } }
            }
            // A guard held against a counter, a creature spent or stuck, and a bird brought down begin nothing.
            bool ready = game.enemyStance[i] == 0 || game.enemyStance[i] == 2 || game.enemyStance[i] == 5;
            if (ready && now >= game.enemyRootUntil[i] && now >= game.enemyNextAttacks[i] && distance <= RangeOf(i) && ClearLine(game.enemyPositions[i], position))
                ScheduleEnemy(i, position, now);
        }
        TickHazards(now);
        game.Dirty();
    }

    private bool ClearLine(Vector3 a, Vector3 b)
    {
        return !Physics.Linecast(a + Vector3.up * 0.9f, b + Vector3.up * 0.9f, obstructionMask, QueryTriggerInteraction.Ignore);
    }

    public void SpawnWave()
    {
        int budget = game.encounterPlayers <= 1 ? 4 : 6;
        int count = Mathf.Min(budget, 8 - game.routeSpawned);
        for (int i = 0; i < count; i++)
        {
            int ordinal = game.routeSpawned;
            // The chapter's three creatures in turn; the last chapter's road is the earlier ones', faded, in companies.
            int species = game.chapter == 7 && ordinal >= 0 && ordinal < FadedRoad.Length ? FadedRoad[ordinal] : game.chapter * 4 + ordinal % 3;
            // At most two storm orbs walk one road: a third's place is taken by a creature of the chapter.
            if (species >= 4 && species < SpeciesCount && speciesTrait[species] == TraitOrb)
            {
                int orbs = 0;
                for (int o = 0; o < i; o++) if (game.enemyActive[o] && game.enemySpecies[o] >= 4 && game.enemySpecies[o] < SpeciesCount && speciesTrait[game.enemySpecies[o]] == TraitOrb) orbs++;
                if (orbs >= 2) species = game.chapter == 7 ? FadedRoad[0] : game.chapter * 4;
            }
            int kind = species % 4;
            Spawn(i, kind, (52f + game.chapter * 6f) * speciesLife[species] * game.DifficultyScale() * game.EnemyHealthScale(), ordinal, species);
            game.routeSpawned++;
        }
        game.Dirty();
    }

    public void SpawnElite()
    {
        Spawn(0, 3, (210f + game.chapter * 20f) * game.DifficultyScale() * game.EnemyHealthScale(), 8, game.chapter * 4 + 3);
        game.Dirty();
    }

    public void Spawn(int i, int kind, float hp, int receipt, int species)
    {
        double now = game.Now();
        game.enemyKinds[i] = kind; game.enemyReceipts[i] = receipt;
        game.enemySpecies[i] = species; game.enemyStance[i] = 0; game.enemyStanceUntil[i] = 0; game.enemyGhostOf[i] = -1;
        game.enemyLane[i] = -1; game.enemyMeasure[i] = 0f; game.enemyOrder[i] = 0;
        game.enemyActive[i] = true; game.enemyHealth[i] = hp; game.enemyMaxHealth[i] = hp;
        game.enemyPosture[i] = 0; game.enemyShapes[i] = 0; game.enemyCastEnds[i] = 0;
        game.enemyBreakUntil[i] = 0; game.enemyMarkedUntil[i] = 0; game.enemySlowUntil[i] = 0; game.enemyRootUntil[i] = 0;
        game.enemyPartLost[i] = 0; game.enemyHitAmount[i] = 0f; game.enemyCancels[i] = 0;
        game.enemyLungeUntil[i] = 0; game.enemyLungeTo[i] = game.enemyPositions[i];
        game.enemyNextAttacks[i] = now + (i == 6 ? 1.8 : 1.8 + i * 0.4);
        float angle = i * Mathf.PI / 3;
        game.enemyPositions[i] = game.EncounterPosition() + new Vector3(Mathf.Sin(angle) * 5f, 0, Mathf.Cos(angle) * 5f);
        game.enemyForwards[i] = Vector3.back;
        if (kind == 3) game.enemyPositions[i] = game.EncounterPosition();
        nextBubble[i] = now + 2; nextGhost[i] = now + 6; backAt[i] = 0; hitAt[i] = 0; backStrikes[i] = 0; hitStrikes[i] = 0; hops[i] = 0; beat[i] = 0;
        // A vent is built into the wall and never moves; a creature with copies of itself brings two along.
        int trait = i == 6 ? 0 : speciesTrait[species];
        if (trait == TraitJet) game.enemyPositions[i] = game.EncounterPosition() + new Vector3(Mathf.Sin(angle) * 7f, 0, Mathf.Cos(angle) * 7f);
        if (trait == TraitMirror) { MakeGhost(i); MakeGhost(i); nextGhost[i] = now + 12; }
    }

    public void BeginBoss()
    {
        game.StopEnemies();
        game.bossPhase = 1; game.bossCycle = 0; game.bossMechanicMask = 0;
        game.bossTrial = 0; game.bossTrueIndex = 0; game.bossLights = 0;
        game.bossMechanicUntil = 0; game.bossChargeUntil = 0;
        float hp = (game.chapter == 7 ? 3200f : 1200f + game.chapter * 130f) * game.DifficultyScale() * game.EnemyHealthScale();
        Spawn(6, 4, hp, -1, 28 + game.chapter - 1);
        game.enemyPositions[6] = game.ArenaPosition();
        if (game.chapter == 5) SwapIllusions();
        game.Dirty();
    }

    private int NearestPlayer(Vector3 origin)
    {
        int best = -1; float distance = 9999f;
        for (int s = 0; s < 4; s++)
        {
            if (game.health[s] <= 0) continue;
            VRCPlayerApi player = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
            if (!Utilities.IsValid(player)) continue;
            float d = Vector3.Distance(origin, player.GetPosition());
            if (d < distance) { best = s; distance = d; }
        }
        return best;
    }

    // The place of a digit of a packed number: `place` counts from the lowest.
    public static int Digit(int packed, int place, int radix)
    {
        for (int i = 0; i < place; i++) packed /= radix;
        return packed % radix;
    }
    // How many blows a species' sequence holds.
    public int Beats(int species)
    {
        int count = 0;
        for (int b = 0; b < 4; b++) if (Digit(speciesBeats[species], b, 20) > 0) count = b + 1;
        return count;
    }
    // Which blow of its sequence an enemy makes next.
    public int NextBeat(int e)
    {
        int beats = Beats(SpeciesOf(e));
        return beats > 0 ? beat[e] % beats : 0;
    }
    // The species of an enemy of the pool, as the tables know it: its own where it has one, else the creature of its
    // kind in the chapter it stands in, the last chapter's being its road's. A guardian is of no species in the tables,
    // which say nothing of guardians: it is given the first row, which says nothing of anything.
    public int SpeciesOf(int e)
    {
        if (e == 6 || game.enemyKinds[e] == 4) return 0;
        int species = game.enemySpecies[e];
        if (species >= 4 && species < SpeciesCount) return species;
        species = game.chapter * 4 + game.enemyKinds[e] % 4;
        return species < 28 ? species : FadedRoad[Mathf.Abs(e) % FadedRoad.Length];
    }
    public int SpeciesTrait(int e)
    {
        int species = SpeciesOf(e);
        return e == 6 ? 0 : speciesTrait[species];
    }

    // How far off an enemy may begin its next blow: a rush as far as it carries and a little past, a thrust as far as
    // it reaches and a little past, a shot or a volley from across the room, a burst from just inside its radius.
    public float RangeOf(int e)
    {
        int species = SpeciesOf(e), beat = NextBeat(e);
        int shape = Digit(speciesBeats[species], beat, 20);
        if (shape == 0) return 0f;
        if (shape == 3 || shape == Lanes || shape == Order) return 22f;
        if (shape == Burst) return speciesRadius[species] + .5f;
        // A sweep or a stamp reaches as far as its ground tells.
        if (shape == 2 || shape == 6) return 7f;
        return Digit(speciesReach[species], beat, 32) + 1.2f;
    }

    private void ScheduleEnemy(int e, Vector3 target, double now)
    {
        int species = SpeciesOf(e), blow = NextBeat(e), trait = speciesTrait[species];
        int shape = Digit(speciesBeats[species], blow, 20);
        if (shape == 0) return;
        float tell = Mathf.Max(.4f, Digit(speciesTells[species], blow, 16) * .1f);
        float measure = Digit(speciesReach[species], blow, 32);
        // A shot's reach is its radius, a tail's the ground behind, a burst's its radius.
        if (shape == 3 || shape == Burst) measure = speciesRadius[species];
        if (shape == Tail) measure = 4f;
        // The lane: the gap in a volley, which turns with each one; or, where the order of lanes is the species' trait,
        // the next lane of the order told just before.
        int lane = -1;
        if (shape == Lanes) lane = beat[e] % 3;
        if (shape == Order) { game.enemyOrder[e] = LaneOrders[(beat[e] / 4) % 6]; game.enemyLane[e] = -1; }
        if (shape == Thrust && trait == TraitChannels) lane = Digit(game.enemyOrder[e], blow - 1, 3);
        BeginCast(e, shape, target, now, game.TelegraphScale() * tell, measure, lane);
    }

    private void BeginCast(int e, int shape, Vector3 target, double now, float duration)
    {
        BeginCast(e, shape, target, now, duration, 0f, -1);
    }

    private void BeginCast(int e, int shape, Vector3 target, double now, float duration, float measure, int lane)
    {
        game.enemyOrigins[e] = game.enemyPositions[e];
        game.enemyAims[e] = target;
        Vector3 direction = target - game.enemyPositions[e]; direction.y = 0;
        if (direction.sqrMagnitude < 0.1f) direction = Vector3.forward;
        game.enemyForwards[e] = direction.normalized;
        game.enemyShapes[e] = shape;
        game.enemyCastEnds[e] = now + duration;
        game.enemyCastSerials[e]++; beat[e]++;
        game.enemyMeasure[e] = measure; game.enemyLane[e] = lane;
        // A charge carries the enemy through where its target stands; a sweep steps in behind the blow. The ground
        // it tells is the ground it will cross.
        float carry = shape == 1 ? Mathf.Min(Vector3.Distance(target, game.enemyPositions[e]) + 1.2f, LungeReach) : shape == 2 ? StepReach : 0f;
        game.enemyLungeTo[e] = carry > 0 ? LungeEnd(e, game.enemyForwards[e], carry) : game.enemyPositions[e];
        game.enemyLungeUntil[e] = 0;
        // What it holds as it winds up: a bomber swells; whatever stance it held is let go, a shield-bearer's shield
        // among them, which comes back after the blow.
        if (e != 6)
        {
            int trait = SpeciesTrait(e);
            game.enemyStance[e] = trait == TraitBomber ? 1 : 0;
            game.enemyStanceUntil[e] = trait == TraitBomber ? now + duration : 0;
        }
        game.Dirty();
    }

    // How far along its facing an enemy can be carried: up to reach, stopping before a wall, and for the ordinary
    // guards before the edge of the ground they keep to.
    private Vector3 LungeEnd(int e, Vector3 direction, float reach)
    {
        Vector3 from = game.enemyPositions[e], at = from;
        for (float d = 0.5f; d <= reach; d += 0.5f)
        {
            Vector3 next = from + direction * d;
            if (e != 6 && Vector3.Distance(next, game.EncounterPosition()) >= EnemyLeash) break;
            if (!ClearLine(from, next + direction * 0.6f)) break;
            at = next;
        }
        return at;
    }

    private void ScheduleBoss(Vector3 target, double now)
    {
        int c = game.chapter;
        int cycle = game.bossCycle;
        int shape = cycle % 3 == 0 ? 1 : cycle % 3 == 1 ? 2 : 3;
        float duration = game.TelegraphScale() * 1.3f;
        float measure = 0f; int lane = -1;
        if (c == 1)
        {
            // The stag's own blows (the design's): a sweep of its horns, a stamp of its forefeet that shakes the ground
            // about it, and the straight charge. Below half health it charges twice one after the other, and the first
            // charge's line tells where the second goes.
            if (game.bossPhase == 2) shape = cycle % 4 < 2 ? 1 : cycle % 4 == 2 ? 2 : Burst;
            else shape = cycle % 3 == 0 ? 1 : cycle % 3 == 1 ? 2 : Burst;
            if (shape == Burst) measure = 4.5f;
        }
        else if (c == 2)
        {
            int perch = cycle % 3;
            if ((game.bossMechanicMask & (1 << perch)) != 0)
            {
                game.bossMechanicMask &= ~(1 << perch); game.bossTrial++;
                game.enemyPositions[6] = game.ArenaPosition();
                BreakEnemy(6, game.bossTrial % 2 == 0 ? 9f : 5f, now);
                game.notice = "风闸关着，石鹫跌落。"; return;
            }
            game.enemyPositions[6] = game.ArenaPosition() + new Vector3(Mathf.Sin(perch * 2.0944f) * 5, 0, Mathf.Cos(perch * 2.0944f) * 5);
            // The griffin's own blows: a dive, and blades of wind in three lanes with one gap between them, to be stood
            // in. False dive: one-wing tell, no hit; shape7 is a dashed safe warning.
            shape = cycle % 3 == 2 ? Lanes : 1;
            if (shape == Lanes) { measure = 16f; lane = (cycle / 3) % 3; }
            if (game.bossPhase == 2 && cycle % 4 == 1) shape = 7;
        }
        else if (c == 3)
        {
            // The jellyfish's own blows (the design's): a ring of water with a gap in it, a jet that leaves a stretch of
            // dangerous water where it lands, and the cross of its tentacles. It draws its water while the ring is told.
            shape = cycle % 3 == 0 ? 4 : cycle % 3 == 1 ? 3 : 5;
            if (cycle % 3 == 0)
            {
                game.bossMechanicMask = 0; game.bossMechanicUntil = now + 12;
                game.notice = game.ExplicitHints() ? "水母在吸水：12 秒内冻结任意两道水流。" : "水母在吸水。";
            }
        }
        else if (c == 4)
        {
            // The foreman's own blows (the design's): a sweep of its left arm, a bolt from its chest, a slam of its right
            // arm, and a line of fire from its forge-heart eight metres long. The bolt is the one its armour is cooled
            // by, where it lands. Below half its life, every fourth blow begins a run of four stamps in place of it,
            // one on each floor plate in turn, each leaving its plate too hot to stand on.
            if (heatLeft > 0)
            {
                int stamp = 4 - heatLeft;
                lane = (heatFrom + stamp) % 4; shape = 6; measure = 0f; duration = game.TelegraphScale() * .8f;
                target = game.NodePosition(lane);
            }
            else if (game.bossPhase == 2 && cycle % 4 == 3) { heatLeft = 4; heatFrom = cycle; lane = heatFrom % 4; shape = 6; measure = 0f; duration = game.TelegraphScale() * .8f; target = game.NodePosition(lane); }
            else
            {
                shape = cycle % 4 == 0 ? 2 : cycle % 4 == 1 ? 3 : cycle % 4 == 2 ? 6 : Thrust;
                if (shape == Thrust) measure = 8f;
            }
        }
        else if (c == 5)
        {
            if (cycle % 2 == 0) SwapIllusions();
            shape = cycle % 3 == 2 ? 5 : cycle % 3 == 1 ? 1 : 2;
        }
        else if (c == 6)
        {
            // The thunderer's blows (the design's): a rush with its spear, an arc of lightning from its hand, and a
            // bolt from the sky, marked for a second and a fifth before it falls.
            shape = cycle % 3 == 2 ? 3 : cycle % 3 == 1 ? 2 : 1;
            if (shape == 3) duration = game.TelegraphScale() * 1.2f;
        }
        else if (c == 7)
        {
            // The last keeper's blows (the design's): a straight stroke of its sword six metres long, a sweep, and a
            // rush. Its second and third phases go by its trials and its lamps, as they did.
            if (game.bossPhase == 2) shape = game.bossTrial == 1 ? 6 : game.bossTrial == 2 ? 5 : 2;
            else if (game.bossPhase == 3) shape = cycle % 2 == 0 ? 1 : 3;
            else
            {
                shape = cycle % 3 == 0 ? Thrust : cycle % 3 == 1 ? 2 : 1;
                if (shape == Thrust) measure = 6f;
            }
        }
        BeginCast(6, shape, target, now, duration, measure, lane);
        game.bossCycle++;
    }

    private void ResolveCast(int e, double now)
    {
        int shape = game.enemyShapes[e];
        Vector3 origin = game.enemyOrigins[e];
        Vector3 aim = game.enemyAims[e];
        Vector3 direction = game.enemyForwards[e];
        float measure = game.enemyMeasure[e]; int lane = game.enemyLane[e];
        game.enemyCastEnds[e] = 0; game.enemyShapes[e] = 0; game.enemyLane[e] = -1;
        int species = e == 6 ? 0 : SpeciesOf(e);
        int trait = e == 6 ? 0 : speciesTrait[species];
        float damage = e == 6 ? 26f + game.chapter * 1.5f : game.enemyKinds[e] == 3 ? 23f : 14f;
        // A burst is the worst of what a creature does, a tail's flick the least; the rest by the species.
        if (e != 6) damage = shape == Burst ? 26f : shape == Tail ? 12f : damage * speciesDamage[species];
        // A charge reaches as far as it is carried and a body's length past the end of it, and no further: the ground
        // the line told is the ground the rush crosses. Everything else keeps its reach.
        float reach = Vector3.Distance(game.enemyLungeTo[e], origin) + 1.2f;
        // An order told strikes nothing; neither does a feint.
        if (shape != 7 && shape != Order)
        {
            for (int s = 0; s < 4; s++)
            {
                VRCPlayerApi p = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
                if (!Utilities.IsValid(p) || game.health[s] <= 0) continue;
                if (InHazard(p.GetPosition(), shape, origin, aim, direction, reach, lane, measure) && ClearLine(origin, p.GetPosition())) game.Hurt(s, damage, origin, e);
            }
        }
        if (e == 6) ResolveBossMechanic(shape, origin, aim, direction, now, reach);
        // What a guardian's blow leaves on the ground: the jellyfish's jet a stretch of dangerous water where it landed,
        // and below half its life one of the three ways round its arena at each ring, two left dry; the foreman's line of
        // fire three flames along it, and each of its stamps its plate too hot to stand on.
        if (e == 6 && game.chapter == 3 && shape == 3) PlaceHazard(HazardFoam, aim, 2.5f, now + 6, 6);
        if (e == 6 && game.chapter == 3 && game.bossPhase == 2 && shape == 4)
        {
            float way = (game.bossCycle % 3) * 2.0944f;
            PlaceHazard(HazardFoam, game.ArenaPosition() + new Vector3(Mathf.Sin(way) * 4f, 0f, Mathf.Cos(way) * 4f), 2.5f, now + 5, 6);
        }
        if (e == 6 && game.chapter == 4 && shape == Thrust)
            for (int k = 1; k <= 3; k++) PlaceHazard(HazardFlame, origin + direction * (k * 2.6f - .8f), 1.6f, now + 1.5, 6);
        if (e == 6 && game.chapter == 4 && shape == 6 && lane >= 0)
        {
            PlaceHazard(HazardOverheat, game.NodePosition(lane), 2.4f, now + 1.6, 6);
            if (heatLeft > 0) heatLeft--;
        }
        if (!game.enemyActive[e]) return;
        int beats = Beats(species);
        bool last = beats == 0 || beat[e] % beats == 0;
        if (e != 6)
        {
            // A vent's fire stands where it fired for a moment after.
            if (trait == TraitJet && shape == Thrust)
                for (int k = 1; k <= 3; k++) PlaceHazard(HazardFlame, origin + direction * (k * 2f - .5f), 1.6f, now + 1.5, e);
            // A bomber spends itself: the burst is its death, and counts for the road as any other's does.
            if (trait == TraitBomber && shape == Burst)
            {
                game.enemyHealth[e] = 0; game.enemyStance[e] = 0; game.enemyActive[e] = false;
                game.EnemyDefeated(e); return;
            }
            // What the last blow of a sequence leaves: a bird on the ground, a thrower spent, a captain and a foreman
            // with their backs open; and a shield-bearer's shield stays down a moment after its blow.
            if (last)
            {
                if (trait == TraitPerched) SetStance(e, 6, now + 2.5);
                else if (trait == TraitThrower) SetStance(e, 4, now + 2);
                else if (trait == TraitBackOpen) SetStance(e, 4, now + 2.5);
                else if (trait == TraitStuck) SetStance(e, 4, now + 3);
                else if (trait == TraitShieldUp) game.enemyStanceUntil[e] = now + .6;
            }
        }
        if (game.enemyBreakUntil[e] <= now)
        {
            // The blow has landed: now the enemy is carried to where the strike was aimed. A stunned enemy stays
            // where it is, and so does one the fight has just thrown elsewhere, such as the stag brought down on a
            // severed root.
            if (Vector3.Distance(game.enemyPositions[e], game.enemyOrigins[e]) > 0.5f) game.enemyLungeTo[e] = game.enemyPositions[e];
            if ((game.enemyLungeTo[e] - game.enemyPositions[e]).sqrMagnitude > 0.01f) game.enemyLungeUntil[e] = now + LungeSeconds;
            if (e == 6) game.enemyNextAttacks[e] = now + 1.9;
            else game.enemyNextAttacks[e] = now + (last ? speciesRest[species] : speciesGap[species]);
            if (e == 6 && game.chapter == 1 && game.bossPhase == 2 && game.bossCycle % 4 == 1) game.enemyNextAttacks[e] = now + 0.4;
            // The foreman's stamps come one upon the next.
            if (e == 6 && game.chapter == 4 && heatLeft > 0) game.enemyNextAttacks[e] = now + 0.35;
        }
        game.Dirty();
    }

    private void SetStance(int e, int stance, double until)
    {
        game.enemyStance[e] = stance; game.enemyStanceUntil[e] = until;
        game.Dirty();
    }

    // A guarded blow was struck home at an enemy: the elite of the first chapter shows its belly to whoever stands it.
    public void Blocked(int attacker, double now)
    {
        if (attacker < 0 || attacker > 5 || !game.enemyActive[attacker]) return;
        if (SpeciesTrait(attacker) == TraitBelly) SetStance(attacker, 5, now + 4);
    }

    // Where a perched creature takes its perch: three about the encounter, one after another as it is struck.
    public Vector3 Perch(int e, int hop)
    {
        float angle = (e * 2 + hop) * 2.0944f + .6f;
        return game.EncounterPosition() + new Vector3(Mathf.Sin(angle) * 5, 0, Mathf.Cos(angle) * 5);
    }

    // The copies a creature has standing.
    public int GhostsOf(int owner)
    {
        int count = 0;
        for (int i = 0; i < 6; i++) if (game.enemyActive[i] && game.enemyGhostOf[i] == owner) count++;
        return count;
    }

    // A hollow copy of a creature, in a place of the pool not in use: one blow lays it, and it strikes nothing.
    public int MakeGhost(int owner)
    {
        for (int i = 0; i < 6; i++)
        {
            if (i == owner || game.enemyActive[i]) continue;
            game.enemyActive[i] = true; game.enemyKinds[i] = 6; game.enemyGhostOf[i] = owner; game.enemyReceipts[i] = -1;
            game.enemySpecies[i] = owner == 6 ? 0 : game.enemySpecies[owner];
            game.enemyHealth[i] = 1; game.enemyMaxHealth[i] = 1; game.enemyPosture[i] = 0;
            game.enemyShapes[i] = 0; game.enemyCastEnds[i] = 0; game.enemyBreakUntil[i] = 0; game.enemyMarkedUntil[i] = 0; game.enemyRootUntil[i] = 0;
            game.enemyStance[i] = 0; game.enemyStanceUntil[i] = 0; game.enemyPartLost[i] = 0; game.enemyCancels[i] = 0; game.enemyLane[i] = -1;
            game.enemyNextAttacks[i] = game.Now() + 1e6;
            float angle = (owner * 2 + i) * 2.0944f + .3f;
            game.enemyPositions[i] = game.enemyPositions[owner] + new Vector3(Mathf.Sin(angle) * 1.8f, 0, Mathf.Cos(angle) * 1.8f);
            game.enemyForwards[i] = game.enemyForwards[owner];
            game.Dirty();
            return i;
        }
        return -1;
    }

    // Dangerous ground: laid in a place of the pool not in use, or one whose time is past.
    public int PlaceHazard(int kind, Vector3 at, float radius, double until, int owner)
    {
        double now = game.Now();
        for (int h = 0; h < 16; h++)
            if (game.hazardKind[h] == 0 || game.hazardUntil[h] <= now)
            {
                game.hazardKind[h] = kind; game.hazardPos[h] = at; game.hazardRadius[h] = radius; game.hazardUntil[h] = until; game.hazardOwner[h] = owner;
                game.Dirty(); return h;
            }
        return -1;
    }

    // The ground's own work each tick: a bubble bursts under a foot, hurts it a little and slows it; a flame burns
    // whoever stands in it, as often as a blow may land; so do dangerous water, which slows too, and a plate gone hot.
    private void TickHazards(double now)
    {
        bool changed = false;
        for (int h = 0; h < 16; h++)
        {
            int kind = game.hazardKind[h];
            if (kind == 0) continue;
            if (game.hazardUntil[h] <= now) { game.hazardKind[h] = 0; changed = true; continue; }
            for (int s = 0; s < 4; s++)
            {
                VRCPlayerApi p = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
                if (!Utilities.IsValid(p) || game.health[s] <= 0) continue;
                Vector3 flat = p.GetPosition() - game.hazardPos[h]; flat.y = 0;
                if (flat.magnitude > game.hazardRadius[h]) continue;
                if (kind == HazardBubble)
                {
                    game.Hurt(s, 10f, game.hazardPos[h], game.hazardOwner[h]);
                    game.slowUntil[s] = now + 2;
                    game.hazardKind[h] = 0; changed = true;
                    break;
                }
                if (kind == HazardFlame) game.Hurt(s, 6f, game.hazardPos[h], game.hazardOwner[h]);
                // Dangerous water: cold and heavy, it slows whoever stands in it and wears at them.
                if (kind == HazardFoam) { game.Hurt(s, 5f, game.hazardPos[h], game.hazardOwner[h]); game.slowUntil[s] = now + 1; }
                // A plate gone too hot burns like a blow.
                if (kind == HazardOverheat) game.Hurt(s, 12f, game.hazardPos[h], game.hazardOwner[h]);
            }
        }
        if (changed) game.Dirty();
    }

    // Whether a storm orb lives within six metres of an enemy: its shell halves what its neighbours take.
    public bool ShieldedBy(int e, double now)
    {
        for (int o = 0; o < 6; o++)
            if (o != e && game.enemyActive[o] && game.enemyKinds[o] != 6 && SpeciesTrait(o) == TraitOrb && Vector3.Distance(game.enemyPositions[o], game.enemyPositions[e]) <= 6f) return true;
        return false;
    }

    // What a living creature answers a blow with. A beast in a shell whips its tail at whoever has crossed behind it
    // twice in three seconds; a masked fencer that has taken three blows in two seconds holds its guard, and the next
    // blow that lands on its guard is answered at once with a thrust at whoever struck; a perched bird takes another
    // perch, unless it has come down to the ground.
    private void Answer(int e, int trait, Vector3 at, bool behind, double now)
    {
        if (trait == TraitTail)
        {
            if (!behind) return;
            backStrikes[e] = now - backAt[e] <= 3 ? backStrikes[e] + 1 : 1; backAt[e] = now;
            if (backStrikes[e] >= 2 && game.enemyCastEnds[e] <= 0 && now >= game.enemyNextAttacks[e] && game.enemyBreakUntil[e] <= now)
            // The tail covers the ground behind the beast: it is told towards the striker's own reflection in the beast, so that the beast's facing stays what it was.
            { backStrikes[e] = 0; BeginCast(e, Tail, game.enemyPositions[e] * 2f - at, now, game.TelegraphScale() * .9f, 4f, -1); }
        }
        else if (trait == TraitCounter)
        {
            if (game.enemyStance[e] == 3)
            {
                SetStance(e, 0, 0); hitStrikes[e] = 0;
                game.enemyNextAttacks[e] = now + 1.6;
                BeginCast(e, Thrust, at, now, game.TelegraphScale() * .45f, 6f, -1);
                return;
            }
            hitStrikes[e] = now - hitAt[e] <= 2 ? hitStrikes[e] + 1 : 1; hitAt[e] = now;
            if (hitStrikes[e] >= 3) { hitStrikes[e] = 0; SetStance(e, 3, now + 1.5); }
        }
        else if ((trait == TraitPerched || trait == TraitStormBird) && game.enemyStance[e] != 6 && game.enemyShapes[e] != 1)
        {
            hops[e]++;
            game.enemyPositions[e] = Perch(e, hops[e]);
            game.Dirty();
        }
    }

    // Shape and dimensions are shared with SLHEnemyView. Every tell leaves a
    // walkable route; ring waves have both an inner refuge and a visible gap. `reach` is how far a charge carries.
    public bool InHazard(Vector3 point, int shape, Vector3 origin, Vector3 aim, Vector3 forward, float reach)
    {
        return InHazard(point, shape, origin, aim, forward, reach, -1, 0f);
    }

    // The same, with the lane and the measure of the blow: a thrust's line lies `lane` lanes over from the striker, the
    // middle lane being 1; a volley's gap is its lane, counted 0 to 2 from the striker's left; a burst's radius and a
    // volley's length are its measure.
    public bool InHazard(Vector3 point, int shape, Vector3 origin, Vector3 aim, Vector3 forward, float reach, int lane, float measure)
    {
        point.y = 0; origin.y = 0; aim.y = 0; forward.y = 0;
        Vector3 relative = point - origin;
        float distance = relative.magnitude;
        float along = Vector3.Dot(relative, forward);
        float side = Mathf.Abs(relative.x * forward.z - relative.z * forward.x);
        // Which side of the line the point lies on, by the striker's left: the striker's right is its forward crossed with up.
        float handed = relative.x * forward.z - relative.z * forward.x;
        if (shape == 1) return along >= -0.5f && along <= reach && side <= 1.35f;
        if (shape == 2) return distance <= 7f && (distance < 0.4f || Vector3.Dot(relative.normalized, forward) > 0.5f);
        if (shape == 3) return Vector3.Distance(point, aim) <= (measure > 0f ? measure : 2.5f);
        if (shape == 4) return distance > 4f && distance < 6.2f && Vector3.Dot(relative.normalized, forward) < 0.55f;
        if (shape == 5) return Mathf.Abs(along) <= 8f && side <= 1.1f || Mathf.Abs(along) <= 1.1f && side <= 8f;
        if (shape == 6) return Vector3.Distance(point, aim) < 3.2f;
        // A thrust: a line `measure` long and 2.4 wide along the striker's facing, a lane over where a lane is named.
        if (shape == Thrust) return along >= -0.5f && along <= measure && Mathf.Abs(handed - (lane - 1) * 3.2f) <= 1.2f;
        // Three lanes, each 2.4 wide, their centres 3.2 apart about the striker's line: all but the gap.
        if (shape == Lanes)
        {
            if (along < 0f || along > measure) return false;
            float nearest = Mathf.RoundToInt(handed / 3.2f);
            if (Mathf.Abs(handed - nearest * 3.2f) > 1.2f) return false;
            return Mathf.RoundToInt(nearest + 1f) != lane;
        }
        // A burst: the ground about the striker to its radius.
        if (shape == Burst) return distance <= measure;
        // A tail: the ground behind the striker to its reach.
        if (shape == Tail) return distance <= measure && Vector3.Dot(relative.normalized, forward) < -0.3f;
        return false;
    }

    private void ResolveBossMechanic(int shape, Vector3 origin, Vector3 aim, Vector3 forward, double now, float reach)
    {
        int c = game.chapter;
        if (c == 1 && shape == 1)
        {
            for (int n = 0; n < 3; n++)
            {
                if ((game.bossMechanicMask & (1 << n)) == 0) continue;
                Vector3 root = game.NodePosition(n);
                if (SegmentDistance(root, origin, origin + forward * reach) < 2.7f)
                {
                    game.bossMechanicMask &= ~(1 << n);
                    game.enemyPositions[6] = root;
                    BreakEnemy(6, 7f, now); game.notice = "鹿王撞上断根，灯核暴露！"; break;
                }
            }
        }
        else if (c == 4 && shape == 3)
        {
            if (Vector3.Distance(aim, game.NodePosition(0)) < 3.5f) game.bossMechanicMask |= 3;
            if (Vector3.Distance(aim, game.NodePosition(2)) < 3.5f) game.bossMechanicMask |= 12;
            CheckArmor(now);
        }
        else if (c == 6 && shape == 3)
        {
            for (int n = 0; n < 3; n++)
            {
                if (game.bossPhase == 2 && n == game.bossCycle % 3) continue;
                if (Vector3.Distance(aim, game.NodePosition(n)) < 3.5f) game.bossMechanicMask |= 1 << n;
            }
            CheckRods(now);
        }
    }

    private void TickBoss(double now)
    {
        if (!game.enemyActive[6]) return;
        float fraction = game.enemyHealth[6] / Mathf.Max(1, game.enemyMaxHealth[6]);
        if (game.chapter == 7)
        {
            if (game.bossPhase == 1 && fraction <= 0.667f)
            {
                game.bossPhase = 2; game.bossMechanicMask = 0; game.bossTrial = 0;
                game.notice = game.ExplicitHints() ? "六灯失序：依次点亮回响对 一二、三四、五六。" : "六盏灯乱了序。";
            }
            if (game.bossPhase == 2 && game.bossTrial >= 3 && fraction <= 0.334f)
            {
                game.bossPhase = 3; game.bossMechanicMask = 0; game.bossLights = 0; game.bossChargeUntil = now + 8;
                game.enemyCastEnds[6] = 0; game.enemyShapes[6] = 0; game.enemyNextAttacks[6] = now + 8.5;
                game.notice = "熄灯！8 秒内点亮安全灯，站到亮着的灯旁。";
            }
            if (game.bossPhase == 3)
            {
                if (game.bossChargeUntil <= 0 && game.enemyBreakUntil[6] <= now && game.bossTrial < 4)
                { game.bossChargeUntil = now + 8; game.bossLights = 0; }
                if (game.bossChargeUntil > 0 && now >= game.bossChargeUntil)
                {
                    int needed = Mathf.Clamp(game.encounterPlayers, 1, 3);
                    bool complete = game.bossLights >= needed;
                    for (int s = 0; s < 4; s++)
                    {
                        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
                        if (!Utilities.IsValid(p) || game.health[s] <= 0) continue;
                        bool safe = false;
                        if (complete)
                            for (int n = 0; n < needed; n++) if (Vector3.Distance(p.GetPosition(), game.NodePosition(n)) < 4.8f) safe = true;
                        if (!safe) game.Hurt(s, 65f, game.ArenaPosition(), 6);
                    }
                    if (complete)
                    { game.bossTrial = 4; BreakEnemy(6, 9f, now); game.bossChargeUntil = 0; game.notice = "灯座挡下熄灯冲击，灯核完全暴露！"; }
                    else
                    { game.bossLights = 0; game.bossChargeUntil = now + 8; game.enemyCastEnds[6] = 0; game.enemyShapes[6] = 0; game.enemyNextAttacks[6] = now + 8.5; game.notice = "灯没点齐，再来一次。"; }
                }
            }
        }
        else if (fraction < 0.5f && game.bossPhase == 1)
        {
            game.bossPhase = 2; game.notice = "守护者被激怒了。";
            if (game.chapter == 1 || game.chapter == 3 || game.chapter == 6)
            {
                Spawn(0, 0, 70f * game.DifficultyScale() * game.EnemyHealthScale(), -1, game.chapter * 4);
                Spawn(1, 2, 65f * game.DifficultyScale() * game.EnemyHealthScale(), -1, game.chapter * 4 + 2);
            }
        }
    }

    public void UseBossNode(int s, int node, double now)
    {
        int c = game.chapter;
        bool explain = game.ExplicitHints();
        if (c == 1 && node < 3 && game.HasWeapon(s, 1))
        { game.bossMechanicMask |= 1 << node; game.notice = explain ? "藤结已断。站到粗根另一侧，引它直线冲撞。" : "藤结断了。"; }
        else if (c == 2)
        {
            int perch = node < 3 ? node : node >= 4 && node <= 6 ? node - 4 : -1;
            if (perch >= 0 && (node >= 4 || game.HasWeapon(s, 2)))
            { game.bossMechanicMask |= 1 << perch; game.notice = explain ? "风闸已关。等它落到这座栖点。" : "风闸落下了。"; }
        }
        else if (c == 3 && node < 3 && game.HasWeapon(s, 3))
        {
            if (now > game.bossMechanicUntil) { game.notice = explain ? "等它吸水时再冻结水流。" : "水脉还太急。"; game.Dirty(); return; }
            game.bossMechanicMask |= 1 << node;
            int m = game.bossMechanicMask;
            if (m == 3 || m == 5 || m == 6 || m == 7)
            { BreakEnemy(6, 8f, now); game.bossMechanicMask = 0; game.bossMechanicUntil = 0; game.notice = "两条水脉凝结，水母落地！"; }
            else game.notice = explain ? "再冻结一条水流。" : "还差一条。";
        }
        else if (c == 4 && node < 4)
        {
            if ((node == 0 || node == 2) && game.HasWeapon(s, 3)) game.bossMechanicMask |= 1 << node;
            if ((node == 1 || node == 3) && game.HasWeapon(s, 4) && (game.bossMechanicMask & (1 << (node - 1))) != 0) game.bossMechanicMask |= 1 << node;
            CheckArmor(now);
        }
        else if (c == 5 && node < 3)
        {
            if (node == game.bossTrueIndex)
            {
                game.bossTrial++; game.enemyMarkedUntil[6] = now + 10;
                game.notice = explain ? "认出了真身。" : "环是完整的。";
                if (game.bossTrial % 2 == 0) BreakEnemy(6, 8f, now);
            }
            else
            {
                for (int i = 0; i < 2; i++) if (Vector3.Distance(game.enemyPositions[i], game.NodePosition(node)) < 1) game.enemyActive[i] = false;
                game.notice = explain ? "虚影消散。找实心环印。" : "碎成了虚影。";
            }
        }
        else if (c == 6 && node < 3 && game.HasWeapon(s, 6))
        {
            if (game.bossPhase == 2 && node == game.bossCycle % 3) game.notice = explain ? "这根柱子暂时失效，先处理另外两根。" : "这根柱子哑了。";
            else { game.bossMechanicMask |= 1 << node; CheckRods(now); }
        }
        else if (c == 7)
        {
            if (game.bossPhase == 2)
            {
                int first = game.bossTrial * 2;
                if ((node == first || node == first + 1) && game.HasWeapon(s, node + 1))
                {
                    game.bossMechanicMask |= 1 << node;
                    int pair = 3 << first;
                    if ((game.bossMechanicMask & pair) == pair)
                    { game.bossTrial++; BreakEnemy(6, 8f, now); game.notice = "一对回响安定了，灯核出现！"; }
                }
            }
            else if (game.bossPhase == 3 && node < 3 && game.bossChargeUntil > now)
            {
                int needed = Mathf.Clamp(game.encounterPlayers, 1, 3);
                if (node == game.bossLights && node < needed) game.bossLights++;
                game.notice = "安全灯 " + game.bossLights + "/" + needed + "。";
            }
            else if (node == 6 || node == 7)
            { game.notice = explain ? "这一段靠格挡撑过去；归火灯的技能能为队友减伤。" : "它护住了灯核。"; }
        }
        game.Dirty();
    }

    private void CheckArmor(double now)
    {
        if ((game.bossMechanicMask & 10) == 10)
        { game.bossMechanicMask = 0; BreakEnemy(6, 7f, now); game.notice = "两侧护甲破裂，胸口灯核开启！"; }
    }
    private void CheckRods(double now)
    {
        if ((game.bossMechanicMask & 7) == 7)
        { game.bossMechanicMask = 0; BreakEnemy(6, 8f, now); game.notice = "三根避雷柱充满，雷使跪地！"; }
    }
    private void SwapIllusions()
    {
        game.bossTrueIndex = game.bossCycle % 3;
        game.enemyPositions[6] = game.NodePosition(game.bossTrueIndex);
        int ghost = 0;
        for (int n = 0; n < 3; n++)
        {
            if (n == game.bossTrueIndex) continue;
            game.enemyActive[ghost] = true; game.enemyKinds[ghost] = 6; game.enemyGhostOf[ghost] = 6;
            game.enemyPositions[ghost] = game.NodePosition(n);
            game.enemyHealth[ghost] = 1; game.enemyMaxHealth[ghost] = 1;
            game.enemyShapes[ghost] = 0; game.enemyCastEnds[ghost] = 0;
            ghost++;
        }
    }

    public bool RefinedTrait(int s, int weapon, int trait)
    {
        int bit = 1 << (weapon - 1);
        return (game.refineMasks[s] & bit) != 0 && (((game.traitMasks[s] & bit) != 0) == (trait == 1));
    }
    public float WeaponRange(int w) { return w >= 0 && w < SLHGame.WeaponCount ? ranges[w] : 3.3f; }
    public float WeaponCooldown(int w) { return w >= 0 && w < SLHGame.WeaponCount ? cooldowns[w] : 0.65f; }
    // The wait before a skill may follow the swing it grew out of, as PlayerAttack keeps it: the weapon's own cooldown,
    // but the bow's skill charges longer. The caster reads this to know when a hold may send its skill; reading the
    // weapon's cooldown instead, the bow's skill left too early once and was refused, and no hold ever cast it.
    public float SkillCooldown(int s, int w) { return w == 5 ? (RefinedTrait(s, 5, 1) ? 0.75f : 1.1f) : WeaponCooldown(w); }
    // How long after one skill the same weapon may cast again, as PlayerAttack keeps it. The caster reads it too, so
    // that a hold kept down casts the moment the weapon is ready instead of once, too early, and then never.
    public float SkillRepeat(int w) { return w == SLHGame.Staff ? BurstAgain : w == 7 ? 3f : 1.2f; }
    public float WeaponDamage(int w) { return w >= 0 && w < SLHGame.WeaponCount ? damages[w] : 14f; }
    // Weapons that strike at a distance or are aimed without a blade tip.
    public bool IsRanged(int w)
    {
        return w == 2 || w == 3 || w == 5 || w == 7 || w == 12 || w == 13 || w == 16 || w == 19 || w == SLHGame.Staff;
    }

    public void PlayerAttack(int s, int target, bool skill, double now)
    {
        if (!Networking.IsOwner(game.gameObject)) return;
        // Nothing in hand, nothing to strike with: the weapon has to be summoned first.
        if (!game.weaponOut[s]) return;
        int w = game.EquippedWeapon(s);
        if (w < 0 || w >= SLHGame.WeaponCount || w == SLHGame.RoundShield) w = 0;
        float cooldown = cooldowns[w];
        if (skill && w == 5) cooldown = RefinedTrait(s, 5, 1) ? 0.75f : 1.1f;
        if (now - game.lastAttack[s] < cooldown) return;
        if (skill && now - game.lastSkill[s] < SkillRepeat(w)) return;
        float cost = skill ? skillCosts[w] : 0f;
        // The hammer's second refinement trait: its heavy blow costs 30 focus instead of 40.
        if (skill && w == 4 && RefinedTrait(s, 4, 1)) cost = 30f;
        if (skill && game.focus[s] < cost) { game.notice = "专注不足，稍等片刻。"; game.Dirty(); return; }
        VRCPlayerApi player = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
        if (!Utilities.IsValid(player)) return;
        Vector3 position = player.GetPosition();
        // The floating shields' thrown strike reaches further than their bash.
        float range = skill && w == 12 ? 12f : ranges[w];
        bool valid = target >= 0 && target < 7 && game.enemyActive[target];
        if (valid)
        {
            Vector3 delta = game.enemyPositions[target] - position; delta.y = 0;
            if (delta.magnitude > range + 0.7f || !ClearLine(position, game.enemyPositions[target])) valid = false;
            Vector3 facing = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation * Vector3.forward;
            facing.y = 0;
            if (delta.sqrMagnitude > 2f && Vector3.Dot(facing.normalized, delta.normalized) < 0.1f) valid = false;
        }
        // The lantern can be cast without an enemy; the hidden staff can be cast at the ground. All offensive requests
        // need a real active enemy in range and in front of this network sender.
        if (!valid && !(skill && (w == 7 || w == 11 || w == 17 || w == 18 || w == SLHGame.Staff))) return;
        // Where the staff's burst lands: on the enemy it was aimed at, or, cast at the ground, as far ahead as the way
        // is clear, up to eight metres.
        Vector3 mark = valid ? game.enemyPositions[target] : position;
        if (skill && w == SLHGame.Staff && !valid)
        {
            Vector3 aim = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation * Vector3.forward; aim.y = 0f;
            if (aim.sqrMagnitude < 0.01f) aim = player.GetRotation() * Vector3.forward;
            aim = aim.normalized;
            for (float step = 1f; step <= BurstReach; step += 1f)
            {
                Vector3 next = position + aim * step;
                if (!ClearLine(position, next)) break;
                mark = next;
            }
        }
        game.lastAttack[s] = now;
        game.blockUntil[s] = 0;
        for (int r = 0; r < 4; r++) if (game.reviveBy[r] == s + 1) game.reviveBy[r] = 0;
        if (skill) { game.focus[s] -= cost; game.lastSkill[s] = now; }
        // From here to the end of the skill, every enemy it touches is noted for everyone to draw.
        recording = skill; recorded = 0;
        float damage = damages[w];
        float posture = postures[w];
        // Twin blades: the third hit in a row on the same enemy rattles its stance.
        if (!skill && valid && w == 14)
        {
            if (game.comboTarget[s] == target) game.comboCount[s]++; else game.comboCount[s] = 1;
            game.comboTarget[s] = target;
            if (game.comboCount[s] % 3 == 0) posture += 18f;
        }
        if (skill)
        {
            if (w == 0) { damage = 12; posture = 28; }
            // The bud sword's vines hold an ordinary guard in place, and take out of its hands whatever it was doing; a
            // guardian is too heavy for them.
            if (w == 1) { damage = 28; posture = 42; if (valid) HoldEnemy(target, 1.5, now); }
            if (w == 2) { damage = 22; posture = 25; }
            if (w == 3)
            {
                damage = 18; posture = 24;
                for (int e = 0; e < 7; e++) if (game.enemyActive[e] && Vector3.Distance(game.enemyPositions[e], game.enemyPositions[target]) < 4)
                    game.enemySlowUntil[e] = now + (RefinedTrait(s, 3, 0) ? 8 : 5);
            }
            if (w == 4) { damage = 52; posture = RefinedTrait(s, 4, 0) ? 65 : 48; }
            if (w == 5) { damage = 36; posture = 25; game.enemyMarkedUntil[target] = now + (RefinedTrait(s, 5, 0) ? 16 : 9); }
            if (w == 6) { damage = 28; posture = RefinedTrait(s, 6, 1) ? 45 : 28; }
            if (w == 7)
            {
                game.wardCenter = position; game.wardUntil = now + (RefinedTrait(s, 7, 0) ? 8 : 5); game.wardUsedMask = 0;
                if (valid) game.enemyMarkedUntil[target] = now + 8;
                game.notice = "守灯光域展开。";
                damage = 22; posture = 30;
            }
            if (w == 8) { damage = 38; posture = 40; }
            if (w == 9) { damage = 52; posture = 40; }
            if (w == 10) { damage = 20; posture = 48; }
            if (w == 11)
            {
                game.guardCentre = position; game.guardUntil = now + 6;
                game.notice = "盾墙展开：附近的队友受到的伤害减半。";
            }
            if (w == 12) { damage = 16; posture = 16; }
            if (w == 13) { damage = 12; posture = 5; }
            if (w == 14) { damage = 8; posture = 3; }
            if (w == 15) { damage = 40; posture = 42; }
            if (w == 16) { damage = 20; posture = 9; }
            if (w == 17)
            {
                game.barrierUntil[s] = now + 6;
                game.notice = "壁垒：6 秒内受到的伤害大幅降低。";
            }
            if (w == 18)
            {
                game.counterUntil[s] = now + 4;
                game.notice = "反击姿态：4 秒内的格挡都算完美格挡。";
            }
            if (w == 19) { damage = 20; posture = 20; }
            // The hidden staff's one spell: a burst that levels everything standing near where it lands.
            if (w == SLHGame.Staff) { damage = 400; posture = 120; game.notice = "爆裂魔法。"; }
        }
        if (skill && w == SLHGame.Staff)
        {
            for (int e = 0; e < 7; e++)
                if (game.enemyActive[e] && Vector3.Distance(game.enemyPositions[e], mark) <= BurstRadius) DamageEnemy(s, e, damage, posture, true, now);
        }
        else if (valid)
        {
            Vector3 impact = game.enemyPositions[target];
            // The traveller's sword sends a wave of light on: it passes through the enemy it struck and the two
            // nearest ones lined up just behind it.
            if (skill && w == 0)
            {
                Vector3 line = impact - position; line.y = 0;
                if (line.sqrMagnitude > 0.01f)
                {
                    line = line.normalized; int passed = 0;
                    for (int e = 0; e < 7; e++)
                    {
                        if (e == target || !game.enemyActive[e] || passed >= 2) continue;
                        Vector3 beyond = game.enemyPositions[e] - impact; beyond.y = 0;
                        float along = Vector3.Dot(beyond, line);
                        if (along < 0 || along > 3 || Mathf.Abs(beyond.x * line.z - beyond.z * line.x) > 1.5f) continue;
                        DamageEnemy(s, e, damage * 0.6f, posture * 0.6f, true, now); passed++;
                    }
                }
            }
            // The hammer's blow breaks the ground: the guards standing near the one it struck are shaken too.
            if (skill && w == 4)
                for (int e = 0; e < 7; e++)
                    if (game.enemyActive[e] && e != target && Vector3.Distance(game.enemyPositions[e], impact) < 3)
                        DamageEnemy(s, e, damage * 0.5f, posture * 0.5f, true, now);
            // The tide staff's burst throws back everything gathered near the enemy it struck.
            if (skill && w == 3)
                for (int e = 0; e < 7; e++)
                    if (game.enemyActive[e] && e != target && Vector3.Distance(game.enemyPositions[e], impact) < 4) PushEnemy(e, impact, 2f);
            if (skill && w == 13)
            {
                for (int hit = 0; hit < 3; hit++) DamageEnemy(s, target, damage, posture, true, now);
            }
            else if (skill && w == 14)
            {
                for (int hit = 0; hit < 5; hit++) DamageEnemy(s, target, damage, posture, true, now);
            }
            else DamageEnemy(s, target, damage, posture, skill, now);
            // A launched floating shield also clips the enemy nearest to the one it struck.
            if (skill && w == 12)
                for (int e = 0; e < 7; e++)
                    if (game.enemyActive[e] && e != target && Vector3.Distance(game.enemyPositions[e], impact) < 5)
                    { DamageEnemy(s, e, 16, 16, true, now); break; }
            // Thrown weapons come back: the ring, the chain shield and a launched floating shield.
            if (w == 2 || w == 19 || (w == 12 && skill))
            {
                Vector3 home = game.enemyActive[target] ? game.enemyPositions[target] : impact;
                game.ringReturnOrigins[s] = home;
                game.ringReturnAt[s] = now + (w == 2 ? (RefinedTrait(s, 2, 1) ? 0.35 : 0.75) : 0.6);
                game.returnWeapon[s] = w + (skill ? 100 : 0);
            }
            if (w == 6 && skill)
            {
                int limit = RefinedTrait(s, 6, 0) ? 3 : 2;
                if (game.enemySlowUntil[target] > now) limit++;
                for (int e = 0; e < 7; e++)
                {
                    if (e == target || !game.enemyActive[e] || limit <= 0) continue;
                    if (Vector3.Distance(game.enemyPositions[e], impact) <= 5.5f)
                    { DamageEnemy(s, e, 18, 15, true, now); limit--; }
                }
            }
            if (w == 3 && !skill && RefinedTrait(s, 3, 1))
            {
                for (int e = 0; e < 7; e++)
                {
                    if (e != target && game.enemyActive[e] && SegmentDistance(game.enemyPositions[e], position, impact + (impact - position).normalized * 4) < 1.2f)
                    { DamageEnemy(s, e, 14, 7, false, now); break; }
                }
            }
            // The javelin's throw pierces everything lined up behind its target.
            if (skill && w == 16)
            {
                Vector3 line = (impact - position); line.y = 0; line = line.normalized * 6f;
                int pierced = 0;
                for (int e = 0; e < 7; e++)
                {
                    if (e == target || !game.enemyActive[e] || pierced >= 2) continue;
                    if (SegmentDistance(game.enemyPositions[e], impact, impact + line) < 2.2f)
                    { DamageEnemy(s, e, 20, 9, true, now); pierced++; }
                }
            }
        }
        if (skill)
        {
            game.castSerial[s]++; game.castWeapon[s] = w; game.castTarget[s] = valid ? target : -1;
            game.castHits[s] = recorded;
            game.castPoint[s] = skill && w == SLHGame.Staff ? mark : valid ? game.enemyPositions[target] : position;
        }
        recording = false;
        game.Dirty();
    }

    // Carries an enemy away from a point, in short steps that stop before a wall or at the edge of the ground it
    // keeps to. Guardians are too heavy to move.
    public void PushEnemy(int e, Vector3 from, float distance)
    {
        if (e < 0 || e > 5 || !game.enemyActive[e]) return;
        Vector3 away = game.enemyPositions[e] - from; away.y = 0;
        if (away.sqrMagnitude < 0.01f) return;
        away = away.normalized;
        Vector3 start = game.enemyPositions[e], at = start;
        for (float d = 0.5f; d <= distance; d += 0.5f)
        {
            Vector3 next = start + away * d;
            if (Vector3.Distance(next, game.EncounterPosition()) >= EnemyLeash) break;
            if (!ClearLine(start, next + away * 0.6f)) break;
            at = next;
        }
        game.enemyPositions[e] = at;
    }

    private void DamageEnemy(int s, int e, float amount, float posture, bool skill, double now)
    {
        if (!game.enemyActive[e]) return;
        if (recording) recorded |= 1 << e;
        if (game.enemyKinds[e] == 6)
        {
            // A hollow copy: one blow lays it, and the body it mirrors loses nothing. A fencer whose copies are both
            // laid makes two more, in time.
            game.enemyActive[e] = false;
            int mirrored = game.enemyGhostOf[e];
            if (mirrored >= 0 && mirrored < 7 && game.enemyActive[mirrored] && SpeciesTrait(mirrored) == TraitMirror && GhostsOf(mirrored) == 1)
                nextGhost[mirrored] = (double)Mathf.Min((float)nextGhost[mirrored], (float)(now + 8));
            game.notice = "虚影消散。"; game.Dirty(); return;
        }
        VRCPlayerApi player = VRCPlayerApi.GetPlayerById(game.rosterIds[s]); if (!Utilities.IsValid(player)) return;
        int weapon = game.EquippedWeapon(s);
        if (weapon < 0 || weapon >= SLHGame.WeaponCount) weapon = 0;
        // 力量: each point is four percent more of every blow, a skill's as a swing's.
        amount *= 1f + 0.04f * game.Attr(s);
        bool broken = game.enemyBreakUntil[e] > now;
        Vector3 side = player.GetPosition() - game.enemyPositions[e]; side.y = 0;
        bool behind = side.sqrMagnitude > 0.1f && Vector3.Dot(game.enemyForwards[e], side.normalized) < -0.2f;
        bool marked = game.enemyMarkedUntil[e] > now;
        int species = SpeciesOf(e), trait = e == 6 ? 0 : SpeciesTrait(e), stance = game.enemyStance[e];
        if (broken)
        {
            amount *= 1.45f;
            if (weapon == 15) amount *= 1.4f;
        }
        else if (e == 6 && game.chapter == 4) amount *= 0.65f;
        else if (e != 6)
        {
            // The front of an armoured species blunts blows, and hammers, greatswords and axes punch through part of
            // it. Its shield, where the shield is a part to be knocked off, is gone with the part; a shield-bearer's
            // shield is down while it blows and in the moment after; a fencer's guard turns all but a little.
            float front = speciesFront[species];
            if (speciesKit[species] == 0 && (game.enemyPartLost[e] & 1) != 0) front = 1f;
            if (trait == TraitShieldUp && stance != 2) front = 1f;
            if (trait == TraitCounter && stance == 3) front = Mathf.Min(front, .3f);
            if (front < 1f && !behind) amount *= front + (1f - front) * pierce[weapon];
            // Spent or stuck, its back takes more; its belly open, it takes double from anywhere.
            if (stance == 4 && behind) amount *= speciesBack[species];
            if (stance == 5) amount *= 2f;
            // Under a storm orb's shell, half.
            if (ShieldedBy(e, now)) amount *= .5f;
        }
        if (behind || marked)
        {
            posture *= 1.5f;
            if (weapon == 1 && RefinedTrait(s, 1, 0)) posture += 12;
            if (RefinedTrait(s, 7, 1) && marked) { posture += 20; game.enemyMarkedUntil[e] = 0; }
        }
        if (e == 6 && game.chapter == 7)
        {
            float hp = game.enemyMaxHealth[6];
            if (game.bossPhase == 1) amount = Mathf.Min(amount, Mathf.Max(0, game.enemyHealth[e] - hp * 0.666f));
            if (game.bossPhase == 2 && game.bossTrial < 3) amount = Mathf.Min(amount, Mathf.Max(0, game.enemyHealth[e] - hp * 0.333f));
            if (game.bossPhase == 3 && game.bossTrial < 4) amount = Mathf.Min(amount, Mathf.Max(0, game.enemyHealth[e] - 1));
        }
        game.enemyHealth[e] = Mathf.Max(0, game.enemyHealth[e] - amount);
        // The blow, for everyone to draw: a number over the enemy, a flash, a flinch.
        game.enemyHitSerial[e]++; game.enemyHitAmount[e] = amount;
        game.enemyHitKind[e] = (skill ? 1 : 0) | (broken ? 2 : 0);
        AddPosture(e, posture, now);
        if (game.enemyHealth[e] <= 0)
        {
            game.enemyActive[e] = false; game.enemyCastEnds[e] = 0; game.enemyShapes[e] = 0; game.enemyStance[e] = 0;
            // Its copies go with it.
            for (int i = 0; i < 6; i++) if (game.enemyGhostOf[i] == e) game.enemyActive[i] = false;
            game.EnemyDefeated(e);
        }
        // What it answers, if it still stands.
        else if (e != 6) Answer(e, trait, player.GetPosition(), behind, now);
        game.Dirty();
    }

    public void AddPosture(int e, float amount, double now)
    {
        if (e < 0 || e > 6 || !game.enemyActive[e] || game.enemyBreakUntil[e] > now) return;
        game.enemyPosture[e] += amount;
        float max = e == 6 ? 120f : game.enemyKinds[e] == 3 ? 85f : 55f;
        if (game.enemyPosture[e] >= max) BreakEnemy(e, 5f, now);
    }
    public void BreakEnemy(int e, float duration, double now)
    {
        if (!game.enemyActive[e]) return;
        game.enemyPosture[e] = 0; game.enemyBreakUntil[e] = now + duration;
        // A cast still being wound up is taken out of the enemy, and no view draws it striking.
        if (game.enemyCastEnds[e] > 0) CancelCast(e);
        game.enemyNextAttacks[e] = now + duration + 0.5;
        // A break knocks a part off, if the enemy has one left to lose: it stays off until the enemy is next spawned.
        int part = NextPart(e);
        if (part >= 0) { game.enemyPartLost[e] |= 1 << part; game.enemyPartSerial[e]++; }
        game.Dirty();
    }

    // A cast taken out of an enemy before it lands: no blow, no rush, and nothing left to rush to. The count is for
    // the views: a cast that merely ended would be drawn striking.
    public void CancelCast(int e)
    {
        game.enemyCastEnds[e] = 0; game.enemyShapes[e] = 0;
        game.enemyLungeUntil[e] = 0; game.enemyLungeTo[e] = game.enemyPositions[e];
        game.enemyCancels[e]++;
    }

    // Held by the vines for `seconds`: slowed for two, and an ordinary guard held where it stands for the whole of it.
    // Whatever it was doing that would have carried it is given up at once: a cast being wound up is called off before
    // it can strike, a rush in motion stops where it has got to, and nothing new starts until it is let go. A guardian
    // is too heavy for the vines to hold, and is only slowed.
    public void HoldEnemy(int e, double seconds, double now)
    {
        if (e < 0 || e > 6 || !game.enemyActive[e]) return;
        game.enemySlowUntil[e] = now + 2;
        if (e == 6) { game.Dirty(); return; }
        double until = now + seconds;
        if (game.enemyRootUntil[e] < until) game.enemyRootUntil[e] = until;
        if (game.enemyCastEnds[e] > 0) CancelCast(e);
        // A rush already in motion stops where it has got to. Its blow has landed; the count tells the views to stop
        // drawing the rush, which they would otherwise carry to its end.
        if (now < game.enemyLungeUntil[e]) { game.enemyLungeUntil[e] = 0; game.enemyLungeTo[e] = game.enemyPositions[e]; game.enemyCancels[e]++; }
        // It does not strike again the instant the vines let go.
        if (game.enemyNextAttacks[e] < until + 1) game.enemyNextAttacks[e] = until + 1;
        game.Dirty();
    }

    // The part an enemy loses at its next break, or -1 when it carries none left. The heavy guard's shield is 0, the
    // caster's rod 1, the elite's crest 2, and a guardian's outer and inner ornaments 3 and 4; each is one bit.
    public int NextPart(int e)
    {
        int lost = game.enemyPartLost[e];
        if (e == 6)
        {
            if ((lost & 8) == 0) return 3;
            if ((lost & 16) == 0) return 4;
            return -1;
        }
        int kit = speciesKit[SpeciesOf(e)];
        if (kit == 0) return (lost & 1) == 0 ? 0 : -1;
        if (kit == 1) return (lost & 2) == 0 ? 1 : -1;
        if (kit == 2) return (lost & 4) == 0 ? 2 : -1;
        return -1;
    }

    public float SegmentDistance(Vector3 point, Vector3 a, Vector3 b)
    {
        point.y = 0; a.y = 0; b.y = 0;
        Vector3 segment = b - a;
        float t = segment.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector3.Dot(point - a, segment) / segment.sqrMagnitude) : 0;
        return Vector3.Distance(point, a + segment * t);
    }

    public string BossHint()
    {
        if (game.ExplicitHints()) return game.BossTeaching(game.chapter);
        return game.BossRiddle(game.chapter);
    }
}
