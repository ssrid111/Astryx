using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================================
// OxygenCanister
// Author: Hamitha Viyyapu
//
// Survival resource pickup. Press E nearby to store it in the inventory.
// The player uses it manually from its inventory slot.
// =============================================================================
[RequireComponent(typeof(SpriteRenderer))]
public class OxygenCanister : MonoBehaviour
{
    [SerializeField] private PlayerInventory      player;     // used for the player's position
    [SerializeField] private InventorySystem      inventory;
    [SerializeField] private string itemName = "O2 Canister";
    [SerializeField, Min(0.1f)] private float interactionDistance = 1.5f;

    [Header("Art (uses the UI oxygen icon if no sprite is set)")]
    [SerializeField] private Texture2D icon;
    [SerializeField] private float worldSize = 0.6f;

    private void Awake()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr.sprite == null && icon != null)
            sr.sprite = Sprite.Create(icon, new Rect(0, 0, icon.width, icon.height),
                                      new Vector2(0.5f, 0.5f), icon.width / worldSize);
    }

    private void Update()
    {
        if (player == null || !Application.isFocused || Time.timeScale <= 0f) return;

        Vector2 offset = (Vector2)player.transform.position - (Vector2)transform.position;
        if (offset.sqrMagnitude > interactionDistance * interactionDistance) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame) return;

        if (inventory == null || !inventory.AddItem(itemName)) return;
        Debug.Log("[OXYGEN] Canister stored. Press its inventory slot number to use it.");
        gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
