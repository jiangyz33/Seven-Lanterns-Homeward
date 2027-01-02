using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;

// The SDK's distance defaults would replace the game's authored 3–21 m
// and 3–24 m profiles. Keep the AudioSource volume curves at unity gain.
internal static class DawnSpatial
{
    internal static void Setup(Scene scene)
    {
        foreach(var source in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<AudioSource>(true)))
        {
            if(source.GetComponents<AudioSource>().Length!=1)
                throw new InvalidOperationException("Each spatial profile needs its own source: "+source.name);
            var profile=source.GetComponent<VRCSpatialAudioSource>();
            if(!profile)profile=source.gameObject.AddComponent<VRCSpatialAudioSource>();
            var spatial=source.spatialBlend>.5f;
            profile.Gain=0;
            profile.Near=spatial?source.minDistance:0;
            profile.Far=spatial?source.maxDistance:40;
            profile.VolumetricRadius=0;
            profile.UseAudioSourceVolumeCurve=spatial;
            profile.EnableSpatialization=spatial;
            source.spatialize=spatial;
        }
    }
}
