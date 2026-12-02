using System;
using UnityEngine;
using UnityEngine.UIElements;

// Owns presentation only. Gameplay and scene loading stay in the host component.
public sealed class AstryxMainMenuView : IDisposable
{
    readonly VisualElement root;
    readonly VisualElement home;
    readonly VisualElement modal;
    readonly VisualElement[] pages;
    readonly Action start;
    readonly Action quit;
    readonly Action<float> volumeChanged;
    readonly IVisualElementScheduledItem animation;
    Button returnFocus;
    float phase;
    bool reducedMotion;
    public bool IsModalOpen => !modal.ClassListContains("hidden");

    public AstryxMainMenuView(VisualElement root, Action start, Action quit,
        Action<float> volumeChanged, float initialVolume, Action startLevelTwo = null, bool initialReducedMotion = false, Action<bool> motionChanged = null, Action startLevelThree = null, Action startLevelFour = null)
    {
        this.root = root;
        this.start = start;
        this.quit = quit;
        this.volumeChanged = volumeChanged;
        home = root.Q("home");
        modal = root.Q("modal");
        pages = new[] { root.Q("controls-content"), root.Q("settings-content"),
            root.Q("credits-content"), root.Q("quit-content"), root.Q("missions-content") };
        Bind("start-mission", () => this.start?.Invoke());
        Bind("level-select", () => Open(4, "Choose your level", "level-select"));
        Bind("mission-one", () => this.start?.Invoke());
        Bind("mission-two", () => startLevelTwo?.Invoke());
        Bind("mission-three", () => startLevelThree?.Invoke());
        Bind("mission-four", () => startLevelFour?.Invoke());
        Bind("how-to-play", () => Open(0, "How to play", "how-to-play"));
        Bind("settings", () => Open(1, "Settings", "settings"));
        Bind("credits", () => Open(2, "The crew behind Astryx", "credits"));
        Bind("quit", () => Open(3, "Leaving so soon?", "quit"));
        Bind("confirm-quit", () => this.quit?.Invoke());
        Bind("back", Back);
        var slider = root.Q<Slider>("volume");
        slider.SetValueWithoutNotify(Mathf.Clamp01(initialVolume) * 100f);
        UpdateVolumeLabel(slider.value);
        slider.RegisterValueChangedCallback(evt => {
            UpdateVolumeLabel(evt.newValue);
            this.volumeChanged?.Invoke(evt.newValue / 100f);
        });
        reducedMotion = initialReducedMotion;
        root.Q<Toggle>("reduce-motion").SetValueWithoutNotify(reducedMotion);
        root.Q<Toggle>("reduce-motion").RegisterValueChangedCallback(evt => {
            reducedMotion = evt.newValue;
            motionChanged?.Invoke(reducedMotion);
            if (reducedMotion) root.Q("astronaut-art").style.translate = new Translate(0, 0, 0);
        });
        root.RegisterCallback<KeyDownEvent>(OnKeyDown);
        root.RegisterCallback<NavigationCancelEvent>(OnCancel);
        root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        animation = root.schedule.Execute(Animate).Every(33);
        root.schedule.Execute(() => root.Q<Button>("start-mission").Focus());
    }

    void Bind(string name, Action action) => root.Q<Button>(name).clicked += action;
    void UpdateVolumeLabel(float value) => root.Q<Label>("volume-value").text = Mathf.RoundToInt(value) + "%";
    void Animate()
    {
        if (reducedMotion || IsModalOpen) return;
        phase += 0.035f;
        root.Q("astronaut-art").style.translate = new Translate(0, Mathf.Sin(phase) * 7f, 0);
    }
    void OnGeometryChanged(GeometryChangedEvent evt) =>
        UpdateLayout();
    void UpdateLayout()
    {
        var menu = root.Q("main-menu");
        menu.EnableInClassList("compact", root.resolvedStyle.width < 1400);
        menu.EnableInClassList("narrow", root.resolvedStyle.width < 1200);
    }
    void OnKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode != KeyCode.Escape || !IsModalOpen) return;
        Back(); evt.StopPropagation();
    }
    void OnCancel(NavigationCancelEvent evt)
    {
        if (!IsModalOpen) return;
        Back(); evt.StopPropagation();
    }
    void Open(int page, string title, string source)
    {
        returnFocus = root.Q<Button>(source);
        for (int i = 0; i < pages.Length; i++) pages[i].EnableInClassList("hidden", i != page);
        root.Q<Label>("modal-title").text = title;
        root.Q<Label>("menu-status").text = "";
        modal.RemoveFromClassList("hidden");
        home.SetEnabled(false);
        root.Q<ScrollView>("modal-scroll").scrollOffset = Vector2.zero;
        if (page == 1) root.Q<Slider>("volume").Focus();
        else if (page == 4) root.Q<Button>("mission-one").Focus();
        else root.Q<Button>("back").Focus();
    }
    public void Back()
    {
        if (!IsModalOpen) return;
        modal.AddToClassList("hidden");
        home.SetEnabled(true);
        returnFocus?.Focus();
    }
    public void ShowStatus(string text)
    {
        var label = root.Q<Label>(IsModalOpen ? "menu-status" : "home-status");
        label.text = text;
        if (!IsModalOpen) label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
    }
    public void SetStarting(bool starting)
    {
        root.Q<Button>("start-mission").SetEnabled(!starting);
        root.Q<Button>("level-select").SetEnabled(!starting);
        root.Q<Button>("back").SetEnabled(!starting);
        root.Q<Button>("mission-one").SetEnabled(!starting);
        root.Q<Button>("mission-two").SetEnabled(!starting);
        root.Q<Button>("mission-three").SetEnabled(!starting);
        root.Q<Button>("mission-four").SetEnabled(!starting);
        root.Q<Button>("start-mission").text = starting ? "LAUNCHING…" : "START GAME    →";
    }
    public void Dispose()
    {
        animation.Pause();
        root.UnregisterCallback<KeyDownEvent>(OnKeyDown);
        root.UnregisterCallback<NavigationCancelEvent>(OnCancel);
        root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        // The host destroys the owned visual tree, including all button/value callbacks.
    }
}
