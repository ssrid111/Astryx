using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================================
// WallButton
// Author: Hamitha Viyyapu
//
// One symbol button on the Level 3 walls. Walk up to it and press E; the
// WallSequencePuzzle decides if it was the right one and how it flashes.
// =============================================================================
public class WallButton : MonoBehaviour
{
    [SerializeField] private string             symbol;
    [SerializeField] private WallSequencePuzzle puzzle;
    [SerializeField] private PlayerInventory    player;   // used for the player's position
    [SerializeField] private SpriteRenderer     plate;
    [SerializeField, Min(0.1f)] private float   interactionDistance = 1.2f;

    [SerializeField] private float pulseSpeed  = 5f;
    [SerializeField] private float pulseAmount = 0.15f;

    private Color   baseColor;
    private Vector3 baseScale;
    private Color   flashColor;
    private float   flashUntil;
    private bool    hinted;

    public string Symbol => symbol;

    private void Awake()
    {
        if (plate == null) plate = GetComponent<SpriteRenderer>();
        baseColor = plate != null ? plate.color : Color.white;
        baseScale = transform.localScale;
    }

    private void Update()
    {
        UpdateVisuals();

        if (puzzle == null || player == null || !Application.isFocused) return;

        Vector2 offset = (Vector2)player.transform.position - (Vector2)transform.position;
        if (offset.sqrMagnitude > interactionDistance * interactionDistance) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            puzzle.Press(this);
    }

    public void Flash(Color color, float seconds)
    {
        flashColor = color;
        flashUntil = Time.time + seconds;
    }

    // HINT fate outcome -> the next correct button pulses.
    public void SetHinted(bool value) => hinted = value;

    private void UpdateVisuals()
    {
        if (plate != null)
            plate.color = Time.time < flashUntil ? flashColor : baseColor;

        float t = hinted ? (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f : 0f;
        transform.localScale = baseScale * (1f + pulseAmount * t);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
