using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.Persistence;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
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
    public Text slotText;
    public Text lootText;
    public Image healthFill;
    public Image focusFill;
    // The gold bar that fills again while the dash recovers; full means the next dash is ready.
    public Image dashFill;
    // The experience towards the next level, a thin gold rule under the focus row of the HUD; and the sound of a level won.
    public Image xpFill;
    public AudioClip soundLevel;
    // The dark plate with the bars. It only shows once the player has joined; before that the camp menus stay unobstructed.
    public GameObject hudPlate;
    public Transform hudRoot;
    public SLHWeapon weapon;
    // The floating backpack panel.
    public SLHBackpack backpack;
    // The signatures of skills, drawn for everyone from what the authority records.
    public SLHCombatFX combatFX;
    // The local player's shield: a pickup for the left hand, as the weapon is for the right.
    public SLHShield shield;
    // The shield ids behind the shield models, in order.
    public int[] offHandItems = new int[7] { 20, 10, 11, 12, 17, 18, 19 };
    // The same shield on each remote player's left hand.
    public Transform[] remoteOffHandRoots = new Transform[4];
    public GameObject[] remoteOffHandModels = new GameObject[28];
    // The HUD line naming the weapon in hand and what the left hand carries.
    public Text weaponText;
    // Local feedback: one plain audio source for the player's own sounds.
    public AudioSource feedbackAudio;
    public AudioClip soundSwing, soundHit, soundSkill, soundBlock, soundHurt, soundDown, soundPickup, soundCollect, soundClick, soundLamp, soundDash;
    public Transform[] remoteWeaponRoots = new Transform[4];
    // Four remote slots, one model for every weapon id each (the round shield's id among them, empty).
    public GameObject[] remoteWeaponModels = new GameObject[88];
    // The stele in the camp's far corner, with its keypad; the only way to the hidden staff.
    public SLHRedeemStele stele;
    // Riddles by default; the paper bird in camp switches this player to explicit wording.
    public bool explicitHints;
    public bool restored;
    public bool storageError;
    public bool accepted;
    public int localSlot = -1;
    public string saveKey = "slh.v1.record";
    public bool followHead = true;
    // Teammates' plates: one for each party slot, over the head of the player who sits in it, for this player's eye
    // alone (SLHPlayer.UpdatePartyPlates). Name, a life bar with its numbers, and one word for what ails them or for
    // what they hold. On desktop the HUD's own line names the party too; in VR these plates are the only word of them.
    public Transform[] partyPlates = new Transform[4];
    public Text[] partyNames = new Text[4];
    public Text[] partyStates = new Text[4];
    public Image[] partyHealthFills = new Image[4];
    public Text[] partyHealthTexts = new Text[4];
    // The plates were built in millimetres, at this scale; they keep that size up to partyPlateNear from the reader and
    // grow with the distance after that, to partyPlateMax times, so that their numbers take up much the same of the
    // view at nine metres as at three. A plate stands this far above a teammate's eyes, and is shown no further than
    // partyPlateRange. Public, to be tuned where no test can see them.
    public const float PartyPlateUnit = .001f;
    // A name is cut to this many characters of the plate's own size, which is the width of its line (eleven), so that
    // it never runs under the word of state at the line's end.
    public const float PartyPlateName = 11f;
    public float partyPlateUp = .36f, partyPlateRange = 40f, partyPlateNear = 3f, partyPlateMax = 3f;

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
    // In VR the guard follows its trigger: held means raised, and it comes back by itself after an attack.
    private bool guardHeld;
    private bool foamed;
    private float guardResume;
    // The right mouse button on desktop as its two reports see it: the event, and the direct read of the mouse in
    // Update. The button is down while either says so; one report never cancels the other.
    private bool guardEventHeld;
    private bool guardMouseHeld;
    private bool guardButtonHeld;
    private int reviveTarget = -1;
    private float reviveEnds;
    private float nextRevive;
    private Vector3 reviveStart;
    private string localMessage = "";
    private float messageUntil;
    // Desktop's held click, read like a controller trigger: a click swings, keeping it down casts.
    private bool clickHeld;
    private float clickStarted;
    private bool clickSkill;
    // When the last press of the left button was taken, so that its two reports are one press.
    private float clickLock;
    // How far the shield is raised, eased toward the guard.
    private float guardRaise;
    // A remote player's last swing, so that others can see desktop players attack too, and the last blow of theirs that
    // loosed a shot.
    private double[] seenRemoteAttacks = new double[4];
    private double[] seenShots = new double[4];
    private float[] remoteSwingUntil = new float[4];
    private int seenWeapon = -1;
    private bool seenOut;
    private float nextRest;
    private float nextOffHandRest;
    private bool offHandReportPending, offHandReportHeld;
    private Vector3 offHandReportWhere;
    private float nextGuardHint;
    private float nextSummonHint;
    private int seenGuardStops;
    private int seenDodges;
    private float seenHealth = -1f;
    // The life bar of a teammate's plate, full and, the brighter, under a third.
    private Color partyLifeFull = new Color(.86f, .27f, .3f), partyLifeLow = new Color(1f, .45f, .4f);
    private int seenLoot = -1;
    private bool seenLamp;
    // The experience as it was last looked at, and for a while after a win, what was won: said on the HUD for 2.5 s.
    private int seenXp = -1;
    private int xpFlash;
    private float xpFlashUntil;
    // A world button reports its use here, so that the same click is not also read as a swing on desktop.
    public float lastInteract;
    private string[] slotNames = { "一", "二", "三" };
    // Pace and dodge. VRChat owns the walk itself, so while the player travels with the party the world only raises
    // their own walk, strafe and run speed, and never below what they chose; it is put back when they leave. A dash
    // is a fifth of a second of velocity along the movement input, backwards when the player stands still, then a
    // pause before the next. The authority is told of it and lets no blow land while it lasts: stepping out of the
    // marked ground is still the dodge, but a blow that arrives meanwhile passes the traveller by.
    public const float WalkPace = 2.7f, RunPace = 5.6f;
    public const float DashSpeed = 14f, DashSeconds = .2f, DashCooldown = 1.5f;
    private bool paceSet;
    private float walkBefore, runBefore, strafeBefore;
    private float dashUntil, dashReadyAt;
    private Vector3 dashDirection = Vector3.zero;
    // The movement sticks as the input events last reported them, one pair per hand.
    private float[] moveX = new float[2];
    private float[] moveY = new float[2];
    // The right stick as the look events last reported it, and when: in VR, pushing it down for two seconds calls
    // the weapon to hand and pushing it up for two seconds opens or closes the backpack. A report comes only when the
    // value changes (VRChat's own ClientSim sends them so, and the client likewise): a stick pushed to its stop and held
    // still says nothing more for as long as it is held, and is not let go. The hold begins when the stick passes the
    // push, is kept while it stays out past a quarter of the way, and is given up when it comes back towards the
    // middle; one push is one deed.
    private float[] lookY = new float[2];
    private float[] lookAt = new float[2];
    private float stickSince = -1f;
    private bool stickDown, stickDone;
    public const float StickHold = 2f, StickPush = 0.7f, StickLoose = 0.25f, StickLost = 8f;

    private void Start()
    {
        token = Random.Range(1, 2000000000);
        if (weapon != null) weapon.player = this;
        record = DefaultRecord();
    }

    // Version 3 added the left-hand shield after the echo crystals; version 4 adds whether the hidden staff was
    // redeemed after that; version 5 the traveller's experience. Every traveller starts with the round shield, without
    // the staff and with no experience.
    public string DefaultRecord()
    {
        string value = "5";
        for (int i = 0; i < 27; i++) value += "|0";
        return value + "|" + SLHGame.RoundShield + "|0|0";
    }

    public bool ValidRecord(string value)
    {
        return ReadRecord(value) != null;
    }

    // Mirrors the authority's reader: 26 fields of version 1, 28 of version 2, 29 of version 3, 30 of version 4 or
    // 31 of version 5, every slotted weapon and the left-hand shield owned.
    private int[] ReadRecord(string value)
    {
        if (value == null || value.Length > 600) return null;
        string[] parts = value.Split(new char[] { '|' });
        int count = parts.Length;
        if (count != 26 && count != 28 && count != 29 && count != 30 && count != 31) return null;
        int[] numbers = new int[31];
        for (int i = 0; i < count; i++)
        {
            int parsed;
            if (!int.TryParse(parts[i], out parsed) || parsed < 0 || parsed > 999999) return null;
            numbers[i] = parsed;
        }
        if (count == 26) { if (numbers[0] != 1) return null; }
        else if (count == 28) { if (numbers[0] != 2) return null; }
        else if (count == 29) { if (numbers[0] != 3) return null; }
        else if (count == 30) { if (numbers[0] != 4) return null; }
        else if (numbers[0] != 5) return null;
        if (numbers[1] > 127 || numbers[2] > 127 || numbers[3] > 127 || numbers[4] > 127 || numbers[5] > 16383 || numbers[6] > 127 || numbers[7] > 21) return null;
        if (numbers[26] > 4095) return null;
        if ((numbers[3] & ~numbers[2]) != 0) return null;
        for (int i = 9; i < 12; i++)
        {
            int w = numbers[i];
            bool owned = w == 0 || (w >= 1 && w <= 7 && (numbers[2] & (1 << (w - 1))) != 0) || (w >= 8 && w <= 19 && (numbers[26] & (1 << (w - 8))) != 0)
                || (w == SLHGame.Staff && count >= 30 && numbers[29] == 1);
            if (!owned) return null;
        }
        for (int i = 19; i < 26; i++) if (numbers[i] > 511) return null;
        if (count >= 29)
        {
            int item = numbers[28];
            bool owned = item == 0 || item == SLHGame.RoundShield
                || ((item == 10 || item == 11 || item == 12 || item == 17 || item == 18 || item == 19) && (numbers[26] & (1 << (item - 8))) != 0);
            if (!owned) return null;
        }
        if (count >= 30 && numbers[29] > 1) return null;
        if (count != 31) numbers[30] = 0;
        return numbers;
    }

    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || !player.isLocal || restored) return;
        string saved;
        bool exists = PlayerData.TryGetString(player, saveKey, out saved);
        if (exists && !ValidRecord(saved))
        {
            storageError = true;
            LocalNotice("行囊无法读取。为保护原有进度，这次不会保存，也暂时不能入队。");
        }
        else
        {
            record = exists ? saved : DefaultRecord();
            lastSaved = record;
            LocalNotice(exists ? "欢迎回来，引灯者。" : "灯已点起。欢迎你，引灯者。");
        }
        restored = true;
        if (token <= 0) token = Random.Range(1, 2000000000);
        nextJoin = 0;
    }

    public void JoinParty()
    {
        wantsJoin = true;
        if (!restored) { LocalNotice("行囊还在取回，稍等片刻。"); return; }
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
                blocking = false; reviveTarget = -1; dashUntil = 0f;
                RestorePace();
                if (weapon != null) weapon.ShowWeapon(0, false);
                if (backpack != null) backpack.Open(false);
                if (shield != null) shield.PutAway();
                offHandReportPending = false;
                seenOut = false; stickSince = -1f; stickDone = false;
                if (game.campSpawn != null) local.TeleportTo(game.campSpawn.position, local.GetRotation());
            }
            return;
        }
        bool justJoined = !accepted;
        accepted = true; localSlot = slot; wantsJoin = false;
        record = game.PackSlot(slot);
        if (justJoined) ApplyPace();
        if (Time.time >= nextSave) FlushSave();
        if (justJoined || seenTravel != game.travelRevision || seenRecovery != game.recoverySerials[slot])
        {
            bool partyTravel = justJoined || seenTravel != game.travelRevision;
            seenTravel = game.travelRevision; seenRecovery = game.recoverySerials[slot];
            if (partyTravel) TeleportToCheckpoint();
            else local.TeleportTo(game.CheckpointPosition(), local.GetRotation());
            blocking = false; reviveTarget = -1;
            // The party has been moved: a summoned weapon comes to float in front of its owner again, and the shield,
            // unless it is in their hand, back to their hip.
            if (weapon != null && game.weaponOut[slot]) weapon.Recall();
            if (shield != null && !shield.IsHeld()) shield.Return();
        }
        // The weapon its owner has summoned, and only while they have: it comes to float in front of them when it
        // arrives, and leaves the world when it is put away or another takes its place.
        bool outNow = game.weaponOut[slot];
        int equipped = game.EquippedWeapon(slot);
        if (seenOut != outNow || seenWeapon != equipped)
        {
            bool arrived = outNow;
            seenOut = outNow; seenWeapon = equipped;
            if (weapon != null) weapon.ShowWeapon(equipped, outNow);
            // The sound of a weapon arriving in front of its owner.
            if (arrived) { Play(soundPickup, .7f); Pulse(VRC_Pickup.PickupHand.Right, .06f, .45f); }
        }
        // Before the one-time choice of a starting weapon, the backpack opens on that choice.
        if (justJoined && backpack != null && game.StarterOpen(slot)) backpack.Open(true);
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

    private void OnDisable() { FlushSave(); RestorePace(); }

    // The party's pace on the local player: their own speeds are kept, and each is raised only where it was lower.
    private void ApplyPace() { ApplyPace(1f); }

    // The same, at a share of the pace: in a bubble's foam a traveller moves at a little over half speed until it wears off.
    private void ApplyPace(float share)
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || !local.isLocal) return;
        if (!paceSet)
        {
            walkBefore = local.GetWalkSpeed(); runBefore = local.GetRunSpeed(); strafeBefore = local.GetStrafeSpeed();
            paceSet = true;
        }
        local.SetWalkSpeed(Mathf.Max(walkBefore, WalkPace) * share);
        local.SetStrafeSpeed(Mathf.Max(strafeBefore, WalkPace) * share);
        local.SetRunSpeed(Mathf.Max(runBefore, RunPace) * share);
    }

    // Foam on the feet, as the authority tells of it: slowed while it lasts, and the party's pace again when it is gone.
    private void SenseSlow()
    {
        if (!accepted || localSlot < 0 || game.slowUntil == null) return;
        bool slowed = game.slowUntil[localSlot] > game.Now();
        if (slowed == foamed) return;
        foamed = slowed;
        RestorePace();
        ApplyPace(slowed ? .55f : 1f);
    }

    private void RestorePace()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!paceSet || !Utilities.IsValid(local) || !local.isLocal) return;
        local.SetWalkSpeed(walkBefore); local.SetStrafeSpeed(strafeBefore); local.SetRunSpeed(runBefore);
        paceSet = false;
    }

    // The jump key dashes: Space on desktop, and on controllers whatever the player bound to Jump. On desktop the key
    // is read directly as well as through its event; the second report of one press meets the dash already running.
    public override void InputJump(bool value, UdonInputEventArgs args)
    {
        if (value) Dash();
    }

    public override void InputMoveHorizontal(float value, UdonInputEventArgs args) { moveX[(int)args.handType] = value; }
    public override void InputMoveVertical(float value, UdonInputEventArgs args) { moveY[(int)args.handType] = value; }
    public override void InputLookVertical(float value, UdonInputEventArgs args) { lookY[(int)args.handType] = value; lookAt[(int)args.handType] = Time.time; }

    // Where the player is heading: the movement of whichever stick is pushed further, seen from where the eye looks.
    private Vector3 DashDirection(VRCPlayerApi local)
    {
        Vector3 forward = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation * Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = local.GetRotation() * Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward = forward.normalized;
        Vector3 right = new Vector3(forward.z, 0f, -forward.x);
        int hand = Mathf.Abs(moveX[1]) + Mathf.Abs(moveY[1]) > Mathf.Abs(moveX[0]) + Mathf.Abs(moveY[0]) ? 1 : 0;
        Vector3 move = forward * moveY[hand] + right * moveX[hand];
        move.y = 0f;
        // Standing still, the dodge is a step back, away from what the eye is on.
        return move.sqrMagnitude < 0.04f ? -forward : move.normalized;
    }

    // How far the dash has recovered, from none to ready.
    public float DashReady() { return Mathf.Clamp01(1f - (dashReadyAt - Time.time) / DashCooldown); }

    // The right stick, held pushed for StickHold seconds: down calls the weapon to hand, up opens or closes the
    // backpack. The last report stands until the next one says otherwise. Only a long silence counts as the stick let
    // go: a menu opened in VRChat lets every held input go, and the look event may or may not say so.
    private void SenseStick()
    {
        float value = Time.time - lookAt[1] > StickLost ? 0f : lookY[1];
        float size = Mathf.Abs(value);
        bool held = size >= StickPush || (stickSince >= 0f && size > StickLoose);
        if (!held) { stickSince = -1f; stickDone = false; return; }
        bool down = value < 0f;
        if (stickSince < 0f) { stickSince = Time.time; stickDown = down; return; }
        // A push that turns round on the way is let go, not counted.
        if (stickDone || down != stickDown) return;
        if (Time.time - stickSince < StickHold) return;
        stickDone = true;
        if (stickDown) RecallWeapon(); else ToggleBackpack();
    }

    public void Dash()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || !accepted || localSlot < 0) return;
        if (game.health[localSlot] <= 0 || Time.time < dashReadyAt || Time.time < dashUntil) return;
        dashDirection = DashDirection(local);
        dashUntil = Time.time + DashSeconds; dashReadyAt = Time.time + DashCooldown;
        reviveTarget = -1;
        // The dash is heard and felt in both hands, and the authority is told so that no blow lands while it lasts.
        Play(soundDash, .9f);
        Pulse(VRC_Pickup.PickupHand.Left, .08f, .5f); Pulse(VRC_Pickup.PickupHand.Right, .08f, .5f);
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestDodge));
    }

    // The dash itself runs in the physics step, where a velocity set on the player is carried for that step.
    private void FixedUpdate()
    {
        if (Time.time >= dashUntil || !accepted || localSlot < 0) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (Utilities.IsValid(local)) local.SetVelocity(dashDirection * DashSpeed);
    }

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
                // The left button is read here as well as through its event, so that a press is never lost to the
                // event not arriving; Click() keeps the two from counting twice.
                if (Input.GetMouseButtonDown(0)) Click();
                if (Input.GetMouseButtonUp(0)) Release();
                // The right button holds the guard up while it is down, as the free hand's trigger does in VR. It is
                // read here as well as through its event; GuardFromButton makes the two reports one button.
                guardMouseHeld = Input.GetMouseButton(1); GuardFromButton();
                if (Input.GetKeyDown(KeyCode.J)) Attack(false);
                if (Input.GetKeyDown(KeyCode.K)) Attack(true);
                if (Input.GetKeyDown(KeyCode.L)) ToggleBlock();
                if (Input.GetKeyDown(KeyCode.H)) game.LocalAction(9, 0, 0);
                // The three quick slots are summoned by their numbers; the backpack by Tab or B; the weapon by F.
                if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.B)) ToggleBackpack();
                if (Input.GetKeyDown(KeyCode.Alpha1)) game.LocalAction(13, 0, 0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) game.LocalAction(13, 1, 0);
                if (Input.GetKeyDown(KeyCode.Alpha3)) game.LocalAction(13, 2, 0);
                if (Input.GetKeyDown(KeyCode.F)) RecallWeapon();
                if (Input.GetKeyDown(KeyCode.R)) BeginRevive(NearestDowned());
                if (Input.GetKeyUp(KeyCode.R)) reviveTarget = -1;
                if (Input.GetKeyDown(KeyCode.Space)) Dash();
            }
            else SenseStick();
            SenseSlow();
            if (game.health[localSlot] <= 0) { blocking = false; reviveTarget = -1; }
            if (guardHeld && !blocking && Time.time >= guardResume) { guardResume = Time.time + 0.5f; HoldBlock(true, false); }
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
            SenseFeedback();
            SendOffHandRest();
            // A click that stays down casts, once the weapon's own cooldown has run out.
            if (!local.IsUserInVR() && clickHeld && !clickSkill && Time.time - clickStarted >= SLHWeapon.HoldForSkill && SkillReady())
            {
                clickSkill = true;
                Attack(true);
            }
        }
        else if (game.campSpawn != null && local.GetPosition().y < game.campSpawn.position.y - 5)
            local.TeleportTo(game.campSpawn.position, local.GetRotation());
        UpdateRemoteWeapons();
        // The shield is worn or put away, waits on the back or comes back to it, from here: its own object may be out of
        // the world, and what is out of the world does not update itself.
        if (shield != null) shield.Tick();
        if (Time.time >= nextHud) { nextHud = Time.time + 0.2f; RefreshHud(); }
    }

    // The player's own answer to what just happened to them: a guard that stopped a blow, a wound, a fall, loot, a lamp.
    // A blow the guard stopped is only that, even when a little of it came through.
    private void SenseFeedback()
    {
        bool stopped = game.guardStops[localSlot] != seenGuardStops;
        if (stopped)
        {
            seenGuardStops = game.guardStops[localSlot];
            Play(soundBlock, 1f);
            Pulse(game.OffHandInHand(localSlot) ? VRC_Pickup.PickupHand.Left : VRC_Pickup.PickupHand.Right, .16f, 1f);
            // White sparks from before the traveller, where the guard stood.
            if (combatFX != null) combatFX.Stopped(Feet());
        }
        // A dodge that carried the traveller past a blow: a breath of the dash again, softer, and a tick in both hands.
        int dodged = game.dodgeStops[localSlot];
        if (dodged != seenDodges)
        {
            seenDodges = dodged;
            Play(soundDash, .5f);
            Pulse(VRC_Pickup.PickupHand.Left, .05f, .3f); Pulse(VRC_Pickup.PickupHand.Right, .05f, .3f);
        }
        float health = game.health[localSlot];
        if (seenHealth >= 0f && health < seenHealth && !stopped)
        {
            bool down = health <= 0f;
            Play(down ? soundDown : soundHurt, 1f);
            Pulse(VRC_Pickup.PickupHand.Left, down ? .45f : .2f, down ? 1f : .7f);
            Pulse(VRC_Pickup.PickupHand.Right, down ? .45f : .2f, down ? 1f : .7f);
            // A breath of red about the traveller, that the eye may know it too: in VR nothing follows the head, and
            // before there was no sign of a wound but the sound and the tick (2026-12-26).
            if (combatFX != null) combatFX.Wound(Feet(), down);
        }
        else if (seenHealth >= 0f && health > seenHealth && health > 0f && combatFX != null)
        {
            // A wound closed: the potion, or a hand that raised them.
            combatFX.Healed(Feet());
        }
        seenHealth = health;
        int loot = game.essence[localSlot] + game.crystals[localSlot];
        for (int i = 0; i < 7; i++) loot += game.materials[localSlot * 7 + i];
        if (seenLoot >= 0 && loot > seenLoot) { Play(soundCollect, .8f); Pulse(VRC_Pickup.PickupHand.Right, .08f, .4f); }
        seenLoot = loot;
        if (game.lampLit && !seenLamp && game.chapter > 0)
        {
            Play(soundLamp, 1f);
            Pulse(VRC_Pickup.PickupHand.Left, .3f, .8f); Pulse(VRC_Pickup.PickupHand.Right, .3f, .8f);
            // A pillar of gold stands up from the lamp and the arena is lit for a moment.
            int lamp = game.chapter - 1;
            if (combatFX != null && game.lampZones != null && lamp < game.lampZones.Length && game.lampZones[lamp] != null) combatFX.LampLit(game.lampZones[lamp].transform.position);
        }
        seenLamp = game.lampLit;
        // Experience won: said on the HUD for a moment. A level won besides: a chime, a shake of both hands, and a
        // pillar of gold about the traveller, with the four attributes it raised.
        int experience = game.xp[localSlot];
        if (seenXp >= 0 && experience > seenXp)
        {
            int before = game.Level(seenXp), after = game.Level(experience);
            xpFlash = experience - seenXp; xpFlashUntil = Time.time + 2.5f;
            if (after > before)
            {
                Play(soundLevel, 1f);
                Pulse(VRC_Pickup.PickupHand.Left, .4f, 1f); Pulse(VRC_Pickup.PickupHand.Right, .4f, 1f);
                if (combatFX != null) combatFX.LevelUp(Feet());
                LocalNotice("升级了！Lv " + after + "：生命 +6　伤害 +4%　受伤 −3%　专注 +5");
            }
        }
        seenXp = experience;
    }

    // Where the traveller stands, for whatever is drawn about them.
    private Vector3 Feet()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        return Utilities.IsValid(local) ? local.GetPosition() : Vector3.zero;
    }

    // Sound and pulse for the player alone; neither leaves this client.
    private void Play(AudioClip clip, float volume)
    {
        if (feedbackAudio != null && clip != null) feedbackAudio.PlayOneShot(clip, volume);
    }
    private void Pulse(VRC_Pickup.PickupHand hand, float duration, float amplitude)
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (Utilities.IsValid(local)) local.PlayHapticEventInHand(hand, duration, amplitude, .5f);
    }
    // A world button, the pickup, the quick-slot buckle: small confirmations from other behaviours.
    public void PlayClick() { Play(soundClick, .6f); }
    public void PlayPickup(bool leftHand)
    {
        Play(soundPickup, .8f);
        Pulse(leftHand ? VRC_Pickup.PickupHand.Left : VRC_Pickup.PickupHand.Right, .07f, .5f);
    }

    // The weapon has been taken up or let go. The authority keeps where it floats untended, so that the others see
    // it there; it is told no more often than it needs to be.
    public void ReportWeaponRest(bool held, Vector3 where)
    {
        if (!accepted || localSlot < 0 || Time.time < nextRest) return;
        nextRest = Time.time + 0.25f;
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestWeaponRest), held, where);
    }

    // The shield has been taken up or let go, or brought back to its place. The authority keeps where it waits, so
    // that the others see it there; it is told no more often than it needs to be.
    public void ReportOffHandRest(bool held, Vector3 where)
    {
        if (!accepted || localSlot < 0) return;
        offHandReportPending = true; offHandReportHeld = held; offHandReportWhere = where;
        SendOffHandRest();
    }

    // The authority hears the shield's last state as soon as it will take it: a report that came too soon after the
    // last one is not lost, only held back until it may go. A shield taken up and put away within a moment is still
    // known in the end to be out of the hand.
    private void SendOffHandRest()
    {
        if (!offHandReportPending || !accepted || localSlot < 0 || Time.time < nextOffHandRest) return;
        offHandReportPending = false;
        nextOffHandRest = Time.time + 0.25f;
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestOffHandRest), offHandReportHeld, offHandReportWhere);
    }

    // The trigger of the hand that holds the shield: a press on whatever the hand points at, and the guard while it is
    // held, as the free hand's trigger is. It keeps the guard's own memory of the trigger, so that the guard comes back
    // by itself after an attack made while the trigger is still held.
    public void ShieldTrigger(bool down, bool leftHand)
    {
        if (!accepted) return;
        if (down && PressAimedButton(true, leftHand)) return;
        guardHeld = down;
        HoldBlock(down, false);
    }

    private void LateUpdate()
    {
        // After every mover has moved, so that each plate stands over the head as it is this frame.
        UpdatePartyPlates();
        if (!followHead || hudRoot == null) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        // The HUD is the desktop player's. In VR nothing follows the head: the bars and the objective are on the
        // readout over the raised left hand, each notice stands before the body for a moment (SLHBackpack), the board
        // opens before the player when asked, and teammates say how they are over their own heads.
        bool vr = local.IsUserInVR();
        if (hudRoot.gameObject.activeSelf == vr) hudRoot.gameObject.SetActive(!vr);
        if (vr) return;
        VRCPlayerApi.TrackingData head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        // One compact panel in the lower right of the view, clear of the camp menus in front of the reader:
        // bars and short lines instead of a wall of text.
        hudRoot.position = head.position + head.rotation * new Vector3(0.4f, -0.26f, 0.82f);
        hudRoot.rotation = head.rotation;
    }

    // What other players hold: the weapon follows their right hand while they hold it and hangs where they left it
    // while they do not, and only while they have summoned one; their shield follows their left hand while they hold
    // it, and waits beside them while they do not. A desktop player's hands do not move when they attack, so their
    // weapon is swung for them.
    private void UpdateRemoteWeapons()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        for (int s = 0; s < 4; s++)
        {
            if (s >= remoteWeaponRoots.Length || remoteWeaponRoots[s] == null) continue;
            VRCPlayerApi remote = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
            bool present = Utilities.IsValid(remote) && Utilities.IsValid(local) && !remote.isLocal && game.health[s] > 0;
            // Another's blow at a distance, as the authority timed it: a shot flies from their weapon towards whatever it
            // was most nearly aimed at. A skill sets the time of its last attack and of its last skill alike, and is drawn
            // from the authority's own record of casts: no shot for it.
            if (present && game.weaponOut[s] && game.combat != null && game.lastAttack[s] != seenShots[s] && game.lastSkill[s] != game.lastAttack[s]
                && game.combat.IsRanged(game.EquippedWeapon(s)))
            {
                seenShots[s] = game.lastAttack[s];
                LooseRemote(s, remote);
            }
            bool show = present && game.weaponOut[s];
            remoteWeaponRoots[s].gameObject.SetActive(show);
            bool shielded = present && game.OffHandShown(s);
            if (s < remoteOffHandRoots.Length && remoteOffHandRoots[s] != null) remoteOffHandRoots[s].gameObject.SetActive(shielded);
            if (shielded) PlaceRemoteShield(s, remote);
            if (!show) continue;
            VRCPlayerApi.TrackingData hand = remote.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand);
            if (game.weaponHeld[s])
            {
                remoteWeaponRoots[s].position = hand.position;
                remoteWeaponRoots[s].rotation = hand.rotation * Quaternion.Euler(-90f - 70f * RemoteSwing(s, remote), 0f, 0f);
            }
            else
            {
                // Let go: it hangs in the air where its owner left it, rising and falling as it does for them.
                Vector3 look = remote.GetRotation() * Vector3.forward; look.y = 0f;
                remoteWeaponRoots[s].position = game.weaponRest[s] + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * 0.02f);
                remoteWeaponRoots[s].rotation = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward) * Quaternion.Euler(-108f, 0f, 0f);
            }
            int id = game.EquippedWeapon(s);
            for (int w = 0; w < SLHGame.WeaponCount; w++)
            {
                int index = s * SLHGame.WeaponCount + w;
                if (index < remoteWeaponModels.Length && remoteWeaponModels[index] != null) remoteWeaponModels[index].SetActive(w == id);
            }
        }
    }

    // Where another's shot goes: from the weapon in their hand, or, on desktop, from before their eye; on to the enemy
    // nearest the way it points and within fifteen degrees of it, or twenty-six metres straight on.
    private void LooseRemote(int s, VRCPlayerApi remote)
    {
        if (combatFX == null) return;
        Vector3 from, way;
        VRCPlayerApi.TrackingData head = remote.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        if (game.weaponHeld[s]) { from = remoteWeaponRoots[s].position; way = remoteWeaponRoots[s].forward; }
        else { from = head.position + head.rotation * new Vector3(.3f, -.3f, .6f); way = head.rotation * Vector3.forward; }
        way.y = 0f;
        if (way.sqrMagnitude < 0.01f) way = remote.GetRotation() * Vector3.forward;
        way.y = 0f;
        if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
        way = way.normalized;
        int best = -1; float nearest = 0f;
        for (int e = 0; e < 7; e++)
        {
            if (!game.enemyActive[e] || game.enemyKinds[e] == 6) continue;
            Vector3 to = game.enemyPositions[e] - from; to.y = 0f;
            float along = Vector3.Dot(to, way);
            // Within fifteen degrees of the way: the cross of it no more than a sixth of the way along.
            if (along < 0f || along > 26f || to.sqrMagnitude > along * along * 1.075f) continue;
            if (best < 0 || along < nearest) { best = e; nearest = along; }
        }
        Vector3 end = best >= 0 ? game.enemyPositions[best] + Vector3.up * (best == 6 ? 2.2f * SLHEnemyView.GuardianScale : 1f) : from + way * 14f;
        combatFX.LooseAt(game.EquippedWeapon(s), from, end, best);
    }

    // Another player's shield: in their left hand while they hold it; otherwise where they have said it waits, turned
    // as a waiting shield is turned to the way they face. Until they have said, it is taken to be on their back, behind
    // the left shoulder, where their own puts it.
    private void PlaceRemoteShield(int s, VRCPlayerApi remote)
    {
        if (s >= remoteOffHandRoots.Length || remoteOffHandRoots[s] == null) return;
        Transform root = remoteOffHandRoots[s];
        if (game.offHandHeld[s])
        {
            VRCPlayerApi.TrackingData left = remote.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand);
            root.position = left.position;
            root.rotation = left.rotation * Quaternion.Euler(-90f, 0f, 0f);
        }
        else
        {
            Vector3 look = remote.GetRotation() * Vector3.forward; look.y = 0f;
            if (look.sqrMagnitude < 0.01f) look = Vector3.forward;
            Quaternion facing = Quaternion.LookRotation(look.normalized);
            Vector3 rest = game.offHandRest[s];
            if (rest.sqrMagnitude < 0.01f) rest = remote.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position
                + facing * (shield != null ? shield.waitOffset : new Vector3(-.24f, -.16f, -.22f));
            root.position = rest + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * 0.02f);
            root.rotation = facing * Quaternion.Euler(shield != null ? shield.waitTurn.x : -12f, shield != null ? shield.waitTurn.y : 0f, shield != null ? shield.waitTurn.z : 0f);
        }
        int item = game.OffHand(s);
        for (int i = 0; i < offHandItems.Length; i++)
        {
            int index = s * offHandItems.Length + i;
            if (index < remoteOffHandModels.Length && remoteOffHandModels[index] != null) remoteOffHandModels[index].SetActive(offHandItems[i] == item);
        }
    }

    // 0 at rest, rising to 1 and back during the third of a second after the player's last attack.
    private float RemoteSwing(int s, VRCPlayerApi remote)
    {
        if (remote.IsUserInVR()) return 0f;
        if (game.lastAttack[s] != seenRemoteAttacks[s])
        {
            seenRemoteAttacks[s] = game.lastAttack[s];
            remoteSwingUntil[s] = Time.time + .32f;
        }
        if (Time.time >= remoteSwingUntil[s]) return 0f;
        float k = 1f - (remoteSwingUntil[s] - Time.time) / .32f;
        return Mathf.Sin(k * Mathf.PI);
    }

    // Teammates' plates: each stands over the head of the player in its slot, turned about its upright to face the
    // reader, and is shown only within range. What they say is what the authority holds for each: the life, and
    // whether one is down, being raised, or has their guard up (PartyState). The reader's own slot has no plate, nor
    // has a slot nobody sits in, nor a player who has gone.
    private void UpdatePartyPlates()
    {
        if (game == null || game.rosterIds == null || partyPlates == null) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        bool hasLocal = Utilities.IsValid(local);
        Vector3 head = hasLocal ? local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position : Vector3.zero;
        for (int s = 0; s < partyPlates.Length; s++)
        {
            Transform plate = partyPlates[s];
            if (plate == null) continue;
            bool show = hasLocal && s < game.rosterIds.Length;
            float distance = 0f;
            Vector3 top = Vector3.zero;
            if (show)
            {
                VRCPlayerApi mate = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
                show = Utilities.IsValid(mate) && !mate.isLocal;
                if (show)
                {
                    top = mate.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                    distance = Vector3.Distance(head, top);
                    show = distance <= partyPlateRange;
                }
            }
            if (plate.gameObject.activeSelf != show) plate.gameObject.SetActive(show);
            if (!show) continue;
            plate.position = top + Vector3.up * partyPlateUp;
            // It turns about its upright only, as an enemy's plate does: one that tipped with the eye read aslant.
            Vector3 away = plate.position - head; away.y = 0f;
            if (away.sqrMagnitude > .01f) plate.rotation = Quaternion.LookRotation(away);
            plate.localScale = Vector3.one * (PartyPlateUnit * Mathf.Clamp(distance / partyPlateNear, 1f, partyPlateMax));
            float most = game.MaxHealth(s), life = game.health[s];
            if (s < partyHealthFills.Length && partyHealthFills[s] != null)
            {
                partyHealthFills[s].fillAmount = Mathf.Clamp01(life / most);
                partyHealthFills[s].color = life < most * .3f ? partyLifeLow : partyLifeFull;
            }
            SetPlateLine(partyHealthTexts, s, Mathf.CeilToInt(life) + "/" + (int)most);
            // The host's name carries the star the HUD gives it.
            SetPlateLine(partyNames, s, "<color=#F5C95C>" + (game.hostId == game.rosterIds[s] ? "★ " : "") + "</color>" + PlateName(VRCPlayerApi.GetPlayerById(game.rosterIds[s])));
            SetPlateLine(partyStates, s, PartyState(s));
        }
    }

    private void SetPlateLine(Text[] lines, int s, string value)
    {
        if (s < lines.Length && lines[s] != null && lines[s].text != value) lines[s].text = value;
    }

    // A teammate's name for their plate: without the marks that would make rich text of it, and cut to the width of
    // its line (PartyPlateName), a narrow one counting for half. The half of a character split by the cut is left out
    // whole.
    public string PlateName(VRCPlayerApi mate)
    {
        string name = Utilities.IsValid(mate) ? mate.displayName : "";
        name = name.Replace("<", "").Replace(">", "");
        float width = 0f; int n = 0;
        while (n < name.Length)
        {
            float next = name[n] >= 0x2E80 ? 1f : .5f;
            if (width + next > PartyPlateName) break;
            width += next; n++;
        }
        if (n > 0 && n < name.Length && name[n] >= 0xDC00 && name[n] <= 0xDFFF) n--;
        return n < name.Length ? name.Substring(0, n) + "…" : name;
    }

    // The one word a teammate's plate says of them, the worst first: down, and how long they have left to be raised,
    // or being raised already; their guard up; else the weapon in their hand, and nothing when there is none.
    public string PartyState(int s)
    {
        if (game == null) return "";
        double now = game.Now();
        if (game.health[s] <= 0f)
        {
            if (game.reviveBy[s] > 0) return "<color=#F5C95C>扶起中</color>";
            float left = (float)(game.downUntil[s] - now);
            return "<color=#FF7366>倒地 " + Mathf.CeilToInt(left < 0f ? 0f : left) + " 秒</color>";
        }
        if (game.blockUntil[s] > now) return "<color=#74D6EA>格挡</color>";
        if (game.weaponOut[s]) return "<color=#9AA39A>" + game.WeaponName(game.EquippedWeapon(s)) + "</color>";
        return "";
    }

    public void LocalNotice(string value)
    {
        localMessage = value; messageUntil = Time.time + 8;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!accepted || !Utilities.IsValid(local) || !local.IsUserInVR()) return;
        // In VR the notice stands before the body for a few seconds (SLHBackpack.Toast) and on the readout over the
        // raised hand while it stands: a tick in the left hand says there is something to read.
        if (backpack != null) backpack.Toast(value);
        Pulse(VRC_Pickup.PickupHand.Left, .08f, .35f);
    }

    // The line the readout carries: before joining, how to start; after it, the objective, and under it a notice for
    // as long as it stands, or else what the authority last said to everyone.
    public string ReadoutLine()
    {
        if (!restored) return Muted("行囊取回中…");
        if (storageError) return "<color=#FF9E52>行囊无法读取，暂时不能入队</color>";
        if (!accepted || localSlot < 0 || game == null) return Gold(!string.IsNullOrEmpty(game.notice) ? game.notice : "加入队伍，开始归途");
        return Gold(game.Objective()) + "\n" + (Time.time < messageUntil ? localMessage : game.notice);
    }

    // Whether the guard is up or about to come up, by whichever hand and key: the readout keeps out of the way of a
    // hand that is holding a shield before the player.
    public bool GuardUp() { return blocking || guardHeld || guardButtonHeld; }

    // Whether the shield is in this player's own left hand now, as their own pickup says and before the authority has
    // heard: the readout stands higher while it is, clear of the shield's rim (SLHBackpack).
    public bool ShieldInHand() { return shield != null && shield.IsHeld(); }

    // The backpack: opened and closed by the buckle on the belt, by the stick held up, by Tab or B, and its cards
    // pressed through VRChat's own UI pointer or through the same entry as every other button (SLHInteraction action 29).
    public void BackpackSelect(int page, int index) { if (backpack != null) backpack.Select(page, index); }
    public void ToggleBackpack() { if (backpack != null) backpack.Open(!backpack.IsOpen()); }
    public bool BackpackOpen() { return backpack != null && backpack.IsOpen(); }

    public void ToggleHints()
    {
        explicitHints = !explicitHints;
        LocalNotice(explicitHints ? "提示改为明示。" : "提示改回谜语。");
    }

    public void ToggleBlock()
    {
        if (!accepted || game.health[localSlot] <= 0) return;
        HoldBlock(!blocking, true);
    }

    // Whether the guard is up; the desktop view models take their pose from it.
    public bool Guarding() { return blocking; }

    // The right button on desktop is the guard for as long as it is down: down raises it, up lowers it. Its event
    // and the direct read of the mouse each report it, and it counts as down while either does, so a report that is
    // late or missing never cancels the other. It is the same held input as the trigger in VR, so a swing made while
    // it is held puts the guard up again afterwards.
    private void GuardFromButton()
    {
        bool held = guardEventHeld || guardMouseHeld;
        if (held == guardButtonHeld) return;
        guardButtonHeld = held; guardHeld = held;
        HoldBlock(held, true);
    }

    public override void InputDrop(bool value, UdonInputEventArgs args)
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        // Right-click on desktop. In VR this event is a grip button and belongs to the hands, not to the guard.
        if (!Utilities.IsValid(local) || !accepted || local.IsUserInVR()) return;
        guardEventHeld = value; GuardFromButton();
    }

    // Raise or lower the guard. `explain` names the reason when nothing in hand can block at all.
    public void HoldBlock(bool hold, bool explain)
    {
        if (!accepted || game.health[localSlot] <= 0) return;
        // In VR the shield stops blows only while it is in the left hand. Left waiting on the back, it is named: a
        // traveller who reaches for it with an empty hand is told why nothing came up.
        if (hold && game.OffHandShown(localSlot) && !game.OffHandInHand(localSlot) && Time.time >= nextGuardHint)
        {
            nextGuardHint = Time.time + 3f;
            LocalNotice("左手先拿起盾：它在你背后、左肩后面等着。");
        }
        // The left-hand shield guards when the weapon leaves that hand free; else the weapon's own guard counts.
        // Greatswords without a guard, bows and twin blades have none.
        if (hold && game.GuardQuality(localSlot) == 0)
        {
            if (explain) LocalNotice(game.weaponOut[localSlot] ? "这把武器不能格挡。" : "空着手不能格挡。");
            return;
        }
        if (hold && !blocking)
        {
            // The guard comes up with a short scrape and a tick in the hand that holds it.
            Play(soundBlock, .45f);
            Pulse(game.OffHandInHand(localSlot) ? VRC_Pickup.PickupHand.Left : VRC_Pickup.PickupHand.Right, .05f, .35f);
        }
        blocking = hold; reviveTarget = -1;
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestBlock), blocking);
        nextBlock = Time.time + 0.3f;
    }

    // Controller scheme. Triggers report which hand pressed them. The hand that is not holding the weapon holds
    // the guard up while its trigger is down; the same trigger still presses world buttons. On desktop the left
    // button presses what the eye points at, and swings only when it points at anything else; keeping it down casts
    // the skill, like a controller trigger.
    public override void InputUse(bool value, UdonInputEventArgs args)
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || !accepted) return;
        if (local.IsUserInVR())
        {
            bool holding = weapon != null && weapon.IsHeld();
            bool weaponLeft = holding && Utilities.IsValid(weapon.pickup) && weapon.pickup.currentHand == VRC_Pickup.PickupHand.Left;
            if (args.handType != (weaponLeft ? HandType.RIGHT : HandType.LEFT))
            {
                // A hand with no part in the guard still points at the board's cards when the board is open in front
                // of the player; the hand that holds the weapon presses what it points at by its own pickup.
                if (!holding && value) PressAimedButton(true, args.handType == HandType.LEFT);
                return;
            }
            // The free hand's trigger presses what it points at first, and only raises the guard when it points at
            // nothing.
            if (value && PressAimedButton(true, args.handType == HandType.LEFT)) return;
            if (value == guardHeld) return;
            guardHeld = value;
            HoldBlock(value, false);
            return;
        }
        if (value) Click(); else Release();
    }

    // The left button pressed. Its event and the direct read of the mouse in Update both report it; whichever comes
    // first is the press, and the other is the same press again.
    private void Click()
    {
        if (!accepted || clickHeld || Time.time < clickLock) return;
        clickHeld = true; clickLock = Time.time + .12f;
        // The hold that casts is counted from this press, and only a press that swings can grow into one.
        clickStarted = Time.time; clickSkill = true;
        // A press that already pressed a button, by VRChat's own interact key or by the other report of this one, is
        // not also a swing.
        if (Time.time - lastInteract < .2f) return;
        // The same rule as the trigger in VR: pointing at one of the world's buttons presses it, here and in camp;
        // pointing at anything else swings. So the left button works on the menus without the interact key, and the
        // weapon answers a click in camp, where a swing lands on nothing.
        if (PressAimedButton(false, false, true)) return;
        clickSkill = false;
        Attack(false);
    }

    private void Release() { clickHeld = false; }

    // What the eye, or the hand that holds the weapon, points at. Never the view models (Ignore Raycast), never the
    // player layers, never pickups, which are taken hold of and not pressed. A trigger volume counts only when it is
    // a click zone; any other is an entrance that is walked into.
    private const int AimMask = ~((1 << 2) | (1 << 9) | (1 << 10) | (1 << 13) | (1 << 21));
    // Far enough to reach the face of a chapter gate from where its reader stands.
    private const float AimReach = 4.5f;

    // The one rule for a click and for the trigger of the weapon hand: pointing at one of the world's buttons presses
    // the button, and pointing at anything else swings, an enemy under the eye before anything else. `fromHand` looks
    // along the weapon hand in VR, `leftHand` saying which; otherwise along the eye. True when a button was pressed.
    public bool PressAimedButton(bool fromHand, bool leftHand) { return PressAimedButton(fromHand, leftHand, false); }

    // `forAttack`: the press is the weapon hand's own, the one that attacks when it presses nothing. Then a thing a blow
    // presses (SLHInteraction.strike) that the weapon's attack would reach is left to the attack, which strikes it with
    // its swing or its shot (StrikeByAttack); beyond that reach it is pressed like any button. The free hand and the
    // shield hand press whatever they point at.
    public bool PressAimedButton(bool fromHand, bool leftHand, bool forAttack)
    {
        SLHInteraction button = AimedButton(fromHand, leftHand, true, forAttack);
        if (button == null) return false;
        button.Interact();
        return true;
    }

    // Whether the weapon in hand would reach a thing `distance` metres off, were it attacked at now: a weapon that
    // shoots, as far as its shot presses (ShotPressReach at most); a blade, as far as its swing reaches.
    private bool AttackReaches(float distance)
    {
        if (game == null || game.combat == null || localSlot < 0 || !game.weaponOut[localSlot]) return false;
        int held = game.EquippedWeapon(localSlot);
        return game.combat.IsRanged(held) ? distance <= Mathf.Min(ShotPressReach, game.combat.WeaponRange(held)) : distance <= game.combat.WeaponRange(held) + 0.7f;
    }

    // What the eye rests on, for the line under the backpack's grid on desktop: the rule of a click, pressing
    // nothing, and without a line in the log for every glance.
    public void HoverAimed()
    {
        if (backpack == null) return;
        SLHInteraction button = AimedButton(false, false, false, false);
        backpack.Hover(button != null ? button.argument : -1);
    }

    // The button a press would press, by the rule above; null when that press would be a swing.
    private SLHInteraction AimedButton(bool fromHand, bool leftHand, bool log, bool forAttack)
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return null;
        VRCPlayerApi.TrackingDataType source = VRCPlayerApi.TrackingDataType.Head;
        if (fromHand) source = leftHand ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand;
        VRCPlayerApi.TrackingData origin = local.GetTrackingData(source);
        Vector3 forward = fromHand ? origin.rotation * Vector3.up : origin.rotation * Vector3.forward;
        // Asked for every hit and not just the first, so a button behind something that is no button is still found;
        // the nearest button is the one pressed.
        RaycastHit[] hits = Physics.RaycastAll(origin.position + forward * .05f, forward, AimReach, AimMask, QueryTriggerInteraction.Collide);
        SLHInteraction nearest = null;
        float nearestDistance = AimReach;
        for (int i = 0; i < hits.Length; i++)
        {
            // A hit can name a collider that is already gone: a pickup changing hands, an avatar swapping, all in the
            // same frame. Anything read from it would be a null reference, and VRChat answers that by halting
            // this behaviour for the rest of the visit. It happened in the client on 2026-12-20, so such a hit is
            // passed over, and the press goes on to the next one.
            Collider struck = hits[i].collider;
            if (!Utilities.IsValid(struck)) continue;
            SLHInteraction button = struck.GetComponentInParent<SLHInteraction>();
            // A trigger volume that is no click zone is an entrance: it is walked into and not pressed.
            if (button == null || (struck.isTrigger && !button.clickZone)) continue;
            // A thing a blow presses that the weapon's attack would reach is struck, not pressed (StrikeByAttack).
            if (button.strike && forAttack && AttackReaches(hits[i].distance)) continue;
            if (hits[i].distance >= nearestDistance) continue;
            nearest = button; nearestDistance = hits[i].distance;
        }
        // In a fight an enemy under the eye is struck, whatever there is to press before it. The volumes of the route
        // are invisible, and one that stands before an enemy would swallow every blow aimed at it: the guardian of the
        // first chapter, come to rest on a cut root, took the blow meant for its core (ClientSim, 2026-12-23). The
        // pack's cards are not passed over: the pack is read with the eye, and no swing may come of a click that
        // meets a card.
        bool enemy = nearest != null && nearest.action != 29 && EnemyUnderEye(origin.position, forward);
        // One line in the player's own client log per press, from the mouse or from a trigger: what the eye or the
        // hand met, and what came of it. A press that seems to do nothing can be read back from this.
        if (log)
            Debug.Log("[SLH] " + (fromHand ? "trigger" : "click") + " at " + origin.position.ToString("F2") + " along " + forward.ToString("F2")
                + ": " + hits.Length + " hit(s)" + (nearest == null ? ", none is a button, so it is a swing" : enemy ? ", an enemy stands under the eye before " + nearest.name + ", so it is a swing" : ", pressed " + nearest.name));
        if (nearest == null || enemy) return null;
        // The button is checked again before it is pressed: one that was destroyed in the same frame would be the
        // same null reference, a step later.
        if (!Utilities.IsValid(nearest)) return null;
        return nearest;
    }

    // Whether an enemy stands under the eye, within the reach of a press: its body, taken from half a metre to two
    // and a half above its feet, lies within 0.7 m of the line the eye looks along.
    private bool EnemyUnderEye(Vector3 eye, Vector3 forward)
    {
        if (game == null || game.enemyActive == null || game.enemyPositions == null) return false;
        for (int e = 0; e < 7 && e < game.enemyActive.Length && e < game.enemyPositions.Length; e++)
        {
            if (!game.enemyActive[e]) continue;
            for (int step = 0; step <= 4; step++)
            {
                Vector3 at = game.enemyPositions[e] + Vector3.up * (.5f + step * .5f) - eye;
                float along = Vector3.Dot(at, forward);
                if (along < 0f || along > AimReach) continue;
                if ((at - forward * along).magnitude < .7f) return true;
            }
        }
        return false;
    }

    // Whether a skill may be cast yet, read in the authority's clock and by the authority's own waits (SLHCombat):
    // enough time since the weapon's last swing for that weapon's skill, and since its last skill for it to repeat.
    public bool SkillReady()
    {
        if (game == null || game.combat == null || localSlot < 0) return false;
        int held = game.EquippedWeapon(localSlot);
        return game.Now() - game.lastAttack[localSlot] >= game.combat.SkillCooldown(localSlot, held)
            && game.Now() - game.lastSkill[localSlot] >= game.combat.SkillRepeat(held);
    }

    // A key of the stele pressed: 0..9 a digit, 10 to wipe, 11 to cut the code in. The stele keeps what was cut.
    public void SteleKey(int key)
    {
        if (stele != null) stele.Press(key);
    }

    // On desktop, since when the left button has been held on a swing that may yet grow into a skill; -1 when not.
    public float HoldSince() { return clickHeld && !clickSkill ? clickStarted : -1f; }

    // The quick-slot buckle: summon the next of the three slots, as its number does.
    public void CycleSlot()
    {
        if (!accepted || localSlot < 0) return;
        int next = (game.selectedSlots[localSlot] + 1) % 3;
        game.LocalAction(13, next, 0);
        LocalNotice("召唤快捷位 " + (next + 1) + "：" + game.WeaponName(game.weaponSlots[localSlot * 3 + next]) + "。");
    }

    // The rescue buckle: start helping the nearest downed teammate; staying close for three seconds finishes it.
    public void GrabRevive()
    {
        if (!accepted) return;
        int target = NearestDowned();
        if (target < 0) { LocalNotice("身边没有倒下的队友。"); return; }
        BeginRevive(target);
    }

    public void Attack(bool skill) { AttackFrom(skill, false, false); }

    // `fromHand`: the attack is the trigger of the hand that holds the weapon in VR, and what it meets is read along
    // that hand (`leftHand` saying which); otherwise along the eye.
    public void AttackFrom(bool skill, bool fromHand, bool leftHand)
    {
        if (!accepted || game.health[localSlot] <= 0 || Time.time < nextAttack) return;
        // With the backpack open the hand is choosing, not striking; without a summoned weapon there is nothing to strike with.
        if (BackpackOpen()) return;
        if (!game.weaponOut[localSlot]) { SummonHint(); return; }
        nextAttack = Time.time + 0.2f;
        blocking = false; reviveTarget = -1; guardResume = Time.time + 0.5f;
        int target = FindTarget(false);
        int held = game.EquippedWeapon(localSlot);
        // No enemy before the striker, and no skill: an attack may meet one of the things a blow presses, and strikes
        // it with its swing or with a shot that presses where it lands.
        if (!skill && target < 0)
        {
            SLHInteraction thing = StrikeTarget(fromHand, leftHand);
            if (thing != null) { StrikeByAttack(thing, strikePoint); return; }
        }
        // Every skill but the lantern's needs an enemy before the striker, and the authority refuses one cast at
        // nothing without a word. The word is said here, where the caster is: the hold, the sound and the light of a
        // cast that then comes to nothing would otherwise read as a weapon that did not answer.
        if (skill && target < 0 && !(held == 7 || held == 11 || held == 17 || held == 18)) { nextAttack = Time.time + 0.35f; LocalNotice("技能要对着附近的敌人放。"); return; }
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestAttack), target, skill);
        if (weapon != null) weapon.PlayAttack(skill, target);
        SwingFeedback(skill, target);
    }

    // How far a weapon that strikes at a distance presses what it hits: no further than this, whatever its range.
    public const float ShotPressReach = 15f;
    private Collider[] withinReach = new Collider[32];
    // Where the thing an attack would meet stands: set by StrikeTarget, read by StrikeByAttack (Udon has no out).
    private Vector3 strikePoint;

    // What an attack would meet among the things a blow presses (SLHInteraction.strike), or null. Along the eye, or
    // along the weapon hand in VR: the nearest of them within the weapon's reach, a blade's or a shot's, and only with
    // nothing standing before it. A blade that points at none takes, within its reach, the one that stands most before
    // the striker, as it takes an enemy.
    public SLHInteraction StrikeTarget(bool fromHand, bool leftHand)
    {
        strikePoint = Vector3.zero;
        if (!accepted || game == null || game.combat == null || localSlot < 0 || !game.weaponOut[localSlot]) return null;
        int held = game.EquippedWeapon(localSlot);
        bool ranged = game.combat.IsRanged(held);
        float reach = ranged ? Mathf.Min(ShotPressReach, game.combat.WeaponRange(held)) : game.combat.WeaponRange(held) + 0.7f;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return null;
        VRCPlayerApi.TrackingDataType source = VRCPlayerApi.TrackingDataType.Head;
        if (fromHand) source = leftHand ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand;
        VRCPlayerApi.TrackingData origin = local.GetTrackingData(source);
        Vector3 forward = fromHand ? origin.rotation * Vector3.up : origin.rotation * Vector3.forward;
        // Along the aim: the nearest hit of all, and the nearest thing a blow presses. The thing is struck only when
        // nothing stands before it: a wall, or anything else, takes the shot.
        RaycastHit[] hits = Physics.RaycastAll(origin.position + forward * .05f, forward, reach, AimMask, QueryTriggerInteraction.Collide);
        SLHInteraction thing = null; float thingDistance = reach, firstDistance = reach;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider struck = hits[i].collider;
            if (!Utilities.IsValid(struck)) continue;
            if (hits[i].distance < firstDistance) firstDistance = hits[i].distance;
            SLHInteraction button = struck.GetComponentInParent<SLHInteraction>();
            if (button == null || !button.strike || hits[i].distance >= thingDistance) continue;
            thing = button; thingDistance = hits[i].distance; strikePoint = hits[i].point;
        }
        if (thing != null) return thingDistance <= firstDistance + .05f ? thing : null;
        if (ranged) return null;
        // A blade: within its reach, the thing that stands most before the striker.
        int found = Physics.OverlapSphereNonAlloc(local.GetPosition() + Vector3.up, reach, withinReach, AimMask, QueryTriggerInteraction.Collide);
        SLHInteraction best = null; float score = -999f;
        Vector3 flat = forward; flat.y = 0f;
        if (flat.sqrMagnitude < .01f) flat = local.GetRotation() * Vector3.forward;
        for (int i = 0; i < found && i < withinReach.Length; i++)
        {
            Collider struck = withinReach[i];
            if (!Utilities.IsValid(struck)) continue;
            SLHInteraction button = struck.GetComponentInParent<SLHInteraction>();
            if (button == null || !button.strike) continue;
            Vector3 delta = struck.bounds.center - local.GetPosition(); delta.y = 0f;
            float distance = delta.magnitude;
            if (distance > reach) continue;
            float facing = Vector3.Dot(flat.normalized, delta.normalized);
            if (facing < 0.15f) continue;
            float candidate = facing * 4 - distance * 0.08f;
            if (candidate > score) { score = candidate; best = button; strikePoint = struck.bounds.center; }
        }
        return best;
    }

    // An attack that meets one of the things a blow presses (StrikeTarget): a blade strikes it with its swing, at
    // once; a weapon that shoots looses its shot at it, and the shot presses it where it lands (SLHCombatFX.ArriveShot).
    // The press is the thing's own (Struck). Nothing is asked of the authority's fight: no enemy was before the striker.
    private void StrikeByAttack(SLHInteraction thing, Vector3 at)
    {
        int held = game.EquippedWeapon(localSlot);
        bool ranged = game.combat != null && game.combat.IsRanged(held);
        if (weapon != null)
        {
            if (ranged)
            {
                weapon.PlayStrike(false);
                if (combatFX != null) combatFX.LooseAt(held, weapon.bladeTip != null ? weapon.bladeTip.position : weapon.transform.position, at, -1, thing);
            }
            else weapon.PlayAttack(false, -1);
        }
        // A blade's blow lands now; a shot's when it arrives. With nowhere for a shot to be drawn, its press is now.
        if (!ranged || combatFX == null || weapon == null) Struck(thing, at, ranged);
        SwingFeedback(false, -1);
    }

    public void SwingAttack()
    {
        if (!accepted || game.health[localSlot] <= 0 || Time.time < nextAttack) return;
        if (BackpackOpen() || !game.weaponOut[localSlot]) return;
        nextAttack = Time.time + 0.2f;
        blocking = false; reviveTarget = -1;
        int target = FindTarget(true);
        if (target >= 0)
        {
            NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestAttack), target, false);
            if (weapon != null) weapon.PlayAttack(false, target);
            SwingFeedback(false, target);
        }
    }

    // What a swing feels and sounds like to the one swinging: air, then the bite of it landing. The air is heard
    // wherever the player is, camp included, since it is the weapon answering the hand; a landing needs an enemy.
    private void SwingFeedback(bool skill, int target)
    {
        Play(skill ? soundSkill : soundSwing, skill ? 1f : .75f);
        Pulse(VRC_Pickup.PickupHand.Right, skill ? .14f : .05f, skill ? .7f : .35f);
        if (target < 0 || skill) return;
        Play(soundHit, 1f);
        Pulse(VRC_Pickup.PickupHand.Right, .1f, .85f);
    }

    // The blade has met one of the things a blow presses (SLHInteraction.strike; found by SLHWeapon in VR). The blow
    // is the press: it goes by the thing's own Interact, with every check a click has — how far off the traveller
    // stands, the stage, the quarter second between presses — and it is remembered as a press, so it is not also a
    // swing. What it feels like: the bite of a hit in the hand that holds the weapon, and a spark where the blade met.
    public void Struck(SLHInteraction thing, Vector3 at) { Struck(thing, at, false); }

    // `byShot`: the blow was a shot's, and its press reaches as far as the shot flew (SLHInteraction.Strike); a hand's
    // or a blade's press is held to the thing's own reach.
    public void Struck(SLHInteraction thing, Vector3 at, bool byShot)
    {
        if (!accepted || localSlot < 0 || thing == null || !thing.strike) return;
        if (game.health[localSlot] <= 0 || BackpackOpen() || !game.weaponOut[localSlot]) return;
        if (byShot) thing.Strike(); else thing.Interact();
        bool leftHand = weapon != null && Utilities.IsValid(weapon.pickup) && weapon.pickup.currentHand == VRC_Pickup.PickupHand.Left;
        Play(soundHit, 1f);
        Pulse(leftHand ? VRC_Pickup.PickupHand.Left : VRC_Pickup.PickupHand.Right, .1f, .85f);
        if (combatFX != null) combatFX.Strike(weapon != null ? weapon.ShownWeapon() : 0, at);
        if (weapon != null && weapon.hitEffect != null) { weapon.hitEffect.transform.position = at; weapon.hitEffect.Emit(12); }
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
            if (fromBlade && !game.combat.IsRanged(w) && weapon != null && weapon.bladeTip != null)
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
        LocalNotice("正在扶起队友：留在身边 3 秒，移动或出手会中断。");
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

    // The weapon called for: with none out, the one in the quick slot in use is summoned; with one out, wherever it
    // was left, it comes to float in front of its owner again.
    public void RecallWeapon()
    {
        if (!accepted || localSlot < 0) return;
        if (!game.weaponOut[localSlot]) { game.LocalAction(13, Mathf.Clamp(game.selectedSlots[localSlot], 0, 2), 0); return; }
        if (weapon != null) weapon.Recall();
    }

    private void SummonHint()
    {
        if (Time.time < nextSummonHint) return;
        nextSummonHint = Time.time + 3f;
        VRCPlayerApi me = Networking.LocalPlayer;
        LocalNotice(Utilities.IsValid(me) && me.IsUserInVR() ? "还没有召唤武器：抓一下左腰的换位扣（右摇杆下推 2 秒也行）。" : "还没有召唤武器：按 F，或按 1 2 3 召唤快捷位。");
    }
    public void TeleportToCheckpoint()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (Utilities.IsValid(local)) local.TeleportTo(game.CheckpointPosition(), game.CheckpointRotation());
    }
    public override void OnPlayerRespawn(VRCPlayerApi player)
    {
        if (Utilities.IsValid(player) && player.isLocal && accepted) SendCustomEventDelayedFrames(nameof(TeleportToCheckpoint), 1);
    }

    private string Gold(string value) { return "<color=#F5C95C>" + value + "</color>"; }
    private string Muted(string value) { return "<color=#9AA39A>" + value + "</color>"; }
    // The key to every control: ivory a little dimmed, so the two instruction lines read from where the eye rests.
    private string Soft(string value) { return "<color=#CFCBBB>" + value + "</color>"; }

    // Bars and short coloured lines: the panel never becomes a wall of text, and it says nothing about
    // saves, restores or rosters of one.
    private void RefreshHud()
    {
        if (hudPlate != null) hudPlate.SetActive(accepted && localSlot >= 0);
        if (!accepted || localSlot < 0)
        {
            // Before joining only the first step shows, on two quiet lines where the plate will later stand.
            string first = !restored ? Muted("行囊取回中…")
                : storageError ? "<color=#FF9E52>行囊无法读取，暂时不能入队</color>"
                : Gold(game != null && !string.IsNullOrEmpty(game.notice) ? game.notice : "加入队伍，开始归途");
            if (hudText != null) hudText.text = "";
            if (healthFill != null) healthFill.fillAmount = 0f;
            if (focusFill != null) focusFill.fillAmount = 0f;
            if (dashFill != null) dashFill.fillAmount = 0f;
            if (xpFill != null) xpFill.fillAmount = 0f;
            if (slotText != null) slotText.text = "";
            if (weaponText != null) weaponText.text = "";
            if (lootText != null) lootText.text = "";
            if (objectiveText != null) objectiveText.text = first;
            if (partyText != null) partyText.text = "";
            if (backpack != null) backpack.Open(false);
            return;
        }
        int s = localSlot;
        float max = game.MaxHealth(s);
        if (healthFill != null) healthFill.fillAmount = Mathf.Clamp01(game.health[s] / max);
        if (focusFill != null) focusFill.fillAmount = Mathf.Clamp01(game.focus[s] / game.MaxFocus(s));
        if (dashFill != null) dashFill.fillAmount = DashReady();
        // The level, and the experience towards the next; for a moment after a win, what was won.
        int level = game.Level(game.xp[s]);
        int floorXp = game.XpForLevel(level), nextXp = game.XpForLevel(level + 1);
        float towards = level >= SLHGame.MaxLevel ? 1f : Mathf.Clamp01((float)(game.xp[s] - floorXp) / Mathf.Max(1, nextXp - floorXp));
        if (xpFill != null) xpFill.fillAmount = towards;
        string experience = level >= SLHGame.MaxLevel ? "　Lv " + level + "（满）" : "　Lv " + level + "　经验 " + (game.xp[s] - floorXp) + " / " + (nextXp - floorXp);
        if (Time.time < xpFlashUntil) experience = "　Lv " + level + "　<color=#7FD9A6>经验 +" + xpFlash + "</color>";
        if (hudText != null)
            hudText.text = "<color=#FF7366>生命</color> " + Mathf.CeilToInt(game.health[s]) + "/" + (int)max
                + "　<color=#74D6EA>专注</color> " + Mathf.FloorToInt(game.focus[s]) + "　<color=#7FD9A6>药</color> " + game.potions[s] + "/2" + experience;
        int held = game.EquippedWeapon(s);
        if (weaponText != null)
        {
            // The weapon in hand, or that none is, then what the left hand carries: the shield, a bare hand, or the
            // part of the weapon that needs it.
            int off = game.OffHand(s);
            string left = game.weaponOut[s] && !game.OffHandAllowed(held) ? Muted(game.OffHandBusyName(held)) : off > 0 ? Gold(game.OffHandName(off)) : Muted("空手");
            // The hidden staff names how long its burst has yet to wait, so that no hold is spent too soon.
            string wait = "";
            if (game.weaponOut[s] && held == SLHGame.Staff && game.combat != null)
            {
                float yet = (float)(game.combat.SkillRepeat(held) - (game.Now() - game.lastSkill[s]));
                if (yet > 0f) wait = Muted("　蓄势 " + Mathf.CeilToInt(yet) + " 秒");
            }
            weaponText.text = (game.weaponOut[s] ? Gold(game.WeaponName(held)) : Muted("未召唤武器")) + "　" + Muted("左手") + " " + left + wait;
        }
        if (slotText != null)
        {
            // The three quick slots; the one summoned now is named in gold with its mark before it.
            string line = "";
            for (int i = 0; i < 3; i++)
            {
                int w = game.weaponSlots[s * 3 + i];
                string name = (game.weaponOut[s] && game.selectedSlots[s] == i ? "» " : "") + slotNames[i] + " " + game.WeaponName(w);
                if (i > 0) line += "　";
                line += game.weaponOut[s] && game.selectedSlots[s] == i ? Gold(name) : Muted(name);
            }
            if (game.GuardItem(s) == 12)
            {
                int charges = game.shieldCharges[s];
                string pips = "";
                for (int i = 0; i < 3; i++) pips += i < charges ? "◆" : "◇";
                line += "　<color=#74D6EA>浮盾 " + pips + "</color>";
            }
            slotText.text = line;
        }
        if (lootText != null)
        {
            // Only the materials the player actually has are named, so a fresh traveller's line starts at the essence.
            string materials = "";
            if (game.chapter > 0) materials = "● " + game.MaterialName(game.chapter) + " " + game.materials[s * 7 + game.chapter - 1];
            else
                for (int c = 1; c <= 7; c++)
                    if (game.materials[s * 7 + c - 1] > 0) materials += (materials.Length > 0 ? "　" : "") + "● " + game.MaterialName(c) + " " + game.materials[s * 7 + c - 1];
            string loot = materials.Length > 0 ? "<color=#FF9E52>" + materials + "</color>　" : "";
            loot += "<color=#EFE6CC>精粹 " + game.essence[s] + "</color>　<color=#C3A6FF>◆ 结晶 " + game.crystals[s] + "</color>";
            string lamps = "";
            for (int i = 0; i < 7; i++) lamps += i < game.Progress(game.clearMasks[s]) ? "★" : "☆";
            lootText.text = loot + "　" + Gold(lamps) + "　<color=#FF9E52>" + game.DifficultyName() + "</color>";
        }
        if (objectiveText != null)
            objectiveText.text = Gold(game.Objective()) + "\n" + (Time.time < messageUntil ? localMessage : game.notice);
        if (partyText != null)
        {
            // Teammates by name; alone, the reader's own bar above already says everything.
            string party = "";
            for (int i = 0; i < 4; i++)
            {
                VRCPlayerApi member = VRCPlayerApi.GetPlayerById(game.rosterIds[i]);
                if (!Utilities.IsValid(member) || member.isLocal) continue;
                if (party.Length > 0) party += "　";
                party += (game.hostId == member.playerId ? "★" : "") + member.displayName + " " + Mathf.CeilToInt(game.health[i]);
            }
            if (game.pingUntil > game.Now())
            {
                string ping = game.pingKind == 0 ? "集合" : game.pingKind == 1 ? "危险" : game.pingKind == 2 ? "这里有机关" : "需要帮助";
                if (party.Length > 0) party += "　";
                party += "<color=#C3A6FF>标记：" + ping + "</color>";
            }
            // The last lines name the controls of the device actually in hand: how the weapon is called and the
            // backpack opened comes first, then the hand controls, and the dash has a line of its own. On desktop the
            // left button does what the trigger does, so it is named first; running is VRChat's own and needs no key
            // of the world's. In VR these lines are the camp's operation board's to show: the HUD itself is hidden.
            // In VR the blade presses what it strikes, where on desktop the eye points at it.
            VRCPlayerApi me = Networking.LocalPlayer;
            bool vr = Utilities.IsValid(me) && me.IsUserInVR();
            string controls = Soft(vr
                ? "左手抬到胸前　看生命、专注和目标　左腰的行囊扣　打开行囊（右摇杆上推 2 秒也行）\n持武器的手　扳机点按攻击，按住放技能　刀刃碰到或攻击打着机关 · 铁砧 · 界灯 · 秘藏就是按下　拿着盾的手　扳机格挡（盾在背后左肩后，伸手到肩后握姿拿起）\n右腰　药瓶　左腰　换位扣 · 扶起扣 · 行囊扣　跳跃键 闪避，冲出时无敌"
                : "左键 / J 攻击　右键 / L 格挡　K 技能　H 药　R 扶起　F 召唤\nTab / B 行囊　1 2 3 快捷位　空格 闪避　按住 Shift 跑步");
            partyText.text = party.Length > 0 ? party + "\n" + controls : controls;
        }
    }
}
