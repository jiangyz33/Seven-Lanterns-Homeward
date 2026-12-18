#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using VRCStationComponent = VRC.SDK3.Components.VRCStation;

public static class SLHSceneValidator
{
    public static void Validate(Scene scene, bool throwOnError)
    {
        List<string> errors = new List<string>();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Fail(errors, "Generated scene is invalid or not loaded.");
            Complete(errors, throwOnError);
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        GameObject[] worldRoots = roots.Where(root => root.name.StartsWith("SevenLanterns_Generated_", StringComparison.Ordinal)).ToArray();
        if (worldRoots.Length != 1)
        {
            Fail(errors, "Expected exactly one generated world root; found " + worldRoots.Length + ".");
            Complete(errors, throwOnError);
            return;
        }

        GameObject world = worldRoots[0];
        SLHGame[] games = world.GetComponentsInChildren<SLHGame>(true);
        if (games.Length != 1)
        {
            Fail(errors, "Expected exactly one SLHGame authority; found " + games.Length + ".");
            Complete(errors, throwOnError);
            return;
        }
        SLHGame game = games[0];

        Require(game.combat != null, errors, "SLHGame.combat is not wired.");
        Require(game.localPlayer != null, errors, "SLHGame.localPlayer is not wired.");
        if (game.combat != null) Require(game.combat.game == game, errors, "SLHCombat.game does not reference the authority.");
        if (game.localPlayer != null) Require(game.localPlayer.game == game, errors, "SLHPlayer.game does not reference the authority.");

        RequireArray(game.regionRoots, 8, "regionRoots", errors);
        RequireArray(game.checkpointSpawns, 21, "checkpointSpawns", errors);
        RequireArray(game.arenaCenters, 7, "arenaCenters", errors);
        RequireArray(game.encounterCenters, 21, "encounterCenters", errors);
        RequireArray(game.nodeAnchors, 56, "nodeAnchors", errors);
        RequireArray(game.bossNodeAnchors, 56, "bossNodeAnchors", errors);
        RequireArray(game.progressionGates, 21, "progressionGates", errors);
        RequireArray(game.shortcutBarriers, 7, "shortcutBarriers", errors);
        RequireArray(game.nodeUnsolvedVisuals, 56, "nodeUnsolvedVisuals", errors);
        RequireArray(game.nodeSolvedVisuals, 56, "nodeSolvedVisuals", errors);
        RequireArray(game.bossNodeUnsolvedVisuals, 56, "bossNodeUnsolvedVisuals", errors);
        RequireArray(game.bossNodeSolvedVisuals, 56, "bossNodeSolvedVisuals", errors);
        RequireArray(game.collectibleVisuals, 14, "collectibleVisuals", errors);
        RequireArray(game.globalBoards, 29, "globalBoards", errors);
        RequireLength(game.globalBoardChapters, game.globalBoards == null ? 29 : game.globalBoards.Length, "globalBoardChapters", errors);
        Require(game.worldBoard != null, errors, "SLHGame.worldBoard is not wired.");
        if (game.globalBoards != null && game.globalBoardChapters != null && game.globalBoards.Length == game.globalBoardChapters.Length)
        {
            int[] chapterBoardCounts = new int[8];
            for (int i = 0; i < game.globalBoardChapters.Length; i++)
            {
                int boardChapter = game.globalBoardChapters[i];
                Require(boardChapter >= 0 && boardChapter <= 7, errors, "globalBoardChapters[" + i + "] must be 0..7.");
                if (boardChapter >= 0 && boardChapter <= 7) chapterBoardCounts[boardChapter]++;
            }
            Require(chapterBoardCounts[0] == 1, errors, "Expected one camp status board.");
            for (int chapter = 1; chapter <= 7; chapter++)
                Require(chapterBoardCounts[chapter] == 4, errors, "Chapter " + chapter + " must map four status boards.");
        }

        Require(game.campSpawn != null, errors, "Camp spawn is missing.");
        VRCSceneDescriptor descriptor = world.GetComponent<VRCSceneDescriptor>();
        Require(descriptor != null, errors, "VRC scene descriptor is missing from the generated world root.");
        if (descriptor != null)
        {
            Require(descriptor.spawns != null && descriptor.spawns.Length == 1 && descriptor.spawns[0] != null,
                errors, "VRC scene descriptor must have the single safe camp spawn.");
            Require(descriptor.ReferenceCamera != null && descriptor.ReferenceCamera.GetComponent<Camera>() != null,
                errors, "VRC scene descriptor must reference a camera for ClientSim.");
        }

        PipelineManager[] pipelineManagers = world.GetComponentsInChildren<PipelineManager>(true);
        Require(pipelineManagers.Length == 1,
            errors, "Generated scene must contain exactly one PipelineManager; found " + pipelineManagers.Length + ".");
        if (pipelineManagers.Length == 1)
        {
            Require(pipelineManagers[0].transform == world.transform,
                errors, "PipelineManager must be on the generated world root with VRCSceneDescriptor.");
            SerializedObject pipelineData = new SerializedObject(pipelineManagers[0]);
            SerializedProperty contentType = pipelineData.FindProperty("contentType");
            Require(contentType != null && contentType.intValue == (int)PipelineManager.ContentType.world,
                errors, "Generated PipelineManager must be marked as world content.");
            Require(string.IsNullOrEmpty(pipelineManagers[0].blueprintId),
                errors, "Generated PipelineManager must not contain a blueprint ID before an authorized SDK assignment.");
        }

        VRCStationComponent[] stations = world.GetComponentsInChildren<VRCStationComponent>(true)
            .Where(station => station.name.StartsWith("VRCStation_Seat_", StringComparison.Ordinal)).ToArray();
        Require(stations.Length == 4, errors, "Expected four camp stations; found " + stations.Length + ".");
        foreach (VRCStationComponent station in stations)
        {
            Require(station.stationEnterPlayerLocation != null && station.stationExitPlayerLocation != null,
                errors, "Station " + station.name + " is missing an enter or exit location.");
            UdonBehaviour stationBehaviour = station.GetComponent<UdonBehaviour>();
            Require(stationBehaviour != null && stationBehaviour.programSource != null,
                errors, "Station " + station.name + " has no serialized Udon station program.");
        }

        for (int region = 0; region < 8; region++)
            Require(game.regionRoots != null && region < game.regionRoots.Length && game.regionRoots[region] != null,
                errors, "regionRoots[" + region + "] is missing.");
        if (game.regionRoots != null && game.regionRoots.Length == 8)
        {
            for (int chapter = 1; chapter <= 7; chapter++)
            {
                GameObject region = game.regionRoots[chapter];
                if (region == null) continue;
                Transform[] rooms = region.GetComponentsInChildren<Transform>(true)
                    .Where(transform => transform.parent == region.transform && transform.name.StartsWith("Room_", StringComparison.Ordinal)).ToArray();
                Require(rooms.Length == 8, errors, "Chapter " + chapter + " must contain eight direct rooms; found " + rooms.Length + ".");
                for (int room = 0; room < 8; room++)
                    Require(rooms.Any(item => item.name.StartsWith("Room_" + room + "_", StringComparison.Ordinal)),
                        errors, "Chapter " + chapter + " is missing room " + room + ".");
            }
        }

        SLHEnemyView[] views = game.enemyViews;
        RequireArray(views, 7, "enemyViews", errors);
        if (views != null)
        {
            for (int i = 0; i < views.Length; i++)
            {
                SLHEnemyView view = views[i];
                Require(view != null, errors, "enemyViews[" + i + "] is missing.");
                if (view == null) continue;
                Require(view.game == game, errors, "Enemy view " + i + " does not reference the authority.");
                Require(view.enemyIndex == i, errors, "Enemy view " + i + " has the wrong pool index.");
                Require(view.model != null && view.chapterModels != null && view.chapterModels.Length == 7,
                    errors, "Enemy view " + i + " has incomplete chapter models.");
                Require(view.telegraph != null && view.telegraphLine != null && view.telegraphFan != null
                    && view.telegraphCircle != null && view.telegraphRing != null && view.telegraphCross != null,
                    errors, "Enemy view " + i + " has an incomplete attack telegraph set.");
            }
        }

        SLHInteraction[] interactions = world.GetComponentsInChildren<SLHInteraction>(true);
        int nodeInteractions = 0;
        int shortcutInteractions = 0;
        foreach (SLHInteraction interaction in interactions)
        {
            Require(interaction.game == game, errors, "Interaction " + interaction.name + " does not reference the authority.");
            Require(interaction.player == game.localPlayer, errors, "Interaction " + interaction.name + " does not reference the local player adapter.");
            Require(interaction.GetComponent<Collider>() != null, errors, "Interaction " + interaction.name + " has no collider on its Udon object.");
            Require(interaction.action >= 0 && interaction.action <= 22, errors, "Interaction " + interaction.name + " has an unknown action.");
            if (interaction.action == 6) nodeInteractions++;
            if (interaction.action == 21) Require(interaction.station != null, errors, "Station interaction " + interaction.name + " has no station.");
            if (interaction.action == 22)
            {
                shortcutInteractions++;
                Require(interaction.chapter >= 1 && interaction.chapter <= 7, errors, "Shortcut " + interaction.name + " has an invalid chapter.");
                Require(interaction.destination != null, errors, "Shortcut " + interaction.name + " has no destination.");
                if (interaction.destination != null && game.regionRoots != null && interaction.chapter < game.regionRoots.Length
                    && game.regionRoots[interaction.chapter] != null)
                    Require(interaction.destination.IsChildOf(game.regionRoots[interaction.chapter].transform),
                        errors, "Shortcut " + interaction.name + " points outside its chapter.");
            }
        }
        Require(nodeInteractions == 112, errors, "Expected 112 puzzle and Boss node interactions; found " + nodeInteractions + ".");
        Require(shortcutInteractions == 14, errors, "Expected 14 fixed shortcut interactions; found " + shortcutInteractions + ".");

        UdonSharpBehaviour[] proxies = world.GetComponentsInChildren<UdonSharpBehaviour>(true);
        foreach (UdonSharpBehaviour proxy in proxies)
        {
            try
            {
                UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
                Require(backing != null && backing.programSource != null, errors,
                    "UdonSharp proxy has no generated program: " + proxy.name + " (" + proxy.GetType().Name + ").");
            }
            catch (Exception error)
            {
                Fail(errors, "Could not inspect UdonSharp proxy " + proxy.name + ": " + error.Message);
            }
        }

        ValidateMainRoutes(scene, game, errors);
        Complete(errors, throwOnError);
    }

