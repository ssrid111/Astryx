using System.Collections;
using UnityEngine;

// Room-side Fate effects and survival state for Level1.
public class FateEffectController : MonoBehaviour
{
    public const string CanisterReward = "OXYGEN CANISTER";
    public const string OxygenRefill = "OXYGEN REFILL";
    public const float OxygenRefillAmount = 25f;
    public const string OxygenLoss = "OXYGEN LOSS";
    public const float OxygenLossAmount = 25f;
    public const string GhostEncounter = "GHOST";

    [Header("Room systems")]
    [SerializeField] private PuzzleTimer     puzzleTimer;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private BlobAlienController ghost;
    [SerializeField] private bool oxygenLossReplacesGhost;
    [SerializeField] private OxygenCanister bonusCanister;

    [Header("Oxygen = ambient survival resource")]
    [SerializeField] private float startingOxygen       = 100f;
    [SerializeField] private float oxygenDrainPerSecond = 1f;
    [Tooltip("Turn off for playtesting without oxygen drain, including drain from the ghost.")]
    [SerializeField] private bool  drainOxygen          = true;
    [SerializeField] private string oxygenReserveItem   = "O2 Canister";
    [SerializeField] private float  reserveRefillAmount = 25f;
    private float oxygen;
    private float extraDrainPerSecond;   // added by the alien while it is close
    private bool  paused;   // true while a UI menu/overlay (roulette, inventory, pause) is open

    [Header("Fate outcome values (from the spec)")]
    [SerializeField] private float extraTimeSeconds       = 30f;
    [SerializeField] private float hazardSeconds          = 15f;
    [SerializeField] private float reducedVisionMul       = 0.5f;
    [SerializeField] private float reducedVisionSeconds   = 5f;
    [SerializeField] private float equipmentFailureSeconds = 5f;

    // ---- active modifier state other systems can read ----
    public bool   Immunity             { get; private set; }
    public bool   HintActive           { get; private set; }
    public bool   EquipmentFailed      { get; private set; }
    public float  VisibilityMultiplier { get; private set; } = 1f;
    public string ActiveOutcome        { get; private set; }
    public float  Oxygen               => oxygen;
    public bool   IsPaused             => paused;
    public bool   HazardActive         { get; private set; }   // HAZARD this room -> alien moves faster
    public bool   SpinUsed             { get; private set; }   // one free spin per mission (kept after room clears)
    public float  OxygenCanisterRefill => reserveRefillAmount;
    public string FinalRouletteOutcome => oxygenLossReplacesGhost ? OxygenLoss : GhostEncounter;

    public bool IsOxygenCanister(string itemName) => itemName == oxygenReserveItem;

    private void Awake() => oxygen = startingOxygen;

    private void Start()
    {
        if (puzzleTimer == null) return;
        puzzleTimer.StartTimer();
        if (paused) puzzleTimer.Pause();
    }

    public void SetPaused(bool isPaused)
    {
        paused = isPaused;
        if (puzzleTimer != null)
        {
            if (isPaused) puzzleTimer.Pause();
            else          puzzleTimer.Resume();
        }
        string resources = puzzleTimer != null ? "puzzle timer & oxygen" : "oxygen";
        Debug.Log(isPaused ? $"[FATE] Menu open -> {resources} frozen." : $"[FATE] Resumed -> {resources} running.");
    }

    private void Update()
    {
        if (drainOxygen && !paused)   // oxygen freezes while a menu is open
            oxygen = Mathf.Max(0f, oxygen - (oxygenDrainPerSecond + extraDrainPerSecond) * Time.deltaTime);
    }

    // ---- resource management ------------------------------------------------

    // Refill oxygen (capped at 100%). Used by canisters and the room-repair bonus.
    public void AddOxygen(float amount)
    {
        oxygen = Mathf.Clamp(oxygen + amount, 0f, 100f);
        Debug.Log($"[OXYGEN] {amount:+0;-0;0}% -> {oxygen:0}%");
    }

    // Extra oxygen drain on top of the normal rate (the alien sets this while close).
    public void SetExtraOxygenDrain(float perSecond) => extraDrainPerSecond = Mathf.Max(0f, perSecond);

    public bool TryUseOxygenCanister(int slotIndex)
    {
        if (inventory == null || slotIndex < 0 || slotIndex >= inventory.SlotCount || oxygen >= 100f)
            return false;
        var slot = inventory.Slots[slotIndex];
        if (slot.isLocked || slot.IsEmpty || !IsOxygenCanister(slot.itemName)) return false;
        slot.itemName = "";
        AddOxygen(reserveRefillAmount);
        return true;
    }

    // IMMUNITY is used up when it blocks something. Returns true if it was available.
    public bool ConsumeImmunity()
    {
        if (!Immunity) return false;
        Immunity = false;
        return true;
    }

