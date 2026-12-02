using TMPro;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Scene transitions and menu links only. Original Level1 assets and backend scripts stay unchanged.
public sealed class AstryxSceneFlow : MonoBehaviour
{
    public const string MenuScene = "Astryx Main Menu";
    public const string LevelOne = "Level1";
    public const string LevelTwo = "Swetha Scene Level 2";
    public const string LevelThree = "Level3";
    public const string LevelFour = "Level4";
    static AstryxSceneFlow instance;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() => instance = null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        if (instance != null) return;
        instance = new GameObject("Astryx Scene Flow").AddComponent<AstryxSceneFlow>();
        DontDestroyOnLoad(instance.gameObject);
    }
    void OnEnable() => SceneManager.sceneLoaded += SceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= SceneLoaded;
    public static bool LoadMenu() => Load(MenuScene);
    public static bool Load(string scene)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
        SceneManager.LoadSceneAsync(scene); return true;
    }
    void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != LevelOne) return;
        foreach (var root in scene.GetRootGameObjects())
        {
            var ui = root.GetComponentInChildren<AstryxUI>(true);
            if (ui == null) continue;
            var canvas = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).FirstOrDefault(c => c.name == "Astryx UI");
            if (canvas == null) return;
            var pauseLink = canvas.transform.Find("Mission Menu/Panel/Mission Brief");
            if (pauseLink != null)
            {
                var button = pauseLink.GetComponent<Button>();
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(() => { if (!LoadMenu()) Debug.LogError("Main menu scene is unavailable."); });
                button.GetComponentInChildren<TMP_Text>().text = "MAIN MENU";
            }
            var next = canvas.transform.Find("Mission Complete/Panel/Continue to Level 2")?.GetComponent<Button>();
            if (next == null) continue;
            next.onClick.AddListener(() => { if (!Load(LevelTwo)) Debug.LogError("Level 2 scene is unavailable."); });
        }
    }
}
