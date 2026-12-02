using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================================
// LaserMirror
// Author: Hamitha Viyyapu
//
// One rotating mirror on the Level 5 floor. Walk up to it and press E to turn
// it 90 degrees ("/" <-> "\"). The LaserRoutingPuzzle re-traces the beam.
// =============================================================================
public class LaserMirror : MonoBehaviour
{
    [SerializeField] private Vector2Int         cell;
    [SerializeField] private bool               slash = true;
    [SerializeField] private LaserRoutingPuzzle puzzle;
    [SerializeField] private PlayerInventory    player;   // used for the player's position
    [SerializeField] private SpriteRenderer     pad;
    [SerializeField] private Transform          glass;    // the rotating mirror bar
    [SerializeField, Min(0.1f)] private float   interactionDistance = 0.95f;

    [SerializeField] private Color inRangeColor = new Color(0.55f, 0.85f, 1f);
    [SerializeField] private Color hintColor    = new Color(1f, 0.85f, 0.35f);
    [SerializeField] private float turnSeconds  = 0.15f;

    private Color baseColor;
    private Color flashColor;
    private float flashUntil;
    private bool  hinted;
    private bool  inRange;
    private float angle, targetAngle;

    public Vector2Int Cell  => cell;
    public bool       Slash => slash;

    private static float AngleFor(bool isSlash) => isSlash ? 45f : -45f;

    private void Awake()
    {
        if (pad != null) baseColor = pad.color;
        angle = targetAngle = AngleFor(slash);
        if (glass != null) glass.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Update()
    {
        // turn animation
        if (!Mathf.Approximately(angle, targetAngle))
        {
            angle = Mathf.MoveTowards(angle, targetAngle, 90f / Mathf.Max(0.01f, turnSeconds) * Time.deltaTime);
            if (glass != null) glass.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        inRange = false;
        if (puzzle != null && player != null)
        {
            Vector2 offset = (Vector2)player.transform.position - (Vector2)transform.position;
            inRange = offset.sqrMagnitude <= interactionDistance * interactionDistance && puzzle.MirrorsActive
                      && puzzle.ClosestMirror(player.transform.position) == this;
        }
        UpdateVisuals();

        if (!inRange || !Application.isFocused) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            puzzle.Rotate(this);
    }

    // Called by the puzzle (player press or reactor surge).
    public void SetSlash(bool value, bool animate = true)
    {
        slash = value;
        // always turn the same way so it reads as a rotation
        targetAngle = AngleFor(value);
        if (!animate)
        {
            angle = targetAngle;
            if (glass != null) glass.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    public void Flash(Color color, float seconds)
    {
        flashColor = color;
        flashUntil = Time.time + seconds;
    }

    // HINT fate outcome -> mirrors turned the wrong way glow.
    public void SetHinted(bool value) => hinted = value;

    private void UpdateVisuals()
    {
        if (pad == null) return;
        Color color = inRange ? inRangeColor : baseColor;
        if (hinted) color = Color.Lerp(color, hintColor, (Mathf.Sin(Time.time * 6f) + 1f) * 0.5f);
        if (Time.time < flashUntil) color = flashColor;
        pad.color = color;
        transform.localScale = Vector3.one * (inRange ? 1.08f : 1f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
