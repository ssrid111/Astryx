using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Level 2 presentation and controls for the pattern terminal.</summary>
public sealed class SwethaLevel2UI : MonoBehaviour
{
    [SerializeField] GameObject brief, pause, complete, restartConfirm;
    [SerializeField] GameObject roomHud, puzzleContent, inventoryMenu;
    [SerializeField] PlayerMovement playerMovement;
    [SerializeField] ExitDoor exitDoor;
    [SerializeField] TMP_Text roomObjective;
    [SerializeField] Transform terminal;
    [SerializeField] TMP_Text repairTablePrompt;
    [SerializeField] TMP_Text pickupNotice;
    [SerializeField] Level2InventoryGrid inventoryGrid;
    [SerializeField] Button closePuzzleButton;
    [SerializeField] GameObject roulette;
    [SerializeField] Button openRouletteButton, closeRouletteButton, spinButton;
    [SerializeField] RectTransform wheel;
    [SerializeField] TMP_Text resultType, resultTitle, resultDetail, fateStatus;
    [SerializeField] Image visionDimmer;
    [SerializeField] TMP_Text pairsLabel, movesLabel, timeLabel, statusLabel, summaryLabel;
    [SerializeField] Image progress;
    [SerializeField] InventoryBar sharedInventoryBar;
    [SerializeField] InventorySystem inventory;
    [SerializeField] FateEffectController oxygen;
    [SerializeField] CanvasGroup sharedHudInput;
    [SerializeField] OxygenMeter oxygenMeter;
    [SerializeField] GameObject failure;
    [SerializeField] Button failureHomeButton;
    [SerializeField] Button startButton, pauseButton, resumeButton, restartButton, homeButton;
    [SerializeField] Button replayButton, completeHomeButton, continueButton, confirmRestartButton, cancelRestartButton;
    [SerializeField] Button[] cards;
    [SerializeField] Image[] faces;
    [SerializeField] TMP_Text[] cardLabels;
    [SerializeField] Sprite[] patterns;
    static readonly string[] Names = { "STAR", "ORBIT", "BOLT", "FLOWER", "WAVES", "DIAMOND" };
    const float RepairTableReach = 0.28f;
    static readonly Color Ink = new Color32(36, 35, 75, 255);
    static readonly (string name, string detail)[] RouletteOutcomes = {
        (FateEffectController.CanisterReward, "A bonus oxygen canister has appeared in the room. Pick it up with E."),
        (FateEffectController.OxygenRefill, $"Immediately restores {FateEffectController.OxygenRefillAmount:0} oxygen points, up to 100%."),
        ("HINT", "The puzzle will reveal every card you have not flipped yet for 3 seconds."),
        ("NEW TOOL", "Gain an additional inventory slot."),
        ("RESOURCE LOSS", "One inventory slot is locked."),
        ("EQUIPMENT FAILURE", "The pattern terminal is temporarily unavailable."),
        ("REDUCED VISION", "Visibility drops temporarily."),
        (FateEffectController.GhostEncounter, "A ghost has entered the room. Keep your distance to avoid extra oxygen drain.")
    };
    [Header("Scene audio")]
    [SerializeField] AstryxUI levelAudio;
    [SerializeField] AstryxSceneFlow audioSceneFlow;
    [SerializeField] AudioSource puzzleAudio;
    [SerializeField] AudioClip matchClip, mismatchClip, solvedClip;
    float nextMatchSound, nextMismatchSound;
    MemoryMatchGame game;
    Collider2D playerCollider, repairTableCollider;
    bool started;
    bool hintUsed;
    bool puzzleOpen;
    GameObject currentPopup;
    float noticeUntil;
    public bool CanExplore => started && currentPopup == null && !puzzleOpen;
    public bool PuzzleOpen => puzzleOpen;
    int shownSeconds = -1;
    public MemoryMatchGame Game => game;
    bool UsesSharedInventory => sharedInventoryBar != null;
    bool UsesRepairTable => repairTablePrompt != null;
    bool ExitReached => exitDoor != null && exitDoor.IsDemoCompleted;
    bool NearTerminal
    {
        get
        {
            if (UsesRepairTable)
            {
                if (playerCollider == null || repairTableCollider == null) return false;
                ColliderDistance2D gap = repairTableCollider.Distance(playerCollider);
                return gap.isValid && gap.distance <= RepairTableReach;
            }

            if (playerMovement == null || terminal == null) return false;
            Vector2 playerEdge = playerCollider != null
                ? playerCollider.ClosestPoint(terminal.position)
                : (Vector2)playerMovement.transform.position;
            return (playerEdge - (Vector2)terminal.position).sqrMagnitude <= 2.25f;
        }
    }

