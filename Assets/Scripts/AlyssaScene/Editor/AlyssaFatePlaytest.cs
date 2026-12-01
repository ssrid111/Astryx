using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

sealed class AlyssaFatePlaytest : EditorWindow
{
    static readonly string[] Outcomes =
    {
        AlyssaFateEffectController.CanisterReward, "EXTRA TIME", "HINT", "NEW TOOL",
        "RESOURCE LOSS", "EQUIPMENT FAILURE", "REDUCED VISION", AlyssaFateEffectController.GhostEncounter
    };

    [MenuItem("Tools/AlyssaScene/Fate Roulette Playtest")]
    static void Open() => GetWindow<AlyssaFatePlaytest>("Fate Playtest");

    int selectedOutcome;

    void OnGUI()
    {
        selectedOutcome = EditorGUILayout.Popup("Outcome", selectedOutcome, Outcomes);
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "AlyssaScene")
        {
            EditorGUILayout.HelpBox("Enter Play Mode in AlyssaScene.", MessageType.Info);
            return;
        }

        var ui = Object.FindAnyObjectByType<AlyssaSceneUI>();
        var fate = ui != null ? ui.GetComponent<AlyssaFateEffectController>() : null;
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
