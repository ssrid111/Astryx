using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

sealed class FateRoulettePlaytest : EditorWindow
{
    static readonly string[] Outcomes =
    {
        FateEffectController.CanisterReward, "EXTRA TIME", "HINT", "NEW TOOL",
        "RESOURCE LOSS", "EQUIPMENT FAILURE", "REDUCED VISION", FateEffectController.GhostEncounter
    };

    [MenuItem("Tools/Astryx/Fate Roulette Playtest")]
    static void Open() => GetWindow<FateRoulettePlaytest>("Fate Playtest");

    int selectedOutcome;

    void OnGUI()
    {
        selectedOutcome = EditorGUILayout.Popup("Outcome", selectedOutcome, Outcomes);
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "AlyssaScene")
        {
            EditorGUILayout.HelpBox("Enter Play Mode in AlyssaScene.", MessageType.Info);
            return;
        }

        var ui = Object.FindAnyObjectByType<AstryxUI>();
        var fate = ui != null ? ui.GetComponent<FateEffectController>() : null;
        if (fate == null || fate.SpinUsed)
        {
            EditorGUILayout.HelpBox("Start a fresh Play Mode run for each outcome.", MessageType.Info);
            return;
        }

        if (GUILayout.Button("Show Selected Result"))
        {
            fate.ApplyOutcome(Outcomes[selectedOutcome]);
            ui.OpenRoulette();
        }
    }
}
