#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SLHTemporaryInputSettings
{
    [MenuItem("Seven Lanterns/Apply ClientSim Input Mode (Both)")]
    private static void ApplyBoth()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.InvalidOperationException("Exit Play Mode before changing input backends.");

        UnityEngine.Object playerSettingsAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/ProjectSettings.asset");
        SerializedObject serializedSettings = new SerializedObject(playerSettingsAsset);
        SerializedProperty activeInputHandler = serializedSettings.FindProperty("activeInputHandler");
        if (activeInputHandler == null)
            throw new System.InvalidOperationException("Could not locate Player Active Input Handling setting.");

        activeInputHandler.intValue = 2;
        serializedSettings.ApplyModifiedProperties();
        EditorUtility.SetDirty(playerSettingsAsset);
        AssetDatabase.SaveAssets();
        serializedSettings.Update();
        Debug.Log("[Seven Lanterns] Active Input Handling value is " + activeInputHandler.intValue + " (Both=2); legacy UnityEngine.Input remains enabled.");
    }
}
#endif
