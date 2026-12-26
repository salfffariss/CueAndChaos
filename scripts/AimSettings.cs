using Godot;
using System;

namespace CueAndChaos;

internal sealed class AimSettings
{
    public const int Min = 25, Max = 200, Step = 5, Default = 100;
    private readonly string _path;
    private readonly string _section;
    private bool _changed;
    public int Percent { get; private set; } = Default;
    public float Scale => Percent / 100f;

    public AimSettings(string path = "user://controls.cfg", string section = "aim")
    {
        _path = path;
        _section = section;
        if (!FileAccess.FileExists(path)) return;
        using var config = new ConfigFile();
        if (config.Load(path) != Error.Ok) return;
        var value = config.GetValue(_section, "sensitivity", Default);
        if (value.VariantType == Variant.Type.Int && value.AsInt64() is >= Min and <= Max)
            Percent = Round(value.AsInt32());
    }

    private static int Round(float percent) =>
        Mathf.RoundToInt(Mathf.Clamp(percent, Min, Max) / Step) * Step;

    public void Adjust(float percent)
    {
        int next = Round(percent);
        if (next == Percent) return;
        Percent = next;
        _changed = true;
    }

    public void Save()
    {
        if (!_changed) return;
        using var config = new ConfigFile();
        if (FileAccess.FileExists(_path)) config.Load(_path);
        config.SetValue(_section, "sensitivity", Percent);
        var error = config.Save(_path);
        if (error == Error.Ok) _changed = false;
        else GD.PushWarning($"Sensitivitas hanya berlaku sampai game ditutup ({error}).");
    }
}
