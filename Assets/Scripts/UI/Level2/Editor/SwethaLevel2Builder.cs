using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.UIElements;
using UButton = UnityEngine.UI.Button;
using UImage = UnityEngine.UI.Image;

public static class SwethaLevel2Builder
{
    public const string Source = "Assets/Scenes/Level1.unity";
    public const string Destination = "Assets/Scenes/Swetha Scene Level 2.unity";
    public const string MenuPath = "Assets/Scenes/Astryx Main Menu.unity";
    static readonly Color Ink = new Color32(36, 35, 75, 255);
    static readonly Color Cream = new Color32(255, 245, 218, 255);
    static readonly Color Purple = new Color32(119, 62, 229, 255);
    static TMP_FontAsset font;
    static Sprite cardSurface;
    static SerializedObject serialized;

    [MenuItem("Tools/Astryx/Level 2/Create From Level1")]
    public static void CreateFromMenu()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }
    // Also callable in batch mode to produce reviewable serialized scenes.
    public static void Build() => BuildScenes(false);
    [MenuItem("Tools/Astryx/Level 2/Upgrade Room and Inventory")]
    public static void UpgradeFromMenu()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        UpgradeRoomInventory();
    }
    public static void UpgradeRoomInventory() => BuildScenes(true);
    static void BuildScenes(bool upgrade)
    {
        if (!upgrade && (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination) != null || AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath) != null))
            throw new System.InvalidOperationException("The Level 2 or main menu scene already exists. Open the existing scene; no assets were replaced.");
        ImportArt();
        if (upgrade)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            System.IO.File.Copy(Source, Destination, true); // Preserve this owned Level 2 scene's existing GUID.
            AssetDatabase.ImportAsset(Destination, ImportAssetOptions.ForceUpdate);
        }
        else if (!AssetDatabase.CopyAsset(Source, Destination)) throw new System.IO.IOException("Could not clone Level1.");
        var scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var oldUI = roots.SelectMany(r => r.GetComponentsInChildren<AstryxUI>(true)).First();
        var oldData = new SerializedObject(oldUI);
        font = ((TMP_Text)oldData.FindProperty("oxygenLabel").objectReferenceValue).font;
        // Keep all original scene objects and prefab links. Disable Level 1 rules only in this new scene.
        foreach (var behaviour in roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
            if (behaviour != null && behaviour.GetType().Assembly == typeof(AstryxUI).Assembly && !(behaviour is SpaceBackgroundMotion))
                behaviour.enabled = false;
        foreach (var body in roots.SelectMany(r => r.GetComponentsInChildren<Rigidbody2D>(true))) body.simulated = false;
        var player = roots.SelectMany(r => r.GetComponentsInChildren<PlayerInventory>(true)).First();
        var movement = player.GetComponent<PlayerMovement>(); player.enabled = true; movement.enabled = true;
        player.GetComponent<Rigidbody2D>().simulated = true;
        var inventory = roots.SelectMany(r => r.GetComponentsInChildren<InventorySystem>(true)).First();
        inventory.enabled = true;
        var inventorySettings = new SerializedObject(inventory);
        inventorySettings.FindProperty("startingSlotCount").intValue = 6;
        inventorySettings.FindProperty("slots").arraySize = 0;
        inventorySettings.ApplyModifiedPropertiesWithoutUndo();
        foreach (var cable in roots.SelectMany(r => r.GetComponentsInChildren<RepairCablePickup>(true))) cable.gameObject.SetActive(false);
        var terminal = roots.SelectMany(r => r.GetComponentsInChildren<RepairPanel>(true)).First().transform;
        foreach (var alien in roots.SelectMany(r=>r.GetComponentsInChildren<BlobAlienController>(true))) alien.gameObject.SetActive(false);
        var canvas = ((GameObject)oldData.FindProperty("hud").objectReferenceValue).GetComponentInParent<Canvas>();
        foreach (Transform child in canvas.transform) child.gameObject.SetActive(false);
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvas.sortingOrder = 20;
        var stage = Rect("Swetha Level 2 UI", canvas.transform);
        Stretch(stage);
        var veil = stage.gameObject.AddComponent<UImage>(); veil.color = Color.clear; veil.raycastTarget = false;
        var ui = stage.gameObject.AddComponent<SwethaLevel2UI>();
        serialized = new SerializedObject(ui);
        Set("playerMovement", movement); Set("terminal", terminal);
        var puzzle = Rect("Pattern Puzzle Popup", stage); Stretch(puzzle);
        puzzle.gameObject.AddComponent<UImage>().color = new Color(.12f,.10f,.22f,.76f);
        Set("puzzleContent", puzzle.gameObject);

        var board = Panel("Pattern Terminal", puzzle, new Vector2(0, -81), new Vector2(1130, 575));
        var pairs = Panel("Pair Progress", board, new Vector2(0, 245), new Vector2(350, 60));
        Set("pairsLabel", Text("Pairs", pairs, "PAIRS  0 / 6", new Vector2(0, 9), new Vector2(300, 35), 26, true));
        var track = Rect("Progress track", pairs); Place(track, new Vector2(0, -16), new Vector2(290, 8)); track.gameObject.AddComponent<UImage>().color = new Color32(216, 210, 229, 255);
        var fill = Rect("Progress fill", track); Stretch(fill);var fillImage=fill.gameObject.AddComponent<UImage>();fillImage.color=new Color32(65,177,143,255);fillImage.type=UImage.Type.Simple;
        Set("progress", fillImage);
        var mission = Panel("Level 2 Mission", stage, new Vector2(510, 360), new Vector2(465, 105));
        mission.anchorMin=mission.anchorMax=new Vector2(1,1);mission.anchoredPosition=new Vector2(-260,-77);
        Text("Mission", mission, "LEVEL 02 / PATTERN TERMINAL", new Vector2(-25, 18), new Vector2(370, 32), 20, true);
        Text("Objective", mission, "Match all six pairs.", new Vector2(-50, -19), new Vector2(320, 30), 20);
        Set("pauseButton", Button("Pause", mission, "II", new Vector2(175, -12), new Vector2(60, 47), Purple));

        Set("movesLabel", Text("Moves", board, "MOVES  0", new Vector2(-410, 250), new Vector2(220, 34), 26, true));
        Set("timeLabel", Text("Time", board, "00:00", new Vector2(410, 250), new Vector2(190, 34), 26, true));
        var buttons = new UButton[12]; var images = new UImage[12]; var labels = new TMP_Text[12];
        for (int i = 0; i < 12; i++)
        {
            int row = i / 4, col = i % 4;
            var b = Button("Card " + (i + 1), board, "", new Vector2(-390 + col * 260, 137 - row * 160), new Vector2(238, 145), Purple);
            var image = b.GetComponent<UImage>(); image.sprite = cardSurface; image.type = UImage.Type.Sliced;
            Text("Card number", b.transform, (i + 1).ToString("00"), new Vector2(-90, 52), new Vector2(40, 20), 14).color = new Color32(255, 245, 218, 180);
            var face = Rect("Pattern", b.transform); Place(face, new Vector2(0, 16), new Vector2(95, 95));
            images[i] = face.gameObject.AddComponent<UImage>(); images[i].preserveAspect = true; images[i].raycastTarget = false;
            labels[i] = Text("Pattern name", b.transform, "?", new Vector2(0, -42), new Vector2(218, 42), 46, true);
            labels[i].color = Cream; buttons[i] = b;
        }
        SetArray("cards", buttons); SetArray("faces", images); SetArray("cardLabels", labels);
        SetArray("patterns", new[] { "star", "orbit", "bolt", "flower", "waves", "diamond" }.Select(n => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Level2/" + n + ".png")).ToArray());
        var statusBar = Panel("Status Bar", puzzle, new Vector2(0, 242), new Vector2(1130, 60));
        foreach (var image in statusBar.GetComponentsInChildren<UImage>()) image.raycastTarget = false;
        var statusLabel = Text("Game status", statusBar, "Choose two cards with the same pattern.", Vector2.zero, new Vector2(1082, 46), 25, true);
        Stretch(statusLabel.rectTransform);
        statusLabel.rectTransform.offsetMin = new Vector2(24, 7);
        statusLabel.rectTransform.offsetMax = new Vector2(-24, -7);
        Set("statusLabel", statusLabel);
        Set("closePuzzleButton", Button("Back to Room", puzzle, "BACK TO ROOM / ESC", new Vector2(0,-414), new Vector2(380,50), Purple));
        var roomHud = Rect("Room HUD", stage); Stretch(roomHud); Set("roomHud", roomHud.gameObject);
        var controls = RoomPrompt("Controls", roomHud, "WASD Move  /  E Interact", new Vector2(300, 40));
        var controlsPanel = (RectTransform)controls.transform.parent;
        controlsPanel.anchorMin = controlsPanel.anchorMax = new Vector2(1, 0);
        controlsPanel.anchoredPosition = new Vector2(-178, 45);
        controlsPanel.gameObject.SetActive(true);
        var pickupNotice = RoomPrompt("Pickup Feedback", roomHud, "", new Vector2(500, 44));
        var pickupPanel = (RectTransform)pickupNotice.transform.parent;
        pickupPanel.anchorMin = pickupPanel.anchorMax = new Vector2(.5f, 0);
        pickupPanel.anchoredPosition = new Vector2(0, 200);
        Set("pickupNotice", pickupNotice);
        var inventoryGrid = BuildInventory(stage, roomHud, ui, inventory);
        Set("inventoryGrid", inventoryGrid);
        foreach (var pickup in roots.SelectMany(r=>r.GetComponentsInChildren<OxygenCanister>(true)))
        {
            var data = new SerializedObject(pickup);
            var adapter = pickup.gameObject.AddComponent<Level2RoomPickup>();
            adapter.owner = ui; adapter.inventory = inventory; adapter.player = player;
            adapter.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Level2/Inventory/oxygen.png");
            adapter.itemName = data.FindProperty("itemName").stringValue;
            adapter.interactionDistance = data.FindProperty("interactionDistance").floatValue;
        }

        var brief = Popup("Level 2 Brief", stage, "MATCH THE PATTERNS"); Set("brief", brief.parent.gameObject);
        Text("Brief eyebrow", brief, "LEVEL 02 / THE PATTERN TERMINAL", new Vector2(0, 128), new Vector2(720, 30), 18, true).color = Purple;
        Text("Brief instructions", brief, "Explore the room and collect useful supplies.\nOpen the pattern terminal and match all six pairs.\nUse the inventory grid to inspect what you carry.", new Vector2(0, 10), new Vector2(720, 150), 25);
        Text("Brief controls", brief, "WASD to move   •   E to interact   •   I to open inventory", new Vector2(0, -100), new Vector2(740, 40), 18);
        Set("startButton", Button("Begin", brief, "ENTER THE ROOM", new Vector2(0, -174), new Vector2(440, 64), Purple));

        var pause = Popup("Level 2 Pause", stage, "TAKE A BREATHER");Set("pause", pause.parent.gameObject);
        Text("Pause note", pause, "The room, cards, and puzzle time are paused.", new Vector2(0, 100), new Vector2(720, 40), 23);
        Set("resumeButton", Button("Resume", pause, "RESUME", new Vector2(0, 26), new Vector2(440, 60), Purple));
        Set("restartButton", Button("Restart", pause, "RESTART PUZZLE", new Vector2(0, -52), new Vector2(440, 60), Purple));
        Set("homeButton", Button("Main Menu", pause, "MAIN MENU", new Vector2(0, -130), new Vector2(440, 60), Purple));

        var complete = Popup("Level 2 Complete", stage, "SIGNALS RESTORED!");Set("complete", complete.parent.gameObject);
        Set("summaryLabel", Text("Final stats", complete, "All 6 pairs matched", new Vector2(0, 50), new Vector2(740, 140), 29, true));
        Set("continueButton", Button("Continue to Level 3", complete, "CONTINUE TO LEVEL 3", new Vector2(-180, -70), new Vector2(320, 54), Purple));
        Set("completeRoomButton", Button("Back to Room", complete, "BACK TO ROOM", new Vector2(180, -70), new Vector2(320, 54), Purple));
        Set("replayButton", Button("Play Again", complete, "PLAY AGAIN", new Vector2(-180, -160), new Vector2(320, 64), Purple));
        Set("completeHomeButton", Button("Main Menu", complete, "MAIN MENU", new Vector2(180, -160), new Vector2(320, 64), Purple));

        var confirm = Popup("Confirm Restart", stage, "START A FRESH SHUFFLE?");Set("restartConfirm", confirm.parent.gameObject);
        Text("Restart note", confirm, "This clears your current pairs, moves, and elapsed time.", new Vector2(0, 10), new Vector2(720, 100), 25);
        Set("cancelRestartButton", Button("Keep Playing", confirm, "GO BACK", new Vector2(-180, -145), new Vector2(320, 64), Purple));
        Set("confirmRestartButton", Button("Confirm Restart", confirm, "RESTART", new Vector2(180, -145), new Vector2(320, 64), Purple));
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, Destination);
        if (!upgrade) CreateMenuScene();
        ConfigureBuildScenes();
        EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        Debug.Log("LEVEL2 BUILD COMPLETE: room exploration, popup puzzle and live inventory grid wired. Original Level1 preserved.");
    }
    static Level2InventoryGrid BuildInventory(RectTransform stage, RectTransform roomHud, SwethaLevel2UI owner, InventorySystem inventory)
    {
        var presenter = stage.gameObject.AddComponent<Level2InventoryGrid>();
        var data = new SerializedObject(presenter);
        void Ref(string key, Object value) => data.FindProperty(key).objectReferenceValue = value;
        Ref("inventory", inventory); Ref("owner", owner);
        var quick = Panel("Quick Inventory", roomHud, new Vector2(0,-350), new Vector2(1040,160));
        quick.anchorMin=quick.anchorMax=new Vector2(.5f,0);quick.anchoredPosition=new Vector2(0,100);
        var quickHeading = Text("Inventory Count", quick, "INVENTORY / 0 OF 6 SLOTS", new Vector2(-180,57), new Vector2(580,30),20,true);
        Ref("quickHeading",quickHeading);
        Ref("openButton",Button("Open Inventory",quick,"INVENTORY / I",new Vector2(350,57),new Vector2(275,40),Purple));
        var quickArray = data.FindProperty("quickSlots"); quickArray.arraySize=6;
        for(int i=0;i<6;i++) quickArray.GetArrayElementAtIndex(i).objectReferenceValue = Slot("Quick Slot "+(i+1),quick,new Vector2(-380+i*152,-12),true);
        var popup = Popup("Level 2 Inventory",stage,"INVENTORY");
        popup.sizeDelta=new Vector2(1140,700); Set("inventoryMenu",popup.parent.gameObject);
        var heading=popup.Find("Heading").GetComponent<TMP_Text>(); heading.rectTransform.anchoredPosition=new Vector2(0,285);heading.rectTransform.sizeDelta=new Vector2(1040,65);heading.fontSize=31;Ref("gridHeading",heading);
        Ref("gridInstructions",Text("Inventory Instructions",popup,"Select a slot to inspect its item and availability.",new Vector2(0,230),new Vector2(1000,35),18));
        var viewport=Rect("Inventory Scroll View",popup);Place(viewport,new Vector2(-215,5),new Vector2(620,380));
        viewport.gameObject.AddComponent<UImage>().color=Cream;viewport.gameObject.AddComponent<RectMask2D>();
        var content=Rect("Inventory Grid",viewport);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=Vector2.zero;
        var layout=content.gameObject.AddComponent<GridLayoutGroup>();layout.cellSize=new Vector2(185,172);layout.spacing=new Vector2(20,20);layout.padding=new RectOffset(10,10,10,10);layout.constraint=GridLayoutGroup.Constraint.FixedColumnCount;layout.constraintCount=3;
        var fit=content.gameObject.AddComponent<ContentSizeFitter>();fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=25;
        var bar=Rect("Inventory Scrollbar",popup);Place(bar,new Vector2(120,5),new Vector2(12,380));bar.gameObject.AddComponent<UImage>().color=new Color32(220,213,232,255);
        var handle=Rect("Handle",bar);Stretch(handle);handle.gameObject.AddComponent<UImage>().color=Purple;
        var scrollbar=bar.gameObject.AddComponent<Scrollbar>();scrollbar.handleRect=handle;scrollbar.direction=Scrollbar.Direction.BottomToTop;scrollbar.targetGraphic=handle.GetComponent<UImage>();scroll.verticalScrollbar=scrollbar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        Ref("gridContent",content);
        var template=Slot("Inventory Slot Template",popup,Vector2.zero,false);template.gameObject.SetActive(false);Ref("slotTemplate",template);
        var detail=Panel("Selected Item",popup,new Vector2(345,5),new Vector2(330,380));
        Ref("detailTitle",Text("Item Name",detail,"Your equipment",new Vector2(0,143),new Vector2(300,76),25,true));
        Ref("detailState",Text("Item State",detail,"SELECT A SLOT",new Vector2(0,90),new Vector2(300,30),17,true));
        var icon=Rect("Selected Item Icon",detail);Place(icon,new Vector2(0,8),new Vector2(110,110));var image=icon.gameObject.AddComponent<UImage>();image.preserveAspect=true;image.raycastTarget=false;Ref("detailIcon",image);
        Ref("detailBody",Text("Item Description",detail,"",new Vector2(0,-125),new Vector2(295,115),17));
        Ref("closeButton",Button("Close Inventory",popup,"BACK TO ROOM",new Vector2(0,-290),new Vector2(420,54),Purple));
        foreach(var name in new[]{"oxygen","circuit","tool","item"})Ref(name+"Icon",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Level2/Inventory/"+name+".png"));
        data.ApplyModifiedPropertiesWithoutUndo();return presenter;
    }
    static InventorySlotView Slot(string name,Transform parent,Vector2 position,bool compact)
    {
        var size=compact?new Vector2(144,92):new Vector2(185,172);
        var button=Button(name,parent,"",position,size,Cream);
        var view=button.gameObject.AddComponent<InventorySlotView>();view.button=button;view.background=button.GetComponent<UImage>();view.background.sprite=cardSurface;view.background.type=UImage.Type.Sliced;
        view.number=Text("Slot Number",button.transform,"01",new Vector2(compact?-49:-68,compact?31:66),new Vector2(35,20),compact?10:13);
        var icon=Rect("Item Icon",button.transform);Place(icon,new Vector2(0,compact?17:24),new Vector2(compact?44:70,compact?44:70));view.icon=icon.gameObject.AddComponent<UImage>();view.icon.preserveAspect=true;view.icon.raycastTarget=false;
        view.title=Text("Item Name",button.transform,"Empty",new Vector2(0,compact?-16:-39),new Vector2(compact?130:165,compact?24:44),compact?15:18,true);
        view.title.overflowMode=TextOverflowModes.Ellipsis;view.title.textWrappingMode=compact?TextWrappingModes.NoWrap:TextWrappingModes.Normal;
        view.state=Text("Slot State",button.transform,"AVAILABLE SLOT",new Vector2(0,compact?-34:-74),new Vector2(compact?134:165,compact?18:20),compact?12:12);
        return view;
    }
    static void Set(string name, Object value) => serialized.FindProperty(name).objectReferenceValue = value;
    static void SetArray<T>(string name, T[] values) where T : Object
    {
        var property = serialized.FindProperty(name); property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
    static RectTransform Rect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));obj.transform.SetParent(parent, false);return (RectTransform)obj.transform;
    }
    static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    static void Place(RectTransform rect, Vector2 position, Vector2 size) { rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);rect.anchoredPosition = position;rect.sizeDelta = size; }
    static RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var rect=Rect(name,parent);Place(rect,pos,size);rect.gameObject.AddComponent<UImage>().color=Ink;
        var surface=Rect("Surface",rect);Stretch(surface);surface.offsetMin=new Vector2(4,4);surface.offsetMax=new Vector2(-4,-4);surface.gameObject.AddComponent<UImage>().color=Cream;
        return rect;
    }
    static TMP_Text RoomPrompt(string name, Transform parent, string content, Vector2 size)
    {
        var panel = Rect(name, parent);
        Place(panel, Vector2.zero, size);
        var image = panel.gameObject.AddComponent<UImage>();
        image.color = new Color(.12f, .10f, .22f, .94f);
        image.raycastTarget = false;
        var label = Text("Label", panel, content, Vector2.zero, size - new Vector2(24, 8), 20, true);
        label.color = Color.white;
        panel.gameObject.SetActive(false);
        return label;
    }

    static TMP_Text Text(string name,Transform parent,string content,Vector2 pos,Vector2 size,int fontSize,bool bold=false)
    {
        var rect=Rect(name,parent);Place(rect,pos,size);var text=rect.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.text=content;text.fontSize=fontSize;text.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;text.color=Ink;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.textWrappingMode=TextWrappingModes.Normal;return text;
    }
    static UButton Button(string name,Transform parent,string content,Vector2 pos,Vector2 size,Color color)
    {
        var rect=Rect(name,parent);Place(rect,pos,size);var image=rect.gameObject.AddComponent<UImage>();image.color=color;
        var b=rect.gameObject.AddComponent<UButton>();b.targetGraphic=image;var colors=b.colors;colors.highlightedColor=new Color(1f,.92f,.68f);colors.selectedColor=new Color(1f,.92f,.68f);colors.disabledColor=Color.white;b.colors=colors;
        var label=Text("Label",rect,content,Vector2.zero,size-new Vector2(20,4),23,true);label.color=Cream;return b;
    }
    static RectTransform Popup(string name,Transform parent,string heading)
    {
        var overlay=Rect(name,parent);Stretch(overlay);overlay.gameObject.AddComponent<UImage>().color=new Color(.12f,.10f,.22f,.80f);
        var panel=Panel("Panel",overlay,Vector2.zero,new Vector2(860,540));Text("Heading",panel,heading,new Vector2(0,205),new Vector2(780,60),37,true);
        // Serialize the overlay as popup host; controls remain children of the panel.
        return panel;
    }
    static void ImportArt()
    {
        foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Sprites/UI/Level2"}).Select(AssetDatabase.GUIDToAssetPath))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.Uncompressed;
            if(path.EndsWith("card-panel.png"))importer.spriteBorder=new Vector4(24,24,24,24);
            importer.SaveAndReimport();
        }
        cardSurface=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Level2/card-panel.png");
    }
    static void CreateMenuScene()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var panel=ScriptableObject.CreateInstance<PanelSettings>();panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;panel.referenceResolution=new Vector2Int(1600,900);panel.match=.5f;
        AssetDatabase.CreateAsset(panel,"Assets/Settings/AstryxMainMenuPanel.asset");
        var obj=new GameObject("Astryx Main Menu");obj.SetActive(false);var doc=obj.AddComponent<UIDocument>();doc.panelSettings=panel;doc.visualTreeAsset=AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Scripts/Runtime/MainMenu/AstryxMainMenu.uxml");obj.AddComponent<AstryxMainMenu>();obj.SetActive(true);
        var camera=new GameObject("Menu Camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.44f,.54f,.78f);camera.gameObject.AddComponent<AudioListener>();
        EditorSceneManager.SaveScene(scene,MenuPath);
    }
    static void ConfigureBuildScenes()
    {
        var paths=new[]{MenuPath,Source,Destination}.Concat(EditorBuildSettings.scenes.Select(s=>s.path)).Distinct();
        EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
    }
}
