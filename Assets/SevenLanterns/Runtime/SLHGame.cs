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
    // Each chapter's lamp and its way home, as things to press: out of the arena until the guardian is quiet, so that
    // no swing at the guardian is swallowed by their volumes.
    public GameObject[] lampZones = new GameObject[7];
    // The camp's status board: the objective and the latest notice. The chapters have none (the HUD and the wrist
    // strip say the same), and neither has a guardian: its life and posture are read over its head.
    public UnityEngine.UI.Text worldBoard;
    // The words that float over each chapter's forge, its refining and its two shortcuts, rewritten as the reader's
    // stock and the party's progress change.
    public UnityEngine.UI.Text[] forgeCaptions = new UnityEngine.UI.Text[7];
    public UnityEngine.UI.Text[] refineCaptions = new UnityEngine.UI.Text[7];
    public UnityEngine.UI.Text[] shortcutCaptions = new UnityEngine.UI.Text[7];
    public UnityEngine.UI.Text[] shortcutBackCaptions = new UnityEngine.UI.Text[7];
    // Floating notes whose wording depends on the reader's hint preference: text, hint kind and the chapter it
    // belongs to. The camp's boards are among them.
    public UnityEngine.UI.Text[] hintBoards = new UnityEngine.UI.Text[80];
    public int[] hintKinds = new int[80];
    public int[] hintChapters = new int[80];
    public int hintCount;
    // Button captions and lamp of the three difficulty choices; the lamp of the host's choice is lit.
    public UnityEngine.UI.Text[] difficultyCaptions = new UnityEngine.UI.Text[3];
    public GameObject[] difficultyLamps = new GameObject[3];
    // The camp's hint toggle names the wording it will switch away from.
    public UnityEngine.UI.Text hintCaption;
    // Puzzle and guardian node buttons, named by what they look like until the reader asks for plain wording.
    public UnityEngine.UI.Text[] nodeCaptions = new UnityEngine.UI.Text[56];
    public UnityEngine.UI.Text[] bossNodeCaptions = new UnityEngine.UI.Text[56];
    private int lastHintMode = -1;

    // Stages: 0 camp, 1 entrance, 2 route waves, 3 elite, 4 forge,
    // 5 ability puzzle, 6 sanctuary, 7 boss, 8 lamp/victory.
    [UdonSynced] public int epoch;
    [UdonSynced] public int revision;
    // VRChat's server clock is a signed 32-bit counter of milliseconds: it runs negative for weeks at a time and wraps
    // from its largest value to its smallest every 49.7 days, so a zero on it cannot mean "never". Every deadline in
    // this snapshot is therefore read on a clock of the game's own (Now): seconds counted forward from this reading of
    // the counter when the authority first ticked. That count only grows, so 0 stays free to mean "not set".
    [UdonSynced] public double clockBase;
    [UdonSynced] public int hostId = -1;
    [UdonSynced] public int chapter;
    [UdonSynced] public int stage;
    [UdonSynced] public int checkpoint;
    // 0 easy, 1 normal, 2 hard. Chosen by the host in camp; harder runs drop more and unlock echo crystals.
    [UdonSynced] public int difficulty = 1;
    [UdonSynced] public int wipes;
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
    // Weapon behind a pending boomerang return, plus 100 when it was the skill throw.
    [UdonSynced] public int[] returnWeapon = new int[4];
    [UdonSynced] public string notice = "按下「加入」，点亮第一盏灯。";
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
    // Crafted equipment: bit 0..11 is weapon 8..19.
    [UdonSynced] public int[] gearMasks = new int[4];
    // Echo crystals drop from guardians on hard only.
    [UdonSynced] public int[] crystals = new int[4];
    // Personal-major: slot*7 + (chapter-1). Mandatory receipt bits 0..7
    // are the eight ordinary enemies; bit8 is the elite. Never reset on wipe.
    [UdonSynced] public int[] materials = new int[28];
    [UdonSynced] public int[] receipts = new int[28];
    [UdonSynced] public int[] weaponSlots = new int[12];
    [UdonSynced] public int[] selectedSlots = new int[4];
    // The shield carried in the left hand: 0 bare, 20 the traveller's round shield, or a crafted shield by its id.
    [UdonSynced] public int[] offHands = new int[4];
    // The hidden staff: whether this traveller has redeemed it at the stele. It is kept apart from the crafted masks,
    // so that it never closes the one-time choice of a starting weapon.
    [UdonSynced] public int[] staffOwned = new int[4];
    // The stele's answer to the last code a traveller cut into it: 1 it kept silent, 2 the staff is already theirs,
    // 3 it was given. Its number changes with every answer, so that the stele knows a new one has come.
    [UdonSynced] public int[] redeemSerial = new int[4];
    [UdonSynced] public int[] redeemAnswer = new int[4];
    // The authority's own: when a traveller may cut another code, and how many wrong ones they have cut in a row.
    public double[] redeemAgain = new double[4];
    public int[] redeemMisses = new int[4];
    // Where the stele stands, set by the generator; a code is only taken from beside it.
    public Vector3 steleAt = new Vector3(35.6f, 0f, -25.6f);
    // The last blow each enemy took, for everyone to draw: its number, how much it hurt (0 none yet), and whether it
    // was a skill (1) or struck while the enemy stood broken (2). Several blows between two snapshots are one number.
    [UdonSynced] public int[] enemyHitSerial = new int[7];
    [UdonSynced] public float[] enemyHitAmount = new float[7];
    [UdonSynced] public int[] enemyHitKind = new int[7];
    // The parts an enemy has had knocked off it, bit by bit, and how many times that has happened.
    [UdonSynced] public int[] enemyPartLost = new int[7];
    [UdonSynced] public int[] enemyPartSerial = new int[7];
    // How many blows each player's guard has stopped. The local player turns a change into a block sound and pulse.
    [UdonSynced] public int[] guardStops = new int[4];
    // A dodge, as the traveller who dashed reports it: how many blows have passed them by while it lasted (the local
    // player turns a change into a sound and a pulse), until when no blow lands on them, and when the authority next
    // takes such a report. The last two are the authority's own: a report that comes too often buys nothing.
    [UdonSynced] public int[] dodgeStops = new int[4];
    public double[] dodgeUntil = new double[4];
    public double[] dodgeReadyAt = new double[4];
    [UdonSynced] public float[] health = new float[4];
    [UdonSynced] public float[] focus = new float[4];
    [UdonSynced] public int[] potions = new int[4];
