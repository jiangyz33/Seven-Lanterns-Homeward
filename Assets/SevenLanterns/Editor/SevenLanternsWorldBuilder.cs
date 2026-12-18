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
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

/// <summary>Rebuildable original graybox, never a hand-authored scene YAML file.</summary>
public static partial class SevenLanternsWorldBuilder
{
    public const string ScenePath = "Assets/SevenLanterns/Scenes/Generated/SevenLanternsHomeward.unity";
    public const string GeneratorVersion = "2026.12.16.1";
    private static GameObject world, persistent;
    private static SLHGame game;
    private static SLHPlayer player;
    private static SLHWeapon weapon;
    private static Font font;
    private static Material stone, dark, gold, green, glow, wood, warning, white;
    private static readonly List<UdonSharpBehaviour> Proxies = new List<UdonSharpBehaviour>();
    private static readonly List<Text> Boards = new List<Text>();
    private static readonly List<int> BoardChapters = new List<int>();
    private static GameObject[] regions, gates, shortcuts, nodeOff, nodeOn, bossNodeOff, bossNodeOn, collectibles;
    private static Transform[] checkpoints, arenas, encounters, nodes, bossNodes;
    private static int serial;
    private static bool generationWaitingForUdon;
    private static double generationWaitStarted;

    [MenuItem("Seven Lanterns/Build Playable World")]
    public static void BuildPlayableWorld()
    {
        if (!CanGenerate(false)) return;
        if (generationWaitingForUdon) return;
        EnsureUdonProgramAssets();
        generationWaitStarted = EditorApplication.timeSinceStartup;
        generationWaitingForUdon = true;
        EditorApplication.update -= BuildWhenUdonReady;
        EditorApplication.update += BuildWhenUdonReady;
        EditorUtility.DisplayProgressBar("Seven Lanterns", "Waiting for UdonSharp programs to upgrade and compile...", 0.1f);
    }

