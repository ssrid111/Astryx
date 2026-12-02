using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class Level4Builder
{
    public const string ScenePath="Assets/Scenes/Level4.unity";
    static readonly Color Ink=new Color32(22,30,51,255), Mint=new Color32(145,229,198,255), White=new Color32(246,240,223,255), Amber=new Color32(255,210,118,255);
    static TMP_FontAsset font;
    static SerializedObject data;
    static Sprite surface;
    [MenuItem("Tools/Astryx/Level 4/Create Distress Beacon Room")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play Mode first.");
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null)throw new System.InvalidOperationException("Level4 already exists. Open the saved scene; no scene was replaced.");
        if(!AssetDatabase.CopyAsset("Assets/Scenes/Level1.unity",ScenePath))throw new System.IO.IOException("Could not clone the ship room.");
        var scene=EditorSceneManager.OpenScene(ScenePath);var roots=scene.GetRootGameObjects();
        var original=roots.SelectMany(r=>r.GetComponentsInChildren<AstryxUI>(true)).First();
        var source=new SerializedObject(original);
        font=((TMP_Text)source.FindProperty("oxygenLabel").objectReferenceValue).font;
        var canvas=((GameObject)source.FindProperty("hud").objectReferenceValue).GetComponentInParent<Canvas>();
        foreach(var script in roots.SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)))
            if(script!=null&&script.GetType().Assembly==typeof(AstryxUI).Assembly&&!(script is SpaceBackgroundMotion))script.enabled=false;
        foreach(var audio in roots.SelectMany(r=>r.GetComponentsInChildren<AudioSource>(true)))audio.enabled=false;
        foreach(var alien in roots.SelectMany(r=>r.GetComponentsInChildren<BlobAlienController>(true)))alien.gameObject.SetActive(false);
        foreach(var pickup in roots.SelectMany(r=>r.GetComponentsInChildren<OxygenCanister>(true)))pickup.gameObject.SetActive(false);
        foreach(var pickup in roots.SelectMany(r=>r.GetComponentsInChildren<RepairCablePickup>(true)))pickup.gameObject.SetActive(false);
        foreach(var panel in roots.SelectMany(r=>r.GetComponentsInChildren<RepairPanel>(true)))panel.gameObject.SetActive(false);
        foreach(Transform child in canvas.transform)child.gameObject.SetActive(false);
        var movement=roots.SelectMany(r=>r.GetComponentsInChildren<PlayerMovement>(true)).First();movement.enabled=true;
        movement.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;
        var inventory=roots.SelectMany(r=>r.GetComponentsInChildren<InventorySystem>(true)).First();inventory.enabled=true;
        var invData=new SerializedObject(inventory);invData.FindProperty("startingSlotCount").intValue=6;invData.FindProperty("slots").arraySize=0;invData.ApplyModifiedPropertiesWithoutUndo();
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        canvas.sortingOrder=20;
        surface=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Level2/card-panel.png");
        var stage=Rect("Level 4 Beacon UI",canvas.transform);Stretch(stage);
        var ui=stage.gameObject.AddComponent<Level4BeaconUI>();data=new SerializedObject(ui);
        Ref("player",movement);Ref("inventory",inventory);
        Ref("decoderStation",Station("Signal Filter Station",new Vector2(-3.5f,.5f),Mint,"01 / SIGNAL FILTERS"));
        Ref("beaconStation",Station("Distress Beacon Station",new Vector2(3.5f,.5f),Amber,"02 / DISTRESS BEACON"));
        var door=roots.SelectMany(r=>r.GetComponentsInChildren<ExitDoor>(true)).First();Ref("exit",door.transform);Ref("exitRenderer",door.GetComponent<SpriteRenderer>());Ref("openDoor",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Props/DoorOpen.png"));
        Ref("crystalIcon",Icon("diamond"));
        var room=Rect("Room HUD",stage);Stretch(room);Ref("roomHud",room.gameObject);
        var top=Panel("Objective",room,new Vector2(0,340),new Vector2(1440,120));top.anchorMin=top.anchorMax=new Vector2(.5f,1);top.anchoredPosition=new Vector2(0,-85);
        Text("Chapter",top,"LEVEL 04 / REPAIR THE DISTRESS BEACON",new Vector2(0,30),new Vector2(1360,35),20,Mint);
        Ref("objective",Text("Next task",top,"",new Vector2(0,-17),new Vector2(1360,42),26,White));
        var dock=Panel("Station Dock",room,new Vector2(0,-325),new Vector2(1440,160));dock.anchorMin=dock.anchorMax=new Vector2(.5f,0);dock.anchoredPosition=new Vector2(0,105);
        Ref("decoderButton",Button("Signal Filters",dock,"01 / SIGNAL FILTERS",new Vector2(-485,25),new Vector2(400,55)));
        Ref("beaconButton",Button("Distress Beacon",dock,"02 / DISTRESS BEACON",new Vector2(-50,25),new Vector2(400,55)));
        Ref("inventoryButton",Button("Inventory",dock,"INVENTORY / I",new Vector2(330,25),new Vector2(285,55)));
        Ref("pauseButton",Button("Pause",dock,"PAUSE",new Vector2(595,25),new Vector2(190,55)));
        Ref("roomNotice",Text("Controls",dock,"WASD / Move     E / Interact     I / Inventory",new Vector2(0,-40),new Vector2(1320,40),19,White));
        var brief=Popup("Level 4 Brief",stage,"LEVEL 04 / THE DISTRESS BEACON","brief");
        Text("Mission",brief,"A rescue ship needs a clear signal.",new Vector2(0,190),new Vector2(1000,60),30,Mint);
        Text("Steps",brief,"1. Toggle the signal filters until only the star remains.\nCollect the Frequency Crystal.\n\n2. Install the crystal in the beacon.\nAlign the waves with the dial, then transmit.",new Vector2(0,0),new Vector2(960,280),26,White);
        Text("Pace",brief,"Two short puzzles. No time limit. Progress stays while popups are closed.",new Vector2(0,-200),new Vector2(1000,60),19,White);
        Ref("beginButton",Button("Enter Room",brief,"ENTER THE ROOM",new Vector2(0,-285),new Vector2(620,60)));
        var decoder=Popup("Signal Filters",stage,"01 / ISOLATE THE DISTRESS SIGNAL","decoder");
        Text("Instructions",decoder,"Keep the five-point star. Toggle the bands to remove the overlapping shapes.",new Vector2(0,255),new Vector2(1000,45),20,White);
        var monitor=Panel("Signal Monitor",decoder,new Vector2(0,100),new Vector2(650,230));
        Picture("Distress Star",monitor,Icon("star"),Vector2.zero,new Vector2(140,140),Mint);
        var noise=new[]{Picture("Ring Interference",monitor,Icon("orbit"),Vector2.zero,new Vector2(220,210),Amber),Picture("Wave Interference",monitor,Icon("waves"),Vector2.zero,new Vector2(310,180),new Color32(217,170,255,255)),Picture("Diamond Interference",monitor,Icon("diamond"),Vector2.zero,new Vector2(230,210),new Color32(255,159,155,255))};
        Array("noiseLayers",noise);
        Ref("filterStatus",Text("Filter Status",decoder,"",new Vector2(0,-55),new Vector2(1000,55),22,Mint));
        var filters=new Button[3];var labels=new TMP_Text[3];
        for(int i=0;i<3;i++){filters[i]=Button("Band "+i,decoder,"",new Vector2(-310+i*310,-130),new Vector2(275,60));labels[i]=filters[i].GetComponentInChildren<TMP_Text>();}
        Array("filterButtons",filters);Array("filterLabels",labels);
        Ref("collectButton",Button("Collect Crystal",decoder,"COLLECT FREQUENCY CRYSTAL",new Vector2(-170,-235),new Vector2(580,60)));
        Ref("decoderClose",Button("Close Filters",decoder,"BACK TO ROOM",new Vector2(365,-235),new Vector2(300,60)));
        Text("Filter Tip",decoder,"The filters stay as you leave them. You can return at any time.",new Vector2(0,-315),new Vector2(1000,45),18,White);
        var beacon=Popup("Beacon Tuning",stage,"02 / TUNE THE DISTRESS BEACON","beacon");
        Ref("installButton",Button("Insert Crystal",beacon,"INSERT FREQUENCY CRYSTAL",new Vector2(0,225),new Vector2(700,55)));
        var waveform=Panel("Waveform Monitor",beacon,new Vector2(0,75),new Vector2(960,200));
        Text("Wave Legend",waveform,"MINT / CRYSTAL SIGNATURE       AMBER / YOUR SIGNAL",new Vector2(0,78),new Vector2(900,28),16,White);
        var target=new RectTransform[48];var current=new RectTransform[48];
        for(int i=0;i<48;i++){target[i]=Picture("Target "+i,waveform,surface,Vector2.zero,new Vector2(12,12),Mint).rectTransform;current[i]=Picture("Tuned "+i,waveform,surface,Vector2.zero,new Vector2(8,8),Amber).rectTransform;}
        Array("targetWave",target);Array("currentWave",current);
        Ref("frequencyLabel",Text("Frequency",beacon,"",new Vector2(0,-70),new Vector2(1000,45),24,White));
        Ref("frequency",Dial(beacon));
        Ref("transmitButton",Button("Transmit",beacon,"TRANSMIT DISTRESS CALL",new Vector2(-170,-230),new Vector2(580,60)));
        Ref("beaconClose",Button("Close Beacon",beacon,"BACK TO ROOM",new Vector2(365,-230),new Vector2(300,60)));
        Ref("beaconStatus",Text("Beacon Status",beacon,"",new Vector2(0,-310),new Vector2(1000,50),21,Mint));
        var inv=Popup("Crystal Inventory",stage,"INVENTORY","inventoryPopup");
        Ref("inventoryHeading",inv.Find("Heading").GetComponent<TMP_Text>());
        var slotLabels=new TMP_Text[6];var slotIcons=new Image[6];
        for(int i=0;i<6;i++)
        {
            var slot=Panel("Slot "+(i+1),inv,new Vector2(-330+(i%3)*330,100-(i/3)*180),new Vector2(290,155));
            Text("Number",slot,(i+1).ToString("00"),new Vector2(-110,55),new Vector2(45,25),14,Mint);
            slotIcons[i]=Picture("Item Icon",slot,Icon("diamond"),new Vector2(0,20),new Vector2(70,70),Mint);
            slotLabels[i]=Text("Item Name",slot,"Empty",new Vector2(0,-45),new Vector2(270,45),20,White);
        }
        Array("slotLabels",slotLabels);Array("slotIcons",slotIcons);
        Text("Inventory Note",inv,"The Frequency Crystal moves from your inventory into the beacon when installed.",new Vector2(0,-220),new Vector2(1000,55),20,White);
        Ref("inventoryClose",Button("Close Inventory",inv,"BACK",new Vector2(0,-305),new Vector2(600,55)));
        var pause=Popup("Level 4 Pause",stage,"MISSION PAUSED","pause");
        Text("Pause Note",pause,"Both puzzles keep their progress when you close a popup.\nRestart Level resets the entire room and both puzzles.",new Vector2(0,150),new Vector2(1000,110),23,White);
        Ref("resumeButton",Button("Resume",pause,"RESUME",new Vector2(0,0),new Vector2(600,65)));
        Ref("restartButton",Button("Restart Level",pause,"RESTART LEVEL",new Vector2(0,-100),new Vector2(600,65)));
        Ref("menuButton",Button("Main Menu",pause,"MAIN MENU",new Vector2(0,-200),new Vector2(600,65)));
        var done=Popup("Beacon Complete",stage,"DISTRESS CALL SENT","complete");
        Text("Complete Message",done,"Your signal is clear. Rescue can find the ship.\n\nBoth stations are repaired and the exit is open.",new Vector2(0,70),new Vector2(1000,200),30,Mint);
        Ref("doneRoomButton",Button("Return To Room",done,"BACK TO ROOM",new Vector2(-235,-170),new Vector2(430,65)));
        Ref("doneMenuButton",Button("Finish Mission",done,"FINISH / MAIN MENU",new Vector2(235,-170),new Vector2(430,65)));
        var confirm=Popup("Restart Confirmation",stage,"RESTART LEVEL 4?","restartConfirm");
        Text("Restart Detail",confirm,"This resets the filters, crystal, beacon, and room inventory.\nYour other levels are unaffected.",new Vector2(0,60),new Vector2(1000,150),27,White);
        Ref("cancelRestartButton",Button("Cancel Restart",confirm,"KEEP PLAYING",new Vector2(-235,-160),new Vector2(430,65)));
        Ref("confirmRestartButton",Button("Confirm Restart",confirm,"RESTART LEVEL",new Vector2(235,-160),new Vector2(430,65)));
        var sounds=new GameObject("Level 4 Audio");var ambient=sounds.AddComponent<AudioSource>();ambient.clip=Clip("Space_Ambient_Loop");ambient.loop=true;ambient.playOnAwake=true;ambient.volume=.2f;ambient.spatialBlend=0;
        var effects=sounds.AddComponent<AudioSource>();effects.playOnAwake=false;effects.spatialBlend=0;Ref("effects",effects);
        Ref("pickupClip",Clip("Item_Pickup"));Ref("correctClip",Clip("Positive_Outcome"));Ref("successClip",Clip("Puzzle_Success"));Ref("wrongClip",Clip("Negative_Outcome"));Ref("doorClip",Clip("Door_Opening"));Ref("completeClip",Clip("Mission_Complete"));
        data.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath).Concat(new[]{new EditorBuildSettingsScene(ScenePath,true)}).ToArray();
        Debug.Log("LEVEL4 BUILD COMPLETE: linked signal filters, crystal inventory, beacon dial and existing audio wired.");
    }
    static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+name+".wav");
    static Sprite Icon(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Level2/"+name+".png");
    static Transform Station(string name,Vector2 position,Color tint,string caption)
    {
        var go=new GameObject(name);go.transform.position=position;var sr=go.AddComponent<SpriteRenderer>();sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Props/PanelRepaired.png");sr.color=tint;sr.sortingOrder=5;
        go.transform.localScale=Vector3.one*.7f;
        var label=new GameObject("Station Label").AddComponent<TextMeshPro>();label.transform.SetParent(go.transform,false);label.transform.localPosition=new Vector3(0,1.35f,-.1f);label.font=font;label.fontSize=2.3f;label.text=caption;label.alignment=TextAlignmentOptions.Center;label.color=White;label.rectTransform.sizeDelta=new Vector2(5,1);label.GetComponent<MeshRenderer>().sortingOrder=10;
        return go.transform;
    }
    static RectTransform Rect(string name,Transform parent){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);return r;}
    static void Place(RectTransform r,Vector2 p,Vector2 size){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=p;r.sizeDelta=size;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    static RectTransform Panel(string name,Transform parent,Vector2 p,Vector2 size){var r=Rect(name,parent);Place(r,p,size);var img=r.gameObject.AddComponent<Image>();img.sprite=surface;img.type=Image.Type.Sliced;img.color=Ink;return r;}
    static RectTransform Popup(string name,Transform parent,string heading,string field)
    {
        var veil=Rect(name,parent);Stretch(veil);veil.gameObject.AddComponent<Image>().color=new Color(.02f,.03f,.08f,.82f);Ref(field,veil.gameObject);
        var panel=Panel("Panel",veil,Vector2.zero,new Vector2(1120,740));Text("Heading",panel,heading,new Vector2(0,315),new Vector2(1040,70),32,White);return panel;
    }
    static TMP_Text Text(string name,Transform parent,string text,Vector2 p,Vector2 size,int fontSize,Color color)
    {var r=Rect(name,parent);Place(r,p,size);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=fontSize;t.color=color;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.Normal;t.raycastTarget=false;return t;}
    static Button Button(string name,Transform parent,string text,Vector2 p,Vector2 size)
    {
        var r=Rect(name,parent);Place(r,p,size);var img=r.gameObject.AddComponent<Image>();img.sprite=surface;img.type=Image.Type.Sliced;img.color=Mint;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=img;
        var colors=b.colors;colors.highlightedColor=new Color(.82f,1,.92f);colors.selectedColor=new Color(1,.86f,.52f);colors.disabledColor=new Color(.33f,.39f,.46f);b.colors=colors;
        var label=Text("Label",r,text,Vector2.zero,size-new Vector2(20,6),21,Ink);label.fontStyle=FontStyles.Bold;return b;
    }
    static Image Picture(string name,Transform parent,Sprite sprite,Vector2 p,Vector2 size,Color color)
    {var r=Rect(name,parent);Place(r,p,size);var img=r.gameObject.AddComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.color=color;img.raycastTarget=false;return img;}
    static Slider Dial(Transform parent)
    {
        var r=Rect("Frequency Dial",parent);Place(r,new Vector2(0,-135),new Vector2(850,45));
        r.gameObject.AddComponent<Image>().color=Color.clear;
        var track=Panel("Track",r,Vector2.zero,new Vector2(850,12));track.GetComponent<Image>().color=new Color(.3f,.36f,.47f);
        var area=Rect("Handle Area",r);Stretch(area);area.offsetMin=new Vector2(15,0);area.offsetMax=new Vector2(-15,0);
        var handle=Picture("Handle",area,surface,Vector2.zero,new Vector2(30,42),Amber);
        handle.raycastTarget=true;
        var slider=r.gameObject.AddComponent<Slider>();slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.direction=Slider.Direction.LeftToRight;slider.minValue=0;slider.maxValue=100;slider.wholeNumbers=true;slider.value=20;
        return slider;
    }
    static void Ref(string key,Object value)=>data.FindProperty(key).objectReferenceValue=value;
    static void Array<T>(string key,T[] values) where T:Object{var a=data.FindProperty(key);a.arraySize=values.Length;for(int i=0;i<values.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=values[i];}
}
