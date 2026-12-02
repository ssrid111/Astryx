using UnityEngine;

// Read-only presentation state and menu delegation; gameplay rules stay in the existing controller.
public sealed partial class AstryxUI
{
    GameObject toolkitInventory;
    public bool PresentationComplete=>exitDoor.IsDemoCompleted;
    public bool UsesToolkit {get;set;}
    public InventorySystem PresentationInventory=>inventory;
    public PlayerInventory PresentationCable=>playerInventory;
    public FateEffectController PresentationFate=>fate;
    public string PresentationObjective=>objective.text;
    public string PresentationOxygenState=>oxygenMeter.StatusText;
    public string PresentationModifier=>modifier.text;
    public string PresentationResultType=>resultType.text;
    public string PresentationResultTitle=>resultTitle.text;
    public string PresentationResultDetail=>resultDetail.text;
    public string PresentationSaveStatus=>saveStatus.text;
    public string PresentationFailure=>failureDetail.text;
    public bool PresentationCanLoad=>System.IO.File.Exists(roomSave.SavePath);
    public BlobThreatUI.ThreatState PresentationThreat=>threatState;
    public Vector2 PresentationThreatDirection=>threatDirection;
    public bool PresentationShowDirection=>showThreatDirection;
    public string PresentationScreen=>currentMenu==null?null:currentMenu==brief?"brief":currentMenu==pause?"pause":
        currentMenu==roulette?"roulette":currentMenu==complete?"complete":currentMenu==failure?"failure":
        currentMenu==toolkitInventory||currentMenu==inventoryBar.Popup?"inventory":null;
    public void OpenPresentationInventory()
    {
        if(toolkitInventory==null){toolkitInventory=new GameObject("Toolkit Inventory State");toolkitInventory.transform.SetParent(transform,false);toolkitInventory.SetActive(false);}
        Show(toolkitInventory);
    }
}
