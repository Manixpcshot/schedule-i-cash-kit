using System;
using System.Globalization;
using Il2CppInterop.Runtime;
using Il2CppScheduleOne.GameTime;
using Il2CppScheduleOne.Levelling;
using Il2CppScheduleOne.Money;
using Il2CppScheduleOne.PlayerScripts.Health;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ScheduleCashKit;

public sealed partial class CashMenu
{
    private static readonly Color Ink = new(0.081f, 0.079f, 0.13f);
    private static readonly Color Sidebar = new(0.108f, 0.103f, 0.17f);
    private static readonly Color Surface = new(0.143f, 0.138f, 0.22f);
    private static readonly Color Field = new(0.188f, 0.18f, 0.28f);
    private static readonly Color White = new(0.96f, 0.94f, 1f);
    private static readonly Color Muted = new(0.73f, 0.70f, 0.82f);
    private static readonly Color ErrorColor = new(1f, 0.60f, 0.59f);
    private static readonly Color[] Accents = { new(0.99f, 0.70f, 0.47f), new(0.50f, 0.92f, 0.81f), new(0.76f, 0.68f, 1f) };
    private static readonly string[] AccentNames = { "Copper", "Mint", "Lilac" };
    private static readonly string[] TabNames = { "Cash", "Items", "Player", "Settings", "Profiles", "Design", "Achievements" };
    private const int ItemsTab = 1;
    private const int PlayerTab = 2;
    private const int ProfilesTab = 4;
    private const int DesignTab = 5;
    private const int AchievementsTab = 6;

    private Color Accent => Hex(Design.Accent, Accents[Options.Accent]);
    private GameObject? overlay;
    private CanvasGroup? fade;
    private RectTransform? card;
    private Image? trim;
    private RectTransform? canvasRect;
    private readonly GameObject[] pages = new GameObject[TabNames.Length];
    private readonly RectTransform[] pageRects = new RectTransform[TabNames.Length];
    private readonly CanvasGroup[] pageFades = new CanvasGroup[TabNames.Length];
    private float pageVisibility = 1f;
    private readonly Button[] tabs = new Button[TabNames.Length];
    private readonly Image[] tabMarkers = new Image[TabNames.Length];
    private readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[TabNames.Length];
    private readonly CanvasGroup[] gameplay = new CanvasGroup[2];
    private TMP_InputField? amount;
    private TMP_InputField? profileName;
    private TextMeshProUGUI? cashLabel;
    private TextMeshProUGUI? bankLabel;
    private TextMeshProUGUI? playerLabel;
    private TextMeshProUGUI? session;
    private TextMeshProUGUI? status;
    private Image? statusSurface;
    private TextMeshProUGUI? refillCash;
    private TextMeshProUGUI? refillStamina;
    private TextMeshProUGUI? hudSetting;
    private TextMeshProUGUI? detailSetting;
    private TextMeshProUGUI? positionSetting;
    private TextMeshProUGUI? motionSetting;
    private TextMeshProUGUI? accentSetting;
    private readonly TextMeshProUGUI[] slotLabels = new TextMeshProUGUI[3];
    private readonly Button[] slotLoad = new Button[3];

    private GameObject? hud;
    private RectTransform? hudCard;
    private Image? hudTrim;
    private TextMeshProUGUI? hudText;
    private float sampleTime;
    private int sampleFrames;
    private bool hudUnavailable;

