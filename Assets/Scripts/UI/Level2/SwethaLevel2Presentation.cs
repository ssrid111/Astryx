using UnityEngine;

public sealed partial class SwethaLevel2UI
{
    GameObject toolkitInventory;
    public PlayerMovement PresentationPlayer=>playerMovement;
    public bool UsesToolkit {get;set;}
    public InventorySystem PresentationInventory=>inventory;
    public FateEffectController PresentationFate=>oxygen;
    public string PresentationNotice=>pickupNotice!=null&&pickupNotice.transform.parent.gameObject.activeSelf?pickupNotice.text:null;
    public string PresentationOxygenState=>oxygenMeter.StatusText;
    public string PresentationModifier=>fateStatus!=null?fateStatus.text:"No active fate modifier";
    public string PresentationResultType=>resultType.text;
    public string PresentationResultTitle=>resultTitle.text;
    public string PresentationResultDetail=>resultDetail.text;
    public string PresentationSummary=>summaryLabel.text;
    public string PresentationStatus=>statusLabel.text;
    public Sprite PresentationPattern(int index)=>patterns[game.PatternAt(index)];
    public string PresentationPatternName(int index)=>Names[game.PatternAt(index)];
    public string PresentationScreen=>currentPopup==brief?"brief":currentPopup==pause?"pause":currentPopup==complete?"complete":
        currentPopup==restartConfirm?"confirm":currentPopup==roulette&&roulette!=null?"roulette":currentPopup==failure&&failure!=null?"failure":
        currentPopup==toolkitInventory&&toolkitInventory!=null?"inventory":currentPopup==sharedInventoryBar?.Popup&&currentPopup!=null?"inventory":
        puzzleOpen?"puzzle":null;
    public void OpenPresentationInventory()
    {
        if(toolkitInventory==null){toolkitInventory=new GameObject("Toolkit Inventory State");toolkitInventory.transform.SetParent(transform,false);toolkitInventory.SetActive(false);}
        Show(toolkitInventory);
    }
    public void ClosePresentationInventory(){Show(null);Refresh();}
    public void PresentationOpenRoulette()=>OpenRoulette();
    public void PresentationSpin()=>Spin();
}
