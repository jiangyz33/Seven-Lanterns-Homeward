#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Procedural decoration: atmosphere palettes, instanced foliage and props, lanterns, gates, rails,
// merged terrain and grass, particles. Everything here is visual only. The central walking cross of
// every room, every station approach and every doorway stays clear of solid props.
public static partial class SevenLanternsWorldBuilder
{
    // Atmosphere palettes; index 0 is the camp and 1..7 are the chapters.
    internal static readonly Color[] MoodTop =
    {
        new Color(.06f, .11f, .25f), new Color(.03f, .09f, .13f), new Color(.17f, .19f, .38f), new Color(.01f, .05f, .13f),
        new Color(.09f, .04f, .05f), new Color(.05f, .05f, .16f), new Color(.04f, .06f, .12f), new Color(.15f, .23f, .42f)
    };
    internal static readonly Color[] MoodHorizon =
    {
        new Color(.98f, .66f, .38f), new Color(.60f, .64f, .36f), new Color(1f, .55f, .25f), new Color(.12f, .52f, .66f),
        new Color(.94f, .33f, .11f), new Color(.50f, .42f, .74f), new Color(.30f, .38f, .52f), new Color(1f, .82f, .50f)
    };
    internal static readonly Color[] MoodBottom =
    {
        new Color(.07f, .08f, .10f), new Color(.03f, .06f, .05f), new Color(.20f, .12f, .08f), new Color(.01f, .04f, .09f),
        new Color(.06f, .03f, .03f), new Color(.04f, .04f, .09f), new Color(.04f, .05f, .08f), new Color(.16f, .13f, .10f)
    };
    internal static readonly Color[] MoodRidgeNear =
    {
        new Color(.05f, .07f, .11f), new Color(.02f, .05f, .05f), new Color(.32f, .16f, .12f), new Color(.01f, .10f, .16f),
        new Color(.10f, .04f, .04f), new Color(.08f, .07f, .16f), new Color(.04f, .05f, .09f), new Color(.22f, .18f, .16f)
    };
    internal static readonly Color[] MoodRidgeFar =
    {
        new Color(.14f, .17f, .25f), new Color(.06f, .13f, .10f), new Color(.55f, .30f, .22f), new Color(.03f, .20f, .28f),
        new Color(.26f, .10f, .07f), new Color(.18f, .16f, .30f), new Color(.10f, .12f, .18f), new Color(.42f, .34f, .28f)
    };
    internal static readonly Color[] MoodFog =
    {
        new Color(.42f, .44f, .52f), new Color(.18f, .33f, .27f), new Color(.72f, .46f, .32f), new Color(.05f, .25f, .35f),
        new Color(.36f, .14f, .09f), new Color(.26f, .24f, .40f), new Color(.22f, .27f, .36f), new Color(.72f, .62f, .52f)
    };
    internal static readonly Color[] MoodAmbientSky =
    {
        new Color(.36f, .42f, .56f), new Color(.27f, .44f, .38f), new Color(.60f, .44f, .40f), new Color(.14f, .36f, .46f),
        new Color(.42f, .22f, .18f), new Color(.34f, .32f, .52f), new Color(.30f, .34f, .46f), new Color(.56f, .54f, .60f)
    };
    internal static readonly Color[] MoodAmbientGround =
    {
        new Color(.18f, .17f, .18f), new Color(.08f, .14f, .10f), new Color(.26f, .16f, .12f), new Color(.02f, .08f, .12f),
        new Color(.10f, .05f, .04f), new Color(.10f, .09f, .15f), new Color(.08f, .09f, .12f), new Color(.22f, .19f, .16f)
    };
    internal static readonly Color[] MoodSun =
    {
        new Color(1f, .86f, .68f), new Color(1f, .92f, .66f), new Color(1f, .72f, .46f), new Color(.55f, .88f, 1f),
        new Color(1f, .62f, .34f), new Color(.80f, .82f, 1f), new Color(.78f, .86f, 1f), new Color(1f, .92f, .74f)
    };
    internal static readonly float[] MoodSunIntensity = { 1.25f, .95f, 1.45f, .8f, 1f, 1f, .9f, 1.35f };
    internal static readonly float[] MoodFogDensity = { .0038f, .008f, .006f, .009f, .0075f, .0055f, .0075f, .0038f };

    private static Material detail, poolWarm, poolFire, poolCool, poolGold, poolTide, mossSkin, mote, mirror, tideWater, campWater, hudGlass, lanternHalo;
    private static Light sun;

    // Grass and moss requests for the region being built, all in region-local coordinates.
    private static readonly List<Vector3> grassAt = new List<Vector3>();
    private static readonly List<Vector3> grassLook = new List<Vector3>();
    private static readonly List<Color> grassTint = new List<Color>();
    private static readonly List<Vector3> mossAt = new List<Vector3>();
    private static readonly List<Vector3> mossLook = new List<Vector3>();
    private static readonly List<Color> mossTint = new List<Color>();

    private static Material FloorFor(int chapter)
    {
        Color tone, grout;
        switch (chapter)
        {
            case 2: tone = new Color(.76f, .54f, .35f); grout = new Color(.48f, .31f, .20f); break;
            case 3: tone = new Color(.28f, .44f, .50f); grout = new Color(.13f, .22f, .28f); break;
            case 4: tone = new Color(.33f, .28f, .27f); grout = new Color(.17f, .14f, .13f); break;
            case 5: tone = new Color(.48f, .48f, .59f); grout = new Color(.29f, .29f, .39f); break;
            case 6: tone = new Color(.39f, .43f, .51f); grout = new Color(.22f, .25f, .31f); break;
            case 7: tone = new Color(.72f, .66f, .54f); grout = new Color(.47f, .41f, .32f); break;
            default: tone = new Color(.45f, .53f, .43f); grout = new Color(.26f, .32f, .25f); break;
        }
        Material floor = SLHGeneratedArt.FloorMaterial(chapter, tone, grout);
        floorSides[floor] = SLHGeneratedArt.FloorSideMaterial(chapter, tone, grout);
        return floor;
    }

    // The slab under a floor's surface: the flat colour of the joints between the tiles, never the tiles themselves.
    private static readonly Dictionary<Material, Material> floorSides = new Dictionary<Material, Material>();
    private static Material FloorSide(Material floor)
    {
        Material side;
        return floor != null && floorSides.TryGetValue(floor, out side) ? side : floor;
    }

