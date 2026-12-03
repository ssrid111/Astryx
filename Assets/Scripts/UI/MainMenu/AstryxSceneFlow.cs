using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class AstryxSceneFlow : MonoBehaviour
{
    public const string MenuScene = "Astryx Main Menu";
    public const string LevelOne = "Level1";
    public const string LevelTwo = "Level2 Repair Table";
    public const string LevelThree = "Level3 Navigation Log";
    [SerializeField] string nextLevelScene;
    [SerializeField] Button nextLevelButton;

    [Header("Optional scene transition audio")]
    [SerializeField] AudioSource transitionAudio;
    bool loading;

    static AudioClip lastMusicClip;
    static float lastMusicPosition;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetMusicPosition() { lastMusicClip = null; lastMusicPosition = 0f; }

    public static void SetBackgroundMusic(AudioSource source, bool playing)
    {
        if (source == null || source.clip == null) return;
        if (playing && !source.isPlaying)
        {
            if (lastMusicClip == source.clip && lastMusicPosition < source.clip.length)
                source.time = lastMusicPosition;
            source.Play();
        }
        else if (!playing && source.isPlaying)
        {
            lastMusicClip = source.clip;
            lastMusicPosition = source.time;
            source.Stop();
        }
    }

    void Start()
    {
        if (nextLevelButton != null)
            nextLevelButton.gameObject.SetActive(!string.IsNullOrEmpty(nextLevelScene) &&
                Application.CanStreamedLevelBeLoaded(nextLevelScene));
    }
    public static bool LoadMenu() => Load(MenuScene);
    public static bool Load(string scene)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
        SceneManager.LoadSceneAsync(scene); return true;
    }
    public void ReturnToMenu()
    {
        if (!LoadMenu()) Debug.LogError("Main menu scene is unavailable.", this);
    }

    public void ReplayLevel() => Load(gameObject.scene.name);

    public void ContinueToNextLevel()
    {
        if (loading) return;
        if (string.IsNullOrEmpty(nextLevelScene) || !Application.CanStreamedLevelBeLoaded(nextLevelScene))
        {
            Debug.LogError("The next level is unavailable in the active scene list.", this);
            return;
        }
        if (transitionAudio == null || transitionAudio.clip == null) Load(nextLevelScene);
        else StartCoroutine(ContinueWithAudio());
    }
    IEnumerator ContinueWithAudio()
    {
        loading = true;
        if (nextLevelButton != null) nextLevelButton.interactable = false;
        transitionAudio.Play();
        yield return new WaitForSecondsRealtime(Mathf.Min(.6f, transitionAudio.clip.length));
        Load(nextLevelScene);
    }
}
