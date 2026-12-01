using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Read-only, live presentation of the existing InventorySystem. No placeholder items.</summary>
public sealed class Level2InventoryGrid : MonoBehaviour
{
    [SerializeField] InventorySystem inventory;
    [SerializeField] SwethaLevel2UI owner;
    [SerializeField] Transform gridContent;
    [SerializeField] InventorySlotView slotTemplate;
    [SerializeField] InventorySlotView[] quickSlots;
    [SerializeField] TMP_Text gridHeading, gridInstructions, quickHeading, detailTitle, detailState, detailBody;
    [SerializeField] Image detailIcon;
    [SerializeField] Button openButton, closeButton;
    [SerializeField] Sprite oxygenIcon, circuitIcon, toolIcon, itemIcon;
    readonly List<InventorySlotView> gridSlots = new List<InventorySlotView>();
    int selected = -1;
    float nextRefresh;
    public int DisplayedSlotCount => gridSlots.Count;
    public int SelectedSlot => selected;

    void Awake()
    {
        inventory.EnsureSlots();
        openButton.onClick = new Button.ButtonClickedEvent(); openButton.onClick.AddListener(() => owner.OpenInventory());
        closeButton.onClick = new Button.ButtonClickedEvent(); closeButton.onClick.AddListener(owner.CloseInventory);
        for (int i = 0; i < quickSlots.Length; i++)
        {
            int index = i;
            quickSlots[i].button.onClick = new Button.ButtonClickedEvent();
            quickSlots[i].button.onClick.AddListener(() => { owner.OpenInventory(); Select(index); });
        }
        Refresh();
    }
    void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + .1f; Refresh();
    }
    public void Select(int index) { selected = index; Refresh(); }
    public void Refresh()
    {
        if (inventory == null || slotTemplate == null) return;
        while (gridSlots.Count < inventory.SlotCount)
        {
            int index = gridSlots.Count;
            var view = Instantiate(slotTemplate, gridContent);
            view.name = "Inventory Slot " + (index + 1); view.gameObject.SetActive(true);
            view.button.onClick = new Button.ButtonClickedEvent(); view.button.onClick.AddListener(() => Select(index));
            gridSlots.Add(view);
        }
        int used = 0;
        for (int i = 0; i < inventory.SlotCount; i++) if (!inventory.Slots[i].IsEmpty) used++;
        gridHeading.text = $"INVENTORY  /  {used} OF {inventory.SlotCount} SLOTS";
        quickHeading.text = $"INVENTORY  /  {used} OF {inventory.SlotCount} SLOTS";
        gridInstructions.text = inventory.SlotCount > 6 ? "Scroll to see all slots. Select a slot to inspect its item."
            : "Select a slot to inspect its item and availability.";
        for (int i = 0; i < gridSlots.Count; i++)
        {
            bool exists = i < inventory.SlotCount; gridSlots[i].gameObject.SetActive(exists);
            if (exists) Render(gridSlots[i], i, false);
        }
        for (int i = 0; i < quickSlots.Length; i++)
        {
            bool exists = i < inventory.SlotCount; quickSlots[i].gameObject.SetActive(exists);
            if (!exists) continue;
            Render(quickSlots[i], i, true);
            if (i == quickSlots.Length - 1 && inventory.SlotCount > quickSlots.Length)
                quickSlots[i].state.text = "+" + (inventory.SlotCount - quickSlots.Length) + " MORE IN GRID";
        }
        closeButton.GetComponentInChildren<TMP_Text>().text = owner.PuzzleOpen ? "BACK TO PUZZLE" : "BACK TO ROOM";
        RefreshDetail();
    }
    void Render(InventorySlotView view, int index, bool compact)
    {
        var slot = inventory.Slots[index];
        view.Display(index, slot.itemName, slot.isLocked, Icon(slot.itemName), selected == index, compact);
    }
    Sprite Icon(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string value = name.ToLowerInvariant();
        if (value.Contains("oxygen") || value.Contains("o2")) return oxygenIcon;
        if (value.Contains("circuit") || value.Contains("cable")) return circuitIcon;
        if (value.Contains("tool")) return toolIcon;
        return itemIcon;
    }
    void RefreshDetail()
    {
        bool valid = selected >= 0 && selected < inventory.SlotCount;
        var slot = valid ? inventory.Slots[selected] : null;
        detailTitle.text = !valid ? "Your equipment" : slot.IsEmpty ? "Empty slot" : slot.itemName;
        detailState.text = !valid ? "SELECT A SLOT" : slot.isLocked ? "LOCKED" : slot.IsEmpty ? "READY FOR AN ITEM" : "IN INVENTORY";
        detailBody.text = !valid ? "Select a slot to see its full item name and availability."
            : slot.isLocked ? "This slot is locked. Its item remains visible but cannot be used while locked."
            : slot.IsEmpty ? "Pick up items in the room to fill this slot."
            : "Stored in slot " + (selected + 1) + ". Select items to inspect them without using or discarding them.";
        detailIcon.sprite = valid ? Icon(slot.itemName) : null;
        detailIcon.gameObject.SetActive(detailIcon.sprite != null);
    }
}
