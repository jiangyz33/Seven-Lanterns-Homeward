using UnityEngine;
using UnityEditor;

public static partial class Places
{
    static void Soundscape(Ramble r)
    {
        var parent=Root(r.land.transform,"山水 · 声场");
        r.soundscape=parent.gameObject;
        r.fiveViews=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Dawn/Sound/FiveViews.wav");
        if(!r.fiveViews || r.fiveViews.length<35.9f)throw new System.IO.IOException("Missing Five Views music");
        var fall=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Dawn/Sound/Waterfall.wav");
        var wave=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Dawn/Sound/Ripples.wav");
        if(!fall || !wave || fall.channels!=1 || wave.channels!=1 || wave.length<20 || fall.length<15)
            throw new System.IO.IOException("Missing lake ambiences");
        void Sound(string label,AudioClip clip,Vector3 at,float radius,float loudness,float pitch)
        {
            var a=Root(parent,label,at).gameObject.AddComponent<AudioSource>();
            a.clip=clip;a.playOnAwake=true;a.loop=true;
            a.volume=loudness;a.pitch=pitch;
            a.spatialBlend=1;a.minDistance=2.1f;a.maxDistance=radius;
            a.dopplerLevel=0;a.rolloffMode=AudioRolloffMode.Linear;
            a.priority=205;
        }
        Sound("白练",fall,P(2,5.07f,53.35f),25,.225f,.84f);
        Sound("荷塘",wave,P(4,.237f,-25.69f),15,.273f,1f);
        Sound("桥影",wave,P(-30,.19f,1.18f),12,.232f,.865f);
        Sound("桥心",wave,P(17,.197f,13.82f),14,.195f,1.102f);
        Sound("岛北",wave,P(-4,.184f,17.5f),12,.242f,.943f);
    }
}
