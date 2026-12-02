using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================================
// WallButton
// Author: Hamitha Viyyapu
//
// One symbol button on the Level 3 walls. Walk up to it and press E; the
// WallSequencePuzzle decides if it was the right one and how it flashes.
// It lights up while the player is close enough to press it, and it can
// slide to a new wall spot when the puzzle shuffles the buttons.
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
    [SerializeField] private Color inRangeColor = new Color(0.85f, 0.95f, 1f);

    private Color   baseColor;
    private Vector3 baseScale;
    private Color   flashColor;
    private float   flashUntil;
    private bool    hinted;
    private bool    inRange;

    private Vector3 moveFrom, moveTo;
    private float   moveStart, moveSeconds;

    public string Symbol => symbol;

    private void Awake()
    {
        if (plate == null) plate = GetComponent<SpriteRenderer>();
        baseColor = plate != null ? plate.color : Color.white;
        baseScale = transform.localScale;
        moveTo = transform.position;
    }

    private void Update()
    {
        UpdateMove();

        inRange = false;
        if (puzzle != null && player != null)
        {
            Vector2 offset = (Vector2)player.transform.position - (Vector2)transform.position;
            inRange = offset.sqrMagnitude <= interactionDistance * interactionDistance && !puzzle.Solved;
        }
        UpdateVisuals();

        if (!inRange || !Application.isFocused) return;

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

    // Shuffle -> glide to another spot on the walls.
    public void MoveTo(Vector3 position, float seconds)
    {
        moveFrom    = transform.position;
        moveTo      = position;
        moveStart   = Time.time;
        moveSeconds = Mathf.Max(0.01f, seconds);
    }

    public Vector3 HomePosition => moveTo;

    private void UpdateMove()
    {
        if (transform.position == moveTo) return;
        float t = Mathf.Clamp01((Time.time - moveStart) / moveSeconds);
        transform.position = Vector3.Lerp(moveFrom, moveTo, t * t * (3f - 2f * t));
    }

    private void UpdateVisuals()
    {
        if (plate != null)
            plate.color = Time.time < flashUntil ? flashColor : inRange ? inRangeColor : baseColor;

        float t = hinted ? (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f : 0f;
        float grow = inRange ? 0.08f : 0f;
        transform.localScale = baseScale * (1f + grow + pulseAmount * t);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
