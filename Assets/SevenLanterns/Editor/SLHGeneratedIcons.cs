#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The marks of the interface, drawn from shapes when the generator runs: the vital and the shield beside an enemy's
/// bars, the mark of each attack shape, the broken core, the ring that runs out during a cast, the chevrons of the
/// dash, and the sliced panel and the round-ended bar that every plate and bar of an enemy is drawn with. Every icon
/// is white under an alpha mask, so the Image that shows it tints it where it stands. Nothing is sampled, traced or
/// imported.
/// </summary>
internal static class SLHGeneratedIcons
{
    internal const string Folder = SLHGeneratedArt.Root + "/Icons";
    private const int Size = 128, Samples = 4;
    // The marks are square; the panel and the bar are drawn to the proportions they are stretched to, so their corners
    // stay round. A panel is sliced: its border, in pixels, is kept whole when the Image that shows it is stretched.
    private static readonly Dictionary<string, int> Widths = new Dictionary<string, int> { { "Panel", 96 }, { "Card", 96 }, { "Bar", 256 } };
    private static readonly Dictionary<string, int> Heights = new Dictionary<string, int> { { "Panel", 96 }, { "Card", 96 }, { "Bar", 24 } };
    private const int PanelBorder = 30, CardBorder = 6;
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

    internal static void Clear() { Sprites.Clear(); }