    private static void ValidateMainRoutes(Scene scene, SLHGame game, List<string> errors)
    {
        if (game.regionRoots == null || game.regionRoots.Length != 8) return;
        bool[] wasActive = new bool[8];
        for (int i = 0; i < 8; i++) if (game.regionRoots[i] != null) wasActive[i] = game.regionRoots[i].activeSelf;
        try
        {
            for (int chapter = 1; chapter <= 7; chapter++)
            {
                for (int other = 1; other < 8; other++)
                    if (game.regionRoots[other] != null) game.regionRoots[other].SetActive(other == chapter);
                GameObject region = game.regionRoots[chapter];
                if (region == null) continue;
                Physics.SyncTransforms();
                Transform[] all = region.GetComponentsInChildren<Transform>(true);
                Transform[] rooms = new Transform[8];
                for (int room = 0; room < 8; room++)
                {
                    rooms[room] = all.FirstOrDefault(item => item.parent == region.transform
                        && item.name.StartsWith("Room_" + room + "_", StringComparison.Ordinal));
                    if (rooms[room] == null) continue;
                    string floorName = "Floor_C" + chapter + "_R" + room;
                    Require(all.Any(item => item.parent == rooms[room] && item.name == floorName && item.GetComponent<Collider>() != null),
                        errors, "Chapter " + chapter + " room " + room + " has no collidable floor.");
                }

                for (int route = 0; route < 7; route++)
                {
                    if (rooms[route] == null || rooms[route + 1] == null) continue;
                    string routeName = "MainRoute_" + route + "_" + (route + 1);
                    Transform routeRoot = all.FirstOrDefault(item => item.parent == region.transform && item.name == routeName);
                    if (routeRoot == null)
                    {
                        Fail(errors, "Chapter " + chapter + " is missing " + routeName + ".");
                        continue;
                    }
                    Collider[] floors = routeRoot.GetComponentsInChildren<Collider>(true)
                        .Where(collider => collider.gameObject.name.StartsWith("Floor_", StringComparison.Ordinal)).ToArray();
                    Require(floors.Length > 0, errors, "Chapter " + chapter + " route " + route + " has no walkable floor collider.");
                    ValidateRouteSamples(scene, region, chapter, route, rooms[route].position, rooms[route + 1].position, errors);
                }
            }
        }
        finally
        {
            for (int i = 1; i < 8; i++) if (game.regionRoots[i] != null) game.regionRoots[i].SetActive(wasActive[i]);
            Physics.SyncTransforms();
        }
    }

