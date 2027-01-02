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
    static void Nimbuses(Chisel g,string key)
    {
        if(key=="B5")
        {
            g.Original((v,col,uv)=>col!=0xeeb454);
            V radial(float t)=>Clock(-74-203*t);
            g.Sweep(Gold,10,42,t=>radial(t)*(.912f-.139f*Bulge(t)),t=>.142f*Bulge(t),
                Z,.49f,t=>Mix(Champ,Gold,Bulge(t)));
            g.Sweep(Champ,5,40,t=>radial(t)*.912f,t=>.012f*Bulge(t),Z);
        }
        if(key!="B7")return;
        g.Clear();
        g.Hoop(Gold,O,Z,1.398f,.025f,64,6);
        g.Hoop(Sun,O,Z,1.583f,.012f,64,5);
        int[] seals={Glow,Sun,Frost,Fire,0x1ff93db,Opal,Pearl};
        for(int k=0;k<7;k++)
        {
            V dir=Clock(360*k/7f);
            V at=dir*1.538f;
            g.Vane(Copper,dir*1.178f,at,dir*1.908f,.182f,.105f,Z,-1,9,8,Champ);
            g.Vane(seals[k],dir*1.318f+Z*.084f,at+Z*.134f,dir*1.786f+Z*.079f,.104f,.047f,Z,-1,8,8,Pearl);
            g.Vane(Bronze,dir*1.301f-Z*.078f,at-Z*.142f,dir*1.823f-Z*.071f,.12f,.046f,-Z,-1,7,6,Champ);
            g.Bead(seals[k],at-Z*.165f,.066f,7);
        }
    }
}
