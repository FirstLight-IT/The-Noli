using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class GuestArrivalPlaytestMenu
{
    private const string MenuPath = "Tools/The Noli/Playtest Guest Arrival";
    private const string MansionPath = "Assets/Scenes/Mansion.unity";
    private const string PreviousStartSceneKey = GuestArrivalPlaytest.SessionKey + ".PreviousStartScene";

    static GuestArrivalPlaytestMenu()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    [MenuItem(MenuPath)]
    private static void StartPlaytest()
    {
        SceneAsset mansion = AssetDatabase.LoadAssetAtPath<SceneAsset>(MansionPath);
        if (mansion == null)
        {
            Debug.LogError($"Guest Arrival playtest could not load {MansionPath}.");
            return;
        }

        SceneAsset previousStartScene = EditorSceneManager.playModeStartScene;
        SessionState.SetString(PreviousStartSceneKey, previousStartScene != null
            ? AssetDatabase.GetAssetPath(previousStartScene)
            : string.Empty);
        SessionState.SetBool(GuestArrivalPlaytest.SessionKey, true);
        EditorSceneManager.playModeStartScene = mansion;
        EditorApplication.isPlaying = true;
    }

    [MenuItem(MenuPath, true)]
    private static bool CanStartPlaytest() => !EditorApplication.isPlayingOrWillChangePlaymode;

    private static void OnPlayModeStateChanged(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredEditMode || !GuestArrivalPlaytest.IsRequested)
            return;

        string previousPath = SessionState.GetString(PreviousStartSceneKey, string.Empty);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previousPath)
            ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(previousPath);
        SessionState.EraseString(PreviousStartSceneKey);
        SessionState.EraseBool(GuestArrivalPlaytest.SessionKey);
    }
}
