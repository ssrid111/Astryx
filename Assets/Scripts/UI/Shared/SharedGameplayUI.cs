using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>One Toolkit presentation for Levels 1–3. Existing controllers retain all gameplay rules.</summary>
[DefaultExecutionOrder(2000),RequireComponent(typeof(UIDocument))]
public sealed class SharedGameplayUI : MonoBehaviour
{
    AstryxUI original,threatReporter;
    SwethaLevel2UI patterns;
    VisualTreeAsset layout;
    VisualElement root;
    InventoryTiles grid,quick;
    BlobThreatUI warning;
    string screen,overrideScreen;
    int selected=-1,lastBackFrame=-1;
    bool loading;
    PlayerMovement movement;
    readonly List<Behaviour> worldInteractions=new List<Behaviour>();
    float nextRefresh;
    string itemNotice;
    readonly Button[] cardButtons=new Button[12];
    readonly VisualElement[] cardImages=new VisualElement[12];
    readonly Label[] cardLabels=new Label[12];
    public VisualElement Root=>root;
    public string CurrentScreen=>screen;
    public int Chapter=>patterns!=null?2:gameObject.scene.name==AstryxSceneFlow.LevelThree?3:1;
    InventorySystem Inventory=>patterns!=null?patterns.PresentationInventory:original.PresentationInventory;
    FateEffectController Fate=>patterns!=null?patterns.PresentationFate:original.PresentationFate;
    PlayerInventory Cable=>original!=null?original.PresentationCable:null;
    public void Configure(AstryxUI original,SwethaLevel2UI patterns,VisualTreeAsset layout)
    {this.original=original;this.patterns=patterns;this.layout=layout;}
    void OnEnable()
    {
        if(layout==null||Inventory==null||Fate==null){Debug.LogError("Shared gameplay UI bindings are missing.",this);enabled=false;return;}
        if(original!=null)original.UsesToolkit=true;if(patterns!=null)patterns.UsesToolkit=true;
        movement=patterns!=null?patterns.PresentationPlayer:original.PresentationCable.GetComponent<PlayerMovement>();
        foreach(var sceneRoot in gameObject.scene.GetRootGameObjects())foreach(var script in sceneRoot.GetComponentsInChildren<MonoBehaviour>(true))
            if(script.enabled&&(script is RepairPanel||script is RepairCablePickup||script is OxygenCanister||script is ExitDoor||script is WallButton))worldInteractions.Add(script);
        root=GetComponent<UIDocument>().rootVisualElement.Q("stage");root.Clear();root.AddToClassList("live-world");root.AddToClassList("backend-connected");root.AddToClassList("shared-gameplay");
        layout.CloneTree(root);root[0].style.flexGrow=1;root.focusable=true;
        grid=new InventoryTiles(root.Q("inventory-grid"),false,SelectItem);
        quick=new InventoryTiles(root.Q("quick-inventory"),true,index=>{selected=index;OpenInventory();});
        Bind("begin",Begin);Bind("inventory-open",OpenInventory);Bind("inventory-close",ClosePopup);Bind("pause-open",Pause);Bind("resume",ClosePopup);
        Bind("restart",AskRestart);Bind("cancel-restart",()=>{overrideScreen=null;Sync();});Bind("confirm-restart",RestartLevel);
        Bind("menu",ReturnToMenu);Bind("done-menu",ReturnToMenu);Bind("failure-menu",ReturnToMenu);Bind("retry",AskRestart);
        Bind("failure-pause",Pause);Bind("done-room",ClosePopup);Bind("continue",Continue);Bind("mission-next",Continue);Bind("save",()=>{original?.Save();Sync();});Bind("load",()=>{original?.Load();Sync();});
        Bind("fate-open",OpenFate);Bind("spin",Spin);Bind("roulette-close",ClosePopup);Bind("use-item",UseItem);
        Bind("puzzle-close",ClosePopup);Bind("puzzle-inventory",OpenInventory);Bind("puzzle-pause",Pause);
        for(int i=0;i<12;i++)
        {
            int index=i;var button=new Button(()=>{if(screen=="puzzle"&&patterns!=null&&!patterns.Game.IsMatched(index)){patterns.ChooseCard(index);Sync();if(screen=="puzzle"){var next=root.Q("pattern-grid").Query<Button>().ToList().Find(b=>b.enabledInHierarchy&&b!=cardButtons[index]);(next??root.Q<Button>("puzzle-close")).Focus();}}});button.name="card-"+i;button.AddToClassList("pattern-card");
            var art=new VisualElement();art.AddToClassList("card-art");var label=new Label("?");button.Add(art);button.Add(label);root.Q("pattern-grid").Add(button);
            cardButtons[i]=button;cardImages[i]=art;cardLabels[i]=label;
        }
        threatReporter=original;
        if(threatReporter==null)foreach(var sceneRoot in gameObject.scene.GetRootGameObjects())
        {threatReporter=sceneRoot.GetComponentInChildren<AstryxUI>(true);if(threatReporter!=null)break;}
        warning=GetComponent<BlobThreatUI>();if(warning==null)warning=gameObject.AddComponent<BlobThreatUI>();warning.Bind(root);
        root.RegisterCallback<KeyDownEvent>(OnKey);root.RegisterCallback<NavigationCancelEvent>(OnCancel);Sync();root.schedule.Execute(FocusFirst);
    }
    void OnDisable()
    {
        if(root!=null){root.UnregisterCallback<KeyDownEvent>(OnKey);root.UnregisterCallback<NavigationCancelEvent>(OnCancel);}
        if(original!=null)original.UsesToolkit=false;if(patterns!=null)patterns.UsesToolkit=false;
    }
    void Bind(string name,Action action)=>root.Q<Button>(name).clicked+=action;
    void Label(string name,string text)=>root.Q<Label>(name).text=text??"";
    public void Begin(){if(screen!="brief")return;if(patterns!=null)patterns.Begin();else original.CloseMenu();Sync();}
    public void OpenInventory()
    {
        if(loading||screen=="brief"||screen=="failure"||screen=="complete")return;
        itemNotice=null;if(patterns!=null)patterns.OpenPresentationInventory();else original.OpenPresentationInventory();Sync();
    }
    public void Pause(){if(loading)return;if(patterns!=null)patterns.OpenPause();else original.OpenPause();Sync();}
    public void ClosePopup()
    {
        overrideScreen=null;
        if(patterns!=null)
        {if(screen=="inventory")patterns.ClosePresentationInventory();else if(screen=="puzzle"||screen=="complete")patterns.ClosePuzzle();else patterns.Resume();}
        else original.CloseMenu();Sync();
    }
    public void OpenFate(){if(screen!=null||loading)return;if(patterns!=null)patterns.PresentationOpenRoulette();else original.OpenRoulette();Sync();}
    public void Spin(){if(screen!="roulette"||loading)return;if(patterns!=null)patterns.PresentationSpin();else original.Spin();Sync();root.Q<Button>("roulette-close").Focus();}
    public void SelectItem(int index){selected=index;itemNotice=null;Sync();root.Q<Button>(root.Q<Button>("use-item").enabledInHierarchy?"use-item":"inventory-close").Focus();}
    public void UseItem()
    {
        if(screen!="inventory"||loading)return;
        var entries=GameplayInventoryEntry.Read(Inventory,Cable);if(selected<0||selected>=entries.Count)return;var entry=entries[selected];
        if(entry.BackendIndex<0||entry.Empty||entry.Locked||!Fate.IsOxygenCanister(entry.Name))return;
        itemNotice=Fate.TryUseOxygenCanister(entry.BackendIndex)?"Oxygen restored. The canister was used.":Fate.Oxygen>=100?"Oxygen is already full. The canister stays in your inventory.":"This canister is unavailable.";Sync();root.Q<Button>("inventory-close").Focus();
    }
    public void AskRestart(){Pause();overrideScreen="confirm";Sync();}
    public void RestartLevel()=>Load(gameObject.scene.name);
    public void ReturnToMenu()=>Load(AstryxSceneFlow.MenuScene);
    public void Continue()
    {
        if(!(patterns!=null?patterns.Game.Complete:original.PresentationComplete))return;
        Load(Chapter==1?AstryxSceneFlow.LevelTwo:Chapter==2?AstryxSceneFlow.LevelThree:AstryxSceneFlow.LevelFour);
    }
    void Load(string destination)
    {
        if(loading)return;if(!Application.CanStreamedLevelBeLoaded(destination)){Label("save-status","Scene unavailable. Please check the scene list.");return;}
        loading=true;AstryxSceneFlow.Load(destination);
    }
    void OnKey(KeyDownEvent e)
    {
        if(e.keyCode==KeyCode.Escape){Back();e.StopPropagation();return;}
        if(e.keyCode==KeyCode.I&&(screen==null||screen=="puzzle"||screen=="inventory"))
        {if(screen=="inventory")ClosePopup();else OpenInventory();e.StopPropagation();return;}
        int number=e.keyCode>=KeyCode.Alpha1&&e.keyCode<=KeyCode.Alpha6?e.keyCode-KeyCode.Alpha1:
            e.keyCode>=KeyCode.Keypad1&&e.keyCode<=KeyCode.Keypad6?e.keyCode-KeyCode.Keypad1:-1;
        if(number>=0&&screen==null){selected=number;OpenInventory();e.StopPropagation();}
    }
    void OnCancel(NavigationCancelEvent e){Back();e.StopPropagation();}
    void Back()
    {
        if(loading||screen=="brief"||screen=="failure"||lastBackFrame==Time.frameCount)return;lastBackFrame=Time.frameCount;
        if(screen==null)Pause();else if(screen=="confirm"){overrideScreen=null;Sync();}else ClosePopup();
    }
    void LateUpdate(){if(root!=null&&Time.unscaledTime>=nextRefresh){nextRefresh=Time.unscaledTime+.1f;Sync();}}
    public void RefreshPresentation()=>Sync();
    void Sync()
    {
        if(root==null)return;
        string next=overrideScreen??(patterns!=null?patterns.PresentationScreen:original.PresentationScreen);
        bool changed=screen!=next;screen=next;
        foreach(string page in new[]{"brief","inventory","pause","confirm","roulette","puzzle","complete","failure"})root.Q(page).EnableInClassList("hidden",page!=screen);
        root.Q("shared-hud").EnableInClassList("hidden",screen!=null);
        if(movement!=null)movement.enabled=screen==null&&!loading;
        foreach(var interaction in worldInteractions)if(interaction!=null)interaction.enabled=screen==null&&!loading;
        bool completed=patterns!=null?patterns.Game.Complete:original.PresentationComplete;
        root.Q("mission-next").EnableInClassList("hidden",!completed);root.Q<Button>("mission-next").text=$"CONTINUE TO LEVEL {Chapter+1}";
        root.Q("fate-open").EnableInClassList("hidden",completed);
        string chapter=$"LEVEL {Chapter:00} / "+(Chapter==1?"RESTORE THE POWER":Chapter==2?"PATTERN TERMINAL":"THE WALL RIDDLE");
        Label("chapter-title",chapter);Label("brief-chapter",chapter);Label("pause-chapter",chapter);Label("complete-chapter",chapter);
        Label("brief-title",Chapter==1?"Restore the Power":Chapter==2?"Match the Patterns":"Solve the Wall Riddle");
        Label("brief-description",Chapter==1?"Explore the ship, collect the repair cable, fix the power panel, and reach the exit. Watch your oxygen and use collected canisters when needed.":
            Chapter==2?"Approach the pattern terminal and press E. Reveal two cards with the same pattern. Match all six pairs to restore the terminal, then continue to Level 3. Watch your oxygen.":
            "Read the terminal riddle and press the wall symbols in order. Wrong choices cost oxygen and shift the symbols. Open the hatch, collect the cable, repair the panel, and reach the exit.");
        Label("objective",patterns!=null?(patterns.Game.Complete?"Pattern terminal restored":$"Match all six pairs / {patterns.Game.Pairs} of 6"):original.PresentationObjective);
        Label("survival-title",$"OXYGEN {Mathf.RoundToInt(Fate.Oxygen)}%");Label("survival-detail",patterns!=null?patterns.PresentationOxygenState:original.PresentationOxygenState);root.Q("survival-fill").style.width=Length.Percent(Mathf.Clamp(Fate.Oxygen,0,100));
        Label("effect-detail",patterns!=null?patterns.PresentationModifier:original.PresentationModifier);
        Label("room-notice",patterns!=null?patterns.PresentationNotice??"WASD / Move    E / Pattern terminal    I / Inventory":"WASD / Move    E / Interact    I / Inventory");
        root.Q("vision-veil").style.opacity=screen==null?1-Fate.VisibilityMultiplier:0;
        var entries=GameplayInventoryEntry.Read(Inventory,Cable);grid.Refresh(entries,selected);quick.Refresh(entries);
        int used=0;foreach(var entry in entries)if(!entry.Empty)used++;Label("inventory-heading",$"EQUIPMENT / {used} OF {entries.Count} SLOTS");
        string detail="Select a slot to inspect its item.";bool canUse=false;
        if(selected>=0&&selected<entries.Count)
        {
            var entry=entries[selected];detail=entry.Empty?"This slot is empty.":entry.BackendIndex<0?"Repair cable: approach the damaged panel and press E to install it.":
                Fate.IsOxygenCanister(entry.Name)?$"Restores {Fate.OxygenCanisterRefill:0} oxygen points, up to 100%.":"This item is stored in your inventory.";
            if(entry.Locked)detail+=" This slot is locked.";
            canUse=!entry.Empty&&!entry.Locked&&entry.BackendIndex>=0&&Fate.IsOxygenCanister(entry.Name);
        }
        Label("inventory-detail",itemNotice??detail);root.Q<Button>("use-item").SetEnabled(canUse);
        root.Q("save-actions").EnableInClassList("hidden",original==null);Label("save-status",original!=null?original.PresentationSaveStatus:"This level keeps its progress for this session.");
        root.Q<Button>("load").SetEnabled(original!=null&&original.PresentationCanLoad);
        Label("result-type",Fate.SpinUsed?(patterns!=null?patterns.PresentationResultType:original.PresentationResultType):"ONE FREE SPIN");
        Label("result-title",Fate.SpinUsed?(patterns!=null?patterns.PresentationResultTitle:original.PresentationResultTitle):"Feeling lucky?");
        Label("result-detail",Fate.SpinUsed?(patterns!=null?patterns.PresentationResultDetail:original.PresentationResultDetail):"Spin to apply one helpful or harmful outcome.");root.Q<Button>("spin").SetEnabled(!Fate.SpinUsed);
        Label("complete-summary",patterns!=null?patterns.PresentationSummary:"Power restored. You reached the exit.");root.Q<Button>("continue").text=$"CONTINUE TO LEVEL {Chapter+1}";
        root.Q("failure-pause").EnableInClassList("hidden",original==null);
        Label("failure-detail",original!=null?original.PresentationFailure:"Restart the room or return to the main menu.");
        if(patterns!=null)
        {
            var game=patterns.Game;Label("puzzle-stats",$"PAIRS {game.Pairs}/6    MOVES {game.Moves}    TIME {Mathf.FloorToInt(game.Elapsed)/60:00}:{Mathf.FloorToInt(game.Elapsed)%60:00}");Label("puzzle-status",patterns.PresentationStatus);
            for(int i=0;i<12;i++)
            {bool up=game.IsFaceUp(i);cardButtons[i].EnableInClassList("face-up",up);cardButtons[i].EnableInClassList("matched",game.IsMatched(i));cardButtons[i].SetEnabled(!game.Paused&&!game.Resolving&&!game.Complete);cardButtons[i].focusable=!game.IsMatched(i);
                cardImages[i].style.display=up?DisplayStyle.Flex:DisplayStyle.None;if(up)cardImages[i].style.backgroundImage=new StyleBackground(patterns.PresentationPattern(i));cardLabels[i].EnableInClassList("question",!up);cardLabels[i].text=up?patterns.PresentationPatternName(i)+(game.IsMatched(i)?" / MATCH":""):"?";}
        }
        if(threatReporter!=null){warning.SetThreat(threatReporter.PresentationThreat,threatReporter.PresentationThreatDirection,threatReporter.PresentationShowDirection);warning.SetMenuOpen(screen!=null);}
        if(changed)FocusFirst();
    }
    void FocusFirst()
    {
        var container=root.Q(screen??"shared-hud");var button=container.Query<Button>().ToList().Find(b=>b.enabledInHierarchy&&b.resolvedStyle.display!=DisplayStyle.None);
        if(button!=null)button.Focus();else root.Focus();
    }
}
