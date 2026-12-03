using System.IO;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class AstryxUI : MonoBehaviour
{
    [Header("Room systems")]
    [SerializeField] PlayerInventory playerInventory;
    [SerializeField] InventorySystem inventory;
    [SerializeField] RepairPanel repairPanel;
    [SerializeField] ExitDoor exitDoor;
    [SerializeField] FateEffectController fate;
    [SerializeField] SaveManager roomSave;
    [SerializeField] FateSaveSystem fateSave;

    [Header("Canvas")]
    [SerializeField] GameObject hud, brief, roulette, pause, complete, failure, threat;
    [SerializeField] GameObject readingPanel;
    [SerializeField] GameObject acknowledgmentPanel;
    [SerializeField] CanvasGroup hudInput;
    [SerializeField] OxygenMeter oxygenMeter;
    // The Level 2 editor builder reads this reference to reuse its font.
    [SerializeField, HideInInspector] TMP_Text oxygenLabel;
    [SerializeField] TMP_Text modifier, objective;
    [SerializeField] TMP_Text saveStatus, failureTitle, failureDetail;
    [SerializeField] TMP_Text resultType, resultTitle, resultDetail, threatTitle, threatMessage, threatArrow;
    [SerializeField] Image dimmer;
    [SerializeField] Button spinButton, loadButton;
    [SerializeField] RectTransform wheel;
    [SerializeField] EventSystem eventSystem;
    [SerializeField, TextArea] string roomHint;

    [SerializeField] InventoryBar inventoryBar;
    [SerializeField] bool reserveRepairCableSlot = true;
    public bool IsMenuOpen=>currentMenu!=null;
    public void OpenExternalMenu(GameObject panel)=>Show(panel);

    [Header("Optional scene audio")]
    [SerializeField] AudioSource uiAudio, musicAudio, warningAudio, tensionAudio, threatAudio, scareAudio, rouletteAudio;
    [SerializeField] AudioClip clickClip, menuClip, announcementClip, positiveClip, negativeClip;
    [SerializeField] AudioClip pickupClip, oxygenUseClip, doorClip, missionClip, gameOverClip;
    [SerializeField] AudioClip repairClip;
    [SerializeField] bool trackRepairCableAudio;
    bool heardSpin, failureSoundPlayed, doorSoundPlayed, audioInitialized, completionSoundPlayed, repairSoundPlayed, heardCable;
    int knownCanisters;
    float nextClick, nextMenuSound, scareUntil;
    bool wasThreatening;

    GameObject currentMenu;
    float? acknowledgmentTimeScale;
    PlayerMovement suspendedMovement;
    bool ReadingPanelOpen => readingPanel != null && currentMenu == readingPanel;
    bool completedShown;
    float nextRefresh;
    BlobThreatUI.ThreatState threatState;
    Vector2 threatDirection;
    bool showThreatDirection;
    string[] outcomes;

    static readonly string[] DefaultOutcomes = {
        FateEffectController.CanisterReward, FateEffectController.OxygenRefill, "HINT", "NEW TOOL",
        "RESOURCE LOSS", "EQUIPMENT FAILURE", "REDUCED VISION", FateEffectController.GhostEncounter
    };

    static readonly string[] Details = {
        "A bonus oxygen canister has appeared in the room. Pick it up with E.",
        $"Immediately restores {FateEffectController.OxygenRefillAmount:0} oxygen points, up to 100%.",
        "", "Gain an additional inventory slot.",
        "Lock one inventory slot.", "Equipment failure lasts 5 seconds.",
        "Visibility drops for 5 seconds.", "A ghost will enter the room when you return. Keep your distance to avoid extra oxygen drain."
    };

    void Awake()
    {
        if (fate == null) return;
        outcomes = (string[])DefaultOutcomes.Clone();
        outcomes[outcomes.Length - 1] = fate.FinalRouletteOutcome;
    }

    void Start()
    {
        inventoryBar.Bind(inventory, fate, reserveRepairCableSlot ? playerInventory : null, () => currentMenu == null, Show,
            () => { PlayLevelSound(oxygenUseClip, .5f); Refresh(); }, PlayClick);
        InitializeLevelAudio();
        OpenBrief();
        Refresh();
    }

    // Level 2 delegates audio here while retaining its own room/puzzle UI controller.
    public void InitializeLevelAudio()
    {
        if (outcomes == null)
        {
            outcomes = (string[])DefaultOutcomes.Clone();
            outcomes[outcomes.Length - 1] = fate.FinalRouletteOutcome;
        }
        heardSpin = fate.SpinUsed;
        knownCanisters = CountCanisters();
        doorSoundPlayed = exitDoor != null && exitDoor.IsOpen;
        repairSoundPlayed = repairPanel != null && repairPanel.IsRepaired;
        heardCable = playerInventory != null && playerInventory.HasRepairCable;
        audioInitialized = true;
    }

    public void PlayOxygenUseAudio() => PlayLevelSound(oxygenUseClip, .5f);

    public void PlayMenuAudio(bool missionBrief = false)
    {
        if (!audioInitialized || Time.unscaledTime < nextMenuSound) return;
        nextMenuSound = Time.unscaledTime + .6f;
        PlayLevelSound(missionBrief ? announcementClip : menuClip, missionBrief ? .4f : .12f);
    }

    void LateUpdate()
    {
        var keyboard = Keyboard.current;
        if (Application.isFocused && keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (currentMenu == null) OpenPause();
                else CloseMenu();
            }
            else if (currentMenu == null)
                inventoryBar.HandleSlotHotkeys(keyboard);
        }

        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.1f;
        Refresh();
    }

    void Refresh()
    {
        float oxygen = fate.Oxygen;
        UpdateLevelAudio();
        oxygenMeter.Show(oxygen, ReadingPanelOpen || acknowledgmentTimeScale.HasValue);
        modifier.text = fate.EquipmentFailed ? "Equipment failure"
            : fate.VisibilityMultiplier < 1 ? "Reduced visibility"
            : fate.Immunity ? "Immunity ready"
            : fate.HintActive ? "Hint available"
            : string.IsNullOrEmpty(fate.ActiveOutcome) ? "No active fate modifier" : fate.ActiveOutcome;
        dimmer.color = new Color(0, 0, 0, 1f - fate.VisibilityMultiplier);

        bool done = exitDoor.IsDemoCompleted;
        if (done) objective.text = "Mission complete";
        else if (exitDoor.IsOpen || (repairPanel != null && repairPanel.IsRepaired))
            objective.text = "Walk to the open exit.";
        else if (repairPanel != null)
            objective.text = playerInventory.HasRepairCable ? "Find the power panel and press E." : "Find the repair cable and press E.";

        inventoryBar.Refresh();
        RefreshRoulette();
        if (done && !completedShown)
        {
            completedShown = true;
            Show(complete);
        }
        else if (!done && completedShown)
        {
            completedShown = false;
            if (currentMenu == complete) Show(null);
        }

        if (!done && oxygen <= 0)
        {
            failureTitle.text = "Out of oxygen";
            failureDetail.text = roomSave.enabled ? "Open the mission menu to load a saved game." : "Restart the level from the mission menu.";
            if (currentMenu == null || currentMenu == roulette) Show(failure);
        }
    }

    void RefreshRoulette()
    {
        spinButton.interactable = !fate.SpinUsed;
        if (!fate.SpinUsed) return;
        resultType.text = "SPIN USED";
        int result = System.Array.IndexOf(outcomes, fate.ActiveOutcome);
        if (result < 0)
        {
            resultTitle.text = string.IsNullOrEmpty(fate.ActiveOutcome) ? "Spin used" : fate.ActiveOutcome;
            resultDetail.text = "";
            return;
        }
        wheel.localRotation = Quaternion.Euler(0, 0, result * 45f);
        resultType.text = result < 4 ? "HELPFUL  /  SPIN USED" : "HARMFUL  /  SPIN USED";
        resultTitle.text = outcomes[result];
        resultDetail.text = outcomes[result] switch
        {
            "HINT" => roomHint,
            FateEffectController.OxygenLoss => $"Immediately loses {FateEffectController.OxygenLossAmount:0} oxygen points.",
            _ => Details[result]
        };
    }

    public void Spin()
    {
        if (fate.SpinUsed) return;
        fate.ApplyOutcome(outcomes[Random.Range(0, outcomes.Length)]);
        RefreshRoulette();
    }

    public void CloseMenu()
    {
        if (currentMenu != complete) Show(null);
    }
    public void OpenBrief() => Show(brief);

    public void OpenReadingPanel()
    {
        if (readingPanel != null && currentMenu == null && fate.Oxygen > 0f)
            Show(readingPanel);
    }

    public bool TryOpenAcknowledgment()
    {
        if (acknowledgmentPanel == null || currentMenu != null || fate.Oxygen <= 0f || exitDoor.IsDemoCompleted)
            return false;

        acknowledgmentTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Show(acknowledgmentPanel);
        return true;
    }

    public void AcknowledgeWarning()
    {
        if (!acknowledgmentTimeScale.HasValue) return;
        ReleaseAcknowledgmentPause();
        CloseMenu();
    }

    void OnDisable()
    {
        ReleaseAcknowledgmentPause();
        StopLevelAudio();
    }

    public void StopLevelAudio()
    {
        StopAllCoroutines();
        AstryxSceneFlow.SetBackgroundMusic(musicAudio, false);
        foreach (var source in new[] { uiAudio, musicAudio, warningAudio, tensionAudio, threatAudio, scareAudio, rouletteAudio })
            if (source != null) source.Stop();
    }

    void ReleaseAcknowledgmentPause()
    {
        if (!acknowledgmentTimeScale.HasValue) return;
        Time.timeScale = acknowledgmentTimeScale.Value;
        acknowledgmentTimeScale = null;
    }

    public void OpenRoulette() { RefreshRoulette(); Show(roulette); }

