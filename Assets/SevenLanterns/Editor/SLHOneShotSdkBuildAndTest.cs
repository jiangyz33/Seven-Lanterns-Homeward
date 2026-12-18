#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Editor;

public static class SLHOneShotSdkBuildAndTest
{
    private static double startedAt;
    private static bool waiting;

    [MenuItem("Seven Lanterns/Build and Test SDK World")]
    private static void StartBuildAndTest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[SLH SDK Build & Test] Exit Play Mode before testing the world.");
            return;
        }

        if (waiting)
        {
            Debug.LogWarning("[SLH SDK Build & Test] A request is already waiting for the SDK builder.");
            return;
        }

        if (VRCSdkControlPanel.window == null &&
            !EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel"))
        {
            Debug.LogError("[SLH SDK Build & Test] Could not open the VRChat SDK Control Panel.");
            return;
        }

        startedAt = EditorApplication.timeSinceStartup;
        waiting = true;
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    private static async void Poll()
    {
        if (!waiting)
            return;

        if (EditorApplication.timeSinceStartup - startedAt > 120d)
        {
            Stop();
            Debug.LogError("[SLH SDK Build & Test] SDK World Builder did not become valid within 120 seconds.");
            return;
        }

        if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out IVRCSdkWorldBuilderApi builder))
            return;

        if (!builder.IsValidBuilder(out _))
            return;

        Stop();

        try
        {
            await builder.BuildAndTest();
            Debug.Log("[SLH SDK Build & Test] SDK BuildAndTest completed. No upload operation was requested.");
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
        }
    }

    private static void Stop()
    {
        waiting = false;
        EditorApplication.update -= Poll;
    }
}
#endif
