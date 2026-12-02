using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer))]
public class ExitDoor : MonoBehaviour
{
    [SerializeField] private RepairPanel repairPanel;
    [SerializeField] private FateEffectController fate;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private Sprite openSprite;
    [SerializeField, Min(0.1f)] private float interactionDistance = 1.5f;

    public bool IsOpen { get; private set; }
    public bool IsDemoCompleted { get; private set; }

    private SpriteRenderer spriteRenderer;
    private Sprite closedSprite;
    private int openedFrame = -1;

    public bool CanRestore => openSprite != null;

    public bool PlayerInRange => playerInventory != null &&
        ((Vector2)(playerInventory.transform.position - transform.position)).sqrMagnitude <= interactionDistance * interactionDistance;

    public void Open()
    {
        if (IsOpen || openSprite == null) return;
        IsOpen = true;
        openedFrame = Time.frameCount;
        spriteRenderer.sprite = openSprite;
    }

    public void RestoreState(bool completed, bool riddleSolved = false)
    {
        IsDemoCompleted = completed;
        IsOpen = repairPanel != null ? repairPanel.IsRepaired : riddleSolved;
        spriteRenderer.sprite = IsOpen ? openSprite : closedSprite;
        PlayerMovement movement = playerInventory.GetComponent<PlayerMovement>();
        if (movement != null)
            movement.enabled = !completed;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        closedSprite = spriteRenderer.sprite;
    }

    private void Update()
    {
        if (IsDemoCompleted || playerInventory == null || (fate != null && fate.IsPaused))
            return;

        if (!IsOpen && repairPanel != null && repairPanel.IsRepaired && openSprite != null)
        {
            Open();
            Debug.Log("Salida desbloqueada. Acercate a la puerta y pulsa E.", this);
        }

        if (!Application.isFocused)
            return;

        if (!PlayerInRange)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame)
            return;

        if (!IsOpen)
        {
            if (repairPanel != null && !repairPanel.IsRepaired)
                Debug.Log("La salida necesita energia. Repara el panel primero.", this);
            else if (openSprite == null)
                Debug.LogWarning("Asigna DoorOpen al campo Open Sprite de ExitDoor.", this);
            return;
        }

        if (repairPanel == null && openedFrame == Time.frameCount) return;

        IsDemoCompleted = true;
        PlayerMovement movement = playerInventory.GetComponent<PlayerMovement>();
        if (movement != null)
            movement.enabled = false;

        Debug.Log("Mission complete. You reached the exit.", this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
