using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class SharedGameplayThemeTests
{
    [Test] public void BuildIncludesSharedToolkitDependencies()
    {
        var assets=Resources.Load<GameplayUIAssets>("AstryxGameplayUI");Assert.IsNotNull(assets);
        Assert.AreEqual(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Scripts/Runtime/Astryx.uxml"),assets.shell);
        Assert.AreEqual(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Settings/AstryxPanelSettings.asset"),assets.panelSettings);
        Assert.IsNotNull(assets.screens);
    }
    [Test] public void InventoryEntriesReflectBackendAndOptionalCableSlot()
    {
        var go=new GameObject("Inventory Theme Test");
        try
        {
            var inventory=go.AddComponent<InventorySystem>();inventory.EnsureSlots();var cable=go.AddComponent<PlayerInventory>();cable.RestoreState(true);
            inventory.AddItem("O2 Canister");inventory.LockSlot();
            var entries=GameplayInventoryEntry.Read(inventory,cable);
            Assert.AreEqual(inventory.SlotCount+1,entries.Count);Assert.AreEqual("Repair cable",entries[0].Name);Assert.AreEqual(-1,entries[0].BackendIndex);
            Assert.AreEqual("oxygen",entries[1].Icon);Assert.IsTrue(entries[1].Locked);Assert.AreEqual(0,entries[1].BackendIndex);
            Assert.AreEqual(inventory.SlotCount,GameplayInventoryEntry.Read(inventory).Count);
        }
        finally{Object.DestroyImmediate(go);}
    }
    [Test] public void BonusSlotsAreNotHiddenFromFullGrid()
    {
        var go=new GameObject("Grid Theme Test");
        try
        {
            var inventory=go.AddComponent<InventorySystem>();inventory.EnsureSlots();inventory.AddToolSlot();inventory.AddToolSlot();inventory.AddToolSlot();
            var root=new VisualElement();var view=new InventoryTiles(root,false,null);view.Refresh(GameplayInventoryEntry.Read(inventory));
            Assert.AreEqual(inventory.SlotCount,root.childCount);Assert.Greater(root.childCount,6);
        }
        finally{Object.DestroyImmediate(go);}
    }
}
