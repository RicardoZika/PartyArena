using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ArenaPlayEntry
{
    const string SceneFolder = "Assets/PartyArena/Scenes/";
    const string OverrideKey = "PartyArena.PlayEntryOwned";
    const string PreviousKey = "PartyArena.PreviousPlayEntry";

    static ArenaPlayEntry()
    {
        EditorSceneManager.activeSceneChangedInEditMode += (_, next) => Apply(next);
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += SyncActiveScene;
        };
        EditorApplication.delayCall += SyncActiveScene;
    }

    static void SyncActiveScene() => Apply(SceneManager.GetActiveScene());

    static void Apply(Scene scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        bool ownsOverride = SessionState.GetBool(OverrideKey, false);
        if (scene.path.StartsWith(SceneFolder, System.StringComparison.Ordinal))
        {
            if (!ownsOverride)
            {
                SessionState.SetString(PreviousKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
                SessionState.SetBool(OverrideKey, true);
            }
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path);
        }
        else if (ownsOverride)
        {
            var previousPath = SessionState.GetString(PreviousKey, "");
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(previousPath);
            SessionState.SetBool(OverrideKey, false);
        }
    }
}
