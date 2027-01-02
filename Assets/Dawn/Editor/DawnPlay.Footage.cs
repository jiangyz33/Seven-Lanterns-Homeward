using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
using Object=UnityEngine.Object;

// Optional offline capture from the exact same ClientSim input program.
// Does not record the desktop, headset, microphone or any other application.
// The normal tests never instantiate a camera or allocate a capture buffer.
public static partial class DawnPlay
{
    public static void FilmPalette()
    {
        SessionState.SetBool(Key+".reel",true);
        Palette();
    }
    public static void FilmDuels()
    {
        SessionState.SetBool(Key+".reel",true);
        Duels();
    }
    public static void FilmJourney()
    {
        SessionState.SetBool(Key+".reel",true);
        Run();
    }
    public static void FilmPassage()
    {
        SessionState.SetBool(Key+".reel",true);
        NightHundred();
    }
    public static void FilmIntro()
    {
        SessionState.SetBool(Key+".reel",true);
        ShortCrossing();
    }
    public static void FilmNight()
    {
        SessionState.SetBool(Key+".reel",true);
        Night();
    }
    const int FilmWidth=1920,FilmHeight=1080;
    // Optional Editor-only reference pass. Omitted when EmberFilm is absent.
    static partial void FilmRelic(int frame);
    static Camera stageCamera;
    static RenderTexture surface;
    static string captureFolder;
    static int serialNumber,readErrors;
    static float nextPicture,startMovie;
    static StreamWriter snapshots;
    sealed class Plate
    {
        public bool pending;
        public Task task;
        public readonly byte[] pixels=new byte[FilmWidth*FilmHeight*4];
    }
    static Plate[] plates;
    static void OpenReel()
    {
        if(!SessionState.GetBool(Key+".reel",false))return;
        SessionState.EraseBool(Key+".reel");
        measureApproach=SessionState.GetBool(Key+".maskContact",false);
        SessionState.EraseBool(Key+".maskContact");
        captureFolder=Path.GetFullPath("Logs/Nightwatch/Reel"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(captureFolder);
        snapshots=new StreamWriter(Path.Combine(captureFolder,"frames.tsv"),false,new UTF8Encoding(false));
        snapshots.WriteLine("id\tt\twave\tspawn\tphase\tsquad\tjob\tmove\tatk\tparry\tdodge\thp\thit\tcombo\tlife\tplan\tstep\tward\trite\tfx\tbag");
        stageCamera=new GameObject("Silent preview").AddComponent<Camera>();
        stageCamera.enabled=false;
        stageCamera.cullingMask=1;
        stageCamera.fieldOfView=67;stageCamera.nearClipPlane=.035f;stageCamera.farClipPlane=185;
        surface=new RenderTexture(FilmWidth,FilmHeight,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        surface.Create();stageCamera.targetTexture=surface;
        startMovie=Time.time;nextPicture=0;serialNumber=readErrors=0;
        plates=Enumerable.Range(0,step==109||measureApproach||SessionState.GetBool(Key+".captains",false)?10:6).Select(_=>new Plate()).ToArray();
        Debug.Log("NIGHT REEL START "+captureFolder+" format="+surface.graphicsFormat);
    }
    static void GrabPicture()
    {
        float t=Time.time-startMovie;
        if(t<nextPicture || !stageCamera || !EditorApplication.isPlaying)return;
        if(step==109)
        {
            if(exposed==Time.frameCount || serialNumber>=RuntimeFrames)return;
            exposed=Time.frameCount;nextPicture=t+.001f;
        }
        else nextPicture=Mathf.Max(t+.002f,nextPicture+1f/30);
        Plate plate=null;
        for(int j=0;j<plates.Length;j++)
        {
            if(plates[j].pending || (plates[j].task!=null&&!plates[j].task.IsCompleted))continue;
            if(plates[j].task!=null && plates[j].task.IsFaulted)throw plates[j].task.Exception;
            plate=plates[j];break;
        }
        if(plate==null && (step==109 || measureApproach || step==111 || step==101))
        {
            // Fixed-rate and contact reels must retain the queued frames,
            // even if the disk is briefly busy encoding the previous shot.
            AsyncGPUReadback.WaitAllRequests();
            foreach(var free in plates)
            {
                if(free.pending)continue;
                free.task?.Wait();
                plate=free;break;
            }
        }
        if(plate==null){readErrors++;return;}
        var eye=Eye();
        float tilt=0;
        if(step==106 && brush==6 && chargedStroke && (artStep==6 || artStep==7 || artStep==14))
            tilt=44f*Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-artStart-.023f)/.512f));
        stageCamera.transform.SetPositionAndRotation(eye.position,eye.rotation*Quaternion.Euler(tilt,0,0));
        stageCamera.fieldOfView=67;
        if(step==106 && artStep==13)FilmInn(stageCamera,t);
        if(step==109)LakeCamera(stageCamera,serialNumber);
        Canvas.ForceUpdateCanvases();
        // Use the same clock for CPU triangle distance and all camera passes,
        // including the reference image for a given frame. Playback remains 1x.
        float oldPhase=Shader.GetGlobalFloat("_DawnStudyPhase");
        try
        {
            Shader.SetGlobalFloat("_DawnStudyPhase",1+Time.time);
            if(measureApproach)CheckCrossing(serialNumber+1);
            RecordPassing(serialNumber+1);
            RecordMirrorViews(serialNumber+1);
            FilmRelic(serialNumber+1);
            stageCamera.Render();
        }
        finally{Shader.SetGlobalFloat("_DawnStudyPhase",oldPhase);}
        int id=++serialNumber;
        RecordStag(id);
        RecordCaptain(id);
        string file=Path.Combine(captureFolder,id.ToString("D6")+".jpg");
        plate.pending=true;
        AsyncGPUReadback.Request(surface,0,TextureFormat.RGBA32,result=>{
            plate.pending=false;
            if(result.hasError){readErrors++;return;}
            result.GetData<byte>().CopyTo(plate.pixels);
            plate.task=Task.Run(()=>{
                var jpg=ImageConversion.EncodeArrayToJPG(plate.pixels,GraphicsFormat.R8G8B8A8_UNorm,FilmWidth,FilmHeight,0,93);
                File.WriteAllBytes(file,jpg);
            });
        });
        if(!watch)
        {
            string action=FormattableString.Invariant($"{id}\t{t:F4}\t{QI("chapter")}\t{step}\t{artStep}\t{brush}\t{HeroInt("weapon")}\t{HeroInt("move")}\t{HeroFloat("attackAt"):F3}\t{HeroFloat("deflectAt"):F3}\t{HeroFloat("evadeAt"):F3}\t{HeroFloat("hp"):F1}\t{HeroFloat("knockAt"):F3}\t0\t\t\t\t0\t0\t0\t{QI("pick")}");
            snapshots.WriteLine(action);
            if(id%60==0)snapshots.Flush();
            return;
        }
        int enemies=NI("count");
        string current=string.Join("/",NA("life").Take(enemies));
        string plans=string.Join("/",NA("plan").Take(enemies));
        string steps=string.Join("/",NA("step").Take(enemies));
        string row=FormattableString.Invariant($"{id}\t{t:F4}\t{NI("stage")}\t{NI("spawn")}\t{NI("phase")}\t{NI("squad")}\t{HeroInt("weapon")}\t{HeroInt("move")}\t{HeroFloat("attackAt"):F3}\t{HeroFloat("deflectAt"):F3}\t{HeroFloat("evadeAt"):F3}\t{HeroFloat("hp"):F1}\t{HeroFloat("knockAt"):F3}\t{NA("pulse")[0]}\t{current}\t{plans}\t{steps}\t{NI("sealPower")}\t{NI("wonSeal")}\t{NI("omen")}\t{QI("pick")}");
        snapshots.WriteLine(row);
        if(id%60==0)snapshots.Flush();
    }
    static void CloseReel()
    {
        if(snapshots==null)return;
        snapshots.Dispose();snapshots=null;
        FinishStag();
        AsyncGPUReadback.WaitAllRequests();
        Task.WaitAll(plates.Where(x=>x.task!=null).Select(x=>x.task).ToArray());
        Debug.Log("NIGHT REEL COMPLETE "+serialNumber+" frames, dropped="+readErrors);
        stageCamera.targetTexture=null;
        surface.Release();
        Object.Destroy(stageCamera.gameObject);Object.Destroy(surface);
        stageCamera=null;plates=null;
    }
}
