using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

// The stele in the camp's far corner: six blank places for a code, and the keys to cut it with. It keeps only what
// was cut. Whether a code is the code is for the authority to say (SLHGame.RequestRedeem), and the answer comes back
// with the snapshot; nothing here knows it. It holds nothing anyone else needs to know.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHRedeemStele : UdonSharpBehaviour
{
    public SLHGame game;
    public SLHPlayer player;
    // The places of the code, each showing one digit cut into it or a blank mark; the line under them is the answer.
    public Text[] places = new Text[6];
    public Text answer;
    // The stele's light: a dim ember, red for a moment when it has answered, and red for good once it has given the staff.
    public Material glow;
    public AudioSource voice;
    public AudioClip keySound, deniedSound, givenSound;
    // What has been cut, and when the stele may next be asked: it takes one code in four seconds.
    private string cut = "";
    private float askAt;
    private int seenSerial = -1;
    private bool seen;
    private float hotUntil;
    private Color quiet = new Color(.5f, .1f, .08f), hot = new Color(1f, .28f, .2f);
    private Color blankMark = new Color(.55f, .5f, .42f), digit = new Color(.96f, .79f, .36f);

    private void Start()
    {
        Refresh();
        Say("");
    }

    // A key: 0..9 a digit, 10 wipes what was cut, 11 asks the stele about it.
    public void Press(int key)
    {
        if (game == null || player == null || !player.accepted || player.localSlot < 0) return;
        if (key >= 0 && key <= 9)
        {
            if (cut.Length >= places.Length) return;
            cut += key.ToString();
            Play(keySound, .7f);
        }
        else if (key == 10)
        {
            cut = "";
            Play(keySound, .5f);
        }
        else if (key == 11) Ask();
        Refresh();
    }

    private void Ask()
    {
        if (cut.Length != places.Length) { Say("刻满六个数字。"); return; }
        if (Time.time < askAt) { Say("石碑沉睡中。"); return; }
        int code;
        if (!int.TryParse(cut, out code)) return;
        askAt = Time.time + 4f;
        Say("……");
        NetworkCalling.SendCustomNetworkEvent(game, NetworkEventTarget.Owner, nameof(SLHGame.RequestRedeem), code);
    }

    private void Update()
    {
        if (game == null || player == null || !player.accepted || player.localSlot < 0) return;
        int slot = player.localSlot;
        // The authority's answer, by its number: it changes once for every code it was asked.
        int serial = game.redeemSerial[slot];
        if (!seen) { seen = true; seenSerial = serial; }
        if (serial != seenSerial)
        {
            seenSerial = serial;
            int reply = game.redeemAnswer[slot];
            cut = "";
            if (reply == 3)
            {
                hotUntil = Time.time + 3600f;
                Play(givenSound, 1f);
                Say("石碑裂开一道红光。\n爆裂法杖入行囊。");
                player.LocalNotice("爆裂法杖已收入行囊：打开行囊，把它放进快捷位。");
            }
            else if (reply == 2) { Play(deniedSound, .6f); Say("它早认得你了。"); }
            else { Play(deniedSound, .8f); hotUntil = Time.time + .5f; Say("石碑没有回应。"); }
            Refresh();
        }
        if (glow != null)
        {
            bool given = game.staffOwned[slot] != 0;
            bool warm = Time.time < hotUntil;
            float lift = given ? 1.2f : warm ? 1f : 0f;
            Color now = given || warm ? hot : quiet;
            glow.color = new Color(now.r * lift, now.g * lift, now.b * lift, 1f);
        }
    }

    // The places of the code: a digit in gold where one was cut, a faint mark where none was.
    private void Refresh()
    {
        for (int i = 0; i < places.Length; i++)
        {
            if (places[i] == null) continue;
            bool filled = i < cut.Length;
            places[i].text = filled ? cut.Substring(i, 1) : "·";
            places[i].color = filled ? digit : blankMark;
        }
    }

    private void Say(string words)
    {
        if (answer != null) answer.text = words;
    }

    private void Play(AudioClip clip, float volume)
    {
        if (voice != null && clip != null) voice.PlayOneShot(clip, volume);
    }
}