    private static void PrepareDecorMaterials()
    {
        detail = SLHGeneratedArt.DetailMaterial();
        // One additive material per light family: instances of a family share a single draw call. These were set on the
        // day no pool could be seen at all (the quad had no texture coordinates, 2026-12-19 to 2026-12-27) and are
        // set now to what the photographs show: a lamp's pool a warm breath, not a fire.
        poolWarm = SLHGeneratedArt.Overlay("GroundLight_Additive", SLHGeneratedArt.AdditiveShaderName, new Color(.46f, .3f, .12f), "LightPool");
        poolFire = SLHGeneratedArt.Overlay("GroundLight_Fire", SLHGeneratedArt.AdditiveShaderName, new Color(.62f, .27f, .07f), "LightPool");
        poolCool = SLHGeneratedArt.Overlay("GroundLight_Cool", SLHGeneratedArt.AdditiveShaderName, new Color(.20f, .34f, .60f), "LightPool");
        poolGold = SLHGeneratedArt.Overlay("GroundLight_Gold", SLHGeneratedArt.AdditiveShaderName, new Color(.72f, .56f, .24f), "LightPool");
        poolTide = SLHGeneratedArt.Overlay("GroundLight_Tide", SLHGeneratedArt.AdditiveShaderName, new Color(.16f, .52f, .60f), "LightPool");
        mossSkin = SLHGeneratedArt.Overlay("MossPatch_Soft", SLHGeneratedArt.SoftShaderName, Color.white, "LightPool");
        mote = SLHGeneratedArt.Particles("Motes_Additive", Color.white, "LightPool");
        mirror = SLHGeneratedArt.Material("MirrorPanel", new Color(.64f, .68f, .84f), 0f, .82f, .96f);
        tideWater = SLHGeneratedArt.Water("Tide", new Color(.12f, .52f, .62f, .72f), new Color(.02f, .14f, .24f));
        campWater = SLHGeneratedArt.Water("Camp", new Color(.13f, .56f, .64f, .7f), new Color(.03f, .18f, .26f));
        hudGlass = SLHGeneratedArt.Glass("HudGlass", new Color(.03f, .08f, .09f), .62f);
        // The light of every lamp box: a soft halo that turns to the eye and breathes a little, one material for them all.
        lanternHalo = SLHGeneratedArt.Halo("LanternHalo", new Color(1f, .68f, .32f, .8f));
    }

    private static float Roll(System.Random rng, float min, float max) { return min + (float)rng.NextDouble() * (max - min); }

    // An invisible capsule so solid props block movement without adding draw calls.
    private static void Blocker(Transform parent, Vector3 position, float radius, float height)
    {
        CapsuleCollider capsule = Group(parent, "DecorCollider_" + serial++, position).gameObject.AddComponent<CapsuleCollider>();
        capsule.center = Vector3.up * height * .5f;
        capsule.height = height;
        capsule.radius = radius;
    }

    private static void ColliderBox(Transform parent, Vector3 centre, Vector3 size, Vector3 angles = default(Vector3))
    {
        GameObject block = Group(parent, "RailCollider_" + serial++, centre).gameObject;
        block.transform.localEulerAngles = angles;
        block.AddComponent<BoxCollider>().size = size;
    }

    private static Transform Prop(Transform parent, string mesh, Vector3 position, Vector3 angles, Vector3 scale, Material material = null)
    {
        return SLHGeneratedArt.Prop(parent, mesh, position, angles, scale, material ?? detail);
    }

    private static void LanternPost(Transform parent, Vector3 position, float yaw, float scale = 1f)
    {
        Vector3 angles = Vector3.up * yaw;
        Prop(parent, "LanternPost", position, angles, Vector3.one * scale);
        // The pool of light on the ground lies a finger's width above it: in the floor's own plane it would shimmer.
        Vector3 lamp = position + Quaternion.Euler(angles) * new Vector3(.56f * scale, 0f, 0f) + Vector3.up * .04f;
        SLHGeneratedArt.Prop(parent, "PoolQuad", lamp, Vector3.zero, new Vector3(7.2f * scale, 1f, 7.2f * scale), poolWarm, false);
        // The light of the lamp itself, a soft halo about the paper box. The lamps of a world about lanterns were white
        // boxes with nothing about them (2026-12-26).
        SLHGeneratedArt.Prop(parent, "HaloQuad", position + Quaternion.Euler(angles) * new Vector3(.56f * scale, 2.22f * scale, 0f), Vector3.zero,
            Vector3.one * 2.6f * scale, lanternHalo, false);
    }

    private static void Gate(Transform parent, Vector3 position, float yaw, int chapter)
    {
        Prop(parent, "Torii_C" + chapter, position, Vector3.up * yaw, Vector3.one);
        Vector3 side = Quaternion.Euler(0, yaw, 0) * Vector3.right * 3.3f;
        Blocker(parent, position - side, .3f, 4.2f);
        Blocker(parent, position + side, .3f, 4.2f);
    }

    private static void Banner(Transform parent, Vector3 position, float yaw, int chapter)
    {
        Prop(parent, "Banner_C" + chapter, position, Vector3.up * yaw, Vector3.one);
    }

    private static void Brazier(Transform parent, Vector3 position, float scale = 1f)
    {
        Prop(parent, "Brazier", position, Vector3.zero, Vector3.one * scale);
        SLHGeneratedArt.Prop(parent, "PoolQuad", position + Vector3.up * .04f, Vector3.zero, new Vector3(6.4f * scale, 1f, 6.4f * scale), poolFire, false);
        Blocker(parent, position, .52f * scale, .95f * scale);
        Embers(parent, position + Vector3.up * .9f * scale, scale);
    }

    // Parapet with a brass cap and lamp-topped posts along a straight run. The run may slope; it then follows the slope.
    private static void Parapet(Transform parent, Vector3 start, Vector3 end, float thickness)
    {
        Vector3 delta = end - start;
        float length = Mathf.Round(delta.magnitude * 10f) / 10f;
        if (length < .3f) return;
        string mesh = "Parapet_" + Mathf.RoundToInt(thickness * 100f) + "_" + Mathf.RoundToInt(length * 10f);
        Prop(parent, mesh, (start + end) * .5f, Quaternion.LookRotation(delta.normalized).eulerAngles, Vector3.one);
    }

