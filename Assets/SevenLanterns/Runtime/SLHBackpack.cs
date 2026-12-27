using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

// The traveller's backpack. In VR nothing stands before the traveller until it is wanted: the left hand raised to
// the chest brings a readout over it (the bars, the flask, the objective, or for a while a notice), a buckle on the
// belt opens the pack, and a notice, when one comes, stands before the body for a few seconds. On desktop the HUD
// carries the bars. The pack itself, opened, stands half a metre before the eyes, the size of a slate, and turns
// with the body and not with the eye. Its cards are pressed through VRChat's own UI pointer, and as before by the
// eye or by the hand's ray; pointing at a card makes the line under the grid say what it is. The panel rewrites
// its cards from the authoritative snapshot; every choice goes through the same local entry points the keys and
// the world's buttons use. It holds nothing of its own that the others need to know.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHBackpack : UdonSharpBehaviour
{
    public SLHGame game;
    public SLHPlayer player;
    // The whole board: shown while the backpack is open and placed every frame. The title names it.
    public GameObject panel;
    public Text title;
    // Pages: 0 weapons, 1 the left hand, 2 refinement and traits, 3 crafting, 4 the hints.
    public SLHInteraction[] tabs = new SLHInteraction[5];
    public Text[] tabCaptions = new Text[5];
    // Twelve cards: the press, the caption, the class icon and the background. What each stands for is kept in
    // cardKind and cardValue, rewritten with the captions. A caption is one string of two lines, the name and the
    // state; the two lines are drawn by two labels of their own, the name the larger, filled from the caption.
    public SLHInteraction[] cards = new SLHInteraction[12];
    public Text[] cardCaptions = new Text[12];
    public Text[] cardNames = new Text[12];
    public Text[] cardStates = new Text[12];
    public Image[] cardIcons = new Image[12];
    public Image[] cardBacks = new Image[12];
    // Class icons in the order of SLHGame.WeaponFamily: melee, ranged, support, heavy, swift, shield, then the hand, the bag
    // and the hidden staff's.
    public Sprite[] classIcons = new Sprite[9];
    // The quick bar under the cards: the three quick slots, and a card that puts the summoned weapon away.
    public SLHInteraction[] quickCards = new SLHInteraction[3];
    public Text[] quickCaptions = new Text[3];
    public SLHInteraction previousCard, nextCard, closeCard, dismissCard;
    public Text previousCaption, nextCaption, closeCaption, dismissCaption;
    public Text info;
    // The readout in VR: a slate with no button on it that stands over the left hand while the hand is raised
    // before the chest. The bars and their numbers, the flask, and the objective, or for a while a notice.
    public GameObject readout;
    public Image readoutHealthFill, readoutFocusFill, readoutDashFill, readoutXpFill;
    public Text readoutHealthText, readoutFocusText, readoutPotionText, readoutLine;
    // The toast in VR: one line that stands before the body for a few seconds after each notice, and is out of the
    // world the rest of the time.
    public GameObject toast;
    public Text toastText;
    // The twelve crafted pieces, blades and far weapons first and shields after, as the gallery used to stand.
    public int[] craftOrder = { 14, 8, 9, 15, 13, 16, 10, 11, 12, 17, 18, 19 };
    // The readout's coming and going, for whoever has to tune it where no test can see it. Only where the left hand
    // IS decides, never which way the controller points: a strip once lay along the wrist by a guess at the
    // controller's axes and sat in the palm of whoever held one the usual way (2026-12-23). The hand brings the
    // readout when it is this near and this far from the head (metres), this far below the level of the eye (the
    // height of a forearm held across the chest, and not a hand raised to the face), and this many degrees from
    // the way the body faces; it comes after the hand has stood there this many seconds, and goes this many seconds
    // after the hand leaves. It stands this far above the hand, its face to the eye, drawn this many times its built
    // size. Public, so that they can be tuned in a headset.
    public float readoutNear = .18f, readoutFar = .55f, readoutDropNear = .06f, readoutDropFar = .45f, readoutTurn = 55f;
    public float readoutShowAfter = .15f, readoutHideAfter = .4f, readoutUp = .10f, readoutScale = 1f;
    // While the left hand holds the shield, the readout stands this much higher still: above the shield's rim, whose
    // top is 0.28 m over the hand when it is held upright, so that the bars can be read with the shield up as well as
    // with the hand empty (2026-12-26: with the shield in that hand the slate stood behind the shield's face).
    public float readoutShieldUp = .24f;
    // Where the opened board stands, in metres from the eye along the way the body faces: its centre this far ahead
    // (a little further on desktop, whose view is narrower) and this far below the level of the eye, its top leaned
    // away from the body this many degrees, as a lectern does, so that the eye reads it from a little above. It
    // turns with the body, not with the eye: the eye may turn this many degrees either way before the board
    // follows, and then it swings round at this many degrees a second, so that it keeps still under a hand while the
    // eye only looks about, and never has to be walked away from to be brought back. On desktop the leeway is smaller
    // (boardTurnDesk): there the eye is the pointer, and it sweeps the board by turning, so the board must not stand
    // so far to one side that its far cards have left the view, as one did at the edge of a wide leeway (ClientSim,
    // 2026-12-25: a card the pointer was aimed at was off the screen). Drawn at its built size of millimetres, this
    // many times. Public, so that they can be tuned in a headset.
    public float boardDistance = .55f, boardDistanceDesk = .65f, boardDrop = .03f, boardLean = 15f, boardScale = 1f;
    public float boardTurn = 45f, boardTurnDesk = 20f, boardSwing = 240f;
    // The toast: this many seconds after each notice, this far ahead of the body and this many degrees below the
    // level of the eye, on the way the body faces.
    public float toastSeconds = 4f, toastDistance = .45f, toastAngle = 22f;
    // The panel's units are millimetres.
    public const float Unit = 0.001f;
    private Vector3 localScale = Vector3.zero;
    // The way the body faces, as far as the board, the readout and the toast are concerned: where the eye last
    // looked, once it has turned well away from where they stand.
    private Quaternion facing = Quaternion.identity;
    private bool facingSet, facingTurning;
    // When the left hand came before the chest, and when it left.
    private float readoutIn = -1f, readoutOut = -1f;
    // The card pointed at, by its argument, or -1.
    private int hovered = -1;
    private string pageInfo = "", lastNotice = "";
    private bool noticeSeen;
    private float toastUntil, nextRefresh, nextReadout, nextHover;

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

    public bool IsOpen() { return open; }

    public void Open(bool value)
    {
        if (value && (game == null || player == null || !player.accepted || player.localSlot < 0)) return;
        if (open == value && panel != null && panel.activeSelf == value) return;
        open = value;
        nextRefresh = 0f;
        hovered = -1;
        if (panel != null && panel.activeSelf != value) panel.SetActive(value);
    }

    // A card of the panel: `sheet` names the page of the backpack the card lies on, `index` its place there. The
    // name is not `page`: that is the leaf of the weapons list the panel is showing, and turning it is this method's work.
    public void Select(int sheet, int index)
    {
        if (game == null || player == null) return;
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

    // What the pointer rests on, by its argument: the line under the grid says what it is until the pointer leaves
    // it for the air. VRChat's own pointer says so as it enters a card (SLHInteraction.PointAt); the eye says so on
    // desktop, every so often, for whatever it points at.
    public void Hover(int argument)
    {
        if (!open || hovered == argument) return;
        hovered = argument;
        if (player != null) RefreshInfo(player.localSlot);
    }

    // A notice stands before the body in VR for a few seconds, where the eye need not look down for it. On desktop
    // the HUD's line carries it and nothing stands in the world.
    public void Toast(string text)
    {
        if (toast == null || string.IsNullOrEmpty(text)) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || !local.IsUserInVR()) return;
        if (toastText != null) toastText.text = text;
        toastUntil = Time.time + toastSeconds;
        if (!toast.activeSelf) toast.SetActive(true);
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

    // After every mover has moved: the readout over the hand, the toast and the board stand where the head and the
    // body are this frame, not the last.
    private void PostLateUpdate()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local)) return;
        if (localScale.sqrMagnitude <= 0f && panel != null)
        {
            // The scale the board was built at: its units are millimetres, as the readout's and the toast's are.
            localScale = panel.transform.localScale;
            if (localScale.x <= 0f) localScale = Vector3.one * Unit;
        }
        VRCPlayerApi.TrackingData head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Turn(head.rotation, local.IsUserInVR());
        PlaceReadout(local, head);
        PlaceToast(head);
        if (open && panel != null && panel.activeSelf) PlaceBoard(local, head);
    }

    // The body turns after the eye, and only once the eye has turned well away from where the board stands: within
    // that leeway the board keeps still under a hand, whatever the eye does. Once it follows, it follows all the
    // way, and ends before the eye again, not wherever the leeway runs out.
    private void Turn(Quaternion look, bool vr)
    {
        Vector3 ahead = look * Vector3.forward; ahead.y = 0f;
        if (ahead.sqrMagnitude < .01f) ahead = Vector3.forward;
        Quaternion wanted = Quaternion.LookRotation(ahead.normalized);
        if (!facingSet) { facing = wanted; facingSet = true; }
        float turn = Vector3.Angle(facing * Vector3.forward, ahead);
        if (turn > (vr ? boardTurn : boardTurnDesk)) facingTurning = true;
        if (facingTurning && turn > .01f)
            facing = Quaternion.Slerp(facing, wanted, Mathf.Clamp01(boardSwing * Time.deltaTime / turn));
        if (facingTurning && turn <= .01f) { facing = wanted; facingTurning = false; }
    }

    // The readout comes when the left hand is raised before the chest and goes when it leaves, and stands over the
    // hand with its face to the eye. It keeps out of the way while the guard is up, the shield being in that hand, and
    // while the board is open before the body. With the shield merely in the hand it stands above the shield's rim.
    private void PlaceReadout(VRCPlayerApi local, VRCPlayerApi.TrackingData head)
    {
        if (readout == null) return;
        if (!local.IsUserInVR())
        {
            if (readout.activeSelf) readout.SetActive(false);
            readoutIn = -1f; readoutOut = -1f;
            return;
        }
        VRCPlayerApi.TrackingData hand = local.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand);
        float distance = Vector3.Distance(hand.position, head.position), drop = head.position.y - hand.position.y;
        Vector3 across = hand.position - head.position; across.y = 0f;
        float turn = across.sqrMagnitude > .0001f ? Vector3.Angle(facing * Vector3.forward, across) : 0f;
        bool quiet = player == null || !player.GuardUp();
        float now = Time.time;
        bool show;
        if (!quiet || open) { readoutIn = -1f; readoutOut = -1f; show = false; }
        else if (distance >= readoutNear && distance <= readoutFar && drop >= readoutDropNear && drop <= readoutDropFar && turn <= readoutTurn)
        {
            if (readoutIn < 0f) readoutIn = now;
            readoutOut = -1f;
            show = now - readoutIn >= readoutShowAfter;
        }
        else
        {
            if (readoutOut < 0f) readoutOut = now;
            readoutIn = -1f;
            show = readout.activeSelf && now - readoutOut < readoutHideAfter;
        }
        if (readout.activeSelf != show) readout.SetActive(show);
        if (!show) return;
        // With the shield in that hand the slate is lifted clear of its rim, and keeps its face to the eye.
        Vector3 at = hand.position + Vector3.up * (readoutUp + (player != null && player.ShieldInHand() ? readoutShieldUp : 0f));
        Vector3 away = at - head.position; away.y = 0f;
        // Its face to the eye, turned about the upright only: a slate that nodded with every move of the hand would
        // swim before the eye.
        readout.transform.position = at;
        if (away.sqrMagnitude > .0001f) readout.transform.rotation = Quaternion.LookRotation(away.normalized);
        readout.transform.localScale = localScale * readoutScale;
    }

    // The toast stands on the way the body faces, a little below the level of the eye.
    private void PlaceToast(VRCPlayerApi.TrackingData head)
    {
        if (toast == null || !toast.activeSelf) return;
        toast.transform.position = head.position + facing * new Vector3(0f, -toastDistance * Mathf.Tan(toastAngle * Mathf.Deg2Rad), toastDistance);
        toast.transform.rotation = facing;
        toast.transform.localScale = localScale;
    }

    // The opened board stands before the body, turned the way the body faces and not the way the eye looks.
    private void PlaceBoard(VRCPlayerApi local, VRCPlayerApi.TrackingData head)
    {
        float distance = local.IsUserInVR() ? boardDistance : boardDistanceDesk;
        panel.transform.position = head.position + facing * new Vector3(0f, -boardDrop, distance);
        // Its face to the eye, the top leaning away from the body.
        panel.transform.rotation = facing * Quaternion.Euler(boardLean, 0f, 0f);
        panel.transform.localScale = localScale * boardScale;
    }

    private void Update()
    {
        if (game == null || player == null) return;
        float now = Time.time;
        // The readout says what the authority holds, whenever it is in the world.
        if (readout != null && readout.activeSelf && now >= nextReadout) { nextReadout = now + 0.3f; RefreshReadout(); }
        if (toast != null && toast.activeSelf && now >= toastUntil) toast.SetActive(false);
        // A new word from the authority stands before the body for a moment: a word that changes, and not the word the
        // party has stood under since before this was first looked at.
        string said = game.notice;
        if (!noticeSeen) { noticeSeen = true; lastNotice = said; }
        else if (string.IsNullOrEmpty(said)) lastNotice = "";
        else if (said != lastNotice) { lastNotice = said; Toast(said); }
        if (!open) return;
        if (now < nextRefresh) return;
        nextRefresh = now + 0.3f;
        if (!player.accepted || player.localSlot < 0) { Open(false); return; }
        Refresh(player.localSlot);
        // On desktop the eye is the pointer, and what it rests on is what the line under the grid explains, looked for
        // every so often: often enough for a line that only has to be read after. In VR the pointer is VRChat's own,
        // and its arrival on a card and its leaving say so (SLHInteraction.PointAt); the eye is not consulted there,
        // for it rests on another card than a laser does.
        VRCPlayerApi pointer = Networking.LocalPlayer;
        if (Utilities.IsValid(pointer) && !pointer.IsUserInVR() && now >= nextHover) { nextHover = now + .12f; player.HoverAimed(); }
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
        Split();
        RefreshInfo(s);
    }

    // Each card's two lines go to the two labels that draw them: the name above, the larger, the state under it.
    private void Split()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            Text caption = cardCaptions[i];
            if (caption == null || cardNames == null || cardStates == null) continue;
            int cut = caption.text.IndexOf('\n');
            if (i < cardNames.Length && cardNames[i] != null) cardNames[i].text = cut >= 0 ? caption.text.Substring(0, cut) : caption.text;
            if (i < cardStates.Length && cardStates[i] != null) cardStates[i].text = cut >= 0 ? caption.text.Substring(cut + 1) : "";
        }
    }

    // The line under the grid: what the pointer rests on, if it rests on something that has more to say than its
    // card does; otherwise what the page has to say of itself.
    private void RefreshInfo(int s)
    {
        if (info == null) return;
        string note = hovered >= 0 ? Note(s, hovered) : null;
        info.text = note != null ? note : pageInfo;
    }

    // What a pressed thing is, in two lines at most.
    private string Note(int s, int at)
    {
        if (at >= 0 && at < cards.Length)
        {
            if (cards[at] == null || !cards[at].gameObject.activeSelf || cardKind[at] == None) return null;
            int kind = cardKind[at], value = cardValue[at];
            if (kind == Weapon)
                return Gold(WeaponName(value)) + "　" + Muted(game.WeaponNote(value)) + "\n"
                    + Muted(SlotOf(s, value) >= 0 ? "点一下：召唤它。" : game.SafeToEquip() ? "点一下：放进当前的快捷位，召唤到手里。" : "点一下：召唤（交战中只能放进快捷位里的）。");
            if (kind == Starter) return Gold("起步武器 · " + WeaponName(value)) + "\n" + Muted(game.WeaponNote(value) + "。只能选一次，之后随时从行囊召唤。");
            if (kind == OffHand)
                return Gold(game.OffHandName(value)) + "\n" + Muted(value != 0 && value != SLHGame.RoundShield && !game.HasWeapon(s, value) ? "尚未解锁：到「打造」页看看。" : game.OffHandNote(value).Replace("\n", " "));
            if (kind == TraitWeapon) return Gold(WeaponName(value)) + "\n" + Muted(game.WeaponNote(value)) + (game.HasWeapon(s, value) ? "" : Muted("　还没有锻造。"));
            if (kind == TraitA || kind == TraitB)
                return Gold("特性" + (kind == TraitA ? "一" : "二") + " · " + (kind == TraitA ? traitsA[chosenWeapon - 1] : traitsB[chosenWeapon - 1])) + "\n"
                    + Muted((game.refineMasks[s] & (1 << (chosenWeapon - 1))) != 0 ? "点一下：换成这一条，随时免费。" : "精炼这件武器之后才能选。");
            if (kind == Refine)
                return Gold("精炼 " + WeaponName(chosenWeapon)) + "\n" + Muted((game.refineMasks[s] & (1 << (chosenWeapon - 1))) != 0 ? "已经精炼：两条特性随时免费切换。"
                    : (game.clearMasks[s] & (1 << (chosenWeapon - 1))) != 0 ? "8 份本章材料。精炼后从两条特性里选一条。" : "点亮本章的界灯之后才能精炼。");
            if (kind == Craft)
            {
                if (game.HasWeapon(s, value)) return Jade(WeaponName(value)) + "\n" + Muted(game.WeaponNote(value));
                int tier = game.CraftTier(value);
                string cost = game.MaterialName(tier) + " " + game.CraftCost(value);
                if (game.CraftCrystals(value) > 0) cost += "　结晶 " + game.CraftCrystals(value);
                else if (game.CraftEssence(value) > 0) cost += "　精粹 " + game.CraftEssence(value);
                return Gold(WeaponName(value)) + "　" + Muted(game.WeaponNote(value)) + "\n" + Muted(tier <= game.Progress(game.clearMasks[s]) + 1 ? cost : "尚未解锁：通到第 " + tier + " 章之后。");
            }
            if (kind == HintTopic) return Gold(HintNames[at]) + "\n" + game.HintPage(value, game.chapter >= 1 ? game.chapter : 1, s);
            if (kind == HintToggle) return Gold(game.ExplicitHints() ? "改为谜语" : "改为明示") + "\n" + Muted("把世界里的谜语换成直白的说明，或换回去。营地的纸鸟也是它。");
            return null;
        }
        if (at >= Quick && at < Quick + 3)
            return Gold("快捷位 " + SlotNames[at - Quick] + "：" + WeaponName(game.weaponSlots[s * 3 + at - Quick])) + "\n" + Muted("点一下召唤它。左腰的换位扣是轮流换。");
        if (at == Dismiss) return Gold("收起武器") + "\n" + Muted("把召唤着的武器收回行囊。");
        if (at == Close) return Gold("收起") + "\n" + Muted("收起行囊。再抓一下左腰的行囊扣也能收起。");
        if (at == Previous || at == Next) return Gold(at == Previous ? "上一页" : "下一页") + "\n" + Muted("武器多于十二件时翻页。");
        return null;
    }

    // The readout from the authority's snapshot: the bars and their numbers, and the objective, or a notice for as
    // long as it stands. Before joining, how to start.
    public void RefreshReadout()
    {
        int s = player.localSlot;
        bool joined = player.accepted && s >= 0;
        if (readoutHealthFill != null) readoutHealthFill.fillAmount = joined ? Mathf.Clamp01(game.health[s] / game.MaxHealth(s)) : 0f;
        if (readoutFocusFill != null) readoutFocusFill.fillAmount = joined ? Mathf.Clamp01(game.focus[s] / game.MaxFocus(s)) : 0f;
        if (readoutDashFill != null) readoutDashFill.fillAmount = joined ? player.DashReady() : 0f;
        // The level, and the experience towards the next in a thin rule under the dash's.
        int level = joined ? game.Level(game.xp[s]) : 1;
        int floorXp = game.XpForLevel(level), nextXp = game.XpForLevel(level + 1);
        if (readoutXpFill != null) readoutXpFill.fillAmount = joined ? (level >= SLHGame.MaxLevel ? 1f : Mathf.Clamp01((float)(game.xp[s] - floorXp) / Mathf.Max(1, nextXp - floorXp))) : 0f;
        // Life under a third is named in red: the one number a traveller must not have to look for.
        if (readoutHealthText != null) readoutHealthText.text = joined ? (game.health[s] < game.MaxHealth(s) * .3f ? "<color=#FF7366>" : "") + Mathf.CeilToInt(game.health[s]) + (game.health[s] < game.MaxHealth(s) * .3f ? "</color>" : "") : "";
        if (readoutFocusText != null) readoutFocusText.text = joined ? "" + Mathf.FloorToInt(game.focus[s]) : "";
        if (readoutPotionText != null) readoutPotionText.text = joined ? "药 " + game.potions[s] + "　Lv " + level : "";
        if (readoutLine != null) readoutLine.text = player.ReadoutLine();
    }

    private void RefreshWeapons(int s)
    {
        if (game.StarterOpen(s))
        {
            // Before the one-time choice, the backpack offers the three starting weapons and nothing else.
            pageInfo = Gold("起步武器三选一，只能选一次：点一张卡片。") + "\n" + Muted("之后随时从行囊召唤。");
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
        pageInfo = Muted(game.Hint(13, 0, -1));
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
        pageInfo = Gold("左手：" + game.OffHandName(worn)) + "\n" + Muted(game.OffHandNote(worn).Replace("\n", " "));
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
        pageInfo = Gold(WeaponName(chosenWeapon)) + "\n" + Muted(game.WeaponNote(chosenWeapon));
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
        {
            string loot = "";
            for (int c = 1; c <= 7; c++) if (game.materials[s * 7 + c - 1] > 0) loot += (loot.Length > 0 ? "　" : "") + "● " + game.MaterialName(c) + " " + game.materials[s * 7 + c - 1];
            // Three lines at most, in the order a recipe is paid in: the essence and the crystals every one of them
            // names, then the materials by their chapter, as many as the last line holds.
            pageInfo = Muted(game.ExplicitHints() ? "点一件装备即可合成。标着 ◆ 的，需要困难难度下的回响结晶。" : "回响越险，结晶越沉。")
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
        pageInfo = game.HintPage(HintKinds[chosen], c, s);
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
