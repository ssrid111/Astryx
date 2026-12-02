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
    [SerializeField] Transform terminal;
    [SerializeField] TMP_Text roomNoticeLabel;
    [SerializeField] Level2InventoryGrid inventoryGrid;
    [SerializeField] Button openPuzzleButton, closePuzzleButton, completeRoomButton;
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
    [SerializeField] Button replayButton, completeHomeButton, confirmRestartButton, cancelRestartButton;
    [SerializeField] Button[] cards;
    [SerializeField] Image[] faces;
    [SerializeField] TMP_Text[] cardLabels;
    [SerializeField] Sprite[] patterns;
    static readonly string[] Names = { "STAR", "ORBIT", "BOLT", "FLOWER", "WAVES", "DIAMOND" };
    static readonly Color Ink = new Color32(36, 35, 75, 255);
    MemoryMatchGame game;
    bool started;
    bool puzzleOpen;
    GameObject currentPopup;
    float noticeUntil;
    public bool CanExplore => started && currentPopup == null && !puzzleOpen;
    public bool PuzzleOpen => puzzleOpen;
    int shownSeconds = -1;
    public MemoryMatchGame Game => game;
    bool UsesSharedInventory => sharedInventoryBar != null;

    void Awake()
    {
        game = new MemoryMatchGame();
        progress.type = Image.Type.Simple;
        Bind(startButton, Begin); Bind(pauseButton, OpenPause); Bind(resumeButton, Resume);
        Bind(restartButton, AskRestart); Bind(homeButton, ReturnToMenu);
        Bind(replayButton, Restart); Bind(completeHomeButton, ReturnToMenu);
        Bind(confirmRestartButton, Restart); Bind(cancelRestartButton, OpenPause);
        Bind(openPuzzleButton, OpenPuzzle); Bind(closePuzzleButton, ClosePuzzle); Bind(completeRoomButton, ClosePuzzle);
        if (UsesSharedInventory) Bind(failureHomeButton, ReturnToMenu);
        for (int i = 0; i < cards.Length; i++) { int index = i; Bind(cards[i], () => ChooseCard(index)); }
        Show(brief); Refresh();
    }

    void Start()
    {
        if (!UsesSharedInventory) return;
        sharedInventoryBar.Bind(inventory, oxygen, null, () => CanExplore, ShowInventoryPopup, RefreshOxygen);
        RefreshOxygen();
    }

    void ShowInventoryPopup(GameObject popup)
    {
        Show(popup);
        if (popup == null) openPuzzleButton.Select();
    }
    static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
    }
    void Update()
    {
        var keyboard = Application.isFocused ? Keyboard.current : null;
        if (started && keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            if (UsesSharedInventory && currentPopup == failure) return;
            if (UsesSharedInventory && currentPopup == sharedInventoryBar.Popup) ShowInventoryPopup(null);
            else if (currentPopup != null && currentPopup == inventoryMenu) CloseInventory();
            else if (currentPopup == restartConfirm) OpenPause();
            else if (currentPopup == pause) Resume();
            else if (currentPopup == complete) ClosePuzzle();
            else if (puzzleOpen) ClosePuzzle();
            else OpenPause();
        }
        if (!UsesSharedInventory && started && keyboard?.iKey.wasPressedThisFrame == true &&
            (currentPopup == null || currentPopup == inventoryMenu))
        {
            if (currentPopup == inventoryMenu) CloseInventory(); else OpenInventory();
        }
        bool nearTerminal = playerMovement != null && terminal != null &&
            ((Vector2)(playerMovement.transform.position - terminal.position)).sqrMagnitude <= 2.25f;
        if (CanExplore && nearTerminal && keyboard?.eKey.wasPressedThisFrame == true) OpenPuzzle();
        if (UsesSharedInventory)
        {
            if (started && !game.Complete && oxygen.Oxygen <= 0 && currentPopup != failure) Show(failure);
            if (CanExplore) sharedInventoryBar.HandleSlotHotkeys(keyboard);
            RefreshOxygen();
        }
        if (roomNoticeLabel != null && Time.unscaledTime >= noticeUntil)
            roomNoticeLabel.text = game.Complete ? "Terminal restored. Explore the room or return to the main menu."
                : nearTerminal ? "E / Open the pattern terminal"
                : UsesSharedInventory ? "WASD / Move    E / Pick up nearby items    1–5 / Inspect item"
                : "WASD / Move    E / Pick up nearby items    I / Inventory";
        if (game.Tick(Time.deltaTime)) { statusLabel.text = "Try another pair. Remember what you saw."; Refresh(); FocusAvailable(); }
        int seconds = Mathf.FloorToInt(game.Elapsed);
        if (seconds != shownSeconds) { shownSeconds = seconds; timeLabel.text = FormatTime(seconds); }
    }
    public void Begin() { started = true; puzzleOpen = false; Show(null); Refresh(); openPuzzleButton.Select(); }
    public void OpenPuzzle()
    {
        if (!started) return;
        puzzleOpen = true; Show(game.Complete ? complete : null); Refresh(); FocusAvailable();
    }
    public void ClosePuzzle() { puzzleOpen = false; Show(null); Refresh(); openPuzzleButton.Select(); }
    public void OpenInventory()
    {
        if (!started || UsesSharedInventory) return;
        Show(inventoryMenu); inventoryGrid.Refresh(); Refresh();
    }
    public void CloseInventory() { Show(null); Refresh(); if (puzzleOpen) FocusAvailable(); else openPuzzleButton.Select(); }
    public void SetRoomNotice(string message) { roomNoticeLabel.text = message; noticeUntil = Time.unscaledTime + 3f; }
    public void ChooseCard(int index)
    {
        var result = game.Choose(index);
        if (result == MemoryMatchGame.Pick.Ignored) return;
        statusLabel.text = result == MemoryMatchGame.Pick.First ? "Now choose a second card."
            : result == MemoryMatchGame.Pick.Mismatch ? "Different patterns. Look closely before they turn back."
            : result == MemoryMatchGame.Pick.Completed ? "All six pairs found!" : "A match! Keep going.";
        if (result == MemoryMatchGame.Pick.Completed)
        {
            summaryLabel.text = $"All 6 pairs matched\n{game.Moves} moves  /  {FormatTime(Mathf.FloorToInt(game.Elapsed))}\nThe pattern terminal is restored.";
            Show(complete);
        }
        Refresh();
        if (result == MemoryMatchGame.Pick.Match) FocusAvailable();
    }
    public void OpenPause() { if (started) Show(pause); }
    public void Resume() { if (started) { Show(null); Refresh(); if (puzzleOpen) FocusAvailable(); else openPuzzleButton.Select(); } }
    public void AskRestart() => Show(restartConfirm);
    public void Restart()
    {
        game.Reset(); shownSeconds = -1; started = true; puzzleOpen = true;
        Show(null); statusLabel.text = "A fresh shuffle. Find all six pairs."; Refresh(); FocusAvailable();
    }
    public void ReturnToMenu()
    {
        if (!AstryxSceneFlow.LoadMenu())
        {
            statusLabel.text = "Main menu scene is missing from the active scene list.";
            Debug.LogError("Add Astryx Main Menu to the Build Profile scene list.", this);
        }
    }
    void Show(GameObject popup)
    {
        currentPopup = popup;
        brief.SetActive(popup == brief); pause.SetActive(popup == pause);
        complete.SetActive(popup == complete); restartConfirm.SetActive(popup == restartConfirm);
        if (UsesSharedInventory)
        {
            sharedInventoryBar.Popup.SetActive(popup == sharedInventoryBar.Popup);
            sharedInventoryBar.gameObject.SetActive(started && !puzzleOpen &&
                (popup == null || popup == sharedInventoryBar.Popup));
            sharedHudInput.interactable = popup == null;
            sharedHudInput.blocksRaycasts = popup == null;
            failure.SetActive(popup == failure);
            oxygen.SetPaused(!started || popup != null || game.Complete);
        }
        else inventoryMenu.SetActive(popup == inventoryMenu);
        puzzleContent.SetActive(puzzleOpen);
        roomHud.SetActive(started && !puzzleOpen && popup == null);
        game.SetPaused(popup != null || !puzzleOpen || game.Complete);
        if (playerMovement != null) playerMovement.enabled = CanExplore;
        if (popup != null)
        {
            var button = popup.GetComponentInChildren<Button>();
            if (button != null) button.Select();
        }
    }

    void RefreshOxygen()
    {
        oxygenMeter.Show(oxygen.Oxygen);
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
    void FocusAvailable()
    {
        if (EventSystem.current == null || game.Resolving || game.Paused || game.Complete) return;
        foreach (var card in cards) if (card.interactable) { card.Select(); return; }
    }
    static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
}
