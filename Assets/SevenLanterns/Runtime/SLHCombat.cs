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
    private double nextTick;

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
            int hits = 0;
            int limit = RefinedTrait(s, 2, 0) ? 4 : 2;
            for (int e = 0; e < 7; e++)
            {
                if (!game.enemyActive[e] || hits >= limit) continue;
                if (SegmentDistance(game.enemyPositions[e], game.ringReturnOrigins[s], p.GetPosition()) > 1.8f) continue;
                DamageEnemy(s, e, 12f, 8f, false, now); hits++;
            }
            game.Dirty();
        }
        if (game.stage == 7) TickBoss(now);
        for (int i = 0; i < 7; i++)
        {
            if (!game.enemyActive[i] || game.enemyKinds[i] == 6) continue;
            if (game.bossPhase == 3 && game.bossChargeUntil > now) continue;
            if (now < game.enemyBreakUntil[i]) continue;
            if (game.enemyCastEnds[i] > 0)
            {
                if (now >= game.enemyCastEnds[i]) ResolveCast(i, now);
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
            // furnished encounter arena, with a readable aggro boundary.
            if (Vector3.Distance(position, game.EncounterPosition()) > 17f) continue;
            if (delta.sqrMagnitude > 0.1f) game.enemyForwards[i] = delta.normalized;
            bool ranged = game.enemyKinds[i] == 2;
            bool boss = i == 6;
            if (!boss && !ranged && distance > 2.6f)
            {
                float speed = now < game.enemySlowUntil[i] ? 0.65f : 1.9f;
                Vector3 candidate = game.enemyPositions[i] + delta.normalized * speed * 0.08f;
                if (Vector3.Distance(candidate, game.EncounterPosition()) < 10.5f && ClearLine(game.enemyPositions[i], candidate)) game.enemyPositions[i] = candidate;
            }
            float range = boss ? 24f : ranged ? 22f : 4.3f;
            if (now >= game.enemyNextAttacks[i] && distance <= range && ClearLine(game.enemyPositions[i], position))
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
            Spawn(i, kind, (52f + game.chapter * 6f) * game.DifficultyScale(), ordinal);
            game.routeSpawned++;
        }
        game.Dirty();
    }

    public void SpawnElite()
    {
        Spawn(0, 3, (210f + game.chapter * 20f) * game.DifficultyScale(), 8);
        game.Dirty();
    }

    private void Spawn(int i, int kind, float hp, int receipt)
    {
        double now = Networking.GetServerTimeInSeconds();
        game.enemyKinds[i] = kind; game.enemyReceipts[i] = receipt;
        game.enemyActive[i] = true; game.enemyHealth[i] = hp; game.enemyMaxHealth[i] = hp;
        game.enemyPosture[i] = 0; game.enemyShapes[i] = 0; game.enemyCastEnds[i] = 0;
        game.enemyBreakUntil[i] = 0; game.enemyMarkedUntil[i] = 0; game.enemySlowUntil[i] = 0;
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
        float hp = (game.chapter == 7 ? 3200f : 1200f + game.chapter * 130f) * game.DifficultyScale();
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
        BeginCast(e, shape, target, now, game.assistMode ? 1.9f : 1.3f);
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
        game.Dirty();
    }

    private void ScheduleBoss(Vector3 target, double now)
    {
        int c = game.chapter;
        int cycle = game.bossCycle;
        int shape = cycle % 3 == 0 ? 1 : cycle % 3 == 1 ? 2 : 3;
        float duration = game.assistMode ? 1.95f : 1.3f;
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
                game.notice = "风闸关闭，石鹫起飞失败，翼根灯核暴露。"; return;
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
                game.notice = "抽水蓄能：12秒内冻结水道0/1/2中的任意两道！环波缺口始终安全。";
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
            if (shape == 3) duration = game.assistMode ? 1.8f : 1.2f;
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
        if (shape != 7)
        {
            for (int s = 0; s < 4; s++)
            {
                VRCPlayerApi p = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
                if (!Utilities.IsValid(p) || game.health[s] <= 0) continue;
                if (InHazard(p.GetPosition(), shape, origin, aim, direction) && ClearLine(origin, p.GetPosition())) game.Hurt(s, damage, origin, e);
            }
        }
        if (e == 6) ResolveBossMechanic(shape, origin, aim, direction, now);
        if (!game.enemyActive[e]) return;
        if (game.enemyBreakUntil[e] <= now)
        {
            game.enemyNextAttacks[e] = now + (e == 6 ? 1.9 : game.enemyKinds[e] == 3 ? 2.2 : 2.5);
            if (e == 6 && game.chapter == 1 && game.bossPhase == 2 && game.bossCycle % 4 == 1) game.enemyNextAttacks[e] = now + 0.4;
        }
        game.Dirty();
    }

    // Shape and dimensions are shared with SLHEnemyView. Every tell leaves a
    // walkable route; ring waves have both an inner refuge and a visible gap.
    public bool InHazard(Vector3 point, int shape, Vector3 origin, Vector3 aim, Vector3 forward)
    {
        point.y = 0; origin.y = 0; aim.y = 0; forward.y = 0;
        Vector3 relative = point - origin;
        float distance = relative.magnitude;
        float along = Vector3.Dot(relative, forward);
        float side = Mathf.Abs(relative.x * forward.z - relative.z * forward.x);
        if (shape == 1) return along >= -0.5f && along <= 14f && side <= 1.35f;
        if (shape == 2) return distance <= 7f && (distance < 0.4f || Vector3.Dot(relative.normalized, forward) > 0.5f);
        if (shape == 3) return Vector3.Distance(point, aim) <= 2.5f;
        if (shape == 4) return distance > 4f && distance < 6.2f && Vector3.Dot(relative.normalized, forward) < 0.55f;
        if (shape == 5) return Mathf.Abs(along) <= 8f && side <= 1.1f || Mathf.Abs(along) <= 1.1f && side <= 8f;
        if (shape == 6) return Vector3.Distance(point, aim) < 3.2f;
        return false;
    }

    private void ResolveBossMechanic(int shape, Vector3 origin, Vector3 aim, Vector3 forward, double now)
    {
        int c = game.chapter;
        if (c == 1 && shape == 1)
        {
            for (int n = 0; n < 3; n++)
            {
                if ((game.bossMechanicMask & (1 << n)) == 0) continue;
                Vector3 root = game.NodePosition(n);
                if (SegmentDistance(root, origin, origin + forward * 14) < 2.7f)
                {
                    game.bossMechanicMask &= ~(1 << n);
                    game.enemyPositions[6] = root;
                    BreakEnemy(6, 7f, now); game.notice = "鹿王撞上粗根！胸口灯核暴露七秒。"; break;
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
                game.notice = "六灯失序：依次处理根风0/1、潮炉2/3、镜雷4/5，每次只激活一组。";
            }
            if (game.bossPhase == 2 && game.bossTrial >= 3 && fraction <= 0.334f)
            {
                game.bossPhase = 3; game.bossMechanicMask = 0; game.bossLights = 0; game.bossChargeUntil = now + 8;
                game.enemyCastEnds[6] = 0; game.enemyShapes[6] = 0; game.enemyNextAttacks[6] = now + 8.5;
                game.notice = "熄灯！八秒内依次点亮安全灯座；地面与预警保持可见。";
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
                    { game.bossLights = 0; game.bossChargeUntil = now + 8; game.enemyCastEnds[6] = 0; game.enemyShapes[6] = 0; game.enemyNextAttacks[6] = now + 8.5; game.notice = "安全灯未全部点亮，再次按0、1、2顺序操作。"; }
                }
            }
        }
        else if (fraction < 0.5f && game.bossPhase == 1)
        {
            game.bossPhase = 2; game.notice = "Boss进入第二阶段，预警仍保留清晰安全路线。";
            if (game.chapter == 1 || game.chapter == 3 || game.chapter == 6)
            {
                Spawn(0, 0, 70f * game.DifficultyScale(), -1);
                Spawn(1, 2, 65f * game.DifficultyScale(), -1);
            }
        }
    }

    public void UseBossNode(int s, int node, double now)
    {
        int c = game.chapter;
        if (c == 1 && node < 3 && game.HasWeapon(s, 1))
        { game.bossMechanicMask |= 1 << node; game.notice = "种床藤结已断，站到粗根另一侧引导直线冲撞。"; }
        else if (c == 2)
        {
            int perch = node < 3 ? node : node >= 4 && node <= 6 ? node - 4 : -1;
            if (perch >= 0 && (node >= 4 || game.HasWeapon(s, 2)))
            { game.bossMechanicMask |= 1 << perch; game.notice = "风闸已关闭，等待石鹫使用对应栖点。"; }
        }
        else if (c == 3 && node < 3 && game.HasWeapon(s, 3))
        {
            if (now > game.bossMechanicUntil) { game.notice = "等待水母抽水蓄能，再冻结任意两道水流。"; game.Dirty(); return; }
            game.bossMechanicMask |= 1 << node;
            int m = game.bossMechanicMask;
            if (m == 3 || m == 5 || m == 6 || m == 7)
            { BreakEnemy(6, 8f, now); game.bossMechanicMask = 0; game.bossMechanicUntil = 0; game.notice = "两道水流凝结，水母落地，灯核暴露。"; }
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
                game.notice = "实心脚印与稳定面具裂纹：已确认真身。";
                if (game.bossTrial % 2 == 0) BreakEnemy(6, 8f, now);
            }
            else
            {
                for (int i = 0; i < 2; i++) if (Vector3.Distance(game.enemyPositions[i], game.NodePosition(node)) < 1) game.enemyActive[i] = false;
                game.notice = "虚影消散，无额外伤害；观察完整环印辨认真身。";
            }
        }
        else if (c == 6 && node < 3 && game.HasWeapon(s, 6))
        {
            if (game.bossPhase == 2 && node == game.bossCycle % 3) game.notice = "该导线暂时失效，先处理另外两根；等待线路轮换。";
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
                    { game.bossTrial++; BreakEnemy(6, 8f, now); game.notice = "本组回响已稳定，灯核出现长破绽。"; }
                }
            }
            else if (game.bossPhase == 3 && node < 3 && game.bossChargeUntil > now)
            {
                int needed = Mathf.Clamp(game.encounterPlayers, 1, 3);
                if (node == game.bossLights && node < needed) game.bossLights++;
                game.notice = "安全灯 " + game.bossLights + "/" + needed + "；点齐后站在任一亮灯附近挡下冲击。";
            }
            else if (node == 6 || node == 7)
            { game.notice = "守护阶段可读招格挡；归火灯技能可为附近队员提供一次减伤。"; }
        }
        game.Dirty();
    }

    private void CheckArmor(double now)
    {
        if ((game.bossMechanicMask & 10) == 10)
        { game.bossMechanicMask = 0; BreakEnemy(6, 7f, now); game.notice = "两侧护甲破裂，胸口灯核开启七秒！"; }
    }
    private void CheckRods(double now)
    {
        if ((game.bossMechanicMask & 7) == 7)
        { game.bossMechanicMask = 0; BreakEnemy(6, 8f, now); game.notice = "三根避雷柱充满，导雷网使雷使跪地！"; }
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
    public float WeaponRange(int w)
    {
        if (w == 2) return 17; if (w == 3) return 20; if (w == 5) return 28;
        if (w == 6) return 4.8f; if (w == 7) return 7; return 3.3f;
    }
    public float WeaponCooldown(int w)
    {
        if (w == 1) return 0.55f; if (w == 2) return 1.15f; if (w == 3) return 0.7f;
        if (w == 4) return 1.2f; if (w == 5) return 0.85f; if (w == 6) return 0.7f; return 0.65f;
    }
    public float WeaponDamage(int w)
    {
        if (w == 1) return 16; if (w == 2) return 12; if (w == 3) return 14;
        if (w == 4) return 32; if (w == 5) return 20; if (w == 6) return 18; if (w == 7) return 16; return 14;
    }

    public void PlayerAttack(int s, int target, bool skill, double now)
    {
        if (!Networking.IsOwner(game.gameObject)) return;
        int w = game.EquippedWeapon(s);
        float cooldown = WeaponCooldown(w);
        if (skill && w == 5) cooldown = RefinedTrait(s, 5, 1) ? 0.75f : 1.1f;
        if (now - game.lastAttack[s] < cooldown) return;
        if (skill && now - game.lastSkill[s] < (w == 7 ? 3 : 1.2)) return;
        float cost = w == 3 || w == 6 ? 30 : w == 4 || w == 7 ? 40 : 20;
        if (w == 4 && RefinedTrait(s, 4, 1)) cost = 30;
        if (skill && game.focus[s] < cost) { game.notice = "专注不足；停用技能两秒后自动恢复。"; game.Dirty(); return; }
        VRCPlayerApi player = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
        if (!Utilities.IsValid(player)) return;
        Vector3 position = player.GetPosition();
        bool valid = target >= 0 && target < 7 && game.enemyActive[target];
        if (valid)
        {
            Vector3 delta = game.enemyPositions[target] - position; delta.y = 0;
            if (delta.magnitude > WeaponRange(w) + 0.7f || !ClearLine(position, game.enemyPositions[target])) valid = false;
            Vector3 facing = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation * Vector3.forward;
            facing.y = 0;
            if (delta.sqrMagnitude > 2f && Vector3.Dot(facing.normalized, delta.normalized) < 0.1f) valid = false;
        }
        // The lantern can be cast without an enemy; all offensive requests need
        // a real active enemy in range and in front of this network sender.
        if (!valid && !(skill && w == 7)) return;
        game.lastAttack[s] = now;
        game.blockUntil[s] = 0;
        for (int r = 0; r < 4; r++) if (game.reviveBy[r] == s + 1) game.reviveBy[r] = 0;
        if (skill) { game.focus[s] -= cost; game.lastSkill[s] = now; }
        float damage = WeaponDamage(w);
        float posture = w == 4 ? 15 : 7;
        if (skill)
        {
            if (w == 0) { damage = 12; posture = 28; }
            if (w == 1) { damage = 28; posture = 42; if (valid) game.enemySlowUntil[target] = now + 2; }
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
                game.notice = "守灯光域：范围内每位队员下一次伤害减半，不叠加。";
                damage = 22; posture = 30;
            }
        }
        if (valid)
        {
            Vector3 impact = game.enemyPositions[target];
            DamageEnemy(s, target, damage, posture, skill, now);
            if (w == 2)
            {
                game.ringReturnOrigins[s] = impact;
                game.ringReturnAt[s] = now + (RefinedTrait(s, 2, 1) ? 0.35 : 0.75);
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
        }
        game.Dirty();
    }

    private void DamageEnemy(int s, int e, float amount, float posture, bool skill, double now)
    {
        if (!game.enemyActive[e]) return;
        if (game.enemyKinds[e] == 6)
        { game.enemyActive[e] = false; game.notice = "虚影消散：寻找实心脚印与稳定裂纹。"; game.Dirty(); return; }
        VRCPlayerApi player = VRCPlayerApi.GetPlayerById(game.rosterIds[s]); if (!Utilities.IsValid(player)) return;
        bool broken = game.enemyBreakUntil[e] > now;
        Vector3 side = player.GetPosition() - game.enemyPositions[e]; side.y = 0;
        bool behind = side.sqrMagnitude > 0.1f && Vector3.Dot(game.enemyForwards[e], side.normalized) < -0.2f;
        bool marked = game.enemyMarkedUntil[e] > now;
        if (broken) amount *= 1.45f;
        else if (game.enemyKinds[e] == 1 && !behind) amount *= 0.45f;
        else if (e == 6 && game.chapter == 4) amount *= 0.65f;
        if (behind || marked)
        {
            posture *= 1.5f;
            if (game.EquippedWeapon(s) == 1 && RefinedTrait(s, 1, 0)) posture += 12;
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
        game.enemyCastEnds[e] = 0; game.enemyShapes[e] = 0; game.enemyNextAttacks[e] = now + duration + 0.5;
        game.Dirty();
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
        if (game.chapter == 1) return "缠根鹿王：节点0/1/2断根，诱导冲撞粗根；半血后连续两次冲撞。";
        if (game.chapter == 2) return "裂翼石鹫：关闭风闸0/1/2；地面拉杆4/5/6可替代。双翼是真俯冲，单翼虚线是假。";
        if (game.chapter == 3) return "深铃水母：抽水时冻结任意两道水流0/1/2；水环有缺口，内外侧都安全。";
        if (game.chapter == 4) return "废炉巨匠：0冷却左→1破左壳、2冷却右→3破右壳；也可引导砸地到冷却区。";
        if (game.chapter == 5) return "无面舞者：实心环与稳定裂纹是真身（节点" + game.bossTrueIndex + "）；两次识别或完美格挡制造破绽。";
        if (game.chapter == 6) return "断翼雷使：诱导落雷击中避雷柱0/1/2，或用跃雷补能；半血后线路轮换。";
        if (game.bossPhase == 1) return "守灯人·守护：剑击、扇形与冲刺。读招格挡，削减架势。";
        if (game.bossPhase == 2) return "守灯人·六灯失序：当前回响组 " + (game.bossTrial + 1) + "/3；依次节点0/1 → 2/3 → 4/5。";
        return "守灯人·熄灯：8秒蓄能；按0→1→2顺序点亮 " + Mathf.Clamp(game.encounterPlayers, 1, 3) + " 盏（已亮" + game.bossLights + "），站到亮灯旁。";
    }
}
