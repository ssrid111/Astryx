using TMPro;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Scene transitions and menu links only. Original AlyssaScene assets and backend scripts stay unchanged.
public sealed class AstryxSceneFlow : MonoBehaviour
{
    public const string MenuScene = "Astryx Main Menu";
    public const string LevelOne = "AlyssaScene";
    public const string LevelTwo = "Swetha Scene Level 2";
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
        // Add navigation to the existing Canvas at runtime, without resaving the teammate's scene.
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
            var close = canvas.transform.Find("Mission Complete/Panel/Close");
            if (close == null) continue;
            var source = close.GetComponent<Button>();
            var next = Instantiate(source, source.transform.parent);
            next.name = "Continue to Level 2";
            var left = (RectTransform)source.transform;
            var right = (RectTransform)next.transform;
            var center = left.anchoredPosition;
            left.sizeDelta = right.sizeDelta = new Vector2(300, left.sizeDelta.y);
            left.anchoredPosition = center + new Vector2(-165, 0);
            right.anchoredPosition = center + new Vector2(165, 0);
            next.GetComponentInChildren<TMP_Text>().text = "LEVEL 2";
            next.onClick = new Button.ButtonClickedEvent();
            next.onClick.AddListener(() => { if (!Load(LevelTwo)) Debug.LogError("Level 2 scene is unavailable."); });
        }
    }
}
