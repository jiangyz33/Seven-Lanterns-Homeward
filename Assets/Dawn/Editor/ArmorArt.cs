using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Menu-only. The mannequin, helmets and coats are rigid sculptures with the
// same local origin. There are no avatar, pickup, physics or input components.
public static class ArmorArt
{
    static readonly string[] Names={"芦叶盔","赤翎盔","玄岩盔","芦叶甲","赤翎甲","玄岩甲"};
    static readonly Vector3 Centre=new Vector3(-.845f,0,-.05f);
    public static void Build(Quest q,Transform menu)
    {
        var root=new GameObject("照衣架 · 试装").transform;
        root.SetParent(menu,false);
        root.localPosition=Centre;
        q.armorRack=root.gameObject;
        q.armorRack.SetActive(false);
        q.armorPieces=new GameObject[6];
        for(int i=-1;i<6;i++)
        {
            var part=new GameObject(i<0?"金丝楠木 · 衣架":Names[i]).transform;
            part.SetParent(root,false);
            part.localScale=Vector3.one*.001f;
            FoeArt.CarveArmor(part,i);
            var r=part.GetComponent<MeshRenderer>();
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            if(i<0)continue;
            part.gameObject.SetActive(false);
            q.armorPieces[i]=part.gameObject;
        }
    }

    // This also works in the re-opened scene when Forge.lit and Forge.glow
    // have not been populated in the current editor process.
    public static void Verify(Quest q)
    {
        void Check(bool test,string message)
        {
            if(!test)throw new InvalidOperationException("Armor preview · "+message);
        }
        Check(q && q.menu && q.armorRack && q.armorPieces!=null && q.armorPieces.Length==6,"bindings");
        var root=q.armorRack.transform;
        Check(root.parent==q.menu.transform && !q.armorRack.activeSelf && root.localPosition==Centre,
            "hidden at left of menu");
        Check(root.childCount==7 && root.GetComponentsInChildren<Collider>(true).Length==0,"no interaction surfaces");
        var assets=new HashSet<Mesh>();
        var materials=new HashSet<Material>();
        int peak=0;
        for(int j=-1;j<6;j++)
        {
            GameObject item=j<0?root.GetChild(0).gameObject:q.armorPieces[j];
            Check(item && item.transform.parent==root && item.activeSelf==(j<0),"parent and visibility "+j);
            if(j>=0)Check(item.name==Names[j],"garment order "+j);
            var r=item.GetComponent<MeshRenderer>();
            var mesh=item.GetComponent<MeshFilter>().sharedMesh;
            Check(mesh && r && AssetDatabase.Contains(mesh) && assets.Add(mesh),"distinct persisted mesh "+j);
            Check(mesh.vertexCount>150 && mesh.vertexCount<32000 && mesh.vertexCount==mesh.colors32.Length,"vertex colours "+j);
            foreach(var mat in r.sharedMaterials)
            {
                Check(mat && mat.shader.name=="Dawn/Painted Cedar","existing material "+j);
                materials.Add(mat);
            }
            var bounds=mesh.bounds;
            Vector3 lo=Vector3.Scale(bounds.min,item.transform.localScale);
            Vector3 hi=Vector3.Scale(bounds.max,item.transform.localScale);
            Check(lo.x>=-.195f && hi.x<=.195f && lo.y>=-.325f && hi.y<=.325f && hi.z-lo.z>.066f,
                "menu envelope "+item.name+" "+lo+" "+hi);
            if(j>=0 && j<3)Check(lo.y>=.069f && hi.y>.22f,"helmet clearance "+item.name);
            if(j>=3)Check(hi.y<=.089f && lo.y<-.134f,"coat clearance "+item.name);
            peak=Mathf.Max(peak,mesh.vertexCount);
        }
        Check(materials.Count==2,"two shared cedar finishes");
        Debug.Log("[ArmorArt] PASS · mannequin, 6 independent pieces, 2 shared materials, peak "+peak+" vertices");
    }
}

// Reuse the game's authored lathe, cut-metal and enamel geometry helpers.
// Measurements in this workshop are millimetres. Front faces point down -Z.
public static partial class FoeArt
{
    public static void CarveArmor(Transform t,int id)
    {
        var m=new Carving();
        if(id<0)ArmorStand.Base(m);
        else if(id<3)ArmorStand.Helmet(m,id);
        else ArmorStand.Coat(m,id-3);
        m.Hang(t);
    }

