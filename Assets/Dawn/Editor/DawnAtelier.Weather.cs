using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

internal static partial class DawnAtelier
{
    static void Atmosphere(Transform t,int id)
    {
        // Emitters belong to the actual travel and arena switches. No local
        // player movement is tracked, and closed districts have no simulation.
        switch(id)
        {
            case 0:
                Hearth(t,P(0,.411f,6.17f),1);
                Hearth(t,P(11.8f,1.044f,7.31f),.748f);
                Wind(t,"银杏过堂","leaf0",P(-.7f,3.73f,2.14f),P(24,.63f,8.37f),P(.366f,-.613f,.16f),
                    87,6.571f,.196f,0xfffcb5,0xffffff,.91f,.94f,2.23f);
                Wind(t,"驿后飞花","leaf1",P(0,5,15.4f),P(23,.8f,7),P(-.488f,-.738f,.021f),
                    63,6.32f,.177f,0xffefbf,0xffffff,.88f,.78f,2.81f);
                break;
            case 1:
                Wind(t,"南台 · 叶落","leaf0",P(-1,5.54f,66),P(22,1.06f,25),P(.321f,-.71f,.112f),
                    148,7.83f,.196f,0xffe5a1,0xfff9d9,.91f,.88f,3);
                Wind(t,"涧中浮雾","smoke_04",P(-1.8f,-1.52f,77),P(39,1.5f,4.2f),P(.472f,.134f,.019f),
                    26,6.63f,7.16f,0x97dcd2,0xe9ecbf,.143f,.78f,.151f);
                Wind(t,"古木 · 露","star_04",P(-2.17f,.54f,89),P(21,.93f,13),P(.124f,.221f,.03f),
                    82,3.48f,.18f,0xaaffbd,0xffedaa,.792f,0,.791f);
                Wind(t,"鹿王庭 · 金叶","leaf0",P(13,6.43f,113),P(25,.93f,24),P(.394f,-.873f,-.199f),
                    129,7.43f,.229f,0xffed97,0xffffff,.86f,.87f,2.37f);
                break;
            case 2:
                for(int j=0;j<3;j++){
                    float z=13+37*j;
                    Wind(t,"沙涡 "+j,"smoke_01",P(-8.56f,.46f,z),P(11,.86f,28),P(3.81f,.019f,.16f),
                        21,5.32f,4.53f,0xd48441,0xffd394,.228f,.96f,.47f);
                    Wind(t,"鹰羽 "+j,"leaf0",P(-8.1f,2.66f,z),P(14.6f,4.22f,32),P(3.45f,-.434f,.367f),
                        52,5.6f,.193f,0xc68041,0xffe692,.77f,.91f,3.91f);
                }
                break;
            case 3:
                for(int j=0;j<3;j++){
                    float z=15+37*j;
                    Wind(t,"水珠 "+j,"circle_04",P(0,.13f,z),P(23,1.34f,36),P(-.027f,.59f,.15f),
                        104,5.9f,.148f,0x72ebff,0xb1fbff,.498f,0,.47f);
                    Wind(t,"波光 "+j,"star_02",P(0,.61f,z),P(24,.93f,32),P(.1f,.214f,0),
                        53,3.4f,.296f,0x3bc4ef,0xb7f6ff,.596f,0,1.6f);
                }
                Wind(t,"涨潮水雾","smoke_04",P(0,.713f,47),P(29,1.1f,9),P(.217f,.185f,-.29f),18,4.29f,4.95f,0x8abfcf,0xd6feff,.132f,.91f,.15f);
                break;
            case 4:
                for(int j=0;j<3;j++){
                    float z=15+36*j;
                    Wind(t,"炉渣 "+j,"trace_01",P(0,.174f,z),P(29,1,36),P(.431f,1.03f,-.144f),
                        152,5.37f,.287f,0xff4b16,0xffdf72,.9f,0,.77f);
                    Wind(t,"火尘 "+j,"fire_01",P(0,.43f,z),P(27,.582f,35),P(.23f,.94f,.23f),
                        35,5.18f,.496f,0xff5419,0xf49936,.793f,0,.54f);
                }
                for(int s=-1;s<=1;s+=2)Wind(t,"余烬","smoke_08",P(16*s,1,46),P(7,1,86),P(.11f,1.5f,.21f),
                    48,6.13f,6.53f,0x3d272f,0x58353b,.56f,1,.37f);
                break;
            case 5:
                for(int j=0;j<3;j++){
                    float z=14+36*j;
                    Wind(t,"镜花 "+j,"leaf1",P(0,5.06f,z),P(23,1.13f,34),P(-.327f,-.81f,.23f),
                        123,6.707f,.189f,0xffdcfb,0xf9faff,.967f,.84f,2.31f);
                    Wind(t,"月辉 "+j,"star_06",P(0,1.858f,z),P(22,2.36f,31),P(.17f,.16f,-.16f),
                        48,3.5f,.16f,0xe39eff,0xfff3ca,.739f,0,.87f);
                }
                break;
            case 6:
                for(int j=0;j<3;j++){
                    float z=14+37*j;
                    Wind(t,"雷羽 "+j,"leaf3",P(0,5.251f,z),P(21,1.22f,36),P(.816f,-.842f,.397f),
                        54,6.351f,.232f,0xc7ebff,0xebffff,.817f,.77f,2.69f);
                    Wind(t,"电尘 "+j,"spark_06",P(0,.11f,z),P(23,1.75f,33),P(.27f,.526f,.28f),
                        36,2.35f,.425f,0x859aff,0x70e6ff,.807f,0,3.53f);
                }
                break;
            case 7:
                for(int j=0;j<3;j++){
                    float z=16+37*j;
                    Wind(t,"归途流萤 "+j,"star_01",P(0,.272f,z),P(26,2.43f,36),P(.131f,.485f,.24f),
                        135,5.484f,.199f,0xffb443,0xffea91,.902f,0,.924f);
                }
                Wind(t,"纸舟飘羽","leaf3",P(0,6.22f,91),P(25,1.45f,25),P(-.13f,-.85f,.31f),
                    86,7.22f,.189f,0xffe8c1,0xffffff,.79f,.79f,2.01f);
                break;
            case 8:
                Wind(t,"绯叶渡 · 落枫","leaf2",P(0,7.1f,0),P(31,1.03f,30),P(-.61f,-.927f,.235f),
                    177,7.79f,.251f,0xffeab8,0xfff3de,.956f,.89f,2.366f);
                Wind(t,"涟漪","star_04",P(0,.081f,0),P(22,.2f,22),P(0,.395f,0),62,3.92f,.139f,0xff5f2b,0xffd98f,.883f,0,.7f);
                break;
            case 9:
                Wind(t,"鲸落湾 · 浮沫","circle_04",P(0,.18f,0),P(32,.485f,32),P(.22f,.934f,.296f),
                    159,7.827f,.162f,0x4ce5ff,0xddfff9,.579f,0,.473f);
                Wind(t,"鲸落湾 · 水星","star_02",P(0,.25f,0),P(27,1.62f,27),P(-.06f,.211f,.16f),75,3.783f,.216f,0x618cef,0x96efff,.59f,0,.75f);
                break;
            case 10:
                Wind(t,"千灯台 · 祈愿","leaf0",P(0,7,0),P(31,1.05f,31),P(.4f,-.91f,.56f),132,7.85f,.183f,0xffde9f,0xffe9d3,.854f,.96f,2.348f);
                Wind(t,"千灯台 · 流萤","star_04",P(0,.3f,0),P(29,.45f,29),P(.1f,.596f,.1f),121,6.297f,.174f,0xe775ff,0xffe7a3,.948f,0,2.07f);
                break;
        }
    }
    // One soft glow mesh per destination, centered on actual lit lanterns.
    // A mask is occluded by scene geometry and fades near either eye.
    static void Halos(Transform t,int region)
    {
        var vertices=new List<Vector3>();
        var tris=new List<int>();var uv=new List<Vector2>();var radii=new List<Vector2>();
        var colors=new List<Color32>();
        void Lamp(Vector3 at,float size,int rgb,float intensity)
        {
            int n=vertices.Count;
            for(int j=0;j<4;j++){
                vertices.Add(at);colors.Add(Dye(rgb,intensity));
                radii.Add(new Vector2(size,n%43));
            }
            uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
            tris.Add(n);tris.Add(n+1);tris.Add(n+2);tris.Add(n);tris.Add(n+2);tris.Add(n+3);
        }
        if(region==0)
        {
            Lamp(P(0,.77f,6.17f),3.135f,0xff8d2c,.336f);
            Lamp(P(11.8f,1.2f,7.31f),2.57f,0xff521c,.405f);
            Lamp(P(0,2.1f,16.6f),4.387f,0x3cfdc3,.355f);
            for(int s=-1;s<=1;s+=2)Lamp(P(2.43f*s,3.536f,4.95f),2.42f,0xffb746,.309f);
        }
        if(region==1)
        {
            Lamp(P(-3.89f,-3.3f,76.2f),2.26f,0x6bf7d9,.311f);
            Lamp(P(15.67f,1,95.88f),2.555f,0x42edcf,.335f);
        }
        if(region>=2&&region<8)
        {
            Lamp(P(3.436f,1.14f,58.798f),1.57f,0xff931d,.338f);
            Lamp(P(-3.5f,1.022f,69),2.446f,0x41efc2,.289f);
        }
        if(region>=8)
        {
            int hue=region==8?0xff8931:region==9?0x45e8fc:0xffb94f;
            for(int i=0;i<32;i++)
                if(i%4==1||i%4==2)Lamp(Quaternion.Euler(0,i*11.25f,0)*P(1.116f,1.57f,11.269f),1.927f,hue,.334f);
        }
        // The paper panels of a lamp are eight adjoining quads and caps.
        // Read their extents from the batch instead of duplicating coordinates.
        foreach(Transform batch in t.parent)
        {
            if(!batch.gameObject.activeSelf||batch==t)continue;
            foreach(Transform part in batch)
            {
                var r=part.GetComponent<MeshRenderer>();
                if(!r || r.sharedMaterial!=Forge.glow)continue;
                var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                if(!mesh)continue;
                var v=mesh.vertices;var c=mesh.colors32;
                for(int i=0;i<c.Length;i++)
                {
                    if(c[i].a!=253||c[i].r<220)continue;
                    var bb=new Bounds(v[i],Vector3.zero);
                    while(i+1<c.Length && c[i+1].a==253&&c[i+1].r>=220)bb.Encapsulate(v[++i]);
                    var local=t.InverseTransformPoint(part.TransformPoint(bb.center));
                    if(bb.size.x>.11f&&bb.size.x<2.41f)Lamp(local,bb.size.x*4.554f,0xffb94c,.315f);
                }
            }
        }
        if(vertices.Count==0)return;
        var m=new Mesh{name="LampGlow"+region};
        m.SetVertices(vertices);m.SetUVs(0,uv);m.SetUVs(1,radii);m.SetColors(colors);m.SetTriangles(tris,0);
        var box=m.bounds;box.Expand(5);m.bounds=box;
        AssetDatabase.CreateAsset(m,Generated+"Halos"+region+".asset");
        var go=Child(t,"纸灯 · 晕光").gameObject;
        go.AddComponent<MeshFilter>().sharedMesh=m;
        Renderer(go,Effect("halo"));
    }
}
