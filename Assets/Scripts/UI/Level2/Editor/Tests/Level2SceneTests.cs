using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public sealed class Level2SceneTests
{
    [Test]
    public void SavedLevelTwoUsesSharedInventoryMenusAndOxygen()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Swetha Scene Level 2.unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var bar = roots.SelectMany(r => r.GetComponentsInChildren<InventoryBar>(true)).Single();
            var prefabPath = "Assets/Prefabs/AstryxGameplayUI.prefab";
            Assert.AreEqual(prefabPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(bar));
            Assert.IsFalse(roots.Any(r => r.GetComponentsInChildren<Level2InventoryGrid>(true).Length > 0));
            var controller = roots.SelectMany(r => r.GetComponentsInChildren<SwethaLevel2UI>(true)).Single();
            var fields = new SerializedObject(controller);
            foreach (string field in new[] { "brief", "pause", "oxygenMeter" })
            {
                var reference = fields.FindProperty(field).objectReferenceValue;
                Assert.IsNotNull(reference, field);
                Assert.AreEqual(prefabPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(reference), field);
            }
            Assert.AreSame(roots.SelectMany(r => r.GetComponentsInChildren<OxygenMeter>(true)).Single(),
                fields.FindProperty("oxygenMeter").objectReferenceValue);
            var inventory = (InventorySystem)fields.FindProperty("inventory").objectReferenceValue;
            int capacity = new SerializedObject(inventory).FindProperty("startingSlotCount").intValue;
            var slotBindings = new SerializedObject(bar).FindProperty("slots");
            Assert.That(capacity, Is.InRange(1, slotBindings.arraySize));
            for (int i = 0; i < capacity; i++)
                Assert.IsNotNull(slotBindings.GetArrayElementAtIndex(i).objectReferenceValue,
                    "Each inventory slot needs a bound button; visibility is controlled at runtime.");
            var oxygen = (FateEffectController)fields.FindProperty("oxygen").objectReferenceValue;
            Assert.IsTrue(oxygen.enabled);
            Assert.IsNull(new SerializedObject(oxygen).FindProperty("puzzleTimer").objectReferenceValue);
            Assert.IsTrue(roots.SelectMany(r => r.GetComponentsInChildren<AstryxUI>(true)).All(ui => !ui.enabled));
            Assert.AreEqual(12, roots.SelectMany(r => r.GetComponentsInChildren<Button>(true)).Count(b => b.name.StartsWith("Card ")));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