    private static void ValidateRouteSamples(Scene scene, GameObject region, int chapter, int route, Vector3 a, Vector3 b, List<string> errors)
    {
        Vector3 delta = b - a;
        float radiusB = route + 1 == 7 ? 15f : 10f;
        List<Vector3[]> segments = new List<Vector3[]>();
        if (Mathf.Abs(delta.x) > .01f && Mathf.Abs(delta.z) > .01f)
        {
            Vector3 start = a + Vector3.right * Mathf.Sign(delta.x) * 9.8f;
            Vector3 elbow = new Vector3(b.x, a.y, a.z);
            Vector3 end = b - Vector3.forward * Mathf.Sign(delta.z) * (radiusB - .2f);
            segments.Add(new[] { a, start });
            segments.Add(new[] { start, elbow });
            segments.Add(new[] { elbow, end });
            segments.Add(new[] { end, b });
        }
        else
        {
            Vector3 direction = new Vector3(delta.x, 0, delta.z).normalized;
            Vector3 start = a + direction * 9.8f;
            Vector3 end = b - direction * (radiusB - .2f);
            segments.Add(new[] { a, start });
            segments.Add(new[] { start, end });
            segments.Add(new[] { end, b });
        }

        foreach (Vector3[] segment in segments)
        {
            float distance = Vector3.Distance(segment[0], segment[1]);
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .75f));
            for (int sample = 0; sample <= steps; sample++)
            {
                Vector3 point = Vector3.Lerp(segment[0], segment[1], sample / (float)steps);
                RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 4f, Vector3.down, 9f, ~0, QueryTriggerInteraction.Ignore);
                bool hasFloor = hits.Any(hit => hit.collider != null && hit.collider.enabled && !hit.collider.isTrigger
                    && hit.collider.gameObject.scene == scene && hit.collider.transform.IsChildOf(region.transform)
                    && hit.collider.gameObject.name.StartsWith("Floor_", StringComparison.Ordinal)
                    && Mathf.Abs(hit.point.y - point.y) <= .35f);
                if (!hasFloor)
                    Fail(errors, "Chapter " + chapter + " route " + route + " has a floor gap near " + point + ".");
            }
        }
    }

    private static void RequireLength(int[] values, int expected, string name, List<string> errors)
    {
        if (values == null || values.Length != expected)
            Fail(errors, name + " must contain " + expected + " entries.");
    }

    private static void RequireArray<T>(T[] values, int expected, string name, List<string> errors) where T : UnityEngine.Object
    {
        if (values == null || values.Length != expected)
        {
            Fail(errors, name + " must contain " + expected + " entries.");
            return;
        }
        for (int i = 0; i < values.Length; i++) Require(values[i] != null, errors, name + "[" + i + "] is missing.");
    }

    private static void Require(bool condition, List<string> errors, string message)
    {
        if (!condition) Fail(errors, message);
    }

    private static void Fail(List<string> errors, string message) { errors.Add(message); }

    private static void Complete(List<string> errors, bool throwOnError)
    {
        if (errors.Count == 0)
        {
            Debug.Log("[Seven Lanterns] Scene validation passed: references, Udon bindings, interactions, rooms and route floors.");
            return;
        }
        string report = "[Seven Lanterns] Scene validation found " + errors.Count + " error(s):\n - " + string.Join("\n - ", errors);
        Debug.LogError(report);
        if (throwOnError) throw new InvalidOperationException(report);
    }
}
#endif
