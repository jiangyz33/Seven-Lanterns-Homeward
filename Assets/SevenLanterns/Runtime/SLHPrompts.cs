using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

// The floating words of the route: every line that hangs in the air over something a traveller may press, or may
// stop and read. Each turns about its upright to face the reader, and shows only within its reach: a room says what
// is in it to whoever walks up to it, and nothing to whoever is far off. The words themselves are not this script's:
// the authority rewrites them (SLHGame), as it rewrote the boards and buttons that stood here before.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHPrompts : UdonSharpBehaviour
{
    // Every floating line, and how far off, in metres, it can be read: one reach to a line.
    public Text[] lines = new Text[10];
    public float[] reach = new float[10];
    // How often the lines are turned and shown or hidden. Every frame is more than they need.
    public float interval = 0.1f;
    private float next;

    private void Update()
    {
        if (Time.time < next || lines == null || reach == null) return;
        next = Time.time + interval;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        // The eye's own place, in VR as on a desk: it is the eye that reads.
        Vector3 head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        for (int i = 0; i < lines.Length && i < reach.Length; i++)
        {
            Text line = lines[i];
            if (line == null) continue;
            Transform place = line.transform;
            Vector3 away = place.position - head;
            bool show = away.magnitude <= reach[i];
            if (line.enabled != show) line.enabled = show;
            // About the upright only: a line that tipped with the eye read aslant from below.
            away.y = 0f;
            if (show && away.sqrMagnitude > 0.01f) place.rotation = Quaternion.LookRotation(away);
        }
    }
}
