using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UdonSharpEditor;
using Object=UnityEngine.Object;
public static partial class Forge
{
    internal static Ramble BasinCast(Quest q,bool lab)
    {
        if(lab)
        {
            lit=AssetDatabase.LoadAssetAtPath<Material>(PathRoot+"Cedar.mat");
            glow=AssetDatabase.LoadAssetAtPath<Material>(PathRoot+"Sunlight.mat");
            RenderSettings.skybox=Object.Instantiate(q.v.dusk);
            DawnLettering.Prepare();
            carvings=new System.Collections.Generic.List<Mesh>();
            hits.Clear();keys.Clear();labels.Clear();DawnAtelier.Begin();
        }
        var lake=Node("闻潮 · Ramble").gameObject.AddUdonSharpComponent<Ramble>();
        lake.q=q;q.ramble=lake;
        Places.Lake(lake,lab);
        DawnAtelier.Breezes(lake,lab);
        if(lab){DawnAtelier.Grow(true);carvings=null;DawnAtelier.GildQuay(lake);LakeLight.Record(lake,true);DawnAtelier.DeltaSky(lake,true);}
        else lake.land.SetActive(false);
        return lake;
    }
}
public static class DeltaViews
{
    public static void Paths()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        if(q.ramble)q.ramble.land.SetActive(false);
        var r=Forge.BasinCast(q,true);
        FloodProof.Check(r.land);
    }
    public static void Studio()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        if(q.ramble){q.ramble.land.SetActive(false);}
        q.camp.gameObject.SetActive(false);q.grove.gameObject.SetActive(false);q.hud.gameObject.SetActive(false);
        var r=Forge.BasinCast(q,true);
        Shoot(r);FloodProof.Check(r.land);
    }
    public static void Live()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        q.camp.gameObject.SetActive(false);q.grove.gameObject.SetActive(false);q.hud.gameObject.SetActive(false);
        q.ramble.land.SetActive(true);
        Shoot(q.ramble);
    }
    internal static void Study(Ramble r)
    {
        var home=r.land.transform.position;
        var shader=Shader.Find("Hidden/Dawn/Value study");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new System.Exception("CLOUDSEA gray study shader");
        var parts=r.land.GetComponentsInChildren<MeshRenderer>();
        var inks=parts.Select(v=>v.sharedMaterial).ToArray();
        var mats=inks.Distinct().ToDictionary(m=>m,m=>{
            var v=new Material(shader);
            if(m.name=="Boughs"){v.SetTexture("_Alpha",m.mainTexture);v.SetFloat("_Leaves",1);}
            v.SetFloat("_Tint",m.name=="Lotus Pool"?.66f:m.name=="Boughs"?.51f:m==Forge.glow?1.32f:.91f);return v;
        });
        bool fx=r.flurry.activeSelf;
        try{
            r.flurry.SetActive(false);
            for(int j=0;j<inks.Length;j++)parts[j].sharedMaterial=mats[inks[j]];
            using(var v=new ThicketViews.Frame())
            {
                v.cam.clearFlags=CameraClearFlags.SolidColor;
                v.cam.backgroundColor=new Color(.898f,.898f,.898f);
                for(int k=0;k<3;k++){
                    var sun=Quaternion.Euler(new[]{23,39,62}[k],-147,0)*Vector3.back;
                    foreach(var material in mats.Values)material.SetVector("_Key",sun);
                    var eye=home+new Vector3(0,Places.Floor(0,-45.21f)+1.67f,-45.21f);
                    v.Shoot("LakeClay"+k,eye,home+new Vector3(0,7,0),56);
                }
            }
        }
        finally{
            r.flurry.SetActive(fx);
            for(int j=0;j<inks.Length;j++)parts[j].sharedMaterial=inks[j];
            foreach(var material in mats.Values)Object.DestroyImmediate(material);
        }
        Debug.Log("CLOUDSEA STUDY PASS light=23/39/62");
    }
    static void Shoot(Ramble r)
    {
        var sky=RenderSettings.skybox;
        var source=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Dawn/Atelier/Painting/CloudSea.png");
        Debug.Log("CLOUDSEA SKY "+sky.name+" tex="+sky.GetTexture("_CloudSea")+" same="+(sky==r.pigments[2])+" loaded="+source);
        if(!source || sky.GetTexture("_CloudSea")!=source)throw new System.Exception("CLOUDSEA sky map missing at runtime");
        var home=r.land.transform.position;
        using(var v=new ThicketViews.Frame(1440,810))
        {
            void See(string id,Vector3 eye,Vector3 point,float fov=63)=>v.Shoot("Lake"+id,home+eye,home+point,fov);
            Vector3 At(float x,float z,float height=1.67f)=>new Vector3(x,Places.Floor(x,z)+height,z);
            try
            {
                See("Door",At(0,-51.56f),new Vector3(0,6,0));
                See("Crew",At(.5f,-54.5f),new Vector3(-7.4f,6,-50),70);
                string deskCaption=r.tables[0].text;r.tables[0].text="◆ 1 · 4/4 ×";
                r.flotilla[0].sharedMesh=r.fires[13];r.clasps[0].SetActive(true);r.burgees[0].SetActive(true);
                See("Table",At(-5.286f,-48.441f,1.81f),new Vector3(-7.08f,6.263f,-47.64f),49);
                r.tables[0].text=deskCaption;
                r.flotilla[0].sharedMesh=r.fires[0];r.clasps[0].SetActive(false);r.burgees[0].SetActive(false);
                See("West",At(-45.83f,2),new Vector3(-9,7,6));
                See("Dawn",At(0,-45.21f),new Vector3(0,7,0),56);
                See("Shore",At(4,-29.91f),new Vector3(-3.57f,5.67f,8),55);
                See("Summit",At(59.88f,13.79f,1.73f),new Vector3(-7.1f,4,0),58);
                See("North",At(-15.78f,57.7f),new Vector3(-10,7,7),62);
                See("Falls",At(-3.14f,40.13f),new Vector3(2.7f,10.5f,55),69);
                See("Behind",At(1.38f,58.65f),new Vector3(-1,9.7f,35),73);
                See("Outlet",At(7,47.75f),new Vector3(1.8f,5.4f,54),62);
                See("Fish",At(2.5f,-26.57f),new Vector3(2,.08f,-23.57f),57);
                See("Carp",At(4.19f,-25.81f,1.382f),new Vector3(3.73f,.048f,-21.91f),39);
                See("East",At(36.32f,13.43f),new Vector3(-9,8,7),60);
                See("Overlook",At(-49,25.5f),new Vector3(-8,7.1f,7),62);
                See("Isle",At(-14.9f,9.3f),new Vector3(-9,7.2f,2),68);
                See("Cache",At(3,57.85f),At(2,60,.78f),52);
                for(int k=0;k<4;k++)
                {
                    var actor=r.actors[k];
                    bool active=actor.gameObject.activeSelf;
                    actor.gameObject.SetActive(true);
                    try
                    {
                        Vector3 aim=actor.position-home+Vector3.up*(k==3?1.52f:k==2?.92f:1.11f);
                        float dist=k==3?4.372f:k==2?3.41f:3.28f;
                        var eye=aim+actor.forward*dist+actor.right*(k==3?-.911f:.753f)+Vector3.up*.492f;
                        See("Hunt"+"ABCD"[k],eye,aim,49);
                    }
                    finally { actor.gameObject.SetActive(active); }
                }
                for(int k=1;k<=2;k++)
                {
                    foreach(var m in r.pigments)m.SetFloat("_Hour",k);
                    See(k==1?"Dusk":"Moon",At(0,-45.21f),new Vector3(0,7,0),56);
                }
                for(int i=0;i<13;i++)
                {
                    var display=r.lanterns[i];
                    float x=i==0?1.31f:((i*11)%13-6)*2.07f;
                    float z=i==0?-40.14f:-36+(i*29)%19;
                    var p=At(x,z,2.1f);
                    display.transform.SetPositionAndRotation(home+p,Quaternion.Euler(0,-x*1.019f,0));
                    var block=new MaterialPropertyBlock();
                    block.SetFloat("_Study",i==0?1.31f:2.467f+(i*13)%14+(i%3)*.64f);
                    block.SetFloat("_Jade",i%5);
                    display.SetPropertyBlock(block);display.gameObject.SetActive(true);
                }
                See("Lights",At(0,-45.21f),new Vector3(0,10,0),54);
                See("Wish",At(1.28f,-43.67f,2.19f),new Vector3(1.63f,Places.Floor(1.31f,-40.14f)+2.79f,-39.07f),39);
            }
            finally
            {
                foreach(var mr in r.lanterns){mr.SetPropertyBlock(null);mr.gameObject.SetActive(false);}
                foreach(var m in r.pigments)m.SetFloat("_Hour",0);
            }
        }
        Study(r);
        var all=r.land.GetComponentsInChildren<MeshFilter>(true).Where(x=>x.sharedMesh).ToArray();
        Debug.Log("CLOUDSEA STUDIO frames=25 meshes="+all.Length+" tris="+all.Sum(x=>x.sharedMesh.GetIndexCount(0)/3));
    }
}
