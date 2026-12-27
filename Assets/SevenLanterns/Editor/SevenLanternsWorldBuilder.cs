#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UdonSharp;
using UdonSharp.Compiler;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.PostProcessing;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

/// <summary>Rebuildable original graybox, never a hand-authored scene YAML file.</summary>
public static partial class SevenLanternsWorldBuilder
{
    public const string ScenePath = "Assets/SevenLanterns/Scenes/Generated/SevenLanternsHomeward.unity";
    public const string GeneratorVersion = "2026.12.27.2";
    private static GameObject world, persistent;
    private static SLHGame game;
    private static SLHPlayer player;
    private static SLHWeapon weapon;
    private static Font font;
    private static Material stone, dark, gold, green, glow, wood, warning, white, buttonRim;
    private static readonly List<UdonSharpBehaviour> Proxies = new List<UdonSharpBehaviour>();
    // The camp's one status board, for the authority to write the objective and the latest notice into.
    private static Text CampBoard;
    // The words in the air over the route: every one, and how far off it can be read (SLHPrompts turns them and
    // sorts them); and the words over the forges, the refining and the shortcuts, by chapter, for the authority.
    private static readonly List<Text> PromptTexts = new List<Text>();
    private static readonly List<float> PromptReach = new List<float>();
    private static readonly Text[] ForgeCaptions = new Text[7], RefineCaptions = new Text[7], ShortcutCaptions = new Text[7], ShortcutBackCaptions = new Text[7];
    // Each chapter's lamp and its way home as things to press, brought into the arena by the authority when the
    // guardian is quiet.
    private static readonly GameObject[] LampZones = new GameObject[7];
    // Each chapter's lamp as it stands lit: a flame, its halo, its embers and its pool of light, shown by the local
    // mood for as long as someone in the party has lit that lamp (SLHRegionMood); and its cold crystal, shown the rest
    // of the time.
    private static readonly GameObject[] LitLamps = new GameObject[7], UnlitLamps = new GameObject[7];
    private static readonly List<Text> HintTexts = new List<Text>();
    private static readonly List<int> HintKinds = new List<int>();
    private static readonly List<int> HintChapters = new List<int>();
    private static readonly Text[] NodeCaptions = new Text[56];
    // Guardian node captions by index (chapter - 1) * 8 + node; unused stations stay empty.
    private static readonly Text[] BossNodeCaptions = new Text[56];
    private static readonly List<Text> DifficultyCaptions = new List<Text>();
    private static readonly List<GameObject> DifficultyLamps = new List<GameObject>();
    private static readonly Dictionary<string, Material> PanelMaterials = new Dictionary<string, Material>();
    private static GameObject[] regions, gates, shortcuts, nodeOff, nodeOn, bossNodeOff, bossNodeOn, collectibles;
    private static Transform[] checkpoints, arenas, encounters, nodes, bossNodes;
    private static int serial;
    private static bool generationWaitingForUdon;
    private static double generationWaitStarted;

    // The size of each room of a chapter, across (x) and deep (z). The three rooms a fight is fought in are wider than
    // the rest — the ordinary encounter, the elite encounter and the guardian's arena — because eight enemies, warnings
    // on the ground up to 14 m long and a dash of three metres need room to move around in. The other rooms keep the
    // size their furnishing was laid out for. Everything that depends on a room's extent reads it from here.
    internal static Vector2 RoomSize(int index)
    {
        if (index == 7) return new Vector2(46f, 44f);
        if (index == 2 || index == 3) return new Vector2(30f, 30f);
        return new Vector2(20f, 20f);
    }

    // Half of a room's extent: across when `across`, else deep.
    internal static float RoomHalf(int index, bool across)
    {
        Vector2 size = RoomSize(index);
        return (across ? size.x : size.y) * .5f;
    }

    // The walk left between two rooms. The guardian's gate keeps the approach it always had; elsewhere the rooms
    // stand two metres apart, as they were drawn.
    internal static float WalkBetween(int room, int next) { return room == 7 || next == 7 ? 9f : 2f; }

    // The rooms as drawn, pushed apart only where a wider room now meets a neighbour: each step from one room to the
    // next is lengthened, along every axis it moves, until the two rooms clear each other by their walk, and every
    // room after it moves along. A step that already cleared stays as drawn, so nobody walks further than before
    // except toward the wider rooms.
    private static Vector3[] SpaceOut(Vector3[] drawn)
    {
        Vector3[] p = (Vector3[])drawn.Clone();
        for (int i = 0; i < 7; i++)
        {
            Vector3 step = p[i + 1] - p[i];
            Vector3 needed = step;
            float walk = WalkBetween(i, i + 1);
            if (Mathf.Abs(step.x) > .01f)
                needed.x = Mathf.Sign(step.x) * Mathf.Max(Mathf.Abs(step.x), RoomHalf(i, true) + RoomHalf(i + 1, true) + walk);
            if (Mathf.Abs(step.z) > .01f)
                needed.z = Mathf.Sign(step.z) * Mathf.Max(Mathf.Abs(step.z), RoomHalf(i, false) + RoomHalf(i + 1, false) + walk);
            Vector3 delta = needed - step;
            if (delta.sqrMagnitude < 1e-6f) continue;
            for (int j = i + 1; j < 8; j++) p[j] += delta;
        }
        return p;
    }

    // Where a chapter's own coordinates start in the world, and where the centre of one of its rooms stands there.
    internal static Vector3 ChapterOrigin(int chapter)
    {
        return new Vector3(((chapter - 1) % 4) * 220f, 0, 220f + ((chapter - 1) / 4) * 230f);
    }

    internal static Vector3 RoomCentre(int chapter, int index)
    {
        return ChapterOrigin(chapter) + Layouts[chapter - 1][index];
    }

    [MenuItem("Seven Lanterns/Build Playable World")]
    public static void BuildPlayableWorld()
    {
        if (!StartedByHand()) return;
        if (!CanGenerate(false)) return;
        if (generationWaitingForUdon) return;
        EnsureUdonProgramAssets();
        generationWaitStarted = EditorApplication.timeSinceStartup;
        generationWaitingForUdon = true;
        EditorApplication.update -= BuildWhenUdonReady;
        EditorApplication.update += BuildWhenUdonReady;
        EditorUtility.DisplayProgressBar("Seven Lanterns", "Waiting for UdonSharp programs to upgrade and compile...", 0.1f);
    }

