using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using JetBrains.Annotations;
using More_World_Locations_AIO.Managers;
using More_World_Locations_AIO.tutorials;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace More_World_Locations_AIO;

[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Awake))]
public static class LoadPortUI
{
    [UsedImplicitly]
    private static void Postfix(InventoryGui __instance)
    {
        GameObject? panel = AssetBundleManager.LoadAsset<GameObject>("portbundle", "PortUI");
        if (panel == null)
        {
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogDebug("PortUI is null");
            return;
        }
        
        GameObject craftingPanel = __instance.m_crafting.gameObject;
        if (craftingPanel == null)
        {
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogDebug("CraftingPanel is null");
            return;
        }
        PortUI._tooltipPrefab = craftingPanel.GetComponentInChildren<UITooltip>().m_tooltipPrefab;
        GameObject? go = Object.Instantiate(panel, __instance.transform.parent.Find("HUD"));
        go.name = "PortUI";
        go.AddComponent<PortUI>();
        Text[]? panelTexts = go.GetComponentsInChildren<Text>(true);
        Text[]? listItemTexts = PortUI.ListItem.GetComponentsInChildren<Text>(true);
        
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Selected", "selected_frame/selected (1)");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/bkg", "Bkg");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/TitlePanel/BraidLineHorisontalMedium (1)", "TitlePanel/BraidLineHorisontalMedium (1)");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/TitlePanel/BraidLineHorisontalMedium (2)", "TitlePanel/BraidLineHorisontalMedium (2)");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Port", "TabsButtons/Craft");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Port/Selected", "TabsButtons/Craft/Selected");
        go.CopyButtonState(craftingPanel, "Panel/Tabs/Port", "TabsButtons/Craft");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Shipment", "TabsButtons/Craft");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Shipment/Selected", "TabsButtons/Craft/Selected");
        go.CopyButtonState(craftingPanel, "Panel/Tabs/Shipment", "TabsButtons/Craft");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Delivery", "TabsButtons/Craft");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Delivery/Selected", "TabsButtons/Craft/Selected");
        go.CopyButtonState(craftingPanel, "Panel/Tabs/Delivery", "TabsButtons/Craft");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Manifests", "TabsButtons/Craft");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Manifests/Selected", "TabsButtons/Craft/Selected");
        go.CopyButtonState(craftingPanel, "Panel/Tabs/Manifests", "TabsButtons/Craft");
        
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Teleport", "TabsButtons/Craft");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Tabs/Teleport/Selected", "TabsButtons/Craft/Selected");
        go.CopyButtonState(craftingPanel, "Panel/Tabs/Teleport", "TabsButtons/Craft");
        
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Separator", "TabsButtons/TabBorder");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/LeftPanel/Viewport", "RecipeList/Recipes");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description", "Decription");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Icon", "Decription/Icon");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/SendButton", "Decription/craft_button_panel/CraftButton");
        go.CopyButtonState(craftingPanel, "Panel/Description/SendButton", "Decription/craft_button_panel/CraftButton");
        
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/1", "Decription/requirements/res_bkg");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/2", "Decription/requirements/res_bkg");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/3", "Decription/requirements/res_bkg");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/4", "Decription/requirements/res_bkg");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/1/Icon", "Decription/requirements/res_bkg/res_icon");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/2/Icon", "Decription/requirements/res_bkg/res_icon");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/3/Icon", "Decription/requirements/res_bkg/res_icon");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/4/Icon", "Decription/requirements/res_bkg/res_icon");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/level", "Decription/requirements/level");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/Description/Requirements/level/MinLevel", "Decription/requirements/level/MinLevel");
        
        go.CopySpriteAndMaterial(craftingPanel, "Panel/HowToButton", "RepairButton");
        go.CopyButtonState(craftingPanel, "Panel/HowToButton", "RepairButton");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/HowToButton/Glow", "RepairButton/Glow");
        go.CopySpriteAndMaterial(craftingPanel, "Panel/RepairSimple", "RepairSimple");
        // Setup anchor-relative positioning (top-right corner)
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = PortUI.PanelOffsetConfig?.Value ?? new Vector2(-160f, -230f);
        PortUI.ListItem.CopySpriteAndMaterial(craftingPanel, "Icon", "RecipeList/Recipes/RecipeElement/icon");
        
        GameObject? sfx = craftingPanel.GetComponentInChildren<ButtonSfx>().m_sfxPrefab;
        foreach (var component in go.GetComponentsInChildren<ButtonSfx>(true)) component.m_sfxPrefab = sfx;
        FontManager.SetFont(panelTexts);
        FontManager.SetFont(listItemTexts);
    }
}


[HarmonyPatch(typeof(Player), nameof(Player.TakeInput))]
public static class PlayerTakeInput_Patch
{
    [UsedImplicitly]
    private static void Postfix(ref bool __result)
    {
        __result &= !PortUI.IsVisible() && !DiceWindow.Visible && !BridgePanel.Visible;
    } 
}

[HarmonyPatch(typeof(PlayerController), nameof(PlayerController.InInventoryEtc))]
public static class PlayerController_InInventoryEtc_Patch
{
    [UsedImplicitly]
    private static void Postfix(ref bool __result)
    {
        __result |= PortUI.IsVisible() || DiceWindow.Visible || BridgePanel.Visible;
    }
}

[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.IsVisible))]
public static class InventoryGui_IsVisible_Patch
{
    [UsedImplicitly]
    private static void Postfix(ref bool __result)
    {
        __result |= PortUI.IsVisible() || DiceWindow.Visible || BridgePanel.Visible;
    }
}

// Vanilla opens the inventory on Y from InventoryGui.Update without regard for this panel, and
// that Update may run before the panel's own. Reading the pad from a prefix on it wins the race,
// so the press is consumed as a favorite toggle before the inventory ever sees it.
[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Update))]
public static class InventoryGui_Update_Patch
{
    [UsedImplicitly]
    private static void Prefix()
    {
        PortUI.instance?.HandleGamepadInput();
        DiceWindow.HandleInput();
        BridgePanel.HandleInput();
    }
}

public class PortUI : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
{
    public enum BackgroundOption { Opaque, Transparent }

    internal static readonly GameObject ListItem = AssetBundleManager.LoadAsset<GameObject>("portbundle", "ListItem")!;
    internal static GameObject? _tooltipPrefab;
    internal static ConfigEntry<BackgroundOption>? BkgOption;
    public static ConfigEntry<Vector3>? PanelPositionConfig;  // legacy, unused
    public static ConfigEntry<Vector2>? PanelOffsetConfig;    // new anchor-relative offset
    public static ConfigEntry<PortInit.Toggle>? UseTeleportTab;
    public static ConfigEntry<float>? TeleportCostPerMeter;
    
    public static PortUI? instance;
    private static Minimap.PinData? m_tempPin; // let's keep this static so we only ever have one port pin on the map
    
    // fields set on awake, shouldn't change after
    private float m_leftListMinHeight;
    private static Sprite? m_defaultIcon;
    private float m_listItemHeight;
    
    private RectTransform m_rect = null!;
    private Image Selected = null!;
    private Image Background = null!;
    private Image HelpBackground = null!;
    private GameObject Darken = null!;
    private Text Topic = null!;
    private Tab PortTab = null!;
    private Tab ShipmentTab = null!;
    private Tab DeliveryTab = null!;
    private Tab ManifestTab = null!;
    private Tab TeleportTab = null!;
    private VerticalLayoutGroup LeftPanelLayout = null!;
    private RectTransform LeftPanelRoot = null!;
    private Image Icon = null!;
    private Button MainButton = null!;
    private HowTo Help = null!;
    private Text MainButtonText = null!;
    private RightPanel Description = null!;
    private Requirement Requirements = null!;
    private readonly List<TempListItem> m_tempListItems = new();
    private readonly List<Tab> Tabs = new();

