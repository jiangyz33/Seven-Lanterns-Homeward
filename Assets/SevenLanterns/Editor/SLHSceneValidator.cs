#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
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
        ValidateSpecies(game.combat, game.enemyViews, errors);
        if (game.localPlayer != null) Require(game.localPlayer.game == game, errors, "SLHPlayer.game does not reference the authority.");

        RequireArray(game.regionRoots, 8, "regionRoots", errors);
        RequireArray(game.checkpointSpawns, 21, "checkpointSpawns", errors);
        RequireArray(game.arenaCenters, 7, "arenaCenters", errors);
        RequireArray(game.encounterCenters, 21, "encounterCenters", errors);
        RequireArray(game.nodeAnchors, 56, "nodeAnchors", errors);
        RequireStations(game.bossNodeAnchors, "bossNodeAnchors", errors);
        RequireArray(game.progressionGates, 21, "progressionGates", errors);
        RequireArray(game.shortcutBarriers, 7, "shortcutBarriers", errors);
        RequirePuzzleNodes(game.nodeUnsolvedVisuals, "nodeUnsolvedVisuals", errors);
        RequirePuzzleNodes(game.nodeSolvedVisuals, "nodeSolvedVisuals", errors);
        RequireStations(game.bossNodeUnsolvedVisuals, "bossNodeUnsolvedVisuals", errors);
        RequireStations(game.bossNodeSolvedVisuals, "bossNodeSolvedVisuals", errors);
        RequireArray(game.collectibleVisuals, 14, "collectibleVisuals", errors);
        // One status board, and the camp's: the objective and the latest notice. The chapters have none: the HUD and
        // the wrist strip say the same, and a guardian's life and posture are read over its head.
        Require(game.worldBoard != null, errors, "SLHGame.worldBoard is not wired: the camp's status board.");
        if (game.worldBoard != null && ChapterOf(game, game.worldBoard.transform) != 0)
            Fail(errors, "The status board stands outside the camp: " + Path(game.worldBoard.transform) + ".");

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
            // The generator never assigns a world ID; it only carries one over from the previous build after an
            // authorized upload, and VRChat world IDs always start with "wrld_".
            Require(string.IsNullOrEmpty(pipelineManagers[0].blueprintId) || pipelineManagers[0].blueprintId.StartsWith("wrld_", StringComparison.Ordinal),
                errors, "Generated PipelineManager may only carry a world ID of the form wrld_… kept from the previous build.");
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
                // Every species' model (at its number less four; the three places of the last chapter's ordinary
                // creatures are empty, its road being earlier chapters' creatures) and the seven guardians after them,
                // with up to eight joints per model.
                bool models = view.model != null && view.chapterModels != null && view.chapterModels.Length == 35;
                if (models)
                    for (int m = 0; m < view.chapterModels.Length; m++)
                    {
                        if (m >= 24 && m <= 26) { if (view.chapterModels[m] != null) models = false; continue; }
                        if (view.chapterModels[m] == null || !view.chapterModels[m].transform.parent.Equals(view.model.transform)) models = false;
                    }
                Require(models, errors, "Enemy view " + i + " has incomplete models: every species at its number less four, the seven guardians at 28 to 34, and nothing at 24 to 26.");
                Require(view.skin != null && view.limbs != null && view.limbs.Length == 280 && view.limbRest != null && view.limbRest.Length == 280
                    && view.limbTurn != null && view.limbTurn.Length == 280 && view.limbGait != null && view.limbGait.Length == 35 && view.kits != null && view.kits.Length == 84,
                    errors, "Enemy view " + i + " has an incomplete joint rig.");
                Require(view.strikeFlash != null && view.strikeFlashShape != null && view.strikeDust != null && view.strikeFire != null && view.strikeShot != null
                    && view.strikeLine != null && view.vines != null && view.voice != null && view.voice.spatialBlend == 1f && !view.voice.playOnAwake
                    && view.soundRush != null && view.soundSweep != null && view.soundSlam != null && view.soundBlast != null && view.soundBurn != null,
                    errors, "Enemy view " + i + " has an incomplete attack kit: a flash, dust, fire, a shot, a line, vines and a voice with its five sounds.");
                Require(view.wound != null && !view.wound.enabled && view.shards != null && view.hurtSparks != null && view.hurtSmoke != null && view.soundShatter != null
                    && view.wound.sharedMaterial != null && view.wound.sharedMaterial.shader.name == SLHGeneratedArt.FxShaderName,
                    errors, "Enemy view " + i + " has an incomplete kit of damage: cracks of light dark to begin with, shards, sparks, smoke and the sound of coming apart.");
                if (view.strikeFlash != null && view.strikeShot != null) Require(!view.strikeFlash.gameObject.activeSelf && !view.strikeShot.gameObject.activeSelf,
                    errors, "Enemy view " + i + " must not show a flash or a shot before anything has struck.");
                Require(view.telegraph != null && view.telegraphLine != null && view.telegraphFan != null
                    && view.telegraphCircle != null && view.telegraphRing != null && view.telegraphCross != null
                    && view.telegraphLanes != null && !view.telegraphLanes.activeSelf && view.telegraphLanes.transform.Find("Lane0") != null
                    && view.telegraphLanes.transform.Find("Lane1") != null && view.telegraphLanes.transform.Find("Lane2") != null
                    && view.auraRing != null && !view.auraRing.activeSelf,
                    errors, "Enemy view " + i + " has an incomplete attack telegraph set: the line, the fan, the circle, the ring, the cross, the three lanes (hidden to begin with) and a storm orb's shell (hidden too).");
                // The three lanes each carry a material of their own: one is lit while the others wait.
                if (view.telegraphLanes != null && view.telegraphLanes.transform.Find("Lane0") != null && view.telegraphLanes.transform.Find("Lane1") != null && view.telegraphLanes.transform.Find("Lane2") != null)
                {
                    Renderer[] lanes = { view.telegraphLanes.transform.Find("Lane0").GetComponent<Renderer>(), view.telegraphLanes.transform.Find("Lane1").GetComponent<Renderer>(), view.telegraphLanes.transform.Find("Lane2").GetComponent<Renderer>() };
                    Require(lanes[0] != null && lanes[1] != null && lanes[2] != null && lanes[0].sharedMaterial != null && lanes[0].sharedMaterial != lanes[1].sharedMaterial && lanes[1].sharedMaterial != lanes[2].sharedMaterial,
                        errors, "Enemy view " + i + "'s three lanes must each have a renderer and a material of their own.");
                }
                // The plate over the model: one row with the name, a life bar and a posture bar, and the cast's place
                // with its ring and fourteen marks (the broken core, the seven guardian shapes, the keeper's charge, and the creatures' five).
                // Three bars and the ring clip their sprite, the ring runs out radially, the cast's place starts hidden,
                // and nothing on the plate is built to draw through a wall: the view draws it over the world only near
                // the reader (SLHEnemyView.PlateReach).
                Require(view.plate != null && view.label != null && view.healthRow != null && view.postureRow != null && view.statusRow != null
                    && view.healthText != null && view.postureText != null && view.tellTime != null && view.spine != null, errors, "Enemy view " + i + " has an incomplete plate.");
                Image[] plateBars = { view.healthFill, view.postureFill, view.castFill };
                for (int b = 0; b < plateBars.Length; b++)
                    if (plateBars[b] == null || plateBars[b].type != Image.Type.Filled || plateBars[b].sprite == null)
                        Fail(errors, "Enemy view " + i + " needs three filled bar Images that carry a sprite; bar " + b + " is not.");
                Require(view.castFill != null && view.castFill.fillMethod == Image.FillMethod.Radial360, errors, "The cast ring of enemy view " + i + " must be filled radially.");
                RequireArray(view.castIcons, 14, "SLHEnemyView.castIcons of view " + i, errors);
                if (view.castIcons != null && view.statusRow != null)
                    for (int m = 0; m < view.castIcons.Length && m < 14; m++)
                        Require(view.castIcons[m] != null && view.castIcons[m].transform.IsChildOf(view.statusRow.transform), errors, "Cast mark " + m + " of enemy view " + i + " is not under its cast's place.");
                if (view.statusRow != null) Require(!view.statusRow.activeSelf, errors, "The cast's place of enemy view " + i + " must start hidden; the view shows it.");
                Shader depth = Shader.Find(SLHGeneratedArt.InterfaceShaderName);
                if (depth != null)
                {
                    Require(view.overMaterial != null && view.overMaterial.shader == depth, errors, "Enemy view " + i + " needs the material that ignores depth, to draw its plate over the world near the reader.");
                    Text[] plateLines = { view.label, view.healthText, view.postureText, view.tellTime };
                    for (int l = 0; l < plateLines.Length; l++)
                        Require(plateLines[l] == null || plateLines[l].material == null || plateLines[l].material.shader != depth,
                            errors, "Line " + l + " of the plate of enemy view " + i + " must be built tested against the world: only the view draws it through it, near the reader.");
                }
                Require(SLHEnemyView.PlateReach == 15f, errors, "A plate is drawn over trees and walls within fifteen metres, and no further.");
                if (view.plate != null && view.statusRow != null && view.healthFill != null && view.label != null && view.tellTime != null)
                    // Every part belongs under the view's own root: a plate wired to a neighbour would hang over the
                    // wrong enemy and tell that enemy's state.
                    Require(view.plate.IsChildOf(view.transform) && view.statusRow.transform.IsChildOf(view.transform)
                        && view.healthFill.transform.IsChildOf(view.transform)
                        && view.label.transform.IsChildOf(view.transform) && view.tellTime.transform.IsChildOf(view.transform),
                        errors, "Every part of the plate of enemy view " + i + " must belong to that view's own root.");
                if (view.plate != null)
                {
                    // Every drawing of the plate is on the view's list, or one of them would be left behind when the
                    // plate is drawn over the world.
                    int drawings = view.plate.GetComponentsInChildren<Graphic>(true).Length;
                    Require(view.plateGraphics != null && view.plateGraphics.Length == drawings, errors, "SLHEnemyView.plateGraphics of enemy view " + i + " must list every drawing of its plate: " + (view.plateGraphics != null ? view.plateGraphics.Length : 0) + " of " + drawings + ".");
                    foreach (Image drawn in view.plate.GetComponentsInChildren<Image>(true))
                        Require(drawn.material == null || drawn.material.shader == null || drawn.material.shader.name == "UI/Default",
                            errors, drawn.name + " on the plate of enemy view " + i + " must be built tested against the world, not drawn through it.");
                }
            }
        }

        SLHInteraction[] interactions = world.GetComponentsInChildren<SLHInteraction>(true);
        int nodeInteractions = 0;
        int shortcutInteractions = 0;
        int[] campActions = new int[32];
        int[][] chapterActions = new int[8][];
        for (int c = 1; c <= 7; c++) chapterActions[c] = new int[32];
        foreach (SLHInteraction interaction in interactions)
        {
            Require(interaction.game == game, errors, "Interaction " + interaction.name + " does not reference the authority.");
            Require(interaction.player == game.localPlayer, errors, "Interaction " + interaction.name + " does not reference the local player adapter.");
            Require(interaction.GetComponent<Collider>() != null, errors, "Interaction " + interaction.name + " has no collider on its Udon object.");
            Require(interaction.action >= 0 && (interaction.action <= 15 || (interaction.action >= 17 && interaction.action <= 31)),
                errors, "Interaction " + interaction.name + " has an unknown action " + interaction.action + ".");
            // An entrance trigger starts the route on walk-in and carries no wording; every pressed control does,
            // a click zone included, whose wording is what VRChat shows while the eye rests on it.
            Require(interaction.triggerOnEnter || (interaction.clickZone && !string.IsNullOrEmpty(interaction.prompt))
                || (interaction.caption != null && !string.IsNullOrEmpty(interaction.caption.text)),
                errors, "Interaction " + interaction.name + " has no caption text.");
            // Every control stands inside the region it belongs to, including the forge words that pass their chapter as the argument.
            int owner = ChapterOf(game, interaction.transform);
            // A click zone without words of its own is a second skin of a control counted elsewhere: a gate's button
            // behind it, the departure's words, the guardian's words. The words in the air over the route are controls
            // themselves, volumes that take the press, and are counted.
            if (!(interaction.clickZone && interaction.caption == null) && owner >= 0 && owner <= 7 && interaction.action >= 0 && interaction.action < 32)
            {
                if (owner == 0) campActions[interaction.action]++;
                else chapterActions[owner][interaction.action]++;
            }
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
        // Six puzzle nodes in every chapter (42) and only the guardian stations each fight uses (28).
        Require(nodeInteractions == 70, errors, "Expected 70 node interactions, 42 puzzle and 28 guardian; found " + nodeInteractions + ".");
        Require(shortcutInteractions == 14, errors, "Expected 14 fixed shortcut interactions; found " + shortcutInteractions + ".");
        // What a held blade strikes in VR, and nothing else (SLHWeapon.StrikeFromBlade; 2026-12-27).
        ValidateStrikes(interactions, errors);
        // One of each camp control, and the same controls in every chapter.
        int[] campOnce = { 0, 1, 3, 9, 11, 12, 15, 26 };
        foreach (int action in campOnce) Require(campActions[action] == 1, errors, "The camp needs exactly one action " + action + " control; found " + campActions[action] + ".");
        Require(campActions[2] == 7, errors, "The camp needs seven chapter buttons; found " + campActions[2] + ".");
        Require(campActions[10] == 2 && campActions[20] == 4 && campActions[21] == 4, errors, "The camp needs two block controls, four pings and four seats.");
        int[] difficulty = { 0, 1, 2 };
        for (int i = 0; i < 3; i++)
        {
            bool difficultyFound = false;
            foreach (SLHInteraction interaction in interactions)
                if (interaction.action == 25 && interaction.argument == difficulty[i]) difficultyFound = true;
            Require(difficultyFound, errors, "The camp is missing the difficulty choice " + difficulty[i] + ".");
        }
        // The stele in the camp's far corner: twelve keys of action 31, one for each digit and for wipe and cut in, each
        // a solid pressed control with its caption, standing clear of every other control so that a hand going for one
        // never takes another.
        int steleKeys = 0; bool[] steleArguments = new bool[12];
        foreach (SLHInteraction interaction in interactions)
            if (interaction.action == 31)
            {
                steleKeys++;
                bool known = interaction.argument >= 0 && interaction.argument <= 11;
                Require(known && !steleArguments[Mathf.Clamp(interaction.argument, 0, 11)], errors, "Stele key " + interaction.name + " repeats an argument or has none: " + interaction.argument + ".");
                if (known) steleArguments[interaction.argument] = true;
                Require(!interaction.clickZone && ChapterOf(game, interaction.transform) == 0, errors, "Stele key " + interaction.name + " must be a pressed control in the camp.");
                Collider key = interaction.GetComponent<Collider>();
                Require(key != null && !key.isTrigger, errors, "Stele key " + interaction.name + " must be solid to the hand.");
            }
        Require(steleKeys == 12, errors, "The camp needs the stele's twelve keys; found " + steleKeys + ".");
        foreach (SLHInteraction key in interactions)
            if (key.action == 31)
                foreach (SLHInteraction other in interactions)
                    Require(ReferenceEquals(other, key) || other.action == 31 || Vector3.Distance(other.transform.position, key.transform.position) > 2.5f,
                        errors, "Stele key " + key.name + " stands within reach of " + other.name + ": a hand going for one might take the other.");
        SLHRedeemStele stele = game.localPlayer.stele;
        Require(stele != null && stele.game == game && stele.player == game.localPlayer, errors, "SLHPlayer.stele must be wired to the stele in the camp, and the stele to the authority and the player.");
        if (stele != null)
        {
            RequireArray(stele.places, 6, "SLHRedeemStele.places", errors);
            Require(stele.answer != null && stele.glow != null && stele.voice != null && stele.voice.spatialBlend == 1f && !stele.voice.playOnAwake
                && stele.keySound != null && stele.deniedSound != null && stele.givenSound != null,
                errors, "The stele needs its line for the answer, its light, a voice heard in the world, and its three sounds.");
            Require(stele.glow == null || stele.glow.shader.name == SLHGeneratedArt.FxShaderName, errors, "The stele's light must draw with the shader of marks, " + SLHGeneratedArt.FxShaderName + ".");
            Vector3 at = stele.transform.position;
            Require(Mathf.Abs(at.x) <= 38f && at.z >= -29f && at.z <= 43f, errors, "The stele stands outside the camp's floor: " + at.ToString("F1") + ".");
            Require(Vector3.Distance(at, game.steleAt) < 1.5f, errors, "SLHGame.steleAt must be where the stele stands: the authority takes a code only from beside it (" + game.steleAt.ToString("F1") + " against " + at.ToString("F1") + ").");
            if (stele.places != null) for (int i = 0; i < stele.places.Length; i++) Require(stele.places[i] != null, errors, "SLHRedeemStele.places[" + i + "] has no text.");
        }
        // Each chapter's lamp and its way home are pressable only once the guardian is quiet. Their volumes stand
        // together, out of the world to begin with; the authority brings them in at stage 8. Nothing else that is
        // pressed may stand among them, or it would be away with them.
        RequireArray(game.lampZones, 7, "lampZones", errors);
        if (game.lampZones != null && game.lampZones.Length == 7)
            for (int c = 1; c <= 7; c++)
            {
                GameObject use = game.lampZones[c - 1];
                if (use == null) continue;
                Require(!use.activeSelf, errors, "lampZones[" + (c - 1) + "] must be out of the world to begin with: the authority brings it in when the guardian is quiet.");
                Require(ChapterOf(game, use.transform) == c, errors, "lampZones[" + (c - 1) + "] must stand inside chapter " + c + ".");
                SLHInteraction lamp = RouteControl(interactions, game, "RepairBoundaryLamp:7:0", c), home = RouteControl(interactions, game, "ReturnAfterVictory:8:0", c);
                Require(lamp != null && home != null && lamp.transform.IsChildOf(use.transform) && home.transform.IsChildOf(use.transform),
                    errors, "lampZones[" + (c - 1) + "] must hold the lamp's two controls: 「» 修复界灯」 and its 「» 回营地」.");
                foreach (SLHInteraction interaction in interactions)
                    Require(interaction == lamp || interaction == home || !interaction.transform.IsChildOf(use.transform),
                        errors, "Control " + interaction.name + " stands among the lamp's volumes of chapter " + c + ", and would be away with them until the guardian is quiet.");
            }
        // The lamps: a halo about every lantern box, and each boundary lamp cold to begin with with a lit self out of
        // the world (2026-12-26).
        ValidateLamps(world, game, errors);
        // Every drawn thing that takes a texture lays it out: the ground pools did not, and were never drawn (2026-12-27).
        ValidateTextureCoordinates(world, errors);
        // No card of the backpack stands in the camp: it is a floating panel, checked with the interface below.
        foreach (SLHInteraction interaction in interactions)
            Require(interaction.action != 29 || ChapterOf(game, interaction.transform) < 0, errors, "Backpack card " + interaction.name + " stands inside a region; it belongs to the floating panel.");
        // Guardian stations per chapter: 3, 6, 3, 4, 3, 3, 6, on top of the six puzzle nodes.
        int[] chapterNodes = { 0, 9, 12, 9, 10, 9, 9, 12 };
        for (int c = 1; c <= 7; c++)
        {
            int[] counts = chapterActions[c];
            // Four "continue" controls: the departure's words, the walk-in trigger, the walk-in where the party
            // enters the mechanism's room and the guardian's words (three in the last chapter, whose mechanism lies
            // over rooms crossed before the forge). One forge, one refining, one lamp and three ways home, each a word
            // in the air over a volume that takes the press; two secrets and two shortcuts; and no quick-slot button,
            // the slots being a page of the backpack. The way from the forge to the mechanism is walked: no control of
            // its own.
            int continuations = c == 7 ? 3 : 4;
            Require(counts[3] == continuations && counts[4] == 1 && counts[5] == 1 && counts[6] == chapterNodes[c] && counts[7] == 1 && counts[8] == 3 && counts[13] == 0 && counts[17] == 2 && counts[22] == 2,
                errors, "Chapter " + c + " controls are incomplete: continue " + counts[3] + ", forge " + counts[4] + ", refine " + counts[5] + ", nodes " + counts[6]
                    + ", lamp " + counts[7] + ", camp " + counts[8] + ", slots " + counts[13] + ", collectibles " + counts[17] + ", shortcuts " + counts[22] + ".");
        }
        // The route's controls by name, action and argument: each is present exactly once in every chapter, under that
        // chapter's own region. The forge and the refining pass the chapter they belong to.
        for (int c = 1; c <= 7; c++)
        {
            string[] routeControls = { "StartEncounter:3:0", "EncounterEntryTrigger:3:0", "ReturnCamp_Entrance:8:0", "ForgeWeapon:4:" + c, "RefineWeapon:5:" + c,
                "BeginBoss:3:0", "ReturnCamp_Sanctuary:8:0", "RepairBoundaryLamp:7:0", "ReturnAfterVictory:8:0", "CollectCurrent:17:0",
                "CollectReturn:17:1", "ShortcutToForge:22:0", "ShortcutToSanctuary:22:0" };
            foreach (string control in routeControls)
                Require(RouteControl(interactions, game, control, c) != null, errors, "Chapter " + c + " needs exactly one control " + control.Replace(':', ' ') + ".");
            // The way from the forge to the mechanism is walked: no word to press at the forge's door, and (save in the
            // last chapter, whose mechanism lies over rooms crossed before the forge) a walk-in where the party enters
            // the mechanism's room.
            Require(RouteControl(interactions, game, "ContinueToPuzzle:3:0", c) == null, errors, "Chapter " + c + " still has a word to press on the way from the forge to the mechanism: it is walked.");
            SLHInteraction wayIn = RouteControl(interactions, game, "PuzzleEntryTrigger:3:0", c);
            if (c < 7) Require(wayIn != null, errors, "Chapter " + c + " needs a walk-in where the party enters the mechanism's room (PuzzleEntryTrigger).");
            else Require(wayIn == null, errors, "Chapter 7 lays its mechanism over rooms crossed before the forge: no walk-in there, the nodes bring the party on.");
            if (wayIn != null)
            {
                Require(wayIn.triggerOnEnter && !wayIn.clickZone && wayIn.caption == null, errors, "PuzzleEntryTrigger must be walked into, and carry no words: a word at the forge's door had to be found first, and nobody found it.");
                Require(wayIn.onlyStage == 4, errors, "PuzzleEntryTrigger must act from the forge's stage only (onlyStage 4): crossed again at the sanctuary's stage, the same request would wake the guardian.");
            }
        }

        ValidateInterface(world, game, game.localPlayer, interactions, errors);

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
        ValidateGround(world, game, errors);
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
                    Collider floor = all.Where(item => item.parent == rooms[room] && item.name == floorName)
                        .Select(item => item.GetComponent<Collider>()).FirstOrDefault(collider => collider != null);
                    if (floor != null)
                    {
                        // The fighting rooms are the wider ones; the floor must be as wide as RoomSize says, or the
                        // walls, the terrain and the routes were built to a measure the room no longer has.
                        Vector2 size = SevenLanternsWorldBuilder.RoomSize(room);
                        Require(Mathf.Abs(floor.bounds.size.x - size.x) < .05f && Mathf.Abs(floor.bounds.size.z - size.y) < .05f, errors,
                            "Chapter " + chapter + " room " + room + " has a floor " + floor.bounds.size.x.ToString("F1") + " by " + floor.bounds.size.z.ToString("F1")
                            + " m; it must be " + size.x + " by " + size.y + " m.");
                    }
                }

                // Every pair of rooms, neighbour or not, clears the other by two metres on at least one axis: a wider
                // fighting room must not grow into the room beyond its neighbour.
                for (int room = 0; room < 8; room++)
                    for (int other = room + 1; other < 8; other++)
                    {
                        if (rooms[room] == null || rooms[other] == null) continue;
                        Vector3 between = rooms[other].position - rooms[room].position;
                        float clearAcross = Mathf.Abs(between.x) - SevenLanternsWorldBuilder.RoomHalf(room, true) - SevenLanternsWorldBuilder.RoomHalf(other, true);
                        float clearDeep = Mathf.Abs(between.z) - SevenLanternsWorldBuilder.RoomHalf(room, false) - SevenLanternsWorldBuilder.RoomHalf(other, false);
                        Require(clearAcross >= 2f - .01f || clearDeep >= 2f - .01f, errors, "Chapter " + chapter + " rooms " + room + " and " + other
                            + " come closer than two metres (" + clearAcross.ToString("F1") + " m across, " + clearDeep.ToString("F1") + " m deep).");
                    }

                for (int route = 0; route < 7; route++)
                {
                    if (rooms[route] == null || rooms[route + 1] == null) continue;
                    // Along every axis the step moves, the two rooms clear each other by their walk.
                    Vector3 step = rooms[route + 1].position - rooms[route].position;
                    float walk = SevenLanternsWorldBuilder.WalkBetween(route, route + 1);
                    if (Mathf.Abs(step.x) > .01f)
                        Require(Mathf.Abs(step.x) + .01f >= SevenLanternsWorldBuilder.RoomHalf(route, true) + SevenLanternsWorldBuilder.RoomHalf(route + 1, true) + walk, errors,
                            "Chapter " + chapter + " rooms " + route + " and " + (route + 1) + " are " + Mathf.Abs(step.x).ToString("F1") + " m apart across; they need "
                            + (SevenLanternsWorldBuilder.RoomHalf(route, true) + SevenLanternsWorldBuilder.RoomHalf(route + 1, true) + walk).ToString("F1") + " m.");
                    if (Mathf.Abs(step.z) > .01f)
                        Require(Mathf.Abs(step.z) + .01f >= SevenLanternsWorldBuilder.RoomHalf(route, false) + SevenLanternsWorldBuilder.RoomHalf(route + 1, false) + walk, errors,
                            "Chapter " + chapter + " rooms " + route + " and " + (route + 1) + " are " + Mathf.Abs(step.z).ToString("F1") + " m apart deep; they need "
                            + (SevenLanternsWorldBuilder.RoomHalf(route, false) + SevenLanternsWorldBuilder.RoomHalf(route + 1, false) + walk).ToString("F1") + " m.");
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
                    ValidateRouteSamples(scene, region, chapter, route, rooms, errors);
                }
            }
        }
        finally
        {
            for (int i = 1; i < 8; i++) if (game.regionRoots[i] != null) game.regionRoots[i].SetActive(wasActive[i]);
            Physics.SyncTransforms();
        }
    }

    // Samples the walk between two neighbouring rooms for a floor under every step, and for the walk staying clear of
    // every other room: a corridor that ran across a third room would fence it off with its own invisible walls.
    private static void ValidateRouteSamples(Scene scene, GameObject region, int chapter, int route, Transform[] rooms, List<string> errors)
    {
        Vector3 a = rooms[route].position, b = rooms[route + 1].position;
        Vector3 delta = b - a;
        // The walk starts just inside the first room's rail and ends just inside the next one's, each by that room's
        // own extent along the way the walk goes. The stubs from a centre to its rail lie inside a room and do not count.
        bool across = Mathf.Abs(delta.x) > .01f && Mathf.Abs(delta.z) <= .01f;
        List<Vector3[]> segments = new List<Vector3[]>();
        List<bool> inside = new List<bool>();
        if (Mathf.Abs(delta.x) > .01f && Mathf.Abs(delta.z) > .01f)
        {
            Vector3 start = a + Vector3.right * Mathf.Sign(delta.x) * (SevenLanternsWorldBuilder.RoomHalf(route, true) - .2f);
            Vector3 elbow = new Vector3(b.x, a.y, a.z);
            Vector3 end = b - Vector3.forward * Mathf.Sign(delta.z) * (SevenLanternsWorldBuilder.RoomHalf(route + 1, false) - .2f);
            segments.Add(new[] { a, start }); inside.Add(true);
            segments.Add(new[] { start, elbow }); inside.Add(false);
            segments.Add(new[] { elbow, end }); inside.Add(false);
            segments.Add(new[] { end, b }); inside.Add(true);
        }
        else
        {
            Vector3 direction = new Vector3(delta.x, 0, delta.z).normalized;
            Vector3 start = a + direction * (SevenLanternsWorldBuilder.RoomHalf(route, across) - .2f);
            Vector3 end = b - direction * (SevenLanternsWorldBuilder.RoomHalf(route + 1, across) - .2f);
            segments.Add(new[] { a, start }); inside.Add(true);
            segments.Add(new[] { start, end }); inside.Add(false);
            segments.Add(new[] { end, b }); inside.Add(true);
        }

        for (int segment = 0; segment < segments.Count; segment++)
        {
            Vector3[] leg = segments[segment];
            float distance = Vector3.Distance(leg[0], leg[1]);
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .75f));
            for (int sample = 0; sample <= steps; sample++)
            {
                Vector3 point = Vector3.Lerp(leg[0], leg[1], sample / (float)steps);
                RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 4f, Vector3.down, 9f, ~0, QueryTriggerInteraction.Ignore);
                bool hasFloor = hits.Any(hit => hit.collider != null && hit.collider.enabled && !hit.collider.isTrigger
                    && hit.collider.gameObject.scene == scene && hit.collider.transform.IsChildOf(region.transform)
                    && hit.collider.gameObject.name.StartsWith("Floor_", StringComparison.Ordinal)
                    && Mathf.Abs(hit.point.y - point.y) <= .35f);
                if (!hasFloor)
                    Fail(errors, "Chapter " + chapter + " route " + route + " has a floor gap near " + point + ".");
                if (inside[segment]) continue;
                // The walk is five metres wide; none of it may lie over a third room.
                for (int other = 0; other < 8; other++)
                {
                    if (other == route || other == route + 1 || rooms[other] == null) continue;
                    Vector3 toRoom = point - rooms[other].position;
                    if (Mathf.Abs(toRoom.x) < SevenLanternsWorldBuilder.RoomHalf(other, true) + 2.5f
                        && Mathf.Abs(toRoom.z) < SevenLanternsWorldBuilder.RoomHalf(other, false) + 2.5f)
                        Fail(errors, "Chapter " + chapter + " route " + route + " runs over room " + other + " near " + point.ToString("F1") + ".");
                }
            }
        }
    }

    // 0 inside the camp, 1..7 inside a chapter region, -1 under the persistent root.
    private static int ChapterOf(SLHGame game, Transform transform)
    {
        if (game.regionRoots == null) return -1;
        for (Transform p = transform; p != null; p = p.parent)
            for (int c = 0; c < 8; c++)
                if (c < game.regionRoots.Length && game.regionRoots[c] != null && p == game.regionRoots[c].transform) return c;
        return -1;
    }

    // The interface contract: the lines in the air, the camp's boards, the words over the nodes and the forges,
    // menus, difficulty lamps, the HUD and its variety.
    private static void ValidateInterface(GameObject world, SLHGame game, SLHPlayer player, SLHInteraction[] interactions, List<string> errors)
    {
        ValidateFloatingLines(world, game, interactions, errors);

        // The words over each chapter's forge, its refining and its two shortcuts, by chapter, each the caption of its
        // own control: the authority rewrites them as the reader's stock and the party's progress change.
        string[] wordLists = { "forgeCaptions", "refineCaptions", "shortcutCaptions", "shortcutBackCaptions" };
        Text[][] words = { game.forgeCaptions, game.refineCaptions, game.shortcutCaptions, game.shortcutBackCaptions };
        string[] controls = { "ForgeWeapon", "RefineWeapon", "ShortcutToForge", "ShortcutToSanctuary" };
        int[] wordActions = { 4, 5, 22, 22 };
        for (int w = 0; w < words.Length; w++)
        {
            RequireArray(words[w], 7, "SLHGame." + wordLists[w], errors);
            if (words[w] == null || words[w].Length != 7) continue;
            for (int c = 1; c <= 7; c++)
            {
                SLHInteraction control = RouteControl(interactions, game, controls[w] + ":" + wordActions[w] + ":" + (w < 2 ? c : 0), c);
                Require(control != null && control.caption == words[w][c - 1], errors, wordLists[w] + "[" + (c - 1) + "] must be the words over chapter " + c + "'s " + controls[w] + ".");
            }
        }

        Require(game.hintCount > 0 && game.hintCount <= 80, errors, "hintCount must be 1..80.");
        RequireArray(game.hintBoards, game.hintCount, "hintBoards", errors);
        RequireLength(game.hintKinds, game.hintCount, "hintKinds", errors);
        RequireLength(game.hintChapters, game.hintCount, "hintChapters", errors);
        if (game.hintBoards != null && game.hintKinds != null && game.hintChapters != null
            && game.hintBoards.Length == game.hintCount && game.hintKinds.Length == game.hintCount && game.hintChapters.Length == game.hintCount)
        {
            for (int i = 0; i < game.hintCount; i++)
            {
                int kind = game.hintKinds[i], chapter = game.hintChapters[i];
                Require(kind >= 0 && kind <= 18 && kind != 16 && !Boardless(kind), errors, "hintKinds[" + i + "] must be 0..18 without 16 and without the kinds " + BoardlessKinds + ", which stand on no board.");
                Require(chapter >= 0 && chapter <= 7, errors, "hintChapters[" + i + "] must be 0..7.");
                if (ChapterHint(kind)) Require(chapter >= 1, errors, "Hint kind " + kind + " belongs to a chapter; hint " + i + " names chapter " + chapter + ".");
            }
            // Every kind has a board or a note, and every chapter carries each of its own kinds: the teasers on the
            // camp's seven gates, one to a chapter, and the rest as notes in the air.
            for (int kind = 0; kind <= 18; kind++)
            {
                if (kind == 16 || Boardless(kind)) continue;
                bool found = false;
                for (int i = 0; i < game.hintCount; i++) if (game.hintKinds[i] == kind) found = true;
                Require(found, errors, "No board or note carries hint kind " + kind + ".");
                if (!ChapterHint(kind)) continue;
                for (int c = 1; c <= 7; c++)
                {
                    bool present = false;
                    for (int i = 0; i < game.hintCount; i++) if (game.hintKinds[i] == kind && game.hintChapters[i] == c) present = true;
                    Require(present, errors, "Chapter " + c + " has no " + (kind == 1 ? "teaser on the camp's gate" : "note in the air") + " for hint kind " + kind + ".");
                }
            }
            // Five boards of the camp's own and the seven teasers in the camp, and six notes in every chapter; and
            // each where it speaks: a teaser at the gate of the chapter it names, a note inside the chapter it tells of.
            int campBoards = 0, teasers = 0;
            int[] chapterNotes = new int[8];
            for (int i = 0; i < game.hintCount; i++)
            {
                int kind = game.hintKinds[i], chapter = game.hintChapters[i];
                if (kind < 0 || kind > 18 || chapter < 0 || chapter > 7) continue;
                int where = game.hintBoards[i] != null ? ChapterOf(game, game.hintBoards[i].transform) : -2;
                if (kind == 1) { teasers++; Require(where == 0, errors, "The teaser for hint kind 1 and chapter " + chapter + " must stand in the camp, at that chapter's gate."); }
                else if (chapter == 0) { campBoards++; Require(where == 0, errors, "Hint " + i + " (kind " + kind + ") is the camp's and must stand in the camp."); }
                else
                {
                    chapterNotes[chapter]++;
                    Require(where == chapter, errors, "Hint " + i + " (kind " + kind + ") tells of chapter " + chapter + " and must hang inside it; it stands in region " + where + ".");
                }
            }
            Require(campBoards == 5, errors, "The camp carries five boards of its own; found " + campBoards + ".");
            Require(teasers == 7, errors, "The camp carries one teaser for each of the seven chapters on their gates; found " + teasers + ".");
            for (int c = 1; c <= 7; c++) Require(chapterNotes[c] == 6, errors, "Chapter " + c + " must carry six notes in the air; found " + chapterNotes[c] + ".");
        }

        // The words over the nodes, by index (chapter - 1) * 8 + node. The six puzzle nodes of a chapter fill its first
        // six places; the last two anchors carry the secret and the old echo, which name themselves. Only the guardian
        // stations a chapter's fight uses are built, and the other places of that list stay empty.
        if (game.nodeCaptions == null || game.nodeCaptions.Length != 56) Fail(errors, "nodeCaptions must contain 56 entries.");
        if (game.bossNodeCaptions == null || game.bossNodeCaptions.Length != 56) Fail(errors, "bossNodeCaptions must contain 56 entries.");
        if (game.nodeCaptions != null && game.nodeCaptions.Length == 56 && game.bossNodeCaptions != null && game.bossNodeCaptions.Length == 56)
        {
            for (int i = 0; i < 56; i++)
            {
                int node = i % 8;
                if (node < 6) Require(game.nodeCaptions[i] != null, errors, "nodeCaptions[" + i + "] is missing.");
                else Require(game.nodeCaptions[i] == null, errors, "nodeCaptions[" + i + "] names a node that is not pressed: only six puzzle nodes are pressed, and the secret and the old echo name themselves.");
                if (BossStationUsed(1 + i / 8, node)) Require(game.bossNodeCaptions[i] != null, errors, "bossNodeCaptions[" + i + "] is missing.");
                else Require(game.bossNodeCaptions[i] == null, errors, "bossNodeCaptions[" + i + "] names a guardian station the fight does not use.");
            }
        }
        foreach (SLHInteraction interaction in interactions)
        {
            if (interaction.action != 6 || interaction.caption == null || interaction.chapter < 1 || interaction.chapter > 7 || interaction.argument < 0) continue;
            // The volume that takes the press is "PuzzleNode_n" or "BossNode_n", standing on the anchor of its number.
            bool boss = interaction.name.StartsWith("BossNode_", StringComparison.Ordinal);
            bool puzzle = interaction.name.StartsWith("PuzzleNode_", StringComparison.Ordinal);
            Require(boss || puzzle, errors, "Node " + interaction.name + " is neither a puzzle nor a guardian node.");
            // Six puzzle nodes are pressed in a chapter, and only the guardian stations its fight uses.
            if (boss) Require(BossStationUsed(interaction.chapter, interaction.argument), errors, "Node " + interaction.name + " is a guardian station the fight of chapter " + interaction.chapter + " does not use.");
            else Require(interaction.argument < 6, errors, "Node " + interaction.name + " has argument " + interaction.argument + ": six puzzle nodes are pressed in a chapter.");
            if (!(boss ? BossStationUsed(interaction.chapter, interaction.argument) : puzzle && interaction.argument < 6)) continue;
            string anchor = (boss ? "BossNodeAnchor_" : "PuzzleNodeAnchor_") + interaction.argument, unsolved = "Unsolved_" + interaction.argument;
            Transform volume = interaction.transform.parent, look = volume != null ? volume.parent : null;
            // The volume that takes the press stands on the unsolved look of its anchor, and goes away with it; the
            // name hangs under the anchor, and stays.
            Require(volume != null && volume.name == unsolved && look != null && look.name == anchor, errors, "Node " + interaction.name + " does not stand on the unsolved look of its own anchor, " + anchor + "/" + unsolved + ".");
            Require(interaction.caption.transform.parent != null && interaction.caption.transform.parent.parent == look, errors, "The words over node " + interaction.name + " must hang under its anchor, not under the volume that goes away with the unsolved look.");
            Text expected = boss ? game.bossNodeCaptions[(interaction.chapter - 1) * 8 + interaction.argument] : game.nodeCaptions[(interaction.chapter - 1) * 8 + interaction.argument];
            Require(expected == interaction.caption, errors, "Node " + interaction.name + " does not register its words with the authority.");
        }

        // Each chapter gate is one press as a whole: an invisible click zone carries its chapter behind the button,
        // because whoever stands before the tall gate looks at its emblem or its sign and not at the button below. The
        // departure and the guardian's gate have such a zone too, behind the words in the air. Every other click zone is
        // the volume under words in the air inside a chapter; nothing else is one.
        bool[] zoned = new bool[8], departZoned = new bool[8], bossZoned = new bool[8];
        foreach (SLHInteraction interaction in interactions)
        {
            if (!interaction.clickZone || interaction.action == 29) continue;
            BoxCollider zone = interaction.GetComponent<BoxCollider>();
            Require(zone != null && zone.isTrigger && interaction.GetComponent<Renderer>() == null, errors, "Click zone " + interaction.name + " must be an invisible trigger volume.");
            if (interaction.action == 2 && interaction.argument >= 1 && interaction.argument <= 7) zoned[interaction.argument] = true;
            else if (interaction.action == 3 && interaction.chapter >= 1 && interaction.chapter <= 7
                && interaction.name == "StartEncounter_ClickZone") departZoned[interaction.chapter] = true;
            else if (interaction.action == 3 && interaction.chapter >= 1 && interaction.chapter <= 7
                && interaction.name == "BeginBoss_ClickZone") bossZoned[interaction.chapter] = true;
            else
            {
                Require(interaction.caption != null && ChapterOf(game, interaction.transform) >= 1, errors, "Click zone " + interaction.name + " must press a chapter gate, stand behind the departure's or the guardian's words, or be a volume under words in the air inside a chapter.");
                // And the words hang over their volume, where the eye that rests on the one rests on the other. Every
                // node's name was once set over the middle of its room instead: a validator that read only the
                // hierarchy passed it, and a photograph found it.
                if (zone != null && interaction.caption != null && interaction.caption.transform.parent != null)
                {
                    Vector3 over = interaction.caption.transform.parent.position - interaction.transform.position; over.y = 0f;
                    Require(over.magnitude <= Mathf.Max(zone.size.x, zone.size.z) * .5f + .6f, errors, "The words over " + interaction.name + " hang " + over.magnitude.ToString("F1") + " m from the middle of their volume, further than the volume reaches: an eye resting on the words would miss the volume.");
                }
            }
        }
        for (int c = 1; c <= 7; c++)
        {
            Require(zoned[c], errors, "The gate of chapter " + c + " has no click zone.");
            Require(departZoned[c], errors, "The departure sign of chapter " + c + " has no click zone.");
            Require(bossZoned[c], errors, "The guardian sign of chapter " + c + " has no click zone.");
        }

        RequireArray(game.difficultyCaptions, 3, "difficultyCaptions", errors);
        RequireArray(game.difficultyLamps, 3, "difficultyLamps", errors);
        Require(game.hintCaption != null, errors, "SLHGame.hintCaption is not wired.");
        bool toggleFound = false;
        foreach (SLHInteraction interaction in interactions)
        {
            if (interaction.action == 25 && interaction.argument >= 0 && interaction.argument < 3 && game.difficultyCaptions != null && game.difficultyCaptions.Length == 3)
                Require(game.difficultyCaptions[interaction.argument] == interaction.caption, errors, "Difficulty button " + interaction.argument + " does not register its caption.");
            if (interaction.action == 26) toggleFound = game.hintCaption == interaction.caption;
        }
        Require(toggleFound, errors, "The hint toggle does not register its caption with the authority.");

        ValidateBackpack(game, game.localPlayer, errors);

        // What the fights look like: the signatures of skills, drawn by every client from what the authority records.
        SLHCombatFX fx = player.combatFX;
        Require(fx != null && fx.game == game && fx.player == player, errors, "SLHPlayer.combatFX must be wired to the authority and the player.");
        if (fx != null)
        {
            RequireArray(fx.flashes, 12, "SLHCombatFX.flashes", errors);
            RequireArray(fx.discShapes, 6, "SLHCombatFX.discShapes", errors);
            RequireArray(fx.pillars, 3, "SLHCombatFX.pillars", errors);
            Require(fx.dome != null, errors, "SLHCombatFX.dome is not wired: the lantern's ward has no dome.");
            RequireArray(fx.lines, 6, "SLHCombatFX.lines", errors);
            RequireArray(fx.halos, 6, "SLHCombatFX.halos", errors);
            RequireArray(fx.travellers, 6, "SLHCombatFX.travellers", errors);
            RequireArray(fx.travellerSkins, 6, "SLHCombatFX.travellerSkins", errors);
            RequireArray(fx.trails, 6, "SLHCombatFX.trails", errors);
            RequireArray(fx.travellerShapes, 6, "SLHCombatFX.travellerShapes", errors);
            RequireArray(fx.sparks, 7, "SLHCombatFX.sparks", errors);
            RequireArray(fx.orbs, 7, "SLHCombatFX.orbs", errors);
            RequireArray(fx.motes, 7, "SLHCombatFX.motes", errors);
            Require(fx.whiteSparks != null && fx.smoke != null, errors, "SLHCombatFX needs its white sparks and its smoke.");
            RequireArray(fx.glows, 2, "SLHCombatFX.glows", errors);
            Require(fx.burst != null, errors, "SLHCombatFX.burst is not wired: the staff's burst has no light of its own.");
            RequireArray(fx.numberTexts, 10, "SLHCombatFX.numberTexts", errors);
            RequireArray(fx.numbers, 10, "SLHCombatFX.numbers", errors);
            Require(fx.huntMark != null && fx.voice != null && fx.soundBurst != null && fx.voice.spatialBlend == 1f && !fx.voice.playOnAwake,
                errors, "SLHCombatFX needs the hunter's mark, and a voice heard in the world for the staff's burst.");
            // The dangerous ground: sixteen places, each with a bubble's dome and a flame's fire, all hidden and cold to begin with.
            RequireArray(fx.hazardSkins, 16, "SLHCombatFX.hazardSkins", errors);
            RequireArray(fx.hazardDomes, 16, "SLHCombatFX.hazardDomes", errors);
            RequireArray(fx.hazardFire, 16, "SLHCombatFX.hazardFire", errors);
            Require(fx.hazardWaterSkin != null && fx.hazardHeatSkin != null, errors, "SLHCombatFX needs the two other skins of its domes: dangerous water's and a hot plate's.");
            if (fx.hazardSkins != null && fx.hazardDomes != null && fx.hazardFire != null)
                for (int h = 0; h < fx.hazardSkins.Length && h < 16 && fx.hazardSkins[h] != null && fx.hazardDomes[h] != null && fx.hazardFire[h] != null; h++)
                    Require(!fx.hazardSkins[h].gameObject.activeSelf && fx.hazardDomes[h].transform.IsChildOf(fx.hazardSkins[h]) && fx.hazardFire[h].transform.IsChildOf(fx.hazardSkins[h])
                        && !fx.hazardFire[h].isEmitting, errors, "Dangerous ground " + h + " must start hidden, its dome and its fire under its own skin, its fire not burning.");
            // The burst is heard where it lands: its source is moved to the mark. So the source may not be the object
            // the shapes hang from, or every shape set down in that same frame would be carried off with it. (They
            // were, once: the pillar of the burst stood twice as far out as the burst itself, and nobody saw it.)
            if (fx.voice != null)
            {
                Transform seat = fx.voice.transform;
                List<Component> placed = new List<Component>();
                foreach (Component shape in fx.flashes) placed.Add(shape);
                foreach (Component shape in fx.pillars) placed.Add(shape);
                foreach (Component shape in fx.lines) placed.Add(shape);
                foreach (Component shape in fx.halos) placed.Add(shape);
                foreach (Component shape in fx.travellers) placed.Add(shape);
                foreach (Component shape in fx.trails) placed.Add(shape);
                foreach (Component shape in fx.numbers) placed.Add(shape);
                if (fx.dome != null) placed.Add(fx.dome);
                if (fx.huntMark != null) placed.Add(fx.huntMark);
                string carried = "";
                foreach (Component shape in placed)
                    if (shape != null && shape.transform != seat && shape.transform.IsChildOf(seat) && carried == "") carried = shape.transform.name;
                Require(carried == "", errors, "The voice of the staff's burst sits on the object its shapes hang from (" + seat.name + ", with " + carried + " under it): it is moved to the mark, and would carry every shape set down in that frame away with it.");
            }
            // Every shape of light draws with the marks' shader, soft and strong enough to bloom, and each with a
            // material of its own, so that no shape's colour or power touches another's.
            Shader fxShader = Shader.Find(SLHGeneratedArt.FxShaderName);
            HashSet<string> fxMaterials = new HashSet<string>();
            bool fxOwn = true, fxHidden = true, fxLit = false;
            foreach (MeshRenderer flash in fx.flashes)
                if (flash != null)
                {
                    bool ready = flash.GetComponent<MeshFilter>() != null && flash.sharedMaterial != null && flash.sharedMaterial.shader == fxShader;
                    Require(ready && !flash.gameObject.activeSelf, errors, "A shape of the skill signatures must start hidden, with a shape and a material of the marks' shader: " + flash.name + ".");
                    if (ready) fxMaterials.Add(flash.sharedMaterial.name);
                }
            fxHidden &= !fx.dome.gameObject.activeSelf && !fx.huntMark.gameObject.activeSelf;
            if (fx.dome != null && fx.dome.sharedMaterial != null) { fxMaterials.Add(fx.dome.sharedMaterial.name); fxOwn &= fx.dome.sharedMaterial.shader == fxShader; }
            foreach (MeshRenderer pillar in fx.pillars) if (pillar != null)
            {
                fxHidden &= !pillar.gameObject.activeSelf;
                if (pillar.sharedMaterial != null) { fxMaterials.Add(pillar.sharedMaterial.name); fxOwn &= pillar.sharedMaterial.shader == fxShader; }
            }
            foreach (LineRenderer line in fx.lines) if (line != null)
            {
                fxHidden &= !line.enabled;
                if (line.sharedMaterial != null) { fxMaterials.Add(line.sharedMaterial.name); fxOwn &= line.sharedMaterial.shader == fxShader; }
            }
            foreach (LineRenderer halo in fx.halos) if (halo != null)
            {
                fxHidden &= !halo.enabled;
                if (halo.sharedMaterial != null) { fxMaterials.Add(halo.sharedMaterial.name); fxOwn &= halo.sharedMaterial.shader == fxShader; }
            }
            foreach (LineRenderer trail in fx.trails) if (trail != null) { fxHidden &= !trail.enabled; if (trail.sharedMaterial != null) { fxMaterials.Add(trail.sharedMaterial.name); fxOwn &= trail.sharedMaterial.shader == fxShader; } }
            foreach (Transform traveller in fx.travellers) if (traveller != null) fxHidden &= !traveller.gameObject.activeSelf;
            foreach (MeshRenderer skin in fx.travellerSkins) if (skin != null && skin.sharedMaterial != null) { fxMaterials.Add(skin.sharedMaterial.name); fxOwn &= skin.sharedMaterial.shader == fxShader; }
            Require(fxOwn, errors, "Every shape, line, streak and travelling light of the skill signatures must draw with " + SLHGeneratedArt.FxShaderName + ".");
            MeshRenderer huntSkin = fx.huntMark != null ? fx.huntMark.GetComponent<MeshRenderer>() : null;
            if (huntSkin != null && huntSkin.sharedMaterial != null) { fxMaterials.Add(huntSkin.sharedMaterial.name); fxOwn &= huntSkin.sharedMaterial.shader == fxShader; }
            else fxOwn = false;
            Require(fxOwn, errors, "The hunter's mark must draw with " + SLHGeneratedArt.FxShaderName + ".");
            Require(fxMaterials.Count >= 12 + 3 + 1 + 6 + 6 + 6 + 6 + 1, errors, "Every shape, line, streak and mark of the skill signatures must have a material of its own; " + fxMaterials.Count + " found.");
            Require(fxHidden, errors, "Nothing of the skill signatures may be showing before anything has been cast.");
            // What flies from the weapons that strike at a distance: twelve shots, each out of the world until it is
            // loosed, with its three things that fly, its ribbon of ten points, its sparks dropped by hand and never of
            // their own accord, its halo turned to the eye by the halo shader, a skin of the marks' shader for its bolt
            // and a glow of the halo shader, each its own; nothing on them to be pressed or struck.
            ValidateShots(fx, errors);
            // The lights: point lights with no shadows, dark until something lands; and never more than three of them
            // in the whole world, for they are the only realtime lights it has.
            Light[] lamps = { fx.burst, fx.glows[0], fx.glows[1] };
            foreach (Light lamp in lamps)
                Require(lamp != null && lamp.type == LightType.Point && lamp.shadows == LightShadows.None && lamp.intensity == 0f, errors, "A light of the skill signatures must be a point light without shadows, dark to begin with: " + (lamp != null ? lamp.name : "none") + ".");
            int lit = 0;
            foreach (Light lamp in UnityEngine.Object.FindObjectsOfType<Light>()) if (lamp.type == LightType.Point) lit++;
            Require(lit <= 3, errors, "The world may hold no more than the skill signatures' three point lights; " + lit + " found.");
            // The budget: no burst holds more than four hundred grains at once.
            foreach (ParticleSystem burst in fx.GetComponentsInChildren<ParticleSystem>(true))
                Require(burst.main.maxParticles <= 400, errors, "Burst " + burst.name + " may hold at most 400 grains at once; it holds " + burst.main.maxParticles + ".");
            if (fx.numbers != null) foreach (Transform number in fx.numbers) Require(number != null && !number.gameObject.activeSelf, errors, "A line of number text must start hidden.");
        }
        Require(player.hudRoot != null && player.hudText != null && player.objectiveText != null && player.partyText != null && player.weaponText != null
            && player.slotText != null && player.lootText != null && player.healthFill != null && player.focusFill != null && player.dashFill != null,
            errors, "The local HUD needs its root, six text lines and three bars.");
        // An Image without a sprite draws a full quad and ignores fillAmount.
        Image[] bars = { player.healthFill, player.focusFill, player.dashFill };
        for (int b = 0; b < bars.Length; b++)
            if (bars[b] == null || bars[b].type != Image.Type.Filled || bars[b].sprite == null)
                Fail(errors, "HUD bars must be filled Images that carry a sprite; bar " + b + " is not.");
        // The desktop view models stand between the eyes and the plate: a HUD drawn with a depth test would be covered
        // by the weapon in hand. Every bar and line must use the one material that ignores depth.
        Shader onTop = Shader.Find(SLHGeneratedArt.InterfaceShaderName);
        Text[] hudLines = { player.hudText, player.weaponText, player.slotText, player.lootText, player.objectiveText, player.partyText };
        bool allOnTop = onTop != null;
        foreach (Image bar in bars) allOnTop &= bar != null && bar.material != null && bar.material.shader == onTop;
        foreach (Text line in hudLines) allOnTop &= line != null && line.material != null && line.material.shader == onTop;
        Require(allOnTop, errors, "Every HUD bar and line must use the material of shader " + SLHGeneratedArt.InterfaceShaderName + ", which draws over the weapon in hand.");
        ValidatePartyPlates(game, player, onTop, errors);
        SLHWeapon weapon = player.weapon;
        Require(weapon != null, errors, "SLHPlayer.weapon is not wired.");
        if (weapon != null && weapon.weaponModels != null)
        {
            RequireArray(weapon.weaponModels, SLHGame.WeaponCount, "SLHWeapon.weaponModels", errors);
            if (weapon.weaponModels.Length == SLHGame.WeaponCount)
            {
                Require(weapon.weaponModels[SLHGame.RoundShield] != null && weapon.weaponModels[SLHGame.RoundShield].GetComponentInChildren<MeshFilter>(true) == null,
                    errors, "The round shield's id has no weapon: its place among the weapon models must be empty.");
                Require(weapon.weaponModels[SLHGame.Staff] != null && weapon.weaponModels[SLHGame.Staff].GetComponentInChildren<MeshFilter>(true) != null && !weapon.weaponModels[SLHGame.Staff].activeSelf,
                    errors, "The hidden staff needs a model of its own, hidden until it is called for.");
            }
        }
        RequireArray(player.remoteWeaponModels, 4 * SLHGame.WeaponCount, "SLHPlayer.remoteWeaponModels", errors);
        RequireArray(player.remoteWeaponRoots, 4, "SLHPlayer.remoteWeaponRoots", errors);
        // The left hand: a pickup of its own, as the weapon is, carrying the same seven shields on the local player,
        // and the seven on every party slot's view of the others, in the order the runtime picks them by.
        SLHShield shield = player.shield;
        VRCPickup shieldPickup = shield != null ? shield.GetComponent<VRCPickup>() : null;
        BoxCollider shieldGrip = shield != null ? shield.GetComponent<BoxCollider>() : null;
        Require(shield != null && shield.game == game && shield.player == player && shield.pickup == shieldPickup && shieldPickup != null
            && shieldPickup.pickupable && shieldPickup.AutoHold == VRCPickup.AutoHoldMode.Yes && shieldPickup.orientation == VRCPickup.PickupOrientation.Any
            && shieldPickup.ExactGrip == null && shieldPickup.GetComponent<Rigidbody>() != null && shieldGrip != null && shield.gameObject.layer == 13,
            errors, "The shield must be a free auto-hold pickup of its own, as the weapon is: wired to the authority and the player, with a grip collider, a rigid body and the VRChat Pickup layer.");
        Require(shieldGrip != null && Vector3.Distance(shieldGrip.size, new Vector3(.46f, .56f, .1f)) < .001f,
            errors, "The shield's grip collider must be the 0.46 × 0.56 × 0.10 m box a controller reaches for.");
        Require(shield != null && !shield.gameObject.activeSelf, errors, "The shield must be out of the world until one is equipped: the runtime brings it in (SLHShield.Wear).");
        Require(shield != null && shield.returnAfter > 0f && shield.returnAfter <= 3f && shield.waitOffset.x < -.15f && shield.waitOffset.x > -.4f
            && shield.waitOffset.y < -.05f && shield.waitOffset.y > -.35f && shield.waitOffset.z < -.12f && shield.waitOffset.z > -.4f,
            errors, "The shield must wait on the back, behind the left shoulder: to the left of the eyes, a little below them and well behind them, and come back there within a few seconds of being let go.");
        // Its face turned out from the back, and only a little tilted.
        Require(shield != null && Mathf.Abs(Mathf.Abs(shield.waitTurn.y) - 180f) < 1f && Mathf.Abs(shield.waitTurn.x) <= 20f && Mathf.Abs(shield.waitTurn.z) <= 20f,
            errors, "The waiting shield's face must be turned out from the back (a half turn about its upright), tilted no more than 20 degrees.");
        // Taken only by a hand that has reached back for it. The shield's box stands 0.22 m behind the eyes: a hand
        // held before the chest, 0.2 m before the body, is 0.37 m from it, and a hand at the rescue buckle on the left
        // hip 0.36 m. A proximity past those took the shield with the grip that was meant for a buckle or for nothing
        // at all (it was 1.2 m, beside the left hip); a hand reached back over the shoulder is within 0.1 m of the box.
        Require(shieldPickup != null && shieldPickup.proximity > 0f && shieldPickup.proximity <= .3f,
            errors, "The shield must be taken only by a hand reached back for it: its proximity must be at most 0.3 m; it is " + (shieldPickup != null ? shieldPickup.proximity.ToString("0.00") : "none") + ".");
        RequireArray(shield != null ? shield.models : null, 7, "SLHShield.models", errors);
        Require(shield != null && shield.items != null && shield.items.Length == 7 && shield.items[0] == SLHGame.RoundShield, errors, "SLHShield.items must name the seven shields a left hand can carry, the round shield first.");
        RequireArray(player.remoteOffHandRoots, 4, "SLHPlayer.remoteOffHandRoots", errors);
        RequireArray(player.remoteOffHandModels, 28, "SLHPlayer.remoteOffHandModels", errors);
        if (player.offHandItems != null && player.offHandItems.Length == 7)
        {
            Require(player.offHandItems[0] == SLHGame.RoundShield, errors, "SLHPlayer.offHandItems[0] must be the traveller's round shield: the first left-hand model is built for it.");
            for (int i = 0; i < 7; i++) Require(game.IsShield(player.offHandItems[i]), errors, "SLHPlayer.offHandItems[" + i + "] is not a shield.");
        }
        else Fail(errors, "SLHPlayer.offHandItems must contain the seven shields a left hand can carry.");
        // Sounds only the local player hears, from one plain two-dimensional source.
        AudioSource feedback = player.feedbackAudio;
        Require(feedback != null && !feedback.playOnAwake && feedback.spatialBlend == 0f, errors, "SLHPlayer.feedbackAudio must be one source that plays in two dimensions and not on awake.");
        AudioClip[] clips = { player.soundSwing, player.soundHit, player.soundSkill, player.soundBlock, player.soundHurt, player.soundDown,
            player.soundPickup, player.soundCollect, player.soundClick, player.soundLamp, player.soundDash, player.soundLevel };
        string[] clipNames = { "soundSwing", "soundHit", "soundSkill", "soundBlock", "soundHurt", "soundDown", "soundPickup", "soundCollect", "soundClick", "soundLamp", "soundDash", "soundLevel" };
        for (int i = 0; i < clips.Length; i++)
        {
            Require(clips[i] != null, errors, "SLHPlayer." + clipNames[i] + " has no clip.");
            // Decompressed and resident when the world loads: the first swing of a fight must not wait for a codec.
            if (clips[i] == null) continue;
            Require(clips[i].loadType == AudioClipLoadType.DecompressOnLoad && clips[i].channels == 1,
                errors, "SLHPlayer." + clipNames[i] + " must be a mono clip decompressed on load; found " + clips[i].loadType + " with " + clips[i].channels + " channel(s).");
        }

        // Experience and level: a place for each traveller's experience, a table of levels that climbs to the last, and
        // the experience bar of the HUD, a filled rule that carries a sprite.
        Require(game.xp != null && game.xp.Length == 4, errors, "SLHGame.xp must hold the experience of four travellers.");
        bool climbs = game.Level(0) == 1 && game.XpForLevel(1) == 0 && game.XpForLevel(2) > 0 && game.Level(game.XpForLevel(SLHGame.MaxLevel)) == SLHGame.MaxLevel;
        for (int l = 3; l <= SLHGame.MaxLevel; l++) climbs &= game.XpForLevel(l) > game.XpForLevel(l - 1) && game.Level(game.XpForLevel(l)) == l && game.Level(game.XpForLevel(l) - 1) == l - 1;
        Require(climbs, errors, "The table of levels must climb, a step at a time, from the first to the last (" + SLHGame.MaxLevel + "), each level read off the experience it asks for.");
        Require(player.xpFill != null && player.xpFill.type == Image.Type.Filled && player.xpFill.sprite != null, errors, "The HUD's experience bar (SLHPlayer.xpFill) must be a filled Image that carries a sprite.");

        // Controller scheme: the weapon is grabbed once and stays; three one-shot items hang on the belt.
        VRCPickup weaponPickup = weapon != null ? weapon.GetComponent<VRCPickup>() : null;
        Require(weaponPickup != null && weaponPickup.pickupable && weaponPickup.AutoHold == VRCPickup.AutoHoldMode.Yes
            && weaponPickup.GetComponent<Collider>() != null && weaponPickup.GetComponent<Rigidbody>() != null && weaponPickup.gameObject.layer == 13,
            errors, "The weapon must be an auto-hold pickup with a collider and a rigid body on the VRChat Pickup layer.");
        // The weapon is taken freely: VRChat's "Any" hold, which keeps the orientation the hand gives it, and no Exact
        // Grip to turn it. And it is not in the world until its owner calls for it.
        Require(weaponPickup != null && weaponPickup.orientation == VRCPickup.PickupOrientation.Any && weaponPickup.ExactGrip == null,
            errors, "The weapon must be held freely: VRChat's Any orientation and no Exact Grip.");
        Require(weapon != null && !weapon.gameObject.activeSelf && weapon.aura != null, errors, "The weapon must be out of the world until called for, with its aura of waiting light.");
        BoxCollider weaponGrip = weaponPickup != null ? weaponPickup.GetComponent<BoxCollider>() : null;
        Require(weaponGrip != null && Vector3.Distance(weaponGrip.size, new Vector3(.24f, .3f, .22f)) < .001f,
            errors, "The weapon's grip collider must be enlarged to 0.24 × 0.30 × 0.22 m for a controller to reach.");
        // A blade to strike with: the line the runtime holds against what it strikes runs from the guard to the tip,
        // which stands half a metre and more ahead of it; and a speed at which a touch is a blow, neither one a blade
        // at rest reaches nor one a slow cut falls short of.
        Require(weapon != null && weapon.bladeTip != null && weapon.bladeTip.IsChildOf(weapon.transform)
            && Vector3.Distance(weapon.bladeTip.position, weapon.transform.position) >= .5f,
            errors, "The weapon's bladeTip must be a child of the pickup, half a metre and more ahead of its guard: the blade held against what it strikes runs from the guard to it.");
        Require(weapon != null && weapon.strikeSpeed >= .2f && weapon.strikeSpeed <= 1.2f,
            errors, "SLHWeapon.strikeSpeed must be between 0.2 and 1.2 m/s: slower, a blade laid to rest on a thing would press it; faster, a slow cut would not count. It is " + (weapon != null ? weapon.strikeSpeed.ToString("0.00") : "not set") + ".");
        SLHGear[] belt = world.GetComponentsInChildren<SLHGear>(true);
        Require(belt.Length == 4, errors, "Expected four belt items, the potion, the slot buckle, the rescue buckle and the backpack's buckle; found " + belt.Length + ".");
        bool[] beltKinds = new bool[4];
        foreach (SLHGear item in belt)
        {
            if (item == null) continue;
            Require(item.kind >= 0 && item.kind <= 3, errors, "Belt item " + item.name + " has an unknown kind.");
            if (item.kind >= 0 && item.kind <= 3) beltKinds[item.kind] = true;
            Require(item.game == game && item.player == player, errors, "Belt item " + item.name + " does not reference the authority and the local player.");
            VRCPickup pickup = item.GetComponent<VRCPickup>();
            Require(pickup != null && pickup.pickupable && pickup.AutoHold == VRCPickup.AutoHoldMode.No && pickup == item.pickup,
                errors, "Belt item " + item.name + " must be a one-shot pickup without auto hold.");
            Require(item.GetComponent<Collider>() != null && item.GetComponent<Rigidbody>() != null && item.gameObject.layer == 13,
                errors, "Belt item " + item.name + " needs a collider and a rigid body on the VRChat Pickup layer.");
            Require(Mathf.Abs(item.hangOffset.y - .8f) < .001f, errors, "Belt item " + item.name + " must hang at the lowered 0.8 m hip height.");
            // The potion bottle hangs on the right hip and the three buckles on the left: at the front of the left hip
            // the bottle was within the reach of the grip that was meant for the backpack's buckle (2026-12-26).
            if (item.kind == 0)
                Require(item.hangOffset.x >= .2f && item.hangOffset.x <= .4f && item.hangOffset.z > .1f, errors, "The potion bottle hangs on the right hip, a little before it: its hangOffset is " + item.hangOffset + ".");
            else if (item.kind > 0)
                Require(item.hangOffset.x <= -.25f && item.hangOffset.z > -.3f && item.hangOffset.z < .1f, errors, "Belt item " + item.name + " is a buckle and hangs on the left hip: its hangOffset is " + item.hangOffset + ".");
        }
        for (int k = 0; k < 4; k++)
            Require(beltKinds[k], errors, "The belt is missing its " + (k == 0 ? "potion bottle" : k == 1 ? "quick-slot buckle" : k == 2 ? "rescue buckle" : "backpack buckle") + ".");
        foreach (SLHGear item in belt)
            if (item != null && item.kind == 3)
            {
                VRCPickup opener = item.GetComponent<VRCPickup>();
                Require(opener != null && opener.InteractionText != null && opener.InteractionText.Contains("行囊"), errors, "The backpack's buckle must say so while the hand rests on it: in VR nothing else stands before the traveller to say where the backpack is.");
                Require(item.hangOffset.x <= -.4f && Mathf.Abs(item.hangOffset.z) < .01f, errors, "The backpack's buckle hangs out from the left hip, clear of the three items the hand already knows.");
            }

        // One glyph size keeps the CJK atlas small; colour and face variety keep the interface from reading as one white wall.
        HashSet<Color> colours = new HashSet<Color>();
        HashSet<Material> faces = new HashSet<Material>();
        foreach (Text text in world.GetComponentsInChildren<Text>(true))
        {
            Require(text.font != null, errors, "Text " + text.name + " has no font.");
            Require(text.fontSize == 32, errors, "Text " + text.name + " uses font size " + text.fontSize + "; every text must use the single 32 px glyph size.");
            colours.Add(text.color);
            // A text that does not fit its box loses whole lines without a word. Every text the generator wrote is
            // laid out here as Unity lays it out at run time: a complete text is laid out through its last character
            // (and one past it), a cut-off one stops earlier. The wording a script writes later is checked by the
            // logic suite's board fit and in ClientSim.
            if (text.font != null && !string.IsNullOrEmpty(text.text))
            {
                TextGenerator layout = new TextGenerator();
                layout.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
                Require(layout.characterCount >= text.text.Length, errors, "Text " + Path(text.transform) + " does not fit its box: it is laid out only to character "
                    + layout.characterCount + " of " + text.text.Length + " 「" + text.text + "」");
            }
        }
        // A board or a note in the air is written twice: the riddle by the generator, the plain wording by the authority
        // when the reader asks for it. The second is laid out here as Unity lays it out at run time, in the box the
        // board or the note was given, so that none loses a line when its wording is turned. The notes in the air are
        // sized to hold both wordings; this is where that is read with the font's own metrics.
        if (game.localPlayer != null && game.hintBoards != null && game.hintKinds != null && game.hintChapters != null)
        {
            bool was = game.localPlayer.explicitHints;
            game.localPlayer.explicitHints = true;
            try
            {
                for (int i = 0; i < game.hintCount && i < game.hintBoards.Length && i < game.hintKinds.Length && i < game.hintChapters.Length; i++)
                {
                    Text note = game.hintBoards[i];
                    if (note == null || note.font == null) continue;
                    int kind = game.hintKinds[i], chapter = game.hintChapters[i];
                    string plain = game.Hint(kind, chapter, -1);
                    TextGenerator layout = new TextGenerator();
                    layout.Populate(plain, note.GetGenerationSettings(note.rectTransform.rect.size));
                    Require(layout.characterCount >= plain.Length, errors, "In plain wording, hint " + i + " (kind " + kind + ", chapter " + chapter + ") " + Path(note.transform)
                        + " does not fit its box: it is laid out only to character " + layout.characterCount + " of " + plain.Length + " 「" + plain + "」");
                }
            }
            finally { game.localPlayer.explicitHints = was; }
        }
        foreach (SLHInteraction interaction in interactions)
        {
            Renderer face = interaction.GetComponent<Renderer>();
            if (face != null) faces.Add(face.sharedMaterial);
        }
        Require(colours.Count >= 6, errors, "Interface text uses only " + colours.Count + " colours; at least six are expected.");
        // Only the camp has pressed slabs with a face of their own; the seven gates differ by the chapter they open.
        Require(faces.Count >= 7, errors, "The camp's buttons use only " + faces.Count + " face materials; at least seven are expected, one to a chapter's gate.");
    }

    // Teammates' plates: four, one a party slot, built under the persistent root and outside every chapter, out of the
    // world as they are built (the runtime stands one over the head of the player in its slot), on Ignore Raycast and
    // drawn whole over the world. Each is wired to its name, its state, its life bar and the bar's numbers, and its
    // boxes are wide enough for the longest of each, as the runtime writes them.
    private static void ValidatePartyPlates(SLHGame game, SLHPlayer player, Shader onTop, List<string> errors)
    {
        RequireArray(player.partyPlates, 4, "SLHPlayer.partyPlates", errors);
        RequireArray(player.partyNames, 4, "SLHPlayer.partyNames", errors);
        RequireArray(player.partyStates, 4, "SLHPlayer.partyStates", errors);
        RequireArray(player.partyHealthFills, 4, "SLHPlayer.partyHealthFills", errors);
        RequireArray(player.partyHealthTexts, 4, "SLHPlayer.partyHealthTexts", errors);
        if (player.partyPlates == null || player.partyPlates.Length != 4 || player.partyNames == null || player.partyStates == null
            || player.partyHealthFills == null || player.partyHealthTexts == null) return;
        for (int slot = 0; slot < 4; slot++)
        {
            Transform plate = player.partyPlates[slot];
            if (plate == null) continue;
            Require(!plate.gameObject.activeSelf, errors, "Teammate plate " + slot + " must be out of the world as it is built: the runtime shows it over the head of the player in its slot.");
            Require(ChapterOf(game, plate) == -1, errors, "Teammate plate " + slot + " must stand outside every chapter, under the persistent root.");
            Require(Mathf.Abs(plate.localScale.x - SLHPlayer.PartyPlateUnit) < .000001f && Mathf.Abs(plate.localScale.y - SLHPlayer.PartyPlateUnit) < .000001f
                && Mathf.Abs(plate.localScale.z - SLHPlayer.PartyPlateUnit) < .000001f,
                errors, "Teammate plate " + slot + " is built in millimetres, at SLHPlayer.PartyPlateUnit; its scale is " + plate.localScale + ".");
            Canvas skin = plate.GetComponent<Canvas>();
            Require(skin != null && skin.renderMode == RenderMode.WorldSpace, errors, "Teammate plate " + slot + " must be a world-space canvas.");
            Require(plate.GetComponentsInChildren<Collider>(true).Length == 0 && plate.GetComponentsInChildren<Button>(true).Length == 0
                && plate.GetComponentsInChildren<GraphicRaycaster>(true).Length == 0 && plate.GetComponent<VRCUiShape>() == null,
                errors, "Nothing on teammate plate " + slot + " is pressed: it must carry no collider, no button, no raycaster and no UI shape.");
            bool aside = true, over = onTop != null;
            foreach (Transform part in plate.GetComponentsInChildren<Transform>(true)) aside &= part.gameObject.layer == 2;
            Require(aside, errors, "Every part of teammate plate " + slot + " must be on Ignore Raycast, so that no pointer rests on it.");
            foreach (Image drawn in plate.GetComponentsInChildren<Image>(true)) over &= drawn.material != null && drawn.material.shader == onTop && !drawn.raycastTarget;
            foreach (Text line in plate.GetComponentsInChildren<Text>(true)) over &= line.material != null && line.material.shader == onTop && !line.raycastTarget;
            Require(over, errors, "Every image and line of teammate plate " + slot + " must use the material that draws over the world: a teammate is to be found behind a trunk as well as before one.");
            Image fill = slot < player.partyHealthFills.Length ? player.partyHealthFills[slot] : null;
            Require(fill != null && fill.type == Image.Type.Filled && fill.fillMethod == Image.FillMethod.Horizontal && fill.sprite != null && fill.transform.IsChildOf(plate),
                errors, "Teammate plate " + slot + " needs a filled life bar that carries a sprite and lies under the plate.");
            Text name = slot < player.partyNames.Length ? player.partyNames[slot] : null;
            Text state = slot < player.partyStates.Length ? player.partyStates[slot] : null;
            Text value = slot < player.partyHealthTexts.Length ? player.partyHealthTexts[slot] : null;
            Require(name != null && name.transform.IsChildOf(plate) && state != null && state.transform.IsChildOf(plate) && value != null && value.transform.IsChildOf(plate),
                errors, "Teammate plate " + slot + " must be wired to its name, its state and its life's numbers, each lying under the plate.");
            if (name == null || state == null || value == null || !name.transform.IsChildOf(plate)) continue;
            // The name runs from the left of its line and the other two end at the right of theirs.
            Require(name.alignment == TextAnchor.MiddleLeft && state.alignment == TextAnchor.MiddleRight && value.alignment == TextAnchor.MiddleRight,
                errors, "On teammate plate " + slot + " the name must stand at the left of its line, and the state and the numbers at the right of theirs.");
            // As the runtime writes them: a name cut to PartyPlateName characters of 44 mm, a state of five ("倒地 20 秒"),
            // and seven numbers ("110/110") of 38.
            Require(PartyPlateBox(name) >= SLHPlayer.PartyPlateName * 44f, errors, "The name's box on teammate plate " + slot + " must hold " + SLHPlayer.PartyPlateName + " characters of 44 mm; it is " + PartyPlateBox(name).ToString("0") + " mm.");
            Require(PartyPlateBox(state) >= 220f, errors, "The state's box on teammate plate " + slot + " must hold five characters of 44 mm, 「倒地 20 秒」; it is " + PartyPlateBox(state).ToString("0") + " mm.");
            Require(PartyPlateBox(value) >= 160f, errors, "The numbers' box on teammate plate " + slot + " must hold 「110/110」 at 38 mm; it is " + PartyPlateBox(value).ToString("0") + " mm.");
        }
        Require(player.partyPlateUp >= .2f && player.partyPlateUp <= .5f, errors, "A teammate's plate stands over their head, clear of it and still near: partyPlateUp is " + player.partyPlateUp + ".");
        Require(player.partyPlateRange >= 20f && player.partyPlateRange <= 60f, errors, "Teammates' plates are shown across a chapter's arena and no further: partyPlateRange is " + player.partyPlateRange + ".");
        Require(player.partyPlateNear >= 2f && player.partyPlateNear <= 6f && player.partyPlateMax >= 1.5f && player.partyPlateMax <= 4f,
            errors, "Teammates' plates keep their size near the reader and grow with the distance after that, to a bound: partyPlateNear is " + player.partyPlateNear + ", partyPlateMax " + player.partyPlateMax + ".");
    }

    // A line's box in millimetres: the canvas it was built in, at that canvas's own scale.
    private static float PartyPlateBox(Text line)
    {
        RectTransform box = line != null && line.transform.parent != null ? line.transform.parent.GetComponent<RectTransform>() : null;
        return box != null ? box.rect.width * box.localScale.x : 0f;
    }

    // What flies from the weapons that strike at a distance (SLHCombatFX.Loose): twelve shots, each out of the world
    // until it is loosed, with its three things that fly, its ribbon of ten points, its sparks dropped by hand and
    // never of their own accord, its halo turned to the eye by the halo shader, a skin of the marks' shader for its
    // bolt and a glow of the halo shader, each its own; nothing on them to be pressed or struck.
    private static void ValidateShots(SLHCombatFX fx, List<string> errors)
    {
        Shader marks = Shader.Find(SLHGeneratedArt.FxShaderName), halo = Shader.Find(SLHGeneratedArt.HaloShaderName), additive = Shader.Find(SLHGeneratedArt.AdditiveShaderName);
        RequireArray(fx.shots, SLHCombatFX.ShotCount, "SLHCombatFX.shots", errors);
        RequireArray(fx.shotArrows, SLHCombatFX.ShotCount, "SLHCombatFX.shotArrows", errors);
        RequireArray(fx.shotBolts, SLHCombatFX.ShotCount, "SLHCombatFX.shotBolts", errors);
        RequireArray(fx.shotDiscs, SLHCombatFX.ShotCount, "SLHCombatFX.shotDiscs", errors);
        RequireArray(fx.shotRibbons, SLHCombatFX.ShotCount, "SLHCombatFX.shotRibbons", errors);
        RequireArray(fx.shotSparks, SLHCombatFX.ShotCount, "SLHCombatFX.shotSparks", errors);
        RequireArray(fx.shotHalos, SLHCombatFX.ShotCount, "SLHCombatFX.shotHalos", errors);
        RequireArray(fx.shotSkins, SLHCombatFX.ShotCount, "SLHCombatFX.shotSkins", errors);
        RequireArray(fx.shotGlows, SLHCombatFX.ShotCount, "SLHCombatFX.shotGlows", errors);
        // What each shot is to press where it lands: a place for every shot, empty until one is loosed at a thing.
        Require(fx.shotPress != null && fx.shotPress.Length == SLHCombatFX.ShotCount, errors, "SLHCombatFX.shotPress must have a place for each of the " + SLHCombatFX.ShotCount + " shots.");
        if (fx.shots == null || fx.shots.Length != SLHCombatFX.ShotCount || fx.shotArrows == null || fx.shotBolts == null || fx.shotDiscs == null
            || fx.shotRibbons == null || fx.shotSparks == null || fx.shotHalos == null || fx.shotSkins == null || fx.shotGlows == null) return;
        HashSet<string> skins = new HashSet<string>(), glows = new HashSet<string>();
        bool sound = true;
        for (int i = 0; i < SLHCombatFX.ShotCount; i++)
        {
            Transform shot = fx.shots[i];
            if (shot == null) continue;
            bool ready = fx.shotArrows[i] != null && fx.shotArrows[i].transform.IsChildOf(shot) && !fx.shotArrows[i].activeSelf
                && fx.shotBolts[i] != null && fx.shotBolts[i].transform.IsChildOf(shot) && !fx.shotBolts[i].activeSelf
                && fx.shotDiscs[i] != null && fx.shotDiscs[i].transform.IsChildOf(shot) && !fx.shotDiscs[i].activeSelf
                && fx.shotHalos[i] != null && fx.shotHalos[i].IsChildOf(shot) && !fx.shotHalos[i].gameObject.activeSelf;
            Require(ready && !shot.gameObject.activeSelf, errors, "Shot " + i + " must start out of the world, with its arrow, its bolt, its shield and its halo under it and hidden: the runtime shows one of them when a shot is loosed (SLHCombatFX.LooseShot).");
            LineRenderer ribbon = fx.shotRibbons[i];
            if (ribbon != null && ribbon.sharedMaterial != null)
            {
                sound &= ribbon.transform.IsChildOf(shot) && !ribbon.enabled && ribbon.positionCount == 10 && ribbon.sharedMaterial.shader == additive && ribbon.sharedMaterial.mainTexture != null;
            }
            else sound = false;
            ParticleSystem sparks = fx.shotSparks[i];
            if (sparks != null)
            {
                ParticleSystem.EmissionModule emission = sparks.emission; ParticleSystem.MainModule main = sparks.main;
                Require(sparks.transform.IsChildOf(shot) && emission.rateOverTime.constantMax == 0f && emission.rateOverTimeMultiplier == 0f && !main.loop && main.maxParticles <= 200, errors, "The sparks of shot " + i + " must hang under the shot and be loosed by hand along the way: no rate of their own, no loop, at most two hundred grains.");
                ParticleSystemRenderer skin = sparks.GetComponent<ParticleSystemRenderer>();
                sound &= skin != null && skin.sharedMaterial != null && skin.sharedMaterial.mainTexture != null && skin.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else sound = false;
            if (fx.shotSkins[i] != null) { skins.Add(fx.shotSkins[i].name); sound &= fx.shotSkins[i].shader == marks; } else sound = false;
            if (fx.shotGlows[i] != null)
            {
                glows.Add(fx.shotGlows[i].name);
                sound &= fx.shotGlows[i].shader == halo && fx.shotGlows[i].mainTexture != null;
                MeshRenderer glow = fx.shotHalos[i] != null ? fx.shotHalos[i].GetComponent<MeshRenderer>() : null;
                sound &= glow != null && glow.sharedMaterial == fx.shotGlows[i] && glow.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else sound = false;
            Require(shot.GetComponentsInChildren<Collider>(true).Length == 0, errors, "Nothing on shot " + i + " is to be struck or pressed: no collider.");
            bool aside = true;
            foreach (Transform part in shot.GetComponentsInChildren<Transform>(true)) aside &= part.gameObject.layer == 2;
            Require(aside, errors, "Every part of shot " + i + " must be on Ignore Raycast.");
        }
        Require(sound, errors, "Every shot must draw its ribbon and its sparks from the light-pool texture, its bolt with the marks' shader and its halo with the halo shader, casting no shadow; its ribbon of ten points hidden to begin with.");
        Require(skins.Count == SLHCombatFX.ShotCount && glows.Count == SLHCombatFX.ShotCount, errors, "Every shot must have a skin and a glow of its own, to take the colour of the shot it flies: " + skins.Count + " skins, " + glows.Count + " glows.");
        Require(fx.shotSpeed > 0f && fx.shotLeast >= .04f && fx.shotLeast <= .15f && fx.shotMost >= .3f && fx.shotMost <= .8f && fx.shotRise >= 0f && fx.shotRise <= 2f,
            errors, "A shot flies at speed, is seen to leave the hand however near its mark and is not long on the way however far: shotSpeed " + fx.shotSpeed + ", shotLeast " + fx.shotLeast + ", shotMost " + fx.shotMost + ", shotRise " + fx.shotRise + ".");
    }

    // The lamps (2026-12-26): a halo about every lantern post's paper box, drawn with the halo shader from the light-pool
    // texture; and each chapter's boundary lamp standing cold to begin with, its lit self out of the world, with a
    // flame that burns past the bloom threshold, a halo, a pool of light and one drift of embers, both held by the
    // local mood, which shows one or the other.
    private static void ValidateLamps(GameObject world, SLHGame game, List<string> errors)
    {
        Shader haloShader = Shader.Find(SLHGeneratedArt.HaloShaderName);
        Require(haloShader != null && haloShader.isSupported, errors, "The halo shader " + SLHGeneratedArt.HaloShaderName + " is missing or failed to compile.");
        int posts = 0, haloes = 0; Material lampHalo = null;
        foreach (Transform part in world.GetComponentsInChildren<Transform>(true))
        {
            if (part.name != "LanternPost" || part.parent == null) continue;
            posts++;
            foreach (Transform near in part.parent)
            {
                if (near.name != "HaloQuad") continue;
                MeshRenderer glow = near.GetComponent<MeshRenderer>();
                if (glow == null || glow.sharedMaterial == null || glow.sharedMaterial.shader != haloShader) continue;
                if (Vector3.Distance(near.position, part.position + Vector3.up * 2.22f * part.localScale.y) > 1.2f * part.localScale.y + .3f) continue;
                lampHalo = glow.sharedMaterial; haloes++; break;
            }
        }
        Require(posts > 0 && haloes == posts, errors, "Every lantern post (" + posts + ") must have a halo about its lamp box, drawn with the halo shader; " + haloes + " have.");
        if (lampHalo != null)
            Require(lampHalo.HasProperty("_MainTex") && lampHalo.GetTexture("_MainTex") != null, errors, "A halo is drawn from the light-pool texture: the lanterns' halo has none.");
        SLHRegionMood mood = world.GetComponentInChildren<SLHRegionMood>(true);
        Require(mood != null && mood.game == game, errors, "The local atmosphere (SLHRegionMood) must be in the world and wired to the authority: it shows each lamp burning.");
        RequireArray(mood != null ? mood.litLamps : null, 7, "SLHRegionMood.litLamps", errors);
        RequireArray(mood != null ? mood.unlitLamps : null, 7, "SLHRegionMood.unlitLamps", errors);
        if (mood == null || mood.litLamps == null || mood.litLamps.Length != 7 || mood.unlitLamps == null || mood.unlitLamps.Length != 7) return;
        for (int c = 1; c <= 7; c++)
        {
            GameObject lit = mood.litLamps[c - 1], cold = mood.unlitLamps[c - 1];
            if (lit == null || cold == null) continue;
            Require(!lit.activeSelf && cold.activeSelf, errors, "The lamp of chapter " + c + " must stand cold to begin with: its lit self out of the world, its cold crystal in it.");
            Require(ChapterOf(game, lit.transform) == c && ChapterOf(game, cold.transform) == c && lit.transform.parent == cold.transform.parent, errors, "Both selves of the lamp of chapter " + c + " must stand in its arena, under the lamp.");
            Transform flameTransform = lit.transform.Find("BoundaryLampFlame");
            Material flame = flameTransform != null ? flameTransform.GetComponent<MeshRenderer>() != null ? flameTransform.GetComponent<MeshRenderer>().sharedMaterial : null : null;
            Require(flame != null && flame.IsKeywordEnabled("_EMISSION") && flame.GetColor("_EmissionColor").maxColorComponent > 1f, errors, "The lit lamp of chapter " + c + " must carry a flame that burns past the bloom threshold.");
            bool hasHalo = false, hasPool = false; int embers = 0;
            foreach (Transform part in lit.GetComponentsInChildren<Transform>(true))
            {
                MeshRenderer glow = part.GetComponent<MeshRenderer>();
                if (part.name == "HaloQuad" && glow != null && glow.sharedMaterial != null && glow.sharedMaterial.shader == haloShader) hasHalo = true;
                if (part.name == "PoolQuad" && glow != null) hasPool = true;
                if (part.GetComponent<ParticleSystem>() != null) embers++;
            }
            Require(hasHalo && hasPool && embers == 1, errors, "The lit lamp of chapter " + c + " must carry a halo, a pool of light on the ground and one drift of embers.");
            Require(cold.transform.Find("BoundaryLampCore") != null, errors, "The cold lamp of chapter " + c + " must carry its crystal.");
        }
    }

    // Every drawn thing that takes a texture must carry a texture coordinate of its own at each corner. The mesh builder
    // keeps material data in the UV channel unless a mesh is made Textured(): PoolQuad never was, so its four corners
    // all lay on one point of the light-pool texture, and that point is clear. Every pool of light on the ground — by
    // the camp fire, under every lantern post, in the corners of the rooms, under the tide bell — was out of the world
    // from the day it was made, though its renderer was on and its material right (found 2026-12-27, after the pools had
    // been looked for in photographs more than once). A textured mesh whose corners share one point draws one texel over
    // its whole face: it is held to the same rule.
    private static void ValidateTextureCoordinates(GameObject world, List<string> errors)
    {
        Dictionary<Mesh, bool> laid = new Dictionary<Mesh, bool>();
        List<string> bare = new List<string>();
        int bareCount = 0, textured = 0;
        foreach (MeshFilter filter in world.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;
            MeshRenderer drawn = filter.GetComponent<MeshRenderer>();
            if (mesh == null || drawn == null || !drawn.sharedMaterials.Any(skin => skin != null && skin.mainTexture != null)) continue;
            textured++;
            bool has;
            if (!laid.TryGetValue(mesh, out has))
            {
                Vector2[] uv = mesh.uv;
                has = mesh.vertexCount > 0 && uv != null && uv.Length == mesh.vertexCount && uv.Any(point => (point - uv[0]).sqrMagnitude > 1e-12f);
                laid[mesh] = has;
            }
            if (has) continue;
            bareCount++;
            if (bare.Count < 8) bare.Add(Path(filter.transform) + " (" + mesh.name + ", " + mesh.vertexCount + " corners, " + (mesh.uv == null ? 0 : mesh.uv.Length) + " coordinates)");
        }
        Require(textured > 0, errors, "Nothing in the world is drawn from a texture: the floors, the grass and the light pools are.");
        Require(bareCount == 0, errors, bareCount + " of " + textured + " drawn things take a texture but do not lay it out (no texture coordinate at each corner, or one point for all): " + string.Join("; ", bare) + (bareCount > bare.Count ? "; and " + (bareCount - bare.Count) + " more" : "") + ".");
    }

    // The ground as it is drawn. A floor's surface lies on the top of its slab, in metres, the size of the slab: it
    // once lay below the top in the slab's own units and kept the slab's scale, and came out hundreds of metres wide,
    // eight to a region, one through another and through the banks: on a desk that drew in a fixed order and passed
    // unseen, and in a headset the ground never stopped shimmering (measured in the built scene, 2026-12-23). And no
    // two surfaces of the ground lie within 4 mm of each other over the same ground, for two in one plane shimmer.
    private const float GroundCell = 4f, GroundStep = .2f, GroundClose = .004f;

    private class GroundSurface
    {
        public string name, owner;
        public List<Vector3[]> faces = new List<Vector3[]>();
        public Dictionary<long, List<int>> cellFaces = new Dictionary<long, List<int>>();
        public float low = 1e9f, high = -1e9f;
    }

    private static void ValidateGround(GameObject world, SLHGame game, List<string> errors)
    {
        // Every floor's surface: on the top of its slab, unscaled, and the slab's own size.
        int surfaces = 0;
        foreach (MeshFilter surface in world.GetComponentsInChildren<MeshFilter>(true))
        {
            if (surface.name != "FloorTop") continue;
            surfaces++;
            Transform slab = surface.transform.parent;
            Collider solid = slab != null ? slab.GetComponent<Collider>() : null;
            Mesh mesh = surface.sharedMesh;
            if (slab == null || solid == null || mesh == null) { Fail(errors, "Floor surface " + Path(surface.transform) + " has no slab with a collider under it."); continue; }
            Vector3 scale = surface.transform.lossyScale;
            Require(Mathf.Abs(scale.x - 1f) < .001f && Mathf.Abs(scale.y - 1f) < .001f && Mathf.Abs(scale.z - 1f) < .001f, errors, "Floor surface " + Path(surface.transform) + " is drawn at a scale of " + scale.ToString("F2") + ": its mesh is in metres and must be drawn unscaled, or it runs out under the ground far beyond its room.");
            float above = Vector3.Dot(surface.transform.position - slab.TransformPoint(new Vector3(0f, .5f, 0f)), slab.up);
            Require(Mathf.Abs(above) < .001f, errors, "Floor surface " + Path(surface.transform) + " lies " + (above * 1000f).ToString("F0") + " mm from the top of its slab: it is the floor the eye sees, and the feet stand on the slab's top.");
            Require(Mathf.Abs(mesh.bounds.size.x * scale.x - slab.localScale.x) < .01f && Mathf.Abs(mesh.bounds.size.z * scale.z - slab.localScale.z) < .01f, errors, "Floor surface " + Path(surface.transform) + " is drawn " + (mesh.bounds.size.x * scale.x).ToString("F1") + " by " + (mesh.bounds.size.z * scale.z).ToString("F1") + " m over a slab " + slab.localScale.x.ToString("F1") + " by " + slab.localScale.z.ToString("F1") + " m.");
            Require(mesh.bounds.size.x * scale.x < 100f && mesh.bounds.size.z * scale.z < 100f, errors, "Floor surface " + Path(surface.transform) + " is " + (mesh.bounds.size.x * scale.x).ToString("F0") + " m wide: no floor of this world is a hundred metres across.");
        }
        Require(surfaces > 100, errors, "Expected more than 100 floor surfaces, one to every floor; found " + surfaces + ".");

        if (game.regionRoots == null) return;
        List<GroundSurface> ground = new List<GroundSurface>();
        Dictionary<long, List<int>> bucket = new Dictionary<long, List<int>>();
        foreach (GameObject region in game.regionRoots)
        {
            if (region == null) continue;
            ground.Clear(); bucket.Clear();
            MeshFilter bankFilter = region.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(item => item.name == "Terrain" && item.GetComponent<MeshRenderer>() != null);
            Renderer banks = bankFilter != null ? bankFilter.GetComponent<MeshRenderer>() : null;
            Require(banks != null, errors, region.name + " has no terrain.");
            foreach (MeshFilter filter in region.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.sharedMesh.vertexCount <= 0 || filter.GetComponent<MeshRenderer>() == null) continue;
                // Ground surfaces only, by name: floors and what is laid flat upon them, the terrain, moss and water.
                string lower = (filter.name + " " + Path(filter.transform)).ToLowerInvariant();
                bool flat = lower.Contains("floor") || lower.Contains("terrain") || lower.Contains("moss") || lower.Contains("pool") || lower.Contains("inset") || lower.Contains("stream")
                    || lower.Contains("footprint") || lower.Contains("seal") || lower.Contains("arrow") || lower.Contains("water") || lower.Contains("quad");
                if (!flat) continue;
                // Grass, moss: what the region grows lies over its own ground, not hundreds of metres outside it.
                if ((filter.name == "Grass" || filter.name == "Moss") && banks != null)
                {
                    Bounds grown = filter.GetComponent<MeshRenderer>().bounds, bankBounds = banks.bounds;
                    Require(grown.min.x > bankBounds.min.x - 2f && grown.max.x < bankBounds.max.x + 2f && grown.min.z > bankBounds.min.z - 2f && grown.max.z < bankBounds.max.z + 2f
                        && grown.min.y > bankBounds.min.y - 3f && grown.max.y < bankBounds.max.y + 3f, errors, region.name + "'s " + filter.name + " lies from " + grown.min.ToString("F0") + " to " + grown.max.ToString("F0") + " in the world, and its ground from " + bankBounds.min.ToString("F0") + " to " + bankBounds.max.ToString("F0") + ": points were taken in the world's coordinates where the region's were meant.");
                    continue;
                }
                AddGround(filter, ground, bucket, errors);
            }
            // Two ground surfaces with faces in one cell, sampled over that cell.
            HashSet<string> seen = new HashSet<string>();
            List<int[]> pairs = new List<int[]>();
            foreach (KeyValuePair<long, List<int>> cell in bucket)
            {
                List<int> here = cell.Value;
                for (int i = 0; i < here.Count; i++)
                    for (int j = i + 1; j < here.Count; j++)
                    {
                        int a = Math.Min(here[i], here[j]), b = Math.Max(here[i], here[j]);
                        if (a != b && seen.Add(a + "/" + b)) pairs.Add(new[] { a, b });
                    }
            }
            foreach (int[] pair in pairs)
            {
                GroundSurface a = ground[pair[0]], b = ground[pair[1]];
                if (a.high < b.low - .2f || b.high < a.low - .2f) continue;
                float close = 0f;
                GroundSurface fewer = a.cellFaces.Count < b.cellFaces.Count ? a : b, other = fewer == a ? b : a;
                foreach (KeyValuePair<long, List<int>> cell in fewer.cellFaces)
                {
                    if (!other.cellFaces.ContainsKey(cell.Key)) continue;
                    long ix = cell.Key & 0xFFFFF, iz = (cell.Key >> 20) & 0xFFFFF;
                    if (ix >= 0x80000) ix -= 0x100000;
                    if (iz >= 0x80000) iz -= 0x100000;
                    // Counted steps, not a running sum: far out a float can no longer take 0.2.
                    for (int sx = 0; sx < 20; sx++)
                        for (int sz = 0; sz < 20; sz++)
                        {
                            float ha, hb, x = (ix + (sx + .5f) * (GroundStep / GroundCell)) * GroundCell, z = (iz + (sz + .5f) * (GroundStep / GroundCell)) * GroundCell;
                            if (!GroundHeight(a, cell.Key, x, z, out ha) || !GroundHeight(b, cell.Key, x, z, out hb)) continue;
                            if (Mathf.Abs(ha - hb) < GroundClose) close += GroundStep * GroundStep;
                        }
                }
                if (close >= .02f)
                    Fail(errors, region.name + ": " + a.name + " [" + a.owner + "] and " + b.name + " [" + b.owner + "] lie within 4 mm of each other over " + close.ToString("F1") + " m2 of the same ground: two surfaces in one plane shimmer in a headset. Lift one, or take away what they share.");
            }
        }
    }

    private static void AddGround(MeshFilter filter, List<GroundSurface> ground, Dictionary<long, List<int>> bucket, List<string> errors)
    {
        Mesh mesh = filter.sharedMesh;
        Vector3[] vertices = mesh.vertices; int[] triangles = mesh.triangles;
        Matrix4x4 toWorld = filter.transform.localToWorldMatrix;
        GroundSurface surface = new GroundSurface();
        surface.name = filter.name; surface.owner = Path(filter.transform);
        int index = ground.Count;
        for (int i = 0; i + 2 < triangles.Length; i += 3)
        {
            Vector3 a = toWorld.MultiplyPoint3x4(vertices[triangles[i]]), b = toWorld.MultiplyPoint3x4(vertices[triangles[i + 1]]), c = toWorld.MultiplyPoint3x4(vertices[triangles[i + 2]]);
            if (!Finite(a) || !Finite(b) || !Finite(c)) continue;
            float width = Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - Mathf.Min(a.x, Mathf.Min(b.x, c.x)), depth = Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - Mathf.Min(a.z, Mathf.Min(b.z, c.z));
            if (width > 64f * GroundCell || depth > 64f * GroundCell) continue;
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.magnitude < 1e-9f) continue;
            normal.Normalize();
            if (normal.y < .7f) continue;
            int face = surface.faces.Count;
            surface.faces.Add(new[] { a, b, c });
            surface.low = Mathf.Min(surface.low, Mathf.Min(a.y, Mathf.Min(b.y, c.y))); surface.high = Mathf.Max(surface.high, Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
            int minX = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), maxX = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            int minZ = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z))), maxZ = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
            for (int ix = minX; ix <= maxX; ix++)
                for (int iz = minZ; iz <= maxZ; iz++)
                {
                    long cell = ((long)(ix & 0xFFFFF)) | ((long)(iz & 0xFFFFF) << 20);
                    List<int> inCell;
                    if (!surface.cellFaces.TryGetValue(cell, out inCell)) { inCell = new List<int>(); surface.cellFaces[cell] = inCell; }
                    inCell.Add(face);
                    List<int> list;
                    if (!bucket.TryGetValue(cell, out list)) { list = new List<int>(); bucket[cell] = list; }
                    if (list.Count == 0 || list[list.Count - 1] != index) list.Add(index);
                }
        }
        if (surface.faces.Count > 0) ground.Add(surface);
    }

    // The height of a ground surface's highest upward face over a point, if it has one there.
    private static bool GroundHeight(GroundSurface surface, long cell, float x, float z, out float height)
    {
        height = -999f; bool any = false;
        foreach (int index in surface.cellFaces[cell])
        {
            Vector3[] f = surface.faces[index];
            if (x < Mathf.Min(f[0].x, Mathf.Min(f[1].x, f[2].x)) || x > Mathf.Max(f[0].x, Mathf.Max(f[1].x, f[2].x))) continue;
            if (z < Mathf.Min(f[0].z, Mathf.Min(f[1].z, f[2].z)) || z > Mathf.Max(f[0].z, Mathf.Max(f[1].z, f[2].z))) continue;
            float d = (f[1].z - f[2].z) * (f[0].x - f[2].x) + (f[2].x - f[1].x) * (f[0].z - f[2].z);
            if (Mathf.Abs(d) < 1e-9f) continue;
            float u = ((f[1].z - f[2].z) * (x - f[2].x) + (f[2].x - f[1].x) * (z - f[2].z)) / d;
            float v = ((f[2].z - f[0].z) * (x - f[2].x) + (f[0].x - f[2].x) * (z - f[2].z)) / d;
            float w = 1f - u - v;
            if (u < 0f || v < 0f || w < 0f) continue;
            float h = u * f[0].y + v * f[1].y + w * f[2].y;
            if (h > height) height = h;
            any = true;
        }
        return any;
    }

    private static bool Finite(Vector3 v)
    {
        return !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) && !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
    }

    private static string Path(Transform t)
    {
        string path = t.name;
        for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; path = t.name + "/" + path; }
        return path;
    }

    // The kinds that stand on no board or note: those that stood on the camp's crafting, refinement and left-hand
    // boards and on the loadout board's own, all pages of the backpack now; and the forge's costs and the shortcut's
    // rule, which the forge's words and the shortcut's words sum up, and the pack's hints page holds whole.
    private const string BoardlessKinds = "3, 10, 11, 13, 14 and 18";
    private static bool Boardless(int kind) { return kind == 3 || kind == 10 || kind == 11 || kind == 13 || kind == 14 || kind == 18; }

    // The one control of a chapter's route with a given name, action and argument ("name:action:argument"), or null
    // when the chapter has none, or two.
    private static SLHInteraction RouteControl(SLHInteraction[] interactions, SLHGame game, string control, int chapter)
    {
        string[] parts = control.Split(':');
        int action = int.Parse(parts[1]), argument = int.Parse(parts[2]);
        SLHInteraction found = null;
        foreach (SLHInteraction interaction in interactions)
        {
            if (interaction.name != parts[0] || interaction.action != action || interaction.argument != argument || ChapterOf(game, interaction.transform) != chapter) continue;
            if (found != null) return null;
            found = interaction;
        }
        return found;
    }

    // The parts a framed board, a sign and a pressed slab are built of.
    private static bool Framed(string name)
    {
        return name == "Board_Frame" || name == "Board_Back" || name == "Board_BackCover" || name == "Board_Spine" || name == "Board_Post"
            || name == "UseSurface" || name == "UseRim" || name == "UseFace" || name == "UseInlay" || name == "SignPlate" || name == "DeskPanel";
    }

    // The words in the air. Inside the chapters nothing is framed: what is read hangs in the air and what is pressed
    // is a volume under such words. Every line inside a chapter is on the prompts driver's list with a reach, so that
    // it turns to whoever reads it and shows only within that reach; each carries a dark outline, to be read over
    // bright ground and foliage; and each is of the world, drawn tested against it, so that a wall still hides it.
    // The words of a control show within the press reach, a room's name within the title reach; and every control of
    // a chapter has such words.
    private static void ValidateFloatingLines(GameObject world, SLHGame game, SLHInteraction[] interactions, List<string> errors)
    {
        SLHPrompts[] drivers = world.GetComponentsInChildren<SLHPrompts>(true);
        Require(drivers.Length == 1, errors, "Expected one prompts driver (SLHPrompts); found " + drivers.Length + ".");
        if (drivers.Length != 1) return;
        SLHPrompts driver = drivers[0];
        Require(ChapterOf(game, driver.transform) == -1, errors, "The prompts driver must stand under the persistent root, outside every region: it turns the lines of every chapter.");
        Require(driver.interval > 0f && driver.interval <= .25f, errors, "The prompts driver turns its lines a few times a second, not every frame: its interval is " + driver.interval + " s.");
        Require(driver.lines != null && driver.reach != null && driver.lines.Length == driver.reach.Length && driver.lines.Length > 0, errors, "SLHPrompts.lines and SLHPrompts.reach must be two lists of one length, a reach to a line.");
        if (driver.lines == null || driver.reach == null || driver.lines.Length != driver.reach.Length || game.regionRoots == null) return;
        Shader through = Shader.Find(SLHGeneratedArt.InterfaceShaderName);
        HashSet<Text> listed = new HashSet<Text>();
        int titles = 0;
        for (int i = 0; i < driver.lines.Length; i++)
        {
            Text line = driver.lines[i];
            Require(line != null, errors, "SLHPrompts.lines[" + i + "] is missing.");
            if (line == null) continue;
            listed.Add(line);
            Require(ChapterOf(game, line.transform) >= 1, errors, "Line " + Path(line.transform) + " is on the prompts driver's list but stands outside the chapters: only the chapters' words turn.");
            Require(driver.reach[i] >= SevenLanternsWorldBuilder.PressReach - .01f && driver.reach[i] <= SevenLanternsWorldBuilder.TitleReach + .01f, errors, "SLHPrompts.reach[" + i + "] must be " + SevenLanternsWorldBuilder.PressReach + " m for the words of a control and at most " + SevenLanternsWorldBuilder.TitleReach + " m for a room's name; it is " + driver.reach[i] + ".");
            Outline outline = line.GetComponent<Outline>();
            Require(outline != null && outline.effectColor.maxColorComponent <= .1f && outline.effectColor.a >= .5f && outline.effectDistance.magnitude >= 1f,
                errors, "Line " + Path(line.transform) + " must carry a dark outline, to be read over bright ground and foliage.");
            Require(line.material == null || line.material.shader != through, errors, "Line " + Path(line.transform) + " hangs in the world and must be drawn tested against it: a wall hides it, as it hides what it names.");
            // The words of a line sit on a canvas of their own, named for what they are.
            if (line.transform.parent == null || line.transform.parent.name != "RoomTitle") continue;
            titles++;
            Require(Mathf.Abs(driver.reach[i] - SevenLanternsWorldBuilder.TitleReach) < .01f, errors, "A room's name shows within " + SevenLanternsWorldBuilder.TitleReach + " m; " + Path(line.transform) + " shows within " + driver.reach[i] + " m.");
        }
        Require(titles == 56, errors, "Every one of the 56 rooms names itself in the air; " + titles + " do.");
        foreach (SLHInteraction interaction in interactions)
        {
            if (interaction.caption == null || ChapterOf(game, interaction.transform) < 1) continue;
            Require(listed.Contains(interaction.caption), errors, "The words over " + interaction.name + " are not on the prompts driver's list: they would neither turn to the reader nor know how far off they show.");
            int i = Array.IndexOf(driver.lines, interaction.caption);
            Require(i >= 0 && Mathf.Abs(driver.reach[i] - SevenLanternsWorldBuilder.PressReach) < .01f, errors, "The words over " + interaction.name + " must show within " + SevenLanternsWorldBuilder.PressReach + " m of the reader.");
        }
        for (int c = 1; c <= 7; c++)
        {
            GameObject region = game.regionRoots[c];
            if (region == null) continue;
            foreach (Text line in region.GetComponentsInChildren<Text>(true))
                Require(listed.Contains(line), errors, "Text " + Path(line.transform) + " hangs in chapter " + c + " and is not on the prompts driver's list: every word inside a chapter is a line in the air.");
            foreach (Transform part in region.GetComponentsInChildren<Transform>(true))
                Require(!Framed(part.name), errors, "Chapter " + c + " still holds a framed board or a pressed slab, " + Path(part) + ": inside the chapters what is read hangs in the air, and what is pressed is a volume under such words.");
        }
    }

    // The backpack takes the place of the camp's four menus, and holds the hints the chapters left out: one floating
    // panel that is closed to begin with, five pages, twelve cards, three quick slots and five more cards. Every card is a trigger volume, so that a hand or a
    // body passes through the panel, and carries the backpack's action with its own argument and its own caption.
    private static void ValidateBackpack(SLHGame game, SLHPlayer player, List<string> errors)
    {
        SLHBackpack bag = player.backpack;
        Require(bag != null && bag.game == game && bag.player == player && bag.panel != null && !bag.panel.activeSelf, errors,
            "SLHPlayer.backpack must be wired to the authority and the player, with a panel that is closed to begin with.");
        if (bag == null || bag.panel == null) return;
        RequireArray(bag.tabs, 5, "SLHBackpack.tabs", errors);
        RequireArray(bag.tabCaptions, 5, "SLHBackpack.tabCaptions", errors);
        RequireArray(bag.cards, 12, "SLHBackpack.cards", errors);
        RequireArray(bag.cardCaptions, 12, "SLHBackpack.cardCaptions", errors);
        RequireArray(bag.cardNames, 12, "SLHBackpack.cardNames", errors);
        RequireArray(bag.cardStates, 12, "SLHBackpack.cardStates", errors);
        RequireArray(bag.cardIcons, 12, "SLHBackpack.cardIcons", errors);
        RequireArray(bag.cardBacks, 12, "SLHBackpack.cardBacks", errors);
        RequireArray(bag.classIcons, 9, "SLHBackpack.classIcons", errors);
        RequireArray(bag.quickCards, 3, "SLHBackpack.quickCards", errors);
        RequireArray(bag.quickCaptions, 3, "SLHBackpack.quickCaptions", errors);
        Require(bag.title != null && bag.info != null, errors, "The backpack's title and its closing line are not wired.");
        if (bag.tabs == null || bag.tabCaptions == null || bag.cards == null || bag.cardCaptions == null || bag.cardIcons == null || bag.cardBacks == null) return;
        for (int t = 0; t < 5; t++)
        {
            BackpackCard(game, player, bag, bag.tabs[t], bag.tabCaptions[t], t * 100 + SLHBackpack.Tab, errors);
            if (bag.tabCaptions[t] != null) Require(!string.IsNullOrEmpty(bag.tabCaptions[t].text), errors, "Backpack page " + t + " has no name of its own to begin with.");
        }
        for (int i = 0; i < 12; i++)
        {
            BackpackCard(game, player, bag, bag.cards[i], bag.cardCaptions[i], i, errors);
            if (bag.cards[i] == null) continue;
            Transform back = bag.cards[i].transform.Find("Back");
            Require(bag.cardIcons[i] != null && bag.cardBacks[i] != null && back != null && bag.cardBacks[i] == back.GetComponent<Image>(),
                errors, "Backpack card " + i + " has no class icon, or its back is not the slab it is drawn on.");
            // The caption is one string of the card's two lines, drawn by two labels of the card's own: the name at 13 em and the
            // state at 10. The caption itself is not drawn, or its lines would be drawn twice.
            Require(bag.cardNames[i] != null && bag.cardStates[i] != null && bag.cardNames[i].transform.IsChildOf(bag.cards[i].transform)
                && bag.cardStates[i].transform.IsChildOf(bag.cards[i].transform), errors, "Backpack card " + i + " must draw its name and its state by two labels of its own.");
            if (bag.cardCaptions[i] != null) Require(!bag.cardCaptions[i].enabled, errors, "Backpack card " + i + "'s caption must not be drawn: its two labels draw its lines.");
            if (bag.cardNames[i] != null) Require(GlyphSize(bag.cardNames[i]) >= 12f, errors, "Backpack card " + i + "'s name is drawn at " + GlyphSize(bag.cardNames[i]).ToString("0") + " mm a glyph: a card is found by its name, and it must be more than a degree before the eye.");
        }
        if (bag.quickCards != null && bag.quickCaptions != null)
            for (int q = 0; q < 3; q++) BackpackCard(game, player, bag, bag.quickCards[q], bag.quickCaptions[q], SLHBackpack.Quick + q, errors);
        BackpackCard(game, player, bag, bag.previousCard, bag.previousCaption, SLHBackpack.Previous, errors);
        BackpackCard(game, player, bag, bag.nextCard, bag.nextCaption, SLHBackpack.Next, errors);
        BackpackCard(game, player, bag, bag.dismissCard, bag.dismissCaption, SLHBackpack.Dismiss, errors);
        BackpackCard(game, player, bag, bag.closeCard, bag.closeCaption, SLHBackpack.Close, errors);
        if (bag.classIcons != null) for (int i = 0; i < bag.classIcons.Length; i++) Require(bag.classIcons[i] != null, errors, "SLHBackpack.classIcons[" + i + "] has no sprite.");
        // Everything the board shows is drawn over the world, as the HUD is: it stands before the body, over a hand and
        // a shield.
        Shader onTop = Shader.Find(SLHGeneratedArt.InterfaceShaderName);
        bool allOnTop = onTop != null;
        foreach (Image drawn in bag.panel.GetComponentsInChildren<Image>(true)) allOnTop &= drawn.material != null && drawn.material.shader == onTop;
        foreach (Text line in bag.panel.GetComponentsInChildren<Text>(true)) allOnTop &= line.material != null && line.material.shader == onTop;
        Require(allOnTop, errors, "Every image and line of the backpack must use the material of shader " + SLHGeneratedArt.InterfaceShaderName + ", which draws over the hand that points at it.");
        // The HUD's canvases draw at order 0; the board must be the one that is read where the two meet.
        Canvas panelSkin = bag.panel.GetComponent<Canvas>();
        Require(panelSkin != null && panelSkin.sortingOrder > 0, errors, "The backpack board's canvas must draw after the HUD (a sorting order above 0): on desktop the eye turns to reach the board's far cards, which brings it under the HUD.");
        // Every line of the board is set as the HUD's are: one line to a box is set in the middle of it, more from its
        // top, and no box is shorter than the lines it holds. A box of exactly two lines set in the middle drew its
        // second line below the panel, in ClientSim.
        foreach (Text line in bag.panel.GetComponentsInChildren<Text>(true))
        {
            RectTransform box = line != null && line.transform.parent != null ? line.transform.parent.GetComponent<RectTransform>() : null;
            if (line == null || box == null) continue;
            float em = box.localScale.x * 32f, height = box.sizeDelta.y * box.localScale.x;
            bool top = line.alignment == TextAnchor.UpperLeft, four = line == bag.info;
            Require(top || line.alignment == TextAnchor.MiddleLeft, errors, "Backpack line " + line.transform.parent.name + " must be set in the middle of its box or from its top, as the HUD's lines are.");
            // The line that explains the pointer's rest holds four: a card's name and the three lines of its own.
            Require(height >= 1.5f * em * (four ? 4 : top ? 2 : 1) + 1.5f, errors, "Backpack line " + line.transform.parent.name + " has a box of " + height.ToString("0") + " mm for " + (four ? 4 : top ? 2 : 1) + " line(s) of " + em.ToString("0") + " mm glyphs, which is less than the lines and their padding.");
            // Readable at half a metre: a line of 10 mm is a degree before the eye, and nothing on the board is smaller.
            Require(em >= 10f, errors, "Backpack line " + line.transform.parent.name + " is drawn at " + em.ToString("0") + " mm a glyph: less than a degree at the board's distance.");
            Require(!line.raycastTarget, errors, "Backpack line " + line.transform.parent.name + " must not take the pointer: a label over a card would stand before the card's button.");
        }
        // The board must be found by a ray and never bumped into: every one of its volumes is a trigger.
        foreach (Collider volume in bag.panel.GetComponentsInChildren<Collider>(true)) Require(volume.isTrigger, errors, "Backpack volume " + volume.name + " is solid: it would stop the player instead of taking a press.");
        // VRChat's own pointer finds the board through its shape, as it finds VRChat's own menus, and lights and presses
        // the buttons on it. The board must not be on the UI layer, which only takes a pointer while VRChat's menu is
        // open; its shape's collider is a trigger, for the one the shape would bring by itself would stop the player's
        // body; the board carries a raycaster for the pointer; and the scene holds one EventSystem for it to go through.
        Require(bag.panel.GetComponent<VRCUiShape>() != null, errors, "The backpack's board must carry a VRC_UIShape: VRChat's own pointer finds it by that, as it finds VRChat's menus.");
        Require(bag.panel.layer != LayerMask.NameToLayer("UI"), errors, "The backpack's board must not be on the UI layer: that layer only takes a pointer while VRChat's own menu is open.");
        Require(bag.panel.GetComponent<GraphicRaycaster>() != null, errors, "The backpack's board must carry a graphic raycaster for VRChat's pointer and the desktop mouse.");
        int systems = 0;
        foreach (EventSystem system in UnityEngine.Object.FindObjectsOfType<EventSystem>()) if (system.gameObject.scene.IsValid()) systems++;
        Require(systems == 1, errors, "The scene must hold exactly one EventSystem, for VRChat's pointer and the desktop mouse to reach the board's buttons; found " + systems + ".");
        // The board's tiles lie on the board's canvas, under its one raycaster: a raycaster sees the graphics of its
        // canvas and of no canvas nested in it, so a tile on a canvas of its own is met by no pointer.
        GraphicRaycaster[] boardCasters = bag.panel.GetComponentsInChildren<GraphicRaycaster>(true);
        Require(boardCasters.Length == 1 && boardCasters[0] == bag.panel.GetComponent<GraphicRaycaster>(), errors, "The backpack's board must carry exactly one graphic raycaster, its own: found " + boardCasters.Length + ".");
        foreach (Transform tile in bag.panel.transform) if (tile.GetComponent<SLHInteraction>() != null)
            Require(tile.GetComponent<Canvas>() == null, errors, "Backpack tile " + tile.name + " must lie on the board's canvas: on a canvas of its own its face is met by no pointer.");
        // Unity keeps its own list of the raycastable graphics of each canvas; the board's canvas must hold the faces of
        // its tiles, as many as there are tiles. (Read again when a tile is met by no pointer.)
        int faces = 0;
        for (int t = 0; t < bag.tabs.Length; t++) if (bag.tabs[t] != null && bag.tabs[t].GetComponent<Canvas>() == null) faces++;
        for (int t = 0; t < bag.cards.Length; t++) if (bag.cards[t] != null && bag.cards[t].GetComponent<Canvas>() == null) faces++;
        if (bag.quickCards != null) for (int q = 0; q < bag.quickCards.Length; q++) if (bag.quickCards[q] != null) faces++;
        if (bag.previousCard != null) faces++; if (bag.nextCard != null) faces++; if (bag.dismissCard != null) faces++; if (bag.closeCard != null) faces++;
        Require(faces == 24, errors, "The board must have 24 tiles on its own canvas for its raycaster to find; found " + faces + ".");
        // The readout: built under the backpack and out of the world to begin with (the runtime brings it in over the left
        // hand while the hand is raised before the chest, in VR), with three filled bars and their numbers and its two
        // lines. It is read and never pressed: no collider, no button and no shape on it. Its lines are 11 or 12 em: at a
        // third of a metre that is a degree and a half before the eye, where the strip that stood at the waist had one.
        Require(bag.readout != null && !bag.readout.activeSelf && bag.readout.transform.IsChildOf(bag.transform), errors, "The backpack's readout must be built under it and out of the world to begin with: the runtime shows it in VR, over the raised hand.");
        if (bag.readout != null)
        {
            Require(bag.readoutHealthFill != null && bag.readoutFocusFill != null && bag.readoutDashFill != null && bag.readoutXpFill != null && bag.readoutHealthText != null && bag.readoutFocusText != null
                && bag.readoutPotionText != null && bag.readoutLine != null, errors, "The readout's bars, their numbers and its line are not wired.");
            Image[] readoutBars = { bag.readoutHealthFill, bag.readoutFocusFill, bag.readoutDashFill, bag.readoutXpFill };
            for (int b = 0; b < readoutBars.Length; b++)
                Require(readoutBars[b] != null && readoutBars[b].type == Image.Type.Filled && readoutBars[b].sprite != null, errors, "Readout bar " + b + " must be a filled Image that carries a sprite.");
            Require(bag.readout.GetComponentsInChildren<Collider>(true).Length == 0 && bag.readout.GetComponentsInChildren<Button>(true).Length == 0 && bag.readout.GetComponent<VRCUiShape>() == null,
                errors, "Nothing on the readout is pressed: it must carry no collider, no button and no UI shape.");
            bool readoutOnTop = onTop != null;
            foreach (Image drawn in bag.readout.GetComponentsInChildren<Image>(true)) readoutOnTop &= drawn.material != null && drawn.material.shader == onTop;
            foreach (Text line in bag.readout.GetComponentsInChildren<Text>(true)) readoutOnTop &= line.material != null && line.material.shader == onTop;
            Require(readoutOnTop, errors, "Every image and line of the readout must use the material that draws over the hand it hangs over.");
            Canvas readoutSkin = bag.readout.GetComponent<Canvas>();
            Require(readoutSkin != null && panelSkin != null && readoutSkin.sortingOrder > panelSkin.sortingOrder, errors, "The readout's canvas must draw after the board's.");
            foreach (Text line in bag.readout.GetComponentsInChildren<Text>(true))
            {
                RectTransform box = line != null && line.transform.parent != null ? line.transform.parent.GetComponent<RectTransform>() : null;
                if (line == null || box == null) continue;
                float em = box.localScale.x * 32f, height = box.sizeDelta.y * box.localScale.x;
                bool two = line.alignment == TextAnchor.UpperLeft;
                Require(height >= 1.5f * em * (two ? 2 : 1) + 1.5f, errors, "Readout line " + line.transform.parent.name + " has a box of " + height.ToString("0") + " mm for " + (two ? 2 : 1) + " line(s) of " + em.ToString("0") + " mm glyphs.");
                Require(em >= 11f, errors, "Readout line " + line.transform.parent.name + " is drawn at " + em.ToString("0") + " mm a glyph: less than a degree and a half at a third of a metre.");
                Require(!line.raycastTarget, errors, "Readout line " + line.transform.parent.name + " must not take the pointer.");
            }
        }
        // Only where the left hand is decides whether the readout comes: before the chest, a forearm's height under the
        // eye, near and not at the face. A strip once lay along the wrist by a guess at the controller's axes, and sat in
        // the palm of whoever held one the usual way (2026-12-23).
        Require(bag.readoutNear >= .1f && bag.readoutNear <= .3f && bag.readoutFar >= .4f && bag.readoutFar <= .7f, errors, "The readout must come when the left hand is raised a forearm's length before the chest, no closer to the face (readoutNear " + bag.readoutNear + ", readoutFar " + bag.readoutFar + ").");
        Require(bag.readoutDropNear >= 0f && bag.readoutDropNear <= .15f && bag.readoutDropFar >= .3f && bag.readoutDropFar <= .6f, errors, "The readout must come for a hand held below the level of the eye, as a forearm held across the chest is, and not for one raised to the face (readoutDropNear " + bag.readoutDropNear + ", readoutDropFar " + bag.readoutDropFar + ").");
        Require(bag.readoutTurn >= 30f && bag.readoutTurn <= 90f && bag.readoutShowAfter >= 0f && bag.readoutShowAfter <= .5f && bag.readoutHideAfter >= 0f && bag.readoutHideAfter <= 1f, errors, "The readout must come and go without flicker at the edge of its zone (readoutTurn " + bag.readoutTurn + ", readoutShowAfter " + bag.readoutShowAfter + ", readoutHideAfter " + bag.readoutHideAfter + ").");
        Require(bag.readoutUp >= 0f && bag.readoutUp <= .2f && bag.readoutScale >= .7f && bag.readoutScale <= 2f, errors, "The readout must stand over the hand and nowhere in it (readoutUp " + bag.readoutUp + ", readoutScale " + bag.readoutScale + ").");
        // The board stands half a metre before the eye in VR and a little further on desktop, a little below the level of
        // the eye, its top leaning away from it; and it turns with the body after a leeway, as the strip at the waist did.
        Require(bag.boardDistance >= .4f && bag.boardDistance <= .7f && bag.boardDistanceDesk >= bag.boardDistance && bag.boardDistanceDesk <= .9f && bag.boardDrop >= -.02f && bag.boardDrop <= .12f,
            errors, "The board must stand half a metre before the eye, a little further on desktop, and a little below the level of the eye (boardDistance " + bag.boardDistance + ", boardDistanceDesk " + bag.boardDistanceDesk + ", boardDrop " + bag.boardDrop + ").");
        Require(bag.boardLean >= 0f && bag.boardLean <= 35f && bag.boardScale >= .8f && bag.boardScale <= 1.5f && bag.boardTurn >= 20f && bag.boardTurn <= 90f && bag.boardSwing >= 90f && bag.boardSwing <= 720f,
            errors, "The board must lean its top away from the eye a little, keep its built size, keep still while the eye looks a little about and swing round in under a second when the body turns (boardLean " + bag.boardLean + ", boardScale " + bag.boardScale + ", boardTurn " + bag.boardTurn + ", boardSwing " + bag.boardSwing + ").");
        // On desktop the eye is the pointer: the board must come back before its far cards have left a 60-degree view,
        // which a leeway of the board's own half-width and a little more allows (boardTurnDesk between 10 and 30).
        Require(bag.boardTurnDesk >= 10f && bag.boardTurnDesk <= 30f && bag.boardTurnDesk < bag.boardTurn,
            errors, "On desktop the board must follow the eye sooner than in VR: the eye is the pointer there, and a board standing far to one side has its far cards out of the view (boardTurnDesk " + bag.boardTurnDesk + ").");
        // The toast: one line on the over material, out of the world to begin with, which stands before the body a few
        // seconds after each notice in VR and carries nothing to press.
        Require(bag.toast != null && !bag.toast.activeSelf && bag.toast.transform.IsChildOf(bag.transform) && bag.toastText != null, errors, "The backpack's toast must be built under it, out of the world to begin with, with its line wired.");
        if (bag.toast != null)
        {
            bool toastOnTop = onTop != null;
            foreach (Image drawn in bag.toast.GetComponentsInChildren<Image>(true)) toastOnTop &= drawn.material != null && drawn.material.shader == onTop;
            foreach (Text line in bag.toast.GetComponentsInChildren<Text>(true)) toastOnTop &= line.material != null && line.material.shader == onTop;
            Require(toastOnTop, errors, "Every image and line of the toast must use the material that draws over the world.");
            Require(bag.toast.GetComponentsInChildren<Collider>(true).Length == 0 && bag.toast.GetComponentsInChildren<Button>(true).Length == 0, errors, "Nothing on the toast is pressed: it must carry no collider and no button.");
            Canvas toastSkin = bag.toast.GetComponent<Canvas>();
            Require(toastSkin != null && panelSkin != null && toastSkin.sortingOrder > panelSkin.sortingOrder, errors, "The toast's canvas must draw after the board's.");
            foreach (Text line in bag.toast.GetComponentsInChildren<Text>(true))
            {
                RectTransform box = line != null && line.transform.parent != null ? line.transform.parent.GetComponent<RectTransform>() : null;
                if (line == null || box == null) continue;
                float em = box.localScale.x * 32f, height = box.sizeDelta.y * box.localScale.y;
                Require(height >= 1.5f * em + 1.5f && em >= 12f, errors, "Toast line " + line.transform.parent.name + " has a box of " + height.ToString("0") + " mm for a line of " + em.ToString("0") + " mm glyphs: it must be a degree and a quarter before the eye and have room.");
                Require(!line.raycastTarget, errors, "Toast line " + line.transform.parent.name + " must not take the pointer.");
            }
        }
        Require(bag.toastSeconds >= 2f && bag.toastSeconds <= 8f && bag.toastDistance >= .3f && bag.toastDistance <= .8f && bag.toastAngle >= 10f && bag.toastAngle <= 45f,
            errors, "The toast must stand before the body, a little below the level of the eye, for a few seconds (toastSeconds " + bag.toastSeconds + ", toastDistance " + bag.toastDistance + ", toastAngle " + bag.toastAngle + ").");
    }

    // The height of a line's glyphs in millimetres, from the scale of the canvas that holds it: every glyph is drawn at
    // 32 px, and the canvas is scaled to the size the line wants.
    private static float GlyphSize(Text line)
    {
        RectTransform box = line != null && line.transform.parent != null ? line.transform.parent.GetComponent<RectTransform>() : null;
        return box != null ? box.localScale.x * 32f : 0f;
    }

    private static void BackpackCard(SLHGame game, SLHPlayer player, SLHBackpack bag, SLHInteraction card, Text caption, int argument, List<string> errors, Transform root = null)
    {
        if (root == null) root = bag.panel != null ? bag.panel.transform : null;
        if (card == null) { Fail(errors, "A backpack card is not wired; its argument would be " + argument + "."); return; }
        Require(card.game == game && card.player == player && card.action == 29 && card.argument == argument && card.clickZone && card.caption == caption,
            errors, "Backpack card " + card.name + " must reference the authority and the player, carry action 29 with argument " + argument + " as a click zone, and hold its own caption.");
        Require(caption != null && root != null && card.transform.IsChildOf(root), errors, "Backpack card " + card.name + " does not lie on the panel it was built for.");
        BoxCollider volume = card.GetComponent<BoxCollider>();
        BoxCollider shape = bag.panel != null ? bag.panel.GetComponent<BoxCollider>() : null;
        // Behind the shape's own volume, on the board's far side: its near face lies past the shape's far one, so that
        // the pointer meets the shape first. A world-space canvas is seen from its near side. A tile's volume on that
        // side, or level with the shape's, was met first, and the pointer pressed nothing (ClientSim, 2026-12-25).
        Require(volume != null && volume.isTrigger && volume.size.z <= 4f, errors, "Backpack card " + card.name + " must be a thin trigger volume.");
        Require(volume != null && shape != null && volume.center.z - volume.size.z * .5f >= shape.center.z + shape.size.z * .5f,
            errors, "Backpack card " + card.name + " must lie behind the panel's own volume, on the board's far side, so that VRChat's pointer meets the shape first.");
        // VRChat's own pointer finds the tile by its face and presses it by the press's own event; its arrival on the tile
        // calls the press's event for that, and the button lights the tile while the pointer rests on it.
        Transform back = card.transform.Find("Back");
        Image face = back != null ? back.GetComponent<Image>() : null;
        Button button = card.GetComponent<Button>();
        EventTrigger trigger = card.GetComponent<EventTrigger>();
        UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(card);
        Require(face != null && face.raycastTarget && button != null && trigger != null && backing != null,
            errors, "Backpack card " + card.name + " must carry a face that takes VRChat's pointer, a Unity UI button, a pointer trigger and a backing behaviour.");
        if (face == null || button == null || trigger == null || backing == null) return;
        Require(button.targetGraphic != null && button.transition == Selectable.Transition.ColorTint && button.navigation.mode == Navigation.Mode.None,
            errors, "Backpack card " + card.name + " must light the tile its pointer rests on, and take no navigation, which would answer the sticks.");
        Require(CallsTo(button, "m_OnClick.m_PersistentCalls.m_Calls", backing, "interact"),
            errors, "Backpack card " + card.name + "'s button must press through the backing behaviour's own event of the press: " + CallReport(button, "m_OnClick.m_PersistentCalls.m_Calls") + " against " + backing.name + ".");
        bool rests = false, leaves = false;
        for (int e = 0; e < trigger.triggers.Count; e++)
        {
            if (trigger.triggers[e].eventID == EventTriggerType.PointerEnter && CallsTo(trigger, "m_Delegates.Array.data[" + e + "].callback.m_PersistentCalls.m_Calls", backing, "pointat")) rests = true;
            if (trigger.triggers[e].eventID == EventTriggerType.PointerExit && CallsTo(trigger, "m_Delegates.Array.data[" + e + "].callback.m_PersistentCalls.m_Calls", backing, "pointleft")) leaves = true;
        }
        string report = "";
        for (int e = 0; e < trigger.triggers.Count; e++) report += "[" + trigger.triggers[e].eventID + ": " + CallReport(trigger, "m_Delegates.Array.data[" + e + "].callback.m_PersistentCalls.m_Calls") + "]";
        Require(rests, errors, "Backpack card " + card.name + " must say when VRChat's pointer comes to rest on it, through the backing behaviour's own event for that: " + report);
        Require(leaves, errors, "Backpack card " + card.name + " must say when VRChat's pointer leaves it, through the backing behaviour's own event for that: " + report);
    }

    // The calls a Unity event of `owner` carries, at `path` of its serialised self, in a few words: for whoever has to
    // know why a call that should be there is not found.
    private static string CallReport(UnityEngine.Object owner, string path)
    {
        if (owner == null) return "no owner";
        SerializedProperty calls = new SerializedObject(owner).FindProperty(path);
        if (calls == null) return "no property at " + path;
        if (!calls.isArray) return "not a list at " + path;
        string report = calls.arraySize + " call(s)";
        for (int i = 0; i < calls.arraySize; i++)
        {
            SerializedProperty call = calls.GetArrayElementAtIndex(i);
            SerializedProperty target = call.FindPropertyRelative("m_Target"), method = call.FindPropertyRelative("m_MethodName"), argument = call.FindPropertyRelative("m_Arguments.m_StringArgument"), state = call.FindPropertyRelative("m_CallState");
            report += "; " + (target != null && target.objectReferenceValue != null ? target.objectReferenceValue.name : "no target") + "." + (method != null ? method.stringValue : "?") + "("
                + (argument != null ? argument.stringValue : "?") + ") state " + (state != null ? state.enumValueIndex.ToString() : "?");
        }
        return report;
    }

    // Whether a Unity event of `owner`, at `path` of its serialised self, carries a call that sends one of a backing
    // behaviour's events, whose name ends as `tail` says. Read from the serialised call, for the string an event carries
    // is not shown by any other way.
    private static bool CallsTo(UnityEngine.Object owner, string path, UdonBehaviour backing, string tail)
    {
        if (owner == null || backing == null) return false;
        SerializedProperty calls = new SerializedObject(owner).FindProperty(path);
        if (calls == null || !calls.isArray) return false;
        for (int i = 0; i < calls.arraySize; i++)
        {
            SerializedProperty call = calls.GetArrayElementAtIndex(i);
            SerializedProperty target = call.FindPropertyRelative("m_Target"), method = call.FindPropertyRelative("m_MethodName"), argument = call.FindPropertyRelative("m_Arguments.m_StringArgument");
            if (target != null && target.objectReferenceValue == backing && method != null && method.stringValue == "SendCustomEvent" && argument != null && argument.stringValue.EndsWith(tail, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    // The creatures: the authority's tables name thirty-two species, and say of each what it is built on, what it
    // carries and what it does; every view holds every species' model with the joints the art gives it and the part it
    // loses; and each has a name and an answer in plain words. The art's table of parts and the authority's must agree.
    private static void ValidateSpecies(SLHCombat combat, SLHEnemyView[] views, List<string> errors)
    {
        int[][] tables = { combat.speciesBeats, combat.speciesReach, combat.speciesTells };
        float[][] numbers = { combat.speciesGap, combat.speciesRest, combat.speciesRadius, combat.speciesSpeed, combat.speciesLife, combat.speciesFront, combat.speciesBack, combat.speciesTurn, combat.speciesDamage };
        int[][] ints = { combat.speciesKit, combat.speciesTrait };
        string[] tableNames = { "speciesBeats", "speciesReach", "speciesTells" };
        for (int t = 0; t < tables.Length; t++) Require(tables[t] != null && tables[t].Length == SLHCombat.SpeciesCount, errors, "SLHCombat." + tableNames[t] + " must name all " + SLHCombat.SpeciesCount + " species.");
        string[] numberNames = { "speciesGap", "speciesRest", "speciesRadius", "speciesSpeed", "speciesLife", "speciesFront", "speciesBack", "speciesTurn", "speciesDamage" };
        for (int t = 0; t < numbers.Length; t++) Require(numbers[t] != null && numbers[t].Length == SLHCombat.SpeciesCount, errors, "SLHCombat." + numberNames[t] + " must name all " + SLHCombat.SpeciesCount + " species.");
        Require(ints[0] != null && ints[0].Length == SLHCombat.SpeciesCount && ints[1] != null && ints[1].Length == SLHCombat.SpeciesCount, errors, "SLHCombat.speciesKit and speciesTrait must name all " + SLHCombat.SpeciesCount + " species.");
        if (combat.speciesBeats == null || combat.speciesBeats.Length != SLHCombat.SpeciesCount || combat.speciesKit == null || combat.speciesKit.Length != SLHCombat.SpeciesCount || combat.speciesTells == null || combat.speciesTells.Length != SLHCombat.SpeciesCount
            || combat.speciesReach == null || combat.speciesReach.Length != SLHCombat.SpeciesCount || combat.speciesDamage == null || combat.speciesDamage.Length != SLHCombat.SpeciesCount || combat.speciesSpeed == null || combat.speciesSpeed.Length != SLHCombat.SpeciesCount) return;
        for (int k = 0; k < SLHActorArt.SpeciesKits.Length && k < combat.speciesKit.Length; k++)
            Require(combat.speciesKit[k] == SLHActorArt.SpeciesKits[k], errors, "SLHCombat.speciesKit[" + k + "] is " + combat.speciesKit[k] + ", where the art builds " + SLHActorArt.SpeciesKits[k] + ": the part a creature loses must be the part it carries.");
        for (int species = 4; species <= 31; species++)
        {
            if (species >= 28 && species <= 30) continue;
            int beats = combat.Beats(species);
            Require(combat.speciesDamage[species] <= 0f || beats > 0, errors, "Species " + species + " strikes (damage " + combat.speciesDamage[species] + ") but has no blow to strike with.");
            for (int beat = 0; beat < beats; beat++)
            {
                int shape = SLHCombat.Digit(combat.speciesBeats[species], beat, 20);
                // The guardian's six shapes and the creatures' five: the seventh, a feint, is the guardian's alone.
                Require((shape >= 1 && shape <= 6) || (shape >= SLHCombat.Thrust && shape <= SLHCombat.Tail && (shape != SLHCombat.Order || combat.speciesTrait[species] == SLHCombat.TraitChannels)), errors, "Species " + species + "'s blow " + beat + " is shape " + shape + ", which no ground tells.");
                float reach = SLHCombat.Digit(combat.speciesReach[species], beat, 32);
                Require(shape != SLHCombat.Thrust || reach >= 2f, errors, "Species " + species + "'s thrust " + beat + " reaches " + reach + " m: a thrust is a line, and must have some length.");
                Require(SLHCombat.Digit(combat.speciesTells[species], beat, 16) >= 5, errors, "Species " + species + "'s blow " + beat + " is told for less than half a second: nothing may be read in that time (the design asks for a second, and the easy and normal difficulties stretch it).");
            }
            if (combat.speciesTrait[species] == SLHCombat.TraitChannels)
            {
                Require(beats == 4 && SLHCombat.Digit(combat.speciesBeats[species], 0, 20) == SLHCombat.Order, errors, "Species " + species + " tells the order of three lanes and then strikes them: an order and three thrusts, four blows.");
                for (int beat = 1; beat < beats && beat < 4; beat++) Require(SLHCombat.Digit(combat.speciesBeats[species], beat, 20) == SLHCombat.Thrust, errors, "Species " + species + "'s blow " + beat + " after the order must be a thrust down a lane.");
            }
            foreach (SLHEnemyView view in views)
            {
                if (view == null || view.SpeciesNames == null || view.SpeciesAnswers == null) continue;
                Require(species < view.SpeciesNames.Length && !string.IsNullOrEmpty(view.SpeciesNames[species]) && species < view.SpeciesAnswers.Length && !string.IsNullOrEmpty(view.SpeciesAnswers[species]),
                    errors, "Species " + species + " has no name or no answer in plain words in a view: what it is called, and how it is answered.");
            }
        }
        if (views == null) return;
        foreach (SLHEnemyView view in views)
        {
            if (view == null || view.limbs == null || view.limbs.Length != 280 || view.limbGait == null || view.limbGait.Length != 35 || view.kits == null || view.kits.Length != 84 || view.chapterModels == null) continue;
            for (int species = 4; species <= 31; species++)
            {
                if (species >= 28 && species <= 30) continue;
                int index = species - 4;
                Require(view.limbGait[index] == SLHActorArt.SpeciesGait(species), errors, "Species " + species + "'s model is posed as gait " + view.limbGait[index] + "; the art says " + SLHActorArt.SpeciesGait(species) + ".");
                for (int bone = 0; bone < 8; bone++)
                {
                    Transform limb = view.limbs[index * 8 + bone];
                    if (!SLHActorArt.SpeciesUsed(species, bone))
                    {
                        if (limb != null) Fail(errors, "Species " + species + " has no " + SLHActorArt.BoneNames[bone] + ", yet a view wires one.");
                        continue;
                    }
                    if (limb == null || view.chapterModels[index] == null || limb.parent != view.chapterModels[index].transform) Fail(errors, "Species " + species + "'s " + SLHActorArt.BoneNames[bone] + " is not wired under its model.");
                }
                int kit = SLHActorArt.SpeciesKit(species);
                for (int k = 0; k < 3; k++)
                {
                    GameObject part = view.kits[index * 3 + k];
                    if (k != kit)
                    {
                        if (part != null) Fail(errors, "Species " + species + " carries no " + (k == 0 ? "shield" : k == 1 ? "focus" : "crest") + ", yet a view builds one on it.");
                        continue;
                    }
                    int bone = k == 0 ? SLHActorArt.ArmL : k == 1 ? SLHActorArt.ArmR : SLHActorArt.Head;
                    if (part == null || view.limbs[index * 8 + bone] == null || part.transform.parent != view.limbs[index * 8 + bone])
                        Fail(errors, "Species " + species + "'s " + (k == 0 ? "shield" : k == 1 ? "focus" : "crest") + " does not hang from its " + SLHActorArt.BoneNames[bone] + ".");
                }
            }
            for (int c = 1; c <= 7; c++)
            {
                int index = 28 + c - 1;
                if (view.limbGait[index] != SLHActorArt.Gait(c, true)) Fail(errors, "The guardian of chapter " + c + " is posed as gait " + view.limbGait[index] + "; the art says " + SLHActorArt.Gait(c, true) + ".");
                for (int bone = 0; bone < 8; bone++)
                {
                    if (!SLHActorArt.Used(c, true, bone)) continue;
                    Transform limb = view.limbs[index * 8 + bone];
                    if (limb == null || view.chapterModels[index] == null || limb.parent != view.chapterModels[index].transform) Fail(errors, "The guardian of chapter " + c + " has no " + SLHActorArt.BoneNames[bone] + " under its model.");
                }
            }
        }
    }

    private static bool ChapterHint(int kind)
    {
        return (kind >= 1 && kind <= 6) || kind == 11 || kind == 12 || kind == 17;
    }

    // Guardian stations SLHCombat.UseBossNode answers for: 3, 6, 3, 4, 3, 3 and 6 per chapter. The other stations
    // are never built, so those entries must stay empty.
    private static bool BossStationUsed(int chapter, int node)
    {
        if (chapter == 2) return node < 3 || (node >= 4 && node <= 6);
        if (chapter == 7) return node < 6;
        if (chapter == 4) return node < 4;
        return node < 3;
    }

    // Length 56, filled on the six puzzle nodes of every chapter (42) and empty on the last two places of each, the
    // anchors of the secret and the old echo: those keep whole visuals of their own (SLHGame.collectibleVisuals).
    private static void RequirePuzzleNodes(UnityEngine.Object[] values, string name, List<string> errors)
    {
        if (values == null || values.Length != 56)
        {
            Fail(errors, name + " must contain 56 entries.");
            return;
        }
        int filled = 0;
        for (int i = 0; i < 56; i++)
        {
            bool used = i % 8 < 6;
            if (used && values[i] == null) Fail(errors, name + "[" + i + "] is missing.");
            if (!used && values[i] != null) Fail(errors, name + "[" + i + "] names a place that is no puzzle node: the secret and the old echo keep whole visuals of their own.");
            if (values[i] != null) filled++;
        }
        if (filled != 42) Fail(errors, name + " must name the 42 built puzzle nodes; found " + filled + ".");
    }

    // Length 56, filled exactly where each chapter's fight uses a guardian station: 28 in all.
    private static void RequireStations(UnityEngine.Object[] values, string name, List<string> errors)
    {
        if (values == null || values.Length != 56)
        {
            Fail(errors, name + " must contain 56 entries.");
            return;
        }
        int filled = 0;
        for (int i = 0; i < 56; i++)
        {
            bool used = BossStationUsed(1 + i / 8, i % 8);
            if (used && values[i] == null) Fail(errors, name + "[" + i + "] is missing.");
            if (!used && values[i] != null) Fail(errors, name + "[" + i + "] names a guardian station the fight does not use.");
            if (values[i] != null) filled++;
        }
        if (filled != 28) Fail(errors, name + " must name the 28 built guardian stations; found " + filled + ".");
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

    // The things a held blade strikes in VR, and no others: the mechanism nodes (action 6), the anvil's words (4), the
    // fire's (5), the boundary lamps (7) and the caches (17), 105 in all. Each stands where the blade's ray looks (the
    // Default layer: the ray leaves out the layers of the view models, the players and the pickups, as the press of
    // the eye does) and is wide enough for a tip to find: an invisible trigger box a metre and a half and more across.
    // What is only words, a seat, a key or a card must not be struck: a swing beside it would press it.
    private static void ValidateStrikes(SLHInteraction[] interactions, List<string> errors)
    {
        int things = 0, marked = 0;
        foreach (SLHInteraction interaction in interactions)
        {
            bool thing = interaction.action == 4 || interaction.action == 5 || interaction.action == 6 || interaction.action == 7 || interaction.action == 17;
            if (thing) things++;
            if (thing && !interaction.strike)
                Fail(errors, Path(interaction.transform) + " is a thing a held blade strikes in VR (action " + interaction.action + "), and is not marked to be struck.");
            if (!thing && interaction.strike)
                Fail(errors, Path(interaction.transform) + " is pressed and never struck (action " + interaction.action + "), and is marked to be struck.");
            if (!interaction.strike) continue;
            marked++;
            Require(interaction.gameObject.layer == 0, errors, Path(interaction.transform) + " takes a blade's blow and must stand on the Default layer, where the blade looks; it is on layer " + interaction.gameObject.layer + ".");
            BoxCollider box = interaction.GetComponent<BoxCollider>();
            Vector3 size = box != null ? Vector3.Scale(box.size, box.transform.lossyScale) : Vector3.zero;
            Require(box != null && box.isTrigger && Mathf.Min(size.x, Mathf.Min(size.y, size.z)) >= 1.5f,
                errors, Path(interaction.transform) + " takes a blade's blow and must be an invisible trigger box a metre and a half and more across; it is " + size.ToString("0.0") + ".");
            // A shot's press reaches as far as a shot may press (SLHPlayer.ShotPressReach): a bow's arrow, ten metres off.
            Require(interaction.strikeReach >= SLHPlayer.ShotPressReach, errors, Path(interaction.transform) + " takes a shot's press, which must reach " + SLHPlayer.ShotPressReach + " m; its strikeReach is " + interaction.strikeReach + ".");
        }
        Require(things == 105 && marked == 105, errors, "105 things take a blade's blow in VR: 70 mechanism nodes, 7 anvils, 7 fires, 7 boundary lamps and 14 caches; " + things + " stand, " + marked + " are marked.");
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
