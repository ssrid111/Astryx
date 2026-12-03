using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class AstryxMainMenu : MonoBehaviour
{
    [SerializeField] string gameplayScene = AstryxSceneFlow.LevelOne;
    [Tooltip("Turn off to let the team's scene loader handle Start Mission through the event below.")]
    [SerializeField] bool useBuiltInSceneLoader = true;
    [SerializeField] UnityEvent startMissionRequested = new UnityEvent();

    [SerializeField] CanvasGroup home;
    [SerializeField] GameObject modal;
    [SerializeField] Button startButton, backButton;
    [SerializeField] Button[] levelButtons;
    [SerializeField] TMP_Text startLabel, homeStatus, modalStatus, volumeLabel, motionLabel;
    [SerializeField] Slider volumeSlider;
    [SerializeField] RectTransform astronautArt;
    [SerializeField] EventSystem eventSystem;

    [Header("Scene audio")]
    [SerializeField] AudioSource musicAudio, uiAudio, transitionAudio;
    [SerializeField] AudioClip clickClip, pageClip;
    float nextClick, nextPageSound;

    const string VolumeKey = "Astryx.Menu.MasterVolume";
    const string MotionKey = "Astryx.Menu.ReduceMotion";

    GameObject currentPage, returnFocus;
    Vector2 astronautPosition;
    string startText;
    bool loading, reducedMotion;
    float motionPhase;

    void Awake()
    {
        astronautPosition = astronautArt.anchoredPosition;
        startText = startLabel.text;
    }

    void OnEnable()
    {
        loading = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, AudioListener.volume));
        volumeSlider.SetValueWithoutNotify(AudioListener.volume * 100f);
        volumeLabel.text = $"{volumeSlider.value:0}%";
        reducedMotion = PlayerPrefs.GetInt(MotionKey, 0) == 1;
        UpdateMotionLabel();
        SetLoading(false);
        AstryxSceneFlow.SetBackgroundMusic(musicAudio, true);
    }

    void Update()
    {
        if (currentPage != null && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true))
            Back();

        if (reducedMotion || currentPage != null) return;
        motionPhase += Time.unscaledDeltaTime;
        astronautArt.anchoredPosition = astronautPosition + Vector2.up * (Mathf.Sin(motionPhase) * 7f);
    }

    public void OpenPage(GameObject page)
    {
        if (loading || page == null || page == currentPage) return;
        if (currentPage == null)
            returnFocus = eventSystem.currentSelectedGameObject;
        else
            currentPage.SetActive(false);

        PlayPageSound();
        currentPage = page;
        modalStatus.text = "";
        home.interactable = home.blocksRaycasts = false;
        modal.SetActive(true);
        currentPage.SetActive(true);
        var first = page.GetComponentInChildren<Selectable>();
        (first != null ? first : backButton).Select();
    }

    public void Back()
    {
        if (loading || currentPage == null) return;
        PlayPageSound();
        currentPage.SetActive(false);
        currentPage = null;
        modal.SetActive(false);
        home.interactable = home.blocksRaycasts = true;
        eventSystem.SetSelectedGameObject(returnFocus != null ? returnFocus : startButton.gameObject);
    }

    public void SetVolume(float percent)
    {
        AudioListener.volume = Mathf.Clamp01(percent / 100f);
        volumeLabel.text = $"{AudioListener.volume * 100f:0}%";
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
    }

    public void ToggleReducedMotion()
    {
        reducedMotion = !reducedMotion;
        PlayerPrefs.SetInt(MotionKey, reducedMotion ? 1 : 0);
        if (reducedMotion) astronautArt.anchoredPosition = astronautPosition;
        UpdateMotionLabel();
    }

    void UpdateMotionLabel() => motionLabel.text = reducedMotion ? "Reduce menu motion: On" : "Reduce menu motion: Off";

    void OnDisable()
    {
        PlayerPrefs.Save();
        AstryxSceneFlow.SetBackgroundMusic(musicAudio, false);
        if (uiAudio != null) uiAudio.Stop();
        if (transitionAudio != null) transitionAudio.Stop();
    }
    void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }
    void OnApplicationQuit() => PlayerPrefs.Save();

    public void StartMission()
    {
        if (!useBuiltInSceneLoader)
        {
            startMissionRequested.Invoke();
            return;
        }
        LoadMission(gameplayScene);
    }

    public void LoadMission(string scene)
    {
        if (loading) return;
        if (string.IsNullOrWhiteSpace(scene) || !Application.CanStreamedLevelBeLoaded(scene))
        {
            ShowStatus("This mission is unavailable.");
            Debug.LogWarning($"Add {scene} to the active Build Profile scene list.", this);
            return;
        }

        try
        {
            PlayerPrefs.Save();
            SetLoading(true);
            ShowStatus("Launching mission…");
            if (transitionAudio != null && transitionAudio.clip != null)
                StartCoroutine(LoadWithAudio(scene));
            else LoadScene(scene);
        }
        catch (Exception error)
        {
            SetLoading(false);
            ShowStatus("The mission could not start. Please try again.");
            Debug.LogException(error, this);
        }
    }

    IEnumerator LoadWithAudio(string scene)
    {
        transitionAudio.Play();
        yield return new WaitForSecondsRealtime(Mathf.Min(.6f, transitionAudio.clip.length));
        LoadScene(scene);
    }

    void LoadScene(string scene)
    {
        try
        {
            if (SceneManager.LoadSceneAsync(scene) == null)
                throw new InvalidOperationException("No scene load operation was created.");
        }
        catch (Exception error)
        {
            SetLoading(false);
            ShowStatus("The mission could not start. Please try again.");
            Debug.LogException(error, this);
        }
    }

    public void PlayClick()
    {
        if (uiAudio == null || clickClip == null || Time.unscaledTime < nextClick) return;
        nextClick = Time.unscaledTime + .2f;
        uiAudio.PlayOneShot(clickClip, .2f);
    }

    void PlayPageSound()
    {
        if (uiAudio == null || pageClip == null || Time.unscaledTime < nextPageSound) return;
        nextPageSound = Time.unscaledTime + .6f;
        uiAudio.PlayOneShot(pageClip, .12f);
    }

    void ShowStatus(string text)
    {
        var label = currentPage == null ? homeStatus : modalStatus;
        label.text = text;
    }

    void SetLoading(bool value)
    {
        loading = value;
        home.interactable = !value && currentPage == null;
        foreach (var button in levelButtons)
            button.interactable = !value;
        backButton.interactable = !value;
        startLabel.text = value ? "LAUNCHING…" : startText;
    }

    public void Quit()
    {
        if (Application.isEditor) ShowStatus("Quit closes the game in a standalone build.");
        else if (Application.platform == RuntimePlatform.WebGLPlayer) ShowStatus("Close this browser tab to leave the game.");
        else Application.Quit();
    }
}
