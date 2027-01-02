using System.Linq;
using UnityEngine;

public static partial class Places
{
    internal static void Lake(Ramble r,bool preview)
    {
        seed=new System.Random(951069);
        Tones(preview);
        r.land=Root(null,"泽 · 云栖泽",deltaBase).gameObject;
        var root=r.land.transform;
        Relief(root);
        Quay(r);
        Soundscape(r);
        Wishes(r,preview);
        var b=new Batch(root,"灯心岛 · 归雁浮屠");var g=Glow(b);
        Spire(b,g,P(-10,3,6),5,1.05f);
        b.Flush();g.Flush();
        Arches(root,bridgeEnds[0],bridgeEnds[1],22,1.64f,1);
        Arches(root,bridgeEnds[2],bridgeEnds[3],56,1.15f,7);
        Pearls(r);
        Landscape(root);
        Autumn(root);
        MirrorLake(root);
        Rushes(root);
        Wardens(r);
        Shoals(root,preview);
        r.meadows=Clearings.Select(p=>root.TransformPoint(p)).ToArray();
        if(!preview)DeltaDoor(r.q);
        r.pigments=new[]{Forge.lit,Forge.glow,RenderSettings.skybox,moss,cataract,stonewash,glint,meadow,ripple,
            DawnSurfaces.Need<Material>("Assets/Dawn/Atelier/Made/Boughs.mat")};
    }
}
