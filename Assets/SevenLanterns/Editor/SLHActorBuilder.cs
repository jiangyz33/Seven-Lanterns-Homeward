#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UdonSharp;
using VRC.Udon;
using UdonSharpEditor;
using VRC.SDK3.Components;

public static partial class SevenLanternsWorldBuilder
{
    private static readonly System.Collections.Generic.Dictionary<string, Mesh> ActorMeshes = new System.Collections.Generic.Dictionary<string, Mesh>();
    private static Material weaponSkin;

    private static void PrepareActorMaterials()
    {
        ActorMeshes.Clear();
        weaponSkin = SLHGeneratedArt.Actor("WeaponSkin", 1.6f);
    }

    private static void BuildLocalEquipment()
    {
        // The local copy has its own material so attack feedback never tints what other players see.
        Material localSkin = SLHGeneratedArt.Actor("WeaponSkin_Local", 1.6f);
        // The words in the air over the route, every one of them, turned to the reader and sorted by a single driver.
        // The chapters are built by now, so the lists are whole.
        SLHPrompts prompts = Proxy<SLHPrompts>(Group(persistent.transform, "LocalPrompts").gameObject);
        Required(prompts, "lines", PromptTexts.ToArray()); Required(prompts, "reach", PromptReach.ToArray());
        // The weapon is not in the world until its owner calls for it. Where it is put when they do is the runtime's
        // (SLHWeapon.Recall); the generator only needs a resting transform for the few frames before it is placed.
        Vector3 home = new Vector3(-2f, 1.22f, -16f);
        Quaternion homeTurn = Quaternion.Euler(-108f, 50f, 0f);
        Transform pickupRoot = Group(persistent.transform, "LocalPhysicalWeapon", home);
        pickupRoot.localRotation = homeTurn;
        SetLayer(pickupRoot, 13); // VRChat Pickup layer; combat line tests only include Default.
        Rigidbody body = pickupRoot.gameObject.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
        BoxCollider grip = pickupRoot.gameObject.AddComponent<BoxCollider>(); grip.size = new Vector3(.24f, .3f, .22f); grip.isTrigger = false;
        VRCPickup pickup = pickupRoot.gameObject.AddComponent<VRCPickup>();
        pickup.pickupable = true; pickup.proximity = 1.5f;
        // VRChat Auto Hold: grab once and the weapon stays attached to the hand; grab it again to put it down. The
        // use key keeps attacking while it is held. (creators.vrchat.com/worlds/components/vrc_pickup)
        pickup.AutoHold = VRCPickup.AutoHoldMode.Yes;
        // Taken freely. "Any" is VRChat's free hold: the weapon keeps whatever orientation the hand gives it as it takes
        // hold, so it can be held by the haft or by the blade, swung from the head of a hammer or pointed like a staff,
        // as the player likes. No Exact Grip. (The other orientations are Grip, Gun and Sacred: all of them fixed.)
        pickup.orientation = VRCPickup.PickupOrientation.Any;
        pickup.InteractionText = "拿起武器 / Grab"; pickup.UseText = "点按攻击 / 按住技能";
        weapon = Proxy<SLHWeapon>(pickupRoot.gameObject); weapon.player = player; weapon.pickup = pickup;
        weapon.bladeTip = Group(pickupRoot, "BladeTip", new Vector3(0, 0, 1.05f));
        weapon.swingSpeed = 1.1f; weapon.swingDistance = .12f;
        // The speed at which the blade's touch on a thing a blow presses (SLHInteraction.strike) is a blow (SLHWeapon.StrikeFromBlade).
        weapon.strikeSpeed = .6f;
        // Twenty-two places: the traveller's set, the seven chapter weapons, the twelve crafted pieces, the round shield's
        // id left empty (it rides in the left hand on its own), and the hidden staff.
        GameObject[] models = new GameObject[SLHGame.WeaponCount];
        for (int w = 0; w < SLHGame.WeaponCount; w++)
        {
            if (w == SLHGame.RoundShield) { models[w] = Group(pickupRoot, "WeaponModel_20_empty").gameObject; models[w].SetActive(false); continue; }
            Transform m = WeaponModel(pickupRoot, "WeaponModel_" + w + "_" + GearNames[w], w, 1f, localSkin);
            SetLayer(m, 2); models[w] = m.gameObject; models[w].SetActive(w == 0);
        }
        Required(weapon, "weaponModels", models);
        // What strikes at a distance flies as a shot (SLHCombatFX.Loose); no line is drawn from the weapon any more.
        // Slash trail: a ribbon that follows the blade tip for a moment after every swing. Its colour is the weapon's
        // element, set by the runtime.
        LineRenderer slash = Group(pickupRoot, "SlashTrail").gameObject.AddComponent<LineRenderer>();
        slash.sharedMaterial = SLHGeneratedArt.Overlay("Trail_Additive", SLHGeneratedArt.AdditiveShaderName, new Color(1f, .84f, .5f), "LightPool");
        slash.positionCount = 12; slash.startWidth = .09f; slash.endWidth = .01f; slash.useWorldSpace = true;
        slash.shadowCastingMode = ShadowCastingMode.Off; slash.receiveShadows = false; slash.enabled = false;
        for (int i = 0; i < 12; i++) slash.SetPosition(i, Vector3.zero);
        Required(weapon, "slashTrail", slash);
        // While the weapon floats untended, a few motes of its element's light rise from it: a thing waiting to be taken.
        ParticleSystem aura = Group(pickupRoot, "Aura").gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule auraMain = aura.main; auraMain.playOnAwake = false; auraMain.loop = true; auraMain.duration = 2.4f;
        auraMain.startLifetime = new ParticleSystem.MinMaxCurve(.9f, 1.6f); auraMain.startSpeed = new ParticleSystem.MinMaxCurve(.12f, .3f);
        auraMain.startSize = new ParticleSystem.MinMaxCurve(.02f, .045f); auraMain.maxParticles = 40; auraMain.simulationSpace = ParticleSystemSimulationSpace.World;
        auraMain.startColor = new Color(1f, .86f, .5f);
        ParticleSystem.EmissionModule auraEmission = aura.emission; auraEmission.rateOverTime = 14f;
        ParticleSystem.ShapeModule auraShape = aura.shape; auraShape.shapeType = ParticleSystemShapeType.Box; auraShape.scale = new Vector3(.12f, .5f, .12f);
        ParticleSystemRenderer auraRenderer = aura.GetComponent<ParticleSystemRenderer>();
        auraRenderer.sharedMaterial = SLHGeneratedArt.Particles("Aura_Additive", new Color(1f, .86f, .5f), "LightPool");
        auraRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; auraRenderer.receiveShadows = false;
        aura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); Required(weapon, "aura", aura);
        // Hit sparks burst wherever an attack lands.
        ParticleSystem sparks = Group(persistent.transform, "HitSparks").gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule sparkMain = sparks.main; sparkMain.playOnAwake = false; sparkMain.loop = false; sparkMain.duration = .1f;
        sparkMain.startLifetime = new ParticleSystem.MinMaxCurve(.22f, .45f); sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 5f);
        sparkMain.startSize = new ParticleSystem.MinMaxCurve(.04f, .09f); sparkMain.maxParticles = 160; sparkMain.simulationSpace = ParticleSystemSimulationSpace.World;
        sparkMain.startColor = new ParticleSystem.MinMaxGradient(Color.white);
        ParticleSystem.EmissionModule sparkEmission = sparks.emission; sparkEmission.rateOverTime = 0;
        ParticleSystem.ShapeModule sparkShape = sparks.shape; sparkShape.shapeType = ParticleSystemShapeType.Sphere; sparkShape.radius = .12f;
        Gradient sparkFade = new Gradient();
        sparkFade.SetKeys(new[] { new GradientColorKey(new Color(1f, .98f, .9f), 0f), new GradientColorKey(new Color(1f, .62f, .2f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .4f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule sparkColour = sparks.colorOverLifetime; sparkColour.enabled = true; sparkColour.color = new ParticleSystem.MinMaxGradient(sparkFade);
        ParticleSystemRenderer sparkRenderer = sparks.GetComponent<ParticleSystemRenderer>();
        sparkRenderer.sharedMaterial = SLHGeneratedArt.Particles("Sparks_Additive", new Color(1f, .84f, .5f), "LightPool");
        sparkRenderer.shadowCastingMode = ShadowCastingMode.Off; sparkRenderer.receiveShadows = false;
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); Required(weapon, "hitEffect", sparks);
        ParticleSystem effect = Group(pickupRoot, "SkillEffect").gameObject.AddComponent<ParticleSystem>();
        var main = effect.main; main.playOnAwake = false; main.duration = .4f; main.startLifetime = .3f; main.startSpeed = .8f;
        main.startSize = .065f; main.startColor = new Color(1, .8f, .3f); main.maxParticles = 18; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = effect.emission; emission.rateOverTime = 0; emission.SetBursts(new[] { new ParticleSystem.Burst(0, 12) });
        var shape = effect.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 25f; shape.radius = .15f;
        ParticleSystemRenderer pr = effect.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = glowParticle();
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false;
        effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); Required(weapon, "skillEffect", effect);
        // The hidden staff's burst gathering at the tip while its skill is held for: a ball of crimson light the
        // runtime swells over the hold.
        Transform charge = Group(pickupRoot, "ChargeOrb");
        charge.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Orb");
        MeshRenderer chargeSkin = charge.gameObject.AddComponent<MeshRenderer>();
        Material chargeMaterial = SLHGeneratedArt.Fx("FxChargeOrb");
        chargeMaterial.color = new Color(1f, .24f, .16f, 1f); chargeMaterial.SetFloat("_Mode", 2f);
        chargeSkin.sharedMaterial = chargeMaterial;
        chargeSkin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; chargeSkin.receiveShadows = false;
        charge.gameObject.SetActive(false); weapon.chargeOrb = chargeSkin; Required(weapon, "chargeOrb", chargeSkin);
        // Skill ring: a band of light that races out from under the player when a skill fires.
        // The ring is a band of light drawn with the marks' shader, soft across its band and fading by its alpha.
        Material ringMaterial = SLHGeneratedArt.Fx("SkillRing");
        ringMaterial.color = new Color(1f, .8f, .4f, 1f); ringMaterial.SetFloat("_Mode", 3f); ringMaterial.SetFloat("_Ring", .95f); ringMaterial.SetFloat("_Band", .07f); ringMaterial.SetFloat("_Power", 1.8f);
        GameObject ring = Group(persistent.transform, "SkillRing", new Vector3(0, -30, 0)).gameObject;
        ring.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("ThinRing");
        MeshRenderer ringRenderer = ring.AddComponent<MeshRenderer>(); ringRenderer.sharedMaterial = ringMaterial;
        ringRenderer.shadowCastingMode = ShadowCastingMode.Off; ringRenderer.receiveShadows = false;
        ring.SetActive(false);
        Required(weapon, "skillRing", ring); Required(weapon, "ringMaterial", ringMaterial);
        player.weapon = weapon;
        // Out of the world until called for: the runtime brings it in (SLHWeapon.ShowWeapon).
        // What other players hold: one model per weapon per party slot.
        Transform[] remoteRoots = new Transform[4]; GameObject[] remoteModels = new GameObject[4 * SLHGame.WeaponCount];
        for (int slot = 0; slot < 4; slot++)
        {
            Transform root = Group(persistent.transform, "RemoteWeapon_" + slot); remoteRoots[slot] = root;
            for (int w = 0; w < SLHGame.WeaponCount; w++)
            {
                if (w == SLHGame.RoundShield) { remoteModels[slot * SLHGame.WeaponCount + w] = Group(root, "RemoteModel_20_empty").gameObject; continue; }
                Transform m = WeaponModel(root, "RemoteModel_" + w + "_" + GearNames[w], w, 1f, weaponSkin);
                remoteModels[slot * SLHGame.WeaponCount + w] = m.gameObject; m.gameObject.SetActive(w == 0);
            }
            SetLayer(root, 2); root.gameObject.SetActive(false);
        }
        player.remoteWeaponRoots = remoteRoots; player.remoteWeaponModels = remoteModels;
        // The left hand: the traveller's round shield and the six crafted shields, on a pickup of their own as the
        // weapon is: taken up freely with the grip and held as the player likes, waiting on the back, behind the left
        // shoulder, while it is not (SLHShield). It is not in the world until a shield is equipped. Every shield's face
        // is turned to the root's +Z: turned out from the back while the shield waits.
        Transform shieldRoot = Group(persistent.transform, "LocalPhysicalShield", home + Vector3.up);
        SetLayer(shieldRoot, 13); // VRChat Pickup layer; combat line tests only include Default.
        Rigidbody shieldBody = shieldRoot.gameObject.AddComponent<Rigidbody>(); shieldBody.isKinematic = true; shieldBody.useGravity = false;
        BoxCollider shieldGrip = shieldRoot.gameObject.AddComponent<BoxCollider>(); shieldGrip.size = new Vector3(.46f, .56f, .1f); shieldGrip.isTrigger = false;
        VRCPickup shieldPickup = shieldRoot.gameObject.AddComponent<VRCPickup>();
        // Taken only by a hand that has reached back for it. Within 1.2 m, as it was beside the left hip, a grip
        // before the chest or at the belt's buckles took the shield as readily as the buckle it was meant for
        // (2026-12-26, in a headset). The shield now stands 0.22 m behind the eyes, and a hand held before the chest,
        // 0.2 m before the body, is 0.37 m off its box, as a hand at the rescue buckle on the left hip is 0.36 m off
        // it: past the reach of this, while a hand reached back over the shoulder is within 0.1 m of it.
        shieldPickup.pickupable = true; shieldPickup.proximity = .3f;
        // Grab once and it stays in the hand; grip again to put it down. Taken freely, as the weapon is.
        shieldPickup.AutoHold = VRCPickup.AutoHoldMode.Yes;
        shieldPickup.orientation = VRCPickup.PickupOrientation.Any;
        shieldPickup.InteractionText = "拿起盾 / Grab"; shieldPickup.UseText = "按住格挡";
        SLHShield shield = Proxy<SLHShield>(shieldRoot.gameObject); shield.game = game; shield.player = player; shield.pickup = shieldPickup;
        GameObject[] shields = new GameObject[OffHandOrder.Length];
        AddShieldModels(shieldRoot, shields, 0, localSkin);
        Required(shield, "models", shields); Required(shield, "items", OffHandOrder);
        shieldRoot.gameObject.SetActive(false);
        player.shield = shield; Required(player, "shield", shield);
        Transform[] remoteOffHands = new Transform[4]; GameObject[] remoteShields = new GameObject[4 * OffHandOrder.Length];
        for (int slot = 0; slot < 4; slot++)
        {
            Transform root = Group(persistent.transform, "RemoteOffHand_" + slot); remoteOffHands[slot] = root;
            AddShieldModels(root, remoteShields, slot * OffHandOrder.Length, weaponSkin);
            SetLayer(root, 2); root.gameObject.SetActive(false);
        }
        player.remoteOffHandRoots = remoteOffHands; player.remoteOffHandModels = remoteShields;
        Required(player, "offHandItems", OffHandOrder);
        BuildHud();
        BuildPartyPlates();
        BuildFeedbackAudio();
        BuildBelt();
        BuildCombatFX();
        BuildBackpack();
        pickupRoot.gameObject.SetActive(false);
    }

    // What a left hand can carry besides nothing, in the order of SLHPlayer.offHandItems and the shield rack.
    private static readonly int[] OffHandOrder = { SLHGame.RoundShield, 10, 11, 12, 17, 18, 19 };

    // Seven shield models under one root, each switched on by itself; the root shows or hides them all.
    private static void AddShieldModels(Transform root, GameObject[] models, int offset, Material skin)
    {
        // The round shield is lathed face-up; tipped forward, its face looks out of the fist and its grip lies in it.
        Transform round = Group(root, "OffHand_" + SLHGame.RoundShield + "_圆盾", new Vector3(0f, 0f, .04f));
        round.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Skinned(round, Stored("Shield", -1, false, -1, -1), skin);
        SetLayer(round, 2); models[offset] = round.gameObject; round.gameObject.SetActive(false);
        for (int i = 1; i < OffHandOrder.Length; i++)
        {
            int item = OffHandOrder[i];
            Transform m = WeaponModel(root, "OffHand_" + item + "_" + GearNames[item], item, 1f, skin);
            SetLayer(m, 2); models[offset + i] = m.gameObject; m.gameObject.SetActive(false);
        }
    }

    // One voice for what only the local player should hear: their own swing, the coin, the tick of a button. It plays
    // in two dimensions from a plain source, so nothing in the world needs a spatial mixer. The clips are synthesised
    // by the generator (SLHGeneratedAudio): the world carries no recorded audio.
    private static void BuildFeedbackAudio()
    {
        AudioSource audio = Group(persistent.transform, "LocalFeedbackAudio").gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false; audio.loop = false; audio.spatialBlend = 0f; audio.volume = .85f;
        audio.dopplerLevel = 0f;
        player.feedbackAudio = audio;
        Required(player, "feedbackAudio", audio);
        AudioClip[] clips = Sounds();
        Required(player, "soundSwing", clips[0]); Required(player, "soundHit", clips[1]); Required(player, "soundSkill", clips[2]);
        Required(player, "soundBlock", clips[3]); Required(player, "soundHurt", clips[4]); Required(player, "soundDown", clips[5]);
        Required(player, "soundPickup", clips[6]); Required(player, "soundCollect", clips[7]); Required(player, "soundClick", clips[8]);
        Required(player, "soundLamp", clips[9]); Required(player, "soundDash", clips[10]);
        Required(player, "soundLevel", clips[21]);
    }

    // The synthesised clips, built once per generation in the order of SLHGeneratedAudio.Names: the first eleven and
    // the last are the player's own feedback, the rest what an enemy's attack sounds like from where it stands.
    private static AudioClip[] sounds;
    private static AudioClip[] Sounds()
    {
        if (sounds != null && sounds.Length == SLHGeneratedAudio.Names.Length) return sounds;
        sounds = SLHGeneratedAudio.Build();
        if (sounds.Length != SLHGeneratedAudio.Names.Length) throw new InvalidOperationException("The sound generator returned " + sounds.Length + " clips; expected " + SLHGeneratedAudio.Names.Length + ".");
        return sounds;
    }

    // Four one-shot items hang on the belt, where a hand finds them without looking: grip one to use it. The quick-slot
    // buckle, the rescue buckle and the backpack's buckle hang on the left hip; the potion bottle on the right (it hung
    // at the front of the left hip, within the reach of the same grip that was meant for the backpack's buckle, in a
    // headset, 2026-12-26), so that a left hand at the left hip has only the three buckles to choose from. The fourth
    // opens the backpack: in VR nothing else stands before the traveller to say where it is. Each is a plain VRChat
    // pickup without auto hold, so it acts at once and lets go of the hand again.
    private static void BuildBelt()
    {
        string[] names = { "PotionBottle", "SlotBuckle", "RescueBuckle", "BagBuckle" };
        Vector3[] offsets = { new Vector3(.3f, .8f, .22f), new Vector3(-.44f, .8f, 0f), new Vector3(-.3f, .8f, -.22f), new Vector3(-.58f, .8f, 0f) };
        string[] texts = { "药瓶：抓一下喝一瓶", "换位扣：抓一下召唤下一个快捷位的武器", "扶起扣：抓一下扶起身边的队友", "行囊扣：抓一下打开或收起行囊" };
        Vector3 start = game.campSpawn != null ? game.campSpawn.position : Vector3.zero;
        for (int kind = 0; kind < 4; kind++)
        {
            Transform item = Group(persistent.transform, "Belt_" + names[kind], start + offsets[kind]);
            Rigidbody body = item.gameObject.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
            BoxCollider grip = item.gameObject.AddComponent<BoxCollider>(); grip.size = new Vector3(.14f, .22f, .14f); grip.isTrigger = false;
            VRCPickup pickup = item.gameObject.AddComponent<VRCPickup>();
            pickup.pickupable = true; pickup.proximity = .8f;
            pickup.AutoHold = VRCPickup.AutoHoldMode.No;
            pickup.orientation = VRCPickup.PickupOrientation.Any;
            pickup.InteractionText = texts[kind]; pickup.UseText = "";
            SLHGear gear = Proxy<SLHGear>(item.gameObject);
            gear.game = game; gear.player = player; gear.pickup = pickup; gear.kind = kind;
            Required(gear, "hangOffset", offsets[kind]);
            Skinned(Group(item, "Mesh"), GearMesh(kind), weaponSkin);
            SetLayer(item, 13); // VRChat Pickup layer, as the weapon.
        }
    }

    private static Mesh GearMesh(int kind)
    {
        Mesh mesh;
        string name = "Gear_" + kind;
        if (ActorMeshes.TryGetValue(name, out mesh)) return mesh;
        SLHGeneratedArt.MeshBuilderClass builder = SLHGeneratedArt.Builder();
        builder.Actor();
        SLHActorArt.BuildGear(builder, kind);
        mesh = SLHGeneratedArt.StoreMesh(builder, SLHGeneratedArt.WeaponFolder, name);
        ActorMeshes.Add(name, mesh);
        return mesh;
    }

    // ---------------------------------------------------------------- HUD

    // One compact panel in the lower right of the view: bars and short coloured lines on a single ink plate.
    // Layout units are 0.58 mm (the root is scaled by 0.00058), so the plate is 1120 × 594 units, 65 × 34 cm, and a
    // 36-unit character subtends about 1.45 degrees at the 0.82 m reading distance. The plate only shows once the
    // player has joined; the lines are separate canvases, so the first step can float on its own before that.
    // Legacy UI.Text drops a whole line that does not fit, and one line of this font is always 48 canvas units
    // tall whatever the scale: every box here is sized as (48 × lines + padding) × em / 32.
    private const float HudUnit = .00058f;
    private static Sprite hudSprite;
    // Every bar and line of the HUD draws with one material that ignores depth: the desktop view models stand between
    // the eyes and the plate, and the plate has to read over them.
    private static Material hudMaterial;

    // The one material that ignores depth, whoever asks for it first: the enemy pool, with its plates, is built
    // before the HUD, and both draw with it.
    private static Material InterfaceMaterial()
    {
        if (hudMaterial == null) hudMaterial = SLHGeneratedArt.Interface();
        return hudMaterial;
    }

    private static void BuildHud()
    {
        Transform hud = Group(persistent.transform, "LocalHUD_HeadFollow"); hud.localScale = Vector3.one * HudUnit;
        player.hudRoot = hud;
        hudSprite = BarSprite();
        hudMaterial = InterfaceMaterial();
        GameObject plate = new GameObject("Plate", typeof(RectTransform), typeof(Canvas));
        plate.transform.SetParent(hud, false);
        Canvas canvas = plate.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
        // The plate runs from the top of the vitals line (+272) to under the party lines (-322). The weapon line sits
        // under the bars, where the eye goes to see what is in hand.
        RectTransform plateRect = plate.GetComponent<RectTransform>();
        plateRect.anchoredPosition = new Vector2(0f, -25f);
        plateRect.sizeDelta = new Vector2(1120f, 594f);
        Transform face = plate.transform;
        // The plate, the spine and the bars are drawn with the generator's own sliced panel and round-ended bar, as
        // the enemy plates are, so the ink covers every line the plate was sized for.
        Sprite panel = SLHGeneratedIcons.Icon("Panel"), bar = SLHGeneratedIcons.Icon("Bar");
        HudImage(face, "InkPlate", 0, 0, 1120, 594, new Color(.05f, .07f, .065f, .86f), false, panel);
        HudImage(face, "Spine", -552, 0, 6, 570, Jade, false, bar);
        HudImage(face, "HealthBack", 0, 197, 1052, 30, new Color(.24f, .07f, .06f, .92f), false, bar);
        player.healthFill = HudImage(face, "HealthFill", 0, 197, 1052, 30, new Color(1f, .36f, .3f), true, bar);
        HudImage(face, "FocusBack", 0, 169, 600, 18, new Color(.05f, .13f, .17f, .92f), false, bar);
        player.focusFill = HudImage(face, "FocusFill", 0, 169, 600, 18, new Color(.45f, .84f, .92f), true, bar);
        // The dash recovers along the rest of the focus row: its chevrons, then a gold bar that is full when the next
        // dash is ready.
        HudImage(face, "DashIcon", 322, 169, 30, 30, GoldText, false, SLHGeneratedIcons.Icon("Dash"));
        HudImage(face, "DashBack", 436, 169, 180, 18, new Color(.17f, .14f, .06f, .92f), false, bar);
        player.dashFill = HudImage(face, "DashFill", 436, 169, 180, 18, GoldText, true, bar);
        // Experience runs in a thin gold rule under the focus and dash row, where a divider stood: full when the next
        // level is won. The level itself is read on the vitals line.
        HudImage(face, "XpBack", 0, 152, 1060, 8, new Color(.17f, .14f, .06f, .92f), false, bar);
        player.xpFill = HudImage(face, "XpFill", 0, 152, 1060, 8, GoldText, true, bar);
        HudImage(face, "Divider2", 0, -61, 1060, 2, new Color(.96f, .79f, .36f, .34f));
        player.hudText = HudText(hud, "Vitals", 0, 272, 1060, 57, 36, IvoryText, TextAnchor.MiddleLeft);
        // What is in hand: the weapon in gold, then what the left hand carries. Its colour comes from rich text.
        player.weaponText = HudText(hud, "Weapon", 0, 146, 1060, 48, 30, IvoryText, TextAnchor.MiddleLeft);
        player.slotText = HudText(hud, "Slots", 0, 94, 1060, 58, 36, Tide, TextAnchor.MiddleLeft);
        // Two lines each: every kind of material a returning party carries, and a notice after the objective.
        player.lootText = HudText(hud, "Loot", 0, 32, 1080, 88, 28, Ember, TextAnchor.UpperLeft);
        player.objectiveText = HudText(hud, "Objective", 0, -66, 1060, 100, 32, IvoryText, TextAnchor.UpperLeft);
        // Teammates, a marker call, and the controls of the device in hand: at most four lines.
        player.partyText = HudText(hud, "Party", 0, -170, 1080, 150, 24, Slate, TextAnchor.UpperLeft);
        player.hudPlate = plate;
    }

    // The sprite every thin rule of the HUD is drawn with; the bars carry the generator's own sprite instead. A filled
    // Image needs a sprite too, or it falls back to a full quad and ignores fillAmount. The enemy pool is built before
    // the HUD, so whichever needs it first fetches it.
    private static Sprite BarSprite()
    {
        if (hudSprite == null) hudSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        if (hudSprite == null) throw new InvalidOperationException("Unity's built-in UI sprite is missing; the bars need it to clip their fill.");
        return hudSprite;
    }

    // `top` is the upper edge in layout units; the image is centred at (x, y).
    private static Image HudImage(Transform parent, string name, float x, float y, float width, float height, Color colour, bool filled = false, Sprite sprite = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height);
        Image image = go.GetComponent<Image>(); image.sprite = sprite != null ? sprite : hudSprite; image.color = colour; image.raycastTarget = false;
        image.material = hudMaterial;
        if (filled) { image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; image.fillAmount = 1f; }
        else if (image.sprite != null && image.sprite.border.sqrMagnitude > 0f) image.type = Image.Type.Sliced;
        return image;
    }

    // A HUD line in its own small canvas, so every glyph still comes from the single 32 px font atlas.
    // `em` is the character height in layout units.
    private static Text HudText(Transform hud, string name, float x, float top, float width, float height, int em, Color colour, TextAnchor anchor)
    {
        return WorldText(hud, name, x, top, width, height, em, colour, anchor, hudMaterial);
    }

    // A line of text in its own small canvas under any parent, in front of what the parent draws. With a material it
    // draws over everything, as the HUD does; without one it is part of the world and a wall still hides it.
    private static Text WorldText(Transform parent, string name, float x, float top, float width, float height, int em, Color colour, TextAnchor anchor, Material material)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(parent, false);
        canvasObject.transform.localPosition = new Vector3(x, top - height * .5f, -3f);
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
        float stretch = 32f / em;                                   // canvas units per layout unit
        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width * stretch, height * stretch); rect.localScale = Vector3.one * (em / 32f);
        GameObject textObject = new GameObject("ChineseText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        // The HUD material only ignores depth; the glyph texture still comes from the font.
        Text label = textObject.GetComponent<Text>(); label.font = font; label.fontSize = 32;
        if (material != null) label.material = material;
        label.supportRichText = true; label.text = ""; label.color = colour; label.alignment = anchor;
        label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate; label.raycastTarget = false;
        RectTransform tr = label.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(8f * stretch, 1f * stretch); tr.offsetMax = new Vector2(-8f * stretch, -1f * stretch);
        // A thin dark outline keeps the first step readable over bright ground, before there is a plate behind it.
        Outline outline = textObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, .8f); outline.effectDistance = new Vector2(1.1f, -1.1f);
        return label;
    }

    // ---------------------------------------------------------------- skills, strikes and the backpack

    // The shapes a skill is drawn with (SLHCombatFX): twelve shapes of light that take any form and colour, three
    // pillars and a dome, six lines in two strokes each, six travelling shapes with their streaks, seven hues of
    // burst in three weights, white sparks and smoke, three point lights, ten lines of number text, the hunter's
    // mark and a voice for the staff's burst. None casts a shadow, none is synchronised: every client draws the same
    // record of a cast.
    private static void BuildCombatFX()
    {
        AudioClip[] sounds = Sounds();
        Transform root = Group(persistent.transform, "CombatFX");
        SLHCombatFX fx = Proxy<SLHCombatFX>(root.gameObject);
        fx.game = game; fx.player = player;
        MeshRenderer[] flashes = new MeshRenderer[12];
        for (int i = 0; i < flashes.Length; i++)
        {
            Transform flash = Group(root, "Flash_" + i);
            flash.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Disc");
            MeshRenderer renderer = flash.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SLHGeneratedArt.Fx("FxFlash_" + i);
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            flash.gameObject.SetActive(false); flashes[i] = renderer;
        }
        Required(fx, "flashes", flashes);
        Required(fx, "discShapes", new Mesh[] { SLHGeneratedArt.Mesh("Disc"), SLHGeneratedArt.Mesh("Ring"), SLHGeneratedArt.Mesh("ThinRing"), SLHGeneratedArt.Mesh("Cracks"), SLHGeneratedArt.Mesh("Vines"), SLHGeneratedArt.Mesh("SlashArc") });
        MeshRenderer[] pillars = new MeshRenderer[3];
        for (int i = 0; i < pillars.Length; i++)
        {
            Transform pillar = Group(root, "Pillar_" + i);
            pillar.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Pillar");
            MeshRenderer renderer = pillar.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SLHGeneratedArt.Fx("FxPillar_" + i);
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            pillar.gameObject.SetActive(false); pillars[i] = renderer;
        }
        Required(fx, "pillars", pillars);
        Transform dome = Group(root, "Dome");
        dome.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Dome");
        MeshRenderer domeSkin = dome.gameObject.AddComponent<MeshRenderer>();
        domeSkin.sharedMaterial = SLHGeneratedArt.Fx("FxDome");
        domeSkin.shadowCastingMode = ShadowCastingMode.Off; domeSkin.receiveShadows = false;
        dome.gameObject.SetActive(false); fx.dome = domeSkin; Required(fx, "dome", domeSkin);
        LineRenderer[] lines = new LineRenderer[6], halos = new LineRenderer[6];
        for (int i = 0; i < lines.Length; i++)
        {
            LineRenderer line = Group(root, "Line_" + i).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = SLHGeneratedArt.Fx("FxLine_" + i);
            line.positionCount = 12; line.startWidth = .07f; line.endWidth = .03f; line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false; line.enabled = false;
            lines[i] = line;
            LineRenderer halo = Group(root, "Halo_" + i).gameObject.AddComponent<LineRenderer>();
            halo.sharedMaterial = SLHGeneratedArt.Fx("FxHalo_" + i);
            halo.positionCount = 12; halo.startWidth = .34f; halo.endWidth = .12f; halo.useWorldSpace = true;
            halo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; halo.receiveShadows = false; halo.enabled = false;
            halos[i] = halo;
        }
        Required(fx, "lines", lines); Required(fx, "halos", halos);
        Transform[] travellers = new Transform[6]; MeshRenderer[] travellerSkins = new MeshRenderer[6]; LineRenderer[] trails = new LineRenderer[6];
        for (int i = 0; i < travellers.Length; i++)
        {
            Transform traveller = Group(root, "Traveller_" + i);
            traveller.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Orb");
            MeshRenderer renderer = traveller.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SLHGeneratedArt.Fx("FxTraveller_" + i);
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            traveller.gameObject.SetActive(false); travellers[i] = traveller; travellerSkins[i] = renderer;
            LineRenderer trail = Group(root, "Trail_" + i).gameObject.AddComponent<LineRenderer>();
            trail.sharedMaterial = SLHGeneratedArt.Fx("FxTrail_" + i);
            trail.positionCount = 2; trail.startWidth = .22f; trail.endWidth = .05f; trail.useWorldSpace = true;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trail.receiveShadows = false; trail.enabled = false;
            trails[i] = trail;
        }
        Required(fx, "travellers", travellers); Required(fx, "travellerSkins", travellerSkins); Required(fx, "trails", trails);
        Required(fx, "travellerShapes", new Mesh[] { SLHGeneratedArt.Mesh("Orb"), SLHGeneratedArt.Mesh("Bow"), SLHGeneratedArt.Mesh("Arrow"), SLHGeneratedArt.Mesh("ThinRing"), SLHGeneratedArt.Mesh("Ring"), SLHGeneratedArt.Mesh("SlashArc") });
        string[] hues = { "Gold", "Green", "Teal", "Blue", "Orange", "Violet", "Crimson" };
        Color[] colours = { new Color(1f, .84f, .46f), new Color(.62f, 1f, .56f), new Color(.56f, 1f, .9f), new Color(.5f, .8f, 1f), new Color(1f, .62f, .26f), new Color(.82f, .68f, 1f), new Color(1f, .24f, .16f) };
        ParticleSystem[] sparks = new ParticleSystem[7], orbs = new ParticleSystem[7], motes = new ParticleSystem[7];
        for (int i = 0; i < colours.Length; i++)
        {
            // Sparks fly and fall; orbs swell and drift; motes hang about.
            sparks[i] = Grains(root, "Sparks_" + hues[i], colours[i], .35f, .8f, 2.5f, 7f, .04f, .11f, 400, 1.1f, .15f, "Sparks");
            orbs[i] = Grains(root, "Orbs_" + hues[i], colours[i], .5f, 1.2f, .5f, 2.4f, .22f, .6f, 240, -.05f, .3f, "Sparks", false);
            motes[i] = Grains(root, "Motes_" + hues[i], colours[i], .8f, 1.8f, .15f, .7f, .03f, .07f, 400, .05f, .6f, "Sparks", false);
        }
        Required(fx, "sparks", sparks); Required(fx, "orbs", orbs); Required(fx, "motes", motes);
        ParticleSystem white = Grains(root, "WhiteSparks", new Color(1f, .98f, .92f), .3f, .6f, 3f, 8f, .04f, .1f, 300, 1.1f, .2f, "Sparks");
        white.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); fx.whiteSparks = white; Required(fx, "whiteSparks", white);
        ParticleSystem smoke = Grains(root, "Smoke", new Color(.27f, .26f, .24f), .7f, 1.4f, .4f, 1.2f, .4f, 1.1f, 240, -.08f, .5f, "Smoke");
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); fx.smoke = smoke; Required(fx, "smoke", smoke);
        Light[] glows = new Light[2];
        for (int i = 0; i < glows.Length; i++)
        {
            Light lamp = Group(root, "Glow_" + i).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point; lamp.color = Color.white; lamp.range = 9f; lamp.intensity = 0f; lamp.shadows = LightShadows.None;
            glows[i] = lamp;
        }
        Required(fx, "glows", glows);
        Light burst = Group(root, "BurstLight").gameObject.AddComponent<Light>();
        burst.type = LightType.Point;
        burst.color = Color.white; burst.range = 24f; burst.intensity = 0f; burst.shadows = LightShadows.None;
        fx.burst = burst; Required(fx, "burst", burst);
        // Numbers and words over the enemies: world text in a group scaled to millimetres, so that each line is a box
        // of 160 by 48 of them, holding one line of 30 em with its padding.
        Transform numberRoot = Group(root, "Numbers"); numberRoot.localScale = Vector3.one * .001f;
        Text[] numberTexts = new Text[10]; Transform[] numbers = new Transform[10];
        for (int i = 0; i < numbers.Length; i++)
        {
            Text line = WorldText(numberRoot, "Number_" + i, 0f, 24f, 160f, 48f, 30, IvoryText, TextAnchor.MiddleCenter, null);
            line.text = "";
            numberTexts[i] = line; numbers[i] = line.transform.parent; line.transform.parent.gameObject.SetActive(false);
        }
        Required(fx, "numberTexts", numberTexts); Required(fx, "numbers", numbers);
        Transform huntMark = Group(root, "HuntMark");
        huntMark.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Bow");
        MeshRenderer huntSkin = huntMark.gameObject.AddComponent<MeshRenderer>();
        huntSkin.sharedMaterial = SLHGeneratedArt.Fx("FxHuntMark");
        huntSkin.shadowCastingMode = ShadowCastingMode.Off; huntSkin.receiveShadows = false;
        huntMark.gameObject.SetActive(false); fx.huntMark = huntMark; Required(fx, "huntMark", huntMark);
        // The burst is heard where it lands: its source is moved to the mark, so it sits on an object of its own. On
        // the shapes' own parent it carried every shape set down in that frame off with it.
        AudioSource voice = Group(root, "BurstVoice").gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false; voice.loop = false; voice.spatialBlend = 1f; voice.volume = 1f; voice.minDistance = 4f; voice.maxDistance = 70f; voice.dopplerLevel = 0f;
        fx.voice = voice; fx.soundBurst = sounds[16]; Required(fx, "voice", voice); Required(fx, "soundBurst", fx.soundBurst);
        // Dangerous ground, sixteen places: a bubble as a dome of pale light, and a flame standing where a vent fired.
        Transform[] hazardSkins = new Transform[16]; MeshRenderer[] hazardDomes = new MeshRenderer[16]; ParticleSystem[] hazardFire = new ParticleSystem[16];
        for (int i = 0; i < 16; i++)
        {
            Transform skin = Group(root, "Hazard_" + i);
            Transform bubble = Group(skin, "Bubble");
            bubble.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Dome");
            MeshRenderer bubbleSkin = bubble.gameObject.AddComponent<MeshRenderer>();
            bubbleSkin.sharedMaterial = SLHGeneratedArt.Fx("FxBubble_" + i);
            bubbleSkin.shadowCastingMode = ShadowCastingMode.Off; bubbleSkin.receiveShadows = false;
            hazardDomes[i] = bubbleSkin;
            // Fire rising from the spot, as long as the flame stands.
            ParticleSystem fire = Group(skin, "Fire").gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule fireMain = fire.main; fireMain.playOnAwake = false; fireMain.loop = true; fireMain.startLifetime = new ParticleSystem.MinMaxCurve(.4f, .9f);
            fireMain.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f); fireMain.startSize = new ParticleSystem.MinMaxCurve(.1f, .32f); fireMain.maxParticles = 200;
            fireMain.startColor = new Color(1f, .6f, .22f);
            ParticleSystem.EmissionModule fireEmission = fire.emission; fireEmission.rateOverTime = 90;
            ParticleSystem.ShapeModule fireShape = fire.shape; fireShape.shapeType = ParticleSystemShapeType.Circle; fireShape.radius = 1.3f;
            Gradient fireFade = new Gradient();
            fireFade.SetKeys(new[] { new GradientColorKey(new Color(1f, .9f, .5f), 0f), new GradientColorKey(new Color(1f, .45f, .12f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .4f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule fireColour = fire.colorOverLifetime; fireColour.enabled = true; fireColour.color = new ParticleSystem.MinMaxGradient(fireFade);
            ParticleSystemRenderer fireSkin = fire.GetComponent<ParticleSystemRenderer>();
            fireSkin.sharedMaterial = SLHGeneratedArt.Particles("StrikeFire_Additive", new Color(1f, .62f, .26f), "LightPool");
            fireSkin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; fireSkin.receiveShadows = false;
            fire.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            hazardSkins[i] = skin; hazardFire[i] = fire; skin.gameObject.SetActive(false);
        }
        // Dangerous water and a plate gone hot wear skins of their own on the same dome.
        Material waterSkin = SLHGeneratedArt.Fx("FxHazardWater"); waterSkin.SetColor("_Color", new Color(.42f, .74f, 1f, .6f)); waterSkin.SetFloat("_Power", .9f);
        Material heatSkin = SLHGeneratedArt.Fx("FxHazardHeat"); heatSkin.SetColor("_Color", new Color(1f, .4f, .16f, .75f)); heatSkin.SetFloat("_Power", 1.3f);
        Required(fx, "hazardSkins", hazardSkins); Required(fx, "hazardDomes", hazardDomes); Required(fx, "hazardFire", hazardFire);
        fx.hazardWaterSkin = waterSkin; fx.hazardHeatSkin = heatSkin;
        player.combatFX = fx;
        BuildShots(fx);
    }

    // What flies from the weapons that strike at a distance (SLHCombatFX.Loose): twelve shots under the persistent
    // root, out of the world until one is loosed. Each is an arrow, a bolt and a thrown shield, one shown at a time; a
    // ribbon of ten points behind it, hanging in the world; sparks it drops as it goes; a halo about it that turns to
    // the eye. The bolt's skin and the halo have a material of their own for each shot, so that each takes the colour
    // of the shot it flies. Before, the normal attack of a bow or a staff was a line drawn from the weapon to its mark
    // and left there (2026-12-26).
    private static void BuildShots(SLHCombatFX fx)
    {
        int count = SLHCombatFX.ShotCount;
        Transform root = Group(persistent.transform, "Shots", new Vector3(0f, -30f, 0f));
        Mesh arrow = SLHGeneratedArt.Mesh("ShotArrow"), bolt = SLHGeneratedArt.Mesh("ShotBolt"), shield = Stored("Shield", -1, false, -1, -1);
        Material ribbonSkin = SLHGeneratedArt.Ribbon("ShotRibbon_Additive");
        Material sparkSkin = SLHGeneratedArt.Particles("ShotSparks_Additive", Color.white, "LightPool");
        Transform[] shots = new Transform[count], halos = new Transform[count];
        GameObject[] arrows = new GameObject[count], bolts = new GameObject[count], discs = new GameObject[count];
        LineRenderer[] ribbons = new LineRenderer[count];
        ParticleSystem[] sparks = new ParticleSystem[count];
        Material[] skins = new Material[count], glows = new Material[count];
        for (int i = 0; i < count; i++)
        {
            Transform shot = Group(root, "Shot_" + i); shots[i] = shot;
            // The arrow is a thing of wood and steel, lit as a weapon is; the bolt is light, and the halo light about it.
            Transform shaft = Group(shot, "Arrow"); Skinned(shaft, arrow, weaponSkin); shaft.gameObject.SetActive(false); arrows[i] = shaft.gameObject;
            Transform light = Group(shot, "Bolt"); Skinned(light, bolt, skins[i] = SLHGeneratedArt.Fx("ShotBolt_" + i));
            light.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; light.GetComponent<MeshRenderer>().receiveShadows = false;
            light.gameObject.SetActive(false); bolts[i] = light.gameObject;
            // The thrown shield is the traveller's round shield at half its size, its face forward as the shield's is.
            Transform disc = Group(shot, "Disc"); disc.localRotation = Quaternion.Euler(90f, 0f, 0f); disc.localScale = Vector3.one * .5f;
            Skinned(disc, shield, weaponSkin); disc.gameObject.SetActive(false); discs[i] = disc.gameObject;
            halos[i] = SLHGeneratedArt.Prop(shot, "HaloQuad", Vector3.zero, Vector3.zero, Vector3.one * 1.5f, glows[i] = SLHGeneratedArt.Halo("ShotHalo_" + i, new Color(1f, 1f, 1f, .55f)), false);
            halos[i].gameObject.SetActive(false);
            LineRenderer ribbon = MakeTrail(shot, "Ribbon", ribbonSkin, .13f); ribbon.positionCount = 10; ribbons[i] = ribbon;
            // The sparks it drops: loosed by hand along the way, so none while the shot stands still.
            ParticleSystem system = Group(shot, "Sparks").gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main; main.playOnAwake = false; main.loop = false; main.duration = .5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.3f, .6f); main.startSpeed = new ParticleSystem.MinMaxCurve(.15f, .6f);
            main.startSize = new ParticleSystem.MinMaxCurve(.05f, .1f); main.maxParticles = 200; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white); main.gravityModifier = .2f;
            ParticleSystem.EmissionModule emission = system.emission; emission.rateOverTime = 0;
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sparkSkin; renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); sparks[i] = system;
            SetLayer(shot, 2);
            shot.gameObject.SetActive(false);
        }
        Required(fx, "shots", shots);
        Required(fx, "shotArrows", arrows); Required(fx, "shotBolts", bolts); Required(fx, "shotDiscs", discs);
        Required(fx, "shotRibbons", ribbons); Required(fx, "shotSparks", sparks);
        Required(fx, "shotHalos", halos); Required(fx, "shotSkins", skins); Required(fx, "shotGlows", glows);
    }

    // What an enemy's attack looks like when it lands (SLHEnemyView): a flash on the ground, a burst of dust or fire, a
    // line for a shot in flight, vines while it is held, and a voice. One set to an enemy, under its own root.
    private static void BuildEnemyStrike(SLHEnemyView view, AudioClip[] sounds)
    {
        Transform strike = Group(view.transform, "Strike");
        Transform flash = Group(strike, "Flash");
        flash.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Disc");
        MeshRenderer flashSkin = flash.gameObject.AddComponent<MeshRenderer>();
        flashSkin.sharedMaterial = SLHGeneratedArt.Fx("EnemyFlash_" + view.enemyIndex);
        flashSkin.shadowCastingMode = ShadowCastingMode.Off; flashSkin.receiveShadows = false;
        flash.gameObject.SetActive(false); view.strikeFlash = flash; view.strikeFlashShape = flash.GetComponent<MeshFilter>();
        view.strikeDisc = SLHGeneratedArt.Mesh("Disc"); view.strikeRing = SLHGeneratedArt.Mesh("HazardRing"); view.strikeFan = SLHGeneratedArt.Mesh("Fan"); view.strikeCracks = SLHGeneratedArt.Mesh("Cracks");
        view.vines = Group(strike, "Vines").gameObject.AddComponent<MeshRenderer>();
        view.vines.transform.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Vines");
        view.vines.sharedMaterial = SLHGeneratedArt.Fx("EnemyVines_" + view.enemyIndex);
        view.vines.sharedMaterial.color = new Color(.62f, 1f, .56f);
        view.vines.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f); view.vines.transform.position = Vector3.up * .02f;
        view.vines.enabled = false;
        ParticleSystem dust = Group(strike, "Dust").gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule dustMain = dust.main; dustMain.playOnAwake = false; dustMain.loop = false; dustMain.duration = .1f;
        dustMain.startLifetime = new ParticleSystem.MinMaxCurve(.4f, .9f); dustMain.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3.4f);
        dustMain.startSize = new ParticleSystem.MinMaxCurve(.2f, .6f); dustMain.maxParticles = 400; dustMain.simulationSpace = ParticleSystemSimulationSpace.World;
        dustMain.startColor = new Color(.78f, .7f, .56f); dustMain.gravityModifier = .6f;
        ParticleSystem.EmissionModule dustEmission = dust.emission; dustEmission.rateOverTime = 0;
        ParticleSystem.ShapeModule dustShape = dust.shape; dustShape.shapeType = ParticleSystemShapeType.Circle; dustShape.radius = .6f; dustShape.rotation = new Vector3(90f, 0f, 0f);
        Gradient dustFade = new Gradient();
        dustFade.SetKeys(new[] { new GradientColorKey(new Color(.82f, .76f, .64f), 0f), new GradientColorKey(new Color(.6f, .54f, .44f), 1f) },
            new[] { new GradientAlphaKey(.8f, 0f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule dustColour = dust.colorOverLifetime; dustColour.enabled = true; dustColour.color = new ParticleSystem.MinMaxGradient(dustFade);
        ParticleSystemRenderer dustSkin = dust.GetComponent<ParticleSystemRenderer>();
        dustSkin.sharedMaterial = SLHGeneratedArt.Particles("StrikeDust_Soft", new Color(.8f, .72f, .58f), "LightPool"); 
        dustSkin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; dustSkin.receiveShadows = false;
        dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); view.strikeDust = dust;
        // Fire for ground that burns: embers rising, emitted while a burn runs out and for a moment after it lands.
        ParticleSystem fire = Group(strike, "Fire").gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule fireMain = fire.main; fireMain.playOnAwake = false; fireMain.loop = false; fireMain.duration = .1f;
        fireMain.startLifetime = new ParticleSystem.MinMaxCurve(.4f, .9f); fireMain.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
        fireMain.startSize = new ParticleSystem.MinMaxCurve(.1f, .32f); fireMain.maxParticles = 300; fireMain.simulationSpace = ParticleSystemSimulationSpace.World;
        fireMain.startColor = new Color(1f, .6f, .22f);
        ParticleSystem.EmissionModule fireEmission = fire.emission; fireEmission.rateOverTime = 0;
        ParticleSystem.ShapeModule fireShape = fire.shape; fireShape.shapeType = ParticleSystemShapeType.Circle; fireShape.radius = 2.6f; fireShape.rotation = new Vector3(90f, 0f, 0f);
        Gradient fireFade = new Gradient();
        fireFade.SetKeys(new[] { new GradientColorKey(new Color(1f, .9f, .5f), 0f), new GradientColorKey(new Color(1f, .45f, .12f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .4f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule fireColour = fire.colorOverLifetime; fireColour.enabled = true; fireColour.color = new ParticleSystem.MinMaxGradient(fireFade);
        ParticleSystemRenderer fireSkin = fire.GetComponent<ParticleSystemRenderer>();
        fireSkin.sharedMaterial = SLHGeneratedArt.Particles("StrikeFire_Additive", new Color(1f, .62f, .26f), "LightPool");
        fireSkin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; fireSkin.receiveShadows = false;
        fire.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); view.strikeFire = fire;
        view.strikeShot = Group(strike, "Shot");
        view.strikeShot.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Orb");
        MeshRenderer shotSkin = view.strikeShot.gameObject.AddComponent<MeshRenderer>();
        shotSkin.sharedMaterial = SLHGeneratedArt.Fx("EnemyShot_" + view.enemyIndex);
        shotSkin.sharedMaterial.color = new Color(1f, .62f, .3f);
        shotSkin.shadowCastingMode = ShadowCastingMode.Off; shotSkin.receiveShadows = false;
        view.strikeShot.gameObject.SetActive(false);
        view.strikeLine = MakeTrail(strike, "StrikeLine", SLHGeneratedArt.Fx("EnemyLine_" + view.enemyIndex), .06f);
        view.strikeLine.positionCount = 8;
        AudioSource voice = strike.gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false; voice.loop = false; voice.spatialBlend = 1f; voice.volume = .8f; voice.minDistance = 2f; voice.maxDistance = 38f; voice.dopplerLevel = 0f;
        view.voice = voice;
        view.soundRush = sounds[11]; view.soundSweep = sounds[12]; view.soundSlam = sounds[13]; view.soundBlast = sounds[14]; view.soundBurn = sounds[15];
        BuildEnemyDamage(view, sounds);
    }

    // The marks of damage on an enemy (SLHEnemyView): cracks of light that stand on its body as it is worn down, the
    // shards of a part knocked off it or of its beating, the sparks and smoke of a body giving out, and the sound of
    // it coming apart. The cracks are set by the runtime each frame: where the body is, how far gone it is.
    private static void BuildEnemyDamage(SLHEnemyView view, AudioClip[] sounds)
    {
        Transform damage = Group(view.transform, "Damage");
        Transform wound = Group(damage, "Wound");
        wound.gameObject.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh("Cracks");
        MeshRenderer woundSkin = wound.gameObject.AddComponent<MeshRenderer>();
        woundSkin.sharedMaterial = SLHGeneratedArt.Fx("EnemyWound_" + view.enemyIndex);
        woundSkin.shadowCastingMode = ShadowCastingMode.Off; woundSkin.receiveShadows = false;
        woundSkin.enabled = false; view.wound = woundSkin;
        view.shards = Grains(damage, "Shards", new Color(.55f, .5f, .46f), .5f, 1f, 2.5f, 6f, .05f, .12f, 200, 1.2f, .3f, "Shards");
        view.hurtSparks = Grains(damage, "HurtSparks", new Color(1f, .62f, .26f), .3f, .7f, 1f, 3.5f, .03f, .08f, 200, .8f, .25f, "Embers");
        view.hurtSmoke = Grains(damage, "HurtSmoke", new Color(.24f, .23f, .22f), .8f, 1.5f, .2f, .7f, .35f, .9f, 120, -.08f, .3f, "Smoke");
        view.soundShatter = sounds[20];
        Required(view, "wound", woundSkin); Required(view, "shards", view.shards); Required(view, "hurtSparks", view.hurtSparks); Required(view, "hurtSmoke", view.hurtSmoke); Required(view, "soundShatter", view.soundShatter);
    }

    // A burst of soft round billboards: thrown from a sphere of `radius`, living `life` seconds at `speed`, fading
    // out over the last of it. `kind` picks the material: light added to what is behind it, shards as dull grey light,
    // or smoke as a veil.
    private static ParticleSystem Grains(Transform parent, string name, Color colour, float lifeLow, float lifeHigh, float speedLow, float speedHigh,
        float sizeLow, float sizeHigh, int most, float gravity, float radius, string kind)
    {
        return Grains(parent, name, colour, lifeLow, lifeHigh, speedLow, speedHigh, sizeLow, sizeHigh, most, gravity, radius, kind, true);
    }

    // The same, saying whether a grain is born white-hot (sparks are; orbs and motes are born in their colour, so that
    // a crowd of them is a cloud of the element's light and not of snow).
    private static ParticleSystem Grains(Transform parent, string name, Color colour, float lifeLow, float lifeHigh, float speedLow, float speedHigh,
        float sizeLow, float sizeHigh, int most, float gravity, float radius, string kind, bool whiteHot)
    {
        ParticleSystem system = Group(parent, name).gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = system.main; main.playOnAwake = false; main.loop = false; main.duration = .1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeLow, lifeHigh); main.startSpeed = new ParticleSystem.MinMaxCurve(speedLow, speedHigh);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeLow, sizeHigh); main.maxParticles = most; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;
        main.startColor = colour;
        ParticleSystem.EmissionModule emission = system.emission; emission.rateOverTime = 0;
        ParticleSystem.ShapeModule shape = system.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = radius;
        if (kind == "Smoke")
        {
            // Smoke thins out as it rises; it never brightens.
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(colour, 0f), new GradientColorKey(colour, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.62f, .25f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule lifetime = system.colorOverLifetime; lifetime.enabled = true; lifetime.color = new ParticleSystem.MinMaxGradient(fade);
        }
        else
        {
            // Light: white-hot as it leaves if it is a spark, its colour as it goes, out at the end.
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(whiteHot ? Color.white : Color.Lerp(Color.white, colour, .45f), 0f), new GradientColorKey(colour, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .35f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule lifetime = system.colorOverLifetime; lifetime.enabled = true; lifetime.color = new ParticleSystem.MinMaxGradient(fade);
        }
        ParticleSystemRenderer skin = system.GetComponent<ParticleSystemRenderer>();
        skin.sharedMaterial = kind == "Smoke" ? SLHGeneratedArt.Smoke(kind + "_" + name + "_Soft", Color.white) : SLHGeneratedArt.Particles(kind + "_" + name + "_Additive", Color.white, "LightPool");
        skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; skin.receiveShadows = false;
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return system;
    }

    // The backpack's board, in millimetres: 400 wide and 340 tall, drawn over everything like the HUD, so it reads
    // over the hand that points at it. Every card is a trigger volume carrying its press (SLHInteraction, action 29),
    // found by the eye on desktop and by the hand's ray in VR, walked through and never bumped into; and a Unity UI
    // button besides, so that VRChat's own pointer, the one its menus use, finds it too, lights it as it rests on it
    // and presses it through the same event. Its pages and its wording are the runtime's (SLHBackpack).
    private const float Unit = .001f;
    // Where the board's parts lie, in millimetres from its centre. Twelve cards in three columns and four rows fill
    // the middle, each a card 124 by 40: room for an icon, a name at 12 em and a state at 10 em. The title and the
    // five pages share a line above them, with the card that closes the board; under them the three quick slots, the
    // card that puts the weapon away and the two marks that turn a long list; and the line that explains what the
    // pointer rests on closes the board, four lines deep: a card's name and three lines of its own, as the forge's
    // has, which a box of three lines cut short (ClientSim, 2026-12-26).
    private const float PanelWidth = 400f, PanelHeight = 360f, CardWidth = 124f, CardHeight = 40f, CardStepX = 129f, CardStepY = 44f, CardTop = 104f, CardLeft = -191f;
    private const float BarTop = -72f, BarHeight = 22f, InfoTop = -98f;
    private static string TabName(int page) { return page == 0 ? "武器" : page == 1 ? "左手" : page == 2 ? "特性" : page == 3 ? "打造" : "提示"; }
    private static void BuildBackpack()
    {
        Transform root = Group(persistent.transform, "LocalBackpack");
        SLHBackpack bag = Proxy<SLHBackpack>(root.gameObject);
        bag.game = game; bag.player = player;
        // The board is a canvas with a rect of its own, 400 by 360 units of a millimetre, closed until it is opened.
        GameObject panelObject = new GameObject("Panel", typeof(RectTransform));
        panelObject.transform.SetParent(root, false);
        Transform panel = panelObject.transform;
        panel.localScale = Vector3.one * Unit;
        Canvas skin = panelObject.AddComponent<Canvas>(); skin.renderMode = RenderMode.WorldSpace; skin.sortingOrder = 20;
        panelObject.AddComponent<GraphicRaycaster>();
        panelObject.GetComponent<RectTransform>().sizeDelta = new Vector2(PanelWidth, PanelHeight);
        panelObject.SetActive(false);
        bag.panel = panelObject;
        // VRChat's own pointer finds the board through this shape. The shape brings a collider of its own when the
        // world is built, were none there, and that one would stand in the way of the player's body: a trigger is put
        // here first, as the open menus that went before this board learned to do.
        panelObject.AddComponent<VRCUiShape>();
        BoxCollider shape = panelObject.AddComponent<BoxCollider>(); shape.size = new Vector3(PanelWidth, PanelHeight, 2f); shape.isTrigger = true;
        Sprite panelSprite = SLHGeneratedIcons.Icon("Panel"), cardSprite = SLHGeneratedIcons.Icon("Card");
        PanelImage(panel, "Frame", 0f, 0f, PanelWidth, PanelHeight, GoldText, panelSprite);
        PanelImage(panel, "Ink", 0f, 0f, PanelWidth - 4f, PanelHeight - 4f, InkBack, panelSprite);
        // The places of the grid show as dark slots under the cards, so that a pack with two things in it still reads
        // as a pack with room for twelve. They are drawn first, and a card laid over one covers it.
        for (int i = 0; i < 12; i++)
        {
            int column = i % 3, row = i / 3;
            float x = CardLeft + column * CardStepX + CardWidth * .5f, y = CardTop - row * CardStepY - CardHeight * .5f;
            PanelImage(panel, "SlotEdge_" + i, x, y, CardWidth + 2f, CardHeight + 2f, new Color(.6f, .5f, .27f, .22f), cardSprite);
            PanelImage(panel, "Slot_" + i, x, y, CardWidth, CardHeight, new Color(.07f, .1f, .09f, .72f), null);
        }
        bag.title = PanelText(panel, "Title", -196f, 138f, 48f, 23f, 14, GoldText, "行囊", 1);
        Required(bag, "classIcons", new Sprite[] { SLHGeneratedIcons.Icon("Melee"), SLHGeneratedIcons.Icon("Ranged"), SLHGeneratedIcons.Icon("Support"), SLHGeneratedIcons.Icon("Heavy"),
            SLHGeneratedIcons.Icon("Swift"), SLHGeneratedIcons.Icon("Shield"), SLHGeneratedIcons.Icon("Hand"), SLHGeneratedIcons.Icon("Bag"), SLHGeneratedIcons.Icon("Magic") });
        // Five pages across the top, each a card of its own, set clear of the title's two characters, and the card that
        // closes the board at the right of them.
        for (int t = 0; t < 5; t++)
        {
            SLHInteraction tab = BackpackCard(panel, "Tab_" + t, -144f + t * 61f, 138f, 56f, 24f, t * 100 + SLHBackpack.Tab, 4f, 48f, 1, 12);
            bag.tabs[t] = tab; bag.tabCaptions[t] = tab.caption;
            tab.caption.text = TabName(t);
        }
        bag.closeCard = BackpackCard(panel, "Close", 160f, 138f, 36f, 24f, SLHBackpack.Close, 4f, 28f, 1, 11);
        bag.closeCaption = bag.closeCard.caption; bag.closeCaption.text = "收起";
        // Twelve cards in three columns and four rows, each with its class icon on the left, its name above and its
        // state under the name. The caption the runtime writes is one string of the two lines; two labels of the card
        // draw them, the name the larger, and the caption itself is not drawn.
        for (int i = 0; i < 12; i++)
        {
            int column = i % 3, row = i / 3;
            SLHInteraction card = BackpackCard(panel, "Card_" + i, CardLeft + column * CardStepX, CardTop - row * CardStepY, CardWidth, CardHeight, i, 4f, CardWidth - 8f, 2, 12);
            bag.cards[i] = card; bag.cardCaptions[i] = card.caption; bag.cardBacks[i] = card.transform.Find("Back").GetComponent<Image>();
            bag.cardIcons[i] = PanelImage(card.transform, "Icon", -CardWidth * .5f + 15f, 2f, 24f, 24f, Color.white, null);
            bag.cardNames[i] = PanelText(card.transform, "Name", -CardWidth * .5f + 29f, CardHeight * .5f - .5f, CardWidth - 32f, 20.5f, 12, IvoryText, "·", 1);
            bag.cardStates[i] = PanelText(card.transform, "State", -CardWidth * .5f + 29f, CardHeight * .5f - 21.5f, CardWidth - 32f, 17.5f, 10, Slate, "", 1);
        }
        // Under them: the three quick slots, the card that puts the weapon away, and the two marks that turn a long
        // list of weapons.
        for (int q = 0; q < 3; q++)
        {
            SLHInteraction quick = BackpackCard(panel, "Quick_" + q, CardLeft + q * 83f, BarTop, 80f, BarHeight, SLHBackpack.Quick + q, 4f, 72f, 1, 10);
            bag.quickCards[q] = quick; bag.quickCaptions[q] = quick.caption;
        }
        bag.dismissCard = BackpackCard(panel, "Dismiss", 59f, BarTop, 72f, BarHeight, SLHBackpack.Dismiss, 4f, 64f, 1, 10);
        bag.dismissCaption = bag.dismissCard.caption; bag.dismissCaption.text = "收起武器";
        bag.previousCard = BackpackCard(panel, "Previous", 134f, BarTop, 28f, BarHeight, SLHBackpack.Previous, 0f, 28f, 1, 12);
        bag.previousCaption = bag.previousCard.caption; bag.previousCaption.text = "«";
        bag.nextCard = BackpackCard(panel, "Next", 165f, BarTop, 28f, BarHeight, SLHBackpack.Next, 0f, 28f, 1, 12);
        bag.nextCaption = bag.nextCard.caption; bag.nextCaption.text = "»";
        // The line that closes the board: what the page has to say, or what the pointer rests on.
        bag.info = PanelText(panel, "Info", CardLeft, InfoTop, 382f, 68f, 11, Slate, "", 4);
        Required(bag, "cardNames", bag.cardNames); Required(bag, "cardStates", bag.cardStates);
        BuildReadout(bag, root);
        BuildToast(bag, root);
        // VRChat's own pointer, and the mouse on desktop, reach the board's buttons through an EventSystem.
        GameObject events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        events.transform.SetParent(persistent.transform, false);
        player.backpack = bag;
        Required(player, "backpack", bag);
    }

    // A card of the board at (left, top) in millimetres: a slab of the panel sprite in the given colour, a caption
    // that starts `indent` in from its left edge and runs for `text` millimetres, and the trigger volume that carries
    // its press. A caption is two lines in a card and one line in a shallower tile. Besides, the Unity UI side of the
    // tile (Pressable): VRChat's own pointer rests on it, lights it, and presses it.
    private static SLHInteraction BackpackCard(Transform panel, string name, float left, float top, float width, float height, int argument, float indent, float text, int lines, int em = 12)
    {
        // The tile lies on the board's own canvas, not a canvas of its own: a raycaster sees the graphics of its canvas
        // and of no canvas nested in it, and a tile on a canvas of its own was met by no pointer (ClientSim, 2026-12-25).
        Transform card = Group(panel, name, new Vector3(left + width * .5f, top - height * .5f, 0f));
        GameObject tile = card.gameObject;
        // A dark slab with a thin brass edge showing all round: the edge is the sliced panel drawn a millimetre larger
        // than the slab that covers it. The cards' slabs are repainted by the runtime as they are used.
        Image edge = PanelImage(card, "Edge", 0f, 0f, width + 2f, height + 2f, new Color(.6f, .5f, .27f, .9f), SLHGeneratedIcons.Icon("Card"));
        Image face = PanelImage(card, "Back", 0f, 0f, width, height, new Color(.11f, .15f, .14f, .96f), null);
        // The tile's volume lies behind the shape's own, on the far side of the board: a world-space canvas is seen from
        // its near side, so "behind" is its far side, three millimetres back. VRChat's pointer, and ClientSim's after it,
        // meet the shape first and read the tile by its face. A volume level with the shape's, or on its near side, was
        // met first, and the pointer, finding no shape on the tile, pressed nothing (ClientSim, 2026-12-25). The finger's
        // own ray passes the shape's volume, which carries no press, and finds the tile's.
        BoxCollider collider = card.gameObject.AddComponent<BoxCollider>();
        collider.size = new Vector3(width, height, 2f); collider.center = new Vector3(0f, 0f, 3f); collider.isTrigger = true;
        SLHInteraction interaction = Proxy<SLHInteraction>(card.gameObject);
        interaction.game = game; interaction.player = player; interaction.action = 29; interaction.argument = argument;
        interaction.clickZone = true; interaction.interactionRadius = 3f;
        // The caption is made after the press, so that it can be handed to it.
        // A dot to begin with, so that the card is never wordless; the runtime writes what it stands for. In a card it
        // is not drawn by this label: two labels of the card's own draw its two lines, the name the larger.
        interaction.caption = PanelText(card, lines > 1 ? "Caption" : "Name", -width * .5f + indent, height * .5f - .5f, text, lines > 1 ? height - 1f : 1.5f * em + 2f, em, IvoryText, "·", lines);
        if (lines > 1) interaction.caption.enabled = false;
        Pressable(tile, face, edge, interaction);
        return interaction;
    }

    // The Unity UI side of a tile: the slab takes the pointer, the button lights the tile's edge as the pointer rests
    // on it, and both the press and the pointer's arrival reach the backing behaviour's own events of the press. So
    // VRChat's pointer presses a card as the eye and the hand's ray do, by one event, and its arrival on a card makes
    // the line under the grid explain it.
    private static void Pressable(GameObject tile, Image face, Image edge, SLHInteraction press)
    {
        // The slab is what the pointer lands on: its image must take the ray, where every other image of the
        // interface passes it through.
        face.raycastTarget = true;
        Button button = tile.AddComponent<Button>();
        button.targetGraphic = edge;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colours = button.colors;
        colours.normalColor = new Color(.6f, .6f, .6f); colours.highlightedColor = new Color(1.5f, 1.45f, 1.0f); colours.pressedColor = new Color(.7f, .7f, .7f);
        colours.disabledColor = new Color(.5f, .5f, .5f); colours.fadeDuration = .08f;
        button.colors = colours;
        Navigation none = button.navigation; none.mode = Navigation.Mode.None; button.navigation = none;
        UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(press);
        if (backing == null || backing.programSource == null) throw new InvalidOperationException("The press of " + tile.name + " has no backing behaviour.");
        System.Collections.Immutable.ImmutableArray<string> symbols = backing.programSource.SerializedProgramAsset.RetrieveProgram().EntryPoints.GetExportedSymbols();
        UnityEventTools.AddStringPersistentListener(button.onClick, backing.SendCustomEvent, EventName(symbols, "interact"));
        EventTrigger trigger = tile.AddComponent<EventTrigger>();
        EventTrigger.Entry entry = new EventTrigger.Entry(); entry.eventID = EventTriggerType.PointerEnter;
        UnityEventTools.AddStringPersistentListener(entry.callback, backing.SendCustomEvent, EventName(symbols, "pointat"));
        trigger.triggers.Add(entry);
        EventTrigger.Entry leaving = new EventTrigger.Entry(); leaving.eventID = EventTriggerType.PointerExit;
        UnityEventTools.AddStringPersistentListener(leaving.callback, backing.SendCustomEvent, EventName(symbols, "pointleft"));
        trigger.triggers.Add(leaving);
    }

    // The exported name of an event of a behaviour, by the end of its name: read back from the compiled program, not
    // guessed, for UdonSharp keeps the built-in events lower-cased behind an underscore and its own behind a capital.
    private static string EventName(System.Collections.Immutable.ImmutableArray<string> symbols, string tail)
    {
        for (int i = 0; i < symbols.Length; i++) if (symbols[i].EndsWith(tail, StringComparison.OrdinalIgnoreCase)) return symbols[i];
        throw new InvalidOperationException("No exported event of the press ends with " + tail + ".");
    }

    // The readout, in millimetres: 150 wide and 66 tall, with no button on it, out of the world as it is built. In VR
    // the runtime brings it in over the left hand while the hand is raised before the chest, its face to the eye. The
    // design's wrist menu is this: along the top the bars (life with its vital, focus, the dash's readiness under the
    // focus, and the flask counted), and under them the objective, or for a while a notice. Every line is 11 or 12 em:
    // at the third of a metre the hand is raised at, that is a degree and a half before the eye, where the strip that
    // stood at the waist had one.
    private const float ReadoutWidth = 150f, ReadoutHeight = 70f;
    private static void BuildReadout(SLHBackpack bag, Transform root)
    {
        GameObject readoutObject = new GameObject("Readout", typeof(RectTransform));
        readoutObject.transform.SetParent(root, false);
        Transform readout = readoutObject.transform;
        readout.localScale = Vector3.one * Unit;
        // Drawn after the board too, though the two are never in the world together.
        Canvas skin = readoutObject.AddComponent<Canvas>(); skin.renderMode = RenderMode.WorldSpace; skin.sortingOrder = 21;
        readoutObject.GetComponent<RectTransform>().sizeDelta = new Vector2(ReadoutWidth, ReadoutHeight);
        readoutObject.SetActive(false);
        bag.readout = readoutObject;
        Sprite panelSprite = SLHGeneratedIcons.Icon("Panel"), bar = SLHGeneratedIcons.Icon("Bar");
        PanelImage(readout, "Frame", 0f, 0f, ReadoutWidth, ReadoutHeight, GoldText, panelSprite);
        PanelImage(readout, "Ink", 0f, 0f, ReadoutWidth - 4f, ReadoutHeight - 4f, InkBack, panelSprite);
        // The bars, in the top band: life in red from its vital, focus in blue, the dash's readiness in gold under it,
        // and the flask counted at the end. Each bar's numbers stand to the right of it.
        PanelImage(readout, "Vital", -71f, 24f, 7f, 7f, Danger, SLHGeneratedIcons.Icon("Vital"));
        PanelImage(readout, "HealthBack", -51f, 24f, 66f, 8f, new Color(.24f, .07f, .07f, .92f), bar);
        bag.readoutHealthFill = PanelImage(readout, "HealthFill", -51f, 24f, 66f, 8f, Danger, bar, true);
        bag.readoutHealthText = PanelText(readout, "Health", -15f, 34f, 50f, 20f, 12, IvoryText, "·", 1);
        PanelImage(readout, "FocusBack", -51f, 12f, 66f, 6f, new Color(.05f, .13f, .17f, .92f), bar);
        bag.readoutFocusFill = PanelImage(readout, "FocusFill", -51f, 12f, 66f, 6f, new Color(.45f, .84f, .92f), bar, true);
        PanelImage(readout, "DashBack", -51f, 5f, 66f, 2.5f, new Color(.17f, .14f, .06f, .92f), bar);
        bag.readoutDashFill = PanelImage(readout, "DashFill", -51f, 5f, 66f, 2.5f, GoldText, bar, true);
        // The experience towards the next level in a finer rule under the dash's.
        PanelImage(readout, "XpBack", -51f, .5f, 66f, 2.5f, new Color(.17f, .14f, .06f, .92f), bar);
        bag.readoutXpFill = PanelImage(readout, "XpFill", -51f, .5f, 66f, 2.5f, GoldText, bar, true);
        bag.readoutFocusText = PanelText(readout, "Focus", -15f, 15f, 22f, 20f, 12, IvoryText, "·", 1);
        bag.readoutPotionText = PanelText(readout, "Potion", 9f, 15f, 66f, 20f, 12, new Color(.7f, .89f, .69f), "·", 1);
        // The objective in two lines, or for a while a notice.
        bag.readoutLine = PanelText(readout, "Line", -71f, -2f, 142f, 35f, 11, IvoryText, "·", 2);
    }

    // The toast, in millimetres: one line of 13 em on an ink strip 340 wide, out of the world as it is built. In VR
    // the runtime stands it before the body for a few seconds after each notice, a little below the level of the eye.
    private const float ToastWidth = 340f, ToastHeight = 30f;
    private static void BuildToast(SLHBackpack bag, Transform root)
    {
        GameObject toastObject = new GameObject("Toast", typeof(RectTransform));
        toastObject.transform.SetParent(root, false);
        Transform toast = toastObject.transform;
        toast.localScale = Vector3.one * Unit;
        Canvas skin = toastObject.AddComponent<Canvas>(); skin.renderMode = RenderMode.WorldSpace; skin.sortingOrder = 22;
        toastObject.GetComponent<RectTransform>().sizeDelta = new Vector2(ToastWidth, ToastHeight);
        toastObject.SetActive(false);
        bag.toast = toastObject;
        PanelImage(toast, "Edge", 0f, 0f, ToastWidth, ToastHeight, GoldText, SLHGeneratedIcons.Icon("Card"));
        PanelImage(toast, "Ink", 0f, 0f, ToastWidth - 4f, ToastHeight - 4f, new Color(.06f, .08f, .075f, .94f), null);
        bag.toastText = PanelText(toast, "Line", -ToastWidth * .5f + 5f, ToastHeight * .5f - 4f, ToastWidth - 10f, 21f, 13, IvoryText, "·", 1);
    }

    // ---------------------------------------------------------------- Teammates' plates

    // One plate for each party slot, in millimetres: 760 wide and 136 tall, a gold frame round an ink field with a jade
    // spine, out of the world as it is built. The runtime stands it over the head of the player who sits in that slot
    // (SLHPlayer.UpdatePartyPlates), which alone shows and hides it. The name is at the left of the upper row and one
    // word of state ends at its right; a life bar with its numbers lies under them. The name and the state are 44 em
    // and the numbers 38: within the three metres to which the plate keeps its built size that is more than eight
    // tenths of a degree before the eye, and it grows with the distance after that, so that it stays so. (At 36 em
    // and three metres a name was 0.65 degrees, some ten pixels in a headset: legible in a photograph and small
    // before the eye, 2026-12-26.) Drawn over the world, as the enemy plates are near the reader: a teammate is to be
    // found behind a trunk as well as before one. Nothing on it is pressed, and no pointer rests on it.
    private const float MateWidth = 760f, MateHeight = 136f;
    private static void BuildPartyPlates()
    {
        Transform[] plates = new Transform[4];
        Text[] names = new Text[4], states = new Text[4], values = new Text[4];
        Image[] fills = new Image[4];
        Sprite panel = SLHGeneratedIcons.Icon("Panel"), bar = SLHGeneratedIcons.Icon("Bar");
        for (int slot = 0; slot < 4; slot++)
        {
            GameObject plateObject = new GameObject("PartyPlate_" + slot, typeof(RectTransform));
            plateObject.transform.SetParent(persistent.transform, false);
            Transform plate = plateObject.transform;
            plate.localScale = Vector3.one * SLHPlayer.PartyPlateUnit;
            plate.localPosition = new Vector3(0f, -30f, 0f);
            Canvas skin = plateObject.AddComponent<Canvas>(); skin.renderMode = RenderMode.WorldSpace;
            plateObject.GetComponent<RectTransform>().sizeDelta = new Vector2(MateWidth, MateHeight);
            PanelImage(plate, "Frame", 0f, 0f, MateWidth, MateHeight, GoldText, panel);
            PanelImage(plate, "Ink", 0f, 0f, MateWidth - 4f, MateHeight - 4f, InkBack, panel);
            PanelImage(plate, "Spine", -MateWidth * .5f + 9f, 0f, 4f, MateHeight - 16f, Jade, bar);
            // The name's box takes eleven characters of its size and the name is cut to them by the runtime
            // (SLHPlayer.PartyPlateName), so that it never runs under the state; the state's box holds five
            // (「倒地 20 秒」) and the numbers' seven (「110/110」), and both end at the right edge.
            float top = MateHeight * .5f - 5f, edge = MateWidth * .5f - 18f;
            names[slot] = PanelText(plate, "Name", -MateWidth * .5f + 18f, top, 496f, 70f, 44, IvoryText, "", 1);
            states[slot] = PanelText(plate, "State", edge - 236f, top, 236f, 70f, 44, Slate, "", 1, TextAnchor.MiddleRight);
            PanelImage(plate, "Back", -99f, -34f, 526f, 34f, new Color(.24f, .07f, .07f, .95f), bar);
            fills[slot] = PanelImage(plate, "Fill", -99f, -34f, 526f, 34f, new Color(.86f, .27f, .3f), bar, true);
            values[slot] = PanelText(plate, "Value", edge - 170f, -3f, 170f, 62f, 38, IvoryText, "", 1, TextAnchor.MiddleRight);
            foreach (Transform part in plate.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 2;
            plateObject.SetActive(false);
            plates[slot] = plate;
        }
        Required(player, "partyPlates", plates);
        Required(player, "partyNames", names); Required(player, "partyStates", states);
        Required(player, "partyHealthFills", fills); Required(player, "partyHealthTexts", values);
    }

    // An image of the backpack panel, centred at (x, y) of its parent in millimetres, drawn over everything.
    private static Image PanelImage(Transform parent, string name, float x, float y, float width, float height, Color colour, Sprite sprite, bool filled = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height); rect.localScale = Vector3.one;
        Image image = go.GetComponent<Image>();
        if (filled)
        {
            // A bar that the runtime fills: it needs its sprite, or it falls back to a whole quad and ignores the fill.
            image.sprite = sprite != null ? sprite : BarSprite(); image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; image.fillAmount = 1f;
        }
        else if (sprite != null) { image.sprite = sprite; if (sprite.border.sqrMagnitude > 0f) image.type = Image.Type.Sliced; }
        image.color = colour; image.raycastTarget = false; image.material = hudMaterial;
        return image;
    }

    // A line of the backpack panel whose box runs from its left edge and top in millimetres. Like the HUD's lines, a
    // canvas of its own scaled so that every glyph is drawn at 32 px whatever its size, and set to its edges as the
    // HUD's are. As on the HUD, a box of one line is set in the middle of its height and a box of two from its top: a
    // box of exactly two lines set in the middle drew its second line below the panel. No outline, since it sits on
    // ink already. `lines` says how many lines the box is for; the box must be that many lines and a little more.
    // `anchor` sets a line of its own, as a number that is to end at the right edge of its box.
    private static Text PanelText(Transform parent, string name, float left, float top, float width, float height, int em, Color colour, string text, int lines, TextAnchor? anchor = null)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(parent, false);
        canvasObject.transform.localPosition = new Vector3(left + width * .5f, top - height * .5f, -3f);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        float stretch = 32f / em;
        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width * stretch, height * stretch); rect.localScale = Vector3.one * (em / 32f);
        GameObject textObject = new GameObject("ChineseText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        Text label = textObject.GetComponent<Text>(); label.font = font; label.fontSize = 32;
        label.material = hudMaterial; label.supportRichText = true; label.text = text; label.color = colour;
        label.alignment = anchor != null ? anchor.Value : lines > 1 ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
        label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate; label.raycastTarget = false;
        RectTransform tr = label.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(.5f * stretch, 1f * stretch); tr.offsetMax = new Vector3(-.5f * stretch, -1f * stretch);
        return label;
    }

    // ---------------------------------------------------------------- Enemy plates

    // The plate over an enemy, in units of 1 mm: 2.4 m wide for a regular and, at one and a half times that, 3.6 m for
    // a guardian, the same drawing at two sizes. One row: the name (or, while the enemy casts, the move it is making),
    // a life bar with its vital, a posture bar with its shield, and at the right end the posture's numbers, which
    // give way to a ring around the mark of what is coming and the seconds left while the enemy casts, stands broken,
    // or the last keeper charges. One line of 32 px text is 48 canvas units, so every text box is (48 × lines +
    // padding) × em / 32 tall, as the HUD's are. It turns about its upright to face the reader and keeps its built
    // size whatever the distance. Every line of text is a canvas nested in the plate it belongs to: a canvas of its
    // own beside the plate would be sorted against it by distance, and read from an angle the ink could cover it.
    // Built, it is tested against the world like any other object; within SLHEnemyView.PlateReach of the reader the
    // view draws it over trees and walls instead, so that no trunk stands between a fighter and what they are fighting.
    private const float PlateUnit = .001f;
    private static readonly Color PlateInk = new Color(.045f, .06f, .055f, .94f), LifeBack = new Color(.24f, .07f, .07f, .95f),
        PostureBack = new Color(.12f, .14f, .17f, .95f), CastBack = new Color(.2f, .12f, .05f, .92f);

    // The mark that stands for each attack shape, in the order of the shapes the ground shows.
    // The mark of a shape on the plate, by its place among the marks: 0 the broken core, 1 to 7 the guardian's
    // shapes, 8 the last keeper's charge, 9 to 13 the creatures' shapes.
    private static string Mark(int shape)
    {
        return shape == 1 ? "Line" : shape == 2 ? "Fan" : shape == 3 ? "Target" : shape == 4 ? "Ring" : shape == 5 ? "Cross" : shape == 6 ? "Ground" : shape == 7 ? "Feint"
            : shape == 9 ? "Thrust" : shape == 10 ? "Lanes" : shape == 11 ? "Order" : shape == 12 ? "Circle" : shape == 13 ? "Tail" : "Line";
    }

    private static void BuildEnemyPlate(SLHEnemyView view, int e)
    {
        bool guardian = e == 6;
        Sprite panel = SLHGeneratedIcons.Icon("Panel"), bar = SLHGeneratedIcons.Icon("Bar"), timer = SLHGeneratedIcons.Icon("Timer");
        // The plate hangs just over the model's head: high enough to clear a guardian's halo, low enough to stay in
        // view at arm's length in the narrow field of the desktop client. A guardian's hangs and is drawn in proportion
        // to its model, which stands a guardian's own size larger than a creature's (SLHEnemyView.GuardianScale).
        Transform plate = Group(view.transform, "EnemyPlate", new Vector3(0, guardian ? 4.6f * SLHEnemyView.GuardianScale : 2.6f, 0));
        plate.localScale = Vector3.one * PlateUnit * (guardian ? 1.5f * SLHEnemyView.GuardianScale : 1f);
        view.plate = plate;
        // A gold panel showing all round a smaller ink one: a plate with a thin gold outline.
        Transform face = PlateCanvas(plate, "Plate", 0f, 0f, 2400f, 280f);
        PlateImage(face, "Frame", panel, 0f, 0f, 2400f, 280f, GoldText);
        PlateImage(face, "Ink", panel, 0f, 0f, 2360f, 240f, PlateInk);
        // The spine is tinted by the view: slate for a regular, violet for an elite, gold for a guardian.
        view.spine = PlateImage(face, "Spine", bar, -1180f, 0f, 22f, 200f, Slate);
        // The name, or while the enemy casts, the move it is making: in the clear at the left.
        // A line's box is centred on the x it is given, from the top it is given: these are laid out by their centres.
        view.label = WorldText(face, "Name", -840f, 52f, 600f, 104f, 64, IvoryText, TextAnchor.MiddleLeft, null);
        // Life: the vital, a bar, and the numbers at the end of it.
        Transform health = new GameObject("HealthRow", typeof(RectTransform)).transform;
        health.SetParent(face, false); view.healthRow = health.gameObject;
        PlateImage(health, "Vital", SLHGeneratedIcons.Icon("Vital"), -490f, 0f, 90f, 90f, Danger);
        PlateImage(health, "Back", bar, -100f, 0f, 660f, 56f, LifeBack);
        view.healthFill = PlateImage(health, "Fill", bar, -100f, 0f, 660f, 56f, Danger, true);
        view.healthText = WorldText(health, "Value", 390f, 44f, 280f, 88f, 48, IvoryText, TextAnchor.MiddleLeft, null);
        // Posture: the shield and a thinner bar, which the view turns gold as it gives way, then its numbers.
        Transform posture = new GameObject("PostureRow", typeof(RectTransform)).transform;
        posture.SetParent(face, false); view.postureRow = posture.gameObject;
        PlateImage(posture, "Posture", SLHGeneratedIcons.Icon("Posture"), 580f, 0f, 70f, 70f, Slate);
        PlateImage(posture, "Back", bar, 790f, 0f, 340f, 30f, PostureBack);
        view.postureFill = PlateImage(posture, "Fill", bar, 790f, 0f, 340f, 30f, Slate, true);
        view.postureText = WorldText(posture, "Value", 1080f, 38f, 200f, 76f, 40, Slate, TextAnchor.MiddleLeft, null);
        // The cast's place, over the posture's numbers: while the enemy casts, stands broken or charges, a ring that
        // runs out around the mark of what is coming, and the seconds left. Hidden the rest of the time.
        Transform status = PlateCanvas(plate, "Status", 0f, 0f, 2400f, 280f); view.statusRow = status.gameObject;
        PlateImage(status, "TimerBack", timer, 1010f, 0f, 150f, 150f, CastBack);
        view.castFill = PlateImage(status, "Timer", timer, 1010f, 0f, 150f, 150f, Ember, true, true);
        for (int i = 0; i < view.castIcons.Length; i++)
        {
            string mark = i == 0 ? "Break" : i == 8 ? "Burst" : Mark(i);
            GameObject icon = PlateImage(status, "Mark_" + mark, SLHGeneratedIcons.Icon(mark), 1010f, 0f, 96f, 96f, Ember).gameObject;
            icon.SetActive(false); view.castIcons[i] = icon;
        }
        view.tellTime = WorldText(status, "Time", 1142f, 38f, 95f, 76f, 40, IvoryText, TextAnchor.MiddleLeft, null);
        status.gameObject.SetActive(false);
        foreach (Transform part in plate.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 2;
        // Every drawing of the plate, for the view to draw over the world near the reader and in it far off.
        view.plateGraphics = plate.GetComponentsInChildren<Graphic>(true);
        view.overMaterial = InterfaceMaterial();
    }

    // A world-space canvas of the given size, centred at (x, y) of its parent.
    private static Transform PlateCanvas(Transform parent, string name, float x, float y, float width, float height)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(parent, false);
        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height); rect.localScale = Vector3.one;
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
        return rect;
    }

    // A mark, a bar or a panel of an enemy plate, drawn like the world around it. A panel is sliced, a bar is stretched
    // whole; `radial` makes a filled image run out clockwise from the top instead of from the right, for a ring that
    // shows time.
    private static Image PlateImage(Transform parent, string name, Sprite sprite, float x, float y, float width, float height, Color colour, bool filled = false, bool radial = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height); rect.localScale = Vector3.one;
        Image image = go.GetComponent<Image>(); image.sprite = sprite; image.color = colour; image.raycastTarget = false;
        if (filled)
        {
            image.type = Image.Type.Filled; image.fillAmount = 1f;
            image.fillMethod = radial ? Image.FillMethod.Radial360 : Image.FillMethod.Horizontal;
            if (radial) image.fillOrigin = (int)Image.Origin360.Top;
        }
        else if (sprite.border.sqrMagnitude > 0f) image.type = Image.Type.Sliced;
        return image;
    }

    private static Material glowParticle()
    {
        return SLHGeneratedArt.Particles("SkillBurst_Additive", new Color(1f, .8f, .3f), "LightPool");
    }

    // One merged, vertex-coloured mesh per weapon. The grip sits at the origin and the weapon points along +Z.
    private static Transform WeaponModel(Transform parent, string name, int w, float scale, Material skin)
    {
        Transform root = Group(parent, name);
        root.localScale = Vector3.one * scale;
        Skinned(Group(root, "Mesh"), Stored("Weapon_" + w, w, false, -1, -1), skin);
        return root;
    }

    private static void Skinned(Transform face, Mesh mesh, Material skin)
    {
        face.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = face.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = skin;
        renderer.shadowCastingMode = ShadowCastingMode.On; renderer.receiveShadows = true;
    }

    // Weapons and bones are built once per generation and stored as shared meshes.
    // `subject` is the weapon index for weapons and the chapter for enemies and their kits.
    private static Mesh Stored(string name, int subject, bool boss, int bone, int kit)
    {
        Mesh mesh;
        if (ActorMeshes.TryGetValue(name, out mesh)) return mesh;
        SLHGeneratedArt.MeshBuilderClass builder = SLHGeneratedArt.Builder();
        builder.Actor();
        string folder = SLHGeneratedArt.WeaponFolder;
        if (kit >= 0) { SLHActorArt.BuildKit(builder, subject, kit); folder = SLHGeneratedArt.ActorFolder; }
        else if (bone < 0) { if (subject < 0) SLHActorArt.BuildShield(builder); else SLHActorArt.BuildWeapon(builder, subject); }
        else { SLHActorArt.BuildBone(builder, subject, boss, bone); folder = SLHGeneratedArt.ActorFolder; }
        mesh = SLHGeneratedArt.StoreMesh(builder, folder, name);
        ActorMeshes.Add(name, mesh);
        return mesh;
    }

    // A bone of a species, built once per generation and stored as a shared mesh.
    private static Mesh StoredSpecies(string name, int species, int bone)
    {
        Mesh mesh;
        if (ActorMeshes.TryGetValue(name, out mesh)) return mesh;
        SLHGeneratedArt.MeshBuilderClass builder = SLHGeneratedArt.Builder();
        builder.Actor();
        SLHActorArt.BuildSpeciesBone(builder, species, bone);
        mesh = SLHGeneratedArt.StoreMesh(builder, SLHGeneratedArt.ActorFolder, name);
        ActorMeshes.Add(name, mesh);
        return mesh;
    }

    private static void BuildEnemyPool()
    {
        SLHEnemyView[] views = new SLHEnemyView[7];
        const int bones = 8;
        int slots = 35 * bones;
        for (int e = 0; e < 7; e++)
        {
            Transform root = Group(persistent.transform, "EnemyView_" + e, e == 6 ? new Vector3(0, -30, 0) : new Vector3(e * 2, -30, 0));
            SLHEnemyView view = Proxy<SLHEnemyView>(root.gameObject); view.game = game; view.enemyIndex = e; views[e] = view;
            // One material per enemy: its tint and emission are the only things the view changes for state.
            Material skin = SLHGeneratedArt.Actor("EnemySkin_" + e, 1.5f);
            Required(view, "skin", skin);
            Transform visuals = Group(root, "ActorVisuals"); view.model = visuals.gameObject;
            GameObject[] models = new GameObject[35]; Transform[] limbs = new Transform[slots];
            Vector3[] rest = new Vector3[slots]; Quaternion[] turn = new Quaternion[slots];
            int[] gait = new int[35]; GameObject[] kits = new GameObject[84];
            // Every species of every chapter, four to a chapter: the species' own number less four is its model's place.
            for (int species = 4; species <= 31; species++)
            {
                if (species >= 28 && species <= 30) continue;
                int index = species - 4, c = species / 4;
                Transform model = Group(visuals, "Species_C" + c + "_" + (species % 4));
                models[index] = model.gameObject; gait[index] = SLHActorArt.SpeciesGait(species);
                for (int bone = 0; bone < bones; bone++)
                {
                    if (!SLHActorArt.SpeciesUsed(species, bone)) continue;
                    Transform limb = Group(model, SLHActorArt.BoneNames[bone], SLHActorArt.SpeciesPivot(species, bone));
                    Skinned(limb, StoredSpecies(SLHActorArt.SpeciesBoneMesh(species, bone), species, bone), skin);
                    int slot = index * bones + bone;
                    limbs[slot] = limb; rest[slot] = limb.localPosition; turn[slot] = limb.localRotation;
                    // The part the species carries: a shield on the left arm, a focus on the right, a crest on the head.
                    int kit = SLHActorArt.SpeciesKit(species);
                    int kind = bone == SLHActorArt.ArmL ? SLHActorArt.Shield : bone == SLHActorArt.ArmR ? SLHActorArt.Caster : bone == SLHActorArt.Head ? SLHActorArt.Crest : -1;
                    if (kind < 0 || kit != kind) continue;
                    Transform part = Group(limb, "Kit_" + kind, SLHActorArt.KitMount(c, kind));
                    if (kind == SLHActorArt.Shield) part.localRotation = Quaternion.Euler(90f, 0, 0);
                    Skinned(part, Stored(SLHActorArt.KitMesh(c, kind), c, false, 0, kind), skin);
                    kits[index * 3 + kind] = part.gameObject;
                }
                model.gameObject.SetActive(false);
            }
            // The seven guardians after them.
            for (int c = 1; c <= 7; c++)
            {
                int index = 28 + c - 1;
                Transform model = Group(visuals, "Boss_C" + c);
                models[index] = model.gameObject; gait[index] = SLHActorArt.Gait(c, true);
                for (int bone = 0; bone < bones; bone++)
                {
                    if (!SLHActorArt.Used(c, true, bone)) continue;
                    Transform limb = Group(model, SLHActorArt.BoneNames[bone], SLHActorArt.Pivot(c, true, bone));
                    Skinned(limb, Stored(SLHActorArt.BoneMesh(c, true, bone), c, true, bone, -1), skin);
                    int slot = index * bones + bone;
                    limbs[slot] = limb; rest[slot] = limb.localPosition; turn[slot] = limb.localRotation;
                }
                model.gameObject.SetActive(false);
            }
            Required(view, "chapterModels", models); Required(view, "limbs", limbs); Required(view, "limbRest", rest);
            Required(view, "limbTurn", turn); Required(view, "limbGait", gait); Required(view, "kits", kits);
            view.solidMarker = Part(visuals, "TrueSolidFootprint", "Ring", new Vector3(0, .045f, 0), new Vector3(e == 6 ? 2.8f * SLHEnemyView.GuardianScale : 1.5f, .2f, e == 6 ? 2.8f * SLHEnemyView.GuardianScale : 1.5f), gold);
            view.brokenMarker = Part(visuals, "FalseBrokenFootprint", "BrokenRing", new Vector3(0, .05f, 0), new Vector3(e == 6 ? 2.8f * SLHEnemyView.GuardianScale : 1.5f, .2f, e == 6 ? 2.8f * SLHEnemyView.GuardianScale : 1.5f), white);
            // What may be clicked and struck: a capsule over the body, as tall and as wide as the model it stands for, a
            // guardian's grown with its model (SLHEnemyView.GuardianScale).
            CapsuleCollider target = root.gameObject.AddComponent<CapsuleCollider>(); target.center = Vector3.up * (e == 6 ? 1.3f * SLHEnemyView.GuardianScale : .9f);
            target.height = e == 6 ? 2.6f * SLHEnemyView.GuardianScale : 1.8f; target.radius = e == 6 ? .8f * SLHEnemyView.GuardianScale : .4f; target.isTrigger = true;
            Transform telegraph = Group(persistent.transform, "Telegraph_" + e); view.telegraph = telegraph;
            view.telegraphLine = Box(telegraph, "Line_MinusHalfTo14", new Vector3(0, 0, 6.75f), new Vector3(2.7f, .035f, 14.5f), warning, false);
            view.telegraphFan = Part(telegraph, "Fan_Radius7_120deg", "Fan", Vector3.zero, new Vector3(7, .035f, 7), warning);
            view.telegraphCircle = Part(telegraph, "Circle_AimedRadius2_5", "Column", Vector3.zero, new Vector3(5, .045f, 5), warning);
            // InHazard shape4: r4..6.2, forward dot>=.55 is safe. acos(.55)=56.63299deg.
            view.telegraphRing = Part(telegraph, "Ring_R4To6_2_ForwardGap", "HazardRing", Vector3.zero, Vector3.one, warning, false, new Vector3(0, 56.633f, 0));
            Transform cross = Group(telegraph, "Cross_Length16_Width2_2");
            Box(cross, "CrossX", Vector3.zero, new Vector3(16, .035f, 2.2f), warning, false);
            Box(cross, "CrossZ", Vector3.zero, new Vector3(2.2f, .035f, 16), warning, false); view.telegraphCross = cross.gameObject;
            // The creatures' lanes: three strips, each a unit block stretched at run time to the volley's length, with a
            // material of its own so that one may be lit while the others wait.
            Transform lanes = Group(telegraph, "Lanes");
            for (int l = 0; l < 3; l++)
                Box(lanes, "Lane" + l, new Vector3((l - 1) * 3.2f, 0f, 0f), new Vector3(2.4f, .035f, 1f), SLHGeneratedArt.Material("TelegraphLane" + l, new Color(1f, .34f, .08f), .4f), false);
            view.telegraphLanes = lanes.gameObject; lanes.gameObject.SetActive(false);
            // A storm orb's shell: a flat ring as far as its reach, six metres out.
            view.auraRing = Part(visuals, "AuraRing", "Ring", new Vector3(0, .05f, 0), new Vector3(12, .2f, 12), SLHGeneratedArt.Material("OrbShell", new Color(.6f, .86f, 1f), 1.4f));
            view.auraRing.SetActive(false);
            // A shot of an enemy's flies as a shot (SLHCombatFX.LooseShot) with its own plain body in flight (strikeShot);
            // the line that was drawn from it to its mark for a moment is gone.
            // The name, the life bar and the posture bar float above the model on a plate that turns to the reader.
            BuildEnemyPlate(view, e);
            // What its attack looks like when it lands, and what it sounds like.
            BuildEnemyStrike(view, Sounds());
            SetLayer(root, 2); SetLayer(telegraph, 2); telegraph.gameObject.SetActive(false); visuals.gameObject.SetActive(false);
        }
        game.enemyViews = views;
    }

    private static LineRenderer MakeTrail(Transform parent, string name, Material material, float width)
    {
        LineRenderer line = Group(parent, name).gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial = material; line.positionCount = 2; line.startWidth = width; line.endWidth = width * .5f;
        line.useWorldSpace = true; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
        line.enabled = false; return line;
    }
    private static void SetLayer(Transform root, int layer)
    { foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
}
#endif
