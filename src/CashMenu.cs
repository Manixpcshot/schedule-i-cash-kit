using System;
using System.Globalization;
using Il2CppFishNet;
using Il2CppInterop.Runtime;
using Il2CppTMPro;
using UnityEngine.Events;
using UnityEngine.UI;
using Il2CppScheduleOne.Money;
using Il2CppScheduleOne.Persistence;
using Il2CppScheduleOne.PlayerScripts;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(ScheduleCashKit.CashMenu), "Schedule I Cash Kit", "0.1.0", "Manixpcshot")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ScheduleCashKit;

public sealed class CashMenu : MelonMod
{
    private const float MaximumCash = 1_000_000;
    private static readonly Color Ink = new(0.055f, 0.083f, 0.076f);
    private static readonly Color Panel = new(0.10f, 0.16f, 0.14f);
    private static readonly Color Mint = new(0.63f, 0.96f, 0.71f);
    private static readonly Color Soft = new(0.72f, 0.79f, 0.75f);
    private bool open;
    private bool cursorWasVisible;
    private CursorLockMode previousLock;
    private float visibility;
    private TMP_InputField? amount;
    private string message = "";
    private bool failed;
    private GameObject? overlay;
    private CanvasGroup? fade;
    private CanvasGroup? controls;
    private TextMeshProUGUI? balance;
    private TextMeshProUGUI? status;
    public override void OnInitializeMelon()
    {
        LoggerInstance.Msg("F5 opens Cash Kit. Load a solo world before changing cash.");
    }

    public override void OnUpdate()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            if (open)
            {
                Close();
                return;
            }

