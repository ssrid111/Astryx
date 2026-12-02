using TMPro;
using UnityEngine;

// =============================================================================
// Level3Objective
// Author: Hamitha Viyyapu
//
// Shows wall riddle progress in the shared HUD until the exit unlocks.
// =============================================================================
[DefaultExecutionOrder(1000)]
public class Level3Objective : MonoBehaviour
{
    [SerializeField] private WallSequencePuzzle puzzle;
    [SerializeField] private ExitDoor           exitDoor;
    [SerializeField] private TMP_Text           objective;

    private void LateUpdate()
    {
        if (puzzle == null || objective == null || puzzle.Solved) return;
        if (exitDoor != null && exitDoor.IsDemoCompleted) return;

        objective.text = $"Solve the wall riddle ({puzzle.Progress}/{puzzle.Length}). Press E at the panel above the lights.";
    }
}
