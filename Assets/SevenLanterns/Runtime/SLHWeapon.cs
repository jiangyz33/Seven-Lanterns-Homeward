using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// One local pickup; its silhouette comes from the authoritative loadout. It exists only while its owner has summoned
// it: then it floats in front of them until a hand takes it, freely and in any grip, and floats where it is left. No
// ObjectSync is needed: other avatars see a derived model, in the hand or where its owner left it.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHWeapon : UdonSharpBehaviour
{
    public SLHPlayer player;
    public VRC_Pickup pickup;
    public Transform bladeTip;
    public float swingSpeed = 1.1f;
    public float swingDistance = 0.12f;
    // How fast the tip must move, in metres a second, for the blade to strike what it touches: a blade laid to rest
    // on a thing, or carried slowly past it, presses nothing; a cut or a thrust does.
    public float strikeSpeed = 0.6f;
    // One model for every weapon id (the round shield's id among them, empty); only the equipped one is shown.
    public GameObject[] weaponModels = new GameObject[SLHGame.WeaponCount];
    public ParticleSystem skillEffect;
    // Local-only effects: a ribbon that follows the blade tip, sparks where a hit lands, a ring for skills. What
    // strikes at a distance is drawn by SLHCombatFX as a shot that flies (Loose), not from here as a line: the line
    // that was drawn from the tip to the mark, and left there, is gone (2026-12-26).
    public LineRenderer slashTrail;
    public ParticleSystem hitEffect;
    public GameObject skillRing;
    public Material ringMaterial;
    // Motes of the weapon's light that rise from it while it floats untended: a thing waiting to be taken.
    public ParticleSystem aura;
    // The hidden staff's burst gathering at its tip while its skill is held for.
    public MeshRenderer chargeOrb;

    private Vector3 previousTip;
    private Vector3 swingStart;
    private float nextSwing;
    private float swingWindow;
    // The blow that presses: one a cut on a thing, and not again on the same thing until the blade has left it or come
    // to rest on it. Another thing met on the way may be struck at once.
    private bool strikeArmed = true;
    private SLHInteraction struckThing;
    private float nextStrike;
    // What the blade may meet: never the view models, the player layers or pickups, as for the press of the eye
    // (SLHPlayer.AimMask).
    private const int StrikeMask = ~((1 << 2) | (1 << 9) | (1 << 10) | (1 << 13) | (1 << 21));
    private bool held;
    // Trigger held: a tap attacks at once, keeping it down casts the skill once the hold is long enough.
    private bool useHeld;
    private float useStarted;
    private bool skillFired;
    public const float HoldForSkill = 0.6f;
    // How long one swing of the desktop view model takes.
    private const float SwingTime = 0.3f;
    private int shownWeapon;
    // Whether the weapon is summoned at all. While it is not, the whole object is out of the world.
    private bool summoned;
    private float attackUntil;
    private float trailUntil;
    private float ringUntil;
    private Quaternion[] modelRotations = new Quaternion[SLHGame.WeaponCount];
    private Color ringTint;
    // Where the weapon floats untended. The place is fixed in the world: it never follows its owner, so a weapon
    // left behind stays behind until it is called for again.
    private Vector3 floatAnchor;
    private Quaternion floatTurn;
    private bool floating;
    // How it is offered when called: an arm's length ahead, a little to the right, at chest height, the blade up and
    // leaning back towards the hand that will take it.
    public const float Reach = 0.9f, Height = 1.22f, Side = 0.22f;
    // Desktop view model: how far the guard is raised, eased.
    private float guardPose;
    private Collider gripCollider;

    public bool IsHeld() { return held; }
    public bool IsSummoned() { return summoned; }
    public int ShownWeapon() { return shownWeapon; }

    private void Start()
    {
        if (pickup == null) pickup = GetComponent<VRC_Pickup>();
        for (int i = 0; i < weaponModels.Length && i < SLHGame.WeaponCount; i++)
            if (weaponModels[i] != null) modelRotations[i] = weaponModels[i].transform.localRotation;
        if (bladeTip != null) { previousTip = bladeTip.position; swingStart = previousTip; }
        if (slashTrail != null) slashTrail.enabled = false;
        if (skillRing != null) skillRing.SetActive(false);
    }

    private void Update()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || player == null) return;
        bool inVr = local.IsUserInVR();
        // The pickup belongs to VR hands. On desktop the weapon is a view model that never leaves the player,
        // so it is not offered for grabbing and its grip collider is taken out of the way of the Use ray.
        // Every read of the pickup goes through IsValid: a component that is being destroyed is not null, and
        // reading from it would halt this behaviour for the rest of the visit.
        if (Utilities.IsValid(pickup) && pickup.pickupable != inVr) pickup.pickupable = inVr;
        if (gripCollider == null) gripCollider = GetComponent<Collider>();
        if (gripCollider != null && gripCollider.enabled != inVr) gripCollider.enabled = inVr;
        bool firstPerson = player.accepted && !inVr;
        if (held && player.accepted && inVr && bladeTip != null)
        {
            Vector3 tip = bladeTip.position;
            float speed = Vector3.Distance(tip, previousTip) / Mathf.Max(0.001f, Time.deltaTime);
            // A real swing strikes at an enemy, but not while the trigger is held: the hold casts the skill.
            if (!useHeld)
            {
                if (Time.time > swingWindow) { swingStart = previousTip; swingWindow = Time.time + 0.35f; }
                if (speed >= swingSpeed && Vector3.Distance(tip, swingStart) >= swingDistance && Time.time >= nextSwing)
                {
                    nextSwing = Time.time + (player.game.combat != null ? player.game.combat.WeaponCooldown(shownWeapon) : 0.65f);
                    swingStart = tip; swingWindow = Time.time + 0.35f;
                    player.SwingAttack();
                }
            }
            // What the blade touches, it presses: with the trigger held or not.
            StrikeFromBlade();
            previousTip = tip;
        }
        // Hold the trigger to cast: the skill goes out by itself once the hold is long enough and the weapon's
        // own cooldown since the tap has run out, so a slow weapon never swallows the cast.
        if (useHeld && held && !skillFired && Time.time - useStarted >= HoldForSkill && player != null && player.SkillReady())
        {
            skillFired = true;
            player.Attack(true);
        }
        // Untended, the weapon hangs where it is, rising and falling a little and turning slowly where it hangs:
        // a thing waiting to be taken, and not something that walks after its owner.
        if (floating && !held)
        {
            float t = Time.time;
            transform.position = floatAnchor + Vector3.up * (Mathf.Sin(t * 1.6f) * 0.02f);
            transform.rotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.9f) * 18f, 0f) * floatTurn;
        }
        if (aura != null)
        {
            bool glowing = floating && !held;
            if (glowing != aura.isPlaying) { if (glowing) aura.Play(); else aura.Stop(); }
        }
        if (firstPerson) FollowHead(local);
        // In VR the hand is the animation: the model never turns inside the fist. On desktop the swing is posed
        // by FollowHead, so the model is only put back to rest.
        if (shownWeapon < weaponModels.Length && weaponModels[shownWeapon] != null && !firstPerson)
            weaponModels[shownWeapon].transform.localRotation = modelRotations[shownWeapon];
        if (slashTrail != null)
        {
            if (Time.time < attackUntil && bladeTip != null)
            {
                for (int i = slashTrail.positionCount - 1; i > 0; i--) slashTrail.SetPosition(i, slashTrail.GetPosition(i - 1));
                slashTrail.SetPosition(0, bladeTip.position);
            }
            slashTrail.enabled = Time.time < trailUntil;
        }
        if (skillRing != null)
        {
            if (Time.time < ringUntil)
            {
                float k = 1f - (ringUntil - Time.time) / 0.5f;
                skillRing.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 3.6f, k);
                // It fades by its light, not its alpha: the additive shader adds and never reads an alpha.
                float fade = 1f - k;
                if (ringMaterial != null) ringMaterial.color = new Color(ringTint.r * fade, ringTint.g * fade, ringTint.b * fade, 1f);
            }
            else if (skillRing.activeSelf) skillRing.SetActive(false);
        }
        AnimateCharge(Time.time);
    }

    // The hidden staff gathers its burst at its tip while its skill is being held for, in VR and on desktop alike: a
    // crimson ball swelling over the hold, gone the moment the cast leaves or the hold is let go.
    private void AnimateCharge(float t)
    {
        if (chargeOrb == null) return;
        float since = useHeld && !skillFired ? t - useStarted : player != null ? player.HoldSince() : -1f;
        bool charging = summoned && shownWeapon == SLHGame.Staff && since >= 0f && t - since >= 0.2f;
        if (!charging)
        {
            if (chargeOrb.gameObject.activeSelf) chargeOrb.gameObject.SetActive(false);
            return;
        }
        float k = Mathf.Clamp01((t - since - 0.2f) / 0.5f);
        chargeOrb.transform.position = bladeTip != null ? bladeTip.position : transform.position;
        chargeOrb.transform.localScale = Vector3.one * (.1f + .45f * k) * (1f + .08f * Mathf.Sin(t * 40f));
        Material skin = chargeOrb.sharedMaterial;
        if (skin != null) skin.SetFloat("_Power", 1.2f + 1.6f * k);
        if (!chargeOrb.gameObject.activeSelf) chargeOrb.gameObject.SetActive(true);
    }

    // Desktop view model. At rest the weapon sits in the lower right of the view with the blade forward. A swing is
    // a diagonal cut in three parts: the blade goes up and back past the right shoulder, sweeps down and across to
    // the left through the middle of the view, then comes back to rest. The guard stands the blade up beside the
    // view, out of the middle of it. A ranged weapon only kicks back.
    private void FollowHead(VRCPlayerApi local)
    {
        guardPose += ((player.Guarding() ? 1f : 0f) - guardPose) * Mathf.Clamp01(Time.deltaTime * 12f);
        bool swinging = Time.time < attackUntil;
        float k = swinging ? Mathf.Clamp01(1f - (attackUntil - Time.time) / SwingTime) : 1f;
        bool ranged = player.game != null && player.game.combat != null && player.game.combat.IsRanged(shownWeapon);
        float wind = 0f, cut = 0f, kick = 0f;
        if (swinging && ranged) kick = Mathf.Max(0f, 1f - k / 0.45f);
        else if (swinging)
        {
            if (k < 0.25f) wind = Ease(k / 0.25f);
            else if (k < 0.6f) { float c = Ease((k - 0.25f) / 0.35f); wind = 1f - c; cut = c; }
            else cut = 1f - Ease((k - 0.6f) / 0.4f);
        }
        float bob = Mathf.Sin(Time.time * 1.7f) * .006f;
        Vector3 offset = new Vector3(.33f - guardPose * .03f + wind * .06f - cut * .2f, -.3f + guardPose * .04f + wind * .1f - cut * .04f + bob,
            .5f - wind * .1f + cut * .14f - kick * .1f);
        Quaternion turn = Quaternion.Euler(-8f - guardPose * 47f - wind * 75f + cut * 48f + kick * 7f,
            -9f - guardPose * 11f + wind * 30f - cut * 62f, guardPose * -15f + wind * 25f - cut * 50f);
        VRCPlayerApi.TrackingData head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        transform.position = head.position + head.rotation * offset;
        transform.rotation = head.rotation * turn;
        if (shownWeapon < weaponModels.Length && weaponModels[shownWeapon] != null)
            weaponModels[shownWeapon].transform.localRotation = modelRotations[shownWeapon];
    }

    // A phase of the swing eased in and out, so the blade leaves and arrives without a jerk.
    private float Ease(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    // The blade against the world: the blade as it stands, from the guard to the tip, and the way the tip came since
    // the last frame, so that a cut passing through between two frames is seen. What they meet is one of the things a
    // blow presses (SLHInteraction.strike), and only while the tip moves: slower than half the striking speed the
    // blade is at rest, and a blade at rest presses nothing. One blow is one press on a thing: the blade must leave
    // it or come to rest on it before it strikes the same thing again, and never twice within a third of a second;
    // another thing met on the way, a second node in one sweep, is struck at once. The press is the thing's own,
    // with every check a click has (SLHPlayer.Struck).
    public void StrikeFromBlade()
    {
        if (!held || bladeTip == null || player == null) return;
        Vector3 tip = bladeTip.position;
        float speed = Vector3.Distance(tip, previousTip) / Mathf.Max(0.001f, Time.deltaTime);
        if (speed < strikeSpeed * 0.5f) { strikeArmed = true; return; }
        // What the blade meets is looked for first, armed or not: leaving the thing arms the blade again.
        SLHInteraction thing = null;
        Vector3 guard = transform.position;
        if (Vector3.Distance(guard, tip) > 0.05f) thing = StruckAlong(guard, tip);
        if (thing == null)
        {
            Vector3 way = tip - previousTip; float travelled = way.magnitude;
            if (travelled > 0.005f) thing = StruckAlong(previousTip, tip);
        }
        if (thing == null) { strikeArmed = true; struckThing = null; return; }
        // Another thing than the one last struck may be struck at once: a sweep through two nodes presses both.
        if (thing != struckThing) strikeArmed = true;
        if (!strikeArmed || Time.time < nextStrike) return;
        // Met, but not yet struck: a blade moving at less than the striking speed waits where it is, armed.
        if (speed < strikeSpeed) return;
        strikeArmed = false; struckThing = thing; nextStrike = Time.time + 0.35f;
        player.Struck(thing, tip);
    }

    // What the blade, taken as a thin capsule from `from` to `to`, lies in or passes into: the nearest thing a blow
    // presses. Asked of the physics engine as an overlap and not as a ray, for a ray that starts inside a volume
    // never reports it, and the hand may well be inside the wide volumes of a lamp or a forge (ClientSim, 2026-12-27:
    // the blade lay in the lamp's volume and a ray met only its pedestal). Nearest by the thing's bounds to the tip:
    // the thing whose bounds hold the tip is nearest of all.
    private Collider[] metByBlade = new Collider[32];
    private SLHInteraction StruckAlong(Vector3 from, Vector3 to)
    {
        int found = Physics.OverlapCapsuleNonAlloc(from, to, 0.05f, metByBlade, StrikeMask, QueryTriggerInteraction.Collide);
        SLHInteraction nearest = null; float nearestDistance = 1e9f;
        for (int i = 0; i < found && i < metByBlade.Length; i++)
        {
            // A result can name a collider that is gone in the same frame (SLHPlayer.AimedButton): it is passed over.
            Collider struck = metByBlade[i];
            if (!Utilities.IsValid(struck)) continue;
            SLHInteraction button = struck.GetComponentInParent<SLHInteraction>();
            if (button == null || !button.strike) continue;
            float distance = struck.bounds.SqrDistance(to);
            if (distance >= nearestDistance) continue;
            nearest = button; nearestDistance = distance;
        }
        return nearest;
    }

    public override void OnPickup()
    {
        held = true; floating = false;
        if (bladeTip != null) { previousTip = bladeTip.position; swingStart = previousTip; }
        // The authority is told where the weapon is, so that the others see it in its owner's hand.
        if (player != null) player.ReportWeaponRest(true, Vector3.zero);
        // The pickup is checked with IsValid before its hand is read: the event can arrive for one being destroyed.
        if (player != null) player.PlayPickup(Utilities.IsValid(pickup) && pickup.currentHand == VRC_Pickup.PickupHand.Left);
    }

    // Let go: the weapon stays where the hand left it, standing upright and hanging in the air. It is not pulled
    // back to its owner; they call for it when they want it again.
    public override void OnDrop()
    {
        held = false; useHeld = false;
        VRCPlayerApi local = Networking.LocalPlayer;
        Vector3 look = Utilities.IsValid(local) ? local.GetRotation() * Vector3.forward : Vector3.forward;
        look.y = 0f;
        if (look.sqrMagnitude < 0.01f) look = Vector3.forward;
        Settle(transform.position, Quaternion.LookRotation(look.normalized));
    }

    // The trigger of the hand holding the weapon is a press on whatever the hand points at, and a swing only when
    // it points at anything else; keeping it down casts the skill after HoldForSkill seconds. What it points at is
    // read for the attack too (PressAimedButton's third word): a thing a blow presses that the weapon's attack would
    // reach is struck by the attack, not pressed.
    public override void OnPickupUseDown()
    {
        if (player == null) return;
        bool leftHand = Utilities.IsValid(pickup) && pickup.currentHand == VRC_Pickup.PickupHand.Left;
        if (player.PressAimedButton(true, leftHand, true)) return;
        useHeld = true; useStarted = Time.time; skillFired = false;
        player.AttackFrom(false, true, leftHand);
    }
    public override void OnPickupUseUp() { useHeld = false; }

    // Called for: the weapon comes to float in front of its owner, wherever it was left.
    public void Recall()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || !summoned) return;
        if (Utilities.IsValid(pickup) && held) pickup.Drop();
        held = false; useHeld = false;
        Vector3 look = local.GetRotation() * Vector3.forward;
        look.y = 0f;
        if (look.sqrMagnitude < 0.01f) look = Vector3.forward;
        Quaternion facing = Quaternion.LookRotation(look.normalized);
        Vector3 ahead = facing * new Vector3(Side, Height, Reach);
        Settle(local.GetPosition() + ahead, facing);
    }

    // Stand at a place, blade up and turned to face its owner, and tell the others where it hangs.
    private void Settle(Vector3 position, Quaternion facing)
    {
        floatAnchor = position;
        floatTurn = facing * Quaternion.Euler(-108f, 0f, 0f);
        transform.position = position;
        transform.rotation = floatTurn;
        floating = true;
        // The body is kinematic: it goes where it is put and nowhere else, so there is no velocity to still.
        if (bladeTip != null) { previousTip = bladeTip.position; swingStart = previousTip; }
        if (player != null) player.ReportWeaponRest(false, position);
    }

    // The weapon its owner has summoned, or none. While none is summoned the object is not in the world at all:
    // a player keeps one weapon, and only while they have called for it.
    public void ShowWeapon(int weapon, bool isOut)
    {
        shownWeapon = Mathf.Clamp(weapon, 0, SLHGame.WeaponCount - 1);
        for (int i = 0; i < weaponModels.Length; i++) if (weaponModels[i] != null) weaponModels[i].SetActive(i == shownWeapon);
        // The shield is no longer part of the weapon: it is a pickup of its own for the left hand (SLHShield).
        useHeld = false;
        if (!isOut)
        {
            if (Utilities.IsValid(pickup) && held) pickup.Drop();
            held = false; floating = false;
            if (gameObject.activeSelf) gameObject.SetActive(false);
            summoned = false;
            return;
        }
        summoned = true;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        Recall();
    }

    // Each weapon's skill ring carries its own light.
    private void TintRing()
    {
        switch (shownWeapon)
        {
            case 0: ringTint = new Color(1f, 0.78f, 0.36f); break;
            case 1: ringTint = new Color(0.62f, 1f, 0.56f); break;
            case 2: ringTint = new Color(0.56f, 1f, 0.90f); break;
            case 3: ringTint = new Color(0.50f, 0.96f, 1f); break;
            case 4: ringTint = new Color(1f, 0.52f, 0.16f); break;
            case 5: ringTint = new Color(0.86f, 0.80f, 1f); break;
            case 6: ringTint = new Color(1f, 0.96f, 0.62f); break;
            case SLHGame.Staff: ringTint = new Color(1f, 0.22f, 0.18f); break;
            default: ringTint = new Color(1f, 0.80f, 0.40f); break;
        }
    }

    public void PlayAttack(bool skill, int target)
    {
        if (!summoned) return;
        BeginAttack(skill);
        // Every weapon that strikes at a distance looses a shot: it flies from the tip to the mark and breaks there, in
        // its own time (SLHCombatFX). Nothing is drawn from the weapon, no ribbon follows a tip that only kicks back,
        // and the sparks at the mark rise when the shot arrives and not before.
        bool ranged = player != null && player.game != null && player.game.combat != null && player.game.combat.IsRanged(shownWeapon);
        if (ranged)
        {
            if (!skill && player.combatFX != null)
            {
                Vector3 origin = bladeTip != null ? bladeTip.position : transform.position;
                Vector3 end = origin + transform.forward * 4;
                if (target >= 0 && target < 7) end = player.game.enemyPositions[target] + Vector3.up * (target == 6 ? 2.2f * SLHEnemyView.GuardianScale : 1f);
                player.combatFX.LooseAt(shownWeapon, origin, end, target);
            }
        }
        else if (player != null && player.game != null && target >= 0 && target < 7 && hitEffect != null)
        {
            hitEffect.transform.position = player.game.enemyPositions[target] + Vector3.up * (target == 6 ? 1.5f * SLHEnemyView.GuardianScale : 1f);
            hitEffect.Emit(skill ? 26 : 12);
            if (player.combatFX != null) player.combatFX.Strike(shownWeapon, player.game.enemyPositions[target] + Vector3.up);
        }
        SkillRing(skill);
    }

    // The pose and the light of an attack without its shot or its sparks: for a shot loosed elsewhere, at a thing a
    // blow presses (SLHPlayer.StrikeByAttack).
    public void PlayStrike(bool skill)
    {
        if (!summoned) return;
        BeginAttack(skill);
        SkillRing(skill);
    }

    private void SkillRing(bool skill)
    {
        if (skill && skillRing != null)
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            skillRing.transform.position = (Utilities.IsValid(local) ? local.GetPosition() : transform.position) + Vector3.up * 0.06f;
            ringUntil = Time.time + 0.5f;
            skillRing.SetActive(true);
        }
    }

    private void BeginAttack(bool skill)
    {
        attackUntil = Time.time + SwingTime;
        TintRing();
        // The trail and the sparks carry the element of the weapon that makes them.
        Color element = player != null && player.combatFX != null ? player.combatFX.Element(shownWeapon) : new Color(1f, .84f, .46f);
        // The tail of the trail is a fifth of the light of its head (the additive shader reads no alpha).
        if (slashTrail != null) { slashTrail.startColor = element; slashTrail.endColor = new Color(element.r * .2f, element.g * .2f, element.b * .2f, 1f); }
        if (hitEffect != null)
        {
            ParticleSystem.MainModule sparksMain = hitEffect.main;
            sparksMain.startColor = new ParticleSystem.MinMaxGradient(element);
        }
        // A blade's ribbon is drawn from the tip; a weapon that only kicks back has none.
        bool ranged = player != null && player.game != null && player.game.combat != null && player.game.combat.IsRanged(shownWeapon);
        if (slashTrail != null && bladeTip != null && !ranged)
        {
            for (int i = 0; i < slashTrail.positionCount; i++) slashTrail.SetPosition(i, bladeTip.position);
            slashTrail.enabled = true; trailUntil = Time.time + 0.46f;
        }
        if (skill && skillEffect != null) skillEffect.Play();
    }
}
