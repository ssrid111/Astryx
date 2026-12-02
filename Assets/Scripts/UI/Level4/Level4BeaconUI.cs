using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class Level4BeaconUI : MonoBehaviour
{
    public const string CrystalItem = "Frequency Crystal";
    [SerializeField] PlayerMovement player;
    [SerializeField] InventorySystem inventory;
    [SerializeField] Transform decoderStation, beaconStation, exit;
    [SerializeField] SpriteRenderer exitRenderer;
    [SerializeField] Sprite openDoor, crystalIcon;
    [SerializeField] GameObject roomHud, brief, decoder, beacon, inventoryPopup, pause, complete, restartConfirm;
    [SerializeField] TMP_Text objective, roomNotice, filterStatus, beaconStatus, frequencyLabel, inventoryHeading;
    [SerializeField] Button beginButton, decoderButton, beaconButton, inventoryButton, pauseButton;
    [SerializeField] Button decoderClose, beaconClose, inventoryClose, resumeButton, restartButton, menuButton;
    [SerializeField] Button collectButton, installButton, transmitButton, doneRoomButton, doneMenuButton;
    [SerializeField] Button confirmRestartButton, cancelRestartButton;
    [SerializeField] Button[] filterButtons;
    [SerializeField] TMP_Text[] filterLabels, slotLabels;
    [SerializeField] Image[] noiseLayers, slotIcons;
    [SerializeField] Slider frequency;
    [SerializeField] RectTransform[] targetWave, currentWave;
    [SerializeField] AudioSource effects;
    [SerializeField] AudioClip pickupClip, correctClip, successClip, wrongClip, doorClip, completeClip;
    DistressBeaconPuzzle puzzle;
    GameObject currentPopup, inventoryReturn;
    bool started, loading;
    float noticeUntil;
    public DistressBeaconPuzzle Puzzle => puzzle;
    public bool CanExplore => started && currentPopup == null && !loading;

    void Awake()
    {
        puzzle = new DistressBeaconPuzzle(); inventory.EnsureSlots();
        Bind(beginButton, Begin); Bind(decoderButton, OpenDecoder); Bind(beaconButton, OpenBeacon);
        Bind(inventoryButton, OpenInventory); Bind(pauseButton, OpenPause);
        Bind(decoderClose, ClosePopup); Bind(beaconClose, ClosePopup); Bind(inventoryClose, CloseInventory);
        Bind(resumeButton, ClosePopup); Bind(restartButton, () => Show(restartConfirm));
        Bind(menuButton, ReturnToMenu); Bind(doneRoomButton, ClosePopup); Bind(doneMenuButton, ReturnToMenu);
        Bind(confirmRestartButton, RestartLevel); Bind(cancelRestartButton, OpenPause);
        Bind(collectButton, CollectCrystal); Bind(installButton, InstallCrystal); Bind(transmitButton, Transmit);
        for (int i=0;i<filterButtons.Length;i++) { int index=i; Bind(filterButtons[i],()=>ToggleFilter(index)); }
        frequency.onValueChanged.AddListener(value => Tune(Mathf.RoundToInt(value)));
        frequency.SetValueWithoutNotify(puzzle.Frequency);
        Show(brief); Refresh();
    }
    static void Bind(Button button, UnityEngine.Events.UnityAction action)
    { button.onClick = new Button.ButtonClickedEvent(); button.onClick.AddListener(action); }
    void Update()
    {
        if (!started || loading) return;
        var keyboard=Application.isFocused ? Keyboard.current : null;
        if (keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            if(currentPopup==inventoryPopup) CloseInventory();
            else if(currentPopup==restartConfirm) OpenPause();
            else if(currentPopup!=null) ClosePopup(); else OpenPause();
        }
        if(keyboard?.iKey.wasPressedThisFrame == true && currentPopup!=brief && currentPopup!=complete)
        { if(currentPopup==inventoryPopup)CloseInventory(); else if(currentPopup!=pause&&currentPopup!=restartConfirm)OpenInventory(); }
        if(CanExplore && keyboard?.eKey.wasPressedThisFrame == true)
        {
            if(Near(decoderStation))OpenDecoder();
            else if(Near(beaconStation))OpenBeacon();
            else if(Near(exit)) { if(puzzle.Transmitted)ReturnToMenu();else Notice("Send the distress call to unlock the exit."); }
        }
        if(Time.unscaledTime>=noticeUntil)
            roomNotice.text=Near(decoderStation)?"E / Signal filters":Near(beaconStation)?"E / Distress beacon":
                Near(exit)&&puzzle.Transmitted?"E / Leave the room":"WASD / Move     E / Interact     I / Inventory";
    }
    bool Near(Transform station)=>station!=null&&((Vector2)(player.transform.position-station.position)).sqrMagnitude<=2.25f;
    public void Begin(){started=true;Show(null);Refresh();}
    public void OpenDecoder(){if(started&&!loading){Show(decoder);Refresh();}}
    public void OpenBeacon(){if(started&&!loading){Show(beacon);Refresh();}}
    public void OpenPause(){if(started&&!loading)Show(pause);}
    public void ClosePopup(){if(!loading){Show(null);Refresh();}}
    public void OpenInventory()
    {
        if(!started||loading)return;
        inventoryReturn=currentPopup; Show(inventoryPopup); Refresh();
    }
    public void CloseInventory(){Show(inventoryReturn);inventoryReturn=null;Refresh();}
    public void ToggleFilter(int index)
    {
        if(currentPopup!=decoder||loading||!puzzle.ToggleFilter(index))return;
        Play(correctClip);Refresh();
    }
    public void CollectCrystal()
    {
        if(currentPopup!=decoder||loading||!puzzle.SignalClear||puzzle.CrystalCollected)return;
        if(!inventory.AddItem(CrystalItem)){filterStatus.text="Inventory full. Free a slot before collecting the crystal.";Play(wrongClip);return;}
        puzzle.CollectCrystal();Play(pickupClip);Refresh();
        filterStatus.text="Frequency Crystal collected. Take it to the distress beacon.";
    }
    public void InstallCrystal()
    {
        if(currentPopup!=beacon||loading||puzzle.CrystalInstalled)return;
        if(!puzzle.CrystalCollected||!inventory.UseItem(CrystalItem))
        {beaconStatus.text="Frequency Crystal required. Isolate the star signal at Station 1 first.";Play(wrongClip);return;}
        puzzle.InstallCrystal();Play(pickupClip);Refresh();
    }
    public void Tune(int value)
    { if(currentPopup==beacon&&!loading&&puzzle.Tune(value))Refresh(); }
    public void Transmit()
    {
        if(currentPopup!=beacon||loading||!puzzle.Transmit())
        {if(currentPopup==beacon){beaconStatus.text="Align the two waves before transmitting.";Play(wrongClip);}return;}
        if(exitRenderer!=null)exitRenderer.sprite=openDoor;
        Play(successClip);Play(doorClip);Play(completeClip);Refresh();Show(complete);
    }
    public void RestartLevel()=>Load(AstryxSceneFlow.LevelFour);
    public void ReturnToMenu()=>Load(AstryxSceneFlow.MenuScene);
    void Load(string scene)
    {
        if(loading)return;
        if(!Application.CanStreamedLevelBeLoaded(scene)){Notice("That scene is unavailable in the scene list.");return;}
        loading=true;player.enabled=false;
        if(!AstryxSceneFlow.Load(scene)){loading=false;Notice("Could not open that scene. Please try again.");}
    }
    void Show(GameObject popup)
    {
        currentPopup=popup;
        foreach(var page in new[]{brief,decoder,beacon,inventoryPopup,pause,complete,restartConfirm})page.SetActive(page==popup);
        roomHud.SetActive(started&&popup==null);player.enabled=CanExplore;
        var focus=(popup??roomHud).GetComponentInChildren<Button>();if(focus!=null)focus.Select();
    }
    void Refresh()
    {
        objective.text=puzzle.Transmitted?"DISTRESS CALL SENT / EXIT OPEN":puzzle.CrystalInstalled?"02 / Align the waves and transmit":
            puzzle.CrystalCollected?"02 / Install the crystal at the beacon":"01 / Isolate the star signal and collect the crystal";
        for(int i=0;i<3;i++)
        {filterLabels[i].text=$"BAND {(char)('A'+i)} / {(puzzle.FilterAt(i)?"ON":"OFF")}";filterButtons[i].interactable=!puzzle.CrystalCollected;}
        noiseLayers[0].enabled=!puzzle.FilterAt(0);noiseLayers[1].enabled=puzzle.FilterAt(1);noiseLayers[2].enabled=!puzzle.FilterAt(2);
        filterStatus.text=puzzle.CrystalCollected?"Crystal collected. Station 2 is ready.":puzzle.SignalClear?"Clear distress signal found. Collect the Frequency Crystal.":"Keep the five-point star. Remove rings, waves, and diamonds.";
        collectButton.interactable=puzzle.SignalClear&&!puzzle.CrystalCollected;
        installButton.interactable=!puzzle.CrystalInstalled&&puzzle.CrystalCollected;
        installButton.GetComponentInChildren<TMP_Text>().text=puzzle.CrystalInstalled?"CRYSTAL INSTALLED":"INSERT FREQUENCY CRYSTAL";
        frequency.interactable=puzzle.CrystalInstalled&&!puzzle.Transmitted;transmitButton.interactable=puzzle.Aligned&&!puzzle.Transmitted;
        frequencyLabel.text=$"YOUR SIGNAL  {puzzle.Frequency} MHz     /     CRYSTAL  {DistressBeaconPuzzle.TargetFrequency} MHz";
        beaconStatus.text=puzzle.Transmitted?"Distress signal transmitted. The exit is open.":!puzzle.CrystalInstalled?
            "Insert the Frequency Crystal from your inventory to activate the dial.":puzzle.Aligned?"Waves aligned. Ready to transmit.":"Move the dial until the amber wave matches the mint wave.";
        for(int i=0;i<targetWave.Length;i++)
        {
            float x=-390+i*(780f/(targetWave.Length-1));float phase=i*.25f;
            targetWave[i].anchoredPosition=new Vector2(x,Mathf.Sin(phase)*52);
            currentWave[i].anchoredPosition=new Vector2(x,Mathf.Sin(phase+(puzzle.Frequency-DistressBeaconPuzzle.TargetFrequency)*.08f)*52);
        }
        int used=0;
        for(int i=0;i<slotLabels.Length;i++)
        {
            bool exists=i<inventory.SlotCount;slotLabels[i].transform.parent.gameObject.SetActive(exists);if(!exists)continue;
            var slot=inventory.Slots[i];if(!slot.IsEmpty)used++;
            slotLabels[i].text=slot.IsEmpty?"Empty":slot.itemName;
            if(slot.isLocked)slotLabels[i].text+=" / LOCKED";
            slotIcons[i].enabled=!slot.IsEmpty;slotIcons[i].sprite=crystalIcon;
        }
        inventoryHeading.text=$"INVENTORY / {used} OF {inventory.SlotCount} SLOTS";
    }
    void Notice(string text){roomNotice.text=text;noticeUntil=Time.unscaledTime+3;}
    void Play(AudioClip clip){if(effects!=null&&clip!=null)effects.PlayOneShot(clip,.5f);}
}
