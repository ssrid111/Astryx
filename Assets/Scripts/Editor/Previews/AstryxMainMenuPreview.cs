using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class AstryxMainMenuPreview : EditorWindow
{
    const string LayoutPath = "Assets/Scripts/Runtime/MainMenu/AstryxMainMenu.uxml";
    AstryxMainMenuView view;

    [MenuItem("Tools/Astryx/Main Menu/Open Interactive Preview")]
    public static void Open()
    {
        var window = GetWindow<AstryxMainMenuPreview>();
        window.titleContent = new GUIContent("Astryx Main Menu");
        window.minSize = new Vector2(1000, 700);
        window.Show();
    }
    public void CreateGUI()
    {
        view?.Dispose(); rootVisualElement.Clear();
        var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
        if (layout == null) { rootVisualElement.Add(new Label("Main menu UXML could not be found.")); return; }
        layout.CloneTree(rootVisualElement);
        rootVisualElement[0].style.flexGrow = 1;
        view = new AstryxMainMenuView(rootVisualElement,
            () => view.ShowStatus("Preview ready. In the game, this opens Level 1: Restore the Power."),
            () => view.ShowStatus("Preview only. Quit closes the standalone game."),
            _ => { }, 1f, () => view.ShowStatus("Preview: Level 2 opens the 12-card matching game."),
            startLevelThree: () => view.ShowStatus("Preview: Level 3 opens the wall riddle."),
            startLevelFour: () => view.ShowStatus("Preview: Level 4 opens the distress beacon room."));
    }
    void OnDisable() { view?.Dispose(); view = null; }

    [MenuItem("Tools/Astryx/Main Menu/Create Separate Menu Scene")]
    public static void CreateScene()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play Mode before creating a menu scene."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
        if (layout == null) { Debug.LogError("Main menu UXML is missing."); return; }
        var path = EditorUtility.SaveFilePanelInProject("Save Astryx main menu scene", "Astryx Main Menu", "unity", "Choose a new scene path.");
        if (string.IsNullOrEmpty(path)) return;
        // Never replace a teammate's existing scene.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
        { Debug.LogWarning("Choose a new filename; the existing scene was not replaced."); return; }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var panel = ScriptableObject.CreateInstance<PanelSettings>();
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1600, 900);
        panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panel.match = 0.5f;
        var panelPath = AssetDatabase.GenerateUniqueAssetPath(System.IO.Path.ChangeExtension(path, null) + "Panel.asset");
        AssetDatabase.CreateAsset(panel, panelPath);
        var obj = new GameObject("Astryx Main Menu");
        obj.SetActive(false);
        var doc = obj.AddComponent<UIDocument>();
        doc.panelSettings = panel; doc.visualTreeAsset = layout;
        obj.AddComponent<AstryxMainMenu>();
        var camera = new GameObject("Menu Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.44f, 0.54f, 0.78f);
        camera.gameObject.AddComponent<AudioListener>();
        obj.SetActive(true);
        EditorSceneManager.SaveScene(scene, path);
        Selection.activeGameObject = obj;
        Debug.Log("Separate main menu scene created. Add it before Level1 and Swetha Scene Level 2 in your Build Profile when ready. Existing scenes and build settings were not changed.");
    }
}
