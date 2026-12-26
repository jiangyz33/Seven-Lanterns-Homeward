using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// A one-shot item on the player's belt: the potion bottle, the quick-slot buckle, the rescue buckle or the buckle that
// opens the backpack. Grip it to use it; it lets go at once and hangs back on the belt, so the hand is free again for
// buttons and the guard. Every effect goes through the same local entry points the desktop keys use.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHGear : UdonSharpBehaviour
{
    public SLHGame game;
    public SLHPlayer player;
    public VRC_Pickup pickup;
    // 0 potion bottle, 1 quick-slot buckle, 2 rescue buckle, 3 the backpack's buckle.
    public int kind;
    // Where the item hangs, measured from the player's feet along the way they face. The bottle's is on the right hip,
    // apart from the buckles on the left (2026-12-26: at the front of the left hip it was taken by the grip that was
    // meant for the buckle that opens the backpack).
    public Vector3 hangOffset = new Vector3(.3f, .8f, .22f);
    public Vector3 hangTurn = Vector3.zero;

    private void Update()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        // The pickup is read through IsValid: one that is being destroyed is not null, and reading from it would
        // halt this behaviour for the rest of the visit.
        if (!Utilities.IsValid(local) || !Utilities.IsValid(pickup)) return;
        // The belt is for controllers. On desktop the same actions have keys, so the items stay out of the pickup ray.
        bool inVr = local.IsUserInVR();
        if (pickup.pickupable != inVr) pickup.pickupable = inVr;
        if (pickup.IsHeld) return;
        // Hang on the belt at hip height: use the body's yaw so a head turn does not drag the bottle around.
        Vector3 look = local.GetRotation() * Vector3.forward;
        look.y = 0f;
        if (look.sqrMagnitude < 0.01f) look = Vector3.forward;
        Quaternion facing = Quaternion.LookRotation(look);
        float follow = Mathf.Clamp01(Time.deltaTime * 14f);
        transform.position = Vector3.Lerp(transform.position, local.GetPosition() + facing * hangOffset, follow);
        transform.rotation = Quaternion.Slerp(transform.rotation, facing * Quaternion.Euler(hangTurn.x, hangTurn.y, hangTurn.z), follow);
    }

    public override void OnPickup()
    {
        if (player == null || game == null || !player.accepted || player.localSlot < 0) return;
        if (kind == 0) game.LocalAction(9, 0, 0);
        else if (kind == 1) player.CycleSlot();
        else if (kind == 2) player.GrabRevive();
        else player.ToggleBackpack();
        player.PlayClick();
        // Let go a couple of frames later, outside the pickup event itself.
        SendCustomEventDelayedFrames(nameof(Release), 2);
    }

    public void Release()
    {
        if (Utilities.IsValid(pickup) && pickup.IsHeld) pickup.Drop();
    }
}
