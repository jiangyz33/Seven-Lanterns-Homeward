using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// One local pickup; its selected silhouette comes from the authoritative loadout.
// No ObjectSync is needed: other avatars use derived hand-mounted display models.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHWeapon : UdonSharpBehaviour
{
    public SLHPlayer player;
    public VRC_Pickup pickup;
    public Transform bladeTip;
    public float swingSpeed = 1.1f;
    public float swingDistance = 0.12f;
    public GameObject[] weaponModels = new GameObject[8];
    public GameObject shieldModel;
    public LineRenderer attackBeam;
    public ParticleSystem skillEffect;

    private Vector3 previousTip;
    private Vector3 swingStart;
    private float nextSwing;
    private float swingWindow;
    private float dropAt;
    private bool held;
    private bool charging;
    private float chargeStart;
    private int shownWeapon;
    private float attackUntil;
    private Quaternion[] modelRotations = new Quaternion[8];

    private void Start()
    {
        if (pickup == null) pickup = GetComponent<VRC_Pickup>();
        for (int i = 0; i < weaponModels.Length && i < 8; i++)
            if (weaponModels[i] != null) modelRotations[i] = weaponModels[i].transform.localRotation;
        if (bladeTip != null) { previousTip = bladeTip.position; swingStart = previousTip; }
        if (attackBeam != null) attackBeam.enabled = false;
        ShowWeapon(0);
    }

    private void Update()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || player == null) return;
        if (held && player.accepted && local.IsUserInVR() && bladeTip != null && !charging)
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
        if (!held && dropAt > 0 && Time.time >= dropAt) { dropAt = 0; Recall(); }
        if (Vector3.Distance(transform.position, local.GetPosition()) > 5 || transform.position.y < local.GetPosition().y - 3)
        { if (!held) Recall(); }
        if (attackBeam != null && Time.time > attackUntil) attackBeam.enabled = false;
        if (shownWeapon < weaponModels.Length && weaponModels[shownWeapon] != null)
        {
            float swing = Time.time < attackUntil ? Mathf.Sin((attackUntil - Time.time) * 15f) * 35f : 0;
            weaponModels[shownWeapon].transform.localRotation = modelRotations[shownWeapon] * Quaternion.Euler(-swing, 0, swing * 0.3f);
        }
    }

    public override void OnPickup()
    {
        held = true; dropAt = 0;
        if (bladeTip != null) { previousTip = bladeTip.position; swingStart = previousTip; }
    }
    public override void OnDrop() { held = false; charging = false; dropAt = Time.time + 0.6f; }
    public override void OnPickupUseDown()
    {
        if (player == null) return;
        if (shownWeapon == 4 || shownWeapon == 5)
        { charging = true; chargeStart = Time.time; }
        else player.Attack(false);
    }
    public override void OnPickupUseUp()
    {
        if (!charging || player == null) return;
        charging = false;
        player.Attack(Time.time - chargeStart >= (shownWeapon == 4 ? 0.75f : 0.65f));
    }

    public void Recall()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        if (pickup != null && held) pickup.Drop();
        held = false; charging = false; dropAt = 0;
        if (player != null && player.weaponHome != null && Vector3.Distance(player.weaponHome.position, local.GetPosition()) < 2.5f)
        {
            transform.position = player.weaponHome.position;
            transform.rotation = player.weaponHome.rotation;
        }
        else
        {
            transform.position = local.GetPosition() + local.GetRotation() * new Vector3(0.35f, 0.95f, 0.65f);
            transform.rotation = local.GetRotation();
        }
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null) { body.velocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        if (bladeTip != null) { previousTip = bladeTip.position; swingStart = previousTip; }
    }

    public void ShowWeapon(int weapon)
    {
        shownWeapon = Mathf.Clamp(weapon, 0, 7);
        for (int i = 0; i < weaponModels.Length; i++) if (weaponModels[i] != null) weaponModels[i].SetActive(i == shownWeapon);
        if (shieldModel != null) shieldModel.SetActive(shownWeapon == 0 || shownWeapon == 1 || shownWeapon == 2 || shownWeapon == 7);
        charging = false;
        if (held) Recall();
    }

    public void PlayAttack(bool skill, int target)
    {
        attackUntil = Time.time + 0.25f;
        if (skill && skillEffect != null) skillEffect.Play();
        if (attackBeam == null || player == null || player.game == null) return;
        if (shownWeapon == 2 || shownWeapon == 3 || shownWeapon == 5 || shownWeapon == 6 || shownWeapon == 7)
        {
            Vector3 origin = bladeTip != null ? bladeTip.position : transform.position;
            Vector3 end = origin + transform.forward * 4;
            if (target >= 0 && target < 7) end = player.game.enemyPositions[target] + Vector3.up;
            attackBeam.positionCount = 2; attackBeam.SetPosition(0, origin); attackBeam.SetPosition(1, end);
            Color color = shownWeapon == 3 ? Color.cyan : shownWeapon == 6 ? Color.yellow : shownWeapon == 5 ? Color.white : Color.green;
            attackBeam.startColor = color; attackBeam.endColor = color; attackBeam.enabled = true;
        }
    }
}
