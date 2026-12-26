using Godot;
using System;
using System.Threading.Tasks;
using State = CueAndChaos.Main.PlayState;
using static CueAndChaos.Tests.TestInput;

namespace CueAndChaos.Tests;

public partial class CheckWalk : Node
{
    private Main _game = null!;
    private Walker _player = null!;
    private Vector3 Feet => _player.Position;

    private void Check(bool ok, string what)
    {
        if (!ok) throw new InvalidOperationException($"{what} | {Feet} | {_player.Velocity} | {_game.State}");
    }

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private async Task StartAt(float x, float z, float yaw = 0)
    {
        _player.Stop();
        _player.Position = new(x, .001f, z);
        _player.Rotation = new(0, yaw, 0);
        _player.GetNode<Node3D>("Head").Rotation = new(-.287f,0,0);
        await Frames(3);
        Check(_player.IsOnFloor(), "Pijakan");
    }

    private async Task Travel(Key key, int n)
    {
        Hold(key,true);
        await Frames(n);
        Hold(key,false);
        await Frames(12);
    }

    private async Task Settings()
    {
        string path = $"user://walk-test-{Guid.NewGuid():N}.cfg";
        var original = _game.LookSensitivity;
        try
        {
            var stick = new AimSettings(path);
            stick.Adjust(75);
            stick.Save();
            _game.LookSensitivity = new AimSettings(path,"look");
            var before = Feet;
            var facing = _player.Rotation;
            Tap(Key.Escape);
            Tap(Key.Left);
            Hold(Key.W,true);
            Send(new InputEventMouseMotion { ScreenRelative = new(160,0) });
            await Frames(10);
            Hold(Key.W,false);
            Check(_game.Paused && Feet == before && facing == _player.Rotation, "Jeda jelajah");
            Tap(Key.Escape);
            Check(new AimSettings(path,"look").Percent == 95 && new AimSettings(path).Percent == 75,
                "Preferensi kamera dan stik");
            Send(new InputEventMouseMotion { ScreenRelative = new(100,0) });
            Check(Mathf.IsEqualApprox(_player.Rotation.Y, facing.Y - .2375f), "Sensitivitas kamera");
            Send(new InputEventMouseMotion { ScreenRelative = new(0,-12000) });
            Check(Math.Abs(_game.Camera.GlobalRotation.X - Mathf.DegToRad(80)) < .001, "Batas vertikal");
            Tap(Key.E);
            Check(_game.Roaming, "Interaksi saat menatap langit-langit");
        }
        finally
        {
            _game.LookSensitivity = original;
            if (FileAccess.FileExists(path)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
        }
    }

    private async Task Movement()
    {
        await StartAt(2, 1.8f);
        int steps = 0;
        void Count(bool _) => steps++;
        _player.Footstep += Count;
        Hold(Key.A,true);
        await Frames(20);
        float walk = _player.Velocity.Length();
        Check(Math.Abs(walk - 4) < .001, "Kecepatan jalan");
        await Frames(40);
        Hold(Key.A,false);
        await Frames(10);
        Check(Feet.X < -1.8f, "Sisi selatan");
        await Travel(Key.Up,54);
        Check(Feet.Z < -1.6f, "Sisi barat");
        await Travel(Key.D,60);
        Check(Feet.X > 1.8f, "Sisi utara");
        await Travel(Key.S,54);
        Check(Feet.Z > 1.6f && Feet.X > 1.8f && steps >= 8, "Keliling dan langkah");
        _player.Footstep -= Count;

        await StartAt(-3,1.7f);
        Hold(Key.Shift,true);
        Hold(Key.D,true);
        await Frames(16);
        float run = _player.Velocity.Length();
        Check(Math.Abs(run - 6.5f) < .001, "Kecepatan lari");
        Hold(Key.S,true);
        await Frames(7);
        Check(_player.Velocity.Length() <= 6.501, "Pembatas diagonal");
        Hold(Key.S,false);
        Hold(Key.D,false);
        Hold(Key.Shift,false);
        await StartAt(0, 1.8f);
        Hold(Key.W,true);
        await Frames(22);
        Check(Feet.Z is > .98f and < 1.01f, "Meja menahan badan");
        Hold(Key.Space,true);
        await Frames(13);
        float jump = Feet.Y;
        Check(jump is > .39f and < .5f && !_player.IsOnFloor(), "Melompat");
        Hold(Key.Space,false);
        await Frames(27);
        Hold(Key.W,false);
        Check(_player.IsOnFloor() && Feet.Z > .98f && Feet.Y < .01f, "Mendarat di luar meja");
        GD.Print(FormattableString.Invariant($"CNC | Jalan {walk:F2} m/s | Lari {run:F2} m/s | Lompat {jump:F2} m | {steps} langkah"));
    }

    private async Task Bounds()
    {
        await StartAt(0,-1.6f);
        await Travel(Key.W,30);
        Check(Feet.Z is < -2.2f and > -2.35f, "Meja kopi");
        await StartAt(1.04f,-2.4f);
        await Travel(Key.W,34);
        Check(Feet.Z is < -3.25f and > -3.4f, "Sofa");
        await StartAt(2.2f,-2.6f);
        await Travel(Key.W,32);
        Check(Feet.Z is < -3.23f and > -3.4f, "Pot");
        await StartAt(-3.5f,-3.15f);
        await Travel(Key.W,35);
        Check(Feet.Z is < -4.05f and > -4.15f, "Dinding");
        await StartAt(4.55f,0,Mathf.Pi/2);
        Tap(Key.E);
        Check(!_game.CanInteract && _game.Roaming, "Batas ray 3 meter");
        await Travel(Key.S,25);
        Check(Feet.X is > 5f and < 5.16f, "Pintu masih tertutup");
        await Travel(Key.W,26);
        Check(_game.CanInteract && Feet.X < 4, "Masuk jangkauan");
        _player.Rotation = new(0,-Mathf.Pi/2,0);
        Tap(Key.E);
        Check(_game.Roaming, "Harus menghadap meja");
    }

    private async Task Interact()
    {
        await StartAt(0, 2);
        var here = Feet;
        Tap(Key.E);
        Check(!_game.Roaming && _game.Aiming, "Masuk bidikan");
        Hold(Key.W,true);
        Click(true);
        await Frames(14);
        Hold(Key.W,false);
        Check(_game.Power > 0 && Feet == here, "Diam selama membidik");
        Tap(Key.F);
        Click(false);
        Check(_game.Roaming && _game.Power == 0 && _game.Table.Shots == 0, "Batal dengan F");
        Tap(Key.E);
        Click(true);
        await Frames(35);
        Click(false);
        await Frames(12);
        Tap(Key.F);
        var table = _game.Table;
        Check(_game.Roaming && table.Moving && Feet == here, "Jelajah saat menggelinding");
        double start = table.Last.Elapsed;
        await Travel(Key.D,8);
        Check(table.Last.Elapsed > start && Feet.X > .3f, "Gerak bola terus berlangsung");
        for (int i = 0; i < 600 && table.Moving; i++) await Frames(1);
        var white = table.White.Position;
        var one = table.Balls[1].Position;
        Check(_game.State == State.Ready && _game.Roaming && table.Last.FirstContact == 1, "Akhir pukulan");
        Tap(Key.E);
        Check(_game.Aiming && table.Shots == 1 && table.White.Position == white && table.Balls[1].Position == one,
            "Susunan tetap saat kembali");
    }

    public override async void _Ready()
    {
        try
        {
            _game = GetNode<Main>("Main");
            _player = _game.GetNode<Walker>("Walker");
            await Frames(4);
            Check(_game.Roaming && _game.CanInteract && _game.Camera == _player.Eyes &&
                Math.Abs(_player.Eyes.GlobalPosition.Y - 1.6f) < .005, "Awal jelajah");
            await Settings();
            await Movement();
            await Bounds();
            await Interact();
            GD.Print("CNC | Jelajah OK | Kamera, keliling, tabrakan, ray, jeda, kembali ke meja");
            GetTree().Quit();
        }
        catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
    }
}