    public Port? m_currentPort;
    private Port.PortInfo? m_selectedDestination;
    public Shipment? m_selectedDelivery;
    private Manifest? m_selectedManifest;
    
    private TabOption m_currentTab = TabOption.Ports;
    private float m_portPinTimer;
    private int m_session;

    private Action<float>? OnUpdate;
    private Action? OnSentShipment;

    // Gamepad navigation: the list is walked with the d-pad / left stick, tabs with the bumpers,
    // and every action currently available is spelled out with a controller glyph in the hint bar.
    private int m_gamepadIndex = -1;
    private int m_shownFrame = -1;
    private int m_gamepadFrame = -1;
    private ScrollRect? m_leftScroll;
    private ControllerHints.HintBar? m_hints;

    private enum TabOption
    {
        Ports, Shipments, Delivery, Manifest, Teleport
    }
    
    public void Awake()
    {
        instance = this;
        m_listItemHeight = ListItem.GetComponent<RectTransform>().sizeDelta.y;
        m_rect = GetComponent<RectTransform>();
        Selected = transform.Find("Panel/Selected").GetComponent<Image>();
        Background = transform.Find("Panel/bkg").GetComponent<Image>();
        HelpBackground = transform.Find("Panel/RepairSimple").GetComponent<Image>();
        Darken = transform.Find("Panel/darken").gameObject;
        Topic = transform.Find("Panel/TitlePanel/topic").GetComponent<Text>();
        Icon  = transform.Find("Panel/Description/Icon").GetComponent<Image>();
        MainButton = transform.Find("Panel/Description/SendButton").GetComponent<Button>();
        MainButtonText =  transform.Find("Panel/Description/SendButton/Text").GetComponent<Text>();
        Help = new HowTo(transform.Find("Panel/HowToButton"));
        PortTab = new Tab(transform.Find("Panel/Tabs/Port"));
        ShipmentTab = new Tab(transform.Find("Panel/Tabs/Shipment"));
        DeliveryTab = new Tab(transform.Find("Panel/Tabs/Delivery"));
        ManifestTab = new Tab(transform.Find("Panel/Tabs/Manifests"));
        TeleportTab = new Tab(transform.Find("Panel/Tabs/Teleport"));
        LeftPanelRoot =  transform.Find("Panel/LeftPanel/Viewport/ListRoot").GetComponent<RectTransform>();
        m_leftListMinHeight = LeftPanelRoot.sizeDelta.y;
        LeftPanelLayout = LeftPanelRoot.GetComponent<VerticalLayoutGroup>();
        Description = new RightPanel(
            transform.Find("Panel/Description/Name").GetComponent<Text>(), 
            transform.Find("Panel/Description/Body/Viewport/Text").GetComponent<Text>(), 
            transform.Find("Panel/Description/MapButton").GetComponent<Button>());
        Requirements = new Requirement(transform.Find("Panel/Description/Requirements").gameObject);
        Requirements.Add(transform.Find("Panel/Description/Requirements/1"));
        Requirements.Add(transform.Find("Panel/Description/Requirements/2"));
        Requirements.Add(transform.Find("Panel/Description/Requirements/3"));
        Requirements.Add(transform.Find("Panel/Description/Requirements/4"));
        Requirements.level.Icon = transform.Find("Panel/Description/Requirements/level/MinLevel").GetComponent<Image>();
        Requirements.level.Label = transform.Find("Panel/Description/Requirements/level/MinLevel/Text").GetComponent<Text>();

        m_defaultIcon = Icon.sprite;
        PortTab.SetButton(OnPortTab);
        ShipmentTab.SetButton(OnShipmentTab);
        DeliveryTab.SetButton(OnDeliveryTab);
        ManifestTab.SetButton(OnManifestTab);
        TeleportTab.SetButton(OnTeleportTab);
        MainButton.onClick.AddListener(OnMainButton);
        Description.SetMapButton(OnMapButton);
        
        PortTab.SetLabel(LocalKeys.Port);
        PortTab.SetTooltip(LocalKeys.PortTooltip);
        ShipmentTab.SetLabel(LocalKeys.Shipments);
        ShipmentTab.SetTooltip(LocalKeys.ShipmentTooltip);
        DeliveryTab.SetLabel(LocalKeys.Deliveries);
        DeliveryTab.SetTooltip(LocalKeys.DeliveryTooltip);
        ManifestTab.SetLabel(LocalKeys.Manifest);
        ManifestTab.SetTooltip(LocalKeys.ManifestTooltip);
        TeleportTab.SetLabel(LocalKeys.Teleport);
        TeleportTab.SetTooltip(LocalKeys.TeleportTooltip);
        transform.Find("Panel/Description/MapButton/Text").GetComponent<Text>().text = Localization.instance.Localize(LocalKeys.OpenMap);
        Help.SetButton(OnHelp);
        Help.SetGlow(false);
        Requirements.SetActive(false);
        
        SetBackground(BkgOption?.Value ?? BackgroundOption.Opaque);
        // Apply saved offset if available (anchors already set at instantiation)
        if (PanelOffsetConfig != null)
            m_rect.anchoredPosition = PanelOffsetConfig.Value;
        TeleportTab.Enable(UseTeleportTab?.Value is PortInit.Toggle.On);
        m_leftScroll = LeftPanelRoot.GetComponentInParent<ScrollRect>();
        DisableButtonNavigation();
        BuildHintBar();
        Hide();
    }

    public void Update()
    {
        float dt = Time.deltaTime;
        OnUpdate?.Invoke(dt);
        m_portPinTimer -= dt;
        if (m_portPinTimer <= 0.0f && m_tempPin != null)
        {
            Minimap.instance.RemovePin(m_tempPin);
        }
        UpdateHints(dt);
        // The frame the panel was (re)opened on may still carry the press that closed the port map.
        if (Time.frameCount == m_shownFrame) return;
        // The teleport confirmation owns the input while it is up.
        if (PortMap.Confirming) return;
        if (ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetKeyDown(KeyCode.Tab))
        {
            Hide();
            return;
        }
        HandleGamepadInput();
    }

    public void OnDestroy()
    {
        m_hints?.Destroy();
        m_hints = null;
        instance = null;
    }

    // ------------------------------------------------------------------ gamepad

    private bool TeleportEnabled => UseTeleportTab?.Value is PortInit.Toggle.On;

    // Unity's event system would otherwise walk the buttons with the d-pad and submit them on A,
    // doubling up on the explicit handling below.
    private void DisableButtonNavigation()
    {
        foreach (Selectable selectable in GetComponentsInChildren<Selectable>(true))
        {
            Navigation navigation = selectable.navigation;
            navigation.mode = Navigation.Mode.None;
            selectable.navigation = navigation;
        }
    }

    // Runs once per frame, from whichever of this panel's Update and the InventoryGui prefix is first.
    internal void HandleGamepadInput()
    {
        if (!IsVisible() || !ZInput.IsGamepadActive() || PortMap.Confirming) return;
        if (Time.frameCount == m_shownFrame || Time.frameCount == m_gamepadFrame) return;
        m_gamepadFrame = Time.frameCount;
        HandleGamepad();
    }