    // Called automatically when the player spins the wheel in the UI.
    public void ApplyOutcome(string outcome, bool pauseTimedEffects = false)
    {
        ActiveOutcome = outcome;
        SpinUsed = true;
        Debug.Log($"<color=cyan>[FATE]</color> Outcome received from UI: {outcome}");

        switch (outcome)
        {
            // ---- Helpful (buffs) ----
            case CanisterReward:
                if (bonusCanister != null) bonusCanister.gameObject.SetActive(true);
                break;
            case OxygenRefill:
                AddOxygen(OxygenRefillAmount);
                break;
            case OxygenLoss:
                AddOxygen(-OxygenLossAmount);
                break;
            case "IMMUNITY":
                Immunity = true;
                break;
            case "EXTRA TIME":
                if (puzzleTimer != null) puzzleTimer.AddTime(extraTimeSeconds);   // real: timer jumps +30
                break;
            case "HINT":
                HintActive = true;
                break;
            case "NEW TOOL":
                if (inventory != null) inventory.AddToolSlot();
                break;

            // ---- Harmful (debuffs) ----
            case GhostEncounter:
                if (ghost != null) ghost.Summon();
                break;
            case "RESOURCE LOSS":
                if (inventory != null) inventory.LockSlot();
                break;
            case "EQUIPMENT FAILURE":
                StartCoroutine(EquipmentFailureRoutine(pauseTimedEffects));
                break;
            case "REDUCED VISION":
                StartCoroutine(ReducedVisionRoutine(pauseTimedEffects));
                break;
            case "HAZARD":
                if (puzzleTimer != null) puzzleTimer.RemoveTime(hazardSeconds);  // real: timer drops -15
                HazardActive = true;                                             // alien speeds up this room
                break;

            default:
                Debug.LogWarning($"[FATE] Unknown outcome string: {outcome}");
                break;
        }

        Debug.Log($"<color=yellow>[FATE] Effect applied:</color> {outcome}");
    }

    // ---- timed debuffs -------------------------------------------------------

    private IEnumerator EquipmentFailureRoutine(bool pauseTimedEffects)
    {
        EquipmentFailed = true;
        Debug.Log($"[FATE] Equipment failure active for {equipmentFailureSeconds:0}s.");
        yield return WaitForEffect(equipmentFailureSeconds, pauseTimedEffects);
        EquipmentFailed = false;
        Debug.Log("[FATE] Equipment failure expired.");
    }

    private IEnumerator ReducedVisionRoutine(bool pauseTimedEffects)
    {
        VisibilityMultiplier = reducedVisionMul;
        Debug.Log($"[FATE] REDUCED VISION -> screen dimmed for {reducedVisionSeconds:0}s.");
        yield return WaitForEffect(reducedVisionSeconds, pauseTimedEffects);
        VisibilityMultiplier = 1f;
        Debug.Log("[FATE] REDUCED VISION expired -> visibility restored.");
    }

    private IEnumerator WaitForEffect(float seconds, bool pauseTimedEffects)
    {
        if (!pauseTimedEffects)
        {
            yield return new WaitForSeconds(seconds);
            yield break;
        }

        while (seconds > 0f)
        {
            yield return null;
            if (!paused) seconds -= Time.deltaTime;
        }
    }

    // ---- Room completion: clear per-room modifiers (spec: ClearModifier) -----
    public void ClearEffects()
    {
        Immunity        = false;
        HintActive      = false;
        HazardActive    = false;
        extraDrainPerSecond = 0f;
        EquipmentFailed = false;
        VisibilityMultiplier = 1f;
        ActiveOutcome   = null;

        if (ghost != null && ghost.gameObject.activeSelf) ghost.Retreat();
        if (inventory != null) inventory.UnlockAllSlots();

        Debug.Log("[FATE] Modifiers cleared for the next room.");
    }

    // ---- Load game (FateSaveSystem) -------------------------------------------
    // Puts back oxygen and the lasting modifiers. The 5s debuffs (REDUCED VISION,
    // EQUIPMENT FAILURE) are not saved, so they just end on load. Loading never
    // gives the free spin back, so a player can't reload to re-roll their fate.
    public void RestoreState(float savedOxygen, string outcome, bool spinUsed,
                             bool immunity, bool hint, bool hazard)
    {
        StopAllCoroutines();
        ClearEffects();
        // Older saves have no entry for the bonus pickup. Let the save system
        // reactivate it only if the snapshot contains an uncollected reward.
        if (bonusCanister != null) bonusCanister.gameObject.SetActive(false);

        oxygen        = Mathf.Clamp(savedOxygen, 0f, 100f);
        ActiveOutcome = string.IsNullOrEmpty(outcome) ? null : outcome;
        SpinUsed      = SpinUsed || spinUsed;
        Immunity      = immunity;
        HintActive    = hint;
        HazardActive  = hazard;
        if (ActiveOutcome == GhostEncounter && ghost != null) ghost.Summon();

        Debug.Log($"[FATE] Restored -> oxygen {oxygen:0}%, last fate: {ActiveOutcome ?? "none"}, spin used: {SpinUsed}");
    }

    // Quick Inspector test (Play mode): right-click -> "Test Apply Random Outcome"
    [ContextMenu("Test Apply Random Outcome")]
    private void TestApplyRandom()
    {
        string[] all = { CanisterReward, OxygenRefill, "HINT", "NEW TOOL",
                         "RESOURCE LOSS", "EQUIPMENT FAILURE", "REDUCED VISION", FinalRouletteOutcome };
        ApplyOutcome(all[Random.Range(0, all.Length)]);
    }

    [ContextMenu("Test Low Oxygen (10%)")]
    private void TestLowOxygen() => oxygen = 10f;
}
