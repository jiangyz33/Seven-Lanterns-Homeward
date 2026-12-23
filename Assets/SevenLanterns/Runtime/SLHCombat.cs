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
            if (delta.sqrMagnitude > 0.1f) game.enemyForwards[i] = delta.normalized;
            bool ranged = game.enemyKinds[i] == 2;
            bool boss = i == 6;
            if (!boss && !ranged && distance > 2.6f && now >= game.enemyRootUntil[i])
            {
                float speed = now < game.enemySlowUntil[i] ? 0.65f : 1.9f;
                Vector3 candidate = game.enemyPositions[i] + delta.normalized * speed * 0.08f;
                if (Vector3.Distance(candidate, game.EncounterPosition()) < EnemyLeash && ClearLine(game.enemyPositions[i], candidate)) game.enemyPositions[i] = candidate;
            }
            float range = boss ? 24f : ranged ? 22f : 4.3f;
            // A guard held by vines starts nothing: it strikes and rushes at nobody until the vines let go.
            if (now >= game.enemyRootUntil[i] && now >= game.enemyNextAttacks[i] && distance <= range && ClearLine(game.enemyPositions[i], position))
            {
                if (boss) ScheduleBoss(position, now);
                else ScheduleEnemy(i, position, now);
            }
        }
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
            int kind = ordinal % 3;
            Spawn(i, kind, (52f + game.chapter * 6f) * game.DifficultyScale() * game.EnemyHealthScale(), ordinal);
            game.routeSpawned++;
        }
        game.Dirty();
    }

    public void SpawnElite()
    {
        Spawn(0, 3, (210f + game.chapter * 20f) * game.DifficultyScale() * game.EnemyHealthScale(), 8);
        game.Dirty();
    }

    private void Spawn(int i, int kind, float hp, int receipt)
    {
        double now = game.Now();
        game.enemyKinds[i] = kind; game.enemyReceipts[i] = receipt;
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
    }

    public void BeginBoss()
    {
        game.StopEnemies();
        game.bossPhase = 1; game.bossCycle = 0; game.bossMechanicMask = 0;
        game.bossTrial = 0; game.bossTrueIndex = 0; game.bossLights = 0;
        game.bossMechanicUntil = 0; game.bossChargeUntil = 0;
        float hp = (game.chapter == 7 ? 3200f : 1200f + game.chapter * 130f) * game.DifficultyScale() * game.EnemyHealthScale();
        Spawn(6, 4, hp, -1);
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

    private void ScheduleEnemy(int e, Vector3 target, double now)
    {
        int kind = game.enemyKinds[e];
        int shape = kind == 2 ? 3 : kind == 1 ? 2 : 1;
        if (kind == 3)
        {
            int sequence = game.enemyCastSerials[e] % 3;
            if (game.chapter == 3) shape = 6;
            else if (game.chapter == 4) shape = sequence == 2 ? 3 : 2;
            else if (game.chapter == 6) shape = 1;
            else shape = sequence == 0 ? 2 : sequence == 1 ? 1 : 3;
        }
        BeginCast(e, shape, target, now, game.TelegraphScale() * 1.3f);
    }

    private void BeginCast(int e, int shape, Vector3 target, double now, float duration)
    {
        game.enemyOrigins[e] = game.enemyPositions[e];
        game.enemyAims[e] = target;
        Vector3 direction = target - game.enemyPositions[e]; direction.y = 0;
        if (direction.sqrMagnitude < 0.1f) direction = Vector3.forward;
        game.enemyForwards[e] = direction.normalized;
        game.enemyShapes[e] = shape;
        game.enemyCastEnds[e] = now + duration;
        game.enemyCastSerials[e]++;
        // A charge carries the enemy through where its target stands; a sweep steps in behind the blow. The ground
        // it tells is the ground it will cross.
        float carry = shape == 1 ? Mathf.Min(Vector3.Distance(target, game.enemyPositions[e]) + 1.2f, LungeReach) : shape == 2 ? StepReach : 0f;
        game.enemyLungeTo[e] = carry > 0 ? LungeEnd(e, game.enemyForwards[e], carry) : game.enemyPositions[e];
        game.enemyLungeUntil[e] = 0;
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
        if (c == 1)
        {
            // Two distinct consecutive charge tells below half health.
            if (game.bossPhase == 2) shape = cycle % 4 < 2 ? 1 : cycle % 4 == 2 ? 2 : 3;
            else shape = cycle % 3 == 0 ? 1 : cycle % 3 == 1 ? 2 : 3;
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
            shape = cycle % 2 == 0 ? 1 : 2;
            // False dive: one-wing tell, no hit; shape7 is a dashed safe warning.
            if (game.bossPhase == 2 && cycle % 4 == 1) shape = 7;
        }
        else if (c == 3)
        {
            shape = cycle % 3 == 0 ? 4 : cycle % 3 == 1 ? 3 : 1;
            if (cycle % 3 == 0)
            {
                game.bossMechanicMask = 0; game.bossMechanicUntil = now + 12;
                game.notice = game.ExplicitHints() ? "水母在吸水：12 秒内冻结任意两道水流。" : "水母在吸水。";
            }
        }
        else if (c == 4) shape = game.bossPhase == 2 && cycle % 4 == 3 ? 6 : shape;
        else if (c == 5)
        {
            if (cycle % 2 == 0) SwapIllusions();
            shape = cycle % 3 == 2 ? 5 : cycle % 3 == 1 ? 1 : 2;
        }
        else if (c == 6)
        {
            shape = cycle % 3 == 2 ? 3 : cycle % 3 == 1 ? 2 : 1;
            if (shape == 3) duration = game.TelegraphScale() * 1.2f;
        }
        else if (c == 7)
        {
            if (game.bossPhase == 2) shape = game.bossTrial == 1 ? 6 : game.bossTrial == 2 ? 5 : 2;
            if (game.bossPhase == 3) shape = cycle % 2 == 0 ? 1 : 3;
        }
        BeginCast(6, shape, target, now, duration);
        game.bossCycle++;
    }

    private void ResolveCast(int e, double now)
    {
        int shape = game.enemyShapes[e];
        Vector3 origin = game.enemyOrigins[e];
        Vector3 aim = game.enemyAims[e];
        Vector3 direction = game.enemyForwards[e];
        game.enemyCastEnds[e] = 0; game.enemyShapes[e] = 0;
        float damage = e == 6 ? 26f + game.chapter * 1.5f : game.enemyKinds[e] == 3 ? 23f : 14f;
        // A charge reaches as far as it is carried and a body's length past the end of it, and no further: the ground
        // the line told is the ground the rush crosses. Everything else keeps its reach.
        float reach = Vector3.Distance(game.enemyLungeTo[e], origin) + 1.2f;
        if (shape != 7)
        {
            for (int s = 0; s < 4; s++)
            {
                VRCPlayerApi p = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
                if (!Utilities.IsValid(p) || game.health[s] <= 0) continue;
                if (InHazard(p.GetPosition(), shape, origin, aim, direction, reach) && ClearLine(origin, p.GetPosition())) game.Hurt(s, damage, origin, e);
            }
        }
        if (e == 6) ResolveBossMechanic(shape, origin, aim, direction, now, reach);
        if (!game.enemyActive[e]) return;
        if (game.enemyBreakUntil[e] <= now)
        {
            // The blow has landed: now the enemy is carried to where the strike was aimed. A stunned enemy stays
            // where it is, and so does one the fight has just thrown elsewhere, such as the stag brought down on a
            // severed root.
            if (Vector3.Distance(game.enemyPositions[e], game.enemyOrigins[e]) > 0.5f) game.enemyLungeTo[e] = game.enemyPositions[e];
            if ((game.enemyLungeTo[e] - game.enemyPositions[e]).sqrMagnitude > 0.01f) game.enemyLungeUntil[e] = now + LungeSeconds;
            game.enemyNextAttacks[e] = now + (e == 6 ? 1.9 : game.enemyKinds[e] == 3 ? 2.2 : 2.5);
            if (e == 6 && game.chapter == 1 && game.bossPhase == 2 && game.bossCycle % 4 == 1) game.enemyNextAttacks[e] = now + 0.4;
        }
        game.Dirty();
    }

    // Shape and dimensions are shared with SLHEnemyView. Every tell leaves a
    // walkable route; ring waves have both an inner refuge and a visible gap. `reach` is how far a charge carries.
    public bool InHazard(Vector3 point, int shape, Vector3 origin, Vector3 aim, Vector3 forward, float reach)
    {
        point.y = 0; origin.y = 0; aim.y = 0; forward.y = 0;
        Vector3 relative = point - origin;
        float distance = relative.magnitude;
        float along = Vector3.Dot(relative, forward);
        float side = Mathf.Abs(relative.x * forward.z - relative.z * forward.x);
        if (shape == 1) return along >= -0.5f && along <= reach && side <= 1.35f;
        if (shape == 2) return distance <= 7f && (distance < 0.4f || Vector3.Dot(relative.normalized, forward) > 0.5f);
        if (shape == 3) return Vector3.Distance(point, aim) <= 2.5f;
        if (shape == 4) return distance > 4f && distance < 6.2f && Vector3.Dot(relative.normalized, forward) < 0.55f;
        if (shape == 5) return Mathf.Abs(along) <= 8f && side <= 1.1f || Mathf.Abs(along) <= 1.1f && side <= 8f;
        if (shape == 6) return Vector3.Distance(point, aim) < 3.2f;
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
                Spawn(0, 0, 70f * game.DifficultyScale() * game.EnemyHealthScale(), -1);
                Spawn(1, 2, 65f * game.DifficultyScale() * game.EnemyHealthScale(), -1);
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
            game.enemyActive[ghost] = true; game.enemyKinds[ghost] = 6;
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
        { game.enemyActive[e] = false; game.notice = "虚影消散。"; game.Dirty(); return; }
        VRCPlayerApi player = VRCPlayerApi.GetPlayerById(game.rosterIds[s]); if (!Utilities.IsValid(player)) return;
        int weapon = game.EquippedWeapon(s);
        if (weapon < 0 || weapon >= SLHGame.WeaponCount) weapon = 0;
        bool broken = game.enemyBreakUntil[e] > now;
        Vector3 side = player.GetPosition() - game.enemyPositions[e]; side.y = 0;
        bool behind = side.sqrMagnitude > 0.1f && Vector3.Dot(game.enemyForwards[e], side.normalized) < -0.2f;
        bool marked = game.enemyMarkedUntil[e] > now;
        // Armoured fronts blunt hits; hammers, greatswords and axes punch through part of it. The heavy guard's front is
        // armoured by its shield: once that has been knocked off it, its front is like any other's.
        float armoured = 1f - 0.55f * (1f - pierce[weapon]);
        if (broken)
        {
            amount *= 1.45f;
            if (weapon == 15) amount *= 1.4f;
        }
        else if (game.enemyKinds[e] == 1 && !behind && (game.enemyPartLost[e] & 1) == 0) amount *= armoured;
        else if (e == 6 && game.chapter == 4) amount *= 0.65f;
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
            game.enemyActive[e] = false; game.enemyCastEnds[e] = 0; game.enemyShapes[e] = 0;
            game.EnemyDefeated(e);
        }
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
        int kind = game.enemyKinds[e];
        if (kind == 1) return (lost & 1) == 0 ? 0 : -1;
        if (kind == 2) return (lost & 2) == 0 ? 1 : -1;
        if (kind == 3) return (lost & 4) == 0 ? 2 : -1;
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
