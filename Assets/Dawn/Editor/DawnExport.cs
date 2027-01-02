using System;
using System.IO;
using System.Linq;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDK3.Editor;

// Local Windows SDK build. No upload or VRChat client is started.
public static class DawnExport
{
    // In batch mode Unity's default async continuations run inside PlayerLoop.
    // The SDK awaits before BuildAssetBundles, which must run outside that loop.
    // Route its continuation through the editor tick on the same main thread.
    sealed class BuildQueue : SynchronizationContext
    {
        readonly ConcurrentQueue<Action> work=new ConcurrentQueue<Action>();
        public override void Post(SendOrPostCallback action,object state)=>work.Enqueue(()=>action(state));
        public void Tick()
        {
            if(work.TryDequeue(out var run))run();
        }
    }
    static async Task<string> BuildInEditor(VRCSdkControlPanelWorldBuilder sdk)
    {
        var previous=SynchronizationContext.Current;
        var pending=new BuildQueue();
        EditorApplication.update+=pending.Tick;
        try
        {
            Task<string> build;
            SynchronizationContext.SetSynchronizationContext(pending);
            try{build=sdk.Build();}
            finally{SynchronizationContext.SetSynchronizationContext(previous);}
            return await build;
        }
        finally{EditorApplication.update-=pending.Tick;}
    }
    public static void VerifyBundle()
    {
        VerifyFile("Builds/Homeward.vrcw");
    }
    public static void InspectDelivery()
    {
        DawnReview.Inspect();
        VerifyBundle();
    }
    // Unity 2022.3.22f1 can log "Result: Failure" while packing even an empty
    // scene. Check the finished AssetBundle report after the SDK has returned.
    static void VerifyReport(string bundlePath, DateTime startedUtc)
    {
        const string path="Library/LastBuild.buildreport";
        if(!File.Exists(path) || File.GetLastWriteTimeUtc(path)<startedUtc)
            throw new InvalidDataException("Missing or stale Unity build report");
        var report=InternalEditorUtility.LoadSerializedFileAndForget(path).OfType<BuildReport>().Single();
        var summary=report.summary;
        var status=$"result={summary.result} target={summary.platform} errors={summary.totalErrors} warnings={summary.totalWarnings}";
        if(summary.result!=BuildResult.Succeeded || summary.totalErrors!=0 ||
           summary.platform!=BuildTarget.StandaloneWindows64)
            throw new InvalidDataException("Unity final build report: "+status);
        // The report total also includes manifests. Match the actual world entry.
        var output=new FileInfo(bundlePath);
        var matches=report.GetFiles().Where(f=>f.role=="AssetBundle" &&
            string.Equals(Path.GetFileName(f.path),output.Name,StringComparison.OrdinalIgnoreCase)).ToArray();
        if(matches.Length!=1 || matches[0].size!=(ulong)output.Length || output.Length==0)
            throw new InvalidDataException("SDK world does not match the final Unity build report");
        // A report may omit per-object details in some AssetBundle pipelines.
        // Whenever present, check that only the baked maps entered the world.
        var groups=report.packedAssets;
        if(groups!=null && groups.Length>0)
        {
            var art=groups.Where(g=>g && g.contents!=null).SelectMany(g=>g.contents)
                .Where(row=>!string.IsNullOrEmpty(row.sourceAssetPath))
                .GroupBy(row=>row.sourceAssetPath.Replace('\\','/'),StringComparer.OrdinalIgnoreCase)
                .Select(section=>new {path=section.Key,size=section.Sum(row=>(long)row.packedSize)})
                .Where(line=>line.path.StartsWith("Assets/Dawn/",StringComparison.OrdinalIgnoreCase)).ToList();
            if(art.Any(x=>x.path.StartsWith("Assets/Dawn/Editor/",StringComparison.OrdinalIgnoreCase) ||
                     x.path.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Source artwork was unexpectedly packed into the world.");
            var items=art.Where(x=>x.path.StartsWith("Assets/Dawn/Atelier/",StringComparison.OrdinalIgnoreCase)).ToArray();
            if(items.Length>0)
            {
                Directory.CreateDirectory("Logs");
                File.WriteAllLines("Logs/AtelierPacked.tsv",items.OrderByDescending(x=>x.size).Select(x=>x.size+"\t"+x.path));
                Debug.Log($"WEAVE PACKED files={items.Length} bytesBeforeContainerCompression={items.Sum(x=>x.size)}");
            }
        }
        Debug.Log($"DAWN REPORT PASS {status} worldBytes={output.Length}");
    }
    private static void VerifyFile(string path)
    {
        var bundle=AssetBundle.LoadFromFile(Path.GetFullPath(path));
        if(!bundle)throw new InvalidDataException("Unity could not load the Windows world bundle");
        try
        {
            var paths=bundle.GetAllScenePaths();
            if(!bundle.isStreamedSceneAssetBundle || paths.Length!=1 ||
               !string.Equals(paths[0],Forge.Scene,StringComparison.OrdinalIgnoreCase))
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
            if(UdonSharp.UdonSharpProgramAsset.AnyUdonSharpScriptHasError())throw new Exception("UdonSharp compilation failed");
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
            var startedUtc=DateTime.UtcNow;
            string path=await BuildInEditor(sdk);
            if(!File.Exists(path))throw new Exception("No SDK output");
            VerifyReport(path,startedUtc);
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
