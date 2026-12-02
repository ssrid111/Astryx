using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =============================================================================
// Level3Objective
// Author: Hamitha Viyyapu
//
// Level 3 reuses the shared gameplay UI from Level 1. Until the wall riddle is
// solved, the objective line shows the riddle progress instead of "Find the
// repair cable". Runs after AstryxUI so its text wins. Mission Complete continues
// to the linked distress-beacon puzzles in Level 4.
// =============================================================================
[DefaultExecutionOrder(1000)]
public class Level3Objective : MonoBehaviour
{
    [SerializeField] private WallSequencePuzzle puzzle;
    [SerializeField] private ExitDoor           exitDoor;
    [SerializeField] private TMP_Text           objective;
    [SerializeField] private Button             mainMenuButton;

    bool continuing;

    private void Start()
    {
        if (mainMenuButton == null) return;
        mainMenuButton.GetComponentInChildren<TMP_Text>().text = "CONTINUE TO LEVEL 4";
        mainMenuButton.onClick.AddListener(ContinueToLevelFour);
    }

    public void ContinueToLevelFour()
    {
        if (continuing) return;
        continuing = true;
        if (AstryxSceneFlow.Load(AstryxSceneFlow.LevelFour))
        {
            if (mainMenuButton != null) mainMenuButton.interactable = false;
            return;
        }
        continuing = false;
        Debug.LogError("Level 4 is unavailable. Enable Level4 in the Build Profile scene list.");
    }

    private void LateUpdate()
    {
        if (puzzle == null || objective == null || puzzle.Solved) return;
        if (exitDoor != null && exitDoor.IsDemoCompleted) return;

        objective.text = $"Solve the wall riddle ({puzzle.Progress}/{puzzle.Length}). Read it at the terminal.";
    }
}
