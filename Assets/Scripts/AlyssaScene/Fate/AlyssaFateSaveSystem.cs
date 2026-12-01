using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// =============================================================================
// AlyssaFateSaveSystem
// Author: Hamitha Viyyapu
//
// Saves and loads the Fate / survival side of the game, which the demo save
// (SaveManager) does not cover:
//   - oxygen level and the puzzle timer
//   - every inventory slot (items, RESOURCE LOSS locks, NEW TOOL bonus slots)
//   - the last Fate outcome + lasting modifiers (IMMUNITY, HINT, HAZARD)
//   - whether the one free spin was used, room completion, picked-up canisters
//
// Uses the same keys as SaveManager (F5 save / F9 load), so one key press saves
// both files. Written to its own JSON file so the two saves stay independent.
// =============================================================================
public class AlyssaFateSaveSystem : MonoBehaviour
{
    public const int CurrentVersion = FateSaveSystem.CurrentVersion;

    [SerializeField] private AlyssaFateEffectController   fate;
    [SerializeField] private PuzzleTimer            puzzleTimer;
    [SerializeField] private InventorySystem        inventory;
    [SerializeField] private AlyssaRoomProgressController room;
    [SerializeField] private AlyssaOxygenCanister[]       canisters = new AlyssaOxygenCanister[0];

    public string SavePath => Path.Combine(Application.persistentDataPath, "astryx-fate-save.json");

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (!Application.isFocused || keyboard == null) return;
        if (keyboard.f5Key.wasPressedThisFrame)      SaveGame();
        else if (keyboard.f9Key.wasPressedThisFrame) LoadGame();
    }

    // ---- snapshot <-> systems ------------------------------------------------

    public FateSaveData Capture()
    {
        var slots = new List<InventorySystem.Slot>();
        if (inventory != null)
            foreach (var s in inventory.Slots)
                slots.Add(new InventorySystem.Slot { itemName = s.itemName, isLocked = s.isLocked });

        var collected = new bool[canisters.Length];
        for (int i = 0; i < canisters.Length; i++)
            collected[i] = canisters[i] != null && !canisters[i].gameObject.activeSelf;

        return new FateSaveData
        {
            saveVersion         = CurrentVersion,
            sceneName           = SceneManager.GetActiveScene().name,
            oxygen              = fate != null ? fate.Oxygen : 0f,
            puzzleTimeRemaining = puzzleTimer != null ? puzzleTimer.TimeRemaining : 0f,
            puzzleTimerStopped  = puzzleTimer != null && puzzleTimer.IsStopped,
            inventorySlots      = slots.ToArray(),
            activeOutcome       = fate != null ? fate.ActiveOutcome ?? "" : "",
            spinUsed            = fate != null && fate.SpinUsed,
            immunity            = fate != null && fate.Immunity,
            hintActive          = fate != null && fate.HintActive,
            hazardActive        = fate != null && fate.HazardActive,
            roomComplete        = room != null && room.RoomComplete,
            canistersCollected  = collected
        };
    }

    // Order matters: the Fate restore clears modifiers (and unlocks slots) first,
    // then the saved inventory slots are put back on top.
    public void Apply(FateSaveData data)
    {
        if (fate != null)
            fate.RestoreState(data.oxygen, data.activeOutcome, data.spinUsed,
                              data.immunity, data.hintActive, data.hazardActive);
        if (inventory != null)   inventory.RestoreSlots(data.inventorySlots);
        if (puzzleTimer != null) puzzleTimer.RestoreState(data.puzzleTimeRemaining, data.puzzleTimerStopped,
                                                          fate != null && fate.IsPaused);
        if (room != null)        room.RestoreState(data.roomComplete);

        for (int i = 0; i < canisters.Length && i < data.canistersCollected.Length; i++)
            if (canisters[i] != null) canisters[i].gameObject.SetActive(!data.canistersCollected[i]);
    }

    // ---- file I/O ------------------------------------------------------------

    public void SaveGame()
    {
        FateSaveData data = Capture();
        try
        {
            FateSaveSystem.Validate(data);
            Directory.CreateDirectory(Application.persistentDataPath);
            string temporaryPath = SavePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
            if (File.Exists(SavePath)) File.Replace(temporaryPath, SavePath, SavePath + ".bak");
            else                       File.Move(temporaryPath, SavePath);
            Debug.Log($"[SAVE] Fate + survival state saved: {SavePath}");
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
            || error is ArgumentException || error is NotSupportedException)
        {
            Debug.LogWarning($"[SAVE] Could not save Fate state: {error.Message}");
        }
    }

    public void LoadGame()
    {
        try
        {
            if (!File.Exists(SavePath))
            {
                Debug.Log("[SAVE] No Fate save yet. Keeping the current game.");
                return;
            }

            FateSaveData data = JsonUtility.FromJson<FateSaveData>(File.ReadAllText(SavePath));
            FateSaveSystem.Validate(data);   // nothing in the scene changes unless the whole file is valid
            if (data.sceneName != SceneManager.GetActiveScene().name)
                throw new ArgumentException("This save belongs to another scene.");

            Apply(data);
            Debug.Log("[SAVE] Fate + survival state loaded: oxygen, timer, inventory, modifiers.");
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
            || error is ArgumentException || error is NotSupportedException)
        {
            Debug.LogWarning($"[SAVE] Could not load Fate state. Keeping the current game. {error.Message}");
        }
    }

    [ContextMenu("Test Save")] private void TestSave() => SaveGame();
    [ContextMenu("Test Load")] private void TestLoad() => LoadGame();
}
