using UnityEngine;

internal static partial class DawnAtelier
{
    internal static void DeltaSky(Ramble r,bool preview)
    {
        var map=Look("Painting/CloudSea.png");
        // The two home skies can be swapped by Voyage. Bind after all editor
        // imports so a late material refresh cannot drop the new property.
        var skies=preview?new[]{r.pigments[2]}:new[]{r.q.v.dusk,r.q.v.dawn};
        foreach(var sky in skies)
        {
            sky.SetTexture("_CloudSea",map);
            sky.SetFloat("_Hour",0);
            if(!preview)UnityEditor.EditorUtility.SetDirty(sky);
        }
    }
    // Lacquer frames the view while the upper third stays open at eye level.
    // Use the original leaf and relief atlases, keeping new mesh batches small.
    internal static void GildQuay(Ramble r)
    {
        var d=new Room(r.land.transform,"Lake");
        d.Medallion(P(0,5.074f,-52.52f),2.08f,5,true,0,0xffddaa);
        d.Medallion(P(-10,3.152f,6),2.721f,2);
        for(int s=-1;s<=1;s+=2){
            d.Edging(P(s*2.52f,5.074f,-52),12.46f,.305f,3);
            d.Scroll(0,P(s*4.565f,9.007f,-46.654f),2.947f,0,s>0);
            d.Scroll(1,P(s*4.565f,9.007f,-57.857f),2.947f,0,s<0);
            d.Lintel(P(s*4.377f,9.213f,-52),10.86f,.281f,0,90);
            for(int i=0;i<3;i++)
            {
                var p=P(s*4.57f,0,-57.62f+i*5.59f);
                d.Cuff(p+Up*5.387f,.213f,.21f,.457f,1);
                d.Cuff(p+Up*8.357f,.177f,.172f,.517f,3);
                var table=P(s*7.08f,5.069f,-47.64f-i*4.32f);
                d.Medallion(table+Up*.91f,.52f,4+((i+3*(s+1)/2)%4));
                d.Cuff(table+Up*.33f,.547f,.446f,.365f,i);
                d.Cuff(table+Up*.74f,1.012f,1.025f,.122f,2);
            }
        }
        for(int j=0;j<3;j++)d.Lintel(P(0,9.423f,-57.855f+j*5.59f),9.1f,.282f,1);
        for(int k=0;k<16;k++)
        {
            float x=(k<8?-1:1)*(4.97f+(k%8)*1.54f);
            float z=-43.51f+.316f*Mathf.Sin(k*72f);
            d.Show(Fern,P(x,Places.Floor(x,z)-.075f,z),.47f+.145f*(k%3),k*129,k);
        }
        d.Save();
        ReleaseReductions();collection.Clear();
        var shared=r.land.GetComponentsInChildren<MeshRenderer>(true);
        var materials=new System.Collections.Generic.List<Material>(r.pigments);
        foreach(var renderer in shared)
        {
            var mat=renderer.sharedMaterial;
            if(mat && mat.HasProperty("_Hour") && !materials.Contains(mat))materials.Add(mat);
        }
        r.pigments=materials.ToArray();
    }
    public static void Breezes(Ramble r,bool preview)
    {
        salt=3904;
        var t=Child(r.land.transform,"天候 · 归雁");
        r.flurry=t.gameObject;
        Wind(t,"渡前金叶","leaf0",P(1,10.26f,-40.42f),P(24,1,9),P(-.373f,-.776f,.345f),108,9.1f,.207f,0xffefc7,0xffbd71,.92f,.94f);
        Wind(t,"枫溪","leaf1",P(-13,9.37f,5.7f),P(22,2.05f,14),P(.37f,-.812f,-.254f),113,8.33f,.202f,0xffc67d,0xff9942,.94f,.78f);
        Wind(t,"浦上晨雾","smoke_04",P(-1,.56f,-7),P(52,1.36f,29),P(.537f,.084f,-.184f),58,8.8f,5.79f,0x79c1c6,0xa3ebfa,.124f,0,.171f);
        Wind(t,"濯缨","smoke_04",P(1.5f,3.826f,53.75f),P(8.54f,.61f,.626f),P(.11f,.77f,-.663f),65,2.7f,1.62f,0xe5faff,0xcbfaff,.394f,0,.43f);
        Wind(t,"碎珠","circle_04",P(2,5.1f,53.06f),P(8.241f,2.82f,.77f),P(.11f,-.75f,-.411f),82,1.627f,.155f,0x78dfea,0xdfffff,.74f);
        Wind(t,"倒影","star_02",P(-3,.137f,-12),P(56,.085f,30),P(.049f,.047f,.004f),86,2.81f,.193f,0xffdd84,0x88fff8,.826f);
        Wind(t,"夜萤","star_04",P(1,1.4f,-29),P(35,1.23f,6),P(-.14f,.123f,.059f),97,5.7f,.114f,0xffdf77,0xfffcde,.81f);
        if(preview)foreach(var ps in t.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Simulate(8.3f,false,true,true);ps.Pause(false);
        }
    }
}