    private void BuildPanel()
    {
        themeBlocks.Clear();
        themeTexts.Clear();
        themeButtons.Clear();
        navigationArt.Clear();
        overlay = CreateCanvas("Schedule I Cash Kit", 32000, interactive: true);
        UnityEngine.Object.DontDestroyOnLoad(overlay);
        canvasRect = overlay.GetComponent<RectTransform>();
        fade = overlay.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        var backdrop = Child(overlay.transform, "Backdrop", 0, 0, 0, 0);
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        backdrop.offsetMin = Vector2.zero;
        backdrop.offsetMax = Vector2.zero;
        backdrop.gameObject.AddComponent<Image>().color = new Color(0.025f, 0.032f, 0.047f, 0.68f);

        card = Child(backdrop, "Menu", 0, 0, 666, 412);
        BuildPanelChrome(card);
        Text(card, "CASH KIT", -314, 162, 125, 29, 22, White, bold: true);
        Text(card, "SCHEDULE I", -314, 139, 125, 20, 12, Muted, bold: true);
        dragHandle = Child(card, "Drag menu from here", -257, 154, 145, 75);
        for (int i = 0; i < TabNames.Length; i++)
        {
            int index = i;
            var button = MakeButton(card, TabNames[i], -316, 93 - i * 36, 116, () => SelectTab(index), out var label);
            tabs[i] = button;
            if (i == AchievementsTab) label.fontSize = 10.5f;
            var marker = Block(button.transform, "Active tab", -54, 0, 2, 18, Accent, track: false).gameObject.GetComponent<Image>();
            marker.raycastTarget = false;
            tabMarkers[i] = marker;
            tabLabels[i] = label;
            AddNavigationIcon(button.transform, i == AchievementsTab ? ProfilesTab : i);
        }
        Text(card, "F5  /  F8", -315, -176, 120, 25, 13, Muted);
        session = Text(card, "", 122, 161, 130, 24, 12, Muted, centered: true);
        MakeButton(card, "Close", 253, 162, 58, Close);

        for (int i = 0; i < pages.Length; i++)
        {
            var page = Child(card, TabNames[i] + " page", 0, 0, 666, 412);
            pages[i] = page.gameObject;
            pageRects[i] = page;
            pageFades[i] = page.gameObject.AddComponent<CanvasGroup>();
            if (i == 0 || i == PlayerTab)
            {
                var body = Child(page, "Gameplay controls", 0, 0, 666, 412);
                gameplay[i == 0 ? 0 : 1] = body.gameObject.AddComponent<CanvasGroup>();
                if (i == 0) BuildCash(page, body);
                else BuildPlayer(page, body);
            }
            else if (i == ItemsTab) BuildItems(page);
            else if (i == 3) BuildSettings(page);
            else if (i == ProfilesTab) BuildProfiles(page);
            else if (i == DesignTab) BuildStudio(page);
            else BuildAchievements(page);
        }
        statusSurface = Block(card, "Footer", -173, -175, 497, 46, Surface).gameObject.GetComponent<Image>();
        statusSurface.raycastTarget = false;
        status = Text(card, "", -160, -175, 468, 31, 13, Muted);
        SelectTab(tab);
        ApplyAppearance();
    }

    private void BuildCash(RectTransform page, RectTransform body)
    {
        Text(page, "Wallet", -160, 160, 270, 42, 30, White, bold: true);
        Block(page, "Cash card", -160, 82, 226, 70, Surface);
        Block(page, "Bank card", 82, 82, 226, 70, Surface);
        Text(page, "CASH ON HAND", -146, 98, 198, 22, 12, Muted, bold: true);
        Text(page, "BANK BALANCE", 96, 98, 198, 22, 12, Muted, bold: true);
        cashLabel = Text(page, "—", -146, 70, 198, 34, 24, White, bold: true);
        bankLabel = Text(page, "—", 96, 70, 198, 34, 24, White, bold: true);

        MakeButton(body, "+ $1,000", -160, 14, 147, () => ChangeCash(false, 1_000), true);
        MakeButton(body, "+ $10,000", 0, 14, 147, () => ChangeCash(false, 10_000), true);
        MakeButton(body, "+ $99,999", 160, 14, 148, () => ChangeCash(false, 99_999), true);
        Text(body, "CUSTOM AMOUNT  ($)", -160, -30, 240, 20, 12, Muted, bold: true);
        amount = FieldInput(body, "Amount", amountValue.ToString(CultureInfo.InvariantCulture), -160, -63, 135, 7, true);
        MakeButton(body, "Add Cash", -14, -63, 95, () => ChangeCash(false), true);
        MakeButton(body, "Set Cash", 92, -63, 95, () => ChangeCash(true));
        MakeButton(body, "Add to Bank", 198, -63, 110, AddBank);
        MakeButton(body, "Cash refill: Off", -160, -111, 155, ToggleCash, out var cashToggle);
        refillCash = cashToggle;
        Text(body, "Keeps at least $99,999 this session.", 6, -111, 302, 26, 13, Muted);
    }

