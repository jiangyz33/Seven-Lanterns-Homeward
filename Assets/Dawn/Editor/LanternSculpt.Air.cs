using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Wind is authored on the existing rigid parts. There are no extra bones,
// Udon updates or objects to synchronise. UV3.x still holds the baked cavity;
// UV3.y is 1 on rigid vertices. Otherwise its tens digit selects a linear,
// hinged, radial or axial motion and the remainder is radians per second.
// UV4 stores the travel vector (or the hook for a hanging ornament) and phase.
internal static partial class LanternSculpt
{
    sealed partial class Chisel
    {
        Dictionary<int,(float rate,Vector4 flex)> air;
        public void Drift(int first,float rate,Func<V,V> travel,Func<V,float> phase)
        {
            if(first<0||first>=Count||rate<1.5f||rate>=9f)
                throw new InvalidDataException("Invalid motion range "+source.name);
            if(air==null)air=new Dictionary<int,(float rate,Vector4 flex)>();
            for(int i=first;i<Count;i++)
            {
                V d=travel(pos[i]);
                if(d.sqrMagnitude<.0000000001f)continue;
                if(!(d.sqrMagnitude<.0484f))throw new InvalidDataException("Travel "+source.name+" "+d);
                float delay=phase(pos[i]);
                air.Add(i,(rate,new Vector4(d.x,d.y,d.z,delay)));
            }
        }
        // Use a rigid rotation for every vertex in the chain and lamp.
        // The hooked end stays put. Copper ribs and glow share one phase.
        public void Swing(int first,V pivot,float rate,float phase)
        {
            if(first<0||first>=Count||rate<1.5f||rate>=6f)
                throw new InvalidDataException("Invalid pendulum "+source.name);
            if(air==null)air=new Dictionary<int,(float rate,Vector4 flex)>();
            var hook=new Vector4(pivot.x,pivot.y,pivot.z,phase);
            for(int i=first;i<Count;i++)air.Add(i,(10+rate,hook));
        }
        // A small travelling rotation about the radial axis. The root stays
        // attached and the bright vein follows the tentacle at every height.
        public void Undulate(int first,V pivot,float rate,float phase,float length)
        {
            if(air==null)air=new Dictionary<int,(float rate,Vector4 flex)>();
            for(int i=first;i<Count;i++)
            {
                float delay=Clamp01(-pos[i].y/(length+.311f));
                air.Add(i,(20+rate,new Vector4(pivot.x,pivot.y,pivot.z,phase-1.04f*delay)));
            }
        }
        // NightView protects a sphere at the root and a separate tube for
        // the dragon tail. Axial rotation preserves both radii and local Z.
        public void Coil(int first,float rate,Func<V,float> strength,Func<V,float> phase)
        {
            if(air==null)air=new Dictionary<int,(float rate,Vector4 flex)>();
            for(int i=first;i<Count;i++)
            {
                float roll=strength(pos[i]);
                if(roll<.00004f)continue;
                air.Add(i,(30+rate,new Vector4(roll,0,0,phase(pos[i]))));
            }
        }
        void Streams(Mesh m)
        {
            var grain=Patina(pos,normals,faces[0]);
            if(air!=null&&air.Count>0)
            {
                var map=new Vector4[Count];
                foreach(var pair in air)
                {
                    int i=pair.Key;
                    grain[i].y=pair.Value.rate;map[i]=pair.Value.flex;
                }
                m.SetUVs(3,map);
            }
            m.SetUVs(2,grain);
        }
        // Keep the full swept volume inside the bounds used for frustum
        // culling and by the near-eye checks. Mesh vertices stay at rest.
        void Enclose(Mesh m)
        {
            if(air==null||air.Count==0)return;
            Bounds b=m.bounds;
            foreach(var pair in air)
            {
                V p=pos[pair.Key],d=pair.Value.flex;
                bool hinge=pair.Value.rate>=10;
                // sin(theta) never exceeds .115. Include 16-bit attribute
                // quantisation in the bound for the packed build.
                V r=p-d;
                V e=hinge?new V(0,.007f*Abs(r.y)+.116f*Abs(r.z)+.0004f,
                                   .116f*Abs(r.y)+.007f*Abs(r.z)+.0004f)
                         :new V(Abs(d.x),Abs(d.y),Abs(d.z))*1.002f;
                if(pair.Value.rate>=30)
                {
                    float sn=Abs(d.x)*1.002f,cv=1-Sqrt(1-sn*sn);
                    e=new V(Abs(p.x)*cv+Abs(p.y)*sn,Abs(p.x)*sn+Abs(p.y)*cv,0);
                }
                else if(pair.Value.rate>=20)
                {
                    V axis=new V(d.x,0,d.z).normalized;
                    V cross=V.Cross(axis,r),side=r-axis*V.Dot(axis,r);
                    e=new V(Abs(cross.x),Abs(cross.y),Abs(cross.z))*.091f+
                      new V(Abs(side.x),Abs(side.y),Abs(side.z))*.0043f+V.one*.00052f;
                }
                b.Encapsulate(p-e);
                b.Encapsulate(p+e);
            }
            m.bounds=b;
        }
    }

    // Travel is expressed in metres in the mesh's own frame. Anchoring by
    // height keeps adjacent filigree and both sides of the hem together.
    static void Drapery(Chisel g,int first,bool heavy)
    {
        float length=heavy?1.185f:1.124f;
        float Drop(V v)=>Clamp01((-v.y-.03f)/length);
        g.Drift(first,heavy?1.91f:2.34f,v=>{
            float t=Drop(v),x=v.x,z=v.z;
            return t*t*(heavy?.78f:1f)*P(.073f+.024f*z,.019f-.007f*z,.044f*x-.032f);
        },v=>.87f*v.x+.65f*v.z-2.08f*Drop(v));
    }
    static void PlumeFan(Chisel g)
    {
        float Weight(V v)=>Clamp01((-v.z-.256f)/1.58f);
        g.Drift(0,2.77f,v=>P(.018f*v.x,.113f,-.022f)*Pow(Weight(v),1.56f),
            v=>1.14f*v.x-1.91f*Weight(v));
    }
    static void Flame(Chisel g,int first,V p,float side,int j,int chimney)
    {
        float Rise(V v)=>Clamp01((v.y-p.y)/.51f);
        g.Drift(first,5.38f+.63f*j+.97f*chimney,v=>P(.071f*side,.061f,.038f)*Pow(Rise(v),1.44f),
            v=>2.33f*side+1.27f*j+1.91f*chimney-1.82f*Rise(v));
    }
    static void SparkArc(Chisel g,int first,V low,V high,int step)
    {
        float Along(V v)=>Clamp01(V.Dot(v-low,high-low)/(high-low).sqrMagnitude);
        // Lock the junctions, keep a tiny wave in the filament itself.
        g.Drift(first,6.23f+.38f*step,
            v=>P(-.013f,.048f,.021f)*Bulge(Along(v)),v=>step*2.3f-Along(v)*2.09f);
    }
    static void FoxBrush(Chisel g,int first,int strand)
    {
        float Weight(V p)=>Clamp01((p.y+.08f)/(.981f-.107f*Abs(strand)));
        g.Coil(first,2.26f+.113f*strand,v=>.104f*Weight(v),
            v=>.862f*strand-1.96f*Weight(v));
    }
    static void RiverTail(Chisel g)
    {
        float Weight(V v)=>Clamp01((-v.z-.44f)/2.1f);
        g.Coil(0,2.095f,v=>.154f*Weight(v),v=>-2.49f*Weight(v));
    }
}
