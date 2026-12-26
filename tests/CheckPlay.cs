using Godot;
using static CueAndChaos.Tests.TestInput;
using System;
using System.Threading.Tasks;
using State = CueAndChaos.Main.PlayState;

namespace CueAndChaos.Tests;

public partial class CheckPlay : Node
{
    private Main _game = null!;
    private TablePhysics Table => _game.Table;

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private Vector2 Move(Vector2 tablePoint)
    {
        Vector2 point = GetViewport().GetFinalTransform() * _game.Camera.UnprojectPosition(TableView.Centre(tablePoint));
        Send(new InputEventMouseMotion { Position = point, GlobalPosition = point });
        return point;
    }

    private void Expect(bool valid, string reason)
    {
        if (!valid) throw new InvalidOperationException($"{reason} | {_game.State}, {_game.Power:F2}, {Table.Shots}");
    }

    private async Task Finish()
    {
        for (int i = 0; i < 800 && _game.State is State.Rolling or State.Stroke; i++) await Frames(1);
        Expect(!Table.Moving && _game.State != State.Stroke, "Pukulan belum selesai");
    }

    private void CheckSensitivity()
    {
        // This test must not overwrite the player's preferences.
        string path = $"user://controls-test-{Guid.NewGuid():N}.cfg";
        var original = _game.Sensitivity;
        try
        {
            _game.Sensitivity = new AimSettings(path);
            Expect(_game.Sensitivity.Percent == 100, "Sensitivitas awal");
            Tap(Key.E);
            Send(new InputEventMouseMotion { ScreenRelative = new(100, 0) });
            Expect(Mathf.IsEqualApprox(_game.Direction.Angle(), .25f), "Putaran mouse 100%");
            Tap(Key.Escape);
            Tap(Key.Left);
            Expect(_game.Paused && _game.Sensitivity.Percent == 95, "Koreksi 5%");
            Tap(Key.Home);
            Expect(_game.Sensitivity.Percent == 100, "Default");
            var rect = GetViewport().GetVisibleRect();
            Vector2 Slider(float offset) => GetViewport().GetFinalTransform() * (rect.GetCenter() + new Vector2(offset, 6));
            Click(true, Slider(232));
            Expect(_game.Sensitivity.Percent == 200, "Maksimum slider");
            Send(new InputEventMouseMotion { Position = Slider(-280), ButtonMask = MouseButtonMask.Left });
            Expect(_game.Sensitivity.Percent == 25, "Minimum slider");
            Send(new InputEventMouseMotion { Position = Slider(-166), ButtonMask = MouseButtonMask.Left });
            Click(false, Slider(-166));
            Tap(Key.Escape);
            Expect(!_game.Paused && _game.State == State.Aim && Table.Shots == 0, "Geser tanpa memukul");
            _game.Sensitivity = new AimSettings(path);
            Expect(_game.Sensitivity.Percent == 50, "Simpan dan muat sensitivitas");
            Send(new InputEventMouseMotion { ScreenRelative = new(100, 0) });
            Expect(Mathf.IsEqualApprox(_game.Direction.Angle(), .375f), "Putaran mouse 50%");
            Send(new InputEventMouseMotion { ScreenRelative = new(100, 0), ShiftPressed = true });
            Expect(Mathf.IsEqualApprox(_game.Direction.Angle(), .3975f), "Shift halus 50%");
            Input.ActionPress("move_right");
            _game._PhysicsProcess(.1);
            Input.ActionRelease("move_right");
            Expect(Mathf.IsEqualApprox(_game.Direction.Angle(), .4475f), "Putaran tombol 50%");
            Tap(Key.E);
            Tap(Key.F3);
            Expect(_game.ShowStats, "Pengukuran F3");
            Tap(Key.F3);
            Expect(!_game.ShowStats, "Sembunyikan pengukuran");
        }
        finally
        {
            _game.Sensitivity = original;
            if (FileAccess.FileExists(path)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
        }
    }

    private async Task Play()
    {
        await Frames(3);
        Expect(_game.Roaming && _game.CanInteract && Table.Remaining == 4, "Awal jelajah");
        Tap(Key.Tab);
        Expect(!_game.Roaming && _game.Top, "Masuk meja dari atas");
        Tap(Key.Tab);
        Expect(_game.State == State.Ready && Table.Remaining == 4, "Awal tutorial");
        CheckSensitivity();
        Tap(Key.F4);
        Expect(_game.State == State.Ready, "Uji hanya saat pengukuran aktif");
        Tap(Key.F3);
        foreach (bool full in new[] { false, true })
        {
            Tap(full ? Key.Key2 : Key.Key1);
            Tap(Key.F4);
            Expect(_game.State == State.Stroke && _game.Power == (full ? 1f : .5f), "Daya uji");
            await Finish();
            Expect(Table.Last.FirstContact == 1 &&
                   Mathf.IsEqualApprox(Table.Last.InitialSpeed, full ? 5.35f : 2.255f), "Uji pembuka");
            Expect(Math.Abs(Table.Last.Elapsed - (full ? 5.95 : 4.69)) < .05, "Durasi pembuka");
            Tap(Key.F4);
            Expect(_game.State == State.Ready && Table.Shots == 1, "Uji hanya saat susunan baru");
        }
        Tap(Key.F3);
        Tap(Key.Key1);
        Tap(Key.E);
        await Frames(1);
        Expect(_game.State == State.Aim, "E tidak masuk bidik");
        Click(true);
        await Frames(23);
        Expect(_game.Power is > .20f and < .5f, "Daya");
        Click(true, default, MouseButton.Right);
        Click(false, default, MouseButton.Right);
        Click(false);
        Expect(_game.State == State.Ready && Table.Shots == 0, "Batal");
        Tap(Key.Tab);
        Expect(_game.Top, "Tab");
        Tap(Key.E);
        Click(true);
        await Frames(10);
        Tap(Key.Escape);
        Click(false);
        Tap(Key.Escape);
        Expect(_game.State == State.Aim && _game.Power == 0 && Table.Shots == 0, "Jeda saat mengisi");
        Click(true);
        await Frames(35);
        Click(false);
        await Frames(10);
        Expect(_game.State == State.Rolling && Table.Shots == 1, "Impuls");
        Tap(Key.E);
        Click(true);
        Click(false);
        Tap(Key.Escape);
        var atPause = Table.White.Position;
        var clock = Table.Last.Elapsed;
        await Frames(10);
        Expect(Table.White.Position == atPause && Table.Last.Elapsed == clock && Table.Shots == 1 && _game.Paused, "Jeda fisika");
        Tap(Key.Escape);
        await Finish();
        Expect(Table.Last.FirstContact == 1, "Target awal");
        Tap(Key.R);
        Expect(_game.State == State.Ready && Table.Shots == 0, "Reset");
        Tap(Key.E);
        var one = Table.Balls[1].Position;
        var contact = one - one.DirectionTo(TablePhysics.Pockets[1]) * TablePhysics.Diameter;
        var marker = Move(contact);
        Click(true, marker);
        await Frames(62);
        Click(false, marker);
        await Finish();
        Expect(Table.Last.Potted.Contains(1) && Table.Target == 2, "Pot 1 ke lubang tengah");
        Tap(Key.R);
        Tap(Key.E);
        var corner = Move(TablePhysics.Pockets[0]);
        Click(true, corner);
        await Frames(37);
        Click(false, corner);
        await Frames(9);
        Tap(Key.F);
        Expect(_game.Roaming && Table.Moving, "Berjalan saat putih bergerak");
        await Finish();
        Expect(_game.Roaming && _game.State == State.Place && Table.Last.Scratch, "Putih ke sudut");
        Tap(Key.E);
        Expect(!_game.Roaming && _game.Top && _game.State == State.Place, "Kembali memasang putih");
        Tap(Key.F);
        Tap(Key.E);
        Expect(_game.Top && !Table.White.InPlay && Table.Shots == 1, "Pemasangan belum selesai");
        Click(true, Move(Table.Balls[1].Position));
        Click(false);
        Expect(_game.State == State.Place, "Tumpang tindih");
        Click(true, Move(new Vector2(-.55f, .16f)));
        Click(false);
        Expect(_game.State == State.Ready && Table.White.InPlay && Table.Shots == 1 &&
               Table.White.Position.DistanceTo(new(-.55f,.16f)) < .003f, "Penempatan");
        Tap(Key.Key2);
        Expect(Table.FullRack && Table.Remaining == 9, "9-ball");
        Tap(Key.E);
        Click(true);
        await Frames(82);
        Expect(_game.Power == 1, "Pembatas daya");
        Click(false);
        await Finish();
        Expect(Table.Last.FirstContact == 1 && Table.Shots == 1, "Break");
        Tap(Key.Key1);
        Expect(Table.Remaining == 4 && Table.Shots == 0, "Kembali ke tutorial");
        GD.Print("CNC | Kontrol OK | E, klik, batal, jeda, sensitivitas, F3/F4, Tab, pot 1, scratch, reset, break");
    }

    public override async void _Ready()
    {
        _game = GetNode<Main>("Main");
        try { await Play(); GetTree().Quit(); }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }
}
