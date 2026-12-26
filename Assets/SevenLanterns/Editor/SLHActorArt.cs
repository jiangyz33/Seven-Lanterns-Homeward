#if UNITY_EDITOR
using UnityEngine;
using MeshBuilderClass = SLHGeneratedArt.MeshBuilderClass;

// Original procedural characters and weapons. Every joint is one vertex-coloured mesh whose pivot is
// the joint itself; the runtime poses the joints. Nothing here animates, collides or touches state.
internal static class SLHActorArt
{
    internal const int Body = 0, Head = 1, ArmL = 2, ArmR = 3, LegL = 4, LegR = 5, ExtraA = 6, ExtraB = 7, Bones = 8;
    internal static readonly string[] BoneNames = { "Body", "Head", "ArmL", "ArmR", "LegL", "LegR", "ExtraA", "ExtraB" };
    internal const int Shield = 0, Caster = 1, Crest = 2;

    private struct Palette { public Color body, light, dark, trim, glow, eye; }

    private static Color Rgb(float r, float g, float b) { return new Color(r, g, b, 1f); }

    // Region palettes: bark and moss, sandstone and brass, shell and pearl, iron and ember, porcelain and violet, storm slate, charcoal and gold.
    private static Palette Look(int chapter)
    {
        Palette p = new Palette();
        switch (chapter)
        {
            case 1:
                p.body = Rgb(.30f, .22f, .13f); p.light = Rgb(.46f, .36f, .22f); p.dark = Rgb(.14f, .10f, .07f); p.trim = Rgb(.34f, .60f, .28f);
                p.glow = Rgb(1f, .74f, .30f); p.eye = Rgb(1f, .86f, .46f); break;
            case 2:
                p.body = Rgb(.74f, .56f, .38f); p.light = Rgb(.88f, .74f, .54f); p.dark = Rgb(.40f, .28f, .20f); p.trim = Rgb(.86f, .68f, .30f);
                p.glow = Rgb(1f, .58f, .20f); p.eye = Rgb(1f, .80f, .36f); break;
            case 3:
                p.body = Rgb(.10f, .33f, .40f); p.light = Rgb(.32f, .64f, .68f); p.dark = Rgb(.05f, .15f, .20f); p.trim = Rgb(.86f, .90f, .86f);
                p.glow = Rgb(.45f, .95f, 1f); p.eye = Rgb(.70f, 1f, 1f); break;
            case 4:
                p.body = Rgb(.28f, .26f, .27f); p.light = Rgb(.48f, .46f, .48f); p.dark = Rgb(.12f, .11f, .12f); p.trim = Rgb(.82f, .60f, .28f);
                p.glow = Rgb(1f, .46f, .12f); p.eye = Rgb(1f, .62f, .24f); break;
            case 5:
                p.body = Rgb(.14f, .11f, .24f); p.light = Rgb(.94f, .93f, .98f); p.dark = Rgb(.07f, .05f, .13f); p.trim = Rgb(.58f, .46f, .86f);
                p.glow = Rgb(.84f, .78f, 1f); p.eye = Rgb(1f, .96f, 1f); break;
            case 6:
                p.body = Rgb(.30f, .34f, .44f); p.light = Rgb(.64f, .68f, .76f); p.dark = Rgb(.14f, .16f, .22f); p.trim = Rgb(.86f, .70f, .32f);
                p.glow = Rgb(.60f, .86f, 1f); p.eye = Rgb(.80f, .94f, 1f); break;
            default:
                p.body = Rgb(.14f, .13f, .13f); p.light = Rgb(.32f, .30f, .28f); p.dark = Rgb(.06f, .06f, .06f); p.trim = Rgb(.92f, .74f, .34f);
                p.glow = Rgb(1f, .80f, .40f); p.eye = Rgb(1f, .88f, .56f); break;
        }
        return p;
    }

    // ---------------------------------------------------------------- rig

    // 0 biped, 1 quadruped, 2 floater, 3 scuttle.
    internal static int Gait(int chapter, bool boss)
    {
        if (chapter == 3) return boss ? 2 : 3;
        if (boss && (chapter == 1 || chapter == 2)) return 1;
        return 0;
    }

    internal static bool Used(int chapter, bool boss, int bone)
    {
        if (bone < ExtraA) return true;
        if (chapter == 3) return boss || bone == ExtraA;
        return boss;
    }

    // Joint pivot in model space. Regulars stand about two metres, bosses are scaled up from the same plan.
    internal static Vector3 Pivot(int chapter, bool boss, int bone)
    {
        if (chapter == 3)
        {
            if (boss)
            {
                switch (bone)
                {
                    case Body: return new Vector3(0, 2.4f, 0);
                    case Head: return new Vector3(0, 1.75f, 0);
                    case ArmL: return new Vector3(-.75f, 1.95f, .5f);
                    case ArmR: return new Vector3(.75f, 1.95f, .5f);
                    case LegL: return new Vector3(-.75f, 1.95f, -.5f);
                    case LegR: return new Vector3(.75f, 1.95f, -.5f);
                    case ExtraA: return new Vector3(-1.25f, 2.05f, 0);
                    default: return new Vector3(1.25f, 2.05f, 0);
                }
            }
            switch (bone)
            {
                case Body: return new Vector3(0, .6f, 0);
                case Head: return new Vector3(0, .74f, .48f);
                case ArmL: return new Vector3(-.6f, .6f, .3f);
                case ArmR: return new Vector3(.6f, .6f, .3f);
                case LegL: return new Vector3(-.5f, .5f, -.05f);
                case LegR: return new Vector3(.5f, .5f, -.05f);
                default: return new Vector3(0, 1f, 0);
            }
        }
        bool quadruped = boss && (chapter == 1 || chapter == 2);
        if (quadruped)
        {
            float head = chapter == 1 ? 2.3f : 2.55f, wing = chapter == 1 ? 0f : .55f;
            switch (bone)
            {
                case Body: return new Vector3(0, 1.6f, 0);
                case Head: return new Vector3(0, head, 1.2f);
                case ArmL: return new Vector3(-.42f, 1.45f, .9f);
                case ArmR: return new Vector3(.42f, 1.45f, .9f);
                case LegL: return new Vector3(-.45f, 1.5f, -.82f);
                case LegR: return new Vector3(.45f, 1.5f, -.82f);
                case ExtraA: return wing == 0f ? new Vector3(0, 2f, -.3f) : new Vector3(-wing, 2.15f, .15f);
                default: return wing == 0f ? new Vector3(0, 1.65f, -1.2f) : new Vector3(wing, 2.15f, .15f);
            }
        }
        float s = boss ? 1.7f : 1f;
        if (boss)
        {
            // Boss extras hang off the shoulders, the back or the halo ring rather than the generic back mounts.
            switch (bone)
            {
                case ExtraA:
                    if (chapter == 7) return new Vector3(0, 1.95f * s, 0);
                    if (chapter == 4) return new Vector3(-.32f * s, 1.5f * s, -.12f * s);
                    if (chapter == 5) return new Vector3(-.12f * s, 1.22f * s, -.2f * s);
                    return new Vector3(-.2f * s, 1.42f * s, -.16f * s);
                case ExtraB:
                    if (chapter == 7) return new Vector3(0, .98f * s, -.2f * s);
                    if (chapter == 4) return new Vector3(.32f * s, 1.5f * s, -.12f * s);
                    if (chapter == 5) return new Vector3(.12f * s, 1.22f * s, -.2f * s);
                    return new Vector3(.2f * s, 1.42f * s, -.16f * s);
            }
        }
        switch (bone)
        {
            case Body: return new Vector3(0, .98f * s, 0);
            case Head: return new Vector3(0, 1.52f * s, .02f * s);
            case ArmL: return new Vector3(-.4f * s, 1.4f * s, 0);
            case ArmR: return new Vector3(.4f * s, 1.4f * s, 0);
            case LegL: return new Vector3(-.18f * s, .94f * s, 0);
            case LegR: return new Vector3(.18f * s, .94f * s, 0);
            case ExtraA: return new Vector3(-.22f * s, 1.3f * s, -.24f * s);
            default: return new Vector3(.22f * s, 1.3f * s, -.24f * s);
        }
    }

    // Where a role kit hangs on its joint: the off-hand shield, the caster's focus and the elite crest.
    internal static Vector3 KitMount(int chapter, int kind)
    {
        if (chapter == 3) return kind == Shield ? new Vector3(-.16f, 0, .32f) : kind == Caster ? new Vector3(.16f, 0, .32f) : Vector3.zero;
        return kind == Shield ? new Vector3(0, -.6f, .07f) : kind == Caster ? new Vector3(0, -.62f, .07f) : Vector3.zero;
    }

    internal static string BoneMesh(int chapter, bool boss, int bone) { return "E" + chapter + (boss ? "B_" : "R_") + BoneNames[bone]; }
    internal static string KitMesh(int chapter, int kind) { return "K" + chapter + "_" + kind; }

    // ---------------------------------------------------------------- primitives

    private static void Matte(MeshBuilderClass b, Color c) { b.Paint(c, 0f, 0f, .16f); }
    private static void Gloss(MeshBuilderClass b, Color c) { b.Paint(c, 0f, .05f, .5f); }
    // The world has no reflection probes, so a high metallic value would read as black; the shine comes from smoothness.
    private static void Metal(MeshBuilderClass b, Color c) { b.Paint(c, 0f, .25f, .55f); }
    private static void Glow(MeshBuilderClass b, Color c) { b.Paint(c, 1f, 0f, .3f); }

    private static void Ball(MeshBuilderClass b, Vector3 centre, Vector3 radii, int level = 1, float noise = 0f) { b.Orb(level, centre, radii, noise, null); }
    private static void Rock(MeshBuilderClass b, Vector3 centre, Vector3 radii, float noise = .2f) { b.Icosphere(1, centre, radii, noise, null, false); }
    private static void Rod(MeshBuilderClass b, Vector3 from, Vector3 to, float r0, float r1, int sides = 6) { b.Segment(from, to, r0, r1, sides, 0f, .3f); }
    private static void Slab(MeshBuilderClass b, Vector3 centre, Vector3 size, Vector3 angles, float round = .22f, int divisions = 2) { b.Push(centre, angles, size); b.RoundBox(round, divisions); b.Reset(); }
    private static void Gem(MeshBuilderClass b, Vector3 centre, Vector3 size, Vector3 angles) { b.Push(centre, angles, size); b.Crystal(); b.Reset(); }
    private static void Hoop(MeshBuilderClass b, Vector3 centre, float major, float minor, Vector3 angles, int segments = 16) { b.Push(centre, angles, Vector3.one); b.Torus(major, minor, segments, 6); b.Reset(); }
    // A lathed shape standing on the Y axis at the origin. Profiles run from low to high so faces point outward.
    private static void Vase(MeshBuilderClass b, Vector2[] profile, int sides, Vector3 scale, float phase = 0f) { b.Push(Vector3.zero, Vector3.zero, scale); b.Lathe(profile, sides, phase); b.Reset(); }

    // A jointed limb hanging from its pivot: upper bone, a knob at the joint, lower bone and a knob at the end.
    private static void Limb(MeshBuilderClass b, Vector3 joint, Vector3 end, float r0, float r1, Color upper, Color lower, int sides = 6)
    {
        Matte(b, upper); Ball(b, Vector3.zero, Vector3.one * r0 * 1.12f, 0); Rod(b, Vector3.zero, joint, r0, (r0 + r1) * .5f, sides);
        Ball(b, joint, Vector3.one * (r0 + r1) * .56f, 0);
        Matte(b, lower); Rod(b, joint, end, (r0 + r1) * .5f, r1, sides); Ball(b, end, Vector3.one * r1 * 1.15f, 0);
    }

    // A triangle that always faces away from `inside`, so hand-built blades and fans need no winding bookkeeping.
    private static void Face(MeshBuilderClass b, Vector3 a, Vector3 c, Vector3 d, Vector3 inside)
    {
        Vector3 middle = (a + c + d) / 3f - inside;
        if (Vector3.Dot(Vector3.Cross(c - a, d - a), middle) < 0f) b.Triangle(a, d, c); else b.Triangle(a, c, d);
    }

