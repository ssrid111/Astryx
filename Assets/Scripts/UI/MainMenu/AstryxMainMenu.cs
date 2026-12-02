using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public sealed class AstryxMainMenu : MonoBehaviour
{
    [SerializeField] string gameplayScene = AstryxSceneFlow.LevelOne;
    [SerializeField] string levelTwoScene = AstryxSceneFlow.LevelTwo;
    [Tooltip("Turn off to let the team's scene loader handle Start Mission through the event below.")]
    [SerializeField] bool useBuiltInSceneLoader = true;
    [SerializeField] UnityEvent startMissionRequested = new UnityEvent();
    const string VolumeKey = "Astryx.Menu.MasterVolume";
    const string MotionKey = "Astryx.Menu.ReduceMotion";
    AstryxMainMenuView view;
    bool loading;
    UIDocument document;

    void OnEnable()
    {
        document = GetComponent<UIDocument>();
        if (document.visualTreeAsset == null || document.panelSettings == null)
        {
            Debug.LogError("Assign the Astryx main menu UXML and Panel Settings to the UIDocument.", this);
            return;
        }
        // Rebuild on enable so callbacks cannot accumulate after disabling/re-enabling.
        document.rootVisualElement.Clear();
        document.visualTreeAsset.CloneTree(document.rootVisualElement);
        document.rootVisualElement[0].style.flexGrow = 1;
        loading = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, AudioListener.volume));
        view = new AstryxMainMenuView(document.rootVisualElement, StartMission, Quit,
            SetVolume, AudioListener.volume, () => LoadMission(levelTwoScene),
            PlayerPrefs.GetInt(MotionKey, 0) == 1, SetReducedMotion,
            () => LoadMission(AstryxSceneFlow.LevelThree), () => LoadMission(AstryxSceneFlow.LevelFour));
    }
    void OnDisable() { PlayerPrefs.Save(); view?.Dispose(); view = null; }
    void SetVolume(float volume)
    {
        AudioListener.volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
    }
    void SetReducedMotion(bool reduced) => PlayerPrefs.SetInt(MotionKey, reduced ? 1 : 0);
    void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }
    void OnApplicationQuit() => PlayerPrefs.Save();
    void StartMission()
    {
        if (!useBuiltInSceneLoader)
        {
            startMissionRequested.Invoke();
            return;
        }
        LoadMission(gameplayScene);
    }
    void LoadMission(string scene)
    {
        if (loading) return;
        if (string.IsNullOrWhiteSpace(scene) || !Application.CanStreamedLevelBeLoaded(scene))
        {
            view.ShowStatus("The mission is not available yet. Please return after the game is set up.");
            Debug.LogWarning("Add the configured gameplay scene to the active Build Profile scene list: " + scene, this);
            return;
        }
        try
        {
            loading = true;
            PlayerPrefs.Save();
            view.SetStarting(true);
            var operation = SceneManager.LoadSceneAsync(scene);
            if (operation == null) throw new InvalidOperationException("No scene load operation was created.");
        }
        catch (Exception error)
        {
            loading = false;
            view.SetStarting(false);
            view.ShowStatus("The mission could not start. Please try again.");
            Debug.LogException(error, this);
        }
    }
    void Quit()
    {
        if (Application.isEditor) { view.ShowStatus("Quit closes the game in a standalone build."); return; }
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        { view.ShowStatus("You can close this browser tab to leave the game."); return; }
        Application.Quit();
    }
}
