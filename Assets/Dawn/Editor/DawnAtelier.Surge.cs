using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static partial class DawnAtelier
{
    // Each material is shared across the four lanes. The inner edge stays
    // open for enemy posture and the outside curls towards the viewer.
    public static Mesh Surge(int id)
    {
        const int sides=64;
        var p=new Panel();
        var centre=new Vector2((id&1)==1?.247f:.748f,id<=2?.779f:.314f);
        float reach=id==2?1.011f:id==4?1.158f:1.055f;
        float crest=id==2?.149f:id==3?.118f:.085f;
        float[] rings={.285f,.554f,.724f,.85f,1f};
        for(int k=0;k<rings.Length;k++)
        {
            float r=rings[k];
            float swell=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.574f,1f,r));
            for(int i=0;i<sides;i++)
            {
                float a=i*(2f*Mathf.PI/sides);
                float x=Mathf.Cos(a)*r,y=Mathf.Sin(a)*r;
                float z=swell*crest*(.77f+.29f*Mathf.Sin((id==3?6:4)*a)+.12f*Mathf.Cos(a*9));
                p.Corner(P(x*reach,y*reach,-z),centre.x+x*.243f,centre.y+y*(id<=2?.216f:.228f),0xffffff,1f);
                if(k==0)continue;
                int a0=(k-1)*sides+i,b0=(k-1)*sides+(i+1)%sides;
                p.Patch(a0,b0,b0+sides,a0+sides);
            }
        }
        var wave=p.Mesh();wave.name="W-共鸣"+id;
        return Forge.Save(wave);
    }

    static void BindSurges(Blade b)
    {
        string file=Generated+"Surge.mat";
        var ink=AssetDatabase.LoadAssetAtPath<Material>(file);
        bool fresh=!ink;
        var shader=Shader.Find("Dawn/Cast rings");
        if(!shader)throw new InvalidDataException("Missing impact rings");
        if(fresh)ink=new Material(shader){name="Surge"};
        else ink.shader=shader;
        ink.SetTexture("_Echoes",Look("Painting/Echoes.png"));
        if(fresh)AssetDatabase.CreateAsset(ink,file);
        else EditorUtility.SetDirty(ink);

        for(int j=0;j<b.bursts.Length;j++)
            if(j%6<4)b.bursts[j].GetComponent<MeshRenderer>().sharedMaterial=ink;

        // Preserve the style of a relic's small contact mark but keep the
        // centre readable when the player is in striking distance of armour.
        foreach(var m in b.petals.Take(6).Concat(b.styleSeals))
        {
            m.uv=Enumerable.Repeat(new Vector2(-3f,0),m.vertexCount).ToArray();
            EditorUtility.SetDirty(m);
        }
    }
}
