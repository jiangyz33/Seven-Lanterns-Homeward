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
    // Inspect the saved scene after reopening it. A successful compile alone
    // doesn't detect a lost texture, a stale material GUID or an empty emitter.
    internal static void Check(Quest q)
    {
        void Expect(bool ok,string id)
        {
            if(!ok)throw new InvalidDataException("Art audit: "+id);
        }
        var verified=new HashSet<Shader>();
        void Supported(Material m,string where)
        {
            Expect(m && m.shader && !m.shader.name.Contains("InternalErrorShader"),where+" missing shader");
            if(!verified.Add(m.shader))return;
            Expect(!ShaderUtil.ShaderHasError(m.shader),m.shader.name+" compile errors");
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
                Expect(m.shader.isSupported,m.shader.name+" unsupported");
        }
        void TextureOn(Material m,string slot,string path="")
        {
            Expect(m.HasProperty(slot) && m.GetTexture(slot),m.name+" missing "+slot);
            if(path.Length>0)Expect(AssetDatabase.GetAssetPath(m.GetTexture(slot))==Art+path,
                m.name+" has the wrong texture in "+slot);
        }
        void Atlas(Material m,string slot,string id,int depth,TextureFormat format)
        {
            TextureOn(m,slot,id+".asset");
            var map=m.GetTexture(slot) as Texture2DArray;
            Expect(map && map.depth==depth && map.format==format &&
                map.width==512 && map.height==(depth==9?1024:512) && map.mipmapCount>=10,id);
        }
        foreach(var file in new[]{"Cedar","Sunlight"})
        {
            var m=DawnSurfaces.Need<Material>(Forge.PathRoot+file+".mat");
            Supported(m,file);
            Atlas(m,"_Pigment","Pigment",15,TextureFormat.DXT1);
            Atlas(m,"_Relief","Relief",15,TextureFormat.DXT5);
            Atlas(m,"_Courts","Courts",9,TextureFormat.DXT5);
            TextureOn(m,"_Brocade","Painting/Imperial.png");
            TextureOn(m,"_Plumage","Painting/Plumage.png");
            TextureOn(m,"_Crests","Painting/Crests.png");
            TextureOn(m,"_Ginkgo","Painting/Ginkgo.png");
            TextureOn(m,"_GoldFoil","Painting/Goldwork.png");
        }
        foreach(var sky in q.watch.view.nights.Concat(new[]{q.v.dusk,q.v.dawn}))
        {
            Supported(sky,"sky");
            TextureOn(sky,"_HighAir","HighAir.asset");
            var map=sky.GetTexture("_HighAir") as Texture2D;
            Expect(map && map.format==TextureFormat.BC7 && map.width==2048 && map.height==512,"sky atlas");
        }
        var sites=new[]{q.camp,q.grove}.Concat(q.v.roots).Concat(q.watch.view.shores.Select(x=>x.transform)).ToArray();
        Expect(sites.Length==11 && q.weather!=null && q.weather.Length==sites.Length,"weather binding");
        int total=0,peak=0,maxBatches=0,maxTris=0,ambient=0;
        var meshes=new HashSet<Mesh>();
        var photos=new HashSet<string>();
        void Particles(ParticleSystem p,bool repeat)
        {
            var m=p.main;
            var r=p.GetComponent<ParticleSystemRenderer>();
            Expect(r && r.enabled && m.maxParticles>0 && m.maxParticles<=400,p.name+" particle limit");
            Expect(p.gameObject.layer==0 && m.playOnAwake==repeat && m.loop==repeat && p.emission.enabled==repeat,p.name+" emission");
            Expect(m.simulationSpace==ParticleSystemSimulationSpace.World && !p.collision.enabled &&
                   !p.trails.enabled && !p.lights.enabled,p.name+" unexpected modules");
            var v=p.velocityOverLifetime;
            if(v.enabled)Expect(v.orbitalX.mode==v.orbitalY.mode && v.orbitalY.mode==v.orbitalZ.mode,p.name+" orbital curve mode");
            Supported(r.sharedMaterial,p.name);
            Expect(r.sharedMaterial.shader.name=="Dawn/Embers",p.name+" particle shader");
            TextureOn(r.sharedMaterial,"_MainTex");
        }
        for(int i=0;i<sites.Length;i++)
        {
            var site=sites[i];
            var set=site.Find(Group);
            var air=q.weather[i];
            Expect(site && set && set.childCount>0 && air && air.transform.parent==site && air.name==WeatherGroup,
                   "district "+i);
            bool chamber=i>=2 && i<=7;
            var annex=chamber?q.v.coves[i-2].transform.Find(Group):null;
            if(chamber)Expect(annex && annex.childCount>0,"hidden room "+i);
            foreach(var root in chamber?new[]{set,air.transform,annex}:new[]{set,air.transform})
            {
                Expect(!root.GetComponentInChildren<Collider>(true) && !root.GetComponentInChildren<Rigidbody>(true)
                    && !root.GetComponentInChildren<Light>(true) && !root.GetComponentInChildren<Camera>(true),
                    root.name+" must be cosmetic");
            }
            int limit=0;
            var rain=air.GetComponentsInChildren<ParticleSystem>(true);
            foreach(var p in rain){Particles(p,true);limit+=p.main.maxParticles;}
            Expect(rain.Length>0 && limit<=900,site.name+" atmosphere budget");
            ambient+=rain.Length;
            peak=Mathf.Max(peak,limit);
            int triangles=0,batches=0;
            foreach(var f in site.GetComponentsInChildren<MeshFilter>(true))
            {
                bool prop=f.transform.IsChildOf(set)||f.transform.IsChildOf(air.transform)||
                    f.name.StartsWith("Canopy",StringComparison.Ordinal)||f.transform.IsChildOf(q.wheel);
                if(annex && f.transform.IsChildOf(annex))prop=true;
                if(!prop)continue;
                var r=f.GetComponent<MeshRenderer>();
                var mesh=f.sharedMesh;
                Expect(r && mesh && mesh.vertexCount>=3,f.name+" empty exhibit");
                var file=AssetDatabase.GetAssetPath(mesh);
                if(!file.StartsWith(Generated,StringComparison.Ordinal))
                {
                    Expect(f.transform.IsChildOf(q.wheel),f.name+" wrong batch");
                    continue;
                }
                meshes.Add(mesh);
                var mat=r.sharedMaterial;
                Supported(mat,f.name);
                if(!f.transform.IsChildOf(air.transform))
                {
                    Expect(mat.shader.name=="Dawn/Inlaid silk"||mat.shader.name=="Dawn/Lune",f.name+" detached finish");
                    if(mat.shader.name=="Dawn/Lune")TextureOn(mat,"_HighAir","HighAir.asset");
                    TextureOn(mat,"_MainTex");
                    var tex=AssetDatabase.GetAssetPath(mat.mainTexture);
                    if(tex.StartsWith(Art+"Objects/",StringComparison.Ordinal))
                    {
                        photos.Add(mat.name);
                        TextureOn(mat,"_ARM");TextureOn(mat,"_Normal");
                        if(mat.name==Fern)TextureOn(mat,"_Mask");
                    }
                }
                else Expect(mat.shader.name=="Dawn/Embers" && mat.GetFloat("_Halo")>.5f,"halo shader");
                int n=(int)mesh.GetIndexCount(0)/3;
                triangles+=n;batches+=mesh.subMeshCount;
            }
            maxTris=Mathf.Max(maxTris,triangles);maxBatches=Mathf.Max(maxBatches,batches);
            total+=triangles;
            Debug.Log("WEAVE SITE "+i+" dressedTriangles="+triangles+" batches="+batches+" loops="+rain.Length+" capacity="+limit);
        }
        Expect(photos.Count==13,"imported objects");
        Expect(maxTris<=110000 && maxBatches<=22,"per-room art budget");
        var b=q.blade;
        var ward=b.wardRing.GetComponent<MeshFilter>().sharedMesh;
        var lamp=b.wardRing.GetComponent<MeshRenderer>().sharedMaterial;
        Supported(lamp,"lantern ward");
        TextureOn(lamp,"_Lotus","Painting/Lotus.png");
        Expect(lamp.shader.name=="Dawn/Gold lotus" && ward && ward.vertexCount==97 &&
            ward.uv.Length==ward.vertexCount && ward.vertices.Skip(1).All(v=>Mathf.Abs(v.magnitude-1)<.0001f),"ward perimeter");
        foreach(var m in new[]{b.forms[6],b.petals[6]})
            Expect(m.uv.Length==m.vertexCount && m.uv.All(uv=>uv.x< -6f),m.name+" missing ward fade");
        Expect(b.kindling.Length==7 && b.scatter.Length==8 && b.imprint.Length==8 && b.motes.Length==3 && b.aftershock.Length==7,"particle families");
        var pool=b.kindling.Concat(b.scatter).Concat(b.imprint).Concat(b.motes).Concat(b.aftershock)
            .Concat(new[]{b.dissolve,b.guardDust,b.evadeWind,b.wardStars,b.breakSeal}).ToArray();
        Expect(pool.All(p=>p) && pool.Distinct().Count()==pool.Length,"individual emitter references");
        foreach(var p in pool)Particles(p,false);
        foreach(var t in b.arcs.Concat(b.shots))
        {
            var light=t.GetComponent<MeshRenderer>().sharedMaterial;
            Supported(light,t.name);TextureOn(light,"_Tuft");TextureOn(light,"_Plume");
        }
        for(int j=0;j<b.bursts.Length;j++)
        {
            if(j%6>=4)continue;
            var part=b.bursts[j];
            var m=part.GetComponent<MeshRenderer>().sharedMaterial;
            Supported(m,"impact "+j);
            TextureOn(m,"_Echoes","Painting/Echoes.png");
            var shape=part.GetComponent<MeshFilter>().sharedMesh;
            Expect(m.shader.name=="Dawn/Cast rings" && shape && shape.uv.Length==shape.vertexCount &&
                shape.uv.All(uv=>(uv.x<.5f)==(j%2==0) && (uv.y>.55f)==(j%6<2)),part.name+" atlas coordinates");
        }
        foreach(var arc in b.slashForms)
            Expect(arc.uv.Length==arc.vertexCount && arc.uv.Any(v=>v.y>1.5f),arc.name+" stroke coordinates");
        int silk=0;
        foreach(var root in q.v.foes[3].models)
        {
            int n=root.GetComponentsInChildren<MeshFilter>(true)
                .Count(f=>f.sharedMesh && f.sharedMesh.uv.Any(u=>(u.y>=2 && u.y<=3)||(u.y>=4 && u.y<=5)));
            Expect(n>0,root.name+" missing woven layer");silk+=n;
        }
        int systems=q.gameObject.scene.GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<ParticleSystem>(true).Length);
        Debug.Log("WEAVE AUDIT PASS sites="+sites.Length+" photos="+photos.Count+" shaders="+verified.Count+
            " meshes="+meshes.Count+" textileParts="+silk+" triangles="+total+" peakTris="+maxTris+
            " peakBatches="+maxBatches+" ambient="+ambient+" weatherCap="+peak+" bursts="+pool.Length+
            " sceneSystems="+systems);
    }
}
