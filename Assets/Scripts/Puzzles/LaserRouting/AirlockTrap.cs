using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================================
// AirlockTrap
// Author: Hamitha Viyyapu
//
// Level 5: the way to end the blob for good. Lure it into the airlock chamber
// (it follows you), step out to the VENT button and press E. The outer hatch
// blasts open and the blob is sucked out into space.
//   - The floor stripes turn green while the blob is inside: vent now!
//   - Venting an empty airlock wastes oxygen, and the airlock needs a few
//     seconds to re-seal before it can vent again.
//   - It won't vent while the player is standing inside the chamber.
// =============================================================================
public class AirlockTrap : MonoBehaviour
{
    [Header("Room")]
    [SerializeField] private LaserRoutingPuzzle   puzzle;
    [SerializeField] private FateEffectController fate;
    [SerializeField] private PlayerInventory      player;
    [SerializeField] private BlobAlienController  alien;
    [SerializeField] private CameraShake          cameraShake;

    [Header("Chamber")]
    [SerializeField] private Transform      chamber;              // center of the floor zone
    [SerializeField] private Vector2        chamberSize = new Vector2(1.9f, 1.1f);
    [SerializeField] private SpriteRenderer stripes;
    [SerializeField] private Transform      hatchLeft, hatchRight;
    [SerializeField] private float          hatchSlide = 0.38f;
    [SerializeField] private Transform      hatchMouth;           // where the blob gets pulled to

    [Header("Button")]
    [SerializeField] private Transform      button;
    [SerializeField] private SpriteRenderer buttonPlate;
    [SerializeField] private TextMeshPro    buttonLabel;
    [SerializeField, Min(0.1f)] private float interactionDistance = 0.9f;

    [Header("Rules")]
    [SerializeField] private float emptyVentOxygenCost = 5f;
    [SerializeField] private float resealSeconds       = 4f;

    [Header("Feel")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip   hatchClip, ejectClip, emptyClip;

    private Color   stripesColor, buttonColor;
    private Vector3 leftClosed, rightClosed;
    private bool    cycling;
    private bool    ejected;

    public bool Ejected => ejected;

    private void Awake()
    {
        if (stripes != null) stripesColor = stripes.color;
        if (buttonPlate != null) buttonColor = buttonPlate.color;
        if (hatchLeft != null) leftClosed = hatchLeft.localPosition;
        if (hatchRight != null) rightClosed = hatchRight.localPosition;
    }

    private bool BlobVisible =>
        alien != null && alien.gameObject.activeInHierarchy && alien.GetComponent<SpriteRenderer>().enabled;

    private bool Inside(Vector3 position)
    {
        Vector2 d = (Vector2)(position - chamber.position);
        return Mathf.Abs(d.x) <= chamberSize.x * 0.5f && Mathf.Abs(d.y) <= chamberSize.y * 0.5f;
    }

    private void Update()
    {
        bool blobInside = !ejected && BlobVisible && Inside(alien.transform.position);
        bool ready = !cycling && !ejected && puzzle != null && !puzzle.PodReady
                     && fate != null && !fate.IsPaused && fate.Oxygen > 0f;

        bool inRange = false;
        if (player != null && button != null)
            inRange = ((Vector2)(player.transform.position - button.position)).sqrMagnitude
                      <= interactionDistance * interactionDistance;

        // visuals
        if (stripes != null)
            stripes.color = blobInside
                ? Color.Lerp(stripesColor, new Color(0.4f, 1f, 0.5f, stripesColor.a), (Mathf.Sin(Time.time * 10f) + 1f) * 0.5f)
                : stripesColor;
        if (buttonPlate != null)
            buttonPlate.color = !ready ? new Color(0.35f, 0.3f, 0.32f)
                : inRange ? Color.Lerp(buttonColor, Color.white, 0.35f) : buttonColor;
        if (buttonLabel != null)
            buttonLabel.text = ejected ? "SEALED" : cycling ? "CYCLING" : blobInside ? "VENT NOW!" : "VENT";

        if (!ready || !inRange || !Application.isFocused) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            if (Inside(player.transform.position))
            {
                puzzle.ShowBanner("STEP OUT FIRST!\n<size=55%>You're standing in the airlock</size>", 1.5f);
                return;
            }
            StartCoroutine(Vent(blobInside));
        }
    }

    private IEnumerator Vent(bool blobInside)
    {
        cycling = true;
        Play(hatchClip);
        if (cameraShake != null) cameraShake.Shake(0.2f, 0.5f);
        yield return MoveHatch(1f, 0.2f);

        if (blobInside && BlobVisible)
        {
            // pull the blob out through the hatch (coroutines run after Update, so this wins)
            Transform blob = alien.transform;
            Vector3 start = blob.position, scale = blob.localScale;
            Vector3 mouth = hatchMouth != null ? hatchMouth.position : chamber.position + Vector3.up;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float k = t / 0.9f;
                blob.position = Vector3.Lerp(start, mouth, k * k);
                blob.rotation = Quaternion.Euler(0f, 0f, k * 720f);
                blob.localScale = scale * (1f - 0.85f * k);
                yield return null;
            }
            alien.Retreat();
            blob.localScale = scale;
            blob.rotation = Quaternion.identity;

            ejected = true;
            if (puzzle != null)
            {
                puzzle.BlobEjected();
                puzzle.ShowBanner("BLOB EJECTED!\n<size=55%>Sucked out into space for good</size>", 3f);
            }
            Play(ejectClip);
            if (cameraShake != null) cameraShake.Shake(0.4f, 0.8f);
            Debug.Log("[AIRLOCK] The blob was vented into space.");
        }
        else
        {
            if (fate != null) fate.AddOxygen(-emptyVentOxygenCost);
            Play(emptyClip);
            if (puzzle != null)
                puzzle.ShowBanner($"AIRLOCK EMPTY\n<size=55%>-{emptyVentOxygenCost:0}% oxygen vented</size>", 1.8f);
            Debug.Log($"[AIRLOCK] Vented with no blob inside -> -{emptyVentOxygenCost:0}% oxygen.");
        }

        yield return new WaitForSeconds(0.3f);
        yield return MoveHatch(0f, 0.3f);
        if (!ejected) yield return new WaitForSeconds(resealSeconds);
        cycling = false;
    }

    // 0 = closed, 1 = both halves slid apart
    private IEnumerator MoveHatch(float target, float seconds)
    {
        if (hatchLeft == null || hatchRight == null) yield break;
        float from = (hatchRight.localPosition.x - rightClosed.x) / Mathf.Max(0.001f, hatchSlide);
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            SetHatch(Mathf.Lerp(from, target, t / seconds));
            yield return null;
        }
        SetHatch(target);
    }

    private void SetHatch(float open)
    {
        hatchLeft.localPosition  = leftClosed  + Vector3.left  * hatchSlide * open;
        hatchRight.localPosition = rightClosed + Vector3.right * hatchSlide * open;
    }

    private void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    private void OnDrawGizmosSelected()
    {
        if (chamber != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(chamber.position, chamberSize);
        }
        if (button != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(button.position, interactionDistance);
        }
    }
}
