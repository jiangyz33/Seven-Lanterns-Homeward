using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// Keep the original hit volumes. Four player-local world-space marks are
// shared across every shore, including switches with several physical copies.
public static partial class Forge
{
    enum Rune { Pin, Raise, Drain, Turn, Forge, Frost, Bell, Ring, Bud, Down, Up, Gate,
        Lamp, Tool, Volume, Flow, Brake, BrakeOut, Gear, Charge, Mirror, Arrow, Wind,
        Star, Helm, Question, Feast, Key, Chest, Return, Anchor, Gavel, Left, Right, Bow, Gem }
    sealed class Stroke
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<int> tris=new List<int>();
        readonly List<Color32> tint=new List<Color32>();
        public bool line;
        static readonly Color32 ink=new Color32(9,32,40,255), gold=new Color32(255,220,141,255),
            jade=new Color32(105,255,235,255);
        public void Trace(bool cool,params float[] pairs)
        {
            float width=line?.069f:.124f;
            Color32 color=line?(cool?jade:gold):ink;
            var prev=Vector3.zero;
            for(int i=0;i<pairs.Length;i+=2)
            {
                var p=new Vector3(pairs[i],pairs[i+1],line?-.021f:0)*.147f;
                void Tri(Vector3 a,Vector3 b,Vector3 c)
                {
                    int k=vertices.Count;
                    vertices.Add(a);vertices.Add(b);vertices.Add(c);
                    tint.Add(color);tint.Add(color);tint.Add(color);
                    tris.Add(k);tris.Add(k+1);tris.Add(k+2);
                }
                float r=width*.147f;
                if(i!=0)
                {
                    Vector3 d=Vector3.Cross(p-prev,Vector3.forward).normalized*r;
                    Tri(prev-d,p-d,p+d);Tri(prev-d,p+d,prev+d);
                }
                if(i==0 || i==pairs.Length-2 || pairs.Length<20)
                {
                    for(int j=0;j<6;j++)Tri(p,p+Quaternion.Euler(0,0,60*j)*Vector3.up*r,
                        p+Quaternion.Euler(0,0,60*(j+1))*Vector3.up*r);
                }
                prev=p;
            }
        }
        public void Arc(bool cool,float cx,float cy,float r,int start=0,int stop=360)
        {
            var pairs=new List<float>();
            int n=Mathf.Max(6,(stop-start)/14);
            for(int i=0;i<=n;i++)
            {
                float angle=(start+(stop-start)*i/(float)n)*Mathf.Deg2Rad;
                pairs.Add(cx+Mathf.Sin(angle)*r);pairs.Add(cy+Mathf.Cos(angle)*r);
            }
            Trace(cool,pairs.ToArray());
        }
        public Mesh Bake(Rune rune)
        {
            Mesh mesh=new Mesh{name="Wisp "+rune};
            mesh.SetVertices(vertices);mesh.SetColors(tint);mesh.SetTriangles(tris,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();Asset(mesh,"Wisp"+rune);
            return mesh;
        }
    }

