using TMPro;
using UnityEngine;

// =============================================================================
// Level3Objective
// Author: Hamitha Viyyapu
//
// Level 3 reuses the shared gameplay UI from Level 1. Until the wall riddle is
// solved, the objective line shows the riddle progress instead of "Find the
// repair cable". Runs after AstryxUI so its text wins. Level 3 is the last
// level, so the Mission Complete button goes back to the main menu.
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

        objective.text = $"Solve the wall riddle ({puzzle.Progress}/{puzzle.Length}). Read it at the terminal.";
    }
}