    private void HandleGamepad()
    {
        if (ZInput.GetButtonDown("JoyButtonB"))
        {
            ControllerHints.Consume("JoyButtonB");
            Hide();
            return;
        }
        if (ZInput.GetButtonDown("JoyTabLeft")) CycleTab(-1);
        else if (ZInput.GetButtonDown("JoyTabRight")) CycleTab(1);
        else if (ZInput.GetButtonDown("JoyDPadDown") || ZInput.GetButtonDown("JoyLStickDown")) MoveSelection(1);
        else if (ZInput.GetButtonDown("JoyDPadUp") || ZInput.GetButtonDown("JoyLStickUp")) MoveSelection(-1);
        else if (ZInput.GetButtonDown("JoyButtonA"))
        {
            ControllerHints.Consume("JoyButtonA");
            if (MainButton.interactable) OnMainButton();
        }
        else if (ZInput.GetButtonDown("JoyButtonX"))
        {
            ControllerHints.Consume("JoyButtonX");
            if (TeleportEnabled) OnTeleportTab();
        }
        else if (ZInput.GetButtonDown("JoyButtonY"))
        {
            ControllerHints.Consume("JoyButtonY");
            Description.ToggleFavorite();
        }

        float stick = ZInput.GetJoyRightStickY();
        if (Mathf.Abs(stick) > 0.2f) Description.Scroll(stick * Time.deltaTime);
    }

    // Bumpers walk the enabled tabs in the order they are drawn, then the help page. The teleport
    // tab is deliberately not in the cycle: it opens the port map, so it has its own button.
    private void CycleTab(int direction)
    {
        List<(Tab tab, Action select)> tabs = new();
        if (PortTab.IsEnabled) tabs.Add((PortTab, OnPortTab));
        if (ShipmentTab.IsEnabled) tabs.Add((ShipmentTab, OnShipmentTab));
        if (DeliveryTab.IsEnabled) tabs.Add((DeliveryTab, OnDeliveryTab));
        if (ManifestTab.IsEnabled) tabs.Add((ManifestTab, OnManifestTab));
        // Without a map the teleport tab is an ordinary list tab and joins the cycle.
        if (TeleportTab.IsEnabled && !PortMap.Available) tabs.Add((TeleportTab, OnTeleportTab));
        tabs.Sort((a, b) => a.tab.SiblingIndex.CompareTo(b.tab.SiblingIndex));
        int count = tabs.Count + 1; // + help
        int current = tabs.FindIndex(entry => entry.tab.IsSelected);
        if (current < 0) current = Help.IsGlowing ? tabs.Count : 0;
        int next = (current + direction + count) % count;
        if (next == tabs.Count) OnHelp();
        else tabs[next].select();
    }

    private void MoveSelection(int direction)
    {
        if (m_tempListItems.Count == 0) return;
        // Port lists are re-ordered by sibling index after sorting, so walk them in visual order.
        List<TempListItem> items = m_tempListItems.OrderBy(item => item.SiblingIndex).ToList();
        if (m_gamepadIndex < 0) m_gamepadIndex = direction > 0 ? 0 : items.Count - 1;
        else m_gamepadIndex = Mathf.Clamp(m_gamepadIndex + direction, 0, items.Count - 1);
        items[m_gamepadIndex].Select();
        EnsureItemVisible(m_gamepadIndex);
    }

    private void EnsureItemVisible(int index)
    {
        if (m_leftScroll == null || m_leftScroll.viewport == null) return;
        float stride = m_listItemHeight + LeftPanelLayout.spacing;
        float contentHeight = LeftPanelRoot.sizeDelta.y;
        float viewportHeight = m_leftScroll.viewport.rect.height;
        float overflow = contentHeight - viewportHeight;
        if (overflow <= 0f) return;
        float top = index * stride;
        float bottom = top + m_listItemHeight;
        float scrollTop = (1f - m_leftScroll.verticalNormalizedPosition) * overflow;
        if (top < scrollTop) scrollTop = top;
        else if (bottom > scrollTop + viewportHeight) scrollTop = bottom - viewportHeight;
        m_leftScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(scrollTop / overflow);
    }

    private void BuildHintBar()
    {
        Transform? panel = transform.Find("Panel");
        m_hints = new ControllerHints.HintBar(panel != null ? panel : transform, "GamepadHints", 17f, horizontal: true, spacing: 18f);
        RectTransform rect = m_hints.Rect;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(10f, -8f);
        m_hints.SetVisible(false);
    }

    private void UpdateHints(float dt)
    {
        if (m_hints == null) return;
        bool show = ZInput.IsGamepadActive();
        m_hints.SetVisible(show);
        TeleportTab.SetGlyph(show && TeleportEnabled ? ControllerHints.ButtonX : null);
        if (!show) return;
        List<string> hints = new()
        {
            ControllerHints.Format(ControllerHints.Glyphs(ControllerHints.LeftBumper, ControllerHints.RightBumper), LocalKeys.HintTabs),
            ControllerHints.Format(ControllerHints.Glyphs(ControllerHints.DPadUp, ControllerHints.DPadDown), LocalKeys.HintSelect),
        };
        if (MainButton.interactable) hints.Add(ControllerHints.Format(ControllerHints.ButtonA, MainButtonText.text));
        if (Description.MapInfo != null) hints.Add(ControllerHints.Format(ControllerHints.ButtonY, Description.IsFavorite ? LocalKeys.RemoveFavorite : LocalKeys.AddFavorite));
        hints.Add(ControllerHints.Format(ControllerHints.ButtonB, LocalKeys.HintClose));
        m_hints.Set(hints);
        m_hints.Update(dt);
    }

    public static bool IsVisible() => instance != null && instance.gameObject.activeInHierarchy;

    public void Hide()
    {
        m_session++;
        gameObject.SetActive(false);
        OnUpdate = null;
        OnSentShipment = null;
        ShipmentManager.OnShipmentsUpdated -= OnShipmentsRefreshed;
    }

    public static void OnBackgroundOptionChange(object sender, EventArgs args)
    {
        if (instance == null) return;
        if (sender is not ConfigEntry<BackgroundOption> option) return;
        instance.SetBackground(option.Value);
    }

    public void SetBackground(BackgroundOption option)
    {
        switch (option)
        {
            case BackgroundOption.Opaque:
                Background.gameObject.SetActive(true);
                HelpBackground.gameObject.SetActive(true);
                Darken.SetActive(false);
                break;
            case BackgroundOption.Transparent:
                Background.gameObject.SetActive(false);
                HelpBackground.gameObject.SetActive(false);
                Darken.SetActive(true);
                break;
        }
    }

    public static void OnPanelPositionConfigChange(object sender, EventArgs args)
    {
        if (PortUI.instance == null) return;
        if (sender is not ConfigEntry<Vector3> config) return;
        instance.SetPanelPosition(config.Value);
    }

    public void SetPanelPosition(Vector3 pos) => transform.position = pos;

    public static void OnUseTeleportTabChange(object sender, EventArgs args)
    {
        if (instance == null) return;
        if (sender is not ConfigEntry<PortInit.Toggle> config) return;
        instance.TeleportTab.Enable(config.Value is PortInit.Toggle.On);
    }

    public void OnMapButton()
    {
        if (Description.MapInfo == null || !Minimap.instance) return;
        Vector3 pos = Description.MapInfo.position;
        Hide();
        if (m_tempPin != null)
        {
            Minimap.instance.RemovePin(m_tempPin);
        }
        Minimap.PinData? pin = Minimap.instance.AddPin(pos, Minimap.PinType.Icon2, Description.MapInfo.portID.Name, false, false);
        Minimap.instance.ShowPointOnMap(pos);
        m_tempPin = pin;
        m_portPinTimer = 300f;
    }
    public void SetTopic(string topic) => Topic.text = Localization.instance.Localize(topic);
    
    public void SetMainButtonText(string text) => MainButtonText.text = Localization.instance.Localize(text);
    
