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
    [SerializeField] GameObject decoderPopup,beaconPopup,crystalObject,installedCrystalVisual;
    [SerializeField] TMP_Text decoderLabel,beaconLabel;
    [Header("Prefab-style puzzle panels")]
    [SerializeField] TMP_Text objective,filterStatus,beaconStatus,frequencyLabel;
    [SerializeField] Button[] filterButtons;
    [SerializeField] Image[] interference;
    [SerializeField] Button collectButton,installButton,transmitButton;
    [SerializeField] Slider frequencyDial;
    [SerializeField] RectTransform[] targetSignal,currentSignal;
    [Header("Scene audio")]
    [SerializeField] AudioSource puzzleAudio, stationAudio;
    [SerializeField] AudioClip analyzerLoop, radioLoop, clearClip, collectClip, installClip, alignedClip, transmitClip;
    bool wasClear, wasAligned;
    float nextClearSound, nextAlignedSound;
    bool bandA,bandB,bandC,loading;
    Collider2D pilotCollider, decoderFootprint, beaconFootprint;
    string filterFeedback, beaconFeedback;
    public bool SignalClear=>bandA&&!bandB&&bandC;
    public bool CrystalCollected {get;private set;}
    public bool CrystalInstalled {get;private set;}
    public bool Complete {get;private set;}
    public bool CanExplore=>!roomUI.IsMenuOpen&&!loading&&!exitDoor.IsDemoCompleted&&fate.Oxygen>0;
    public bool Aligned=>CrystalInstalled&&Mathf.Abs(frequencyDial.value-64)<=2;

    void Start()
    {
        pilotCollider = player.GetComponent<Collider2D>();
        decoderFootprint = decoderStation.GetComponent<Collider2D>();
        beaconFootprint = beaconStation.GetComponent<Collider2D>();
        Refresh();
    }
    void Update()
    {
        if (Application.isFocused && Keyboard.current?.eKey.wasPressedThisFrame == true)
            InteractNearby();
    }
    void InteractNearby()
    {
        if (!CanExplore || Complete) return;
        if (crystalObject.activeSelf && NearCrystal()) CollectCrystal();
        else if (NearStation(decoderStation, decoderFootprint)) OpenDecoder();
        else if (NearStation(beaconStation, beaconFootprint)) OpenBeacon();
    }
    void LateUpdate()
    {
        player.enabled=CanExplore;
        foreach(var pickup in pickups)if(pickup!=null)pickup.enabled=CanExplore&&!Complete;
        objective.text=exitDoor.IsDemoCompleted?"Mission complete":Complete?"Distress call sent. Walk to the open exit.":!fate.SpinUsed?"Spin Fate Roulette before using the stations.":
            CrystalInstalled?"Tune Station 2 and transmit.":CrystalCollected?"Take the Crystal to Station 2.":
            SignalClear?filterFeedback??"Collect the Crystal at Station 1.":"Use Station 1 to isolate the star signal.";
        if (decoderLabel != null)
            RefreshStationLabel(decoderLabel, "01 / SIGNAL ANALYZER", decoderStation, decoderFootprint);
        if (beaconLabel != null)
            RefreshStationLabel(beaconLabel, "02 / DISTRESS BEACON", beaconStation, beaconFootprint);
        UpdateStationAudio();
        Refresh();
    }
    void Play(AudioClip clip, float gain = .5f)
    {
        if (puzzleAudio != null && clip != null) puzzleAudio.PlayOneShot(clip, gain);
    }
    void UpdateStationAudio()
    {
        if (stationAudio == null) return;
        AudioClip desired = Complete || fate.EquipmentFailed || fate.Oxygen <= 0f ? null
            : decoderPopup.activeInHierarchy ? analyzerLoop : beaconPopup.activeInHierarchy ? radioLoop : null;
        if (stationAudio.clip != desired)
        {
            stationAudio.Stop();
            stationAudio.clip = desired;
        }
        if (desired != null && !stationAudio.isPlaying) stationAudio.Play();
        else if (desired == null && stationAudio.isPlaying) stationAudio.Stop();
    }
    void OnDisable()
    {
        if (stationAudio != null) stationAudio.Stop();
        if (puzzleAudio != null) puzzleAudio.Stop();
    }
    bool NearCrystal()
    {
        float reach = decoderFootprint != null ? 0.95f : 1.5f;
        return ((Vector2)(player.transform.position - crystalObject.transform.position)).sqrMagnitude <= reach * reach;
    }
    bool NearStation(Transform station, Collider2D footprint)
    {
        if (footprint == null || pilotCollider == null)
            return ((Vector2)(player.transform.position - station.position)).sqrMagnitude <= 2.25f;
        ColliderDistance2D gap = footprint.Distance(pilotCollider);
        return gap.isValid && gap.distance <= 0.32f;
    }
    void RefreshStationLabel(TMP_Text label, string title, Transform station, Collider2D footprint)
    {
        string text = title;
        if (CanExplore && !Complete && NearStation(station, footprint))
            text += fate.EquipmentFailed ? " / OFFLINE" : " / E";
        if (label.text != text) label.text = text;
    }
    public void BeginMission()
    {
        if (!fate.SpinUsed) roomUI.OpenRoulette();
        else roomUI.CloseMenu();
    }
    bool StationAvailable()
    {
        if(loading||Complete||fate.Oxygen<=0)return false;
        if(!fate.SpinUsed){roomUI.OpenRoulette();return false;}
        return !fate.EquipmentFailed;
    }
    public void OpenDecoder(){if(StationAvailable()){filterFeedback=null;roomUI.OpenExternalMenu(decoderPopup);}}
    public void OpenBeacon(){if(StationAvailable()){beaconFeedback=null;roomUI.OpenExternalMenu(beaconPopup);}}
    public void CloseStation()=>roomUI.CloseMenu();
    public void ToggleBandA(){if(CanAdjust()){bandA=!bandA;filterFeedback=null;Refresh();}}
    public void ToggleBandB(){if(CanAdjust()){bandB=!bandB;filterFeedback=null;Refresh();}}
    public void ToggleBandC(){if(CanAdjust()){bandC=!bandC;filterFeedback=null;Refresh();}}
    bool CanAdjust()=>decoderPopup.activeInHierarchy&&!CrystalCollected&&!fate.EquipmentFailed&&fate.Oxygen>0;
    public void CollectCrystal()
    {
        if(!SignalClear||CrystalCollected||!fate.SpinUsed||fate.EquipmentFailed||fate.Oxygen<=0||loading)return;
        if(!decoderPopup.activeInHierarchy&&!NearCrystal())return;
        if(!inventory.AddItem(CrystalItem)){filterFeedback="Inventory full. Free a slot.";Refresh();return;}
        Play(collectClip);filterFeedback=null;CrystalCollected=true;crystalObject.SetActive(false);Refresh();
    }
    public void InstallCrystal()
    {
        if(!beaconPopup.activeInHierarchy||!CrystalCollected||CrystalInstalled||fate.EquipmentFailed||fate.Oxygen<=0||loading)return;
        if(!inventory.UseItem(CrystalItem)){beaconFeedback="The Crystal is missing or its inventory slot is locked.";Refresh();return;}
        Play(installClip);beaconFeedback=null;CrystalInstalled=true;Refresh();
    }
    public void Tune(float value){Refresh();}
    public void Transmit()
    {
        if(!beaconPopup.activeInHierarchy||!Aligned||Complete||fate.EquipmentFailed||fate.Oxygen<=0||loading)return;
        Play(transmitClip);Complete=true;fate.ClearEffects();roomUI.CloseMenu();
        completionPanel.RestoreState(true);exitDoor.Open();Refresh();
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
        if (SignalClear && !wasClear && !CrystalCollected && Time.unscaledTime >= nextClearSound)
        {
            Play(clearClip, .35f);
            nextClearSound = Time.unscaledTime + (clearClip != null ? clearClip.length : .5f);
        }
        if (Aligned && !wasAligned && !Complete && Time.unscaledTime >= nextAlignedSound)
        {
            Play(alignedClip, .3f);
            nextAlignedSound = Time.unscaledTime + (alignedClip != null ? alignedClip.length : .5f);
        }
        wasClear = SignalClear;
        wasAligned = Aligned;
        filterButtons[0].GetComponentInChildren<TMP_Text>().text="BAND A / "+(bandA?"ON":"OFF");
        filterButtons[1].GetComponentInChildren<TMP_Text>().text="BAND B / "+(bandB?"ON":"OFF");
        filterButtons[2].GetComponentInChildren<TMP_Text>().text="BAND C / "+(bandC?"ON":"OFF");
        foreach(var button in filterButtons)button.interactable=!CrystalCollected&&!fate.EquipmentFailed&&fate.Oxygen>0;
        interference[0].enabled=!bandA;interference[1].enabled=bandB;interference[2].enabled=!bandC;
        bool crystalVisible = SignalClear && !CrystalCollected;
        if (crystalObject.activeSelf != crystalVisible) crystalObject.SetActive(crystalVisible);
        if (installedCrystalVisual != null && installedCrystalVisual.activeSelf != CrystalInstalled)
            installedCrystalVisual.SetActive(CrystalInstalled);
        collectButton.interactable=SignalClear&&!CrystalCollected&&fate.SpinUsed&&!fate.EquipmentFailed;
        filterStatus.text=filterFeedback??(CrystalCollected?"Crystal stored in your inventory. Use it at Station 2.":SignalClear?"Clear signal found. Collect the Crystal.":fate.HintActive?"HINT: A ON, B OFF, C ON.":"Keep the star. Remove the rings, waves, and diamond.");
        installButton.interactable=CrystalCollected&&!CrystalInstalled&&!fate.EquipmentFailed;
        frequencyDial.interactable=CrystalInstalled&&!Complete&&!fate.EquipmentFailed;
        transmitButton.interactable=Aligned&&!Complete&&!fate.EquipmentFailed;
        frequencyLabel.text=$"YOUR SIGNAL {frequencyDial.value:0} MHz / CRYSTAL 64 MHz";
        beaconStatus.text=beaconFeedback??(fate.EquipmentFailed?"Equipment failure: wait for the station to recover.":!CrystalInstalled?"Insert the Crystal from your inventory.":Aligned?"Signals aligned. Ready to transmit.":"Match the amber signal to the mint signal.");
        for(int i=0;i<targetSignal.Length;i++)
        {
            float x=-360+i*(720f/(targetSignal.Length-1));float phase=i*.25f;
            targetSignal[i].anchoredPosition=new Vector2(x,Mathf.Sin(phase)*45);
            currentSignal[i].anchoredPosition=new Vector2(x,Mathf.Sin(phase+(frequencyDial.value-64)*.08f)*45);
        }
    }
}
