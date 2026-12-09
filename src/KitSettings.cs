using System;
using System.IO;
using System.Text.Json;

namespace ScheduleCashKit;

internal sealed record KitOptions(bool Hud = true, bool DetailedHud = true, bool RightHud = false,
    bool Motion = true, int Accent = 0, int Amount = 1000)
{
    internal KitOptions Validate() => this with
    {
        Accent = Math.Clamp(Accent, 0, 2),
        Amount = Math.Clamp(Amount, 0, 1_000_000)
    };
}

internal sealed record KitProfile(string Name, KitOptions Options);

internal sealed class KitSettings
{
    private static readonly JsonSerializerOptions Formatting = new() { WriteIndented = true };

    public KitOptions Options { get; set; } = new();
    public KitProfile?[] Profiles { get; set; } = new KitProfile?[3];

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
