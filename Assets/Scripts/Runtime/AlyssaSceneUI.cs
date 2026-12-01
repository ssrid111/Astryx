using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class AlyssaSceneUI : MonoBehaviour
{
    [Header("Room systems")]
    [SerializeField] PlayerInventory playerInventory;
    [SerializeField] InventorySystem inventory;
    [SerializeField] RepairPanel repairPanel;
    [SerializeField] ExitDoor exitDoor;
    [SerializeField] PuzzleTimer timer;
    [SerializeField] AlyssaFateEffectController fate;
    [SerializeField] SaveManager roomSave;
    [SerializeField] AlyssaFateSaveSystem fateSave;

    [Header("Canvas")]
    [SerializeField] GameObject hud, brief, inventoryMenu, roulette, pause, complete, failure, threat;
    [SerializeField] TMP_Text oxygenLabel, oxygenState, timerLabel, modifier, objective, inventoryHeading;
    [SerializeField] TMP_Text[] quickSlots;
    [SerializeField] TMP_Text inventoryList, saveStatus, failureTitle, failureDetail;
    [SerializeField] TMP_Text resultType, resultTitle, resultDetail, threatTitle, threatMessage, threatArrow;
    [SerializeField] Image oxygenFill, dimmer;
    [SerializeField] Button spinButton, loadButton;
    [SerializeField] RectTransform wheel;
    [SerializeField] EventSystem eventSystem;

    readonly StringBuilder inventoryText = new StringBuilder();
    GameObject currentMenu;
    bool completedShown;
    float nextRefresh;
    BlobThreatUI.ThreatState threatState;
    Vector2 threatDirection;
    bool showThreatDirection;

    static readonly string[] Outcomes = {
        "IMMUNITY", "EXTRA TIME", "HINT", "NEW TOOL",
        "RESOURCE LOSS", "EQUIPMENT FAILURE", "REDUCED VISION", "HAZARD"
    };

    static readonly string[] Details = {
        "Repel the blob once.", "Add 30 seconds to the puzzle timer.",
        "Highlight the next objective.", "Gain an additional inventory slot.",
        "Lock one inventory slot.", "Equipment failure lasts 5 seconds.",
        "Visibility drops for 5 seconds.", "Lose 15 seconds and speed up the blob."
    };

    static readonly Key[] SlotKeys = {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6
    };

    static readonly Key[] NumpadSlotKeys = {
        Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6
    };

    void Start()
    {
        OpenBrief();
        Refresh();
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
            else if (currentMenu == null || currentMenu == inventoryMenu)
            {
                // Slot 1 holds the repair cable, which is used at the panel with E.
                for (int i = 1; i < SlotKeys.Length; i++)
                {
                    if (!keyboard[SlotKeys[i]].wasPressedThisFrame && !keyboard[NumpadSlotKeys[i]].wasPressedThisFrame)
                        continue;
                    if (fate.TryUseOxygenCanister(i - 1)) Refresh();
                    break;
                }
            }
        }

        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.1f;
        Refresh();
    }

    void Refresh()
    {
        float oxygen = fate.Oxygen;
        oxygenLabel.text = $"OXYGEN  {Mathf.RoundToInt(oxygen)}%";
        oxygenState.text = oxygen <= 25 ? "LOW OXYGEN" : "STABLE";
        oxygenFill.rectTransform.anchorMax = new Vector2(oxygen / 100f, 1);
        timerLabel.text = $"PUZZLE  {Mathf.CeilToInt(timer.TimeRemaining)}s" +
            (timer.IsRunning ? "" : "  •  PAUSED");
        modifier.text = fate.EquipmentFailed ? "Equipment failure"
            : fate.VisibilityMultiplier < 1 ? "Reduced visibility"
            : fate.Immunity ? "Immunity ready"
            : fate.HintActive ? "Hint available"
            : string.IsNullOrEmpty(fate.ActiveOutcome) ? "No active fate modifier" : fate.ActiveOutcome;
        dimmer.color = new Color(0, 0, 0, 1f - fate.VisibilityMultiplier);

        bool done = exitDoor.IsDemoCompleted;
        objective.text = done ? "Mission complete" : repairPanel.IsRepaired
            ? "Reach the exit and press E." : playerInventory.HasRepairCable
            ? "Find the power panel and press E." : "Find the repair cable and press E.";

        RefreshInventory();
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

        if (!done && (oxygen <= 0 || (!repairPanel.IsRepaired && timer.TimeRemaining <= 0)))
        {
            failureTitle.text = oxygen <= 0 ? "Out of oxygen" : "Puzzle time expired";
            failureDetail.text = "Open the mission menu to load a saved game.";
            if (currentMenu == null || currentMenu == roulette) Show(failure);
        }
    }

    void RefreshInventory()
    {
        inventoryText.Clear();
        int used = playerInventory.HasRepairCable ? 1 : 0;
        string cable = playerInventory.HasRepairCable ? "Repair cable" : "Empty";
        quickSlots[0].text = playerInventory.HasRepairCable ? "1  Cable" : "1  Empty";
        inventoryText.AppendLine($"1. {cable}");
        for (int i = 0; i < inventory.Slots.Count; i++)
        {
            var slot = inventory.Slots[i];
            string item = slot.IsEmpty ? "Empty" : slot.itemName;
            if (!slot.IsEmpty) used++;
            if (i + 1 < quickSlots.Length)
            {
                string shortName = slot.isLocked ? "LOCK" : item == "O2 Canister" ? "O2" : item;
                quickSlots[i + 1].text = $"{i + 2}  {shortName}";
            }
            inventoryText.AppendLine($"{i + 2}. {item}{(slot.isLocked ? "  (locked)" : "")}");
        }
        for (int i = 0; i < quickSlots.Length; i++)
            quickSlots[i].transform.parent.gameObject.SetActive(i <= inventory.Slots.Count);
        inventoryHeading.text = $"INVENTORY  •  {used} ITEMS / {inventory.SlotCount + 1} SLOTS";
        if (currentMenu == inventoryMenu) inventoryList.text = inventoryText.ToString();
    }

    void RefreshRoulette()
    {
        spinButton.interactable = !fate.SpinUsed;
        if (!fate.SpinUsed) return;
        resultType.text = "SPIN USED";
        int result = System.Array.IndexOf(Outcomes, fate.ActiveOutcome);
        if (result < 0) return;
        wheel.localRotation = Quaternion.Euler(0, 0, result * 45f);
        resultType.text = result < 4 ? "HELPFUL  /  SPIN USED" : "HARMFUL  /  SPIN USED";
        resultTitle.text = Outcomes[result];
        resultDetail.text = Details[result];
    }

    public void Spin()
    {
        if (fate.SpinUsed) return;
        fate.ApplyOutcome(Outcomes[Random.Range(0, Outcomes.Length)]);
        RefreshRoulette();
    }

    public void CloseMenu() => Show(null);
    public void OpenBrief() => Show(brief);
    public void OpenInventory() { Show(inventoryMenu); RefreshInventory(); }
    public void OpenRoulette() { RefreshRoulette(); Show(roulette); }
    public void OpenPause()
    {
        loadButton.interactable = File.Exists(roomSave.SavePath);
        Show(pause);
    }

    void Show(GameObject menu)
    {
        if (currentMenu != null) currentMenu.SetActive(false);
        currentMenu = menu;
        hud.SetActive(menu == null);
        if (menu != null) menu.SetActive(true);
        fate.SetPaused(menu != null);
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

    public void SetAlienThreat(BlobThreatUI.ThreatState state, Vector2 direction, bool showDirection)
    {
        threatState = state;
        threatDirection = direction;
        showThreatDirection = showDirection;
        UpdateThreat();
    }

    void UpdateThreat()
    {
        threat.SetActive(currentMenu == null && threatState != BlobThreatUI.ThreatState.Clear);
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