    // Only the menu starts the generator inside a running editor. Unity Hub can carry extra editor arguments with a
    // project; if this method's name were among them, every launch from the Hub would rebuild the world unattended
    // while the editor is still starting, and a failure there would cost the scene its meshes. A command line that
    // asks for it is refused with an explanation. Unattended runs have their own entry point, BuildBatch, for
    // -batchmode, which checks that UdonSharp has compiled first.
    private static bool StartedByHand()
    {
        const string entry = "SevenLanternsWorldBuilder.BuildPlayableWorld";
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (!args[i].Equals("-executeMethod", StringComparison.OrdinalIgnoreCase)) continue;
            string[] methods = args[i + 1].Split(',');
            bool named = false;
            for (int m = 0; m < methods.Length; m++) named |= methods[m].Trim().Equals(entry, StringComparison.Ordinal);
            if (!named) continue;
            Debug.LogError("[Seven Lanterns] The editor was started with the argument -executeMethod " + entry + ", which asks the world generator to run unattended at startup. It did not run. Remove that argument from this project's launch options in Unity Hub (or from the shortcut), open the project, and start the generator from the menu Seven Lanterns → Build Playable World.");
            return false;
        }
        return true;
    }

    // Unity.exe -batchmode -projectPath <project> -executeMethod SevenLanternsWorldBuilder.BuildBatch -quit -logFile <log>
    public static void BuildBatch()
    {
        // Batch mode can start before Unity has opened any scene. Reopen the generated scene as a safe baseline when it
        // exists, so the rebuild can replace it without creating an additive scene over an unsaved untitled scene.
        if (!Restorable(EditorSceneManager.GetSceneManagerSetup()) && System.IO.File.Exists(ScenePath))
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        if (!CanGenerate(true)) throw new InvalidOperationException("Scene generation refused.");
        EnsureUdonProgramAssets();
        // A behaviour the editor has not compiled yet in this session, a new one among them, starts with no program. The
        // editor compiles it when it loads; batch mode has no such moment, so the scripts are compiled here first, and
        // only then is every program insisted on. A program asset made a moment ago is not always seen by the first
        // pass (it was still being imported), so the pass is made up to three times until every program is there.
        // A script that is new to the project since the last editor session takes two batch runs all the same: the
        // first makes its program asset, and only the next session's compile fills it (as the shield's did, 2026-12-23).
        for (int pass = 0; pass < 3 && !UdonProgramsReady(); pass++)
        {
            UdonSharpCompilerV1.CompileSync();
            if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError())
                throw new InvalidOperationException("UdonSharp reported compilation errors; see the Unity Console.");
        }
        if (!UdonProgramsReady())
            throw new InvalidOperationException("UdonSharp program assets need an Editor upgrade pass. Open Unity and run Seven Lanterns → Build Playable World first; or, for a script new to the project, run the batch build a second time: the first run only makes its program asset.");
        UdonSharpCompilerV1.CompileSync();
        if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError())
            throw new InvalidOperationException("UdonSharp reported compilation errors; see the Unity Console.");
        BuildWorld();
    }

    private static void BuildWhenUdonReady()
    {
        if (!generationWaitingForUdon) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!UdonProgramsReady())
        {
            if (EditorApplication.timeSinceStartup - generationWaitStarted < 120d) return;
            StopWaitingForUdon();
            const string message = "UdonSharp program assets did not finish upgrading within 120 seconds. Wait for Unity to finish compiling, then run the generator again.";
            Debug.LogError("[Seven Lanterns] " + message);
            EditorUtility.DisplayDialog("Seven Lanterns — UdonSharp not ready", message, "OK");
            return;
        }

        StopWaitingForUdon();
        if (!CanGenerate(false)) return;
        try
        {
            UdonSharpCompilerV1.CompileSync();
            if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError())
                throw new InvalidOperationException("UdonSharp reported compilation errors; see the Unity Console.");
            if (!UdonProgramsReady())
                throw new InvalidOperationException("UdonSharp program assets are still out of date after compilation.");
            BuildWorld();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorUtility.DisplayDialog("Seven Lanterns — generation failed", error.Message, "OK");
        }
    }

    private static void StopWaitingForUdon()
    {
        generationWaitingForUdon = false;
        EditorApplication.update -= BuildWhenUdonReady;
        EditorUtility.ClearProgressBar();
    }

    private static bool UdonProgramsReady()
    {
        UdonSharpProgramVersion current = UdonSharpProgramVersion.CurrentVersion;
        return ProgramReady<SLHGame>(current)
            && ProgramReady<SLHCombat>(current)
            && ProgramReady<SLHPlayer>(current)
            && ProgramReady<SLHWeapon>(current)
            && ProgramReady<SLHEnemyView>(current)
            && ProgramReady<SLHRegionMood>(current)
            && ProgramReady<SLHInteraction>(current)
            && ProgramReady<SLHBackpack>(current)
            && ProgramReady<SLHGear>(current)
            && ProgramReady<SLHRedeemStele>(current)
            && ProgramReady<SLHShield>(current)
            && ProgramReady<SLHCombatFX>(current)
            && ProgramReady<SLHPrompts>(current);
    }

    private static bool ProgramReady<T>(UdonSharpProgramVersion current) where T : UdonSharpBehaviour
    {
        string path = "Assets/SevenLanterns/UdonSharp/" + typeof(T).Name + ".asset";
        UdonSharpProgramAsset program = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path);
        return program != null && program.ScriptVersion >= current && program.CompiledVersion >= current;
    }

    private static bool CanGenerate(bool batch)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play mode before generating the world.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (!s.isDirty) continue;
            // The generator's own scene is replaced wholesale and its unsaved state is never kept. UdonSharp also marks
            // it dirty at startup when it upgrades the proxies in it after a script change; that must not block a rebuild.
            if (s.path == ScenePath)
            {
                Debug.Log("[Seven Lanterns] Discarding unsaved state of the generator's own scene " + s.name + "; it is rebuilt from source.");
                continue;
            }
            string message = "Save your scene changes before rebuilding Seven Lanterns. The generator will not save or discard unrelated edits. Dirty scene: " + s.name;
            if (batch) throw new InvalidOperationException(message);
            EditorUtility.DisplayDialog("Seven Lanterns — unsaved scene", message, "Keep editing");
            return false;
        }
        return true;
    }

    private static void BuildWorld()
    {
        // A run started with -executeMethod before the editor has opened any scene has nothing to restore to. Make an
        // empty untitled scene the baseline first, so that the catch below always finds a valid state to go back to.
        SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
        if (!Restorable(originalSetup))
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            originalSetup = EditorSceneManager.GetSceneManagerSetup();
        }
        Scene generated = default(Scene);
        try
        {
            SLHGeneratedArt.Begin();
            EnsureUdonProgramAssets();
            SLHGeneratedArt.Folder("Assets/SevenLanterns/Scenes/Generated");
            font = SLHGeneratedArt.ChineseFont();
            Proxies.Clear(); CampBoard = null; PromptTexts.Clear(); PromptReach.Clear(); serial = 0;
            HintTexts.Clear(); HintKinds.Clear(); HintChapters.Clear(); PanelMaterials.Clear();
            Array.Clear(LampZones, 0, LampZones.Length); Array.Clear(LitLamps, 0, LitLamps.Length); Array.Clear(UnlitLamps, 0, UnlitLamps.Length); Array.Clear(NodeCaptions, 0, NodeCaptions.Length); Array.Clear(BossNodeCaptions, 0, BossNodeCaptions.Length); DifficultyCaptions.Clear(); DifficultyLamps.Clear();
            generated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(generated);
            // Only replace this generator's saved scene, never an arbitrary active scene. The world ID VRChat assigned
            // at an authorized upload lives in that scene's PipelineManager: carry it over, so a later Build & Publish
            // updates the same world instead of making a second one.
            carriedBlueprint = string.Empty;
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded == generated || loaded.path != ScenePath) continue;
                PipelineManager previous = FirstPipeline(loaded);
                if (previous != null) carriedBlueprint = previous.blueprintId;
                EditorSceneManager.CloseScene(loaded, true);
            }
            if (string.IsNullOrEmpty(carriedBlueprint) && System.IO.File.Exists(ScenePath))
            {
                // The saved scene was not open: read the ID from disk, then close that copy again.
                Scene saved = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                PipelineManager previous = FirstPipeline(saved);
                if (previous != null) carriedBlueprint = previous.blueprintId;
                EditorSceneManager.CloseScene(saved, true);
            }
            world = new GameObject("SevenLanterns_Generated_" + GeneratorVersion);
            persistent = Group(world.transform, "Persistent_Networking_AlwaysOn").gameObject;
            regions = new GameObject[8]; gates = new GameObject[21]; shortcuts = new GameObject[7];
            checkpoints = new Transform[21]; arenas = new Transform[7]; encounters = new Transform[21];
            nodes = new Transform[56]; bossNodes = new Transform[56];
            nodeOff = new GameObject[56]; nodeOn = new GameObject[56];
            bossNodeOff = new GameObject[56]; bossNodeOn = new GameObject[56]; collectibles = new GameObject[14];
            PrepareMaterials();
            SetupLighting();
            Transform controller = Group(persistent.transform, "WorldAuthority");
            game = Proxy<SLHGame>(controller.gameObject);
            SLHCombat combat = Proxy<SLHCombat>(Group(persistent.transform, "WorldCombat").gameObject);
            player = Proxy<SLHPlayer>(Group(persistent.transform, "LocalPlayer_Input_Save_HUD").gameObject);
            game.localPlayer = player; game.combat = combat; player.game = game;
            Required(combat, "game", game);
            // Local-only atmosphere: sky, fog and sun follow the authority's chapter.
            SLHRegionMood mood = Proxy<SLHRegionMood>(Group(persistent.transform, "RegionMood_LocalAtmosphere").gameObject);
            mood.game = game;
            Required(mood, "skybox", RenderSettings.skybox);
            Required(mood, "sun", sun);
            Required(mood, "top", MoodTop);
            Required(mood, "horizon", MoodHorizon);
            Required(mood, "bottom", MoodBottom);
            Required(mood, "ridgeNear", MoodRidgeNear);
            Required(mood, "ridgeFar", MoodRidgeFar);
            Required(mood, "fog", MoodFog);
            Required(mood, "ambientSky", MoodAmbientSky);
            Required(mood, "ambientGround", MoodAmbientGround);
            Required(mood, "sunColor", MoodSun);
            Required(mood, "fogDensity", MoodFogDensity);
            Required(mood, "sunIntensity", MoodSunIntensity);
            BuildCamp();
            for (int c = 1; c <= 7; c++) BuildChapter(c);
            BuildEnemyPool();
            BuildLocalEquipment();
            game.regionRoots = regions;
            game.checkpointSpawns = checkpoints; game.arenaCenters = arenas; game.nodeAnchors = nodes;
            Required(game, "encounterCenters", encounters);
            Required(game, "bossNodeAnchors", bossNodes);
            Required(game, "progressionGates", gates);
            Required(game, "shortcutBarriers", shortcuts);
            Required(game, "nodeUnsolvedVisuals", nodeOff);
            Required(game, "nodeSolvedVisuals", nodeOn);
            Required(game, "bossNodeUnsolvedVisuals", bossNodeOff);
            Required(game, "bossNodeSolvedVisuals", bossNodeOn);
            Required(game, "collectibleVisuals", collectibles);
            Required(game, "lampZones", LampZones);
            Required(mood, "litLamps", LitLamps); Required(mood, "unlitLamps", UnlitLamps);
            Required(game, "worldBoard", CampBoard);
            Required(game, "forgeCaptions", ForgeCaptions); Required(game, "refineCaptions", RefineCaptions);
            Required(game, "shortcutCaptions", ShortcutCaptions); Required(game, "shortcutBackCaptions", ShortcutBackCaptions);
            // Hint boards reword themselves for each reader: riddles by default, plain wording on request.
            Required(game, "hintBoards", HintTexts.ToArray());
            Required(game, "hintKinds", HintKinds.ToArray());
            Required(game, "hintChapters", HintChapters.ToArray());
            game.hintCount = HintTexts.Count;
            // The words over the nodes are named by the authority, in the reader's hint wording. Six puzzle nodes a
            // chapter fill the first six places of its eight; the secret and the old echo, which stand on the last two
            // anchors, name themselves. Only the guardian stations a chapter's fight uses are built.
            int nodeWords = 0;
            foreach (Text caption in NodeCaptions) if (caption != null) nodeWords++;
            if (nodeWords != 42)
                throw new InvalidOperationException("Every puzzle node needs one caption; found " + nodeWords + " of 42.");
            Required(game, "nodeCaptions", NodeCaptions);
            Required(game, "bossNodeCaptions", BossNodeCaptions);
            if (DifficultyCaptions.Count != 3 || DifficultyLamps.Count != 3)
                throw new InvalidOperationException("The camp needs three difficulty buttons, each with a lamp.");
            Required(game, "difficultyCaptions", DifficultyCaptions.ToArray());
            Required(game, "difficultyLamps", DifficultyLamps.ToArray());
            // The backpack is one floating panel in place of the camp's four 3D menus (SLHActorBuilder.BuildBackpack).
            if (player.backpack == null) throw new InvalidOperationException("The player has no backpack panel.");
            for (int c = 1; c <= 7; c++) regions[c].SetActive(false);
            // All field assignments happen before serializing proxies. Networking stays outside region roots.
            SerializeProxies();
            AssetDatabase.SaveAssets();
            Physics.SyncTransforms();
            SLHSceneValidator.Validate(generated, true);
            if (!EditorSceneManager.SaveScene(generated, ScenePath))
                throw new InvalidOperationException("Unity did not save the generated scene at " + ScenePath);
            // Only now, with the new scene on disk, may assets the run did not write go.
            SLHGeneratedArt.TrimFolders();
            AssetDatabase.SaveAssets();
            Debug.Log("[Seven Lanterns] Built and validated " + ScenePath + ". 8 regions, 56 rooms, 7 complete encounter/forge/puzzle/boss loops; " + Proxies.Count + " serialized UdonSharp proxies, " + HintTexts.Count + " hint boards and notes, " + PromptTexts.Count + " lines in the air, one floating backpack. Existing unrelated scenes remain open and untouched.");
        }
        catch
        {
            // The generated scene can only be closed when another stays loaded; otherwise restoring the setup below replaces it.
            if (generated.IsValid() && generated.isLoaded && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(generated, true);
            // Restoring the editor must not hide the failure that brought us here: the original error is the one to show.
            try
            {
                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            }
            catch (Exception restoreError)
            {
                Debug.LogError("[Seven Lanterns] The scenes open before the generator ran could not be restored: " + restoreError.Message);
            }
            throw;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    // RestoreSceneManagerSetup needs at least one loaded, active scene; an editor that is still starting up has none.
    private static bool Restorable(SceneSetup[] setup)
    {
        if (setup == null || setup.Length == 0) return false;
        bool active = false;
        foreach (SceneSetup scene in setup)
        {
            if (scene.isLoaded || !string.IsNullOrEmpty(scene.path)) active |= scene.isActive && scene.isLoaded;
        }
        return active;
    }

    private static void EnsureUdonProgramAssets()
    {
        const string folder = "Assets/SevenLanterns/UdonSharp";
        SLHGeneratedArt.Folder(folder);
        EnsureUdonProgramAsset<SLHGame>(folder);
        EnsureUdonProgramAsset<SLHCombat>(folder);
        EnsureUdonProgramAsset<SLHPlayer>(folder);
        EnsureUdonProgramAsset<SLHWeapon>(folder);
        EnsureUdonProgramAsset<SLHEnemyView>(folder);
        EnsureUdonProgramAsset<SLHRegionMood>(folder);
        EnsureUdonProgramAsset<SLHInteraction>(folder);
        EnsureUdonProgramAsset<SLHBackpack>(folder);
        EnsureUdonProgramAsset<SLHCombatFX>(folder);
        EnsureUdonProgramAsset<SLHRedeemStele>(folder);
        EnsureUdonProgramAsset<SLHGear>(folder);
        EnsureUdonProgramAsset<SLHShield>(folder);
        EnsureUdonProgramAsset<SLHPrompts>(folder);
        // The camp menus are gone; their program goes with them, so that nothing in the package still carries it.
        string retired = folder + "/SLHMenu.asset";
        if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(retired) != null) AssetDatabase.DeleteAsset(retired);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void EnsureUdonProgramAsset<T>(string folder) where T : UdonSharpBehaviour
    {
        string scriptPath = "Assets/SevenLanterns/Runtime/" + typeof(T).Name + ".cs";
        MonoScript source = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
        if (source == null)
            throw new InvalidOperationException("Missing UdonSharp source script at " + scriptPath);

        string assetPath = folder + "/" + typeof(T).Name + ".asset";
        UdonSharpProgramAsset program = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(assetPath);
        if (program == null)
        {
            program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            program.sourceCsScript = source;
            AssetDatabase.CreateAsset(program, assetPath);
            return;
        }

        if (program.sourceCsScript != source)
        {
            program.sourceCsScript = source;
            EditorUtility.SetDirty(program);
        }
    }

    private static T Proxy<T>(GameObject go) where T : UdonSharpBehaviour
    {
        // SDK3.10.7 official extension creates the backing UdonBehaviour/program source.
        T proxy = go.AddUdonSharpComponent<T>();
        if (proxy == null) throw new InvalidOperationException("Could not create UdonSharp proxy " + typeof(T).Name);
        Proxies.Add(proxy);
        return proxy;
    }

    // The world ID of the previous generated scene, read before that scene is replaced.
    private static string carriedBlueprint = string.Empty;

    private static PipelineManager FirstPipeline(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            PipelineManager candidate = root.GetComponent<PipelineManager>();
            if (candidate != null) return candidate;
        }
        return null;
    }

    private static void SerializeProxies()
    {
        foreach (UdonSharpBehaviour proxy in Proxies)
        {
            EditorUtility.SetDirty(proxy);
            UdonSharpEditorUtility.CopyProxyToUdon(proxy);
            UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
            if (backing == null || backing.programSource == null)
                throw new InvalidOperationException("Missing backing Udon/program for " + proxy.name + " (" + proxy.GetType().Name + ")");
            // RequestSerialization requires the backing behaviour to use Manual sync.
            if (proxy is SLHGame)
                backing.SyncMethod = Networking.SyncType.Manual;
            SLHInteraction interaction = proxy as SLHInteraction;
            if (interaction != null)
            {
                SerializedObject data = new SerializedObject(backing);
                SerializedProperty prompt = data.FindProperty("interactText");
                SerializedProperty range = data.FindProperty("proximity");
                // Menu buttons get their wording at runtime, so their use text names the menu instead.
                string caption = !string.IsNullOrEmpty(interaction.prompt) ? interaction.prompt
                    : interaction.caption != null && !string.IsNullOrEmpty(interaction.caption.text) ? interaction.caption.text.Replace("\n", " ")
                    : interaction.action == 24 ? (interaction.argument / 100 == 0 ? "配装" : interaction.argument / 100 == 1 ? "合成" : interaction.argument / 100 == 2 ? "精炼" : "左手") : "交互 / Use";
                // VRChat prints its own "Use" before this text; the leading marker is decoration for the button face.
                string wording = caption.TrimStart(new char[] { '»', '«', '◆', '·', ' ' });
                if (string.IsNullOrEmpty(wording)) wording = caption;
                if (prompt != null) prompt.stringValue = wording;
                if (range != null) range.floatValue = interaction.interactionRadius;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(backing);
        }
    }

    // Fail loudly if an agreed Runtime field is missing or renamed; never silently ship an unwired scene.
    internal static void Required(UnityEngine.Object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
        if (field == null || !field.FieldType.IsInstanceOfType(value))
            throw new InvalidOperationException("Runtime contract mismatch: " + target.GetType().Name + "." + fieldName + " (" + (value == null ? "null" : value.GetType().Name) + ")");
        field.SetValue(target, value);
        EditorUtility.SetDirty(target);
    }

    // The body of a board whose wording follows the reader's hint preference.
    private static Text HintBoard(Transform parent, string name, Vector3 position, Vector3 angles, string title, int kind, int chapter, float width, float height, Color spine, bool legs = false)
    {
        Text body = Board(parent, name, position, angles, title, "", width, height, spine, legs, 30, Tint(spine));
        RegisterHint(body, kind, chapter);
        return body;
    }
    private static void RegisterHint(Text body, int kind, int chapter)
    {
        HintTexts.Add(body);
        HintKinds.Add(kind);
        HintChapters.Add(chapter);
    }

    private static void PrepareMaterials()
    {
        stone = SLHGeneratedArt.Material("JadeLimestone", new Color(.42f, .48f, .44f), 0f, .02f, .2f);
        dark = SLHGeneratedArt.Material("DeepGreen", new Color(.07f, .15f, .14f), 0f, .05f, .32f);
        gold = SLHGeneratedArt.Material("BrushedGold", new Color(.9f, .68f, .28f), .12f, .6f, .42f);
        // Button frames are flat gold with a little glow of their own, so they read the same in sun and in shade.
        buttonRim = SLHGeneratedArt.Material("ButtonRim", new Color(.93f, .72f, .32f), .16f, 0f, .3f);
        green = SLHGeneratedArt.Material("LanternGreen", new Color(.24f, .58f, .37f), 0f, 0f, .38f);
        glow = SLHGeneratedArt.Material("WarmLantern", new Color(1f, .76f, .38f), 1.6f, 0f, .3f);
        wood = SLHGeneratedArt.Material("DarkTimber", new Color(.32f, .22f, .13f), 0f, 0f, .22f);
        warning = SLHGeneratedArt.Material("TelegraphAmber", new Color(1f, .34f, .08f), .4f);
        white = SLHGeneratedArt.Material("Ivory", new Color(.94f, .93f, .82f), 0f, 0f, .3f);
        PrepareDecorMaterials();
        PrepareActorMaterials();
    }

    private static void SetupLighting()
    {
        SLHGeneratedArt.EnsureShaders();
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = MoodAmbientSky[0];
        RenderSettings.ambientEquatorColor = Color.Lerp(MoodAmbientSky[0], MoodAmbientGround[0], .5f);
        RenderSettings.ambientGroundColor = MoodAmbientGround[0];
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = MoodFog[0];
        RenderSettings.fogDensity = MoodFogDensity[0];
        sun = Group(world.transform, "Sun_KeySoftShadows").gameObject.AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = MoodSunIntensity[0]; sun.color = MoodSun[0];
        sun.shadows = LightShadows.Soft; sun.shadowStrength = .82f; sun.shadowBias = .03f; sun.shadowNormalBias = .55f;
        sun.transform.rotation = Quaternion.Euler(38f, -38f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.skybox = SLHGeneratedArt.Skybox(MoodTop[0], MoodHorizon[0], MoodBottom[0], MoodRidgeNear[0], MoodRidgeFar[0], -sun.transform.forward);
        // Cool bounce from the opposite side so shaded faces keep their shape.
        Light fill = Group(world.transform, "Fill_SkyBounce").gameObject.AddComponent<Light>();
        fill.type = LightType.Directional; fill.intensity = .34f; fill.color = new Color(.46f, .58f, .8f); fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(28f, 142f, 0f);
        PostProcessVolume volume = Group(world.transform, "PostProcessing_Global").gameObject.AddComponent<PostProcessVolume>();
        volume.isGlobal = true; volume.priority = 1f; volume.sharedProfile = SLHGeneratedArt.PostProfile();
    }

    private static Transform Group(Transform parent, string name, Vector3 position = default(Vector3))
    {
        Transform t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = position; return t;
    }

    private static GameObject Part(Transform parent, string name, string meshName, Vector3 position, Vector3 size, Material material, bool collider = false, Vector3 angles = default(Vector3))
    {
        GameObject go = Group(parent, name, position).gameObject;
        go.transform.localScale = size; go.transform.localRotation = Quaternion.Euler(angles);
        go.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.Mesh(meshName);
        MeshRenderer renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        renderer.receiveShadows = true;
        if (collider)
        {
            if (meshName == "Block" || meshName == "Slab") go.AddComponent<BoxCollider>();
            else
            {
                MeshCollider mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = SLHGeneratedArt.Mesh(meshName);
            }
        }
        return go;
    }

    // Floors are a slab without a top face plus a surface mesh whose stone tiles every four metres; the slab's own
    // sides are the flat colour of the joints between the tiles (its mesh lays no texture out).
    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool collider = true)
    {
        bool floor = name.StartsWith("Floor_", StringComparison.Ordinal) && material != null && material.name.Contains("Floor_C");
        GameObject block = Part(parent, name, floor ? "Slab" : "Block", position, size, floor ? FloorSide(material) : material, collider);
        if (!floor) return block;
        GameObject surface = Group(block.transform, "FloorTop").gameObject;
        // The slab is a unit cube grown to its size, and the surface's mesh is already in metres: it lies on the top
        // of the unit cube and gives the slab's scale back. (It once lay at half the slab's height in the slab's own
        // units and kept its scale: every floor's surface came out 8-12 cm below the top of its slab and hundreds of
        // metres wide, eight to a region, one through another and through the banks around the rooms. On a desk that
        // draws in a fixed order and passed unseen; in a headset the ground never stopped shimmering. Measured in the
        // built scene, 2026-12-23.)
        surface.transform.localPosition = new Vector3(0, .5f, 0);
        surface.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
        surface.AddComponent<MeshFilter>().sharedMesh = SLHGeneratedArt.FloorTop(size.x, size.z);
        MeshRenderer renderer = surface.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;
        return block;
    }

    // ---------------------------------------------------------------- interface kit

    // Ink and accents shared by every panel, button and HUD line.
    private static readonly Color InkBack = new Color(.05f, .07f, .065f);
    private static readonly Color GoldText = new Color(.96f, .79f, .36f), IvoryText = new Color(.94f, .9f, .8f);
    private static readonly Color Jade = new Color(.5f, .85f, .65f), Ember = new Color(1f, .62f, .32f), Tide = new Color(.45f, .84f, .92f),
        Violet = new Color(.76f, .65f, 1f), Danger = new Color(1f, .45f, .4f), Slate = new Color(.62f, .67f, .74f);

    private static Material PanelMaterial(string name, Color colour)
    {
        Material material;
        string key = name + "_" + ColorUtility.ToHtmlStringRGB(colour);
        if (PanelMaterials.TryGetValue(key, out material)) return material;
        material = SLHGeneratedArt.Material("Panel_" + key, colour, 0f, 0f, .3f);
        PanelMaterials.Add(key, material);
        return material;
    }

    // World-space text. `em` is the character height in 120ths of a metre. Every glyph is rasterised at one font
    // size (32) and the canvas is scaled instead, so the dynamic CJK atlas stays one small texture at any size.
    private static Text TextBlock(Transform parent, string name, Vector3 position, string text, float width, float height, int em, Color colour, TextAnchor anchor)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(parent, false);
        canvasObject.transform.localPosition = position;
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        float units = 120f * 32f / em;                             // canvas units per metre
        rect.sizeDelta = new Vector2(width * units, height * units); rect.localScale = Vector3.one / units;
        // Legacy UI Text embeds the imported CJK font; no runtime OS font lookup or TMP dependency.
        GameObject textObject = new GameObject("ChineseText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        Text label = textObject.GetComponent<Text>(); label.font = font; label.fontSize = 32;
        label.supportRichText = true;
        label.text = text; label.color = colour;
        label.alignment = anchor; label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate; label.raycastTarget = false;
        RectTransform tr = label.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        float pad = 6f * units / 120f;
        tr.offsetMin = new Vector2(pad, pad * .5f); tr.offsetMax = new Vector2(-pad, -pad * .5f);
        return label;
    }

    // A plain centred line, optionally on a framed sign, for labels that are one short sentence.
    private static Text Label(Transform parent, string name, Vector3 position, string text, float width = 4f, float height = 1.5f, int size = 30, Vector3 angles = default(Vector3), bool backing = true, Material backingMaterial = null, Color colour = default(Color))
    {
        Color ink = colour.a < .01f ? IvoryText : colour;
        if (!backing) return TextBlock(parent, name, position, text, width, height, size, ink, TextAnchor.MiddleCenter);
        Transform panel = Group(parent, name, position); panel.localRotation = Quaternion.Euler(angles);
        Box(panel, "Board_Frame", new Vector3(0, 0, .05f), new Vector3(width + .3f, height + .3f, .08f), gold, false);
        Box(panel, "Board_BackCover", new Vector3(0, 0, .11f), new Vector3(width + .3f, height + .3f, .03f), dark, false);
        Box(panel, "Board_Back", new Vector3(0, 0, .03f), new Vector3(width + .14f, height + .14f, .07f), backingMaterial ?? PanelMaterial("InkPanel", InkBack), false);
        return TextBlock(panel, "ChineseText", new Vector3(0, 0, -.012f), text, width, height, size, ink, TextAnchor.MiddleCenter);
    }

    // A framed panel: brass frame, ink back, a coloured spine on the left, a gold title and a short body.
    // Without a title the body fills the panel (reading desks). The body Text is returned so the caller can
    // register it for runtime wording. Body text is 30 em by default; 24 fits a desk.
    private static Text Board(Transform parent, string name, Vector3 position, Vector3 angles, string title, string body, float width, float height, Color spine, bool legs = false, int em = 30, Color ink = default(Color))
    {
        Color text = ink.a < .01f ? IvoryText : ink;
        Transform panel = Group(parent, name, position); panel.localRotation = Quaternion.Euler(angles);
        Box(panel, "Board_Frame", new Vector3(0, 0, .05f), new Vector3(width + .3f, height + .3f, .08f), gold, false);
        Box(panel, "Board_BackCover", new Vector3(0, 0, .11f), new Vector3(width + .3f, height + .3f, .03f), dark, false);
        Box(panel, "Board_Back", new Vector3(0, 0, .03f), new Vector3(width + .14f, height + .14f, .07f), PanelMaterial("InkPanel", InkBack), false);
        Box(panel, "Board_Spine", new Vector3(-width * .5f + .1f, 0, -.012f), new Vector3(.16f, height + .02f, .05f), PanelMaterial("Spine", spine), false);
        if (legs)
        {
            // A free-standing board rests on two brass posts that reach the floor of a room whose origin is floor level.
            float bottom = -height * .5f, floor = -position.y;
            if (bottom - floor > .3f)
                for (int s = -1; s <= 1; s += 2)
                    Box(panel, "Board_Post", new Vector3(s * width * .36f, (bottom + floor) * .5f, .08f), new Vector3(.14f, bottom - floor, .14f), gold, false);
        }
        if (string.IsNullOrEmpty(title))
            return TextBlock(panel, "Body", new Vector3(.1f, 0, -.012f), body, width * .88f, height - .18f, em, text, TextAnchor.MiddleLeft);
        TextBlock(panel, "Title", new Vector3(.1f, height * .5f - .34f, -.012f), title, width * .86f, .62f, 40, GoldText, TextAnchor.MiddleLeft);
        // The body reaches up to the title's box. A 1.5 m board gives it .8 m, a little over two lines of 30 em: the
        // shorter body it had once was one canvas unit short of a second line, and the line was cut off whole.
        return TextBlock(panel, "Body", new Vector3(.1f, -.3f, -.012f), body, width * .88f, height - .7f, em, text, TextAnchor.UpperLeft);
    }

    // Riddle and teaching boards are written in a light tint of their own spine colour.
    private static Color Tint(Color spine) { return Color.Lerp(spine, Color.white, .62f); }

    // A reading desk in front of a menu: a slanted ink panel on two brass posts, knee to waist high so the
    // button rows behind it stay in view. The returned Text is the menu's info line.
    private static Text Lectern(Transform parent, string name, Vector3 position, float width, Color spine)
    {
        Transform desk = Group(parent, name, position);
        for (int s = -1; s <= 1; s += 2) Box(desk, "DeskPost", new Vector3(s * width * .4f, .24f, .1f), new Vector3(.12f, .48f, .12f), gold, false);
        // Top edge leaning away from the reader, face tilted up toward a standing visitor.
        return Board(desk, "DeskPanel", new Vector3(0, .74f, 0), new Vector3(38f, 0, 0), "", "", width, 1.24f, spine, false, 26);
    }

    // How far off the words of the route can be read: a thing to press shows within six metres, a room's riddle
    // within nine, a room's name within ten. And how tall they are: the words of a control 16 em, read at six metres
    // and pressed from four and a half; a riddle 30 em, as the body of a board was, read from nine; a room's name
    // 20 em, read from ten. Smaller than these a Chinese character is a blur at the distance it first shows at (the
    // first walk of this round set the riddles at 10 em and then at 20, and they were too small both times).
    public const float PressReach = 6f, NoteReach = 9f, TitleReach = 10f;
    private const int PressEm = 16, NoteEm = 30;

    // Words in the air, in no frame: a thin dark outline keeps them readable over bright ground and foliage, and
    // they are of the world, so a wall still hides them. Registered with the prompts driver (SLHPrompts), which
    // turns them to the reader about their upright and shows them within `reach`. One line of this font is 48 canvas
    // units whatever the size, which is em / 80 metres; the box holds `lines` of them and a little more.
    private static Text FloatText(Transform parent, string name, Vector3 at, string text, float width, float height, int em, Color colour, float reach)
    {
        Text line = TextBlock(parent, name, at, text, width, height, em, colour, TextAnchor.MiddleCenter);
        Outline outline = line.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, .8f); outline.effectDistance = new Vector2(1.1f, -1.1f);
        PromptTexts.Add(line); PromptReach.Add(reach);
        return line;
    }

    // A thing to press in the route, as words in the air: an invisible volume that takes the press wherever the eye
    // or a hand rests on the thing or on its words, and the words over it. The words are the caption, which the
    // authority may rewrite, and VRChat's own Use prompt.
    // The width a caller gives is for glyphs of 10 em, and grows with the glyphs. The words hang under the volume,
    // unless `wordsParent` is given: for a thing whose volume goes away while its name should stay.
    // `strike`: a thing of the world that a held blade strikes in VR, and the blow is the press (SLHWeapon): a
    // mechanism node, an anvil, the fire, a boundary lamp, a cache. What is only words is pressed, never struck.
    private static SLHInteraction Prompt(Transform parent, string name, Vector3 volumeAt, Vector3 volumeSize, Vector3 wordsAt, string caption,
        int action, int argument, int chapter, float radius, float width, int lines, Color colour, Transform wordsParent = null, bool strike = false)
    {
        GameObject zone = Group(parent, name, volumeAt).gameObject;
        BoxCollider collider = zone.AddComponent<BoxCollider>(); collider.size = volumeSize; collider.isTrigger = true;
        SLHInteraction interaction = Proxy<SLHInteraction>(zone);
        interaction.game = game; interaction.player = player; interaction.action = action; interaction.argument = argument;
        interaction.chapter = chapter; interaction.clickZone = true; interaction.interactionRadius = radius; interaction.strike = strike;
        // Both parents are unturned groups, so the words keep their place whichever they hang under: their place is
        // given in the parent's space, as the volume's is.
        Transform words = wordsParent != null ? wordsParent : zone.transform;
        Vector3 wordsLocal = words.InverseTransformPoint(parent.TransformPoint(wordsAt));
        interaction.caption = FloatText(words, "Words", wordsLocal, caption, width * PressEm / 10f, lines * PressEm / 80f + .06f, PressEm, colour, PressReach);
        return interaction;
    }

    // How wide and how many lines a hint needs at a size, in either wording: the wider and the longer of the two,
    // so that the note holds the wording the reader switches to. A CJK character, a full-width mark or an arrow is
    // one em, a space a third, any other Latin character a little over half, and an eighth to spare. The scene
    // validator lays both wordings out with the font's own metrics in the box this gives.
    private static void MeasureHint(int kind, int chapter, int em, out float width, out int lines)
    {
        bool was = game.localPlayer != null && game.localPlayer.explicitHints;
        if (game.localPlayer != null) game.localPlayer.explicitHints = false;
        string riddle = game.Hint(kind, chapter, -1);
        if (game.localPlayer != null) game.localPlayer.explicitHints = true;
        string plain = game.Hint(kind, chapter, -1);
        if (game.localPlayer != null) game.localPlayer.explicitHints = was;
        lines = 1; width = 0f;
        foreach (string text in new[] { riddle, plain })
        {
            if (text == null) continue;
            string[] rows = text.Split('\n');
            if (rows.Length > lines) lines = rows.Length;
            foreach (string row in rows)
            {
                float ems = 0f;
                foreach (char c in row) ems += c > 0x2E7F || (c >= 0x2190 && c <= 0x21FF) ? 1f : c == ' ' ? .34f : .56f;
                if (ems > width) width = ems;
            }
        }
        width = width * em / 120f * 1.12f + .2f;
    }

    // A note in the air: the riddle or the rule of a place, in no frame, turning to the reader and read within
    // `reach`. Registered as the hint boards are, so that the authority rewrites it in the reader's wording.
    private static Text HintNote(Transform parent, string name, Vector3 at, int kind, int chapter, Color colour, float reach)
    {
        float width; int lines;
        MeasureHint(kind, chapter, NoteEm, out width, out lines);
        Text note = FloatText(parent, name, at, game.Hint(kind, chapter, -1), width, lines * NoteEm / 80f + .06f, NoteEm, colour, reach);
        RegisterHint(note, kind, chapter);
        return note;
    }

    // The sign over a camp menu: a gold name plate carried by two posts outside the button rows.
    private static void Sign(Transform parent, string name, Vector3 position, string title, float span)
    {
        Transform sign = Group(parent, name, position);
        for (int s = -1; s <= 1; s += 2) Box(sign, "SignPost", new Vector3(s * span * .5f, 1.55f, 0), new Vector3(.16f, 3.1f, .16f), gold, false);
        Label(sign, "SignPlate", new Vector3(0, 3.25f, 0), title, span + 1.2f, 1f, 40, default(Vector3), true, null, GoldText);
    }

    // Button styles: 0 progress (jade), 1 forging (ember), 2 leaving (slate), 3 mechanism (chapter accent),
    // 4 loadout (tide), 5 collectible (violet), 6 danger. Add 10 for a two-line caption.
    private static Color ButtonColour(int style, int chapter)
    {
        int colour = style >= 10 ? style - 10 : style;
        if (colour == 1) return new Color(.70f, .35f, .15f);
        if (colour == 2) return new Color(.31f, .35f, .41f);
        if (colour == 3) return RegionColors[Mathf.Clamp(chapter, 1, 7)];
        if (colour == 4) return new Color(.17f, .47f, .60f);
        if (colour == 5) return new Color(.41f, .34f, .66f);
        if (colour == 6) return new Color(.66f, .21f, .17f);
        return new Color(.24f, .58f, .37f);
    }

    private static Material ButtonMaterial(int style, int chapter)
    {
        int colour = style >= 10 ? style - 10 : style;
        if (colour == 3) return SLHGeneratedArt.Material("Chapter" + chapter + "_Accent", RegionColors[Mathf.Clamp(chapter, 1, 7)], .12f);
        return colour == 0 ? green : PanelMaterial("Button", ButtonColour(style, chapter));
    }

    // `height` of 0 picks the usual height of the style; a smaller value makes a low button that leaves what stands
    // behind it in view (mechanism nodes).
    // A button is built like a small board seen from the front: a brass frame flush with its face, a band in the
    // colour of what it does, a dark inlay the caption sits on, and the caption in front of that. The frame is a
    // flat gold rather than the metallic brass of the boards, which turns grey wherever it mirrors the dark camp.
    private static SLHInteraction Button(Transform parent, string name, Vector3 position, string caption, int action, int argument = 0, int chapter = 0, Vector3 angles = default(Vector3), int style = 0, float width = 1.8f, float height = 0f)
    {
        bool tall = style >= 10;
        if (height <= 0f) height = tall ? .9f : .65f;
        Transform root = Group(parent, name, position); root.localRotation = Quaternion.Euler(angles);
        Color colour = ButtonColour(style, chapter);
        Box(root, "UseSurface", Vector3.zero, new Vector3(width, height, .2f), ButtonMaterial(style, chapter), true);
        Box(root, "UseRim", new Vector3(0, 0, -.072f), new Vector3(width + .1f, height + .1f, .06f), buttonRim, false);
        Box(root, "UseFace", new Vector3(0, 0, -.11f), new Vector3(width, height, .04f), ButtonMaterial(style, chapter), false);
        Box(root, "UseInlay", new Vector3(0, 0, -.135f), new Vector3(width - .14f, height - .14f, .02f),
            PanelMaterial("Inlay", Color.Lerp(InkBack, colour, .3f)), false);
        // The caption box always holds one line: legacy UI.Text drops a whole line it cannot fit, and a line of this
        // font is 48 canvas units whatever the scale, so a low button keeps a box of its own rather than shrinking.
        Text text = TextBlock(root, "Label", new Vector3(0, 0, -.157f), caption, width - .2f, Mathf.Max(height - .16f, .37f), 24, IvoryText, TextAnchor.MiddleCenter);
        // Put the adapter on the same object as the collider; VRC rays must hit its backing UdonBehaviour.
        GameObject surface = root.Find("UseSurface").gameObject;
        SLHInteraction interaction = Proxy<SLHInteraction>(surface);
        interaction.game = game; interaction.player = player; interaction.action = action; interaction.argument = argument;
        interaction.chapter = chapter; interaction.interactionRadius = 3f; interaction.caption = text;
        return interaction;
    }

    // An invisible trigger that stands for something large and clickable and carries the press of its button, so
    // that the whole thing answers where the eye or a hand rests on it. It is found by a ray and never by being
    // entered: SLHPlayer's click rule only counts a trigger that is a click zone.
    private static SLHInteraction ClickZone(Transform parent, string name, Vector3 position, Vector3 size, int action, int argument, string prompt, int chapter = 0, float radius = 4.5f)
    {
        GameObject zone = Group(parent, name, position).gameObject;
        BoxCollider collider = zone.AddComponent<BoxCollider>(); collider.size = size; collider.isTrigger = true;
        SLHInteraction interaction = Proxy<SLHInteraction>(zone);
        interaction.game = game; interaction.player = player; interaction.action = action; interaction.argument = argument;
        interaction.clickZone = true; interaction.interactionRadius = radius; interaction.chapter = chapter; interaction.prompt = prompt;
        return interaction;
    }

    private static void Trigger(Transform parent, string name, Vector3 position, Vector3 size, int action, int chapter, int onlyStage = -1)
    {
        Transform root = Group(parent, name, position);
        BoxCollider collider = root.gameObject.AddComponent<BoxCollider>(); collider.size = size; collider.isTrigger = true;
        SLHInteraction interaction = Proxy<SLHInteraction>(root.gameObject);
        interaction.game = game; interaction.player = player; interaction.action = action;
        interaction.chapter = chapter; interaction.triggerOnEnter = true; interaction.interactionRadius = 4f; interaction.onlyStage = onlyStage;
    }

    // Lantern instance; position is local to the parent.
    private static void Lamp(Transform parent, Vector3 position, Material palette = null, float height = 2.6f)
    {
        LanternPost(parent, position, 0f, height / 2.5f);
    }

    private static void Bench(Transform parent, Vector3 position, float angle = 0f)
    {
        Transform t = Group(parent, "RestBench_" + serial++, position); t.localRotation = Quaternion.Euler(0, angle, 0);
        Box(t, "Seat", new Vector3(0, .45f, 0), new Vector3(2.5f, .16f, .7f), wood);
        for (int i = -1; i <= 1; i += 2) Box(t, "Leg", new Vector3(i * .9f, .2f, 0), new Vector3(.16f, .4f, .55f), stone);
    }

    private static void Arrow(Transform parent, Vector3 position, Vector3 direction, Material material = null)
    {
        GameObject arrow = Part(parent, "RouteArrow_" + serial++, "Arrow", position, new Vector3(1.2f, 1f, 2.1f), material ?? gold);
        arrow.transform.localRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z).normalized, Vector3.up);
    }
}
#endif
