using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal static partial class LanternSculpt
{
    static void TideBell(Chisel g,string slot)
    {
        if(slot=="head")
        {
            g.Clear();
            // Sixteen flutes converge at the stopper. The rolling skirt
            // hangs lower between spokes, like the edge of a real bell.
            V Dome(float t,float a)
            {
                float top=t*PI*.5f;
                float f=Cos(top);
                float flute=Cos(16*a);
                float radius=(1.357f-.047f*flute+.039f*Bulge(t))*f+.089f*t;
                return P(radius*Sin(a),-.001f+1.117f*Sin(top)-.126f*f*f*f+
                    .073f*flute*Pow(1-t,6),radius*Cos(a));
            }
            g.SilkTurn(Jade,0,4,20,14,Dome,null,false,true);
            g.Sweep(Teal,7,80,t=>Dome(0,t*2*PI),t=>.044f,Y,1,null,true);
            g.Sweep(Frost,5,80,t=>Dome(.037f,t*2*PI),t=>.011f,Y,1,null,true);
            g.Turn(Blue,O,48,O,P(0,-.016f),P(.751f,-.291f,.751f),P(1.214f,-.162f,1.214f),
                P(1.341f,.101f,1.341f),P(0,.336f));
            for(int k=0;k<16;k++)
            {
                float a=k*PI/8;
                V dir=Rad(k*22.5f);V rim=Dome(0,a);
                V Rail(float t)=>Dome(t,a)+(dir*(1-t)+Y*t)*.03f;
                g.Sweep(k%2==0?Sea:Silver,7,12,Rail,t=>.047f-.024f*t,dir);
                if(k%2==0)g.Sweep(Frost,5,12,t=>Rail(t)+(dir*(1-t)+Y*t)*.046f,t=>.014f*(1-t),dir);
                var bell=dir*1.361f-Y*.009f;
                g.Egg(k%2==0?Jade:Blue,bell,P(.194f,.216f,.187f),10,6,P(12,22.5f*k));
                g.Leaf(Sea,Glass,bell+Y*.318f,bell-Y*.266f+dir*.184f,.143f,.089f,dir,.304f,9,8);
                g.Leaf(Frost,Pearl,bell+Y*.183f+dir*.215f,bell-Y*.129f+dir*.302f,.045f,.032f,dir,.133f,6);
                V down=bell+dir*.046f-Y*(k%2==0?.304f:.205f);
                g.Bead(Gold,down+Y*.064f,.05f);
                g.Bead(k%2==0?Frost:Opal,down,.054f,7);
                V apex=Y*1.082f;
                g.Vane(Teal,apex+dir*.036f,apex+dir*.209f+Y*.238f,apex+dir*.464f-Y*.063f,
                    .079f,.053f,Y,-1,6,6,k%2==0?Sea:Gold);
            }
            g.Egg(Jade,Y*1.172f,P(.229f,.215f,.229f),16,7);
            g.Hoop(Champ,Y*1.257f,Y,.206f,.032f);
            g.Vane(Frost,Y*1.199f,Y*1.414f,Y*1.655f,.143f,.138f,Z,-1,9,10,Pearl);
            return;
        }
        if(slot=="l"||slot=="r")
        {
            g.Clear();
            for(int k=2;k<15;k++)
            {
                if((k%2==0)!=(slot=="l"))continue;
                float a=22.5f*k;float phase=k*.79f;
                float length=1.339f+.274f*(k%3);
                V AxisOf(float t)
                {
                    float u=t*2*PI;
                    return Rad(a+15*Sin(phase+u)*Bell(t)+9*t,
                        1.206f+.131f*Sin(u*1.11f+phase)+.127f*Bulge(t),-t*length);
                }
                var outwards=Rad(a);
                int tint=k%2==0?Jade:Blue;
                float R(float t)=>.116f-.083f*t+.014f*Sin(t*21+phase);
                int ribbon=g.Count;
                g.Sweep(tint,8,22,AxisOf,R,outwards,.789f,t=>Mix(tint,k%2==0?Sea:Silver,.172f+.463f*t),
                    false,true,true,(t,p)=>1+.109f*Cos(3*p-16*t));
                g.Sweep(k%2==0?Frost:Opal,5,18,t=>AxisOf(t)+Rad(a+96*Sin(4*t+phase),R(t)*.833f),
                    t=>.012f-.006f*t,outwards);
                for(int j=1;j<=2;j++)
                {
                    V p=AxisOf(j*.337f);
                    g.Bead(j==1?Sea:Frost,p+outwards*.048f,.061f,7);
                }
                var end=AxisOf(1);
                g.Vane(k%2==0?Frost:Opal,end+Y*.078f,end-Y*.116f+outwards*.074f,
                    end-Y*.334f-outwards*.089f,.094f,.092f,outwards,-1,8,7,Pearl);
                g.Undulate(ribbon,AxisOf(0),1.93f+.067f*(k%3),k*.96f,length);
            }
            return;
        }
        if(slot=="body")
        {
            g.Clear();
            g.Turn(Blue,O,32,O,P(0,-.543f),P(.453f,-.565f,.453f),P(.591f,-.519f,.591f),
                P(.625f,-.401f,.625f),P(.507f,-.288f,.507f),P(.417f,.088f,.417f),P(.327f,.191f,.327f),P(0,.23f));
            g.Hoop(Gold,-Y*.497f,Y,.588f,.035f,28,6);
            g.Hoop(Frost,-Y*.4f,Y,.617f,.019f,32,6);
            g.Egg(Frost,-Y*.641f,P(.209f,.272f,.209f),14,8);
            for(int j=1;j<12;j++)
            {
                V o=Rad(30*j);
                g.Arch(Teal,o*.329f+Y*.186f,o*.584f-Y*.121f,o*.591f-Y*.476f,.056f,.026f);
            }
            return;
        }
        if(slot=="hem")
        {
            g.Clear();
            for(int j=1;j<8;j++)
            {
                V o=Rad(45*j);
                g.Vane(Blue,o*.57f+Y*.19f,o*1.361f-Y*.097f,o*.992f-Y*.533f,.212f,.108f,o,-1,10,8,Sea,.17f);
            }
        }
    }
}
