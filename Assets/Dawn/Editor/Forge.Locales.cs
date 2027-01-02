using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class Forge
{
    internal static string[][] LocaleRows()
    {
        var rows=File.ReadAllLines(DawnLettering.Glossary,Encoding.UTF8)
            .Where(s=>s.Length!=0).Select(s=>s.Split('\t').Select(v=>v.Replace("\\n","\n")).ToArray()).ToArray();
        if(rows.Length<1000 || rows.Any(r=>r.Length!=8 || r.Any(v=>v.Contains("¦") || string.IsNullOrWhiteSpace(v))) ||
           rows.Select(r=>r[0]).Distinct(StringComparer.Ordinal).Count()!=rows.Length)
            throw new InvalidDataException("Expected unique keys and eight nonempty columns in "+DawnLettering.Glossary);
        foreach(var r in rows)
        {
            var tags=Regex.Matches(r[0],"<[^>]+>").Cast<Match>().Select(m=>m.Value).ToArray();
            foreach(var t in r.Skip(1))
                if(!tags.SequenceEqual(Regex.Matches(t,"<[^>]+>").Cast<Match>().Select(m=>m.Value)))
                    throw new InvalidDataException("Markup differs in "+r[0]+" / "+t);
        }
        return rows;
    }
    // Fast local proof for wording changes. The normal scene generator also
    // rebuilds the font and calls BindLanguages before serializing the world.
    public static void Rebind()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Run in a closed project's batch editor only");
        var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene);
        var q=Object.FindObjectOfType<Quest>();
        Prepare();
        var hud=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(DawnLettering.Front);
        var labels=Object.FindObjectsOfType<TextMeshProUGUI>(true);
        // Regenerating a static atlas replaces both font and base material.
        // Remember the overlay assignments before the editor reloads the atlas.
        var front=labels.Select(t=>t.fontSharedMaterial==hud).ToArray();
        DawnLettering.Prepare();
        var face=UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DawnLettering.Page);
        for(int i=0;i<labels.Length;i++)
        {
            labels[i].font=face;
            labels[i].fontSharedMaterial=front[i]?hud:face.material;
            UnityEditor.EditorUtility.SetDirty(labels[i]);
        }
        BindLanguages(q);
        UdonSharpEditor.UdonSharpEditorUtility.CopyProxyToUdon(q);
        UnityEditor.EditorUtility.SetDirty(UdonSharpEditor.UdonSharpEditorUtility.GetBackingUdonBehaviour(q));
        UnityEditor.AssetDatabase.SaveAssets();
        LocaleProof.Check(q);
        if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,Scene))throw new IOException("No locale save");
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene);
        LocaleProof.Check(Object.FindObjectOfType<Quest>());
    }
    static void BindLanguages(Quest q)
    {
        // VRC serializes only flat arrays. Load one local column, never transmit it.
        var rows=LocaleRows();
        q.lexicon=rows.Select(r=>r[0]).ToArray();
        q.displayGlyphs=DawnLettering.Alphabet();
        q.editions=Enumerable.Range(1,7).Select(i=>string.Join("¦",rows.Select(r=>r[i]))).ToArray();
        var labels=q.lexicon.ToHashSet(StringComparer.Ordinal);
        var signs=Object.FindObjectsOfType<TextMeshProUGUI>(true)
            .Where(t=>labels.Contains(t.text)).OrderBy(t=>t.GetInstanceID()).ToArray();
        q.inscriptions=signs;q.originals=signs.Select(t=>t.text).ToArray();
        var nearby=new[]{"新手教程","偏好设置","重演林庭","听铃","踩点","对练"};
        q.stationNames=signs.Where(t=>nearby.Contains(t.text) && t.transform.parent.name.StartsWith("题字 "))
            .Select(t=>t.transform.parent).ToArray();
        foreach(var t in q.stationNames)t.gameObject.SetActive(false);
    }
}
