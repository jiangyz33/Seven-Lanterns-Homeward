using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

// The only network authority. Every mutable combat/economy value belongs to this
// manual-synced snapshot. Scene interactions submit sender-validated requests.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class SLHGame : UdonSharpBehaviour
{
    public SLHPlayer localPlayer;
    public SLHCombat combat;
    public SLHEnemyView[] enemyViews = new SLHEnemyView[7];
    public GameObject[] regionRoots = new GameObject[8];
    public Transform campSpawn;
    public Transform[] checkpointSpawns = new Transform[21];
    public Transform[] arenaCenters = new Transform[7];
    public Transform[] nodeAnchors = new Transform[56];
    public Transform[] encounterCenters = new Transform[21];
    public Transform[] bossNodeAnchors = new Transform[56];
    public GameObject[] progressionGates = new GameObject[21];
    public GameObject[] shortcutBarriers = new GameObject[7];
    public GameObject[] nodeUnsolvedVisuals = new GameObject[56];
    public GameObject[] nodeSolvedVisuals = new GameObject[56];
    public GameObject[] bossNodeUnsolvedVisuals = new GameObject[56];
    public GameObject[] bossNodeSolvedVisuals = new GameObject[56];
    public GameObject[] collectibleVisuals = new GameObject[14];
    public UnityEngine.UI.Text[] globalBoards = new UnityEngine.UI.Text[8];
    public int[] globalBoardChapters = new int[8];
    public UnityEngine.UI.Text worldBoard;

    // Stages: 0 camp, 1 entrance, 2 route waves, 3 elite, 4 forge,
    // 5 ability puzzle, 6 sanctuary, 7 boss, 8 lamp/victory.
    [UdonSynced] public int epoch;
    [UdonSynced] public int revision;
    [UdonSynced] public int hostId = -1;
    [UdonSynced] public int chapter;
    [UdonSynced] public int stage;
    [UdonSynced] public int checkpoint;
    [UdonSynced] public bool assistMode;
    [UdonSynced] public bool lampLit;
    [UdonSynced] public int encounterMask;
    [UdonSynced] public int routeSpawned;
    [UdonSynced] public int routeKilled;
    [UdonSynced] public int puzzleStep;
    [UdonSynced] public int puzzleMask;
    [UdonSynced] public double puzzleUntil;
    [UdonSynced] public int encounterPlayers = 1;
    [UdonSynced] public int travelRevision;
    [UdonSynced] public int[] recoverySerials = new int[4];
    [UdonSynced] public int[] departedIds = new int[4] { -1, -1, -1, -1 };
    [UdonSynced] public int[] departedTokens = new int[4];
    [UdonSynced] public string[] departedRecords = new string[4] { "", "", "", "" };
    [UdonSynced] public double[] ringReturnAt = new double[4];
    [UdonSynced] public Vector3[] ringReturnOrigins = new Vector3[4];
    [UdonSynced] public string notice = "等待存档恢复，点击加入冒险队。";
    [UdonSynced] public int pingKind = -1;
    [UdonSynced] public int pingPlayer = -1;
    [UdonSynced] public Vector3 pingPosition;
    [UdonSynced] public double pingUntil;

    [UdonSynced] public int[] rosterIds = new int[4] { -1, -1, -1, -1 };
    [UdonSynced] public int[] saveTokens = new int[4];
    [UdonSynced] public int[] clearMasks = new int[4];
    [UdonSynced] public int[] unlockMasks = new int[4];
    [UdonSynced] public int[] refineMasks = new int[4];
    [UdonSynced] public int[] traitMasks = new int[4];
    [UdonSynced] public int[] collectibleMasks = new int[4];
    [UdonSynced] public int[] giftMasks = new int[4];
    [UdonSynced] public int[] savedCheckpoints = new int[4];
    [UdonSynced] public int[] essence = new int[4];
    // Personal-major: slot*7 + (chapter-1). Mandatory receipt bits 0..7
    // are the eight ordinary enemies; bit8 is the elite. Never reset on wipe.
    [UdonSynced] public int[] materials = new int[28];
    [UdonSynced] public int[] receipts = new int[28];
    [UdonSynced] public int[] weaponSlots = new int[12];
    [UdonSynced] public int[] selectedSlots = new int[4];
    [UdonSynced] public float[] health = new float[4];
    [UdonSynced] public float[] focus = new float[4];
    [UdonSynced] public int[] potions = new int[4];
    [UdonSynced] public double[] downUntil = new double[4];
    [UdonSynced] public double[] invulnerableUntil = new double[4];
    [UdonSynced] public double[] blockUntil = new double[4];
    [UdonSynced] public double[] blockStarted = new double[4];
    [UdonSynced] public double[] lastAttack = new double[4];
    [UdonSynced] public double[] lastSkill = new double[4];
    [UdonSynced] public int[] reviveBy = new int[4];
    [UdonSynced] public double[] reviveUntil = new double[4];
    [UdonSynced] public double[] reviveHeartbeat = new double[4];
    [UdonSynced] public int[] bossRosterIds = new int[4] { -1, -1, -1, -1 };
    [UdonSynced] public Vector3 wardCenter;
    [UdonSynced] public double wardUntil;
    [UdonSynced] public int wardUsedMask;

    // Fixed reusable enemy pool. 0..5 regular/elite, 6 boss.
    [UdonSynced] public bool[] enemyActive = new bool[7];
    [UdonSynced] public int[] enemyKinds = new int[7];
    [UdonSynced] public int[] enemyReceipts = new int[7];
    [UdonSynced] public float[] enemyHealth = new float[7];
    [UdonSynced] public float[] enemyMaxHealth = new float[7];
    [UdonSynced] public float[] enemyPosture = new float[7];
    [UdonSynced] public Vector3[] enemyPositions = new Vector3[7];
    [UdonSynced] public Vector3[] enemyForwards = new Vector3[7];
    [UdonSynced] public Vector3[] enemyOrigins = new Vector3[7];
    [UdonSynced] public Vector3[] enemyAims = new Vector3[7];
    [UdonSynced] public int[] enemyShapes = new int[7];
    [UdonSynced] public int[] enemyCastSerials = new int[7];
    [UdonSynced] public double[] enemyCastEnds = new double[7];
    [UdonSynced] public double[] enemyNextAttacks = new double[7];
    [UdonSynced] public double[] enemyBreakUntil = new double[7];
    [UdonSynced] public double[] enemyMarkedUntil = new double[7];
    [UdonSynced] public double[] enemySlowUntil = new double[7];
    [UdonSynced] public int bossPhase = 1;
    [UdonSynced] public int bossCycle;
    [UdonSynced] public int bossMechanicMask;
    [UdonSynced] public int bossTrial;
    [UdonSynced] public int bossTrueIndex;
    [UdonSynced] public int bossLights;
    [UdonSynced] public double bossMechanicUntil;
    [UdonSynced] public double bossChargeUntil;

    private bool dirty;
    private float nextSerialize;
    private double previousTick;
    private float ownerWarmup;
    private bool reconcileOwner;
    private float nextRosterAudit;
    private int shownRegion = -1;
    private float nextBoard;
    private double[] requestTimes = new double[4];

    private void Start()
    {
        if (combat == null) combat = GetComponent<SLHCombat>();
        if (combat != null) combat.game = this;
        if (localPlayer != null) localPlayer.game = this;
        if (Networking.IsOwner(gameObject) && epoch == 0)
        {
            epoch = Random.Range(1, 2000000000);
            Dirty();
        }
        previousTick = Networking.GetServerTimeInSeconds();
        ApplyView();
    }

    private void Update()
    {
        double now = Networking.GetServerTimeInSeconds();
        if (Networking.IsOwner(gameObject) && Time.time >= ownerWarmup)
        {
            if (reconcileOwner || Time.time >= nextRosterAudit)
            {
                reconcileOwner = false; nextRosterAudit = Time.time + 1f;
                ReconcileRoster();
            }
            float dt = Mathf.Clamp((float)(now - previousTick), 0f, 0.2f);
            previousTick = now;
            if (combat != null) combat.TickOwner(now, dt);
            TickPlayers(now, dt);
            if (dirty && Time.time >= nextSerialize && !Networking.IsClogged)
            {
                dirty = false;
                nextSerialize = Time.time + 0.4f;
                RequestSerialization();
            }
        }
        else previousTick = now;
        ApplyView();
    }

    public void Dirty()
    {
        if (!Networking.IsOwner(gameObject)) return;
        dirty = true;
        revision++;
    }

    public override void OnDeserialization() { ApplyView(); }

    public override void OnPostSerialization(VRC.Udon.Common.SerializationResult result)
    {
        if (!result.success && Networking.IsOwner(gameObject))
        { dirty = true; nextSerialize = Time.time + 0.5f; }
    }

    private void ReconcileRoster()
    {
        bool changed = false;
        for (int i = 0; i < 4; i++)
        {
            if (rosterIds[i] < 0 || Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i]))) continue;
            if (health[i] != 0 || downUntil[i] != 0 || blockUntil[i] != 0 || reviveBy[i] != 0)
            { health[i] = 0; downUntil[i] = 0; blockUntil[i] = 0; reviveBy[i] = 0; ringReturnAt[i] = 0; changed = true; }
            if (SafeToJoin()) { rosterIds[i] = -1; changed = true; }
        }
        if (!Utilities.IsValid(VRCPlayerApi.GetPlayerById(hostId)) || FindSlot(hostId) < 0)
        { int previous = hostId; ChooseHost(); if (previous != hostId) changed = true; }
        if (changed) Dirty();
    }

    public override void OnOwnershipTransferred(VRCPlayerApi newOwner)
    {
        if (Utilities.IsValid(newOwner) && newOwner.isLocal)
        {
            // Do not restart an encounter. Casts, down timers and phase windows
            // are absolute server times in the latest synchronized snapshot.
            ownerWarmup = Time.time + 0.6f;
            reconcileOwner = true;
            previousTick = Networking.GetServerTimeInSeconds();
            dirty = true;
            nextSerialize = ownerWarmup;
        }
    }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        if (!Networking.IsOwner(gameObject) || !Utilities.IsValid(player)) return;
        int s = FindSlot(player.playerId);
        if (s >= 0)
        {
            departedIds[s] = rosterIds[s]; departedTokens[s] = saveTokens[s]; departedRecords[s] = PackSlot(s);
            health[s] = 0f;
            downUntil[s] = 0;
            blockUntil[s] = 0;
            reviveBy[s] = 0;
            // Preserve the locked boss roster and its difficulty until this round
            // ends. The now-unused personal slot may only be reused at safety.
            if (SafeToJoin()) rosterIds[s] = -1;
        }
        if (hostId == player.playerId) ChooseHost();
        Dirty();
    }

    private void ApplyView()
    {
        int region = chapter > 0 && chapter < regionRoots.Length ? chapter : 0;
        if (shownRegion != region)
        {
            for (int i = 0; i < regionRoots.Length; i++)
                if (regionRoots[i] != null) regionRoots[i].SetActive(i == region || i == 0);
            shownRegion = region;
        }
        if (localPlayer != null) localPlayer.AcceptSnapshot();
        if (Time.time >= nextBoard)
        {
            nextBoard = Time.time + 0.2f;
            string board = ChapterName(chapter) + "\n" + Objective() + "\n" + notice;
            if (worldBoard != null) worldBoard.text = board;
            for (int i = 0; i < globalBoards.Length; i++)
            {
                if (globalBoards[i] == null) continue;
                int boardChapter = i < globalBoardChapters.Length ? globalBoardChapters[i] : i;
                globalBoards[i].text = boardChapter == 0 || boardChapter == chapter ? board : ChapterName(boardChapter) + "\n在营地选择本区灯座；正式队最低进度决定入口。";
            }
            RefreshWorldVisuals();
        }
    }

    private void RefreshWorldVisuals()
    {
        int local = -1;
        if (Utilities.IsValid(Networking.LocalPlayer)) local = FindSlot(Networking.LocalPlayer.playerId);
        for (int c = 0; c < 7; c++)
        {
            bool current = chapter == c + 1;
            for (int gate = 0; gate < 3; gate++)
            {
                int i = c * 3 + gate;
                int threshold = gate == 0 ? 4 : gate == 1 ? 6 : 7;
                if (i < progressionGates.Length && progressionGates[i] != null) progressionGates[i].SetActive(!current || stage < threshold);
            }
            if (c < shortcutBarriers.Length && shortcutBarriers[c] != null) shortcutBarriers[c].SetActive(!current || checkpoint < 2);
            for (int n = 0; n < 8; n++)
            {
                int i = c * 8 + n;
                bool solved = current && (puzzleMask & (1 << n)) != 0;
                if (i < nodeUnsolvedVisuals.Length && nodeUnsolvedVisuals[i] != null) nodeUnsolvedVisuals[i].SetActive(!solved);
                if (i < nodeSolvedVisuals.Length && nodeSolvedVisuals[i] != null) nodeSolvedVisuals[i].SetActive(solved);
                bool bossSolved = current && ((bossMechanicMask & (1 << n)) != 0 || (chapter == 7 && bossPhase == 3 && n < bossLights));
                if (i < bossNodeUnsolvedVisuals.Length && bossNodeUnsolvedVisuals[i] != null) bossNodeUnsolvedVisuals[i].SetActive(!bossSolved);
                if (i < bossNodeSolvedVisuals.Length && bossNodeSolvedVisuals[i] != null) bossNodeSolvedVisuals[i].SetActive(bossSolved);
            }
            for (int n = 0; n < 2; n++)
            {
                int i = c * 2 + n;
                if (i < collectibleVisuals.Length && collectibleVisuals[i] != null)
                    collectibleVisuals[i].SetActive(local < 0 || (collectibleMasks[local] & (1 << i)) == 0);
            }
        }
    }

    public int FindSlot(int id)
    {
        for (int i = 0; i < 4; i++) if (rosterIds[i] == id && id >= 0) return i;
        return -1;
    }

    public int PartyCount()
    {
        int n = 0;
        for (int i = 0; i < 4; i++)
            if (Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i]))) n++;
        return n;
    }

    public int Progress(int mask)
    {
        int n = 0;
        for (int i = 0; i < 7; i++)
        {
            if ((mask & (1 << i)) == 0) break;
            n++;
        }
        return n;
    }

    public int PartyFloor()
    {
        int floor = 7;
        bool any = false;
        for (int i = 0; i < 4; i++)
        {
            if (!Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i]))) continue;
            floor = Mathf.Min(floor, Progress(clearMasks[i]));
            any = true;
        }
        return any ? floor : 0;
    }

    public float MaxHealth(int s)
    {
        int count = 0;
        for (int c = 0; c < 6; c++) if ((clearMasks[s] & (1 << c)) != 0) count++;
        return 100f + 10f * count;
    }

    public float DifficultyScale()
    {
        return 1f + 0.65f * (Mathf.Clamp(encounterPlayers, 1, 4) - 1);
    }

    public int EquippedWeapon(int s) { return weaponSlots[s * 3 + Mathf.Clamp(selectedSlots[s], 0, 2)]; }
    public bool HasWeapon(int s, int w) { return w == 0 || (w >= 1 && w <= 7 && (unlockMasks[s] & (1 << (w - 1))) != 0); }
    public bool SafeToJoin() { return stage == 0 || stage == 1 || stage == 4 || stage == 6 || (stage == 8 && lampLit); }
    public bool SafeToEquip() { return stage == 0 || stage == 1 || stage == 4 || stage == 6 || (stage == 8 && lampLit); }
    public bool IsCombat() { return stage == 2 || stage == 3 || stage == 7; }

    private int SenderSlot()
    {
        if (!Networking.IsOwner(gameObject) || !NetworkCalling.InNetworkCall) return -1;
        VRCPlayerApi caller = NetworkCalling.CallingPlayer;
        if (!Utilities.IsValid(caller)) return -1;
        return FindSlot(caller.playerId);
    }

    private bool HostRequest(int s) { return s >= 0 && rosterIds[s] == hostId; }

    private void ChooseHost()
    {
        hostId = -1;
        for (int i = 0; i < 4; i++)
        {
            if (!Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i]))) continue;
            hostId = rosterIds[i];
            break;
        }
    }

    public void LocalAction(int action, int argument, int requestedChapter)
    {
        if (localPlayer == null) return;
        if (action == 0) { localPlayer.JoinParty(); return; }
        if (!localPlayer.restored) { localPlayer.LocalNotice("存档正在恢复，请稍候。"); return; }
        if (action == 1)
        {
            localPlayer.AcceptSnapshot(); localPlayer.FlushSave();
            NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestLeave));
        }
        else if (action == 2) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestChapter), argument);
        else if (action == 3) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestContinue));
        else if (action == 4) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestForge), argument);
        else if (action == 5) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestRefine), argument);
        else if (action == 6) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestNode), requestedChapter == 0 ? chapter : requestedChapter, argument);
        else if (action == 7) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestLamp));
        else if (action == 8) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestCamp));
        else if (action == 9) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestPotion));
        else if (action == 10) localPlayer.ToggleBlock();
        else if (action == 11) localPlayer.Attack(false);
        else if (action == 12) localPlayer.Attack(true);
        else if (action == 13) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestSlot), argument);
        else if (action == 14) localPlayer.BeginRevive(argument);
        else if (action == 15) localPlayer.RecallWeapon();
        else if (action == 16) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestAssist));
        else if (action == 17) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestCollectible), requestedChapter == 0 ? chapter : requestedChapter, argument);
        else if (action == 18) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestLoadout), argument / 10, argument % 10);
        else if (action == 19) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestTrait), argument / 10, argument % 10);
        else if (action == 20) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestPing), argument);
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestJoin(string record, int token)
    {
        if (!Networking.IsOwner(gameObject) || !NetworkCalling.InNetworkCall) return;
        VRCPlayerApi caller = NetworkCalling.CallingPlayer;
        if (!Utilities.IsValid(caller) || token <= 0) return;
        int existing = FindSlot(caller.playerId);
        if (existing >= 0) { Dirty(); return; }
        if (!SafeToJoin()) { notice = "战斗名单已锁定；请在营地等候下一个检查点。"; Dirty(); return; }
        if (record == null || record.Length > 512) return;
        string[] parts = record.Split(new char[] { '|' });
        if (parts.Length != 26) return;
        int[] values = new int[26];
        for (int i = 0; i < 26; i++)
        {
            int parsed;
            if (!int.TryParse(parts[i], out parsed) || parsed < 0 || parsed > 999999) return;
            values[i] = parsed;
        }
        if (values[0] != 1 || values[1] > 127 || values[2] > 127 || values[3] > 127 || values[4] > 127 || values[5] > 16383 || values[6] > 127 || values[7] > 21) return;
        if ((values[3] & ~values[2]) != 0) return;
        if (chapter > 0 && Progress(values[1]) < chapter - 1) { notice = "加入失败：需要先修复前面的界灯。"; Dirty(); return; }
        for (int i = 9; i < 12; i++)
            if (values[i] > 7 || (values[i] > 0 && (values[2] & (1 << (values[i] - 1))) == 0)) return;
        for (int i = 19; i < 26; i++) if (values[i] > 511) return;
        int s = -1;
        for (int i = 0; i < 4; i++)
            if (rosterIds[i] < 0 || !Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i]))) { s = i; break; }
        if (s < 0) { notice = "正式冒险队最多四人；请在营地等候。"; Dirty(); return; }
        clearMasks[s] = values[1]; unlockMasks[s] = values[2]; refineMasks[s] = values[3];
        traitMasks[s] = values[4]; collectibleMasks[s] = values[5]; giftMasks[s] = values[6];
        savedCheckpoints[s] = values[7]; essence[s] = values[8];
        for (int i = 0; i < 3; i++) weaponSlots[s * 3 + i] = values[9 + i];
        for (int i = 0; i < 7; i++) { materials[s * 7 + i] = values[12 + i]; receipts[s * 7 + i] = values[19 + i]; }
        rosterIds[s] = caller.playerId; saveTokens[s] = token; selectedSlots[s] = 0;
        health[s] = MaxHealth(s); focus[s] = 100f; potions[s] = 2;
        downUntil[s] = 0; invulnerableUntil[s] = Networking.GetServerTimeInSeconds() + 3;
        blockUntil[s] = 0; blockStarted[s] = 0; reviveBy[s] = 0; reviveUntil[s] = 0;
        lastAttack[s] = 0; lastSkill[s] = 0; requestTimes[s] = 0;
        if (hostId < 0 || !Utilities.IsValid(VRCPlayerApi.GetPlayerById(hostId))) hostId = caller.playerId;
        if (chapter > 0)
        {
            GrantReceipt(s, encounterMask);
            if (encounterMask != 0) giftMasks[s] |= 1 << (chapter - 1);
            SaveCheckpoint(s);
        }
        notice = caller.displayName + " 已在检查点加入队伍。";
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestLeave()
    {
        int s = SenderSlot(); if (s < 0) return;
        if (!SafeToJoin()) { notice = "战斗中不能改变名单；可在失败重试后离队。"; Dirty(); return; }
        departedIds[s] = rosterIds[s]; departedTokens[s] = saveTokens[s]; departedRecords[s] = PackSlot(s);
        rosterIds[s] = -1; health[s] = 0; saveTokens[s] = 0; ringReturnAt[s] = 0;
        if (hostId >= 0 && FindSlot(hostId) < 0) ChooseHost();
        if (PartyCount() == 0) ReturnCamp();
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestChapter(int desired)
    {
        int s = SenderSlot(); if (!HostRequest(s) || stage != 0) return;
        if (desired < 1 || desired > 7 || desired > PartyFloor() + 1) { notice = "章节受正式队员最低进度限制。"; Dirty(); return; }
        StartChapter(desired, false);
    }

    private void StartChapter(int desired, bool resume)
    {
        chapter = desired; stage = 1; checkpoint = 0; encounterMask = 0;
        routeSpawned = 0; routeKilled = 0; puzzleMask = 0; puzzleStep = 0;
        puzzleUntil = 0; lampLit = false; wardUntil = 0;
        encounterPlayers = Mathf.Max(1, PartyCount());
        StopEnemies();
        if (resume)
        {
            int common = 2;
            for (int i = 0; i < 4; i++)
            {
                if (!Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i]))) continue;
                int cp = savedCheckpoints[i] - 1;
                if (cp < 0 || cp / 3 != desired - 1) common = 0;
                else common = Mathf.Min(common, cp % 3);
            }
            checkpoint = common;
            if (checkpoint > 0) { encounterMask = 511; routeKilled = 8; stage = checkpoint == 1 ? 4 : 6; }
            if (checkpoint == 2) { puzzleStep = PuzzleLength(); puzzleMask = 255; }
        }
        for (int i = 0; i < 4; i++)
        {
            if (rosterIds[i] < 0) continue;
            if (encounterMask != 0) GrantReceipt(i, encounterMask);
            Rest(i); SaveCheckpoint(i);
        }
        travelRevision++; notice = "入口准备完毕。主机点击继续，开始必经遭遇。";
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestContinue()
    {
        int s = SenderSlot(); if (!HostRequest(s)) return;
        if (stage == 0)
        {
            int cp = savedCheckpoints[s] - 1;
            int desired = cp >= 0 ? cp / 3 + 1 : Mathf.Min(7, PartyFloor() + 1);
            desired = Mathf.Clamp(desired, 1, Mathf.Min(7, PartyFloor() + 1));
            StartChapter(desired, true);
        }
        else if (stage == 1)
        {
            encounterPlayers = Mathf.Max(1, PartyCount());
            stage = 2; routeSpawned = 0; routeKilled = 0;
            if (combat != null) combat.SpawnWave();
            notice = "清理八只必经敌人；每只固定奖励两份本区材料。"; Dirty();
        }
        else if (stage == 4)
        {
            for (int i = 0; i < 4; i++)
                if (Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i])) && !HasWeapon(i, chapter))
                { notice = "每位队员先在锻台制造本章武器（12材料＋3精粹）。"; Dirty(); return; }
            stage = 5; puzzleStep = 0; puzzleMask = 0; puzzleUntil = 0;
            notice = "用武器或回响护符操作固定节点；无需占用旧武器槽。"; Dirty();
        }
        else if (stage == 6)
        {
            encounterPlayers = Mathf.Max(1, PartyCount());
            for (int i = 0; i < 4; i++) { bossRosterIds[i] = rosterIds[i]; if (rosterIds[i] >= 0) Rest(i); }
            stage = 7; wardUntil = 0;
            if (combat != null) combat.BeginBoss();
            notice = "Boss 名单已锁定；留意地面形状与完整真身环印。"; Dirty();
        }
    }

    public void EnemyDefeated(int index)
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (stage == 2)
        {
            int ordinal = enemyReceipts[index];
            if (ordinal >= 0 && ordinal < 8)
            {
                encounterMask |= 1 << ordinal;
                for (int s = 0; s < 4; s++) if (rosterIds[s] >= 0) GrantReceipt(s, 1 << ordinal);
                routeKilled++;
            }
            bool any = false;
            for (int i = 0; i < 6; i++) if (enemyActive[i]) any = true;
            if (!any)
            {
                if (routeKilled < 8) { if (combat != null) combat.SpawnWave(); }
                else { stage = 3; if (combat != null) combat.SpawnElite(); notice = "击败必经精英，取得三份精粹。"; }
            }
        }
        else if (stage == 3)
        {
            encounterMask |= 256;
            for (int s = 0; s < 4; s++) if (rosterIds[s] >= 0) GrantReceipt(s, 256);
            checkpoint = 1; stage = 4; ReachCheckpoint();
            notice = "锻台：已保底16材料＋3精粹。制造本区武器再继续。";
        }
        else if (stage == 7 && index == 6)
        {
            StopEnemies(); stage = 8; lampLit = false;
            notice = "守护者平静了。操作界灯，为本轮参战成员结算首通。";
        }
        Dirty();
    }

    public void GrantReceipt(int s, int mask)
    {
        if (chapter < 1 || s < 0 || s > 3) return;
        int p = s * 7 + chapter - 1;
        int fresh = mask & ~receipts[p] & 511;
        for (int i = 0; i < 8; i++) if ((fresh & (1 << i)) != 0) materials[p] = Mathf.Min(999999, materials[p] + 2);
        if ((fresh & 256) != 0) essence[s] = Mathf.Min(999999, essence[s] + 3);
        receipts[p] |= fresh;
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestForge(int weapon)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip()) return;
        int w = weapon == 0 ? chapter : weapon;
        if (w < 1 || w > 7 || HasWeapon(s, w) || w > Progress(clearMasks[s]) + 1) return;
        int p = s * 7 + w - 1;
        if (materials[p] < 12 || essence[s] < 3) { notice = "材料不足：需要本区材料12和精粹3，必经敌人与精英会保底。"; Dirty(); return; }
        materials[p] -= 12; essence[s] -= 3; unlockMasks[s] |= 1 << (w - 1);
        weaponSlots[s * 3 + selectedSlots[s]] = w;
        notice = WeaponName(w) + " 已制造；回响护符永久记录基础机关能力。"; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestRefine(int weapon)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip()) return;
        int w = weapon == 0 ? chapter : weapon;
        if (w < 1 || w > 7 || !HasWeapon(s, w) || (clearMasks[s] & (1 << (w - 1))) == 0 || (refineMasks[s] & (1 << (w - 1))) != 0) return;
        int p = s * 7 + w - 1;
        if (materials[p] < 8) { notice = "精炼需要8份本区材料；Boss首通奖励8份。"; Dirty(); return; }
        materials[p] -= 8; refineMasks[s] |= 1 << (w - 1);
        notice = WeaponName(w) + " 已精炼。可在安全处免费切换两种特性。"; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 5)]
    public void RequestLoadout(int slot, int weapon)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip() || slot < 0 || slot > 2 || !HasWeapon(s, weapon)) return;
        weaponSlots[s * 3 + slot] = weapon; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 5)]
    public void RequestTrait(int weapon, int trait)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip() || weapon < 1 || weapon > 7 || trait < 0 || trait > 1) return;
        int bit = 1 << (weapon - 1); if ((refineMasks[s] & bit) == 0) return;
        if (trait == 0) traitMasks[s] &= ~bit; else traitMasks[s] |= bit;
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 8)]
    public void RequestSlot(int slot)
    {
        int s = SenderSlot(); if (s < 0 || slot < 0 || slot > 2 || health[s] <= 0) return;
        selectedSlots[s] = slot; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 8)]
    public void RequestNode(int region, int node)
    {
        int s = SenderSlot(); if (s < 0 || health[s] <= 0 || region != chapter || node < 0 || node > 7) return;
        VRCPlayerApi player = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        if (!Utilities.IsValid(player) || Vector3.Distance(player.GetPosition(), NodePosition(node)) > 4.5f) return;
        double now = Networking.GetServerTimeInSeconds();
        if (now - requestTimes[s] < 0.45) return;
        requestTimes[s] = now;
        if (stage == 7) { if (combat != null) combat.UseBossNode(s, node, now); return; }
        if (stage != 5) return;
        if (chapter == 3 && puzzleUntil > 0 && now > puzzleUntil)
        { puzzleStep = 0; puzzleMask = 0; puzzleUntil = 0; }
        int expected = ExpectedPuzzleNode();
        if (node != expected)
        {
            if (chapter == 6) { puzzleStep = 0; puzzleMask = 0; notice = "线路重置：按墙面图示0 → 2 → 1操作，无伤害惩罚。"; }
            else notice = "寻找当前提示中的真实节点。";
            Dirty(); return;
        }
        int ability = PuzzleAbility(node);
        if (!HasWeapon(s, ability)) { notice = "需要先制造对应武器，护符才会记录能力。"; Dirty(); return; }
        puzzleMask |= 1 << node; puzzleStep++;
        if (chapter == 3) puzzleUntil = now + 20;
        if (puzzleStep >= PuzzleLength())
        {
            checkpoint = 2; stage = 6; puzzleUntil = 0; ReachCheckpoint();
            notice = "捷径与圣所已开启，生命、专注和两瓶药已补满。主机可开始Boss。";
        }
        else notice = "机关已响应；" + PuzzleHint();
        Dirty();
    }

    public int PuzzleLength() { if (chapter == 2 || chapter == 5 || chapter == 6) return 3; if (chapter == 7) return 6; return 2; }
    public int ExpectedPuzzleNode()
    {
        if (chapter == 5) { if (puzzleStep == 0) return 0; if (puzzleStep == 1) return 3; return 2; }
        if (chapter == 6) { if (puzzleStep == 0) return 0; if (puzzleStep == 1) return 2; return 1; }
        return puzzleStep;
    }
    public int PuzzleAbility(int node)
    {
        if (chapter == 7) return node + 1;
        if (chapter == 4) return node == 0 ? 3 : 4;
        if (chapter == 5 && node == 3) return 0;
        return chapter;
    }
    public string PuzzleHint()
    {
        if (chapter == 1) return "断开藤结0、1。";
        if (chapter == 2) return "风闸0 → 去程开关1 → 回程开关2。";
        if (chapter == 3) return "先冻结水道0，再在20秒内冻结水道1。平台失效前回安全岸。";
        if (chapter == 4) return "节点0凝潮冷却，再用节点1裂炉破壳。";
        if (chapter == 5) return "实心月纹0 → 镜门3 → 对应实心月纹2；虚线是假。";
        if (chapter == 6) return "参考导线：节点0 → 2 → 1，错误仅重置线路。";
        return "三组回响依次0断根、1驻风、2凝潮、3裂炉、4照影、5跃雷。";
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestLamp()
    {
        int s = SenderSlot(); if (s < 0 || stage != 8 || lampLit) return;
        lampLit = true;
        int bit = 1 << (chapter - 1);
        for (int i = 0; i < 4; i++)
        {
            if (rosterIds[i] < 0 || bossRosterIds[i] != rosterIds[i]
                || !Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i]))) continue;
            if ((clearMasks[i] & bit) == 0)
            {
                clearMasks[i] |= bit;
                materials[i * 7 + chapter - 1] = Mathf.Min(999999, materials[i * 7 + chapter - 1] + 8);
            }
            savedCheckpoints[i] = 0; Rest(i);
        }
        notice = chapter == 7 ? "七灯归途完成：获得引灯者称号与初火外观；在线参战成员已结算。掉线成员可重返检查点继续冒险。" : "界灯已修复！在线参战成员获得首通材料并开放精炼；掉线成员可重返检查点继续冒险。";
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestCamp()
    {
        int s = SenderSlot(); if (!HostRequest(s) || !SafeToJoin()) return;
        ReturnCamp();
    }
    private void ReturnCamp()
    {
        chapter = 0; stage = 0; checkpoint = 0; StopEnemies(); wardUntil = 0;
        for (int i = 0; i < 4; i++) if (rosterIds[i] >= 0) Rest(i);
        travelRevision++; notice = "余灯驿站：最低队员进度决定可选章节；继续可恢复共同安全检查点。"; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestPotion()
    {
        int s = SenderSlot(); if (s < 0 || health[s] <= 0 || potions[s] <= 0 || health[s] >= MaxHealth(s)) return;
        potions[s]--; health[s] = Mathf.Min(MaxHealth(s), health[s] + MaxHealth(s) * 0.4f); Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 12)]
    public void RequestBlock(bool active)
    {
        int s = SenderSlot(); if (s < 0 || health[s] <= 0) return;
        double now = Networking.GetServerTimeInSeconds();
        if (active)
        {
            if (blockUntil[s] < now) blockStarted[s] = now;
            blockUntil[s] = now + 0.8;
        }
        else blockUntil[s] = 0;
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 12)]
    public void RequestAttack(int target, bool skill)
    {
        int s = SenderSlot(); if (s < 0 || combat == null || !IsCombat() || health[s] <= 0) return;
        combat.PlayerAttack(s, target, skill, Networking.GetServerTimeInSeconds());
    }

    [NetworkCallable(maxEventsPerSecond: 8)]
    public void RequestRevive(int target)
    {
        int s = SenderSlot(); if (s < 0 || target < 0 || target > 3 || target == s || health[s] <= 0 || health[target] > 0) return;
        double now = Networking.GetServerTimeInSeconds();
        if (downUntil[target] <= now) return;
        VRCPlayerApi a = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        VRCPlayerApi b = VRCPlayerApi.GetPlayerById(rosterIds[target]);
        if (!Utilities.IsValid(a) || !Utilities.IsValid(b) || Vector3.Distance(a.GetPosition(), b.GetPosition()) > 2.8f) return;
        if (reviveBy[target] != s + 1 || reviveHeartbeat[target] < now - 0.9)
        { reviveBy[target] = s + 1; reviveUntil[target] = now + 3; }
        reviveHeartbeat[target] = now; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestFall()
    {
        int s = SenderSlot(); if (s < 0) return;
        VRCPlayerApi player = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        if (!Utilities.IsValid(player) || player.GetPosition().y > CheckpointPosition().y - 5f) return;
        double now = Networking.GetServerTimeInSeconds();
        if (health[s] > 0 && invulnerableUntil[s] <= now)
        {
            health[s] = Mathf.Max(0, health[s] - 10);
            if (health[s] <= 0) downUntil[s] = now + 20;
        }
        invulnerableUntil[s] = now + 2;
        recoverySerials[s]++; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestAssist()
    {
        int s = SenderSlot(); if (!HostRequest(s) || !SafeToEquip()) return;
        assistMode = !assistMode; notice = assistMode ? "辅助：敌人伤害降低35%，预警延长。奖励完整。" : "标准：原始伤害与预警。"; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestCollectible(int region, int index)
    {
        int s = SenderSlot(); if (s < 0 || region != chapter || region < 1 || region > 7 || index < 0 || index > 1) return;
        int required = 0;
        if (index == 1) { if (region == 1) required = 4; else if (region == 3) required = 5; else if (region == 5) required = 6; else required = Mathf.Min(7, region + 1); }
        if (!HasWeapon(s, required)) { notice = "收藏印记需要后期回响能力，可稍后回访。"; Dirty(); return; }
        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        if (!Utilities.IsValid(p) || Vector3.Distance(p.GetPosition(), PuzzleNodePosition(6 + index)) > 5) return;
        collectibleMasks[s] |= 1 << ((region - 1) * 2 + index);
        notice = "已记录秘宝/守灯手记；收藏不消耗主线锻造材料。"; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 5)]
    public void RequestPing(int kind)
    {
        int s = SenderSlot(); if (s < 0 || kind < 0 || kind > 3) return;
        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(rosterIds[s]); if (!Utilities.IsValid(p)) return;
        pingKind = kind; pingPlayer = rosterIds[s]; pingPosition = p.GetPosition();
        pingUntil = Networking.GetServerTimeInSeconds() + 5; Dirty();
    }

    public void Hurt(int s, float amount, Vector3 origin, int attacker)
    {
        if (!Networking.IsOwner(gameObject) || s < 0 || s > 3 || health[s] <= 0) return;
        double now = Networking.GetServerTimeInSeconds();
        if (now < invulnerableUntil[s]) return;
        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(rosterIds[s]); if (!Utilities.IsValid(p)) return;
        float damage = amount * (assistMode ? 0.65f : 1f);
        Vector3 toSource = origin - p.GetPosition(); toSource.y = 0;
        Vector3 facing = p.GetRotation() * Vector3.forward;
        if (blockUntil[s] > now && (toSource.sqrMagnitude < 0.1f || Vector3.Dot(facing, toSource.normalized) > 0.1f))
        {
            if (now - blockStarted[s] <= 0.3)
            {
                damage = 0;
                if (attacker >= 0 && combat != null) combat.AddPosture(attacker, 28f, now);
                if ((refineMasks[s] & 1) != 0 && (traitMasks[s] & 1) != 0) focus[s] = Mathf.Min(100, focus[s] + 12);
            }
            else damage *= 0.3f;
        }
        if (wardUntil > now && (wardUsedMask & (1 << s)) == 0 && Vector3.Distance(p.GetPosition(), wardCenter) < 4.5f)
        { damage *= 0.5f; wardUsedMask |= 1 << s; }
        health[s] = Mathf.Max(0f, health[s] - damage);
        if (damage > 0) invulnerableUntil[s] = now + 0.45;
        if (health[s] <= 0) { downUntil[s] = now + 20; blockUntil[s] = 0; notice = "队员倒地：靠近持续救援3秒，20秒后失去本轮救援资格。"; }
        Dirty();
    }

    private void TickPlayers(double now, float dt)
    {
        bool alive = false;
        bool any = false;
        for (int s = 0; s < 4; s++)
        {
            if (!Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[s]))) continue;
            any = true;
            if (health[s] > 0)
            {
                alive = true;
                if (focus[s] < 100 && now - lastSkill[s] > 2) { focus[s] = Mathf.Min(100, focus[s] + dt * 10); dirty = true; }
            }
            if (reviveBy[s] > 0)
            {
                int r = reviveBy[s] - 1;
                VRCPlayerApi a = VRCPlayerApi.GetPlayerById(rosterIds[r]);
                VRCPlayerApi b = VRCPlayerApi.GetPlayerById(rosterIds[s]);
                bool valid = health[s] <= 0 && downUntil[s] > now && health[r] > 0 && Utilities.IsValid(a) && Utilities.IsValid(b);
                if (valid) valid = Vector3.Distance(a.GetPosition(), b.GetPosition()) <= 2.8f && reviveHeartbeat[s] >= now - 0.9;
                if (!valid) { reviveBy[s] = 0; Dirty(); }
                else if (now >= reviveUntil[s])
                {
                    health[s] = MaxHealth(s) * 0.35f; downUntil[s] = 0; reviveBy[s] = 0; invulnerableUntil[s] = now + 3;
                    notice = "救援成功，获得三秒保护。"; Dirty();
                }
            }
        }
        if (IsCombat() && (!alive || !any)) RestartCheckpoint();
    }

    public void RestartCheckpoint()
    {
        if (!Networking.IsOwner(gameObject)) return;
        StopEnemies(); wardUntil = 0;
        stage = checkpoint == 2 ? 6 : checkpoint == 1 ? 4 : 1;
        routeSpawned = 0; routeKilled = 0;
        for (int i = 0; i < 4; i++) if (rosterIds[i] >= 0) Rest(i);
        travelRevision++;
        notice = "全队失败，已返回检查点。材料、收据、武器及首通奖励保留，不会重复刷取。"; Dirty();
    }

    private void ReachCheckpoint()
    {
        for (int i = 0; i < 4; i++)
        {
            if (rosterIds[i] < 0) continue;
            GrantReceipt(i, encounterMask); Rest(i); SaveCheckpoint(i);
        }
        travelRevision++; Dirty();
    }
    private void SaveCheckpoint(int s) { if (chapter > 0) savedCheckpoints[s] = (chapter - 1) * 3 + checkpoint + 1; }
    public void Rest(int s)
    {
        health[s] = MaxHealth(s); focus[s] = 100; potions[s] = 2;
        downUntil[s] = 0; reviveBy[s] = 0; blockUntil[s] = 0;
        invulnerableUntil[s] = Networking.GetServerTimeInSeconds() + 3;
        ringReturnAt[s] = 0;
    }
    public void StopEnemies()
    {
        for (int i = 0; i < 7; i++) { enemyActive[i] = false; enemyShapes[i] = 0; enemyCastEnds[i] = 0; }
        for (int s = 0; s < 4; s++) ringReturnAt[s] = 0;
    }

    public Vector3 EncounterPosition()
    {
        int room = stage == 7 || stage == 8 ? 2 : stage == 3 ? 1 : 0;
        int index = (chapter - 1) * 3 + room;
        if (chapter > 0 && index >= 0 && index < encounterCenters.Length && encounterCenters[index] != null) return encounterCenters[index].position;
        return ArenaPosition();
    }

    public Vector3 ArenaPosition()
    {
        if (chapter > 0 && chapter <= arenaCenters.Length && arenaCenters[chapter - 1] != null) return arenaCenters[chapter - 1].position;
        return CheckpointPosition() + Vector3.forward * 8;
    }
    public Vector3 CheckpointPosition()
    {
        int i = (chapter - 1) * 3 + checkpoint;
        if (chapter > 0 && i >= 0 && i < checkpointSpawns.Length && checkpointSpawns[i] != null) return checkpointSpawns[i].position;
        return campSpawn != null ? campSpawn.position : Vector3.zero;
    }
    public Quaternion CheckpointRotation()
    {
        int i = (chapter - 1) * 3 + checkpoint;
        if (chapter > 0 && i >= 0 && i < checkpointSpawns.Length && checkpointSpawns[i] != null) return checkpointSpawns[i].rotation;
        return campSpawn != null ? campSpawn.rotation : Quaternion.identity;
    }
    public Vector3 NodePosition(int node)
    {
        int i = (chapter - 1) * 8 + node;
        if (stage == 7 && chapter > 0 && i >= 0 && i < bossNodeAnchors.Length && bossNodeAnchors[i] != null) return bossNodeAnchors[i].position;
        if (stage != 7) return PuzzleNodePosition(node);
        float angle = node * Mathf.PI / 4;
        return ArenaPosition() + new Vector3(Mathf.Sin(angle) * 7, 0, Mathf.Cos(angle) * 7);
    }
    public Vector3 PuzzleNodePosition(int node)
    {
        int i = (chapter - 1) * 8 + node;
        if (chapter > 0 && i >= 0 && i < nodeAnchors.Length && nodeAnchors[i] != null) return nodeAnchors[i].position;
        float angle = node * Mathf.PI / 4;
        return CheckpointPosition() + new Vector3(Mathf.Sin(angle) * 5, 0, Mathf.Cos(angle) * 5);
    }

    public string PackSlot(int s)
    {
        string record = "1|" + clearMasks[s] + "|" + unlockMasks[s] + "|" + refineMasks[s] + "|" + traitMasks[s] + "|" + collectibleMasks[s] + "|" + giftMasks[s] + "|" + savedCheckpoints[s] + "|" + essence[s];
        for (int i = 0; i < 3; i++) record += "|" + weaponSlots[s * 3 + i];
        for (int i = 0; i < 7; i++) record += "|" + materials[s * 7 + i];
        for (int i = 0; i < 7; i++) record += "|" + receipts[s * 7 + i];
        return record;
    }

    public string ChapterName(int c)
    {
        if (c == 1) return "苔铃林庭"; if (c == 2) return "风蚀石峡"; if (c == 3) return "沉潮回廊";
        if (c == 4) return "赤炉铸城"; if (c == 5) return "镜月行馆"; if (c == 6) return "雷冠高塔";
        if (c == 7) return "归灯圣所"; return "余灯驿站";
    }
    public string WeaponName(int w)
    {
        if (w == 1) return "芽纹剑"; if (w == 2) return "回风环"; if (w == 3) return "潮汐杖";
        if (w == 4) return "炉心锤"; if (w == 5) return "照影弓"; if (w == 6) return "雷索枪";
        if (w == 7) return "归火灯"; return "旅者短剑＋圆盾";
    }
    public string MaterialName(int c)
    {
        if (c == 1) return "青藤纤维"; if (c == 2) return "风纹石屑"; if (c == 3) return "凝潮珠";
        if (c == 4) return "熔芯铁片"; if (c == 5) return "镜银碎片"; if (c == 6) return "雷纹晶片";
        return "星烬碎片";
    }
    public string Objective()
    {
        if (stage == 0) return "加入队伍 → 主机选择章节；继续可恢复共同检查点。";
        if (stage == 1) return "入口：主机点击继续，清理必经道路。";
        if (stage == 2) return "击败必经敌人 " + routeKilled + "/8（单人4只/合作6只同时活动）。";
        if (stage == 3) return "击败精英，取得3份精粹；侧后攻击或完美格挡制造破绽。";
        if (stage == 4) return "每人锻造" + WeaponName(chapter) + "（12本区材料＋3精粹），主机继续。";
        if (stage == 5) return "回响机关 " + puzzleStep + "/" + PuzzleLength() + "：" + PuzzleHint();
        if (stage == 6) return "圣所：补给/配置三槽/切换特性；主机继续挑战Boss。";
        if (stage == 7 && combat != null) return combat.BossHint();
        if (!lampLit) return "Boss已平静：操作界灯结算首通！";
        return chapter == 7 ? "七盏界灯全部重燃。引灯者，欢迎回家。" : "界灯修复，精炼消耗8材料；主机可带队返回营地。";
    }
}