    private void BuildPlayer(RectTransform page, RectTransform body)
    {
        Text(page, "Player & world", -160, 160, 275, 42, 30, White, bold: true);
        Block(page, "Player state", -160, 90, 468, 51, Surface);
        playerLabel = Text(page, "—", -145, 90, 441, 30, 15, White, bold: true);
        MakeButton(body, "Full Health", -160, 26, 147, Heal, true);
        MakeButton(body, "Clear Wanted", 0, 26, 147, ClearWanted);
        MakeButton(body, "Stamina refill: Off", 160, 26, 148, ToggleStamina, out var stamina);
        refillStamina = stamina;
        MakeButton(body, "+ 250 XP", -160, -27, 147, () => AddXp(250), true);
        MakeButton(body, "+ 1,000 XP", 0, -27, 147, () => AddXp(1000), true);
        MakeButton(body, "+ 5,000 XP", 160, -27, 148, () => AddXp(5000), true);
        Text(body, "WORLD CLOCK", -160, -71, 220, 22, 12, Muted, bold: true);
        MakeButton(body, "Morning 08:00", -160, -108, 147, () => SetClock(800));
        MakeButton(body, "Noon 12:00", 0, -108, 147, () => SetClock(1200));
        MakeButton(body, "Night 22:00", 160, -108, 148, () => SetClock(2200));
    }

    private void BuildSettings(RectTransform page)
    {
        Text(page, "Settings", -160, 160, 260, 42, 30, White, bold: true);
        Text(page, "HUD and appearance", -160, 111, 450, 28, 16, Muted);
        MakeButton(page, "", -160, 61, 221, () => SetOptions(Options with { Hud = !Options.Hud }), out var hudToggle);
        MakeButton(page, "", 87, 61, 221, () => SetOptions(Options with { DetailedHud = !Options.DetailedHud }), out var details);
        MakeButton(page, "", -160, 8, 221, () => SetOptions(Options with { RightHud = !Options.RightHud }), out var position);
        MakeButton(page, "", 87, 8, 221, () => SetOptions(Options with { Motion = !Options.Motion }), out var motion);
        MakeButton(page, "", -160, -45, 221, () => SetOptions(Options with
        {
            Accent = (Options.Accent + 1) % Accents.Length,
            Design = Design with { Accent = "" }
        }), out var accent);
        MakeButton(page, "Reset appearance", 87, -45, 221, () => SetOptions(new KitOptions(Amount: Options.Amount)));
        hudSetting = hudToggle;
        detailSetting = details;
        positionSetting = position;
        motionSetting = motion;
        accentSetting = accent;
        Text(page, "The HUD stays visible when the menu is closed.", -160, -108, 468, 26, 14, Muted);
    }

    private void BuildProfiles(RectTransform page)
    {
        Text(page, "Profiles", -160, 160, 260, 42, 30, White, bold: true);
        Text(page, "Save your design, HUD, and custom cash amount.", -160, 110, 468, 24, 15, Muted);
        Text(page, "PROFILE NAME", -160, 78, 198, 21, 12, Muted, bold: true);
        profileName = FieldInput(page, "Profile name", "", -160, 46, 468, 24, false);
        for (int i = 0; i < slotLabels.Length; i++)
        {
            int slot = i;
            float y = -10 - 49 * i;
            Block(page, "Profile slot", -160, y, 468, 41, Surface);
            slotLabels[i] = Text(page, "", -147, y, 225, 28, 15, White);
            MakeButton(page, "Save", 94, y, 84, () => SaveProfile(slot), true);
            slotLoad[i] = MakeButton(page, "Load", 188, y, 104, () => LoadProfile(slot));
        }
    }

    private void SaveProfile(int slot)
    {
        string name = (profileName?.text ?? "").Trim().Replace("<", "").Replace(">", "");
        if (name.Length == 0)
            name = $"Profile {slot + 1}";
        if (TryAmount(out int value))
            settings.Options = Options with { Amount = value };
        settings.Profiles[slot] = new KitProfile(name, Options);
        bool saved = SaveSettings();
        RefreshProfiles();
        if (!saved) return;
        Report($"Saved profile {slot + 1}.");
        LoggerInstance.Msg($"Saved profile slot {slot + 1}.");
    }

    private void LoadProfile(int slot)
    {
        if (settings.Profiles[slot] is not { } profile)
            return;
        amountValue = profile.Options.Amount;
        amount!.text = amountValue.ToString(CultureInfo.InvariantCulture);
        profileName!.text = profile.Name;
        if (!SetOptions(profile.Options)) return;
        Report($"Loaded profile {slot + 1}.");
        LoggerInstance.Msg($"Loaded profile slot {slot + 1}.");
    }

    private void RefreshProfiles()
    {
        for (int i = 0; i < slotLabels.Length; i++)
        {
            var profile = settings.Profiles[i];
            slotLabels[i].text = profile == null ? $"Slot {i + 1}    Empty" : $"Slot {i + 1}    {profile.Name}";
            slotLoad[i].interactable = profile != null;
        }
    }

