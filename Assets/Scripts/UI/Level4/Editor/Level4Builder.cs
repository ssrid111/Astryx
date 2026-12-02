using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class Level4Builder
{
    public const string ScenePath="Assets/Scenes/Level4.unity";
    const string Source="Assets/Scenes/Level1.unity";
    const string SharedShell="Assets/Scripts/Runtime/Astryx.uxml";
    const string Layout="Assets/Scripts/UI/Level4/Level4.uxml";
    static TMP_FontAsset font;
    [MenuItem("Tools/Astryx/Level 4/Create Distress Beacon Room")]
    public static void Build()=>BuildScene(false);
    // Rebuild only the owned Level 4 scene during the UI Toolkit migration; retain its GUID.
    public static void UpgradeToUIToolkit()=>BuildScene(true);
    static void BuildScene(bool replace)
    {
        if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play Mode first.");
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null)
        {
            if(!replace)throw new System.InvalidOperationException("Level4 already exists. No scene was replaced.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            System.IO.File.Copy(Source,ScenePath,true);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceUpdate);
        }
        else if(!AssetDatabase.CopyAsset(Source,ScenePath))throw new System.IO.IOException("Could not clone the ship room.");
        var scene=EditorSceneManager.OpenScene(ScenePath);var roots=scene.GetRootGameObjects();
        var original=roots.SelectMany(r=>r.GetComponentsInChildren<AstryxUI>(true)).First();
        var source=new SerializedObject(original);font=((TMP_Text)source.FindProperty("oxygenLabel").objectReferenceValue).font;
        var canvas=((GameObject)source.FindProperty("hud").objectReferenceValue).GetComponentInParent<Canvas>();
        foreach(var script in roots.SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)))
            if(script!=null&&script.GetType().Assembly==typeof(AstryxUI).Assembly&&!(script is SpaceBackgroundMotion))script.enabled=false;
        foreach(var audio in roots.SelectMany(r=>r.GetComponentsInChildren<AudioSource>(true)))audio.enabled=false;
        foreach(var alien in roots.SelectMany(r=>r.GetComponentsInChildren<BlobAlienController>(true)))alien.gameObject.SetActive(false);
        foreach(var pickup in roots.SelectMany(r=>r.GetComponentsInChildren<OxygenCanister>(true)))pickup.gameObject.SetActive(false);
        foreach(var pickup in roots.SelectMany(r=>r.GetComponentsInChildren<RepairCablePickup>(true)))pickup.gameObject.SetActive(false);
        foreach(var panel in roots.SelectMany(r=>r.GetComponentsInChildren<RepairPanel>(true)))panel.gameObject.SetActive(false);
        foreach(Transform child in canvas.transform)child.gameObject.SetActive(false);canvas.enabled=false;
        var movement=roots.SelectMany(r=>r.GetComponentsInChildren<PlayerMovement>(true)).First();movement.enabled=true;
        movement.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;
        var inventory=roots.SelectMany(r=>r.GetComponentsInChildren<InventorySystem>(true)).First();inventory.enabled=true;
        var invData=new SerializedObject(inventory);invData.FindProperty("startingSlotCount").intValue=6;invData.FindProperty("slots").arraySize=0;invData.ApplyModifiedPropertiesWithoutUndo();
        var host=new GameObject("Level 4 UI Toolkit");
        var doc=host.AddComponent<UIDocument>();doc.visualTreeAsset=AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(SharedShell);
        doc.panelSettings=AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Settings/AstryxPanelSettings.asset");doc.sortingOrder=20;
        var controller=host.AddComponent<Level4BeaconUI>();var data=new SerializedObject(controller);
        void Ref(string key,Object value)=>data.FindProperty(key).objectReferenceValue=value;
        Ref("player",movement);Ref("inventory",inventory);Ref("levelLayout",AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Layout));
        Ref("decoderStation",Station("Signal Filter Station",new Vector2(-3.5f,.5f),new Color32(145,229,198,255),"01 / SIGNAL FILTERS"));
        Ref("beaconStation",Station("Distress Beacon Station",new Vector2(3.5f,.5f),new Color32(255,210,118,255),"02 / DISTRESS BEACON"));
        var door=roots.SelectMany(r=>r.GetComponentsInChildren<ExitDoor>(true)).First();Ref("exit",door.transform);Ref("exitRenderer",door.GetComponent<SpriteRenderer>());Ref("openDoor",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Props/DoorOpen.png"));
        var sounds=new GameObject("Level 4 Audio");var ambient=sounds.AddComponent<AudioSource>();ambient.clip=Clip("Space_Ambient_Loop");ambient.loop=true;ambient.playOnAwake=true;ambient.volume=.2f;ambient.spatialBlend=0;
        var effects=sounds.AddComponent<AudioSource>();effects.playOnAwake=false;effects.spatialBlend=0;Ref("effects",effects);
        Ref("pickupClip",Clip("Item_Pickup"));Ref("correctClip",Clip("Positive_Outcome"));Ref("successClip",Clip("Puzzle_Success"));Ref("wrongClip",Clip("Negative_Outcome"));Ref("doorClip",Clip("Door_Opening"));Ref("completeClip",Clip("Mission_Complete"));
        data.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath).Concat(new[]{new EditorBuildSettingsScene(ScenePath,true)}).ToArray();
        Debug.Log("LEVEL4 UI TOOLKIT BUILD COMPLETE: shared Astryx UXML shell, USS theme and Panel Settings wired; legacy Canvas disabled.");
    }
    static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+name+".wav");
    static Transform Station(string name,Vector2 position,Color tint,string caption)
    {
        var go=new GameObject(name);go.transform.position=position;var sr=go.AddComponent<SpriteRenderer>();sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Props/PanelRepaired.png");sr.color=tint;sr.sortingOrder=5;go.transform.localScale=Vector3.one*.7f;
        var label=new GameObject("Station Label").AddComponent<TextMeshPro>();label.transform.SetParent(go.transform,false);label.transform.localPosition=new Vector3(0,1.35f,-.1f);label.font=font;label.fontSize=2.3f;label.text=caption;label.alignment=TextAlignmentOptions.Center;label.color=new Color32(246,240,223,255);label.rectTransform.sizeDelta=new Vector2(5,1);label.GetComponent<MeshRenderer>().sortingOrder=10;
        return go.transform;
    }
}
