using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class InventoryBar : MonoBehaviour
{
    [SerializeField] HorizontalLayoutGroup slotLayout;
    [SerializeField] Button[] slots;
    [SerializeField] TMP_Text[] labels;
    [SerializeField] RawImage[] icons;
    [SerializeField] Texture2D cableIcon, canisterIcon;
    [SerializeField] bool fitIconAspect;
    [Header("Optional room component")]
    [SerializeField] string componentName,componentDescription;
    [SerializeField] Texture2D componentIcon;
    [SerializeField] GameObject popup;
    [SerializeField] Button close, yes, no;
    [SerializeField] TMP_Text itemTitle, itemDescription;

    static readonly Key[] NumberKeys = {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6
    };
    static readonly Key[] NumpadKeys = {
        Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6
    };

    InventorySystem inventory;
    FateEffectController oxygen;
    PlayerInventory cableInventory;
    Func<bool> canInspect;
    Action<GameObject> show;
    Action onConsumed, onInspected;
    int pendingCanister = -1;

    public GameObject Popup => popup;

    public void Bind(InventorySystem inventory, FateEffectController oxygen, PlayerInventory cableInventory,
        Func<bool> canInspect, Action<GameObject> show, Action onConsumed, Action onInspected = null)
    {
        this.inventory = inventory;
        this.oxygen = oxygen;
        this.cableInventory = cableInventory;
        this.canInspect = canInspect;
        this.show = show;
        this.onConsumed = onConsumed;
        this.onInspected = onInspected;

        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].onClick = new Button.ButtonClickedEvent();
            slots[i].onClick.AddListener(() => Inspect(index));
        }
        close.onClick.AddListener(Dismiss);
        no.onClick.AddListener(Dismiss);
        yes.onClick.AddListener(Confirm);
        Refresh();
    }

    public void HandleSlotHotkeys(Keyboard keyboard)
    {
        if (keyboard == null || !isActiveAndEnabled) return;
        for (int i = 0; i < slots.Length; i++)
        {
            if (!slots[i].gameObject.activeInHierarchy || !slots[i].IsInteractable()) continue;
            if (!keyboard[NumberKeys[i]].wasPressedThisFrame && !keyboard[NumpadKeys[i]].wasPressedThisFrame)
                continue;
            Inspect(i);
            return;
        }
    }

    public void Refresh()
    {
        int reserved = cableInventory != null ? 1 : 0;
        int visibleSlots = Mathf.Min(slots.Length, inventory.SlotCount + reserved);
        float slotsWidth = 0f;
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i - reserved;
            bool visible = i < visibleSlots;
            slots[i].gameObject.SetActive(visible);
            if (!visible) continue;
            slotsWidth += ((RectTransform)slots[i].transform).rect.width;

            if (index < 0)
            {
                bool hasCable = cableInventory.HasRepairCable;
                DrawSlot(i, hasCable ? "Repair cable" : "Empty", hasCable ? cableIcon : null, false);
                continue;
            }

            var item = inventory.Slots[index];
            bool isCanister = !item.IsEmpty && oxygen.IsOxygenCanister(item.itemName);
            string label = item.isLocked ? "Locked" : item.IsEmpty ? "Empty" : isCanister ? "O2 canister" : item.itemName;
            DrawSlot(i, label, isCanister ? canisterIcon : item.itemName == PlayerInventory.RepairCableItem
                ? cableIcon : item.itemName == componentName ? componentIcon : null, item.isLocked);
        }

        if (slotLayout == null) return;
        float width = slotsWidth + slotLayout.padding.horizontal + Mathf.Max(0, visibleSlots - 1) * slotLayout.spacing;
        var bar = (RectTransform)transform;
        if (!Mathf.Approximately(bar.rect.width, width))
            bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }

    void DrawSlot(int index, string label, Texture2D texture, bool locked)
    {
        labels[index].text = label;
        var icon = icons[index];
        icon.texture = texture;
        icon.enabled = texture != null;
        icon.color = new Color(1, 1, 1, locked ? 0.45f : 1f);
        if (fitIconAspect && texture != null)
        {
            Vector2 size = icon.rectTransform.rect.size;
            float widthRatio = texture.width * size.y / (texture.height * Mathf.Max(1f, size.x));
            icon.rectTransform.localScale = new Vector3(Mathf.Min(1f, widthRatio),
                1f / Mathf.Max(1f, widthRatio), 1f);
        }
    }

    void Inspect(int index)
    {
        if (!canInspect()) return;
        int inventoryIndex = index - (cableInventory != null ? 1 : 0);
        if (inventoryIndex >= inventory.SlotCount) return;
        onInspected?.Invoke();

        pendingCanister = -1;
        itemTitle.text = $"Slot {index + 1}";
        itemDescription.text = "This slot is empty.";
        if (inventoryIndex < 0 && cableInventory.HasRepairCable)
        {
            itemTitle.text = "Repair cable";
            itemDescription.text = "Restores power to the ship. Approach the damaged panel and press E to install it.";
        }
        else if (inventoryIndex >= 0)
        {
            var item = inventory.Slots[inventoryIndex];
            if (!item.IsEmpty) itemTitle.text = item.itemName;
            if (!item.IsEmpty && oxygen.IsOxygenCanister(item.itemName))
            {
                string effect = $"Restores {oxygen.OxygenCanisterRefill:0.##} oxygen points, up to 100%.";
                itemDescription.text = item.isLocked ? $"{effect} This slot is locked." : $"{effect} Use it now?";
                if (!item.isLocked) pendingCanister = inventoryIndex;
            }
            else if (item.isLocked)
                itemDescription.text = "This slot is locked.";
            else if (item.itemName == PlayerInventory.RepairCableItem)
                itemDescription.text = "Restores power to the ship. Approach the damaged panel and press E to install it.";
            else if (!item.IsEmpty)
                itemDescription.text = item.itemName==componentName?componentDescription:"This item is stored in your inventory.";
        }

        bool canConfirm = pendingCanister >= 0;
        close.gameObject.SetActive(!canConfirm);
        yes.gameObject.SetActive(canConfirm);
        no.gameObject.SetActive(canConfirm);
        show(popup);
    }

    void Dismiss() => show(null);

    void Confirm()
    {
        if (!popup.activeInHierarchy || pendingCanister < 0) return;
        if (!oxygen.TryUseOxygenCanister(pendingCanister))
        {
            itemDescription.text = oxygen.Oxygen >= 100f
                ? "Your oxygen is already full. The canister is still in your inventory."
                : "The canister in this slot is unavailable.";
            return;
        }
        Dismiss();
        onConsumed();
    }
}
