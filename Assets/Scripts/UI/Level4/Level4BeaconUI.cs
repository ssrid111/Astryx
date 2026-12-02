using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public sealed class Level4BeaconUI : MonoBehaviour
{
    public const string CrystalItem="Frequency Crystal";
    [SerializeField] PlayerMovement player;
    [SerializeField] InventorySystem inventory;
    [SerializeField] Transform decoderStation,beaconStation,exit;
    [SerializeField] SpriteRenderer exitRenderer;
    [SerializeField] Sprite openDoor;
    [SerializeField] VisualTreeAsset levelLayout;
    DistressBeaconPuzzle puzzle;
    VisualElement root;
    BeaconWaveform waveform;
    string screen,inventoryReturn;
    bool started,loading;
    float noticeUntil;
    int lastBackFrame=-1, selectedInventory=-1;
    InventoryTiles inventoryTiles,quickTiles;
    public DistressBeaconPuzzle Puzzle=>puzzle;
    public bool CanExplore=>started&&screen==null&&!loading;
    public string CurrentScreen=>screen;
    public VisualElement Root=>root;
    void Awake(){puzzle=new DistressBeaconPuzzle();inventory.EnsureSlots();}
    void OnEnable()
    {
        var document=GetComponent<UIDocument>();
        root=document.rootVisualElement.Q("stage");
        if(root==null||levelLayout==null){Debug.LogError("Assign the shared Astryx UXML shell and Level 4 layout.",this);enabled=false;return;}
        // The shared shell owns the stylesheet. Remove demo screens and bind real Level 4 data.
        root.Clear();root.AddToClassList("live-world");root.AddToClassList("backend-connected");root.AddToClassList("level4");root.AddToClassList("shared-gameplay");
        levelLayout.CloneTree(root);root[0].style.flexGrow=1;root.focusable=true;
        root.Q("fate-open").AddToClassList("hidden");root.Q("decoder-open").RemoveFromClassList("hidden");root.Q("beacon-open").RemoveFromClassList("hidden");
        inventoryTiles=new InventoryTiles(root.Q("inventory-grid"),false,index=>{selectedInventory=index;Refresh();root.Q<Button>("inventory-close").Focus();});
        quickTiles=new InventoryTiles(root.Q("quick-inventory"),true,index=>{selectedInventory=index;OpenInventory();});
        waveform=new BeaconWaveform();root.Q("waveform").Add(waveform);
        Bind("mission-next",ReturnToMenu);Bind("begin",Begin);Bind("decoder-open",OpenDecoder);Bind("beacon-open",OpenBeacon);Bind("inventory-open",OpenInventory);Bind("pause-open",OpenPause);
        Bind("decoder-close",ClosePopup);Bind("beacon-close",ClosePopup);Bind("inventory-close",CloseInventory);Bind("resume",ClosePopup);
        Bind("restart",()=>Show("confirm"));Bind("menu",ReturnToMenu);Bind("done-room",ClosePopup);Bind("done-menu",ReturnToMenu);
        Bind("cancel-restart",OpenPause);Bind("confirm-restart",RestartLevel);Bind("collect",CollectCrystal);Bind("install",InstallCrystal);Bind("transmit",Transmit);
        for(int i=0;i<3;i++){int index=i;Bind("filter-"+i,()=>ToggleFilter(index));}
        root.Q<SliderInt>("frequency").RegisterValueChangedCallback(e=>Tune(e.newValue));
        root.RegisterCallback<KeyDownEvent>(OnKeyDown);root.RegisterCallback<NavigationCancelEvent>(OnCancel);
        Show(started?screen:"brief");Refresh();root.schedule.Execute(FocusFirst);
    }
    void OnDisable()
    {if(root==null)return;root.UnregisterCallback<KeyDownEvent>(OnKeyDown);root.UnregisterCallback<NavigationCancelEvent>(OnCancel);}
    void Bind(string name,System.Action action)=>root.Q<Button>(name).clicked+=action;
    void OnKeyDown(KeyDownEvent e)
    {
        if(e.keyCode==KeyCode.Escape){Back();e.StopPropagation();}
        else if(e.keyCode==KeyCode.I&&started&&screen!="complete"&&screen!="pause"&&screen!="confirm")
        {if(screen=="inventory")CloseInventory();else OpenInventory();e.StopPropagation();}
    }
    void OnCancel(NavigationCancelEvent e){Back();e.StopPropagation();}
    void Back()
    {
        if(!started||loading||lastBackFrame==Time.frameCount)return;lastBackFrame=Time.frameCount;
        if(screen=="inventory")CloseInventory();else if(screen=="confirm")OpenPause();else if(screen!=null)ClosePopup();else OpenPause();
    }
    void Update()
    {
        if(!started||loading)return;
        if(CanExplore&&Application.isFocused&&Keyboard.current?.eKey.wasPressedThisFrame==true)
        {
            if(Near(decoderStation))OpenDecoder();else if(Near(beaconStation))OpenBeacon();
            else if(Near(exit)){if(puzzle.Transmitted)ReturnToMenu();else Notice("Send the distress call to unlock the exit.");}
        }
        if(Time.unscaledTime>=noticeUntil)Label("room-notice",Near(decoderStation)?"E / Signal filters":Near(beaconStation)?"E / Distress beacon":
            Near(exit)&&puzzle.Transmitted?"E / Leave the room":"WASD / Move    E / Interact    I / Inventory");
    }
    bool Near(Transform station)=>station!=null&&((Vector2)(player.transform.position-station.position)).sqrMagnitude<=2.25f;
    public void Begin(){started=true;Show(null);Refresh();}
    public void OpenDecoder(){if(started&&!loading){Show("decoder");Refresh();}}
    public void OpenBeacon(){if(started&&!loading){Show("beacon");Refresh();}}
    public void OpenPause(){if(started&&!loading)Show("pause");}
    public void ClosePopup(){if(!loading){Show(null);Refresh();}}
    public void OpenInventory(){if(!started||loading)return;inventoryReturn=screen;Show("inventory");Refresh();}
    public void CloseInventory(){Show(inventoryReturn);inventoryReturn=null;Refresh();}
    public void ToggleFilter(int index){if(screen!="decoder"||loading||!puzzle.ToggleFilter(index))return;Refresh();}
    public void CollectCrystal()
    {
        if(screen!="decoder"||loading||!puzzle.SignalClear||puzzle.CrystalCollected)return;
        if(!inventory.AddItem(CrystalItem)){Label("filter-status","Inventory full. Free a slot before collecting the crystal.");return;}
        puzzle.CollectCrystal();Refresh();root.Q<Button>("decoder-close").Focus();
    }
    public void InstallCrystal()
    {
        if(screen!="beacon"||loading||puzzle.CrystalInstalled)return;
        if(!puzzle.CrystalCollected||!inventory.UseItem(CrystalItem))
        {Label("beacon-status","A usable Frequency Crystal is required. Solve Station 1 and check your inventory.");return;}
        puzzle.InstallCrystal();Refresh();root.Q<SliderInt>("frequency").Focus();
    }
    public void Tune(int value){if(screen=="beacon"&&!loading&&puzzle.Tune(value))Refresh();}
    public void Transmit()
    {
        if(screen!="beacon"||loading||!puzzle.Transmit())
        {if(screen=="beacon"){Label("beacon-status","Align the waves before transmitting.");}return;}
        if(exitRenderer!=null)exitRenderer.sprite=openDoor;
        Refresh();Show("complete");
    }
    public void RestartLevel()=>Load(AstryxSceneFlow.LevelFour);
    public void ReturnToMenu()=>Load(AstryxSceneFlow.MenuScene);
    void Load(string destination)
    {
        if(loading)return;
        if(!Application.CanStreamedLevelBeLoaded(destination)){Notice("That scene is unavailable in the scene list.");return;}
        loading=true;player.enabled=false;if(!AstryxSceneFlow.Load(destination)){loading=false;Notice("Could not open that scene. Please try again.");}
    }
    void Show(string page)
    {
        screen=page;
        foreach(string name in new[]{"brief","decoder","beacon","inventory","pause","complete","confirm"})root.Q(name).EnableInClassList("hidden",name!=page);
        root.Q("shared-hud").EnableInClassList("hidden",!started||page!=null);player.enabled=CanExplore;
        FocusFirst();
    }
    void FocusFirst()
    {
        var container=root.Q(screen??"shared-hud");
        var button=container.Query<Button>().ToList().Find(b=>b.enabledInHierarchy&&b.resolvedStyle.display!=DisplayStyle.None);
        if(button!=null)button.Focus();else root.Focus();
    }
    void Label(string name,string text)=>root.Q<Label>(name).text=text;
    void Refresh()
    {
        Label("objective",puzzle.Transmitted?"DISTRESS CALL SENT / EXIT OPEN":puzzle.CrystalInstalled?"02 / Align the waves and transmit":
            puzzle.CrystalCollected?"02 / Install the crystal at the beacon":"01 / Isolate the star signal and collect the crystal");
        for(int i=0;i<3;i++){var b=root.Q<Button>("filter-"+i);b.text=$"BAND {(char)('A'+i)} / {(puzzle.FilterAt(i)?"ON":"OFF")}";b.SetEnabled(!puzzle.CrystalCollected);}
        root.Q("noise-ring").EnableInClassList("hidden",puzzle.FilterAt(0));root.Q("noise-wave").EnableInClassList("hidden",!puzzle.FilterAt(1));root.Q("noise-diamond").EnableInClassList("hidden",puzzle.FilterAt(2));
        Label("filter-status",puzzle.CrystalCollected?"Crystal collected. Take it to Station 2.":puzzle.SignalClear?"Clear distress signal found. Collect the Frequency Crystal.":"Keep the star. Remove rings, waves, and diamonds.");
        root.Q<Button>("collect").SetEnabled(puzzle.SignalClear&&!puzzle.CrystalCollected);
        var install=root.Q<Button>("install");install.SetEnabled(!puzzle.CrystalInstalled&&puzzle.CrystalCollected);install.text=puzzle.CrystalInstalled?"CRYSTAL INSTALLED":"INSERT FREQUENCY CRYSTAL";
        var dial=root.Q<SliderInt>("frequency");dial.SetEnabled(puzzle.CrystalInstalled&&!puzzle.Transmitted);dial.SetValueWithoutNotify(puzzle.Frequency);
        root.Q<Button>("transmit").SetEnabled(puzzle.Aligned&&!puzzle.Transmitted);
        Label("frequency-label",$"YOUR SIGNAL {puzzle.Frequency} MHz / CRYSTAL {DistressBeaconPuzzle.TargetFrequency} MHz");waveform.SetFrequency(puzzle.Frequency);
        Label("beacon-status",puzzle.Transmitted?"Distress signal transmitted. The exit is open.":!puzzle.CrystalInstalled?"Insert the crystal from your inventory to activate the dial.":puzzle.Aligned?"Waves aligned. Ready to transmit.":"Move the dial until the dashed mint wave matches the purple wave.");
        var entries=GameplayInventoryEntry.Read(inventory);int used=0;foreach(var entry in entries)if(!entry.Empty)used++;
        inventoryTiles.Refresh(entries,selectedInventory);quickTiles.Refresh(entries);
        Label("inventory-heading",$"EQUIPMENT / {used} OF {entries.Count} SLOTS");
        Label("chapter-title","LEVEL 04 / DISTRESS BEACON");
        root.Q("mission-next").EnableInClassList("hidden",!puzzle.Transmitted);root.Q<Button>("mission-next").text="FINISH MISSION";
        Label("survival-title",puzzle.Transmitted?"BEACON / ONLINE":"BEACON / OFFLINE");
        Label("survival-detail","NO TIME LIMIT");root.Q("survival-track").AddToClassList("hidden");
        Label("effect-title","MISSION STATUS");Label("effect-detail",puzzle.Transmitted?"Distress call sent":puzzle.CrystalInstalled?"Crystal installed":puzzle.CrystalCollected?"Crystal in inventory":"Find the Frequency Crystal");
    }
    void Notice(string text){Label("room-notice",text);noticeUntil=Time.unscaledTime+3;}
}
