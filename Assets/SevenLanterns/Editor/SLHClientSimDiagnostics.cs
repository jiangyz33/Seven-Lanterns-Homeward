#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.ClientSim;
using VRC.SDK3.Components;
using VRC.SDK3.Editor;
using VRC.SDKBase;
using VRC.Udon;
using VRCStationComponent = VRC.SDK3.Components.VRCStation;

public static class SLHClientSimDiagnostics
{
    private static double sdkBuildPollStarted;
    private static bool sdkBuildPolling;

    [MenuItem("Seven Lanterns/Test ClientSim Camp Station")]
    private static void TestCampStation()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!EditorApplication.isPlaying || !Utilities.IsValid(local))
        {
            Debug.LogWarning("[SLH Station Probe] Enter ClientSim Play Mode first.");
            return;
        }

        SLHInteraction interaction = Object.FindObjectsOfType<SLHInteraction>(true)
            .FirstOrDefault(candidate => candidate != null && candidate.action == 21 && candidate.station != null);
        if (interaction == null)
        {
            Debug.LogError("[SLH Station Probe] No configured station interaction was found.");
            return;
        }

        VRCStationComponent station = interaction.station;
        UdonBehaviour interactionBehaviour = interaction.GetComponent<UdonBehaviour>();
        UdonBehaviour stationBehaviour = station.GetComponent<UdonBehaviour>();
        if (interactionBehaviour == null || stationBehaviour == null || stationBehaviour.programSource == null)
        {
            Debug.LogError("[SLH Station Probe] Interaction or station program binding is missing.");
            return;
        }

        local.TeleportTo(interaction.transform.position, interaction.transform.rotation);
        interactionBehaviour.Interact();
        Debug.Log("[SLH Station Probe] real Interact() dispatched; station=" + station.name
            + ", program=" + stationBehaviour.programSource.name
            + ", position=" + local.GetPosition());
        EditorApplication.delayCall += () => EditorApplication.delayCall += () =>
        {
            if (station == null || !EditorApplication.isPlaying) return;
            VRCPlayerApi seated = station.GetComponent<ClientSimStationHelper>()?.GetCurrentSittingPlayer();
            Debug.Log("[SLH Station Probe] entered=" + (Utilities.IsValid(seated) && seated.isLocal)
                + ", currentPlayer=" + (Utilities.IsValid(seated) ? seated.playerId.ToString() : "none"));
            station.ExitStation(local);
            EditorApplication.delayCall += () => EditorApplication.delayCall += () =>
            {
                if (station == null || !EditorApplication.isPlaying) return;
                VRCPlayerApi afterExit = station.GetComponent<ClientSimStationHelper>()?.GetCurrentSittingPlayer();
                Debug.Log("[SLH Station Probe] exited=" + !Utilities.IsValid(afterExit)
                    + ", currentPlayer=" + (Utilities.IsValid(afterExit) ? afterExit.playerId.ToString() : "none"));
            };
        };
    }

    [MenuItem("Seven Lanterns/Build SDK World (Build only)")]
    private static void BuildSdkWorld()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[SLH SDK Build] Exit Play Mode before running the SDK build.");
            return;
        }

        if (sdkBuildPolling)
        {
            Debug.LogWarning("[SLH SDK Build] A build request is already waiting for the SDK panel.");
            return;
        }

        if (!EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel"))
        {
            Debug.LogError("[SLH SDK Build] Could not open the VRChat SDK Control Panel.");
            return;
        }

        sdkBuildPolling = true;
        sdkBuildPollStarted = EditorApplication.timeSinceStartup;
        EditorApplication.update -= PollSdkBuild;
        EditorApplication.update += PollSdkBuild;
    }

    private static async void PollSdkBuild()
    {
        if (!sdkBuildPolling) return;
        if (EditorApplication.timeSinceStartup - sdkBuildPollStarted < .5d) return;
        if (EditorApplication.timeSinceStartup - sdkBuildPollStarted > 120d)
        {
            sdkBuildPolling = false;
            EditorApplication.update -= PollSdkBuild;
            Debug.LogError("[SLH SDK Build] SDK Control Panel did not expose the world builder within 120 seconds.");
            return;
        }

        if (VRCSdkControlPanel.window == null) return;
        if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out IVRCSdkWorldBuilderApi builder)) return;

        if (!builder.IsValidBuilder(out _)) return;

        sdkBuildPolling = false;
        EditorApplication.update -= PollSdkBuild;
        try
        {
            string bundlePath = await builder.Build();
            Debug.Log("[SLH SDK Build] Build-only succeeded; bundle=" + bundlePath
                + ". No Build & Test or upload operation was requested.");
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
        }
    }

    [MenuItem("Seven Lanterns/Inspect ClientSim Runtime")]
    private static void Inspect()
    {
        ClientSimMain clientSim = Object.FindObjectOfType<ClientSimMain>(true);
        VRCPlayerApi local = Networking.LocalPlayer;
        SLHPlayer[] adapters = Object.FindObjectsOfType<SLHPlayer>(true);
        Debug.Log("[SLH ClientSim Probe] playing=" + EditorApplication.isPlaying
            + ", hasClientSim=" + ClientSimMain.HasInstance()
            + ", networkReady=" + (clientSim != null && clientSim.IsNetworkReady())
            + ", localPlayer=" + Utilities.IsValid(local)
            + (Utilities.IsValid(local) ? " id=" + local.playerId + " name=" + local.displayName : "")
            + ", scene=" + SceneManager.GetActiveScene().path
            + ", adapters=" + adapters.Length);

        foreach (SLHPlayer adapter in adapters)
        {
            if (adapter == null) continue;
            object restored = adapter.GetProgramVariable("restored");
            object accepted = adapter.GetProgramVariable("accepted");
            object slot = adapter.GetProgramVariable("localSlot");
            object hudValue = adapter.GetProgramVariable("hudText");
            string hud = hudValue is UnityEngine.UI.Text text ? text.text : "<missing HUD text>";
            Debug.Log("[SLH ClientSim Probe] adapter=" + adapter.name
                + ", restored=" + restored
                + ", accepted=" + accepted
                + ", localSlot=" + slot
                + ", hud=\"" + hud + "\"");
        }
    }
}
#endif
