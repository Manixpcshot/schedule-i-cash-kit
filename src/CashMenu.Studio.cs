using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScheduleCashKit;

public sealed partial class CashMenu
{
    private static readonly KitDesign DefaultDesign = new();
    private static readonly string[] MotionNames = { "Glide", "Zoom", "Fade" };
    private static readonly Rect[] IconAreas =
    {
        new(.040f, .530f, .275f, .300f), new(.343f, .530f, .305f, .300f), new(.673f, .530f, .299f, .300f),
        new(.036f, .159f, .297f, .312f), new(.344f, .159f, .302f, .312f), new(.673f, .159f, .299f, .312f)
    };
    private readonly List<(Image Element, Color Original)> themeBlocks = new();
    private readonly List<(TextMeshProUGUI Element, Color Original)> themeTexts = new();
    private readonly List<(Button Element, bool Primary)> themeButtons = new();
    private readonly List<RawImage> navigationArt = new();
    private readonly TMP_InputField[] colorInputs = new TMP_InputField[5];
    private readonly Image[] colorChips = new Image[5];
    private Texture2D? iconAtlas;
    private Sprite? roundedFace;
    private TMP_InputField? menuX;
    private TMP_InputField? menuY;
    private TextMeshProUGUI? scaleValue;
    private TextMeshProUGUI? opacityValue;
    private TextMeshProUGUI? speedValue;
    private TextMeshProUGUI? motionValue;
    private TextMeshProUGUI? shapeValue;
    private TextMeshProUGUI? iconsValue;
    private RectTransform? dragHandle;
    private Vector2? dragOrigin;
    private Vector2 dragStartPosition;
    private KitDesign Design => Options.Design ?? DefaultDesign;
    private Color ThemePanel => Hex(Design.Panel);
    private Color ThemeCard => Hex(Design.Card);
    private Color ThemeButton => Hex(Design.Button);
    private Color ThemeText => Hex(Design.Text);

    private static Color Hex(string hex) =>
        ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : White;

    private void BuildStudio(RectTransform page)
    {
        Text(page, "Design Studio", -160, 160, 270, 42, 30, White, bold: true);
        Text(page, "PALETTE  /  HEX RGB", -160, 113, 260, 20, 12, Muted, bold: true);
        Text(page, "Drag CASH KIT to move", 128, 113, 180, 20, 12, Muted);
        string[] labels = { "Accent", "Panel", "Cards", "Buttons", "Text" };
        for (int i = 0; i < labels.Length; i++)
        {
            float left = -160 + i * 95;
            Text(page, labels[i], left, 83, 87, 18, 12, White);
            colorChips[i] = Child(page, "Color sample", left + 75, 84, 16, 12).gameObject.AddComponent<Image>();
            colorChips[i].raycastTarget = false;
            colorInputs[i] = FieldInput(page, labels[i], "", left, 54, 87, 7, false);
        }

        MakeButton(page, "Apply colors", -160, 10, 145, ApplyColors, true);
        MakeButton(page, "", 2, 10, 145, () => ChangeDesign(Design with { Scale = Cycle(Design.Scale, 75, 110, 5) }), out var scale);
        MakeButton(page, "", 163, 10, 145, () => ChangeDesign(Design with { Opacity = Cycle(Design.Opacity, 60, 100, 10) }), out var opacity);
        MakeButton(page, "", -160, -32, 145, CycleMotion, out var movement);
        MakeButton(page, "", 2, -32, 145, () => ChangeDesign(Design with { Speed = Cycle(Design.Speed, 50, 180, 25) }), out var speed);
        MakeButton(page, "", 163, -32, 145, () => ChangeDesign(Design with { Rounded = !Design.Rounded }), out var shape);
        MakeButton(page, "", -160, -74, 145, () => ChangeDesign(Design with { Icons = !Design.Icons }), out var icons);
        Text(page, "POSITION (X / Y)", 2, -65, 145, 17, 11, Muted, bold: true);
        menuX = FieldInput(page, "Offset X", "0", 2, -91, 62, 4, true);
        menuY = FieldInput(page, "Offset Y", "0", 76, -91, 62, 4, true);
        MakeButton(page, "Move menu", 163, -74, 145, ApplyPosition, true);
        MakeButton(page, "Copy theme", -160, -128, 145, CopyTheme);
        MakeButton(page, "Paste theme", 2, -128, 145, PasteTheme);
        MakeButton(page, "Reset design", 163, -128, 145, () => SetOptions(Options with { Design = null }));
        scaleValue = scale;
        opacityValue = opacity;
        speedValue = speed;
        motionValue = movement;
        shapeValue = shape;
        iconsValue = icons;
    }

