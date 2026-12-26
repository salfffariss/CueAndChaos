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

            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await CaptureWalk(main, folder, "jelajah.png");
            Act(main, "pause");
            await CaptureWalk(main, folder, "kamera-jelajah.png");
            Act(main, "pause");
            Act(main, "interact");
            if (!main.Aiming) throw new InvalidOperationException("E saat menghadap meja");
            Act(main, "cancel_aim");
            await Capture(main, false, Path.Combine(folder, "perspektif.png"));
            Toggle(main);
            await Capture(main, true, Path.Combine(folder, "tampak-atas.png"));
            Act(main, "rack_full");
            await Capture(main, true, Path.Combine(folder, "9-ball.png"));
            Act(main, "rack_tutorial");
            Toggle(main);
            CheckCamera(main, false);
            Act(main, "interact");
            // Advance the transition and power meter independent of the graphics frame rate.
            main._Process(.46);
            Act(main, "shoot");
            main._PhysicsProcess(.58);
            main.SetPhysicsProcess(false);
            await Capture(main, false, Path.Combine(folder, "bidik.png"));
            Act(main, "cancel_aim");
            main.SetPhysicsProcess(true);
            Toggle(main);
            Act(main, "interact");
            await Capture(main, true, Path.Combine(folder, "bidik-atas.png"));
            Act(main, "cancel_aim");
            Act(main, "pause");
            await Capture(main, true, Path.Combine(folder, "sensitivitas.png"));
            Act(main, "pause");
            using var stats = new InputEventKey { Keycode = Key.F3, Pressed = true };
            main._UnhandledInput(stats);
            if (!main.ShowStats) throw new InvalidOperationException("F3");
            main.SetPhysicsProcess(false);
            await Capture(main, true, Path.Combine(folder, "uji-awal.png"));
            using var preset = new InputEventKey { Keycode = Key.F4, Pressed = true };
            main._UnhandledInput(preset);
            for (int i = 0; i < 50; i++) main._PhysicsProcess(1d / 60);
            if (!main.Table.Moving) throw new InvalidOperationException("Pukulan uji");
            await Capture(main, true, Path.Combine(folder, "pengukuran.png"));
            for (int i = 0; i < 600 && main.Table.Moving; i++) main._PhysicsProcess(1d / 60);
            if (main.Table.Moving) throw new InvalidOperationException("Uji belum selesai");
            await Capture(main, true, Path.Combine(folder, "hasil-pukulan.png"));
            Act(main, "leave_table");
            main.SetPhysicsProcess(true);
            var player = main.GetNode<Walker>("Walker");
            player.Rotation = new(0,-1.095f,0);
            player.GetNode<Node3D>("Head").Rotation = new(.055f,0,0);
            await CaptureWalk(main, folder, "pintu.png", false);
            player.Position = new(-2.65f,.001f,-1.45f);
            player.Rotation = new(0,-2.07f,0);
            await CaptureWalk(main, folder, "sisi-meja.png", false);
            player.Rotation = new(0,Mathf.Pi / 2,0);
            await CaptureWalk(main, folder, "rak-stik.png", false);
            GD.Print("CNC | Tiga kamera OK");
            GetTree().Quit(0);
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void Toggle(Main main) => Act(main, "toggle_view");

    private static void Act(Main main, string action)
    {
        using var input = new InputEventAction { Action = action, Pressed = true };
        main._UnhandledInput(input);
    }

    private static Camera3D CheckCamera(Main main, bool top)
    {
        var camera = main.GetNode<Camera3D>(top ? "Overhead" : "Perspective");
        if (!camera.Current || main.GetNode<Node3D>("TrainingRoom/Grid").Visible ||
            main.GetNode<Node3D>("TrainingRoom/Pendants").Visible == top)
            throw new InvalidOperationException($"Status kamera {camera.Name} tidak sesuai.");
        return camera;
    }

    private async Task CaptureWalk(Main main, string folder, string name, bool focus = true)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        for (int i = 0; i < 4; i++)
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (!main.Roaming || main.CanInteract != focus || !main.Camera.Current || main.Camera.Name != "CameraFPS")
            throw new InvalidOperationException("Kamera jelajah atau akses meja tidak siap");
        using var image = GetViewport().GetTexture().GetImage();
        if (image.IsEmpty() || image.SavePng(Path.Combine(folder,name)) != Error.Ok)
            throw new IOException("Pratinjau jelajah gagal");
        GD.Print("CNC | CameraFPS | ", image.GetSize(), " | ", name);
    }

    private async Task Capture(Main main, bool top, string path)
    {
        for (int frame = 0; frame < 4; frame++)
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var camera = CheckCamera(main, top);
        var set = main.GetNode<Node3D>("TrainingRoom/TableAnchor/BilliardSet");
        if (main.Aiming)
        {
            if (!set.GetNode<Node3D>("Cue").Visible ||
                !camera.IsPositionInFrustum(TableView.Centre(main.Table.White.Position)))
                throw new InvalidOperationException("Putih atau stik tidak tersedia.");
        }
        else
        {
            foreach (float x in new[] { -1.25f, 1.25f })
            foreach (float z in new[] { -0.7f, 0.7f })
                if (!camera.IsPositionInFrustum(set.ToGlobal(new Vector3(x, 0.85f, z))))
                    throw new InvalidOperationException("Sudut atas meja terpotong.");
            foreach (var ball in main.Table.Balls)
                if (!camera.IsPositionInFrustum(set.ToGlobal(TableView.Centre(ball.Position))))
                    throw new InvalidOperationException($"Bola {ball.Id} di luar kamera.");
        }
        using var shot = GetViewport().GetTexture().GetImage();
        if (shot.IsEmpty() || shot.SavePng(path) != Error.Ok)
            throw new IOException("Gagal menyimpan pratinjau kamera.");
        GD.Print("CNC | ", camera.Name, " | ", shot.GetSize(), " | ", Path.GetFileName(path));
    }
}
