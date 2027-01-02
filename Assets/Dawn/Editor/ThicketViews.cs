using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

internal static class ThicketViews
{
    public static void Carve()
    {
        DawnReview.Rebuild();
        Portraits();
        Shore();
    }
    public static void Portraits()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        q.hud.gameObject.SetActive(false);q.camp.gameObject.SetActive(false);q.grove.gameObject.SetActive(true);
        foreach(var f in q.foes)f.rig.SetActive(true);
        DawnAtelier.Settle(q);
        using(var v=new Frame(960,840))
        {
            foreach(int i in new[]{1,2,3,4,5})
            {
                var f=q.foes[i];float scale=i==3?1.42f:1;
                var focus=f.home+Vector3.up*(i==5?.78f:i==2 || i==4?.88f:1.19f*scale);
                var left=i==2 || i==4 || i==5?1.23f:-.94f;
                foreach(int sign in new[]{1,-1})
                {
                    var origin=focus+new Vector3(sign*left,.4f,-(i==5?2.11f:i==2||i==4?1.92f:2.41f))*scale;
                    v.Shoot("Mask"+i+(sign<0?"R":""),origin,focus,sign>0?56:44);
                }
                var meshes=f.rig.GetComponentsInChildren<MeshFilter>(true);
                Debug.Log($"THICKET MASK {i} parts={meshes.Length} tris={meshes.Sum(a=>a.sharedMesh.triangles.Length/3)}");
            }
        }
        Debug.Log("THICKET PORTRAITS READY");
    }
    internal sealed class Frame : IDisposable
    {
        internal readonly Camera cam;
        readonly Texture2D plate;
        readonly RenderTexture rt;
        internal Frame(int w=1280,int h=720)
        {
            cam=new GameObject("Viewfinder").AddComponent<Camera>();cam.enabled=false;
            cam.nearClipPlane=.04f;cam.farClipPlane=185;
            rt=new RenderTexture(w,h,24){antiAliasing=4};cam.targetTexture=rt;
            plate=new Texture2D(w,h,TextureFormat.RGB24,false);
            Directory.CreateDirectory("Docs/Preview");
        }
        internal void Shoot(string name,Vector3 from,Vector3 at,float field=65)
        {
            cam.transform.position=from;cam.transform.LookAt(at);cam.fieldOfView=field;
            Canvas.ForceUpdateCanvases();cam.Render();var old=RenderTexture.active;
            RenderTexture.active=rt;plate.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            plate.Apply();RenderTexture.active=old;
            File.WriteAllBytes("Docs/Preview/"+name+".jpg",plate.EncodeToJPG(94));
        }
        public void Dispose()
        {
            cam.targetTexture=null;rt.Release();
            Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(rt);Object.DestroyImmediate(plate);
        }
    }

    public static void Shore()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        q.camp.gameObject.SetActive(false);q.grove.gameObject.SetActive(false);q.hud.gameObject.SetActive(false);
        q.v.roots[1].gameObject.SetActive(true);DawnAtelier.Settle(q);
        var method=typeof(Quest).GetMethod("Nearby",BindingFlags.NonPublic|BindingFlags.Instance);
        void Place(Vector3 eye,int index)=>method.Invoke(q,new object[]{3,eye,index});
        using(var v=new Frame())
        {
            int i=Array.FindLastIndex(q.codes,a=>a==320);
            var spot=q.targets[i].transform.position;
            var eye=spot+new Vector3(-.98f,.557f,-2.83f);
            for(int j=0;j<2;j++)
            {
                q.state=j==1?1024:0;
                foreach(var wheel in q.v.capstans)wheel.localRotation=Quaternion.Euler(0,0,j==1?-171:0);
                Place(eye,i);v.Shoot(j==1?"WispDown":"WispUp",eye,spot+Vector3.up*.67f,56);
            }
            var point=new Vector3(355.2f,1.84f,17.4f);
            eye=point+new Vector3(.01f,-.22f,-4.47f);
            Place(eye,-1);v.Shoot("WispChime",eye,point+Vector3.up*.45f,55);
        }
        Debug.Log("WISP PLATES READY");
    }
}