    public void Show(Port port)
    {
        if (ShipmentManager.instance == null) return;
        m_session++;
        m_shownFrame = Time.frameCount;
        m_gamepadIndex = -1;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        m_currentPort = port;
        gameObject.SetActive(true);
        PortTab.SetSelected(true);
        SetTopic(m_currentPort.m_name);
        Description.ResetDescription();
        m_currentTab = TabOption.Ports;
        PortTab.SetSelected(true);
        LoadPorts();
        ResizeLeftList();
        SetMainButtonText(LocalKeys.Exit);
        Requirements.SetActive(false);
        m_selectedDestination = null;
        Description.ResetDescription();
        Icon.sprite = m_defaultIcon;
        MainButton.interactable = true;
        OnUpdate = null;
        Help.SetGlow(false);
        Help.SetIcon(Minimap.instance.GetSprite(Minimap.PinType.Hildir1));
        ShipmentManager.OnShipmentsUpdated += OnShipmentsRefreshed;
    }

    public void OnHelp()
    {
        Tab.SetAllSelected(false);
        Help.SetGlow(true);
        LoadTutorials();
        SetMainButtonText(LocalKeys.Exit);
        m_selectedDestination = null;
        m_selectedManifest = null;
        Description.ResetDescription();
        MainButton.interactable = true;
        Requirements.SetActive(false);
        Icon.sprite = m_defaultIcon;
        OnUpdate = null;
    }
    public void OnManifestTab()
    {
        m_currentTab = TabOption.Manifest;
        if (ManifestTab.IsSelected) return;
        ManifestTab.SetSelected(true);
        LoadManifests();
        SetMainButtonText(LocalKeys.Purchase);
        m_selectedDestination = null;
        Description.ResetDescription();
        MainButton.interactable = false;
        Requirements.SetActive(false);
        Icon.sprite = m_defaultIcon;
        OnUpdate = null;
        Help.SetGlow(false);
    }

    public void OnPortTab()
    {
        m_currentTab = TabOption.Ports;
        if (PortTab.IsSelected) return;
        PortTab.SetSelected(true);
        LoadPorts();
        SetMainButtonText(LocalKeys.Exit);
        m_selectedDestination = null;
        m_selectedManifest = null;
        Description.ResetDescription();
        MainButton.interactable = true;
        Requirements.SetActive(false);
        Icon.sprite = m_defaultIcon;
        OnUpdate = null;
        Help.SetGlow(false);
    }

    public void OnShipmentTab()
    {
        m_currentTab = TabOption.Shipments;
        if (ShipmentTab.IsSelected || m_currentPort == null) return;
        ShipmentTab.SetSelected(true);
        LoadShipments();
        SetMainButtonText(LocalKeys.Exit);
        Description.ResetDescription();
        m_selectedDestination = null;
        m_selectedManifest = null;
        MainButton.interactable = true;
        Requirements.SetActive(false);
        Icon.sprite = m_defaultIcon;
        OnUpdate = null;
        Help.SetGlow(false);
    }

    public void OnDeliveryTab()
    {
        m_currentTab = TabOption.Delivery;
        if (DeliveryTab.IsSelected) return;
        DeliveryTab.SetSelected(true);
        LoadDeliveries();
        SetMainButtonText(LocalKeys.OpenDelivery);
        MainButton.interactable = false;
        Description.ResetDescription();
        m_selectedDestination = null;
        m_selectedManifest = null;
        Requirements.SetActive(false);
        Icon.sprite = m_defaultIcon;
        OnUpdate = null;
        Help.SetGlow(false);
    }

    private void OnShipmentsRefreshed()
    {
        if (m_currentTab == TabOption.Shipments) LoadShipments();
        else if (m_currentTab == TabOption.Delivery) LoadDeliveries();
    }

    // The teleport tab is the port map: every discovered port pinned and labeled on the world map,
    // with a favorites sidebar. Closing the map brings this panel back. Worlds and characters that
    // play without a map get the tab as a plain list of ports instead.
    public void OnTeleportTab()
    {
        if (m_currentPort == null) return;
        if (PortMap.Available)
        {
            PortMap.Open(m_currentPort);
            return;
        }
        m_currentTab = TabOption.Teleport;
        if (TeleportTab.IsSelected) return;
        TeleportTab.SetSelected(true);
        LoadTeleportPorts();
        SetMainButtonText(LocalKeys.Teleport);
        m_selectedDestination = null;
        m_selectedManifest = null;
        Description.ResetDescription();
        MainButton.interactable = false;
        Requirements.SetActive(false);
        Icon.sprite = m_defaultIcon;
        OnUpdate = null;
        Help.SetGlow(false);
    }

    private bool CanShip()
    {
        if (m_currentPort == null || !Player.m_localPlayer) return false;
        if (Player.m_localPlayer.NoCostCheat()) return true;
        int cost = m_currentPort.m_containers.GetCost();
        string costItem = ShipmentManager.CurrencyItem?.m_shared.m_name ?? "$item_coins";
        int count = Player.m_localPlayer.GetInventory().CountItems(costItem);
        return count >= cost;
    }

    public void OnMainButton()
    {
        if (m_currentPort == null || !Player.m_localPlayer) return;
        bool changesContainers = (m_currentTab == TabOption.Ports && m_selectedDestination != null) ||
                                 m_currentTab == TabOption.Delivery || m_currentTab == TabOption.Manifest;
        if (!changesContainers)
        {
            ExecuteMainButton();
            return;
        }

        Port port = m_currentPort;
        int session = m_session;
        TabOption tab = m_currentTab;
        Port.PortInfo? destination = m_selectedDestination;
        Shipment? delivery = m_selectedDelivery;
        Manifest? manifest = m_selectedManifest;
        port.RunContainerAction(Player.m_localPlayer,
            () => IsVisible() && m_session == session && m_currentPort == port && m_currentTab == tab &&
                  m_selectedDestination == destination && m_selectedDelivery == delivery && m_selectedManifest == manifest,
            ExecuteMainButton);
    }

    private void ExecuteMainButton()
    {
        if (m_currentPort == null || !Player.m_localPlayer) return;
        switch (m_currentTab)
        {
            case TabOption.Ports:
                // port tab has 2 options, to exit UI, or send shipment
                // depending on state of selected destination
                if (m_selectedDestination == null) Hide();
                else
                {
                    int shipmentCost = m_currentPort.m_containers.GetCost();
                    string currencyItem = ShipmentManager.CurrencyItem?.m_shared.m_name ?? "$item_coins";
                    if (!Player.m_localPlayer.NoCostCheat() &&
                        Player.m_localPlayer.GetInventory().CountItems(currencyItem) < shipmentCost)
                    {
                        Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
                        return;
                    }

                    if (m_currentPort.SendShipment(m_selectedDestination))
                    {
                        if (ZNet.instance && ZNet.instance.IsServer())
                        {
                            m_selectedDestination.Reload();
                        }
                        else ShipmentManager.OnShipmentsUpdated += m_selectedDestination.Reload;
                        if (!Player.m_localPlayer.NoCostCheat() && shipmentCost > 0)
                        {
                            Player.m_localPlayer.GetInventory().RemoveItem(currencyItem, shipmentCost);
                        }
                        m_selectedDestination = null;
                        OnSentShipment?.Invoke();
                    }
                }
                break;
            case TabOption.Shipments:
                Hide();
                break;
            case TabOption.Delivery:
                if (m_selectedDelivery == null) return;
                if (m_currentPort.LoadDelivery(m_selectedDelivery))
                {
                    MainButton.interactable = false;
                    Description.ResetDescription();
                    m_selectedDelivery = null;
                    OnUpdate = null;
                    // should we Hide panel when delivery loaded ??
                }
                break;
            case TabOption.Manifest:
                if (m_selectedManifest == null || !Player.m_localPlayer.HasRequirements(m_selectedManifest)) return;
                if (m_currentPort.SpawnContainer(m_selectedManifest) is {} container)
                {
                    Player.m_localPlayer.Purchase(m_selectedManifest);
                    // reload manifests to visually update list of manifests
                    // with all manifests that are NOT purchased
                    // we do this so there are no duplicate manifests being sent in a single shipment
                    // to not overload delivery
                    Description.ResetDescription();
                    MainButton.interactable = false;
                    Requirements.SetActive(false);
                    Icon.sprite = m_defaultIcon;
                    OnUpdate = null;
                    
                    Player.m_localPlayer.SetLookDir(container.transform.position - Player.m_localPlayer.transform.position, 3.5f);
                    Hide();
                }
                else
                {
                    Player.m_localPlayer.Message(MessageHud.MessageType.Center, LocalKeys.MaximumShipments);
                }
                m_selectedManifest = null;
                break;
            case TabOption.Teleport:
                if (m_selectedDestination == null) return;
                Port.PortInfo destination = m_selectedDestination;
                int session = m_session;
                PortMap.RequestTeleport(destination, () =>
                {
                    Player? player = Player.m_localPlayer;
                    if (player == null || !IsVisible() || m_session != session || m_selectedDestination != destination) return;
                    // Re-checked here: the popup may have been answered after the player lost coins.
                    if (!PortMap.CheckTeleport(player, destination)) return;
                    Hide();
                    // The press that answered the confirmation must not also be read as jump.
                    if (ZInput.IsGamepadActive()) ControllerHints.Consume("JoyButtonA");
                    PortMap.PayAndTeleport(player, destination);
                });
                break;
        }
    }

