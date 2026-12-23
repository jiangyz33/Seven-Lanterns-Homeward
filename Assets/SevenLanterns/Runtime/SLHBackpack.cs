using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

// The traveller's backpack. In VR a strip always stands at the traveller's waist: the bars, the three quick slots,
// the card that opens the pack and the objective; the pack itself, opened, stands an arm's length in front of the
// player and stays where it was put. On desktop there is no body to stand a strip before, the HUD carries the bars,
// and the pack stands in front as it does in VR. The panel rewrites its cards from the authoritative snapshot; every choice goes
// through the same local entry points the keys and the world's buttons use. It holds nothing of its own that the
// others need to know.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHBackpack : UdonSharpBehaviour
{
    public SLHGame game;
    public SLHPlayer player;
    // The whole panel: shown while the backpack is open and placed every frame. The title names it.
    public GameObject panel;
    public Text title;
    // Pages: 0 weapons, 1 the left hand, 2 refinement and traits, 3 crafting, 4 the hints.
    public SLHInteraction[] tabs = new SLHInteraction[5];
    public Text[] tabCaptions = new Text[5];
    // Twelve cards: the press, the caption, the class icon and the background. What each stands for is kept in
    // cardKind and cardValue, rewritten with the captions.
    public SLHInteraction[] cards = new SLHInteraction[12];
    public Text[] cardCaptions = new Text[12];
    public Image[] cardIcons = new Image[12];
    public Image[] cardBacks = new Image[12];
    // Class icons in the order of SLHGame.WeaponFamily: melee, ranged, support, heavy, swift, shield, then the hand, the bag
    // and the hidden staff's.
    public Sprite[] classIcons = new Sprite[9];
    // The quick bar under the weapons: the three quick slots, and a card that puts the summoned weapon away.
    public SLHInteraction[] quickCards = new SLHInteraction[3];
    public Text[] quickCaptions = new Text[3];
    public SLHInteraction previousCard, nextCard, closeCard, dismissCard;
    public Text previousCaption, nextCaption, closeCaption, dismissCaption;
    public Text info;
    // The strip, always with the traveller in VR, standing at their waist: the bars and their numbers, the three
    // quick slots, the card that opens the pack in front of them, and the objective, or for a while a notice.
    public GameObject wrist;
    public Image wristHealthFill, wristFocusFill, wristDashFill;
    public Text wristHealthText, wristFocusText, wristPotionText, wristObjective;
    public SLHInteraction[] wristQuick = new SLHInteraction[3];
    public Text[] wristQuickCaptions = new Text[3];
    public SLHInteraction wristOpen;
    // The twelve crafted pieces, blades and far weapons first and shields after, as the gallery used to stand.
    public int[] craftOrder = { 14, 8, 9, 15, 13, 16, 10, 11, 12, 17, 18, 19 };
    // Where the strip stands in VR, for whoever has to tune it where no test can see it. It once lay along the left
    // wrist, and in a headset it sat in the palm of whoever holds a controller the usual way, where no finger reached
    // a card of it (2026-12-23): it stands before the body now, this far to the left of its middle line and this far
    // forward of it, in metres, its centre this fraction of the eye's height above the feet (the waist of a traveller
    // whose eye is 1.6 m up, and lower for a shorter one); it leans back this many degrees, as a lectern does, so that
    // the eye reads it from above; and it is drawn this many times its built size of 16 by 6.6 cm. For an eye 1.6 m
    // up it is 0.84 m away, twice and a half as far as a wrist is: at the wrist's size its smallest line would have
    // been 0.4 degrees high, a blur (the first posing of it, at 1.6 times, was 0.6). It turns with the body, not with
    // the eye: the eye may turn this many degrees either way before the strip follows, and then it swings round at
    // this many degrees a second, so that it keeps still under a hand while the eye only looks about. Public, so
    // that they can be tuned in a headset.
    public float waistLeft = 0.12f, waistForward = 0.45f, waistHeight = 0.56f, waistLean = 55f, waistScale = 2.4f;
    public float waistTurn = 55f, waistSwing = 240f;
    // Where the opened pack stands, in metres from the eye along the way the body faces: its centre 0.95 m ahead, a
    // little above it and a little to its left. It is turned the way the body faces and stays where it was put: the
    // eye runs over its cards by turning on desktop, and the hands point at them in VR, and neither could read a panel
    // that turned with the head. It is put before the eye, not before the feet, so that it fits the view whatever the
    // player's height. On desktop the HUD hangs at the lower right of the view whatever the eye does, so a panel set
    // off to one side slid under the HUD as soon as the eye turned towards its far cards: the panel is set about the
    // middle of the view instead, and drawn over the HUD where they meet.
    public Vector3 deskOffset = new Vector3(-0.10f, 0.05f, 0.95f);
    public float deskScale = 2.3f;
    // The panel's units are millimetres.
    public const float Unit = 0.001f;
    private Vector3 localScale = Vector3.zero;
    // Where on the ground the desktop panel was put, so that it stays there until its owner walks away from it.
    private Vector3 anchor;
    private bool anchored;
    // The way the strip faces: where the body last faced, as far as the strip is concerned.
    private Quaternion waistFacing = Quaternion.identity;
    private bool waistSet, waistTurning;

    // What is pressed on the panel, packed after the page in the hundreds (SLHInteraction.argument).
    public const int Quick = 20, Previous = 30, Next = 31, Dismiss = 40, Close = 41, Expand = 42, Tab = 50;
    // Card kinds.
    private const int None = -1, Weapon = 0, Starter = 1, OffHand = 2, TraitWeapon = 3, TraitA = 4, TraitB = 5, Refine = 6, Craft = 7,
        HintTopic = 8, HintToggle = 9;
    // The hints page: a card for each thing the route asks of a traveller, by hint kind, and its name and a few words
    // on the card. The twelfth card turns the wording over, as the camp's paper bird does.
    private int[] HintKinds = { 1, 2, 3, 4, 5, 6, 11, 12, 17, 7, 8 };
    private string[] HintNames = { "本章武器", "路线", "锻台", "机关", "圣所", "守护者", "近路", "秘藏", "旧回响", "训练", "队伍" };
    private string[] HintNotes = { "本章的武器", "本章怎么走", "费用与你带着的", "谜语或顺序", "开战前的准备", "它的弱点", "修好机关后", "支路的手记", "锁着的回响", "地上的纹路", "入队的规矩" };
    private string[] TabNames = { "武器", "左手", "特性", "打造", "提示" };
    private string[] traitsA = { "弱点削架势", "回程穿透", "延长减速", "重击架势", "延长显形", "多目标连锁", "延长光域" };
    private string[] traitsB = { "格挡回专注", "快速回收", "水弹穿透", "重击省专注", "快速蓄力", "单体架势", "显形弱点" };
    private int[] OffHandOrder = { 0, SLHGame.RoundShield, 10, 11, 12, 17, 18, 19 };
    private string[] SlotNames = { "一", "二", "三" };
    private int[] cardKind = new int[12];
    private int[] cardValue = new int[12];
    private int tab, page, chosenWeapon = 1;
    // The topic pressed on the hints page; -1 follows the stage.
    private int chosenHint = -1;
    private bool open;
    private float nextRefresh, nextWrist;

    public bool IsOpen() { return open; }

    public void Open(bool value)
    {
        if (value && (game == null || player == null || !player.accepted || player.localSlot < 0)) return;
        if (open == value && panel != null && panel.activeSelf == value) return;
        open = value;
        nextRefresh = 0f;
        if (panel != null && panel.activeSelf != value) panel.SetActive(value);
        // Opening puts the panel in front of its owner again, wherever it was left before.
        if (open) { anchored = false; Place(); }
    }

    // A card of the panel: `sheet` names the page of the backpack the card lies on, `index` its place there. The
    // name is not `page`: that is the leaf of the weapons list the panel is showing, and turning it is this method's work.
    public void Select(int sheet, int index)
    {
        if (game == null || player == null) return;
        // The wrist strip's own cards answer whether the pack is open or not: its card that opens it, and its three
        // quick slots.
        if (index == Expand) { Open(true); return; }
        if (!player.accepted || player.localSlot < 0) return;
        int s = player.localSlot;
        if (index >= Quick && index < Quick + 3)
        {
            int slot = index - Quick;
            game.LocalAction(13, slot, 0);
            player.LocalNotice("召唤快捷位 " + SlotNames[slot] + "：" + game.WeaponName(game.weaponSlots[s * 3 + slot]) + "。");
        }
        else if (index == Dismiss)
        {
            game.LocalAction(30, 0, 0);
            player.LocalNotice("武器收进行囊。");
        }
        else if (!open) return;
        else if (index == Tab) { tab = Mathf.Clamp(sheet, 0, 4); page = 0; }
        else if (index == Close) { Open(false); return; }
        else if (index == Previous) { if (page > 0) page--; }
        else if (index == Next) { if ((page + 1) * cards.Length < OwnedCount(s)) page++; }
        else if (index >= 0 && index < cards.Length) Choose(s, index);
        // The cards are rewritten at once, so that what they stand for never lags a frame behind what they show.
        nextRefresh = Time.time + 0.3f;
        Refresh(s);
    }

    private void Choose(int s, int index)
    {
        int kind = cardKind[index], value = cardValue[index];
        if (kind == Weapon)
        {
            // A weapon already in a quick slot is summoned from there, in a fight as anywhere else. One that is not
            // goes into the quick slot in use first, which waits for a quiet moment as changing the quick slots always did.
            int slot = SlotOf(s, value);
            if (slot < 0)
            {
                if (!game.SafeToEquip()) { player.LocalNotice("交战中只能召唤已在快捷位里的武器。"); return; }
                slot = Mathf.Clamp(game.selectedSlots[s], 0, 2);
                game.LocalAction(18, slot * 100 + value, 0);
            }
            game.LocalAction(13, slot, 0);
        }
        else if (kind == Starter)
        {
            game.LocalAction(27, value, 0);
            game.LocalAction(13, 0, 0);
        }
        else if (kind == OffHand)
        {
            // A shield not crafted yet is refused here, with a word, instead of being dropped in silence further on.
            if (value != 0 && value != SLHGame.RoundShield && !game.HasWeapon(s, value))
                player.LocalNotice(game.OffHandName(value) + " 还没有，到「打造」页看看。");
            else game.LocalAction(28, value, 0);
        }
        else if (kind == TraitWeapon) chosenWeapon = value;
        else if (kind == TraitA || kind == TraitB) game.LocalAction(19, chosenWeapon * 10 + (kind == TraitB ? 1 : 0), 0);
        else if (kind == Refine) game.LocalAction(5, chosenWeapon, 0);
        else if (kind == Craft && !game.HasWeapon(s, value)) game.LocalAction(23, value, 0);
        else if (kind == HintTopic) chosenHint = index;
        else if (kind == HintToggle) game.LocalAction(26, 0, 0);
    }

    private int OwnedCount(int s)
    {
        int count = 0;
        for (int w = 0; w < SLHGame.WeaponCount; w++) if (w != SLHGame.RoundShield && game.HasWeapon(s, w)) count++;
        return count;
    }

    // The n-th owned weapon in id order, or -1.
    private int OwnedAt(int s, int n)
    {
        int count = 0;
        for (int w = 0; w < SLHGame.WeaponCount; w++)
        {
            if (w == SLHGame.RoundShield || !game.HasWeapon(s, w)) continue;
            if (count == n) return w;
            count++;
        }
        return -1;
    }

    private int SlotOf(int s, int weapon)
    {
        for (int i = 0; i < 3; i++) if (game.weaponSlots[s * 3 + i] == weapon) return i;
        return -1;
    }

    private string WeaponName(int w) { return game == null ? "" : game.WeaponName(w); }

    private void LateUpdate()
    {
        if (wrist != null) PlaceWrist();
        if (open && panel != null && panel.activeSelf) Place();
    }

    // The strip stands at the waist in VR, before the body and turned the way the body faces; on desktop there is no
    // body to stand it before, the HUD carries the bars, and it stays out of the world.
    private void PlaceWrist()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        bool vr = local.IsUserInVR();
        if (wrist.activeSelf != vr) wrist.SetActive(vr);
        if (!vr) { waistSet = false; return; }
        if (localScale.sqrMagnitude <= 0f)
        {
            // The scale the strip was built at: its units are millimetres.
            localScale = wrist.transform.localScale;
            if (localScale.x <= 0f) localScale = Vector3.one * Unit;
        }
        VRCPlayerApi.TrackingData head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 look = head.rotation * Vector3.forward; look.y = 0f;
        if (look.sqrMagnitude < .01f) look = Vector3.forward;
        look = look.normalized;
        if (!waistSet) { waistFacing = Quaternion.LookRotation(look); waistSet = true; }
        // The body turns after the eye, and only once the eye has turned well away from where the strip stands: within
        // that leeway the strip keeps still under a hand, whatever the eye does. Once it follows, it follows all the
        // way, and ends before the eye again, not wherever the leeway runs out.
        float turn = Vector3.Angle(waistFacing * Vector3.forward, look);
        if (turn > waistTurn) waistTurning = true;
        if (waistTurning && turn > .01f)
            waistFacing = Quaternion.Slerp(waistFacing, Quaternion.LookRotation(look), Mathf.Clamp01(waistSwing * Time.deltaTime / turn));
        if (waistTurning && turn <= .01f) { waistFacing = Quaternion.LookRotation(look); waistTurning = false; }
        Vector3 feet = local.GetPosition();
        wrist.transform.position = feet + waistFacing * new Vector3(-waistLeft, Mathf.Clamp(head.position.y - feet.y, 1.1f, 2.2f) * waistHeight, waistForward);
        // Its face to the eye, leaning back as a lectern does: the top of it away from the body, so that it is read from above.
        wrist.transform.rotation = waistFacing * Quaternion.Euler(waistLean, 0f, 0f);
        wrist.transform.localScale = localScale * waistScale;
    }

    // The opened pack stands an arm's length in front of the player, in VR as on desktop, turned the way the body faces
    // and not the way the eye looks, and stays where it was put. Only when its owner walks away from it does it come in
    // front of them again.
    private void Place()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || panel == null) return;
        if (localScale.sqrMagnitude <= 0f)
        {
            // The scale the panel was built at: its units are millimetres.
            localScale = panel.transform.localScale;
            if (localScale.x <= 0f) localScale = Vector3.one * Unit;
        }
        VRCPlayerApi.TrackingData head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 ground = head.position; ground.y = 0f;
        if (anchored && (ground - anchor).sqrMagnitude <= 2.25f) return;
        anchored = true; anchor = ground;
        Vector3 look = head.rotation * Vector3.forward;
        look.y = 0f;
        if (look.sqrMagnitude < 0.01f) look = Vector3.forward;
        Quaternion facing = Quaternion.LookRotation(look.normalized);
        panel.transform.position = head.position + facing * deskOffset;
        panel.transform.rotation = facing;
        panel.transform.localScale = localScale * deskScale;
    }

    private void Update()
    {
        if (game == null || player == null) return;
        // The strip shows in VR only, and says what the authority holds whether the pack is open or not.
        if (wrist != null && wrist.activeSelf && Time.time >= nextWrist) { nextWrist = Time.time + 0.3f; RefreshWrist(); }
        if (!open) return;
        if (Time.time < nextRefresh) return;
        nextRefresh = Time.time + 0.3f;
        if (!player.accepted || player.localSlot < 0) { Open(false); return; }
        Refresh(player.localSlot);
    }

    private void Refresh(int s)
    {
        for (int t = 0; t < tabCaptions.Length && t < TabNames.Length; t++)
            if (tabCaptions[t] != null) tabCaptions[t].text = t == tab ? Gold(TabNames[t]) : Muted(TabNames[t]);
        for (int i = 0; i < cards.Length; i++) { cardKind[i] = None; Show(i, false); }
        if (page * cards.Length >= OwnedCount(s)) page = 0;
        if (tab == 0) RefreshWeapons(s);
        else if (tab == 1) RefreshOffHand(s);
        else if (tab == 2) RefreshTraits(s);
        else if (tab == 3) RefreshCrafting(s);
        else RefreshHints(s);
        // The quick bar belongs to the weapons; the paging cards only when there is a second page.
        bool weapons = tab == 0;
        int count = OwnedCount(s);
        for (int q = 0; q < quickCards.Length && q < 3; q++)
        {
            bool show = weapons;
            if (quickCards[q] != null && quickCards[q].gameObject.activeSelf != show) quickCards[q].gameObject.SetActive(show);
            if (!weapons || quickCaptions[q] == null) continue;
            int w = game.weaponSlots[s * 3 + q];
            bool outNow = game.weaponOut[s] && game.selectedSlots[s] == q;
            // A quick slot's card holds one line: its number, and the weapon in it. The slot summoned now is marked.
            string name = SlotNames[q] + " " + WeaponName(w);
            quickCaptions[q].text = outNow ? Gold("» " + name) : Muted(name);
        }
        Set(previousCard, previousCaption, weapons && page > 0 ? "«" : null);
        Set(nextCard, nextCaption, weapons && (page + 1) * cards.Length < count ? "»" : null);
        Set(dismissCard, dismissCaption, weapons && game.weaponOut[s] ? "收起武器" : null);
        if (closeCaption != null) closeCaption.text = Muted("收起");
    }

    // The strip from the authority's snapshot: the bars and their numbers, the three quick slots with the one in use
    // named in gold, and the objective, or a notice for as long as it stands. Before joining, how to start.
    public void RefreshWrist()
    {
        int s = player.localSlot;
        bool joined = player.accepted && s >= 0;
        if (wristHealthFill != null) wristHealthFill.fillAmount = joined ? Mathf.Clamp01(game.health[s] / game.MaxHealth(s)) : 0f;
        if (wristFocusFill != null) wristFocusFill.fillAmount = joined ? Mathf.Clamp01(game.focus[s] / 100f) : 0f;
        if (wristDashFill != null) wristDashFill.fillAmount = joined ? player.DashReady() : 0f;
        if (wristHealthText != null) wristHealthText.text = joined ? "" + Mathf.CeilToInt(game.health[s]) : "";
        if (wristFocusText != null) wristFocusText.text = joined ? "" + Mathf.FloorToInt(game.focus[s]) : "";
        if (wristPotionText != null) wristPotionText.text = joined ? "药 " + game.potions[s] + "/2" : "";
        for (int q = 0; q < wristQuickCaptions.Length && q < 3; q++)
        {
            Text caption = wristQuickCaptions[q];
            if (caption == null) continue;
            string name = SlotNames[q] + " " + (joined ? WeaponName(game.weaponSlots[s * 3 + q]) : "·");
            // The slot in use is named in gold, and only in gold: a card holds one line, and a mark before the name
            // would push the longest names past it.
            caption.text = joined && game.weaponOut[s] && game.selectedSlots[s] == q ? Gold(name) : Muted(name);
        }
        if (wristObjective != null) wristObjective.text = player.WristLine();
    }

    private void RefreshWeapons(int s)
    {
        if (game.StarterOpen(s))
        {
            // Before the one-time choice, the backpack offers the three starting weapons and nothing else.
            if (info != null) info.text = Gold("起步武器三选一，只能选一次：点一张卡片。") + "\n" + Muted("之后随时从行囊召唤。");
            for (int i = 0; i < 3 && i < cards.Length; i++)
            {
                int w = i == 0 ? 0 : i == 1 ? 13 : 14;
                cardKind[i] = Starter; cardValue[i] = w;
                Show(i, true);
                if (cardCaptions[i] != null) cardCaptions[i].text = Gold("起步 · " + WeaponName(w)) + "\n" + Muted(game.BlockQuality(w) == 0 ? "不能格挡" : "可格挡");
                Paint(i, w, 1f);
            }
            return;
        }
        // The line that closes the page is the loadout board's own wording.
        if (info != null) info.text = Muted(game.Hint(13, 0, -1));
        int count = OwnedCount(s);
        for (int i = 0; i < cards.Length; i++)
        {
            int n = page * cards.Length + i;
            if (n >= count) break;
            int w = OwnedAt(s, n);
            cardKind[i] = Weapon; cardValue[i] = w;
            Show(i, true);
            int slot = SlotOf(s, w);
            bool outNow = game.weaponOut[s] && game.EquippedWeapon(s) == w;
            string state = outNow ? "召唤中" : slot >= 0 ? "快捷位 " + SlotNames[slot] : "未放入快捷位";
            if (cardCaptions[i] == null) continue;
            cardCaptions[i].text = (outNow ? Gold(WeaponName(w)) : WeaponName(w)) + "\n" + (outNow ? Gold(state) : Muted(state));
            Paint(i, w, outNow ? 1f : slot >= 0 ? 0.6f : 0.25f);
        }
    }

    private void RefreshOffHand(int s)
    {
        int worn = game.OffHand(s);
        for (int i = 0; i < OffHandOrder.Length && i < cards.Length; i++)
        {
            int item = OffHandOrder[i];
            cardKind[i] = OffHand; cardValue[i] = item;
            Show(i, true);
            string name = game.OffHandName(item);
            bool owned = item == 0 || item == SLHGame.RoundShield || game.HasWeapon(s, item);
            if (cardCaptions[i] != null)
                cardCaptions[i].text = (item == worn ? Gold("» " + name) : owned ? name : Muted(name)) + "\n" + (owned ? Muted(item == worn ? "左手戴着" : "可选") : Muted("尚未解锁"));
            Paint(i, item == 0 ? -1 : item, item == worn ? 1f : owned ? 0.25f : 0f);
        }
        if (info != null) info.text = Gold("左手：" + game.OffHandName(worn)) + "\n" + Muted(game.OffHandNote(worn));
    }

    private void RefreshTraits(int s)
    {
        if (chosenWeapon < 1 || chosenWeapon > 7) chosenWeapon = 1;
        for (int i = 0; i < 7 && i < cards.Length; i++)
        {
            int w = i + 1;
            cardKind[i] = TraitWeapon; cardValue[i] = w;
            Show(i, true);
            bool owned = game.HasWeapon(s, w);
            if (cardCaptions[i] != null)
                cardCaptions[i].text = (w == chosenWeapon ? Gold("» " + WeaponName(w)) : owned ? WeaponName(w) : Muted(WeaponName(w))) + "\n" + Muted(owned ? (game.refineMasks[s] & (1 << (w - 1))) != 0 ? "已精炼" : "可精炼" : "未锻造");
            Paint(i, w, w == chosenWeapon ? 1f : owned ? 0.25f : 0f);
        }
        bool refined = (game.refineMasks[s] & (1 << (chosenWeapon - 1))) != 0;
        bool cleared = (game.clearMasks[s] & (1 << (chosenWeapon - 1))) != 0;
        bool traitB = (game.traitMasks[s] & (1 << (chosenWeapon - 1))) != 0;
        // Each trait is two lines: which it is, and what it does. Once refined, the one chosen carries the mark.
        ActionCard(7, TraitA, (refined ? (traitB ? "特性一" : Gold("» 特性一")) : Muted("特性一")) + "\n" + (refined ? traitsA[chosenWeapon - 1] : Muted(traitsA[chosenWeapon - 1])),
            refined ? (traitB ? 0.25f : 1f) : 0f);
        ActionCard(8, TraitB, (refined ? (traitB ? Gold("» 特性二") : "特性二") : Muted("特性二")) + "\n" + (refined ? traitsB[chosenWeapon - 1] : Muted(traitsB[chosenWeapon - 1])),
            refined ? (traitB ? 1f : 0.25f) : 0f);
        ActionCard(9, Refine, refined ? Jade("已精炼") + "\n" + Jade("免费切换") : cleared ? Ember("精炼") + "\n" + Ember("8 " + ShortMaterial(chosenWeapon)) : Muted("精炼") + "\n" + Muted("点灯后可炼"),
            refined ? 0.25f : cleared ? 0.6f : 0f);
        if (info != null) info.text = Gold(WeaponName(chosenWeapon)) + "\n" + Muted(game.WeaponNote(chosenWeapon));
    }

    private void RefreshCrafting(int s)
    {
        int progress = game.Progress(game.clearMasks[s]) + 1;
        for (int i = 0; i < craftOrder.Length && i < cards.Length; i++)
        {
            int item = craftOrder[i];
            cardKind[i] = Craft; cardValue[i] = item;
            Show(i, true);
            string name = WeaponName(item);
            if (game.HasWeapon(s, item))
            {
                if (cardCaptions[i] != null) cardCaptions[i].text = Jade("» " + name) + "\n" + Jade("已持有");
                Paint(i, item, 0.25f);
                continue;
            }
            int tier = game.CraftTier(item);
            bool unlocked = tier <= progress;
            bool affordable = unlocked && game.materials[s * 7 + tier - 1] >= game.CraftCost(item)
                && game.crystals[s] >= game.CraftCrystals(item) && game.essence[s] >= game.CraftEssence(item);
            // The cost in short, as a card has room for: the material by its short name, then the crystals or the
            // essence, if the recipe takes any. Ready to craft in ember, anything else in the muted grey.
            string cost = ShortMaterial(tier) + "×" + game.CraftCost(item);
            if (game.CraftCrystals(item) > 0) cost += "·晶" + game.CraftCrystals(item);
            else if (game.CraftEssence(item) > 0) cost += "·精" + game.CraftEssence(item);
            if (cardCaptions[i] != null)
                cardCaptions[i].text = (affordable ? Ember(name) : Muted(name)) + "\n" + Muted(unlocked ? cost : "尚未解锁");
            Paint(i, item, affordable ? 0.6f : 0f);
        }
        if (info != null)
        {
            string loot = "";
            for (int c = 1; c <= 7; c++) if (game.materials[s * 7 + c - 1] > 0) loot += (loot.Length > 0 ? "　" : "") + "● " + game.MaterialName(c) + " " + game.materials[s * 7 + c - 1];
            // Three lines at most, in the order a recipe is paid in: the essence and the crystals every one of them
            // names, then the materials by their chapter, as many as the last line holds.
            info.text = Muted(game.ExplicitHints() ? "点一件装备即可合成。标着 ◆ 的，需要困难难度下的回响结晶。" : "回响越险，结晶越沉。")
                + "\n<color=#EFE6CC>精粹 " + game.essence[s] + "</color>　<color=#C3A6FF>◆ 结晶 " + game.crystals[s] + "</color>"
                + (loot.Length > 0 ? "\n" + Ember(loot) : "");
        }
    }

    // The hints page: what the route asks at each step, in the reader's own wording. The card in use is the stage's
    // until the reader presses one, and then the one they pressed; the closing line holds the whole of it. The
    // forge's rule is three lines here, where the forge's words in the world only count what is carried.
    private void RefreshHints(int s)
    {
        int c = game.chapter >= 1 ? game.chapter : 1;
        int chosen = chosenHint >= 0 && chosenHint < HintKinds.Length ? chosenHint : HintOfStage(game.stage);
        bool plain = game.ExplicitHints();
        for (int i = 0; i < HintKinds.Length && i < cards.Length; i++)
        {
            cardKind[i] = HintTopic; cardValue[i] = HintKinds[i];
            Show(i, true);
            bool marked = i == chosen;
            if (cardCaptions[i] != null) cardCaptions[i].text = (marked ? Gold("» " + HintNames[i]) : HintNames[i]) + "\n" + Muted(HintNotes[i]);
            Paint(i, -1, marked ? 1f : .5f);
            if (i < cardIcons.Length && cardIcons[i] != null && classIcons.Length > 7) cardIcons[i].sprite = classIcons[7];
        }
        if (cards.Length > 11)
        {
            cardKind[11] = HintToggle; cardValue[11] = 0;
            Show(11, true);
            if (cardCaptions[11] != null) cardCaptions[11].text = Muted("提示 · 改为" + (plain ? "谜语" : "明示")) + "\n" + Muted("纸鸟也可以");
            Paint(11, -1, 0f);
            if (cardIcons.Length > 11 && cardIcons[11] != null && classIcons.Length > 7) cardIcons[11].sprite = classIcons[7];
        }
        if (info != null) info.text = game.HintPage(HintKinds[chosen], c, s);
    }

    // The hint that belongs to the stage the party is at.
    private int HintOfStage(int at)
    {
        if (at == 4) return 2;
        if (at == 5) return 3;
        if (at == 6) return 4;
        if (at == 7 || at == 8) return 5;
        if (at == 1 || at == 2 || at == 3) return 1;
        return 0;
    }

    // A material by the short name the forge's buttons use, in the order of the chapters.
    private string ShortMaterial(int chapter)
    {
        string[] names = { "藤纤维", "石屑", "凝潮珠", "铁片", "镜银", "晶片", "星烬" };
        return names[Mathf.Clamp(chapter, 1, 7) - 1];
    }

    // A card of one action, with its caption: shown with a caption, hidden without one.
    private void ActionCard(int index, int kind, string caption, float weight)
    {
        if (caption == null) { Show(index, false); return; }
        cardKind[index] = kind; cardValue[index] = chosenWeapon;
        Show(index, true);
        if (cardCaptions[index] != null) cardCaptions[index].text = caption;
        Paint(index, -1, weight);
    }

    // A card that is on the panel only when it has something to say: shown with its caption, hidden without one.
    private void Set(SLHInteraction card, Text caption, string text)
    {
        if (card == null) return;
        bool show = text != null;
        if (card.gameObject.activeSelf != show) card.gameObject.SetActive(show);
        if (show && caption != null) caption.text = Muted(text);
    }

    private void Show(int index, bool show)
    {
        if (index < 0 || index >= cards.Length || cards[index] == null) return;
        if (cards[index].gameObject.activeSelf != show) cards[index].gameObject.SetActive(show);
    }

    // The card's class icon and the weight of its background: 0 what cannot be chosen, 1 what is in use.
    private void Paint(int index, int item, float weight)
    {
        if (index < cardIcons.Length && cardIcons[index] != null)
        {
            // The bare hand has the hand's icon; every shield, the traveller's round one included, the shield's; the
            // hidden staff its own, which comes after the hand and the bag.
            int family = item < 0 ? 6 : item == SLHGame.RoundShield ? 5 : game.WeaponFamily(item);
            int icon = item == SLHGame.Staff ? 8 : family;
            cardIcons[index].sprite = icon >= 0 && icon < classIcons.Length ? classIcons[icon] : null;
            cardIcons[index].color = weight <= 0f ? MutedColour : Color.white;
        }
        if (index < cardBacks.Length && cardBacks[index] != null)
            cardBacks[index].color = weight >= 1f ? UsedBack : weight >= 0.5f ? ReadyBack : weight > 0f ? OwnedBack : DullBack;
    }

    private Color UsedBack = new Color(0.34f, 0.27f, 0.11f, 0.97f), ReadyBack = new Color(0.16f, 0.33f, 0.25f, 0.96f),
        OwnedBack = new Color(0.12f, 0.17f, 0.16f, 0.96f), DullBack = new Color(0.06f, 0.07f, 0.07f, 0.94f), MutedColour = new Color(0.6f, 0.64f, 0.6f, 0.7f);


    private string Gold(string value) { return "<color=#F5C95C>" + value + "</color>"; }
    private string Muted(string value) { return "<color=#9AA39A>" + value + "</color>"; }
    private string Jade(string value) { return "<color=#7FD9A6>" + value + "</color>"; }
    private string Ember(string value) { return "<color=#FF9E52>" + value + "</color>"; }
}
