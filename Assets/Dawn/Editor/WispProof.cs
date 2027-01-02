using System;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using TMPro;
using Object=UnityEngine.Object;

internal static class WispProof
{
    internal static void Check(Quest q)
    {
        var list=q.gameObject.scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<TextMeshProUGUI>(true)).ToArray();
        var group=new[]{"泵轮 · 升降水","注二","退一","甲有两路，乙是断头","点按下梯至根道","车离支点越远，门越高","切换炉 1 及相邻炉火"};
        var old=list.Where(t=>group.Contains(t.text)).ToArray();
        if(old.Length!=0)throw new Exception("WISP labels still give away the puzzle "+string.Join(" / ",old.Select(o=>o.text)));
        if(q.labels.Where((l,i)=>(q.codes[i]>=22&&q.codes[i]<=45 || q.codes[i]>=201&&q.codes[i]<800)&&l.Length>4).Any())
            throw new Exception("WISP some aimed labels are longer than 4");
        if(q.wisps.Length!=4 || q.whispers.Length!=4 || q.wispName.Length!=q.wispIcon.Length ||
            q.wispPlace.Any(t=>!t) || q.wispIcon.Any(m=>!m) || q.wispName.Any(n=>string.IsNullOrEmpty(n)))throw new Exception("WISP binding");
        var method=typeof(Quest).GetMethod("Nearby",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var tide=q.v.roots[1];bool oldActive=tide.gameObject.activeSelf;
        int prev=q.state;
        int slot=Array.FindIndex(q.codes,i=>i==320);
        int pivot=Array.IndexOf(q.wispLink,slot);
        void Place(int area,Vector3 pos,int focus)=>method.Invoke(q,new object[]{area,pos,focus});
        try
        {
            tide.gameObject.SetActive(true);
            var origin=q.targets[slot].transform.position;
            if(slot<0 || pivot<0)throw new Exception("WISP no pump");
            q.state=0;
            Place(3,origin+Vector3.back*14,slot);
            if(q.wisps.Any(f=>f.gameObject.activeSelf && f.sharedMesh==q.wispIcon[pivot]))throw new Exception("WISP too far");
            Place(3,origin+Vector3.back*2,slot);
            if(!q.wisps[0].gameObject.activeSelf || q.whispers[0].text!="水位" || q.wisps[0].sharedMesh!=q.wispIcon[pivot])throw new Exception("WISP pump up");
            q.state=1024;Place(3,origin+Vector3.back*2,slot);
            if(q.wisps[0].sharedMesh!=q.wispDrain || q.wispDrain==q.wispIcon[pivot])throw new Exception("WISP pump down");
            Place(0,origin,-1);
            if(q.wisps.Any(f=>f.gameObject.activeSelf))throw new Exception("WISP exit");
        }
        finally { q.state=prev;tide.gameObject.SetActive(oldActive); }
        Debug.Log("WISP SHORT PASS anchors="+q.wispName.Length+" controls="+q.wispLink.Count(v=>v>=0)+" icons="+q.wispIcon.Distinct().Count()+" slots=4 pump=up/down hidden=ok");
    }
    public static void Inspect()
    {
        EditorSceneManager.OpenScene(Forge.Scene);Check(Object.FindObjectOfType<Quest>());
    }
}