#if UNITY_EDITOR
    public string[] PreviewOutcomes => outcomes;
    public bool CanPreviewFate => roulette != null && fate != null && !fate.SpinUsed &&
        (currentMenu == null || currentMenu == roulette) && fate.Oxygen > 0f && !exitDoor.IsDemoCompleted;

    public void PreviewFate(string outcome)
    {
        if (!CanPreviewFate || System.Array.IndexOf(outcomes, outcome) < 0) return;
        OpenRoulette();
        fate.ApplyOutcome(outcome);
        RefreshRoulette();
    }
#endif

    public void OpenPause()
    {
        loadButton.interactable = File.Exists(roomSave.SavePath);
        Show(pause);
    }

    void Show(GameObject menu)
    {
        bool acknowledging = acknowledgmentTimeScale.HasValue;
        if (acknowledging && menu != acknowledgmentPanel) return;
        if (menu != currentMenu) PlayMenuAudio(menu == brief);
        if (currentMenu != null) currentMenu.SetActive(false);
        currentMenu = menu;
        bool reading = ReadingPanelOpen;
        hud.SetActive(menu == null || menu == inventoryBar.Popup || menu == roulette || reading || acknowledging);
        inventoryBar.gameObject.SetActive(!reading);
        hudInput.alpha = reading ? .55f : 1f;
        hudInput.interactable = menu == null;
        hudInput.blocksRaycasts = menu == null;
        if (reading && playerInventory.TryGetComponent<PlayerMovement>(out var movement) && movement.enabled)
        {
            suspendedMovement = movement;
            suspendedMovement.enabled = false;
        }
        else if (!reading && suspendedMovement != null)
        {
            suspendedMovement.enabled = true;
            suspendedMovement = null;
        }
        if (menu != null) menu.SetActive(true);
        fate.SetPaused(menu != null);
        oxygenMeter.Show(fate.Oxygen, reading || acknowledging);
        var first = (menu ?? hud).GetComponentInChildren<Button>();
        eventSystem.SetSelectedGameObject(first != null ? first.gameObject : null);
        UpdateThreat();
    }

    public void Save() => RunSaveAction(false);
    public void Load() => RunSaveAction(true);

    void RunSaveAction(bool load)
    {
        bool roomSuccess = false;
        bool fateSuccess = false;
        Application.LogCallback observe = (message, trace, type) =>
        {
            roomSuccess |= message.StartsWith(load ? "Partida cargada:" : "Partida guardada:");
            fateSuccess |= message.StartsWith(load ? "[SAVE] Fate + survival state loaded:" : "[SAVE] Fate + survival state saved:");
        };
        Application.logMessageReceived += observe;
        try
        {
            if (load) { roomSave.LoadGame(); fateSave.LoadGame(); }
            else { roomSave.SaveGame(); fateSave.SaveGame(); }
        }
        finally { Application.logMessageReceived -= observe; }
        loadButton.interactable = File.Exists(roomSave.SavePath);
        saveStatus.text = $"Room {(roomSuccess ? "OK" : "unavailable")}  •  Survival {(fateSuccess ? "OK" : "unavailable")}";
        if (load && roomSuccess && fateSuccess) CloseMenu();
        Refresh();
    }

    public void PlayClick()
    {
        if (Time.unscaledTime < nextClick) return;
        nextClick = Time.unscaledTime + .2f;
        PlayLevelSound(clickClip, .2f);
    }

    void PlayLevelSound(AudioClip clip, float gain)
    {
        if (uiAudio != null && clip != null) uiAudio.PlayOneShot(clip, gain);
    }

    int CountCanisters()
    {
        int count = 0;
        foreach (var slot in inventory.Slots)
            if (!slot.IsEmpty && fate.IsOxygenCanister(slot.itemName)) count++;
        return count;
    }

    static void SetLoop(AudioSource source, bool playing)
    {
        if (source == null || source.clip == null) return;
        if (playing && !source.isPlaying) source.Play();
        else if (!playing && source.isPlaying) source.Stop();
    }

    void UpdateLevelAudio() => RefreshLevelAudio(currentMenu != null, exitDoor.IsDemoCompleted);

    public void RefreshLevelAudio(bool menuOpen, bool completed)
    {
        if (uiAudio == null) return;
        bool alive = fate.Oxygen > 0f && !completed;
        bool exploring = alive && !fate.IsPaused;
        if (musicAudio != null) musicAudio.volume = menuOpen ? .045f : fate.Oxygen <= 25f ? .035f : .1f;
        AstryxSceneFlow.SetBackgroundMusic(musicAudio, alive);
        SetLoop(warningAudio, exploring && fate.Oxygen <= 25f);
        SetLoop(tensionAudio, exploring && fate.Oxygen <= 25f);
        bool threatening = exploring && threatState != BlobThreatUI.ThreatState.Clear;
        SetLoop(threatAudio, threatening);
        if (threatening && !wasThreatening && scareAudio != null)
        {
            scareAudio.Play();
            scareUntil = Time.unscaledTime + 3f;
        }
        if (scareAudio != null && (!threatening || Time.unscaledTime >= scareUntil)) scareAudio.Stop();
        if (!alive || threatState == BlobThreatUI.ThreatState.Clear) wasThreatening = false;
        else if (threatening) wasThreatening = true;
        int canisters = CountCanisters();
        if (canisters > knownCanisters) PlayLevelSound(pickupClip, .45f);
        knownCanisters = canisters;
        if (exitDoor.IsOpen && !doorSoundPlayed)
        {
            doorSoundPlayed = true;
            PlayLevelSound(doorClip, .45f);
        }
        if (completed && !completionSoundPlayed)
        {
            completionSoundPlayed = true;
            PlayLevelSound(missionClip, .4f);
        }
        else if (!completed) completionSoundPlayed = false;
        bool repaired = repairPanel != null && repairPanel.IsRepaired;
        if (repaired && !repairSoundPlayed) PlayLevelSound(repairClip, .5f);
        repairSoundPlayed = repaired;
        bool hasCable = playerInventory != null && playerInventory.HasRepairCable;
        if (trackRepairCableAudio && hasCable && !heardCable) PlayLevelSound(pickupClip, .45f);
        heardCable = hasCable;
        if (!alive && fate.Oxygen <= 0f && !failureSoundPlayed)
        {
            failureSoundPlayed = true;
            uiAudio.Stop();
            PlayLevelSound(gameOverClip, .8f);
        }
        else if (fate.Oxygen > 0f) failureSoundPlayed = false;
        if (!fate.SpinUsed) heardSpin = false;
        if (!exitDoor.IsOpen) doorSoundPlayed = false;
        if (fate.SpinUsed && !heardSpin)
        {
            heardSpin = true;
            StartCoroutine(PlayRouletteResult(fate.ActiveOutcome));
        }
    }

    IEnumerator PlayRouletteResult(string outcome)
    {
        if (rouletteAudio != null && rouletteAudio.clip != null) rouletteAudio.Play();
        float delay = rouletteAudio != null && rouletteAudio.clip != null ? Mathf.Min(1.8f, rouletteAudio.clip.length) : 0f;
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        if (fate.Oxygen <= 0f || exitDoor.IsDemoCompleted) yield break;
        int index = System.Array.IndexOf(outcomes, outcome);
        PlayLevelSound(index >= 0 && index < 4 ? positiveClip : negativeClip, .35f);
    }

    public void SetAlienThreat(BlobThreatUI.ThreatState state, Vector2 direction, bool showDirection)
    {
        threatState = state;
        threatDirection = direction;
        showThreatDirection = showDirection;
        UpdateThreat();
    }

    void UpdateThreat()
    {
        threat.SetActive((currentMenu == null || currentMenu == roulette) &&
            threatState != BlobThreatUI.ThreatState.Clear);
        switch (threatState)
        {
            case BlobThreatUI.ThreatState.Nearby:
                threatTitle.text = "STRANGE PRESENCE"; threatMessage.text = "Something is nearby."; break;
            case BlobThreatUI.ThreatState.Following:
                threatTitle.text = "YOU ARE BEING FOLLOWED"; threatMessage.text = "Keep an eye on the shadows."; break;
            case BlobThreatUI.ThreatState.Danger:
                threatTitle.text = "DANGER — KEEP MOVING"; threatMessage.text = "The dark blob is closing in."; break;
        }
        threatArrow.gameObject.SetActive(showThreatDirection && threatDirection.sqrMagnitude > 0.0001f);
        threatArrow.rectTransform.localRotation = Quaternion.Euler(0, 0,
            -Mathf.Atan2(threatDirection.x, threatDirection.y) * Mathf.Rad2Deg);
    }
}
