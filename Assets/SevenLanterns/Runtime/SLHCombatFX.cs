using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

// What a skill looks like, for everyone. The authority records each cast as it lands: which weapon, where it struck
// and what it touched. Every client reads that record and draws the weapon's own signature from it, so all of them
// see the same thing at the same place. It also draws the marks of damage over the enemies (numbers, words, light)
// as their views ask, and lends its lights to the enemies' own strikes. Nothing here is synchronised, and none of it
// touches the fight.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SLHCombatFX : UdonSharpBehaviour
{
    public SLHGame game;
    public SLHPlayer player;
    // Shapes of light laid flat on the ground or stood upright, each with a material of its own so that it can take
    // any colour. discShapes, in order: a disc, a ring, a thin ring, cracks, vines, an arc.
    public MeshRenderer[] flashes = new MeshRenderer[12];
    public Mesh[] discShapes = new Mesh[6];
    // Pillars of light standing up from a mark, and the dome of a ward.
    public MeshRenderer[] pillars = new MeshRenderer[3];
    public MeshRenderer dome;
    // Lines of light in two strokes each: a thin bright core, and a wide soft halo.
    public LineRenderer[] lines = new LineRenderer[6];
    public LineRenderer[] halos = new LineRenderer[6];
    // Shapes that travel from the hand to the mark, each with a streak behind it. travellerShapes: an orb, a bow, an
    // arrow, a thin ring, a ring, an arc.
    public Transform[] travellers = new Transform[6];
    public MeshRenderer[] travellerSkins = new MeshRenderer[6];
    public LineRenderer[] trails = new LineRenderer[6];
    public Mesh[] travellerShapes = new Mesh[6];
    // Bursts of light by hue (gold, green, teal, blue, orange, violet, crimson), each in three weights: sparks that
    // fly and fall, orbs that swell and drift, motes that hang in the air. Then white sparks for a white-hot core,
    // and smoke.
    public ParticleSystem[] sparks = new ParticleSystem[7], orbs = new ParticleSystem[7], motes = new ParticleSystem[7];
    public ParticleSystem whiteSparks, smoke;
    // Point lights for the moment something lands: two for any skill, and one great one for the staff's burst.
    public Light[] glows = new Light[2];
    public Light burst;
    // Numbers over the enemies' heads and words over the marks: ten lines of world text, used in turn.
    public Text[] numberTexts = new Text[10];
    public Transform[] numbers = new Transform[10];
    // The hunter's mark: a ring hanging over a marked enemy for as long as the mark lasts.
    public Transform huntMark;
    // Dangerous ground, sixteen places as the authority lays it: each a skin set where the ground harms, with a bubble's
    // dome and a flame's fire, shown by the ground's kind.
    public Transform[] hazardSkins = new Transform[16];
    public MeshRenderer[] hazardDomes = new MeshRenderer[16];
    public ParticleSystem[] hazardFire = new ParticleSystem[16];
    // The dome's own skin is a bubble's; dangerous water and a plate gone hot have skins of their own, put on the dome
    // by the ground's kind.
    public Material hazardWaterSkin, hazardHeatSkin;
    // The staff's burst is heard wherever it lands.
    public AudioSource voice;
    public AudioClip soundBurst;
    // What flies from the weapons that strike at a distance, for every traveller's and every enemy's shot (Loose): twelve
    // shots, each a thing that flies, an arrow, a bolt of light or a thrown shield, one of the three shown; a ribbon of
    // ten points behind it; sparks dropped along the way; a halo about it. Each shot has a skin for its bolt and a
    // glow for its halo of its own, so that each takes the colour of the shot it flies. Before, the normal attack of a
    // bow or a staff was a straight line drawn from the weapon to its mark and left there, and the sparks rose at the
    // mark the moment the shot was loosed (2026-12-26).
    public const int ShotCount = 12;
    public const int ShotArrow = 0, ShotBolt = 1, ShotDisc = 2;
    public Transform[] shots = new Transform[ShotCount];
    public GameObject[] shotArrows = new GameObject[ShotCount], shotBolts = new GameObject[ShotCount], shotDiscs = new GameObject[ShotCount];
    public LineRenderer[] shotRibbons = new LineRenderer[ShotCount];
    public ParticleSystem[] shotSparks = new ParticleSystem[ShotCount];
    public Transform[] shotHalos = new Transform[ShotCount];
    public Material[] shotSkins = new Material[ShotCount], shotGlows = new Material[ShotCount];
    // What a shot presses when it gets there: one of the things a blow presses (SLHInteraction.strike), for a shot
    // loosed at it by an attack (SLHPlayer.StrikeByAttack); nought for a shot at an enemy or at nothing.
    public SLHInteraction[] shotPress = new SLHInteraction[ShotCount];
    // How fast a shot flies, and the least and most time it may take however near or far its mark: near, it is seen
    // to leave the hand; far, it is not long on the way. An arrow rises this high at most. The authority counts a blow
    // the moment the shot is loosed, and the enemy's own show of it waits for the shot (ShotArrival, and the view's
    // waiting blow): so a shot is quick, and never long on the way. Public, to be tuned.
    public float shotSpeed = 64f, shotLeast = .05f, shotMost = .32f, shotRise = 1.1f;
    private const int RibbonPoints = 10;

    // The shapes of a flash, as discShapes lists them.
    private const int Disc = 0, Ring = 1, ThinRing = 2, Cracks = 3, Vines = 4, Arc = 5;
    // The travelling shapes, as travellerShapes lists them.
    private const int Orb = 0, Bow = 1, Arrow = 2, Loop = 3, Hoop = 4, Crescent = 5;
    // What a travelling shape does when it arrives.
    private const int Nothing = 0, Pop = 1, PopRing = 2, Thorn = 3, Back = 4, Mark = 5;
    private const int LinePoints = 12;
    private float[] flashUntil = new float[12], flashSince = new float[12], flashFrom = new float[12], flashTo = new float[12], flashPower = new float[12];
    private int flashNext;
    private float[] pillarUntil = new float[3], pillarSince = new float[3], pillarHeight = new float[3], pillarWidth = new float[3], pillarPower = new float[3];
    private int pillarNext;
    private float domeUntil, domeSince, domeSize, domeTall, domePower;
    private float[] lineUntil = new float[6];
    private int lineNext;
    private float[] travelUntil = new float[6], travelSince = new float[6], travelSize = new float[6];
    private int[] travelArrival = new int[6], travelHue = new int[6];
    private Vector3[] travelFrom = new Vector3[6], travelTo = new Vector3[6];
    private int travelNext;
    private float[] shotSince = new float[ShotCount], shotUntil = new float[ShotCount], shotFade = new float[ShotCount], shotArc = new float[ShotCount];
    private int[] shotKind = new int[ShotCount], shotHue = new int[ShotCount], shotTarget = new int[ShotCount];
    private Vector3[] shotFrom = new Vector3[ShotCount], shotTo = new Vector3[ShotCount];
    private int shotNext;
    private float[] glowUntil = new float[2], glowSince = new float[2], glowPeak = new float[2];
    private int glowNext;
    private float burstUntil, burstSince, burstPeak;
    private float[] numberBorn = new float[10], numberRise = new float[10], numberScale = new float[10], numberSize = new float[10];
    private Vector3[] numberFrom = new Vector3[10];
    private Color[] numberTint = new Color[10];
    private int numberNext;
    private int[] seenSerial = new int[4];
    // The light of each hue, in the order the bursts keep: gold, green, teal, blue, orange, violet, crimson.
    private Color[] Hues = { new Color(1f, .84f, .46f), new Color(.62f, 1f, .56f), new Color(.56f, 1f, .9f), new Color(.5f, .8f, 1f), new Color(1f, .62f, .26f), new Color(.82f, .68f, 1f), new Color(1f, .24f, .16f) };
    private bool vr;
    private bool scaleKnown;

    // The colour of a weapon's element: its trail, its sparks and its skill all carry it.
    public Color Element(int weapon) { return Hues[Hue(Family(weapon))]; }

    // The hue a family burns in.
    public int Hue(int family)
    {
        if (family == 1) return 1;
        if (family == 2) return 2;
        if (family == 3) return 3;
        if (family == 4) return 4;
        if (family == 5) return 5;
        if (family == 9) return 6;
        return 0;
    }

    // The signature a weapon shares: the traveller's sword and the warded greatsword send the same wave of light.
    public int Family(int weapon)
    {
        if (weapon == SLHGame.Staff) return 9;
        if (weapon == 1) return 1;
        if (weapon == 2 || weapon == 12 || weapon == 19) return 2;
        if (weapon == 3 || weapon == 11 || weapon == 17 || weapon == 18) return 3;
        if (weapon == 4 || weapon == 9 || weapon == 15) return 4;
        if (weapon == 5 || weapon == 13 || weapon == 16) return 5;
        if (weapon == 6) return 6;
        if (weapon == 7 || weapon == 10) return 7;
        if (weapon == 14) return 8;
        return 0;
    }

    private void Update()
    {
        if (game == null) return;
        float t = Time.time;
        VRCPlayerApi local = Networking.LocalPlayer;
        vr = Utilities.IsValid(local) && local.IsUserInVR();
        if (!scaleKnown) RememberScales();
        // Every cast the authority has recorded since the last frame is drawn once.
        for (int s = 0; s < 4; s++)
        {
            int serial = game.castSerial[s];
            if (serial == seenSerial[s]) continue;
            seenSerial[s] = serial;
            if (serial > 0) Draw(game.castWeapon[s], game.castTarget[s], game.castHits[s], game.castPoint[s], Hand(s));
        }
        AnimateFlashes(t);
        AnimatePillars(t);
        AnimateLines(t);
        AnimateTravels(t);
        AnimateShots(t);
        AnimateLights(t);
        AnimateNumbers(t);
        PlaceHuntMark(t);
        DrawHazards(t);
    }

    // The dangerous ground, as the authority lays it: a bubble as a pale dome that trembles, dangerous water as a
    // shallow blue pool, a plate gone hot as a low red glow, a flame as fire standing on the spot, each as wide as the
    // authority says and gone when its time is past.
    private void DrawHazards(float t)
    {
        if (hazardSkins == null) return;
        double now = game.Now();
        for (int h = 0; h < hazardSkins.Length && h < 16; h++)
        {
            Transform skin = hazardSkins[h];
            if (skin == null) continue;
            int kind = game.hazardKind[h];
            bool on = kind != 0 && game.hazardUntil[h] > now;
            if (skin.gameObject.activeSelf != on) skin.gameObject.SetActive(on);
            if (!on) continue;
            float radius = game.hazardRadius[h], pulse = 1f + .06f * Mathf.Sin(t * 5f + h);
            skin.position = game.hazardPos[h];
            // A bubble stands as a dome; dangerous water lies as a shallow pool; a plate gone hot as a low red glow.
            bool domed = kind == SLHCombat.HazardBubble || kind == SLHCombat.HazardFoam || kind == SLHCombat.HazardOverheat;
            float rise = kind == SLHCombat.HazardFoam ? .14f : kind == SLHCombat.HazardOverheat ? .45f : 1f;
            skin.localScale = new Vector3(radius * 2f * pulse, domed ? radius * 2f * pulse * rise : 1f, radius * 2f * pulse);
            if (hazardDomes != null && h < hazardDomes.Length && hazardDomes[h] != null)
            {
                hazardDomes[h].enabled = domed;
                Material skinOf = kind == SLHCombat.HazardFoam ? hazardWaterSkin : kind == SLHCombat.HazardOverheat ? hazardHeatSkin : null;
                if (skinOf != null && hazardDomes[h].sharedMaterial != skinOf) hazardDomes[h].sharedMaterial = skinOf;
            }
            if (hazardFire != null && h < hazardFire.Length && hazardFire[h] != null)
            {
                bool burning = kind == SLHCombat.HazardFlame;
                if (burning && !hazardFire[h].isEmitting) hazardFire[h].Play();
                else if (!burning && hazardFire[h].isEmitting) hazardFire[h].Stop();
            }
        }
    }

    // The size each line of text was built at, so that it can be grown for a big number and set back again.
    private void RememberScales()
    {
        scaleKnown = true;
        for (int i = 0; i < numbers.Length && i < numberScale.Length; i++)
            if (numbers[i] != null) numberScale[i] = numbers[i].localScale.x;
    }

    // Where a cast begins: the right hand of whoever made it, or a little before their eye on a desktop.
    private Vector3 Hand(int s)
    {
        VRCPlayerApi maker = VRCPlayerApi.GetPlayerById(game.rosterIds[s]);
        if (!Utilities.IsValid(maker)) return game.castPoint[s];
        if (maker.IsUserInVR()) return maker.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position;
        VRCPlayerApi.TrackingData head = maker.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        return head.position + head.rotation * new Vector3(.3f, -.3f, .6f);
    }

    // The signature of a weapon's skill, drawn from the hand that made it to where it landed: every one of them a
    // white-hot core, a wave of its own colour, a pillar or a ring or a streak in between, light thrown on the ground,
    // and three weights of sparks.
    private void Draw(int weapon, int target, int hits, Vector3 point, Vector3 hand)
    {
        int family = Family(weapon);
        int hue = Hue(family);
        Color colour = Hues[hue], white = new Color(1f, .97f, .9f);
        Vector3 ground = point; ground.y += .04f;
        Vector3 mid = point + Vector3.up * .9f;
        Vector3 onward = Forward(hand, point);
        if (family == 0)
        {
            // The sword's wave: a crescent of light flies to the mark, breaks in a white-hot ring, and runs on through
            // whatever stood behind it.
            Travel(Crescent, hand, mid, .16f, colour, 1.3f, PopRing, hue);
            if (target >= 0 && hits != (1 << target)) Beam(mid, mid + onward * 3.4f, colour, .32f, 0f);
        }
        else if (family == 1)
        {
            // Vines: a ring of thorned shoots grows out of the ground under the enemy and stands for as long as they last.
            Flash(Vines, ground, .3f, 1.7f, 1.4f, colour, 1.5f, point, false);
            Flash(Disc, ground, .3f, 2.4f, .5f, colour, 1f, point, false);
            Burst(hue, mid, 50, 26, 70);
            Glow(point + Vector3.up, colour, 6f, 1.8f, .6f);
        }
        else if (family == 2)
        {
            // The ring: it flies out, strikes, and comes back to the hand, leaving ghosts of itself along the way.
            Travel(Hoop, hand, mid, .2f, colour, 1f, Back, hue);
        }
        else if (family == 3)
        {
            // The tide: a burst of water where it struck, two ripples running out, a short pillar of spray, and light.
            Flash(Disc, ground, .5f, 4f, .6f, colour, 1.3f, point, false);
            Flash(Ring, ground, .5f, 6f, .55f, colour, 1.9f, point, false);
            Flash(Ring, ground, .8f, 8f, .75f, colour, 1.4f, point, false);
            Pillar(ground, 2.4f, 1f, .45f, colour, 1.1f);
            Burst(hue, mid, 70, 48, 50);
            Glow(mid, colour, 9f, 2.6f, .5f);
        }
        else if (family == 4)
        {
            // The hammer: the ground breaks where it lands, a ring of it runs out, a pillar stands up out of the crack,
            // dust rises, and everything near is lit.
            Flash(Cracks, ground, .6f, 2.8f, 1.3f, colour, 1.7f, point, false);
            Flash(Ring, ground, .5f, 7f, .5f, colour, 2.1f, point, false);
            Flash(Disc, ground, .4f, 2.5f, .22f, white, 2.6f, point, false);
            Pillar(ground, 4f, 1.2f, .45f, colour, 1.1f);
            Puff(ground + Vector3.up * .2f, 26);
            Burst(hue, mid, 120, 30, 40);
            Burst(-1, mid, 60, 0, 0);
            Glow(point + Vector3.up, colour, 11f, 3.6f, .55f);
            Shake(point, 8f, .2f, .7f);
        }
        else if (family == 5)
        {
            // The bow: one arrow of light, and the hunter's mark left hanging over the enemy.
            Travel(Arrow, hand, mid, .13f, colour, 1.2f, Mark, hue);
        }
        else if (family == 6)
        {
            // The lance: lightning from the hand to the enemy, in three strokes, leaping on to each one it chained to.
            Beam(hand, mid, colour, .35f, .18f);
            Beam(hand, mid, white, .28f, .14f);
            Beam(hand + Vector3.up * .3f, mid + Vector3.right * .2f, colour, .3f, .22f);
            Flash(Disc, ground, .4f, 2.4f, .25f, white, 2.6f, point, false);
            Burst(hue, mid, 110, 14, 30);
            Glow(mid, colour, 9f, 2.8f, .35f);
            for (int e = 0; e < 7; e++)
            {
                if (e == target || (hits & (1 << e)) == 0) continue;
                Vector3 there = game.enemyPositions[e] + Vector3.up;
                Beam(mid, there, colour, .3f, .22f);
                Burst(hue, there, 40, 6, 10);
            }
        }
        else if (family == 7)
        {
            // The lantern's ward and the shields' walls: a dome of warm light about the spot, a ring running out to its
            // edge, and motes rising the whole while.
            // Seen mostly from inside, the dome is a breath of warm light over everything, not a wall of it.
            Dome(point, 9f, 4f, .8f, colour, .3f);
            Flash(Ring, ground, .8f, 9f, .9f, colour, 1.3f, point, false);
            Burst(hue, point + Vector3.up * 1.2f, 30, 40, 90);
            Glow(point + Vector3.up * 2f, colour, 12f, 2.4f, 1.2f);
        }
        else if (family == 9)
        {
            // The staff's burst: a streak of crimson to the mark, then a white-hot core, three rings running out to
            // eighteen metres, a pillar twelve metres tall, a cloud of embers and smoke, and a light felt across the arena.
            Beam(hand, mid, colour, .25f, 0f);
            Flash(Disc, ground, .5f, 4.5f, .3f, white, 3.4f, point, false);
            Flash(Ring, ground, .5f, 10f, .6f, colour, 2.8f, point, false);
            Flash(Ring, ground, .8f, 14f, .75f, colour, 2.2f, point, false);
            Flash(Ring, ground, 1.2f, 18f, .9f, colour, 1.7f, point, false);
            Pillar(ground, 12f, 2.6f, .9f, colour, 1.9f);
            Puff(ground + Vector3.up * .3f, 60);
            Burst(hue, mid, 150, 90, 80);
            Burst(-1, mid, 80, 0, 0);
            BurstLight(point + Vector3.up, new Color(1f, .45f, .2f), 24f, 8f, .9f);
            Shake(point, 18f, .5f, 1f);
            if (voice != null && soundBurst != null) { voice.transform.position = point; voice.PlayOneShot(soundBurst, 1f); }
        }
        else
        {
            // Twin blades: two crescents crossing where they struck.
            Travel(Crescent, hand, mid, .14f, colour, .9f, Pop, hue);
            Flash(Arc, mid, .4f, 2.6f, .35f, colour, 2f, onward, true);
            Flash(Arc, mid + Vector3.up * .1f, .3f, 2.2f, .35f, colour, 2f, point + (point - hand), true);
            Burst(hue, mid, 70, 20, 20);
        }
    }

    private Vector3 Forward(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from; direction.y = 0f;
        return direction.sqrMagnitude > 0.01f ? direction.normalized : Vector3.forward;
    }

    // ---------------------------------------------------------------- shapes of light

    // A shape of light at `at`: laid flat on the ground, or stood upright across the way the cast travelled when
    // `upright`. It widens from `from` to `to` metres and loses its light over its moment.
    private void Flash(int shape, Vector3 at, float from, float to, float seconds, Color colour, float power, Vector3 facing, bool upright)
    {
        if (flashes.Length == 0) return;
        int i = flashNext; flashNext = (flashNext + 1) % flashes.Length;
        MeshRenderer flash = flashes[i];
        if (flash == null) return;
        MeshFilter filter = flash.GetComponent<MeshFilter>();
        if (filter != null && shape >= 0 && shape < discShapes.Length && discShapes[shape] != null) filter.sharedMesh = discShapes[shape];
        flash.transform.position = at;
        Vector3 look = facing; look.y = 0f;
        if (upright) flash.transform.rotation = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward) * Quaternion.Euler(90f, 0f, 0f);
        else flash.transform.rotation = Quaternion.identity;
        flash.transform.localScale = new Vector3(from, 1f, from);
        Material skin = flash.sharedMaterial;
        if (skin != null)
        {
            // The shader draws each shape softly by its own measure: a disc fades from its centre, a ring across its
            // band, a thin shape evenly.
            bool band = shape == Ring || shape == ThinRing || shape == Arc;
            skin.color = new Color(colour.r, colour.g, colour.b, 1f);
            skin.SetFloat("_Power", power);
            skin.SetFloat("_Mode", band ? 3f : shape == Cracks || shape == Vines ? 2f : 0f);
            if (shape == ThinRing) { skin.SetFloat("_Ring", .95f); skin.SetFloat("_Band", .07f); }
            else if (shape == Arc) { skin.SetFloat("_Ring", .86f); skin.SetFloat("_Band", .11f); }
            else { skin.SetFloat("_Ring", .81f); skin.SetFloat("_Band", .2f); }
            skin.SetFloat("_Core", shape == Disc ? .7f : .3f);
        }
        flash.gameObject.SetActive(true);
        flashSince[i] = Time.time; flashUntil[i] = Time.time + seconds; flashFrom[i] = from; flashTo[i] = to; flashPower[i] = power;
    }

    // A pillar of light standing up from a mark: `height` tall, `width` across at its foot, bright at the base and
    // fading towards its top, gone in `seconds`.
    private void Pillar(Vector3 at, float height, float width, float seconds, Color colour, float power)
    {
        if (pillars.Length == 0) return;
        int i = pillarNext; pillarNext = (pillarNext + 1) % pillars.Length;
        MeshRenderer pillar = pillars[i];
        if (pillar == null) return;
        pillar.transform.position = at; pillar.transform.rotation = Quaternion.identity;
        Material skin = pillar.sharedMaterial;
        if (skin != null) { skin.color = new Color(colour.r, colour.g, colour.b, 1f); skin.SetFloat("_Mode", 1f); skin.SetFloat("_Core", .5f); }
        pillar.gameObject.SetActive(true);
        pillarSince[i] = Time.time; pillarUntil[i] = Time.time + seconds;
        pillarHeight[i] = height; pillarWidth[i] = width; pillarPower[i] = power;
    }

    // A dome of light over a spot: `size` across and `tall` high, for the length of a ward.
    private void Dome(Vector3 at, float size, float tall, float seconds, Color colour, float power)
    {
        if (dome == null) return;
        dome.transform.position = at; dome.transform.rotation = Quaternion.identity;
        Material skin = dome.sharedMaterial;
        if (skin != null) { skin.color = new Color(colour.r, colour.g, colour.b, 1f); skin.SetFloat("_Mode", 1f); skin.SetFloat("_Core", 0f); }
        dome.gameObject.SetActive(true);
        domeSince = Time.time; domeUntil = Time.time + seconds; domeSize = size; domeTall = tall; domePower = power;
    }

    // A line of light from one point to another in two strokes, a bright core in a soft halo; `jag` makes it leap
    // about like lightning.
    private void Beam(Vector3 from, Vector3 to, Color colour, float seconds, float jag)
    {
        if (lines.Length == 0) return;
        int i = lineNext; lineNext = (lineNext + 1) % lines.Length;
        LineRenderer line = lines[i];
        if (line == null) return;
        Vector3 direction = to - from;
        Vector3 side = Vector3.Cross(direction, Vector3.up);
        if (side.sqrMagnitude < 0.01f) side = Vector3.right;
        side = side.normalized;
        LineRenderer halo = halos[i];
        line.positionCount = LinePoints;
        for (int p = 0; p < LinePoints; p++)
        {
            float k = p / (float)(LinePoints - 1);
            Vector3 leap = (p == 0 || p == LinePoints - 1) ? Vector3.zero
                : (side * ((p % 2 == 0 ? 1f : -1f) * jag) + Vector3.up * ((p % 3 - 1) * jag * .6f)) * Mathf.Sin(k * Mathf.PI);
            Vector3 at = from + direction * k + leap;
            line.SetPosition(p, at);
            if (halo != null) { halo.positionCount = LinePoints; halo.SetPosition(p, at); }
        }
        Material core = line.sharedMaterial, haze = halo != null ? halo.sharedMaterial : null;
        if (core != null) { core.color = new Color(colour.r, colour.g, colour.b, 1f); core.SetFloat("_Mode", 2f); }
        if (haze != null) { haze.color = new Color(colour.r, colour.g, colour.b, 1f); haze.SetFloat("_Mode", 2f); }
        line.startWidth = .04f; line.endWidth = .015f; line.enabled = true;
        if (halo != null) { halo.startWidth = .12f; halo.endWidth = .05f; halo.enabled = true; }
        lineUntil[i] = Time.time + seconds;
    }

    // A shape on its way from the hand to the mark with a streak behind it, and what it does when it gets there.
    private void Travel(int shape, Vector3 from, Vector3 to, float seconds, Color colour, float size, int arrival, int hue)
    {
        if (travellers.Length == 0) return;
        int i = travelNext; travelNext = (travelNext + 1) % travellers.Length;
        Transform traveller = travellers[i];
        if (traveller == null) return;
        MeshFilter filter = traveller.GetComponent<MeshFilter>();
        if (filter != null && shape >= 0 && shape < travellerShapes.Length && travellerShapes[shape] != null) filter.sharedMesh = travellerShapes[shape];
        traveller.transform.position = from;
        traveller.transform.rotation = Quaternion.LookRotation(Forward(from, to)) * Quaternion.Euler(shape == Orb ? 0f : 90f, 0f, 0f);
        traveller.transform.localScale = Vector3.one * size;
        traveller.gameObject.SetActive(true);
        Material skin = i < travellerSkins.Length && travellerSkins[i] != null ? travellerSkins[i].sharedMaterial : null;
        if (skin != null) { skin.color = new Color(colour.r, colour.g, colour.b, 1f); skin.SetFloat("_Mode", 2f); }
        LineRenderer trail = i < trails.Length ? trails[i] : null;
        if (trail != null) { trail.enabled = true; trail.positionCount = 2; trail.startWidth = .22f; trail.endWidth = .05f; }
        Material streak = trail != null ? trail.sharedMaterial : null;
        if (streak != null) { streak.color = new Color(colour.r, colour.g, colour.b, 1f); streak.SetFloat("_Mode", 2f); }
        travelSince[i] = Time.time; travelUntil[i] = Time.time + seconds; travelFrom[i] = from; travelTo[i] = to;
        travelSize[i] = size; travelArrival[i] = arrival; travelHue[i] = hue;
    }

    private void Arrive(int i)
    {
        Color colour = Hues[travelHue[i]], white = new Color(1f, .97f, .9f);
        Vector3 at = travelTo[i], back = travelFrom[i]; Vector3 ground = at; ground.y = .04f;
        int hue = travelHue[i];
        int arrival = travelArrival[i];
        travelUntil[i] = 0f;
        travellers[i].gameObject.SetActive(false);
        if (i < trails.Length && trails[i] != null) trails[i].enabled = false;
        if (arrival == Back)
        {
            // The ring comes back to the hand it left from, leaving ghosts of itself where it struck.
            Travel(Hoop, at, back, .38f, colour, travelSize[i], Nothing, hue);
            Flash(ThinRing, at, .5f, 2.2f, .35f, colour, 1.8f, at - back, true);
            Flash(ThinRing, at + Vector3.up * .1f, .9f, 3f, .45f, colour, 1.2f, at - back, true);
            Burst(hue, at, 40, 20, 20);
            Glow(at, colour, 7f, 2f, .35f);
        }
        else if (arrival == Thorn) Flash(Vines, ground, .3f, 1.7f, 1.4f, colour, 1.5f, at, false);
        else if (arrival == Mark)
        {
            // The arrow's mark: the hunter's ring hangs over the enemy from now on.
            Flash(ThinRing, ground, .4f, 2.2f, .5f, colour, 1.9f, at, false);
            Flash(Disc, at, .2f, 1.4f, .22f, white, 2.4f, at - back, true);
            Burst(hue, at, 40, 22, 24);
            Glow(at, colour, 7f, 2f, .35f);
        }
        else if (arrival == PopRing)
        {
            Flash(Disc, ground, .4f, 2.4f, .25f, white, 2.8f, at, false);
            Flash(Ring, ground, .6f, 4.6f, .5f, colour, 1.9f, at, false);
            Flash(Arc, at, .6f, 2.6f, .3f, colour, 1.8f, at - back, true);
            Burst(hue, at, 90, 30, 30);
            Glow(at, colour, 9f, 2.6f, .45f);
        }
        else if (arrival == Pop)
        {
            Flash(Disc, ground, .3f, 1.8f, .2f, white, 2.6f, at, false);
            Burst(hue, at, 50, 16, 16);
            Glow(at, colour, 7f, 2f, .3f);
        }
    }

    // ---------------------------------------------------------------- shots

    // A shot from a weapon that strikes at a distance, in the colour of the weapon's element: an arrow from the bows and
    // the thrown spear, a thrown ring or shield from those that strike so, and a bolt of light from the staff, the tide
    // staff and the lantern.
    public void Loose(int weapon, Vector3 from, Vector3 to) { LooseAt(weapon, from, to, -1); }

    // The same, aimed at an enemy by its place in the pool: the enemy's show of the blow waits for this shot.
    public void LooseAt(int weapon, Vector3 from, Vector3 to, int target) { LooseAt(weapon, from, to, target, null); }

    // The same, carrying a thing to press where it lands: an attack that meets one of the things a blow presses looses
    // its shot at it, and the press is the shot's arrival (SLHPlayer.StrikeByAttack).
    public void LooseAt(int weapon, Vector3 from, Vector3 to, int target, SLHInteraction press)
    {
        bool thrown = weapon == 2 || weapon == 12 || weapon == 19, arrow = weapon == 5 || weapon == 13 || weapon == 16;
        int place = LooseShot(thrown ? ShotDisc : arrow ? ShotArrow : ShotBolt, Hue(Family(weapon)), from, to, 0f, 0f);
        if (place >= 0) { shotTarget[place] = target; shotPress[place] = press; }
    }

    // The thing the shot of a place is to press when it gets there, if any: for whoever looks.
    public SLHInteraction ShotPress(int place) { return place >= 0 && place < shotPress.Length ? shotPress[place] : null; }

    // When the shot on its way to an enemy gets there, if one is on its way: the sooner the better, and nought when
    // none is.
    public float ShotArrival(int enemy)
    {
        float soonest = 0f, t = Time.time;
        for (int i = 0; i < ShotCount; i++)
            if (shotUntil[i] > t && shotTarget[i] == enemy && (soonest <= 0f || shotUntil[i] < soonest)) soonest = shotUntil[i];
        return soonest;
    }

    // A shot as it is: of a kind, in a hue, from where to where. `seconds` nought lets it take its own time by its
    // distance; `arc` lifts the middle of its way that high, an arrow's own lift when it is nought and the shot an arrow.
    // It tells the place the shot took in the pool, for whoever would name its mark.
    public int LooseShot(int kind, int hue, Vector3 from, Vector3 to, float seconds, float arc)
    {
        if (shots == null || shots.Length == 0) return -1;
        int i = shotNext; shotNext = (shotNext + 1) % shots.Length;
        Transform shot = shots[i];
        if (shot == null) return -1;
        shotTarget[i] = -1;
        if (i < shotPress.Length) shotPress[i] = null;
        if (hue < 0 || hue >= Hues.Length) hue = 0;
        float distance = Vector3.Distance(from, to);
        if (seconds <= 0f) seconds = Mathf.Clamp(distance / Mathf.Max(1f, shotSpeed), shotLeast, shotMost);
        shotKind[i] = kind; shotHue[i] = hue; shotFrom[i] = from; shotTo[i] = to;
        shotSince[i] = Time.time; shotUntil[i] = Time.time + seconds; shotFade[i] = 0f;
        shotArc[i] = arc > 0f ? arc : kind == ShotArrow ? Mathf.Min(shotRise, distance * .07f) : 0f;
        // One of the three things that fly, by the kind of the shot.
        if (i < shotArrows.Length && shotArrows[i] != null) shotArrows[i].SetActive(kind == ShotArrow);
        if (i < shotBolts.Length && shotBolts[i] != null) shotBolts[i].SetActive(kind == ShotBolt);
        if (i < shotDiscs.Length && shotDiscs[i] != null) shotDiscs[i].SetActive(kind == ShotDisc);
        Color colour = Hues[hue], white = new Color(1f, .97f, .9f);
        if (i < shotSkins.Length && shotSkins[i] != null)
        {
            shotSkins[i].color = new Color(colour.r, colour.g, colour.b, 1f); shotSkins[i].SetFloat("_Mode", 2f); shotSkins[i].SetFloat("_Power", 2.4f);
        }
        if (i < shotGlows.Length && shotGlows[i] != null) shotGlows[i].color = new Color(colour.r, colour.g, colour.b, kind == ShotArrow ? .34f : .55f);
        if (i < shotHalos.Length && shotHalos[i] != null)
        {
            shotHalos[i].localScale = Vector3.one * (kind == ShotArrow ? .9f : kind == ShotDisc ? 1.2f : 1.5f);
            if (!shotHalos[i].gameObject.activeSelf) shotHalos[i].gameObject.SetActive(true);
        }
        if (i < shotSparks.Length && shotSparks[i] != null)
        {
            ParticleSystem.MainModule sparksMain = shotSparks[i].main;
            sparksMain.startColor = new ParticleSystem.MinMaxGradient(kind == ShotArrow ? white : colour);
        }
        LineRenderer ribbon = i < shotRibbons.Length ? shotRibbons[i] : null;
        if (ribbon != null)
        {
            // The ribbon starts gathered at the hand and is drawn out behind the shot as it goes.
            ribbon.positionCount = RibbonPoints;
            for (int p = 0; p < RibbonPoints; p++) ribbon.SetPosition(p, from);
            ribbon.startColor = kind == ShotArrow ? white : colour;
            ribbon.endColor = new Color(colour.r * .2f, colour.g * .2f, colour.b * .2f, 1f);
            ribbon.startWidth = kind == ShotArrow ? .05f : .13f; ribbon.endWidth = .01f;
            ribbon.enabled = true;
        }
        Vector3 way = to - from;
        shot.position = from;
        if (way.sqrMagnitude > .0001f) shot.rotation = Quaternion.LookRotation(way.normalized);
        shot.gameObject.SetActive(true);
        return i;
    }

    // The shots on their way: where each has got to, the ribbon behind it, the sparks it drops, and what happens where
    // it arrives.
    private void AnimateShots(float t)
    {
        if (shots == null) return;
        for (int i = 0; i < shots.Length && i < ShotCount; i++)
        {
            Transform shot = shots[i];
            if (shot == null) continue;
            LineRenderer ribbon = i < shotRibbons.Length ? shotRibbons[i] : null;
            float until = shotUntil[i];
            if (until <= 0f || t >= until)
            {
                // The shot has arrived: it breaks where it lands, and its ribbon lingers a moment and goes.
                if (until > 0f) ArriveShot(i, t);
                if (ribbon != null && ribbon.enabled && t >= shotFade[i]) ribbon.enabled = false;
                continue;
            }
            float k = Mathf.Clamp01((t - shotSince[i]) / Mathf.Max(.001f, until - shotSince[i]));
            float arc = shotArc[i];
            Vector3 at = Vector3.Lerp(shotFrom[i], shotTo[i], k) + Vector3.up * (arc * 4f * k * (1f - k));
            // The way it goes now: along its path, and up the rise or down the far side of it.
            Vector3 way = (shotTo[i] - shotFrom[i]) + Vector3.up * (arc * 4f * (1f - 2f * k));
            shot.position = at;
            if (way.sqrMagnitude > .0001f)
                // A thrown shield spins about its own axis as it flies.
                shot.rotation = Quaternion.LookRotation(way.normalized) * (shotKind[i] == ShotDisc ? Quaternion.Euler(0f, 0f, t * 540f) : Quaternion.identity);
            if (ribbon != null && ribbon.enabled && ribbon.positionCount == RibbonPoints)
            {
                for (int p = RibbonPoints - 1; p > 0; p--) ribbon.SetPosition(p, ribbon.GetPosition(p - 1));
                ribbon.SetPosition(0, at - way.normalized * .22f);
            }
            if (i < shotSparks.Length && shotSparks[i] != null) shotSparks[i].Emit(shotKind[i] == ShotArrow ? 1 : 2);
        }
    }

    // Where a shot arrives: an arrow a breath of sparks, a bolt a white core, a burst of its colour and a light;
    // a thrown shield only its clatter of sparks. The number over the enemy comes with the authority's record. What
    // flew goes at once; the ribbon, which hangs in the world, lingers its moment under the same root. A shot that
    // carried one of the things a blow presses presses it here, as it lands (SLHPlayer.Struck).
    private void ArriveShot(int i, float t)
    {
        shotUntil[i] = 0f; shotFade[i] = t + .2f;
        if (i < shotArrows.Length && shotArrows[i] != null) shotArrows[i].SetActive(false);
        if (i < shotBolts.Length && shotBolts[i] != null) shotBolts[i].SetActive(false);
        if (i < shotDiscs.Length && shotDiscs[i] != null) shotDiscs[i].SetActive(false);
        if (i < shotHalos.Length && shotHalos[i] != null) shotHalos[i].gameObject.SetActive(false);
        int hue = shotHue[i], kind = shotKind[i];
        Color colour = Hues[hue], white = new Color(1f, .97f, .9f);
        Vector3 at = shotTo[i];
        if (kind == ShotArrow) { Burst(hue, at, 12, 0, 4); Glow(at, white, 4.5f, 1f, .2f); }
        else if (kind == ShotDisc) { Burst(hue, at, 14, 4, 4); Glow(at, colour, 5f, 1.3f, .22f); }
        else
        {
            Flash(Disc, at, .12f, 1.1f, .2f, white, 2.4f, at - shotFrom[i], true);
            Burst(hue, at, 26, 10, 12);
            Glow(at, colour, 6.5f, 1.8f, .3f);
        }
        // The thing it was loosed at is pressed as the shot lands, by the player's own hand.
        SLHInteraction press = i < shotPress.Length ? shotPress[i] : null;
        if (press != null)
        {
            shotPress[i] = null;
            if (player != null) player.Struck(press, at, true);
        }
    }

    // Whether the shot of a place is on its way, and of what kind and hue: for whoever looks.
    public bool ShotFlying(int i) { return i >= 0 && i < ShotCount && shotUntil[i] > 0f && Time.time < shotUntil[i]; }
    public int ShotKindOf(int i) { return i >= 0 && i < ShotCount ? shotKind[i] : -1; }
    public int ShotHueOf(int i) { return i >= 0 && i < ShotCount ? shotHue[i] : -1; }

    // ---------------------------------------------------------------- what the traveller feels of it

    // The traveller's own wound, for their eye as well as their hands: a breath of red about them, wider and longer
    // when it is the blow that brings them down. In VR nothing follows the head, and before there was no sign of a
    // wound but the sound and the tick (2026-12-26).
    public void Wound(Vector3 at, bool down)
    {
        Dome(at, down ? 4.2f : 3f, down ? 2.6f : 2f, down ? .8f : .42f, new Color(1f, .2f, .14f), down ? 1.2f : .7f);
        if (down) Burst(6, at + Vector3.up, 30, 10, 20);
    }

    // A wound closed: the potion, or a hand that raised them. Green motes rise about the traveller and a soft light
    // stands over them a moment.
    public void Healed(Vector3 at)
    {
        Vector3 mid = at + Vector3.up * 1f;
        Burst(1, mid, 16, 12, 26);
        Dome(at, 2.6f, 1.8f, .5f, new Color(.62f, 1f, .56f), .45f);
        Glow(mid, Hues[1], 5.5f, 1.4f, .45f);
    }

    // A blow stopped: white sparks fly from before the traveller, where the guard stood.
    public void Stopped(Vector3 at)
    {
        Vector3 before = at + Vector3.up * 1.1f;
        Burst(-1, before, 22, 0, 0);
        Burst(0, before, 10, 0, 4);
        Glow(before, new Color(1f, .97f, .9f), 4.5f, 1.6f, .2f);
    }

    // The boundary lamp relit: a pillar of gold stands up from it, a ring runs out across the arena, embers rise, and
    // the whole arena is lit for a moment.
    public void LampLit(Vector3 at)
    {
        Vector3 ground = at; ground.y += .04f;
        Color gold = new Color(1f, .74f, .34f);
        Pillar(ground, 15f, 3.2f, 1.3f, gold, 2.2f);
        Flash(Disc, ground, 1f, 9f, .7f, new Color(1f, .97f, .9f), 2.6f, at, false);
        Flash(Ring, ground, 1f, 22f, 1.2f, gold, 1.8f, at, false);
        Burst(0, at + Vector3.up * 2.4f, 140, 90, 120);
        BurstLight(at + Vector3.up, gold, 28f, 7f, 1.1f);
        Shake(at, 32f, .5f, .8f);
    }

    // A level won: a pillar of gold about the traveller, a ring running out from their feet, a white breath, a burst
    // of sparks and motes, a light, and a shake of the ground under them. Smaller than a lamp's mending.
    public void LevelUp(Vector3 at)
    {
        Vector3 ground = at; ground.y += .04f;
        Color gold = new Color(1f, .84f, .46f), white = new Color(1f, .97f, .9f);
        Pillar(ground, 7f, 1.8f, 1.4f, gold, 1.6f);
        Flash(Disc, ground, .2f, 4f, .5f, white, 1.4f, at, false);
        Flash(Ring, ground, .3f, 6f, .8f, gold, 1.6f, at, false);
        Burst(0, at + Vector3.up, 40, 20, 36);
        Glow(at + Vector3.up, gold, 7f, 2f, .8f);
        Shake(at, 12f, .3f, .5f);
    }

    // ---------------------------------------------------------------- particles, light, feel

    // A burst in a hue, in its three weights. In VR the count is cut by two fifths: the same look, fewer sparks.
    private void Burst(int hue, Vector3 at, int spark, int orb, int mote)
    {
        float keep = vr ? .6f : 1f;
        if (hue >= 0 && hue < sparks.Length) EmitAt(sparks[hue], at, (int)(spark * keep));
        if (hue >= 0 && hue < orbs.Length) EmitAt(orbs[hue], at, (int)(orb * keep));
        if (hue >= 0 && hue < motes.Length) EmitAt(motes[hue], at, (int)(mote * keep));
        if (hue < 0) EmitAt(whiteSparks, at, (int)(spark * keep));
    }

    private void Puff(Vector3 at, int count) { EmitAt(smoke, at, vr ? count * 2 / 3 : count); }

    private void EmitAt(ParticleSystem system, Vector3 at, int count)
    {
        if (system == null || count <= 0) return;
        system.transform.position = at;
        system.Emit(count);
    }

    // Light thrown on the ground where something landed, from one of the two pooled lights.
    public void Glow(Vector3 at, Color colour, float range, float intensity, float seconds)
    {
        if (glows.Length == 0) return;
        int i = glowNext; glowNext = (glowNext + 1) % glows.Length;
        Light lamp = glows[i];
        if (lamp == null) return;
        lamp.transform.position = at + Vector3.up * .6f;
        lamp.color = colour; lamp.range = range; lamp.intensity = intensity;
        glowSince[i] = Time.time; glowUntil[i] = Time.time + seconds; glowPeak[i] = intensity;
    }

    // The staff's burst lights the whole arena for a moment, from its own light.
    public void BurstLight(Vector3 at, Color colour, float range, float intensity, float seconds)
    {
        if (burst == null) return;
        burst.transform.position = at + Vector3.up * 2f;
        burst.color = colour; burst.range = range; burst.intensity = intensity;
        burstSince = Time.time; burstUntil = Time.time + seconds; burstPeak = intensity;
    }

    // A heavy blow near the local player is felt in both hands.
    public void Shake(Vector3 at, float reach, float duration, float amplitude)
    {
        if (player == null || !player.accepted) return;
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || Vector3.Distance(local.GetPosition(), at) > reach) return;
        local.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left, duration, amplitude, .5f);
        local.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, duration, amplitude, .5f);
    }

    // ---------------------------------------------------------------- marks of damage

    // A number over an enemy for a blow it took: plain in ivory, a skill's in ember and larger, one struck while it
    // stood broken in gold with a mark; blows that landed between two snapshots are one number, saying how many.
    public void Number(int e, Vector3 at, float amount, int kind, int count)
    {
        if (numberTexts.Length == 0 || numbers.Length == 0) return;
        int i = numberNext; numberNext = (numberNext + 1) % numberTexts.Length;
        Text line = numberTexts[i]; Transform place = numbers[i];
        if (line == null || place == null) return;
        int whole = Mathf.RoundToInt(amount);
        string text = whole.ToString();
        bool skill = (kind & 1) != 0, homed = (kind & 2) != 0;
        if (count > 1) text += " ×" + count;
        if (homed) text += "!";
        Color tint = homed ? new Color(1f, .84f, .36f) : skill ? new Color(1f, .64f, .28f) : new Color(.94f, .9f, .8f);
        Show(i, at, text, tint, .45f, (skill ? 2.6f : 1.8f) * (whole >= 100 ? 1.4f : 1f));
    }

    // A word over a mark: a part knocked off an enemy, or the like.
    public void Word(Vector3 at, string text, int kind)
    {
        if (numberTexts.Length == 0 || numbers.Length == 0) return;
        int i = numberNext; numberNext = (numberNext + 1) % numberTexts.Length;
        if (numberTexts[i] == null || numbers[i] == null) return;
        Show(i, at, text, new Color(1f, .4f, .3f), .4f, 2.1f);
    }

    // A cloud of light where an enemy was beaten.
    public void Motes(Vector3 at, int count)
    {
        Burst(0, at, 10, 0, count);
        EmitAt(whiteSparks, at, 30);
        Glow(at, Hues[0], 7f, 2.2f, .4f);
    }

    private void Show(int i, Vector3 at, string text, Color tint, float rise, float size)
    {
        numberTexts[i].text = text;
        numberTexts[i].color = tint;
        numberBorn[i] = Time.time;
        numberFrom[i] = at + new Vector3(Random.Range(-.15f, .15f), 0f, Random.Range(-.15f, .15f));
        numberRise[i] = rise; numberTint[i] = tint; numberSize[i] = size;
        numbers[i].gameObject.SetActive(true);
    }

    // A plain strike, for the striker's own client, which knows at once where it landed: a small ring facing the
    // striker, sparks, and a breath of light. The number and the flash on the enemy come with the authority's record.
    public void Strike(int weapon, Vector3 at)
    {
        int hue = Hue(Family(weapon));
        VRCPlayerApi local = Networking.LocalPlayer;
        Vector3 eye = Utilities.IsValid(local) ? local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position : at + Vector3.back;
        Flash(ThinRing, at, .2f, 1.3f, .26f, Hues[hue], 1.8f, at - eye, true);
        EmitAt(sparks[hue], at, vr ? 20 : 34);
        Glow(at, Hues[hue], 5f, 1.4f, .22f);
    }

    // ---------------------------------------------------------------- frame by frame

    private void AnimateFlashes(float t)
    {
        for (int i = 0; i < flashes.Length; i++)
        {
            if (flashes[i] == null || !flashes[i].gameObject.activeSelf) continue;
            if (t >= flashUntil[i]) { flashes[i].gameObject.SetActive(false); continue; }
            float k = Mathf.Clamp01((t - flashSince[i]) / Mathf.Max(.01f, flashUntil[i] - flashSince[i]));
            float size = Mathf.Lerp(flashFrom[i], flashTo[i], 1f - (1f - k) * (1f - k));
            flashes[i].transform.localScale = new Vector3(size, 1f, size);
            // It loses its light, not its alpha: the additive shader reads only light.
            Material skin = flashes[i].sharedMaterial;
            if (skin != null) skin.SetFloat("_Power", flashPower[i] * (1f - k * k));
        }
    }

    private void AnimatePillars(float t)
    {
        for (int i = 0; i < pillars.Length; i++)
        {
            if (pillars[i] == null || !pillars[i].gameObject.activeSelf) continue;
            if (t >= pillarUntil[i]) { pillars[i].gameObject.SetActive(false); continue; }
            float k = Mathf.Clamp01((t - pillarSince[i]) / Mathf.Max(.01f, pillarUntil[i] - pillarSince[i]));
            // It stands up at once, swells a little, and goes out from the top down.
            float width = pillarWidth[i] * (.6f + .4f * k);
            pillars[i].transform.localScale = new Vector3(width, pillarHeight[i] * Mathf.Min(1f, k * 4f), width);
            Material skin = pillars[i].sharedMaterial;
            if (skin != null) skin.SetFloat("_Power", pillarPower[i] * (1f - k * k));
        }
        if (dome != null && dome.gameObject.activeSelf)
        {
            if (t >= domeUntil) dome.gameObject.SetActive(false);
            else
            {
                float k = Mathf.Clamp01((t - domeSince) / Mathf.Max(.01f, domeUntil - domeSince));
                float width = domeSize * (.7f + .3f * Mathf.Min(1f, k * 5f));
                dome.transform.localScale = new Vector3(width, domeTall * Mathf.Min(1f, k * 5f), width);
                Material skin = dome.sharedMaterial;
                if (skin != null) skin.SetFloat("_Power", domePower * (1f - k * k));
            }
        }
    }

    private void AnimateLines(float t)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i] == null) continue;
            if (t >= lineUntil[i]) { lines[i].enabled = false; if (halos[i] != null) halos[i].enabled = false; continue; }
            float left = Mathf.Clamp01((lineUntil[i] - t) / .25f);
            // The core and its halo go out together, each by its own light.
            Material core = lines[i].sharedMaterial, haze = halos[i] != null ? halos[i].sharedMaterial : null;
            if (core != null) core.SetFloat("_Power", 2.4f * left);
            if (haze != null) haze.SetFloat("_Power", .55f * left);
        }
    }

    private void AnimateTravels(float t)
    {
        for (int i = 0; i < travellers.Length; i++)
        {
            if (travellers[i] == null || travelUntil[i] <= 0f) continue;
            if (t >= travelUntil[i]) { Arrive(i); continue; }
            float k = Mathf.Clamp01((t - travelSince[i]) / Mathf.Max(.01f, travelUntil[i] - travelSince[i]));
            Vector3 now = Vector3.Lerp(travelFrom[i], travelTo[i], k);
            travellers[i].transform.position = now;
            // Its streak runs from where it set out to where it is.
            LineRenderer trail = i < trails.Length ? trails[i] : null;
            if (trail != null) { trail.positionCount = 2; trail.SetPosition(0, travelFrom[i]); trail.SetPosition(1, now); }
            Material streak = trail != null ? trail.sharedMaterial : null;
            if (streak != null) streak.SetFloat("_Power", 2f * (1f - k * .5f));
        }
    }

    private void AnimateLights(float t)
    {
        for (int i = 0; i < glows.Length; i++)
        {
            if (glows[i] == null) continue;
            if (glowUntil[i] <= 0f) { glows[i].intensity = 0f; continue; }
            float k = Mathf.Clamp01((t - glowSince[i]) / Mathf.Max(.01f, glowUntil[i] - glowSince[i]));
            // Up at once, out slowly: the shape of a blow of light.
            glows[i].intensity = k >= 1f ? 0f : glowPeak[i] * (1f - k * k);
            if (k >= 1f) glowUntil[i] = 0f;
        }
        if (burst != null)
        {
            if (burstUntil <= 0f) burst.intensity = 0f;
            else
            {
                float k = Mathf.Clamp01((t - burstSince) / Mathf.Max(.01f, burstUntil - burstSince));
                burst.intensity = k >= 1f ? 0f : burstPeak * (1f - k * k);
                if (k >= 1f) burstUntil = 0f;
            }
        }
    }

    private void AnimateNumbers(float t)
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        Vector3 eye = Utilities.IsValid(local) ? local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position : Vector3.zero;
        for (int i = 0; i < numbers.Length; i++)
        {
            if (numbers[i] == null || numberBorn[i] <= 0f || !numbers[i].gameObject.activeSelf) continue;
            float age = t - numberBorn[i];
            if (age >= 1.1f) { numbers[i].gameObject.SetActive(false); numberBorn[i] = 0f; continue; }
            // Up quickly, then hanging; big at the first instant, settling to its size; gone in the last third.
            float rise = 1f - (1f - Mathf.Clamp01(age / .5f)) * (1f - Mathf.Clamp01(age / .5f));
            Vector3 place = numberFrom[i] + Vector3.up * (numberRise[i] * rise);
            // Clear of the body it numbers, on the reader's side of it: a depth-tested canvas set on the enemy's own
            // axis would sit inside its head, and be hidden by it for half its life.
            Vector3 toEye = eye - numberFrom[i]; toEye.y = 0f;
            if (toEye.sqrMagnitude > .01f) place += toEye.normalized * Mathf.Min(.6f, toEye.magnitude * .5f);
            numbers[i].transform.position = place;
            // World text reads from its far side, so it turns its back on the reader.
            numbers[i].transform.rotation = Quaternion.LookRotation(place - eye);
            float size = numberSize[i] * (age < .12f ? 1f + (0.12f - age) * 4f : 1f);
            numbers[i].transform.localScale = Vector3.one * (numberScale[i] * size);
            Color tint = numberTint[i];
            numberTexts[i].color = new Color(tint.r, tint.g, tint.b, age < .6f ? 1f : 1f - (age - .6f) / .5f);
        }
    }

    // The hunter's mark hangs over the enemy that carries it, turning slowly, for as long as the mark lasts.
    private void PlaceHuntMark(float t)
    {
        if (huntMark == null) return;
        double now = game.Now();
        int marked = -1;
        for (int e = 0; e < 7; e++)
            if (game.enemyActive[e] && game.enemyMarkedUntil[e] > now) { marked = e; break; }
        if (marked < 0) { if (huntMark.gameObject.activeSelf) huntMark.gameObject.SetActive(false); return; }
        huntMark.transform.position = game.enemyPositions[marked] + Vector3.up * ((marked == 6 ? 3.6f : 2.6f) + Mathf.Sin(t * 3f) * .12f);
        huntMark.transform.rotation = Quaternion.Euler(0f, (t * 110f) % 360f, 0f);
        MeshRenderer skin = huntMark.GetComponent<MeshRenderer>();
        Material glowSkin = skin != null ? skin.sharedMaterial : null;
        if (glowSkin != null) glowSkin.SetFloat("_Power", 1.5f + .6f * Mathf.Sin(t * 6f));
        if (!huntMark.gameObject.activeSelf) huntMark.gameObject.SetActive(true);
    }
}
