using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// The world shows every word through one font file. Whether that file has a glyph for a character is read from the
// file's own character map: in the editor a dynamic font quietly borrows glyphs from the system for whatever the file
// lacks, so a gap shows only in a built world. How wide each glyph is, is read from the file's own metrics, so that a
// line can be laid out as the font sets it and not as it is estimated to be. This is a reading of the font file and
// of the sources; it is not a rendering.
internal static class FontMap
{
    private const string RelativeFontPath = "Art/Fonts/NotoSansCJKsc/NotoSansCJKsc-Regular.otf";
    // The advance of each mapped character, in ems.
    private static Dictionary<int, float> advances;

    private static string SourcesRoot()
    {
        string runtime = typeof(FontMap).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "RuntimeSourceDirectory").Value;
        return Path.GetFullPath(Path.Combine(runtime, ".."));
    }

    private static string FontPath() { return Path.Combine(SourcesRoot(), RelativeFontPath); }

    public static void Run()
    {
        string sevenLanterns = SourcesRoot();
        string fontPath = FontPath();
        Check.True(File.Exists(fontPath), "The font file stands where the generator loads it: " + RelativeFontPath);
        byte[] file = File.ReadAllBytes(fontPath);
        HashSet<int> mapped = MappedCodepoints(file);
        Check.True(mapped.Contains('七') && mapped.Contains('灯') && mapped.Contains('归') && mapped.Contains('途'), "The character map covers the world's own name");
        Check.True(mapped.Contains('A') && mapped.Contains('0') && mapped.Contains('%') && mapped.Contains('/'), "The character map covers the signs of numbers and percentages");
        Check.True(mapped.Contains('・') && mapped.Contains('。') && mapped.Contains('　'), "The character map covers full-width punctuation and the ideographic space");
        Check.True(mapped.Count > 40000, "The file is the full Noto Sans CJK SC, not a subset: " + mapped.Count + " code points");

        // Every character between quotes in the runtime and in the generator, read by the compiler's own parser:
        // both plain and interpolated strings, with rich-text tags taken out because they are markup, not glyphs.
        SortedSet<char> written = new SortedSet<char>();
        int literals = 0;
        foreach (string folder in new[] { Path.Combine(sevenLanterns, "Runtime"), Path.Combine(sevenLanterns, "Editor") })
            foreach (string path in Directory.GetFiles(folder, "*.cs").OrderBy(p => p))
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(path));
                foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
                {
                    string text = node is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression) ? literal.Token.ValueText
                        : node is InterpolatedStringTextSyntax part ? part.TextToken.ValueText : null;
                    if (text == null) continue;
                    literals++;
                    foreach (char c in Regex.Replace(text, "<[^>]*>", "")) if (c >= 0x80) written.Add(c);
                }
            }
        Check.True(literals > 400, "The sources' strings were read: " + literals + " literals");
        Check.True(written.Count > 500, "The sources write Chinese: " + written.Count + " distinct characters beyond ASCII");
        char[] missing = written.Where(c => !mapped.Contains(c)).ToArray();
        Check.Equal(0, missing.Length, "Every character the world writes is in the font's character map; missing: "
            + string.Join(" ", missing.Select(c => "U+" + ((int)c).ToString("X4") + " " + c)));
        foreach (char c in written) Check.True(mapped.Contains(c), "U+" + ((int)c).ToString("X4") + " " + c + " has a glyph");
        // The characters the world leans on for its marks.
        foreach (char c in "◆◇◎●★☆■▲◥▣╋〰―→»«·×、。「」！，：；")
            Check.True(mapped.Contains(c), "The mark " + c + " is in the font");

        // The advances, read from the file: a Chinese character and the full-width marks take the whole em, a digit a
        // little over half, a space about a quarter, and the mark of a thing to press a little over half.
        ReadAdvances(file);
        Check.Near(1f, Advance('七'), "A Chinese character is one em wide", .001);
        Check.Near(1f, Advance('，'), "A full-width comma is one em wide", .001);
        Check.Near(1f, Advance('→'), "The arrow is one em wide", .001);
        Check.True(Advance('1') > .45f && Advance('1') < .65f, "A digit is a little over half an em: " + Advance('1').ToString("0.000"));
        Check.True(Advance(' ') > .15f && Advance(' ') < .4f, "A space is about a quarter of an em: " + Advance(' ').ToString("0.000"));
        Check.True(Advance('»') > .45f && Advance('»') < .7f, "The mark of a thing to press is a little over half an em: " + Advance('»').ToString("0.000"));
        Check.True(Advance('W') > Advance('i'), "Latin letters have advances of their own, and are not all one width");
    }

    // The width of a line in ems as the font sets it, rich-text tags taken out because they are markup, not glyphs.
    public static float Width(string line)
    {
        if (advances == null) ReadAdvances(File.ReadAllBytes(FontPath()));
        float width = 0f;
        bool tag = false;
        foreach (char c in line)
        {
            if (c == '<') { tag = true; continue; }
            if (c == '>') { tag = false; continue; }
            if (tag) continue;
            width += Advance(c);
        }
        return width;
    }

    public static float Advance(char c)
    {
        return advances != null && advances.TryGetValue(c, out float advance) && advance > 0f ? advance : 1f;
    }

    // The horizontal metrics: each glyph's advance in font units, over the units the font counts to an em.
    private static void ReadAdvances(byte[] file)
    {
        int head = Table(file, "head"), hhea = Table(file, "hhea"), hmtx = Table(file, "hmtx");
        Check.True(head >= 0 && hhea >= 0 && hmtx >= 0, "The font has the tables of its glyph advances: head, hhea and hmtx");
        advances = new Dictionary<int, float>();
        if (head < 0 || hhea < 0 || hmtx < 0) return;
        float unitsPerEm = Be(file, head + 18, 2);
        int measured = (int)Be(file, hhea + 34, 2);
        Check.True(unitsPerEm > 0f, "The font says how many units its em holds: " + unitsPerEm);
        Check.True(measured > 0, "The font says how many glyphs carry a metric of their own: " + measured);
        if (unitsPerEm <= 0f || measured <= 0) return;
        foreach (KeyValuePair<int, int> glyph in GlyphIds(file))
        {
            // Glyphs past the measured ones take the advance of the last that is.
            if (glyph.Value <= 0) continue;
            advances[glyph.Key] = Be(file, hmtx + Math.Min(glyph.Value, measured - 1) * 4, 2) / unitsPerEm;
        }
    }

    // The glyph each code point names, from every character map the file holds.
    private static Dictionary<int, int> GlyphIds(byte[] file)
    {
        Dictionary<int, int> glyphs = new Dictionary<int, int>();
        int cmap = Table(file, "cmap");
        if (cmap < 0) return glyphs;
        for (int i = 0; i < (int)Be(file, cmap + 2, 2); i++)
        {
            int table = cmap + (int)Be(file, cmap + 8 + i * 8, 4);
            int format = (int)Be(file, table, 2);
            if (format == 12)
                for (int g = 0; g < (int)Be(file, table + 12, 4); g++)
                {
                    uint start = Be(file, table + 16 + g * 12, 4), last = Be(file, table + 20 + g * 12, 4), first = Be(file, table + 24 + g * 12, 4);
                    for (uint c = start; c <= last && c <= 0x10FFFF; c++) glyphs[(int)c] = (int)(first + c - start);
                }
            else if (format == 4)
            {
                // endCode, a pad, startCode, idDelta, idRangeOffset, each a list as long as there are segments.
                int segments = (int)Be(file, table + 6, 2) / 2;
                int startCode = table + 16 + segments * 2, delta = startCode + segments * 2, range = delta + segments * 2;
                for (int s = 0; s < segments; s++)
                    for (int c = (int)Be(file, startCode + s * 2, 2), last = (int)Be(file, table + 14 + s * 2, 2); c <= last && c != 0xFFFF; c++)
                    {
                        int offset = (int)Be(file, range + s * 2, 2), glyph;
                        if (offset == 0) glyph = (c + (int)Be(file, delta + s * 2, 2)) & 0xFFFF;
                        else
                        {
                            glyph = (int)Be(file, range + s * 2 + offset + (c - (int)Be(file, startCode + s * 2, 2)) * 2, 2);
                            if (glyph != 0) glyph = (glyph + (int)Be(file, delta + s * 2, 2)) & 0xFFFF;
                        }
                        glyphs[c] = glyph;
                    }
            }
        }
        return glyphs;
    }

    private static int Table(byte[] file, string tag)
    {
        for (int i = 0; i < (int)Be(file, 4, 2); i++)
            if (file[12 + i * 16] == tag[0] && file[13 + i * 16] == tag[1] && file[14 + i * 16] == tag[2] && file[15 + i * 16] == tag[3]) return (int)Be(file, 20 + i * 16, 4);
        return -1;
    }

    private static HashSet<int> MappedCodepoints(byte[] file)
    {
        uint version = Be(file, 0, 4);
        Check.True(version == 0x00010000 || version == 0x4F54544F, "The file is a TrueType or OpenType font");
        int cmap = Table(file, "cmap");
        Check.True(cmap >= 0, "The font has a character map");
        HashSet<int> mapped = new HashSet<int>();
        bool wide = false, narrow = false;
        for (int i = 0; i < (int)Be(file, cmap + 2, 2); i++)
        {
            int table = cmap + (int)Be(file, cmap + 8 + i * 8, 4);
            int format = (int)Be(file, table, 2);
            if (format == 12)
            {
                wide = true;
                for (int g = 0; g < (int)Be(file, table + 12, 4); g++)
                    for (uint c = Be(file, table + 16 + g * 12, 4), last = Be(file, table + 20 + g * 12, 4); c <= last; c++) mapped.Add((int)c);
            }
            else if (format == 4)
            {
                narrow = true;
                int segments = (int)Be(file, table + 6, 2) / 2;
                for (int s = 0; s < segments; s++)
                    for (int c = (int)Be(file, table + 16 + segments * 2 + s * 2, 2), last = (int)Be(file, table + 14 + s * 2, 2); c <= last && c != 0xFFFF; c++) mapped.Add(c);
            }
        }
        Check.True(wide || narrow, "The character map is of a format that can be read (4 or 12)");
        return mapped;
    }

    private static uint Be(byte[] file, int at, int size)
    {
        uint value = 0;
        for (int i = 0; i < size; i++) value = (value << 8) | file[at + i];
        return value;
    }
}