            previousLock = Cursor.lockState;
            cursorWasVisible = Cursor.visible;
            Open();
        }

        if (overlay == null)
            return;

        visibility = Mathf.MoveTowards(visibility, open ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        fade!.alpha = visibility;
        if (!open && visibility <= 0f)
        {
            overlay.SetActive(false);
            return;
        }

        if (open)
            Refresh();
    }

    public override void OnLateUpdate()
    {
        if (!open)
            return;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public override void OnSceneWasUnloaded(int buildIndex, string sceneName) => Close();

    public override void OnApplicationQuit() => Close();

    private void Close()
    {
        if (!open)
            return;

        open = false;
        if (fade != null)
            fade.blocksRaycasts = false;
        Cursor.lockState = previousLock;
        Cursor.visible = cursorWasVisible;
    }

    private static MoneyManager? GetSoloWallet()
    {
        var loads = LoadManager.Instance;
        if (loads == null || !loads.IsGameLoaded || loads.IsLoading || Player.Local == null ||
            !InstanceFinder.IsServer || !InstanceFinder.IsClient)
            return null;

        var clients = InstanceFinder.ServerManager?.Clients;
        return clients != null && clients.Count == 1 ? MoneyManager.Instance : null;
    }

    private void ChangeCash(bool set, int? preset = null)
    {
        var wallet = GetSoloWallet();
        if (wallet == null)
        {
            Report("Load a solo world to change cash.", true);
            return;
        }

        int value = preset.GetValueOrDefault();
        if (preset == null && !int.TryParse(amount?.text, NumberStyles.None, CultureInfo.InvariantCulture, out value))
        {
            Report("Enter a whole-dollar amount from 0 to 1,000,000.", true);
            return;
        }

        float current = wallet.cashBalance;
        double target = set ? value : (double)current + value;
        if (value < 0 || (!set && value == 0) || target < 0 || target > MaximumCash)
        {
            Report("Enter a valid amount. The resulting limit is $1,000,000.", true);
            return;
        }

        if (Math.Abs(target - current) < 0.01)
        {
            Report($"Cash is already {FormatCash(current)}.", false);
            return;
        }

        try
        {
            wallet.ChangeCashBalance((float)target - current, true, false);
            float actual = wallet.cashBalance;
            if (Math.Abs(actual - target) > 0.08)
            {
                Report("The game did not apply that amount.", true);
                return;
            }

            Report($"Cash updated to {FormatCash(actual)}.", false);
            LoggerInstance.Msg($"Cash updated from {FormatCash(current)} to {FormatCash(actual)}.");
        }
        catch (Exception exception)
        {
            Report("The game returned an error. See the MelonLoader log.", true);
            LoggerInstance.Error(exception.ToString());
        }
    }

    private void Report(string text, bool error)
    {
        message = text;
        failed = error;
    }

    private static string FormatCash(float value) => "$" + value.ToString("N2", CultureInfo.InvariantCulture);

    private void Open()
    {
        try
        {
            if (overlay == null)
                BuildPanel();

            message = "";
            overlay!.SetActive(true);
            fade!.blocksRaycasts = true;
            open = true;
        }
        catch (Exception exception)
        {
            if (overlay != null)
                UnityEngine.Object.Destroy(overlay);
            overlay = null;
            LoggerInstance.Error(exception.ToString());
        }
    }

    private void Refresh()
    {
        var wallet = GetSoloWallet();
        controls!.interactable = wallet != null;
        controls.blocksRaycasts = wallet != null;
        string cash = wallet == null ? "—" : FormatCash(wallet.cashBalance);
        if (balance!.text != cash)
            balance.text = cash;

        string footer = wallet == null ? "Load a solo world to enable cash controls." : message;
        if (status!.text != footer)
            status.text = footer;
        status.color = failed && wallet != null ? new Color(1f, 0.66f, 0.57f) : Soft;
    }

    private void BuildPanel()
    {
        overlay = new GameObject("Schedule I Cash Kit");
        var canvas = overlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        overlay.AddComponent<GraphicRaycaster>();
        var scaler = overlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 600);
        scaler.matchWidthOrHeight = 1f;
        fade = overlay.AddComponent<CanvasGroup>();
        fade.alpha = 0f;

        var backdrop = Child(overlay.transform, "Backdrop", 0, 0, 0, 0);
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        backdrop.offsetMin = Vector2.zero;
        backdrop.offsetMax = Vector2.zero;
        backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.52f);

        var panel = Child(backdrop, "Panel", 0, 0, 480, 310);
        panel.gameObject.AddComponent<Image>().color = Ink;
        Block(panel, "Accent", -240, 151, 480, 4, Mint);
        Text(panel, "Cash Kit", -216, 113, 350, 42, 31, Color.white, bold: true);
        Text(panel, "SCHEDULE I   /   SOLO", -213, 94, 290, 22, 13, Soft);
        Button(panel, "F5", 168, 117, 48, 29, Close, Panel, Soft);

        Block(panel, "Cash card", -216, 44, 432, 70, Panel);
        Text(panel, "CASH ON HAND", -201, 63, 200, 21, 13, Soft);
        balance = Text(panel, "—", -201, 34, 400, 38, 27, Mint, bold: true);

        var body = Child(panel, "Controls", 0, 0, 480, 310);
        controls = body.gameObject.AddComponent<CanvasGroup>();
        Button(body, "+ $1,000", -216, -22, 136, 34, () => ChangeCash(false, 1_000), Mint, Ink);
        Button(body, "+ $10,000", -68, -22, 136, 34, () => ChangeCash(false, 10_000), Mint, Ink);
        Button(body, "+ $99,999", 80, -22, 136, 34, () => ChangeCash(false, 99_999), Mint, Ink);

        Text(body, "CUSTOM AMOUNT  ($)", -216, -62, 200, 21, 13, Soft);
        var field = Block(body, "Amount", -216, -92, 200, 35, Panel);
        var entry = Text(field, "1000", -90, 0, 180, 34, 17, Color.white);
        amount = field.gameObject.AddComponent<TMP_InputField>();
        amount.textViewport = entry.rectTransform;
        amount.textComponent = entry;
        amount.characterLimit = 7;
        amount.contentType = TMP_InputField.ContentType.IntegerNumber;
        amount.text = "1000";

        Button(body, "Add Cash", -4, -92, 104, 35, () => ChangeCash(false), Mint, Ink);
        Button(body, "Set Cash", 112, -92, 104, 35, () => ChangeCash(true), Panel, Soft);
        status = Text(panel, "", -216, -130, 432, 26, 13, Soft);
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

    private static RectTransform Block(Transform parent, string name, float left, float y,
        float width, float height, Color color)
    {
        var rect = Child(parent, name, left + width / 2f, y, width, height);
        rect.gameObject.AddComponent<Image>().color = color;
        return rect;
    }

    private static TextMeshProUGUI Text(Transform parent, string value, float left, float y,
        float width, float height, float size, Color color, bool bold = false, bool centered = false)
    {
        var rect = Child(parent, "Text", left + width / 2f, y, width, height);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.color = color;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    private static void Button(Transform parent, string value, float left, float y, float width, float height,
        Action click, Color background, Color foreground)
    {
        var rect = Block(parent, value, left, y, width, height, background);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.gameObject.GetComponent<Image>();
        button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(click));
        Text(rect, value, -width / 2f, 0, width, height, 14, foreground, bold: true, centered: true);
    }
}
