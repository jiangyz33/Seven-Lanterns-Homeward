using System;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class Places
{
    // Reuse the detailed skins as articulated scenery. No clone includes a
    // network behaviour, sound source or monster from a running chapter.
    static void Wardens(Ramble r)
    {
        var t=r.land.transform;
        var f=r.q.foes;
        int[] family={1,2,5,3};
        var b=new Batch(t,"青焰 · 猎场");var g=Glow(b);
        r.actors=new Transform[4];r.heads=new Transform[4];r.bodies=new Transform[4];
        r.left=new Transform[4];r.right=new Transform[4];r.calls=new Transform[4];
        r.crystal=new GameObject[4];r.cleared=new GameObject[4];
        for(int i=0;i<4;i++)
        {
            var type=f[family[i]];
            var p=Clearings[i];
            var tr=Root(t,"泽兽 · "+i,p);
            var rig=Object.Instantiate(type.rig,tr,false).transform;
            rig.name="林衣";rig.localPosition=Vector3.zero;rig.localRotation=Quaternion.identity;
            rig.gameObject.SetActive(true);
            Transform Bind(Transform part)
            {
                Transform Path(Transform n)=>n==type.rig.transform?rig:Path(n.parent).GetChild(n.GetSiblingIndex());
                return Path(part);
            }
            r.actors[i]=tr;r.heads[i]=Bind(type.head);r.bodies[i]=Bind(type.trunk);
            Bind(type.flare).gameObject.SetActive(false);Bind(type.twin).gameObject.SetActive(false);
            if(type.limbs.Length>1){r.left[i]=Bind(type.limbs[0]);r.right[i]=Bind(type.limbs[1]);}
            else{r.left[i]=r.heads[i];r.right[i]=r.heads[i];}
            var facing=Quaternion.LookRotation((-p+Up*p.y).normalized);
            tr.localRotation=facing;
            var point=p+facing*Z*5.74f;
            var pillar=Root(t,"邀战 · "+i,point);
            r.calls[i]=pillar;
            b.Drum(0x343737,point-Up*.17f,.528f,.454f,.46f,9);
            b.Drum(Brass,point+Up*.29f,.459f,.427f,.057f,9);
            b.Drum(0x802c19,point+Up*.345f,.334f,.153f,.489f,9);
            b.Drum(Brass,point+Up*.832f,.353f,.284f,.075f,12);
            var c=new Batch(pillar,"战火",true);
            c.Stone(0xff8650,P(0,1.318f,0),.189f,.42f,.189f);
            c.Ring(0xffc583,Up*1.309f,.245f,.021f,14);c.Flush();
            r.crystal[i]=c.root.gameObject;
            var h=new Batch(pillar,"胜火",true);h.Stone(Turquoise,Up*1.29f,.216f,.36f,.216f);h.Flush();
            r.cleared[i]=h.root.gameObject;r.cleared[i].SetActive(false);
            Forge.Tag(pillar,860+i,pillar.position+Up*.938f,P(.98f,1.7f,.98f),"邀战");
            for(int k=0;k<24;k++)
            {
                Vector3 q=p+Turn(k*15)*6.633f;
                b.grain=Grain.Basalt;b.Drum(0x557663,q-Up*.135f,.252f,.213f,.175f,6);
                g.Drum(0xffc96d,q+Up*.04f,.078f,.074f,.024f,6);
            }
        }
        b.Flush();g.Flush();
        r.circle=new Transform[4];r.walkers=new Transform[4];
        for(int k=0;k<4;k++){
            var basis=f[3];
            var o=Object.Instantiate(basis.warnings[k],t,false);
            o.name="泽兽预警 "+k;r.circle[k]=o;
            r.walkers[k]=o.GetChild(basis.timers[k].GetSiblingIndex());
            o.gameObject.SetActive(false);
        }
        r.burst=Object.Instantiate(f[1].slam,t,false);r.burst.gameObject.SetActive(false);
    }
}
