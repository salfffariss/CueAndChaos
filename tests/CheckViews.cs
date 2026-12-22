using Godot;
using System;
using System.IO;
using System.Threading.Tasks;

namespace CueAndChaos.Tests;

/// <summary>Uji kamera dengan renderer aktif. Jalankan scene ini dari editor atau Xvfb.</summary>
public partial class CheckViews : Node
{
    public override async void _Ready()
    {
        try
        {
            var main = GetNode<Main>("Main");
            string folder = OS.GetEnvironment("CNC_PREVIEW_DIR");
            if (string.IsNullOrWhiteSpace(folder))
                folder = ProjectSettings.GlobalizePath("user://preview");
            Directory.CreateDirectory(folder);

            await Capture(main, false, Path.Combine(folder, "perspektif.png"));
            Toggle(main);
            await Capture(main, true, Path.Combine(folder, "tampak-atas.png"));
            Toggle(main);
            CheckCamera(main, false);
            GD.Print("CNC | Dua kamera OK");
            GetTree().Quit(0);
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void Toggle(Main main)
    {
        using var input = new InputEventAction { Action = "toggle_view", Pressed = true };
        main._UnhandledInput(input);
    }

    private static Camera3D CheckCamera(Main main, bool top)
    {
        var camera = main.GetNode<Camera3D>(top ? "Overhead" : "Perspective");
        if (!camera.Current || main.GetNode<Node3D>("TrainingRoom/Grid").Visible != top ||
            main.GetNode<Node3D>("TrainingRoom/Pendants").Visible == top)
            throw new InvalidOperationException($"Status kamera {camera.Name} tidak sesuai.");
        return camera;
    }

    private async Task Capture(Main main, bool top, string path)
    {
        for (int frame = 0; frame < 4; frame++)
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var camera = CheckCamera(main, top);
        var set = main.GetNode<Node3D>("TrainingRoom/TableAnchor/BilliardSet");
        foreach (float x in new[] { -1.25f, 1.25f })
        foreach (float z in new[] { -0.7f, 0.7f })
            if (!camera.IsPositionInFrustum(set.ToGlobal(new Vector3(x, 0.85f, z))))
                throw new InvalidOperationException("Sudut atas meja terpotong.");
        using var shot = GetViewport().GetTexture().GetImage();
        if (shot.IsEmpty() || shot.SavePng(path) != Error.Ok)
            throw new IOException("Gagal menyimpan pratinjau kamera.");
        GD.Print("CNC | ", camera.Name, " | ", shot.GetSize(), " | ", Path.GetFileName(path));
    }
}
