#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

// All meshes, textures, shaders and materials in Art/Generated are original procedural output.
// The only external art dependency is Noto CJK, distributed with its OFL license.
//
// Props are instanced: one mesh asset is referenced by every placement, so density costs
// transforms instead of vertex data. Only terrain, grass cards and soft ground patches are merged.
internal static class SLHGeneratedArt
{
    internal const string Root = "Assets/SevenLanterns/Art/Generated";
    internal const string FontPath = "Assets/SevenLanterns/Art/Fonts/NotoSansCJKsc/NotoSansCJKsc-Regular.otf";
    internal const string DetailShaderName = "SLH/Detail";
    internal const string FoliageShaderName = "SLH/Foliage";
    internal const string AdditiveShaderName = "SLH/Additive";
    internal const string FxShaderName = "SLH/FxGlow";
    internal const string SoftShaderName = "SLH/Soft";
    internal const string WaterShaderName = "SLH/Water";
    internal const string SkyShaderName = "SLH/TwilightSky";
    internal const string ActorShaderName = "SLH/Actor";
    internal const string InterfaceShaderName = "SLH/Interface";
    internal const string HaloShaderName = "SLH/Halo";
    internal const string MeshFolder = Root + "/Meshes", GroundFolder = Root + "/Ground",
        ActorFolder = Root + "/Actors", WeaponFolder = Root + "/Weapons", PropFolder = Root + "/Props";
    private const float Tau = Mathf.PI * 2f;
    private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
    private static readonly HashSet<string> Textured = new HashSet<string>();
    private static readonly Dictionary<string, Shader> Shaders = new Dictionary<string, Shader>();
    // Asset paths the current run has written under the generator's mesh folders; TrimFolders removes the rest.
    private static readonly HashSet<string> Written = new HashSet<string>();

    internal static void Begin()
    {
        Meshes.Clear();
        Materials.Clear();
        Textures.Clear();
        Textured.Clear();
        Shaders.Clear();
        Written.Clear();
        SLHGeneratedIcons.Clear();
        // The mesh folders are rewritten in place, never emptied first: an asset keeps its GUID, so a run that fails
        // part-way leaves the previous build, and the saved scene that refers to it, intact. What a completed run
        // did not write is removed afterwards by TrimFolders.
        Folder(MeshFolder);
        Folder(GroundFolder);
        Folder(ActorFolder);
        Folder(WeaponFolder);
        // These two belong to earlier layouts only.
        if (AssetDatabase.IsValidFolder(Root + "/Rooms")) AssetDatabase.DeleteAsset(Root + "/Rooms");
        // Props are plain instanced GameObjects; prefab instances from an earlier layout only added file size.
        if (AssetDatabase.IsValidFolder(PropFolder)) AssetDatabase.DeleteAsset(PropFolder);
        Folder(Root + "/Materials");
        Folder(Root + "/Textures");
    }

    // Called once a run has saved its scene: nothing the run did not write belongs in the mesh folders any more.
    internal static void TrimFolders()
    {
        Trim(MeshFolder);
        Trim(GroundFolder);
        Trim(ActorFolder);
        Trim(WeaponFolder);
        Written.Clear();
    }

