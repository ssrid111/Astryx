using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Level 4 rules only. Every station, panel, button and signal dot is saved in the scene.</summary>
[DefaultExecutionOrder(1500)]
public sealed class Level4BeaconPuzzle : MonoBehaviour
{
    public const string CrystalItem="Crystal";
    [Header("Existing room systems")]
    [SerializeField] AstryxUI roomUI;
    [SerializeField] FateEffectController fate;
    [SerializeField] InventorySystem inventory;
    [SerializeField] PlayerMovement player;
    [SerializeField] RepairPanel completionPanel;
    [SerializeField] ExitDoor exitDoor;
    [SerializeField] OxygenCanister[] pickups;
    [Header("Scene objects")]
    [SerializeField] Transform decoderStation,beaconStation;
    [SerializeField] GameObject decoderPopup,beaconPopup,crystalObject;
    [Header("Prefab-style puzzle panels")]
    [SerializeField] TMP_Text objective,filterStatus,beaconStatus,frequencyLabel;
    [SerializeField] Button[] filterButtons;
    [SerializeField] Image[] interference;
    [SerializeField] Button collectButton,installButton,transmitButton;
    [SerializeField] Slider frequencyDial;
    [SerializeField] RectTransform[] targetSignal,currentSignal;
    bool bandA,bandB,bandC,loading;
    public bool SignalClear=>bandA&&!bandB&&bandC;
    public bool CrystalCollected {get;private set;}
    public bool CrystalInstalled {get;private set;}
    public bool Complete {get;private set;}
    public bool CanExplore=>!roomUI.IsMenuOpen&&!loading;
    public bool Aligned=>CrystalInstalled&&Mathf.Abs(frequencyDial.value-64)<=2;