    public void ResizeLeftList()
    {
        int count = m_tempListItems.Count;
        float padding = LeftPanelLayout.spacing;
        float totalItemHeight = count * m_listItemHeight;
        float totalSpacingHeight = Mathf.Max(0, count - 1) * padding;
        float newHeight = totalItemHeight + totalSpacingHeight;
        LeftPanelRoot.sizeDelta = new Vector2(LeftPanelRoot.sizeDelta.x, Mathf.Max(newHeight, m_leftListMinHeight));
    }

    public void LoadTutorials()
    {
        ClearLeftPanel();
        foreach (PortTutorial? tutorial in PortTutorial.tutorials) AddTutorial(tutorial);
        ResizeLeftList();
    }

    public void LoadPorts()
    {
        ClearLeftPanel();
        foreach (ZDO port in ShipmentManager.GetPorts()) AddPort(port);
        SortPortItems();
        ResizeLeftList();
    }

    // The no-map fallback for the teleport tab: known ports as a list, pick one and confirm.
    public void LoadTeleportPorts()
    {
        ClearLeftPanel();
        foreach (ZDO port in ShipmentManager.GetPorts()) AddTeleportPort(port);
        SortPortItems();
        ResizeLeftList();
    }

    private void AddTeleportPort(ZDO port)
    {
        if (m_currentPort == null || !Player.m_localPlayer) return;
        if (port == m_currentPort.m_view.GetZDO()) return; // do not show current port
        Port.PortInfo info = new Port.PortInfo(port);
        if (!Player.m_localPlayer.IsKnownPort(info.portID)) return;
        if (string.IsNullOrEmpty(info.portID.Name)) return;
        TempListItem item = new TempListItem(Instantiate(ListItem, LeftPanelRoot));
        item.SetIcon(Minimap.instance.GetSprite(Minimap.PinType.Icon4));
        item.PortID = info.portID;
        item.SetLabel($"{info.portID.Name}");
        item.SetButton(() =>
        {
            item.SetSelected(true);
            m_selectedDestination = info;
            Description.SetName($"<color=orange>{info.portID.Name}</color> ({(int)info.GetDistance(Player.m_localPlayer)}m)");
            Description.SetBodyText(info.GetTooltip());
            Description.ShowMapButton(info);
            SetMainButtonText(LocalKeys.Teleport);
            Requirements.SetActive(true);
            Requirements.LoadTeleportCost(GetTeleportRequirements(info));
            Requirements.SetLevel(1.ToString());
            MainButton.interactable = true;
            float timer = 0f;
            OnUpdate = dt =>
            {
                Requirements.Update(dt, Player.m_localPlayer);
                bool shouldUpdate =
                    info.shipments.Any(s => s.State == ShipmentState.InTransit) ||
                    info.deliveries.Any(d => d.State == ShipmentState.InTransit);
                if (!shouldUpdate) return;
                timer += dt;
                if (timer <= 1f) return;
                timer = 0.0f;
                Description.SetBodyText(info.GetTooltip());
            };
        });
        m_tempListItems.Add(item);
    }

    public void LoadManifests()
    {
        ClearLeftPanel();
        foreach (Manifest manifest in Manifest.Manifests.Values) AddManifest(manifest);
        ResizeLeftList();
    }

    public void LoadShipments()
    {
        ClearLeftPanel();
        if (m_currentPort == null) return;
        List<Shipment> shipments = ShipmentManager.GetShipments(m_currentPort.m_portID.GUID)
            .Where(shipment => shipment.CanAccess(Player.m_localPlayer))
            .OrderBy(shipment => shipment.ArrivalTime)
            .ToList();
        foreach (Shipment shipment in shipments) AddShipment(shipment);
        ResizeLeftList();
    }

    public void LoadDeliveries()
    {
        ClearLeftPanel();
        if (m_currentPort == null) return;
        List<Shipment> deliveries = ShipmentManager.GetDeliveries(m_currentPort.m_portID.GUID)
            .Where(delivery => delivery.CanAccess(Player.m_localPlayer))
            .ToList();
        foreach(Shipment? delivery in deliveries) AddDelivery(delivery);
        ResizeLeftList();
    }

    public void ClearLeftPanel()
    {
        foreach(TempListItem? item in m_tempListItems) item.Destroy();
        m_tempListItems.Clear();
        m_gamepadIndex = -1;
    }

    private void SortPortItems()
    {
        if (!Player.m_localPlayer) return;
        HashSet<string> favorites = Player.m_localPlayer.GetFavoritePorts();
        List<TempListItem> ports = m_tempListItems
            .Where(item => item.PortID != null)
            .OrderByDescending(item => favorites.Contains(item.PortID!.Value.GUID))
            .ThenBy(item => item.PortID!.Value.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.PortID!.Value.GUID, StringComparer.Ordinal)
            .ToList();
        for (int index = 0; index < ports.Count; index++)
        {
            TempListItem item = ports[index];
            item.SetPortOrder(index, favorites.Contains(item.PortID!.Value.GUID));
        }
    }

    public void AddManifest(Manifest manifest)
    {
        if (!Player.m_localPlayer.IsKnownManifest(manifest)) return;
        if (m_currentPort != null && m_currentPort.m_containers.GetManifests().Contains(manifest)) return;
        TempListItem item = new TempListItem(Instantiate(ListItem, LeftPanelRoot));
        item.SetIcon(manifest.Icon);
        item.SetLabel(manifest.Name);
        item.SetButton(() =>
        {
            m_selectedManifest = manifest;
            Description.SetName(manifest.Name);
            Description.SetBodyText(manifest.GetTooltip());
            MainButton.interactable = Player.m_localPlayer.HasRequirements(manifest);
            Requirements.SetActive(true);
            Requirements.LoadRequirements(manifest);
            Requirements.SetLevel(manifest.CostToShip.ToString());
            Icon.sprite = manifest.Icon;
            OnUpdate = dt => Requirements.Update(dt, Player.m_localPlayer);
        });
        m_tempListItems.Add(item);
    }