    static class ArmorStand
    {
        const int Ground=0x10c2025,Border=0x11d4145,Shade=0x1426966,Deep=0x101a24,
            Wood=0x703822,Reed=0x218c74,Bright=0x169eac1,Green=0x14504a,
            Strip=0x1ffdc8d,Gilt=0x1dd973e,Oxide=0x8d532d,Flax=0xe0b875,
            Wine=0x751f36,Vermilion=0xe3452b,Apricot=0x1ff9948,Down=0xffcc57,
            Stone=0x394962,Iron=0x202637,Metal=0x8294a4,Glacier=0x18beafe,Core=0x1fff0cb;
        static readonly Vector3 Z=Vector3.zero;
        static Vector3 A(float angle,float r,float z=0)
        {
            float k=angle*Mathf.Deg2Rad;
            return V(r*Mathf.Cos(k),r*Mathf.Sin(k),z);
        }
        static void Ellipse(Carving m,int col,float y,float a,float b,float depth,float radius,int n=16)
        {
            var p=V(0,y,b+depth);
            for(int j=1;j<=n;j++){
                float u=j*2*Mathf.PI/n;
                var q=V(a*Mathf.Sin(u),y,depth+b*Mathf.Cos(u));
                m.Bar(col,p,q,radius,radius,4);p=q;
            }
        }
        // Sharp folded leaf or feather. The ridge colour faces the player.
        static void Blade(Carving m,Vector3 a,Vector3 b,float w,float depth,int fill,int edge)
        {
            Vector3 mid=Vector3.Lerp(a,b,.42f);
            Vector3 side=Vector3.Cross(b-a,Vector3.forward).normalized*w;
            Vector3 l=mid-side,r=mid+side;
            Vector3 peak=mid-Vector3.forward*depth,back=mid+Vector3.forward*depth;
            m.Tri(fill,a,l,peak);m.Tri(fill,peak,l,b);
            m.Tri(edge,a,peak,r);m.Tri(edge,b,r,peak);
            m.Tri(edge,a,back,l);m.Tri(edge,back,b,l);
            m.Tri(fill,back,a,r);m.Tri(fill,back,r,b);
        }
        static void Leaf(Carving m,Vector3 a,Vector3 b,float w,int fill,int light)
        {
            Blade(m,a,b,w,6,fill,light);
            Vector3 mid=Vector3.Lerp(a,b,.42f)-Vector3.forward*6;
            m.Bar(Strip,a,mid,1.15f,1,4);m.Bar(Strip,mid,b,1,.16f,4);
        }
        static void Pin(Carving m,Vector3 p,float r,int tone)
        {
            m.Bar(Oxide,p+V(0,0,4),p-V(0,0,2),r*1.16f,r,8);
            m.Bar(Strip,p-V(0,0,2),p-V(0,0,4),r,r*.77f,8);
            m.Point(tone,p-V(0,0,5),r*.7f,r*.85f,4);
        }
        static void Face(Carving m,int col,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            m.Quad(col,a,b,c,d);m.Quad(col,d,c,b,a);
        }
        static void Tablet(Carving m,int col,float w,float h,float bevel,float z)
        {
            var points=new[]{V(-w+bevel,-h,z),V(-w,-h+bevel,z),V(-w,h-bevel,z),V(-w+bevel,h,z),
                V(w-bevel,h,z),V(w,h-bevel,z),V(w,-h+bevel,z),V(w-bevel,-h,z)};
            for(int i=0;i<8;i++)m.Tri(col,V(0,0,z),points[i],points[(i+1)%8]);
        }
        // A shallow relief, two brass hoops and a varnished wooden mask.
        public static void Base(Carving m)
        {
            Tablet(m,Oxide,191,319,26,107);
            Tablet(m,Strip,189,317,25,106);
            Tablet(m,Ground,187,315,25,105);
            Tablet(m,Border,181,309,25,104);
            Tablet(m,Ground,179,307,24,103);
            var halo=V(0,129,97);
            m.Rim(Shade,halo,145,1.3f,44);
            m.Rim(Gilt,halo,137,1.14f,44);
            for(int j=0;j<28;j++)
            {
                float a=j*360f/28;
                Blade(m,halo+A(a,132),halo+A(a,j%4==0?159:146),j%4==0?4.6f:2.2f,1.6f,j%4==0?Gilt:Shade,Strip);
            }
            for(int s=-1;s<=1;s+=2)
            {
                m.Bar(Shade,V(s*158,-243,98),V(s*158,-58,98),1.3f,1.3f,4);
                for(int j=0;j<3;j++)m.Point(j==1?Gilt:Shade,V(s*158,-36+j*14,97),4,7,3);
                Blade(m,V(s*126,-271,99),V(s*167,-240,99),4,2,Oxide,Gilt);
                for(int k=-1;k<=1;k+=2){
                    var p=V(s*158,k*283,97);
                    m.Point(Gilt,p,2,11,2);m.Point(Gilt,p,11,2,2);
                    m.Point(Core,p-V(0,0,2),3.3f,4,2);
                }
            }
            m.Lathe(Wood,Z,16,Z,V(0,-297,0),V(128,-297,73),V(126,-280,74),V(96,-265,61),
                V(62,-263,46),V(31,-253,29),V(25,-209,26),V(77,-181,52),V(0,-171,0));
            Ellipse(m,Gilt,-280,126,74,0,2);
            Ellipse(m,Gold,-262,83,52,0,4);
            Ellipse(m,Strip,-214,31,32,0,3);
            m.Lathe(Deep,Z,16,Z,V(0,-193,0),V(85,-182,55),V(76,-122,48),V(94,-46,56),
                V(116,18,55),V(93,41,43),V(38,65,32),V(0,65,0));
            Ellipse(m,Bronze,-179,86,56,0,4);
            Ellipse(m,Gold,-123,78,51,0,2);
            m.Bar(Wood,V(0,52,0),V(0,137,0),32,26,12);
            Ellipse(m,Gold,73,34,34,0,3);
            m.Lathe(Wood,Z,16,Z,V(0,91,0),V(27,102,32),V(47,124,48),V(53,165,52),
                V(49,193,47),V(32,209,33),V(0,221,0));
            for(int s=-1;s<=1;s+=2){
                m.Bar(Oxide,V(0,47,-32),V(96*s,14,-33),3.4f,2.5f,5);
                m.Bar(Gold,V(13*s,7,-57),V(71*s,28,-44),1.3f,1.3f,4);
                Blade(m,V(5*s,146,-53),V(39*s,152,-39),5,3,Deep,Gold);
                m.Bar(Bronze,V(7*s,130,-49),V(27*s,112,-36),1.2f,.61f,4);
                Pin(m,V(s*82,19,-41),6,Gilt);
            }
            m.Point(Oxide,V(0,139,-49),5,16,7);
            m.Rim(Bronze,V(0,-32,-55),31,2,16);
            Blade(m,V(0,-55,-57),V(0,-8,-57),13,5,Gold,Flax);
            Pin(m,V(0,-28,-62),6,Gilt);
        }
        public static void Helmet(Carving m,int style)
        {
            int field=style==0?Green:style==1?Wine:Iron;
            int fill=style==0?Reed:style==1?Vermilion:Stone;
            int light=style==0?Bright:style==1?Apricot:Glacier;
            m.Lathe(field,Z,16,Z,V(0,166,0),V(63,165,63),V(62,187,63),
                V(48,213,48),V(19,227,19),V(0,231,0));
            Ellipse(m,Gilt,166,64,64,0,3);
            for(int i=0;i<12;i++){
                Vector3 d=Quaternion.Euler(0,i*30,0)*Vector3.forward;
                m.Bar(i%3==0?Gold:fill,d*63+V(0,171,0),d*49+V(0,214,0),1.8f,2.3f,5);
                m.Bar(i%3==0?Gold:fill,d*49+V(0,214,0),d*13+V(0,229,0),2,1,5);
            }
            for(int s=-1;s<=1;s+=2){
                m.Lathe(field,V(52*s,132,0),7,Z,V(0,-36,0),V(13,-31,29),V(12,15,36),V(10,43,38),V(0,44,0));
                Blade(m,V(56*s,99,-36),V(46*s,176,-44),14,10,fill,field);
                Pin(m,V(53*s,151,-50),7,light);
                if(style==0){
                    Leaf(m,V(s*51,110,-32),V(s*84,171,-22),15,Green,Reed);
                    Leaf(m,V(s*63,137,-31),V(s*86,163,-31),6,Reed,Bright);
                }
                if(style==1){
                    for(int j=0;j<3;j++)
                        Leaf(m,V(50*s,117+j*16,-39),V((82+j*12)*s,155+j*23,-23),11,Wine,j==1?Apricot:Vermilion);
                    for(int j=0;j<4;j++)
                        Leaf(m,V(s*(9+10*j),171,-64+j*4),V(s*(38+21*j),254-13*j,-29),11+j,Wine,j%2==0?Vermilion:Apricot);
                    Blade(m,V(s*6,168,-68),V(s*51,184,-41),9,7,Down,Gold);
                }
                if(style==2){
                    for(int j=0;j<3;j++){
                        float y=104+j*17;
                        m.Bar(Stone,V(52*s,y,21),V(55*s,y,-47),15,14,6);
                        m.Bar(Gold,V(52*s,y-9,22),V(55*s,y-9,-44),2,2,4);
                        Pin(m,V(55*s,y,-61),4,Glacier);
                    }
                    m.Bar(Stone,V(s*42,184,0),V(s*85,196,-11),29,23,6);
                    m.Bar(Metal,V(s*85,196,-11),V(s*113,231,-16),23,11,6);
                    m.Bar(Stone,V(s*113,231,-16),V(s*106,262,-26),11,.01f,6);
                    m.Bar(Gilt,V(s*74,193,-8),V(s*82,196,-10),26,26,6);
                    Blade(m,V(s*8,166,-65),V(s*68,189,-28),16,13,Metal,Stone);
                    Blade(m,V(s*13,166,-71),V(s*42,173,-57),3,2,Glacier,Core);
                }
            }
            if(style==0)
            {
                m.Lathe(Reed,Z,24,Z,V(0,184,0),V(109,174,99),V(107,180,97),V(50,218,50),V(7,240,7),V(0,241,0));
                Ellipse(m,Gilt,175,109,99,0,3,24);
                Ellipse(m,Green,201,77,74,0,4,24);
                for(int i=0;i<24;i++){
                    var u=Quaternion.Euler(0,i*15,0)*Vector3.forward;
                    m.Bar(i%4==0?Strip:Green,V(0,242,0),V(u.x*109,180,u.z*99),1.3f,1.7f,4);
                }
                Leaf(m,V(-8,181,-104),V(16,256,-21),12,Green,Bright);
                Leaf(m,V(0,229,0),V(52,283,18),11,Reed,Bright);
            }
            if(style==1){
                for(int i=-2;i<=2;i++)
                    Leaf(m,V(i*5,214,0),V(i*25+20,301-Mathf.Abs(i)*17,34),13,
                        i%2==0?Vermilion:Wine,i==0?Down:Apricot);
                m.Bar(Gold,V(0,224,0),V(0,244,0),14,19,8);
                Blade(m,V(0,143,-72),V(0,224,-55),17,13,Vermilion,Down);
            }
            if(style==2){
                Blade(m,V(0,127,-61),V(0,211,-55),13,14,Metal,Stone);
                m.Rim(Gold,V(0,198,-69),21,3,6);
                Blade(m,V(0,183,-72),V(0,215,-72),8,6,Glacier,Core);
            }
            Pin(m,V(0,173,style==0?-102:-76),9,light);
        }

