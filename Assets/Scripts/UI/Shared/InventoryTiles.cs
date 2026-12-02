using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.UIElements;

public readonly struct GameplayInventoryEntry
{
    public readonly string Name,Icon;
    public readonly bool Locked;
    public readonly int BackendIndex;
    public bool Empty=>string.IsNullOrEmpty(Name);
    public GameplayInventoryEntry(string name,bool locked,int index)
    {
        Name=name;Locked=locked;BackendIndex=index;
        string lower=(name??"").ToLowerInvariant();
        Icon=lower.Contains("crystal")?"crystal":lower.Contains("canister")||lower.Contains("oxygen")?"oxygen":lower.Contains("cable")?"cable":"tool";
    }
    public static List<GameplayInventoryEntry> Read(InventorySystem inventory,PlayerInventory cable=null)
    {
        var entries=new List<GameplayInventoryEntry>();
        if(cable!=null)entries.Add(new GameplayInventoryEntry(cable.HasRepairCable?"Repair cable":"",false,-1));
        for(int i=0;i<inventory.SlotCount;i++){var slot=inventory.Slots[i];entries.Add(new GameplayInventoryEntry(slot.itemName,slot.isLocked,i));}
        return entries;
    }
}

/// <summary>Shared Toolkit grid and quick slots; names and occupancy come only from backend data.</summary>
public sealed class InventoryTiles
{
    readonly VisualElement host;
    readonly bool compact;
    readonly Action<int> selected;
    string snapshot;
    public InventoryTiles(VisualElement host,bool compact,Action<int> selected){this.host=host;this.compact=compact;this.selected=selected;}
    public void Refresh(IReadOnlyList<GameplayInventoryEntry> entries,int selection=-1)
    {
        var key=new StringBuilder().Append(selection);
        foreach(var entry in entries)key.Append('|').Append(entry.Name).Append(':').Append(entry.Locked);
        string next=key.ToString();if(next==snapshot)return;snapshot=next;host.Clear();
        int count=compact?Math.Min(6,entries.Count):entries.Count;
        for(int i=0;i<count;i++)
        {
            int index=i;var entry=entries[i];var cell=new Button(()=>selected?.Invoke(index));
            cell.AddToClassList(compact?"quick-slot":"inventory-cell");cell.EnableInClassList("locked",entry.Locked);cell.EnableInClassList("selected",!compact&&selection==i);
            if(!compact){var number=new Label((i+1).ToString("00"));number.AddToClassList("slot-number");cell.Add(number);}
            if(!entry.Empty){var icon=new VisualElement();icon.AddToClassList("slot-icon");icon.AddToClassList("item-"+entry.Icon);cell.Add(icon);}
            cell.Add(new Label(compact?(entry.Locked?"LOCK":entry.Empty?"—":(i+1).ToString()):entry.Empty?"Empty":entry.Name));
            if(!compact&&entry.Locked)cell.Add(new Label("LOCKED"));host.Add(cell);
        }
    }
}
