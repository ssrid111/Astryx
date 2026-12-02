using System.Collections;
using TMPro;
using UnityEngine;

// =============================================================================
// WallSequencePuzzle
// Author: Hamitha Viyyapu
//
// Level 3 puzzle. The repair cable is locked in a floor hatch. The riddle on
// the terminal tells the order of the symbol buttons on the walls; pressing
// them in that order opens the hatch. Then the room plays like Level 1
// (cable -> power panel -> exit).
//   - Wrong button: progress resets, the player loses oxygen, the screen
//     shakes and every symbol slides to a different wall spot.
//   - EQUIPMENT FAILURE: the buttons are offline until it expires.
//   - HINT: the next correct button pulses.
// =============================================================================
public class WallSequencePuzzle : MonoBehaviour
{
    [Header("Room")]
    [SerializeField] private FateEffectController fate;
    [SerializeField] private PlayerInventory      player;
    [SerializeField] private RepairCablePickup    cable;
    [SerializeField] private RepairPanel          panel;

    [Header("Puzzle")]
    [SerializeField] private WallButton[] buttons;
    [SerializeField] private string[]     order = { "Bolt", "Star", "Orbit", "Waves", "Flower" };
    [SerializeField] private float        wrongPressOxygenPenalty = 8f;
    [SerializeField] private bool         shuffleOnMistake = true;
    [SerializeField] private float        shuffleDelay   = 0.35f;
    [SerializeField] private float        shuffleSeconds = 0.6f;

    [Header("Terminal")]
    [SerializeField] private Transform        terminal;
    [SerializeField] private GameObject       riddlePanel;
    [SerializeField] private TextMeshPro      riddleText;
    [SerializeField, TextArea(4, 10)] private string riddle;
    [SerializeField] private float            readDistance = 1.8f;
    [SerializeField] private SpriteRenderer[] progressLights;

    [Header("Hatch")]
    [SerializeField] private Transform      hatchLid;
    [SerializeField] private SpriteRenderer hatchGlow;
    [SerializeField] private float          lidSlide = 0.9f;
    [SerializeField] private TextMeshPro    hatchLabel;

    [Header("Feel")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip   correctClip;
    [SerializeField] private AudioClip   wrongClip;
    [SerializeField] private AudioClip   solvedClip;
    [SerializeField] private AudioClip   hatchClip;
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

    public bool   Solved   => sequence != null && sequence.Solved;
    public int    Progress => sequence != null ? sequence.Progress : 0;
    public int    Length   => order.Length;

    private void Awake()
    {
        sequence = new WallSequence(order);
        if (riddleText != null) riddleText.text = riddle;
        if (riddlePanel != null) riddlePanel.SetActive(false);
        if (cable != null) cable.gameObject.SetActive(false);   // starts locked in the hatch
        if (hatchGlow != null) hatchGlow.enabled = false;
        UpdateLights();
    }

    private void Update()
    {
        // A loaded save where the cable was already taken or used -> hatch is open.
        if (!Solved && cable != null && player != null && panel != null
            && (cable.IsCollected || player.HasRepairCable || panel.IsRepaired))
        {
            sequence.ForceSolved();
            UpdateLights();
            SetHatchOpen(1f);
        }

        // Keep the cable inside the closed hatch (loading can switch it back on).
        if (!Solved && cable != null && cable.gameObject.activeSelf)
            cable.gameObject.SetActive(false);

        ShowRiddleWhenClose();

        string next = fate != null && fate.HintActive ? sequence.NextSymbol : null;
        foreach (WallButton button in buttons)
            if (button != null) button.SetHinted(next != null && button.Symbol == next);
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
                StartCoroutine(OpenHatch());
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

    private IEnumerator OpenHatch()
    {
        Play(solvedClip);
        yield return new WaitForSeconds(0.5f);
        Play(hatchClip);

        const float seconds = 0.8f;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            SetHatchOpen(t / seconds);
            yield return null;
        }
        SetHatchOpen(1f);

        if (cable != null) cable.gameObject.SetActive(true);
        Debug.Log("[RIDDLE] Sequence complete -> the floor hatch opened. The repair cable is free.");
    }

    // 0 = closed, 1 = lid slid aside and the opening glows.
    private Vector3 lidClosed;
    private bool lidStored;
    private void SetHatchOpen(float amount)
    {
        if (hatchLid != null)
        {
            if (!lidStored) { lidClosed = hatchLid.localPosition; lidStored = true; }
            hatchLid.localPosition = lidClosed + Vector3.right * lidSlide * amount;
            var lid = hatchLid.GetComponent<SpriteRenderer>();
            if (lid != null) { Color c = lid.color; c.a = 1f - 0.6f * amount; lid.color = c; }
        }
        if (hatchGlow != null)
        {
            hatchGlow.enabled = amount > 0f;
            Color g = hatchGlow.color; g.a = 0.7f * amount; hatchGlow.color = g;
        }
        if (hatchLabel != null && amount >= 1f) hatchLabel.text = "HATCH  <size=70%>(open)</size>";
    }

    private void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    private void FlashAll(Color color, float seconds)
    {
        foreach (WallButton button in buttons)
            if (button != null) button.Flash(color, seconds);
    }

    private void ShowRiddleWhenClose()
    {
        if (riddlePanel == null || terminal == null || player == null) return;
        Vector2 offset = (Vector2)player.transform.position - (Vector2)terminal.position;
        bool close = offset.sqrMagnitude <= readDistance * readDistance;
        if (riddlePanel.activeSelf != close) riddlePanel.SetActive(close);
    }

    private void UpdateLights()
    {
        if (progressLights == null) return;
        for (int i = 0; i < progressLights.Length; i++)
            if (progressLights[i] != null)
                progressLights[i].color = i < Progress ? correctColor : lightOff;
    }
}
