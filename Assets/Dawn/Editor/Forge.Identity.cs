using System;
using System.Collections.Generic;
using System.Linq;
using UdonSharp;
using VRC.SDK3.Components;
using VRC.SDKBase.Network;
using Object=UnityEngine.Object;

public static partial class Forge
{
    // Never let regenerated Unity file IDs renumber live Udon endpoints.
    // Preserve the published slots. Append new objects after these entries.
    internal static readonly string[] Callsigns={
        "巡岸 · NightWatch",
        "引灯者 · Blade",
        "岸防 0",
        "岸防 1",
        "岸防 2",
        "岸防 3",
        "归船 · Quest",
        "星屑 · LanternBook",
        "孢囊 · 2",
        "孢囊 · 4",
        "枝偶 · 1",
        "枝偶 · 7",
        "树壳守卫 · 3",
        "缠根鹿王 · 6",
        "苔甲兽 · 5",
        "试剑木桩 · 0",
        "百相 · NightView",
        "航行 · Voyage"
    };
    internal static void AssignStations(VRCSceneDescriptor desc)
    {
        var all=Object.FindObjectsOfType<UdonSharpBehaviour>(true).Select(b=>b.gameObject)
            .Distinct().ToDictionary(g=>g.name,StringComparer.Ordinal);
        var names=Callsigns.Concat(all.Keys.Except(Callsigns).OrderBy(k=>k,StringComparer.Ordinal));
        var ids=new List<NetworkIDPair>();
        foreach(var name in names)
        {
            if(!all.TryGetValue(name,out var host))throw new Exception("Lost network object: "+name);
            ids.Add(new NetworkIDPair{ID=10+ids.Count,gameObject=host,
                SerializedTypeNames=NetworkIDAssignment.GetSerializedTypes(host)});
        }
        desc.NetworkIDCollection=ids;
        UnityEditor.EditorUtility.SetDirty(desc);
        UnityEngine.Debug.Log("PIER NETWORK stations="+ids.Count+" stable="+Callsigns.Length);
    }
}