    /// <summary>A sprite already imported from its generated picture, written again only where its shape changed.</summary>
    internal static Sprite Icon(string name)
    {
        Sprite sprite;
        if (Sprites.TryGetValue(name, out sprite) && sprite != null) return sprite;
        SLHGeneratedArt.Folder(Folder);
        string path = Folder + "/Icon_" + name + ".png";
        int width = Widths.TryGetValue(name, out int w) ? w : Size, height = Heights.TryGetValue(name, out int h) ? h : Size;
        // Each pixel is covered by testing a grid of points inside it, so the edge of a shape is smooth at any size.
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int covered = 0;
                for (int sy = 0; sy < Samples; sy++)
                    for (int sx = 0; sx < Samples; sx++)
                    {
                        float u = ((x + (sx + .5f) / Samples) / width) * 2f - 1f, v = ((y + (sy + .5f) / Samples) / height) * 2f - 1f;
                        if (Covered(name, u, v)) covered++;
                    }
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(covered * 255 / (Samples * Samples)));
            }
        Texture2D picture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        picture.SetPixels32(pixels); picture.Apply();
        byte[] file = picture.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(picture);
        if (!File.Exists(path) || !SameBytes(File.ReadAllBytes(path), file)) File.WriteAllBytes(path, file);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Unity did not import the generated icon at " + path + ".");
        Vector4 border = name == "Panel" ? new Vector4(PanelBorder, PanelBorder, PanelBorder, PanelBorder) : name == "Card" ? new Vector4(CardBorder, CardBorder, CardBorder, CardBorder) : Vector4.zero;
        // One sprite per picture, edges smoothed, no compression on a mark that is a few pixels across at a distance.
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
            || !importer.alphaIsTransparency || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed
            || importer.wrapMode != TextureWrapMode.Clamp || importer.spriteBorder != border)
        {
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f; importer.sRGBTexture = true; importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = Size;
            importer.npotScale = TextureImporterNPOTScale.None; importer.spriteBorder = border;
            importer.SaveAndReimport();
        }
        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new InvalidOperationException("The generated icon at " + path + " did not become a sprite.");
        Sprites[name] = sprite;
        return sprite;
    }

    private static bool SameBytes(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    // Shapes are described where they are tested. Each takes a point of a square that runs from -1 to 1 on either
    // side of its centre, v upward, and says whether the mark covers it.
    private static bool Covered(string name, float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
        switch (name)
        {
            case "Panel":
                // A rounded panel drawn whole to its edges. An Image slices it and stretches the middle, so its corners
                // stay round however long a plate is; the built-in skin sprite has a transparent margin and a bevel that
                // tinted badly, and covered only three quarters of its rect.
                return Rounded(u, v, .96f, .52f);
            case "Card":
                // A card of the backpack: the same rounded plate with a corner of six pixels, so that a slab 26 mm tall keeps
                // the shape of a slab. The panel's own corner is a third of that height, which made every card a pill.
                return Rounded(u, v, .96f, .125f);
            case "Bar":
            {
                // A bar with round ends, 256 by 24, in the proportion the bars are stretched to. Units here are half the
                // height: the picture is 10.667 of them wide.
                float x = Mathf.Abs(u) * 10.667f, middle = 10.667f - 1.003f;
                return (x <= middle && Mathf.Abs(v) <= .92f) || Distance(x, v, middle, 0f) <= .92f;
            }
            case "Vital":
                // The classic heart: life, read at a glance anywhere.
            {
                float x = u * 1.15f, y = (v + .1f) * 1.15f;
                float ring = x * x + y * y - 1f;
                return ring * ring * ring - x * x * y * y * y <= 0f;
            }
            case "Posture":
                // A heater shield with a ridge: the stance that gives way when it is spent.
                return (Shield(u, v, 1f) && !Shield(u, v, .72f)) || (Mathf.Abs(u) <= .07f && Shield(u, v, 1f));
            case "Break":
                // The core with a piece struck out of its ring, and two shards flying off through the gap.
                return (r >= .55f && r <= .9f && Mathf.Abs(a) > .45f) || r <= .17f
                    || Distance(u, v, .76f, .48f) <= .08f || Distance(u, v, .76f, -.48f) <= .08f;
            case "Burst":
            {
                // Eight flames from a centre: the charge that puts the lamps out.
                float spoke = Mathf.Repeat(a + Mathf.PI / 8f, Mathf.PI / 4f) - Mathf.PI / 8f;
                return r <= .3f || (r <= .95f && Mathf.Abs(spoke) <= .22f * (1f - Mathf.Max(0f, (r - .3f) / .65f)));
            }
            case "Line":
                // A long drive straight ahead.
                return (v >= -.13f && v <= .13f && u >= -.9f && u <= .4f) || (u >= .3f && u <= .95f && Mathf.Abs(v) <= .55f * (.95f - u) / .65f);
            case "Fan":
            {
                // A sweep in front of the enemy: an arc swung forward from its hand.
                float dx = u + .75f, reach = Mathf.Sqrt(dx * dx + v * v);
                return reach >= .5f && reach <= 1.65f && Mathf.Abs(Mathf.Atan2(v, dx)) <= .56f;
            }
            case "Target":
                // A mark on the ground to leave.
                return (r >= .62f && r <= .86f) || r <= .2f || (r >= .3f && r <= .5f && (Mathf.Abs(u) <= .07f || Mathf.Abs(v) <= .07f));
            case "Ring":
                // Two rings widening: a wave with a safe middle.
                return (r >= .28f && r <= .46f) || (r >= .64f && r <= .86f);
            case "Cross":
                return (Mathf.Abs(u) <= .17f && Mathf.Abs(v) <= .86f) || (Mathf.Abs(v) <= .17f && Mathf.Abs(u) <= .86f);
            case "Ground":
                // Scorched ground: a bordered square, quartered.
                return (Rounded(u, v, .86f, .22f) && !Rounded(u, v, .7f, .12f))
                    || (Rounded(u, v, .7f, .12f) && (Mathf.Abs(Mathf.Abs(u) - .33f) <= .045f || Mathf.Abs(Mathf.Abs(v) - .33f) <= .045f));
            case "Feint":
                // The long drive again, but broken: it will not land.
                return (v >= -.13f && v <= .13f && u >= -.9f && u <= .4f && Mathf.Repeat(u + .9f, .3f) < .18f)
                    || (u >= .3f && u <= .95f && Mathf.Abs(v) <= .55f * (.95f - u) / .65f);
            case "Thrust":
                // A spear's line straight on, with a crossguard.
                return (Mathf.Abs(v) <= .09f && u >= -.9f && u <= .6f) || (u >= .6f && u <= .98f && Mathf.Abs(v) <= .3f * (.98f - u) / .38f)
                    || (u >= .5f && u <= .56f && Mathf.Abs(v) <= .4f);
            case "Lanes":
                // Three lanes, the middle one with a gap to stand in.
                return (Mathf.Abs(Mathf.Abs(u) - .55f) <= .16f && Mathf.Abs(v) <= .82f) || (Mathf.Abs(u) <= .16f && Mathf.Abs(v) >= .28f && Mathf.Abs(v) <= .82f);
            case "Order":
                // Three strokes, each shorter than the last, told from the top: the order the lanes are struck in.
                return (v >= .45f && v <= .65f && u >= -.7f && u <= .7f) || (v >= -.1f && v <= .1f && u >= -.7f && u <= .3f) || (v >= -.65f && v <= -.45f && u >= -.7f && u <= -.1f);
            case "Circle":
                // A filled middle in a ring: the ground about the creature.
                return r <= .25f || (r >= .6f && r <= .9f);
            case "Tail":
                // An arc behind: the ground at the creature's back.
                return r >= .5f && r <= .75f && v < -.1f;
            case "Timer":
                // A plain ring, filled round by the Image that shows it while a cast runs out.
                return r >= .74f && r <= 1f;
            case "Dash":
                // Two chevrons running on.
                return Stroke(u, v, -.55f, .75f, .1f, 0f) <= .13f || Stroke(u, v, .1f, 0f, -.55f, -.75f) <= .13f
                    || Stroke(u, v, .05f, .75f, .7f, 0f) <= .13f || Stroke(u, v, .7f, 0f, .05f, -.75f) <= .13f;
            // The classes of the backpack's cards, in the order of SLHBackpack.classIcons.
            case "Melee":
                // A sword point up and to the right, a cross-guard and a pommel.
                return Stroke(u, v, -.42f, -.5f, .62f, .66f) <= .13f || Stroke(u, v, -.72f, -.3f, -.16f, -.8f) <= .075f || Distance(u, v, -.6f, -.72f) <= .1f;
            case "Magic":
                // A staff with a stone at its head, and a spark leaping above it.
                return Stroke(u, v, -.3f, -.8f, .2f, .34f) <= .09f || Distance(u, v, .24f, .48f) <= .23f
                    || Distance(u, v, .56f, .88f) <= .07f || Stroke(u, v, .0f, .66f, -.2f, .9f) <= .05f || Stroke(u, v, .44f, .66f, .62f, .92f) <= .05f;
            case "Ranged":
            {
                // A bow drawn, with its arrow nocked.
                float dx = u + .78f, reach = Mathf.Sqrt(dx * dx + v * v);
                bool limb = reach >= 1.28f && reach <= 1.44f && Mathf.Abs(Mathf.Atan2(v, dx)) <= .6f;
                return limb || Stroke(u, v, .36f, .77f, .36f, -.77f) <= .035f || Stroke(u, v, -.6f, 0f, .82f, 0f) <= .06f || Distance(u, v, .84f, 0f) <= .15f;
            }
            case "Support":
                // A lantern: a frame with a handle, a ring to hang it by, and its light within.
                bool frame = Rounded(u, v + .1f, .46f, .2f) && !Rounded(u, v + .1f, .34f, .14f);
                return frame || Distance(u, v, 0f, -.1f) <= .15f || Stroke(u, v, -.26f, .56f, .26f, .56f) <= .07f
                    || (Distance(u, v, 0f, .74f) >= .12f && Distance(u, v, 0f, .74f) <= .2f);
            case "Heavy":
                // A hammer: a broad head on a short haft.
                return (Mathf.Abs(u) <= .72f && Mathf.Abs(v - .46f) <= .26f) || (Mathf.Abs(u) <= .1f && v >= -.92f && v <= .2f);
            case "Swift":
                // Twin blades crossed.
                return Stroke(u, v, -.7f, -.72f, .62f, .64f) <= .1f || Stroke(u, v, .7f, -.72f, -.62f, .64f) <= .1f
                    || Stroke(u, v, -.82f, -.42f, -.4f, -.82f) <= .06f || Stroke(u, v, .82f, -.42f, .4f, -.82f) <= .06f;
            case "Shield":
                // A shield whole, with a band across it.
                return Shield(u, v, 1.18f) && (!Shield(u, v, .9f) || Mathf.Abs(v - .12f) <= .07f);
            case "Hand":
                // An open hand, fingers up.
                return Rounded(u, v + .2f, .46f, .3f) || Stroke(u, v, -.33f, .2f, -.33f, .62f) <= .1f || Stroke(u, v, -.11f, .2f, -.11f, .8f) <= .1f
                    || Stroke(u, v, .11f, .2f, .11f, .74f) <= .1f || Stroke(u, v, .33f, .2f, .33f, .54f) <= .1f || Stroke(u, v, -.4f, -.2f, -.78f, .3f) <= .11f;
            case "Bag":
                // A pack with a flap and a buckle, and the loop it is carried by.
                return Rounded(u, v + .08f, .62f, .3f) || (Distance(u, v, 0f, .62f) >= .1f && Distance(u, v, 0f, .62f) <= .2f && v >= .5f)
                    || (Mathf.Abs(v - .3f) <= .05f && Mathf.Abs(u) <= .5f) || (Mathf.Abs(u) <= .09f && v >= -.02f && v <= .22f);
            default:
                throw new ArgumentException("Unknown generated icon " + name);
        }
    }

    // A heater shield of the given size about the centre: level shoulders, sides that curve in to a point at the foot.
    private static bool Shield(float u, float v, float scale)
    {
        u /= scale; v /= scale;
        return (v <= .82f && v >= .15f && Mathf.Abs(u) <= .72f)
            || (v < .15f && v > -.9f && Mathf.Abs(u) <= .72f * (1f - Mathf.Pow((.15f - v) / 1.05f, .8f)));
    }

    private static bool Rounded(float u, float v, float half, float corner)
    {
        float dx = Mathf.Max(Mathf.Abs(u) - (half - corner), 0f), dy = Mathf.Max(Mathf.Abs(v) - (half - corner), 0f);
        return Mathf.Sqrt(dx * dx + dy * dy) <= corner;
    }

    private static float Distance(float u, float v, float x, float y) { float dx = u - x, dy = v - y; return Mathf.Sqrt(dx * dx + dy * dy); }

    // How far a point lies from the line segment AB.
    private static float Stroke(float u, float v, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay;
        float t = Mathf.Clamp01(((u - ax) * dx + (v - ay) * dy) / (dx * dx + dy * dy));
        return Distance(u, v, ax + dx * t, ay + dy * t);
    }
}
#endif
