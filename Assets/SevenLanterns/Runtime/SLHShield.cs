using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// The traveller's shield for the left hand, a pickup as the weapons are. In VR it waits on the back, behind the left
// shoulder, while it is equipped, is taken up with the grip by a hand reached back over the shoulder, and comes back
// there by itself a moment after it is let go. Its trigger, held, is the guard, unless the hand points at one of the
// world's buttons.
// On desktop it is the first-person model at the lower left of the view, raised across it by the guard, as it always
// was. Nothing here touches the fight: the authority is told only whether the shield is in hand and where it waits,
// so that the others see it.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHShield : UdonSharpBehaviour
{
    public SLHGame game;
    public SLHPlayer player;
    public VRC_Pickup pickup;
    // One model for each shield that can go in the left hand, in the order of SLHPlayer.offHandItems; the one worn shows.
    public GameObject[] models = new GameObject[7];
    public int[] items = new int[7] { 20, 10, 11, 12, 17, 18, 19 };
    // Where it waits in VR while it is equipped and not in hand: on the back, behind the left shoulder, measured from
    // the eyes along the way the player faces (to the left, down and behind), so that it sits between the shoulders
    // of whatever avatar is worn. Its face is turned out, as a shield slung on the back is worn, its top leaning a
    // little away from the body, and its grip, on the inside, is what a hand reached back over the shoulder finds.
    // It used to wait beside the left hip, under the belt's buckles, and within reach of the same grip that was meant
    // for the potion or for the buckle that opens the backpack (2026-12-26, in a headset). Public, to be tuned where
    // no test can see it.
    public Vector3 waitOffset = new Vector3(-.24f, -.16f, -.22f);
    public Vector3 waitTurn = new Vector3(-10f, 180f, 0f);
    // Let go, it stays where the hand left it for this long, then comes back to its place.
    public float returnAfter = 1.5f;

    private bool held;
    // Whether a shield is worn at all: while none is, the whole object is out of the world.
    private bool worn;
    // Its way back to its place: from where it was left, over a little more than half a second.
    private bool gliding;
    private Vector3 glideFrom;
    private Quaternion glideTurn;
    private float glideSince;
    private int shownItem;
    private float returnAt;
    private Collider gripCollider;
    // Desktop view model: how far the guard is raised, eased; and whether the last frame was desktop's.
    private float guardRaise;
    private bool wasDesktop;

    public bool IsHeld() { return held; }
    public bool IsWorn() { return worn; }
    public int ShownItem() { return shownItem; }

    private void Start()
    {
        if (pickup == null) pickup = GetComponent<VRC_Pickup>();
    }

    // Driven by the player's own Update (SLHPlayer), not by one of its own: the object starts out of the world, and a
    // behaviour on an inactive object never runs, so it could never have brought itself back in.
    public void Tick()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || player == null || game == null) return;
        int s = player.localSlot;
        bool show = player.accepted && s >= 0 && game.OffHandShown(s);
        if (show != worn) { if (show) Wear(s); else PutAway(); }
        if (!worn) return;
        int item = game.OffHand(s);
        if (item != shownItem) Wear(s);
        bool inVr = local.IsUserInVR();
        // The pickup belongs to VR hands. On desktop the shield is a view model that never leaves the player, so it
        // is not offered for grabbing and its grip collider is taken out of the way of the Use ray. Every read of the
        // pickup goes through IsValid: a component that is being destroyed is not null, and reading from it would halt
        // this behaviour for the rest of the visit.
        if (Utilities.IsValid(pickup) && pickup.pickupable != inVr) pickup.pickupable = inVr;
        if (gripCollider == null) gripCollider = GetComponent<Collider>();
        if (gripCollider != null && gripCollider.enabled != inVr) gripCollider.enabled = inVr;
        if (!inVr) { wasDesktop = true; FollowHead(local); return; }
        // Out of the view model and into the world: it is put at once to its place on the back.
        if (wasDesktop) { wasDesktop = false; if (!held) Return(); }
        bool inHand = Utilities.IsValid(pickup) && pickup.IsHeld;
        // In hand, VRChat moves it. Let go, it stays where the hand left it for a moment and then comes back to the
        // back, following its owner once it is there.
        if (!inHand && Time.time >= returnAt)
        {
            if (!gliding) { gliding = true; glideSince = Time.time; glideFrom = transform.position; glideTurn = transform.rotation; }
            float k = Mathf.Clamp01((Time.time - glideSince) / 0.6f); k = k * k * (3f - 2f * k);
            transform.position = Vector3.Lerp(glideFrom, WaitSpot(local), k);
            transform.rotation = Quaternion.Slerp(glideTurn, WaitTurn(local), k);
        }
    }

    // Desktop view model. At rest the shield sits low in the lower left of the view, little more than its rim in
    // sight; the guard brings it up and across.
    private void FollowHead(VRCPlayerApi local)
    {
        guardRaise += ((player.Guarding() ? 1f : 0f) - guardRaise) * Mathf.Clamp01(Time.deltaTime * 14f);
        VRCPlayerApi.TrackingData head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 offset = new Vector3(-.4f + guardRaise * .06f, -.4f + guardRaise * .23f, .5f);
        Quaternion turn = Quaternion.Euler(-6f, 18f - guardRaise * 12f, 0f);
        transform.position = head.position + head.rotation * offset;
        transform.rotation = head.rotation * turn;
    }

    // Behind the left shoulder of the player as they stand, at the height of their own eyes and not of an average
    // one: a short avatar and a tall one carry it between the shoulders alike.
    private Vector3 WaitSpot(VRCPlayerApi local)
    {
        return local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position + Facing(local) * waitOffset;
    }
    private Quaternion WaitTurn(VRCPlayerApi local) { return Facing(local) * Quaternion.Euler(waitTurn.x, waitTurn.y, waitTurn.z); }
    // The way the player's body faces, level: the head may turn where it likes.
    private Quaternion Facing(VRCPlayerApi local)
    {
        Vector3 look = local.GetRotation() * Vector3.forward;
        look.y = 0f;
        if (look.sqrMagnitude < 0.01f) look = Vector3.forward;
        return Quaternion.LookRotation(look.normalized);
    }

    // The shield its owner wears, or another in its place: the model is swapped under the same pickup, so one held
    // stays in the hand. One newly worn comes at once to its place on the back, and the authority hears where.
    private void Wear(int s)
    {
        worn = true;
        int item = game.OffHand(s);
        if (item != shownItem)
        {
            shownItem = item;
            for (int i = 0; i < models.Length; i++)
                if (models[i] != null) models[i].SetActive(i < items.Length && items[i] == item);
        }
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (!held) Return();
        if (player != null) player.PlayPickup(true);
    }

    // No shield is worn: out of the world, and out of the hand if it was in one.
    public void PutAway()
    {
        worn = false;
        if (Utilities.IsValid(pickup) && held) pickup.Drop();
        held = false;
        if (player != null) player.ShieldTrigger(false, true);
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    // Called for: back to its place on the back, wherever it was left.
    public void Return()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        returnAt = 0f; gliding = false;
        transform.position = WaitSpot(local);
        transform.rotation = WaitTurn(local);
        if (player != null) player.ReportOffHandRest(false, transform.position);
    }

    public override void OnPickup()
    {
        held = true; gliding = false;
        // The authority is told the shield is in a hand, so that the others see it there and the guard counts it.
        if (player != null) { player.ReportOffHandRest(true, Vector3.zero); player.PlayPickup(Utilities.IsValid(pickup) && pickup.currentHand == VRC_Pickup.PickupHand.Left); }
    }

    // Let go: it stays where the hand left it for a moment, then comes back to the back by itself. A shield on the
    // floor is awkward to pick up, and is never what its owner meant.
    public override void OnDrop()
    {
        held = false;
        returnAt = Time.time + returnAfter;
        if (player != null) { player.ShieldTrigger(false, true); player.ReportOffHandRest(false, transform.position); }
    }

    // The trigger of the hand holding the shield is a press on whatever the hand points at, and the guard while it is
    // held, as the free hand's trigger is.
    public override void OnPickupUseDown()
    {
        if (player != null) player.ShieldTrigger(true, Utilities.IsValid(pickup) && pickup.currentHand == VRC_Pickup.PickupHand.Left);
    }
    public override void OnPickupUseUp()
    {
        if (player != null) player.ShieldTrigger(false, true);
    }
}
