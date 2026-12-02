using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

sealed class FateRoulettePlaytest : EditorWindow
{
    static readonly string[] Outcomes =
    {
        FateEffectController.CanisterReward, FateEffectController.OxygenRefill, "HINT", "NEW TOOL",
        "RESOURCE LOSS", "EQUIPMENT FAILURE", "REDUCED VISION", FateEffectController.GhostEncounter
    };

    [MenuItem("Tools/Astryx/Fate Roulette Playtest")]
    static void Open() => GetWindow<FateRoulettePlaytest>("Fate Playtest");

    int selectedOutcome;

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        selectedOutcome = EditorGUILayout.Popup("Outcome", selectedOutcome, Outcomes);
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode in a gameplay level.", MessageType.Info);
            return;
        }

        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var levelUI = FindActiveUI<AstryxUI>(roots);
        var patternUI = FindActiveUI<SwethaLevel2UI>(roots);
        if (levelUI == null && patternUI == null)
        {
            EditorGUILayout.HelpBox("The active scene has no gameplay roulette UI.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Active Level", scene.name);
        bool ready = patternUI != null ? patternUI.CanPreviewFate : levelUI.CanPreviewFate;
        if (!ready)
            EditorGUILayout.HelpBox("Start the mission and return to room exploration. If the spin is already used, start a fresh Play Mode run.", MessageType.Info);

        using (new EditorGUI.DisabledScope(!ready))
        {
            if (!GUILayout.Button("Show Selected Result")) return;
            string outcome = Outcomes[selectedOutcome];
            if (patternUI != null) patternUI.PreviewFate(outcome);
            else levelUI.PreviewFate(outcome);
        }
    }

    static T FindActiveUI<T>(GameObject[] roots) where T : MonoBehaviour => roots
        .SelectMany(root => root.GetComponentsInChildren<T>())
        .FirstOrDefault(ui => ui.isActiveAndEnabled);
}
