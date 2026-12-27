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
    [Tooltip("0 join,1 leave,2 chapter,3 continue,4 forge,5 refine,6 node,7 lamp,8 camp,9 potion,10 block,11 attack,12 skill,13 summon a quick slot,14 revive,15 call the weapon,17 collectible,18 loadout,19 trait,20 ping,21 sit,22 shortcut,23 craft,25 difficulty,26 hint wording,27 starter,28 off hand,29 a card of the backpack (argument = page × 100 + index), 31 a key of the stele")]
    public int action;
    public int argument;
    [Tooltip("1..7 for a region node; 0 means current chapter")]
    public int chapter;
    public bool triggerOnEnter;
    // A walk-in that is the way on from one stage only: -1 for any stage. The way into the mechanism's room brings the
    // party on from the forge's stage, and is nothing at any other: the same request would wake the guardian from the
    // sanctuary's stage, as the leader walks back from the forge through that room.
    public int onlyStage = -1;
    // A click zone is an invisible trigger volume that stands for something large and clickable, a chapter gate for
    // one: pressing it is the press of that thing's button. Ordinary entrance triggers are walked into, never pressed.
    public bool clickZone;
    // May be struck with a held weapon in VR: the blade's touch at speed is the press, as a click on it is. So are
    // the things of the world that a hand would cut or strike: mechanism nodes, an anvil, the fire, a boundary lamp, a
    // cache. Never what is only words, a seat, a key or a card (2026-12-27).
    public bool strike;
    // What VRChat shows while the eye or a hand rests on it, for a press that has no caption of its own.
    public string prompt;
    public float interactionRadius = 3f;
    // How far off a blow struck at a distance presses it: a weapon that shoots presses what it hits as far as its shot
    // flies (SLHPlayer.ShotPressReach), where a hand's press is held to interactionRadius + 1.
    public float strikeReach = 15f;
    public UnityEngine.UI.Text caption;
    public VRC.SDK3.Components.VRCStation station;
    public Transform destination;
    private float nextUse;

    public override void Interact() { Press(interactionRadius + 1f); }

    // The press of a blow struck at a distance (SLHPlayer.Struck): the same press, reached from as far as a shot flies.
    public void Strike() { Press(strikeReach); }

    private void Press(float reach)
    {
        if (game == null || Time.time < nextUse) return;
        if (onlyStage >= 0 && game.stage != onlyStage) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        if (Vector3.Distance(local.GetPosition(), transform.position) > reach) return;
        nextUse = Time.time + 0.25f;
        // Every button answers with a click, and the press is remembered so that the same click is not also a swing.
        if (player != null) { player.lastInteract = Time.time; player.PlayClick(); }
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

    // VRChat's own pointer has come to rest on this card of the backpack: the line under the grid says what it is,
    // until the pointer leaves it for the air.
    public void PointAt()
    {
        if (action == 29 && player != null && player.backpack != null) player.backpack.Hover(argument);
    }

    // And has left it: the line under the grid goes back to the page's own words.
    public void PointLeft()
    {
        if (action == 29 && player != null && player.backpack != null) player.backpack.Hover(-1);
    }
}
