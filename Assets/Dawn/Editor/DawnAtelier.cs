using UnityEngine;

// Called by the normal builder so that the dressed world is reproducible.
internal static partial class DawnAtelier
{
    const string Art=DawnWeaveImport.Art;
    internal static void Assemble(Quest q)
    {
        Skies(q);
        Dress(q);
        Enamel(q);
        DawnSunprint.Make(q);
        if(q.ramble){GildQuay(q.ramble);LakeLight.Record(q.ramble,false);}
        Embers(q);
        if(q.ramble)DeltaSky(q.ramble,false);
    }
    // An editor camera has no running simulation. Sample the actual particle
    // systems at a fixed age for repeatable inspection without modifying a save.
    internal static void Settle(Quest q)
    {
        if(q.weather==null)return;
        foreach(var area in q.weather)
        {
            if(!area||!area.activeInHierarchy)continue;
            foreach(var ps in area.GetComponentsInChildren<ParticleSystem>())
            {
                if(ps.isPaused||ps.particleCount>0)continue;
                ps.Simulate(8.271f,false,true,true);
                ps.Pause(false);
            }
        }
    }
}