    // Flat tapered blade from `from` to `to`: width lies across the blade, thickness through it.
    // Feathers and fans stand upright (thin front to back) so they read as surfaces from the front.
    private static void Blade(MeshBuilderClass b, Vector3 from, Vector3 to, float width, float thickness, bool upright = false)
    {
        Vector3 dir = (to - from).normalized;
        Vector3 face;
        if (upright) face = Mathf.Abs(dir.y) > .95f ? Vector3.forward : Vector3.Cross(dir, Vector3.up).normalized;
        else face = Mathf.Abs(dir.y) > .9f ? Vector3.forward : Vector3.up;
        Vector3 side = Vector3.Cross(face, dir).normalized;
        face = Vector3.Cross(dir, side).normalized;
        float length = Vector3.Distance(from, to);
        Vector3 shoulder = from + dir * (length * .78f);
        Vector3[] root = { from - side * width, from + face * thickness, from + side * width, from - face * thickness };
        Vector3[] mid = { shoulder - side * width * .62f, shoulder + face * thickness * .7f, shoulder + side * width * .62f, shoulder - face * thickness * .7f };
        Vector3 inside = from + dir * (length * .4f);
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            Face(b, root[i], root[j], mid[j], inside); Face(b, root[i], mid[j], mid[i], inside);
            Face(b, mid[i], mid[j], to, inside);
        }
        Face(b, root[0], root[1], root[2], inside); Face(b, root[0], root[2], root[3], inside);
    }

    // ---------------------------------------------------------------- chapters

    internal static void BuildBone(MeshBuilderClass b, int chapter, bool boss, int bone)
    {
        Palette p = Look(chapter);
        switch (chapter)
        {
            case 1: Forest(b, boss, bone, p); break;
            case 2: Canyon(b, boss, bone, p); break;
            case 3: Tide(b, boss, bone, p); break;
            case 4: Forge(b, boss, bone, p); break;
            case 5: Manor(b, boss, bone, p); break;
            case 6: Tower(b, boss, bone, p); break;
            default: Sanctum(b, boss, bone, p); break;
        }
    }

    // 苔铃林庭: twig puppets in moss, and the root-bound stag king.
    private static void Forest(MeshBuilderClass b, bool boss, int bone, Palette p)
    {
        Color leaf = Rgb(.30f, .58f, .26f), leafLight = Rgb(.56f, .80f, .36f);
        if (boss)
        {
            switch (bone)
            {
                case Body:
                    Matte(b, p.body); Ball(b, Vector3.zero, new Vector3(.56f, .58f, 1.2f), 2);
                    Matte(b, p.dark); Ball(b, new Vector3(0, -.26f, .92f), new Vector3(.42f, .34f, .44f), 1);
                    Matte(b, p.light);
                    Slab(b, new Vector3(0, .42f, .55f), new Vector3(.74f, .08f, .5f), new Vector3(-14f, 0, 0), .3f);
                    Slab(b, new Vector3(0, .5f, 0), new Vector3(.82f, .08f, .55f), Vector3.zero, .3f);
                    Slab(b, new Vector3(0, .42f, -.55f), new Vector3(.74f, .08f, .5f), new Vector3(14f, 0, 0), .3f);
                    Matte(b, p.trim); Ball(b, new Vector3(0, .58f, -.1f), new Vector3(.5f, .2f, 1f), 2);
                    for (int i = 0; i < 4; i++) Rod(b, new Vector3(-.5f, .3f, .7f - i * .45f), new Vector3(.5f, .3f, .4f - i * .45f), .02f, .02f, 4);
                    Matte(b, p.body); Rod(b, new Vector3(0, .1f, -1.15f), new Vector3(0, 0f, -1.36f), .08f, .04f, 5);
                    Glow(b, p.glow); Ball(b, new Vector3(0, -.2f, 1.26f), new Vector3(.16f, .14f, .1f), 1);
                    break;
                case Head:
                    Matte(b, p.body); Rod(b, new Vector3(0, -.72f, -1.15f), new Vector3(0, -.06f, -.12f), .2f, .15f, 7);
                    Matte(b, p.light); Ball(b, new Vector3(0, .06f, .2f), new Vector3(.22f, .24f, .46f), 1, .05f); Ball(b, new Vector3(0, -.02f, .54f), new Vector3(.12f, .12f, .22f), 1, .05f);
                    Matte(b, p.dark); Ball(b, new Vector3(0, -.02f, .74f), new Vector3(.05f, .04f, .04f), 0);
                    Matte(b, p.dark);
                    Gem(b, new Vector3(-.2f, .26f, -.02f), new Vector3(.08f, .18f, .03f), new Vector3(0, 0, 42f));
                    Gem(b, new Vector3(.2f, .26f, -.02f), new Vector3(.08f, .18f, .03f), new Vector3(0, 0, -42f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Matte(b, p.light);
                        Vector3 root = new Vector3(side * .12f, .26f, -.04f), elbow = new Vector3(side * .42f, .62f, -.1f);
                        Rod(b, root, elbow, .035f, .026f, 5); Rod(b, elbow, new Vector3(side * .56f, 1f, -.2f), .026f, .012f, 5);
                        Rod(b, elbow, new Vector3(side * .64f, .74f, .14f), .022f, .008f, 4);
                        Rod(b, new Vector3(side * .5f, .82f, -.16f), new Vector3(side * .74f, .94f, .02f), .018f, .008f, 4);
                        Rod(b, new Vector3(side * .27f, .44f, -.07f), new Vector3(side * .26f, .76f, .1f), .02f, .008f, 4);
                        Glow(b, p.eye); Ball(b, new Vector3(side * .15f, .13f, .32f), new Vector3(.035f, .035f, .025f), 0);
                    }
                    Glow(b, p.glow); Ball(b, new Vector3(0, .3f, .1f), new Vector3(.03f, .03f, .02f), 0);
                    break;
                case ArmL: case ArmR: case LegL: case LegR:
                {
                    bool hind = bone == LegL || bone == LegR;
                    float reach = hind ? 1.48f : 1.42f;
                    Matte(b, p.body);
                    if (hind) Ball(b, new Vector3(0, -.12f, 0), new Vector3(.22f, .36f, .34f), 1);
                    Limb(b, new Vector3(0, -.74f, hind ? .1f : .06f), new Vector3(0, -reach, 0), .12f, .075f, p.body, p.light);
                    Matte(b, p.dark); Slab(b, new Vector3(0, -reach - .02f, .03f), new Vector3(.17f, .1f, .22f), Vector3.zero, .25f);
                    break;
                }
                case ExtraA:
                    Matte(b, leaf);
                    Rock(b, new Vector3(0, .22f, 0), new Vector3(.7f, .36f, .92f), .18f); Rock(b, new Vector3(.42f, .34f, .32f), new Vector3(.46f, .3f, .46f), .18f);
                    Rock(b, new Vector3(-.46f, .3f, -.3f), new Vector3(.5f, .3f, .5f), .18f);
                    Matte(b, leafLight); Rock(b, new Vector3(.04f, .56f, -.1f), new Vector3(.34f, .2f, .36f), .18f);
                    break;
                default:
                    Matte(b, p.body); Rod(b, Vector3.zero, new Vector3(0, -.24f, -.2f), .07f, .02f, 5);
                    Matte(b, p.trim); Ball(b, new Vector3(0, -.3f, -.26f), new Vector3(.08f, .12f, .08f), 0);
                    break;
            }
            return;
        }
        switch (bone)
        {
            case Body:
                Matte(b, p.body); Rod(b, new Vector3(0, -.08f, 0), new Vector3(0, .5f, 0), .19f, .23f, 7); Ball(b, new Vector3(0, .52f, 0), new Vector3(.3f, .15f, .21f), 1);
                Matte(b, p.light); Rod(b, new Vector3(-.17f, .1f, .16f), new Vector3(.17f, .28f, .18f), .025f, .025f, 4); Rod(b, new Vector3(.17f, .1f, .16f), new Vector3(-.17f, .28f, .18f), .025f, .025f, 4);
                Matte(b, p.dark); Hoop(b, new Vector3(0, .02f, 0), .2f, .022f, Vector3.zero, 12);
                Matte(b, p.trim); Ball(b, new Vector3(-.21f, .55f, .02f), new Vector3(.15f, .07f, .15f), 1); Ball(b, new Vector3(.21f, .55f, .02f), new Vector3(.15f, .07f, .15f), 1);
                for (int i = 0; i < 3; i++) Rod(b, new Vector3(-.1f + i * .1f, -.02f, .17f), new Vector3(-.12f + i * .11f, -.24f - i * .04f, .2f), .012f, .004f, 4);
                Glow(b, p.glow); Ball(b, new Vector3(0, .3f, .22f), new Vector3(.08f, .08f, .05f), 1);
                break;
            case Head:
                Matte(b, p.body); Rod(b, new Vector3(0, -.05f, 0), new Vector3(0, .06f, 0), .1f, .12f, 6);
                Matte(b, p.light); Rock(b, new Vector3(0, .17f, 0), new Vector3(.17f, .16f, .17f), .16f);
                Matte(b, p.trim); Gem(b, new Vector3(-.1f, .31f, 0), new Vector3(.1f, .2f, .03f), new Vector3(0, 0, 28f)); Gem(b, new Vector3(.1f, .31f, 0), new Vector3(.1f, .2f, .03f), new Vector3(0, 0, -28f));
                Matte(b, p.light); Rod(b, new Vector3(.07f, .27f, -.02f), new Vector3(.18f, .44f, .04f), .025f, .008f, 5); Rod(b, new Vector3(-.07f, .27f, -.02f), new Vector3(-.16f, .4f, .06f), .022f, .008f, 5);
                Glow(b, p.eye); Ball(b, new Vector3(-.06f, .18f, .15f), new Vector3(.03f, .032f, .02f), 0); Ball(b, new Vector3(.06f, .18f, .15f), new Vector3(.03f, .032f, .02f), 0);
                break;
            case ArmL: case ArmR:
            {
                int side = bone == ArmL ? -1 : 1;
                Matte(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.62f, .06f), .075f, .05f, p.body, p.light);
                Matte(b, p.trim); Ball(b, new Vector3(0, -.3f, .02f), new Vector3(.065f, .05f, .065f), 1);
                Matte(b, p.dark);
                for (int i = -1; i <= 1; i++) Rod(b, new Vector3(0, -.62f, .06f), new Vector3(side * .03f, -.74f, .06f + i * .05f), .014f, .004f, 4);
                break;
            }
            case LegL: case LegR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.46f, .03f), new Vector3(0, -.9f, 0), .1f, .075f, p.body, p.body);
                Matte(b, p.dark); for (int i = -1; i <= 1; i++) Rod(b, new Vector3(0, -.9f, 0), new Vector3(i * .08f, -.96f, .13f), .03f, .008f, 4);
                break;
        }
    }

    // 风蚀石峡: gravel puppets with brass rivets, and the split-wing stone griffin.
    private static void Canyon(MeshBuilderClass b, bool boss, int bone, Palette p)
    {
        Color beak = Rgb(.93f, .88f, .72f), cloth = Rgb(.84f, .30f, .14f);
        if (boss)
        {
            switch (bone)
            {
                case Body:
                    Matte(b, p.body); Ball(b, Vector3.zero, new Vector3(.6f, .6f, 1.3f), 2);
                    Matte(b, p.light);
                    for (int i = 0; i < 3; i++)
                        for (int side = -1; side <= 1; side += 2)
                            Slab(b, new Vector3(side * .45f, .35f - i * .3f, -.5f + i * .12f), new Vector3(.42f, .06f, .58f), new Vector3(0, 0, -side * 40f), .3f);
                    Matte(b, p.dark); Ball(b, new Vector3(0, -.25f, .95f), new Vector3(.5f, .45f, .45f), 1);
                    Glow(b, p.glow); Ball(b, new Vector3(0, -.3f, 1.28f), new Vector3(.17f, .15f, .1f), 1);
                    Matte(b, p.body); Rod(b, new Vector3(0, .15f, -1.2f), new Vector3(0, -.1f, -1.9f), .12f, .05f, 6);
                    Matte(b, p.light); Gem(b, new Vector3(0, -.14f, -2f), new Vector3(.2f, .2f, .3f), new Vector3(-90f, 0, 0));
                    break;
                case Head:
                    Matte(b, p.dark); Rod(b, new Vector3(0, -.7f, -.05f), new Vector3(0, -.1f, 0), .24f, .18f, 7);
                    Matte(b, p.body); Ball(b, new Vector3(0, .1f, .1f), new Vector3(.3f, .3f, .4f), 1, .05f);
                    Matte(b, beak); Gem(b, new Vector3(0, .04f, .46f), new Vector3(.13f, .13f, .28f), new Vector3(90f, 0, 0));
                    Matte(b, p.dark); Slab(b, new Vector3(0, .24f, .2f), new Vector3(.5f, .06f, .2f), Vector3.zero, .3f); Gem(b, new Vector3(0, .4f, -.05f), new Vector3(.06f, .28f, .04f), new Vector3(-30f, 0, 0));
                    Glow(b, p.eye); Ball(b, new Vector3(-.17f, .18f, .26f), new Vector3(.04f, .04f, .03f), 0); Ball(b, new Vector3(.17f, .18f, .26f), new Vector3(.04f, .04f, .03f), 0);
                    break;
                case ArmL: case ArmR: case LegL: case LegR:
                {
                    bool hind = bone == LegL || bone == LegR;
                    int side = bone == ArmL || bone == LegL ? -1 : 1;
                    float reach = hind ? 1.46f : 1.4f;
                    Matte(b, p.body);
                    if (hind) Ball(b, new Vector3(0, -.12f, 0), new Vector3(.22f, .36f, .34f), 1);
                    Limb(b, new Vector3(0, -.74f, hind ? .1f : .04f), new Vector3(0, -reach, 0), .12f, .08f, p.body, p.light);
                    Matte(b, p.light);
                    if (hind) Slab(b, new Vector3(0, -reach - .02f, .1f), new Vector3(.22f, .1f, .32f), Vector3.zero, .25f);
                    else for (int i = -1; i <= 1; i++) Rod(b, new Vector3(i * .07f, -reach, .05f), new Vector3(i * .09f, -reach - .06f, .26f), .03f, .006f, 4);
                    Matte(b, cloth); Hoop(b, new Vector3(0, -.6f, 0), .1f, .014f, Vector3.zero, 10);
                    break;
                }
                case ExtraA: case ExtraB:
                {
                    int side = bone == ExtraA ? -1 : 1;
                    Matte(b, p.dark); Rod(b, Vector3.zero, new Vector3(side * .6f, .25f, -.05f), .1f, .07f, 5);
                    Matte(b, p.light);
                    for (int i = 0; i < 5; i++)
                        Blade(b, new Vector3(side * .5f, .2f, -.05f), new Vector3(side * (1.7f + i * .12f), .62f - i * .24f, -.28f - i * .12f), .16f, .02f, true);
                    Matte(b, p.dark); Blade(b, new Vector3(side * .4f, .24f, .02f), new Vector3(side * 1.3f, .95f, -.1f), .14f, .02f, true);
                    break;
                }
            }
            return;
        }
        switch (bone)
        {
            case Body:
                Matte(b, p.body); Rock(b, new Vector3(0, .3f, 0), new Vector3(.3f, .27f, .22f), .2f); Rock(b, new Vector3(0, -.02f, 0), new Vector3(.24f, .2f, .19f), .18f);
                Metal(b, p.trim); Hoop(b, new Vector3(0, .1f, 0), .22f, .022f, Vector3.zero, 12);
                for (int i = 0; i < 4; i++) Ball(b, new Vector3((i < 2 ? -1 : 1) * .2f, i % 2 == 0 ? .38f : .16f, .15f), new Vector3(.028f, .028f, .028f), 0);
                Matte(b, p.dark); Rod(b, new Vector3(.18f, .08f, .1f), new Vector3(.2f, -.3f, .14f), .012f, .012f, 4); Hoop(b, new Vector3(.2f, -.32f, .14f), .04f, .012f, new Vector3(0, 0, 90f), 8);
                Glow(b, p.glow); Ball(b, new Vector3(0, .32f, .21f), new Vector3(.07f, .05f, .04f), 1);
                break;
            case Head:
                Matte(b, p.light); Slab(b, new Vector3(0, .16f, 0), new Vector3(.3f, .26f, .28f), Vector3.zero, .2f);
                Matte(b, p.body); Slab(b, new Vector3(0, .25f, .1f), new Vector3(.34f, .06f, .12f), new Vector3(12f, 0, 0), .3f);
                Glow(b, p.eye); Slab(b, new Vector3(0, .15f, .148f), new Vector3(.2f, .035f, .012f), Vector3.zero, .4f, 1);
                Metal(b, p.trim); Rod(b, new Vector3(0, .3f, .1f), new Vector3(0, .35f, .16f), .035f, .03f, 6);
                Glow(b, p.glow); Ball(b, new Vector3(0, .36f, .18f), new Vector3(.03f, .03f, .02f), 0);
                break;
            case ArmL: case ArmR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.6f, .05f), .085f, .065f, p.body, p.light);
                Metal(b, p.trim); Ball(b, new Vector3(0, -.3f, .02f), new Vector3(.075f, .075f, .075f), 0);
                Matte(b, p.body); Slab(b, new Vector3(0, -.66f, .06f), new Vector3(.13f, .13f, .13f), Vector3.zero, .3f);
                break;
            case LegL: case LegR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.46f, .03f), new Vector3(0, -.9f, 0), .11f, .085f, p.body, p.light);
                Metal(b, p.trim); Ball(b, new Vector3(0, -.46f, .03f), new Vector3(.095f, .095f, .095f), 0);
                Matte(b, p.body); Slab(b, new Vector3(0, -.93f, .05f), new Vector3(.2f, .08f, .3f), Vector3.zero, .25f);
                break;
        }
    }

    // 沉潮回廊: tide-shell crabs, and the deep-bell jellyfish.
    private static void Tide(MeshBuilderClass b, bool boss, int bone, Palette p)
    {
        if (boss)
        {
            switch (bone)
            {
                case Body:
                    Gloss(b, p.body);
                    Vase(b, new[] { new Vector2(1.3f, -.58f), new Vector2(1.52f, -.3f), new Vector2(1.45f, .05f), new Vector2(1.2f, .38f), new Vector2(.8f, .6f), new Vector2(.35f, .72f), new Vector2(0, .75f) }, 20, Vector3.one);
                    Gloss(b, p.light);
                    Vase(b, new[] { new Vector2(0, -.1f), new Vector2(.5f, -.12f), new Vector2(1f, -.3f), new Vector2(1.12f, -.48f), new Vector2(1.3f, -.58f) }, 20, Vector3.one);
                    Metal(b, p.trim);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        Rod(b, new Vector3(0, .72f, 0), new Vector3(Mathf.Sin(a) * 1.5f, -.5f, Mathf.Cos(a) * 1.5f), .018f, .012f, 4);
                    }
                    Hoop(b, new Vector3(0, .78f, 0), .2f, .03f, Vector3.zero, 12);
                    Glow(b, p.glow); Ball(b, Vector3.zero, new Vector3(.42f, .3f, .42f), 1);
                    Glow(b, p.eye);
                    for (int i = 0; i < 8; i++) Ball(b, new Vector3(Mathf.Sin(i * Mathf.PI / 4f) * 1.46f, -.5f, Mathf.Cos(i * Mathf.PI / 4f) * 1.46f), new Vector3(.055f, .055f, .055f), 0);
                    break;
                case Head:
                    Metal(b, p.trim); Rod(b, new Vector3(0, .4f, 0), Vector3.zero, .02f, .02f, 4);
                    Glow(b, p.glow); Ball(b, new Vector3(0, -.1f, 0), new Vector3(.14f, .18f, .14f), 1);
                    break;
                case ArmL: case ArmR: case LegL: case LegR:
                {
                    int side = bone == ArmL || bone == LegL ? -1 : 1;
                    float front = bone == ArmL || bone == ArmR ? .2f : -.2f;
                    Gloss(b, p.dark);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 sway = new Vector3(side * (.12f + i * .1f), 0, front + i * .14f);
                        Rod(b, new Vector3(i * .07f, 0, i * .06f), new Vector3(sway.x, -.5f, sway.z), .05f, .035f, 5);
                        Rod(b, new Vector3(sway.x, -.5f, sway.z), new Vector3(sway.x * 1.6f, -1.05f, sway.z * 1.3f), .035f, .02f, 5);
                        Rod(b, new Vector3(sway.x * 1.6f, -1.05f, sway.z * 1.3f), new Vector3(sway.x * 2.2f, -1.6f, sway.z * 1.5f), .02f, .004f, 5);
                        Glow(b, p.eye); Ball(b, new Vector3(sway.x * 1.6f, -1.05f, sway.z * 1.3f), new Vector3(.03f, .03f, .03f), 0);
                        Gloss(b, p.dark);
                    }
                    break;
                }
                case ExtraA: case ExtraB:
                {
                    int side = bone == ExtraA ? -1 : 1;
                    Gloss(b, p.light);
                    for (int i = -1; i <= 1; i += 2) { Rod(b, Vector3.zero, new Vector3(side * .4f, -.9f, i * .12f), .05f, .02f, 5); Rod(b, new Vector3(side * .4f, -.9f, i * .12f), new Vector3(side * (.5f + i * .1f), -1.85f, i * .3f), .02f, .003f, 5); }
                    break;
                }
            }
            return;
        }
        switch (bone)
        {
            case Body:
                Gloss(b, p.body); Vase(b, new[] { new Vector2(.5f, 0), new Vector2(.52f, .04f), new Vector2(.46f, .16f), new Vector2(.34f, .28f), new Vector2(.18f, .36f), new Vector2(0, .38f) }, 16, Vector3.one);
                Matte(b, p.dark); Vase(b, new[] { new Vector2(0, -.06f), new Vector2(.4f, -.06f), new Vector2(.5f, 0) }, 16, Vector3.one);
                Matte(b, p.trim); Hoop(b, Vector3.zero, .5f, .025f, Vector3.zero, 20);
                Gloss(b, p.light);
                for (int i = 0; i < 5; i++)
                {
                    float a = -.9f + i * .45f;
                    Rod(b, new Vector3(0, .35f, -.08f), new Vector3(Mathf.Sin(a) * .3f, .16f, .16f + Mathf.Cos(a) * .24f), .018f, .006f, 4);
                }
                Glow(b, p.glow); Ball(b, new Vector3(0, .02f, .5f), new Vector3(.08f, .05f, .03f), 1);
                break;
            case Head:
                Matte(b, p.dark);
                for (int side = -1; side <= 1; side += 2)
                {
                    Rod(b, new Vector3(side * .07f, -.05f, 0), new Vector3(side * .11f, .16f, .09f), .02f, .016f, 4);
                    Glow(b, p.eye); Ball(b, new Vector3(side * .11f, .18f, .1f), new Vector3(.036f, .036f, .036f), 0);
                    Matte(b, p.dark);
                }
                break;
            case ArmL: case ArmR:
            {
                int side = bone == ArmL ? -1 : 1;
                Matte(b, p.body); Rod(b, Vector3.zero, new Vector3(side * .12f, -.02f, .28f), .07f, .06f, 6);
                Metal(b, p.trim); Ball(b, new Vector3(side * .12f, -.02f, .28f), new Vector3(.075f, .075f, .075f), 0);
                Gloss(b, p.light);
                Rod(b, new Vector3(side * .12f, -.03f, .28f), new Vector3(side * .2f, -.02f, .62f), .06f, .012f, 5);
                Rod(b, new Vector3(side * .12f, .03f, .28f), new Vector3(side * .14f, .1f, .58f), .05f, .01f, 5);
                break;
            }
            case LegL: case LegR:
            {
                int side = bone == LegL ? -1 : 1;
                Matte(b, p.dark);
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 knee = new Vector3(side * .32f, -.18f, i * .22f), foot = new Vector3(side * .42f, -.44f, i * .3f);
                    Rod(b, new Vector3(0, 0, i * .08f), knee, .028f, .02f, 4); Rod(b, knee, foot, .02f, .006f, 4);
                }
                break;
            }
            case ExtraA:
                Glow(b, p.glow);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.26f;
                    Vector3 knee = new Vector3(Mathf.Sin(a) * .1f, .16f, Mathf.Cos(a) * .1f);
                    Rod(b, new Vector3(Mathf.Sin(a) * .04f, 0, Mathf.Cos(a) * .04f), knee, .03f, .02f, 5);
                    Rod(b, knee, knee + new Vector3(Mathf.Sin(a + .4f) * .12f, .2f, Mathf.Cos(a + .4f) * .12f), .02f, .004f, 5);
                }
                Matte(b, p.trim); Ball(b, new Vector3(-.08f, .04f, .06f), new Vector3(.04f, .04f, .04f), 0); Ball(b, new Vector3(.09f, .04f, -.05f), new Vector3(.04f, .04f, .04f), 0);
                break;
        }
    }

    // 赤炉铸城: riveted forge puppets with ember grates; the master is the same iron at twice the size.
    private static void Forge(MeshBuilderClass b, bool boss, int bone, Palette p)
    {
        float s = boss ? 1.7f : 1f;
        if (boss) b.Push(Vector3.zero, Vector3.zero, Vector3.one * s);
        switch (bone)
        {
            case Body:
                Metal(b, p.body); Vase(b, new[] { new Vector2(.16f, 0), new Vector2(.24f, .1f), new Vector2(.26f, .3f), new Vector2(.24f, .5f), new Vector2(.16f, .56f) }, 12, Vector3.one);
                Metal(b, p.trim); Hoop(b, new Vector3(0, .12f, 0), .245f, .02f, Vector3.zero, 12); Hoop(b, new Vector3(0, .4f, 0), .25f, .02f, Vector3.zero, 12);
                Glow(b, p.glow); for (int i = 0; i < 3; i++) Slab(b, new Vector3(0, .2f + i * .05f, .25f), new Vector3(.14f, .02f, .012f), Vector3.zero, .4f, 1);
                Metal(b, p.dark); Rod(b, new Vector3(-.16f, .5f, -.05f), new Vector3(-.2f, .84f, -.08f), .05f, .045f, 6);
                Metal(b, p.trim); Hoop(b, new Vector3(-.2f, .84f, -.08f), .05f, .012f, Vector3.zero, 8);
                break;
            case Head:
                Metal(b, p.light); Slab(b, new Vector3(0, .15f, 0), new Vector3(.26f, .24f, .26f), Vector3.zero, .25f);
                Glow(b, p.eye); Slab(b, new Vector3(0, .17f, .135f), new Vector3(.16f, .03f, .012f), Vector3.zero, .4f, 1);
                Metal(b, p.trim); Slab(b, new Vector3(0, .29f, 0), new Vector3(.3f, .05f, .3f), Vector3.zero, .3f);
                break;
            case ArmL: case ArmR:
                Metal(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.6f, .05f), .08f, .07f, p.body, p.light);
                Metal(b, p.trim); Ball(b, new Vector3(0, -.3f, .02f), new Vector3(.085f, .085f, .085f), 0);
                Metal(b, p.light); Rod(b, new Vector3(.07f, -.05f, .02f), new Vector3(.07f, -.34f, .03f), .022f, .016f, 4);
                Metal(b, p.dark); Slab(b, new Vector3(0, -.68f, .04f), new Vector3(.11f, .15f, .13f), Vector3.zero, .25f);
                if (boss && bone == ArmR)
                {
                    // The master's hammer hangs from the right fist.
                    Matte(b, Rgb(.34f, .24f, .14f)); Rod(b, new Vector3(0, -.7f, -.25f), new Vector3(0, -.7f, .5f), .03f, .03f, 6);
                    Metal(b, p.dark); Slab(b, new Vector3(0, -.7f, .5f), new Vector3(.5f, .3f, .3f), Vector3.zero, .2f, 1);
                    Glow(b, p.glow); Slab(b, new Vector3(0, -.7f, .5f), new Vector3(.52f, .04f, .04f), Vector3.zero, .4f, 1);
                }
                break;
            case LegL: case LegR:
                Metal(b, p.body); Limb(b, new Vector3(0, -.46f, .03f), new Vector3(0, -.9f, 0), .1f, .085f, p.body, p.light);
                Metal(b, p.trim); Ball(b, new Vector3(0, -.46f, .03f), new Vector3(.1f, .1f, .1f), 0);
                Metal(b, p.dark); Slab(b, new Vector3(0, -.93f, .06f), new Vector3(.2f, .07f, .3f), Vector3.zero, .25f);
                break;
            case ExtraA: case ExtraB:
            {
                int side = bone == ExtraA ? -1 : 1;
                Metal(b, p.dark); Rod(b, Vector3.zero, new Vector3(side * .05f, .5f, -.04f), .07f, .06f, 6);
                Metal(b, p.trim); Hoop(b, new Vector3(side * .05f, .5f, -.04f), .062f, .014f, Vector3.zero, 8);
                Glow(b, p.glow); Ball(b, new Vector3(side * .05f, .5f, -.04f), new Vector3(.05f, .02f, .05f), 0);
                break;
            }
        }
        if (boss) b.Reset();
    }

    // 镜月行馆: porcelain-masked dancers with blade forearms; the master opens a fan of blades.
    private static void Manor(MeshBuilderClass b, bool boss, int bone, Palette p)
    {
        float s = boss ? 1.7f : 1f;
        if (boss) b.Push(Vector3.zero, Vector3.zero, Vector3.one * s);
        switch (bone)
        {
            case Body:
                Gloss(b, p.body); Vase(b, new[] { new Vector2(.36f, -.34f), new Vector2(.3f, -.2f), new Vector2(.22f, -.05f), new Vector2(.16f, .1f), new Vector2(.14f, .28f) }, 14, Vector3.one);
                Gloss(b, p.light); Vase(b, new[] { new Vector2(.14f, .28f), new Vector2(.17f, .4f), new Vector2(.2f, .5f), new Vector2(.13f, .56f) }, 12, Vector3.one);
                Gloss(b, p.trim); Hoop(b, new Vector3(0, .3f, 0), .165f, .025f, Vector3.zero, 14); Slab(b, new Vector3(.1f, .12f, .16f), new Vector3(.08f, .34f, .012f), new Vector3(0, 0, 8f), .2f, 1);
                Hoop(b, new Vector3(0, .55f, 0), .14f, .03f, Vector3.zero, 14);
                Glow(b, p.glow); Ball(b, new Vector3(0, .42f, .17f), new Vector3(.05f, .05f, .03f), 1);
                break;
            case Head:
                Gloss(b, p.light); Ball(b, new Vector3(0, .16f, 0), new Vector3(.13f, .17f, .13f), 2);
                Gloss(b, p.dark); Ball(b, new Vector3(0, .16f, -.06f), new Vector3(.14f, .18f, .12f), 1);
                Glow(b, p.trim); Slab(b, new Vector3(.03f, .16f, .125f), new Vector3(.008f, .16f, .006f), new Vector3(0, 0, 6f), .4f, 1);
                Gloss(b, p.trim); Gem(b, new Vector3(0, .31f, .02f), new Vector3(.05f, .08f, .03f), Vector3.zero);
                Glow(b, p.eye); Ball(b, new Vector3(-.05f, .2f, .115f), new Vector3(.018f, .022f, .012f), 0); Ball(b, new Vector3(.05f, .2f, .115f), new Vector3(.018f, .022f, .012f), 0);
                break;
            case ArmL: case ArmR:
                Gloss(b, p.light); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.6f, .05f), .05f, .04f, p.light, p.light);
                Gloss(b, p.trim); Hoop(b, new Vector3(0, -.3f, .02f), .058f, .014f, Vector3.zero, 10);
                Metal(b, p.light); Blade(b, new Vector3(0, -.52f, .05f), new Vector3(0, -.96f, .13f), .045f, .012f);
                break;
            case LegL: case LegR:
                Gloss(b, p.body); Limb(b, new Vector3(0, -.46f, .03f), new Vector3(0, -.9f, 0), .07f, .05f, p.body, p.body);
                Gloss(b, p.trim); Gem(b, new Vector3(0, -.93f, .08f), new Vector3(.07f, .07f, .16f), new Vector3(90f, 0, 0));
                break;
            case ExtraA: case ExtraB:
            {
                int side = bone == ExtraA ? -1 : 1;
                Metal(b, p.light);
                for (int i = 0; i < 4; i++) Blade(b, Vector3.zero, new Vector3(side * (.3f + i * .16f), .9f - i * .2f, -.2f), .05f, .012f, true);
                Gloss(b, p.trim); Ball(b, Vector3.zero, new Vector3(.07f, .07f, .07f), 0);
                break;
            }
        }
        if (boss) b.Reset();
    }

    // 雷冠高塔: storm wardens in plated slate with conductor coils; the herald still carries broken wings.
    private static void Tower(MeshBuilderClass b, bool boss, int bone, Palette p)
    {
        float s = boss ? 1.7f : 1f;
        if (boss) b.Push(Vector3.zero, Vector3.zero, Vector3.one * s);
        switch (bone)
        {
            case Body:
                Metal(b, p.body); Slab(b, new Vector3(0, .26f, 0), new Vector3(.42f, .52f, .26f), Vector3.zero, .25f);
                Metal(b, p.light); Slab(b, new Vector3(0, .36f, .14f), new Vector3(.3f, .22f, .04f), Vector3.zero, .3f);
                Metal(b, p.trim); Hoop(b, new Vector3(0, .02f, 0), .22f, .02f, Vector3.zero, 12); Hoop(b, new Vector3(0, .5f, 0), .2f, .02f, Vector3.zero, 12);
                Glow(b, p.glow); Ball(b, new Vector3(0, .28f, .17f), new Vector3(.05f, .05f, .03f), 1);
                break;
            case Head:
                Metal(b, p.light); Slab(b, new Vector3(0, .16f, 0), new Vector3(.24f, .24f, .24f), Vector3.zero, .25f);
                Glow(b, p.eye); Slab(b, new Vector3(0, .17f, .125f), new Vector3(.16f, .03f, .012f), Vector3.zero, .4f, 1);
                Metal(b, p.trim); Rod(b, new Vector3(0, .28f, 0), new Vector3(0, .48f, 0), .03f, .004f, 5);
                break;
            case ArmL: case ArmR:
                Metal(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.6f, .05f), .07f, .055f, p.body, p.light);
                Metal(b, p.trim); Ball(b, new Vector3(0, -.3f, .02f), new Vector3(.075f, .075f, .075f), 0);
                for (int i = 0; i < 2; i++) Hoop(b, new Vector3(0, -.4f - i * .1f, .03f), .065f, .012f, new Vector3(90f, 0, 0), 10);
                if (boss && bone == ArmR)
                {
                    Metal(b, p.dark); Rod(b, new Vector3(0, -.62f, -.3f), new Vector3(0, -.62f, .95f), .018f, .018f, 6);
                    Rod(b, new Vector3(-.035f, -.62f, .95f), new Vector3(-.035f, -.62f, 1.22f), .012f, .004f, 4);
                    Rod(b, new Vector3(.035f, -.62f, .95f), new Vector3(.035f, -.62f, 1.22f), .012f, .004f, 4);
                    Glow(b, p.glow); Gem(b, new Vector3(0, -.62f, 1.1f), new Vector3(.07f, .07f, .2f), new Vector3(90f, 0, 0));
                }
                break;
            case LegL: case LegR:
                Metal(b, p.body); Limb(b, new Vector3(0, -.46f, .03f), new Vector3(0, -.9f, 0), .085f, .065f, p.body, p.light);
                Metal(b, p.light); Slab(b, new Vector3(0, -.68f, .03f), new Vector3(.13f, .3f, .15f), Vector3.zero, .25f);
                Metal(b, p.dark); Slab(b, new Vector3(0, -.93f, .06f), new Vector3(.18f, .07f, .28f), Vector3.zero, .25f);
                break;
            case ExtraA: case ExtraB:
            {
                int side = bone == ExtraA ? -1 : 1;
                Metal(b, p.dark);
                for (int i = 0; i < 3; i++) Blade(b, Vector3.zero, new Vector3(side * (.35f + i * .22f), .55f - i * .3f, -.35f - i * .08f), .13f, .02f, true);
                Glow(b, p.glow); Ball(b, Vector3.zero, new Vector3(.05f, .05f, .05f), 0);
                break;
            }
        }
        if (boss) b.Reset();
    }

    // 归灯圣所: charcoal-robed keepers with brass masks and lanterns; the last keeper wears the seven-ray halo.
    private static void Sanctum(MeshBuilderClass b, bool boss, int bone, Palette p)
    {
        float s = boss ? 1.7f : 1f;
        if (boss) b.Push(Vector3.zero, Vector3.zero, Vector3.one * s);
        Color red = Rgb(.55f, .12f, .10f);
        switch (bone)
        {
            case Body:
                Matte(b, p.body); Vase(b, new[] { new Vector2(.36f, -.34f), new Vector2(.32f, -.2f), new Vector2(.24f, -.02f), new Vector2(.18f, .16f), new Vector2(.17f, .34f) }, 12, Vector3.one);
                Matte(b, p.dark); Ball(b, new Vector3(0, .5f, 0), new Vector3(.24f, .12f, .18f), 1);
                Metal(b, p.trim); Hoop(b, new Vector3(0, .55f, 0), .15f, .02f, Vector3.zero, 12);
                Matte(b, red); Slab(b, new Vector3(0, .2f, .17f), new Vector3(.1f, .4f, .012f), new Vector3(0, 0, 6f), .2f, 1);
                Glow(b, p.glow); Ball(b, new Vector3(0, .4f, .17f), new Vector3(.05f, .05f, .03f), 1);
                break;
            case Head:
                Matte(b, p.dark); Ball(b, new Vector3(0, .14f, -.05f), new Vector3(.16f, .2f, .14f), 1);
                Metal(b, p.trim); Vase(b, new[] { new Vector2(.05f, -.02f), new Vector2(.12f, .02f), new Vector2(.13f, .1f), new Vector2(.09f, .22f), new Vector2(0, .3f) }, 6, Vector3.one);
                Glow(b, p.eye); Ball(b, new Vector3(-.045f, .14f, .1f), new Vector3(.016f, .02f, .012f), 0); Ball(b, new Vector3(.045f, .14f, .1f), new Vector3(.016f, .02f, .012f), 0);
                break;
            case ArmL:
                Matte(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.6f, .05f), .07f, .05f, p.body, p.body);
                Metal(b, p.trim); Hoop(b, new Vector3(0, -.58f, .05f), .06f, .014f, new Vector3(90f, 0, 0), 10);
                // The lantern hangs under the off hand.
                Metal(b, p.trim); Hoop(b, new Vector3(0, -.72f, .06f), .05f, .01f, new Vector3(90f, 0, 0), 10);
                for (int i = 0; i < 4; i++) Rod(b, new Vector3(Mathf.Sin(i * 1.57f) * .06f, -.74f, .06f + Mathf.Cos(i * 1.57f) * .06f), new Vector3(Mathf.Sin(i * 1.57f) * .06f, -.94f, .06f + Mathf.Cos(i * 1.57f) * .06f), .008f, .008f, 4);
                Glow(b, p.glow); Ball(b, new Vector3(0, -.84f, .06f), new Vector3(.05f, .07f, .05f), 1);
                break;
            case ArmR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.6f, .05f), .07f, .05f, p.body, p.body);
                Metal(b, p.trim); Hoop(b, new Vector3(0, -.58f, .05f), .06f, .014f, new Vector3(90f, 0, 0), 10);
                Metal(b, p.trim); Slab(b, new Vector3(0, -.62f, .09f), new Vector3(.16f, .03f, .03f), Vector3.zero, .4f, 1);
                Metal(b, p.light); Blade(b, new Vector3(0, -.62f, .1f), new Vector3(0, -.62f, .82f), .04f, .01f);
                break;
            case LegL: case LegR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.46f, .03f), new Vector3(0, -.9f, 0), .08f, .06f, p.body, p.body);
                break;
            case ExtraA:
                // Seven rays for the seven lanterns; it turns slowly above the keeper.
                Metal(b, p.trim); Hoop(b, Vector3.zero, .34f, .016f, new Vector3(90f, 0, 0), 28);
                Glow(b, p.glow);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * Mathf.PI * 2f / 7f;
                    Gem(b, new Vector3(Mathf.Sin(a) * .4f, Mathf.Cos(a) * .4f, 0), new Vector3(.05f, .11f, .02f), new Vector3(0, 0, -a * Mathf.Rad2Deg));
                }
                break;
            case ExtraB:
                Matte(b, red); Blade(b, Vector3.zero, new Vector3(0, -.9f, -.3f), .34f, .03f, true);
                break;
        }
        if (boss) b.Reset();
    }

    // Role kits on regular enemies: heavy shield, ranged focus, elite crest.
    internal static void BuildKit(MeshBuilderClass b, int chapter, int kind)
    {
        Palette p = Look(chapter);
        switch (kind)
        {
            case Shield:
                if (chapter == 3)
                {
                    Gloss(b, p.trim);
                    Vase(b, new[] { new Vector2(.34f, 0), new Vector2(.3f, .03f), new Vector2(.2f, .07f), new Vector2(0, .1f) }, 12, Vector3.one, .26f);
                    Gloss(b, p.light); Hoop(b, Vector3.zero, .34f, .02f, Vector3.zero, 16);
                }
                else
                {
                    Matte(b, p.body); Vase(b, new[] { new Vector2(.3f, 0), new Vector2(.3f, .03f), new Vector2(.26f, .06f), new Vector2(0, .085f) }, 12, Vector3.one);
                    Metal(b, p.trim); Hoop(b, Vector3.zero, .3f, .02f, Vector3.zero, 16); Ball(b, new Vector3(0, .09f, 0), new Vector3(.07f, .04f, .07f), 1);
                }
                Glow(b, p.glow); Ball(b, new Vector3(0, .09f, 0), new Vector3(.03f, .015f, .03f), 0);
                break;
            case Caster:
                Metal(b, p.trim); Rod(b, new Vector3(0, 0, -.1f), new Vector3(0, 0, .5f), .018f, .014f, 6);
                for (int i = 0; i < 3; i++) Hoop(b, new Vector3(0, 0, .08f + i * .12f), .03f, .008f, new Vector3(90f, 0, 0), 10);
                Glow(b, p.glow); Gem(b, new Vector3(0, 0, .56f), new Vector3(.06f, .06f, .16f), new Vector3(90f, 0, 0));
                break;
            default:
                Metal(b, p.trim);
                for (int i = -1; i <= 1; i++) Rod(b, new Vector3(i * .08f, .28f, -.02f), new Vector3(i * .17f, .52f + (1 - Mathf.Abs(i)) * .1f, -.04f), .022f, .006f, 5);
                Glow(b, p.glow); Gem(b, new Vector3(0, .36f, .05f), new Vector3(.05f, .09f, .03f), Vector3.zero);
                break;
        }
    }


    // ---------------------------------------------------------------- species
    // Every chapter has creatures of its own (2026-12-25). A species is built on one of a few bodies, by the numbers
    // that tell its own of the rest of its chapter: a chapter's own puppet with something added, a spore sac on a stalk,
    // a beast in a shell, a bird, a thing that floats, a hound, a lump of slag, a vent built into a wall. The species'
    // number is chapter × 4 + place, as the authority's tables have it; its model's place is that less four, and the
    // guardians' models follow the species. A bone's mesh hangs from its pivot as every bone's does, the runtime poses it.
    private const int FormPuppet = 0, FormSac = 1, FormBeast = 2, FormBird = 3, FormFloater = 4, FormHound = 5, FormBlob = 6, FormVent = 7, FormCrab = 8,
        FormWarden = 9, FormDrowned = 10;
    private static int FormOf(int species)
    {
        switch (species)
        {
            case 5: return FormSac;
            case 6: return FormBeast;
            case 7: return FormWarden;
            case 9: case 25: return FormBird;
            case 12: case 15: return FormCrab;
            case 13: case 22: case 26: return FormFloater;
            case 14: return FormDrowned;
            case 16: return FormBlob;
            case 18: return FormVent;
            case 21: return FormHound;
            default: return FormPuppet;
        }
    }
    // The part a species loses at a break: -1 none, 0 a shield on its left arm, 1 a focus in its right, 2 a crest on its head.
    // The authority keeps the same table (SLHCombat.speciesKit); the validator sees that they agree.
    internal static readonly int[] SpeciesKits = { -1, -1, -1, -1, -1, 1, 0, 2, 0, 1, 1, 2, 0, 1, 1, 2, -1, 0, -1, 2, -1, -1, 1, 2, 1, 1, 1, 2, -1, -1, -1, 0 };
    internal static int SpeciesKit(int species) { return species >= 0 && species < SpeciesKits.Length ? SpeciesKits[species] : -1; }

    internal static int SpeciesGait(int species)
    {
        int form = FormOf(species);
        if (form == FormBeast || form == FormHound) return 1;
        if (form == FormFloater) return 2;
        if (form == FormBird) return 4;
        if (form == FormCrab) return 3;
        return 0;
    }

    // Which joints a species has: a vent is a block with a nozzle and no limbs (its body and head are drawn: with them
    // left out it stood in the world as a ring with nothing on it, ClientSim 2026-12-26), a lump no head, a bird no
    // second ornament.
    internal static bool SpeciesUsed(int species, int bone)
    {
        int form = FormOf(species);
        if (bone == Body || bone == Head) return !(form == FormBlob && bone == Head);
        if (bone < ExtraA) return form != FormVent;
        switch (form)
        {
            case FormSac: return bone == ExtraA;
            case FormBeast: case FormFloater: case FormWarden: return true;
            case FormBird: case FormHound: case FormBlob: case FormVent: return bone == ExtraA;
            case FormCrab: return bone == ExtraA || (species == 15 && bone == ExtraB);
            case FormDrowned: return false;
            default:
                // A chapter's own puppet, with what this species adds: a thrower's heap of stones, a captain's cape, a
                // foreman's vents, a mirror behind a fencer's head, a guard's coils, a knight's plume.
                if (species == 10) return bone == ExtraA;
                if (species == 11) return bone == ExtraB;
                if (species == 19 || species == 24) return true;
                if (species == 23 || species == 27) return bone == ExtraA;
                return false;
        }
    }

    internal static Vector3 SpeciesPivot(int species, int bone)
    {
        int chapter = species / 4, form = FormOf(species);
        if (form == FormSac)
        {
            switch (bone)
            {
                case Body: return new Vector3(0, .5f, 0);
                case Head: return new Vector3(0, .66f, .02f);
                case ArmL: return new Vector3(-.26f, .48f, .08f);
                case ArmR: return new Vector3(.26f, .48f, .08f);
                case LegL: return new Vector3(-.16f, .14f, .02f);
                case LegR: return new Vector3(.16f, .14f, .02f);
                default: return new Vector3(0, .98f, 0);
            }
        }
        if (form == FormBeast)
        {
            switch (bone)
            {
                case Body: return new Vector3(0, .78f, 0);
                case Head: return new Vector3(0, .82f, .72f);
                case ArmL: return new Vector3(-.26f, .72f, .48f);
                case ArmR: return new Vector3(.26f, .72f, .48f);
                case LegL: return new Vector3(-.28f, .74f, -.5f);
                case LegR: return new Vector3(.28f, .74f, -.5f);
                case ExtraA: return new Vector3(0, .98f, .02f);
                default: return new Vector3(0, .72f, -.68f);
            }
        }
        if (form == FormBird)
        {
            switch (bone)
            {
                case Body: return new Vector3(0, 1f, 0);
                case Head: return new Vector3(0, .3f, .26f);
                case ArmL: return new Vector3(-.18f, .14f, .02f);
                case ArmR: return new Vector3(.18f, .14f, .02f);
                case LegL: return new Vector3(-.08f, -.22f, 0);
                case LegR: return new Vector3(.08f, -.22f, 0);
                default: return new Vector3(0, .12f, -.3f);
            }
        }
        if (form == FormFloater)
        {
            switch (bone)
            {
                case Body: return new Vector3(0, 1.1f, 0);
                case Head: return new Vector3(0, .34f, 0);
                case ArmL: return new Vector3(-.2f, .1f, .14f);
                case ArmR: return new Vector3(.2f, .1f, .14f);
                case LegL: return new Vector3(-.2f, .1f, -.14f);
                case LegR: return new Vector3(.2f, .1f, -.14f);
                case ExtraA: return new Vector3(-.36f, .2f, 0);
                default: return new Vector3(.36f, .2f, 0);
            }
        }
        if (form == FormHound)
        {
            switch (bone)
            {
                case Body: return new Vector3(0, .62f, 0);
                case Head: return new Vector3(0, .06f, .5f);
                case ArmL: return new Vector3(-.14f, .56f, .36f);
                case ArmR: return new Vector3(.14f, .56f, .36f);
                case LegL: return new Vector3(-.14f, .58f, -.38f);
                case LegR: return new Vector3(.14f, .58f, -.38f);
                default: return new Vector3(0, .1f, -.48f);
            }
        }
        if (form == FormBlob)
        {
            switch (bone)
            {
                case Body: return new Vector3(0, .5f, 0);
                case ArmL: return new Vector3(-.42f, .02f, .08f);
                case ArmR: return new Vector3(.42f, .02f, .08f);
                case LegL: return new Vector3(-.16f, -.3f, .04f);
                case LegR: return new Vector3(.16f, -.3f, .04f);
                default: return new Vector3(0, .4f, 0);
            }
        }
        if (form == FormVent)
        {
            if (bone == Head) return new Vector3(0, .12f, .5f);
            return bone == ExtraA ? new Vector3(0, .36f, -.1f) : new Vector3(0, .6f, 0);
        }
        if (form == FormWarden) return Pivot(1, false, bone) * 1.25f + (bone >= ExtraA ? new Vector3(bone == ExtraA ? -.14f : .14f, .25f, -.1f) : Vector3.zero);
        // A crab keeps its chapter's layout; the drowned guard, a biped in the crabs' chapter, stands as any puppet does.
        if (form == FormCrab) return bone == ExtraB ? new Vector3(0, 1f, -.3f) : Pivot(chapter, false, bone);
        return Pivot(form == FormDrowned ? 1 : chapter, false, bone);
    }

    internal static string SpeciesBoneMesh(int species, int bone) { return "S" + species + "_" + BoneNames[bone]; }

    internal static void BuildSpeciesBone(MeshBuilderClass b, int species, int bone)
    {
        int chapter = species / 4;
        Palette p = Look(chapter);
        int form = FormOf(species);
        switch (form)
        {
            case FormSac: Sac(b, bone, p); break;
            case FormBeast: Beast(b, bone, p); break;
            case FormBird: Bird(b, bone, p, species == 25); break;
            case FormFloater: Floater(b, bone, p, species); break;
            case FormHound: Hound(b, bone, p); break;
            case FormBlob: Blob(b, bone, p); break;
            case FormVent: Vent(b, bone, p); break;
            case FormWarden: Warden(b, bone, p); break;
            case FormDrowned: Drowned(b, bone, p); break;
            case FormCrab:
                Tide(b, false, bone, p);
                if (species == 15 && bone == ExtraB) Wheel(b, p);
                break;
            default:
                // The chapter's own puppet, as its regular was built, and what this species adds.
                Puppet(b, chapter, bone, p);
                Added(b, species, bone, p);
                break;
        }
    }

    private static void Puppet(MeshBuilderClass b, int chapter, int bone, Palette p)
    {
        switch (chapter)
        {
            case 1: Forest(b, false, bone, p); break;
            case 2: Canyon(b, false, bone, p); break;
            case 3: Tide(b, false, bone, p); break;
            case 4: Forge(b, false, bone, p); break;
            case 5: Manor(b, false, bone, p); break;
            case 6: Tower(b, false, bone, p); break;
            default: Sanctum(b, false, bone, p); break;
        }
    }

    // What a species adds to its chapter's puppet: the thrower's heap of stones on its back and its great hands, the
    // captain's cape, the foreman's hammer and the vents on its back, the mirror fencer's two mirrors, the charged guard's
    // coils, the knight's lance and plume. The fencer, the soldier and the last echo add nothing: their puppets are their own.
    private static void Added(MeshBuilderClass b, int species, int bone, Palette p)
    {
        int side = bone == ArmL ? -1 : bone == ArmR ? 1 : 0;
        switch (species)
        {
            case 10:
                if (bone == ExtraA)
                {
                    Matte(b, p.body); Rock(b, new Vector3(0, .06f, 0), new Vector3(.24f, .16f, .2f), .25f); Rock(b, new Vector3(.1f, .16f, -.04f), new Vector3(.14f, .12f, .14f), .25f);
                    Rock(b, new Vector3(-.12f, .14f, .02f), new Vector3(.13f, .12f, .13f), .25f);
                }
                else if (side != 0) { Matte(b, p.dark); Ball(b, new Vector3(0, -.68f, .07f), new Vector3(.12f, .12f, .12f), 0); }
                break;
            case 11:
                if (bone == ExtraB) { Matte(b, Rgb(.84f, .30f, .14f)); Blade(b, Vector3.zero, new Vector3(0, -.95f, -.12f), .42f, .02f, true); }
                break;
            case 19:
                if (bone == ExtraA || bone == ExtraB)
                {
                    Metal(b, p.dark); Rod(b, Vector3.zero, new Vector3(side * .05f, .4f, -.04f), .07f, .06f, 6);
                    Glow(b, p.glow); Ball(b, new Vector3(side * .05f, .4f, -.04f), new Vector3(.05f, .02f, .05f), 0);
                }
                else if (bone == ArmR)
                {
                    // The hammer hangs from the right fist, and sticks in the ground after the second blow.
                    Matte(b, Rgb(.34f, .24f, .14f)); Rod(b, new Vector3(0, -.7f, -.25f), new Vector3(0, -.7f, .5f), .03f, .03f, 6);
                    Metal(b, p.dark); Slab(b, new Vector3(0, -.7f, .5f), new Vector3(.5f, .3f, .3f), Vector3.zero, .2f, 1);
                    Glow(b, p.glow); Slab(b, new Vector3(0, -.7f, .5f), new Vector3(.52f, .04f, .04f), Vector3.zero, .4f, 1);
                }
                break;
            case 23:
                if (bone == ExtraA || bone == ExtraB)
                {
                    Gloss(b, Rgb(.9f, .92f, .98f)); Slab(b, new Vector3(side * .1f, -.1f, 0), new Vector3(.22f, .3f, .02f), new Vector3(0, side * 20f, 0), .3f, 1);
                }
                break;
            case 24:
                if (bone == ExtraA || bone == ExtraB)
                {
                    Metal(b, p.trim);
                    for (int i = 0; i < 3; i++) Hoop(b, new Vector3(0, .06f + i * .12f, 0), .12f, .015f, new Vector3(90f, 0, 0), 12);
                    Glow(b, p.glow); Ball(b, new Vector3(0, .42f, 0), new Vector3(.05f, .05f, .05f), 0);
                }
                break;
            case 27:
                if (bone == ArmR)
                {
                    Metal(b, p.dark); Rod(b, new Vector3(0, -.62f, -.5f), new Vector3(0, -.62f, 1.5f), .018f, .012f, 6);
                    Glow(b, p.glow); Gem(b, new Vector3(0, -.62f, 1.62f), new Vector3(.06f, .06f, .22f), new Vector3(90f, 0, 0));
                }
                else if (bone == ExtraA) { Matte(b, Rgb(.84f, .30f, .14f)); Blade(b, Vector3.zero, new Vector3(0, .36f, -.18f), .12f, .03f, true); }
                break;
        }
    }

    // A spore sac on a stalk: a bulb that swells with what it spits, fronds for arms and roots for legs, and pods above.
    private static void Sac(MeshBuilderClass b, int bone, Palette p)
    {
        int side = bone == ArmL || bone == LegL ? -1 : 1;
        switch (bone)
        {
            case Body:
                Matte(b, p.dark); Rod(b, new Vector3(0, -.02f, 0), new Vector3(0, .2f, .02f), .09f, .12f, 6);
                for (int i = 0; i < 3; i++) { float a = i * 2.09f; Rod(b, new Vector3(0, 0, 0), new Vector3(Mathf.Sin(a) * .2f, -.12f, .1f + Mathf.Cos(a) * .12f), .05f, .02f, 5); }
                Matte(b, p.trim); Blade(b, new Vector3(0, .05f, 0), new Vector3(.22f, .3f, .1f), .08f, .02f, true); Blade(b, new Vector3(0, .02f, 0), new Vector3(-.2f, .24f, .08f), .07f, .02f, true);
                break;
            case Head:
                Gloss(b, p.light); Ball(b, Vector3.zero, new Vector3(.3f, .32f, .28f), 2, .06f);
                Glow(b, p.glow); Ball(b, new Vector3(.12f, .1f, .2f), new Vector3(.05f, .05f, .04f), 0); Ball(b, new Vector3(-.1f, .04f, .24f), new Vector3(.04f, .04f, .03f), 0); Ball(b, new Vector3(.02f, -.08f, -.24f), new Vector3(.04f, .04f, .03f), 0);
                Matte(b, p.dark); Slab(b, new Vector3(0, -.08f, .26f), new Vector3(.16f, .04f, .02f), Vector3.zero, .4f, 1);
                break;
            case ArmL: case ArmR:
                Matte(b, p.trim); Rod(b, Vector3.zero, new Vector3(side * .25f, -.25f, .1f), .035f, .02f, 5);
                Blade(b, new Vector3(side * .2f, -.18f, .08f), new Vector3(side * .42f, -.1f, .2f), .07f, .02f, true);
                break;
            case LegL: case LegR:
                Matte(b, p.dark); Rod(b, Vector3.zero, new Vector3(side * .1f, -.12f, .06f), .05f, .03f, 5);
                break;
            default:
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.09f;
                    Vector3 tip = new Vector3(Mathf.Sin(a) * .14f, .22f, Mathf.Cos(a) * .14f);
                    Matte(b, p.dark); Rod(b, Vector3.zero, tip, .012f, .008f, 4);
                    Glow(b, p.glow); Ball(b, tip, new Vector3(.05f, .05f, .05f), 0);
                }
                break;
        }
    }

    // A beast in a mossy shell, low and broad, with tusks and a tufted tail.
    private static void Beast(MeshBuilderClass b, int bone, Palette p)
    {
        Color leaf = Rgb(.30f, .58f, .26f), leafLight = Rgb(.56f, .80f, .36f);
        int side = bone == ArmL || bone == LegL ? -1 : 1;
        switch (bone)
        {
            case Body:
                Matte(b, p.body); Ball(b, Vector3.zero, new Vector3(.42f, .34f, .66f), 2);
                Matte(b, p.dark); Rod(b, new Vector3(0, .25f, -.5f), new Vector3(0, .3f, .45f), .06f, .05f, 5);
                Glow(b, p.glow); Ball(b, new Vector3(0, -.12f, .5f), new Vector3(.07f, .07f, .04f), 0);
                break;
            case Head:
                Matte(b, p.body); Rock(b, new Vector3(0, -.02f, .12f), new Vector3(.24f, .2f, .3f), .12f);
                Matte(b, leaf); Rock(b, new Vector3(0, .14f, .06f), new Vector3(.2f, .1f, .22f), .2f);
                Glow(b, p.eye); Ball(b, new Vector3(-.11f, .02f, .3f), new Vector3(.03f, .03f, .02f), 0); Ball(b, new Vector3(.11f, .02f, .3f), new Vector3(.03f, .03f, .02f), 0);
                Matte(b, p.light); Gem(b, new Vector3(-.12f, -.1f, .3f), new Vector3(.03f, .1f, .03f), new Vector3(0, 0, 30f)); Gem(b, new Vector3(.12f, -.1f, .3f), new Vector3(.03f, .1f, .03f), new Vector3(0, 0, -30f));
                break;
            case ArmL: case ArmR: case LegL: case LegR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.68f, 0), .1f, .08f, p.body, p.dark);
                Matte(b, p.dark); Slab(b, new Vector3(0, -.7f, .03f), new Vector3(.16f, .08f, .2f), Vector3.zero, .25f);
                break;
            case ExtraA:
                Matte(b, leaf); Rock(b, new Vector3(0, .12f, 0), new Vector3(.5f, .26f, .58f), .16f);
                Matte(b, leafLight);
                for (int i = 0; i < 5; i++) { float a = i * 1.26f; Rock(b, new Vector3(Mathf.Sin(a) * .3f, .28f + (i % 2) * .04f, Mathf.Cos(a) * .34f), new Vector3(.1f, .06f, .1f), .3f); }
                break;
            default:
                Matte(b, p.body); Rod(b, Vector3.zero, new Vector3(0, -.12f, -.45f), .06f, .02f, 5);
                Matte(b, leaf); Ball(b, new Vector3(0, -.13f, -.5f), new Vector3(.07f, .07f, .1f), 0);
                break;
        }
    }

    // A bird on a perch: a teardrop body, a beak, wings that fold, a fan for a tail. The storm bird's crest is a lightning bolt.
    private static void Bird(MeshBuilderClass b, int bone, Palette p, bool storm)
    {
        int side = bone == ArmL || bone == LegL ? -1 : 1;
        switch (bone)
        {
            case Body:
                Matte(b, p.body); Ball(b, Vector3.zero, new Vector3(.2f, .26f, .4f), 2);
                Matte(b, p.light); Ball(b, new Vector3(0, -.04f, .16f), new Vector3(.15f, .18f, .18f), 1);
                break;
            case Head:
                Matte(b, p.light); Ball(b, new Vector3(0, 0, .02f), new Vector3(.12f, .13f, .16f), 1);
                Metal(b, p.trim); Gem(b, new Vector3(0, -.02f, .2f), new Vector3(.05f, .05f, .16f), new Vector3(90f, 0, 0));
                Glow(b, p.eye); Ball(b, new Vector3(-.07f, .03f, .1f), new Vector3(.025f, .025f, .015f), 0); Ball(b, new Vector3(.07f, .03f, .1f), new Vector3(.025f, .025f, .015f), 0);
                Glow(b, p.glow); Gem(b, new Vector3(0, storm ? .18f : .12f, -.02f), new Vector3(.03f, storm ? .16f : .1f, .03f), new Vector3(-20f, 0, 0));
                break;
            case ArmL: case ArmR:
                Matte(b, p.dark);
                for (int i = 0; i < 3; i++) Blade(b, Vector3.zero, new Vector3(side * (.25f + i * .12f), -.05f - i * .06f, -.1f - i * .12f), .07f, .02f, true);
                Matte(b, p.light); Blade(b, Vector3.zero, new Vector3(side * .2f, .02f, -.05f), .06f, .02f, true);
                break;
            case LegL: case LegR:
                Metal(b, p.trim); Rod(b, Vector3.zero, new Vector3(0, -.1f, 0), .02f, .015f, 4);
                Rod(b, new Vector3(0, -.1f, 0), new Vector3(-.05f, -.14f, .08f), .012f, .004f, 4); Rod(b, new Vector3(0, -.1f, 0), new Vector3(.05f, -.14f, .08f), .012f, .004f, 4);
                break;
            default:
                Matte(b, p.dark);
                for (int i = 0; i < 3; i++) Blade(b, Vector3.zero, new Vector3((i - 1) * .1f, -.05f, -.3f), .06f, .02f, true);
                break;
        }
    }

    // What floats: a bubble of mist with a light inside, a candle whose flame is its face, a storm orb in its rings.
    private static void Floater(MeshBuilderClass b, int bone, Palette p, int species)
    {
        int side = bone == ArmL || bone == LegL || bone == ExtraA ? -1 : 1;
        bool bubble = species == 13, candle = species == 22;
        switch (bone)
        {
            case Body:
                if (bubble) { Gloss(b, p.light); Ball(b, Vector3.zero, new Vector3(.3f, .28f, .3f), 2); Glow(b, p.glow); Ball(b, new Vector3(0, -.02f, 0), new Vector3(.14f, .14f, .14f), 1); }
                else if (candle)
                {
                    Matte(b, Rgb(.93f, .9f, .78f)); Vase(b, new[] { new Vector2(.1f, -.2f), new Vector2(.08f, -.16f), new Vector2(.075f, .1f), new Vector2(.06f, .16f), new Vector2(0, .18f) }, 10, Vector3.one);
                    for (int i = 0; i < 3; i++) Rod(b, new Vector3(Mathf.Sin(i * 2.09f) * .07f, .12f, Mathf.Cos(i * 2.09f) * .07f), new Vector3(Mathf.Sin(i * 2.09f) * .08f, -.04f - i * .03f, Mathf.Cos(i * 2.09f) * .08f), .014f, .014f, 4);
                    Metal(b, p.trim); Hoop(b, new Vector3(0, -.2f, 0), .1f, .015f, Vector3.zero, 12);
                }
                else
                {
                    Metal(b, p.body); Ball(b, Vector3.zero, new Vector3(.28f, .28f, .28f), 2); Glow(b, p.glow); Ball(b, Vector3.zero, new Vector3(.16f, .16f, .16f), 1);
                    Metal(b, p.trim); Hoop(b, Vector3.zero, .34f, .018f, Vector3.zero, 20); Hoop(b, Vector3.zero, .34f, .018f, new Vector3(90f, 0, 0), 20); Hoop(b, Vector3.zero, .34f, .018f, new Vector3(0, 90f, 0), 20);
                }
                break;
            case Head:
                if (candle) { Glow(b, p.glow); Gem(b, new Vector3(0, .1f, 0), new Vector3(.07f, .2f, .07f), Vector3.zero); Glow(b, p.eye); Ball(b, new Vector3(0, .0f, 0), new Vector3(.05f, .05f, .05f), 0); }
                else if (bubble) { Glow(b, p.eye); Ball(b, new Vector3(-.1f, 0, .26f), new Vector3(.035f, .035f, .02f), 0); Ball(b, new Vector3(.1f, 0, .26f), new Vector3(.035f, .035f, .02f), 0); }
                else { Glow(b, p.eye); Ball(b, new Vector3(0, 0, .2f), new Vector3(.06f, .06f, .03f), 0); }
                break;
            case ArmL: case ArmR: case LegL: case LegR:
                if (candle) { Matte(b, p.dark); Rod(b, Vector3.zero, new Vector3(0, -.25f, .02f), .015f, .004f, 4); }
                else if (bubble) { Gloss(b, p.light); Rod(b, Vector3.zero, new Vector3(0, -.35f, 0), .03f, .008f, 5); }
                else { Glow(b, p.glow); Rod(b, Vector3.zero, new Vector3(side * .06f, -.3f, 0), .012f, .004f, 4); }
                break;
            default:
                if (candle) { Glow(b, p.glow); Gem(b, Vector3.zero, new Vector3(.03f, .08f, .03f), Vector3.zero); }
                else if (bubble) { Gloss(b, p.light); Ball(b, Vector3.zero, new Vector3(.07f, .07f, .07f), 0); }
                else { Glow(b, p.eye); Gem(b, Vector3.zero, new Vector3(.03f, .1f, .03f), new Vector3(0, 0, side * 45f)); }
                break;
        }
    }

    // A hound of shadow: long, low and dark, with ears like blades and eyes alight.
    private static void Hound(MeshBuilderClass b, int bone, Palette p)
    {
        int side = bone == ArmL || bone == LegL ? -1 : 1;
        switch (bone)
        {
            case Body:
                Matte(b, p.body); Ball(b, Vector3.zero, new Vector3(.19f, .2f, .46f), 2);
                Matte(b, p.dark); Blade(b, new Vector3(0, .15f, .2f), new Vector3(0, .22f, -.3f), .1f, .03f, true);
                Glow(b, p.glow); Ball(b, new Vector3(0, .02f, -.4f), new Vector3(.04f, .04f, .03f), 0);
                break;
            case Head:
                Matte(b, p.body); Ball(b, new Vector3(0, .02f, .1f), new Vector3(.13f, .14f, .2f), 1, .05f);
                Matte(b, p.dark); Ball(b, new Vector3(0, -.03f, .26f), new Vector3(.07f, .06f, .12f), 1);
                Gem(b, new Vector3(-.08f, .16f, -.04f), new Vector3(.04f, .12f, .03f), new Vector3(0, 0, -20f)); Gem(b, new Vector3(.08f, .16f, -.04f), new Vector3(.04f, .12f, .03f), new Vector3(0, 0, 20f));
                Glow(b, p.eye); Ball(b, new Vector3(-.06f, .04f, .2f), new Vector3(.025f, .025f, .015f), 0); Ball(b, new Vector3(.06f, .04f, .2f), new Vector3(.025f, .025f, .015f), 0);
                break;
            case ArmL: case ArmR: case LegL: case LegR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.24f, .02f), new Vector3(0, -.54f, 0), .05f, .035f, p.body, p.dark);
                break;
            default:
                Matte(b, p.dark); Rod(b, Vector3.zero, new Vector3(0, .1f, -.35f), .04f, .01f, 5);
                break;
        }
    }

    // A lump of slag that rolls on stubby legs, with fire in its cracks.
    private static void Blob(MeshBuilderClass b, int bone, Palette p)
    {
        int side = bone == ArmL || bone == LegL ? -1 : 1;
        switch (bone)
        {
            case Body:
                Matte(b, p.body); Rock(b, Vector3.zero, new Vector3(.44f, .4f, .42f), .22f);
                Glow(b, p.glow);
                Rod(b, new Vector3(-.3f, .1f, .2f), new Vector3(.2f, .3f, .25f), .015f, .015f, 4); Rod(b, new Vector3(-.1f, -.3f, .25f), new Vector3(.25f, -.05f, .3f), .012f, .012f, 4); Rod(b, new Vector3(.2f, .2f, -.25f), new Vector3(-.2f, .32f, -.15f), .012f, .012f, 4);
                break;
            case ArmL: case ArmR:
                Matte(b, p.dark); Rod(b, Vector3.zero, new Vector3(side * .15f, -.12f, .05f), .07f, .04f, 5);
                break;
            case LegL: case LegR:
                Matte(b, p.dark); Rod(b, Vector3.zero, new Vector3(0, -.1f, .03f), .08f, .05f, 5);
                break;
            default:
                Glow(b, p.glow);
                for (int i = 0; i < 3; i++) { float a = i * 2.09f; Gem(b, new Vector3(Mathf.Sin(a) * .12f, .02f, Mathf.Cos(a) * .12f), new Vector3(.04f, .1f, .04f), new Vector3(Mathf.Cos(a) * 25f, 0, Mathf.Sin(a) * 25f)); }
                break;
        }
    }

    // A vent built into a stone block: a brass nozzle with a fire in its throat, and a gauge.
    private static void Vent(MeshBuilderClass b, int bone, Palette p)
    {
        switch (bone)
        {
            case Body:
                Matte(b, p.dark); Slab(b, new Vector3(0, -.2f, 0), new Vector3(.5f, .4f, .4f), Vector3.zero, .2f);
                Metal(b, p.body); Rod(b, new Vector3(0, .1f, -.1f), new Vector3(0, .12f, .45f), .14f, .1f, 8);
                Metal(b, p.trim); Hoop(b, new Vector3(0, .12f, .3f), .13f, .02f, new Vector3(90f, 0, 0), 12);
                break;
            case Head:
                Metal(b, p.dark); Hoop(b, Vector3.zero, .11f, .03f, new Vector3(90f, 0, 0), 12);
                Glow(b, p.glow); Ball(b, new Vector3(0, 0, -.02f), new Vector3(.08f, .08f, .08f), 0);
                break;
            default:
                Metal(b, p.trim); Hoop(b, Vector3.zero, .09f, .015f, Vector3.zero, 12);
                Glow(b, p.eye); Ball(b, Vector3.zero, new Vector3(.05f, .05f, .02f), 0);
                break;
        }
    }

    // The warden of the tree shells: a puppet the better part of two metres and a half, in plates of bark, with spikes at its shoulders.
    private static void Warden(MeshBuilderClass b, int bone, Palette p)
    {
        Color leaf = Rgb(.30f, .58f, .26f);
        int side = bone == ArmL || bone == LegL || bone == ExtraA ? -1 : 1;
        switch (bone)
        {
            case Body:
                Matte(b, p.body); Rod(b, new Vector3(0, -.08f, 0), new Vector3(0, .5f, 0), .26f, .3f, 7);
                Matte(b, p.dark); Slab(b, new Vector3(0, .2f, .2f), new Vector3(.4f, .5f, .06f), new Vector3(-8f, 0, 0), .2f); Slab(b, new Vector3(0, .22f, -.2f), new Vector3(.4f, .52f, .06f), new Vector3(8f, 0, 0), .2f);
                Slab(b, new Vector3(-.36f, .5f, 0), new Vector3(.26f, .1f, .34f), Vector3.zero, .25f); Slab(b, new Vector3(.36f, .5f, 0), new Vector3(.26f, .1f, .34f), Vector3.zero, .25f);
                Matte(b, leaf); Rock(b, new Vector3(.1f, .44f, .1f), new Vector3(.12f, .06f, .12f), .3f);
                Glow(b, p.glow); Ball(b, new Vector3(0, .3f, .24f), new Vector3(.09f, .09f, .05f), 1);
                break;
            case Head:
                Matte(b, p.body); Rock(b, new Vector3(0, .17f, 0), new Vector3(.22f, .22f, .22f), .14f);
                Matte(b, p.trim); Slab(b, new Vector3(0, .16f, .14f), new Vector3(.3f, .26f, .04f), Vector3.zero, .2f);
                Glow(b, p.eye); Ball(b, new Vector3(-.08f, .2f, .17f), new Vector3(.035f, .035f, .02f), 0); Ball(b, new Vector3(.08f, .2f, .17f), new Vector3(.035f, .035f, .02f), 0);
                break;
            case ArmL: case ArmR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.66f, .06f), .11f, .085f, p.body, p.dark);
                Matte(b, leaf); Ball(b, new Vector3(0, -.3f, .02f), new Vector3(.1f, .06f, .1f), 1);
                break;
            case LegL: case LegR:
                Matte(b, p.body); Limb(b, new Vector3(0, -.46f, .03f), new Vector3(0, -.92f, 0), .13f, .1f, p.body, p.dark);
                break;
            default:
                Matte(b, p.dark);
                for (int i = 0; i < 2; i++) Gem(b, new Vector3(side * i * .12f, 0, -.04f * i), new Vector3(.06f, .2f, .06f), new Vector3(0, 0, side * (20f + i * 20f)));
                break;
        }
    }

    // A guard drowned under the bell tower: barnacled plates, a helm with a slit, kelp hanging from its arms. Its spear is its focus.
    private static void Drowned(MeshBuilderClass b, int bone, Palette p)
    {
        int side = bone == ArmL || bone == LegL ? -1 : 1;
        switch (bone)
        {
            case Body:
                Gloss(b, p.body); Vase(b, new[] { new Vector2(.2f, -.1f), new Vector2(.24f, .1f), new Vector2(.26f, .4f), new Vector2(.18f, .54f) }, 10, Vector3.one);
                Gloss(b, p.light); Slab(b, new Vector3(0, .3f, .2f), new Vector3(.3f, .3f, .04f), Vector3.zero, .25f);
                Matte(b, p.trim); for (int i = 0; i < 4; i++) Ball(b, new Vector3((i < 2 ? -1 : 1) * .2f, .12f + (i % 2) * .3f, .2f), new Vector3(.03f, .03f, .03f), 0);
                Glow(b, p.glow); Ball(b, new Vector3(0, .32f, .24f), new Vector3(.06f, .06f, .04f), 1);
                break;
            case Head:
                Metal(b, p.trim); Slab(b, new Vector3(0, .16f, 0), new Vector3(.28f, .28f, .28f), Vector3.zero, .25f);
                Glow(b, p.eye); Slab(b, new Vector3(0, .17f, .145f), new Vector3(.18f, .03f, .012f), Vector3.zero, .4f, 1);
                Matte(b, p.trim); Rod(b, new Vector3(0, .3f, 0), new Vector3(0, .46f, 0), .03f, .004f, 5);
                break;
            case ArmL: case ArmR:
                Gloss(b, p.body); Limb(b, new Vector3(0, -.3f, .02f), new Vector3(0, -.62f, .05f), .08f, .065f, p.body, p.light);
                Matte(b, p.trim); Rod(b, new Vector3(0, -.34f, .04f), new Vector3(side * .03f, -.7f, .08f), .016f, .006f, 4);
                break;
            case LegL: case LegR:
                Gloss(b, p.body); Limb(b, new Vector3(0, -.46f, .03f), new Vector3(0, -.92f, 0), .1f, .08f, p.body, p.light);
                break;
        }
    }

    // The sluice warden's water wheel, on its back.
    private static void Wheel(MeshBuilderClass b, Palette p)
    {
        Metal(b, p.trim); Hoop(b, Vector3.zero, .22f, .02f, new Vector3(90f, 0, 0), 16);
        for (int i = 0; i < 4; i++) { float a = i * 1.57f; Rod(b, Vector3.zero, new Vector3(Mathf.Sin(a) * .22f, Mathf.Cos(a) * .22f, 0), .014f, .01f, 4); }
        Glow(b, p.glow); Ball(b, Vector3.zero, new Vector3(.05f, .05f, .05f), 0);
    }


    // ---------------------------------------------------------------- weapons (grip at the origin, weapon along +Z)

    private static void Grip(MeshBuilderClass b, float from, float to, float radius, Color wrap, Color band)
    {
        Matte(b, wrap); Rod(b, new Vector3(0, 0, from), new Vector3(0, 0, to), radius, radius, 8);
        Metal(b, band);
        int rings = Mathf.Max(2, Mathf.RoundToInt((to - from) / .05f));
        for (int i = 0; i <= rings; i++) Hoop(b, new Vector3(0, 0, Mathf.Lerp(from, to, i / (float)rings)), radius * 1.05f, .005f, new Vector3(90f, 0, 0), 10);
    }

    internal static void BuildWeapon(MeshBuilderClass b, int w)
    {
        Color steel = Rgb(.80f, .84f, .90f), darkSteel = Rgb(.30f, .32f, .38f), brass = Rgb(.90f, .70f, .30f), leather = Rgb(.26f, .17f, .10f),
            wood = Rgb(.40f, .27f, .15f), gold = Rgb(.96f, .80f, .40f), amber = Rgb(1f, .78f, .36f), iron = Rgb(.24f, .23f, .25f);
        switch (w)
        {
            case 0: // 旅者短剑
                Grip(b, -.12f, .06f, .022f, leather, brass);
                Metal(b, brass); Ball(b, new Vector3(0, 0, -.145f), new Vector3(.032f, .032f, .032f), 1);
                Slab(b, new Vector3(0, 0, .085f), new Vector3(.21f, .034f, .04f), Vector3.zero, .4f);
                Metal(b, steel); Blade(b, new Vector3(0, 0, .1f), new Vector3(0, 0, .74f), .038f, .007f);
                Glow(b, amber); Slab(b, new Vector3(0, 0, .4f), new Vector3(.006f, .017f, .5f), Vector3.zero, .4f, 1);
                break;
            case 1: // 芽纹剑
                Grip(b, -.13f, .07f, .022f, Rgb(.12f, .30f, .18f), brass);
                Metal(b, gold); Ball(b, new Vector3(0, 0, -.155f), new Vector3(.032f, .032f, .032f), 1);
                Matte(b, Rgb(.36f, .66f, .32f)); Gem(b, new Vector3(-.09f, 0, .12f), new Vector3(.13f, .03f, .2f), new Vector3(0, 0, 62f)); Gem(b, new Vector3(.09f, 0, .12f), new Vector3(.13f, .03f, .2f), new Vector3(0, 0, -62f));
                Metal(b, Rgb(.86f, .94f, .82f)); Blade(b, new Vector3(0, 0, .12f), new Vector3(0, 0, .9f), .042f, .007f);
                Glow(b, Rgb(.62f, 1f, .56f));
                for (int i = 0; i < 4; i++) Slab(b, new Vector3((i % 2 == 0 ? -1 : 1) * .012f, 0, .24f + i * .14f), new Vector3(.014f, .019f, .07f), new Vector3(0, 0, (i % 2 == 0 ? 1 : -1) * 20f), .4f, 1);
                Gem(b, new Vector3(0, 0, -.17f), new Vector3(.05f, .05f, .09f), new Vector3(-90f, 0, 0));
                break;
            case 2: // 回风环
                Grip(b, -.075f, .075f, .021f, leather, darkSteel);
                Metal(b, brass); Hoop(b, new Vector3(0, 0, .36f), .3f, .022f, Vector3.zero, 36);
                Metal(b, steel);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.0944f;
                    Blade(b, new Vector3(Mathf.Sin(a) * .27f, 0, .36f + Mathf.Cos(a) * .27f), new Vector3(Mathf.Sin(a + .5f) * .56f, 0, .36f + Mathf.Cos(a + .5f) * .56f), .05f, .008f);
                    Rod(b, new Vector3(Mathf.Sin(a) * .05f, 0, .36f + Mathf.Cos(a) * .05f), new Vector3(Mathf.Sin(a) * .28f, 0, .36f + Mathf.Cos(a) * .28f), .012f, .012f, 4);
                }
                Matte(b, leather); Rod(b, new Vector3(-.08f, 0, 0), new Vector3(.08f, 0, 0), .022f, .022f, 8);
                Matte(b, Rgb(.14f, .12f, .10f)); for (int i = 0; i < 4; i++) Hoop(b, new Vector3(-.06f + i * .04f, 0, 0), .024f, .004f, new Vector3(0, 0, 90f), 10);
                Glow(b, Rgb(.56f, 1f, .90f)); Ball(b, new Vector3(0, 0, .36f), new Vector3(.05f, .03f, .05f), 1);
                for (int i = 0; i < 6; i++) Ball(b, new Vector3(Mathf.Sin(i * 1.047f) * .3f, 0, .36f + Mathf.Cos(i * 1.047f) * .3f), new Vector3(.016f, .01f, .016f), 0);
                break;
            case 3: // 潮汐杖
                Matte(b, wood); Rod(b, new Vector3(0, 0, -.15f), new Vector3(0, 0, 1.3f), .022f, .018f, 8);
                Metal(b, brass); for (int i = 0; i < 5; i++) Hoop(b, new Vector3(0, 0, -.1f + i * .3f), .026f, .006f, new Vector3(90f, 0, 0), 10);
                // Crescent cradle
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 a = new Vector3(0, 0, 1.28f), k = new Vector3(side * .11f, 0, 1.4f), e = new Vector3(side * .07f, 0, 1.58f);
                    Rod(b, a, k, .02f, .016f, 5); Rod(b, k, e, .016f, .006f, 5); Hoop(b, e, .025f, .006f, new Vector3(0, 0, 90f), 10);
                }
                Glow(b, Rgb(.50f, .96f, 1f)); Gem(b, new Vector3(0, 0, 1.44f), new Vector3(.1f, .1f, .22f), new Vector3(90f, 0, 0));
                for (int i = 0; i < 4; i++) Ball(b, new Vector3(0, -.03f, .2f + i * .24f), new Vector3(.014f, .014f, .02f), 0);
                break;
            case 4: // 炉心锤
                Matte(b, wood); Rod(b, new Vector3(0, 0, -.15f), new Vector3(0, 0, .8f), .025f, .022f, 8);
                Matte(b, leather); for (int i = 0; i < 5; i++) Hoop(b, new Vector3(0, 0, -.1f + i * .035f), .028f, .007f, new Vector3(90f, 0, 0), 10);
                Metal(b, brass); Hoop(b, new Vector3(0, 0, .72f), .03f, .009f, new Vector3(90f, 0, 0), 10);
                Metal(b, iron); Slab(b, new Vector3(0, 0, .9f), new Vector3(.36f, .2f, .24f), Vector3.zero, .18f);
                Metal(b, brass); Slab(b, new Vector3(-.17f, 0, .9f), new Vector3(.035f, .22f, .26f), Vector3.zero, .2f, 1); Slab(b, new Vector3(.17f, 0, .9f), new Vector3(.035f, .22f, .26f), Vector3.zero, .2f, 1);
                Glow(b, Rgb(1f, .52f, .16f)); Slab(b, new Vector3(0, .101f, .9f), new Vector3(.2f, .006f, .05f), Vector3.zero, .4f, 1); Slab(b, new Vector3(0, -.101f, .9f), new Vector3(.2f, .006f, .05f), Vector3.zero, .4f, 1);
                break;
            case 5: // 照影弓
                Grip(b, -.1f, .1f, .021f, leather, brass);
                Metal(b, gold);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 a = new Vector3(0, 0, 0), k1 = new Vector3(0, side * .3f, -.05f), k2 = new Vector3(0, side * .58f, -.14f), tip = new Vector3(0, side * .72f, -.3f);
                    Rod(b, a, k1, .022f, .017f, 5); Rod(b, k1, k2, .017f, .012f, 5); Rod(b, k2, tip, .012f, .006f, 5); Ball(b, k1, new Vector3(.026f, .026f, .026f), 0);
                }
                Matte(b, Rgb(.92f, .92f, .96f)); Rod(b, new Vector3(0, -.72f, -.3f), new Vector3(0, .72f, -.3f), .004f, .004f, 4);
                // Nocked arrow of moonlight
                Glow(b, Rgb(.86f, .80f, 1f)); Rod(b, new Vector3(0, 0, -.05f), new Vector3(0, 0, .72f), .009f, .009f, 4); Gem(b, new Vector3(0, 0, .8f), new Vector3(.05f, .05f, .16f), new Vector3(90f, 0, 0));
                Metal(b, gold); Hoop(b, new Vector3(0, 0, .95f), .075f, .008f, Vector3.zero, 20);
                break;
            case 6: // 雷索枪
                Metal(b, darkSteel); Rod(b, new Vector3(0, 0, -.2f), new Vector3(0, 0, 1f), .018f, .015f, 8);
                Metal(b, brass); for (int i = 0; i < 6; i++) Hoop(b, new Vector3(0, 0, .0f + i * .13f), .028f, .007f, new Vector3(90f, 0, 0), 10);
                Gem(b, new Vector3(0, 0, -.235f), new Vector3(.06f, .06f, .1f), new Vector3(-90f, 0, 0));
                Metal(b, darkSteel); Rod(b, new Vector3(-.035f, 0, 1f), new Vector3(-.035f, 0, 1.3f), .012f, .004f, 4); Rod(b, new Vector3(.035f, 0, 1f), new Vector3(.035f, 0, 1.3f), .012f, .004f, 4);
                Glow(b, Rgb(.86f, .96f, 1f)); Gem(b, new Vector3(0, 0, 1.16f), new Vector3(.08f, .08f, .24f), new Vector3(90f, 0, 0));
                Glow(b, Rgb(1f, .96f, .62f)); Ball(b, new Vector3(-.035f, 0, 1.31f), new Vector3(.016f, .016f, .016f), 0); Ball(b, new Vector3(.035f, 0, 1.31f), new Vector3(.016f, .016f, .016f), 0);
                break;
            case 7: // 归火灯
                Metal(b, gold); Hoop(b, new Vector3(0, .17f, 0), .085f, .012f, new Vector3(90f, 0, 0), 16);
                b.Push(new Vector3(0, .075f, 0), Vector3.zero, new Vector3(.26f, .06f, .26f)); Metal(b, gold); b.Prism(6, .5f, .3f, -.5f, .5f, 0f, 0f); b.Reset();
                b.Push(new Vector3(0, .15f, 0), Vector3.zero, new Vector3(.07f, .06f, .07f)); Ball(b, Vector3.zero, Vector3.one * .5f, 1); b.Reset();
                // Six brass ribs around amber paper
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    Rod(b, new Vector3(Mathf.Sin(a) * .1f, .07f, Mathf.Cos(a) * .1f), new Vector3(Mathf.Sin(a) * .11f, -.2f, Mathf.Cos(a) * .11f), .01f, .01f, 4);
                }
                Glow(b, Rgb(1f, .80f, .40f));
                b.Push(new Vector3(0, -.065f, 0), Vector3.zero, new Vector3(.19f, .27f, .19f)); b.Prism(6, .5f, .5f, -.5f, .5f, 0f, 0f); b.Reset();
                Gem(b, new Vector3(0, -.065f, 0), new Vector3(.12f, .12f, .22f), Vector3.zero);
                b.Push(new Vector3(0, -.225f, 0), Vector3.zero, new Vector3(.25f, .05f, .25f)); Metal(b, gold); b.Prism(6, .4f, .5f, -.5f, .5f, 0f, 0f); b.Reset();
                Matte(b, Rgb(.62f, .12f, .10f)); Rod(b, new Vector3(0, -.25f, 0), new Vector3(0, -.4f, 0), .012f, .004f, 5);
                break;

            // ---------------------------------------------------------------- crafted equipment 8..19

            case 8: // 守誓大剑 · the guarded greatsword
                Grip(b, -.24f, .1f, .027f, leather, brass);
                Metal(b, gold); Ball(b, new Vector3(0, 0, -.28f), new Vector3(.042f, .042f, .042f), 1);
                // A wide crossguard and a warding ring: the guard that lets this greatsword catch blows.
                Metal(b, brass); Slab(b, new Vector3(0, 0, .13f), new Vector3(.52f, .055f, .07f), Vector3.zero, .35f);
                Hoop(b, new Vector3(0, 0, .16f), .19f, .014f, new Vector3(90f, 0, 0), 28);
                Glow(b, Rgb(.55f, 1f, .72f)); Gem(b, new Vector3(0, 0, .11f), new Vector3(.06f, .05f, .06f), new Vector3(90f, 0, 0));
                Metal(b, steel); Blade(b, new Vector3(0, 0, .15f), new Vector3(0, 0, 1.46f), .085f, .013f);
                Glow(b, Rgb(1f, .86f, .44f)); Slab(b, new Vector3(0, 0, .62f), new Vector3(.014f, .03f, .72f), Vector3.zero, .4f, 1);
                break;
            case 9: // 裂岳大剑 · the greatsword without a guard
                // The tang runs straight into the blade: nothing here can stop a blow.
                Matte(b, leather); Rod(b, new Vector3(0, 0, -.3f), new Vector3(0, 0, .1f), .027f, .027f, 8);
                Metal(b, darkSteel); for (int i = 0; i < 7; i++) Hoop(b, new Vector3(0, 0, -.27f + i * .06f), .029f, .006f, new Vector3(90f, 0, 0), 10);
                Metal(b, iron); Ball(b, new Vector3(0, 0, -.33f), new Vector3(.045f, .045f, .045f), 1);
                Metal(b, Rgb(.52f, .54f, .60f)); Blade(b, new Vector3(0, 0, .08f), new Vector3(0, 0, 1.66f), .12f, .022f);
                Matte(b, Rgb(.22f, .21f, .23f)); Slab(b, new Vector3(0, 0, .3f), new Vector3(.19f, .05f, .3f), Vector3.zero, .3f, 1);
                Glow(b, Rgb(1f, .5f, .2f));
                for (int i = 0; i < 5; i++) Slab(b, new Vector3((i % 2 == 0 ? -1 : 1) * .02f, 0, .46f + i * .2f), new Vector3(.07f, .05f, .016f), new Vector3(0, 0, (i % 2 == 0 ? 1 : -1) * 38f), .4f, 1);
                break;
            case 10: // 冲撞盾 · the basher shield
                Matte(b, leather); Rod(b, new Vector3(0, 0, -.08f), new Vector3(0, 0, .1f), .024f, .024f, 8);
                // An almond buckler in crimson lacquer, tipped forward: the face itself is the attack.
                Matte(b, Rgb(.62f, .16f, .14f)); Gem(b, new Vector3(0, 0, .22f), new Vector3(.46f, .5f, .045f), Vector3.zero);
                Metal(b, brass); Slab(b, new Vector3(0, 0, .248f), new Vector3(.04f, .5f, .012f), Vector3.zero, .3f, 1); Slab(b, new Vector3(0, .03f, .248f), new Vector3(.4f, .04f, .012f), Vector3.zero, .3f, 1);
                Metal(b, steel); Gem(b, new Vector3(0, 0, .29f), new Vector3(.1f, .14f, .1f), new Vector3(90f, 0, 0));
                Glow(b, Rgb(1f, .62f, .3f)); Ball(b, new Vector3(0, .15f, .25f), new Vector3(.024f, .024f, .024f), 0); Ball(b, new Vector3(0, -.15f, .25f), new Vector3(.024f, .024f, .024f), 0);
                break;
            case 11: // 双子盾 · the twin shields
                Matte(b, leather); Rod(b, new Vector3(-.2f, 0, -.06f), new Vector3(.2f, 0, -.06f), .022f, .022f, 8);
                Metal(b, brass); Rod(b, new Vector3(-.21f, 0, -.06f), new Vector3(-.21f, 0, .14f), .018f, .018f, 6); Rod(b, new Vector3(.21f, 0, -.06f), new Vector3(.21f, 0, .14f), .018f, .018f, 6);
                for (int s = -1; s <= 1; s += 2)
                {
                    Matte(b, Rgb(.16f, .38f, .28f)); Disc(b, new Vector3(s * .21f, 0, .14f), .2f, .03f, .05f, 20);
                    Metal(b, brass); Hoop(b, new Vector3(s * .21f, 0, .14f), .2f, .016f, new Vector3(90f, 0, 0), 24);
                    Metal(b, steel); Ball(b, new Vector3(s * .21f, 0, .24f), new Vector3(.05f, .03f, .05f), 1);
                    Glow(b, Rgb(.72f, 1f, .84f));
                    for (int i = 0; i < 6; i++) Ball(b, new Vector3(s * .21f + Mathf.Sin(i * 1.047f) * .13f, Mathf.Cos(i * 1.047f) * .13f, .2f), new Vector3(.012f, .012f, .012f), 0);
                }
                break;
            case 12: // 浮游三盾 · the three floating shields
                Grip(b, -.1f, .12f, .024f, leather, brass);
                Metal(b, gold); Hoop(b, new Vector3(0, 0, .17f), .05f, .01f, new Vector3(90f, 0, 0), 16);
                Glow(b, Rgb(.6f, .9f, 1f)); Ball(b, new Vector3(0, 0, .17f), new Vector3(.04f, .04f, .04f), 1);
                // Three small kite shields hover off the wand, one to each side and one above.
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.094f;
                    Vector3 at = new Vector3(Mathf.Sin(a) * .26f, .2f + Mathf.Cos(a) * .05f, .2f + Mathf.Cos(a) * .12f);
                    Matte(b, Rgb(.16f, .42f, .5f)); Gem(b, at, new Vector3(.17f, .21f, .02f), new Vector3(0, a * 57.296f, 0));
                    Metal(b, brass); Ball(b, at, new Vector3(.03f, .03f, .03f), 0);
                    Glow(b, Rgb(.6f, .9f, 1f)); Ball(b, at, Vector3.one * .018f, 0);
                }
                break;
            case 13: // 猎弓 · the hunting bow
                Grip(b, -.12f, .12f, .022f, leather, brass);
                Matte(b, wood);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 k1 = new Vector3(0, side * .3f, -.06f), k2 = new Vector3(0, side * .58f, -.16f), tip = new Vector3(0, side * .76f, -.06f);
                    Rod(b, Vector3.zero, k1, .024f, .019f, 5); Rod(b, k1, k2, .019f, .013f, 5); Rod(b, k2, tip, .013f, .007f, 5);
                    Metal(b, brass); Ball(b, k1, new Vector3(.028f, .028f, .028f), 0);
                }
                Matte(b, Rgb(.9f, .88f, .8f)); Rod(b, new Vector3(0, -.76f, -.06f), new Vector3(0, .76f, -.06f), .004f, .004f, 4);
                Glow(b, Rgb(.7f, 1f, .6f)); Ball(b, new Vector3(0, 0, -.06f), new Vector3(.016f, .016f, .016f), 0);
                break;
            case 14: // 双刃 · the twin blades
                Grip(b, -.07f, .07f, .022f, Rgb(.5f, .12f, .12f), darkSteel);
                Metal(b, darkSteel);
                for (int s = -1; s <= 1; s += 2)
                {
                    Slab(b, new Vector3(0, 0, s * .09f), new Vector3(.16f, .035f, .04f), Vector3.zero, .3f);
                    Blade(b, new Vector3(0, 0, s * .1f), new Vector3(0, 0, s * .72f), .045f, .008f);
                }
                Glow(b, Rgb(1f, .5f, .45f)); Slab(b, new Vector3(0, 0, .42f), new Vector3(.008f, .018f, .4f), Vector3.zero, .4f, 1); Slab(b, new Vector3(0, 0, -.42f), new Vector3(.008f, .018f, .4f), Vector3.zero, .4f, 1);
                break;
            case 15: // 战斧 · the war axe
                Matte(b, wood); Rod(b, new Vector3(0, 0, -.22f), new Vector3(0, 0, .82f), .026f, .022f, 8);
                Matte(b, leather); for (int i = 0; i < 5; i++) Hoop(b, new Vector3(0, 0, -.15f + i * .04f), .029f, .007f, new Vector3(90f, 0, 0), 10);
                Metal(b, iron); Slab(b, new Vector3(0, 0, .82f), new Vector3(.14f, .14f, .2f), Vector3.zero, .2f);
                // A round blade to the right of the haft and a spike behind it.
                b.Push(new Vector3(.27f, 0, .82f), new Vector3(90f, 0, 0), Vector3.one); Metal(b, steel); b.Prism(8, .27f, .27f, -.02f, .02f, 0f, .012f); b.Reset();
                Metal(b, darkSteel); Gem(b, new Vector3(-.17f, 0, .82f), new Vector3(.07f, .18f, .07f), new Vector3(0, 0, 90f));
                Glow(b, Rgb(1f, .56f, .2f)); Slab(b, new Vector3(.1f, 0, .848f), new Vector3(.03f, .09f, .012f), Vector3.zero, .3f, 1); Slab(b, new Vector3(.1f, 0, .792f), new Vector3(.03f, .09f, .012f), Vector3.zero, .3f, 1);
                break;
            case 16: // 投枪 · the javelin
                Matte(b, wood); Rod(b, new Vector3(0, 0, -.34f), new Vector3(0, 0, 1.22f), .018f, .014f, 8);
                Matte(b, leather); for (int i = 0; i < 4; i++) Hoop(b, new Vector3(0, 0, -.08f + i * .04f), .021f, .006f, new Vector3(90f, 0, 0), 10);
                Metal(b, brass); Hoop(b, new Vector3(0, 0, 1.2f), .024f, .008f, new Vector3(90f, 0, 0), 12); Hoop(b, new Vector3(0, 0, -.3f), .022f, .007f, new Vector3(90f, 0, 0), 12);
                Metal(b, steel); Gem(b, new Vector3(0, 0, 1.34f), new Vector3(.07f, .17f, .07f), new Vector3(90f, 0, 0));
                Glow(b, Rgb(1f, .86f, .5f)); Ball(b, new Vector3(0, 0, 1.2f), new Vector3(.02f, .02f, .02f), 0);
                break;
            case 17: // 塔盾 · the tower shield
                Matte(b, leather); Rod(b, new Vector3(0, 0, -.08f), new Vector3(0, 0, .24f), .024f, .024f, 8);
                Matte(b, Rgb(.13f, .17f, .3f)); Slab(b, new Vector3(0, 0, .28f), new Vector3(.78f, 1.04f, .06f), Vector3.zero, .12f, 3);
                Metal(b, darkSteel); Slab(b, new Vector3(0, 0, .315f), new Vector3(.1f, 1.06f, .03f), Vector3.zero, .3f, 1);
                Slab(b, new Vector3(0, .34f, .315f), new Vector3(.8f, .08f, .03f), Vector3.zero, .3f, 1); Slab(b, new Vector3(0, -.34f, .315f), new Vector3(.8f, .08f, .03f), Vector3.zero, .3f, 1);
                Metal(b, brass); Hoop(b, new Vector3(0, 0, .33f), .09f, .014f, new Vector3(90f, 0, 0), 18);
                // A lantern slit near the top and a crest above it.
                Glow(b, Rgb(1f, .8f, .4f)); Slab(b, new Vector3(0, .47f, .318f), new Vector3(.4f, .035f, .02f), Vector3.zero, .4f, 1);
                Gem(b, new Vector3(0, .6f, .28f), new Vector3(.12f, .1f, .06f), Vector3.zero);
                break;
            case 18: // 刺盾 · the spike shield
                Matte(b, leather); Rod(b, new Vector3(0, 0, -.08f), new Vector3(0, 0, .14f), .024f, .024f, 8);
                Matte(b, Rgb(.42f, .3f, .1f)); Disc(b, new Vector3(0, 0, .14f), .27f, .03f, .05f, 24);
                Metal(b, brass); Hoop(b, new Vector3(0, 0, .14f), .27f, .02f, new Vector3(90f, 0, 0), 28);
                // Four rim blades and a long centre spike: catching a blow here is itself an attack.
                Metal(b, steel);
                for (int i = 0; i < 4; i++) { float a = i * 1.5708f + .785f; Gem(b, new Vector3(Mathf.Sin(a) * .3f, Mathf.Cos(a) * .3f, .16f), new Vector3(.05f, .12f, .05f), new Vector3(0, 0, -a * 57.296f)); }
                Gem(b, new Vector3(0, 0, .4f), new Vector3(.09f, .5f, .09f), new Vector3(90f, 0, 0));
                Glow(b, Rgb(1f, .7f, .4f)); Ball(b, new Vector3(0, 0, .21f), new Vector3(.03f, .03f, .03f), 0);
                break;
            case SLHGame.Staff: // 爆裂法杖 · the hidden staff: a crooked black staff, a crimson stone in a cradle of thorns
                Grip(b, -.14f, .08f, .024f, Rgb(.14f, .07f, .06f), brass);
                // The shaft in three crooked lengths of near-black wood.
                Matte(b, Rgb(.09f, .07f, .08f));
                Rod(b, new Vector3(0, 0, .06f), new Vector3(.03f, 0, .45f), .024f, .021f, 8);
                Rod(b, new Vector3(.03f, 0, .45f), new Vector3(-.02f, 0, .86f), .021f, .018f, 8);
                Rod(b, new Vector3(-.02f, 0, .86f), new Vector3(.02f, 0, 1.12f), .018f, .014f, 8);
                Metal(b, brass);
                for (int i = 0; i < 4; i++) Hoop(b, new Vector3(i < 2 ? .03f * i : -.02f + .02f * (i - 2), 0, .2f + i * .26f), .027f, .006f, new Vector3(90f, 0, 0), 10);
                Metal(b, darkSteel); Rod(b, new Vector3(0, 0, -.14f), new Vector3(0, 0, -.21f), .016f, .0f, 6);
                // The cradle: six thorns spreading from the head, and the stone burning in it.
                Matte(b, Rgb(.07f, .05f, .06f));
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.047f; Vector3 foot = new Vector3(.02f, 0, 1.12f);
                    Vector3 knee = foot + new Vector3(Mathf.Sin(a) * .1f, Mathf.Cos(a) * .1f, .07f), tip = foot + new Vector3(Mathf.Sin(a) * .18f, Mathf.Cos(a) * .18f, .2f);
                    Rod(b, foot, knee, .017f, .011f, 5); Rod(b, knee, tip, .011f, .0f, 5);
                }
                Metal(b, brass); Hoop(b, new Vector3(.02f, 0, 1.19f), .062f, .008f, new Vector3(90f, 0, 0), 16);
                Glow(b, Rgb(1f, .22f, .16f)); Ball(b, new Vector3(.02f, 0, 1.25f), new Vector3(.075f, .075f, .085f), 2);
                Glow(b, Rgb(1f, .62f, .42f)); Ball(b, new Vector3(.02f, 0, 1.25f), new Vector3(.034f, .034f, .04f), 1);
                break;
            default: // 链盾 · the chain shield
                Matte(b, leather); Rod(b, new Vector3(0, 0, -.06f), new Vector3(0, 0, .12f), .024f, .024f, 8);
                Matte(b, Rgb(.2f, .3f, .36f)); Disc(b, new Vector3(0, 0, .14f), .22f, .03f, .045f, 20);
                Metal(b, darkSteel); Hoop(b, new Vector3(0, 0, .14f), .22f, .018f, new Vector3(90f, 0, 0), 24);
                Metal(b, brass); Ball(b, new Vector3(0, 0, .21f), new Vector3(.05f, .03f, .05f), 1);
                Glow(b, Rgb(.7f, 1f, .95f));
                for (int i = 0; i < 6; i++) Ball(b, new Vector3(Mathf.Sin(i * 1.047f) * .14f, Mathf.Cos(i * 1.047f) * .14f, .19f), new Vector3(.012f, .012f, .012f), 0);
                // The chain runs back from the shield to a wrist ring, so it comes back when thrown.
                for (int i = 0; i < 7; i++) Hoop(b, new Vector3(0, 0, -.1f - i * .055f), .026f, .006f, new Vector3(i % 2 == 0 ? 90f : 0f, 0f, i % 2 == 0 ? 0f : 90f), 10);
                Metal(b, brass); Hoop(b, new Vector3(0, 0, -.52f), .05f, .01f, new Vector3(90f, 0, 0), 16);
                break;
        }
    }

    // Belt items for the controller scheme: a potion bottle, the quick-slot buckle and the rescue buckle.
    // All are small enough to close a hand around, and each has its own colour and shape so they can be told
    // apart by touch and at a glance.
    internal static void BuildGear(MeshBuilderClass b, int kind)
    {
        Color steel = Rgb(.80f, .84f, .90f), brass = Rgb(.90f, .70f, .30f), gold = Rgb(.96f, .80f, .40f), ivory = Rgb(.94f, .93f, .86f),
            jade = Rgb(.30f, .70f, .50f), crimson = Rgb(.62f, .16f, .14f);
        if (kind == 0)
        {
            // A lacquered flask with a brass neck and a glowing drop of medicine inside.
            Matte(b, crimson);
            Vase(b, new[] { new Vector2(0, 0), new Vector2(.042f, 0), new Vector2(.05f, .03f), new Vector2(.05f, .1f), new Vector2(.03f, .14f), new Vector2(.018f, .16f), new Vector2(.018f, .19f), new Vector2(0, .19f) }, 12, Vector3.one);
            Metal(b, brass);
            Hoop(b, new Vector3(0, .17f, 0), .021f, .006f, Vector3.zero, 12);
            Hoop(b, new Vector3(0, .05f, 0), .052f, .006f, Vector3.zero, 14);
            Glow(b, Rgb(1f, .62f, .45f)); Ball(b, new Vector3(0, .075f, 0), new Vector3(.036f, .05f, .036f), 1);
        }
        else if (kind == 1)
        {
            // A brass ring carrying three studs, one per quick slot.
            Metal(b, brass); Hoop(b, new Vector3(0, 0, 0), .06f, .012f, Vector3.zero, 20);
            Metal(b, steel);
            for (int i = 0; i < 3; i++) Ball(b, new Vector3(Mathf.Sin(i * 2.094f) * .06f, Mathf.Cos(i * 2.094f) * .06f, 0), new Vector3(.017f, .017f, .017f), 0);
            Metal(b, brass); Rod(b, new Vector3(0, .07f, 0), new Vector3(0, .1f, 0), .008f, .008f, 6);
        }
        else if (kind == 2)
        {
            // A pale token with a jade cross: help is at hand.
            Matte(b, ivory);
            Vase(b, new[] { new Vector2(0, 0), new Vector2(.062f, 0), new Vector2(.062f, .014f), new Vector2(.05f, .022f), new Vector2(0, .022f) }, 20, Vector3.one);
            Gloss(b, jade);
            Slab(b, new Vector3(0, .024f, 0), new Vector3(.085f, .008f, .026f), Vector3.zero, .3f, 1);
            Slab(b, new Vector3(0, .024f, 0), new Vector3(.026f, .008f, .085f), Vector3.zero, .3f, 1);
            Metal(b, brass); Rod(b, new Vector3(0, .014f, -.06f), new Vector3(0, .014f, .06f), .006f, .006f, 6);
        }
        else
        {
            // The backpack's buckle: a satchel's brass frame over a leather tongue, with a gold clasp.
            Matte(b, Rgb(.45f, .29f, .17f));
            Slab(b, new Vector3(0, .008f, 0), new Vector3(.07f, .008f, .05f), Vector3.zero, .3f, 1);
            Metal(b, brass);
            Hoop(b, new Vector3(0, .02f, 0), .052f, .009f, new Vector3(90f, 0, 0), 16);
            Metal(b, gold); Ball(b, new Vector3(0, .024f, .05f), new Vector3(.018f, .012f, .014f), 0);
            Metal(b, brass); Rod(b, new Vector3(0, .016f, -.05f), new Vector3(0, .016f, .05f), .007f, .007f, 6);
        }
    }

    // A round shield face looking along +Z: a lathed disc tipped forward, its boss rising toward the enemy.
    private static void Disc(MeshBuilderClass b, Vector3 centre, float radius, float rim, float boss, int sides)
    {
        b.Push(centre, new Vector3(90f, 0, 0), Vector3.one);
        b.Lathe(new[] { new Vector2(0, 0), new Vector2(radius, 0), new Vector2(radius, rim), new Vector2(radius * .8f, rim + boss * .4f), new Vector2(radius * .35f, rim + boss), new Vector2(0, rim + boss) }, sides);
        b.Reset();
    }

    // The traveller's round shield, carried in the left hand on its own, a pickup now (SLHShield).
    internal static void BuildShield(MeshBuilderClass b)
    {
        Color steel = Rgb(.80f, .84f, .90f), brass = Rgb(.90f, .70f, .30f);
        Matte(b, Rgb(.16f, .38f, .28f));
        Vase(b, new[] { new Vector2(.26f, 0), new Vector2(.26f, .025f), new Vector2(.22f, .05f), new Vector2(0, .075f) }, 20, Vector3.one);
        Matte(b, Rgb(.07f, .15f, .14f)); Vase(b, new[] { new Vector2(0, 0), new Vector2(.26f, 0) }, 20, Vector3.one);
        Metal(b, brass); Hoop(b, Vector3.zero, .26f, .02f, Vector3.zero, 24);
        Ball(b, new Vector3(0, .085f, 0), new Vector3(.075f, .05f, .075f), 1);
        for (int i = 0; i < 8; i++) Ball(b, new Vector3(Mathf.Sin(i * Mathf.PI / 4f) * .2f, .04f, Mathf.Cos(i * Mathf.PI / 4f) * .2f), new Vector3(.014f, .014f, .014f), 0);
        Matte(b, steel); Hoop(b, new Vector3(0, .036f, 0), .13f, .012f, Vector3.zero, 20);
        // The back is what its bearer looks at the whole game: a leather-wrapped grip on two brass mounts and a pad
        // for the forearm, all behind the flat back face.
        Matte(b, Rgb(.36f, .24f, .15f)); Rod(b, new Vector3(-.13f, -.035f, 0), new Vector3(.13f, -.035f, 0), .02f, .02f, 8);
        for (int i = -1; i <= 1; i++) Hoop(b, new Vector3(i * .07f, -.035f, 0), .022f, .006f, new Vector3(0, 0, 90), 10);
        Metal(b, brass);
        Ball(b, new Vector3(-.12f, -.018f, 0), new Vector3(.026f, .018f, .026f), 1);
        Ball(b, new Vector3(.12f, -.018f, 0), new Vector3(.026f, .018f, .026f), 1);
        Matte(b, Rgb(.30f, .20f, .13f)); Slab(b, new Vector3(0, -.01f, -.1f), new Vector3(.18f, .016f, .07f), Vector3.zero, .3f, 1);
    }

    // Blade tips and skill colours used by the local swing trail and skill ring.
    internal static float Reach(int w)
    {
        if (w == 8) return 1.46f; if (w == 9) return 1.66f; if (w == 12) return .3f; if (w == 14) return .72f; if (w == 15) return .85f;
        if (w == 16) return 1.45f; if (w == 18) return .76f; if (w >= 10) return .3f;
        return w == 0 ? .74f : w == 1 ? .9f : w == 2 ? .92f : w == 3 ? 1.66f : w == 4 ? 1.02f : w == 5 ? .96f : w == 6 ? 1.38f : .2f;
    }

    internal static Color SkillTint(int w)
    {
        if (w >= 8)
        {
            if (w == 8) return new Color(1f, .92f, .62f);
            if (w == 9) return new Color(1f, .45f, .25f);
            if (w == 12) return new Color(.6f, .9f, 1f);
            if (w == 14) return new Color(1f, .5f, .5f);
            if (w == 17) return new Color(.5f, .7f, 1f);
            if (w == 19) return new Color(.6f, 1f, .9f);
            return new Color(1f, .72f, .38f);
        }
        switch (w)
        {
            case 0: return new Color(1f, .78f, .36f);
            case 1: return new Color(.62f, 1f, .56f);
            case 2: return new Color(.56f, 1f, .90f);
            case 3: return new Color(.50f, .96f, 1f);
            case 4: return new Color(1f, .52f, .16f);
            case 5: return new Color(.86f, .80f, 1f);
            case 6: return new Color(1f, .96f, .62f);
            default: return new Color(1f, .80f, .40f);
        }
    }
}
#endif
