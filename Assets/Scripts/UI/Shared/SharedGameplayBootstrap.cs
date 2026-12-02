using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

public static class SharedGameplayBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install(){SceneManager.sceneLoaded-=Attach;SceneManager.sceneLoaded+=Attach;}
    static void Attach(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!=AstryxSceneFlow.LevelOne&&scene.name!=AstryxSceneFlow.LevelTwo&&scene.name!=AstryxSceneFlow.LevelThree&&scene.name!=AstryxSceneFlow.LevelFour)return;
        // Presentation is silent by request; keep teammates' audio assets and gameplay code intact.
        foreach(var sceneRoot in scene.GetRootGameObjects())foreach(var audio in sceneRoot.GetComponentsInChildren<AudioSource>(true)){audio.mute=true;audio.Stop();}
        if(scene.name==AstryxSceneFlow.LevelFour)return;
        var assets=Resources.Load<GameplayUIAssets>("AstryxGameplayUI");
        if(assets==null||assets.shell==null||assets.screens==null||assets.panelSettings==null){Debug.LogError("Shared Astryx UI assets are missing. Keeping the existing UI.");return;}
        var roots=scene.GetRootGameObjects();
        var levelTwo=roots.SelectMany(r=>r.GetComponentsInChildren<SwethaLevel2UI>(true)).FirstOrDefault(c=>c.enabled);
        var original=roots.SelectMany(r=>r.GetComponentsInChildren<AstryxUI>(true)).FirstOrDefault(c=>c.enabled);
        if(levelTwo==null&&original==null)return;
        var host=new GameObject("Shared Astryx UI Toolkit");host.SetActive(false);SceneManager.MoveGameObjectToScene(host,scene);
        var doc=host.AddComponent<UIDocument>();doc.visualTreeAsset=assets.shell;doc.panelSettings=assets.panelSettings;doc.sortingOrder=20;
        var view=host.AddComponent<SharedGameplayUI>();view.Configure(original,levelTwo,assets.screens);
        host.SetActive(true);
        if(view.Root==null)return;
        foreach(var canvas in roots.SelectMany(r=>r.GetComponentsInChildren<Canvas>(true)))canvas.enabled=false;
        // Use Toolkit's runtime input routing; hidden legacy Selectables must not also receive Enter.
        foreach(var events in roots.SelectMany(r=>r.GetComponentsInChildren<EventSystem>(true)))events.enabled=false;
    }
}