    void Awake()
    {
        game = new MemoryMatchGame();
        if (playerMovement != null) playerCollider = playerMovement.GetComponent<Collider2D>();
        if (UsesRepairTable && terminal != null) repairTableCollider = terminal.GetComponent<Collider2D>();
        progress.type = Image.Type.Simple;
        Bind(startButton, Begin); Bind(pauseButton, OpenPause); Bind(resumeButton, Resume);
        Bind(restartButton, AskRestart); Bind(homeButton, ReturnToMenu);
        Bind(replayButton, Restart); Bind(completeHomeButton, ReturnToMenu);
        if (continueButton != null) Bind(continueButton, ContinueToLevelThree);
        Bind(confirmRestartButton, Restart); Bind(cancelRestartButton, OpenPause);
        Bind(closePuzzleButton, ClosePuzzle);
        if (roulette != null)
        {
            Bind(openRouletteButton, OpenRoulette);
            Bind(closeRouletteButton, Resume);
            Bind(spinButton, Spin);
        }
        if (UsesSharedInventory) Bind(failureHomeButton, ReturnToMenu);
        for (int i = 0; i < cards.Length; i++) { int index = i; Bind(cards[i], () => ChooseCard(index)); }
        Show(brief); Refresh();
    }

    void Start()
    {
        if (!UsesSharedInventory) return;
        levelAudio?.InitializeLevelAudio();
        levelAudio?.PlayMenuAudio(true);
        sharedInventoryBar.Bind(inventory, oxygen, null, () => CanExplore, ShowInventoryPopup,
            () => { levelAudio?.PlayOxygenUseAudio(); RefreshOxygen(); }, () => levelAudio?.PlayClick());
        RefreshOxygen();
    }

