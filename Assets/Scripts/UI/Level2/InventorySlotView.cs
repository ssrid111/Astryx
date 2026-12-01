using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class InventorySlotView : MonoBehaviour
{
    public Button button;
    public Image icon, background;
    public TMP_Text title, state, number;
    public void Display(int index, string item, bool locked, Sprite sprite, bool selected, bool compact)
    {
        bool empty = string.IsNullOrEmpty(item);
        number.text = (index + 1).ToString("00");
        title.text = empty ? "Empty" : item;
        state.text = locked ? "LOCKED" : compact ? (empty ? "" : "INSPECT") : empty ? "AVAILABLE SLOT" : "IN INVENTORY";
        icon.sprite = sprite; icon.gameObject.SetActive(!empty && sprite != null);
        icon.color = new Color(1, 1, 1, locked ? .42f : 1);
        background.color = locked ? new Color32(248, 218, 225, 255)
            : selected ? new Color32(205, 190, 241, 255) : new Color32(231, 224, 245, 255);
    }
}