    static Mesh Engrave(Rune kind)
    {
        var s=new Stroke();
        void Gold(params float[] pts)=>s.Trace(false,pts);
        void Blue(params float[] pts)=>s.Trace(true,pts);
        for(int pass=0;pass<2;pass++)
        {
            s.line=pass!=0;
            switch(kind)
            {
                case Rune.Raise: case Rune.Drain: case Rune.Up: case Rune.Down:
                    bool up=kind==Rune.Raise||kind==Rune.Up;
                    bool water=kind==Rune.Drain||kind==Rune.Raise;
                    float a=up?1:-1,y=water?.23f:0;
                    Gold(0,y-.61f*a,0,y+.61f*a);
                    Gold(-.47f,y+.14f*a,0,y+.61f*a,.47f,y+.14f*a);
                    if(water)Blue(-.83f,-.65f,-.55f,-.77f,-.26f,-.65f,0,-.77f,.26f,-.65f,.55f,-.77f,.83f,-.65f);
                    else Blue(-.62f,-.88f*a,.62f,-.88f*a);break;
                case Rune.Gear:case Rune.Turn:
                    s.Arc(false,0,0,.685f,50,345);Blue(-.49f,.4f,-.16f,.73f,-.58f,.95f);
                    if(kind==Rune.Gear){s.Arc(true,0,0,.22f);Gold(-.43f,-.48f,-.13f,-.17f,.15f,.15f,.45f,.49f);}
                    break;
                case Rune.Forge:case Rune.Gavel:
                    Blue(-.8f,-.33f,.76f,-.33f,.43f,-.62f,-.48f,-.62f,-.8f,-.33f);
                    Gold(-.26f,-.18f,.22f,.56f);Gold(-.45f,.65f,.39f,.15f,.66f,.51f,-.19f,1,-.45f,.65f);break;
                case Rune.Frost:
                    for(int k=0;k<6;k++){float b=k*Mathf.PI/3,dx=Mathf.Cos(b),dy=Mathf.Sin(b);
                        Blue(0,0,.87f*dx,.87f*dy);Gold(.72f*dx+.2f*dy,.72f*dy-.2f*dx,.5f*dx,.5f*dy,.72f*dx-.2f*dy,.72f*dy+.2f*dx);}
                    break;
                case Rune.Bell:case Rune.Volume:
                    Gold(-.68f,-.41f,-.49f,-.1f,-.43f,.4f,-.22f,.61f,.22f,.61f,.43f,.4f,.49f,-.1f,.68f,-.41f,-.68f,-.41f);
                    Blue(0,.63f,0,.89f);s.Arc(true,0,-.464f,.263f,90,270);break;
                case Rune.Ring:case Rune.Mirror:case Rune.Helm:
                    s.Arc(false,0,0,.754f);s.Arc(true,0,0,.36f,185,383);
                    if(kind==Rune.Mirror)Gold(.17f,-.05f,.58f,.42f);
                    if(kind==Rune.Helm)Gold(0,-.95f,0,.95f);
                    break;
                case Rune.Bud:case Rune.Feast:
                    Blue(0,-.84f,0,.23f);Gold(0,-.45f,-.6f,-.12f,-.82f,.51f,-.17f,.18f,0,-.27f);
                    Gold(0,.08f,.22f,.62f,.81f,.84f,.67f,.22f,0,-.07f);break;
                case Rune.Gate:case Rune.Return:
                    Gold(-.68f,-.78f,-.68f,.84f,.49f,.84f,.49f,.49f);Gold(.49f,-.49f,.49f,-.78f,-.67f,-.78f);
                    Blue(1,0,-.3f,0);Blue(.06f,-.35f,-.3f,0,.06f,.35f);break;
                case Rune.Tool:case Rune.Arrow:
                    Gold(-.68f,-.68f,.71f,.72f);Blue(.11f,.58f,.77f,.79f,.64f,.14f);Gold(-.712f,-.15f,-.14f,-.712f);break;
                case Rune.Bow:
                    s.Arc(false,-.13f,0,.823f,0,180);Gold(-.13f,.82f,-.54f,0,-.13f,-.82f);
                    Blue(-.65f,0,1,0);break;
                case Rune.Brake:case Rune.BrakeOut:
                    Gold(-.72f,.66f,-.72f,-.62f,.72f,-.62f,.72f,.66f);
                    if(kind==Rune.Brake)Blue(-.35f,0,.33f,0);else Blue(0,.38f,0,-.38f);break;
                case Rune.Key:
                    s.Arc(true,-.38f,.375f,.408f);Gold(-.066f,.045f,.705f,-.738f);Gold(.43f,-.456f,.767f,-.125f);break;
                case Rune.Flow:
                    Blue(-.83f,.41f,.81f,.41f,.47f,.79f);Gold(.83f,-.41f,-.81f,-.41f,-.47f,-.79f);break;
                case Rune.Charge:
                    Gold(.16f,.96f,-.59f,-.033f,.01f,-.033f,-.17f,-.96f,.58f,.16f,-.015f,.16f,.16f,.96f);break;
                case Rune.Wind:
                    Blue(-.87f,.23f,.32f,.23f);s.Arc(true,.33f,.523f,.29f,-54,180);
                    Gold(-.61f,-.185f,.12f,-.185f);s.Arc(false,.12f,-.51f,.325f,0,222);break;
                case Rune.Question:
                    s.Arc(false,0,.33f,.45f,-90,155);Gold(.19f,-.08f,0,-.22f,0,-.38f);Blue(0,-.69f,0,-.77f);break;
                case Rune.Chest:
                    Gold(-.81f,.4f,-.81f,-.62f,.81f,-.62f,.81f,.4f,.58f,.62f,-.58f,.62f,-.81f,.4f);
                    Blue(-.78f,.09f,.78f,.09f);Gold(0,.21f,0,-.22f);break;
                case Rune.Left:case Rune.Right:
                    float d=kind==Rune.Left?-1:1;
                    Blue(-.68f*d,-.61f,-.68f*d,.24f,.69f*d,.24f);Gold(.22f*d,.71f,.69f*d,.24f,.22f*d,-.23f);break;
                case Rune.Lamp:
                    Gold(-.38f,.67f,.38f,.67f,.66f,.13f,.38f,-.48f,-.38f,-.48f,-.66f,.13f,-.38f,.67f);
                    Blue(0,.27f,0,-.103f);Gold(0,-.55f,0,-.856f);break;
                case Rune.Star:
                    Gold(0,.86f,0,-.86f);Gold(-.86f,0,.86f,0);s.Arc(true,0,0,.51f);break;
                default:
                    Gold(-.58f,0,0,.77f,.58f,0,0,-.77f,-.58f,0);
                    Blue(0,.13f,0,-.13f);break;
            }
        }
        return s.Bake(kind);
    }

