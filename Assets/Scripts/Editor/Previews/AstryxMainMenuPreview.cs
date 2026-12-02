using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AstryxMainMenuPreview
{
    const string MenuPath = "Assets/Scenes/Astryx Main Menu.unity";

    [MenuItem("Tools/Astryx/Main Menu/Open Menu Scene")]
    public static void Open()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
    }

    [MenuItem("Tools/Astryx/Main Menu/Create Separate Menu Scene")]
    public static void CreateScene()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var path = EditorUtility.SaveFilePanelInProject("Copy Astryx main menu scene", "Astryx Main Menu Copy",
            "unity", "Choose where to save a copy of the editable menu scene.");
        if (string.IsNullOrEmpty(path)) return;
        if (!AssetDatabase.CopyAsset(MenuPath, path))
        {
            Debug.LogError("Could not copy the main menu scene. Choose a new filename.");
            return;
        }

        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }
}
