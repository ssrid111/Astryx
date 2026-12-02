using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public static class BuildSharedGameplayUI
{
    public const string AssetsPath="Assets/Resources/AstryxGameplayUI.asset";
    [MenuItem("Tools/Astryx/Shared UI/Update Toolkit Asset References")]
    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
        var assets=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>(AssetsPath);
        if(assets==null){assets=ScriptableObject.CreateInstance<GameplayUIAssets>();AssetDatabase.CreateAsset(assets,AssetsPath);}
        assets.shell=AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Scripts/Runtime/Astryx.uxml");
        assets.screens=AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Scripts/UI/Shared/GameplayScreens.uxml");
        assets.panelSettings=AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Settings/AstryxPanelSettings.asset");
        EditorUtility.SetDirty(assets);AssetDatabase.SaveAssets();
        if(assets.shell==null||assets.screens==null||assets.panelSettings==null)throw new System.InvalidOperationException("Shared UI references are incomplete.");
        Debug.Log("SHARED GAMEPLAY UI ASSETS READY: all gameplay levels use the existing Astryx shell, art and shared Toolkit styles.");
    }
}
