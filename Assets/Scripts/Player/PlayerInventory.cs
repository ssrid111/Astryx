using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    public const string RepairCableItem = "Repair cable";

    [SerializeField] private InventorySystem sharedInventory;
    private bool legacyHasRepairCable;

    public bool HasRepairCable => sharedInventory != null
        ? sharedInventory.HasItem(RepairCableItem) : legacyHasRepairCable;

    public void RestoreState(bool hasRepairCable)
    {
        if (sharedInventory == null)
            legacyHasRepairCable = hasRepairCable;
        else if (hasRepairCable)
            sharedInventory.RestoreRepairCable();
        else
            sharedInventory.RemoveItem(RepairCableItem);
    }

    public bool TryCollectRepairCable()
    {
        if (HasRepairCable)
            return false;

        if (sharedInventory != null && !sharedInventory.AddItem(RepairCableItem)) return false;
        legacyHasRepairCable = sharedInventory == null;
        Debug.Log("Cable recogido. Ya puedes reparar el panel.", this);
        return true;
    }

    public bool TryUseRepairCable()
    {
        if (!HasRepairCable)
            return false;

        if (sharedInventory != null) return sharedInventory.UseItem(RepairCableItem);
        legacyHasRepairCable = false;
        return true;
    }
}
