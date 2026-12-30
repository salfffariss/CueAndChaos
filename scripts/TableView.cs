using Godot;
using System;

namespace CueAndChaos;

public sealed class TableView
{
    public static readonly Color[] Pigments = {
        new("fff5dd"), new("ffba10"), new("125ad0"), new("cf2426"), new("803aab"),
        new("f5751a"), new("0d8248"), new("9e253a"), new("171924"), new("fcb70c")
    };

    public float CueLift { get; private set; }
    private readonly Node3D _set;
    private readonly Node3D _cue;
    private readonly SphereMesh _sphere;
    private readonly BoxMesh _cube;
    private readonly ShaderMaterial _whiteNormal;
    private readonly StandardMaterial3D _whiteSquare;
    private readonly StandardMaterial3D _whiteHeavy;
    private readonly MeshInstance3D[] _models = new MeshInstance3D[10];
    private readonly MeshInstance3D[] _shadows = new MeshInstance3D[10];
    private readonly MeshInstance3D _ghost;
    private readonly StandardMaterial3D _ghostPaint;
    public static Vector3 Centre(Vector2 point) => new(point.X, TablePhysics.CentreY, point.Y);

    public TableView(Node3D set)
    {
        _set = set;
        _cue = set.GetNode<Node3D>("Cue");
        var ballShader = GD.Load<Shader>("res://shaders/ball.gdshader");
        var shade = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/shadow.gdshader") };
        _sphere = new SphereMesh { Radius = TablePhysics.Radius, Height = TablePhysics.Diameter,
            RadialSegments = 48, Rings = 24 };
        _cube = new BoxMesh { Size = Vector3.One * TablePhysics.Diameter };
        _whiteSquare = new StandardMaterial3D { AlbedoColor = new Color("fff6e0"), Metallic = .04f, Roughness = .24f };
        _whiteHeavy = new StandardMaterial3D { AlbedoColor = new Color("8c98a4"), Metallic = .72f, Roughness = .28f };
        var disc = new PlaneMesh { Size = new Vector2(.098f, .098f), Material = shade };
        _whiteNormal = null!;
        for (int i = 0; i < _models.Length; i++)
        {
            var material = new ShaderMaterial { Shader = ballShader };
            material.SetShaderParameter("pigment", Pigments[i]);
            material.SetShaderParameter("number", i);
            if (i == 0) _whiteNormal = material;
            _models[i] = new MeshInstance3D { Name = $"Ball{i}", Mesh = _sphere, MaterialOverride = material };
            _shadows[i] = new MeshInstance3D { Name = $"Contact{i}", Mesh = disc,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _set.AddChild(_models[i]);
            _set.AddChild(_shadows[i]);
        }
        _ghostPaint = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _ghost = new MeshInstance3D { Name = "Placement", Mesh = _sphere, MaterialOverride = _ghostPaint,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _set.AddChild(_ghost);
    }

    public void Update(TablePhysics table, bool showCue, Vector2 direction, float pull, bool placing, Vector2 place)
    {
        _ghost.Visible = placing;
        if (placing)
        {
            _ghost.Position = Centre(place);
            _ghostPaint.AlbedoColor = table.CanPlace(place) ? new Color(.46f,1,.68f,.9f) : new Color(1,.2f,.15f,.85f);
        }

        _models[0].Mesh = table.SquareWhite ? _cube : _sphere;
        _models[0].MaterialOverride = table.HeavyWhite ? _whiteHeavy : table.SquareWhite ? _whiteSquare : _whiteNormal;

        foreach (var model in _models) model.Visible = false;
        foreach (var shadow in _shadows) shadow.Visible = false;
        foreach (var b in table.Balls)
        {
            if (!b.InPlay && b.Falling <= 0) continue;
            var model = _models[b.Id];
            model.Visible = true;
            var position = Centre(b.Position);
            if (b.InPlay)
            {
                if (b.Id == 0 && table.SquareWhite)
                {
                    // Support height of a rotated cube so its lowest corner touches the felt without clipping!
                    var basis = new Basis(b.Spin);
                    float halfH = TablePhysics.Radius * (Mathf.Abs(basis.X.Y) + Mathf.Abs(basis.Y.Y) + Mathf.Abs(basis.Z.Y));
                    position.Y = TablePhysics.Bed + halfH;
                }
                var shadow = _shadows[b.Id];
                shadow.Visible = true;
                shadow.Position = new Vector3(position.X, TablePhysics.Bed + .00038f, position.Z);
            }
            else
            {
                float t = 1 - b.Falling / TablePhysics.SinkTime;
                position = Centre(b.Position.Lerp(b.Pocket, Mathf.Ease(t, .38f)));
                position.Y -= .226f * t * t;
            }
            model.Position = position;
            model.Quaternion = b.Spin;
        }

        _cue.Visible = showCue;
        if (!showCue) return;
        // Lift the butt when the white is close to a cushion or another ball.
        float lift = .065f;
        var white = table.White.Position;
        foreach (var ball in table.Balls)
        {
            if (!ball.InPlay || ball.Id == 0) continue;
            var diff = white - ball.Position;
            var back = diff.Dot(direction);
            if (back > 0 && Mathf.Abs(direction.Cross(diff)) < .04f)
                lift = Math.Max(lift, Mathf.Atan2(.046f, back));
        }
        var nearest = Math.Min((1.1f + Math.Sign(direction.X) * white.X) / Math.Max(.0001f, Mathf.Abs(direction.X)),
                              (.55f + Math.Sign(direction.Y) * white.Y) / Math.Max(.0001f, Mathf.Abs(direction.Y)));
        lift = Mathf.Clamp(Math.Max(lift, Mathf.Atan2(.040f, Math.Max(.02f, nearest))), .065f, .90f);
        CueLift = lift;
        var forward = new Vector3(direction.X * Mathf.Cos(lift), -Mathf.Sin(lift), direction.Y * Mathf.Cos(lift));
        var side = forward.Cross(Vector3.Up).Normalized();
        _cue.Basis = new Basis(forward, side.Cross(forward), side);
        _cue.Position = Centre(white) - forward * (TablePhysics.Radius + .010f + .20f * pull);
    }
}
