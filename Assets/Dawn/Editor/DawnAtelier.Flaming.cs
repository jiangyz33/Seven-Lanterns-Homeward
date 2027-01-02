using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

internal static partial class DawnAtelier
{
    const string WeatherGroup="天候 · 灯影";
    const string BattleGroup="兵器 · 余焰";
    static readonly Dictionary<string,Material> effects=new Dictionary<string,Material>();
    static readonly string[] families={"剑卫","御风","潮汐","重锤","照影","雷枪","守灯","弹反"};
    static Color H(int rgb,float a=1)=>Dye(rgb,a);
    static ParticleSystem.MinMaxCurve Range(float a,float b)=>new ParticleSystem.MinMaxCurve(a,b);
    static ParticleSystem.MinMaxCurve Life(params float[] knots)
    {
        var curve=new AnimationCurve();
        for(int i=0;i<knots.Length;i+=2)curve.AddKey(new Keyframe(knots[i],knots[i+1]));
        return new ParticleSystem.MinMaxCurve(1,curve);
    }
    static Material Effect(string icon,float gain=1,float solid=0,bool hot=false)
    {
        bool halo=icon=="halo";
        int e=Mathf.RoundToInt(gain*100),s=Mathf.RoundToInt(solid*100);
        string id="FX_"+icon+"_"+e+"_"+s+(hot?"_fire":"");
        if(effects.TryGetValue(id,out var old))return old;
        string path=Generated+id+".mat";
        var shader=Shader.Find("Dawn/Embers");
        if(!shader)throw new InvalidDataException("Dawn/Embers");
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        bool create=!m;
        if(create)m=new Material(shader){name=id};
        m.shader=shader;
        if(!halo)
        {
            bool leaf=icon.StartsWith("leaf",StringComparison.Ordinal);
            m.mainTexture=Look(leaf?"Painting/Leaves.png":"Sparks/"+icon+".png");
            if(leaf)
            {
                int k=icon[4]-'0';
                m.mainTextureScale=new Vector2(.493f,.486f);
                m.mainTextureOffset=new Vector2((k%2==0?.002f:.504f),k<2?.506f:.008f);
            }
        }
        m.SetFloat("_Tint",gain);m.SetFloat("_Solid",solid);
        m.SetVector("_Soft",new Vector4(halo?.44f:.205f,halo?1.11f:solid>.82f?.86f:.543f,0,0));
        m.SetFloat("_Warm",hot?1:0);m.SetFloat("_Halo",halo?1:0);
        if(create)AssetDatabase.CreateAsset(m,path);
        else EditorUtility.SetDirty(m);
        effects.Add(id,m);
        return m;
    }
    static int salt;
    static ParticleSystem Emitter(Transform t,string name,Vector3 p,Material material,int count,float life,
        float width,int tint,int hue,float opacity,float spin,bool repeat,bool upright=false)
    {
        var g=Child(t,name);g.localPosition=p;
        var sys=g.gameObject.AddComponent<ParticleSystem>();
        sys.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        sys.useAutoRandomSeed=false;sys.randomSeed=(uint)(++salt*491+137);
        var main=sys.main;
        main.duration=repeat?Mathf.Max(2,life):1;
        main.startLifetime=Range(life*.78f,life);
        main.loop=repeat;main.playOnAwake=repeat;main.prewarm=repeat;
        main.maxParticles=count;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.scalingMode=ParticleSystemScalingMode.Shape;
        main.cullingMode=repeat?ParticleSystemCullingMode.Pause:ParticleSystemCullingMode.Automatic;
        main.startSpeed=0;
        main.startSize=Range(width*.58f,width);
        if(!upright)main.startRotation=Range(-3.1416f,3.1416f);
        else main.startRotation=Range(-.32f,.32f);
        main.startColor=new ParticleSystem.MinMaxGradient(H(tint,opacity),H(hue,opacity));
        var shape=sys.shape;shape.enabled=false;
        var em=sys.emission;em.rateOverTime=repeat?count/life:0;
        em.rateOverDistance=0;em.enabled=repeat;
        var spinning=sys.rotationOverLifetime;spinning.enabled=spin>0;
        if(spin>0)spinning.z=Range(-spin,spin);
        var size=sys.sizeOverLifetime;size.enabled=true;
        size.size=repeat?Life(0,.07f,.21f,.9f,.57f,1,1,.08f):Life(0,.29f,.08f,1,.36f,.82f,1,0);
        var fade=sys.colorOverLifetime;fade.enabled=true;
        var ramp=new Gradient();
        ramp.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(repeat?0:.76f,0),new GradientAlphaKey(1,repeat?.14f:.067f),
                  new GradientAlphaKey(.87f,repeat?.7f:.42f),new GradientAlphaKey(0,1)});
        fade.color=new ParticleSystem.MinMaxGradient(ramp);
        var r=sys.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=material;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        r.renderMode=ParticleSystemRenderMode.Billboard;r.alignment=ParticleSystemRenderSpace.View;
        r.maxParticleSize=repeat?.34f:.25f;
        r.minParticleSize=0;
        r.allowRoll=false;
        r.sortMode=ParticleSystemSortMode.Distance;
        return sys;
    }
    static ParticleSystem Wind(Transform t,string label,string icon,Vector3 pos,Vector3 bounds,Vector3 velocity,
        int count,float life,float width,int colour,int hue,float a,float opacity=0,float spin=1.5f,bool heat=false)
    {
        var mat=Effect(icon,heat?1.22f:1,opacity,heat);
        var ps=Emitter(t,label,pos,mat,count,life,width,colour,hue,a,spin,true,heat);
        var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=bounds;
        var drift=ps.velocityOverLifetime;drift.enabled=true;drift.space=ParticleSystemSimulationSpace.World;
        bool organic=icon.StartsWith("leaf",StringComparison.Ordinal);
        float d=organic?.321f:heat?.085f:.203f;
        drift.x=Range(velocity.x-d,velocity.x+d);
        drift.y=velocity.y>0?Range(velocity.y*.77f,velocity.y*1.14f):Range(velocity.y*1.14f,velocity.y*.77f);
        drift.z=Range(velocity.z-d,velocity.z+d);
        if(organic)
        {
            var rotation=ps.rotationOverLifetime;
            rotation.separateAxes=true;
            rotation.x=Range(-1.21f,1.43f);rotation.y=Range(-1.61f,1.2f);
            // All axes of Unity's orbital module must use the same curve mode.
            drift.orbitalX=Range(-.002f,.002f);
            drift.orbitalY=Range(-.048f,.057f);
            drift.orbitalZ=Range(-.002f,.002f);
            // Keep the leaf spin in its own simulation. The headset must not rotate the quad.
        }
        return ps;
    }
    static void Hearth(Transform t,Vector3 p,float k)
    {
        var core=Wind(t,"炉心","muzzle_02",p+Up*(.19f*k),P(.94f,.138f,.86f)*k,Up*.678f,18,.997f,1.43f*k,0xffffff,0xffffff,.883f,.71f,.68f,true);
        var s=core.sizeOverLifetime;s.size=Life(0,.37f,.29f,.91f,.56f,1,1,0);
        Wind(t,"翻焰","flame_03",p+Up*.216f,P(.77f,.165f,.79f)*k,Up*.602f,11,1.111f,1.713f*k,0xff881b,0xffc532,.611f,.27f,1.45f);
        Wind(t,"迸星","trace_01",p+Up*.18f,P(.942f,.176f,.902f)*k,Up*1.11f,51,1.627f,.216f*k,0xff590d,0xffdf63,.932f,0,.517f);
        var smoke=Wind(t,"青烟","smoke_05",p+Up*(.647f*k),P(.88f,.158f,.671f)*k,P(-.185f,.614f,.066f),8,1.86f,1.664f*k,0x533c35,0x857361,.213f,.98f,.43f);
        var size=smoke.sizeOverLifetime;size.size=Life(0,.21f,.6f,.84f,1,1.15f);
    }
    static ParticleSystem Shot(Transform t,string name,string icon,float life,float width,float speed,int count,
        int tint,int hue,float a,float solid,float spin,float arc,float gravity,float gain=1)
    {
        var ps=Emitter(t,name,Vector3.zero,Effect(icon,gain,solid),count,life,width,tint,hue,a,spin,false);
        var main=ps.main;main.startSpeed=Range(speed*.41f,speed);main.gravityModifier=gravity;
        var shape=ps.shape;
        shape.enabled=true;
        shape.shapeType=arc>=90?ParticleSystemShapeType.Sphere:ParticleSystemShapeType.Cone;
        shape.angle=Mathf.Clamp(arc,.1f,89);
        shape.radius=speed<.1f?.005f:.079f;
        if(speed>1.42f)
        {
            var drift=ps.velocityOverLifetime;drift.enabled=true;
            drift.speedModifier=Life(0,1,.27f,.69f,1,.14f);
        }
        return ps;
    }
    static Transform Replace(Transform root,string name)
    {
        Transform prior=root.Find(name);
        if(prior)Object.DestroyImmediate(prior.gameObject);
        return Child(root,name);
    }
    static void Lightbrush(Blade b)
    {
        string file=Generated+"Lightbrush.mat";
        var ink=AssetDatabase.LoadAssetAtPath<Material>(file);
        bool fresh=!ink;
        var shader=Shader.Find("Dawn/Lightbrush");
        if(!shader)throw new InvalidDataException("Missing brush shader");
        if(fresh)ink=new Material(shader){name="Lightbrush"};
        else ink.shader=shader;
        ink.SetTexture("_Tuft",Look("Sparks/slash_04.png"));
        ink.SetTexture("_Plume",Look("Sparks/smoke_08.png"));
        if(fresh)AssetDatabase.CreateAsset(ink,file);else EditorUtility.SetDirty(ink);
        foreach(var t in b.arcs.Concat(b.shots).Concat(b.pathsFX.Select(f=>f.transform)).Concat(b.impacts.Select(f=>f.transform))
                    .Concat(new[]{b.attune,b.bloom.transform,b.orbit.transform,b.ripple.transform}))
            t.GetComponent<MeshRenderer>().sharedMaterial=ink;
    }
    static void Arsenal(Blade b)
    {
        Lightbrush(b);
        Lotus(b);
        BindSurges(b);
        var t=Replace(b.transform,BattleGroup);
        b.scatter=new ParticleSystem[8];b.imprint=new ParticleSystem[8];b.kindling=new ParticleSystem[7];
        var hit=new[]{"trace_01","leaf3","circle_04","fire_01","star_04","spark_05","leaf1","trace_01"};
        var halo=new[]{"scratch_01","twirl_01","magic_01","smoke_09","star_08","spark_02","magic_03","star_02"};
        var cast=new[]{"slash_04","twirl_03","magic_05","muzzle_04","flare_01","spark_01","star_01"};
        var pale=new[]{0xeaffed,0xfff9d3,0xb5fcff,0xffcd54,0xffcefe,0xd6fdff,0xffedb9,0xffffc8};
        var deep=new[]{0x47ffd1,0x95ffe4,0x4899ff,0xff591a,0xe36bff,0x7795ff,0xffaf46,0xff8e13};
        var life=new[]{.383f,.762f,.539f,.52f,.508f,.367f,.777f,.469f};
        var widths=new[]{.678f,.367f,.355f,.528f,.489f,.817f,.252f,.665f};
        var speed=new[]{7.41f,5.93f,5.87f,7.13f,6.76f,7.41f,4.77f,4.49f};
        var scale=new[]{1.46f,1.48f,1.71f,1.95f,1.39f,1.65f,1.45f,1.883f};
        for(int i=0;i<8;i++)
        {
            bool petals=i==1||i==6;
            b.scatter[i]=Shot(t,families[i]+" · 溅散",hit[i],life[i],widths[i],speed[i],44,
                petals?0xffffff:deep[i],petals?0xfff1d6:pale[i],.983f,petals?.78f:.053f,petals?5.3f:1.44f,
                i==7?72:94,i==7?.39f:petals?.163f:.104f,1.25f);
            // Let the debris escape sideways from the visible contact
            // plane, so particles don't mostly vanish inside a large body.
            var fan=b.scatter[i].shape;
            fan.shapeType=ParticleSystemShapeType.Circle;
            fan.radius=i==7?.084f:.178f;fan.radiusThickness=.47f;
            fan.randomDirectionAmount=.26f;
            b.imprint[i]=Shot(t,families[i]+" · 印记",halo[i],i==7?.338f:.294f,scale[i],.047f,7,
                deep[i],pale[i],i==3?.72f:.848f,i==3?.426f:0,i==1?8.47f:i==2?3:1,88,0,1.29f);
            var sigil=b.imprint[i].GetComponent<ParticleSystemRenderer>();
            sigil.maxParticleSize=i==7?.275f:.405f;
            var stamp=b.imprint[i].sizeOverLifetime;
            stamp.size=Life(0,.091f,.32f,.94f,.59f,1.16f,1,1.28f);
            if(i<7)
            {
                b.kindling[i]=Shot(t,families[i]+" · 起势",cast[i],.231f,i==0?.732f:.527f,1.123f,12,
                    deep[i],pale[i],.67f,0,2.4f,42,0,1.17f);
            }
        }
        b.motes=new[]{
            Shot(t,"苍光 · 水沫","light_01",.215f,.371f,.521f,32,0x267dff,0x76ffe0,.421f,0,.735f,97,0),
            Shot(t,"暮光 · 火粉","light_02",.241f,.42f,.425f,32,0xff4f0a,0xffb333,.522f,0,.711f,97,0),
            Shot(t,"极光 · 星尘","light_01",.204f,.326f,.49f,32,0x6936ff,0xf58cff,.481f,0,.67f,97,0)
        };
        // One shared set for the whole world. Only the existing, resolved
        // impact events can trigger it, never the warning or the countdown.
        b.aftershock=new[]{
            Shot(t,"苔铃 · 碎叶","leaf0",.692f,.224f,4.33f,48,0xffbc47,0xffffbf,.873f,.817f,4.321f,81,.57f),
            Shot(t,"风峡 · 砂羽","leaf3",.787f,.365f,4.527f,48,0xe49141,0xffeb94,.839f,.75f,4.701f,76,.421f),
            Shot(t,"沉潮 · 浪沫","circle_04",.684f,.353f,4.98f,48,0x00d5ec,0xe9fff6,.89f,.185f,1.126f,77,.143f),
            Shot(t,"赤炉 · 炉渣","trace_05",.576f,.583f,6.94f,48,0xff330d,0xffc339,.963f,.098f,2.236f,70,.54f),
            Shot(t,"镜月 · 花吹雪","leaf1",.812f,.211f,4.44f,48,0xdca2ff,0xffffff,.936f,.817f,5.23f,81,.087f),
            Shot(t,"雷冠 · 游电","spark_07",.294f,.786f,6.23f,48,0xa390ff,0xbbe8ff,.93f,.091f,3.43f,72,.221f),
            Shot(t,"归渡 · 熄灯","star_01",.685f,.357f,4.86f,64,0xff7419,0xffffbb,.96f,.07f,1.2f,78,.28f)
        };
        b.dissolve=Shot(t,"余烬归灯","flame_01",.948f,.611f,1.7f,68,0xff7b1a,0xffec7a,.79f,.34f,1.47f,44,-.073f);
        b.evadeWind=Shot(t,"闪步 · 飞羽","leaf3",.492f,.261f,2.426f,28,0xbff8ff,0xf3ffff,.84f,.69f,4.331f,88,.12f);
        b.guardDust=Shot(t,"格挡 · 金屑","trace_02",.322f,.351f,3.12f,24,0xff8137,0xffe3a2,.94f,.03f,3.61f,76,.36f,1.17f);
        b.wardStars=Shot(t,"守灯 · 入阵","star_06",.993f,.283f,2.13f,49,0xffb647,0xfff8d7,.85f,.15f,.84f,78,-.16f,1.21f);
        b.breakSeal=Shot(t,"夜航 · 破印","spark_03",.487f,.574f,3.11f,32,0xffcb53,0xffffb4,.83f,0,3.14f,96,.188f,1.26f);
    }
    static void Embers(Quest q)
    {
        effects.Clear();salt=101;
        Arsenal(q.blade);
        var sites=new[]{q.camp,q.grove}.Concat(q.v.roots).Concat(q.watch.view.shores.Select(t=>t.transform)).ToArray();
        q.weather=new GameObject[sites.Length];
        for(int i=0;i<sites.Length;i++)
        {
            var t=Replace(sites[i],WeatherGroup);
            q.weather[i]=t.gameObject;
            Atmosphere(t,i);
            Halos(t,i);
        }
        // Connect the old end-of-stage callers to textured particles too.
        for(int n=0;n<8;n++)
        {
            var ps=n==0?q.petals:q.v.showers[n-1];
            var r=ps.GetComponent<ParticleSystemRenderer>();
            string icon=new[]{"leaf0","leaf0","circle_04","fire_01","leaf1","spark_06","leaf0","star_04"}[n];
            bool leaf=icon.StartsWith("leaf",StringComparison.Ordinal);
            r.sharedMaterial=Effect(icon,1,leaf?.85f:0);
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.maxParticleSize=.124f;
            var m=ps.main;m.startSize=Range(.084f,.198f);m.startRotation=Range(-3.14f,3.14f);
            if(leaf)m.startColor=new ParticleSystem.MinMaxGradient(Color.white,H(0xffe7c9));
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=Life(0,.39f,.14f,1,.81f,.84f,1,.08f);
        }
        Debug.Log("WEAVE PARTICLES "+effects.Count+" shared materials, "+sites.Length+" weather switches");
        effects.Clear();
    }
}
