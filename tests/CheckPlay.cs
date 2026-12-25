using Godot;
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

    private static void Send(InputEvent input)
    {
        Input.ParseInputEvent(input);
        Input.FlushBufferedEvents();
        input.Dispose();
    }

    private static void Tap(Key key)
    {
        Send(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        Send(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private static void Click(bool down, Vector2 point = default, MouseButton button = MouseButton.Left) =>
        Send(new InputEventMouseButton { ButtonIndex = button, Position = point, GlobalPosition = point, Pressed = down });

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

    private async Task Play()
    {
        await Frames(3);
        Expect(_game.State == State.Ready && Table.Remaining == 4, "Awal tutorial");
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
        await Frames(10);
        Expect(Table.White.Position == atPause && Table.Shots == 1 && _game.Paused, "Jeda fisika");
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
        await Finish();
        Expect(_game.State == State.Place && Table.Last.Scratch, "Putih ke sudut");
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
        GD.Print("CNC | Kontrol OK | E, klik, batal, jeda, Tab, pot 1, scratch, reset, break");
    }

    public override async void _Ready()
    {
        _game = GetNode<Main>("Main");
        try { await Play(); GetTree().Quit(); }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }
}