[UdonSynced] public int[] xp = new int[4];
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
    // Equipment states: floating-shield charges, the twin-shield guard zone, the tower-shield barrier,
    // the spiked-shield counter stance and the twin-blade hit chain.
    [UdonSynced] public int[] shieldCharges = new int[4];
    [UdonSynced] public Vector3 guardCentre;
    [UdonSynced] public double guardUntil;
    [UdonSynced] public double[] barrierUntil = new double[4];
    [UdonSynced] public double[] counterUntil = new double[4];
    [UdonSynced] public int[] comboCount = new int[4];
    [UdonSynced] public int[] comboTarget = new int[4] { -1, -1, -1, -1 };
    // The summoned weapon: whether one is out for this player, whether it is in a hand, and where it floats untended.
    // A player has one weapon at a time; summoning another replaces it.
    [UdonSynced] public bool[] weaponOut = new bool[4];
    [UdonSynced] public bool[] weaponHeld = new bool[4];
    [UdonSynced] public Vector3[] weaponRest = new Vector3[4];
    // The left-hand shield, a pickup in VR as the weapon is: whether it is in its owner's hand, and where it waits
    // beside them when it is not.
    [UdonSynced] public bool[] offHandHeld = new bool[4];
    [UdonSynced] public Vector3[] offHandRest = new Vector3[4];
    // The last skill each player cast, for everyone to draw: its number, weapon, target, the enemies it touched
    // (bit e is enemy e) and where it landed.
    [UdonSynced] public int[] castSerial = new int[4];
    [UdonSynced] public int[] castWeapon = new int[4];
    [UdonSynced] public int[] castTarget = new int[4] { -1, -1, -1, -1 };
    [UdonSynced] public int[] castHits = new int[4];
    [UdonSynced] public Vector3[] castPoint = new Vector3[4];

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
    // Held in place by vines until then; and where a strike carries the enemy, until when.
    [UdonSynced] public double[] enemyRootUntil = new double[7];
    [UdonSynced] public Vector3[] enemyLungeTo = new Vector3[7];
    [UdonSynced] public double[] enemyLungeUntil = new double[7];
    // How many casts of each enemy have been called off before they landed, by the vines or by a break. Every view
    // counts it too, and plays no strike and no rush for a cast that was taken out of the enemy.
    [UdonSynced] public int[] enemyCancels = new int[7];
    [UdonSynced] public int bossPhase = 1;
    [UdonSynced] public int bossCycle;
    [UdonSynced] public int bossMechanicMask;
    [UdonSynced] public int bossTrial;
    [UdonSynced] public int bossTrueIndex;
    [UdonSynced] public int bossLights;
    [UdonSynced] public double bossMechanicUntil;
    [UdonSynced] public double bossChargeUntil;
    // What each enemy is, since every chapter has creatures of its own (2026-12-25): its species, laid out flat as the
    // chapter's four (three ordinary and the elite) times seven, the last chapter borrowing earlier ones, faded; the
    // stance it holds (1 swelling to burst, 2 shield up, 3 guard against a counter, 4 spent or stuck with its back
    // open, 5 belly open, 6 grounded) and until when; which enemy a hollow copy mirrors; the lane a thrust or an
    // ordered strike is on; and how far a blow reaches, a thrust's length, a burst's radius, a gap's lane.
    [UdonSynced] public int[] enemySpecies = new int[7];
    [UdonSynced] public int[] enemyStance = new int[7];
    [UdonSynced] public double[] enemyStanceUntil = new double[7];
    [UdonSynced] public int[] enemyGhostOf = new int[7] { -1, -1, -1, -1, -1, -1, -1 };
    [UdonSynced] public int[] enemyLane = new int[7];
    [UdonSynced] public float[] enemyMeasure = new float[7];
    [UdonSynced] public int[] enemyOrder = new int[7];
    // Dangerous ground: sixteen places at most, each of a kind (1 a bubble of foam that bursts and slows, 2 a stretch
    // of dangerous water, 3 a flame, 4 a plate gone too hot), a place, a radius, an end and the enemy that laid it.
    [UdonSynced] public int[] hazardKind = new int[16];
    [UdonSynced] public Vector3[] hazardPos = new Vector3[16];
    [UdonSynced] public float[] hazardRadius = new float[16];
    [UdonSynced] public double[] hazardUntil = new double[16];
    [UdonSynced] public int[] hazardOwner = new int[16];
    // Each traveller slowed until when, by a bubble's foam.
    [UdonSynced] public double[] slowUntil = new double[4];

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
        if (Networking.IsOwner(gameObject))
        {
            if (epoch == 0) { epoch = Random.Range(1, 2000000000); Dirty(); }
            SetClockBase();
        }
        previousTick = Now();
        ApplyView();
    }

    // The game's clock; see clockBase. The extra minute keeps every real timestamp positive, leaving zero free to mean
    // "not set" for initial deadlines such as the last attack. Until the base reaches this client, time still counts
    // forward from the raw reading without treating a negative server counter as time before the game began.
    public double Now()
    {
        double raw = Networking.GetServerTimeInSeconds();
        return 60 + (clockBase == 0 ? (raw < 0 ? 0 : raw) : Since(clockBase, raw));
    }

    // Seconds from an earlier reading of VRChat's server counter to a later one. The counter is a signed 32-bit count
    // of milliseconds: it is negative for weeks and wraps every 49.7 days. Compare readings by the shorter arc so
    // either sign of the wrap yields a small positive elapsed time.
    public double Since(double earlier, double later)
    {
        double seconds = later - earlier;
        if (seconds < -2147483.648) seconds += 4294967.296;
        else if (seconds > 2147483.648) seconds -= 4294967.296;
        return seconds;
    }

    // The authority fixes the base once. A reading of zero is passed over: the counter reads zero for a single
    // millisecond, and zero keeps meaning here that the base is not known yet.
    private void SetClockBase()
    {
        double raw = Networking.GetServerTimeInSeconds();
        if (clockBase != 0 || raw == 0) return;
        clockBase = raw;
        Dirty();
    }

    private void Update()
    {
        // An owner that is handed the world before its clock has a base gives it one.
        if (Networking.IsOwner(gameObject) && clockBase == 0) SetClockBase();
        double now = Now();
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
            if (health[i] != 0 || downUntil[i] != 0 || blockUntil[i] != 0 || reviveBy[i] != 0 || weaponOut[i])
            { health[i] = 0; downUntil[i] = 0; blockUntil[i] = 0; reviveBy[i] = 0; ringReturnAt[i] = 0; dodgeUntil[i] = 0; dodgeReadyAt[i] = 0; weaponOut[i] = false; weaponHeld[i] = false; changed = true; }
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
            previousTick = Now();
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
            dodgeUntil[s] = 0; dodgeReadyAt[s] = 0;
            weaponOut[s] = false; weaponHeld[s] = false;
            offHandHeld[s] = false; offHandRest[s] = Vector3.zero;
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
            nextBoard = Time.time + 0.25f;
            RefreshBoards();
            RefreshWorldVisuals();
        }
    }

    // The camp's status board changes with the run; the floating notes only with the chapter, the stage and the
    // reader's hint preference; the words over the forges and the shortcuts with the reader's stock and the party's
    // progress.
    private void RefreshBoards()
    {
        if (worldBoard != null)
        {
            string text = Objective() + "\n" + notice;
            if (worldBoard.text != text) worldBoard.text = text;
        }
        for (int i = 0; i < 3; i++)
        {
            string choice = i == difficulty ? "<color=#F5C95C>» " + NameOfDifficulty(i) + "</color>" : "<color=#9AA39A>  " + NameOfDifficulty(i) + "</color>";
            if (i < difficultyCaptions.Length && difficultyCaptions[i] != null && difficultyCaptions[i].text != choice) difficultyCaptions[i].text = choice;
            if (i < difficultyLamps.Length && difficultyLamps[i] != null && difficultyLamps[i].activeSelf != (i == difficulty)) difficultyLamps[i].SetActive(i == difficulty);
        }
        bool explicitText = ExplicitHints();
        if (hintCaption != null)
        {
            string toggle = explicitText ? "<color=#F5C95C>» 提示 · 明示</color>" : "» 提示 · 谜语";
            if (hintCaption.text != toggle) hintCaption.text = toggle;
        }
        // Node names carry the order only in plain wording, so they change with the hint mode alone.
        int mode = explicitText ? 1 : 0;
        if (mode != lastHintMode)
        {
            lastHintMode = mode;
            for (int i = 0; i < nodeCaptions.Length; i++)
            {
                if (nodeCaptions[i] == null) continue;
                nodeCaptions[i].text = NodeCaption(1 + i / 8, i % 8, false, explicitText);
            }
            for (int i = 0; i < bossNodeCaptions.Length; i++)
            {
                if (bossNodeCaptions[i] == null) continue;
                bossNodeCaptions[i].text = NodeCaption(1 + i / 8, i % 8, true, explicitText);
            }
        }
        int local = -1;
        if (Utilities.IsValid(Networking.LocalPlayer)) local = FindSlot(Networking.LocalPlayer.playerId);
        RefreshForgeWords(local);
        for (int i = 0; i < hintCount && i < hintBoards.Length; i++)
        {
            if (hintBoards[i] == null) continue;
            int kind = i < hintKinds.Length ? hintKinds[i] : 0;
            int c = i < hintChapters.Length ? hintChapters[i] : 0;
            string text = Hint(kind, c, local);
            if (hintBoards[i].text != text) hintBoards[i].text = text;
        }
    }

    // What floats over the chapter's forge, its refining and its two shortcuts: for whoever is reading, with what
    // they carry. A word in gold is done; a word after the mark is there to be pressed.
    private void RefreshForgeWords(int local)
    {
        int c = chapter;
        if (c < 1 || c > 7) return;
        int i = c - 1, w = c;
        string name = WeaponName(w), material = MaterialName(c);
        bool mine = local >= 0;
        int carried = mine ? materials[local * 7 + c - 1] : 0, essenceCarried = mine ? essence[local] : 0;
        if (i < forgeCaptions.Length && forgeCaptions[i] != null)
        {
            string text;
            if (mine && HasWeapon(local, w)) text = "<color=#F5C95C>" + name + "</color>\n已锻造";
            else if (mine) text = "» 锻造 " + name + "\n" + material + " " + Mathf.Min(carried, 12) + "/12 · 精粹 " + Mathf.Min(essenceCarried, 3) + "/3";
            else text = "» 锻造 " + name + "\n12 " + material + " · 3 精粹";
            if (forgeCaptions[i].text != text) forgeCaptions[i].text = text;
        }
        if (i < refineCaptions.Length && refineCaptions[i] != null)
        {
            bool cleared = mine && (clearMasks[local] & (1 << (c - 1))) != 0;
            bool refined = mine && (refineMasks[local] & (1 << (c - 1))) != 0;
            string text;
            if (refined) text = "<color=#F5C95C>" + name + "</color>\n已精炼";
            else if (cleared) text = "» 精炼 " + name + "\n8 " + material + " · 你带着 " + carried;
            else text = "精炼 · 点亮本章的灯后";
            if (refineCaptions[i].text != text) refineCaptions[i].text = text;
        }
        // The shortcuts open with the mechanism, and stay open.
        bool open = checkpoint >= 2;
        string word = open ? "» 去锻台" : "近路 · 修好机关后开启";
        if (i < shortcutCaptions.Length && shortcutCaptions[i] != null && shortcutCaptions[i].text != word) shortcutCaptions[i].text = word;
        word = open ? "» 去圣所" : "近路 · 修好机关后开启";
        if (i < shortcutBackCaptions.Length && shortcutBackCaptions[i] != null && shortcutBackCaptions[i].text != word) shortcutBackCaptions[i].text = word;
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
            if (c < lampZones.Length && lampZones[c] != null) lampZones[c].SetActive(current && stage == 8);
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
        return 100f + 10f * count + 6f * Attr(s);
    }

    // ---------------------------------------------------------------- experience and level
    // Experience is kept for each traveller by the authority and saved in their record (version 5). It is won as
    // materials are: every ordinary guard 8 and the elite 30, at the kill, by every member of the party (CreditKill);
    // the guardian 120 the first time that traveller's chapter is won and 60 after, to those who were in at its
    // beginning; the first mending of a chapter's lamp 40. Easy is worth seven tenths of it and hard half again.
    // The level is read off the total by the table below, and stops at MaxLevel; experience won past it is kept and
    // changes nothing. At each level above the first every one of the four attributes stands one point higher, and no
    // point is ever placed by hand: 体魄 is 6 of life a point, 力量 4 percent of the damage dealt, 专精 5 of focus and
    // 6 percent of its return, 坚韧 3 percent less of the damage taken (2026-12-27, as the traveller who plays it asked).
    public const int MaxLevel = 15;
    private int[] levelXp = { 100, 240, 420, 640, 900, 1200, 1550, 1950, 2400, 2900, 3450, 4050, 4700, 5400 };
    public int Level(int total)
    {
        int level = 1;
        for (int l = 2; l <= MaxLevel; l++) if (total >= levelXp[l - 2]) level = l;
        return level;
    }
    // The experience a level asks for: nought for the first, the last table entry for any level past the last.
    public int XpForLevel(int level) { return level < 2 ? 0 : level > MaxLevel ? levelXp[MaxLevel - 2] : levelXp[level - 2]; }
    // The points of each of the four attributes: the level above the first.
    public int Attr(int s) { return s >= 0 && s < 4 ? Level(xp[s]) - 1 : 0; }
    public float MaxFocus(int s) { return 100f + 5f * Attr(s); }
    public float XpScale() { return difficulty == 0 ? 0.7f : difficulty == 2 ? 1.5f : 1f; }
    public void GainXp(int s, int amount)
    {
        if (s < 0 || s > 3 || rosterIds[s] < 0) return;
        xp[s] = Mathf.Min(999999, xp[s] + Mathf.RoundToInt(amount * XpScale()));
        Dirty();
    }

    public float DifficultyScale()
    {
        return 1f + 0.65f * (Mathf.Clamp(encounterPlayers, 1, 4) - 1);
    }

    // ---------------------------------------------------------------- equipment catalogue

    public int EquippedWeapon(int s) { return weaponSlots[s * 3 + Mathf.Clamp(selectedSlots[s], 0, 2)]; }
    // The weapon this player has summoned, or none: nothing is in hand until its owner calls for it.
    public int WeaponInHand(int s) { return weaponOut[s] ? EquippedWeapon(s) : -1; }

    // ---------------------------------------------------------------- left hand

    // The traveller's round shield is everyone's first off-hand item; it has no id among the weapons.
    public const int RoundShield = 20;
    // The hidden staff stands outside the catalogue: not forged, not crafted, only redeemed at the stele. Ids run to
    // it, so every table indexed by weapon has a place for it (and an empty one for the round shield's id).
    public const int Staff = 21, WeaponCount = 22;
    public bool IsShield(int item)
    {
        return item == RoundShield || item == 10 || item == 11 || item == 12 || item == 17 || item == 18 || item == 19;
    }
    // One-handed weapons leave the left hand free for a shield. Bows need that hand for the string, greatswords and
    // twin blades need both hands, and a shield held as a weapon already fills the hand it would hang from.
    public bool OffHandAllowed(int w)
    {
        return w == 0 || w == 1 || w == 2 || w == 3 || w == 4 || w == 6 || w == 7 || w == 15 || w == 16 || w == Staff;
    }
    public int OffHand(int s) { int item = offHands[s]; return IsShield(item) ? item : 0; }
    // Whether the shield is actually worn: it stays on the rack of the mind while a two-handed weapon is out.
    public bool OffHandShown(int s) { return OffHand(s) > 0 && (!weaponOut[s] || OffHandAllowed(EquippedWeapon(s))); }
    // Whether the shield is in its owner's hand. In VR it is a pickup, and only stops a blow while it is held; on
    // desktop it never leaves the left hand.
    public bool OffHandInHand(int s)
    {
        if (!OffHandShown(s)) return false;
        VRCPlayerApi owner = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        return !Utilities.IsValid(owner) || !owner.IsUserInVR() || offHandHeld[s];
    }
    // The item that stops a blow for this player: the left-hand shield while it is in that hand and the weapon
    // leaves it free, otherwise the weapon itself, and nothing when neither is out.
    public int GuardItem(int s) { return OffHandInHand(s) ? OffHand(s) : weaponOut[s] ? EquippedWeapon(s) : -1; }
    public int GuardQuality(int s) { int item = GuardItem(s); return item < 0 ? 0 : BlockQuality(item); }
    public string OffHandName(int item)
    {
        if (item == 0) return "空手";
        return item == RoundShield ? "圆盾" : WeaponName(item);
    }
    // What the left hand is doing when the weapon in hand takes it up.
    public string OffHandBusyName(int w)
    {
        if (w == 5 || w == 13) return "持弓";
        if (w == 10 || w == 11 || w == 12 || w == 17 || w == 18 || w == 19) return "持盾";
        return "握柄";
    }
    public bool HasWeapon(int s, int w)
    {
        if (w == 0) return true;
        if (w == Staff) return staffOwned[s] != 0;
        if (w >= 1 && w <= 7) return (unlockMasks[s] & (1 << (w - 1))) != 0;
        if (w >= 8 && w <= 19) return (gearMasks[s] & (1 << (w - 8))) != 0;
        return false;
    }

    // Chapter whose material a crafted item costs; it can be crafted once the player has reached that chapter.
    public int CraftTier(int w)
    {
        if (w == 10 || w == 14) return 1;
        if (w == 16 || w == 19) return 2;
        if (w == 8 || w == 13) return 3;
        if (w == 9 || w == 15) return 4;
        if (w == 11 || w == 18) return 5;
        return 6;
    }
    public int CraftCost(int w)
    {
        if (w == 10 || w == 13) return 12;
        if (w == 14 || w == 16) return 10;
        if (w == 8 || w == 15 || w == 18) return 14;
        if (w == 9 || w == 11 || w == 17) return 16;
        if (w == 19) return 12;
        return 18;
    }
    public int CraftCrystals(int w)
    {
        if (w == 12) return 2;
        if (w == 9 || w == 11 || w == 17 || w == 19) return 1;
        return 0;
    }
    public int CraftEssence(int w)
    {
        if (w == 13 || w == 16 || w == 19) return 0;
        return 1;
    }
    public int WeaponFamily(int w)
    {
        if (w == Staff) return 6;
        if (w == 0 || w == 1) return 0;
        if (w == 2 || w == 5 || w == 13 || w == 16) return 1;
        if (w == 3 || w == 7) return 2;
        if (w == 4 || w == 8 || w == 9 || w == 15) return 3;
        if (w == 6 || w == 14) return 4;
        return 5;
    }
    public string FamilyName(int family)
    {
        if (family == 0) return "近战";
        if (family == 1) return "远程";
        if (family == 2) return "辅助";
        if (family == 3) return "重击";
        if (family == 4) return "迅捷";
        if (family == 6) return "秘藏";
        return "盾系";
    }

    // Whether the one-time choice of a starting weapon is still to be made: nothing owned or cleared yet.
    public bool StarterOpen(int s) { return gearMasks[s] == 0 && unlockMasks[s] == 0 && clearMasks[s] == 0; }
    public bool SafeToJoin() { return stage == 0 || stage == 1 || stage == 4 || stage == 6 || (stage == 8 && lampLit); }
    public bool SafeToEquip() { return stage == 0 || stage == 1 || stage == 4 || stage == 6 || (stage == 8 && lampLit); }
    public bool IsCombat() { return stage == 2 || stage == 3 || stage == 7; }

    // Difficulty tables. Health stacks with the player-count scale; drops are per source and per run.
    public float EnemyHealthScale() { if (difficulty == 0) return 0.8f; return difficulty == 2 ? 1.45f : 1f; }
    public float DamageScale() { if (difficulty == 0) return 0.65f; return difficulty == 2 ? 1.3f : 1f; }
    public float TelegraphScale() { if (difficulty == 0) return 1.5f; return difficulty == 2 ? 0.85f : 1f; }
    public int EnemyDrop() { return difficulty == 2 ? 2 : 1; }
    public int EliteDrop() { return difficulty == 2 ? 2 : 1; }
    public int BossDrop() { if (difficulty == 0) return 2; return difficulty == 2 ? 8 : 5; }
    public int BossEssenceDrop() { return difficulty == 0 ? 0 : 1; }
    public int BossCrystalDrop() { return difficulty == 2 ? 2 : 0; }
    public string DifficultyName() { return NameOfDifficulty(difficulty); }
    public string NameOfDifficulty(int d)
    {
        if (d == 0) return "简单";
        return d == 2 ? "困难" : "普通";
    }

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
        if (!localPlayer.restored) { localPlayer.LocalNotice("稍等片刻，行囊马上取回。"); return; }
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
        // A quick slot summoned: the weapon in it comes to hand in place of whatever was out.
        else if (action == 13) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestSummon), argument);
        else if (action == 14) localPlayer.BeginRevive(argument);
        // The weapon called to hand, or brought back from wherever it was left.
        else if (action == 15) localPlayer.RecallWeapon();
        else if (action == 17) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestCollectible), requestedChapter == 0 ? chapter : requestedChapter, argument);
        // Loadout argument packs the slot in the hundreds and a weapon id of up to two digits.
        else if (action == 18) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestLoadout), argument / 100, argument % 100);
        else if (action == 19) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestTrait), argument / 10, argument % 10);
        else if (action == 20) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestPing), argument);
        else if (action == 23) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestCraft), argument);
        else if (action == 25) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestDifficulty), argument);
        else if (action == 26) localPlayer.ToggleHints();
        else if (action == 27) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestStarter), argument);
        // The left-hand shield, chosen in the backpack.
        else if (action == 28) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestOffHand), argument);
        // The backpack: argument packs the page in the hundreds and the card's place on it.
        else if (action == 29) localPlayer.BackpackSelect(argument / 100, argument % 100);
        else if (action == 30) NetworkCalling.SendCustomNetworkEvent(this, NetworkEventTarget.Owner, nameof(RequestDismiss));
        // A key of the stele: argument is the digit, 10 to wipe what was cut, 11 to cut it in.
        else if (action == 31) localPlayer.SteleKey(argument);
    }

    // Version 3 added the left-hand shield; version 4 adds whether the hidden staff was redeemed; version 5 adds the
    // traveller's experience. Version 1, 2, 3 and 4 records are still accepted, and start with the round shield, no
    // staff and no experience.
    private int[] ReadRecord(string record)
    {
        if (record == null || record.Length > 600) return null;
        string[] parts = record.Split(new char[] { '|' });
        int count = parts.Length;
        if (count != 26 && count != 28 && count != 29 && count != 30 && count != 31) return null;
        int[] values = new int[31];
        for (int i = 0; i < count; i++)
        {
            int parsed;
            if (!int.TryParse(parts[i], out parsed) || parsed < 0 || parsed > 999999) return null;
            values[i] = parsed;
        }
        if (count == 26) { if (values[0] != 1) return null; }
        else if (count == 28) { if (values[0] != 2) return null; }
        else if (count == 29) { if (values[0] != 3) return null; }
        else if (count == 30) { if (values[0] != 4) return null; }
        else if (values[0] != 5) return null;
        if (values[1] > 127 || values[2] > 127 || values[3] > 127 || values[4] > 127 || values[5] > 16383 || values[6] > 127 || values[7] > 21) return null;
        if (values[26] > 4095) return null;
        if ((values[3] & ~values[2]) != 0) return null;
        for (int i = 9; i < 12; i++) if (!OwnedInRecord(values, values[i])) return null;
        for (int i = 19; i < 26; i++) if (values[i] > 511) return null;
        if (count >= 29)
        {
            if (!OwnedOffHand(values, values[28])) return null;
        }
        else values[28] = RoundShield;
        if (count == 30)
        {
            if (values[29] > 1) return null;
        }
        if (count == 31)
        {
            if (values[29] > 1) return null;
        }
        else values[30] = 0;
        return values;
    }

    private bool OwnedOffHand(int[] values, int item)
    {
        if (item == 0 || item == RoundShield) return true;
        return IsShield(item) && (values[26] & (1 << (item - 8))) != 0;
    }

    private bool OwnedInRecord(int[] values, int w)
    {
        if (w == 0) return true;
        if (w == Staff) return values[29] != 0;
        if (w >= 1 && w <= 7) return (values[2] & (1 << (w - 1))) != 0;
        if (w >= 8 && w <= 19) return (values[26] & (1 << (w - 8))) != 0;
        return false;
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestJoin(string record, int token)
    {
        if (!Networking.IsOwner(gameObject) || !NetworkCalling.InNetworkCall) return;
        VRCPlayerApi caller = NetworkCalling.CallingPlayer;
        if (!Utilities.IsValid(caller) || token <= 0) return;
        int existing = FindSlot(caller.playerId);
        if (existing >= 0) { Dirty(); return; }
        if (!SafeToJoin()) { notice = "队伍正在途中，等他们回到营地或圣所再加入。"; Dirty(); return; }
        int[] values = ReadRecord(record);
        if (values == null) return;
        if (chapter > 0 && Progress(values[1]) < chapter - 1) { notice = "前面的灯还没点亮，这一程暂时进不去。"; Dirty(); return; }
        int s = -1;
        for (int i = 0; i < 4; i++)
            if (rosterIds[i] < 0 || !Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i]))) { s = i; break; }
        if (s < 0) { notice = "队伍已满四人，请在营地等候。"; Dirty(); return; }
        clearMasks[s] = values[1]; unlockMasks[s] = values[2]; refineMasks[s] = values[3];
        traitMasks[s] = values[4]; collectibleMasks[s] = values[5]; giftMasks[s] = values[6];
        savedCheckpoints[s] = values[7]; essence[s] = values[8];
        for (int i = 0; i < 3; i++) weaponSlots[s * 3 + i] = values[9 + i];
        for (int i = 0; i < 7; i++) { materials[s * 7 + i] = values[12 + i]; receipts[s * 7 + i] = values[19 + i]; }
        gearMasks[s] = values[26]; crystals[s] = values[27]; offHands[s] = values[28]; staffOwned[s] = values[29]; xp[s] = values[30];
        redeemSerial[s] = 0; redeemAnswer[s] = 0; redeemAgain[s] = 0; redeemMisses[s] = 0;
        rosterIds[s] = caller.playerId; saveTokens[s] = token; selectedSlots[s] = 0;
        health[s] = MaxHealth(s); focus[s] = MaxFocus(s); potions[s] = 2;
        downUntil[s] = 0; invulnerableUntil[s] = Now() + 3;
        blockUntil[s] = 0; blockStarted[s] = 0; reviveBy[s] = 0; reviveUntil[s] = 0;
        dodgeUntil[s] = 0; dodgeReadyAt[s] = 0;
        lastAttack[s] = 0; lastSkill[s] = 0; requestTimes[s] = 0;
        weaponOut[s] = false; weaponHeld[s] = false; weaponRest[s] = Vector3.zero;
        offHandHeld[s] = false; offHandRest[s] = Vector3.zero;
        if (hostId < 0 || !Utilities.IsValid(VRCPlayerApi.GetPlayerById(hostId))) hostId = caller.playerId;
        if (chapter > 0)
        {
            GrantReceipt(s, encounterMask);
            if (encounterMask != 0) giftMasks[s] |= 1 << (chapter - 1);
            SaveCheckpoint(s);
        }
        notice = caller.displayName + " 加入了队伍。";
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestLeave()
    {
        int s = SenderSlot(); if (s < 0) return;
        if (!SafeToJoin()) { notice = "交战中不能离队，等这一场结束再走。"; Dirty(); return; }
        departedIds[s] = rosterIds[s]; departedTokens[s] = saveTokens[s]; departedRecords[s] = PackSlot(s);
        rosterIds[s] = -1; health[s] = 0; saveTokens[s] = 0; ringReturnAt[s] = 0; dodgeUntil[s] = 0; dodgeReadyAt[s] = 0;
        weaponOut[s] = false; weaponHeld[s] = false;
        offHandHeld[s] = false; offHandRest[s] = Vector3.zero;
        if (hostId >= 0 && FindSlot(hostId) < 0) ChooseHost();
        if (PartyCount() == 0) ReturnCamp();
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestChapter(int desired)
    {
        int s = SenderSlot(); if (!HostRequest(s) || stage != 0) return;
        if (desired < 1 || desired > 7 || desired > PartyFloor() + 1) { notice = "前面的灯还没点亮，这一程还去不了。"; Dirty(); return; }
        // Hard is a replay challenge: everyone present must already have cleared the chapter.
        if (difficulty == 2 && desired > PartyFloor()) { notice = "要选困难，全队都得先点亮过这盏灯。"; Dirty(); return; }
        StartChapter(desired, false);
    }

    private void StartChapter(int desired, bool resume)
    {
        chapter = desired; stage = 1; checkpoint = 0; encounterMask = 0; wipes = 0;
        routeSpawned = 0; routeKilled = 0; puzzleMask = 0; puzzleStep = 0;
        puzzleUntil = 0; lampLit = false; wardUntil = 0; guardUntil = 0;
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
            Rest(i); SaveCheckpoint(i); WeaponsRecalled(i);
        }
        travelRevision++; notice = "已抵达" + ChapterName(desired) + "。"; Dirty();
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
            notice = "清理道路上的守卫。"; Dirty();
        }
        else if (stage == 4) ContinueToMechanism();
        else if (stage == 6)
        {
            encounterPlayers = Mathf.Max(1, PartyCount());
            for (int i = 0; i < 4; i++) { bossRosterIds[i] = rosterIds[i]; if (rosterIds[i] >= 0) Rest(i); }
            stage = 7; wardUntil = 0; guardUntil = 0;
            if (combat != null) combat.BeginBoss();
            notice = "守护者苏醒。"; Dirty();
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
                for (int s = 0; s < 4; s++)
                    if (rosterIds[s] >= 0) CreditKill(s, 1 << ordinal);
                routeKilled++;
            }
            // Hollow copies are not counted: a wave is over when its last creature is down, and the copies go with it.
            bool any = false;
            for (int i = 0; i < 6; i++) if (enemyActive[i] && enemyKinds[i] != 6) any = true;
            if (!any)
            {
                for (int i = 0; i < 6; i++) if (enemyKinds[i] == 6) enemyActive[i] = false;
                if (routeKilled < 8) { if (combat != null) combat.SpawnWave(); }
                else { stage = 3; if (combat != null) combat.SpawnElite(); notice = "击败精英。"; Dirty(); }
            }
        }
        else if (stage == 3)
        {
            encounterMask |= 256;
            for (int s = 0; s < 4; s++) if (rosterIds[s] >= 0) CreditKill(s, 256);
            checkpoint = 1; stage = 4; ReachCheckpoint();
            notice = "前往锻台。";
        }
        else if (stage == 7 && index == 6)
        {
            StopEnemies(); stage = 8; lampLit = false;
            // The guardian's fall is worth 120 to a traveller whose chapter this is to win, and 60 after; to those who
            // were in at its beginning and are still here, as the lamp's loot is.
            for (int i = 0; i < 4; i++)
                if (rosterIds[i] >= 0 && bossRosterIds[i] == rosterIds[i] && Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i])))
                    GainXp(i, (clearMasks[i] & (1 << (chapter - 1))) == 0 ? 120 : 60);
            notice = "守护者平静了。修复界灯。";
        }
        Dirty();
    }

    // What the forge says of the way on, once the last of the party has a weapon: on to the next room in most
    // chapters, back along the road in the last, whose mechanism lies over rooms crossed before the forge.
    private static string ForgeDoneWords(int chapter, bool armed)
    {
        if (!armed) return "";
        return chapter == 7 ? "机关在来时的路上，回去触发它。" : "往下一间房走，去触发机关。";
    }

    // Whether every traveller of the party holds the chapter's weapon, forged at its forge: what opens the way
    // from the forge to the mechanism.
    private bool AllForged()
    {
        for (int i = 0; i < 4; i++)
            if (Utilities.IsValid(VRCPlayerApi.GetPlayerById(rosterIds[i])) && !HasWeapon(i, chapter)) return false;
        return true;
    }

    // From the forge to the mechanism: the leader's continue, the way into the mechanism's room, or the first node
    // pressed. Refused, with a word, while someone has not forged the chapter's weapon.
    private bool ContinueToMechanism()
    {
        if (!AllForged()) { notice = "还有人没在锻台锻造本章的武器。"; Dirty(); return false; }
        stage = 5; puzzleStep = 0; puzzleMask = 0; puzzleUntil = 0;
        notice = "带着锻造的武器去触发机关。"; Dirty();
        return true;
    }

    // The guaranteed first credit, paid at kills, checkpoints and late joins. Bits already paid give nothing.
    public void GrantReceipt(int s, int mask)
    {
        if (chapter < 1 || s < 0 || s > 3) return;
        int p = s * 7 + chapter - 1;
        int fresh = mask & ~receipts[p] & 511;
        for (int i = 0; i < 8; i++) if ((fresh & (1 << i)) != 0) materials[p] = Mathf.Min(999999, materials[p] + 2);
        if ((fresh & 256) != 0) essence[s] = Mathf.Min(999999, essence[s] + 3);
        receipts[p] |= fresh;
    }

    // A kill pays the guaranteed reward the first time and the repeat drop of the current difficulty afterwards.
    public void CreditKill(int s, int mask)
    {
        if (chapter < 1 || s < 0 || s > 3) return;
        // Experience, by the kill and not by the first time: every ordinary guard 8, the elite 30.
        GainXp(s, (mask & 256) != 0 ? 30 : 8);
        int p = s * 7 + chapter - 1;
        int fresh = mask & ~receipts[p] & 511;
        if ((mask & 256) != 0) essence[s] = Mathf.Min(999999, essence[s] + ((fresh & 256) != 0 ? 3 : EliteDrop()));
        for (int i = 0; i < 8; i++)
            if ((mask & (1 << i)) != 0) materials[p] = Mathf.Min(999999, materials[p] + ((fresh & (1 << i)) != 0 ? 2 : EnemyDrop()));
        receipts[p] |= mask & 511;
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestForge(int weapon)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip()) return;
        int w = weapon == 0 ? chapter : weapon;
        if (w < 1 || w > 7 || HasWeapon(s, w) || w > Progress(clearMasks[s]) + 1) return;
        int p = s * 7 + w - 1;
        if (materials[p] < 12 || essence[s] < 3) { notice = "材料不够：锻造需要 12 份本章材料和 3 份精粹。"; Dirty(); return; }
        materials[p] -= 12; essence[s] -= 3; unlockMasks[s] |= 1 << (w - 1);
        weaponSlots[s * 3 + selectedSlots[s]] = w;
        // Once the whole party is armed the way on is walked, and no word at the forge's door says so any more:
        // this word does. The last chapter lays its mechanism over the rooms crossed before the forge.
        notice = WeaponName(w) + " 已锻造。" + ForgeDoneWords(chapter, AllForged()); Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestRefine(int weapon)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip()) return;
        int w = weapon == 0 ? chapter : weapon;
        if (w < 1 || w > 7 || !HasWeapon(s, w) || (clearMasks[s] & (1 << (w - 1))) == 0 || (refineMasks[s] & (1 << (w - 1))) != 0) return;
        int p = s * 7 + w - 1;
        if (materials[p] < 8) { notice = "精炼需要 8 份本章材料。"; Dirty(); return; }
        materials[p] -= 8; refineMasks[s] |= 1 << (w - 1);
        notice = WeaponName(w) + " 已精炼。"; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestCraft(int item)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip() || item < 8 || item > 19 || HasWeapon(s, item)) return;
        int tier = CraftTier(item);
        if (tier > Progress(clearMasks[s]) + 1) return;
        int p = s * 7 + tier - 1;
        if (materials[p] < CraftCost(item) || crystals[s] < CraftCrystals(item) || essence[s] < CraftEssence(item))
        {
            notice = "材料不够，还需要 " + CraftCostText(item) + "。"; Dirty(); return;
        }
        materials[p] -= CraftCost(item); crystals[s] -= CraftCrystals(item); essence[s] -= CraftEssence(item);
        gearMasks[s] |= 1 << (item - 8);
        // The new piece goes to the selected slot unless that slot holds a forged weapon; then to the
        // first slot still carrying the traveller sword, and only as a last resort over the selected slot.
        int slot = selectedSlots[s];
        if (weaponSlots[s * 3 + slot] != 0)
            for (int i = 0; i < 3; i++) if (weaponSlots[s * 3 + i] == 0) { slot = i; break; }
        weaponSlots[s * 3 + slot] = item;
        notice = WeaponName(item) + " 已合成，放入快捷位 " + (slot + 1) + "。"; Dirty();
    }

    // A new traveller picks one of three starting weapons, once, before owning or clearing anything.
    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestStarter(int weapon)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip()) return;
        if (weapon != 0 && weapon != 13 && weapon != 14) return;
        if (!StarterOpen(s)) { notice = "起步武器只能选一次。"; Dirty(); return; }
        if (weapon != 0) gearMasks[s] |= 1 << (weapon - 8);
        weaponSlots[s * 3] = weapon; selectedSlots[s] = 0;
        notice = WeaponName(weapon) + " 已入手。"; Dirty();
    }

    public string CraftCostText(int item)
    {
        string text = MaterialName(CraftTier(item)) + " " + CraftCost(item);
        if (CraftEssence(item) > 0) text += " · 精粹 " + CraftEssence(item);
        if (CraftCrystals(item) > 0) text += " · 回响结晶 " + CraftCrystals(item);
        return text;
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

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void RequestDifficulty(int level)
    {
        int s = SenderSlot(); if (!HostRequest(s) || !SafeToEquip() || level < 0 || level > 2) return;
        difficulty = level;
        notice = "难度设为" + DifficultyName() + (level == 2 ? "，守护者会留下回响结晶。" : "。"); Dirty();
    }

    // A quick slot summoned: the weapon in it comes to hand in place of whatever was out. One player keeps one
    // weapon, so this may be done in a fight, unlike changing what the quick slots hold.
    [NetworkCallable(maxEventsPerSecond: 8)]
    public void RequestSummon(int slot)
    {
        int s = SenderSlot(); if (s < 0 || slot < 0 || slot > 2 || health[s] <= 0) return;
        selectedSlots[s] = slot;
        weaponOut[s] = true; weaponHeld[s] = false; weaponRest[s] = Vector3.zero;
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestDismiss()
    {
        int s = SenderSlot(); if (s < 0 || !weaponOut[s]) return;
        weaponOut[s] = false; weaponHeld[s] = false;
        Dirty();
    }

    // Where the summoned weapon floats untended, or that it is back in a hand. Its owner reports it as they take it
    // up and let it go; it shows other players where to look for it, so it is kept near its owner.
    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestWeaponRest(bool held, Vector3 where)
    {
        int s = SenderSlot(); if (s < 0 || !weaponOut[s]) return;
        VRCPlayerApi owner = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        if (!Utilities.IsValid(owner)) return;
        if (!held && Vector3.Distance(where, owner.GetPosition()) > 3.5f) where = owner.GetPosition() + Vector3.up;
        weaponHeld[s] = held;
        if (!held) weaponRest[s] = where;
        Dirty();
    }

    // The same for the left-hand shield: in a hand, or waiting beside its owner. Kept near its owner as the weapon's
    // place is.
    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestOffHandRest(bool held, Vector3 where)
    {
        int s = SenderSlot(); if (s < 0 || !OffHandShown(s)) return;
        VRCPlayerApi owner = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        if (!Utilities.IsValid(owner)) return;
        if (!held && Vector3.Distance(where, owner.GetPosition()) > 3.5f) where = owner.GetPosition() + Vector3.up;
        offHandHeld[s] = held;
        if (!held) offHandRest[s] = where;
        Dirty();
    }

    // What the left hand carries: nothing, the round shield every traveller owns, or a crafted shield.
    [NetworkCallable(maxEventsPerSecond: 5)]
    public void RequestOffHand(int item)
    {
        int s = SenderSlot(); if (s < 0 || !SafeToEquip()) return;
        if (item != 0 && item != RoundShield && !(IsShield(item) && HasWeapon(s, item))) return;
        if (offHands[s] == item) return;
        offHands[s] = item;
        notice = item == 0 ? "左手空出。" : OffHandName(item) + " 装备到左手。";
        Dirty();
    }

    // How far from a thing a requester may stand to press it by a blow: an arm's reach and a little (`near`, as a
    // hand's press always is), or, with a weapon that shoots in hand, as far as its shot presses (SLHPlayer.Struck).
    public float PressReach(int s, float near)
    {
        if (combat == null || s < 0 || s > 3 || !weaponOut[s]) return near;
        int w = EquippedWeapon(s);
        return combat.IsRanged(w) ? Mathf.Min(SLHPlayer.ShotPressReach, combat.WeaponRange(w)) : near;
    }

    [NetworkCallable(maxEventsPerSecond: 8)]
    public void RequestNode(int region, int node)
    {
        int s = SenderSlot(); if (s < 0 || health[s] <= 0 || region != chapter || node < 0 || node > 7) return;
        VRCPlayerApi player = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        if (!Utilities.IsValid(player) || Vector3.Distance(player.GetPosition(), NodePosition(node)) > PressReach(s, 4.5f)) return;
        double now = Now();
        if (now - requestTimes[s] < 0.45) return;
        requestTimes[s] = now;
        if (stage == 7) { if (combat != null) combat.UseBossNode(s, node, now); return; }
        // The way from the forge to the mechanism is walked, not pressed: whoever reaches a node first brings the
        // party on, once every one of them has forged the chapter's weapon. A button at the forge's door used to do
        // it, and in a headset nobody found it (2026-12-23).
        if (stage == 4 && !ContinueToMechanism()) return;
        if (stage != 5) return;
        if (chapter == 3 && puzzleUntil > 0 && now > puzzleUntil)
        { puzzleStep = 0; puzzleMask = 0; puzzleUntil = 0; }
        int expected = ExpectedPuzzleNode();
        if (node != expected)
        {
            if (chapter == 6) { puzzleStep = 0; puzzleMask = 0; notice = ExplicitHints() ? "雷落错了柱子，线路从头再来：左 → 右 → 中。" : "雷落错了柱子，线路从头再来。"; }
            else notice = "这里没有响应。换个节点试试。";
            Dirty(); return;
        }
        int ability = PuzzleAbility(node);
        if (!HasWeapon(s, ability)) { notice = "你身上还没有能触发它的武器。"; Dirty(); return; }
        puzzleMask |= 1 << node; puzzleStep++;
        if (chapter == 3) puzzleUntil = now + 20;
        if (puzzleStep >= PuzzleLength())
        {
            checkpoint = 2; stage = 6; puzzleUntil = 0; ReachCheckpoint();
            notice = "近路和圣所已开启。";
        }
        else notice = "机关响应了。";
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
            int p = i * 7 + chapter - 1;
            bool first = (clearMasks[i] & bit) == 0;
            if (first) { clearMasks[i] |= bit; materials[p] = Mathf.Min(999999, materials[p] + 8); GainXp(i, 40); }
            // Every clear pays the guardian's tribute for the current difficulty.
            materials[p] = Mathf.Min(999999, materials[p] + BossDrop());
            essence[i] = Mathf.Min(999999, essence[i] + BossEssenceDrop());
            crystals[i] = Mathf.Min(999999, crystals[i] + BossCrystalDrop());
            savedCheckpoints[i] = 0; Rest(i);
        }
        notice = "界灯重燃。守护者的馈赠：" + MaterialName(chapter) + " ×" + BossDrop()
            + (BossEssenceDrop() > 0 ? " · 精粹 ×" + BossEssenceDrop() : "") + (BossCrystalDrop() > 0 ? " · 回响结晶 ×" + BossCrystalDrop() : "");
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
        chapter = 0; stage = 0; checkpoint = 0; StopEnemies(); wardUntil = 0; guardUntil = 0;
        for (int i = 0; i < 4; i++) if (rosterIds[i] >= 0) { Rest(i); WeaponsRecalled(i); }
        travelRevision++; notice = "余灯驿站。"; Dirty();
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
        // The guard is the left-hand shield when the weapon leaves that hand free; else the weapon itself.
        if (active && GuardQuality(s) == 0) return;
        double now = Now();
        if (active)
        {
            if (blockUntil[s] < now) blockStarted[s] = now;
            blockUntil[s] = now + 0.8;
        }
        else blockUntil[s] = 0;
        Dirty();
    }

    // The traveller who dashed says so, and for a moment no blow lands on them. The moment covers the dash and the
    // trip of the report; the pause is the dash's own, a little shorter so a dash made the instant the traveller's own
    // pause ends is never refused here.
    [NetworkCallable(maxEventsPerSecond: 2)]
    public void RequestDodge()
    {
        int s = SenderSlot(); if (s < 0 || health[s] <= 0) return;
        double now = Now();
        if (now < dodgeReadyAt[s]) return;
        dodgeReadyAt[s] = now + SLHPlayer.DashCooldown - 0.3;
        dodgeUntil[s] = now + SLHPlayer.DashSeconds + 0.15;
        Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 12)]
    public void RequestAttack(int target, bool skill)
    {
        int s = SenderSlot(); if (s < 0 || combat == null || !IsCombat() || health[s] <= 0) return;
        combat.PlayerAttack(s, target, skill, Now());
    }

    [NetworkCallable(maxEventsPerSecond: 8)]
    public void RequestRevive(int target)
    {
        int s = SenderSlot(); if (s < 0 || target < 0 || target > 3 || target == s || health[s] <= 0 || health[target] > 0) return;
        double now = Now();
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
        double now = Now();
        if (health[s] > 0 && invulnerableUntil[s] <= now)
        {
            health[s] = Mathf.Max(0, health[s] - 10);
            if (health[s] <= 0) downUntil[s] = now + 20;
        }
        invulnerableUntil[s] = now + 2;
        recoverySerials[s]++; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 4)]
    public void RequestCollectible(int region, int index)
    {
        int s = SenderSlot(); if (s < 0 || region != chapter || region < 1 || region > 7 || index < 0 || index > 1) return;
        int required = 0;
        if (index == 1) { if (region == 1) required = 4; else if (region == 3) required = 5; else if (region == 5) required = 6; else required = Mathf.Min(7, region + 1); }
        if (!HasWeapon(s, required)) { notice = "这处回响还锁着，需要 " + WeaponName(required) + " 才能打开。"; Dirty(); return; }
        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        if (!Utilities.IsValid(p) || Vector3.Distance(p.GetPosition(), PuzzleNodePosition(6 + index)) > PressReach(s, 5)) return;
        collectibleMasks[s] |= 1 << ((region - 1) * 2 + index);
        notice = "守灯手记已记录。"; Dirty();
    }

    [NetworkCallable(maxEventsPerSecond: 5)]
    public void RequestPing(int kind)
    {
        int s = SenderSlot(); if (s < 0 || kind < 0 || kind > 3) return;
        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(rosterIds[s]); if (!Utilities.IsValid(p)) return;
        pingKind = kind; pingPlayer = rosterIds[s]; pingPosition = p.GetPosition();
        pingUntil = Now() + 5; Dirty();
    }

    // The stele's code, which is nowhere written as itself: its two halves are put together only here. This hides it
    // from anyone who only reads the world's text; it is no lock against someone who takes the bundle apart.
    private int SteleCode() { return 289036 ^ 513243; }

    // A code cut into the stele. One attempt every four seconds, and five wrong ones in a row close it for a minute:
    // six digits cannot be found by trying them at that pace. The answer is left for the stele to show; the staff
    // itself goes only to the one who cut the code, and is saved with their record.
    [NetworkCallable(maxEventsPerSecond: 1)]
    public void RequestRedeem(int code)
    {
        int s = SenderSlot(); if (s < 0 || code < 0 || code > 999999) return;
        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(rosterIds[s]);
        if (!Utilities.IsValid(p) || Vector3.Distance(p.GetPosition(), steleAt) > 6f) return;
        double now = Now();
        if (now < redeemAgain[s]) return;
        redeemAgain[s] = now + 4;
        int answer = 1;
        if (staffOwned[s] != 0) answer = 2;
        else if (code == SteleCode()) { staffOwned[s] = 1; answer = 3; redeemMisses[s] = 0; }
        else
        {
            redeemMisses[s]++;
            if (redeemMisses[s] >= 5) { redeemAgain[s] = now + 60; redeemMisses[s] = 0; }
        }
        redeemAnswer[s] = answer; redeemSerial[s]++;
        Dirty();
    }

    // Guard value of an item on its own: 0 cannot block, 1 a blade catch, 2 a shield, 3 a heavy shield. A one-handed
    // sword catches blows with its blade; the shield it may carry in the left hand has a value of its own.
    public int BlockQuality(int w)
    {
        if (w == RoundShield || w == 18 || w == 19) return 2;
        if (w == 9 || w == 13 || w == 14) return 0;
        if (w == 10 || w == 11 || w == 12 || w == 17) return 3;
        return 1;
    }

    public void Hurt(int s, float amount, Vector3 origin, int attacker)
    {
        if (!Networking.IsOwner(gameObject) || s < 0 || s > 3 || health[s] <= 0) return;
        double now = Now();
        if (now < invulnerableUntil[s]) return;
        // A dodge in progress: the blow passes the traveller by.
        if (now < dodgeUntil[s]) { dodgeStops[s]++; Dirty(); return; }
        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(rosterIds[s]); if (!Utilities.IsValid(p)) return;
        // 坚韧: each point takes three percent off the blow.
        float damage = amount * DamageScale() * (1f - 0.03f * Attr(s));
        // The guard is the left-hand shield when there is one, else the weapon itself.
        int guard = GuardItem(s);
        // Floating shields stop one hit each, from any direction.
        if (guard == 12 && shieldCharges[s] > 0)
        {
            shieldCharges[s]--; invulnerableUntil[s] = now + 0.4; guardStops[s]++;
            notice = "浮盾挡下一击。"; Dirty(); return;
        }
        Vector3 toSource = origin - p.GetPosition(); toSource.y = 0;
        Vector3 facing = p.GetRotation() * Vector3.forward;
        int quality = BlockQuality(guard);
        // The tower shield wall covers every direction; other guards need the player to face the blow.
        bool turned = guard == 17 || toSource.sqrMagnitude < 0.1f || Vector3.Dot(facing, toSource.normalized) > 0.1f;
        if (blockUntil[s] > now && quality > 0 && turned)
        {
            // The blow was guarded: a creature that shows its belly to whoever stands its blow is told of it.
            if (combat != null) combat.Blocked(attacker, now);
            bool perfect = now - blockStarted[s] <= 0.3f || counterUntil[s] > now;
            if (perfect)
            {
                damage = 0;
                if (attacker >= 0 && combat != null) combat.AddPosture(attacker, guard == 18 ? 58f : 28f, now);
                if ((refineMasks[s] & 1) != 0 && (traitMasks[s] & 1) != 0) focus[s] = Mathf.Min(MaxFocus(s), focus[s] + 12);
            }
            else damage *= quality == 3 ? 0.12f : quality == 2 ? 0.3f : 0.55f;
            guardStops[s]++;
        }
        if (barrierUntil[s] > now) damage *= 0.25f;
        if (wardUntil > now && (wardUsedMask & (1 << s)) == 0 && Vector3.Distance(p.GetPosition(), wardCenter) < 4.5f)
        { damage *= 0.5f; wardUsedMask |= 1 << s; }
        if (guardUntil > now && Vector3.Distance(p.GetPosition(), guardCentre) < 5f) damage *= 0.5f;
        health[s] = Mathf.Max(0f, health[s] - damage);
        if (damage > 0) invulnerableUntil[s] = now + 0.45;
        if (health[s] <= 0) { downUntil[s] = now + 20; blockUntil[s] = 0; notice = "有队友倒下了，靠近把他扶起。"; }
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
                // 专精: five of focus and six percent of its return a point.
                if (focus[s] < MaxFocus(s) && now - lastSkill[s] > 2) { focus[s] = Mathf.Min(MaxFocus(s), focus[s] + dt * 10 * (1f + 0.06f * Attr(s))); dirty = true; }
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
                    notice = "救援成功。"; Dirty();
                }
            }
        }
        if (IsCombat() && (!alive || !any)) RestartCheckpoint();
    }

    public void RestartCheckpoint()
    {
        if (!Networking.IsOwner(gameObject)) return;
        StopEnemies(); wardUntil = 0; guardUntil = 0;
        stage = checkpoint == 2 ? 6 : checkpoint == 1 ? 4 : 1;
        routeSpawned = 0; routeKilled = 0;
        for (int i = 0; i < 4; i++) if (rosterIds[i] >= 0) { Rest(i); WeaponsRecalled(i); }
        travelRevision++;
        // Repeated wipes relax the hints for the whole party.
        wipes++;
        notice = "全队倒下了，回到上一个休息处。拿到的东西都还在。"; Dirty();
    }

    private void ReachCheckpoint()
    {
        for (int i = 0; i < 4; i++)
        {
            if (rosterIds[i] < 0) continue;
            GrantReceipt(i, encounterMask); Rest(i); SaveCheckpoint(i); WeaponsRecalled(i);
        }
        travelRevision++; Dirty();
    }
    // Everyone has just been moved: a summoned weapon stays summoned but floats in front of its owner again, not
    // where it was left in the room they have left.
    private void WeaponsRecalled(int s)
    {
        weaponHeld[s] = false; weaponRest[s] = Vector3.zero;
        offHandHeld[s] = false; offHandRest[s] = Vector3.zero;
    }
    private void SaveCheckpoint(int s) { if (chapter > 0) savedCheckpoints[s] = (chapter - 1) * 3 + checkpoint + 1; }
    public void Rest(int s)
    {
        health[s] = MaxHealth(s); focus[s] = MaxFocus(s); potions[s] = 2; shieldCharges[s] = 3;
        downUntil[s] = 0; reviveBy[s] = 0; blockUntil[s] = 0;
        dodgeUntil[s] = 0; dodgeReadyAt[s] = 0;
        invulnerableUntil[s] = Now() + 3;
        ringReturnAt[s] = 0; barrierUntil[s] = 0; counterUntil[s] = 0; comboCount[s] = 0; comboTarget[s] = -1;
    }
    public void StopEnemies()
    {
        for (int i = 0; i < 7; i++)
        {
            enemyActive[i] = false; enemyShapes[i] = 0; enemyCastEnds[i] = 0;
            enemyStance[i] = 0; enemyStanceUntil[i] = 0; enemyGhostOf[i] = -1; enemyLane[i] = -1; enemyMeasure[i] = 0f; enemyOrder[i] = 0;
        }
        // The ground is cleared with them: a bubble or a flame outlives no encounter.
        for (int h = 0; h < 16; h++) { hazardKind[h] = 0; hazardUntil[h] = 0; hazardOwner[h] = -1; }
        for (int s = 0; s < 4; s++) { ringReturnAt[s] = 0; slowUntil[s] = 0; }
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
        // Version 5: experience follows whether the hidden staff was redeemed, which follows the left-hand shield.
        string record = "5|" + clearMasks[s] + "|" + unlockMasks[s] + "|" + refineMasks[s] + "|" + traitMasks[s] + "|" + collectibleMasks[s] + "|" + giftMasks[s] + "|" + savedCheckpoints[s] + "|" + essence[s];
        for (int i = 0; i < 3; i++) record += "|" + weaponSlots[s * 3 + i];
        for (int i = 0; i < 7; i++) record += "|" + materials[s * 7 + i];
        for (int i = 0; i < 7; i++) record += "|" + receipts[s * 7 + i];
        return record + "|" + gearMasks[s] + "|" + crystals[s] + "|" + offHands[s] + "|" + staffOwned[s] + "|" + xp[s];
    }

    public string ChapterName(int c)
    {
        if (c == 1) return "苔铃林庭"; if (c == 2) return "风蚀石峡"; if (c == 3) return "沉潮回廊";
        if (c == 4) return "赤炉铸城"; if (c == 5) return "镜月行馆"; if (c == 6) return "雷冠高塔";
        if (c == 7) return "归灯圣所"; return "余灯驿站";
    }
    public string BossName(int c)
    {
        if (c == 1) return "缠根鹿王"; if (c == 2) return "裂翼石鹫"; if (c == 3) return "深铃水母";
        if (c == 4) return "废炉巨匠"; if (c == 5) return "无面舞者"; if (c == 6) return "断翼雷使";
        return "最后的守灯人";
    }
    public string WeaponName(int w)
    {
        if (w == 1) return "芽纹剑"; if (w == 2) return "回风环"; if (w == 3) return "潮汐杖";
        if (w == 4) return "炉心锤"; if (w == 5) return "照影弓"; if (w == 6) return "雷索枪";
        if (w == 7) return "归火灯";
        if (w == 8) return "守誓大剑"; if (w == 9) return "裂岳大剑"; if (w == 10) return "冲撞盾";
        if (w == 11) return "双子盾"; if (w == 12) return "浮游三盾"; if (w == 13) return "猎弓";
        if (w == 14) return "双刃"; if (w == 15) return "战斧"; if (w == 16) return "投枪";
        if (w == 17) return "塔盾"; if (w == 18) return "刺盾"; if (w == 19) return "链盾";
        if (w == Staff) return "爆裂法杖";
        return "旅者剑";
    }
    // How a shield behaves in the left hand, for the shield rack.
    public string OffHandNote(int item)
    {
        if (item == 0) return "左手空着。\n单手武器都可以配一面盾。";
        if (item == RoundShield) return "旅者的圆盾。\n格挡时减伤七成。";
        if (item == 10) return "重盾。\n格挡时减伤近九成。";
        if (item == 11) return "重盾。\n格挡时减伤近九成。";
        if (item == 12) return "休息后带三面浮盾，\n各挡一击，不分方向。";
        if (item == 17) return "重盾。\n任何方向的攻击都挡得住。";
        if (item == 18) return "完美格挡时\n反过来削敌人的架势。";
        return "轻盾。\n格挡时减伤七成。";
    }
    // One line on how a weapon handles, for the loadout and crafting menus.
    public string WeaponNote(int w)
    {
        if (w == 0) return "单手 · 可配盾";
        if (w == 8) return "重击 · 可用剑身格挡";
        if (w == 9) return "重击 · 伤害更高 · 不能格挡";
        if (w == 10) return "盾攻 · 最快打破架势";
        if (w == 11) return "盾盾 · 格挡最强 · 技能为队友张开盾墙";
        if (w == 12) return "多盾 · 三面浮盾各挡一击";
        if (w == 13) return "远程 · 不能格挡";
        if (w == 14) return "迅捷 · 不能格挡 · 连击削架势";
        if (w == 15) return "重击 · 破甲 · 可配盾";
        if (w == 16) return "远程 · 贯穿一线 · 可配盾";
        if (w == 17) return "塔盾 · 任何方向都能格挡";
        if (w == 18) return "盾攻 · 完美格挡反削架势";
        if (w == 19) return "盾攻 · 掷出后回手";
        if (w == Staff) return "远程 · 爆裂魔法：落点六米内巨额伤害，冷却 10 秒";
        return FamilyName(WeaponFamily(w)) + " · " + (BlockQuality(w) == 0 ? "不能格挡" : OffHandAllowed(w) ? "可配盾" : "可格挡");
    }
    public string MaterialName(int c)
    {
        if (c == 1) return "青藤纤维"; if (c == 2) return "风纹石屑"; if (c == 3) return "凝潮珠";
        if (c == 4) return "熔芯铁片"; if (c == 5) return "镜银碎片"; if (c == 6) return "雷纹晶片";
        return "星烬碎片";
    }

    // ---------------------------------------------------------------- hints and objectives

    // Riddles by default; explicit wording on request, or for the whole party after two wipes in the same run.
    public bool ExplicitHints()
    {
        if (localPlayer != null && localPlayer.explicitHints) return true;
        return wipes >= 2;
    }

    public string ChapterRiddle(int c)
    {
        if (c == 1) return "藤蔓缠门，先断其结。";
        if (c == 2) return "风起之处，闸门自闭。";
        if (c == 3) return "潮水退去，路才浮出来。";
        if (c == 4) return "先让它冷，再把它敲裂。";
        if (c == 5) return "镜里的月，不是月。";
        if (c == 6) return "雷走三柱，中间那根留到最后。";
        if (c == 7) return "六盏灯乱了序，黑暗里要点灯。";
        return "灯灭了，归途就断了。";
    }
    private string ChapterTeaching(int c)
    {
        if (c == 1) return "快剑 · 斩断藤结";
        if (c == 2) return "飞环 · 关闭风闸、触发远处机关";
        if (c == 3) return "法杖 · 冻结水面、减速";
        if (c == 4) return "重锤 · 蓄力破甲";
        if (c == 5) return "长弓 · 标记弱点、辨认幻象";
        if (c == 6) return "长枪 · 连锁导电";
        return "提灯 · 护盾与显形";
    }

    public string PuzzleRiddle(int c)
    {
        if (c == 1) return "藤结有粗有细。\n先断细的，再断粗的。";
        if (c == 2) return "风闸先落；\n顺风去，逆风归。";
        if (c == 3) return "它吸水时只有一次机会：\n暗流先冻，明流后凝。";
        if (c == 4) return "先用潮息降温，\n再用重锤破壳。";
        if (c == 5) return "真月先照，镜门再开，末了仍归真月。\n断环莫碰。";
        if (c == 6) return "雷先击左柱，再走右柱，最后归中。";
        return "六盏回响，依灯序而行。";
    }
    public string PuzzleTeaching(int c)
    {
        if (c == 1) return "按 一 → 二 的顺序切断藤结。";
        if (c == 2) return "风闸 一 → 去程开关 二 → 回程开关 三。";
        if (c == 3) return "20 秒内先冻结水道 一，再冻结水道 二。";
        if (c == 4) return "先用潮汐杖给节点 一 降温，\n再用炉心锤敲裂节点 二。";
        if (c == 5) return "实心月纹 一 → 镜门 四\n→ 实心月纹 三；断环是假身。";
        if (c == 6) return "左柱 → 右柱 → 中柱。";
        return "依次点亮 一、二、三、四、五、六。";
    }
    public string BossRiddle(int c)
    {
        if (c == 1) return "断其所恋，诱其怒奔，\n让它自己撞上断根。";
        if (c == 2) return "闭其风路，\n它便飞不起来。";
        if (c == 3) return "趁它吸水，\n冻住两条水脉。";
        if (c == 4) return "先冷，后裂；\n两面皆开，胸核自现。";
        if (c == 5) return "完整的环才是它。\n两次认出真身。";
        if (c == 6) return "借雷充柱，\n三柱齐鸣。";
        if (c == 7) return "先守，后应六灯；\n黑暗中点灯。";
        return "";
    }
    public string BossTeaching(int c)
    {
        if (c == 1) return "切断三处藤结，再站到粗根另一侧，引它直线冲撞。";
        if (c == 2) return "拉下三处风闸；石鹫落到关着闸的栖点就会跌落。";
        if (c == 3) return "抽水蓄能的 12 秒内，冻结任意两道水流。";
        if (c == 4) return "冷却口 一 降温，矿渣壳 二 破左；\n冷却口 三 降温，矿渣壳 四 破右。";
        if (c == 5) return "依次踩下两处实心环印；断环是假身，别碰。";
        if (c == 6) return "引落雷击中三根避雷柱，或用雷索枪为它们充能。";
        return "先靠格挡撑住，依次点亮回响对 一二、三四、五六；\n熄灯后 8 秒内按 一 → 二 → 三 点亮安全灯，\n再站到亮着的灯旁。";
    }

    // Kind: 0 camp main, 1 portal teaser, 2 arrival, 3 forge costs, 4 puzzle, 5 sanctuary, 6 boss, 7 training,
    // 8 party rules, 9 difficulty, 11 shortcut, 12 secret, 13 loadout, 15 starter, 17 the collectible that waits for a
    // later weapon. Kind 13 stands on no board in the camp: it closes the weapons page of the backpack. The crafting,
    // refinement and left-hand boards (10, 14, 18) are gone with the camp's menus; their pages write their own lines.
    public string Hint(int kind, int c, int local)
    {
        bool explicitText = ExplicitHints();
        // Plain wording still reads as the camp's own voice: no tables, key names or builder's terms.
        if (kind == 0) return explicitText ? "先加入队伍，再由领队选一盏灯出发。\n最多四人同行。" : "七盏灯灭了，归途就断了七截。\n执灯的人，先在这里聚齐。";
        if (kind == 1) return explicitText ? "本章武器：" + WeaponName(c) + "\n" + ChapterTeaching(c) : ChapterRiddle(c);
        if (kind == 2) return explicitText ? "清理道路 → 精英 → 锻造 → 机关\n→ 圣所 → 守护者 → 点亮界灯\n本章武器：" + WeaponName(c) : ChapterRiddle(c) + "\n路上有东西拦着。";
        if (kind == 3)
        {
            // What each source leaves behind; the per-kill amount depends on the difficulty, so it is not spelled out.
            string costs = "路上的守卫会留下材料，精英留下精粹。\n锻造要 12 份材料和 3 份精粹；\n点亮本章的灯后，8 份材料可精炼武器。";
            if (local >= 0) costs += "\n你带着 " + MaterialName(c) + " " + materials[local * 7 + Mathf.Max(1, c) - 1] + " 份 · 精粹 " + essence[local];
            return costs;
        }
        if (kind == 4) return explicitText ? PuzzleTeaching(c) : PuzzleRiddle(c);
        if (kind == 5) return explicitText ? "生命、专注和药水都已补满，\n可以换装备与特性。\n挑战开始后，队伍成员不再变动。" : "歇口气。\n这里的火不烧人。";
        if (kind == 6) return explicitText ? BossTeaching(c) : BossRiddle(c);
        if (kind == 7) return explicitText ? "长条是直线冲撞，扇形是横扫，环形是范围重击。\n看清地上的纹路：侧移、后退，或走进缺口。" : "地上的纹路\n在告诉你往哪躲。";
        if (kind == 8) return explicitText ? "队伍能走多远，由走得最慢的人决定。\n交战中不能入队，要等到下一个休息处。" : "走得最慢的人，\n决定大家能走多远。";
        if (kind == 9) return explicitText ? "简单、普通、困难，由领队决定。\n越难，守护者留下的馈赠越丰厚。" : "灯火越险，回响越沉。";
        if (kind == 11) return explicitText ? "修好机关，就能在锻台\n与圣所之间往返。" : "修好机关，近路自开。";
        if (kind == 12) return "支路藏着秘藏，\n不影响归途。";
        if (kind == 17)
        {
            int required = 0;
            if (c == 1) required = 4; else if (c == 3) required = 5; else if (c == 5) required = 6; else required = Mathf.Min(7, c + 1);
            return explicitText ? "回响还锁着，需要\n" + WeaponName(required) + " 才能打开。" : "上了锁的回响。\n需要一件更晚才到手的武器。";
        }
        // The closing line of the backpack's weapons page: three quick slots, and a card puts its weapon into the one in use.
        if (kind == 13) return explicitText ? "快捷位放三把，随时召唤。\n点武器：放进当前快捷位。" : "三件随身，招之即来。\n点一件，它就浮到面前。";
        if (kind == 15) return "剑与盾稳妥，双刃凶险，长弓遥远。\n只能选一次。";
        return "";
    }

    // What the pack's hints page says of a kind: the same words as the note, except the forge's, which the page holds
    // in three lines with the reader's own stock at the end.
    public string HintPage(int kind, int c, int local)
    {
        if (kind != 3) return Hint(kind, c, local);
        string lines = "路上的守卫留下材料，精英留下精粹。\n锻造 12 材料 · 3 精粹；点灯后 8 材料可精炼。";
        if (local >= 0 && c >= 1 && c <= 7) lines += "\n你带着 " + MaterialName(c) + " " + materials[local * 7 + c - 1] + " 份 · 精粹 " + essence[local];
        return lines;
    }

    // What the words over a node say. Riddle wording names only what can be seen, after the mark of a thing to
    // press; plain wording drops the mark and adds the order.
    public string NodeCaption(int c, int node, bool boss, bool plain)
    {
        if (c < 1 || c > 7) return "»";
        string mark = plain ? "" : "» ";
        if (boss)
        {
            string[] order = { "一", "二", "三", "四", "五", "六", "七", "八" };
            if (c == 1 && node < 3) return plain ? "种床 " + order[node] : mark + "种床藤结";
            if (c == 2)
            {
                if (node < 3) return plain ? "风闸 " + order[node] : mark + "风闸";
                if (node >= 4 && node <= 6) return plain ? "栖点 " + order[node - 4] : mark + "栖点";
            }
            if (c == 3 && node < 3) return plain ? "水流 " + order[node] : mark + "水流";
            if (c == 4 && node < 4)
            {
                bool cooling = node % 2 == 0, left = node < 2;
                if (plain) return (cooling ? "冷却口 " : "矿渣壳 ") + order[node];
                return mark + (left ? "左" : "右") + (cooling ? "冷却口" : "矿渣壳");
            }
            if (c == 5 && node < 3) return plain ? "环印 " + order[node] : mark + "环印";
            if (c == 6 && node < 3) return mark + "避雷柱 · " + "左中右".Substring(node, 1);
            if (c == 7)
            {
                if (node < 6) return plain ? "灯序 " + order[node] + " · " + EchoName(node) : mark + "回响 · " + EchoName(node);
                if (node < 8) return plain ? "安全灯 " + order[node - 6] : mark + "安全灯";
            }
            return plain ? "印记 " + (node + 1) : mark + "印记";
        }
        if (c == 1) return node > 1 ? Spare(plain, node) : plain ? (node == 0 ? "藤结 一 · 细" : "藤结 二 · 粗") : mark + (node == 0 ? "细藤结" : "粗藤结");
        if (c == 2)
        {
            if (node == 0) return plain ? "风闸 一" : mark + "风闸";
            if (node == 1) return plain ? "开关 二 · 去程" : mark + "去程印记";
            if (node == 2) return plain ? "开关 三 · 回程" : mark + "回程印记";
            return Spare(plain, node);
        }
        if (c == 3) return node > 1 ? Spare(plain, node) : plain ? (node == 0 ? "水道 一 · 暗流" : "水道 二 · 明流") : mark + (node == 0 ? "暗流" : "明流");
        if (c == 4) return node > 1 ? Spare(plain, node) : plain ? (node == 0 ? "冷却口 一" : "矿渣壳 二") : mark + (node == 0 ? "冷却口" : "矿渣壳");
        if (c == 5)
        {
            if (node == 3) return plain ? "镜门 四" : mark + "镜门";
            if (node == 1) return plain ? "断环 · 假身" : mark + "断环";
            if (node > 3) return Spare(plain, node);
            return plain ? (node == 0 ? "月纹 一 · 实心" : "月纹 三 · 实心") : mark + "实心月纹";
        }
        if (c == 6) return node < 3 ? mark + "避雷柱 · " + "左中右".Substring(node, 1) : Spare(plain, node);
        return node < 6 ? plain ? "灯序 " + "一二三四五六".Substring(node, 1) + " · " + EchoName(node) : mark + "回响 · " + EchoName(node) : Spare(plain, node);
    }

    // A node the chapter's mechanism does not use: a plain seal, which says so only in plain wording.
    private string Spare(bool plain, int node)
    {
        return plain ? "印记 " + (node + 1) + " · 无关" : "» 印记";
    }

    private string EchoName(int node)
    {
        if (node == 0) return "林"; if (node == 1) return "风"; if (node == 2) return "潮";
        if (node == 3) return "炉"; if (node == 4) return "镜"; return "雷";
    }

    public string Objective()
    {
        if (stage == 0) return "营地 · 入队、选关";
        if (stage == 1) return "入口 · 等领队出发";
        if (stage == 2) return "清理道路 " + routeKilled + "/8";
        if (stage == 3) return "击败精英";
        if (stage == 4) return AllForged() ? "锻台 · 都已锻造，去触发机关" : "锻台 · 锻造" + WeaponName(chapter);
        if (stage == 5) return "机关 " + puzzleStep + "/" + PuzzleLength();
        if (stage == 6) return "圣所 · 准备后挑战守护者";
        if (stage == 7) return "守护者 · " + BossName(chapter);
        if (!lampLit) return "修复界灯";
        return "回到营地";
    }
}
