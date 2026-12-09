using System.Collections.Generic;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScheduleCashKit;

public sealed partial class CashMenu
{
    private sealed record StyledButton(Button Button, TextMeshProUGUI Caption, Image Border, bool Primary);
    private readonly List<StyledButton> themeButtons = new();
    private const float ButtonPressedScale = .93f;
    private static readonly Color DarkLabel = new(.08f, .09f, .11f);
    private Sprite? roundedFill;
    private Sprite? roundedBorder;
    private Sprite? squareFill;
    private Sprite? squareBorder;
    private Sprite? panelFill;
    private Sprite? panelBorder;
    private Image? chromeBorder;
    private TextMeshProUGUI? pulsingCaption;
    private float pulseElapsed;

    private void BuildPanelChrome(RectTransform panel)
    {
        panelFill ??= CreateSurface(13, borderOnly: false, shade: false);
        panelBorder ??= CreateSurface(13, borderOnly: true, shade: false);

        var shadow = Block(panel, "Panel shadow", -338, -5, 676, 419, new Color(0, 0, 0, .34f), track: false)
            .gameObject.GetComponent<Image>();
        SetShape(shadow, panelFill);
        shadow.raycastTarget = false;
        var face = Block(panel, "Panel surface", -333, 0, 666, 412, Ink).gameObject.GetComponent<Image>();
        SetShape(face, panelFill);
        var sidebar = Block(panel, "Navigation", -325, 0, 143, 395, Sidebar).gameObject.GetComponent<Image>();
        SetShape(sidebar, panelFill);
        chromeBorder = Block(panel, "Panel border", -333, 0, 666, 412, Color.clear, track: false)
            .gameObject.GetComponent<Image>();
        SetShape(chromeBorder, panelBorder);
        chromeBorder.raycastTarget = false;
        trim = Block(panel, "Accent", -313, 205, 103, 2, Accent, track: false).gameObject.GetComponent<Image>();
        trim.raycastTarget = false;
    }

    private void StyleButtons()
    {
        chromeBorder!.color = Color.Lerp(ThemeCard, ThemeText, .23f);
        Sprite fill;
        Sprite outline;
        if (Design.Rounded)
        {
            fill = roundedFill ??= CreateSurface(7, borderOnly: false);
            outline = roundedBorder ??= CreateSurface(7, borderOnly: true);
        }
        else
        {
            fill = squareFill ??= CreateSurface(0, borderOnly: false);
            outline = squareBorder ??= CreateSurface(0, borderOnly: true);
        }

        foreach (var style in themeButtons)
        {
            var button = style.Button;
            if (button == null) continue;

            Color face = style.Primary ? ThemeButton : ThemeCard;
            button.image.color = face;
            SetShape(button.image, fill);
            SetShape(style.Border, outline);
            style.Border.color = style.Primary
                ? Color.Lerp(face, ReadableLabel(face), .16f)
                : Color.Lerp(face, ThemeText, .22f);
            style.Caption.color = ReadableLabel(face);

            var colors = button.colors;
            colors.normalColor = new Color(.90f, .90f, .90f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(.94f, .94f, .94f);
            colors.pressedColor = new Color(.72f, .72f, .72f);
            colors.disabledColor = new Color(.64f, .64f, .64f, .65f);
            colors.colorMultiplier = 1.11f;
            colors.fadeDuration = Options.Motion ? .12f * (100f / Design.Speed) : 0f;
            button.colors = colors;
        }
    }

    private void StyleNavigation()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            bool active = i == tab;
            var fill = active ? Color.Lerp(ThemeCard, Accent, .30f) : Color.Lerp(ThemePanel, ThemeCard, .55f);
            tabs[i].image.color = fill;
            tabLabels[i].color = ReadableLabel(fill);
            tabMarkers[i].color = Accent;
            tabMarkers[i].enabled = active;
        }
    }

    private Color ReadableLabel(Color fill) => ReadableLabel(fill, ThemeText);

    private static Color ReadableLabel(Color fill, Color preferred)
    {
        float surface = Luminance(fill);
        float text = Luminance(preferred);
        float contrast = (Mathf.Max(surface, text) + .05f) / (Mathf.Min(surface, text) + .05f);
        if (contrast >= 4.5f)
            return preferred;
        return surface > .20f ? DarkLabel : Color.white;
    }

    private static float Luminance(Color color) =>
        .2126f * Mathf.GammaToLinearSpace(color.r) +
        .7152f * Mathf.GammaToLinearSpace(color.g) +
        .0722f * Mathf.GammaToLinearSpace(color.b);

    private void PulseButton(TextMeshProUGUI caption)
    {
        if (!Options.Motion) return;
        if (pulsingCaption != null) pulsingCaption.rectTransform.localScale = Vector3.one;
        pulsingCaption = caption;
        pulseElapsed = 0f;
        caption.rectTransform.localScale = new Vector3(ButtonPressedScale, ButtonPressedScale, 1f);
    }

    private void AnimateButton()
    {
        if (pulsingCaption == null) return;

        pulseElapsed += Time.unscaledDeltaTime * Design.Speed / 100f;
        float fraction = Options.Motion ? Mathf.Clamp01(pulseElapsed / .16f) : 1f;
        float scale = Mathf.Lerp(ButtonPressedScale, 1f, 1f - (1f - fraction) * (1f - fraction));
        pulsingCaption.rectTransform.localScale = new Vector3(scale, scale, 1f);
        if (fraction >= 1f) pulsingCaption = null;
    }

    private static void SetShape(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
    }

    private static Sprite CreateSurface(int radius, bool borderOnly, bool shade = true)
    {
        const int size = 36;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontUnloadUnusedAsset
        };
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Min(x + .5f, size - x - .5f);
                float py = Mathf.Min(y + .5f, size - y - .5f);
                float dx = Mathf.Max(radius - px, 0f);
                float dy = Mathf.Max(radius - py, 0f);
                float distance = radius > 0 && dx > 0f && dy > 0f
                    ? radius - Mathf.Sqrt(dx * dx + dy * dy)
                    : Mathf.Min(px, py);
                float coverage = Mathf.Clamp01(distance + .5f);
                float alpha = borderOnly ? coverage * Mathf.Clamp01(1.5f - distance) : coverage;
                float light = shade && !borderOnly ? Mathf.Lerp(.87f, 1f, y / (size - 1f)) : 1f;
                texture.SetPixel(x, y, new Color(light, light, light, alpha));
            }
        }
        texture.Apply(false, true);
        float edge = radius + 2;
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(edge, edge, edge, edge));
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sprite;
    }
}
