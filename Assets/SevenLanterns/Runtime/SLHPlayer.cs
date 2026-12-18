using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.Persistence;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

// Local input, presentation and persistence. PlayerData is never used before
// OnPlayerRestored, including when that player has no existing keys.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHPlayer : UdonSharpBehaviour
{
    public SLHGame game;
    public Text hudText;
    public Text objectiveText;
    public Text partyText;
    public Transform hudRoot;
    public SLHWeapon weapon;
    public Transform weaponHome;
    public Transform[] remoteWeaponRoots = new Transform[4];
    public GameObject[] remoteWeaponModels = new GameObject[32];
    public bool restored;
    public bool storageError;
    public bool accepted;
    public int localSlot = -1;
    public string saveKey = "slh.v1.record";
    public bool followHead = true;

    private string record;
    private string lastSaved;
    private int token;
    private bool wantsJoin;
    private float nextJoin;
    private float nextHud;
    private float nextSave;
    private float nextAttack;
    private float nextBlock;
    private float nextFall;
    private int seenTravel = -1;
    private int seenRecovery = -1;
    private bool blocking;
    private int reviveTarget = -1;
    private float reviveEnds;
    private float nextRevive;
    private Vector3 reviveStart;
    private string localMessage = "正在等待 VRChat 恢复个人存档……";
    private float messageUntil = 30;
    private int seenWeapon = -1;

    private void Start()
    {
        token = Random.Range(1, 2000000000);
        if (weapon != null) weapon.player = this;
        record = DefaultRecord();
    }

    public string DefaultRecord()
    {
        string value = "1";
        for (int i = 0; i < 25; i++) value += "|0";
        return value;
    }

    public bool ValidRecord(string value)
    {
        if (value == null || value.Length > 512) return false;
        string[] parts = value.Split(new char[] { '|' });
        if (parts.Length != 26) return false;
        int[] numbers = new int[26];
        for (int i = 0; i < 26; i++)
        {
            int parsed;
            if (!int.TryParse(parts[i], out parsed) || parsed < 0 || parsed > 999999) return false;
            numbers[i] = parsed;
        }
        if (numbers[0] != 1 || numbers[1] > 127 || numbers[2] > 127 || numbers[3] > 127 || numbers[4] > 127 || numbers[5] > 16383 || numbers[6] > 127 || numbers[7] > 21) return false;
        if ((numbers[3] & ~numbers[2]) != 0) return false;
        for (int i = 9; i < 12; i++)
            if (numbers[i] > 7 || (numbers[i] > 0 && (numbers[2] & (1 << (numbers[i] - 1))) == 0)) return false;
        for (int i = 19; i < 26; i++) if (numbers[i] > 511) return false;
        return true;
    }

    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || !player.isLocal || restored) return;
        string saved;
        bool exists = PlayerData.TryGetString(player, saveKey, out saved);
        if (exists && !ValidRecord(saved))
        {
            storageError = true;
            LocalNotice("存档版本或内容无法读取；为保护原存档已暂停写入与入队。请保留该存档并联系作者。");
        }
        else
        {
            record = exists ? saved : DefaultRecord();
            lastSaved = record;
            LocalNotice(exists ? "个人存档已恢复，可加入冒险队。" : "新引灯者，欢迎。存档恢复完成，可加入冒险队。");
        }
        restored = true;
        if (token <= 0) token = Random.Range(1, 2000000000);
        nextJoin = 0;
    }

    public void JoinParty()
    {
        wantsJoin = true;
        if (!restored) { LocalNotice("存档恢复后会自动提交加入；此时不会覆盖个人数据。"); return; }
        if (storageError || game == null) return;
        nextJoin = 0;
        TryJoin();
    }

    private void TryJoin()
    {
        if (!restored || storageError || !wantsJoin || accepted || game == null || Time.time < nextJoin) return;
        nextJoin = Time.time + 2;
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestJoin), record, token);
    }

    public void AcceptSnapshot()
    {
        if (game == null || !restored || storageError) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        int slot = game.FindSlot(local.playerId);
        if (slot < 0 || game.saveTokens[slot] != token)
        {
            if (accepted)
            {
                for (int i = 0; i < 4; i++)
                    if (game.departedIds[i] == local.playerId && game.departedTokens[i] == token && ValidRecord(game.departedRecords[i])) record = game.departedRecords[i];
                FlushSave(); accepted = false; wantsJoin = false; localSlot = -1;
                blocking = false; reviveTarget = -1;
                if (weapon != null) weapon.Recall();
                if (game.campSpawn != null) local.TeleportTo(game.campSpawn.position, local.GetRotation());
            }
            return;
        }
        bool justJoined = !accepted;
        accepted = true; localSlot = slot; wantsJoin = false;
        record = game.PackSlot(slot);
        if (Time.time >= nextSave) FlushSave();
        if (justJoined || seenTravel != game.travelRevision || seenRecovery != game.recoverySerials[slot])
        {
            bool partyTravel = justJoined || seenTravel != game.travelRevision;
            seenTravel = game.travelRevision; seenRecovery = game.recoverySerials[slot];
            if (partyTravel) TeleportToCheckpoint();
            else local.TeleportTo(game.CheckpointPosition(), local.GetRotation());
            blocking = false; reviveTarget = -1;
            if (weapon != null) weapon.Recall();
        }
        int equipped = game.EquippedWeapon(slot);
        if (seenWeapon != equipped)
        {
            seenWeapon = equipped;
            if (weapon != null) weapon.ShowWeapon(equipped);
        }
    }

    public void FlushSave()
    {
        // A missing key is a normal new player, but restore callback and an
        // authoritative token acknowledgement are still mandatory before Set.
        if (!restored || storageError || !accepted || record == null || record == lastSaved) return;
        PlayerData.SetString(saveKey, record);
        lastSaved = record;
        nextSave = Time.time + 0.35f;
    }

    private void OnDisable() { FlushSave(); }

    private void Update()
    {
        if (game == null) return;
        TryJoin();
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        if (accepted)
        {
            if (!local.IsUserInVR())
            {
                if (Input.GetKeyDown(KeyCode.J)) Attack(false);
                if (Input.GetKeyDown(KeyCode.K)) Attack(true);
                if (Input.GetKeyDown(KeyCode.L)) ToggleBlock();
                if (Input.GetKeyDown(KeyCode.H)) game.LocalAction(9, 0, 0);
                if (Input.GetKeyDown(KeyCode.Q)) game.LocalAction(13, (game.selectedSlots[localSlot] + 2) % 3, 0);
                if (Input.GetKeyDown(KeyCode.E)) game.LocalAction(13, (game.selectedSlots[localSlot] + 1) % 3, 0);
                if (Input.GetKeyDown(KeyCode.Alpha1)) game.LocalAction(13, 0, 0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) game.LocalAction(13, 1, 0);
                if (Input.GetKeyDown(KeyCode.Alpha3)) game.LocalAction(13, 2, 0);
                if (Input.GetKeyDown(KeyCode.F)) RecallWeapon();
                if (Input.GetKeyDown(KeyCode.R)) BeginRevive(NearestDowned());
                if (Input.GetKeyUp(KeyCode.R)) reviveTarget = -1;
            }
            if (game.health[localSlot] <= 0) { blocking = false; reviveTarget = -1; }
            if (blocking && Time.time >= nextBlock)
            {
                nextBlock = Time.time + 0.3f;
                NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestBlock), true);
            }
            if (reviveTarget >= 0)
            {
                if (Time.time > reviveEnds || Vector3.Distance(local.GetPosition(), reviveStart) > 0.65f) reviveTarget = -1;
                else if (Time.time >= nextRevive)
                {
                    nextRevive = Time.time + 0.3f;
                    NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestRevive), reviveTarget);
                }
            }
            if (Time.time > nextFall && local.GetPosition().y < game.CheckpointPosition().y - 5)
            {
                nextFall = Time.time + 2;
                NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestFall));
            }
        }
        else if (game.campSpawn != null && local.GetPosition().y < game.campSpawn.position.y - 5)
            local.TeleportTo(game.campSpawn.position, local.GetRotation());
        UpdateRemoteWeapons();
        if (Time.time >= nextHud) { nextHud = Time.time + 0.2f; RefreshHud(); }
    }

    private void LateUpdate()
    {
        if (!followHead || hudRoot == null) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        VRCPlayerApi.TrackingData head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        hudRoot.position = head.position + head.rotation * new Vector3(0.32f, -0.24f, 0.85f);
        hudRoot.rotation = head.rotation;
    }

    private void UpdateRemoteWeapons()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        for (int s = 0; s < 4; s++)
        {
            if (s >= remoteWeaponRoots.Length || remoteWeaponRoots[s] == null) continue;
            VRCPlayerApi remote = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
            bool show = Utilities.IsValid(remote) && Utilities.IsValid(local) && !remote.isLocal && game.health[s] > 0;
            remoteWeaponRoots[s].gameObject.SetActive(show);
            if (!show) continue;
            VRCPlayerApi.TrackingData hand = remote.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand);
            remoteWeaponRoots[s].position = hand.position;
            remoteWeaponRoots[s].rotation = hand.rotation;
            int id = game.EquippedWeapon(s);
            for (int w = 0; w < 8; w++)
            {
                int index = s * 8 + w;
                if (index < remoteWeaponModels.Length && remoteWeaponModels[index] != null) remoteWeaponModels[index].SetActive(w == id);
            }
        }
    }

    public void LocalNotice(string value) { localMessage = value; messageUntil = Time.time + 8; }

    public void ToggleBlock()
    {
        if (!accepted || game.health[localSlot] <= 0) return;
        blocking = !blocking; reviveTarget = -1;
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestBlock), blocking);
        nextBlock = Time.time + 0.3f;
    }

    public void Attack(bool skill)
    {
        if (!accepted || game.health[localSlot] <= 0 || Time.time < nextAttack) return;
        nextAttack = Time.time + 0.2f;
        blocking = false; reviveTarget = -1;
        int target = FindTarget(false);
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestAttack), target, skill);
        if (weapon != null) weapon.PlayAttack(skill, target);
    }

    public void SwingAttack()
    {
        if (!accepted || game.health[localSlot] <= 0 || Time.time < nextAttack) return;
        nextAttack = Time.time + 0.2f;
        blocking = false; reviveTarget = -1;
        int target = FindTarget(true);
        if (target >= 0)
        {
            NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestAttack), target, false);
            if (weapon != null) weapon.PlayAttack(false, target);
        }
    }

    public int FindTarget(bool fromBlade)
    {
        if (!accepted || game.combat == null) return -1;
        VRCPlayerApi local = Networking.LocalPlayer; if (!Utilities.IsValid(local)) return -1;
        int w = game.EquippedWeapon(localSlot);
        float range = game.combat.WeaponRange(w);
        Vector3 origin = local.GetPosition();
        Vector3 forward = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation * Vector3.forward;
        forward.y = 0;
        int target = -1; float score = -999;
        for (int e = 0; e < 7; e++)
        {
            if (!game.enemyActive[e]) continue;
            Vector3 delta = game.enemyPositions[e] - origin; delta.y = 0;
            float distance = delta.magnitude;
            if (distance > range || distance < 0.05f) continue;
            float facing = Vector3.Dot(forward.normalized, delta.normalized);
            if (facing < 0.15f) continue;
            if (fromBlade && w != 2 && w != 3 && w != 5 && weapon != null && weapon.bladeTip != null)
                if (Vector3.Distance(weapon.bladeTip.position, game.enemyPositions[e] + Vector3.up) > 2.2f) continue;
            float candidate = facing * 4 - distance * 0.08f;
            if (candidate > score) { score = candidate; target = e; }
        }
        return target;
    }

    public void BeginRevive(int target)
    {
        if (!accepted || target < 0 || target > 3 || target == localSlot || game.health[localSlot] <= 0 || game.health[target] > 0) return;
        VRCPlayerApi local = Networking.LocalPlayer; if (!Utilities.IsValid(local)) return;
        reviveTarget = target; reviveEnds = Time.time + 3.7f; nextRevive = 0; reviveStart = local.GetPosition();
        blocking = false;
        LocalNotice("救援引导中：保持靠近3秒，移动或攻击可取消。桌面R可持续按住。");
    }
    public int NearestDowned()
    {
        if (!accepted) return -1;
        VRCPlayerApi local = Networking.LocalPlayer; if (!Utilities.IsValid(local)) return -1;
        int target = -1; float best = 2.8f;
        for (int s = 0; s < 4; s++)
        {
            if (s == localSlot || game.health[s] > 0) continue;
            VRCPlayerApi other = VRCPlayerApi.GetPlayerById(game.rosterIds[s]); if (!Utilities.IsValid(other)) continue;
            float distance = Vector3.Distance(local.GetPosition(), other.GetPosition());
            if (distance < best) { target = s; best = distance; }
        }
        return target;
    }

    public void RecallWeapon() { if (weapon != null) weapon.Recall(); }
    public void TeleportToCheckpoint()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (Utilities.IsValid(local)) local.TeleportTo(game.CheckpointPosition(), game.CheckpointRotation());
    }
    public override void OnPlayerRespawn(VRCPlayerApi player)
    {
        if (Utilities.IsValid(player) && player.isLocal && accepted) SendCustomEventDelayedFrames(nameof(TeleportToCheckpoint), 1);
    }

    private void RefreshHud()
    {
        string storage = !restored ? "恢复中（禁止写入）" : storageError ? "存档保护中" : accepted ? "已恢复·保存就绪" : "已恢复·营地待命";
        string text = "七灯归途 | " + storage;
        if (accepted)
        {
            int s = localSlot;
            text += "\n生命 " + Mathf.CeilToInt(game.health[s]) + "/" + game.MaxHealth(s) + "　专注 " + Mathf.FloorToInt(game.focus[s]) + "/100　药 " + game.potions[s] + "/2";
            text += "\n" + game.WeaponName(game.EquippedWeapon(s)) + (blocking ? " 【防御中，面向来招】" : "");
            text += "\n快捷槽：";
            for (int i = 0; i < 3; i++) text += (game.selectedSlots[s] == i ? " ▶" : "　") + (i + 1) + game.WeaponName(game.weaponSlots[s * 3 + i]);
            if (game.chapter > 0)
                text += "\n" + game.MaterialName(game.chapter) + " " + game.materials[s * 7 + game.chapter - 1] + "/12　精粹 " + game.essence[s] + "/3　精炼8材料";
            text += "\n界灯 " + game.Progress(game.clearMasks[s]) + "/7　" + (game.assistMode ? "辅助模式" : "标准模式");
            if (game.health[s] <= 0)
            {
                float left = Mathf.Max(0, (float)(game.downUntil[s] - Networking.GetServerTimeInSeconds()));
                text += "\n倒地：救援剩余" + Mathf.CeilToInt(left) + "秒；队友靠近引导3秒。";
            }
        }
        text += "\n桌面 J攻击 K技能 L格挡 H药 Q/E换槽 R救援 F召回；VR抓取后使用键，按钮辅助均可用。";
        if (hudText != null) hudText.text = text;
        if (objectiveText != null) objectiveText.text = game.Objective() + "\n" + (Time.time < messageUntil ? localMessage : game.notice);
        if (partyText != null)
        {
            string party = "正式冒险队 " + game.PartyCount() + "/4　最低进度 " + game.PartyFloor() + "/7";
            for (int s = 0; s < 4; s++)
            {
                VRCPlayerApi member = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
                if (!Utilities.IsValid(member)) continue;
                party += "\n" + (game.hostId == member.playerId ? "【主机】" : "") + member.displayName + "　HP " + Mathf.CeilToInt(game.health[s]);
            }
            if (game.pingUntil > Networking.GetServerTimeInSeconds())
            {
                string ping = game.pingKind == 0 ? "集合" : game.pingKind == 1 ? "危险" : game.pingKind == 2 ? "这里有机关" : "需要帮助";
                party += "\n队伍标记：" + ping + "　" + game.pingPosition.ToString("F0");
            }
            partyText.text = party;
        }
    }
}