    private static void Trim(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Object", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Written.Contains(path) || AssetDatabase.IsValidFolder(path)) continue;
            AssetDatabase.DeleteAsset(path);
        }
    }

    internal static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        if (slash <= 0) throw new InvalidOperationException("Invalid generated asset folder: " + path);
        Folder(path.Substring(0, slash));
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    // Every character the world can write: the printable ASCII range (every number and mark it builds at run time)
    // and what its own sources put between quotes (every board, hint, name and notice). The font must have a glyph
    // for each; player names are the one text nobody can list ahead of time.
    internal static string AuthoredCharacters()
    {
        HashSet<char> set = new HashSet<char>();
        for (int c = 0x20; c < 0x7F; c++) set.Add((char)c);
        string[] folders = { "Assets/SevenLanterns/Runtime", "Assets/SevenLanterns/Editor" };
        foreach (string folder in folders)
            foreach (string file in Directory.GetFiles(folder, "*.cs"))
                foreach (Match literal in Regex.Matches(File.ReadAllText(file), "\"((?:[^\"\\\\]|\\\\.)*)\""))
                    foreach (char c in literal.Groups[1].Value) if (c >= 0x80) set.Add(c);
        char[] all = new char[set.Count];
        set.CopyTo(all);
        Array.Sort(all);
        return new string(all);
    }

    // The world's one font. Imported dynamic: this Unity version offers no static import for a TrueType font.
    internal static Font ChineseFont()
    {
        Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font == null)
            throw new InvalidOperationException("Missing licensed Noto CJK font at " + FontPath + ". Restore the bundled font and OFL before generating.");
        TrueTypeFontImporter importer = AssetImporter.GetAtPath(FontPath) as TrueTypeFontImporter;
        if (importer != null && (!importer.includeFontData || importer.fontTextureCase != FontTextureCase.Dynamic))
        {
            importer.includeFontData = true;
            importer.fontTextureCase = FontTextureCase.Dynamic;
            importer.fontSize = 32;
            importer.SaveAndReimport();
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
                throw new InvalidOperationException("Noto CJK font could not be reloaded after import at " + FontPath + ".");
        }
        // Ask for a few now: a font that does not load or rasterise must fail generation here.
        font.RequestCharactersInTexture("七灯归途余灯驿站", 32, FontStyle.Normal);
        foreach (char c in "七灯归途余灯驿站")
        {
            CharacterInfo info;
            if (!font.GetCharacterInfo(c, out info, 32, FontStyle.Normal) || info.advance <= 0)
                throw new InvalidOperationException("Noto font did not provide Chinese glyph U+" + ((int)c).ToString("X4"));
        }
        // The editor's dynamic font borrows glyphs from the system for whatever the file lacks, so a gap shows only
        // in a built world. The font file's own character map decides: it must have every character the world writes.
        HashSet<int> mapped = MappedCodepoints(FontPath);
        foreach (char c in AuthoredCharacters())
            if (c != ' ' && !mapped.Contains(c))
                throw new InvalidOperationException("The Noto font has no glyph for U+" + ((int)c).ToString("X4") + " '" + c + "', which the world's text uses. Change the wording or the symbol.");
        return font;
    }

    // The code points a TrueType or OpenType font maps, read from its character map: a 32-bit map when the file has
    // one, else every segment of the 16-bit one.
    internal static HashSet<int> MappedCodepoints(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        if (file.Length < 12 || !(Be(file, 0, 4) == 0x00010000 || file[0] == 'O' && file[1] == 'T' && file[2] == 'T' && file[3] == 'O'))
            throw new InvalidOperationException("The file at " + path + " is not a TrueType or OpenType font.");
        int cmap = -1;
        for (int i = 0; i < (int)Be(file, 4, 2); i++)
            if (file[12 + i * 16] == 'c' && file[13 + i * 16] == 'm' && file[14 + i * 16] == 'a' && file[15 + i * 16] == 'p') cmap = (int)Be(file, 20 + i * 16, 4);
        if (cmap < 0 || cmap + 4 > file.Length) throw new InvalidOperationException("The font at " + path + " has no character map.");
        HashSet<int> mapped = new HashSet<int>();
        for (int i = 0; i < (int)Be(file, cmap + 2, 2); i++)
        {
            int table = cmap + (int)Be(file, cmap + 8 + i * 8, 4);
            int format = (int)Be(file, table, 2);
            if (format == 12)
            {
                for (int g = 0; g < (int)Be(file, table + 12, 4); g++)
                    for (uint c = Be(file, table + 16 + g * 12, 4), last = Be(file, table + 20 + g * 12, 4); c <= last; c++) mapped.Add((int)c);
                return mapped;
            }
            if (format == 4)
            {
                int segments = (int)Be(file, table + 6, 2) / 2;
                for (int s = 0; s < segments; s++)
                    for (int c = (int)Be(file, table + 16 + segments * 2 + s * 2, 2), last = (int)Be(file, table + 14 + s * 2, 2); c <= last && c != 0xFFFF; c++) mapped.Add(c);
            }
        }
        return mapped;
    }

    private static uint Be(byte[] file, int at, int size)
    {
        uint value = 0;
        for (int i = 0; i < size; i++) value = (value << 8) | file[at + i];
        return value;
    }

    // ---------------------------------------------------------------- palettes

    internal struct Foliage
    {
        public Color leafLight, leafDark, trunk, grassDark, grassLight, flower, rock, rockDark, cloth;
        public Color ground, groundDark, stone;
    }

    // Foliage and ground tones for each region; index 0 is the camp.
    internal static Foliage Greens(int chapter)
    {
        Foliage f = new Foliage();
        switch (chapter)
        {
            case 2:
                f.leafLight = new Color(.64f, .60f, .28f); f.leafDark = new Color(.36f, .31f, .14f); f.trunk = new Color(.38f, .25f, .14f);
                f.grassDark = new Color(.62f, .47f, .22f); f.grassLight = new Color(.97f, .87f, .56f); f.flower = new Color(.96f, .46f, .20f);
                f.rock = new Color(.78f, .55f, .35f); f.rockDark = new Color(.46f, .29f, .19f); f.cloth = new Color(.84f, .36f, .17f);
                f.ground = new Color(.46f, .29f, .18f); f.groundDark = new Color(.27f, .16f, .11f); f.stone = new Color(.80f, .62f, .44f);
                break;
            case 3:
                f.leafLight = new Color(.34f, .78f, .70f); f.leafDark = new Color(.07f, .31f, .38f); f.trunk = new Color(.12f, .23f, .27f);
                f.grassDark = new Color(.12f, .44f, .46f); f.grassLight = new Color(.38f, .80f, .72f); f.flower = new Color(.60f, .96f, 1f);
                f.rock = new Color(.29f, .42f, .49f); f.rockDark = new Color(.13f, .21f, .27f); f.cloth = new Color(.20f, .64f, .76f);
                f.ground = new Color(.13f, .31f, .34f); f.groundDark = new Color(.06f, .18f, .21f); f.stone = new Color(.44f, .55f, .58f);
                break;
            case 4:
                f.leafLight = new Color(.78f, .31f, .12f); f.leafDark = new Color(.34f, .10f, .06f); f.trunk = new Color(.13f, .11f, .11f);
                f.grassDark = new Color(.44f, .17f, .08f); f.grassLight = new Color(.74f, .34f, .13f); f.flower = new Color(1f, .58f, .17f);
                f.rock = new Color(.28f, .24f, .24f); f.rockDark = new Color(.14f, .12f, .12f); f.cloth = new Color(.88f, .24f, .13f);
                f.ground = new Color(.25f, .20f, .19f); f.groundDark = new Color(.13f, .10f, .10f); f.stone = new Color(.40f, .36f, .35f);
                break;
            case 5:
                f.leafLight = new Color(.86f, .82f, 1f); f.leafDark = new Color(.40f, .37f, .64f); f.trunk = new Color(.32f, .30f, .38f);
                f.grassDark = new Color(.38f, .42f, .60f); f.grassLight = new Color(.66f, .70f, .88f); f.flower = new Color(.98f, .95f, 1f);
                f.rock = new Color(.48f, .48f, .60f); f.rockDark = new Color(.27f, .27f, .37f); f.cloth = new Color(.58f, .47f, .86f);
                f.ground = new Color(.36f, .38f, .52f); f.groundDark = new Color(.21f, .22f, .32f); f.stone = new Color(.74f, .74f, .80f);
                break;
            case 6:
                f.leafLight = new Color(.44f, .57f, .78f); f.leafDark = new Color(.13f, .20f, .37f); f.trunk = new Color(.20f, .20f, .26f);
                f.grassDark = new Color(.26f, .38f, .46f); f.grassLight = new Color(.50f, .64f, .70f); f.flower = new Color(.70f, .90f, 1f);
                f.rock = new Color(.35f, .38f, .48f); f.rockDark = new Color(.19f, .21f, .28f); f.cloth = new Color(.30f, .47f, .88f);
                f.ground = new Color(.22f, .28f, .36f); f.groundDark = new Color(.12f, .15f, .21f); f.stone = new Color(.44f, .48f, .56f);
                break;
            case 7:
                f.leafLight = new Color(1f, .90f, .55f); f.leafDark = new Color(.66f, .50f, .26f); f.trunk = new Color(.42f, .34f, .24f);
                f.grassDark = new Color(.60f, .64f, .42f); f.grassLight = new Color(.88f, .88f, .62f); f.flower = new Color(1f, .94f, .72f);
                f.rock = new Color(.72f, .68f, .60f); f.rockDark = new Color(.46f, .42f, .36f); f.cloth = new Color(.95f, .76f, .31f);
                f.ground = new Color(.52f, .48f, .34f); f.groundDark = new Color(.34f, .30f, .21f); f.stone = new Color(.78f, .72f, .60f);
                break;
            case 1:
                f.leafLight = new Color(.44f, .74f, .32f); f.leafDark = new Color(.10f, .34f, .18f); f.trunk = new Color(.28f, .20f, .12f);
                f.grassDark = new Color(.25f, .54f, .23f); f.grassLight = new Color(.58f, .79f, .35f); f.flower = new Color(1f, .87f, .47f);
                f.rock = new Color(.52f, .56f, .49f); f.rockDark = new Color(.31f, .36f, .31f); f.cloth = new Color(.30f, .64f, .43f);
                f.ground = new Color(.19f, .40f, .18f); f.groundDark = new Color(.11f, .25f, .12f); f.stone = new Color(.52f, .55f, .50f);
                break;
            default:
                f.leafLight = new Color(.46f, .76f, .36f); f.leafDark = new Color(.12f, .36f, .20f); f.trunk = new Color(.28f, .20f, .12f);
                f.grassDark = new Color(.26f, .55f, .24f); f.grassLight = new Color(.60f, .80f, .38f); f.flower = new Color(1f, .88f, .50f);
                f.rock = new Color(.52f, .56f, .49f); f.rockDark = new Color(.31f, .36f, .31f); f.cloth = new Color(.84f, .52f, .22f);
                f.ground = new Color(.22f, .43f, .20f); f.groundDark = new Color(.13f, .27f, .13f); f.stone = new Color(.52f, .55f, .50f);
                break;
        }
        return f;
    }

    // Thresholds are painted in greys and coloured per region.
    internal static Color GateTint(int chapter)
    {
        switch (chapter)
        {
            case 2: return new Color(.9f, .64f, .4f);
            case 3: return new Color(.24f, .6f, .66f);
            case 4: return new Color(.44f, .4f, .39f);
            case 5: return new Color(.9f, .89f, .95f);
            case 6: return new Color(.52f, .58f, .72f);
            case 7: return new Color(.95f, .8f, .44f);
            default: return new Color(.82f, .25f, .17f);
        }
    }

    internal static readonly Color TintStone = new Color(.52f, .55f, .50f), TintTimber = new Color(.2f, .14f, .1f),
        TintBrass = new Color(.88f, .66f, .27f), TintParapet = new Color(.1f, .19f, .17f), LampPaper = new Color(1f, .8f, .44f);

    // ---------------------------------------------------------------- materials

    private static Material LoadOrCreate(string name)
    {
        string path = Root + "/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard")) { name = "SLH_" + name };
            AssetDatabase.CreateAsset(material, path);
            material = AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        return material;
    }

    internal static Material Material(string name, Color color, float emission = 0f, float metallic = 0.05f, float smoothness = 0.22f)
    {
        Material material;
        if (Materials.TryGetValue(name, out material)) return material;
        material = LoadOrCreate(name);
        Shader shader = Shader.Find("Standard");
        if (shader == null) throw new InvalidOperationException("Built-in Standard shader is required.");
        material.shader = shader;
        material.color = color;
        material.mainTexture = null;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
        material.SetFloat("_Mode", 0f);
        material.SetOverrideTag("RenderType", "");
        material.SetInt("_SrcBlend", (int)BlendMode.One);
        material.SetInt("_DstBlend", (int)BlendMode.Zero);
        material.SetInt("_ZWrite", 1);
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHABLEND_ON");
        material.renderQueue = -1;
        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(material);
        Materials.Add(name, material);
        return material;
    }

    // Standard material in Fade mode, for HUD panels.
    internal static Material Glass(string name, Color color, float alpha)
    {
        Color tint = color;
        tint.a = alpha;
        Material material = Material(name, tint, 0f, 0f, 0.55f);
        material.SetFloat("_Mode", 2f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = (int)RenderQueue.Transparent;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", new Color(tint.r * 0.2f, tint.g * 0.2f, tint.b * 0.2f, 1f));
        return material;
    }

    // Tiled stone floor; one texture tile spans four metres.
    internal static Material FloorMaterial(int chapter, Color tone, Color grout)
    {
        string name = "Floor_C" + chapter;
        Material material = Material(name, Color.white, 0f, 0.02f, 0.14f);
        if (Textured.Add(name))
        {
            material.mainTexture = FloorTexture(chapter, tone, grout);
            EditorUtility.SetDirty(material);
        }
        return material;
    }

    // The sides and underside of a floor's slab: the colour of the joints between its tiles, flat. The slab carried
    // the floor's own material too, but its mesh lays no texture out (every corner takes one texel) and that texel was
    // a joint: the sides have always been this colour, by accident. Said plainly since 2026-12-27, when a check was
    // put on every drawn thing that takes a texture.
    internal static Material FloorSideMaterial(int chapter, Color tone, Color grout)
    {
        return Material("FloorSide_C" + chapter, Color.Lerp(tone, grout, .85f), 0f, .02f, .14f);
    }

    private static Material Custom(string name, string shaderName, Color color)
    {
        Material material;
        if (Materials.TryGetValue(name, out material)) return material;
        Shader shader = Shader.Find(shaderName);
        if (shader == null || !shader.isSupported)
            throw new InvalidOperationException("Shader " + shaderName + " is missing or unsupported.");
        material = LoadOrCreate(name);
        material.shader = shader;
        material.color = color;
        EditorUtility.SetDirty(material);
        Materials.Add(name, material);
        return material;
    }

    private static Material Instanced(Material material)
    {
        material.enableInstancing = true;
        return material;
    }

    // Vertex-coloured, wind-swaying foliage, rock and timber.
    internal static Material DetailMaterial()
    {
        Material material = Instanced(Custom("Detail_VertexColor", DetailShaderName, Color.white));
        material.SetFloat("_WindStrength", 0.085f);
        material.SetFloat("_WindSpeed", 1.15f);
        material.SetFloat("_Emission", 1.6f);
        return material;
    }

    // Alpha-tested grass cards, coloured per placement through the merged mesh.
    internal static Material FoliageMaterial()
    {
        Material material = Instanced(Custom("Foliage_Cutout", FoliageShaderName, Color.white));
        material.SetFloat("_Cutoff", 0.42f);
        material.SetFloat("_WindStrength", 0.17f);
        material.SetFloat("_WindSpeed", 1.3f);
        if (Textured.Add("Foliage_Cutout")) material.SetTexture("_MainTex", Texture("GrassBlades"));
        return material;
    }

    // Billboard particles keep the legacy particle shader; procedural particle instancing is not a mesh path.
    internal static Material Particles(string name, Color color, string textureName)
    {
        Material material = Custom(name, "Legacy Shaders/Particles/Additive", color);
        if (Textured.Add(name)) material.mainTexture = Texture(textureName);
        return material;
    }

    // Unlit instanced overlays: additive light pools and soft moss patches.
    internal static Material Overlay(string name, string shaderName, Color color, string textureName)
    {
        Material material = Instanced(Custom(name, shaderName, color));
        if (Textured.Add(name)) material.SetTexture("_MainTex", Texture(textureName));
        return material;
    }

    // An additive glow with no texture of its own: for the shapes of strikes and skills, which are their own light.
    internal static Material Glow(string name) { return Custom(name, AdditiveShaderName, Color.white); }

    // A glow that faces the eye wherever it stands: the light about a lamp, a flame or a flying bolt, from the
    // light-pool texture. Its colour is the light and its alpha scales it.
    internal static Material Halo(string name, Color color)
    {
        Material material = Instanced(Custom(name, HaloShaderName, color));
        if (Textured.Add(name)) material.SetTexture("_MainTex", Texture("LightPool"));
        return material;
    }

    // A ribbon of light behind something that flies: additive, tinted by the line's own colours, from the light-pool texture.
    internal static Material Ribbon(string name)
    {
        Material material = Custom(name, AdditiveShaderName, Color.white);
        if (Textured.Add(name)) material.SetTexture("_MainTex", Texture("LightPool"));
        return material;
    }

    // The light of skills, strikes and marks of damage: soft by its own measure, strong enough to bloom. Every shape
    // has a material of its own, so that it can take any colour and power without touching its neighbours.
    internal static Material Fx(string name) { return Custom(name, FxShaderName, Color.white); }

    // Smoke and dust: the one particle material that is not light, a soft grey veil over what stands behind it.
    internal static Material Smoke(string name, Color color)
    {
        Material material = Custom(name, "Legacy Shaders/Particles/Alpha Blended", color);
        if (Textured.Add(name)) material.mainTexture = Texture("LightPool");
        return material;
    }

    // The material of the local HUD: a canvas material that ignores depth, so the plate reads over the view models
    // the desktop player holds in front of it. One material serves every bar and line; each graphic brings its own texture.
    internal static Material Interface()
    {
        return Custom("Interface_OnTop", InterfaceShaderName, Color.white);
    }

    internal static Material Skybox(Color top, Color horizon, Color bottom, Color ridgeNear, Color ridgeFar, Vector3 sunDirection)
    {
        Material material = Custom("Skybox_Twilight", SkyShaderName, Color.white);
        material.SetColor("_Top", top);
        material.SetColor("_Horizon", horizon);
        material.SetColor("_Bottom", bottom);
        material.SetColor("_RidgeNear", ridgeNear);
        material.SetColor("_RidgeFar", ridgeFar);
        material.SetVector("_SunDirection", sunDirection);
        return material;
    }

    internal static Material Water(string name, Color shallow, Color deep)
    {
        Material material = Custom("Water_" + name, WaterShaderName, shallow);
        material.SetColor("_DeepColor", deep);
        if (Textured.Add("Water_" + name)) material.SetTexture("_Noise", Texture("Noise"));
        return material;
    }

    // One tint per enemy or weapon drives every part and state colour.
    internal static Material Actor(string name, float emission)
    {
        Material material = Custom(name, ActorShaderName, Color.white);
        material.SetFloat("_Emission", emission);
        return material;
    }

    internal static PostProcessProfile PostProfile()
    {
        string path = Root + "/PostProcessProfile.asset";
        PostProcessProfile profile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<PostProcessProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }
        foreach (PostProcessEffectSettings setting in profile.settings) UnityEngine.Object.DestroyImmediate(setting, true);
        profile.settings.Clear();
        Bloom bloom = profile.AddSettings<Bloom>();
        bloom.enabled.value = true; bloom.intensity.value = 0.85f; bloom.threshold.value = 1.05f; bloom.softKnee.value = 0.5f;
        bloom.diffusion.value = 6.5f; bloom.clamp.value = 65497f; bloom.fastMode.value = false; bloom.anamorphicRatio.value = 0f;
        bloom.color.value = new Color(1f, .93f, .82f); bloom.dirtIntensity.value = 0f;
        ColorGrading grading = profile.AddSettings<ColorGrading>();
        grading.enabled.value = true; grading.gradingMode.value = GradingMode.LowDefinitionRange; grading.postExposure.value = 0.12f;
        grading.contrast.value = 108f; grading.colorFilter.value = Color.white; grading.hueShift.value = 0f;
        grading.saturation.value = 116f; grading.temperature.value = 5f; grading.tint.value = 2f;
        Vignette vignette = profile.AddSettings<Vignette>();
        vignette.enabled.value = true; vignette.intensity.value = 0.3f; vignette.smoothness.value = 0.45f;
        vignette.roundness.value = 0.9f; vignette.rounded.value = false; vignette.color.value = new Color(0f, .02f, .06f, 1f);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    // PostProcessLayer needs the package resources; ClientSim copies them onto the player camera.
    internal static void ConfigurePostLayer(PostProcessLayer layer)
    {
        layer.volumeLayer = ~0;
        layer.antialiasingMode = PostProcessLayer.Antialiasing.None;
        layer.fog.enabled = true;
        foreach (string guid in AssetDatabase.FindAssets("t:PostProcessResources"))
        {
            PostProcessResources resources = AssetDatabase.LoadAssetAtPath<PostProcessResources>(AssetDatabase.GUIDToAssetPath(guid));
            if (resources == null) continue;
            FieldInfo field = typeof(PostProcessLayer).GetField("m_Resources", BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null) field.SetValue(layer, resources);
            break;
        }
    }

    // ---------------------------------------------------------------- textures

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seed * 83492791);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215f;
        }
    }

    private static int Wrap(int value, int period)
    {
        int result = value % period;
        return result < 0 ? result + period : result;
    }

    private static float ValueNoise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash(Wrap(x0, period), Wrap(y0, period), seed), b = Hash(Wrap(x0 + 1, period), Wrap(y0, period), seed);
        float c = Hash(Wrap(x0, period), Wrap(y0 + 1, period), seed), d = Hash(Wrap(x0 + 1, period), Wrap(y0 + 1, period), seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    private static float Fbm(float x, float y, int period, int seed, int octaves)
    {
        float sum = 0f, amplitude = 0.5f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += ValueNoise(x, y, period, seed + i * 31) * amplitude;
            norm += amplitude;
            amplitude *= 0.5f;
            x *= 2f;
            y *= 2f;
            period *= 2;
        }
        return sum / norm;
    }

    private static Texture2D StoreTexture(string name, int size, Color32[] pixels, bool linear, bool clamp, bool cutout)
    {
        Folder(Root + "/Textures");
        string path = Root + "/Textures/" + name + ".png";
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true, linear);
        texture.name = "SLH_" + name;
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Could not import generated texture " + path + ".");
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = !linear;
        importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 2;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.alphaIsTransparency = cutout;
        importer.maxTextureSize = size;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    internal static Texture2D Texture(string name)
    {
        Texture2D texture;
        if (Textures.TryGetValue(name, out texture)) return texture;
        if (name == "Noise")
        {
            const int size = 256;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size * 6f, v = y / (float)size * 6f;
                    float a = Fbm(u, v, 6, 11, 4), b = Fbm(u, v, 6, 73, 4);
                    float ridged = 1f - Mathf.Abs(Fbm(u, v, 12, 37, 3) * 2f - 1f);
                    pixels[y * size + x] = new Color(a, b, ridged, 1f);
                }
            texture = StoreTexture(name, size, pixels, false, false, false);
        }
        else if (name == "LightPool")
        {
            const int size = 128;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float falloff = Mathf.Clamp01(1f - distance);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(falloff * falloff * 1.3f) * 255));
                }
            texture = StoreTexture(name, size, pixels, true, true, false);
        }
        else if (name == "GrassBlades")
        {
            // Neutral luminance blades: the vertex colour of each card supplies the region's green.
            const int size = 128, blades = 17;
            Color32[] pixels = new Color32[size * size];
            System.Random rng = new System.Random(4242);
            float[] root = new float[blades], lean = new float[blades], top = new float[blades], shade = new float[blades], width = new float[blades];
            for (int k = 0; k < blades; k++)
            {
                root[k] = 5f + (float)rng.NextDouble() * 118f;
                lean[k] = (float)(rng.NextDouble() - 0.5) * 46f;
                top[k] = 46f + (float)rng.NextDouble() * 78f;
                shade[k] = 0.84f + (float)rng.NextDouble() * 0.16f;
                width[k] = 2.3f + (float)rng.NextDouble() * 1.7f;
            }
            for (int y = 0; y < size; y++)
                for (int k = 0; k < blades; k++)
                {
                    if (y >= top[k]) continue;
                    float t = y / top[k];
                    float centre = root[k] + lean[k] * t * t;
                    float half = width[k] * (1f - t) + 0.6f;
                    int x0 = Mathf.Max(0, Mathf.CeilToInt(centre - half)), x1 = Mathf.Min(size - 1, Mathf.FloorToInt(centre + half));
                    for (int x = x0; x <= x1; x++)
                    {
                        float edge = (x - (centre - half)) / Mathf.Max(0.01f, half * 2f);
                        float light = (0.5f + 0.5f * t) * shade[k] * (0.9f + edge * 0.16f);
                        byte value = (byte)(Mathf.Clamp01(light) * 255);
                        pixels[y * size + x] = new Color32(value, value, value, 255);
                    }
                }
            texture = StoreTexture(name, size, pixels, false, true, true);
        }
        else throw new ArgumentException("Unknown generated texture " + name);
        Textures.Add(name, texture);
        return texture;
    }

    private static Texture2D FloorTexture(int chapter, Color tone, Color grout)
    {
        const int size = 256, tiles = 4, tile = size / tiles;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float mottle = Fbm(x / (float)size * 5f, y / (float)size * 5f, 5, 300 + chapter, 4);
                float speck = Hash(x, y, 500 + chapter);
                int tx = x / tile, ty = y / tile;
                float tileShade = 0.93f + Hash(tx, ty, 700 + chapter) * 0.13f;
                int lx = x % tile, ly = y % tile;
                int edge = Mathf.Min(Mathf.Min(lx, tile - 1 - lx), Mathf.Min(ly, tile - 1 - ly));
                float groutMix = edge == 0 ? 1f : edge == 1 ? 0.45f : 0f;
                Color stone = tone * (tileShade * (0.9f + mottle * 0.2f) + (speck - 0.5f) * 0.06f);
                pixels[y * size + x] = Color.Lerp(stone, grout, groutMix * 0.85f);
            }
        return StoreTexture("Floor_C" + chapter, size, pixels, false, false, false);
    }

    // ---------------------------------------------------------------- shaders

    // Shaders are hand-written source files under Art/Shaders; generation only verifies that Unity compiled them.
    private static void EnsureShader(string file, string shaderName)
    {
        Shader shader;
        if (Shaders.TryGetValue(shaderName, out shader)) return;
        string path = "Assets/SevenLanterns/Art/Shaders/" + file + ".shader";
        shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
        if (shader == null) throw new InvalidOperationException("Missing shader source at " + path + ".");
        if (!shader.isSupported) throw new InvalidOperationException("Shader " + shaderName + " failed to compile.");
        Shaders.Add(shaderName, shader);
    }

    internal static void EnsureShaders()
    {
        EnsureShader("SLH_TwilightSky", SkyShaderName);
        EnsureShader("SLH_Detail", DetailShaderName);
        EnsureShader("SLH_Foliage", FoliageShaderName);
        EnsureShader("SLH_Additive", AdditiveShaderName);
        EnsureShader("SLH_FxGlow", FxShaderName);
        EnsureShader("SLH_Soft", SoftShaderName);
        EnsureShader("SLH_Water", WaterShaderName);
        EnsureShader("SLH_Actor", ActorShaderName);
        EnsureShader("SLH_Interface", InterfaceShaderName);
        EnsureShader("SLH_Halo", HaloShaderName);
    }

    // ---------------------------------------------------------------- props

    // One placement of a shared mesh. Every renderer of a mesh and material is drawn together in one instanced call.
    internal static Transform Prop(Transform parent, string meshName, Vector3 position, Vector3 angles, Vector3 scale, Material material, bool shadows = true)
    {
        GameObject gameObject = new GameObject(meshName);
        Transform transform = gameObject.transform;
        transform.SetParent(parent, false);
        transform.localPosition = position;
        transform.localEulerAngles = angles;
        transform.localScale = scale;
        gameObject.AddComponent<MeshFilter>().sharedMesh = Mesh(meshName);
        MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material ?? DetailMaterial();
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        renderer.receiveShadows = shadows;
        return transform;
    }

    internal static MeshBuilderClass Builder() { return new MeshBuilderClass(); }

    internal static Mesh StoreMesh(MeshBuilderClass builder, string folder, string name)
    {
        return Store(builder.Finish("SLH_" + name), folder + "/" + name + ".asset");
    }

    // ---------------------------------------------------------------- meshes

    internal static Mesh Mesh(string name)
    {
        Mesh mesh;
        if (Meshes.TryGetValue(name, out mesh)) return mesh;
        MeshBuilderClass builder = new MeshBuilderClass();
        int chapter, variant;
        string[] parts = name.Split('_');
        switch (name)
        {
            case "Block": builder.Box(); break;
            case "Slab": builder.Box(false); break;
            case "Quad": builder.Quad(new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f)); break;
            // Opaque white: light pools take their colour from the material, so vertex alpha must stay 1. And textured:
            // the pool is the light-pool texture itself. Without Textured() every corner of the quad carried the same
            // material-data coordinate instead, (0, .22), where the texture is clear, and no pool of light on the ground
            // was ever drawn, from the day they were made (2026-12-19) to the day the lamp's was looked for (2026-12-27).
            case "PoolQuad": builder.Textured(); builder.Paint(new Color(1f, 1f, 1f, 1f)); builder.Quad(new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f)); break;
            // Upright and opaque white: the halo shader stands it across the eye's way about its object's origin.
            case "HaloQuad": builder.Textured(); builder.Paint(new Color(1f, 1f, 1f, 1f)); builder.Quad(new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0)); break;
            // What flies from a weapon that strikes at a distance: an arrow, and a bolt of light; both lie along +Z, their points forward.
            case "ShotArrow": builder.ShotArrow(); break;
            case "ShotBolt": builder.ShotBolt(); break;
            case "Column": builder.Prism(16, .5f, .5f, -.5f, .5f, 0f, .04f); break;
            case "HexColumn": builder.Prism(12, .5f, .5f, -.5f, .5f, 0f, .055f); break;
            case "Cone": builder.Prism(16, .55f, 0f, -.5f, .5f, 0f, .04f); break;
            case "Bell": builder.Lathe(new[] { new Vector2(.3f, -.5f), new Vector2(.52f, -.32f), new Vector2(.6f, -.05f), new Vector2(.56f, .2f), new Vector2(.36f, .42f), new Vector2(.18f, .48f), new Vector2(0f, .5f) }, 24); break;
            case "Crystal": builder.Crystal(); break;
            case "Orb": builder.Icosphere(2, Vector3.zero, new Vector3(.5f, .5f, .5f), 0f, null, false); break;
            case "OrbLow": builder.Icosphere(1, Vector3.zero, new Vector3(.5f, .5f, .5f), 0f, null, false); break;
            case "Ring": builder.Ring(48, .31f, .5f, 360f); break;
            case "ThinRing": builder.Ring(56, .45f, .5f, 360f); break;
            case "BrokenRing": builder.Ring(48, .32f, .5f, 275f); break;
            case "Bow": builder.Ring(48, .39f, .5f, 190f); break;
            // Gameplay telegraphs keep their exact geometry.
            case "HazardRing": builder.Ring(36, 4f, 6.2f, 246.734f); break;
            case "Ramp": builder.Ramp(); break;
            case "Fan": builder.Fan(12, 120f); break;
            case "Arrow": builder.Arrow(); break;
            case "Torus": builder.Torus(.46f, .055f, 24, 8); break;
            case "BevelBox": builder.RoundBox(0.34f, 3); break;
            // The shapes of strikes and skills: flat, a metre across, drawn additively and scaled where they land.
            case "Disc": builder.Prism(40, .5f, .5f, 0f, .01f, 0f, 0f); break;
            case "SlashArc": builder.Ring(28, .42f, .5f, 150f); break;
            case "Cracks":
                // Nine crooked lines running out from a struck point, thin at the far end.
                for (int ray = 0; ray < 9; ray++)
                {
                    float angle = ray * (Mathf.PI * 2f / 9f) + (ray % 3) * .11f, reach = .3f + (ray % 4) * .06f;
                    Vector3 knee = new Vector3(Mathf.Sin(angle + .16f) * reach * .45f, .006f, Mathf.Cos(angle + .16f) * reach * .45f);
                    builder.Segment(new Vector3(Mathf.Sin(angle) * .05f, .008f, Mathf.Cos(angle) * .05f), knee, .014f, .009f, 4, 0f, 0f);
                    builder.Segment(knee, new Vector3(Mathf.Sin(angle) * reach, .004f, Mathf.Cos(angle) * reach), .009f, .002f, 4, 0f, 0f);
                }
                break;
            case "Vines":
                // A ring of thorned shoots standing up out of the ground and leaning outwards.
                for (int shoot = 0; shoot < 14; shoot++)
                {
                    float angle = shoot * (Mathf.PI * 2f / 14f) + (shoot % 2) * .2f, lean = .1f + (shoot % 3) * .04f;
                    builder.Segment(new Vector3(Mathf.Sin(angle) * .3f, 0f, Mathf.Cos(angle) * .3f),
                        new Vector3(Mathf.Sin(angle) * (.3f + lean), .16f + (shoot % 3) * .07f, Mathf.Cos(angle) * (.3f + lean)), .018f, .002f, 4, 0f, 0f);
                }
                break;
            // A pillar of light, a metre tall from its base, that the runtime stands up and scales to the blow.
            case "Pillar": builder.Lathe(new[] { new Vector2(.5f, 0f), new Vector2(.47f, .3f), new Vector2(.41f, .65f), new Vector2(.32f, 1f) }, 24); break;
            case "Dome": builder.Lathe(new[] { new Vector2(.5f, 0f), new Vector2(.48f, .12f), new Vector2(.4f, .26f), new Vector2(.27f, .38f), new Vector2(.12f, .46f), new Vector2(0f, .48f) }, 20); break;
            case "GrassCard": builder.Textured(); builder.FaceUp(); builder.Card(0f, .9f); break;
            case "GrassClump": builder.Textured(); builder.FaceUp(); builder.Card(0f, .9f); builder.Card(Mathf.PI / 3f, .9f); builder.Card(Mathf.PI * 2f / 3f, .9f); break;
            case "LanternPost": builder.LanternPost(); break;
            case "Brazier": builder.Brazier(); break;
            case "Anvil": builder.Anvil(); break;
            case "Pylon": builder.Pylon(); break;
            case "ShrineLamp": builder.ShrineLamp(); break;
            case "Shell": builder.Shell(); break;
            case "Crane": builder.Crane(); break;
            case "Mushroom": builder.Mushroom(); break;
            default:
                if (parts[0] == "Parapet" && parts.Length == 3) builder.ParapetRun(int.Parse(parts[1]) / 100f, int.Parse(parts[2]) / 10f);
                else if (parts[0] == "Rock") { ParseVariant(name, out chapter, out variant); builder.Rock(variant, Greens(chapter).rock, variant < 2 ? 2 : 1); }
                else if (parts[0] == "Tree") { ParseVariant(name, out chapter, out variant); builder.Tree(chapter, variant); }
                else if (parts[0] == "Pine") { ParseVariant(name, out chapter, out variant); builder.Pine(chapter, variant); }
                else if (parts[0] == "Flower") { ParseVariant(name, out chapter, out variant); builder.Flower(chapter, variant); }
                else if (parts[0] == "Bush") { ParseVariant(name, out chapter, out variant); builder.Bush(chapter, variant); }
                else if (parts[0] == "Fern") { ParseVariant(name, out chapter, out variant); Foliage fern = Greens(chapter); builder.Grass(9, 300 + chapter, fern.grassDark * .85f, fern.grassLight, .75f, 1.3f, .035f); }
                else if (parts[0] == "Reed") { ParseVariant(name, out chapter, out variant); Foliage reed = Greens(chapter); builder.Grass(8, 400 + variant, reed.grassDark, reed.grassLight, 1.0f, 1.5f, .03f); }
                else if (parts[0] == "Kelp") { ParseVariant(name, out chapter, out variant); builder.Kelp(chapter, variant); }
                else if (parts[0] == "Coral") { ParseVariant(name, out chapter, out variant); builder.Coral(chapter, variant); }
                else if (parts[0] == "Snag") { ParseVariant(name, out chapter, out variant); builder.Snag(chapter, variant); }
                else if (parts[0] == "Spire") { ParseVariant(name, out chapter, out variant); builder.Spire(chapter, variant); }
                else if (parts[0] == "Torii") { ParseVariant(name, out chapter, out variant); builder.Torii(GateTint(chapter)); }
                else if (parts[0] == "Banner") { ParseVariant(name, out chapter, out variant); builder.Banner(Greens(chapter).cloth); }
                else if (parts[0] == "PillarStone") { ParseVariant(name, out chapter, out variant); builder.PillarStone(Greens(chapter).stone); }
                else if (parts[0] == "Hedge") { ParseVariant(name, out chapter, out variant); builder.Hedge(chapter); }
                else throw new ArgumentException("Unknown original mesh " + name);
                break;
        }
        mesh = Store(builder.Finish("SLH_" + name), MeshFolder + "/" + name + ".asset");
        Meshes.Add(name, mesh);
        return mesh;
    }

    // A floor surface whose UVs tile every four metres, sized to the room it covers.
    internal static Mesh FloorTop(float width, float depth)
    {
        string name = "FloorTop_" + Mathf.RoundToInt(width * 10) + "x" + Mathf.RoundToInt(depth * 10);
        Mesh mesh;
        if (Meshes.TryGetValue(name, out mesh)) return mesh;
        MeshBuilderClass builder = new MeshBuilderClass();
        builder.Textured();
        builder.Quad(new Vector3(-width / 2, 0, depth / 2), new Vector3(width / 2, 0, depth / 2), new Vector3(width / 2, 0, -depth / 2), new Vector3(-width / 2, 0, -depth / 2), width / 4f, depth / 4f);
        mesh = Store(builder.Finish("SLH_" + name), MeshFolder + "/" + name + ".asset");
        Meshes.Add(name, mesh);
        return mesh;
    }

    // "Family_C<chapter>_<variant>" or "Family_C<chapter><variant>": the variant letter may follow the chapter directly.
    private static void ParseVariant(string name, out int chapter, out int variant)
    {
        string[] parts = name.Split('_');
        string code = parts.Length > 1 ? parts[1] : "C1";
        int start = code.Length > 0 && !char.IsDigit(code[0]) ? 1 : 0;
        int digits = start;
        while (digits < code.Length && (char.IsDigit(code[digits]) || code[digits] == '-')) digits++;
        string letter = digits < code.Length ? code.Substring(digits) : parts.Length > 2 ? parts[2] : "A";
        chapter = digits > start ? int.Parse(code.Substring(start, digits - start)) : 1;
        variant = letter.Length > 0 ? letter[0] - 'A' : 0;
    }

    private static Mesh Store(Mesh fresh, string path)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = fresh;
            AssetDatabase.CreateAsset(mesh, path);
        }
        else
        {
            // Same path as an earlier build: rewrite the existing asset so that its GUID, and every reference to
            // it in the saved scene, stay valid. The data goes in through the Mesh API and not as a serialized copy:
            // that replaces the vertex buffers on the graphics card as well, so a mesh whose shape changed in this
            // run looks different at once in the same editor session. (A serialized copy reaches the file, but the
            // card keeps drawing the old buffers until the asset is imported again.)
            mesh.Clear();
            mesh.indexFormat = fresh.indexFormat;
            mesh.vertices = fresh.vertices;
            mesh.triangles = fresh.triangles;
            mesh.uv = fresh.uv;
            mesh.colors32 = fresh.colors32;
            mesh.normals = fresh.normals;
            mesh.bounds = fresh.bounds;
            UnityEngine.Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(mesh);
        }
        Written.Add(path);
        return mesh;
    }

    // ---------------------------------------------------------------- mesh builder

    internal delegate Color Shade(Vector3 point, Vector3 normal);

    private static Vector3 Circle(float radius, float y, float angle)
    {
        return new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius);
    }

    private static Color Gray(float value) { return new Color(value, value, value, 0f); }

    private static float Jitter(Vector3 direction)
    {
        return Mathf.Abs(Mathf.Sin(Vector3.Dot(direction, new Vector3(12.9898f, 78.233f, 37.719f))) * 43758.5453f % 1f);
    }

    private struct Face { public int a, b, c; public Face(int a, int b, int c) { this.a = a; this.b = b; this.c = c; } }

    internal sealed class MeshBuilderClass
    {
        private static readonly Vector3[] IcoVertices =
        {
            new Vector3(-1, 1.618f, 0), new Vector3(1, 1.618f, 0), new Vector3(-1, -1.618f, 0), new Vector3(1, -1.618f, 0),
            new Vector3(0, -1, 1.618f), new Vector3(0, 1, 1.618f), new Vector3(0, -1, -1.618f), new Vector3(0, 1, -1.618f),
            new Vector3(1.618f, 0, -1), new Vector3(1.618f, 0, 1), new Vector3(-1.618f, 0, -1), new Vector3(-1.618f, 0, 1)
        };
        private static readonly int[] IcoFaces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> indices = new List<int>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<Color32> colors = new List<Color32>();
        private Matrix4x4 matrix = Matrix4x4.identity;
        // Unpainted primitives stay rigid: alpha doubles as the wind weight.
        private Color tint = new Color(1f, 1f, 1f, 0f);
        // Material carried per vertex: props use uv.x as an emission mask, actors use colour.a.
        private float emission, metallic, gloss = 0.22f;
        private bool realUV, actor, faceUp;

        public void Push(Vector3 position, Vector3 angles, Vector3 scale) { matrix = Matrix4x4.TRS(position, Quaternion.Euler(angles), scale); }
        public void Reset() { matrix = Matrix4x4.identity; }
        // Mesh UVs are texture coordinates (floors, grass cards) instead of material data.
        public void Textured() { realUV = true; }
        // Actor mode: emission in colour.a and metallic in uv.x, read by the SLH/Actor shader.
        public void Actor() { actor = true; }
        public void FaceUp() { faceUp = true; }
        public void Paint(Color color) { tint = color; }
        // Rigid material: the wind weight is cleared so painted stone and metal never sway.
        public void Paint(Color color, float glow, float metal, float shine) { tint = new Color(color.r, color.g, color.b, 0f); emission = glow; metallic = metal; gloss = shine; }

        private void Vertex(Vector3 point, Vector2 coordinate, Color color)
        {
            vertices.Add(matrix.MultiplyPoint3x4(point));
            uv.Add(realUV ? coordinate : new Vector2(actor ? metallic : emission, gloss));
            colors.Add(actor ? new Color(color.r, color.g, color.b, emission) : color);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = vertices.Count;
            Vertex(a, Vector2.zero, tint); Vertex(b, Vector2.right, tint); Vertex(c, Vector2.up, tint);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Quad(a, b, c, d, 1f, 1f); }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float v)
        {
            int i = vertices.Count;
            Vertex(a, Vector2.zero, tint); Vertex(b, new Vector2(u, 0), tint); Vertex(c, new Vector2(u, v), tint); Vertex(d, new Vector2(0, v), tint);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }
        // A quad with a texture coordinate of its own at each corner, for a patch cut into small squares.
        public void QuadUv(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = vertices.Count;
            Vertex(a, ua, tint); Vertex(b, ub, tint); Vertex(c, uc, tint); Vertex(d, ud, tint);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }
        // Ground quad with its own colour at each corner, for terrain shading.
        public void Ground(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            int i = vertices.Count;
            Vertex(a, Vector2.zero, ca); Vertex(b, Vector2.right, cb); Vertex(c, Vector2.one, cc); Vertex(d, Vector2.up, cd);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        public void Box() { Box(true); }
        public void Box(bool top)
        {
            Vector3 a = new Vector3(-.5f, -.5f, -.5f), b = new Vector3(.5f, -.5f, -.5f);
            Vector3 c = new Vector3(.5f, -.5f, .5f), d = new Vector3(-.5f, -.5f, .5f);
            Vector3 e = a + Vector3.up, f = b + Vector3.up, g = c + Vector3.up, h = d + Vector3.up;
            Quad(a, e, f, b); Quad(b, f, g, c); Quad(c, g, h, d); Quad(d, h, e, a);
            if (top) Quad(e, h, g, f);
            Quad(a, d, c, b);
        }
        public void Box(float half)
        {
            Push(Vector3.zero, Vector3.zero, new Vector3(half * 2f, half * 2f, half * 2f));
            Box();
            Reset();
        }

        // A single vertical grass card, one metre wide and tall, rooted at the origin, in the current tint.
        public void Card(float yaw, float sway)
        {
            Vector3 side = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)) * .5f;
            Color low = new Color(tint.r, tint.g, tint.b, 0f), high = new Color(tint.r, tint.g, tint.b, sway);
            int i = vertices.Count;
            Vertex(-side, new Vector2(0, 0), low); Vertex(side, new Vector2(1, 0), low);
            Vertex(side + Vector3.up, new Vector2(1, 1), high); Vertex(-side + Vector3.up, new Vector2(0, 1), high);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        // A cube with its edges and corners partly pulled toward the inscribed sphere: flat faces, chamfered edges.
        public void RoundBox(float roundness, int divisions)
        {
            Vector3[] normals = { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            foreach (Vector3 normal in normals)
            {
                Vector3 t1 = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 t2 = Vector3.Cross(normal, t1);
                for (int i = 0; i < divisions; i++)
                    for (int j = 0; j < divisions; j++)
                    {
                        float u0 = i / (float)divisions - .5f, u1 = (i + 1) / (float)divisions - .5f;
                        float v0 = j / (float)divisions - .5f, v1 = (j + 1) / (float)divisions - .5f;
                        Vector3 a = Shrink(normal * .5f + t1 * u0 + t2 * v0, roundness), b = Shrink(normal * .5f + t1 * u1 + t2 * v0, roundness);
                        Vector3 c = Shrink(normal * .5f + t1 * u1 + t2 * v1, roundness), d = Shrink(normal * .5f + t1 * u0 + t2 * v1, roundness);
                        if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) Quad(a, d, c, b); else Quad(a, b, c, d);
                    }
            }
        }
        private static Vector3 Shrink(Vector3 point, float roundness) { return Vector3.Lerp(point, point.normalized * .5f, roundness); }

        // Vertical prism centred on the Y axis with chamfered ends.
        public void Prism(int sides, float bottom, float top, float y0, float y1, float phase, float bevel)
        {
            float inset = Mathf.Min(bevel, Mathf.Min(bottom, top) * 0.45f);
            float height = y1 - y0;
            if (inset <= 0f || height < inset * 2.5f)
            {
                Band(sides, bottom, y0, top, y1, phase);
            }
            else
            {
                Band(sides, bottom - inset, y0, bottom, y0 + inset, phase);
                Band(sides, bottom, y0 + inset, top, y1 - inset, phase);
                Band(sides, top, y1 - inset, top - inset, y1, phase);
            }
            Cap(sides, top - inset * .5f, y1, true, phase);
            Cap(sides, bottom - inset * .5f, y0, false, phase);
        }

        private void Band(int sides, float r0, float y0, float r1, float y1, float phase)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = phase + i * Tau / sides, b = phase + (i + 1) * Tau / sides;
                Vector3 p = Circle(r0, y0, a), q = Circle(r0, y0, b), r = Circle(r1, y1, a), s = Circle(r1, y1, b);
                if (r1 <= 0.0001f) Triangle(p, q, new Vector3(0, y1, 0));
                else Quad(p, q, s, r);
            }
        }

        private void Cap(int sides, float radius, float y, bool up, float phase)
        {
            if (radius <= 0.0001f) return;
            Vector3 centre = new Vector3(0, y, 0);
            for (int i = 0; i < sides; i++)
            {
                float a = phase + i * Tau / sides, b = phase + (i + 1) * Tau / sides;
                Vector3 p = Circle(radius, y, a), q = Circle(radius, y, b);
                if (up) Triangle(centre, p, q); else Triangle(centre, q, p);
            }
        }

        // Coloured tapered segment between two points. Sway (wind weight, 0..1) is stored in vertex alpha.
        public void Segment(Vector3 from, Vector3 to, float radius0, float radius1, int sides, float sway, float phase)
        {
            Vector3 axis = (to - from).normalized;
            Vector3 t1 = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 t2 = Vector3.Cross(axis, t1);
            Color color = tint;
            if (!actor) color.a = sway;
            for (int i = 0; i < sides; i++)
            {
                float a = phase + i * Tau / sides, b = phase + (i + 1) * Tau / sides;
                Vector3 d0 = t1 * Mathf.Sin(a) + t2 * Mathf.Cos(a), d1 = t1 * Mathf.Sin(b) + t2 * Mathf.Cos(b);
                int index = vertices.Count;
                Vertex(from + d0 * radius0, Vector2.zero, color); Vertex(from + d1 * radius0, Vector2.right, color);
                Vertex(to + d1 * radius1, Vector2.one, color); Vertex(to + d0 * radius1, Vector2.up, color);
                indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                indices.Add(index); indices.Add(index + 2); indices.Add(index + 3);
            }
        }

        public void Lathe(Vector2[] profile, int sides) { Lathe(profile, sides, 0f); }

        public void Lathe(Vector2[] profile, int sides, float phase)
        {
            for (int s = 0; s < sides; s++)
                for (int p = 0; p < profile.Length - 1; p++)
                {
                    float a = phase + s * Tau / sides, b = phase + (s + 1) * Tau / sides;
                    Vector2 lower = profile[p], upper = profile[p + 1];
                    if (upper.x <= 0.0001f)
                    {
                        if (lower.x > 0.0001f) Triangle(Circle(lower.x, lower.y, a), Circle(lower.x, lower.y, b), new Vector3(0, upper.y, 0));
                        continue;
                    }
                    if (lower.x <= 0.0001f)
                    {
                        Triangle(new Vector3(0, lower.y, 0), Circle(upper.x, upper.y, b), Circle(upper.x, upper.y, a));
                        continue;
                    }
                    Quad(Circle(lower.x, lower.y, a), Circle(lower.x, lower.y, b), Circle(upper.x, upper.y, b), Circle(upper.x, upper.y, a));
                }
        }

        public void Torus(float major, float minor, int segments, int sides)
        {
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    float a = i * Tau / segments, b = (i + 1) * Tau / segments, c = j * Tau / sides, d = (j + 1) * Tau / sides;
                    Vector3 p = TorusPoint(major, minor, a, c), q = TorusPoint(major, minor, b, c), r = TorusPoint(major, minor, b, d), s = TorusPoint(major, minor, a, d);
                    Vector3 outward = p - new Vector3(major * Mathf.Sin(a), 0, major * Mathf.Cos(a));
                    if (Vector3.Dot(Vector3.Cross(q - p, r - p), outward) < 0f) Quad(p, s, r, q); else Quad(p, q, r, s);
                }
        }
        private static Vector3 TorusPoint(float major, float minor, float u, float v)
        {
            return new Vector3((major + minor * Mathf.Cos(v)) * Mathf.Sin(u), minor * Mathf.Sin(v), (major + minor * Mathf.Cos(v)) * Mathf.Cos(u));
        }

        public void Crystal()
        {
            const int sides = 6;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Tau / sides, b = (i + 1) * Tau / sides;
                Vector3 p = Circle(.5f, -.22f, a), q = Circle(.5f, -.22f, b), r = Circle(.42f, .3f, a), s = Circle(.42f, .3f, b);
                Quad(p, q, s, r);
                Triangle(r, s, new Vector3(0, .72f, 0));
                Triangle(q, p, new Vector3(0, -.5f, 0));
            }
        }

        // Flat-shaded sphere. Colours and sway come from shade; noise lumps the surface for rocks and canopies.
        public void Icosphere(int level, Vector3 centre, Vector3 radii, float noise, Shade shade, bool flattenBottom)
        {
            List<Vector3> points; List<Face> faces;
            Subdivide(level, out points, out faces);
            Vector3[] placed = Place(points, radii, noise, flattenBottom);
            foreach (Face face in faces)
            {
                Vector3 a = placed[face.a], b = placed[face.b], c = placed[face.c];
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(normal, a + b + c) < 0f) { Vector3 swap = b; b = c; c = swap; normal = -normal; }
                Color color = shade == null ? tint : shade(centre + (a + b + c) / 3f, normal.normalized);
                int index = vertices.Count;
                Vertex(centre + a, Vector2.zero, color); Vertex(centre + b, Vector2.right, color); Vertex(centre + c, Vector2.up, color);
                indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
            }
        }

        // Smooth sphere with shared vertices: a fraction of the storage, used for bodies, bushes and distant rock.
        public void Orb(int level, Vector3 centre, Vector3 radii, float noise, Shade shade)
        {
            List<Vector3> points; List<Face> faces;
            Subdivide(level, out points, out faces);
            Vector3[] placed = Place(points, radii, noise, false);
            int first = vertices.Count;
            for (int i = 0; i < placed.Length; i++)
                Vertex(centre + placed[i], Vector2.zero, shade == null ? tint : shade(centre + placed[i], placed[i].normalized));
            foreach (Face face in faces)
            {
                Vector3 a = placed[face.a], b = placed[face.b], c = placed[face.c];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) >= 0f)
                { indices.Add(first + face.a); indices.Add(first + face.b); indices.Add(first + face.c); }
                else
                { indices.Add(first + face.a); indices.Add(first + face.c); indices.Add(first + face.b); }
            }
        }

        private static void Subdivide(int level, out List<Vector3> points, out List<Face> faces)
        {
            points = new List<Vector3>(IcoVertices);
            faces = new List<Face>();
            for (int i = 0; i < IcoFaces.Length; i += 3) faces.Add(new Face(IcoFaces[i], IcoFaces[i + 1], IcoFaces[i + 2]));
            Dictionary<long, int> middle = new Dictionary<long, int>();
            for (int l = 0; l < level; l++)
            {
                List<Face> next = new List<Face>();
                foreach (Face face in faces)
                {
                    int ab = Middle(points, middle, face.a, face.b), bc = Middle(points, middle, face.b, face.c), ca = Middle(points, middle, face.c, face.a);
                    next.Add(new Face(face.a, ab, ca)); next.Add(new Face(face.b, bc, ab)); next.Add(new Face(face.c, ca, bc)); next.Add(new Face(ab, bc, ca));
                }
                faces = next;
            }
        }

        private static Vector3[] Place(List<Vector3> points, Vector3 radii, float noise, bool flattenBottom)
        {
            Vector3[] placed = new Vector3[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 direction = points[i].normalized;
                placed[i] = Vector3.Scale(direction, radii) * (1f + (Jitter(direction) - 0.5f) * 2f * noise);
                if (flattenBottom && placed[i].y < -radii.y * 0.42f) placed[i].y = -radii.y * 0.42f;
            }
            return placed;
        }

        private static int Middle(List<Vector3> points, Dictionary<long, int> cache, int a, int b)
        {
            long key = Mathf.Min(a, b) * 100000L + Mathf.Max(a, b);
            int index;
            if (cache.TryGetValue(key, out index)) return index;
            index = points.Count;
            points.Add(((points[a] + points[b]) * 0.5f).normalized);
            cache.Add(key, index);
            return index;
        }

        public void Ring(int sides, float inner, float outer, float angle)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = i * angle * Mathf.Deg2Rad / sides, b = (i + 1) * angle * Mathf.Deg2Rad / sides;
                Vector3 p = Circle(outer, -.08f, a), q = Circle(outer, -.08f, b);
                Vector3 r = Circle(inner, -.08f, a), s = Circle(inner, -.08f, b);
                Vector3 up = Vector3.up * .16f;
                Quad(q, q + up, p + up, p);
                Quad(r, r + up, s + up, s);
                Quad(q + up, s + up, r + up, p + up);
                Quad(p, r, s, q);
                if (i == 0 && angle < 360f) Quad(p, p + up, r + up, r);
                if (i == sides - 1 && angle < 360f) Quad(s, s + up, q + up, q);
            }
        }
        internal void Ramp()
        {
            Vector3 a = new Vector3(-.5f, -.5f, -.5f), b = new Vector3(.5f, -.5f, -.5f);
            Vector3 c = new Vector3(.5f, -.5f, .5f), d = new Vector3(-.5f, -.5f, .5f);
            Vector3 g = new Vector3(.5f, .5f, .5f), h = new Vector3(-.5f, .5f, .5f);
            Quad(a, h, g, b); Quad(d, c, g, h); Quad(a, b, c, d);
            Triangle(b, g, c); Triangle(a, d, h);
        }
        internal void Fan(int sides, float angle)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = (-angle * .5f + i * angle / sides) * Mathf.Deg2Rad;
                float b = (-angle * .5f + (i + 1) * angle / sides) * Mathf.Deg2Rad;
                Triangle(Vector3.zero, Circle(1f, 0f, a), Circle(1f, 0f, b));
                Triangle(Vector3.zero, Circle(1f, 0f, b), Circle(1f, 0f, a));
            }
        }
        internal void Arrow()
        {
            Vector3 a = new Vector3(-.12f, 0f, -.5f), b = new Vector3(.12f, 0f, -.5f);
            Vector3 c = new Vector3(.12f, 0f, .1f), d = new Vector3(-.12f, 0f, .1f);
            Quad(a, d, c, b); Quad(b, c, d, a);
            Triangle(new Vector3(-.42f, 0f, .05f), new Vector3(0f, 0f, .6f), new Vector3(.42f, 0f, .05f));
            Triangle(new Vector3(.42f, 0f, .05f), new Vector3(0f, 0f, .6f), new Vector3(-.42f, 0f, .05f));
        }

        // ------------------------------------------------------------ composite props (origin at ground level)

        // A ragged conifer tier: rim darker than the tip, tip swaying more than the rim.
        private void ConeTier(int sides, float radius, float y0, float height, Color rim, Color tip, float phase, float sway0, float sway1)
        {
            Color low = rim, high = tip; low.a = sway0; high.a = sway1;
            for (int i = 0; i < sides; i++)
            {
                float a = phase + i * Tau / sides, b = phase + (i + 1) * Tau / sides;
                float ra = radius * (0.9f + Jitter(new Vector3(Mathf.Sin(a), i, Mathf.Cos(a))) * 0.2f);
                float rb = radius * (0.9f + Jitter(new Vector3(Mathf.Sin(b), i, Mathf.Cos(b))) * 0.2f);
                Vector3 point = new Vector3(0, y0 + height, 0);
                int index = vertices.Count;
                Vertex(Circle(ra, y0, a), Vector2.zero, low); Vertex(Circle(rb, y0, b), Vector2.right, low); Vertex(point, Vector2.up, high);
                indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                index = vertices.Count;
                Vertex(Circle(rb, y0, b), Vector2.zero, low); Vertex(Circle(ra, y0, a), Vector2.right, low); Vertex(new Vector3(0, y0, 0), Vector2.up, low);
                indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
            }
        }

        public void Tree(int chapter, int variant)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            System.Random rng = new System.Random(4001 + chapter * 37 + variant * 911);
            float size = variant == 0 ? 1f : variant == 1 ? 1.18f : 0.84f;
            float trunkHeight = 2.1f * size, radius = 0.26f * size;
            float yaw = (float)rng.NextDouble() * 360f;
            Vector3 lean = Quaternion.Euler(0, yaw, 0) * new Vector3(0.22f * size, 0, 0);
            Vector3 k0 = Vector3.zero, k1 = lean * 0.3f + Vector3.up * trunkHeight * 0.4f, k2 = lean * 0.7f + Vector3.up * trunkHeight * 0.75f, k3 = lean + Vector3.up * trunkHeight;
            Paint(f.trunk * 0.82f); Segment(new Vector3(0, -0.06f, 0), k1, radius * 1.55f, radius * 1.05f, 7, 0f, 0.2f);
            Paint(f.trunk * 0.94f); Segment(k1, k2, radius * 1.05f, radius * 0.85f, 7, 0.1f, 0.2f);
            Paint(f.trunk); Segment(k2, k3, radius * 0.85f, radius * 0.7f, 7, 0.2f, 0.2f);
            // Two boughs reaching into the canopy so it does not float.
            Segment(k2, k2 + new Vector3(0.9f * size, 0.75f * size, 0.25f), radius * 0.5f, radius * 0.22f, 5, 0.25f, 0f);
            Segment(k2, k2 + new Vector3(-0.8f * size, 0.7f * size, -0.35f), radius * 0.45f, radius * 0.2f, 5, 0.25f, 0f);
            Vector3 crown = k3;
            float spread = 1.55f * size;
            Vector3[] blobs = variant == 2
                ? new[] { new Vector3(0, 1.0f, 0), new Vector3(0.75f, 0.25f, 0.3f), new Vector3(-0.7f, 0.3f, -0.35f) }
                : variant == 0
                ? new[] { new Vector3(0, 1.05f, 0), new Vector3(1.0f, 0.25f, 0.35f), new Vector3(-0.95f, 0.2f, -0.4f), new Vector3(0.1f, 1.75f, -0.55f) }
                : new[] { new Vector3(0, 1.05f, 0), new Vector3(1.1f, 0.3f, 0.3f), new Vector3(-1.05f, 0.25f, -0.5f), new Vector3(0.2f, 1.8f, -0.5f), new Vector3(-0.3f, 0.5f, 1.0f) };
            float low = crown.y, high = crown.y + 1.75f * size + spread * 0.8f;
            foreach (Vector3 blob in blobs)
            {
                float lump = 0.9f + (float)rng.NextDouble() * 0.3f;
                Vector3 centre = crown + Vector3.Scale(blob, new Vector3(spread, spread * 0.85f, spread));
                Icosphere(1, centre, new Vector3(spread * lump, spread * 0.86f * lump, spread * lump), 0.16f, (point, normal) =>
                {
                    float t = Mathf.Clamp01((point.y - low) / (high - low));
                    Color color = Color.Lerp(f.leafDark, f.leafLight, t * t * 0.85f + Jitter(point) * 0.15f);
                    color.a = 0.45f + t * 0.4f;
                    return color;
                }, false);
            }
        }

        public void Pine(int chapter, int variant)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            System.Random rng = new System.Random(5003 + chapter * 41 + variant * 733);
            float size = variant == 0 ? 1f : 1.25f;
            float phase = (float)rng.NextDouble() * Tau;
            Paint(f.trunk); Segment(new Vector3(0, -0.06f, 0), Vector3.up * 1.5f * size, 0.3f * size, 0.16f * size, 7, 0f, phase);
            const int tiers = 4;
            for (int t = 0; t < tiers; t++)
            {
                float k = t / (float)(tiers - 1);
                ConeTier(9, Mathf.Lerp(1.8f, 0.62f, k) * size, (0.9f + t * 0.92f) * size, (1.8f - k * 0.4f) * size,
                    Color.Lerp(f.leafDark, f.leafLight, k * 0.45f), Color.Lerp(f.leafDark, f.leafLight, 0.5f + k * 0.5f), phase + t * 0.35f, 0.25f + k * 0.3f, 0.5f + k * 0.35f);
            }
        }

        // Dead tree: bare tapered limbs, for the dry canyon and the burnt city.
        public void Snag(int chapter, int variant)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            System.Random rng = new System.Random(4201 + chapter * 37 + variant * 911);
            float size = variant == 0 ? 1f : 1.3f;
            float yaw = (float)rng.NextDouble() * 360f;
            Vector3 lean = Quaternion.Euler(0, yaw, 0) * new Vector3(0.32f * size, 0, 0);
            Vector3 k1 = lean * 0.25f + Vector3.up * 1.3f * size, k2 = lean * 0.7f + Vector3.up * 2.4f * size, k3 = lean + Vector3.up * 3.1f * size;
            Paint(f.trunk * 0.8f); Segment(new Vector3(0, -0.06f, 0), k1, 0.3f * size, 0.17f * size, 6, 0f, 0.2f);
            Paint(f.trunk * 0.92f); Segment(k1, k2, 0.17f * size, 0.09f * size, 5, 0.1f, 0.2f);
            Segment(k2, k3, 0.09f * size, 0.02f, 5, 0.2f, 0.2f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 start = i < 2 ? k1 : k2;
                float angle = yaw + i * 2.4f;
                Vector3 reach = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 knee = start + (reach * 0.75f + Vector3.up * 0.8f) * size;
                Paint(f.trunk * 0.88f); Segment(start, knee, 0.07f * size, 0.035f * size, 4, 0.15f, angle);
                Segment(knee, knee + (reach * 0.5f + Vector3.up * 0.65f) * size, 0.035f * size, 0.008f, 4, 0.25f, angle);
            }
        }

        public void Bush(int chapter, int variant)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            System.Random rng = new System.Random(4100 + chapter * 37 + variant * 911);
            float size = variant == 0 ? 1f : 1.25f;
            Paint(f.trunk); Segment(new Vector3(0, -0.05f, 0), new Vector3(0.05f, 0.35f, 0), 0.07f, 0.045f, 5, 0f, 0.2f);
            float low = 0f, high = 1.05f * size;
            Vector3[] blobs = variant == 0
                ? new[] { new Vector3(0, 0.46f, 0), new Vector3(0.44f, 0.34f, 0.16f), new Vector3(-0.4f, 0.32f, -0.2f) }
                : new[] { new Vector3(0, 0.5f, 0), new Vector3(0.48f, 0.38f, 0.2f), new Vector3(-0.44f, 0.36f, -0.22f), new Vector3(0.02f, 0.72f, 0.3f) };
            foreach (Vector3 blob in blobs)
            {
                float lump = 0.9f + (float)rng.NextDouble() * 0.25f;
                Vector3 centre = Vector3.Scale(blob, Vector3.one * size);
                float radius = 0.5f * size * lump;
                Icosphere(1, centre, new Vector3(radius * 1.15f, radius * 0.86f, radius * 1.1f), 0.2f, (point, normal) =>
                {
                    float t = Mathf.Clamp01((point.y - low) / (high - low));
                    Color color = Color.Lerp(f.leafDark, f.leafLight, t * t * 0.8f + Jitter(point) * 0.2f);
                    color.a = 0.5f + t * 0.45f;
                    return color;
                }, false);
            }
        }

        public void Rock(int variant, Color tint, int level)
        {
            System.Random rng = new System.Random(6007 + variant * 97);
            Vector3 radii = new Vector3(0.62f + (float)rng.NextDouble() * 0.3f, 0.42f + (float)rng.NextDouble() * 0.28f, 0.6f + (float)rng.NextDouble() * 0.34f);
            Icosphere(level, new Vector3(0, radii.y * 0.42f, 0), radii, 0.24f + variant * 0.03f, (point, normal) =>
                new Color(tint.r, tint.g, tint.b, 0f) * (0.6f + Mathf.Clamp01(normal.y) * 0.24f + Jitter(point) * 0.2f), true);
        }

        // Wind-carved boulders stacked into a spire, about six metres tall at unit scale.
        public void Spire(int chapter, int variant)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            System.Random rng = new System.Random(4301 + variant * 313);
            float wide = 0.85f + (float)rng.NextDouble() * 0.4f, lean = variant == 0 ? 0.12f : -0.2f;
            Shade stone = (point, normal) => new Color(f.rock.r, f.rock.g, f.rock.b, 0f) * (0.52f + Mathf.Clamp01(normal.y) * 0.26f + Jitter(point) * 0.18f);
            Icosphere(1, new Vector3(0, 1.0f, 0), new Vector3(2.1f * wide, 1.35f, 1.9f * wide), 0.2f, stone, true);
            Icosphere(1, new Vector3(lean * 1.2f, 2.9f, 0.1f), new Vector3(1.45f * wide, 1.5f, 1.4f * wide), 0.22f, stone, false);
            Icosphere(1, new Vector3(lean * 2.6f, 4.7f, -0.05f), new Vector3(0.95f * wide, 1.35f, 0.95f), 0.24f, stone, false);
        }

        public void Grass(int blades, int seed, Color low, Color high, float height0, float height1, float width0)
        {
            System.Random rng = new System.Random(7001 + seed);
            for (int i = 0; i < blades; i++)
            {
                float angle = (float)rng.NextDouble() * Tau, reach = (float)rng.NextDouble() * 0.22f;
                Vector3 root = new Vector3(Mathf.Sin(angle) * reach, 0, Mathf.Cos(angle) * reach);
                float height = height0 + (float)rng.NextDouble() * (height1 - height0);
                float width = width0 + (float)rng.NextDouble() * 0.03f;
                Vector3 side = new Vector3(Mathf.Cos(angle), 0, -Mathf.Sin(angle)) * width;
                Vector3 tip = root + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * height * 0.35f + Vector3.up * height;
                Color bottom = new Color(low.r, low.g, low.b, 0f), top = new Color(high.r, high.g, high.b, 1f);
                for (int winding = 0; winding < 2; winding++)
                {
                    int index = vertices.Count;
                    Vector3 first = winding == 0 ? root - side : root + side, second = winding == 0 ? root + side : root - side;
                    Vertex(first, Vector2.zero, bottom); Vertex(second, Vector2.right, bottom); Vertex(tip, Vector2.up, top);
                    indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                }
            }
        }

        // Tall kelp stalks for the sunken halls.
        public void Kelp(int chapter, int variant)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            System.Random rng = new System.Random(4409 + chapter * 53 + variant * 17);
            int count = variant == 0 ? 6 : 4;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Tau / count + (float)rng.NextDouble() * 0.5f, reach = 0.12f + (float)rng.NextDouble() * 0.22f;
                Vector3 root = new Vector3(Mathf.Sin(angle) * reach, 0, Mathf.Cos(angle) * reach);
                float height = (variant == 0 ? 1.5f : 2.1f) + (float)rng.NextDouble() * 0.8f;
                Vector3 away = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 knee = root + Vector3.up * height * 0.5f + away * 0.1f;
                Vector3 tip = root + Vector3.up * height + away * 0.34f + new Vector3(away.z, 0, -away.x) * 0.12f;
                Paint(f.leafDark); Segment(root, knee, 0.05f, 0.034f, 4, 0.25f, angle);
                Paint(f.leafLight); Segment(knee, tip, 0.034f, 0.008f, 4, 0.75f, angle);
            }
        }

        public void Flower(int chapter, int variant)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            System.Random rng = new System.Random(8009 + chapter * 53 + variant * 17);
            int count = variant == 0 ? 3 : 5;
            for (int i = 0; i < count; i++)
            {
                float angle = (float)rng.NextDouble() * Tau, reach = (float)rng.NextDouble() * 0.3f;
                Vector3 root = new Vector3(Mathf.Sin(angle) * reach, 0, Mathf.Cos(angle) * reach);
                float height = 0.3f + (float)rng.NextDouble() * 0.3f;
                Vector3 top = root + new Vector3(Mathf.Sin(angle) * 0.08f, height, Mathf.Cos(angle) * 0.08f);
                Paint(f.grassDark * 0.85f); Segment(root, top, 0.016f, 0.01f, 4, 0.7f, angle);
                float white = (float)rng.NextDouble() * 0.3f;
                Color head = Color.Lerp(f.flower, Color.white, white); head.a = 0.85f;
                Icosphere(0, top, new Vector3(0.06f, 0.05f, 0.06f), 0f, (point, normal) => head, false);
            }
        }

        public void Mushroom()
        {
            Paint(new Color(.88f, .82f, .68f, 0f)); Segment(new Vector3(0, -0.02f, 0), new Vector3(0.02f, 0.26f, 0), 0.075f, 0.045f, 7, 0f, 0.3f);
            Paint(new Color(.80f, .26f, .14f, 0f), 0f, 0f, 0.4f);
            Lathe(new[] { new Vector2(0.02f, 0.4f), new Vector2(0.14f, 0.37f), new Vector2(0.24f, 0.3f), new Vector2(0.22f, 0.23f), new Vector2(0.06f, 0.21f) }, 10);
        }

        public void LanternPost()
        {
            Color stone = new Color(.52f, .54f, .50f, 0f), timber = new Color(.21f, .15f, .11f, 0f), brass = new Color(.85f, .64f, .27f, 0f);
            // The paper is a deep lamplight and glows at four fifths: at full strength in a paler yellow it burned out to
            // white, and the lamps of a world about lanterns read as white boxes (2026-12-26). A halo about each lamp is
            // set by the builder that places the post.
            Color paper = new Color(1f, .6f, .28f, 0f);
            Paint(stone); Prism(10, 0.3f, 0.25f, 0f, 0.18f, 0f, 0.03f);
            Paint(timber); Segment(new Vector3(0, 0.18f, 0), new Vector3(0, 2.5f, 0), 0.095f, 0.07f, 8, 0f, 0.2f);
            Push(new Vector3(0, 1.95f, 0), Vector3.zero, Vector3.one * 0.2f); Paint(brass, 0f, .6f, .45f); Torus(0.46f, 0.09f, 12, 6); Reset();
            Paint(timber);
            Push(new Vector3(0.27f, 2.47f, 0), Vector3.zero, new Vector3(0.6f, 0.075f, 0.075f)); Box(); Reset();
            Push(new Vector3(0.3f, 2.38f, 0), Vector3.zero, new Vector3(0.06f, 0.16f, 0.06f)); Box(); Reset();
            Vector3 lamp = new Vector3(0.56f, 2.22f, 0);
            for (int s = -1; s <= 1; s += 2)
                for (int t = -1; t <= 1; t += 2)
                {
                    Push(lamp + new Vector3(s * 0.19f, 0, t * 0.19f), Vector3.zero, new Vector3(0.035f, 0.4f, 0.035f)); Box(); Reset();
                }
            Push(lamp + new Vector3(0, 0.21f, 0), Vector3.zero, new Vector3(0.42f, 0.03f, 0.42f)); Box(); Reset();
            Push(lamp + new Vector3(0, -0.21f, 0), Vector3.zero, new Vector3(0.42f, 0.03f, 0.42f)); Box(); Reset();
            // The paper box glows; every part of the lamp lives in one instanced mesh.
            Paint(paper, .8f, 0f, .3f);
            Push(lamp, Vector3.zero, new Vector3(0.36f, 0.4f, 0.36f)); Box(); Reset();
            Paint(timber);
            Push(lamp + new Vector3(0, 0.225f, 0), Vector3.up * 45f, Vector3.one * 0.62f); Prism(4, 0.5f, 0f, 0f, 0.16f, 0f, 0f); Reset();
            Push(lamp + new Vector3(0, 0.39f, 0), Vector3.zero, Vector3.one * 0.075f); Paint(brass, 0f, .6f, .45f); Icosphere(0, Vector3.zero, Vector3.one, 0f, null, false); Reset();
        }

        // An arrow a metre long along +Z with its point at +0.5: a wooden shaft, a steel head on a brass collar, and three
        // feathers set round the tail. Its own colours are its own; the element it flies for is the halo and trail behind it.
        public void ShotArrow()
        {
            // A finger thick, with feathers a hand long: seen from the side at six metres it read for a twig at first (2026-12-26).
            Color wood = new Color(.46f, .3f, .16f, 0f), steel = new Color(.86f, .9f, .96f, 0f), brass = new Color(.9f, .7f, .3f, 0f), feather = new Color(1f, .98f, .92f, 0f);
            Paint(wood); Segment(new Vector3(0, 0, -.5f), new Vector3(0, 0, .36f), .019f, .016f, 6, 0f, 0f);
            Paint(brass, 0f, .6f, .45f); Segment(new Vector3(0, 0, .33f), new Vector3(0, 0, .37f), .024f, .024f, 6, 0f, 0f);
            Paint(steel, 0f, .7f, .55f); Segment(new Vector3(0, 0, .37f), new Vector3(0, 0, .5f), .038f, 0f, 4, 0f, 0f);
            Paint(feather);
            for (int f = 0; f < 3; f++)
            {
                // Each feather stands out from the shaft and sweeps back a little.
                Vector3 turn = Quaternion.Euler(0f, 0f, f * 120f) * Vector3.up;
                Push(new Vector3(0, 0, -.4f) + turn * .062f, new Vector3(-14f, 0f, f * 120f), new Vector3(.006f, .12f, .14f)); Box(); Reset();
            }
        }

        // A bolt of light along +Z, its point forward: a slim four-sided crystal, broad at its middle and fine at both ends,
        // just over half a metre long. It is drawn as light, in the colour of whatever loosed it.
        public void ShotBolt()
        {
            Paint(new Color(1f, 1f, 1f, 0f));
            Segment(new Vector3(0, 0, -.3f), new Vector3(0, 0, 0f), .012f, .065f, 4, 0f, 0f);
            Segment(new Vector3(0, 0, 0f), new Vector3(0, 0, .3f), .065f, 0f, 4, 0f, 0f);
        }

        public void Torii(Color tint)
        {
            Color vermilion = new Color(tint.r, tint.g, tint.b, 0f), ink = new Color(.055f, .05f, .05f, 0f);
            Color gold = new Color(.6f * tint.r, .6f * tint.g, .6f * tint.b, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                Paint(vermilion); Segment(new Vector3(side * 3.3f, 0, 0), new Vector3(side * 3.3f, 4.3f, 0), 0.25f, 0.2f, 12, 0f, 0.3f);
                Paint(ink); Push(new Vector3(side * 3.3f, 0.2f, 0), Vector3.zero, Vector3.one); Prism(12, 0.36f, 0.32f, 0f, 0.4f, 0f, 0.03f); Reset();
                Push(new Vector3(side * 3.3f, 3.55f, 0), Vector3.zero, Vector3.one); Prism(12, 0.27f, 0.24f, 0f, 0.14f, 0f, 0f); Reset();
            }
            Paint(vermilion); Push(new Vector3(0, 4.32f, 0), Vector3.zero, new Vector3(8.2f, 0.3f, 0.42f)); Box(); Reset();
            Paint(ink); Push(new Vector3(0, 4.5f, 0), Vector3.zero, new Vector3(8.5f, 0.1f, 0.5f)); Box(); Reset();
            Paint(vermilion); Push(new Vector3(0, 3.75f, 0), Vector3.zero, new Vector3(6.0f, 0.22f, 0.26f)); Box(); Reset();
            Paint(ink); Push(new Vector3(0, 4.03f, 0), Vector3.zero, new Vector3(0.26f, 0.32f, 0.18f)); Box(); Reset();
            Paint(gold, 0f, .6f, .45f); Push(new Vector3(0, 3.75f, 0), Vector3.zero, new Vector3(1.3f, 0.5f, 0.3f)); Prism(12, 0.5f, 0.5f, -0.02f, 0.02f, 0f, 0f); Reset();
        }

        public void Banner(Color cloth)
        {
            Color ink = new Color(.1f, .09f, .08f, 0f), brass = new Color(.82f, .62f, .25f, 0f);
            Paint(brass, 0f, .6f, .45f); Push(Vector3.zero, Vector3.zero, new Vector3(1.2f, 0.06f, 0.06f)); Box(); Reset();
            Paint(cloth);
            const int across = 6, down = 10;
            for (int i = 0; i < across; i++)
                for (int j = 0; j < down; j++)
                {
                    float u0 = i / (float)across, u1 = (i + 1) / (float)across, v0 = j / (float)down, v1 = (j + 1) / (float)down;
                    Vector3 p00 = BannerPoint(u0, v0), p10 = BannerPoint(u1, v0), p11 = BannerPoint(u1, v1), p01 = BannerPoint(u0, v1);
                    // A brass stripe down the middle and a hem at the bottom read as a house banner.
                    float stripe = i == 2 || i == 3 ? 1f : 0f, hem = j == down - 1 ? 1f : 0f;
                    Color c0 = Color.Lerp(cloth, brass, stripe * 0.8f) * (1f - v0 * 0.42f), c1 = Color.Lerp(cloth, brass, stripe * 0.8f) * (1f - v1 * 0.42f);
                    c0 = Color.Lerp(c0, ink, hem * 0.7f); c1 = Color.Lerp(c1, ink, hem * 0.7f);
                    c0.a = v0 * 0.7f; c1.a = v1 * 0.7f;
                    int index = vertices.Count;
                    Vertex(p00, Vector2.zero, c0); Vertex(p10, Vector2.right, c0); Vertex(p11, Vector2.one, c1); indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                    index = vertices.Count;
                    Vertex(p00, Vector2.zero, c0); Vertex(p11, Vector2.right, c1); Vertex(p01, Vector2.up, c1); indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                    index = vertices.Count;
                    Vertex(p10, Vector2.zero, c0); Vertex(p00, Vector2.right, c0); Vertex(p11, Vector2.one, c1); indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                    index = vertices.Count;
                    Vertex(p11, Vector2.zero, c1); Vertex(p00, Vector2.right, c0); Vertex(p01, Vector2.up, c1); indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                }
        }
        private static Vector3 BannerPoint(float u, float v)
        {
            return new Vector3((u - 0.5f) * 0.9f, -0.05f - v * 2.1f, Mathf.Sin(u * 9.5f + v * 3f) * 0.05f * v);
        }

        public void Brazier()
        {
            Color iron = new Color(.16f, .15f, .15f, 0f), brass = new Color(.82f, .60f, .25f, 0f);
            Paint(iron);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Tau / 3f;
                Segment(new Vector3(Mathf.Sin(a) * 0.34f, 0, Mathf.Cos(a) * 0.34f), new Vector3(Mathf.Sin(a) * 0.14f, 0.42f, Mathf.Cos(a) * 0.14f), 0.035f, 0.03f, 5, 0f, a);
            }
            Lathe(new[] { new Vector2(0.08f, 0.36f), new Vector2(0.3f, 0.42f), new Vector2(0.46f, 0.6f), new Vector2(0.5f, 0.76f), new Vector2(0.44f, 0.78f), new Vector2(0.4f, 0.66f) }, 16);
            Push(new Vector3(0, 0.78f, 0), Vector3.zero, Vector3.one * 0.4f); Paint(brass, 0f, .6f, .45f); Torus(0.46f, 0.06f, 16, 6); Reset();
            Paint(new Color(1f, .5f, .16f, 0f), 1f, 0f, .3f);
            Icosphere(1, new Vector3(0, 0.7f, 0), new Vector3(0.3f, 0.1f, 0.3f), .25f, null, false);
        }

        // Parapet run along local Z: base, brass cap and lamp-topped posts every 3.4 m.
        public void ParapetRun(float thickness, float length)
        {
            Color stone = TintParapet, brass = TintBrass, timber = TintTimber;
            Paint(stone); Push(new Vector3(0, .3f, 0), Vector3.zero, new Vector3(thickness, .6f, length)); Box(); Reset();
            Paint(brass, 0f, .6f, .45f); Push(new Vector3(0, .64f, 0), Vector3.zero, new Vector3(thickness + .07f, .06f, length + .04f)); Box(); Reset();
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 3.4f));
            for (int i = 0; i <= count; i++)
            {
                Vector3 p = new Vector3(0, 0, -length * .5f + length * i / count);
                Paint(stone); Push(p + Vector3.up * .7f, Vector3.zero, new Vector3(.26f, .44f, .26f)); Prism(16, .5f, .5f, -.5f, .5f, 0f, .04f); Reset();
                Paint(brass, 0f, .6f, .45f); Push(p + Vector3.up * 1.0f, Vector3.zero, new Vector3(.22f, .2f, .22f)); RoundBox(.34f, 2); Reset();
                Paint(timber); Push(p + Vector3.up * 1.17f, Vector3.zero, new Vector3(.17f, .15f, .17f)); Box(); Reset();
                Paint(LampPaper, 1f, 0f, .3f); Push(p + Vector3.up * 1.17f, Vector3.zero, new Vector3(.12f, .1f, .12f)); Box(); Reset();
            }
        }

        public void PillarStone(Color tint)
        {
            Vector2[] profile =
            {
                new Vector2(0.74f, 0f), new Vector2(0.66f, 0.22f), new Vector2(0.52f, 0.5f), new Vector2(0.6f, 0.95f), new Vector2(0.48f, 1.5f),
                new Vector2(0.56f, 2.0f), new Vector2(0.42f, 2.6f), new Vector2(0.47f, 3.1f), new Vector2(0.32f, 3.5f), new Vector2(0f, 3.6f)
            };
            for (int p = 0; p < profile.Length - 1; p++)
            {
                float shade = 0.78f + Jitter(new Vector3(p, 1, 3)) * 0.3f;
                Paint(new Color(tint.r * shade, tint.g * shade, tint.b * shade, 0f));
                Lathe(new[] { profile[p], profile[p + 1] }, 14, p * 0.2f);
            }
        }

        // Coral: the lower branches only catch light, the tips glow.
        public void Coral(int chapter, int variant)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            System.Random rng = new System.Random(9011 + variant * 97);
            Color body = new Color(f.flower.r, f.flower.g, f.flower.b, 0f), tip = new Color(f.leafLight.r, f.leafLight.g, f.leafLight.b, 0f);
            int limbs = variant == 0 ? 7 : 5;
            for (int i = 0; i < limbs; i++)
            {
                float a = i * Tau / limbs + 0.3f, reach = 0.18f + (float)rng.NextDouble() * 0.2f;
                Vector3 root = new Vector3(Mathf.Sin(a) * reach, 0, Mathf.Cos(a) * reach);
                Vector3 knee = root + new Vector3(Mathf.Sin(a) * 0.28f, 0.55f + (float)rng.NextDouble() * 0.35f, Mathf.Cos(a) * 0.28f);
                Vector3 end = knee + new Vector3(Mathf.Sin(a + 0.5f) * 0.3f, 0.55f + (float)rng.NextDouble() * 0.5f, Mathf.Cos(a + 0.5f) * 0.3f);
                Paint(body * .8f, 0f, 0f, .35f); Segment(root, knee, 0.08f, 0.055f, 6, 0.15f, a);
                Paint(tip, 1f, 0f, .35f); Segment(knee, end, 0.055f, 0.012f, 6, 0.3f, a);
                Vector3 fork = knee + Vector3.up * 0.12f;
                Segment(fork, fork + new Vector3(Mathf.Sin(a - 1.2f) * 0.34f, 0.36f, Mathf.Cos(a - 1.2f) * 0.34f), 0.04f, 0.01f, 5, 0.3f, a);
            }
        }

        // Quarry crane: timber mast and jib, a hanging crate, and a wind-caught warning flag.
        public void Crane()
        {
            Color timber = new Color(.34f, .24f, .14f, 0f), iron = new Color(.2f, .2f, .22f, 0f);
            Paint(timber); Push(new Vector3(0, .15f, 0), Vector3.zero, new Vector3(1.4f, .3f, 1.4f)); Box(); Reset();
            Segment(new Vector3(0, 0, 0), new Vector3(0, 7.6f, 0), .27f, .18f, 8, 0f, .2f);
            Push(new Vector3(-3.2f, 7.3f, 0), Vector3.zero, new Vector3(6.2f, .3f, .42f)); Box(); Reset();
            Segment(new Vector3(0, 6.3f, 0), new Vector3(-2.6f, 7.3f, 0), .07f, .07f, 4, 0f, 0f);
            Paint(iron); Segment(new Vector3(-6.1f, 7.15f, 0), new Vector3(-6.1f, 5.3f, 0), .02f, .02f, 4, 0f, 0f);
            Push(new Vector3(-6.1f, 5.15f, 0), Vector3.zero, new Vector3(.3f, .3f, .3f)); RoundBox(.3f, 2); Reset();
            Paint(timber); Push(new Vector3(-6.1f, 4.5f, 0), Vector3.zero, new Vector3(1f, .9f, 1f)); RoundBox(.1f, 2); Reset();
            Paint(TintBrass, 0f, .6f, .45f);
            Push(new Vector3(-6.1f, 4.5f, 0), Vector3.zero, new Vector3(1.04f, .14f, 1.04f)); Box(); Reset();
            Paint(iron); Segment(new Vector3(0, 7.6f, 0), new Vector3(0, 8.7f, 0), .03f, .02f, 4, 0f, 0f);
            Paint(new Color(.88f, .4f, .16f, .85f));
            Triangle(new Vector3(0, 8.65f, 0), new Vector3(1.15f, 8.42f, 0), new Vector3(0, 8.2f, 0));
            Triangle(new Vector3(0, 8.2f, 0), new Vector3(1.15f, 8.42f, 0), new Vector3(0, 8.65f, 0));
        }

        // Ridged clam shell lying open side down.
        public void Shell()
        {
            Color pearl = new Color(.86f, .84f, .78f, 0f), rose = new Color(.88f, .66f, .62f, 0f);
            Paint(pearl, 0f, .05f, .45f);
            Lathe(new[] { new Vector2(0.5f, 0f), new Vector2(0.47f, 0.1f), new Vector2(0.38f, 0.22f), new Vector2(0.24f, 0.32f), new Vector2(0.1f, 0.38f), new Vector2(0f, 0.4f) }, 20);
            Paint(rose, 0f, .05f, .5f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Tau / 9f;
                Vector3 rim = new Vector3(Mathf.Sin(a) * 0.49f, 0.012f, Mathf.Cos(a) * 0.49f);
                Segment(new Vector3(Mathf.Sin(a) * 0.06f, 0.37f, Mathf.Cos(a) * 0.06f), rim, 0.012f, 0.02f, 4, 0f, a);
            }
        }

        public void Hedge(int chapter)
        {
            Foliage f = SLHGeneratedArt.Greens(chapter);
            Color leaf = new Color(f.leafDark.r * 1.2f, f.leafDark.g * 1.2f, f.leafDark.b * 1.2f, 0f);
            Paint(leaf); Push(new Vector3(0, 0.42f, 0), Vector3.zero, new Vector3(1.5f, 0.84f, 1.0f)); RoundBox(0.22f, 3); Reset();
            Push(new Vector3(0.55f, 0.3f, 0.25f), Vector3.zero, new Vector3(0.7f, 0.6f, 0.6f)); RoundBox(0.22f, 2); Reset();
            Push(new Vector3(-0.6f, 0.26f, -0.2f), Vector3.zero, new Vector3(0.6f, 0.52f, 0.55f)); RoundBox(0.22f, 2); Reset();
        }

        public void Pylon()
        {
            Color slate = new Color(.24f, .27f, .33f, 0f), porcelain = new Color(.88f, .90f, .92f, 0f), gold = new Color(.86f, .66f, .27f, 0f);
            Paint(slate); Prism(8, 0.62f, 0.5f, 0f, 0.3f, 0f, 0.03f);
            Segment(new Vector3(0, 0.3f, 0), new Vector3(0, 3.7f, 0), 0.42f, 0.2f, 8, 0f, 0.2f);
            Paint(porcelain, 0f, 0f, .5f);
            for (int i = 0; i < 3; i++)
            {
                Push(new Vector3(0, 2.5f + i * 0.36f, 0), Vector3.zero, Vector3.one * (0.7f - i * 0.08f)); Torus(0.46f, 0.075f, 16, 6); Reset();
            }
            Paint(gold, 0f, .6f, .45f); Segment(new Vector3(0, 3.7f, 0), new Vector3(0, 5.2f, 0), 0.09f, 0.01f, 8, 0f, 0.2f);
            Paint(new Color(.6f, .84f, 1f, 0f), 1f, 0f, .3f); Icosphere(1, new Vector3(0, 4.2f, 0), new Vector3(.2f, .2f, .2f), 0f, null, false);
        }

        public void ShrineLamp()
        {
            Color stone = new Color(.64f, .62f, .55f, 0f), gold = new Color(.88f, .70f, .31f, 0f), fire = new Color(1f, .86f, .5f, 0f);
            Paint(stone); Prism(6, 0.38f, 0.3f, 0f, 0.16f, 0f, 0.03f);
            Segment(new Vector3(0, 0.16f, 0), new Vector3(0, 0.92f, 0), 0.13f, 0.12f, 6, 0f, 0f);
            Paint(gold, 0f, .6f, .45f);
            Push(new Vector3(0, 1.05f, 0), Vector3.zero, Vector3.one); Prism(6, 0.44f, 0.4f, -0.14f, 0f, 0f, 0.03f); Reset();
            Push(new Vector3(0, 1.45f, 0), Vector3.zero, Vector3.one); Prism(6, 0.62f, 0.42f, 0f, 0.16f, 0f, 0f); Reset();
            Push(new Vector3(0, 1.61f, 0), Vector3.zero, Vector3.one); Prism(6, 0.2f, 0f, 0f, 0.2f, 0f, 0f); Reset();
            Push(new Vector3(0, 1.82f, 0), Vector3.zero, new Vector3(0.1f, 0.12f, 0.1f)); Icosphere(0, Vector3.zero, Vector3.one, 0f, null, false); Reset();
            Paint(fire, 1f, 0f, .3f);
            Push(new Vector3(0, 1.2f, 0), Vector3.zero, new Vector3(0.3f, 0.34f, 0.3f)); Box(); Reset();
        }

        public void Anvil()
        {
            Color timber = new Color(.32f, .22f, .13f, 0f), iron = new Color(.21f, .21f, .23f, 0f);
            Paint(timber); Push(new Vector3(0, 0.28f, 0), Vector3.zero, new Vector3(0.5f, 0.56f, 0.5f)); RoundBox(0.12f, 2); Reset();
            Paint(iron, 0f, .6f, .4f);
            Push(new Vector3(0, 0.66f, 0), Vector3.zero, new Vector3(1.0f, 0.24f, 0.46f)); RoundBox(0.12f, 3); Reset();
            Push(new Vector3(0.62f, 0.66f, 0), Vector3.zero, new Vector3(0.3f, 0.16f, 0.24f)); RoundBox(0.12f, 2); Reset();
        }

        // Append a finished mesh, transformed and tinted; sway < 0 keeps the source weights.
        public void Append(Mesh mesh, Matrix4x4 transform, Color color, float sway)
        {
            if (mesh == null) return;
            Vector3[] points = mesh.vertices;
            Vector2[] coordinates = mesh.uv;
            Color32[] source = mesh.colors32;
            int[] triangles = mesh.triangles;
            Matrix4x4 restore = matrix;
            matrix = transform;
            int start = vertices.Count;
            for (int i = 0; i < points.Length; i++)
            {
                Color c = source != null && source.Length == points.Length ? (Color)source[i] : Color.white;
                Vertex(points[i], i < coordinates.Length ? coordinates[i] : Vector2.zero,
                    new Color(c.r * color.r, c.g * color.g, c.b * color.b, sway < 0f ? c.a : sway));
            }
            matrix = restore;
            for (int i = 0; i < triangles.Length; i++) indices.Add(start + triangles[i]);
        }

        internal Mesh Finish(string name)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.RecalculateNormals();
            if (faceUp)
            {
                Vector3[] normals = mesh.normals;
                for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
                mesh.SetNormals(normals);
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
