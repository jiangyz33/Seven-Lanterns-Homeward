using System;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class LocaleProof
{
    public static void Inspect()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        Check(Object.FindObjectOfType<Quest>());
    }
    internal static void Check(Quest q)
    {
        if(q.lexicon==null || q.lexicon.Length<1000 || q.editions==null || q.editions.Length!=7)
            throw new Exception("POLYGLOT missing editions in scene");
        var rows=Forge.LocaleRows();
        if(!rows.Select(r=>r[0]).SequenceEqual(q.lexicon))throw new Exception("POLYGLOT stale language keys");
        if(q.inscriptions.Length!=q.originals.Length || q.inscriptions.Length<24 ||
           !q.originals.Contains("新手教程"))throw new Exception("POLYGLOT missing signs");
        var keys=q.lexicon.ToHashSet(StringComparer.Ordinal);
        var cjk=new Regex("[\u3400-\u9fff]");
        var missing=new System.Collections.Generic.HashSet<string>();
        void Covered(string s)
        {
            if(string.IsNullOrEmpty(s) || !cjk.IsMatch(s) || s=="语言\nLanguage" || keys.Contains(s))return;
            missing.Add(s);
        }
        foreach(var s in q.wispName)Covered(s);
        foreach(var s in q.watch.encounters)Covered(s);
        foreach(var f in q.foes)Covered(f.title);
        foreach(var f in q.v.foes)foreach(var s in f.titles)Covered(s);
        for(int i=0;i<q.codes.Length;i++){
            int n=q.codes[i];
            if(n<=21 || n>=46 && n<=89 || n>=800)Covered(q.labels[i]);
        }
        foreach(var sign in Object.FindObjectsOfType<TextMeshProUGUI>(true))Covered(sign.text);
        if(missing.Count!=0)throw new Exception("POLYGLOT untranslated "+string.Join(" / ",missing));
        var face=q.ledger.font;
        for(int i=0;i<8;i++)
        {
            var indexed=i==0?q.lexicon:q.editions[i-1].Split('¦');
            if(!indexed.SequenceEqual(rows.Select(r=>r[i])))throw new Exception("POLYGLOT stale edition "+i);
            var bad=string.Concat(string.Concat(indexed).Distinct().Where(c=>!char.IsControl(c)&&!face.HasCharacter(c)));
            if(bad.Length!=0)throw new Exception("POLYGLOT missing glyphs "+i+" "+bad);
        }
        Debug.Log($"POLYGLOT BAKED PASS editions=8 entries={rows.Length} signs={q.inscriptions.Length} pages={face.atlasTextureCount}");
    }
}
