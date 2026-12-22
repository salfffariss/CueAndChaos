using Godot;

namespace CueAndChaos;

/// <summary>Pratinjau untuk memeriksa ukuran model sebelum integrasi fisika.</summary>
public partial class Main : Node3D
{
    private Camera3D _perspective = null!;
    private Camera3D _overhead = null!;
    private Node3D _grid = null!;
    private Node3D _pendants = null!;
    private Label _hint = null!;

    public override void _Ready()
    {
        _perspective = GetNode<Camera3D>("Perspective");
        _overhead = GetNode<Camera3D>("Overhead");
        _grid = GetNode<Node3D>("TrainingRoom/Grid");
        _pendants = GetNode<Node3D>("TrainingRoom/Pendants");
        _hint = GetNode<Label>("Preview/Bar/Hint");
        SetOverhead(false);
        GD.Print("CNC | Main siap | C# | ", Engine.GetVersionInfo()["string"]);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input.IsActionPressed("toggle_view"))
        {
            SetOverhead(!_overhead.Current);
            GetViewport().SetInputAsHandled();
        }
        else if (input.IsActionPressed("pause"))
        {
            // Sementara belum ada menu jeda.
            GetTree().Quit();
        }
    }

    private void SetOverhead(bool enabled)
    {
        (enabled ? _overhead : _perspective).MakeCurrent();
        _grid.Visible = enabled;
        _pendants.Visible = !enabled;
        _hint.Text = enabled
            ? "TAB    Perspektif      /      ESC    Keluar"
            : "TAB    Tampak atas      /      ESC    Keluar";
    }
}