    void Start(){Refresh();}
    void Update()
    {
        if(!CanExplore||!Application.isFocused||Keyboard.current?.eKey.wasPressedThisFrame!=true)return;
        if(crystalObject.activeSelf&&Near(crystalObject.transform)){CollectCrystal();return;}
        if(Near(decoderStation))OpenDecoder();else if(Near(beaconStation))OpenBeacon();
    }
    void LateUpdate()
    {
        player.enabled=CanExplore;
        foreach(var pickup in pickups)if(pickup!=null)pickup.enabled=CanExplore&&!Complete;
        if(Complete&&!fate.IsPaused)fate.SetPaused(true);
        objective.text=Complete?"Distress call sent. Mission complete.":!fate.SpinUsed?"Spin Fate Roulette before using the stations.":
            CrystalInstalled?"Tune Station 2 to the crystal signal and transmit.":CrystalCollected?"Take the Crystal to Station 2 and insert it.":"Use Station 1 to isolate the star signal.";
        Refresh();
    }
    bool Near(Transform target)=>((Vector2)(player.transform.position-target.position)).sqrMagnitude<=2.25f;
    public void BeginMission(){if(!fate.SpinUsed)roomUI.OpenRoulette();}
    bool StationAvailable()
    {
        if(loading||Complete||fate.Oxygen<=0)return false;
        if(!fate.SpinUsed){roomUI.OpenRoulette();return false;}
        return !fate.EquipmentFailed;
    }
    public void OpenDecoder(){if(StationAvailable())roomUI.OpenExternalMenu(decoderPopup);}
    public void OpenBeacon(){if(StationAvailable())roomUI.OpenExternalMenu(beaconPopup);}
    public void CloseStation()=>roomUI.CloseMenu();
    public void ToggleBandA(){if(CanAdjust()){bandA=!bandA;Refresh();}}
    public void ToggleBandB(){if(CanAdjust()){bandB=!bandB;Refresh();}}
    public void ToggleBandC(){if(CanAdjust()){bandC=!bandC;Refresh();}}
    bool CanAdjust()=>decoderPopup.activeInHierarchy&&!CrystalCollected&&!fate.EquipmentFailed&&fate.Oxygen>0;
    public void CollectCrystal()
    {
        if(!SignalClear||CrystalCollected||!fate.SpinUsed||fate.EquipmentFailed||fate.Oxygen<=0||loading)return;
        if(!decoderPopup.activeInHierarchy&&!Near(crystalObject.transform))return;
        if(!inventory.AddItem(CrystalItem)){filterStatus.text="Inventory full. Free an unlocked slot first.";return;}
        CrystalCollected=true;crystalObject.SetActive(false);Refresh();
    }
    public void InstallCrystal()
    {
        if(!beaconPopup.activeInHierarchy||!CrystalCollected||CrystalInstalled||fate.EquipmentFailed||fate.Oxygen<=0||loading)return;
        if(!inventory.UseItem(CrystalItem)){beaconStatus.text="The Crystal is missing or its inventory slot is locked.";return;}
        CrystalInstalled=true;Refresh();
    }
    public void Tune(float value){Refresh();}
    public void Transmit()
    {
        if(!beaconPopup.activeInHierarchy||!Aligned||Complete||fate.EquipmentFailed||fate.Oxygen<=0||loading)return;
        Complete=true;fate.ClearEffects();roomUI.CloseMenu();
        completionPanel.RestoreState(true);exitDoor.RestoreState(true);Refresh();
    }
    public void RestartLevel()=>Load(gameObject.scene.name);
    public void FinishMission()=>Load(AstryxSceneFlow.MenuScene);
    void Load(string destination)
    {
        if(loading||!Application.CanStreamedLevelBeLoaded(destination))return;
        loading=true;player.enabled=false;SceneManager.LoadSceneAsync(destination);
    }
    void Refresh()
    {
        filterButtons[0].GetComponentInChildren<TMP_Text>().text="BAND A / "+(bandA?"ON":"OFF");
        filterButtons[1].GetComponentInChildren<TMP_Text>().text="BAND B / "+(bandB?"ON":"OFF");
        filterButtons[2].GetComponentInChildren<TMP_Text>().text="BAND C / "+(bandC?"ON":"OFF");
        foreach(var button in filterButtons)button.interactable=!CrystalCollected&&!fate.EquipmentFailed&&fate.Oxygen>0;
        interference[0].enabled=!bandA;interference[1].enabled=bandB;interference[2].enabled=!bandC;
        if(!CrystalCollected)crystalObject.SetActive(SignalClear);
        collectButton.interactable=SignalClear&&!CrystalCollected&&fate.SpinUsed&&!fate.EquipmentFailed;
        filterStatus.text=CrystalCollected?"Crystal stored in your inventory. Use it at Station 2.":fate.HintActive?"HINT: A ON, B OFF, C ON.":SignalClear?"Clear signal found. Collect the Crystal.":"Keep the star. Remove the rings, waves, and diamond.";
        installButton.interactable=CrystalCollected&&!CrystalInstalled&&!fate.EquipmentFailed;
        frequencyDial.interactable=CrystalInstalled&&!Complete&&!fate.EquipmentFailed;
        transmitButton.interactable=Aligned&&!Complete&&!fate.EquipmentFailed;
        frequencyLabel.text=$"YOUR SIGNAL {frequencyDial.value:0} MHz / CRYSTAL 64 MHz";
        beaconStatus.text=!CrystalInstalled?"Insert the Crystal from your inventory.":fate.EquipmentFailed?"Equipment failure: wait for the station to recover.":Aligned?"Signals aligned. Ready to transmit.":"Match the amber signal to the mint signal.";
        for(int i=0;i<targetSignal.Length;i++)
        {
            float x=-360+i*(720f/(targetSignal.Length-1));float phase=i*.25f;
            targetSignal[i].anchoredPosition=new Vector2(x,Mathf.Sin(phase)*45);
            currentSignal[i].anchoredPosition=new Vector2(x,Mathf.Sin(phase+(frequencyDial.value-64)*.08f)*45);
        }
    }
}