    void ShowInventoryPopup(GameObject popup)
    {
        Show(popup);
        if (popup == null) openRouletteButton?.Select();
    }
    void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => { levelAudio?.PlayClick(); action(); });
    }
    void Update()
    {
        if (ExitReached)
        {
            if (currentPopup != complete) Show(complete);
            return;
        }
        var keyboard = Application.isFocused ? Keyboard.current : null;
        if (started && keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            if (currentPopup == complete || (UsesSharedInventory && currentPopup == failure)) return;
            if (UsesSharedInventory && currentPopup == sharedInventoryBar.Popup) ShowInventoryPopup(null);
            else if (currentPopup != null && currentPopup == inventoryMenu) CloseInventory();
            else if (currentPopup == restartConfirm) OpenPause();
            else if (currentPopup == pause || (roulette != null && currentPopup == roulette)) Resume();
            else if (puzzleOpen) ClosePuzzle();
            else OpenPause();
        }
        if (!UsesSharedInventory && started && keyboard?.iKey.wasPressedThisFrame == true &&
            (currentPopup == null || currentPopup == inventoryMenu))
        {
            if (currentPopup == inventoryMenu) CloseInventory(); else OpenInventory();
        }
        if (keyboard?.eKey.wasPressedThisFrame == true) TryOpenNearbyPuzzle();
        if (UsesSharedInventory)
        {
            if (started && oxygen.Oxygen <= 0 && currentPopup != failure) Show(failure);
            if (CanExplore) sharedInventoryBar.HandleSlotHotkeys(keyboard);
            RefreshOxygen();
        }
        bool showingHint = game.ShowingHint;
        if (game.Tick(Time.deltaTime))
        {
            statusLabel.text = showingHint ? "Try matching the cards you just saw." : "Try another pair. Remember what you saw.";
            Refresh();
            RestorePuzzleFocus();
        }
        ShowPendingHint();
        int seconds = Mathf.FloorToInt(game.Elapsed);
        if (seconds != shownSeconds) { shownSeconds = seconds; timeLabel.text = FormatTime(seconds); }
        RefreshRepairTablePrompt();
    }
    void TryOpenNearbyPuzzle()
    {
        if (!game.Complete && CanExplore && NearTerminal && (!UsesSharedInventory || !oxygen.EquipmentFailed))
            OpenPuzzle();
    }

    void ShowPendingHint()
    {
        if (hintUsed || !puzzleOpen || game.Paused || game.Complete || game.Resolving || game.First >= 0 ||
            !UsesSharedInventory || !oxygen.HintActive) return;

        hintUsed = true;
        statusLabel.text = game.RevealUnseenCards() ? "Fate revealed the unseen cards. Remember where they are."
            : "No unseen cards remain for Fate to reveal.";
        Refresh();
    }

    void RefreshRepairTablePrompt()
    {
        if (!UsesRepairTable) return;
        bool show = !game.Complete && CanExplore && NearTerminal;
        if (show)
            repairTablePrompt.text = UsesSharedInventory && oxygen.EquipmentFailed ? "REPAIR TABLE OFFLINE"
                : "E  /  USE REPAIR TABLE";
        repairTablePrompt.gameObject.SetActive(show);
    }

    public void Begin()
    {
        started = true;
        puzzleOpen = false;
        // The original Level 2 entry opens the cards; the repair-table variant keeps its room interaction.
        if (!UsesRepairTable) OpenPuzzle();
        else { Show(null); Refresh(); openRouletteButton?.Select(); }
    }
    public void OpenPuzzle()
    {
        if (!started || game.Complete) return;
        puzzleOpen = true; Show(null); Refresh();
        closePuzzleButton.Select();
    }
    public void ClosePuzzle() { puzzleOpen = false; Show(null); Refresh(); openRouletteButton?.Select(); }
    public void OpenInventory()
    {
        if (!started || UsesSharedInventory) return;
        Show(inventoryMenu); inventoryGrid.Refresh(); Refresh();
    }
    public void CloseInventory() { Show(null); Refresh(); if (puzzleOpen) closePuzzleButton.Select(); else openRouletteButton?.Select(); }
    void LateUpdate()
    {
        if (pickupNotice != null && Time.unscaledTime >= noticeUntil)
            pickupNotice.transform.parent.gameObject.SetActive(false);
    }

    public void SetRoomNotice(string message)
    {
        if (pickupNotice == null) return;
        pickupNotice.text = message;
        noticeUntil = Time.unscaledTime + 3f;
        pickupNotice.transform.parent.gameObject.SetActive(true);
    }
    public void ChooseCard(int index)
    {
        var result = game.Choose(index);
        if (result == MemoryMatchGame.Pick.Ignored) return;
        if (result == MemoryMatchGame.Pick.Match && Time.unscaledTime >= nextMatchSound)
        {
            PlayPuzzleSound(matchClip);
            nextMatchSound = Time.unscaledTime + (matchClip != null ? matchClip.length : .5f);
        }
        if (result == MemoryMatchGame.Pick.Mismatch && Time.unscaledTime >= nextMismatchSound)
        {
            PlayPuzzleSound(mismatchClip);
            nextMismatchSound = Time.unscaledTime + (mismatchClip != null ? mismatchClip.length : .5f);
        }
        statusLabel.text = result == MemoryMatchGame.Pick.First ? "Now choose a second card."
            : result == MemoryMatchGame.Pick.Mismatch ? "Different patterns. Look closely before they turn back."
            : result == MemoryMatchGame.Pick.Completed ? "All six pairs found!" : "A match! Keep going.";
        if (UsesRepairTable && result == MemoryMatchGame.Pick.Match)
            statusLabel.text = $"Circuit {game.Pairs} of 6 reconnected.";
        if (result == MemoryMatchGame.Pick.Completed)
        {
            PlayPuzzleSound(solvedClip);
            string restored = UsesRepairTable ? "The power cell is online." : "The pattern terminal is restored.";
            summaryLabel.text = $"All 6 pairs matched\n{game.Moves} moves  /  {FormatTime(Mathf.FloorToInt(game.Elapsed))}\n{restored}";
            exitDoor.Open();
            if (roomObjective != null) roomObjective.text = "Walk to the open exit.";
            ClosePuzzle();
        }
        Refresh();
        if (result == MemoryMatchGame.Pick.Match) RestorePuzzleFocus();
    }
    public void OpenPause() { if (started) Show(pause); }
    public void Resume() { if (started) { Show(null); Refresh(); if (puzzleOpen) closePuzzleButton.Select(); else openRouletteButton?.Select(); } }

    void OpenRoulette()
    {
        if (!CanExplore) return;
        RefreshRoulette();
        Show(roulette);
    }

    void Spin()
    {
        if (currentPopup != roulette || oxygen.SpinUsed) return;
        ApplyRouletteOutcome(RouletteOutcomes[Random.Range(0, RouletteOutcomes.Length)].name);
    }

    void ApplyRouletteOutcome(string outcome)
    {
        oxygen.ApplyOutcome(outcome, pauseTimedEffects: true);
        RefreshRoulette();
        RefreshOxygen();
        closeRouletteButton.Select();
    }