    public void AddDelivery(Shipment shipment)
    {
        TempListItem item = new TempListItem(Instantiate(ListItem, LeftPanelRoot));
        item.SetIcon("Cart");
        item.SetLabel(shipment.OriginPortName);
        item.SetButton(() =>
        {
            item.SetSelected(true);
            m_selectedDelivery = shipment;
            Description.SetName(shipment.OriginPortName);
            Description.SetBodyText(shipment.GetTooltip());
            MainButton.interactable = shipment.State == ShipmentState.Delivered && shipment.CanAccess(Player.m_localPlayer);
            float timer = 0f;
            OnUpdate = dt =>
            {
                bool shouldUpdate = shipment.State is ShipmentState.InTransit or ShipmentState.Delivered;
                if (!shouldUpdate) return;
                timer += dt;
                if (timer <= 1f) return; // update every 1 second
                timer = 0.0f;
                Description.SetBodyText(shipment.GetTooltip());
            };
        });
        m_tempListItems.Add(item);
    }

    public void AddTutorial(PortTutorial tutorial)
    {
        TempListItem item = new TempListItem(Instantiate(ListItem, LeftPanelRoot));
        item.SetIcon(Minimap.PinType.Hildir1);
        item.SetLabel(tutorial.label);
        item.SetButton(() =>
        {
            item.SetSelected(true);
            Description.SetName(tutorial.label);
            Description.SetBodyText(tutorial.text);
            MainButton.interactable = false;
            OnUpdate = null;
        });
        m_tempListItems.Add(item);
    }

    public void AddShipment(Shipment shipment)
    {
        TempListItem item = new TempListItem(Instantiate(ListItem, LeftPanelRoot));
        item.SetIcon("VikingShip");
        item.SetLabel(shipment.DestinationPortName);
        item.SetButton(() =>
        {
            item.SetSelected(true);
            Description.SetName(shipment.DestinationPortName);
            Description.SetBodyText(shipment.GetTooltip());
            float timer = 0f;
            OnUpdate = dt =>
            {
                bool shouldUpdate = shipment.State is ShipmentState.InTransit or ShipmentState.Delivered;
                if (!shouldUpdate) return;
                timer += dt;
                if (timer <= 1f) return; // update every 1 second
                timer = 0.0f;
                Description.SetBodyText(shipment.GetTooltip());
            };
        });
        m_tempListItems.Add(item);
    }

    public void AddPort(ZDO port)
    {
        if (m_currentPort == null || !Player.m_localPlayer) return;
        if (port == m_currentPort.m_view.GetZDO()) return;
        Port.PortInfo info = new Port.PortInfo(port);
        if (!Player.m_localPlayer.IsKnownPort(info.portID)) return;
        if (string.IsNullOrEmpty(info.portID.Name)) return;
        TempListItem item = new TempListItem(Instantiate(ListItem, LeftPanelRoot));
        item.SetIcon(Minimap.instance.GetSprite(Minimap.PinType.Icon2));
        item.PortID = info.portID;
        item.SetLabel($"{info.portID.Name}");
        item.SetButton(() =>
        {
            item.SetSelected(true);
            m_selectedDestination = info;
            Description.SetName($"<color=orange>{info.portID.Name}</color> ({(int)info.GetDistance(Player.m_localPlayer)}m)");
            string containerTooltip = m_currentPort.GetTooltip(); // store it here, to keep this part static
            OnSentShipment = () =>
            {
                // for visual feedback that current shipment is sent
                // thus should not be displayed as the active shipment
                // being worked on
                containerTooltip = string.Empty;
                OnSentShipment = null;
            };
            Description.SetBodyText(info.GetTooltip() + "\n\n" + containerTooltip);
            Description.ShowMapButton(info);
            SetMainButtonText(LocalKeys.SendShipment);
            bool hasItems = m_currentPort.m_containers.HasItems();
            // cache hasItems since we do not need to re-calculate the amount of items
            if (hasItems)
            {
                Requirements.SetActive(true);
                Requirements.LoadCost(m_currentPort.m_containers);
                Requirements.SetLevel(1.ToString());
            }
            
            MainButton.interactable = CanShip();
            float timer = 0f;
            OnUpdate = dt =>
            {
                if (hasItems) Requirements.Update(dt, Player.m_localPlayer);
                bool shouldUpdate =
                    info.shipments.Any(s => s.State is ShipmentState.InTransit or ShipmentState.Delivered) ||
                    info.deliveries.Any(d => d.State is ShipmentState.InTransit or ShipmentState.Delivered);
                if (!shouldUpdate) return;
                timer += dt;
                if (timer <= 1f) return; // update every 1 second
                timer = 0.0f;
                Description.SetBodyText(info.GetTooltip() + "\n\n" + containerTooltip);
            };
        });
        m_tempListItems.Add(item);
    }
    
    private class TempListItem
    {
        public ShipmentManager.PortID? PortID;
        private UnityAction? Action;

        public int SiblingIndex => Prefab != null ? Prefab.transform.GetSiblingIndex() : 0;

        // What a click does, driven from the gamepad list navigation.
        public void Select()
        {
            SetSelected(true);
            Action?.Invoke();
        }

        public void SetPortOrder(int index, bool favorite)
        {
            if (Prefab == null || PortID == null) return;
            Prefab.transform.SetSiblingIndex(index);
            SetLabel((favorite ? "★ " : "") + PortID.Value.Name);
        }
        private readonly GameObject? Prefab;
        private readonly Button? Button;
        private readonly Image? Icon;
        private readonly Text? Label;
        private readonly GameObject? Selected;
        private bool IsSelected => Selected != null && Selected.activeInHierarchy;

        public TempListItem(GameObject prefab)
        {
            Prefab = prefab;
            Button = Prefab.GetComponent<Button>();
            Icon = Prefab.transform.Find("Icon").GetComponent<Image>();
            Label = Prefab.transform.Find("Label").GetComponent<Text>();
            Selected = Prefab.transform.Find("selected").gameObject;
            if (Button != null)
            {
                Navigation navigation = Button.navigation;
                navigation.mode = Navigation.Mode.None;
                Button.navigation = navigation;
            }
        }

        public void SetLabel(string label)
        {
            if (Label == null) return;
            Label.text = Localization.instance.Localize(label);
        }

        public void SetIcon(Sprite? sprite)
        {
            if (Icon == null) return;
            Icon.sprite = sprite;
        }
        
        public void SetIcon(Minimap.PinType pinType) => SetIcon(Minimap.instance.GetSprite(pinType));

        public void SetIcon(string prefabName)
        {
            if (ZNetScene.instance.GetPrefab(prefabName) is not {} prefab) return;
            if (prefab.TryGetComponent(out ItemDrop itemDrop))
            {
                SetIcon(itemDrop.m_itemData);
            }
            else if (prefab.TryGetComponent(out Piece piece))
            {
                SetIcon(piece.m_icon);
            }
        }

        private void SetIcon(ItemDrop.ItemData item)
        {
            if (!item.IsValid()) return; // make sure item has an icon
            SetIcon(item.GetIcon());
        }

        public void ShowIcon(bool enable)
        {
            if (Icon == null) return;
            Icon.gameObject.SetActive(enable);
        }
        public void SetSelected(bool selected)
        {
            if (IsSelected) return;
            if (Selected == null || instance == null) return;
            foreach (TempListItem? temp in instance.m_tempListItems)
            {
                if (temp.Selected == null) continue;
                temp.Selected.SetActive(false);
            }
            Selected.SetActive(selected);
        }

        public void SetButton(UnityAction action)
        {
            Action = action;
            if (Button == null) return;
            Button.onClick.AddListener(() =>
            {
                // A mouse click moves the gamepad cursor along so the d-pad continues from here.
                if (instance != null) instance.m_gamepadIndex = SiblingIndex;
                action();
            });
        }

