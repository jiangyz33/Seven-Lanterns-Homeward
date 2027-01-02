using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public static partial class Forge
{
    static Texture2D lacquer,well,astrolabe,desk;
    static Sprite rim;
    static Texture2D Cloth(string label,int w,int h,System.Func<float,float,Color32> paint)
    {
        var t=new Texture2D(w,h,TextureFormat.RGBA32,true,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)pixels[y*w+x]=paint(x+.5f-w*.5f,y+.5f-h*.5f);
        t.SetPixels32(pixels);t.Apply(true,true);
        Asset(t,label);
        return t;
    }
    static Color32 Hue(int col,float light=1,float transparency=1)
    {
        return new Color32((byte)Mathf.Clamp((col>>16)*light,0,255),
            (byte)Mathf.Clamp(((col>>8)&255)*light,0,255),
            (byte)Mathf.Clamp((col&255)*light,0,255),(byte)(255*Mathf.Clamp01(transparency)));
    }
    static float Notch(float x,float y,float w,float h,float cut)
    {
        x=Mathf.Abs(x)-w;y=Mathf.Abs(y)-h;
        return Mathf.Min(-Mathf.Max(x,y),-(x+y+cut)*.707f);
    }
    static void Lacquer()
    {
        // The paper is baked together with the guilloche and corner leafwork,
        // so the ornamentation costs one still quad per surface in a headset.
        desk=Cloth("Horizon",1060,684,(x,y)=>{
            float d=Notch(x,y,529,341,36);
            if(d<0)return default;
            float a=Mathf.Abs(x),b=Mathf.Abs(y);
            bool corner=a>445 && b>254;
            if(d<2 || (d<9 && corner))return Hue(0xFDC477,.78f+.18f*Mathf.Cos(x*.015f)+y*.00043f);
            if(d<8)return Hue(0x0A1925,.85f);
            if(d<10)return Hue(corner?0xFFE495:0x42615F);
            if(corner && (Mathf.Abs(a+b-807)<1.5f || Mathf.Abs(a+b-792)<1.5f && a>487))return Hue(0xD9A761);
            if(a<475 && Mathf.Abs(y+142)<1.0f)return Hue(0x66715B);
            if(a<460 && Mathf.Abs(y-217)<1f)return Hue(0x43625B);
            if(a<479 && Mathf.Abs(y+223)<1f)return Hue(0x425958);
            if(Mathf.Abs(a-480)+Mathf.Abs(y+142)<6)return Hue(0xF5C37B);
            float r=Mathf.Sqrt(x*x+(y-120)*(y-120));
            float angle=Mathf.Atan2(y-120,x);
            float wave=Mathf.Sin(r*.127f+2*Mathf.Sin(7*angle));
            if(a>276 && r>295 && r<570 && wave>.955f && y>-138)return Hue(0x173947,.86f,1f);
            if(a>375 && y<-205)
            {
                float q=Mathf.Repeat(x+17*(Mathf.Floor((y+500)/18)%2),34)-17;
                float p=Mathf.Repeat(y+500,18)+4;
                float v=Mathf.Sqrt(p*p+q*q);
                if(v>15 && v<17 || v<11 && v>9)return Hue(0x215058,.72f,1f);
            }
            return Hue(y<-143?0x13282C:0x102A35,.84f+y*.00042f+.09f*Mathf.Cos(.006f*x),1f);
        });
        lacquer=Cloth("Seal",256,64,(x,y)=>{
            float d=Notch(x,y,127,31,11);
            if(d<0)return default;
            if(d<2)return Hue(y>0?0x92D3D2:0x638F99,.91f);
            if(d<5)return Hue(0x263747);
            if(Mathf.Abs(x)>116 && Mathf.Abs(y)+Mathf.Abs(x-120*Mathf.Sign(x))<4)return Hue(0xFFEDAF);
            return Hue(0x477781,.94f+.0035f*y+.07f*Mathf.Cos(x*.027f));
        });
        astrolabe=Cloth("DialShade",1024,1024,(x,y)=>{
            float d=Mathf.Sqrt(x*x+y*y),r=Mathf.Atan2(x,y);
            if(d>500)return default;
            float u=Mathf.Abs(Mathf.Repeat(r+Mathf.PI/8,Mathf.PI/4)-Mathf.PI/8);
            float v=Mathf.PI/8-u;
            float outer=447+Mathf.Cos(r*8)*15;
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(outer+4,502,d));
            float gold=.80f+.17f*Mathf.Cos(r*3f+1.5f)+.09f*Mathf.Cos(r*8f);
            if(Mathf.Abs(d-outer)<1.6f||Mathf.Abs(d-211)<2||Mathf.Abs(d-198)<.8f||
                Mathf.Abs(d-449)<.9f || Mathf.Abs(d-339)<1.3f)return Hue(0xFFD284,gold,fade);
            if(Mathf.Abs(d-400)*.65f+v*d<10 || Mathf.Abs(d-218)*.6f+u*d<7)return Hue(0xFFF1A4,gold);
            if(Mathf.Abs(d-400)*.56f+v*d<16 || d>224 && d<393 && v*d<1.2f||
                d>325 && d<355 && Mathf.Abs(v-.029f)*d<1.4f)return Hue(0xDAAB63,gold);
            if(d>418 && d<430 && Mathf.Abs(Mathf.Sin(128*r))<.36f)return Hue(0xD7A456,.78f,fade);
            if(d<193)
            {
                float flower=150+Mathf.Cos(8*r)*10;
                if(Mathf.Abs(d-flower)<1.3f)return Hue(0x305358);
                if(Mathf.Abs(y-50)<1.2f && Mathf.Abs(x)<116 || Mathf.Abs(y+56)<1.2f && Mathf.Abs(x)<116)return Hue(0xECB668,gold);
                if(Mathf.Abs(x)<3 && Mathf.Abs(y)>123 && Mathf.Abs(y)<150)return Hue(0xF5B85C);
                return Hue(0x102935,.84f+.15f*Mathf.Cos(d*.023f),.98f);
            }
            float wave=Mathf.Sin(.09f*d+3*Mathf.Sin(r*16));
            return Hue(wave>.955f?0x1A4652:0x112D3E,.91f+Mathf.Cos(8*r)*.14f,.966f*fade);
        });
        var edge=Cloth("LanternRim",256,256,(x,y)=>{
            float r=Mathf.Sqrt(x*x+y*y);
            return Hue(0xFFFFFF,1,Mathf.Clamp01(127.5f-r));
        });
        rim=Sprite.Create(edge,new UnityEngine.Rect(0,0,256,256),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        rim.name="金扣";AssetDatabase.AddObjectToAsset(rim,edge);
        well=Cloth("DialTile",256,256,(x,y)=>{
            float r=Mathf.Sqrt(x*x+y*y);
            if(r>127)return default;
            float angle=Mathf.Atan2(x,y);
            if(r>122)return Hue(0x07172B);
            if(Mathf.Abs(r-119)<1.35f)return Hue(0xE1B45F,.78f+.15f*Mathf.Cos(4*angle+.6f));
            if(Mathf.Abs(Mathf.Abs(x)-108)+Mathf.Abs(y)<5)return Hue(0xFFE191);
            if(y<-45 && y>-80)return Hue(0x0A1C29);
            if(Mathf.Abs(y+45)<1.4f && Mathf.Abs(x)<74)return Hue(0x4C776C);
            return Hue(0x255364,.56f+.57f*Mathf.Clamp01(1-r/122)+y*.0012f);
        });
    }
    static RawImage ClothOn(Transform p,Texture2D t,float x,float y,float w,float h,string hex="FFFFFF")
    {
        var pic=Rect("金线",p,x,y,w,h).gameObject.AddComponent<RawImage>();
        pic.material=enamel;pic.raycastTarget=false;pic.color=C(hex);pic.texture=t;return pic;
    }
    static void Tile(Transform p,float x,float y,float w,float h,int type=0)
    {
        ClothOn(p,lacquer,x,y,w,h,type==2?"F9935D":type==1?"B0F7D6":"72A5AD");
    }
    public static void DialBack(Transform p)=>ClothOn(p,astrolabe,0,0,1024,1024);
    public static Image Slot(Transform p)
    {
        var a=Band(p,0,0,226,226,"FFE09B").GetComponent<Image>();
        a.sprite=rim;
        ClothOn(p,well,0,0,216,216);
        return a;
    }
    static void Ribbon(Quest q,Transform hud,Transform row)
    {
        var b=q.book;
        b.values=new TextMeshProUGUI[6];b.stones=new RawImage[6];
        int[] x={-434,-187,23,208,341,475};
        int[] id={8,9,10,11,12,0};
        for(int i=0;i<6;i++)
        {
            var offset=i==0?85:i<3?60:39;
            b.stones[i]=Jade(row,id[i],x[i]-offset,-574,i==5?76:56);
            b.values[i]=Words(row,"",x[i]+32,-575,i==0?156:98,55,i==5?26:34,"FFF7D4");
        }
        var knot=Rect("连击",hud,0,450,420,68);
        b.comboHud=knot.gameObject;
        Band(knot,0,0,406,66,"081D29DD",true);
        b.portrait=Jade(knot,0,-134,0,68);
        b.streak=Words(knot,"",-32,0,177,60,29,"FFEDAD");
        b.pearls=new Image[5];
        for(int j=0;j<5;j++)
        {
            var a=Band(knot,59+j*23,0,15,15,"FFD657");a.localRotation=Quaternion.Euler(0,0,45);
            b.pearls[j]=a.GetComponent<Image>();
        }
        var win=Rect("一渡 · 战绩",hud,0,313,618,136);
        b.result=win;
        Tile(win,0,0,618,136,1);
        b.laurel=Jade(win,66,-229,0,99);
        b.verdict=Words(win,"",54,25,453,52,37,"FFE6A1");
        b.recap=Words(win,"",54,-23,453,47,27,"D4FFF2");
        win.gameObject.SetActive(false);
        b.comboHud.SetActive(false);
    }
    static void Frontispiece(Quest q,Transform page,Transform menu)
    {
        var b=q.book;
        b.labels=new RawImage[18];b.symbols=new int[9];
        ClothOn(page,desk,0,0,1060,684);
        Tile(page,-352,262,256,59,1);Tile(page,352,262,256,59,2);Tile(page,0,262,416,61);
        Jade(page,13,-170,262,62);
        q.menuTitle=Words(page,"夜 航 帖    /    讨 伐 与 试 炼",32,262,318,61,29,"FFDA8A");
        Tag(menu,49,new Vector3(0,262*.00118f,0),new Vector3(.49f,.071f,.044f),"夜航帖");
        b.labels[16]=Jade(page,14,-445,262,55);
        b.labels[17]=Jade(page,15,260,262,55);
    }
}
