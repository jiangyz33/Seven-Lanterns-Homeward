using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// All buttons, puzzle nodes and optional entrance triggers use this one adapter.
// No interaction ever edits synchronized fields directly.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHInteraction : UdonSharpBehaviour
{
    public SLHGame game;
    public SLHPlayer player;
    [Tooltip("0 join,1 leave,2 chapter,3 continue,4 forge,5 refine,6 node,7 lamp,8 camp,9 potion,10 block,11 attack,12 skill,13 slot,14 revive,15 recall,16 assist,17 collectible,18 loadout,19 trait,20 ping")]
    public int action;
    public int argument;
    [Tooltip("1..7 for a region node; 0 means current chapter")]
    public int chapter;
    public bool triggerOnEnter;
    public float interactionRadius = 3f;
    public UnityEngine.UI.Text caption;
    public VRC.SDK3.Components.VRCStation station;
    public Transform destination;
    private float nextUse;

    public override void Interact()
    {
        if (game == null || Time.time < nextUse) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        if (Vector3.Distance(local.GetPosition(), transform.position) > interactionRadius + 1f) return;
        nextUse = Time.time + 0.25f;
        if (action == 21 && station != null) { station.UseStation(local); return; }
        if (action == 22)
        {
            SLHPlayer participant = player != null ? player : game.localPlayer;
            if (participant == null || !participant.restored || !participant.accepted || destination == null) return;
            if (chapter != game.chapter || game.stage < 6 || !game.SafeToEquip() || game.FindSlot(local.playerId) < 0) return;
            local.TeleportTo(destination.position, destination.rotation);
            return;
        }
        game.LocalAction(action, argument, chapter);
    }

    public override void OnPlayerTriggerEnter(VRCPlayerApi entering)
    {
        if (triggerOnEnter && Utilities.IsValid(entering) && entering.isLocal) Interact();
    }
}
