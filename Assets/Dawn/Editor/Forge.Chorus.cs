using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static partial class Forge
{
    static void Glades(Quest q)
    {
        var shade=Paint("Grounding","Dawn/Lamp dust");shade.SetFloat("_Shade",1);
        foreach(var foe in q.foes)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Quad);
            g.name="树荫";
            UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(foe.rig.transform,false);
            g.transform.localEulerAngles=new Vector3(90,0,0);
            g.transform.localPosition=Vector3.up*.044f;
            g.transform.localScale=foe.id==6 ? new Vector3(4.5f,5.4f,1) :
                Vector3.one*(foe.id==3?3.05f:1.87f);
            var r=g.GetComponent<Renderer>(); r.sharedMaterial=shade;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var dust=Paint("GildedDust","Dawn/Lamp dust");
        void Drift(Transform p,Vector3 at,Vector3 box,int count,Color c)
        {
            var g=Node("灯尘",p);g.position=at;
            var ps=g.gameObject.AddComponent<ParticleSystem>();ps.Stop();
            var m=ps.main;m.loop=true;m.duration=7;m.prewarm=true;
            m.startLifetime=6;m.startSpeed=0;m.startSize=new ParticleSystem.MinMaxCurve(.048f,.176f);
            m.maxParticles=count;m.startColor=c;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=box;
            var em=ps.emission;em.rateOverTime=count/6f;
            var v=ps.velocityOverLifetime;v.enabled=true;
            v.x=new ParticleSystem.MinMaxCurve(-.09f,.14f);v.y=new ParticleSystem.MinMaxCurve(.065f,.29f);v.z=new ParticleSystem.MinMaxCurve(-.13f,.093f);
            var size=ps.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,0),new Keyframe(.42f,1),new Keyframe(1,0)));
            var billboard=ps.GetComponent<ParticleSystemRenderer>();
            billboard.allowRoll=false;billboard.sharedMaterial=dust;
        }
        Drift(q.camp,new Vector3(0,1.12f,6.17f),new Vector3(1.32f,.5f,1.32f),31,C("FFA64A"));
        Drift(q.camp,new Vector3(0,1,16.6f),new Vector3(4,1.8f,2),44,C("74F9CD"));
        Drift(q.grove,new Vector3(-4,.9f,75),new Vector3(19,2.7f,22),125,C("FFECA1"));
        Drift(q.grove,new Vector3(-.6f,-3.3f,76),new Vector3(6,1.5f,9),34,C("86FFDB"));
        Drift(q.grove,new Vector3(14,.6f,115),new Vector3(17,1.8f,20),84,C("FFD582"));
    }
    // Inharmonic bronze partials, two different echoes, distant boiling water
    // and short phrases built on a pentatonic scale. All clips are baked PCM.
    static void Chorus(Quest q)
    {
        const int rate=22050;
        var audio=Node("屋底的回声");
        q.sounds=new AudioClip[6];
        q.voice=audio.gameObject.AddComponent<AudioSource>(); q.voice.playOnAwake=false;
        q.ambient=Node("岸边乐声",audio).gameObject.AddComponent<AudioSource>(); q.ambient.playOnAwake=false;
        for(int k=0;k<6;k++)
        {
            string path=PathRoot+"River"+k+".wav";
            int total=(int)(new[]{5.5,2.5,1.6,3.5,8.0,32.0}[k]*rate);
            var rng=new System.Random(907*k+77);double noise=0,low=0;
            double[] start={0,.2,.47,.75,1.3,2.1,2.34,3.25};
            double[] pitch={261.63,392,440,523.25,659.25,587.33,392,523.25};
            double[] melody={196,294,330,392,587,523,440,392,294,196,220,294,196,330,294,220};
            using(var w=new BinaryWriter(File.Create(path)))
            {
                w.Write(0x46464952);w.Write(36+total*2);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);
                w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);
                w.Write(0x61746164);w.Write(total*2);
                for(int j=0;j<total;j++){
                    double t=j/(double)rate;
                    double s=0,white=rng.NextDouble()*2-1;
                    noise=noise*.939+white*.061;low=low*.991+.009*white;
                    if(k==0)s=Bell(t,316,1)+Bell(t-1.35,158,.65)*.7+Bell(t-2.72,108,2.1)*.92;
                    if(k==1||k==3||k==4)
                        for(int a=0;a<(k==4?8:3);a++)s+=Bell(t-start[a],pitch[a]*(k==1?1.5:k==3?.67:1),k==4?.95:2.2)*.6;
                    if(k==2)s=Bell(t,174,6)+Bell(t-.154,348,5)*.6+noise*Math.Exp(-3*t);
                    if(k==5){
                        s=low*1.4+noise*.23+white*.032;
                        int n=(int)(t*.5);
                        for(int a=Math.Max(n-2,0);a<=n;a++){
                            double moment=t-2*a;
                            s+=.32*Bell(moment,melody[a],1.45)+.21*Bell(moment-.32,melody[a]*1.5,1.64);
                        }
                        s*=Math.Min(1,Math.Min(t,32-t)*1.25);
                    }
                    w.Write((short)(Math.Min(1,Math.Max(-1,s*.84))*30000*Math.Min(1,(total-j)/900.0)));
                }
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            q.sounds[k]=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        q.ambient.volume=.27f;
        var fl=Node("落叶 · 森灯",q.grove);
        fl.position=new Vector3(14,7.5f,114);
        q.petals=fl.gameObject.AddComponent<ParticleSystem>();
        var ps=q.petals;ps.Stop();
        var main=ps.main;main.playOnAwake=false;main.loop=false;main.duration=10;
        main.startSpeed=.42f;main.startLifetime=6;main.maxParticles=190;
        main.startColor=new ParticleSystem.MinMaxGradient(C("FFE594"),C("E68A34"));
        main.startSize=new ParticleSystem.MinMaxCurve(.05f,.15f);
        main.gravityModifier=.095f;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var rotation=ps.rotationOverLifetime;rotation.enabled=true;rotation.z=1.8f;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(16,2,16);
        var emission=ps.emission;emission.rateOverTime=30;
        var r=ps.GetComponent<ParticleSystemRenderer>();r.allowRoll=false;r.sharedMaterial=glow;
    }
    static double Bell(double t,double hz,double decay)
    {
        if(t<0)return 0;
        double a=Math.PI*2*t*hz;
        return Math.Min(t*230,1)*Math.Exp(-t*decay)*(.484*Math.Sin(a)+.212*Math.Sin(a*2.014)+.09*Math.Sin(a*3.85)+.084*Math.Sin(a*.497));
    }
}
