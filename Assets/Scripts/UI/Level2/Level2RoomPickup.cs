using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Level 2 pickup adapter. A full inventory leaves the pickup in the room.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class Level2RoomPickup : MonoBehaviour
{
    public InventorySystem inventory;
    public PlayerInventory player;
    public SwethaLevel2UI owner;
    public string itemName = "O2 Canister";
    public float interactionDistance = 1.5f;
    public Sprite icon;
    Sprite generatedIcon;
    void Awake()
    {
        var renderer = GetComponent<SpriteRenderer>();
        if (renderer.sprite == null && icon != null)
        {
            generatedIcon = Sprite.Create(icon.texture, icon.rect, new Vector2(.5f,.5f), icon.rect.width / .6f);
            renderer.sprite = generatedIcon;
        }
    }
    void OnDestroy() { if (generatedIcon != null) { if (Application.isPlaying) Destroy(generatedIcon); else DestroyImmediate(generatedIcon); } }
    void Update()
    {
        if (!Application.isFocused || Keyboard.current?.eKey.wasPressedThisFrame != true) return;
        TryCollect();
    }
    public bool TryCollect()
    {
        if (owner == null || !owner.CanExplore || player == null || inventory == null
            || ((Vector2)(player.transform.position - transform.position)).sqrMagnitude > interactionDistance * interactionDistance)
            return false;
        if (!inventory.AddItem(itemName)) { owner.SetRoomNotice("Inventory full. This item stays in the room."); return false; }
        owner.SetRoomNotice(itemName + " added to your inventory.");
        gameObject.SetActive(false); return true;
    }
}
