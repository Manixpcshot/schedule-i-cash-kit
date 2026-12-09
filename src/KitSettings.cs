using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text.Json;

namespace ScheduleCashKit;

internal sealed record KitOptions(bool Hud = true, bool DetailedHud = true, bool RightHud = false,
    bool Motion = true, int Accent = 0, int Amount = 1000, KitDesign? Design = null)
{
    internal KitOptions Validate() => this with
    {
        Accent = Math.Clamp(Accent, 0, 2),
        Amount = Math.Clamp(Amount, 0, 1_000_000),
        Design = Design?.Validate()
    };
}

internal sealed record KitDesign(string Accent = "", string Panel = "171B22", string Card = "28313E",
    string Button = "FBB579", string Text = "F7F1E8", int Scale = 100, int Opacity = 100,
    int X = 0, int Y = 0, int Motion = 0, int Speed = 100, bool Rounded = true, bool Icons = true)
{
    internal static bool IsHex(string? value) => TryHex(value, out _);

    internal static bool TryHex(string? value, out uint rgb)
    {
        rgb = 0;
        return value?.Length == 6 &&
            uint.TryParse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb);
    }

    internal KitDesign Validate()
    {
        var defaults = new KitDesign();
        return this with
        {
            Accent = IsHex(Accent) ? Accent : "",
            Panel = IsHex(Panel) ? Panel : defaults.Panel,
            Card = IsHex(Card) ? Card : defaults.Card,
            Button = IsHex(Button) ? Button : defaults.Button,
            Text = IsHex(Text) ? Text : defaults.Text,
            Scale = Math.Clamp(Scale, 75, 110),
            Opacity = Math.Clamp(Opacity, 60, 100),
            X = Math.Clamp(X, -160, 160),
            Y = Math.Clamp(Y, -110, 110),
            Motion = Math.Clamp(Motion, 0, 2),
            Speed = Math.Clamp(Speed, 50, 180)
        };
    }
}

internal sealed record KitProfile(string Name, KitOptions Options);

internal sealed class KitSettings
{
    private static readonly JsonSerializerOptions Formatting = new() { WriteIndented = true };

    public KitOptions Options { get; set; } = new();
    public KitProfile?[] Profiles { get; set; } = new KitProfile?[3];
    public string[] Favorites { get; set; } = Array.Empty<string>();

    internal static KitSettings Read(string path)
    {
        if (!File.Exists(path))
            return new KitSettings();

        var data = JsonSerializer.Deserialize<KitSettings>(File.ReadAllText(path)) ?? new KitSettings();
        data.Options = (data.Options ?? new KitOptions()).Validate();
        var slots = new KitProfile?[3];
        for (int i = 0; i < Math.Min(slots.Length, data.Profiles?.Length ?? 0); i++)
        {
            if (data.Profiles![i] is { Name: { Length: > 0 and <= 24 }, Options: not null } profile)
                slots[i] = profile with { Options = profile.Options.Validate() };
        }
        data.Profiles = slots;
        data.Favorites = (data.Favorites ?? Array.Empty<string>())
            .Where(id => id is { Length: > 0 and <= 128 }).Distinct(StringComparer.OrdinalIgnoreCase).Take(1000).ToArray();
        return data;
    }

    internal void Write(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, Formatting));
        File.Move(temporary, path, overwrite: true);
    }
}
