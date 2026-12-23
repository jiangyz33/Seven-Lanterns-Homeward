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
    // One model for every weapon id (the round shield's id among them, empty); only the equipped one is shown.
    public GameObject[] weaponModels = new GameObject[SLHGame.WeaponCount];
    public LineRenderer attackBeam;
    public ParticleSystem skillEffect;
    // Local-only effects: a ribbon that follows the blade tip, sparks where a hit lands, a ring for skills.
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
        if (attackBeam != null) attackBeam.enabled = false;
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
        if (held && player.accepted && inVr && bladeTip != null && !useHeld)
        {
            Vector3 tip = bladeTip.position;
            float speed = Vector3.Distance(tip, previousTip) / Mathf.Max(0.001f, Time.deltaTime);
            if (Time.time > swingWindow) { swingStart = previousTip; swingWindow = Time.time + 0.35f; }
            if (speed >= swingSpeed && Vector3.Distance(tip, swingStart) >= swingDistance && Time.time >= nextSwing)
            {
                nextSwing = Time.time + (player.game.combat != null ? player.game.combat.WeaponCooldown(shownWeapon) : 0.65f);
                swingStart = tip; swingWindow = Time.time + 0.35f;
                player.SwingAttack();
            }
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
        if (attackBeam != null && Time.time > attackUntil) attackBeam.enabled = false;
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
    // it points at anything else; keeping it down casts the skill after HoldForSkill seconds.
    public override void OnPickupUseDown()
    {
        if (player == null) return;
        if (player.PressAimedButton(true, Utilities.IsValid(pickup) && pickup.currentHand == VRC_Pickup.PickupHand.Left)) return;
        useHeld = true; useStarted = Time.time; skillFired = false;
        player.Attack(false);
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
        if (slashTrail != null && bladeTip != null)
        {
            for (int i = 0; i < slashTrail.positionCount; i++) slashTrail.SetPosition(i, bladeTip.position);
            slashTrail.enabled = true; trailUntil = Time.time + 0.46f;
        }
        if (skill && skillEffect != null) skillEffect.Play();
        if (target >= 0 && target < 7 && hitEffect != null && player != null && player.game != null)
        {
            hitEffect.transform.position = player.game.enemyPositions[target] + Vector3.up * (target == 6 ? 1.5f : 1f);
            hitEffect.Emit(skill ? 26 : 12);
            if (player.combatFX != null) player.combatFX.Strike(shownWeapon, player.game.enemyPositions[target] + Vector3.up);
        }
        if (skill && skillRing != null)
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            skillRing.transform.position = (Utilities.IsValid(local) ? local.GetPosition() : transform.position) + Vector3.up * 0.06f;
            ringUntil = Time.time + 0.5f;
            skillRing.SetActive(true);
        }
        if (attackBeam == null || player == null || player.game == null) return;
        // Every weapon that strikes at a distance draws its line to the target.
        bool ranged = player.game.combat != null ? player.game.combat.IsRanged(shownWeapon)
            : (shownWeapon == 2 || shownWeapon == 3 || shownWeapon == 5 || shownWeapon == 6 || shownWeapon == 7);
        if (ranged)
        {
            Vector3 origin = bladeTip != null ? bladeTip.position : transform.position;
            Vector3 end = origin + transform.forward * 4;
            if (target >= 0 && target < 7) end = player.game.enemyPositions[target] + Vector3.up;
            attackBeam.positionCount = 2; attackBeam.SetPosition(0, origin); attackBeam.SetPosition(1, end);
            Color color = shownWeapon == 3 ? Color.cyan : shownWeapon == 6 ? Color.yellow : shownWeapon == 5 ? Color.white
                : shownWeapon == 13 ? new Color(0.72f, 1f, 0.55f) : shownWeapon == 16 ? new Color(1f, 0.88f, 0.5f)
                : shownWeapon == 19 ? new Color(0.6f, 1f, 0.9f) : shownWeapon == 12 ? new Color(0.6f, 0.9f, 1f)
                : shownWeapon == SLHGame.Staff ? new Color(1f, 0.25f, 0.2f) : Color.green;
            attackBeam.startColor = color; attackBeam.endColor = color; attackBeam.enabled = true;
        }
    }
}
