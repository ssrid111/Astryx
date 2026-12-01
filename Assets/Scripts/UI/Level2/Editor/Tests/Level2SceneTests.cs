using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public sealed class Level2SceneTests
{
    [Test]
    public void SavedLevelTwoUsesGridInventoryAndKeepsInheritedUiDisabled()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Swetha Scene Level 2.unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var grid = roots.SelectMany(r => r.GetComponentsInChildren<Level2InventoryGrid>(true)).Single();
            var layout = grid.GetComponentsInChildren<GridLayoutGroup>(true).Single();
            Assert.AreEqual(GridLayoutGroup.Constraint.FixedColumnCount, layout.constraint);
            Assert.AreEqual(3, layout.constraintCount);
            Assert.IsNotNull(layout.GetComponentInParent<ScrollRect>());
            Assert.AreEqual(6, roots.SelectMany(r => r.GetComponentsInChildren<InventorySlotView>(true)).Count(v => v.name.StartsWith("Quick Slot")));
            Assert.IsTrue(roots.SelectMany(r => r.GetComponentsInChildren<AstryxUI>(true)).All(ui => !ui.enabled));
            Assert.AreEqual(12, roots.SelectMany(r => r.GetComponentsInChildren<Button>(true)).Count(b => b.name.StartsWith("Card ")));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
