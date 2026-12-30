using Godot;
using System;

namespace CueAndChaos;

// Displays and navigates the tall retro-styled human rival (A-06 karakter_rival.glb, 1.76 m)
// around the room's billiard table with per-room waistcoat styling and smooth walk motion.
public partial class RivalAvatar : Node3D
{
    private const float Speed = 2.6f;
    private const float TableHalfX = 1.66f;
    private const float TableHalfZ = 1.16f;

    private NavigationAgent3D _agent = null!;
    private Node3D _model = null!;
    private MeshInstance3D? _leftLeg;
    private MeshInstance3D? _rightLeg;
    private MeshInstance3D? _leftArm;
    private MeshInstance3D? _rightArm;
    private Vector3 _idleLocal;
    private Vector3 _targetLocal;
    private Vector3 _lookLocal;
    private float _walkPhase;
    private float _idlePhase;

    public bool AtDestination => Position.DistanceTo(_targetLocal) < .10f;

    public void Setup(Vector3 idleLocal, string label, Color? vestColor = null)
    {
        _idleLocal = idleLocal;
        _targetLocal = idleLocal;
        _lookLocal = Vector3.Zero;
        Position = idleLocal;

        _agent = new NavigationAgent3D
        {
            Name = "NavAgent",
            PathDesiredDistance = 0.15f,
            TargetDesiredDistance = 0.12f,
            Radius = 0.34f
        };
        AddChild(_agent);

        var packed = GD.Load<PackedScene>("res://assets/models/karakter_rival.glb");
        if (packed != null)
        {
            _model = packed.Instantiate<Node3D>();
            _model.Name = "RivalModel";
            // Blender +Y front exports as -Z in glTF; rotate 180 deg so front aligns with +Z facing direction.
            _model.Rotation = new Vector3(0, Mathf.Pi, 0);
            AddChild(_model);

            foreach (var child in _model.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (child is not MeshInstance3D mesh) continue;
                string name = mesh.Name.ToString();
                if (name == "Rompi" && vestColor.HasValue)
                {
                    mesh.MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = vestColor.Value,
                        Roughness = 0.52f,
                        Metallic = 0.08f
                    };
                }
                else if (name == "KakiKiri") _leftLeg = mesh;
                else if (name == "KakiKanan") _rightLeg = mesh;
                else if (name == "LenganKiri") _leftArm = mesh;
                else if (name == "LenganKanan") _rightArm = mesh;
            }
        }
        else
        {
            _model = new Node3D { Name = "FallbackRival" };
            var mesh = new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = .22f, Height = 1.76f },
                Position = new Vector3(0, .88f, 0),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = vestColor ?? new Color("154844") }
            };
            _model.AddChild(mesh);
            AddChild(_model);
        }

        // Face toward the table immediately on spawn.
        var initialDir = _lookLocal - Position;
        initialDir.Y = 0;
        if (initialDir.LengthSquared() > .001f)
            Rotation = new Vector3(0, Mathf.Atan2(initialDir.X, initialDir.Z), 0);

        AddChild(new Label3D
        {
            Name = "RivalTag",
            Text = label,
            Position = new Vector3(0, 1.94f, 0),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 44,
            PixelSize = 0.0024f,
            Modulate = new Color("ffe4a8"),
            OutlineSize = 6
        });
    }

    public void MoveToShot(Vector2 whitePos, Vector2 shotDir)
    {
        var back = whitePos - shotDir.Normalized() * .88f;
        _targetLocal = ClampOutsideTable(new Vector3(back.X, 0, back.Y));
        _lookLocal = new Vector3(whitePos.X, 0, whitePos.Y);
        _agent.TargetPosition = ToGlobal(_targetLocal);
    }

    public void ReturnToIdle()
    {
        _targetLocal = _idleLocal;
        _lookLocal = Vector3.Zero;
        _agent.TargetPosition = ToGlobal(_targetLocal);
    }

    public void Step(float dt)
    {
        var waypoint = SteerAroundTable(Position, _targetLocal);
        var toWay = waypoint - Position;
        toWay.Y = 0;
        float dist = toWay.Length();
        if (dist > .03f)
        {
            var dir = toWay / dist;
            float move = Math.Min(dist, Speed * dt);
            Position += dir * move;
            _walkPhase += dt * 9.5f;
            float stride = Mathf.Sin(_walkPhase);
            _model.Position = new Vector3(0, Mathf.Abs(stride) * .028f, 0);
            _model.Rotation = new Vector3(0.03f, Mathf.Pi, stride * 0.025f);
            if (_leftLeg != null) _leftLeg.Position = new Vector3(0, 0, stride * 0.06f);
            if (_rightLeg != null) _rightLeg.Position = new Vector3(0, 0, -stride * 0.06f);
            if (_leftArm != null) _leftArm.Position = new Vector3(0, 0, -stride * 0.045f);
            if (_rightArm != null) _rightArm.Position = new Vector3(0, 0, stride * 0.045f);
            FaceDirection(dir, dt);
        }
        else
        {
            _idlePhase += dt * 2.2f;
            float breathe = Mathf.Sin(_idlePhase) * .006f;
            _model.Position = _model.Position.Lerp(new Vector3(0, breathe, 0), Math.Min(1f, dt * 8f));
            _model.Rotation = _model.Rotation.Lerp(new Vector3(0, Mathf.Pi, 0), Math.Min(1f, dt * 8f));
            if (_leftLeg != null) _leftLeg.Position = _leftLeg.Position.Lerp(Vector3.Zero, Math.Min(1f, dt * 10f));
            if (_rightLeg != null) _rightLeg.Position = _rightLeg.Position.Lerp(Vector3.Zero, Math.Min(1f, dt * 10f));
            if (_leftArm != null) _leftArm.Position = _leftArm.Position.Lerp(Vector3.Zero, Math.Min(1f, dt * 10f));
            if (_rightArm != null) _rightArm.Position = _rightArm.Position.Lerp(Vector3.Zero, Math.Min(1f, dt * 10f));
            var face = _lookLocal - Position;
            face.Y = 0;
            if (face.LengthSquared() > .001f) FaceDirection(face.Normalized(), dt);
        }
    }

    private void FaceDirection(Vector3 dir, float dt)
    {
        float targetYaw = Mathf.Atan2(dir.X, dir.Z);
        float current = Rotation.Y;
        float diff = Mathf.Wrap(targetYaw - current, -Mathf.Pi, Mathf.Pi);
        Rotation = new Vector3(0, current + diff * Math.Min(1f, dt * 8f), 0);
    }

    private static Vector3 ClampOutsideTable(Vector3 pt)
    {
        float x = Mathf.Clamp(pt.X, -4.4f, 4.4f);
        float z = Mathf.Clamp(pt.Z, -3.5f, 3.5f);
        if (Mathf.Abs(x) < TableHalfX && Mathf.Abs(z) < TableHalfZ)
        {
            float dx = TableHalfX - Mathf.Abs(x);
            float dz = TableHalfZ - Mathf.Abs(z);
            if (dx < dz) x = (x >= 0 ? 1 : -1) * TableHalfX;
            else z = (z >= 0 ? 1 : -1) * TableHalfZ;
        }
        return new Vector3(x, 0, z);
    }

    private static Vector3 SteerAroundTable(Vector3 from, Vector3 to)
    {
        bool crossesX = Math.Sign(from.X) != Math.Sign(to.X) && Mathf.Abs(from.Z) < TableHalfZ && Mathf.Abs(to.Z) < TableHalfZ;
        bool crossesZ = Math.Sign(from.Z) != Math.Sign(to.Z) && Mathf.Abs(from.X) < TableHalfX && Mathf.Abs(to.X) < TableHalfX;
        if (!crossesX && !crossesZ) return to;
        float cornerZ = (from.Z + to.Z >= 0 ? 1 : -1) * (TableHalfZ + .18f);
        float cornerX = (from.X >= 0 ? 1 : -1) * (TableHalfX + .18f);
        return crossesX ? new Vector3(0, 0, cornerZ) : new Vector3(cornerX, 0, 0);
    }
}
