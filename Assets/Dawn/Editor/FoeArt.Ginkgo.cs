using UnityEngine;
using System;
using static UnityEngine.Mathf;

// Drawn for the grove. Render each carving as part of the actual joint it
// belongs to. UV 6..7 is the four-quadrant forest lacquer sheet.
public static partial class FoeArt
{
    sealed partial class Carving
    {
        Vector2 LacquerUV(int slot,Vector2 p)
        {
            // The horizontal seam in this painting is at 585/1254 px from the top.
            return new Vector2((slot%2)*.5f+.008f+.484f*Clamp01(p.x),
                6+(slot<2?.541f+.448f*Clamp01(p.y):.009f+.514f*Clamp01(p.y)));
        }
        public void Leaf(int slot,Vector3 a,Vector3 b,Vector3 c,Vector2 u,Vector2 v,Vector2 w)
        {
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-14f)return;
            Tri(slot==0?Bone:slot==3?Red:Pine,a,b,c);
            Populate(vertices.Count-3);
            weave.Add(LacquerUV(slot,u));weave.Add(LacquerUV(slot,v));weave.Add(LacquerUV(slot,w));
        }
        public void Skin(int slot,int nx,int ny,Func<float,float,Vector3> shape,Func<float,float,Vector2> coords=null)
        {
            Vector2 Map(float u,float v)=>coords==null?new Vector2(u,v):coords(u,v);
            for(int i=0;i<nx;i++)for(int j=0;j<ny;j++)
            {
                float x=(float)i/nx,y=(float)j/ny,s=(float)(i+1)/nx,t=(float)(j+1)/ny;
                var a=shape(x,y);var b=shape(s,y);var c=shape(s,t);var d=shape(x,t);
                Leaf(slot,a,b,c,Map(x,y),Map(s,y),Map(s,t));
                Leaf(slot,a,c,d,Map(x,y),Map(s,t),Map(x,t));
            }
        }
        public void Cane(int color,float start,float end,int n,Func<float,Vector3> curve,int sides=6)
        {
            // Parallel transport a single ring along the centreline. Neighbouring
            // sections use the exact same vertices, even at the tip of a tusk.
            var prev=new Vector3[sides];var ring=new Vector3[sides];
            var axis=Vector3.up;
            float dt=.45f/n;
            for(int j=0;j<=n;j++)
            {
                float t=j/(float)n;
                Vector3 tang=(curve(Min(1,t+dt))-curve(Max(0,t-dt))).normalized;
                Vector3 right=Vector3.Cross(tang,axis);
                if(right.sqrMagnitude<.0001f)right=Vector3.Cross(tang,Vector3.forward);
                right.Normalize();axis=Vector3.Cross(right,tang).normalized;
                var p=curve(t);
                float r=Lerp(start,end,t);
                for(int k=0;k<sides;k++)
                {
                    float a=k*2*PI/sides;
                    ring[k]=p+r*(right*Cos(a)+axis*Sin(a));
                }
                for(int k=0;k<sides;k++)
                {
                    int next=(k+1)%sides;
                    if(j>0)Quad(color,prev[k],ring[k],ring[next],prev[next]);
                    if(j==0 || j==n)Tri(color,p,ring[k],ring[next]);
                }
                var swap=prev;prev=ring;ring=swap;
            }
        }
        // Double-curved, gold-edged, tapered blade with a forged ridge.
        public void BladeLeaf(int color,Vector3 a,Vector3 b,Vector3 curve,float half,float ridge)
        {
            Vector3 v=b-a, side=Vector3.Cross(v.normalized,Vector3.forward).normalized;
            if(side.sqrMagnitude<.5f)side=Vector3.right;
            Vector3 up=Vector3.Cross(side,v.normalized);
            Vector3 At(float t,float s)
            {
                float h=Sin(PI*t);
                float w=half*(.035f+Pow(Max(0,h),.81f)*(1.19f-.53f*t));
                return a+t*v+curve*h+side*s*w+up*(1-Abs(s))*ridge*h;
            }
            for(int j=0;j<8;j++)
            {
                float t=j/8f,e=(j+1)/8f;
                foreach(int sign in new[]{-1,1})
                {
                    float s=.865f*sign;
                    Quad(color,At(t,0),At(t,s),At(e,s),At(e,0));
                    Quad(Gold,At(t,s),At(t,sign),At(e,sign),At(e,s));
                }
            }
        }
        public void Cord(Vector3 attach,float scale)
        {
            Vector3 P(float y)=>attach+Vector3.down*y*scale;
            Bar(Bronze,P(0),P(.093f),.012f*scale);
            Gem(Gold,P(.078f),.04f*scale,.042f*scale,.04f*scale);
            Bar(Red,P(.105f),P(.24f),.025f*scale,.043f*scale,8);
            for(int j=0;j<5;j++)
                Bar(j%2==0?0xe75027:Red,P(.13f)+Polar(72*j,.02f)*scale,
                    P(.281f+.027f*Sin(j*2))+Polar(72*j,.041f)*scale,.012f*scale,.005f*scale,4);
            Bar(Light,P(.11f),P(.125f),.032f*scale);
        }
    }

    // Concave temples and projecting nose bridge. The eye surrounds are two
    // curved ridges on that same surface; no flat card in front of the face.
    static void Visage(GroveFoe f,Carving m,bool heavy)
    {
        var zero=Vector3.zero;
        m.Armour(2,2,Ink,V(0,.045f,-.038f),20,zero,V(0,-.297f,0),V(.22f,-.18f,.21f),
            V(.306f,.025f,.24f),V(.259f,.242f,.196f),V(0,.317f,0));
        float X(float t)=>.074f+.206f*Pow(Max(0,Sin(t*2.91f)),.75f)+.018f*t;
        Vector3 Face(float u,float t)
        {
            float s=2*u-1, a=Abs(s);
            float brow=Exp(-Pow((t-.621f)*17,2))*.018f;
            float muzzle=Exp(-Pow((t-.26f)*6,2))*.104f*Pow(1-a,2);
            float z=.244f+.098f*Sin(PI*t)-.171f*Pow(a,1.86f)+muzzle+brow;
            float y=-.244f+t*.621f+.069f*s*s+Sin(t*PI)*(.053f*a-.025f);
            return V(X(t)*s*(heavy?1.11f:1),y,z);
        }
        m.Skin(0,24,14,Face);
        m.Cane(BrassTone,.012f,.01f,20,t=>Face(t,1));
        for(int j=0;j<24;j++)
        {
            float a=j/24f,b=(j+1)/24f;
            m.Quad(Pine,Face(a,1),Face(b,1),V(.36f*(b-.5f),.296f,-.06f),V(.36f*(a-.5f),.296f,-.06f));
        }
        foreach(int sign in new[]{-1,1})
        {
            float Edge(float v)=>.5f+sign*v*.5f;
            for(int j=0;j<14;j++)
            {
                var a=Face(Edge(1),j/14f);var b=Face(Edge(1),(j+1)/14f);
                var slip=V(-.016f*sign,-.018f,-.121f);
                m.Quad(Bronze,a,b,b+slip,a+slip);
                m.Bar(Gold,a,b,.009f,.009f,4);
            }
            // Offset from face in UV space so eyeliner follows the contour.
            Vector3 Eye(float t,float h,float depth)
            {
                float a=.136f+.79f*t;
                return Face(Edge(a),.446f+.061f*t+.088f*t*t+h*Sin(t*PI)) + Vector3.forward*depth;
            }
            for(int j=0;j<13;j++)
            {
                float a=j/13f,b=(j+1)/13f;
                void Line(int tint,float h,float l,float d)=>m.Quad(tint,Eye(a,h,d),Eye(a,l,d),Eye(b,l,d),Eye(b,h,d));
                Line(Bark,.094f,-.085f,.013f);
                Line(Ink,.072f,-.067f,.018f);
                Line(heavy?Ember:0x1ff9437,.038f,-.026f,.023f);
                Line(Light,.012f,-.005f,.026f);
                Line(Gold,.120f,.091f,.018f);
            }
            m.BladeLeaf(Pine,V(.171f*sign,.203f,.076f),V(.391f*sign,.519f,-.021f),V(sign*.019f,.011f,.08f),.104f,.043f);
            m.BladeLeaf(Red,V(.233f*sign,.284f,.148f),V(.364f*sign,.467f,.033f),V(0,0,.033f),.042f,.015f);
            var root=V(.137f*sign,.303f,.021f);
            Vector3 Bough(float t)=>root+V(sign*(.27f*t+.112f*Sin(t*PI)),t*(heavy?.74f:.487f),-.216f*t*t);
            m.Cane(heavy?Bronze:Bark,.069f,.008f,9,Bough,7);
            m.Cane(Gold,.044f,.004f,5,t=>Bough(.62f+.38f*t)+V(sign*.013f,0,.009f));
            m.Cane(Gold,.037f,.003f,6,t=>Bough(.443f)+V(sign*t*.264f,t*t*.173f+.035f*t,-.04f*t));
            m.Bar(Gold,Bough(.26f),Bough(.332f),.069f,.061f,9);
            m.BladeLeaf(heavy?Moss:Jade,Bough(.34f),Bough(.32f)+V(sign*.298f,.044f,-.105f),V(0,.052f,.023f),.064f,.026f);
            m.Cord(V(.295f*sign,.062f,.107f),sign>0?.88f:1.08f);
            m.BladeLeaf(heavy?Bronze:Pine,V(.236f*sign,.09f,.092f),V(.334f*sign,-.196f,.16f),V(sign*.034f,0,.032f),.078f,.028f);
        }
        m.Gem(Ink,V(0,-.115f,.415f),.048f,.026f,.038f,zero,10);
        m.Point(Ember,V(0,.107f,.36f),.014f,.045f,.02f);
        m.Cane(Bark,.007f,.006f,7,t=>V((t-.5f)*.151f,-.155f-.021f*Sin(t*PI),.325f+.048f*Sin(t*PI)),4);
        if(heavy)
        {
            m.BladeLeaf(Gold,V(0,.306f,.23f),V(0,.742f,.089f),V(0,.043f,.065f),.117f,.054f);
            m.Point(Spirit,V(0,.509f,.265f),.025f,.084f,.035f);
        }
    }
}
