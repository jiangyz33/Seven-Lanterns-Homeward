using System;
using UnityEngine;
using V3 = UnityEngine.Vector3;

// The two descending objects use their original layers. Opaque enamel, brass
// and paper are shaded into Color32 here, without a new shader or runtime mesh.
public static partial class FoeArt
{
    sealed partial class Carving
    {
        int Enamel(V3 p,int rgb)
        {
            vertices.Add(p);
            colors.Add(new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            return vertices.Count-1;
        }

        // Join neighbouring closed sections. Store a single copy of the seam.
        void JoinLoop(int previous,int current,int sides,bool glow)
        {
            var dst=glow?lightTris:baseTris;
            for(int j=0;j<sides;j++)
            {
                int m=(j+1)%sides;
                int a=previous+j,b=previous+m,c=current+m,d=current+j;
                dst.Add(a);dst.Add(b);dst.Add(c);dst.Add(a);dst.Add(c);dst.Add(d);
            }
        }

        static int Tint(int a,int b,float t)
        {
            int x=Mathf.RoundToInt(Mathf.Lerp((a>>16)&255,(b>>16)&255,t));
            int y=Mathf.RoundToInt(Mathf.Lerp((a>>8)&255,(b>>8)&255,t));
            int z=Mathf.RoundToInt(Mathf.Lerp(a&255,b&255,t));
            return (x<<16)|(y<<8)|z;
        }

        // A profile is (radius,height,corner tint amount). Endpoints on the
        // axis have a single shared pole. Rib shading repeats every 30 degrees.
        public void Paper(V3 center,Quaternion pose,int steps,V3[] profile,int[] palette,
                          bool shine,bool folded=false)
        {
            int last=-1;
            bool pole=false;
            float turn=2f*Mathf.PI/steps;
            for(int k=0;k<profile.Length;k++)
            {
                var p=profile[k];
                int start=vertices.Count;
                bool cap=p.x==0;
                for(int j=0;j<(cap?1:steps);j++)
                {
                    float a=j*turn;
                    float scallop=.5f-.5f*Mathf.Cos(12*a);
                    float r=p.x*(folded?1f+.032f*scallop:1f);
                    float l=folded?scallop:.5f+.5f*Mathf.Cos(2*a+.4f);
                    int color=Tint(palette[k],0x592037,p.z*(1-l));
                    Enamel(center+pose*V(Mathf.Sin(a)*r,p.y,Mathf.Cos(a)*r),color);
                }
                if(k!=0)
                {
                    if(pole || cap)
                    {
                        var dst=shine?lightTris:baseTris;
                        for(int j=0;j<steps;j++)
                        {
                            int next=(j+1)%steps;
                            dst.Add(pole?last:start);
                            dst.Add(pole?start+next:last+j);
                            dst.Add(pole?start+j:last+next);
                        }
                    }
                    else JoinLoop(last,start,steps,shine);
                }
                last=start;pole=cap;
            }
        }

        // Sweep a graduated section. Use the XY projection for the tangent frame.
        // The ring can then tilt in depth. Only a closed walk wraps around.
        public void Fillet(Quaternion pose,Func<float,V3> curve,int n,int sides,
                           Func<float,float> r,Func<float,int> paint,float depth,bool loop=false)
        {
            int start=vertices.Count;
            int rows=loop?n:n+1;
            for(int i=0;i<rows;i++)
            {
                float t=i/(float)n;
                V3 p=curve(t);
                V3 tangent=(curve(t+.0005f)-curve(t-.0005f)).normalized;
                V3 outward=V3.Cross(V3.forward,tangent).normalized;
                V3 normal=V3.Cross(tangent,outward);
                float radius=r(t);
                int color=paint(t);
                for(int j=0;j<sides;j++)
                {
                    float a=2*Mathf.PI*j/sides;
                    float bright=Mathf.Abs(Mathf.Sin(a+.32f));
                    V3 v=p+(Mathf.Cos(a)*outward+Mathf.Sin(a)*depth*normal)*radius;
                    int tinted=Tint(0x532033,color,.17f+.83f*bright);
                    Enamel(pose*v,Tint(tinted,0xfff7cb,.36f*Mathf.Pow(bright,11f)));
                }
                if(i!=0)JoinLoop(start+(i-1)*sides,start+i*sides,sides,true);
            }
            if(loop){JoinLoop(start+(rows-1)*sides,start,sides,true);return;}
            int end=start+n*sides;
            for(int j=1;j<sides-1;j++)
            {
                lightTris.Add(start);lightTris.Add(start+j+1);lightTris.Add(start+j);
                lightTris.Add(end);lightTris.Add(end+j);lightTris.Add(end+j+1);
            }
        }

        public void Hoop(Quaternion pose,float radius,float tube,int gold,int points)
        {
            Fillet(pose,t=>V(Mathf.Sin(t*2f*Mathf.PI),Mathf.Cos(t*2f*Mathf.PI),0)*radius,
                   points,6,t=>tube,t=>gold,1,true);
        }

        // Seven fluted spokes and a raised stone on each hour mark.
        public void SunFeather(int j,int gem)
        {
            float turn=j*360f/28f;
            Quaternion face=Quaternion.Euler(0,0,-turn);
            float height=j%4==0?.668f:j%2==0?.397f:.251f;
            float half=j%4==0?.126f:j%2==0?.078f:.05f;
            Fillet(face,t=>V(.029f*Mathf.Sin(t*Mathf.PI),1.428f+2*height*t,0),6,4,
                   t=>.008f+half*Mathf.Sin(Mathf.PI*Mathf.Pow(Mathf.Max(0,t),.72f)),
                   t=>Tint(0xff8c2c,0xfff59c,t),.68f);
            if(j%4!=0)return;
            // The seven jewel hues are shared with the orbiting light stars.
            V3 pin=face*V(0,1.472f,0);
            Gem(0x1ac5722,pin,.142f,.221f,.152f,V(0,0,-turn),8);
            foreach(int side in new[]{-1,1})
                Point(gem,pin+V(0,0,side*.137f),.093f,.147f,.069f,V(0,0,-turn));
            // Stagger the concave and convex blades. From either side the
            // brass petals now enclose a volume around the solar ember.
            float lift=.52f*Mathf.Cos(turn*2*Mathf.Deg2Rad);
            Fillet(face,t=>V(.21f*Mathf.Sin(Mathf.PI*t),.42f+.868f*t,lift*Mathf.Sin(Mathf.PI*t)),
                   12,6,t=>.024f+.069f*Mathf.Sin(Mathf.PI*t),
                   t=>Tint(0xfa5b27,0xffdf76,t),1.3f);
        }

        // Kept separate from Hang so the comparison can be made in memory.
        public Mesh ProofLayer()
        {
            var mesh=new Mesh{name="Foe_蓄势"};
            mesh.SetVertices(vertices);mesh.SetColors(colors);
            int at=0;
            mesh.subMeshCount=(baseTris.Count>0?1:0)+(lightTris.Count>0?1:0);
            if(baseTris.Count!=0)mesh.SetTriangles(baseTris,at++);
            if(lightTris.Count!=0)mesh.SetTriangles(lightTris,at);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
    }

    static partial class Sunset
    {
        public static void OpenSun(Carving sun,int[] seven)
        {
            var flat=Quaternion.identity;
            var body=new[]{
                V(0,-.404f,0),V(.132f,-.379f,.06f),V(.25f,-.319f,.15f),
                V(.343f,-.216f,.25f),V(.402f,-.095f,.27f),V(.412f,0,.21f),
                V(.402f,.095f,.27f),V(.343f,.216f,.25f),V(.25f,.319f,.15f),
                V(.132f,.379f,.06f),V(0,.404f,0)};
            sun.Paper(V3.zero,Quaternion.Euler(90,0,0),32,body,
                new[]{0xfffbea,0xfff5a3,0xffc751,0xff852f,0xf24822,0xb62d25,
                       0xf24822,0xff852f,0xffc751,0xfff5a3,0xfffbea},true);
            sun.Hoop(flat,.456f,.047f,0xff9c21,42);
            sun.Hoop(Quaternion.Euler(23,-52,0),.72f,.022f,0xffad36,42);
            sun.Hoop(Quaternion.Euler(-25,-67,0),.72f,.022f,0xffad36,42);
            sun.Hoop(Quaternion.Euler(55,47,-18),1.077f,.039f,0xffce5e,48);
            sun.Hoop(Quaternion.Euler(-57,42,23),1.077f,.039f,0xffce5e,48);
            sun.Hoop(flat,1.306f,.071f,0xfba931,84);
            sun.Hoop(flat,1.533f,.029f,0xffeca1,84);
            for(int j=0;j<28;j++)sun.SunFeather(j,seven[j/4]);
        }

        public static void SilkLight(Carving lamp)
        {
            const int dark=0x762134,rose=0xd8422e;
            // Flexible folds stay anchored beneath the twelve wire ribs.
            lamp.Paper(V3.zero,Quaternion.identity,48,new[]{
                V(0,-.584f,0),V(.31f,-.576f,.12f),V(.38f,-.522f,.13f),
                V(.465f,-.417f,.29f),V(.524f,-.259f,.28f),V(.551f,-.12f,.14f),
                V(.56f,0,.12f),V(.544f,.152f,.14f),V(.506f,.279f,.26f),
                V(.454f,.4f,.31f),V(.373f,.507f,.19f),V(.328f,.537f,.18f),V(0,.54f,0)},
                new[]{dark,dark,rose,0xff7028,0xffad38,0xffdf78,0xfff19a,0xffdf78,
                       0xffad38,0xff7028,rose,dark,dark},true,true);
            // Circular rims and flared copper cap. The dark lip gives the
            // lantern a visible thickness from the player's low viewpoint.
            lamp.Paper(V3.zero,Quaternion.identity,36,new[]{
                V(0,.508f,0),V(.394f,.52f,0),V(.424f,.57f,0),V(.521f,.565f,0),
                V(.535f,.599f,0),V(.434f,.647f,0),V(.316f,.674f,0),
                V(.234f,.732f,0),V(.152f,.784f,0),V(0,.793f,0)},
                new[]{0x57323a,Gold,0x823632,0x863932,Gold,0x623343,
                       0x243447,0x453341,Gold,0xd87926},false);
            lamp.Paper(V3.zero,Quaternion.identity,36,new[]{
                V(0,-.686f,0),V(.25f,-.668f,0),V(.35f,-.627f,0),V(.401f,-.593f,0),
                V(.409f,-.554f,0),V(.386f,-.534f,0),V(0,-.52f,0)},
                new[]{0xf24a1e,0xff812f,0xa43421,0x672031,0xffbf47,0x9e3e29,0x701e21},true);
            for(int j=0;j<12;j++)
            {
                float a=j*30f;
                Quaternion plane=Quaternion.Euler(0,a,0)*Quaternion.Euler(0,-90,0);
                lamp.Fillet(plane,t=>V(.34f+.231f*Mathf.Sin(Mathf.PI*t),-.556f+1.098f*t,0),
                       10,4,t=>.023f+.009f*Mathf.Abs(2*t-1),t=>0xee992f,1);
                V3 seat=P(a,.576f);
                lamp.Point(0x18f2735,seat,.088f,.169f,.055f,V(0,a,0));
                lamp.Point(j%2==0 ? White : SunGold,P(a,.611f),.054f,.101f,.037f,V(0,a,0));
                if(j%2!=0)continue;
                lamp.Bar(Silk,P(a,.358f,-.562f),P(a,.393f,-.852f),.019f,.016f,5);
                lamp.Gem(Brass,P(a,.393f,-.831f),.058f,.057f,.058f,default,6);
                lamp.Point(SunGold,P(a,.393f,-.945f),.045f,.105f,.045f);
            }
            // The player often sees the underside and handle first.
            for(int i=0;i<6;i++)
            {
                float a=60*i;
                lamp.Point(0x1ffb94b,P(a,.179f,-.67f),.045f,.104f,.021f,V(86,a,0));
                lamp.Point(0x1ffb94b,P(a,.342f,.681f),.028f,.115f,.016f,V(111,a,0));
            }
            lamp.Bar(0x1e99d37,U(-.703f),U(-.665f),.119f,.152f,18);
            lamp.Gem(0x18f3b24,U(-.74f),.099f,.067f,.099f,default,12);
            lamp.Paper(U(-.783f),Quaternion.identity,12,new[]{
                V(0,-.341f,0),V(.076f,-.179f,.21f),V(.104f,-.096f,.27f),V(.064f,-.015f,.31f),V(0,0,0)},
                new[]{0xffb337,0xffeb9c,0xfc6e16,0xcf242a,0x62152e},true,true);
            lamp.Fillet(Quaternion.identity,t=>V(.167f*Mathf.Sin(t*2f*Mathf.PI),.825f+.167f*Mathf.Cos(t*2f*Mathf.PI),0),
                        24,6,t=>.032f,t=>0xffcb58,1,true);
        }
    }

    internal static Mesh FinaleLayer(bool sun)
    {
        var bank=new Carving[7];
        for(int j=0;j<7;j++)bank[j]=new Carving();
        if(sun)Sunset.Sun(bank);else Sunset.Lantern(bank);
        return bank[2].ProofLayer();
    }
}
