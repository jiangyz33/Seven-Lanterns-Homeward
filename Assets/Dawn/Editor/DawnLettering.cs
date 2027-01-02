using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Obj=UnityEngine.Object;

// All authored words, including Udon-composed status strings, use one pre-baked
// atlas. No font lookup, glyph upload, or atlas growth in the VRChat client.
internal static class DawnLettering
{
    internal const string Page=Forge.PathRoot+"LanternType.asset";
    internal const string Front=Forge.PathRoot+"LanternTypeHUD.mat";
    internal const string FontPath="Assets/Dawn/Editor/Typeset/LanternScript.ttf";
    internal const string Glossary="Assets/Dawn/Editor/Typeset/Words.tsv";
    internal const int PageSize=4096;
    const string Settings="Assets/TextMesh Pro/Resources/TMP Settings.asset";
    const string Mobile="TextMeshPro/Mobile/Distance Field";
    internal const int Queue=4010;
    static TMP_FontAsset face;
    static Material hud;

    internal static string Alphabet()
    {
        var set=new SortedSet<char>();
        for(int i=32;i<=126;i++)set.Add((char)i);
        // Include all scene builder literals too. The encounter names and target
        // labels are serialized into Udon by the editor rather than by the VM.
        var literal=new Regex("\"(?:[^\"\\\\\\r\\n]|\\\\.)*\"");
        foreach(var path in Directory.GetFiles("Assets/Dawn","*.cs",SearchOption.AllDirectories))
            foreach(Match m in literal.Matches(File.ReadAllText(path)))
                foreach(var c in m.Value)
                    if(c>126 && c!='\uFEFF' && !char.IsControl(c))set.Add(c);
        if(File.Exists(Glossary))
            foreach(var c in File.ReadAllText(Glossary))
                if(c>126 && c!='\uFEFF' && !char.IsControl(c))set.Add(c);
        return new string(set.ToArray());
    }
    static void SetInk(Material m,bool front)
    {
        var shader=Shader.Find(Mobile+(front?" Overlay":""));
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Missing TMP mobile distance field shader");
        m.shader=shader;
        m.renderQueue=Queue;
        m.SetFloat("_Sharpness",front?.72f:.84f);
        m.SetFloat("_PerspectiveFilter",.63f);
        m.SetFloat("_FaceDilate",front?.036f:.047f);
        m.SetFloat("_OutlineWidth",front?.124f:.154f);
        m.SetColor("_OutlineColor",new Color(.012f,.049f,.048f,.94f));
        m.EnableKeyword("OUTLINE_ON");
        m.SetColor("_UnderlayColor",new Color(.003f,.027f,.033f,.89f));
        m.SetFloat("_UnderlayOffsetX",.37f);
        m.SetFloat("_UnderlayOffsetY",-.57f);
        m.SetFloat("_UnderlaySoftness",.08f);
        m.SetFloat("_UnderlayDilate",.045f);
        m.EnableKeyword("UNDERLAY_ON");
    }
    internal static void Prepare()
    {
        var source=AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        var settings=AssetDatabase.LoadAssetAtPath<TMP_Settings>(Settings);
        if(!source || !settings || !Shader.Find(Mobile))throw new Exception("Missing Noto Sans SC or TMP resources");
        string glyphs=Alphabet();
        face=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Page);
        if(!face || face.atlasWidth!=PageSize || !glyphs.All(c=>face.HasCharacter(c)))
        {
            foreach(var size in new[]{58,56,54,52,50,48,46,44,42,40})
            {
                var font=TMP_FontAsset.CreateFontAsset(source,size,4,GlyphRenderMode.SDFAA,PageSize,PageSize,AtlasPopulationMode.Dynamic,false);
                if(!font)throw new Exception("Cannot bake Noto Sans SC");
                if(!font.TryAddCharacters(glyphs,out string missing,false))
                {
                    Obj.DestroyImmediate(font.material);
                    Obj.DestroyImmediate(font.atlasTexture);
                    Obj.DestroyImmediate(font);
                    if(size==40)throw new Exception("Missing glyphs in LanternType: "+missing);
                    continue;
                }
                font.atlasPopulationMode=AtlasPopulationMode.Static;
                font.name="LanternType";
                font.atlasTexture.name="LanternType Atlas";
                font.atlasTexture.wrapMode=TextureWrapMode.Clamp;
                font.atlasTexture.filterMode=FilterMode.Bilinear;
                font.material.name="LanternType Material";
                AssetDatabase.CreateAsset(font,Page);
                AssetDatabase.AddObjectToAsset(font.atlasTexture,font);
                AssetDatabase.AddObjectToAsset(font.material,font);
                face=font;
                break;
            }
        }
        SetInk(face.material,false);
        EditorUtility.SetDirty(face.material);
        hud=AssetDatabase.LoadAssetAtPath<Material>(Front);
        if(!hud)
        {
            hud=new Material(face.material){name="LanternTypeHUD"};
            AssetDatabase.CreateAsset(hud,Front);
        }
        hud.CopyPropertiesFromMaterial(face.material);
        SetInk(hud,true);
        EditorUtility.SetDirty(hud);
        var serialized=new SerializedObject(settings);
        var reference=serialized.FindProperty("m_defaultFontAsset");
        reference.objectReferenceValue=face;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(face);
        AssetDatabase.SaveAssets();
        Debug.Log($"HARBOR TYPE glyphs={glyphs.Length} atlas={face.atlasWidth}x{face.atlasHeight} size={face.faceInfo.pointSize} pages={face.atlasTextureCount}");
    }
    internal static TextMeshProUGUI Draw(RectTransform t,string text,int size,Color tint,bool front)
    {
        var canvas=t.GetComponentInParent<Canvas>(true);
        if(canvas)canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
        var label=t.gameObject.AddComponent<TextMeshProUGUI>();
        label.font=face;
        label.fontSharedMaterial=front?hud:face.material;
        label.fontSize=size;
        label.color=tint;
        label.alignment=TextAlignmentOptions.Center;
        label.fontSizeMax=size;
        label.fontSizeMin=Mathf.Max(10,size*.48f);
        label.enableAutoSizing=true;
        label.enableWordWrapping=false;
        label.overflowMode=TextOverflowModes.Overflow;
        label.raycastTarget=false;
        label.richText=true;
        label.enableKerning=false;
        label.text=text;
        return label;
    }
}
