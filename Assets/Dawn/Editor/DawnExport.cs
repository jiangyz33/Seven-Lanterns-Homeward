using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDK3.Editor;

// Local Windows SDK build. No upload or VRChat client is started.
public static class DawnExport
{
    public static void VerifyBundle()
    {
        VerifyFile("Builds/Homeward.vrcw");
    }
    private static void VerifyFile(string path)
    {
        var bundle=AssetBundle.LoadFromFile(Path.GetFullPath(path));
        if(!bundle)throw new InvalidDataException("Unity could not load the Windows world bundle");
        try
        {
            var paths=bundle.GetAllScenePaths();
            if(!bundle.isStreamedSceneAssetBundle || paths.Length!=1 ||
               !string.Equals(Path.GetFileNameWithoutExtension(paths[0]),"Homeward",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unexpected world scenes: "+string.Join(", ",paths));
            Debug.Log("DAWN BUNDLE PASS "+paths[0]);
        }
        finally{bundle.Unload(true);}
    }
    public static async void Run()
    {
        if(!Application.isBatchMode)throw new Exception("Run with -batchmode");
        try
        {
            var scene=EditorSceneManager.OpenScene(Forge.Scene);
            var world=UnityEngine.Object.FindObjectOfType<VRCSceneDescriptor>();
            if(!world.GetComponent<VRC.Core.PipelineManager>())
            {
                world.gameObject.AddComponent<VRC.Core.PipelineManager>();
                if(!EditorSceneManager.SaveScene(scene))throw new Exception("Failed saving PipelineManager");
            }
            var panel=ScriptableObject.CreateInstance<VRCSdkControlPanel>();
            var sdk=new VRCSdkControlPanelWorldBuilder();
            sdk.RegisterBuilder(panel);
            if(!sdk.IsValidBuilder(out string why))throw new Exception(why);
            Debug.Log("DAWN SDK local validation and build");
            string path=await sdk.Build();
            if(!File.Exists(path))throw new Exception("No SDK output");
            VerifyFile(path);
            Directory.CreateDirectory("Builds");
            const string output="Builds/Homeward.vrcw";
            File.Copy(path,output,true);
            Debug.Log("DAWN EXPORT PASS "+output+" bytes "+new FileInfo(output).Length);
            EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogError("DAWN EXPORT STOP "+e);EditorApplication.Exit(1);}
    }
}