    // Unity.exe -batchmode -projectPath <project> -executeMethod SevenLanternsWorldBuilder.BuildBatch -quit -logFile <log>
    public static void BuildBatch()
    {
        if (!CanGenerate(true)) throw new InvalidOperationException("Scene generation refused.");
        EnsureUdonProgramAssets();
        if (!UdonProgramsReady())
            throw new InvalidOperationException("UdonSharp program assets need an Editor upgrade pass. Open Unity and run Seven Lanterns → Build Playable World first.");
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
            && ProgramReady<SLHInteraction>(current);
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
            string message = "Save your scene changes before rebuilding Seven Lanterns. The generator will not save or discard unrelated edits. Dirty scene: " + s.name;
            if (batch) throw new InvalidOperationException(message);
            EditorUtility.DisplayDialog("Seven Lanterns — unsaved scene", message, "Keep editing");
            return false;
        }
        return true;
    }

    private static void BuildWorld()
    {
        SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
        Scene generated = default(Scene);
        try
        {
            SLHGeneratedArt.Begin();
            EnsureUdonProgramAssets();
            SLHGeneratedArt.Folder("Assets/SevenLanterns/Scenes/Generated");
            font = SLHGeneratedArt.ChineseFont();
            Proxies.Clear(); Boards.Clear(); BoardChapters.Clear(); serial = 0;
            generated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(generated);
            // Only replace this generator's saved scene, never an arbitrary active scene.
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded != generated && loaded.path == ScenePath) EditorSceneManager.CloseScene(loaded, true);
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
            Required(game, "globalBoards", Boards.ToArray());
            Required(game, "globalBoardChapters", BoardChapters.ToArray());
            game.worldBoard = Boards[0];
            for (int c = 1; c <= 7; c++) regions[c].SetActive(false);
            // All field assignments happen before serializing proxies. Networking stays outside region roots.
            SerializeProxies();
            AssetDatabase.SaveAssets();
            Physics.SyncTransforms();
            SLHSceneValidator.Validate(generated, true);
            if (!EditorSceneManager.SaveScene(generated, ScenePath))
                throw new InvalidOperationException("Unity did not save the generated scene at " + ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Seven Lanterns] Built and validated " + ScenePath + ". 8 regions, 56 rooms, 7 complete encounter/forge/puzzle/boss loops; " + Proxies.Count + " serialized UdonSharp proxies. Existing unrelated scenes remain open and untouched.");
        }
        catch
        {
            if (generated.IsValid() && generated.isLoaded) EditorSceneManager.CloseScene(generated, true);
            EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            throw;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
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
        EnsureUdonProgramAsset<SLHInteraction>(folder);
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
                if (prompt != null) prompt.stringValue = interaction.caption != null ? interaction.caption.text : "交互 / Use";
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

    private static void AddBoard(int chapter, Text board)
    {
        Boards.Add(board);
        BoardChapters.Add(chapter);
    }

    private static void PrepareMaterials()
    {
        stone = SLHGeneratedArt.Material("JadeLimestone", new Color(.34f, .44f, .38f));
        dark = SLHGeneratedArt.Material("DeepGreen", new Color(.055f, .13f, .12f));
        gold = SLHGeneratedArt.Material("BrushedGold", new Color(.82f, .59f, .23f), .08f, .55f);
        green = SLHGeneratedArt.Material("LanternGreen", new Color(.19f, .48f, .32f));
        glow = SLHGeneratedArt.Material("WarmLantern", new Color(1f, .77f, .34f), .65f);
        wood = SLHGeneratedArt.Material("DarkTimber", new Color(.28f, .19f, .105f));
        warning = SLHGeneratedArt.Material("TelegraphAmber", new Color(1f, .34f, .08f), .4f);
        white = SLHGeneratedArt.Material("Ivory", new Color(.9f, .91f, .77f));
    }

    private static void SetupLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.46f, .58f, .56f);
        RenderSettings.ambientEquatorColor = new Color(.32f, .4f, .34f);
        RenderSettings.ambientGroundColor = new Color(.2f, .25f, .2f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.14f, .22f, .2f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 110f; RenderSettings.fogEndDistance = 210f;
        RenderSettings.skybox = null;
        Light sun = Group(world.transform, "Sun_NoRealtimeShadows").gameObject.AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.05f;
        sun.color = new Color(1f, .91f, .74f); sun.shadows = LightShadows.None;
        sun.transform.rotation = Quaternion.Euler(43f, -32f, 0f);
        RenderSettings.sun = sun;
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
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        if (collider)
        {
            if (meshName == "Block") go.AddComponent<BoxCollider>();
            else
            {
                MeshCollider mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = SLHGeneratedArt.Mesh(meshName);
            }
        }
        return go;
    }

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool collider = true)
    { return Part(parent, name, "Block", position, size, material, collider); }

    private static Text Label(Transform parent, string name, Vector3 position, string text, float width = 4f, float height = 1.5f, int size = 34, Vector3 angles = default(Vector3), bool backing = true)
    {
        Transform panel = Group(parent, name, position); panel.localRotation = Quaternion.Euler(angles);
        if (backing) Box(panel, "Board_Back", new Vector3(0, 0, .045f), new Vector3(width + .14f, height + .14f, .09f), dark, false);
        GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(panel, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width * 120f, height * 120f); rect.localScale = Vector3.one / 120f;
        // Legacy UI Text embeds the imported CJK font; no runtime OS font lookup or TMP dependency.
        GameObject textObject = new GameObject("ChineseText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        Text label = textObject.GetComponent<Text>(); label.font = font; label.fontSize = size;
        label.text = text; label.color = new Color(.98f, .94f, .78f);
        label.alignment = TextAnchor.MiddleCenter; label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate; label.raycastTarget = false;
        RectTransform tr = label.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(10f, 6f); tr.offsetMax = new Vector2(-10f, -6f);
        return label;
    }

    private static SLHInteraction Button(Transform parent, string name, Vector3 position, string caption, int action, int argument = 0, int chapter = 0, Vector3 angles = default(Vector3))
    {
        Transform root = Group(parent, name, position); root.localRotation = Quaternion.Euler(angles);
        Box(root, "UseSurface", Vector3.zero, new Vector3(1.8f, .65f, .22f), green, true);
        Text text = Label(root, "Label", new Vector3(0, 0, -.14f), caption, 1.75f, .62f, 26, default(Vector3), false);
        // Put the adapter on the same object as the collider; VRC rays must hit its backing UdonBehaviour.
        GameObject surface = root.Find("UseSurface").gameObject;
        SLHInteraction interaction = Proxy<SLHInteraction>(surface);
        interaction.game = game; interaction.player = player; interaction.action = action; interaction.argument = argument;
        interaction.chapter = chapter; interaction.interactionRadius = 3f; interaction.caption = text;
        return interaction;
    }

    private static void Trigger(Transform parent, string name, Vector3 position, Vector3 size, int action, int chapter)
    {
        Transform root = Group(parent, name, position);
        BoxCollider collider = root.gameObject.AddComponent<BoxCollider>(); collider.size = size; collider.isTrigger = true;
        SLHInteraction interaction = Proxy<SLHInteraction>(root.gameObject);
        interaction.game = game; interaction.player = player; interaction.action = action;
        interaction.chapter = chapter; interaction.triggerOnEnter = true; interaction.interactionRadius = 4f;
    }

    private static void Lamp(Transform parent, Vector3 position, Material palette = null, float height = 2.6f)
    {
        Transform t = Group(parent, "Lantern_" + serial++, position);
        Part(t, "Foot", "HexColumn", new Vector3(0, .16f, 0), new Vector3(.7f, .32f, .7f), stone);
        Part(t, "Stem", "Column", new Vector3(0, height * .45f, 0), new Vector3(.14f, height * .9f, .14f), gold);
        Part(t, "Lantern", "HexColumn", new Vector3(0, height, 0), new Vector3(.57f, .7f, .57f), palette ?? glow);
        Part(t, "Cap", "Cone", new Vector3(0, height + .48f, 0), new Vector3(.85f, .32f, .85f), gold);
    }

    private static void Tree(Transform parent, Vector3 position, Material leaves, float size = 1f)
    {
        Transform t = Group(parent, "LowPolyTree_" + serial++, position); t.localScale = Vector3.one * size;
        Part(t, "Trunk", "Column", new Vector3(0, 1.3f, 0), new Vector3(.62f, 2.6f, .62f), wood, true);
        Part(t, "CrownA", "Orb", new Vector3(0, 3.3f, 0), new Vector3(3.4f, 3.5f, 3.4f), leaves);
        Part(t, "CrownB", "Orb", new Vector3(.9f, 3f, .2f), new Vector3(2.3f, 2.5f, 2.3f), leaves);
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
