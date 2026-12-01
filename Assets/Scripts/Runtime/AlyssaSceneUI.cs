using System.IO;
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
    [SerializeField] GameObject hud, brief, roulette, pause, complete, failure, threat;
    [SerializeField] CanvasGroup hudInput;
    [SerializeField] TMP_Text oxygenLabel, oxygenState, timerLabel, modifier, objective;
    [SerializeField] TMP_Text saveStatus, failureTitle, failureDetail;
    [SerializeField] TMP_Text resultType, resultTitle, resultDetail, threatTitle, threatMessage, threatArrow;
    [SerializeField] Image oxygenFill, dimmer;
    [SerializeField] Button spinButton, loadButton;
    [SerializeField] RectTransform wheel;
    [SerializeField] EventSystem eventSystem;
    [SerializeField, TextArea] string roomHint;

    [Header("Inventory bar")]
    [SerializeField] TMP_Text[] quickSlots;
    [SerializeField] RawImage[] quickSlotIcons;
    [SerializeField] Texture2D cableIcon, canisterIcon;

    [Header("Inventory slot popup")]
    [SerializeField] GameObject itemPopup, itemClose, itemYes, itemNo;
    [SerializeField] TMP_Text itemTitle, itemDescription;

    GameObject currentMenu;
    int pendingCanisterSlot = -1;
    bool completedShown;
    float nextRefresh;
    BlobThreatUI.ThreatState threatState;
    Vector2 threatDirection;
    bool showThreatDirection;

    static readonly string[] Outcomes = {
        AlyssaFateEffectController.CanisterReward, "EXTRA TIME", "HINT", "NEW TOOL",
        "RESOURCE LOSS", "EQUIPMENT FAILURE", "REDUCED VISION", AlyssaFateEffectController.GhostEncounter
    };

    static readonly string[] Details = {
        "A bonus oxygen canister has appeared in the room. Pick it up with E.", "Add 30 seconds to the puzzle timer.",
        "", "Gain an additional inventory slot.",
        "Lock one inventory slot.", "Equipment failure lasts 5 seconds.",
        "Visibility drops for 5 seconds.", "A ghost will enter the room when you return. Keep your distance to avoid extra oxygen drain."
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
            else if (currentMenu == null)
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
        SetInventorySlot(0, playerInventory.HasRepairCable ? "Repair cable" : "Empty",
            playerInventory.HasRepairCable ? cableIcon : null);
        for (int i = 1; i < quickSlots.Length; i++)
        {
            bool available = i <= inventory.SlotCount;
            quickSlots[i].transform.parent.gameObject.SetActive(available);
            if (!available) continue;
            var slot = inventory.Slots[i - 1];
            bool isCanister = !slot.IsEmpty && fate.IsOxygenCanister(slot.itemName);
            string label = slot.isLocked ? "Locked" : slot.IsEmpty ? "Empty" : isCanister ? "O2 canister" : slot.itemName;
            SetInventorySlot(i, label, isCanister ? canisterIcon : null, slot.isLocked);
        }
    }

    void SetInventorySlot(int index, string label, Texture2D texture, bool locked = false)
    {
        quickSlots[index].text = label;
        var icon = quickSlotIcons[index];
        icon.enabled = texture != null;
        icon.texture = texture;
        icon.color = new Color(1, 1, 1, locked ? 0.45f : 1f);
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
        resultDetail.text = Outcomes[result] == "HINT" ? roomHint : Details[result];
    }

    public void Spin()
    {
        if (fate.SpinUsed) return;
        fate.ApplyOutcome(Outcomes[Random.Range(0, Outcomes.Length)]);
        RefreshRoulette();
    }

    public void CloseMenu() => Show(null);
    public void OpenBrief() => Show(brief);

    public void InspectInventorySlot(int slotNumber)
    {
        if (currentMenu != null || slotNumber < 1 || slotNumber > quickSlots.Length) return;
        int inventoryIndex = slotNumber - 2;
        if (inventoryIndex >= inventory.SlotCount) return;

        pendingCanisterSlot = -1;
        itemTitle.text = $"Slot {slotNumber}";
        itemDescription.text = "This slot is empty.";
        if (slotNumber == 1 && playerInventory.HasRepairCable)
        {
            itemTitle.text = "Repair cable";
            itemDescription.text = "Restores power to the ship. Approach the damaged panel and press E to install it.";
        }
        else if (slotNumber > 1)
        {
            var slot = inventory.Slots[inventoryIndex];
            if (!slot.IsEmpty) itemTitle.text = slot.itemName;
            bool isCanister = !slot.IsEmpty && fate.IsOxygenCanister(slot.itemName);
            if (isCanister)
            {
                string effect = $"Restores {fate.OxygenCanisterRefill:0.##} oxygen points, up to 100%.";
                itemDescription.text = slot.isLocked ? $"{effect} This slot is locked." : $"{effect} Use it now?";
                if (!slot.isLocked) pendingCanisterSlot = inventoryIndex;
            }
            else if (slot.isLocked)
                itemDescription.text = "This slot is locked.";
            else if (!slot.IsEmpty)
                itemDescription.text = "This item is stored in your inventory.";
        }

        bool canConfirm = pendingCanisterSlot >= 0;
        itemClose.SetActive(!canConfirm);
        itemYes.SetActive(canConfirm);
        itemNo.SetActive(canConfirm);
        Show(itemPopup);
    }

    public void ConfirmInventoryItem()
    {
        if (currentMenu != itemPopup || pendingCanisterSlot < 0) return;
        if (!fate.TryUseOxygenCanister(pendingCanisterSlot))
        {
            itemDescription.text = fate.Oxygen >= 100f
                ? "Your oxygen is already full. The canister is still in your inventory."
                : "The canister in this slot is unavailable.";
            return;
        }
        CloseMenu();
        Refresh();
    }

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
        if (menu != itemPopup) pendingCanisterSlot = -1;
        hud.SetActive(menu == null || menu == itemPopup || menu == roulette);
        hudInput.interactable = menu == null;
        hudInput.blocksRaycasts = menu == null;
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
