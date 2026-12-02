using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class RepairTableSceneSetup
{
    private const string Source = "Assets/Scenes/Swetha Scene Level 2.unity";
    private const string Destination = "Assets/Scenes/Level2 Repair Table.unity";
    private const string SpritePath = "Assets/Sprites/Props/Level2RepairTable.png";
    private const string CanisterPath = "Assets/Sprites/Props/Level2OxygenCanister.png";

    [MenuItem("Tools/Astryx/Level 2/Create Repair Table Copy")]
    public static void Create()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.CopyAsset(Source, Destination))
            throw new InvalidOperationException("Unable to copy Level 2.");
        var scene = EditorSceneManager.OpenScene(Destination);
        var roots = scene.GetRootGameObjects();
        var ui = roots.SelectMany(root => root.GetComponentsInChildren<SwethaLevel2UI>(true)).Single();
        var data = new SerializedObject(ui);
        var player = (PlayerMovement)data.FindProperty("playerMovement").objectReferenceValue;
        var playerCollider = player.GetComponent<BoxCollider2D>();
        Vector2 size = new Vector2(0.8f, 0.55f);
        Vector2 offset = new Vector2(0f, -0.225f);
        Vector2 clearance = Vector2.Scale(playerCollider.size - size, player.transform.lossyScale) * .5f;
        float offsetChangeY = (offset.y - playerCollider.offset.y) * player.transform.lossyScale.y;
        playerCollider.size = size;
        playerCollider.offset = offset;
        PrefabUtility.RecordPrefabInstancePropertyModifications(playerCollider);

        ExtendWall(roots, "Walltop", Vector2.down * (clearance.y - offsetChangeY));
        ExtendWall(roots, "WalltopBottom", Vector2.up * (clearance.y + offsetChangeY));
        ExtendWall(roots, "WalltopLeft", Vector2.right * clearance.x);
        ExtendWall(roots, "WalltopRight", Vector2.left * clearance.x);
        var terminal = (Transform)data.FindProperty("terminal").objectReferenceValue;
        var terminalRenderer = terminal.GetComponent<SpriteRenderer>();
        terminalRenderer.enabled = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(terminalRenderer);

        var table = new GameObject("Repair Table", typeof(SpriteRenderer), typeof(BoxCollider2D));
        table.transform.position = new Vector3(-3f, 1.05f, 0f);
        var renderer = table.GetComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (renderer.sprite == null)
            throw new InvalidOperationException("Repair table texture did not import as a sprite.");
        renderer.sharedMaterial = terminalRenderer.sharedMaterial;
        renderer.sortingLayerID = terminalRenderer.sortingLayerID;
        renderer.sortingOrder = 7;
        var collider = table.GetComponent<BoxCollider2D>();
        collider.size = new Vector2(1.5f, 0.3f);
        collider.offset = new Vector2(0f, 0.15f);
        collider.edgeRadius = 0.02f;

        var canister = AssetDatabase.LoadAssetAtPath<Sprite>(CanisterPath);
        if (canister == null)
            throw new InvalidOperationException("Oxygen canister texture did not import as a sprite.");
        foreach (var pickup in roots.SelectMany(root => root.GetComponentsInChildren<Level2RoomPickup>(true)))
        {
            if (pickup.itemName != "O2 Canister") continue;
            pickup.icon = canister;
            pickup.GetComponent<SpriteRenderer>().sprite = canister;
        }
        var bonus = roots.Single(root => root.name == "Fate Bonus Oxygen Canister");
        bonus.transform.position = new Vector3(-3.8f, -2.3f, 0f);
        var inventoryBar = new SerializedObject(data.FindProperty("sharedInventoryBar").objectReferenceValue);
        inventoryBar.FindProperty("canisterIcon").objectReferenceValue = canister.texture;
        inventoryBar.ApplyModifiedPropertiesWithoutUndo();
        var slotIcons = inventoryBar.FindProperty("icons");
        float iconAspect = (float)canister.texture.width / canister.texture.height;
        for (int i = 0; i < slotIcons.arraySize; i++)
        {
            var icon = (RawImage)slotIcons.GetArrayElementAtIndex(i).objectReferenceValue;
            var rect = icon.rectTransform;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rect.rect.height * iconAspect);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
        }

        var status = (TMP_Text)data.FindProperty("statusLabel").objectReferenceValue;
        var prompt = new GameObject("Interaction Prompt", typeof(RectTransform), typeof(TextMeshPro));
        prompt.transform.SetParent(table.transform, false);
        prompt.transform.localPosition = new Vector3(0f, 0.77f, 0f);
        var label = prompt.GetComponent<TextMeshPro>();
        label.rectTransform.sizeDelta = new Vector2(4f, 0.4f);
        label.font = status.font;
        label.fontSize = 2.5f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(207, 255, 236, 255);
        label.fontStyle = FontStyles.Bold;
        label.text = "E  /  USE REPAIR TABLE";
        label.GetComponent<MeshRenderer>().sortingOrder = 11;
        prompt.SetActive(false);

        data.FindProperty("terminal").objectReferenceValue = table.transform;
        data.FindProperty("repairTablePrompt").objectReferenceValue = label;
        data.ApplyModifiedPropertiesWithoutUndo();

        var texts = roots.SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true)).ToArray();
        Replace(texts, "RESTORE THE TERMINAL", "REPAIR THE POWER CELL");
        Replace(texts, "Match all six pairs.", "Repair table on the left.");
        Replace(texts, "Match the Patterns", "Repair the Power Cell");
        Replace(texts, "Match all six pairs before your oxygen runs out.",
            "Walk left to the repair table and press E. Match six pairs to reconnect the power cell before your oxygen runs out.", true);
        Replace(texts, "SIGNALS RESTORED!", "POWER CELL ONLINE!");
        Replace(texts, "Choose two cards with the same pattern.", "Match two component tiles to reconnect a circuit.");

        var puzzle = (GameObject)data.FindProperty("puzzleContent").objectReferenceValue;
        var board = puzzle.GetComponentsInChildren<Image>(true).Single(image => image.name == "Pattern Terminal");
        board.gameObject.name = "Repair Board";
        board.color = new Color32(214, 239, 239, 255);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the copied scene.");
        Debug.Log("REPAIR TABLE SCENE SAVED");
    }

    private static void ExtendWall(GameObject[] roots, string name, Vector2 worldExtension)
    {
        var wall = roots.Single(root => root.name == name).GetComponent<BoxCollider2D>();
        Vector2 extension = wall.transform.InverseTransformVector(worldExtension);
        wall.size += new Vector2(Mathf.Abs(extension.x), Mathf.Abs(extension.y));
        wall.offset += extension * .5f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(wall);
    }

    private static void Replace(TMP_Text[] texts, string before, string after, bool prefix = false)
    {
        var text = texts.Single(label => prefix ? label.text.StartsWith(before, StringComparison.Ordinal) : label.text == before);
        text.text = after;
        EditorUtility.SetDirty(text);
        PrefabUtility.RecordPrefabInstancePropertyModifications(text);
    }
}