        public void Destroy()
        {
            Object.Destroy(Prefab);
        }
    }
    
    private class Tab
    {
        private readonly GameObject Prefab;
        private readonly Button Button;
        private readonly Text Label;
        private readonly GameObject Selected;
        private readonly Text SelectedLabel;
        private readonly UITooltip? Tooltip;
        private TextMeshProUGUI? Glyph;
        public bool IsSelected => Selected.activeInHierarchy;

        public Tab(Transform transform)
        {
            Prefab = transform.gameObject;
            Button = transform.GetComponent<Button>();
            Label = transform.Find("Text").GetComponent<Text>();
            Selected = transform.Find("Selected").gameObject;
            SelectedLabel = transform.Find("Selected/SelectedText").GetComponent<Text>();
            instance?.Tabs.Add(this);
            Tooltip = Button.gameObject.AddComponent<UITooltip>();
            // anchor and fixed position only works for gamepad :(
            // so perhaps we will just make our own UI Tooltip component
            Tooltip.m_anchor = transform.Find("TooltipAnchor").GetComponent<RectTransform>();
            Tooltip.m_fixedPosition = new Vector2(0f, 10f);
            Tooltip.m_tooltipPrefab = _tooltipPrefab;
            Tooltip.m_topic = "MWL_Ports_Tooltip";
        }

        public bool IsEnabled => Prefab.activeSelf;
        public int SiblingIndex => Prefab.transform.GetSiblingIndex();
        public void Enable(bool enable) => Prefab.SetActive(enable);
        public void SetButton(UnityAction action) => Button.onClick.AddListener(action);
        public static void SetAllSelected(bool enable)
        {
            if (instance == null) return;
            foreach (Tab? tab in instance.Tabs)
            {
                if (tab.Selected == null) continue;
                tab.SetSelected(enable);
            }
        }
        public void SetLabel(string label)
        {
            Label.text = Localization.instance.Localize(label);
            SelectedLabel.text = Localization.instance.Localize(label);
        }

        public void SetTooltip(string tooltip)
        {
            if (Tooltip == null) return;
            Tooltip.m_text = Localization.instance.Localize(tooltip);
        }

        public void SetSelected(bool selected)
        {
            if (instance == null) return;
            foreach(Tab tab in instance.Tabs) tab.Selected.SetActive(false);
            Selected.SetActive(selected);
        }

        // A controller glyph on the tab's top right corner, for tabs that have their own button,
        // placed the way the vanilla popup buttons place theirs: a 20pt glyph centered on the
        // corner. Null hides it. Drawn last so it sits above the selected overlay.
        public void SetGlyph(string? template)
        {
            if (template == null)
            {
                if (Glyph != null && Glyph.gameObject.activeSelf) Glyph.gameObject.SetActive(false);
                return;
            }
            if (Glyph == null)
            {
                Glyph = ControllerHints.CreateText(Prefab.transform, "Glyph", 20f, TextAlignmentOptions.Center);
                RectTransform rect = Glyph.rectTransform;
                rect.anchorMin = Vector2.one;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(24f, 24f);
                rect.anchoredPosition = new Vector2(0.4f, 1.4f);
            }
            Glyph.transform.SetAsLastSibling();
            if (!Glyph.gameObject.activeSelf) Glyph.gameObject.SetActive(true);
            string localized = ControllerHints.Localize(template);
            if (Glyph.text != localized) Glyph.text = localized;
        }
    }

    private class RightPanel
    {
        private readonly Text Name;
        private readonly Text BodyText;
        private readonly RectTransform BodyRect;
        private readonly Button MapButton;
        private readonly Image MapIcon;
        private readonly Button FavoriteButton;
        private readonly Text FavoriteLabel;
        private readonly Text FavoriteIcon;
        private readonly Vector2 NameSize;
        private readonly Vector2 NamePosition;
        public Port.PortInfo? MapInfo;
        
        private readonly float BodyMinHeight;
        
        public RightPanel(Text name, Text body, Button mapButton)
        {
            Name = name;
            NameSize = name.rectTransform.sizeDelta;
            NamePosition = name.rectTransform.anchoredPosition;
            BodyText = body;
            BodyRect = BodyText.rectTransform;
            MapButton = mapButton;
            MapIcon = MapButton.GetComponent<Image>();
            FavoriteButton = Instantiate(mapButton, mapButton.transform.parent);
            FavoriteButton.name = "FavoriteButton";
            FavoriteButton.onClick = new Button.ButtonClickedEvent();
            FavoriteLabel = FavoriteButton.transform.Find("Text").GetComponent<Text>();
            RectTransform mapRect = MapButton.GetComponent<RectTransform>();
            RectTransform favoriteRect = FavoriteButton.GetComponent<RectTransform>();
            favoriteRect.anchoredPosition -= new Vector2(mapRect.rect.width + 16f, 0f);
            FavoriteButton.GetComponent<Image>().color = Color.clear;
            FavoriteIcon = Instantiate(FavoriteLabel, FavoriteButton.transform);
            FavoriteIcon.name = "Star";
            FavoriteIcon.rectTransform.anchoredPosition = Vector2.zero;
            FavoriteIcon.rectTransform.sizeDelta = mapRect.rect.size;
            FavoriteIcon.alignment = TextAnchor.MiddleCenter;
            FavoriteIcon.resizeTextForBestFit = false;
            FavoriteIcon.fontSize = 36;
            FavoriteIcon.raycastTarget = false;
            FavoriteButton.onClick.AddListener(ToggleFavorite);
            BodyMinHeight = body.rectTransform.sizeDelta.y;
            BodyScroll = body.GetComponentInParent<ScrollRect>();
        }

        private readonly ScrollRect? BodyScroll;

        public bool IsFavorite => MapInfo != null && Player.m_localPlayer &&
                                  Player.m_localPlayer.GetFavoritePorts().Contains(MapInfo.portID.GUID);

        public void ToggleFavorite()
        {
            if (MapInfo == null || !Player.m_localPlayer) return;
            Player.m_localPlayer.ToggleFavoritePort(MapInfo.portID);
            UpdateFavoriteLabel();
            instance?.SortPortItems();
        }

        // Right stick scrolling for the description body; a no-op when the prefab has no scroll rect.
        public void Scroll(float delta)
        {
            if (BodyScroll == null || !BodyScroll.vertical) return;
            BodyScroll.verticalNormalizedPosition = Mathf.Clamp01(BodyScroll.verticalNormalizedPosition + delta * 2f);
        }

        private void UpdateFavoriteLabel()
        {
            bool favorite = IsFavorite;
            FavoriteLabel.text = Localization.instance.Localize(favorite ? LocalKeys.RemoveFavorite : LocalKeys.AddFavorite);
            FavoriteIcon.text = favorite ? "★" : "☆";
            FavoriteIcon.color = favorite ? new Color(1f, 0.8f, 0.2f) : Color.white;
        }
        public void SetMapButton(UnityAction action) => MapButton.onClick.AddListener(action);
        public void SetName(string name)
        {
            Name.text = Localization.instance.Localize(name);
        }
        public void SetBodyText(string body)
        {
            BodyText.text = Localization.instance.Localize(body);
            ResizePanel();
        }
        public void ResetDescription()
        {
            SetName("");
            SetBodyText("");
            ShowMapButton(null);
        }

