using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Taken.Cat;

/// <summary>
/// The numbers that shape the kitten's head, tuned by eye with the viewer's sliders and kept in
/// <c>cat_face.json</c> at the project root. Centimetres, relative to the head's centre; the face
/// looks along +Z.
/// </summary>
public sealed class Face
{
    /// <summary>One slider. <c>Body</c>: it shapes the sculpted body, which takes a moment to rebuild.</summary>
    public readonly record struct Setting(string Key, string Label, float Min, float Max, float Default, bool Body = false);

    public static readonly Setting[] Settings =
    [
        new("headWidth", "Testa: larghezza (occhi)", 3.5f, 6.5f, 5.0f),
        new("crownWidth", "Testa: larghezza in cima", 1.5f, 5.0f, 3.2f),
        new("crownHeight", "Testa: altezza cranio", 2.5f, 5.5f, 4.0f),
        new("chinDrop", "Testa: altezza mento", 2.5f, 5.5f, 3.6f),
        new("chinWidth", "Mento: larghezza", 0.6f, 3.5f, 1.6f),
        new("jawWidth", "Mascella: larghezza", 1.5f, 5.5f, 3.4f),
        new("faceDepth", "Viso: sporgenza", 1.5f, 4.5f, 2.8f),
        new("backDepth", "Nuca: profondità", 2.0f, 5.0f, 3.4f),
        new("eyeSpacing", "Occhi: distanza", 1.0f, 3.2f, 2.0f),
        new("eyeHeight", "Occhi: altezza", -1.5f, 1.5f, -0.2f),
        new("eyeWidth", "Occhi: larghezza", 0.3f, 1.2f, 0.56f),
        new("eyeTall", "Occhi: altezza ovale", 0.4f, 1.6f, 0.85f),
        new("noseHeight", "Naso: altezza", -2.5f, 0.0f, -1.05f),
        new("noseSize", "Naso: grandezza", 0.2f, 0.9f, 0.45f),
        new("muzzle", "Muso: sporgenza", 0.0f, 1.5f, 0.45f),
        new("muzzleWidth", "Muso: larghezza", 0.6f, 2.5f, 1.2f),
        new("earSize", "Orecchie: grandezza", 2.0f, 6.0f, 3.3f),
        new("earSpread", "Orecchie: distanza", 1.5f, 5.5f, 3.3f),
        new("earTilt", "Orecchie: inclinazione", -0.5f, 1.0f, 0.25f),
        new("earBase", "Orecchie: base", 1.5f, 4.5f, 3.3f),
        new("earHeight", "Orecchie: altezza della base", -2.5f, 2.5f, 0f),
        new("earForward", "Orecchie: avanti / indietro", -2.5f, 3f, 0.7f),
        new("earSlope", "Orecchie: pendenza della base", 0f, 1.5f, 0.6f),
        new("earDepth", "Orecchie: spessore (davanti-dietro)", 0.8f, 4f, 2.3f),
        new("earBackHeight", "Orecchie: altezza del retro", -2.5f, 2.5f, 0f),
        new("earBackOut", "Orecchie: retro in fuori", -1.5f, 1.5f, 0.1f),
        new("earLean", "Orecchie: punta avanti / indietro", -2.5f, 2.5f, 0f),
        new("earTwist", "Orecchie: rotazione verso l'esterno", -45f, 45f, 0f),
        new("earSink", "Orecchie: affondamento in giù", 0f, 3f, 1.3f),
        new("earSinkIn", "Orecchie: affondamento verso dentro", -1f, 2f, 0.25f),
        new("earRim", "Orecchie: bordo della cavità", 0.05f, 0.45f, 0.22f),
        new("earHollow", "Orecchie: profondità della cavità", 0.1f, 0.9f, 0.55f),
        new("rumpSize", "Sedere: grandezza", 0.7f, 1.4f, 1f, true),
        new("bellyWidth", "Pancino: larghezza", 0.7f, 1.5f, 1f, true),
        new("bellyHeight", "Pancino: altezza", 0.7f, 1.4f, 1f, true),
        new("bellyLength", "Pancino: lunghezza", 0.7f, 1.4f, 1f, true),
        new("bellyDrop", "Pancino: quanto scende", -1.5f, 2f, 0f, true),
        new("chestWidth", "Petto: larghezza", 0.7f, 1.5f, 1f, true),
        new("chestDrop", "Petto: quanto scende", -1.5f, 2f, 0f, true),
        new("armThick", "Zampe davanti: spessore in alto", 0.6f, 1.5f, 1f, true),
        new("armAnkle", "Zampe davanti: spessore caviglia", 0.6f, 1.6f, 1f, true),
        new("armSpread", "Zampe davanti: distanza", -0.8f, 1f, 0f, true),
        new("handSize", "Zampette davanti: grandezza", 0.6f, 1.6f, 1f, true),
        new("handLength", "Zampette davanti: lunghezza", -0.8f, 1.5f, 0f, true),
        new("thighSize", "Cosce: grandezza", 0.7f, 1.5f, 1f, true),
        new("shinThick", "Zampe dietro: spessore", 0.6f, 1.5f, 1f, true),
        new("legSpread", "Zampe dietro: distanza", -0.8f, 1f, 0f, true),
        new("footSize", "Zampette dietro: grandezza", 0.6f, 1.6f, 1f, true),
        new("footLength", "Zampette dietro: lunghezza", -0.8f, 1.5f, 0f, true),
    ];

    private readonly Dictionary<string, float> _values = [];

    public float this[string key]
    {
        get => _values.TryGetValue(key, out var v) ? v : Default(key);
        set => _values[key] = value;
    }

    private static float Default(string key)
    {
        foreach (var s in Settings) if (s.Key == key) return s.Default;
        throw new KeyNotFoundException(key);
    }

    public static string FilePath => ProjectSettings.GlobalizePath("res://cat_face.json");

    public static Face Load()
    {
        var face = new Face();
        if (!System.IO.File.Exists(FilePath)) return face;
        var saved = JsonSerializer.Deserialize<Dictionary<string, float>>(System.IO.File.ReadAllText(FilePath));
        if (saved is null) return face;
        foreach (var s in Settings)
            if (saved.TryGetValue(s.Key, out var v)) face[s.Key] = v;
        return face;
    }

    public void Save()
    {
        var all = new SortedDictionary<string, float>();
        foreach (var s in Settings) all[s.Key] = MathF.Round(this[s.Key], 3);
        System.IO.File.WriteAllText(FilePath, JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>A snapshot, safe to read on another thread while the sliders keep changing this one.</summary>
    public Face Copy()
    {
        var copy = new Face();
        foreach (var (key, value) in _values) copy._values[key] = value;
        return copy;
    }

    public void Reset() => _values.Clear();
}