    private static int Cycle(int current, int min, int max, int step) => current >= max ? min : Math.Min(current + step, max);

    private void CycleMotion()
    {
        int next = Options.Motion ? Design.Motion + 1 : 0;
        SetOptions(Options with { Motion = next < MotionNames.Length, Design = Design with { Motion = next % MotionNames.Length } });
    }

    private void UpdateMenuDrag()
    {
        Vector2 mouse = Input.mousePosition;
        if (dragOrigin == null)
        {
            if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(dragHandle!, mouse) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect!, mouse, null, out Vector2 start))
            {
                dragOrigin = start;
                dragStartPosition = card!.anchoredPosition;
            }
            return;
        }

        if (!Input.GetMouseButton(0))
        {
            FinishDrag();
            return;
        }
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect!, mouse, null, out Vector2 position))
            return;
        Vector2 target = dragStartPosition + position - dragOrigin.Value;
        settings.Options = Options with
        {
            Design = Design with { X = Mathf.Clamp(Mathf.RoundToInt(target.x), -160, 160), Y = Mathf.Clamp(Mathf.RoundToInt(target.y), -110, 110) }
        };
    }

    private void FinishDrag()
    {
        if (dragOrigin == null) return;
        dragOrigin = null;
        RefreshStudio();
        SaveSettings();
    }

    private void ApplyColors()
    {
        var colors = Array.ConvertAll(colorInputs, input => input.text.Trim().TrimStart('#').ToUpperInvariant());
        if (Array.Exists(colors, color => !KitDesign.IsHex(color)))
        {
            Report("Enter six hex digits per color, such as FFA78A.", true);
            return;
        }

        ChangeDesign(Design with { Accent = colors[0], Panel = colors[1], Card = colors[2], Button = colors[3], Text = colors[4] });
    }

    private void ApplyPosition()
    {
        if (!int.TryParse(menuX!.text, out int x) || !int.TryParse(menuY!.text, out int y) ||
            x is < -160 or > 160 || y is < -110 or > 110)
        {
            Report("Enter X from -160 to 160 and Y from -110 to 110.", true);
            return;
        }
        ChangeDesign(Design with { X = x, Y = y });
    }

    private void CopyTheme()
    {
        var design = Design with { Accent = ColorUtility.ToHtmlStringRGB(Accent) };
        GUIUtility.systemCopyBuffer = System.Text.Json.JsonSerializer.Serialize(design);
        Report("Theme copied. Paste it in Design Studio to import it.");
    }

    private void PasteTheme()
    {
        string json = GUIUtility.systemCopyBuffer;
        if (string.IsNullOrWhiteSpace(json) || json.Length > 8192)
        {
            Report("Copy a Cash Kit theme first.", true);
            return;
        }

        try
        {
            var design = System.Text.Json.JsonSerializer.Deserialize<KitDesign>(json);
            if (design == null || !KitDesign.IsHex(design.Accent))
                throw new System.Text.Json.JsonException();
            ChangeDesign(design);
        }
        catch (System.Text.Json.JsonException)
        {
            Report("Clipboard does not contain a valid Cash Kit theme.", true);
        }
    }

    private void ChangeDesign(KitDesign design)
    {
        if (SetOptions(Options with { Design = design }))
            Report("Design saved. Use Profiles to keep multiple layouts.");
    }

    private void RefreshStudio()
    {
        string[] colors = { ColorUtility.ToHtmlStringRGB(Accent), Design.Panel, Design.Card, Design.Button, Design.Text };
        for (int i = 0; i < colors.Length; i++)
        {
            colorInputs[i].text = colors[i];
            colorChips[i].color = Hex(colors[i]);
        }
        scaleValue!.text = $"Scale {Design.Scale}%";
        opacityValue!.text = $"Panel opacity {Design.Opacity}%";
        speedValue!.text = $"Motion speed {Design.Speed}%";
        motionValue!.text = Options.Motion ? MotionNames[Design.Motion] : "Motion off";
        shapeValue!.text = Design.Rounded ? "Rounded buttons" : "Square buttons";
        iconsValue!.text = Design.Icons ? "Tab icons on" : "Tab icons off";
        menuX!.text = Design.X.ToString(CultureInfo.InvariantCulture);
        menuY!.text = Design.Y.ToString(CultureInfo.InvariantCulture);
    }

    private void AnimateCard()
    {
        float eased = visibility * visibility * (3f - 2f * visibility);
        fade!.alpha = eased;
        float shift = Design.Motion == 0 ? 20f * (1f - eased) : 0f;
        float zoom = Design.Motion == 1 ? 0.94f + 0.06f * eased : 1f;
        var room = canvasRect!.rect.size;
        float scale = Math.Min(Design.Scale / 100f, Math.Min((room.x - 24f) / 666f, (room.y - 24f) / 412f));
        scale = Math.Max(0.1f, scale);
        float maxX = Math.Max(0f, (room.x - 666f * scale) / 2f - 8f);
        float maxY = Math.Max(0f, (room.y - 412f * scale) / 2f - 8f);
        var position = new Vector2(Mathf.Clamp(Design.X, -maxX, maxX), Mathf.Clamp(Design.Y, -maxY, maxY) - shift);
        if (card!.anchoredPosition != position) card.anchoredPosition = position;
        var size = new Vector3(scale * zoom, scale * zoom, 1f);
        if (card.localScale != size) card.localScale = size;
    }

    private void ApplyTheme()
    {
        Color panel = ThemePanel;
        panel.a = Design.Opacity / 100f;
        foreach (var (element, original) in themeBlocks)
        {
            if (element == null) continue;
            if (original == Ink) element.color = panel;
            else if (original == Sidebar) element.color = Color.Lerp(panel, ThemeCard, 0.55f);
            else if (original == Field) element.color = Color.Lerp(ThemeCard, ThemeButton, 0.35f);
            else if (original == Surface) element.color = ThemeCard;
        }
        foreach (var (element, original) in themeTexts)
        {
            if (element != null)
                element.color = original == Muted ? Color.Lerp(ThemeText, ThemePanel, 0.26f) : ThemeText;
        }
        foreach (var (button, primary) in themeButtons)
        {
            if (button == null) continue;
            var face = button.image;
            face.color = primary ? ThemeButton : ThemeCard;
            face.sprite = Design.Rounded ? GetRoundedFace() : null;
            face.type = face.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, Accent, 0.24f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.73f, .68f, .77f);
            colors.fadeDuration = Options.Motion ? 0.20f * (100f / Design.Speed) : 0f;
            colors.colorMultiplier = 1.15f;
            button.colors = colors;
        }

        foreach (var icon in navigationArt)
            icon.enabled = Design.Icons;
        for (int i = 0; i < tabLabels.Length; i++)
        {
            var label = tabLabels[i];
            if (label == null) continue;
            label.rectTransform.anchoredPosition = new Vector2(Design.Icons && iconAtlas != null ? 16f : 0f, 0f);
        }
        if (tab == ItemsTab) DrawItems();
        RefreshStudio();
    }

    private Sprite GetRoundedFace()
    {
        if (roundedFace != null) return roundedFace;
        const int size = 32;
        const float radius = 7f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - (x + .5f), (x + .5f) - (size - radius), 0);
                float dy = Mathf.Max(radius - (y + .5f), (y + .5f) - (size - radius), 0);
                float alpha = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();
        roundedFace = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
        return roundedFace;
    }

    private void AddNavigationIcon(Transform parent, int index)
    {
        try
        {
            if (iconAtlas == null)
            {
                using Stream source = typeof(CashMenu).Assembly.GetManifestResourceStream("ScheduleCashKit.Assets.NavigationIcons.png")!;
                using var buffer = new MemoryStream();
                source.CopyTo(buffer);
                iconAtlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(iconAtlas, buffer.ToArray()))
                    throw new InvalidOperationException("Icon atlas could not be decoded.");
                iconAtlas.wrapMode = TextureWrapMode.Clamp;
            }

            var icon = Child(parent, "Tab icon", -40, 0, 27, 27).gameObject.AddComponent<RawImage>();
            icon.texture = iconAtlas;
            icon.uvRect = IconAreas[index];
            icon.raycastTarget = false;
            navigationArt.Add(icon);
        }
        catch (Exception exception)
        {
            LoggerInstance.Warning("Navigation icon: " + exception.Message);
        }
    }
}