    // Floating particles: fireflies, dust, bubbles, embers or sparks depending on the region.
    private static void Motes(Transform parent, Vector3 centre, Vector3 box, Color color, float rate, float size, float rise)
    {
        ParticleSystem system = Group(parent, "Motes_" + serial++, centre).gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = system.main;
        main.loop = true; main.duration = 12f; main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.05f, .3f); main.startSize = new ParticleSystem.MinMaxCurve(size * .6f, size);
        main.maxParticles = Mathf.CeilToInt(rate * 11f); main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(color.r, color.g, color.b, 1f));
        ParticleSystem.EmissionModule emission = system.emission; emission.rateOverTime = rate;
        ParticleSystem.ShapeModule shape = system.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
        ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime; velocity.enabled = true;
        // All three axes must use the same curve mode, or Unity logs a warning every frame.
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(rise * .4f, rise);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        ParticleSystem.NoiseModule noise = system.noise; noise.enabled = true; noise.strength = .35f; noise.frequency = .45f; noise.scrollSpeed = .25f;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(1f, .75f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime; fade.enabled = true; fade.color = new ParticleSystem.MinMaxGradient(gradient);
        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mote; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    private static void Embers(Transform parent, Vector3 position, float scale)
    {
        ParticleSystem system = Group(parent, "Embers_" + serial++, position).gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = system.main;
        main.loop = true; main.duration = 3f; main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 1.5f); main.startSize = new ParticleSystem.MinMaxCurve(.05f * scale, .12f * scale);
        main.maxParticles = 80; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 1f));
        main.gravityModifier = -.25f;
        ParticleSystem.EmissionModule emission = system.emission; emission.rateOverTime = 26f * scale;
        ParticleSystem.ShapeModule shape = system.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 22f; shape.radius = .22f * scale;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(new Color(1f, .85f, .4f), 0f), new GradientColorKey(new Color(1f, .35f, .08f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .5f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime; fade.enabled = true; fade.color = new ParticleSystem.MinMaxGradient(gradient);
        ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime; shrink.enabled = true; shrink.size = new ParticleSystem.MinMaxCurve(1f, .2f);
        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mote; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
    }

    private static void RegionMotes(Transform parent, int chapter, Vector3 centre, Vector3 box, float area)
    {
        Color color; float size = .07f, rise = .12f;
        switch (chapter)
        {
            case 2: color = new Color(.75f, .52f, .3f); size = .045f; rise = .32f; break;
            case 3: color = new Color(.5f, .92f, 1f); size = .06f; rise = .42f; break;
            case 4: color = new Color(1f, .45f, .12f); size = .05f; rise = .5f; break;
            case 5: color = new Color(.82f, .78f, 1f); size = .06f; break;
            case 6: color = new Color(.6f, .8f, 1f); size = .045f; break;
            case 7: color = new Color(1f, .86f, .5f); size = .07f; break;
            default: color = new Color(1f, .84f, .38f); size = .075f; break;
        }
        Motes(parent, centre, box, color * 2.2f, 26f * area, size, rise);
    }

    // ---------------------------------------------------------------- vegetation vocabulary

    // The region's tall plant: round trees and pines in the forest, snags and dry trees in the canyon,
    // kelp and reef boulders in the tide halls. Blocks movement only where players can walk.
    private static void Woodland(Transform parent, int chapter, Vector3 position, System.Random rng, float size, bool solid)
    {
        string mesh;
        float pick = Roll(rng, 0f, 1f);
        if (chapter == 2) mesh = pick < .45f ? "Snag_C2_" + (rng.Next(2) == 0 ? "A" : "B") : pick < .72f ? "Tree_C2_" + "ABC"[rng.Next(3)] : "Pine_C2_A";
        else if (chapter == 3) mesh = pick < .55f ? "Tree_C3_" + "ABC"[rng.Next(3)] : pick < .8f ? "Kelp_C3_" + (rng.Next(2) == 0 ? "A" : "B") : "Rock_C3_B";
        else if (chapter == 4) mesh = pick < .45f ? "Snag_C4_A" : "Tree_C4_" + "ABC"[rng.Next(3)];
        else mesh = pick < .22f ? "Pine_C" + chapter + "_" + (rng.Next(2) == 0 ? "A" : "B") : "Tree_C" + chapter + "_" + "ABC"[rng.Next(3)];
        bool boulder = mesh.StartsWith("Rock", StringComparison.Ordinal);
        float trunk = boulder ? .9f * size : .45f * size;
        Prop(parent, mesh, position, Vector3.up * Roll(rng, 0f, 360f), Vector3.one * size);
        if (solid) Blocker(parent, position, trunk, boulder ? 1.2f * size : 3.2f * size);
    }

    // Low plants: bushes, ferns, reeds, coral and shells. Soft, so players can step through them.
    private static void Shrub(Transform parent, int chapter, Vector3 position, System.Random rng, float size)
    {
        string mesh;
        float pick = Roll(rng, 0f, 1f);
        if (chapter == 2) mesh = pick < .4f ? "Bush_C2_" + (rng.Next(2) == 0 ? "A" : "B") : pick < .7f ? "Reed_C2_A" : "Rock_C2_" + "CD"[rng.Next(2)];
        else if (chapter == 3) mesh = pick < .3f ? "Coral_C3_" + (rng.Next(2) == 0 ? "A" : "B") : pick < .55f ? "Kelp_C3_A" : pick < .8f ? "Fern_C3" : "Shell";
        else if (chapter == 4) mesh = pick < .5f ? "Bush_C4_A" : pick < .75f ? "Rock_C4_C" : "Reed_C4_A";
        else if (chapter == 5) mesh = pick < .5f ? "Bush_C5_A" : "Fern_C5";
        else if (chapter == 6) mesh = pick < .5f ? "Bush_C6_A" : pick < .8f ? "Fern_C6" : "Rock_C6_C";
        else if (chapter == 7) mesh = pick < .4f ? "Bush_C7_A" : pick < .7f ? "Flower_C7_" + (rng.Next(2) == 0 ? "A" : "B") : "Fern_C7";
        else mesh = pick < .34f ? "Bush_C" + chapter + "_" + (rng.Next(2) == 0 ? "A" : "B") : pick < .62f ? "Fern_C" + chapter
            : pick < .9f ? "Flower_C" + chapter + "_" + (rng.Next(2) == 0 ? "A" : "B") : "Mushroom";
        Prop(parent, mesh, position, Vector3.up * Roll(rng, 0f, 360f), Vector3.one * size);
    }

    private static void GrassCard(Vector3 ground, float yaw, float width, float height, Color tint)
    {
        grassAt.Add(ground);
        grassLook.Add(new Vector3(yaw, width, height));
        grassTint.Add(tint);
    }

    private static void MossPatch(Vector3 ground, float radius, Color tint)
    {
        mossAt.Add(ground);
        mossLook.Add(new Vector3(radius, 0f, 0f));
        mossTint.Add(tint);
    }

    // ---------------------------------------------------------------- rooms

    // One decoration set for a room: a hero prop and planting in each corner, grass along the walls, lanterns and gates.
    private static void DressRoom(Transform room, int chapter, int index, float width, float depth, bool[,] doors)
    {
        System.Random rng = new System.Random(chapter * 977 + index * 131 + 17);
        float hx = width * .5f, hz = depth * .5f;
        bool arena = index == 7;
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 corner = new Vector3(sx * (hx - 2.7f), 0, sz * (hz - 2.7f));
                Hero(room, chapter, corner, rng, arena ? 1.3f : 1f);
                PlantCorner(room, chapter, sx, sz, hx, hz, arena ? 1.55f : 1f, rng, arena);
            }
        for (int side = 0; side < 4; side++)
        {
            bool xAxis = side < 2;
            float sign = side == 0 || side == 2 ? 1f : -1f;
            Vector3 wall = xAxis ? new Vector3(sign * (hx - .95f), 0, 0) : new Vector3(0, 0, sign * (hz - .95f));
            float yaw = xAxis ? 90f : 0f;
            if (!doors[index, side])
            {
                Banner(room, wall + Vector3.up * 4.1f, yaw, chapter);
                continue;
            }
            Gate(room, xAxis ? new Vector3(sign * (hx - .15f), 0, 0) : new Vector3(0, 0, sign * (hz - .15f)), yaw, chapter);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 post = wall + (xAxis ? new Vector3(0, 0, s * 4.6f) : new Vector3(s * 4.6f, 0, 0));
                float arm = xAxis ? (s > 0 ? 180f : 0f) : (s > 0 ? -90f : 90f);
                LanternPost(room, post, arm);
                Blocker(room, post, .28f, 2.6f);
            }
        }
        RegionMotes(room, chapter, Vector3.up * 3.2f, new Vector3(width - 3f, 6f, depth - 3f), width * depth * .0016f);
    }

    // Planting for the quadrant between two walls. Everything solid keeps `reach` metres from the walking cross.
    private static void PlantCorner(Transform room, int chapter, int sx, int sz, float hx, float hz, float reach, System.Random rng, bool arena)
    {
        SLHGeneratedArt.Foliage greens = SLHGeneratedArt.Greens(chapter);
        float inner = 4.9f * reach, ax = hx - .6f, az = hz - .6f;
        List<Vector3> taken = new List<Vector3>();
        taken.Add(new Vector3(sx * (hx - 2.7f), 0, sz * (hz - 2.7f)));
        // Corner lamps of every room and the hanging title of regular rooms must stay readable.
        if (sz < 0) taken.Add(new Vector3(sx * (hx - 1.3f), 0, -hz + 1.3f));
        if (!arena && sx < 0 && sz < 0) taken.Add(new Vector3(-hx + 4.2f, 0, -hz + 2.3f));
        // Only the corner hero is a full tree: extra trees inside a room put canopy between a player's eye and
        // an enemy across the room. The woods outside the rails carry the forest instead.
        int trees = 0;
        for (int placed = 0, tries = 0; placed < trees && tries < 60; tries++)
        {
            Vector3 p = new Vector3(sx * Roll(rng, inner + .9f, ax), 0, sz * Roll(rng, inner + .9f, az));
            bool clear = true;
            foreach (Vector3 t in taken) if (Vector3.Distance(p, t) < 2.5f) clear = false;
            if (!clear) continue;
            taken.Add(p);
            Woodland(room, chapter, p, rng, Roll(rng, .68f, .92f), true);
            placed++;
        }
        int shrubs = arena ? 5 : 3, rocks = arena ? 4 : 2, ferns = arena ? 5 : 3, flowers = arena ? 7 : 5;
        for (int i = 0; i < shrubs; i++)
            Shrub(room, chapter, new Vector3(sx * Roll(rng, inner + .4f, ax), 0, sz * Roll(rng, inner + .4f, az)), rng, Roll(rng, .45f, .75f));
        for (int i = 0; i < ferns; i++)
            Prop(room, "Fern_C" + chapter, new Vector3(sx * Roll(rng, inner + .3f, ax), 0, sz * Roll(rng, inner + .3f, az)), Vector3.up * Roll(rng, 0f, 360f), Vector3.one * Roll(rng, .7f, 1.1f));
        for (int i = 0; i < rocks; i++)
            Prop(room, "Rock_C" + chapter + "_" + "CD"[rng.Next(2)], new Vector3(sx * Roll(rng, inner + .3f, ax), 0, sz * Roll(rng, inner + .3f, az)),
                Vector3.up * Roll(rng, 0f, 360f), new Vector3(Roll(rng, .4f, .9f), Roll(rng, .3f, .6f), Roll(rng, .4f, .85f)));
        for (int i = 0; i < flowers; i++)
            Prop(room, "Flower_C" + chapter + (rng.Next(2) == 0 ? "_A" : "_B"), new Vector3(sx * Roll(rng, inner + .3f, ax), 0, sz * Roll(rng, inner + .3f, az)),
                Vector3.up * Roll(rng, 0f, 360f), Vector3.one * Roll(rng, .9f, 1.3f));
        // Grass: a thick band along both walls, then scatter through the quadrant and the edges of the cross.
        Color tint = greens.grassLight;
        float along0 = inner - .2f;
        for (float along = along0; along < hx - .4f; along += .5f)
            for (int row = 0; row < 3; row++)
            {
                float depthIn = .12f + row * .62f + Roll(rng, -.12f, .12f);
                GrassCard(InRegion(room, new Vector3(sx * (hx - .2f - depthIn), 0, sz * (along + Roll(rng, -.2f, .2f)))), Roll(rng, 0f, 360f),
                    Roll(rng, .9f, 1.4f), Roll(rng, .32f, .55f + row * .05f), tint * Roll(rng, .8f, 1.05f));
                if (along < hz - .4f)
                    GrassCard(InRegion(room, new Vector3(sx * (along + Roll(rng, -.2f, .2f)), 0, sz * (hz - .2f - depthIn))), Roll(rng, 0f, 360f),
                        Roll(rng, .9f, 1.4f), Roll(rng, .32f, .55f + row * .05f), tint * Roll(rng, .8f, 1.05f));
            }
        int scatter = arena ? 150 : 70, edge = arena ? 40 : 20;
        for (int i = 0; i < scatter; i++)
            GrassCard(InRegion(room, new Vector3(sx * Roll(rng, inner - .4f, hx - .5f), 0, sz * Roll(rng, inner - .4f, hz - .5f))), Roll(rng, 0f, 360f),
                Roll(rng, .8f, 1.3f), Roll(rng, .25f, .48f), tint * Roll(rng, .75f, 1.05f));
        for (int i = 0; i < edge; i++)
        {
            // Only the outer metres of the cross: the lanes players walk on stay tidy.
            float lane = Roll(rng, inner - 2.1f, inner - .4f), run = Roll(rng, 1f, hx - .8f);
            Vector3 p = rng.Next(2) == 0 ? new Vector3(sx * lane, 0, sz * run) : new Vector3(sx * run, 0, sz * lane);
            GrassCard(InRegion(room, p), Roll(rng, 0f, 360f), Roll(rng, .7f, 1f), Roll(rng, .2f, .32f), tint * Roll(rng, .75f, 1f));
        }
        int patches = arena ? 14 : 9;
        for (int i = 0; i < patches; i++)
            MossPatch(InRegion(room, new Vector3(sx * Roll(rng, inner, hx - .6f), 0, sz * Roll(rng, inner, hz - .6f))), Roll(rng, 1.2f, 2.8f),
                greens.groundDark * Roll(rng, .8f, 1.1f));
    }

    // The landmark prop of a corner, themed per chapter.
    private static void Hero(Transform room, int chapter, Vector3 corner, System.Random rng, float boost)
    {
        SLHGeneratedArt.Foliage greens = SLHGeneratedArt.Greens(chapter);
        float scale = Roll(rng, .95f, 1.25f) * boost;
        float yaw = Roll(rng, 0f, 360f);
        Vector3 angles = Vector3.up * yaw;
        string rock = "Rock_C" + chapter + "_";
        switch (chapter)
        {
            case 1:
                Woodland(room, chapter, corner, rng, scale, true);
                Prop(room, rock + "ABCD"[rng.Next(4)], corner + new Vector3(Roll(rng, 1.1f, 2f), 0, Roll(rng, -1f, 1f)), angles, new Vector3(scale, scale * .7f, scale));
                break;
            case 2:
                if (rng.Next(2) == 0)
                {
                    Prop(room, "PillarStone_C2", corner, angles, Vector3.one * scale);
                    Blocker(room, corner, .72f * scale, 3.4f);
                }
                else
                {
                    Prop(room, rock + (rng.Next(2) == 0 ? "A" : "B"), corner, angles, new Vector3(scale * 1.9f, scale * 1.5f, scale * 1.7f));
                    Blocker(room, corner, 1.05f * scale, 1.7f);
                }
                for (int i = 0; i < 3; i++)
                    Prop(room, rock + "CD"[rng.Next(2)], corner + new Vector3(Roll(rng, -2f, 2f), 0, Roll(rng, -2f, 2f)), Vector3.up * Roll(rng, 0f, 360f),
                        new Vector3(Roll(rng, .4f, .9f), Roll(rng, .3f, .6f), Roll(rng, .4f, .9f)));
                break;
            case 3:
                Prop(room, rock + "B", corner, angles, new Vector3(scale * 1.4f, scale, scale * 1.3f));
                Blocker(room, corner, .85f * scale, 1.2f);
                Prop(room, "Coral_C3_" + (rng.Next(2) == 0 ? "A" : "B"), corner + Vector3.up * .38f * scale, angles, Vector3.one * scale);
                Prop(room, "Fern_C3", corner + new Vector3(Roll(rng, -1.8f, 1.8f), 0, Roll(rng, -1.8f, 1.8f)), angles, Vector3.one * scale * 1.2f);
                break;
            case 4:
                Brazier(room, corner, .9f);
                Prop(room, "Anvil", corner + new Vector3(Roll(rng, 1.2f, 2f), 0, Roll(rng, -1.2f, 1.2f)), Vector3.up * Roll(rng, 0f, 360f), Vector3.one * scale);
                Prop(room, rock + "D", corner + new Vector3(Roll(rng, -2f, -1f), 0, Roll(rng, 1f, 2f)), angles, new Vector3(scale * 1.3f, scale, scale * 1.2f));
                break;
            case 5:
                Prop(room, "Hedge_C5", corner, Vector3.up * (yaw + 90f), Vector3.one * scale);
                Prop(room, "Tree_C5_B", corner + new Vector3(Roll(rng, -1.4f, 1.4f), 0, Roll(rng, -1.4f, 1.4f)), angles, Vector3.one * scale);
                Blocker(room, corner + new Vector3(0, 0, .3f), .45f, 3.2f);
                break;
            case 6:
                Prop(room, "Pylon", corner, angles, Vector3.one * scale);
                SLHGeneratedArt.Prop(room, "PoolQuad", corner, Vector3.zero, new Vector3(8.4f * scale, 1f, 8.4f * scale), poolCool, false);
                Blocker(room, corner, .5f * scale, 3.6f);
                Prop(room, rock + "ABCD"[rng.Next(4)], corner + new Vector3(Roll(rng, -1.9f, -1f), 0, Roll(rng, 1f, 1.9f)), angles, new Vector3(scale, scale * .7f, scale));
                break;
            default:
                Prop(room, "ShrineLamp", corner, angles, Vector3.one * scale);
                SLHGeneratedArt.Prop(room, "PoolQuad", corner, Vector3.zero, new Vector3(7.2f * scale, 1f, 7.2f * scale), poolGold, false);
                Blocker(room, corner, .5f * scale, 1.2f);
                Prop(room, "Tree_C7_" + "ABC"[rng.Next(3)], corner + new Vector3(Roll(rng, -1.6f, 1.6f), 0, Roll(rng, -1.6f, 1.6f)), angles, Vector3.one * scale * .95f);
                Blocker(room, corner + new Vector3(0, 0, .4f), .45f, 3f);
                break;
        }
    }

    // ---------------------------------------------------------------- ground and surroundings

    private static float Undulate(float x, float z)
    {
        return Mathf.Sin(x * .31f + 1.3f) * Mathf.Cos(z * .27f + .7f) * .34f + Mathf.Sin((x + z) * .53f + 2.1f) * .16f;
    }

    private static void Leg(Vector3 q, Vector3 from, Vector3 to, float y0, float y1, ref float best, ref float level)
    {
        float dx = to.x - from.x, dz = to.z - from.z;
        float length2 = dx * dx + dz * dz;
        float t = length2 > 0f ? Mathf.Clamp01(((q.x - from.x) * dx + (q.z - from.z) * dz) / length2) : 0f;
        float cx = from.x + dx * t, cz = from.z + dz * t;
        float distance = Mathf.Sqrt((q.x - cx) * (q.x - cx) + (q.z - cz) * (q.z - cz));
        if (distance < best) { best = distance; level = Mathf.Lerp(y0, y1, t); }
    }

    // Floor level of the nearest walkable surface (room or corridor) and the distance to it, in region coordinates.
    private static float TerrainBase(int chapter, Vector3 q, out float distance)
    {
        float best = 9999f, level = 0f;
        if (chapter == 0)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(q.x) - 39f), dz = Mathf.Max(0f, Mathf.Abs(q.z - 7f) - 37f);
            distance = Mathf.Sqrt(dx * dx + dz * dz);
            return 0f;
        }
        Vector3[] p = Layouts[chapter - 1];
        for (int i = 0; i < 8; i++)
        {
            float hx = RoomHalf(i, true), hz = RoomHalf(i, false);
            float dx = Mathf.Max(0f, Mathf.Abs(q.x - p[i].x) - hx), dz = Mathf.Max(0f, Mathf.Abs(q.z - p[i].z) - hz);
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d < best) { best = d; level = p[i].y; }
        }
        for (int i = 0; i < 7; i++)
        {
            Vector3 a = p[i], b = p[i + 1];
            if (Mathf.Abs(b.x - a.x) > .01f && Mathf.Abs(b.z - a.z) > .01f)
            {
                Vector3 elbow = new Vector3(b.x, a.y, a.z);
                Leg(q, a, elbow, a.y, a.y, ref best, ref level);
                Leg(q, elbow, b, a.y, b.y, ref best, ref level);
            }
            else Leg(q, a, b, a.y, b.y, ref best, ref level);
        }
        distance = best;
        return level;
    }

    // True where a room or corridor stands, inflated by the given margin: nothing may be planted there.
    private static bool OnWalkable(int chapter, Vector3 q, float margin)
    {
        float distance;
        TerrainBase(chapter, q, out distance);
        return distance < margin;
    }

    private static float NaturalHeight(int chapter, Vector3 q)
    {
        float distance;
        float level = TerrainBase(chapter, q, out distance);
        float height = level - .45f + Undulate(q.x, q.z) * Mathf.Clamp01((distance - .6f) / 8f);
        if (distance > 26f) height -= (distance - 26f) * 2.6f;
        return height;
    }

    // A pool lies level, so the ground under one is hollowed to hold it: a flat floor a little under the water out to
    // its edges, then a bank that rises to the natural ground and never drops below the water at its rim. The hollows
    // of the region being built, in its coordinates.
    private const float PoolDepth = .35f, PoolWater = .18f;
    private static readonly List<Vector4> basins = new List<Vector4>();
    private static readonly List<float> basinFloors = new List<float>();
    private static float TerrainHeight(int chapter, Vector3 q)
    {
        float height = NaturalHeight(chapter, q);
        for (int i = 0; i < basins.Count && i < basinFloors.Count; i++)
        {
            Vector4 basin = basins[i];
            float distance = new Vector2(q.x - basin.x, q.z - basin.y).magnitude;
            if (distance >= basin.w) continue;
            if (distance <= basin.z) height = basinFloors[i];
            else height = Mathf.Max(Mathf.Lerp(basinFloors[i], height, (distance - basin.z) / (basin.w - basin.z)), basinFloors[i] + PoolWater + .06f);
        }
        return height;
    }

    // Hollows the ground under a pool of the terrain, in the region's coordinates, and returns the level of its floor.
    // The natural ground is read before the hollow is entered among the hollows, or it would be read with the hollow
    // already in it.
    private static float Hollow(int chapter, Vector3 place, float reach)
    {
        float floor = TerrainHeight(chapter, place) - PoolDepth;
        basins.Add(new Vector4(place.x, place.z, reach, reach + 3f));
        basinFloors.Add(floor);
        return floor;
    }

    // Terrain, grass and moss of one region: three merged meshes, built from the requests made while dressing it.
    private static void BuildGround(Transform region, int chapter)
    {
        SLHGeneratedArt.Foliage greens = SLHGeneratedArt.Greens(chapter);
        System.Random rng = new System.Random(9001 + chapter * 71);
        float minX = 999f, maxX = -999f, minZ = 999f, maxZ = -999f;
        if (chapter == 0) { minX = -39f; maxX = 39f; minZ = -30f; maxZ = 44f; }
        else RegionBounds(chapter, out minX, out maxX, out minZ, out maxZ);
        minX -= 30f; maxX += 30f; minZ -= 30f; maxZ += 30f;
        const float cell = TerrainCell;
        int nx = Mathf.CeilToInt((maxX - minX) / cell), nz = Mathf.CeilToInt((maxZ - minZ) / cell);
        float[,] height = new float[nx + 1, nz + 1];
        float[,] level = new float[nx + 1, nz + 1];
        for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                Vector3 q = new Vector3(minX + i * cell, 0f, minZ + j * cell);
                float distance;
                level[i, j] = TerrainBase(chapter, q, out distance);
                height[i, j] = TerrainHeight(chapter, q);
            }
        SLHGeneratedArt.MeshBuilderClass terrain = SLHGeneratedArt.Builder();
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                Vector3 a = new Vector3(minX + i * cell, height[i, j], minZ + j * cell), b = new Vector3(minX + (i + 1) * cell, height[i + 1, j], minZ + j * cell);
                Vector3 c = new Vector3(minX + (i + 1) * cell, height[i + 1, j + 1], minZ + (j + 1) * cell), d = new Vector3(minX + i * cell, height[i, j + 1], minZ + (j + 1) * cell);
                // Counter-clockwise seen from above, so every terrain face points up.
                terrain.Ground(a, d, c, b, GroundColour(greens, level[i, j], a.y, i, j), GroundColour(greens, level[i, j + 1], d.y, i, j + 1),
                    GroundColour(greens, level[i + 1, j + 1], c.y, i + 1, j + 1), GroundColour(greens, level[i + 1, j], b.y, i + 1, j));
            }
        Attach(region, "Terrain", SLHGeneratedArt.StoreMesh(terrain, SLHGeneratedArt.GroundFolder, "Terrain_C" + chapter), detail, true);

        SLHGeneratedArt.MeshBuilderClass grass = SLHGeneratedArt.Builder();
        grass.Textured();
        grass.FaceUp();
        int cards = grassAt.Count, patches = mossAt.Count;
        for (int i = 0; i < cards; i++)
        {
            grass.Paint(new Color(grassTint[i].r, grassTint[i].g, grassTint[i].b, 1f));
            grass.Push(grassAt[i], Vector3.up * grassLook[i].x, new Vector3(grassLook[i].y, grassLook[i].z, 1f));
            grass.Card(0f, .9f);
        }
        grass.Reset();
        Attach(region, "Grass", SLHGeneratedArt.StoreMesh(grass, SLHGeneratedArt.GroundFolder, "Grass_C" + chapter), SLHGeneratedArt.FoliageMaterial(), true);

        SLHGeneratedArt.MeshBuilderClass moss = SLHGeneratedArt.Builder();
        moss.Textured();
        for (int i = 0; i < patches; i++)
        {
            moss.Paint(new Color(mossTint[i].r, mossTint[i].g, mossTint[i].b, .55f));
            Moss(moss, chapter, mossAt[i], mossLook[i].x, height, minX, minZ, nx, nz);
        }
        if (patches > 0) Attach(region, "Moss", SLHGeneratedArt.StoreMesh(moss, SLHGeneratedArt.GroundFolder, "Moss_C" + chapter), mossSkin, false);
        grassAt.Clear(); grassLook.Clear(); grassTint.Clear(); mossAt.Clear(); mossLook.Clear(); mossTint.Clear();
        Debug.Log("[Seven Lanterns] Region " + chapter + " ground: " + nx + "x" + nz + " terrain cells, " + cards + " grass cards, " + patches + " moss patches.");
    }

    // The ground's lattice: four metres to a cell.
    private const float TerrainCell = 4f;

    // A moss patch lies on the ground as the ground is drawn. Over a floor it is one flat quad a finger's width above
    // it. Over the terrain it is cut into small squares on the terrain's own lattice, each taking the terrain mesh's
    // height at its corners and split as the terrain's cells are split, so that it lies parallel to the bank
    // everywhere and never crosses it. (One flat quad hung over the bank did: inside it here, above it there, and its
    // edge never stopped moving in a headset.)
    private const float MossLift = .012f;
    private const int MossParts = 6;
    private static void Moss(SLHGeneratedArt.MeshBuilderClass moss, int chapter, Vector3 centre, float radius, float[,] height, float minX, float minZ, int nx, int nz)
    {
        float distance, level = TerrainBase(chapter, centre, out distance);
        if (distance < .01f)
        {
            float y = level + MossLift;
            moss.Quad(new Vector3(centre.x - radius, y, centre.z + radius), new Vector3(centre.x + radius, y, centre.z + radius), new Vector3(centre.x + radius, y, centre.z - radius), new Vector3(centre.x - radius, y, centre.z - radius));
            return;
        }
        float step = TerrainCell / MossParts;
        int i0 = (int)Mathf.Floor((centre.x - radius - minX) / step), i1 = (int)Mathf.Floor((centre.x + radius - minX) / step);
        int j0 = (int)Mathf.Floor((centre.z - radius - minZ) / step), j1 = (int)Mathf.Floor((centre.z + radius - minZ) / step);
        for (int p = i0; p < i1; p++)
            for (int q = j0; q < j1; q++)
            {
                float x = minX + p * step, z = minZ + q * step, cx = x + step * .5f, cz = z + step * .5f;
                if ((cx - centre.x) * (cx - centre.x) + (cz - centre.z) * (cz - centre.z) > radius * radius) continue;
                Vector3 a = new Vector3(x, 0f, z), b = new Vector3(x + step, 0f, z), c = new Vector3(x + step, 0f, z + step), d = new Vector3(x, 0f, z + step);
                // Not against a floor's edge: the square would drape down the slab's side.
                if (OnWalkable(chapter, a, .02f) || OnWalkable(chapter, b, .02f) || OnWalkable(chapter, c, .02f) || OnWalkable(chapter, d, .02f)) continue;
                a.y = Lattice(height, nx, nz, p, q) + MossLift; b.y = Lattice(height, nx, nz, p + 1, q) + MossLift;
                c.y = Lattice(height, nx, nz, p + 1, q + 1) + MossLift; d.y = Lattice(height, nx, nz, p, q + 1) + MossLift;
                if (float.IsInfinity(a.y) || float.IsInfinity(b.y) || float.IsInfinity(c.y) || float.IsInfinity(d.y)) continue;
                moss.QuadUv(a, d, c, b, Corner(a, centre, radius), Corner(d, centre, radius), Corner(c, centre, radius), Corner(b, centre, radius));
            }
    }
    private static Vector2 Corner(Vector3 at, Vector3 centre, float radius)
    {
        return new Vector2((at.x - centre.x) / radius * .5f + .5f, .5f - (at.z - centre.z) / radius * .5f);
    }
    // The height of the terrain mesh itself at a corner of the lattice (so many parts of a cell from its origin):
    // the cell's four corners, cut as the mesh is cut.
    private static float Lattice(float[,] height, int nx, int nz, int p, int q)
    {
        int i = p / MossParts, j = q / MossParts;
        if (i < 0 || j < 0 || i + 1 > nx || j + 1 > nz) return float.NegativeInfinity;
        float u = (p % MossParts) / (float)MossParts, v = (q % MossParts) / (float)MossParts;
        float ha = height[i, j], hb = height[i + 1, j], hc = height[i + 1, j + 1], hd = height[i, j + 1];
        return u >= v ? ha * (1f - u) + hc * v + hb * (u - v) : ha * (1f - v) + hd * (v - u) + hc * u;
    }

    private static Color GroundColour(SLHGeneratedArt.Foliage greens, float level, float height, int i, int j)
    {
        // Denser and darker toward the cliff edge; a slow hash keeps neighbouring cells from looking stamped.
        float variation = .9f + (((i * 73856093) ^ (j * 19349663)) & 255) / 255f * .2f;
        float drop = Mathf.Clamp01((level - .45f - height) / 7f);
        return new Color(Mathf.Lerp(greens.ground.r, greens.groundDark.r, drop) * variation,
            Mathf.Lerp(greens.ground.g, greens.groundDark.g, drop) * variation,
            Mathf.Lerp(greens.ground.b, greens.groundDark.b, drop) * variation, 0f);
    }

    private static void Attach(Transform parent, string name, Mesh mesh, Material material, bool shadows)
    {
        GameObject gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        renderer.receiveShadows = shadows;
    }

    private static void Bounds(int chapter, out float minX, out float maxX, out float minZ, out float maxZ)
    {
        if (chapter == 0) { minX = -39f; maxX = 39f; minZ = -30f; maxZ = 44f; return; }
        RegionBounds(chapter, out minX, out maxX, out minZ, out maxZ);
    }

    // The ground a chapter's terrain covers: every room with six metres of bank beyond its rails, measured by each
    // room's own extent.
    private static void RegionBounds(int chapter, out float minX, out float maxX, out float minZ, out float maxZ)
    {
        minX = 999f; maxX = -999f; minZ = 999f; maxZ = -999f;
        Vector3[] p = Layouts[chapter - 1];
        for (int i = 0; i < 8; i++)
        {
            float hx = RoomHalf(i, true) + 6f, hz = RoomHalf(i, false) + 6f;
            minX = Mathf.Min(minX, p[i].x - hx); maxX = Mathf.Max(maxX, p[i].x + hx);
            minZ = Mathf.Min(minZ, p[i].z - hz); maxZ = Mathf.Max(maxZ, p[i].z + hz);
        }
    }

    // Woods, canyon rock or reef around every room and path, on the terrain and outside the rails.
    private static void BuildOuter(Transform region, int chapter, float density)
    {
        System.Random rng = new System.Random(9100 + chapter * 131);
        SLHGeneratedArt.Foliage greens = SLHGeneratedArt.Greens(chapter);
        float minX, maxX, minZ, maxZ;
        Bounds(chapter, out minX, out maxX, out minZ, out maxZ);
        minX -= 30f; maxX += 30f; minZ -= 30f; maxZ += 30f;
        // Tide pools gather in the hollows of the sunken halls, hollowed before anything stands on the bank, so that
        // nothing is left hanging over one.
        if (chapter == 3)
            for (int i = 0; i < 46; i++)
            {
                Vector3 q = new Vector3(Roll(rng, minX, maxX), 0, Roll(rng, minZ, maxZ));
                float distance = DistanceToWalkable(chapter, q);
                if (distance < 2.2f || distance > 18f) continue;
                Vector2 spread = new Vector2(Roll(rng, 3f, 7f), Roll(rng, 2.4f, 5f));
                Water(region, new Vector3(q.x, Hollow(chapter, new Vector3(q.x, 0f, q.z), Mathf.Max(spread.x, spread.y) * .78f) + PoolWater - .04f, q.z), spread, tideWater);
            }
        // A wide ring of landmarks gives each region a skyline: forest giants, canyon spires or reef towers.
        if (chapter > 0)
            for (float x = minX + 8f; x < maxX - 8f; x += 13f)
                for (float z = minZ + 8f; z < maxZ - 8f; z += 13f)
                {
                    Vector3 q = new Vector3(x + Roll(rng, -4f, 4f), 0, z + Roll(rng, -4f, 4f));
                    float distance = DistanceToWalkable(chapter, q);
                    if (distance < 7f || distance > 23f || rng.NextDouble() > .42 * density) continue;
                    // On the bank as the bank lies, sunk a little: at the room's level they floated up to a metre.
                    q.y = TerrainHeight(chapter, q) - .3f;
                    if (chapter == 2 || chapter == 4) Prop(region, "Spire_C" + chapter + (rng.Next(2) == 0 ? "_A" : "_B"), q, Vector3.up * Roll(rng, 0f, 360f), Vector3.one * Roll(rng, 1.1f, 2f));
                    else if (chapter == 3) Prop(region, "Spire_C3_" + (rng.Next(2) == 0 ? "A" : "B"), q, Vector3.up * Roll(rng, 0f, 360f), Vector3.one * Roll(rng, .9f, 1.7f));
                    else Woodland(region, chapter, q, rng, Roll(rng, 1.5f, 2.3f), false);
                }
        for (float x = minX; x < maxX; x += 5.6f)
            for (float z = minZ; z < maxZ; z += 5.6f)
            {
                Vector3 q = new Vector3(x + Roll(rng, -2.4f, 2.4f), 0, z + Roll(rng, -2.4f, 2.4f));
                float distance = DistanceToWalkable(chapter, q);
                if (distance < 1.7f || distance > 25f) continue;
                float falloff = distance > 17f ? (25f - distance) / 8f : 1f;
                if (rng.NextDouble() > .82 * density * falloff) continue;
                q.y = TerrainHeight(chapter, q);
                Woodland(region, chapter, q, rng, Roll(rng, .9f, 1.5f), false);
                int companions = rng.Next(1, 4);
                for (int i = 0; i < companions; i++)
                {
                    Vector3 r = q + new Vector3(Roll(rng, -2.6f, 2.6f), 0, Roll(rng, -2.6f, 2.6f));
                    if (OnWalkable(chapter, r, 1.7f)) continue;
                    r.y = TerrainHeight(chapter, r);
                    if (rng.Next(3) == 0) GrassCard(r, Roll(rng, 0f, 360f), Roll(rng, 1f, 1.7f), Roll(rng, .45f, .8f), greens.grassLight * Roll(rng, .75f, 1.05f));
                    else Shrub(region, chapter, r, rng, Roll(rng, .8f, 1.5f));
                }
            }
        for (float x = minX + 2.2f; x < maxX; x += 2.3f)
            for (float z = minZ + 1.1f; z < maxZ; z += 2.3f)
            {
                Vector3 q = new Vector3(x + Roll(rng, -1f, 1f), 0, z + Roll(rng, -1f, 1f));
                float distance = DistanceToWalkable(chapter, q);
                if (distance < .5f || distance > 22f || rng.NextDouble() > .5 * density) continue;
                q.y = TerrainHeight(chapter, q);
                GrassCard(q, Roll(rng, 0f, 360f), Roll(rng, 1f, 1.9f), Roll(rng, .4f, .85f), greens.grassLight * Roll(rng, .7f, 1.08f));
            }
    }

    // Grass, moss and a few shrubs along the camp rails. Stations and the main walk stay clear.
    private static void CampVerdure(Transform camp, System.Random rng)
    {
        SLHGeneratedArt.Foliage greens = SLHGeneratedArt.Greens(0);
        for (int i = 0; i < 560; i++)
            GrassCard(RailPoint(rng, .2f, 2.8f), Roll(rng, 0f, 360f), Roll(rng, .9f, 1.5f), Roll(rng, .3f, .55f), greens.grassLight * Roll(rng, .8f, 1.05f));
        for (int i = 0; i < 110; i++)
            MossPatch(RailPoint(rng, .4f, 2.2f), Roll(rng, 1.4f, 3f), greens.groundDark);
        for (int i = 0; i < 36; i++)
            Shrub(camp, 0, RailPoint(rng, .7f, 1.5f), rng, Roll(rng, .8f, 1.3f));
    }

    private static Vector3 RailPoint(System.Random rng, float near, float far)
    {
        int side = rng.Next(4);
        float inset = Roll(rng, near, far);
        if (side < 2) return new Vector3((side == 0 ? 1f : -1f) * (39f - inset), 0, Roll(rng, -29.5f, 43.5f));
        return new Vector3(Roll(rng, -38.5f, 38.5f), 0, side == 2 ? 43.5f - inset : -29.5f + inset);
    }

    private static float DistanceToWalkable(int chapter, Vector3 q)
    {
        float distance;
        TerrainBase(chapter, q, out distance);
        return distance;
    }

    // Grass, shrubs and trees along both sides of a path segment. Positions are converted to region coordinates.
    private static void DressPath(Transform segment, int chapter, float length, float rise)
    {
        System.Random rng = new System.Random(9200 + chapter * 17 + Mathf.RoundToInt(length * 10f));
        SLHGeneratedArt.Foliage greens = SLHGeneratedArt.Greens(chapter);
        for (float along = -length * .5f + .4f; along < length * .5f - .4f; along += 1.1f)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 local = new Vector3(side * Roll(rng, 2.9f, 5.4f), 0, along + Roll(rng, -.3f, .3f));
                Vector3 q = InRegion(segment, local);
                if (OnWalkable(chapter, q, 2.75f)) continue;
                q.y = TerrainHeight(chapter, q);
                GrassCard(q, Roll(rng, 0f, 360f), Roll(rng, 1f, 1.6f), Roll(rng, .35f, .65f), greens.grassLight * Roll(rng, .78f, 1.05f));
            }
        for (float along = -length * .5f + 1f; along < length * .5f - 1f; along += 4.4f)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 q = InRegion(segment, new Vector3(side * Roll(rng, 4.4f, 8f), 0, along + Roll(rng, -1f, 1f)));
                if (OnWalkable(chapter, q, 3.3f)) continue;
                q.y = TerrainHeight(chapter, q);
                Woodland(segment.parent, chapter, q, rng, Roll(rng, .8f, 1.25f), false);
                Vector3 r = q + new Vector3(Roll(rng, -2f, 2f), 0, Roll(rng, -2f, 2f));
                if (OnWalkable(chapter, r, 2.9f)) continue;
                r.y = TerrainHeight(chapter, r);
                Shrub(segment.parent, chapter, r, rng, Roll(rng, .8f, 1.3f));
            }
    }

    // A pool lies a finger's width above what it lies on: a surface in the floor's own plane shimmers.
    // A point of a room or of a walk, in the coordinates of its region: the merged ground, grass and moss of a region
    // are built in them, and so is everything read from its layout. The points were once taken in the world's, and
    // every region stands hundreds of metres from the origin: the grass along the walls and the causeways, and the
    // moss of the corners, were set that far outside their regions, and the causeways' grass and trees sank hundreds
    // of metres further where the ground was read at the wrong place. Never seen on a desk: nothing was there to see.
    private static Vector3 InRegion(Transform node, Vector3 local)
    {
        Transform region = node;
        while (region.parent != null && !region.name.StartsWith("Region_", StringComparison.Ordinal)) region = region.parent;
        return region.InverseTransformPoint(node.TransformPoint(local));
    }

    private static void Water(Transform parent, Vector3 position, Vector2 size, Material water)
    {
        Part(parent, "WaterPool_" + serial++, "Quad", position + Vector3.up * .04f, new Vector3(size.x, 1f, size.y), water, false);
    }

    private static void Mirror(Transform parent, Vector3 position, float yaw)
    {
        Vector3 angles = Vector3.up * yaw;
        Quaternion turn = Quaternion.Euler(angles);
        Color pale = new Color(.93f, .9f, .78f, 0f);
        Prop(parent, "BevelBox", position + turn * new Vector3(0, .12f, 0), angles, new Vector3(2.3f, .24f, .5f));
        Prop(parent, "BevelBox", position + turn * new Vector3(0, 3.3f, 0), angles, new Vector3(2.3f, .24f, .5f));
        for (int s = -1; s <= 1; s += 2)
            Prop(parent, "BevelBox", position + turn * new Vector3(s * 1.05f, 1.7f, 0), angles, new Vector3(.24f, 3.4f, .5f));
        Part(parent, "MirrorPanel_" + serial++, "Block", position + Vector3.up * 1.7f, new Vector3(1.86f, 3f, .06f), mirror, false, angles);
    }
}
#endif
