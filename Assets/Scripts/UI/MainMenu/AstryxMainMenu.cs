using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public sealed class AstryxMainMenu : MonoBehaviour
{
    [SerializeField] string gameplayScene = "DemoRoom";
    [Tooltip("Turn off to let the team's scene loader handle Start Mission through the event below.")]
    [SerializeField] bool useBuiltInSceneLoader = true;
    [SerializeField] UnityEvent startMissionRequested = new UnityEvent();
    AstryxMainMenuView view;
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
        view = new AstryxMainMenuView(document.rootVisualElement, StartMission, Quit,
            volume => AudioListener.volume = volume, AudioListener.volume);
    }
    void OnDisable() { view?.Dispose(); view = null; }
    void StartMission()
    {
        if (!useBuiltInSceneLoader)
        {
            startMissionRequested.Invoke();
            return;
        }
        if (string.IsNullOrWhiteSpace(gameplayScene) || !Application.CanStreamedLevelBeLoaded(gameplayScene))
        {
            view.ShowStatus("The mission is not available yet. Please return after the game is set up.");
            Debug.LogWarning("Add the configured gameplay scene to the active Build Profile scene list: " + gameplayScene, this);
            return;
        }
        try
        {
            view.SetStarting(true);
            var operation = SceneManager.LoadSceneAsync(gameplayScene);
            if (operation == null) throw new InvalidOperationException("No scene load operation was created.");
        }
        catch (Exception error)
        {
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