    private void SelectTab(int selected)
    {
        CancelAchievementConfirmation();
        pageVisibility = tab == selected ? 1f : 0f;
        tab = selected;
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].SetActive(i == tab);
        }
        StyleNavigation();
        AnimatePage();
        if (tab == ProfilesTab) RefreshProfiles();
        if (tab == ItemsTab) DrawItems();
        if (tab == DesignTab) RefreshStudio();
        if (tab == AchievementsTab) RefreshAchievements(force: true);
        nextRefresh = 0f;
    }

    private void AnimatePage()
    {
        pageVisibility = Options.Motion
            ? Mathf.MoveTowards(pageVisibility, 1f, Time.unscaledDeltaTime * 9f * Design.Speed / 100f)
            : 1f;
        if (pageFades[tab].alpha == pageVisibility)
            return;
        pageFades[tab].alpha = pageVisibility;
        pageRects[tab].anchoredPosition = new Vector2(Design.Motion == 0 ? 10f * (1f - pageVisibility) : 0f, 0);
    }

    private void Refresh()
    {
        var player = SoloPlayer();
        bool solo = player != null;
        session!.text = solo ? "SOLO SESSION" : "NO SOLO WORLD";
        session.color = solo ? Accent : Muted;
        foreach (var group in gameplay)
        {
            group.interactable = solo;
            group.blocksRaycasts = solo;
            group.alpha = solo ? 1f : 0.5f;
        }

        if (tab == 0)
        {
            var wallet = solo ? MoneyManager.Instance : null;
            cashLabel!.text = wallet == null ? "—" : FormatCash(wallet.cashBalance);
            bankLabel!.text = wallet == null ? "—" : FormatCash(wallet.sync___get_value_onlineBalance());
            refillCash!.text = holdCash ? "Cash refill: On" : "Cash refill: Off";
        }
        if (tab == ItemsTab)
            RefreshItemCatalog(solo);

        if (tab == AchievementsTab)
            RefreshAchievements();

        if (tab == PlayerTab)
        {
            var health = solo ? player!.Health : null;
            var level = solo ? LevelManager.Instance : null;
            var clock = solo ? TimeManager.Instance : null;
            string time = clock == null ? "—" : $"{clock.CurrentTime / 100:00}:{clock.CurrentTime % 100:00}";
            string hp = health == null ? "—" : $"{health.CurrentHealth:0}/{PlayerHealth.MaxHealth:0}";
            string xp = level == null ? "—" : $"{level.TotalXP:N0}";
            playerLabel!.text = $"HP {hp}     /     XP {xp}     /     TIME {time}";
            refillStamina!.text = holdStamina ? "Stamina refill: On" : "Stamina refill: Off";
        }

        status!.text = message.Length > 0 ? message : !solo && (tab <= PlayerTab || tab == AchievementsTab)
            ? "Load a solo world to enable gameplay controls."
            : "";
        statusSurface!.enabled = status.text.Length > 0;
        status.color = ReadableLabel(ThemeCard, failed && message.Length > 0 ? ErrorColor : ThemeText);
    }

    private void ApplyAppearance()
    {
        if (overlay != null && trim != null)
        {
            ApplyTheme();
            trim.color = Accent;
            StyleNavigation();
            hudSetting!.text = Options.Hud ? "Performance HUD: On" : "Performance HUD: Off";
            detailSetting!.text = Options.DetailedHud ? "HUD detail: Full" : "HUD detail: FPS only";
            positionSetting!.text = Options.RightHud ? "HUD position: Top right" : "HUD position: Top left";
            motionSetting!.text = Options.Motion ? "Menu motion: On" : "Menu motion: Off";
            accentSetting!.text = "Accent: " + (KitDesign.IsHex(Design.Accent) ? "Custom" : AccentNames[Options.Accent]);
        }
        if (hud == null)
            return;
        hud.SetActive(Options.Hud);
        hudCard!.GetComponent<Image>().color = ThemePanel;
        hudTrim!.color = Accent;
        hudText!.color = Accent;
        var anchor = new Vector2(Options.RightHud ? 1f : 0f, 1f);
        hudCard.anchorMin = anchor;
        hudCard.anchorMax = anchor;
        hudCard.pivot = anchor;
        hudCard.anchoredPosition = new Vector2(Options.RightHud ? -14f : 14f, -14f);
        hudCard.sizeDelta = new Vector2(Options.DetailedHud ? 246 : 83, 27);
    }

    private void UpdateHud()
    {
        if (!Options.Hud || hudUnavailable)
            return;
        if (hud == null)
        {
            try
            {
                hud = CreateCanvas("Cash Kit Performance", 32001, interactive: false);
                UnityEngine.Object.DontDestroyOnLoad(hud);
                hudCard = Block(hud.transform, "HUD", 0, 0, 246, 27, ThemePanel, track: false);
                hudTrim = Block(hudCard, "Accent", -123, 0, 3, 27, Accent, track: false).gameObject.GetComponent<Image>();
                var edge = hudTrim.rectTransform;
                edge.anchorMin = edge.anchorMax = new Vector2(0, 0.5f);
                edge.anchoredPosition = new Vector2(1.5f, 0);
                hudText = Text(hudCard, "FPS —", -123, 0, 246, 27, 12, Accent, bold: true, centered: true, track: false);
                var rect = hudText.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                ApplyAppearance();
            }
            catch (Exception exception)
            {
                if (hud != null) UnityEngine.Object.Destroy(hud);
                hudUnavailable = true;
                LoggerInstance.Warning("Performance HUD: " + exception);
                return;
            }
        }

        sampleTime += Time.unscaledDeltaTime;
        sampleFrames++;
        if (sampleTime < 0.5f)
            return;
        float fps = sampleFrames / sampleTime;
        float milliseconds = sampleTime * 1000f / sampleFrames;
        hudText!.text = Options.DetailedHud
            ? FormattableString.Invariant($"{fps:0} FPS  /  {milliseconds:0.0} ms  /  {Screen.width}×{Screen.height}")
            : FormattableString.Invariant($"{fps:0} FPS");
        sampleFrames = 0;
        sampleTime = 0;
    }

    private static GameObject CreateCanvas(string name, int order, bool interactive)
    {
        var root = new GameObject(name);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        if (interactive) root.AddComponent<GraphicRaycaster>();
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 600);
        scaler.matchWidthOrHeight = 0.65f;
        return root;
    }

    private TMP_InputField FieldInput(Transform parent, string name, string value,
        float left, float y, float width, int length, bool numeric)
    {
        var field = Block(parent, name, left, y, width, 35, Field);
        var entry = Text(field, "", 10 - width / 2f, 0, width - 20, 34, 15, Field);
        var input = field.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = field.gameObject.GetComponent<Image>();
        input.transition = Selectable.Transition.None;
        input.textViewport = entry.rectTransform;
        input.textComponent = entry;
        input.characterLimit = length;
        if (numeric) input.contentType = TMP_InputField.ContentType.IntegerNumber;
        input.text = value;
        return input;
    }

    private static RectTransform Child(Transform parent, string name, float x, float y, float width, float height)
    {
        var child = new GameObject(name, Il2CppType.Of<RectTransform>());
        var rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private RectTransform Block(Transform parent, string name, float left, float y,
        float width, float height, Color color, bool track = true)
    {
        var rect = Child(parent, name, left + width / 2f, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        if (track) themeBlocks.Add((image, color));
        return rect;
    }

    private TextMeshProUGUI Text(Transform parent, string value, float left, float y,
        float width, float height, float size, Color color, bool bold = false, bool centered = false, bool track = true)
    {
        var rect = Child(parent, "Text", left + width / 2f, y, width, height);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = size;
        label.color = color;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        label.richText = false;
        label.raycastTarget = false;
        label.text = value;
        if (track) themeTexts.Add((label, color));
        return label;
    }

    private Button MakeButton(Transform parent, string value, float left, float y, float width, Action click, bool bright = false)
        => MakeButton(parent, value, left, y, width, click, out _, bright);

    private Button MakeButton(Transform parent, string value, float left, float y, float width,
        Action click, out TextMeshProUGUI label, bool bright = false)
    {
        var rect = Block(parent, value, left, y, width, 35, bright ? ThemeButton : ThemeCard, track: false);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.gameObject.GetComponent<Image>();
        label = Text(rect, value, -width / 2f, 0, width, 35, 13, White, bold: true, centered: true);
        var caption = label;
        var border = Block(rect, "Button border", -width / 2f, 0, width, 35, Color.clear, track: false).gameObject.GetComponent<Image>();
        border.raycastTarget = false;
        themeButtons.Add(new StyledButton(button, caption, border, bright));
        Action activate = () =>
        {
            PulseButton(caption);
            click();
        };
        button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(activate));
        return button;
    }
}