        public void ShowMapButton(Port.PortInfo? info)
        {
            MapButton.gameObject.SetActive(info != null && PortMap.Available);
            MapInfo = info;
            FavoriteButton.gameObject.SetActive(info != null);
            // Reserve space only while the port actions are visible.
            Name.rectTransform.sizeDelta = NameSize - (info != null ? new Vector2(66f, 0f) : Vector2.zero);
            Name.rectTransform.anchoredPosition = NamePosition - (info != null ? new Vector2(33f, 0f) : Vector2.zero);
            UpdateFavoriteLabel();
            if (Minimap.instance && MapIcon.sprite == null)
            {
                MapIcon.sprite = Minimap.instance.GetSprite(Minimap.PinType.Icon2);
            }
        }

        private void ResizePanel()
        {
            float height = GetTextPreferredHeight(BodyText, BodyRect);
            float finalHeight = Mathf.Max(height, BodyMinHeight);
            BodyRect.sizeDelta = new Vector2(BodyRect.sizeDelta.x, finalHeight);
        }
    
        private static float GetTextPreferredHeight(Text text, RectTransform rect)
        {
            if (string.IsNullOrEmpty(text.text)) return 0f;
        
            TextGenerator textGen = text.cachedTextGenerator;
        
            TextGenerationSettings settings = text.GetGenerationSettings(rect.rect.size);
            float preferredHeight = textGen.GetPreferredHeight(text.text, settings);
        
            return preferredHeight;
        }
    }

    public class Requirement
    {
        private readonly GameObject Prefab;
        private readonly List<RequirementItem> items = new List<RequirementItem>();
        public readonly Level level = new();
        public Requirement(GameObject prefab)
        {
            Prefab = prefab;
        }

        public void SetLevel(string text)
        {
            if (level.Label == null) return;
            level.Label.text = Localization.instance.Localize(text);
        }
        public void Add(Transform parent, string icon = "Icon", string name = "Name", string amount = "Amount")
        {
            Image Icon = parent.Find(icon).GetComponent<Image>();
            Text Label = parent.Find(name).GetComponent<Text>();
            Text Amount = parent.Find(amount).GetComponent<Text>();
            items.Add(new RequirementItem(Icon, Label, Amount));
        }

        public void LoadRequirements(Manifest manifest)
        {
            for (int i = 0; i < items.Count; i++)
            {
                RequirementItem item = items[i];
                if (manifest.GetRequirement(i) is not { } requirement)
                {
                    // if requirements are less than 4 (max amount of requirements currently available)
                    // then make the requirement item invisible
                    item.Hide();
                }
                else
                {
                    item.Set(requirement.Item.GetIcon(), requirement.Item.m_shared.m_name, requirement.Amount);
                }
            }
        }

        public void LoadCost(Port.ContainerPlacement tempContainers)
        {
            var total = tempContainers.GetCost();
            var currency = ShipmentManager.CurrencyItem ?? ObjectDB.instance.GetItemPrefab("Coins").GetComponent<ItemDrop>().m_itemData;
            var maxStack = currency.m_shared.m_maxStackSize;

            foreach (RequirementItem item in items)
            {
                if (total <= 0)
                {
                    item.Hide();
                    continue;
                }

                int amount = Mathf.Min(total, maxStack);
                total -= amount;

                item.Set(currency.GetIcon(), currency.m_shared.m_name, amount);
            }
        }

        public void LoadTeleportCost(List<Manifest.Requirement> requirements)
        {
            for (int i = 0; i < items.Count; ++i)
            {
                RequirementItem item = items[i];
                if (i >= requirements.Count)
                {
                    item.Hide();
                    continue;
                }

                Manifest.Requirement data = requirements[i];
                item.Set(data.Item.GetIcon(), data.Item.m_shared.m_name, data.Amount);
            }
        }
        
        public void Update(float dt, Player? player)
        {
            if (player is null) return;
            foreach (RequirementItem? item in items) item.Update(dt, player);
        }
        
        public void SetActive(bool active) => Prefab.SetActive(active);

        private class RequirementItem
        {
            private readonly Image Icon;
            private readonly Text Name;
            private readonly Text Amount;

            private string? SharedName;
            private int Count;

            public RequirementItem(Image icon, Text name, Text amount)
            {
                Icon = icon;
                Name = name;
                Amount = amount;
            }

            public void Set(Sprite icon, string sharedName, int amount)
            {
                SharedName = sharedName;
                Count = amount;
                Icon.sprite = icon;
                Icon.color = Color.white;
                Name.text = Localization.instance.Localize(sharedName);
                Amount.text = amount.ToString();
            }

            public void Update(float dt, Player player)
            {
                if (SharedName == null) return;
                Inventory inventory = player.GetInventory();
                int count = inventory.CountItems(SharedName);
                bool hasRequirement = Count <= count;

                if (!hasRequirement)
                {
                    Amount.color = Mathf.Sin(Time.time * 10f) > 0.0 ? Color.red : Color.white;
                }
                else
                {
                    Amount.color = Color.white;
                }
            }

            public void Hide()
            {
                Icon.color = Color.clear;
                Name.text = "";
                Amount.text = "";
                Count = 0;
                SharedName = null;
            }
        }

        public class Level
        {
            public Image? Icon;
            public Text? Label;
        }
    }

    
    private Vector2 dragStartOffset;
    private Vector2 dragStartMouse;

    // Helper methods for teleport cost calculation and consumption, shared with the port map.
    internal static List<Manifest.Requirement> GetTeleportRequirements(Port.PortInfo destination)
    {
        float costPerMeter = TeleportCostPerMeter?.Value ?? 0.5f;
        int coinCost = Mathf.FloorToInt(destination.GetDistance(Player.m_localPlayer) * costPerMeter);
        
        // Free teleport if cost is zero
        if (coinCost <= 0) return new List<Manifest.Requirement>();
        
        return new List<Manifest.Requirement>
        {
            new Manifest.Requirement
            {
                Item = ShipmentManager.CurrencyItem ?? ObjectDB.instance.GetItemPrefab("Coins").GetComponent<ItemDrop>().m_itemData,
                Amount = coinCost
            }
        };
    }

    internal static bool HasTeleportRequirements(Player player, List<Manifest.Requirement> requirements)
    {
        Inventory inventory = player.GetInventory();
        foreach (Manifest.Requirement req in requirements)
        {
            if (inventory.CountItems(req.Item.m_shared.m_name) < req.Amount)
                return false;
        }
        return true;
    }

    internal static void ConsumeTeleportRequirements(Player player, List<Manifest.Requirement> requirements)
    {
        Inventory inventory = player.GetInventory();
        foreach (Manifest.Requirement req in requirements)
        {
            inventory.RemoveItem(req.Item.m_shared.m_name, req.Amount);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!Input.GetKey(KeyCode.LeftAlt)) return;
        dragStartOffset = m_rect.anchoredPosition;
        dragStartMouse = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!Input.GetKey(KeyCode.LeftAlt)) return;
        Vector2 delta = eventData.position - dragStartMouse;
        m_rect.anchoredPosition = dragStartOffset + delta;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (PanelOffsetConfig != null)
            PanelOffsetConfig.Value = m_rect.anchoredPosition;
    }

    private class HowTo
    {
        private readonly Button button;
        private readonly Text text;
        private readonly Image glow;
        private readonly Image icon;

        public HowTo(Transform transform)
        {
            button = transform.GetComponent<Button>();
            text = transform.Find("Text").GetComponent<Text>();
            glow = transform.Find("Glow").GetComponent<Image>();
            icon = transform.Find("Icon").GetComponent<Image>();
        }
        
        public bool IsGlowing => glow.enabled;
        public void SetButton(UnityAction action) => button.onClick.AddListener(action);
        public void SetText(string label) => text.text = Localization.instance.Localize(label);
        public void SetGlow(bool enable) => glow.enabled = enable;

        public void SetIcon(Sprite sprite)
        {
            icon.sprite = sprite;
            icon.preserveAspect = true;
        }
    }
}
