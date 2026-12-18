#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// All meshes and materials in Art/Generated are original procedural output.
// The only external art dependency is Noto CJK, distributed with its OFL license.
internal static class SLHGeneratedArt
{
    internal const string Root = "Assets/SevenLanterns/Art/Generated";
    internal const string FontPath = "Assets/SevenLanterns/Art/Fonts/NotoSansCJKsc/NotoSansCJKsc-Regular.otf";
    private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    internal static void Begin()
    {
        Meshes.Clear();
        Materials.Clear();
        Folder(Root + "/Meshes");
        Folder(Root + "/Materials");
    }

    internal static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        if (slash <= 0) throw new InvalidOperationException("Invalid generated asset folder: " + path);
        Folder(path.Substring(0, slash));
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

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
        // Request a sample now: a failed glyph test must fail generation, not ship square boxes.
        font.RequestCharactersInTexture("七灯归途余灯驿站生命专注锻造机关", 32, FontStyle.Normal);
        foreach (char c in "七灯归途余灯驿站")
        {
            CharacterInfo info;
            if (!font.GetCharacterInfo(c, out info, 32, FontStyle.Normal) || info.advance <= 0)
                throw new InvalidOperationException("Noto font did not provide Chinese glyph U+" + ((int)c).ToString("X4"));
        }
        return font;
    }

    internal static Material Material(string name, Color color, float emission = 0f, float metallic = 0.05f)
    {
        Material material;
        if (Materials.TryGetValue(name, out material)) return material;
        string path = Root + "/Materials/" + name + ".mat";
        material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Standard");
        if (shader == null) throw new InvalidOperationException("Built-in Standard shader is required.");
        if (material == null)
        {
            material = new Material(shader) { name = "SLH_" + name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.color = color;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", 0.22f);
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

    internal static Mesh Mesh(string name)
    {
        Mesh mesh;
        if (Meshes.TryGetValue(name, out mesh)) return mesh;
        var builder = new MeshBuilder();
        switch (name)
        {
            case "Block": builder.Box(); break;
            case "Column": builder.Prism(8, 0.5f, 0.5f); break;
            case "HexColumn": builder.Prism(6, 0.5f, 0.5f); break;
            case "Cone": builder.Prism(7, 0.55f, 0f); break;
            case "Bell": builder.Prism(10, 0.6f, 0.26f); break;
            case "Crystal": builder.Crystal(); break;
            case "Orb": builder.Orb(10, 5); break;
            case "Ring": builder.Ring(16, 0.31f, 0.5f, 360f); break;
            case "ThinRing": builder.Ring(20, 0.45f, 0.5f, 360f); break;
            case "BrokenRing": builder.Ring(16, 0.32f, 0.5f, 275f); break;
            case "Bow": builder.Ring(16, 0.39f, 0.5f, 190f); break;
            case "HazardRing": builder.Ring(36, 4f, 6.2f, 246.734f); break;
            case "Ramp": builder.Ramp(); break;
            case "Fan": builder.Fan(12, 120f); break;
            case "Arrow": builder.Arrow(); break;
            default: throw new ArgumentException("Unknown original mesh " + name);
        }
        Mesh fresh = builder.Finish("SLH_" + name);
        string path = Root + "/Meshes/" + name + ".asset";
        mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = fresh;
            AssetDatabase.CreateAsset(mesh, path);
        }
        else
        {
            EditorUtility.CopySerialized(fresh, mesh);
            UnityEngine.Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(mesh);
        }
        Meshes.Add(name, mesh);
        return mesh;
    }

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> indices = new List<int>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.up);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
        }
        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }
        internal void Box()
        {
            Vector3 a = new Vector3(-.5f, -.5f, -.5f), b = new Vector3(.5f, -.5f, -.5f);
            Vector3 c = new Vector3(.5f, -.5f, .5f), d = new Vector3(-.5f, -.5f, .5f);
            Vector3 e = a + Vector3.up, f = b + Vector3.up, g = c + Vector3.up, h = d + Vector3.up;
            Quad(a, e, f, b); Quad(b, f, g, c); Quad(c, g, h, d); Quad(d, h, e, a);
            Quad(e, h, g, f); Quad(a, b, c, d);
        }
        private static Vector3 Circle(float radius, float y, float angle)
        {
            return new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius);
        }
        internal void Prism(int sides, float bottom, float top)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p = Circle(bottom, -.5f, a), q = Circle(bottom, -.5f, b);
                Vector3 r = Circle(top, .5f, a), s = Circle(top, .5f, b);
                Quad(p, q, s, r);
                Triangle(Vector3.down * .5f, q, p);
                if (top > 0f) Triangle(Vector3.up * .5f, r, s);
            }
        }
        internal void Crystal()
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * .4f, b = (i + 1) * Mathf.PI * .4f;
                Vector3 p = Circle(.5f, -.1f, a), q = Circle(.5f, -.1f, b);
                Triangle(p, q, Vector3.up * .65f);
                Triangle(q, p, Vector3.down * .5f);
            }
        }
        internal void Orb(int sides, int rings)
        {
            for (int j = 0; j < rings; j++)
            {
                float t = Mathf.PI * j / rings, u = Mathf.PI * (j + 1) / rings;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                    Quad(Circle(Mathf.Sin(t) * .5f, Mathf.Cos(t) * .5f, a),
                         Circle(Mathf.Sin(u) * .5f, Mathf.Cos(u) * .5f, a),
                         Circle(Mathf.Sin(u) * .5f, Mathf.Cos(u) * .5f, b),
                         Circle(Mathf.Sin(t) * .5f, Mathf.Cos(t) * .5f, b));
                }
            }
        }
        internal void Ring(int sides, float inner, float outer, float angle)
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
        internal Mesh Finish(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