        static void Shoulder(Carving m,int side,int row,int col,int trim)
        {
            float y=17-row*19,x=(141+row*5)*side;
            m.Lathe(col,V(x,y,0),8,Z,V(0,-19,0),V(34,-17,52),V(33,-8,51),V(25,13,41),V(0,17,0));
            EllipseAt(m,x,y-14,trim);
            for(int j=-1;j<=1;j+=2)
                Pin(m,V(x+j*14,y-6,-44),3.2f,trim);
        }
        static void EllipseAt(Carving m,float x,float y,int col)
        {
            Vector3 last=V(x,y,52);
            for(int i=1;i<=8;i++){
                float a=i*Mathf.PI/4;
                Vector3 p=V(x+34*Mathf.Sin(a),y,52*Mathf.Cos(a));
                m.Bar(col,last,p,2,2,4);last=p;
            }
        }
        public static void Coat(Carving m,int style)
        {
            int field=style==0?Green:style==1?Wine:Iron;
            int fill=style==0?Reed:style==1?Vermilion:Stone;
            int light=style==0?Bright:style==1?Apricot:Glacier;
            m.Lathe(field,Z,16,Z,V(0,-192,0),V(106,-185,65),V(88,-125,62),
                V(108,-54,73),V(128,21,71),V(94,58,53),V(42,77,43),V(0,74,0));
            Ellipse(m,Gilt,74,44,43,0,3);
            Ellipse(m,Gilt,-185,106,65,0,3);
            m.Lathe(Oxide,Z,16,Z,V(93,-144,64),V(95,-114,66));
            Ellipse(m,Gold,-142,95,66,0,3);
            Ellipse(m,Gold,-115,95,67,0,3);
            for(int j=-3;j<=3;j++)
            {
                float x=j*24,z=-74+Mathf.Abs(j)*5;
                Blade(m,V(x,-139,z),V(x*1.19f,-224+Mathf.Abs(j)*8,z),16,7,field,fill);
                Pin(m,V(x,-156,z-8),3,Gold);
                Pin(m,V(x,-129,z),4,light);
            }
            Pin(m,V(0,-128,-82),19,light);
            for(int s=-1;s<=1;s+=2){
                m.Bar(fill,V(78*s,15,0),V(139*s,16,0),39,32,9);
                m.Bar(Gold,V(44*s,52,-48),V(104*s,20,-43),5,7,6);
                m.Bar(Strip,V(0,16,-78),V(79*s,54,-47),3.3f,3.3f,4);
                Pin(m,V(s*86,29,-57),10,light);
                if(style==0)
                {
                    for(int j=0;j<5;j++){
                        var p=V(s*(89+j*10),39-j*7,-52+j*6);
                        Leaf(m,p,V(s*(112+j*17),-62+j*14,-43+j*8),13,Green,j%2==0?Reed:Bright);
                    }
                    for(int j=0;j<4;j++){
                        float y=-86+j*26;
                        Leaf(m,V(s*5,y-16,-81),V(s*(77+j*8),y+24,-69),16,Green,Reed);
                        Leaf(m,V(s*23,y,-84),V(s*(61+j*7),y+24,-73),7,Reed,Bright);
                    }
                }
                if(style==1)
                {
                    Shoulder(m,s,0,Wine,Gilt);
                    for(int j=0;j<5;j++)
                    {
                        float x=110+j*18,y=66-j*19;
                        Leaf(m,V(s*88,-14-j*11,-67+j*3),V(s*x,y,-32),16,Wine,j%2==0?Vermilion:Apricot);
                        Leaf(m,V(0,-61-j*11,-78),V(s*(65+j*9),32-j*19,-64),15,Vermilion,j==0?Down:Wine);
                    }
                    Blade(m,V(s*8,22,-84),V(s*44,-63,-87),14,8,Gold,Apricot);
                }
                if(style==2)
                {
                    for(int j=0;j<3;j++)Shoulder(m,s,j,j==1?Iron:Stone,Gilt);
                    for(int j=0;j<4;j++){
                        float y=9-j*30,x=s*(94-j*5);
                        var a=V(0,y,-88);var c=V(x,y+25,-56);
                        Face(m,j%2==0?Stone:Iron,a,c,c-V(0,28,0),a-V(0,28,0));
                        m.Bar(Metal,a,c,2.4f,2.4f,4);
                        Pin(m,V(x*.85f,y+7,-63),4,Gold);
                    }
                    Blade(m,V(104*s,28,-44),V(171*s,45,-38),25,15,Iron,Metal);
                    Blade(m,V(111*s,30,-59),V(159*s,43,-56),5,3,Glacier,Core);
                }
            }
            var em=V(0,-28,-94);
            m.Rim(Gold,em,28,3,style==2?6:16);
            m.Rim(Gilt,em,22,1.6f,style==2?6:16);
            m.Bar(field,em+V(0,0,9),em,27,24,12);
            if(style==0)Leaf(m,em+V(-12,-18,-5),em+V(13,17,-5),10,Reed,Bright);
            if(style==1)Blade(m,em+V(0,-23,-4),em+V(0,21,-4),12,6,Apricot,Core);
            if(style==2)m.Point(Glacier,em-V(0,0,4),13,19,6);
        }
    }
}
