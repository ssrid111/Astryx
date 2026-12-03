using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================================
// WallSequencePuzzle
// Author: Hamitha Viyyapu
//
// The wall panel displays the riddle. Pressing the wall symbols in the
// correct order opens the exit.
//   - Wrong button: progress resets, the player loses oxygen, the screen
//     shakes and every symbol slides to a different wall spot.
//   - EQUIPMENT FAILURE: the buttons are offline until it expires.
//   - HINT: the riddle emphasizes the words that identify the symbols.
// =============================================================================
[DefaultExecutionOrder(-5)]
public class WallSequencePuzzle : MonoBehaviour
{
    [Header("Room")]
    [SerializeField] private FateEffectController fate;
    [SerializeField] private ExitDoor             exitDoor;

    [Header("Puzzle")]
    [SerializeField] private WallButton[] buttons;
    [SerializeField] private string[]     order = { "Bolt", "Star", "Orbit", "Waves", "Flower" };
    [SerializeField] private float        wrongPressOxygenPenalty = 8f;
    [SerializeField] private bool         shuffleOnMistake = true;
    [SerializeField] private float        shuffleDelay   = 0.35f;
    [SerializeField] private float        shuffleSeconds = 0.6f;

    [Header("Riddle")]
    [SerializeField] private Transform        riddleInteractPoint;
    [SerializeField] private PlayerInventory  player;
    [SerializeField, Min(0.1f)] private float riddleReadDistance = 1.5f;
    [SerializeField] private AstryxUI         roomUI;
    [SerializeField] private TMP_Text         riddleBody;
    [SerializeField] private TMP_Text         riddlePrompt;
    [SerializeField] private SpriteRenderer[] progressLights;

    [Header("Feel")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip   correctClip;
    [SerializeField] private AudioClip   wrongClip;
    [SerializeField] private AudioClip   solvedClip;
    [SerializeField] private AudioClip   doorOpeningClip;
    [SerializeField] private float       solvedOxygenBonus = 15f;
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private float       shakeAmount  = 0.18f;
    [SerializeField] private float       shakeSeconds = 0.35f;

    [Header("Colors")]
    [SerializeField] private Color correctColor = new Color(0.45f, 1f, 0.6f);
    [SerializeField] private Color wrongColor   = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private Color offlineColor = new Color(0.45f, 0.45f, 0.5f);
    [SerializeField] private Color lightOff     = new Color(0.2f, 0.22f, 0.3f);

    private WallSequence sequence;
    private readonly System.Random random = new System.Random();
    private bool shuffling;
    private float nextCorrectSound, nextWrongSound;
    private string plainRiddle, hintedRiddle;
    private bool hintDisplayed;

    private static readonly Regex ClueWords = new Regex(
        @"\b(?:power|star|oceans|flowers)\b|(?<=\bpurple )world\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public bool   Solved   => sequence != null && sequence.Solved;
    public int    Progress => sequence != null ? sequence.Progress : 0;
    public int    Length   => order.Length;

    private void Awake()
    {
        sequence = new WallSequence(order);
        if (riddleBody != null)
        {
            plainRiddle = riddleBody.text;
            hintedRiddle = ClueWords.Replace(plainRiddle, match => $"<b>{match.Value.ToUpperInvariant()}</b>");
        }
        UpdateLights();
    }

    private void Update()
    {
        bool showHint = fate != null && fate.HintActive;
        if (riddleBody != null && hintDisplayed != showHint)
        {
            riddleBody.text = showHint ? hintedRiddle : plainRiddle;
            hintDisplayed = showHint;
        }
        ReadRiddleOnInteract();
    }

    public void Press(WallButton button)
    {
        if (Solved || button == null || shuffling) return;
        if (fate != null && fate.IsPaused) return;   // a menu is open

        if (fate != null && fate.EquipmentFailed)
        {
            button.Flash(offlineColor, 0.4f);
            Debug.Log("[RIDDLE] EQUIPMENT FAILURE -> the wall buttons are offline.");
            return;
        }

        switch (sequence.Press(button.Symbol))
        {
            case WallSequence.Result.Correct:
                button.Flash(correctColor, 0.6f);
                Play(correctClip);
                Debug.Log($"[RIDDLE] {button.Symbol} accepted ({sequence.Progress}/{sequence.Length}).");
                break;

            case WallSequence.Result.Wrong:
                FlashAll(wrongColor, 0.8f);
                Play(wrongClip);
                if (cameraShake != null) cameraShake.Shake(shakeAmount, shakeSeconds);
                if (fate != null) fate.AddOxygen(-wrongPressOxygenPenalty);
                Debug.Log($"[RIDDLE] Wrong symbol ({button.Symbol}) -> sequence reset, -{wrongPressOxygenPenalty:0}% oxygen.");
                if (shuffleOnMistake) StartCoroutine(Shuffle());
                break;

            case WallSequence.Result.Solved:
                FlashAll(correctColor, 1.2f);
                Play(solvedClip);
                Play(doorOpeningClip);
                if (exitDoor != null) exitDoor.Open();
                if (fate != null)
                {
                    fate.ClearEffects();
                    fate.AddOxygen(solvedOxygenBonus);
                }
                break;
        }
        UpdateLights();
    }

    // Every symbol slides to a different wall spot.
    private IEnumerator Shuffle()
    {
        if (buttons == null || buttons.Length < 2) yield break;
        shuffling = true;
        yield return new WaitForSeconds(shuffleDelay);

        var spots = new Vector3[buttons.Length];
        for (int i = 0; i < buttons.Length; i++) spots[i] = buttons[i].HomePosition;
        int[] moves = WallSequence.Derangement(buttons.Length, random);
        for (int i = 0; i < buttons.Length; i++) buttons[i].MoveTo(spots[moves[i]], shuffleSeconds);

        Debug.Log("[RIDDLE] The wall symbols shifted to new spots.");
        yield return new WaitForSeconds(shuffleSeconds);
        shuffling = false;
    }

    public void RestoreSolved(bool solved)
    {
        sequence = new WallSequence(order);
        if (solved) sequence.ForceSolved();
        UpdateLights();
    }

    private void Play(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;
        if (clip == correctClip)
        {
            if (Time.unscaledTime < nextCorrectSound) return;
            nextCorrectSound = Time.unscaledTime + clip.length;
        }
        if (clip == wrongClip)
        {
            if (Time.unscaledTime < nextWrongSound) return;
            nextWrongSound = Time.unscaledTime + clip.length;
        }
        audioSource.PlayOneShot(clip);
    }

    private void FlashAll(Color color, float seconds)
    {
        foreach (WallButton button in buttons)
            if (button != null) button.Flash(color, seconds);
    }

    private void ReadRiddleOnInteract()
    {
        bool canRead = !Solved && roomUI != null && !roomUI.IsMenuOpen && riddleInteractPoint != null && player != null &&
            ((Vector2)(player.transform.position - riddleInteractPoint.position)).sqrMagnitude <= riddleReadDistance * riddleReadDistance;
        if (riddlePrompt != null && riddlePrompt.gameObject.activeSelf != canRead)
            riddlePrompt.gameObject.SetActive(canRead);
        if (canRead && Application.isFocused && Keyboard.current?.eKey.wasPressedThisFrame == true)
            roomUI.OpenReadingPanel();
    }

    private void UpdateLights()
    {
        if (progressLights == null) return;
        for (int i = 0; i < progressLights.Length; i++)
            if (progressLights[i] != null)
                progressLights[i].color = i < Progress ? correctColor : lightOff;
    }
}