    static readonly string[] forestMarks={
        "归驿","枯枝","芽纹剑","悬梯","叉枝","铃藤","轴藤","复位","绞盘","锻造","树洞",
        "洞口","旧图","下梯","上梯","枝蔓","裂墙","门闩","圣泉","鹿门","种床","种床","种床","森灯"};
    static readonly string[] basics={"","归驿","手记","回声","机关","锻造","圣泉","挑战","界灯","归驿",
        "一","二","三","纸鸟","入口","复位","锻台"};
    static readonly string[][] ways={
        new[]{"挡板","回风环","风印","迎风","回风"},
        new[]{"水位","潮汐杖","西井","棘爪","门栓"},
        new[]{"取销","冷却","铸壳","近挡","远挡","发车","制动","空柱"},
        new[]{"照影弓","镜门","西窗","中窗","东窗","画轴","窗闩","破杯"},
        new[]{"雷索枪","甲","乙","丙","地桩","合闸"},
        new[]{"森","风","潮","炉","镜","雷","初火","驻环","断索","展帆","冰锁","放水","破壳","影箭","接地","","桥锁","","","","挂灯","","解缆","解缆","靠岸"}};
    static readonly string[][] secrets={
        new[]{"风隙","短","中","长"},new[]{"水口","灌满","大→小","排空","小→大"},
        new[]{"煤灰","I","II","III","IV"},new[]{"残镜","I","II","III","IV"},
        new[]{"星轨","外环","中环","内环"},new[]{"旧帆","左转","前进","右转"}};
    static string Short(int id,string original)
    {
        if(id==99)return "返回";
        if(id>=22 && id<=45)return forestMarks[id-22];
        if(id<201 || id>=800)return original;
        int c=id/100-2,k=id%100;
        if(k==4)return new[]{"吊网","水阀","冷却槽","镜面","雷柱","投火"}[c];
        if(k<=16)return basics[k];
        if(k==57)return "纸鸟";
        if(k==58)return "船印";
        if(k==59)return "复位";
        if(k>=50 && k-50<secrets[c].Length)return secrets[c][k-50];
        if(k>=20 && k-20<ways[c].Length && ways[c][k-20]!="")return ways[c][k-20];
        if(original.Length<=4)return original;
        throw new InvalidOperationException("Unhandled hardware "+id+" "+original);
    }
    static Rune Inscription(int id)
    {
        if(id==800 || id==801)return Rune.Return;
        if(id>=830 && id<=835)return Rune.Ring;
        if(id>=840 && id<=846)return Rune.Chest;
        if(id>=850 && id<=854)return Rune.Star;
        if(id==855)return Rune.Lamp;
        if(id>=860 && id<=863)return Rune.Tool;
        if(id==865)return Rune.Gate;
        int k=id<100?id+100:id%100;
        if(k==1||k==9||k==14||id==22||id==99)return Rune.Return;
        if(k==5 || k==16 || id==31)return Rune.Forge;
        if(k==7 || id==39 || id==41 || id==32 || id==33)return Rune.Gate;
        if(k==6 || id==40 || id==351)return Rune.Raise;
        if(k==8 || id==45 || id==726 || id==740)return Rune.Lamp;
        if(k==13 || k==57)return Rune.Question;
        if(k==15 || k==59 || id==29)return Rune.Turn;
        if(k==58 || k==2 || id==34)return Rune.Chest;
        if(k==10 || k==11 || k==12)return Rune.Star;
        if(k==3 || k==50 || id==38)return Rune.Gem;
        if(id==35 || id==204)return Rune.Down;
        if(id==36||id==752)return Rune.Up;
        if(id==320)return Rune.Raise;
        if(id==353 || id==731)return Rune.Drain;
        if(id==352 || id==354 || id==425 || id==525)return Rune.Flow;
        if(id==322||id==323||id==421||id==426||id==730)return Rune.Frost;
        if(id==751)return Rune.Left;
        if(id==753)return Rune.Right;
        if(id==623||id==622||id==625||id==621||id==624||id==604)return Rune.Charge;
        if(id>=651&&id<=653||id==222||id==221||id==727)return Rune.Ring;
        if(id==30||id==520||id==521||id==504)return id==30?Rune.Gear:id==520?Rune.Bow:Rune.Mirror;
        if(id==422||id==732)return Rune.Gavel;
        if(id==324||id==420||id==526||id==736)return Rune.Key;
        if(id==423||id==220)return Rune.Brake;
        if(id==424)return Rune.BrakeOut;
        if(id==223||id==224||id==729)return Rune.Wind;
        if(id==427 || id>=251&&id<=253)return Rune.Volume;
        if(id>=551&&id<=554)return Rune.Feast;
        if(id>=522&&id<=524||id==527||id==733)return Rune.Arrow;
        if(id==24||id==321||id==620||id==728||id==734)return Rune.Tool;
        if(id>=23&&id<=28||id==37||id>=42&&id<=44)return Rune.Bud;
        return Rune.Pin;
    }
    // A clue with no click target (e.g. the bells above the water staff).
    static readonly List<Transform> stillMarks=new List<Transform>();
    static readonly List<string> stillWords=new List<string>();
    static readonly List<int> stillRegions=new List<int>();
    public static void TraceAt(Transform owner,Vector3 point,int shore,string word)
    {
        var t=Node("风记 "+word,owner);
        t.position=point;
        stillMarks.Add(t);stillWords.Add(word);stillRegions.Add(shore);
    }
    static void EngraveAll(Quest q)
    {
        var runes=new Dictionary<Rune,Mesh>();
        Mesh Draw(Rune r)
        {
            if(!runes.TryGetValue(r,out var m))runes[r]=m=Engrave(r);
            return m;
        }
        List<Transform> points=new List<Transform>();
        List<int> link=new List<int>();
        List<float> lift=new List<float>();
        List<string> captions=new List<string>();
        List<Mesh> images=new List<Mesh>();
        q.wispGroup=new int[10];
        for(int area=1;area<=8;area++)
        {
            q.wispGroup[area]=points.Count;
            for(int i=0;i<hits.Count;i++)
            {
                int id=keys[i];
                bool match=area==1?(id>=22 && id<=45 || id==99):id/100==area;
                if(!match)continue;
                var col=(BoxCollider)hits[i];
                points.Add(col.transform);link.Add(i);captions.Add(labels[i]);
                float height=Mathf.Clamp(col.size.y*.5f+.28f,.28f,1.24f);
                if(id==320)height=1.37f;
                if(id==35)height=.39f;
                if(id%100==7 || id==41)height=.62f;
                if(id%100==8 || id==45)height=1.7f;
                lift.Add(height);
                images.Add(Draw(Inscription(id)));
            }
            for(int j=0;j<stillMarks.Count;j++)
            {
                if(stillRegions[j]!=area)continue;
                string text=stillWords[j];
                points.Add(stillMarks[j]);link.Add(-1);captions.Add(text);lift.Add(0);
                images.Add(Draw(text=="+2"?Rune.Raise:text=="-1"?Rune.Drain:text=="3"||text=="5"?Rune.Volume:Rune.Star));
            }
        }
        q.wispGroup[9]=points.Count;
        q.wispDrain=Draw(Rune.Drain);
        q.wispPlace=points.ToArray();q.wispLink=link.ToArray();
        q.wispLift=lift.ToArray();q.wispIcon=images.ToArray();q.wispName=captions.ToArray();
        q.wisps=new MeshFilter[4];q.whispers=new TextMeshProUGUI[4];
        var host=Node("风记 · 近处机关");
        for(int i=0;i<4;i++)
        {
            var t=Node("风记 "+i,host);
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=glow;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            q.wisps[i]=t.gameObject.AddComponent<MeshFilter>();
            var sheet=Sheet(t,"无框题字",620,80,.0026f,false);sheet.localPosition=new Vector3(0,-.238f,-.012f);
            var label=Words(sheet,"",0,0,620,80,51,"FFF3CE",false);
            q.whispers[i]=label;
            t.gameObject.SetActive(false);
        }
        Debug.Log("WISP BUILT anchors="+link.Count+" signs="+stillWords.Count+" sharedIcons="+runes.Count);
    }
}
