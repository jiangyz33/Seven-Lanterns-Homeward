using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;

internal static class DawnComfort
{
    static void Check(bool pass,string problem)
    {
        if(!pass)throw new InvalidOperationException("VR presentation: "+problem);
    }

    internal static void Inspect(Scene scene)
    {
        var roots=scene.GetRootGameObjects();
        T[] All<T>() where T:Component=>roots.SelectMany(o=>o.GetComponentsInChildren<T>(true)).ToArray();
        var sheets=All<ParticleSystemRenderer>().Where(r=>r.renderMode==ParticleSystemRenderMode.Billboard).ToArray();
        var cameras=sheets.Where(r=>r.allowRoll).Select(r=>r.name).ToArray();
        Check(sheets.Length>0 && cameras.Length==0,"camera roll on "+string.Join(", ",cameras));
        var sources=All<AudioSource>();
        int space=0;
        foreach(var a in sources)
        {
            var profiles=a.GetComponents<VRCSpatialAudioSource>();
            Check(profiles.Length==1 && a.GetComponents<AudioSource>().Length==1,"spatial binding on "+a.name);
            var v=profiles[0];
            bool positioned=a.spatialBlend>.5f;
            Check(v.EnableSpatialization==positioned && a.spatialize==positioned && v.Gain==0,"spatial gain or mode "+a.name);
            if(!positioned)continue;
            space++;
            Check(v.UseAudioSourceVolumeCurve && a.rolloffMode==AudioRolloffMode.Linear && a.dopplerLevel==0
                  && Mathf.Approximately(v.Near,a.minDistance) && Mathf.Approximately(v.Far,a.maxDistance),
                  "volume curve "+a.name);
        }
        Check(space>0 && space<sources.Length,"expected positional and local sources");

        var bad=VRCSdkControlPanel.GetBoxFilteredTextureImporters(All<Renderer>().ToList());
        Check(bad.Count==0,"Box mipmaps on "+string.Join(", ",bad.Select(t=>t.assetPath).Distinct()));
        var maps=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Dawn/Atelier"})
            .Select(g=>AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter)
            .Where(it=>it!=null).ToArray();
        foreach(var t in maps)
            Check(t.mipmapEnabled && t.mipmapFilter==TextureImporterMipFilter.KaiserFilter,"mip chain on "+t.assetPath);
        Check(maps.Length>0,"no art texture importers");

        var text=All<TextMeshProUGUI>();
        var old=All<UnityEngine.UI.Text>().Length+All<TextMesh>().Length;
        Check(text.Length>0 && old==0,"legacy text components "+old);
        var face=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DawnLettering.Page);
        var top=AssetDatabase.LoadAssetAtPath<Material>(DawnLettering.Front);
        Check(face && face==TMP_Settings.defaultFontAsset && top && face.atlasPopulationMode==AtlasPopulationMode.Static
              && face.atlasTextureCount==1 && face.atlasTexture && face.atlasTexture.width==DawnLettering.PageSize && face.atlasTexture.height==DawnLettering.PageSize,
              "missing or dynamic font atlas");
        foreach(var m in new[]{face.material,top})
            Check(m && m.mainTexture==face.atlasTexture && m.shader && !ShaderUtil.ShaderHasError(m.shader)
                  && m.renderQueue==DawnLettering.Queue,"invalid SDF material");
        string letters=DawnLettering.Alphabet();
        string missing=new string(letters.Where(c=>!face.HasCharacter(c)).ToArray());
        Check(missing.Length==0,"font needs a rebuild for "+missing);
        int fixedSigns=0,front=0;
        foreach(var label in text)
        {
            bool sign=label.transform.parent.name.StartsWith("题字 ",StringComparison.Ordinal);
            if(sign)fixedSigns++;
            bool overlay=label.fontSharedMaterial==top;
            if(overlay)front++;
            Check(label.font==face && (overlay || label.fontSharedMaterial==face.material)
                && !(sign && overlay) && !label.raycastTarget && label.richText,"type binding "+label.name);
            Check((label.text??"").All(c=>char.IsControl(c)||face.HasCharacter(c)),"missing letter on "+label.name);
        }
        Check(front>0 && fixedSigns>0,"world signs or foreground labels missing");
        Debug.Log($"HARBOR CHECK PASS billboard={sheets.Length} rolling={cameras.Length} audio3D={space} local2D={sources.Length-space} kaiser={maps.Length} box={bad.Count} tmp={text.Length} worldSigns={fixedSigns} overlay={front} legacy={old} alphabet={letters.Length} missing=0");
    }
}
