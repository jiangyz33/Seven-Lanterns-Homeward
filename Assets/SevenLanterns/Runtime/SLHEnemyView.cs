using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

// Snapshot-only view: it cannot apply hits or mutate an encounter. It places the chapter's model and
// poses its joints from the authoritative state; gait, wind-up, strike, flinch, break and collapse are local.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHEnemyView : UdonSharpBehaviour
{
    public SLHGame game;
    public int enemyIndex;
    public GameObject model;
    public Transform telegraph;
    public Text label;
    // The plate above the model, turned about its upright to face the reader: one row with the name, a health bar with
    // its vital, a posture bar with its shield, and at the end the posture's numbers, which give way while the enemy
    // casts, stands broken or charges to a ring that runs out around the mark of what is coming, with the seconds
    // left. While it casts, the name gives way to the move it is making.
    public Transform plate;
    public GameObject healthRow;
    public GameObject postureRow;
    public GameObject statusRow;
    public Image healthFill;
    public Image postureFill;
    public Image castFill;
    public Image spine;
    public Text healthText;
    public Text postureText;
    public Text tellTime;
    // 0 is the broken core, 1 to 7 the mark of the guardian's attack shapes (the same shapes the ground shows), 8 the
    // last keeper's charge, 9 to 13 the creatures' shapes: a thrust, lanes, an order told, a burst, a tail.
    public GameObject[] castIcons = new GameObject[14];
    // Every drawing of the plate, and the material that ignores depth. Within PlateReach of the reader the whole plate
    // is drawn over trees and walls; beyond it, tested against the world as it was built.
    public Graphic[] plateGraphics;
    public Material overMaterial;
    public const float PlateReach = 15f;
    // How much larger a guardian stands than its mesh was built: a guardian was two metres and a half tall, the height of
    // the trees in the arena's beds, and read as one more creature (2026-12-26). Its plate, its footprint rings and its
    // click capsule are grown with it.
    public const float GuardianScale = 1.6f;
    private bool drawnOver;
    // The colours of the plate: life in red, a posture about to give way in gold, a cast running in ember. UdonSharp
    // has no static fields on a behaviour, so every view carries its own set.
    private Color lifeLow = new Color(1f, .45f, .4f), lifeFull = new Color(.86f, .27f, .3f);
    private Color postureCalm = new Color(.62f, .67f, .74f), postureEdge = new Color(.96f, .79f, .36f);
    private Color castRing = new Color(1f, .62f, .32f), breakRing = new Color(.96f, .79f, .36f), chargeRing = new Color(1f, .45f, .4f);
    private Color regularSpine = new Color(.62f, .67f, .74f), eliteSpine = new Color(.76f, .65f, 1f), guardianSpine = new Color(.96f, .79f, .36f);
    // How long the cast or the break that is running now took when it began, so the ring can run out over exactly that.
    private float castTotal = 1.3f;
    private float breakTotal = 3f;
    private bool wasBroken;
    private int shownHealth = -1;
    private int shownPosture = -1;
    public GameObject solidMarker;
    public GameObject brokenMarker;
    // Every species of every chapter, four to a chapter (0 to 27, as the species' own number less four), and the seven
    // guardians after them (28 to 34). Every model owns up to eight joints, laid out flat: Body, Head, ArmL, ArmR,
    // LegL, LegR, ExtraA, ExtraB.
    public GameObject[] chapterModels = new GameObject[35];
    public Transform[] limbs = new Transform[280];
    public Vector3[] limbRest = new Vector3[280];
    public Quaternion[] limbTurn = new Quaternion[280];
    // 0 biped, 1 quadruped, 2 floater, 3 scuttle, 4 a bird.
    public int[] limbGait = new int[35];
    // Each species' three parts, a shield, a focus and a crest: most species carry one or none of them.
    public GameObject[] kits = new GameObject[84];
    // The creatures' own shapes on the ground: three lanes (each a strip of the lane object), and a storm orb's shell.
    public GameObject telegraphLanes;
    public GameObject auraRing;
    // What each species is called, and how it is answered, in plain words.
    public string[] SpeciesNames = { "", "", "", "", "枝偶", "孢囊", "苔甲兽", "树壳守卫", "碎石矿偶", "风翼哨鸟", "采石偶", "巡矿卫长", "潮壳蟹", "雾泡灵", "淹卫", "潮闸守卫",
        "炉渣团", "铆甲兵", "炉口机关", "熔铠监工", "面具剑客", "影犬", "烛灵", "镜中剑客", "带电守卫", "风暴鸟", "导电珠", "追雷骑士", "", "", "", "守灯残像" };
    public string[] SpeciesAnswers = { "", "", "", "", "抬手才劈：格挡或侧移", "孢子球落在脚下：走开", "正面是壳：绕到侧面，背后当心尾击", "格挡它的挥臂：腹部会敞开 4 秒",
        "举盾推进：出招的一瞬打它，或让回程穿过", "栖在高处：俯冲落地时近战", "掷石后停顿：趁机贴近", "横扫后露背：绕到背后", "横着绕你：潮汐杖减速它",
        "脚下留毒泡：优先处理", "两连突刺：侧移或格挡", "按顺序轰三条水道：看顺序移动", "膨胀后自爆：膨胀时打死或后退", "正面厚甲：绕背或重击破甲",
        "按节奏喷火：看间隔通过", "第二锤卡地：打它背后", "别连打：架势中打它会挨反击", "绕着跑再扑：侧移", "造假身：认火苗，先打断",
        "两个分身：看脚下环印", "两连快突刺：侧移或格挡", "栖在高处放电：优先远程", "给队友护盾：先打它", "三连突刺：躲第三次", "", "", "", "突刺、横扫、光弹：正面硬" };
    public Material skin;
    public GameObject telegraphLine;
    public GameObject telegraphFan;
    public GameObject telegraphCircle;
    public GameObject telegraphRing;
    public GameObject telegraphCross;
    // What an attack looks like when it lands: a flash on the ground in the shape of the attack, a burst of dust or
    // fire, the shot a ranged guard throws, a line for the cross, the vines of the bud sword, and a voice.
    public Transform strikeFlash;
    public MeshFilter strikeFlashShape;
    public Mesh strikeDisc, strikeRing, strikeFan, strikeCracks;
    public ParticleSystem strikeDust, strikeFire;
    public Transform strikeShot;
    public LineRenderer strikeLine;
    public MeshRenderer vines;
    public AudioSource voice;
    public AudioClip soundRush, soundSweep, soundSlam, soundBlast, soundBurn, soundShatter;
    // The marks of damage: cracks of light standing on the body, which widen and redden as the enemy is worn down;
    // shards thrown when a part is knocked off it or it is beaten; the sparks and smoke of a body giving out.
    public MeshRenderer wound;
    public ParticleSystem shards, hurtSparks, hurtSmoke;
    // What the view has shown of the damage record so far: which blow, which part loss, and the part now falling off.
    private int seenHit = -1, seenPart = -1, shownLost;
    private float hitFlashUntil, hurtStage, nextEmber, nextSmoke;
    private GameObject fallingKit;
    private Vector3 fallFrom;
    private Quaternion fallTurn;
    private float fallSince;
    private bool wasActive;
    private bool wasCasting;
    // How many of the enemy's casts the authority has called off, as this view last read it: one more, and whatever the
    // view was drawing of that cast, the wind-up or the rush, stops without a strike.
    private int seenCancels;
    // The shape of the cast that is running, kept for the moment it lands.
    private int castShape;
    // The rush of a charge: from where the enemy stood to where the strike was aimed, over the authority's LungeSeconds.
    private Vector3 rushFrom, rushTo;
    private float rushSince, rushUntil, holdUntil, rushPuffAt;
    // The flash on the ground: where, how big, how long.
    private float flashSince, flashUntil, flashFrom, flashTo;
    private Color flashTint;
    // The shot in flight, the fire left burning, the line drawn.
    private Vector3 shotFrom, shotTo;
    private float shotSince, shotUntil;
    private float fireUntil;
    private int fireTick;
    private float lineUntil;
    private float lastHealth;
    // A blow the authority has counted while the shot that struck is still on its way: shown when the shot gets there.
    private float pendingBlowAt;
    private int pendingBlowCount;
    private float strikeUntil;
    private float flinchUntil;
    private float deathUntil;
    private float spawnAt;
    private float walk;
    private float mix;
    private float brokenMix;

    // Turn a joint by euler degrees away from its built pose.
    private void Turn(int slot, float x, float y, float z)
    {
        Transform limb = limbs[slot];
        if (limb == null) return;
        limb.localRotation = limbTurn[slot] * Quaternion.Euler(x, y, z);
    }

    private void Lift(int slot, float up, float forward)
    {
        Transform limb = limbs[slot];
        if (limb == null) return;
        limb.localPosition = limbRest[slot] + new Vector3(0f, up, forward);
    }

    private void Size(int slot, float x, float y, float z)
    {
        Transform limb = limbs[slot];
        if (limb == null) return;
        limb.localScale = new Vector3(x, y, z);
    }

    private void HideEffects()
    {
        if (telegraph != null) telegraph.gameObject.SetActive(false);
        if (label != null) label.text = "";
        if (plate != null) plate.gameObject.SetActive(false);
        if (statusRow != null) statusRow.SetActive(false);
        shownHealth = -1; shownPosture = -1;
        if (solidMarker != null) solidMarker.SetActive(false);
        if (brokenMarker != null) brokenMarker.SetActive(false);
        if (telegraphLanes != null) telegraphLanes.SetActive(false);
        if (auraRing != null) auraRing.SetActive(false);
        if (strikeFlash != null) strikeFlash.gameObject.SetActive(false);
        if (strikeShot != null) strikeShot.gameObject.SetActive(false);
        if (strikeLine != null) strikeLine.enabled = false;
        if (vines != null) vines.enabled = false;
        rushUntil = 0f; fireUntil = 0f; shotUntil = 0f; lineUntil = 0f;
        EndFall();
        if (wound != null) wound.enabled = false;
        hitFlashUntil = 0f; hurtStage = 0f;
    }

    // ---------------------------------------------------------------- damage

    // How worn down the enemy is: 0 whole, 1 wounded (under 60% of its life left), 2 battered (under 30%).
    public int Stage(int e)
    {
        float max = game.enemyMaxHealth[e];
        if (max <= 0f) return 0;
        float ratio = game.enemyHealth[e] / max;
        return ratio <= 0.3f ? 2 : ratio <= 0.6f ? 1 : 0;
    }

    // The signatures of skills and the marks of damage, drawn for everyone; the local player's own, since every
    // client has one and they read the same records.
    private SLHCombatFX Marks()
    {
        return game != null && game.localPlayer != null ? game.localPlayer.combatFX : null;
    }

    // The part a bit of the record stands for: a kit of a regular, or one of a guardian's two ornaments.
    private GameObject PartFor(int e, int index, int chapter, int bit)
    {
        if (bit == 1 || bit == 2 || bit == 4)
        {
            int k = bit == 1 ? 0 : bit == 2 ? 1 : 2;
            int at = (game.enemySpecies[index] - 4) * 3 + k;
            return at >= 0 && at < kits.Length ? kits[at] : null;
        }
        int slot = index * 8 + (bit == 8 ? 7 : 6);
        return slot < limbs.Length && limbs[slot] != null ? limbs[slot].gameObject : null;
    }

    // A part has been knocked off: it flies, spins and drops out of sight over eight tenths of a second, in a shower
    // of shards and a flash, with a word over the enemy's head.
    private void KnockOff(int e, int index, int chapter, float t)
    {
        int lost = game.enemyPartLost[e];
        int fresh = lost & ~shownLost;
        shownLost = lost;
        if (fresh == 0) return;
        GameObject part = null;
        for (int bit = 1; bit <= 16 && part == null; bit <<= 1) if ((fresh & bit) != 0) part = PartFor(e, index, chapter, bit);
        if (part == null) return;
        EndFall();
        fallingKit = part; fallFrom = part.transform.localPosition; fallTurn = part.transform.localRotation; fallSince = t;
        part.SetActive(true);
        Vector3 at = part.transform.position;
        if (shards != null) { shards.transform.position = at; shards.Emit(36); }
        Say(soundShatter, 1f);
        SLHCombatFX marks = Marks();
        if (marks != null)
        {
            marks.Word(game.enemyPositions[e] + Vector3.up * (e == 6 ? 2.6f * GuardianScale : 1.55f), "部位破坏", 2);
            marks.Glow(at, new Color(1f, .8f, .5f), 5f, 2.5f, .3f);
        }
    }

    private void EndFall()
    {
        if (fallingKit == null) return;
        fallingKit.transform.localPosition = fallFrom; fallingKit.transform.localRotation = fallTurn;
        fallingKit.SetActive(false);
        fallingKit = null;
    }

    // The part falls: up and out at first, then down, spinning.
    private void AnimateFall(float t)
    {
        if (fallingKit == null) return;
        float k = Mathf.Clamp01((t - fallSince) / 0.8f);
        if (k >= 1f) { EndFall(); return; }
        fallingKit.transform.localPosition = fallFrom + new Vector3(0.9f * k, 0.6f * k - 2.2f * k * k, 0.5f * k);
        fallingKit.transform.localRotation = fallTurn * Quaternion.Euler(420f * k, 260f * k, 0f);
    }

    // The last blow, as the authority recorded it: a flash through the whole body, sparks where it landed, and a
    // number over the enemy's head. Several blows between two snapshots are one number, marked with how many.
    private void TookBlow(int e, float t, int count)
    {
        hitFlashUntil = t + 0.09f;
        if (hurtSparks != null)
        {
            hurtSparks.transform.position = transform.position + Vector3.up * 1.1f * (e == 6 ? GuardianScale : 1f);
            hurtSparks.Emit((game.enemyHitKind[e] & 1) != 0 ? 22 : 9);
        }
        SLHCombatFX marks = Marks();
        if (marks != null) marks.Number(e, game.enemyPositions[e] + Vector3.up * (e == 6 ? 2.2f * GuardianScale : 1f), game.enemyHitAmount[e], game.enemyHitKind[e], count);
    }

    // Beaten: a shower of shards and a cloud of light, and the body goes white-hot before it folds.
    private void Shatter(float t)
    {
        if (shards != null) { shards.transform.position = transform.position + Vector3.up * 1f; shards.Emit(60); }
        if (skin != null) skin.SetFloat("_Flash", 1f);
        Say(soundShatter, 1f);
        SLHCombatFX marks = Marks();
        if (marks != null) marks.Motes(transform.position + Vector3.up * 1f, 70);
    }

    // ---------------------------------------------------------------- the strike

    // A cast begins. A ranged guard's shot is on its way from the first moment: a lump of light lobbed from its hand
    // to the mark, landing as the cast runs out, with a ribbon of light and a trail of sparks behind it
    // (SLHCombatFX.LooseShot). Before, a line was drawn from its hand to the mark for a moment instead (2026-12-26).
    private void Began(int shape, double now, float t)
    {
        castShape = shape;
        if (shape != 3) return;
        shotFrom = game.enemyOrigins[enemyIndex] + Vector3.up * 1.4f;
        shotTo = game.enemyAims[enemyIndex] + Vector3.up * .1f;
        float seconds = Mathf.Max(.2f, (float)(game.enemyCastEnds[enemyIndex] - now));
        SLHCombatFX marks = Marks();
        if (marks != null) marks.LooseShot(SLHCombatFX.ShotBolt, 4, shotFrom, shotTo, seconds, 2.2f);
        if (strikeShot == null) return;
        shotSince = t; shotUntil = t + seconds;
        strikeShot.position = shotFrom; strikeShot.gameObject.SetActive(true);
    }

    // The cast has run out: the blow lands, and the attack shows itself for what it was.
    private void Strike(int shape, double now, float t)
    {
        int e = enemyIndex;
        Vector3 origin = game.enemyOrigins[e] + Vector3.up * .06f, aim = game.enemyAims[e] + Vector3.up * .06f;
        Vector3 forward = game.enemyForwards[e]; forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        if (shape == 1)
        {
            // The charge: dust bursts from under it as it sets off, it throws up more all along its rush, and it lands
            // in a cloud of its own.
            Dust(origin + Vector3.up * .2f, 40); Say(soundRush, 1f);
            rushFrom = transform.position; rushTo = game.enemyLungeTo[e]; rushSince = t; rushUntil = t + SLHCombat.LungeSeconds; rushPuffAt = t;
        }
        else if (shape == 2)
        {
            // The sweep: a fan of light swung across the ground in front of it, and grit thrown up along it.
            Flash(strikeFan, origin, 7f, .35f, new Color(1f, .72f, .4f), Quaternion.LookRotation(forward));
            Dust(origin + forward * 2.5f + Vector3.up * .3f, 22); Say(soundSweep, .9f);
            Light(origin + forward * 2.5f + Vector3.up * .5f, new Color(1f, .72f, .4f), 6f, 1.6f, .3f);
        }
        else if (shape == 3)
        {
            // The shot lands where the mark stood: a burst, a scorch of light, and grit thrown out.
            Flash(strikeDisc, aim, 5f, .45f, new Color(1f, .62f, .26f), Quaternion.identity);
            Dust(aim + Vector3.up * .3f, 34); Say(soundBlast, 1f);
            Light(aim + Vector3.up * .5f, new Color(1f, .62f, .26f), 8f, 2.6f, .4f);
        }
        else if (shape == 4)
        {
            // The ring: the ground breaks all round it and the ring of it runs out to its edge.
            Flash(strikeRing, origin, 1f, .5f, new Color(1f, .62f, .32f), Quaternion.LookRotation(forward));
            Dust(origin + Vector3.up * .2f, 46); Dust(origin + forward * 5f, 20); Dust(origin - forward * 5f, 20);
            Dust(origin + new Vector3(forward.z, 0f, -forward.x) * 5f, 20); Dust(origin - new Vector3(forward.z, 0f, -forward.x) * 5f, 20);
            Say(soundSlam, 1f); Shake(origin, 9f);
            Light(origin + Vector3.up * .6f, new Color(1f, .62f, .32f), 12f, 3f, .5f);
        }
        else if (shape == 5)
        {
            // The cross: two lines of light run out from it both ways, and the ground cracks along them.
            Flash(strikeCracks, origin, 7f, 1.1f, new Color(1f, .72f, .36f), Quaternion.LookRotation(forward));
            Line(origin + Vector3.up * .5f, origin + forward * 8f + Vector3.up * .3f, .4f);
            Line(origin + Vector3.up * .5f, origin - forward * 8f + Vector3.up * .3f, .4f);
            Line(origin + Vector3.up * .5f, origin + new Vector3(forward.z, 0f, -forward.x) * 8f + Vector3.up * .3f, .4f);
            Line(origin + Vector3.up * .5f, origin - new Vector3(forward.z, 0f, -forward.x) * 8f + Vector3.up * .3f, .4f);
            Say(soundSlam, .9f);
            Light(origin + Vector3.up * .6f, new Color(1f, .72f, .36f), 9f, 2.4f, .4f);
        }
        else if (shape == 6)
        {
            // The ground burns where the mark stood: a scorch of light, and fire for a moment after.
            Flash(strikeDisc, aim, 6.4f, .6f, new Color(1f, .56f, .2f), Quaternion.identity);
            Dust(aim + Vector3.up * .3f, 20); Say(soundBurn, 1f);
            fireUntil = t + 1.5f;
            Light(aim + Vector3.up * .5f, new Color(1f, .56f, .2f), 8f, 2.6f, .9f);
        }
        else if (shape == 7)
        {
            // A feint: only a breath of air. Nothing lands, and nothing shows that anything might have.
            Say(soundSweep, .3f);
        }
        if (shape == 3 && strikeShot != null) strikeShot.gameObject.SetActive(false);
        shotUntil = 0f;
    }

    // The rush is over: the enemy has arrived where the strike was aimed, in a cloud of its own dust.
    private void Landed(float t)
    {
        if (strikeFlash == null) return;
        Vector3 at = rushTo + Vector3.up * .06f;
        Dust(at + Vector3.up * .2f, 46);
        Flash(strikeDisc, at, 2.6f, .4f, new Color(1f, .7f, .4f), Quaternion.identity);
        Say(soundSlam, .7f); Shake(at, 7f);
        Light(at + Vector3.up * .5f, new Color(1f, .7f, .4f), 7f, 2f, .35f);
    }

    // A shape of light laid on the ground: widening a little and fading over its moment.
    private void Flash(Mesh shape, Vector3 at, float size, float seconds, Color colour, Quaternion turn)
    {
        if (strikeFlash == null || strikeFlashShape == null) return;
        strikeFlashShape.sharedMesh = shape;
        strikeFlash.position = at; strikeFlash.rotation = turn;
        strikeFlash.localScale = new Vector3(size * .7f, 1f, size * .7f);
        MeshRenderer skin = strikeFlash.GetComponent<MeshRenderer>();
        if (skin != null) { skin.sharedMaterial.color = colour; skin.enabled = true; }
        flashTint = colour;
        strikeFlash.gameObject.SetActive(true);
        flashSince = Time.time; flashUntil = Time.time + seconds; flashFrom = size * .7f; flashTo = size;
    }

    // Light thrown on the ground where a strike landed, from the skill signatures' pooled lights: the world has no
    // other point lights, and a blow that lights the ground reads as one that landed.
    private void Light(Vector3 at, Color colour, float range, float intensity, float seconds)
    {
        SLHCombatFX marks = Marks();
        if (marks != null) marks.Glow(at, colour, range, intensity, seconds);
    }

    private void Dust(Vector3 at, int count)
    {
        if (strikeDust == null) return;
        strikeDust.transform.position = at;
        strikeDust.Emit(count);
    }

    // A line of light from one point to another, gone in a moment.
    private void Line(Vector3 from, Vector3 to, float seconds)
    {
        if (strikeLine == null) return;
        strikeLine.positionCount = 2; strikeLine.SetPosition(0, from); strikeLine.SetPosition(1, to);
        // The far end is half the light of the near one (the additive shader reads no alpha).
        strikeLine.startColor = new Color(1f, .8f, .45f); strikeLine.endColor = new Color(.5f, .31f, .15f, 1f);
        strikeLine.enabled = true; lineUntil = Time.time + seconds;
    }

    private void Say(AudioClip clip, float volume)
    {
        if (voice != null && clip != null) voice.PlayOneShot(clip, volume);
    }

    // A blow that breaks the ground near the local player is felt in both hands.
    private void Shake(Vector3 at, float reach)
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || Vector3.Distance(local.GetPosition(), at) > reach) return;
        local.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left, .2f, .7f, .5f);
        local.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, .2f, .7f, .5f);
    }

    // Everything the strike left behind, a moment later: the flash fading, the shot in flight, the fire, the line.
    private void AnimateStrike(int shape, bool casting, double now, float t)
    {
        int e = enemyIndex;
        if (strikeShot != null && shotUntil > 0f)
        {
            float k = Mathf.Clamp01((t - shotSince) / Mathf.Max(.01f, shotUntil - shotSince));
            // Lobbed: it rises on the way and comes down on the mark.
            Vector3 flat = Vector3.Lerp(shotFrom, shotTo, k);
            strikeShot.position = flat + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 2.2f);
            if (k >= 1f) { strikeShot.gameObject.SetActive(false); shotUntil = 0f; }
        }
        if (strikeFlash != null && strikeFlash.gameObject.activeSelf)
        {
            float k = Mathf.Clamp01((t - flashSince) / Mathf.Max(.01f, flashUntil - flashSince));
            float size = Mathf.Lerp(flashFrom, flashTo, k);
            strikeFlash.localScale = new Vector3(size, 1f, size);
            MeshRenderer skin = strikeFlash.GetComponent<MeshRenderer>();
            if (skin != null && skin.sharedMaterial != null)
            {
                // It fades by its light, not its alpha: the additive shader adds and never reads an alpha, so the
                // tint it was given is let down over its moment rather than darkened a little more each frame.
                float fade = 1f - k * k;
                skin.sharedMaterial.color = new Color(flashTint.r * fade, flashTint.g * fade, flashTint.b * fade, 1f);
            }
            if (k >= 1f) strikeFlash.gameObject.SetActive(false);
        }
        // Fire where the ground burns: while the cast runs out, and for a moment after it lands.
        if (strikeFire != null)
        {
            bool burning = (casting && shape == 6) || t < fireUntil;
            if (burning)
            {
                strikeFire.transform.position = game.enemyAims[e] + Vector3.up * .1f;
                // A tongue of flame every other frame while the cast runs out, and twice as many once it has landed.
                fireTick++;
                if (fireTick % 2 == 0) strikeFire.Emit(casting ? 1 : 2);
            }
        }
        if (strikeLine != null && strikeLine.enabled && t >= lineUntil) strikeLine.enabled = false;
        // Held by vines: the shoots stand about the enemy for as long as the authority holds it.
        if (vines != null) vines.enabled = game.enemyRootUntil[e] > now;
    }

    // A beaten enemy folds down into the floor instead of vanishing on the frame it dies.
    private void Collapse(GameObject current, int index, float t)
    {
        float k = Mathf.Clamp01(1f - (deathUntil - t) / 0.42f);
        current.transform.localScale = new Vector3(1f + k * 0.3f, Mathf.Max(0.04f, 1f - k), 1f + k * 0.3f);
        if (skin != null) skin.color = new Color(1f - k * 0.8f, 1f - k * 0.8f, 1f - k * 0.7f, 1f);
        int b = index * 8;
        Turn(b, 24f * k, 0f, 0f); Turn(b + 1, 30f * k, 0f, 0f);
        Turn(b + 2, 0f, 0f, 50f * k); Turn(b + 3, 0f, 0f, -50f * k);
    }

    private void Update()
    {
        if (game == null || enemyIndex < 0 || enemyIndex > 6) return;
        int e = enemyIndex;
        VRCPlayerApi local = Networking.LocalPlayer;
        bool active = game.enemyActive[e] && Utilities.IsValid(local) && game.FindSlot(local.playerId) >= 0 && game.IsCombat();
        float t = Time.time, dt = Time.deltaTime;
        int chapter = game.chapter;
        if (chapter < 1 || chapter > 7) return;
        SLHCombatFX marks = Marks();
        // Killed by a shot still on its way: the authority has counted the blow, and the enemy stands until the shot
        // gets there, then falls as the arrow lands on it (2026-12-26).
        if (!active && wasActive && game.enemyHealth[e] <= 0f && marks != null && marks.ShotArrival(e) > t) active = true;
        // Which model: a guardian by its chapter, any other by its species; where a species has no model of its own,
        // the chapter's first creature stands in.
        SLHCombat combat = game.combat;
        int species = game.enemySpecies[e];
        int index = e == 6 ? 28 + (chapter - 1) : species - 4;
        if (index < 0 || index >= chapterModels.Length || chapterModels[index] == null) index = e == 6 ? 28 + (chapter - 1) : (chapter - 1) * 4;
        if (index < 0 || index >= chapterModels.Length || chapterModels[index] == null) return;
        int trait = e == 6 || combat == null ? 0 : combat.SpeciesTrait(e);
        GameObject current = chapterModels[index];
        if (active && !wasActive)
        {
            spawnAt = t; lastHealth = game.enemyMaxHealth[e];
            // Whole again: whatever damage was shown is forgotten with the enemy that took it.
            shownLost = 0; seenHit = game.enemyHitSerial[e]; seenPart = game.enemyPartSerial[e]; seenCancels = game.enemyCancels[e]; hurtStage = 0f; hitFlashUntil = 0f; pendingBlowAt = 0f; pendingBlowCount = 0; EndFall();
        }
        if (!active && wasActive) { deathUntil = t + 0.42f; Shatter(t); }
        bool dying = !active && t < deathUntil;
        for (int i = 0; i < chapterModels.Length; i++)
            if (chapterModels[i] != null) chapterModels[i].SetActive(chapterModels[i] == current && (active || dying));
        if (!active)
        {
            if (model != null) model.SetActive(dying);
            if (dying) Collapse(current, index, t);
            HideEffects();
            wasActive = false; return;
        }
        if (model != null) model.SetActive(true);
        Vector3 goal = game.enemyPositions[e];
        float step = Vector3.Distance(goal, transform.position);
        // The authority has called off one more cast: the vines took the enemy, or it was broken while it wound up.
        // Nothing of that cast is drawn to its end: no rush, no landing, no strike.
        bool calledOff = game.enemyCancels[e] != seenCancels;
        if (calledOff) seenCancels = game.enemyCancels[e];
        if (t < rushUntil)
        {
            if (calledOff) rushUntil = 0f;
            else
            {
                // The rush of a charge: from where the enemy stood to where the strike was aimed, gathering speed as it
                // goes. The authority moves it by the same road; every client draws the rush itself, so that it is seen
                // the moment the cast runs out and not whenever the next snapshot happens to arrive.
                float k = Mathf.Clamp01((t - rushSince) / SLHCombat.LungeSeconds);
                transform.position = Vector3.Lerp(rushFrom, rushTo, k * k);
                // A puff under its feet every few frames, so that the road it takes stays marked for a moment.
                if (t >= rushPuffAt) { rushPuffAt = t + .04f; Dust(transform.position + Vector3.up * .15f, 6); }
            }
        }
        else
        {
            if (rushUntil > 0f) { rushUntil = 0f; transform.position = rushTo; holdUntil = t + .7f; Landed(t); }
            // The authority moves the enemy by the same road, but a client that is not the authority hears of it only
            // with the next snapshot. Until that comes, the enemy waits where its rush ended rather than drifting back
            // towards where the snapshot still says it is.
            bool waiting = t < holdUntil && Vector3.Distance(goal, rushTo) > 1.5f;
            if (!waiting) transform.position = !wasActive ? goal : Vector3.Lerp(transform.position, goal, Mathf.Clamp01(dt * 18f));
        }
        Vector3 forward = game.enemyForwards[e]; forward.y = 0f;
        if (forward.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(forward);
        // A perched bird stands above the ground its place is named by, until its dive brings it down; its plate goes with it.
        float perch = (trait == SLHCombat.TraitPerched || trait == SLHCombat.TraitStormBird) && game.enemyStance[e] != 6 ? 2.6f : 0f;
        if (model != null) model.transform.localPosition = Vector3.up * perch;
        if (plate != null) plate.localPosition = new Vector3(0f, (e == 6 ? 4.6f * GuardianScale : 2.6f) + perch, 0f);
        wasActive = true;
        double now = game.Now();
        bool broken = game.enemyBreakUntil[e] > now;
        bool marked = game.enemyMarkedUntil[e] > now;
        bool illusion = game.enemyKinds[e] == 6;
        int shape = game.enemyShapes[e];
        bool casting = shape != 0 && game.enemyCastEnds[e] > now;
        bool castingBegan = casting && !wasCasting;
        if (castingBegan) Began(shape, now, t);
        // The cast has run out: the blow has landed, and the attack shows itself for what it was. A cast that was
        // called off shows nothing.
        if (!casting && wasCasting)
        {
            if (calledOff) strikeUntil = 0f;
            else { strikeUntil = t + 0.3f; Strike(castShape, now, t); }
        }
        wasCasting = casting;
        // Swing: 0 at rest, +1 fully wound up at the end of a 1.3 s cast, then through to -1 and back to 0.
        float swing = 0f;
        if (casting)
        {
            float wind = Mathf.Clamp01(1f - (float)(game.enemyCastEnds[e] - now) / 1.3f);
            swing = wind * wind * (3f - 2f * wind);
        }
        else if (t < strikeUntil)
        {
            float k = 1f - (strikeUntil - t) / 0.3f;
            swing = k < 0.3f ? Mathf.Lerp(1f, -1f, k / 0.3f) : Mathf.Lerp(-1f, 0f, (k - 0.3f) / 0.7f);
        }
        float through = swing < 0f ? -swing : 0f;
        if (game.enemyHealth[e] < lastHealth - 0.01f && pendingBlowAt <= t) flinchUntil = t + 0.22f;
        lastHealth = game.enemyHealth[e];
        // The authority's record of the damage done: a new blow is a flash and a number; a new part lost is a part
        // flying off. How worn down the enemy is eases from look to look, so that nothing snaps.
        int kind = game.enemyKinds[e];
        int worn = Stage(e);
        // How much of the look of wear is shown: half for wounded, whole for battered, easing from look to look so
        // that nothing snaps.
        float wear = worn == 2 ? 1f : worn == 1 ? 0.5f : 0f;
        hurtStage += (wear - hurtStage) * Mathf.Clamp01(dt * 3f);
        if (seenHit < 0) seenHit = game.enemyHitSerial[e];
        if (seenPart < 0) seenPart = game.enemyPartSerial[e];
        if (game.enemyHitSerial[e] != seenHit)
        {
            int count = game.enemyHitSerial[e] - seenHit; seenHit = game.enemyHitSerial[e];
            // A shot on its way to this enemy brings its blow with it: the flash and the number wait for it to arrive,
            // and not the body's flinch alone. Several blows between two snapshots are one number, as ever.
            float arrival = marks != null ? marks.ShotArrival(e) : 0f;
            if (arrival > t) { pendingBlowCount = (pendingBlowAt > t ? pendingBlowCount : 0) + count; pendingBlowAt = arrival; }
            else { flinchUntil = t + 0.22f; TookBlow(e, t, count); }
        }
        if (pendingBlowAt > 0f && t >= pendingBlowAt)
        {
            int count = pendingBlowCount; pendingBlowAt = 0f; pendingBlowCount = 0;
            flinchUntil = t + 0.22f; TookBlow(e, t, count);
        }
        if (game.enemyPartSerial[e] != seenPart) { seenPart = game.enemyPartSerial[e]; KnockOff(e, index, chapter, t); }
        float flinch = t < flinchUntil ? (flinchUntil - t) / 0.22f : 0f;
        brokenMix += ((broken ? 1f : 0f) - brokenMix) * Mathf.Clamp01(dt * 6f);
        bool moving = !casting && step > 0.06f;
        walk += dt * (moving ? (limbGait[index] == 3 ? 13f : 8f) : 0f);
        mix += ((moving ? 1f : 0f) - mix) * Mathf.Clamp01(dt * 8f);
        float gait = Mathf.Sin(walk);
        int b = index * 8;
        int stance = game.enemyStance[e];
        switch (limbGait[index])
        {
            case 4:
                // A bird: the body bobs and the head pecks; the wings fold, and spread for a dive or to rise from the ground.
                Lift(b, Mathf.Sin(t * 2.2f) * 0.03f - 0.1f * brokenMix, 0f);
                Turn(b + 1, Mathf.Sin(t * 3.1f) * 8f - 30f * through + 20f * brokenMix + 12f * hurtStage, Mathf.Sin(t * 1.1f) * 12f, 0f);
                float flap = shape == 1 ? swing * 80f : Mathf.Sin(t * 5f) * (stance == 6 ? 30f : 6f);
                Turn(b + 2, 0f, 0f, 16f - flap); Turn(b + 3, 0f, 0f, -16f + flap);
                Turn(b + 4, -gait * 10f * mix, 0f, 0f); Turn(b + 5, gait * 10f * mix, 0f, 0f);
                Turn(b + 6, 0f, 0f, Mathf.Sin(t * 1.4f) * 10f - 20f * swing);
                Turn(b, -8f * swing + 10f * through, 0f, Mathf.Sin(t * 1.9f) * 5f);
                break;
            case 1:
                // Quadruped: diagonal pairs. The head rears in the wind-up and drives low on the strike. A worn one
                // carries its head low and its back sags.
                Turn(b + 2, gait * 30f * mix - through * 44f, 0f, 0f); Turn(b + 3, -gait * 30f * mix - through * 44f, 0f, 0f);
                Turn(b + 4, -gait * 30f * mix, 0f, 0f); Turn(b + 5, gait * 30f * mix, 0f, 0f);
                Turn(b + 1, -22f * swing + 50f * through + 22f * brokenMix - 10f * flinch + 14f * hurtStage, Mathf.Sin(t * 0.7f) * 5f, 0f);
                Lift(b, Mathf.Abs(gait) * 0.05f * mix + Mathf.Sin(t * 1.7f) * 0.02f - 0.25f * brokenMix - 0.06f * hurtStage, 0f);
                Turn(b, -6f * swing + 14f * through + 20f * brokenMix - 8f * flinch + 6f * hurtStage, 0f, 0f);
                if (chapter == 2)
                {
                    // Both wings rise for a true dive (shape 1); a feint (shape 7) lifts only the left wing.
                    float wing = Mathf.Sin(t * (casting ? 9f : 3f)) * (casting ? 26f : 16f);
                    float left = shape == 1 || shape == 7 ? swing : 0f, right = shape == 1 ? swing : 0f;
                    Turn(b + 6, 0f, -18f * left, 14f + wing - 85f * left); Turn(b + 7, 0f, 18f * right, -14f - wing + 85f * right);
                }
                else
                {
                    Turn(b + 6, 0f, 0f, Mathf.Sin(t * 1.3f) * 4f); Turn(b + 7, Mathf.Sin(t * 2.2f) * 18f, 0f, 0f);
                }
                break;
            case 2:
                // Floater: the bell drifts and breathes. It shrinks while drawing water and surges on the strike. A
                // worn one hangs lower and lists.
                Lift(b, Mathf.Sin(t * 1.4f) * 0.12f - 0.1f * swing + 0.18f * through - 0.1f * hurtStage, 0f);
                Size(b, 1f + 0.08f * swing - 0.1f * through, 1f - 0.14f * swing + 0.12f * through, 1f + 0.08f * swing - 0.1f * through);
                Turn(b + 1, Mathf.Sin(t * 1.9f) * 14f - 40f * through + 10f * hurtStage, 0f, Mathf.Cos(t * 1.3f) * 10f + 14f * hurtStage);
                for (int k = 0; k < 4; k++) Turn(b + 2 + k, Mathf.Sin(t * 2.1f + k * 1.6f) * (12f + 30f * swing), 0f, Mathf.Cos(t * 1.7f + k) * 9f);
                Turn(b + 6, 0f, 0f, -8f + Mathf.Sin(t * 1.5f) * 10f - 40f * swing); Turn(b + 7, 0f, 0f, 8f - Mathf.Sin(t * 1.5f + 1f) * 10f + 40f * swing);
                break;
            case 3:
                // Scuttle: legs patter sideways, the claws rear up and slam down. A worn one carries itself low.
                float snap = Mathf.Sin(t * 3.2f) * 9f;
                Turn(b + 4, 0f, gait * 22f * mix, 0f); Turn(b + 5, 0f, -gait * 22f * mix, 0f);
                Turn(b + 2, -70f * swing + 80f * through + snap + 24f * brokenMix, -14f * gait * mix, 18f);
                Turn(b + 3, -70f * swing + 80f * through - snap + 24f * brokenMix, 14f * gait * mix, -18f);
                Turn(b + 1, -12f * swing + 10f * brokenMix + 10f * hurtStage, Mathf.Sin(t * 1.1f) * 16f, 0f);
                Lift(b, Mathf.Abs(gait) * 0.03f * mix - 0.1f * brokenMix - 0.05f * hurtStage, 0f); Turn(b, 8f * through - 6f * flinch, 0f, 0f);
                Turn(b + 6, 0f, 0f, Mathf.Sin(t * 1.6f) * 6f);
                break;
            default:
                // Biped: legs and arms counter-swing, both arms rise for a cast and come down together. A worn one
                // lets its arms hang loose, bows its head, leans forward and staggers as it walks.
                Turn(b + 2, -gait * 24f * mix + swing * 95f + 24f * brokenMix + 10f * hurtStage, 0f, 6f + 9f * hurtStage);
                Turn(b + 3, gait * 24f * mix + swing * 95f + 24f * brokenMix + 10f * hurtStage, 0f, -6f - 9f * hurtStage);
                Turn(b + 4, gait * 34f * mix, 0f, 0f); Turn(b + 5, -gait * 34f * mix, 0f, 0f);
                Turn(b + 1, -10f * swing + 20f * brokenMix - 12f * flinch + Mathf.Sin(t * 0.9f) * 7f + 16f * hurtStage, 0f, 0f);
                Lift(b, Mathf.Abs(gait) * 0.06f * mix + Mathf.Sin(t * 2f) * 0.015f - 0.12f * brokenMix, -0.05f * flinch);
                Turn(b, 6f * mix - 10f * flinch + 22f * brokenMix - 6f * swing + 6f * hurtStage, 0f, Mathf.Sin(t * 3.1f) * 5f * mix * hurtStage);
                if (e == 6)
                {
                    // Boss extras: the keeper's halo spins, the herald's wings and the master's stacks flare with the cast.
                    // An ornament knocked off is left to its own fall.
                    float spin = chapter == 7 ? (t * 40f) % 360f : 0f;
                    if (limbs[b + 6] != null && limbs[b + 6].gameObject != fallingKit) Turn(b + 6, 0f, 0f, 6f + swing * 30f - spin);
                    if (limbs[b + 7] != null && limbs[b + 7].gameObject != fallingKit) Turn(b + 7, 0f, 0f, -6f - swing * 30f);
                }
                break;
        }
        // What a stance shows: a shield-bearer's shield forward, a fencer's guard up, a creature spent or stuck bowed
        // with its arms hanging, a belly thrown open to the reader. A bomber's swelling is in its size, below.
        float swell = stance == 1 ? Mathf.Clamp01(1f - (float)(game.enemyCastEnds[e] - now) / Mathf.Max(.1f, castTotal)) : 0f;
        if (stance == 2) Turn(b + 2, -72f, 0f, 18f);
        else if (stance == 3) { Turn(b + 2, -84f, 0f, 34f); Turn(b + 3, -84f, 0f, -34f); }
        else if (stance == 4) { Turn(b, 26f, 0f, 0f); Turn(b + 1, 18f, 0f, 0f); Turn(b + 2, 40f, 0f, 8f); Turn(b + 3, 40f, 0f, -8f); }
        else if (stance == 5) { Turn(b, -14f, 0f, 0f); Turn(b + 2, 30f, 0f, 26f); Turn(b + 3, 30f, 0f, -26f); }
        // Glow carries the state: a broken core flares white-hot, a marked enemy brightens, an illusion turns violet,
        // a creature under a storm orb's shell takes a blue sheen, a belly thrown open and a bomber swelling burn bright.
        // The tint never recolours the creature itself, which would mix the state colour into its own palette. Wear
        // is another matter: a wounded enemy is singed, a battered one charred, and its core burns the hotter for it;
        // and a blow lights the whole body white for a moment.
        bool shielded = e != 6 && combat != null && combat.ShieldedBy(e, now);
        Color tint = marked ? new Color(1.5f, 1.45f, 1.7f) : illusion ? new Color(0.75f, 0.5f, 1.1f) : shielded ? new Color(.8f, 1.25f, 1.35f) : Color.white;
        // The last chapter's road is the earlier chapters' creatures, faded.
        if (chapter == 7 && species >= 4 && species / 4 != 7) tint = new Color(tint.r * .72f, tint.g * .7f, tint.b * .68f, 1f);
        Color singe = new Color(1f - .18f * hurtStage, 1f - .26f * hurtStage, 1f - .26f * hurtStage, 1f);
        float flash = t < hitFlashUntil ? (hitFlashUntil - t) / 0.09f : 0f;
        if (skin != null)
        {
            skin.color = new Color(tint.r * singe.r, tint.g * singe.g, tint.b * singe.b, 1f);
            skin.SetFloat("_Emission", (broken ? 4.2f : stance == 1 || stance == 5 ? 3.2f : marked ? 2.4f : 1.5f) + 1.1f * hurtStage + 1.5f * swell);
            skin.SetFloat("_Flash", flash);
        }
        float grow = Mathf.Clamp01((t - spawnAt) / 0.35f);
        // A blow puffs the body up for the length of its flash; a bomber swells to half again its size as it winds up to burst;
        // and a guardian stands a guardian's own size larger than a creature.
        current.transform.localScale = Vector3.one * (0.3f + 0.7f * grow) * (kind == 3 ? 1.25f : 1f) * (e == 6 ? GuardianScale : 1f) * (1f + 0.05f * flash) * (1f + .5f * swell);
        // What it still carries: a kit knocked off stays off until the enemy is next spawned, and a part in flight is
        // left to its own fall.
        int lost = game.enemyPartLost[e];
        for (int k = 0; k < 3; k++)
        {
            // A species carries the part its own: a shield, a focus or a crest.
            int at = e == 6 ? -1 : (species - 4) * 3 + k;
            GameObject kit = at >= 0 && at < kits.Length ? kits[at] : null;
            if (kit == null || kit == fallingKit) continue;
            kit.SetActive(!illusion && (lost & (1 << k)) == 0 && combat != null && species >= 0 && species < SLHCombat.SpeciesCount && combat.speciesKit[species] == k);
        }
        // A storm orb's shell stands about it as far as it reaches.
        if (auraRing != null)
        {
            bool shell = trait == SLHCombat.TraitOrb && !illusion;
            if (auraRing.activeSelf != shell) auraRing.SetActive(shell);
            if (shell) auraRing.transform.localScale = new Vector3(1f + .04f * Mathf.Sin(t * 3f), 1f, 1f + .04f * Mathf.Sin(t * 3f));
        }
        if (e == 6)
        {
            if (limbs[b + 6] != null && limbs[b + 6].gameObject != fallingKit) limbs[b + 6].gameObject.SetActive((lost & 16) == 0);
            if (limbs[b + 7] != null && limbs[b + 7].gameObject != fallingKit) limbs[b + 7].gameObject.SetActive((lost & 8) == 0);
        }
        AnimateFall(t);
        // Cracks of light stand on the body where it is worn: orange at first, then red and flickering.
        if (wound != null)
        {
            bool show = hurtStage > 0.05f && !illusion && limbs[b] != null;
            wound.enabled = show;
            if (show)
            {
                wound.transform.position = limbs[b].position + transform.forward * 0.26f + Vector3.up * 0.05f;
                wound.transform.rotation = transform.rotation * Quaternion.Euler(90f, 0f, 0f);
                float size = 0.9f * hurtStage;
                wound.transform.localScale = new Vector3(size, size, size);
                float flicker = worn == 2 ? 0.8f + 0.3f * Mathf.Sin(t * 18f) : 1f;
                Color crack = worn == 2 ? new Color(1f, .25f, .12f) : new Color(1f, .58f, .2f);
                wound.sharedMaterial.color = new Color(crack.r * flicker, crack.g * flicker, crack.b * flicker, 1f);
            }
        }
        // A wounded enemy sheds an ember now and then; a battered one throws sparks and smokes.
        if (worn >= 1 && t >= nextEmber)
        {
            nextEmber = t + (worn == 2 ? 0.09f : 0.36f);
            if (hurtSparks != null) { hurtSparks.transform.position = transform.position + Vector3.up * (0.8f + 0.5f * Mathf.Sin(t * 2.3f)); hurtSparks.Emit(1); }
        }
        if (worn == 2 && t >= nextSmoke)
        {
            nextSmoke = t + 0.18f;
            if (hurtSmoke != null) { hurtSmoke.transform.position = transform.position + Vector3.up * 1.3f; hurtSmoke.Emit(1); }
        }
        if (solidMarker != null) solidMarker.SetActive(!illusion);
        if (brokenMarker != null) brokenMarker.SetActive(illusion);
        if (telegraph != null)
        {
            telegraph.gameObject.SetActive(casting);
            if (casting)
            {
                telegraph.position = game.enemyOrigins[e] + Vector3.up * 0.04f;
                telegraph.rotation = Quaternion.LookRotation(forward.sqrMagnitude > 0.01f ? forward : Vector3.forward);
            }
        }
        // The measure of the blow, and its lane: a thrust's length, a burst's radius, the gap in a volley, or the lane
        // struck in an order.
        float measure = game.enemyMeasure[e]; int lane = game.enemyLane[e];
        bool line = casting && (shape == 1 || shape == 7 || shape == SLHCombat.Thrust);
        if (telegraphLine != null && line)
        {
            if (shape == SLHCombat.Thrust)
            {
                // A thrust: a line as long as it reaches, a lane over where a lane is named.
                float length = Mathf.Max(1f, measure);
                telegraphLine.transform.localScale = new Vector3(2.4f, .035f, length);
                telegraphLine.transform.localPosition = new Vector3((lane - 1) * 3.2f, 0f, length * .5f);
            }
            else
            {
                // The line told is the line crossed: as long as the rush will be, and no longer. A feint warns the whole way,
                // since there is no rush behind it to measure it by.
                float length = (shape == 7 ? 14f : Vector3.Distance(game.enemyLungeTo[e], game.enemyOrigins[e])) + 1f;
                // The line is a unit block stretched to 2.7 by 14.5 m from half a metre behind the enemy: stretched again here.
                telegraphLine.transform.localScale = new Vector3(2.7f, .035f, length + .5f);
                telegraphLine.transform.localPosition = new Vector3(0f, 0f, length * .5f - .25f);
            }
        }
        if (telegraphLine != null) telegraphLine.SetActive(line);
        if (telegraphFan != null)
        {
            // A sweep before it, or a tail's flick behind it, as far as the tail reaches.
            bool fan = casting && (shape == 2 || shape == SLHCombat.Tail);
            telegraphFan.SetActive(fan);
            if (fan)
            {
                bool tail = shape == SLHCombat.Tail;
                telegraphFan.transform.localPosition = Vector3.zero;
                telegraphFan.transform.localRotation = tail ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                telegraphFan.transform.localScale = tail ? new Vector3(measure, .035f, measure) : new Vector3(7f, .035f, 7f);
            }
        }
        if (telegraphCircle != null)
        {
            bool disc = casting && (shape == 3 || shape == 6 || shape == SLHCombat.Burst);
            telegraphCircle.SetActive(disc);
            if (disc)
            {
                float diameter;
                if (shape == SLHCombat.Burst)
                {
                    // A burst grows about the creature as it swells to it.
                    float left = (float)(game.enemyCastEnds[e] - now);
                    diameter = measure * 2f * (.35f + .65f * Mathf.Clamp01(1f - left / Mathf.Max(.1f, castTotal)));
                    telegraphCircle.transform.position = game.enemyOrigins[e] + Vector3.up * 0.045f;
                }
                else
                {
                    diameter = shape == 6 ? 6.4f : measure > 0f ? measure * 2f : 5f;
                    telegraphCircle.transform.position = game.enemyAims[e] + Vector3.up * 0.045f;
                }
                telegraphCircle.transform.localScale = new Vector3(diameter, 0.045f, diameter);
            }
        }
        if (telegraphLanes != null)
        {
            bool lanes = casting && (shape == SLHCombat.Lanes || shape == SLHCombat.Order);
            telegraphLanes.SetActive(lanes);
            if (lanes)
            {
                float length = Mathf.Max(1f, measure);
                float run = (float)(game.enemyCastEnds[e] - now), total = Mathf.Max(.1f, castTotal);
                int order = game.enemyOrder[e];
                for (int l = 0; l < 3; l++)
                {
                    Transform strip = telegraphLanes.transform.Find("Lane" + l);
                    if (strip == null) continue;
                    // The gap in a volley is not told: it is the ground to stand on.
                    bool gap = shape == SLHCombat.Lanes && l == lane;
                    strip.gameObject.SetActive(!gap);
                    strip.localPosition = new Vector3((l - 1) * 3.2f, 0f, length * .5f);
                    strip.localScale = new Vector3(2.4f, .035f, length);
                    // An order told lights each lane in turn, in the order it will be struck, round twice.
                    Renderer skin = strip.GetComponent<Renderer>();
                    if (skin != null)
                    {
                        Color told = new Color(1f, .34f, .08f, .45f);
                        if (shape == SLHCombat.Order)
                        {
                            float clock = (total - run) % 1.2f;
                            for (int place = 0; place < 3; place++)
                                if ((order / (place == 0 ? 1 : place == 1 ? 3 : 9)) % 3 == l && clock >= place * .4f && clock < place * .4f + .3f) told = new Color(1f, .62f, .12f, 1f);
                        }
                        else told = new Color(1f, .34f, .08f, .9f);
                        skin.sharedMaterial.color = told;
                    }
                }
            }
        }
        if (telegraphRing != null) telegraphRing.SetActive(casting && shape == 4);
        // The builder may put both ring and cross under the fan if optional refs
        // are unavailable, but distinct prebuilt shapes are strongly preferred.
        if (telegraphCross != null) telegraphCross.SetActive(casting && shape == 5);
        AnimateStrike(shape, casting, now, t);
        if (plate != null)
        {
            plate.gameObject.SetActive(true);
            // Plain wording names the move and the dodge; riddle wording names the move only.
            bool plain = game.ExplicitHints();
            string name = EnemyName(plain);
            if (e == 6) name = "<color=#F5C95C>" + name + "</color>";
            else if (kind == 3) name = "<color=#C3A6FF>" + name + "</color>";
            // An illusion is a hollow copy: it is named, and has no life or posture to read.
            if (illusion) name = "<color=#C3A6FF>" + (plain ? "断裂环印 · 虚影" : "断环之影") + "</color>";
            if (spine != null) spine.color = e == 6 ? guardianSpine : kind == 3 ? eliteSpine : regularSpine;
            if (healthRow != null) healthRow.SetActive(!illusion);
            if (postureRow != null) postureRow.SetActive(!illusion);
            float health = game.enemyHealth[e], most = game.enemyMaxHealth[e];
            float postureMost = e == 6 ? 120f : kind == 3 ? 85f : 55f;
            float posture = game.enemyPosture[e];
            if (healthFill != null)
            {
                healthFill.fillAmount = Mathf.Clamp01(health / most);
                healthFill.color = health < most * .3f ? lifeLow : lifeFull;
            }
            if (healthText != null)
            {
                int whole = Mathf.CeilToInt(health);
                if (whole != shownHealth) { shownHealth = whole; healthText.text = whole + "/" + Mathf.CeilToInt(most); }
            }
            if (postureFill != null)
            {
                float part = Mathf.Clamp01(posture / postureMost);
                postureFill.fillAmount = part;
                postureFill.color = part >= .8f || broken ? postureEdge : postureCalm;
            }
            if (postureText != null)
            {
                int whole = Mathf.FloorToInt(posture);
                if (whole != shownPosture) { shownPosture = whole; postureText.text = whole + "/" + (int)postureMost; }
            }
            // The ring takes its whole span when the cast or the break begins, so it runs out over exactly that long.
            if (castingBegan) castTotal = (float)(game.enemyCastEnds[e] - now);
            if (broken && !wasBroken) breakTotal = (float)(game.enemyBreakUntil[e] - now);
            wasBroken = broken;
            bool charging = e == 6 && game.chapter == 7 && game.bossPhase == 3 && game.bossChargeUntil > now;
            // Something is coming: the posture's numbers give way to the ring and the mark, and the name to the move.
            bool coming = broken || casting || charging;
            if (statusRow != null) statusRow.SetActive(coming);
            if (postureText != null && postureText.gameObject.activeSelf == coming) postureText.gameObject.SetActive(!coming);
            string word = name;
            if (coming)
            {
                float left = (float)((charging ? game.bossChargeUntil : broken ? game.enemyBreakUntil[e] : game.enemyCastEnds[e]) - now);
                float total = charging ? 8f : broken ? breakTotal : castTotal;
                int mark = charging ? 8 : broken ? 0 : Mark(shape);
                if (mark < 0 || mark >= castIcons.Length) mark = 0;
                if (castFill != null)
                {
                    castFill.fillAmount = total > 0f ? Mathf.Clamp01(left / total) : 0f;
                    castFill.color = broken ? breakRing : charging ? chargeRing : castRing;
                }
                for (int i = 0; i < castIcons.Length; i++)
                    if (castIcons[i] != null) castIcons[i].SetActive(i == mark);
                // A cast in ember, a break in gold, the keeper's charge in red.
                string tell = charging ? (plain ? "熄灯冲击" : "灯灭") : broken ? (plain ? "灯核暴露" : "灯核") : Tell(plain, shape);
                word = "<color=#" + (broken ? "F5C95C" : charging ? "FF7366" : "FF9E52") + ">" + tell + "</color>";
                if (tellTime != null) tellTime.text = Mathf.CeilToInt(left) + (broken || charging ? "秒" : "");
            }
            if (label != null && label.text != word) label.text = word;
            if (Utilities.IsValid(local))
            {
                Vector3 head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                Vector3 away = plate.position - head; away.y = 0f;
                // It turns about its upright only: a plate that tipped with the eye read aslant from below.
                if (away.sqrMagnitude > 0.01f) plate.rotation = Quaternion.LookRotation(away);
                // Near the reader it is drawn over trees and walls; far off, in the world as it was built. Its size is
                // its built size whatever the distance.
                bool over = Vector3.Distance(head, plate.position) <= PlateReach;
                if (over != drawnOver && plateGraphics != null)
                {
                    drawnOver = over;
                    for (int i = 0; i < plateGraphics.Length; i++)
                        if (plateGraphics[i] != null) plateGraphics[i].material = over ? overMaterial : null;
                }
            }
        }
    }

    public Color RegionColor(int c)
    {
        if (c == 1) return new Color(0.3f, 0.65f, 0.3f);
        if (c == 2) return new Color(0.75f, 0.65f, 0.4f);
        if (c == 3) return new Color(0.2f, 0.65f, 0.8f);
        if (c == 4) return new Color(0.85f, 0.35f, 0.18f);
        if (c == 5) return new Color(0.55f, 0.4f, 0.8f);
        if (c == 6) return new Color(0.8f, 0.75f, 0.2f);
        return new Color(0.85f, 0.8f, 0.65f);
    }
    // The mark a shape is shown by on the plate: the guardian's seven as they are, the last keeper's charge at 8,
    // and the creatures' shapes after it.
    public static int Mark(int shape)
    {
        if (shape < SLHCombat.Thrust) return shape;
        if (shape > SLHCombat.Tail) return 0;
        return shape - SLHCombat.Thrust + 9;
    }

    // One word for what the attack is, paired with the mark the ground shows while it charges.
    public string Tell(bool plain, int shape)
    {
        if (shape >= SLHCombat.Thrust && shape <= SLHCombat.Tail)
        {
            if (shape == SLHCombat.Thrust) return plain ? "突刺 ━ · 侧移" : "突刺 ━";
            if (shape == SLHCombat.Lanes) return plain ? "风刃 ≡ · 站到缝里" : "风刃 ≡";
            if (shape == SLHCombat.Order) return plain ? "水道 · 看亮的顺序" : "水道 ⇅";
            if (shape == SLHCombat.Burst) return plain ? "圆心 ◎ · 快离开它周围" : "圆心 ◎";
            return plain ? "甩尾 ◢ · 离开背后" : "甩尾 ◢";
        }
        if (plain)
            return shape == 1 ? "直线 · 往旁躲" : shape == 2 ? "横扫 · 后退或绕侧" : shape == 3 ? "落点 · 快离开" : shape == 4 ? "环波 · 贴内圈或缺口" : shape == 5 ? "十字 · 走向四角" : shape == 6 ? "灼地 · 换一条路" : "假动作 · 虚线安全";
        return shape == 1 ? "长驱 ――" : shape == 2 ? "横扫 ◥" : shape == 3 ? "落点 ●" : shape == 4 ? "波纹 ◎" : shape == 5 ? "十字 ╋" : shape == 6 ? "灼地 ▣" : "虚招 〰";
    }

    public string GuardianName(int c, bool plain)
    {
        if (c == 1) return "缠根鹿王"; if (c == 2) return "裂翼石鹫";
        if (c == 3) return "深铃水母"; if (c == 4) return "废炉巨匠";
        if (c == 5) return plain ? "无面舞者 · 完整环印" : "无面舞者"; if (c == 6) return "断翼雷使";
        if (!plain) return "最后的守灯人";
        int phase = game.bossPhase;
        return "最后的守灯人 · 第" + (phase <= 1 ? "一" : phase == 2 ? "二" : phase == 3 ? "三" : phase.ToString()) + "相";
    }

    // Riddle wording names a creature by its look; plain wording says what it does and how it is answered. A species
    // the scene has no name for, as before there were any, is named as the old guards were.
    public string EnemyName(bool plain)
    {
        if (enemyIndex == 6) return GuardianName(game.chapter, plain);
        int kind = game.enemyKinds[enemyIndex];
        int species = game.enemySpecies[enemyIndex];
        if (species >= 4 && species < SpeciesNames.Length && SpeciesNames[species].Length > 0)
            return plain ? SpeciesNames[species] + " · " + SpeciesAnswers[species] : SpeciesNames[species];
        if (kind == 3) return plain ? "精英守卫 · " + game.ChapterName(game.chapter) : "灯芯守卫";
        if (kind == 2) return plain ? "远程守卫 · 离开落点" : "衔光守卫";
        if (kind == 1) return plain ? "重甲守卫 · 绕到侧后" : "披铁守卫";
        return "侵蚀守卫";
    }
}