#if UNITY_EDITOR
    public bool CanPreviewFate => roulette != null && oxygen != null && !oxygen.SpinUsed && oxygen.Oxygen > 0f &&
        !game.Complete && (CanExplore || currentPopup == roulette);

    public void PreviewFate(string outcome)
    {
        if (!CanPreviewFate || System.Array.FindIndex(RouletteOutcomes, entry => entry.name == outcome) < 0) return;
        if (currentPopup != roulette) OpenRoulette();
        ApplyRouletteOutcome(outcome);
    }
#endif

    void RefreshRoulette()
    {
        spinButton.interactable = !oxygen.SpinUsed;
        if (!oxygen.SpinUsed) return;
        int index = System.Array.FindIndex(RouletteOutcomes, outcome => outcome.name == oxygen.ActiveOutcome);
        if (index < 0) return;
        wheel.localRotation = Quaternion.Euler(0, 0, index * 45f);
        resultType.text = index < 4 ? "HELPFUL  /  SPIN USED" : "HARMFUL  /  SPIN USED";
        resultTitle.text = RouletteOutcomes[index].name;
        resultDetail.text = RouletteOutcomes[index].detail;
        if (UsesRepairTable && oxygen.ActiveOutcome == "EQUIPMENT FAILURE")
            resultDetail.text = "The repair table is temporarily offline.";
    }
    public void AskRestart() => Show(restartConfirm);
    public void Restart()
    {
        if (AstryxSceneFlow.Load(gameObject.scene.name)) return;
        exitDoor.RestoreState(false);
        puzzleOpen = !UsesRepairTable || (puzzleOpen && NearTerminal);
        game.Reset(); shownSeconds = -1; started = true;
        Show(null); statusLabel.text = "A fresh shuffle. Find all six pairs."; Refresh();
        if (puzzleOpen) closePuzzleButton.Select();
        else openRouletteButton?.Select();
    }
    public void ReturnToMenu()
    {
        if (!AstryxSceneFlow.LoadMenu())
        {
            statusLabel.text = "Main menu scene is missing from the active scene list.";
            Debug.LogError("Add Astryx Main Menu to the Build Profile scene list.", this);
        }
    }

    void ContinueToLevelThree()
    {
        if (!ExitReached) return;
        if (audioSceneFlow != null) audioSceneFlow.ContinueToNextLevel();
        else if (!AstryxSceneFlow.Load(AstryxSceneFlow.LevelThree))
            Debug.LogError("Level 3 is unavailable in the active scene list.", this);
    }
    void Show(GameObject popup)
    {
        if (popup != currentPopup) levelAudio?.PlayMenuAudio(popup == brief);
        currentPopup = popup;
        bool rouletteOpen = roulette != null && popup == roulette;
        if (roulette != null)
        {
            roulette.SetActive(rouletteOpen);
            openRouletteButton.interactable = CanExplore;
        }
        brief.SetActive(popup == brief); pause.SetActive(popup == pause);
        complete.SetActive(popup == complete); restartConfirm.SetActive(popup == restartConfirm);
        if (UsesSharedInventory)
        {
            sharedInventoryBar.Popup.SetActive(popup == sharedInventoryBar.Popup);
            sharedInventoryBar.gameObject.SetActive(started && !puzzleOpen &&
                (popup == null || popup == sharedInventoryBar.Popup || rouletteOpen));
            sharedHudInput.interactable = popup == null;
            sharedHudInput.blocksRaycasts = popup == null;
            failure.SetActive(popup == failure);
            oxygen.SetPaused(!started || popup != null);
        }
        else inventoryMenu.SetActive(popup == inventoryMenu);
        puzzleContent.SetActive(puzzleOpen);
        roomHud.SetActive(started && !puzzleOpen && popup == null);
        game.SetPaused(popup != null || !puzzleOpen || game.Complete);
        if (playerMovement != null) playerMovement.enabled = CanExplore;
        RefreshRepairTablePrompt();
        if (popup != null)
        {
            var button = popup.GetComponentInChildren<Button>();
            if (button != null) button.Select();
        }
    }

    void RefreshOxygen()
    {
        levelAudio?.RefreshLevelAudio(!started || currentPopup != null || puzzleOpen, ExitReached);
        oxygenMeter.Show(oxygen.Oxygen);
        if (fateStatus != null)
            fateStatus.text = oxygen.EquipmentFailed ? "Equipment failure"
                : oxygen.VisibilityMultiplier < 1f ? "Reduced visibility"
                : string.IsNullOrEmpty(oxygen.ActiveOutcome) ? "No active fate modifier" : oxygen.ActiveOutcome;
        if (visionDimmer != null)
            visionDimmer.color = new Color(0, 0, 0, currentPopup == null ? 1f - oxygen.VisibilityMultiplier : 0f);
        if (sharedInventoryBar.gameObject.activeInHierarchy) sharedInventoryBar.Refresh();
    }
    void Refresh()
    {
        pairsLabel.text = $"PAIRS  {game.Pairs} / 6";
        movesLabel.text = $"MOVES  {game.Moves}";
        timeLabel.text = FormatTime(Mathf.FloorToInt(game.Elapsed));
        progress.rectTransform.anchorMax = new Vector2(game.Pairs / 6f, 1);
        pauseButton.interactable = started;
        for (int i = 0; i < cards.Length; i++)
        {
            bool up = game.IsFaceUp(i), matched = game.IsMatched(i);
            var image = cards[i].GetComponent<Image>();
            image.color = matched ? new Color32(167, 231, 206, 255) : up ? new Color32(255, 245, 218, 255) : new Color32(96, 63, 172, 255);
            faces[i].gameObject.SetActive(up);
            faces[i].sprite = patterns[game.PatternAt(i)];
            cardLabels[i].text = up ? Names[game.PatternAt(i)] + (matched ? " / MATCH" : "") : "?";
            cardLabels[i].rectTransform.anchoredPosition = new Vector2(0, up ? -42 : 0);
            cardLabels[i].fontSize = up ? 17 : 46;
            cardLabels[i].color = up ? Ink : new Color32(255, 245, 218, 255);
            cards[i].interactable = !game.Complete && !game.Paused && !game.Resolving && !matched;
        }
    }
    void RestorePuzzleFocus()
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        if (selected == null ||
            (selected.TryGetComponent<Button>(out var button) && !button.IsInteractable()))
            closePuzzleButton.Select();
    }
    void PlayPuzzleSound(AudioClip clip)
    {
        if (puzzleAudio != null && clip != null) puzzleAudio.PlayOneShot(clip, .5f);
    }

    void OnDisable()
    {
        levelAudio?.StopLevelAudio();
        if (puzzleAudio != null) puzzleAudio.Stop();
    }

    static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
}
