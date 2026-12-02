using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class Level4ToolkitSceneTests
{
    [Test] public void LevelFourUsesSharedToolkitShellAndPanelSettings()
    {
        var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/Level4.unity");
        try
        {
            var roots=scene.GetRootGameObjects();
            var doc=roots.SelectMany(r=>r.GetComponentsInChildren<UIDocument>(true)).Single();
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Scripts/Runtime/Astryx.uxml"),doc.visualTreeAsset);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Settings/AstryxPanelSettings.asset"),doc.panelSettings);
            Assert.IsNotNull(doc.GetComponent<Level4BeaconUI>());
            Assert.IsTrue(roots.SelectMany(r=>r.GetComponentsInChildren<Canvas>(true)).All(c=>!c.enabled));
            var binding=new SerializedObject(doc.GetComponent<Level4BeaconUI>());
            Assert.IsNotNull(binding.FindProperty("levelLayout").objectReferenceValue);
            Assert.AreEqual("644f3a5eca70b4f2b9965732b3201493",AssetDatabase.AssetPathToGUID("Assets/Scenes/Level4.unity"));
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
}
