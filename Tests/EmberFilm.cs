// Optional companion to EmberStudy. The baseline assets exist only in the
// capture project. In a normal project neither this file nor its inputs live
// under Assets, so no extra render or readback occurs.
using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static partial class DawnPlay
{
    static partial void FilmRelic(int frame)
    {
        if(step!=101||!rival||!rival.GetProgramVariable<bool>("visible"))return;
        int move=rival.GetProgramVariable<int>("move");
        if(move!=18 && move!=19)return;
        var bank=rival.GetProgramVariable<Transform[]>("finale");
        bool day=move==19;
        int k=day ? 35:27;
        if(!bank[k].gameObject.activeInHierarchy)return;
        string title=day?"Sun":"Lamp";
        Mesh earlier=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Dawn/Editor/Earlier"+title+".asset");
        Assert(earlier && earlier.vertexCount==(day?7704:3264),"Missing baseline "+title);
        int count=day?1:3;
        var filters=new MeshFilter[count];
        for(int i=0;i<count;i++)
            filters[i]=bank[i==0?k:i==1?43:51].GetComponent<MeshFilter>();
        Mesh current=filters[0].sharedMesh;
        Assert(current.vertexCount!=earlier.vertexCount,"Expected revised version of "+title);
        int visible=0;
        foreach(var f in filters)
        {
            Assert(f.sharedMesh==current,"Incorrect lamp instance");
            if(f.gameObject.activeInHierarchy)visible++;
        }
        // A second run can look up from the same tracked eye. Only the
        // recording camera moves. The ClientSim player's aim, guard and head
        // pose are untouched. Reset from the actual pose on the next frame.
        int viewed=0;
        if(!day && File.Exists("Logs/DawnLookUp.txt"))
        {
            var cam=stageCamera.transform;
            float e1=Vector3.Dot(cam.forward,(filters[1].transform.position-cam.position).normalized);
            float e2=Vector3.Dot(cam.forward,(filters[2].transform.position-cam.position).normalized);
            viewed=e1>=e2?1:2;
            var direction=(filters[viewed].transform.position-cam.position).normalized;
            var wish=Vector3.Slerp(cam.forward,direction,.78f);
            if(Vector3.Cross(wish,Vector3.up).sqrMagnitude>.0005f)
                cam.rotation=Quaternion.LookRotation(wish,Vector3.up);
        }
        string folder=Path.Combine(captureFolder,"Embers");
        Directory.CreateDirectory(folder);
        var rt=RenderTexture.active;
        var image=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
        try
        {
            foreach(var f in filters)f.sharedMesh=earlier;
            stageCamera.Render();
            RenderTexture.active=surface;
            image.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(folder,frame.ToString("D6")+".jpg"),image.EncodeToJPG(93));
        }
        finally
        {
            foreach(var f in filters)f.sharedMesh=current;
            RenderTexture.active=rt;
            UnityEngine.Object.Destroy(image);
        }
        var p=stageCamera.WorldToViewportPoint(filters[viewed].transform.position);
        string csv=Path.Combine(captureFolder,"lights.csv");
        if(!File.Exists(csv))File.WriteAllText(csv,"Frame,Type,Visible,Clock,U,V,Depth,Scale,View\n");
        float beat=rival.GetProgramVariable<float>("elapsed");
        float scale=filters[viewed].transform.lossyScale.x;
        File.AppendAllText(csv,FormattableString.Invariant($"{frame},{title},{visible},{beat:F5},{p.x:F5},{p.y:F5},{p.z:F5},{scale:F6},{viewed}\n"));
    }
}
