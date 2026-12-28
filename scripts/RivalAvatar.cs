using Godot;
using System;

namespace CueAndChaos;

// Displays and navigates the rival character (E-13 character-female-a.glb + E-15 colormap.png)
// around the room's billiard table without ever clipping through the table.
public partial class RivalAvatar : Node3D
{
    private const float Speed = 2.6f;
    private const float TableHalfX = 1.62f;
    private const float TableHalfZ = 1.12f;

    private NavigationAgent3D _agent = null!;
    private Node3D _model = null!;
    private AnimationPlayer? _anim;
    private string? _idleAnim;
    private string? _walkAnim;
    private Vector3 _idleLocal;
    private Vector3 _targetLocal;
    private Vector3 _lookLocal;
    private float _bobTime;

    public bool AtDestination => Position.DistanceTo(_targetLocal) < .10f;

    public void Setup(Vector3 idleLocal, string label)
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
            Radius = 0.32f
        };
        AddChild(_agent);

        var packed = GD.Load<PackedScene>("res://assets/models/characters/character-female-a.glb");
        if (packed != null)
        {
            _model = packed.Instantiate<Node3D>();
            _model.Name = "CharacterModel";
            // Proportional scale beside the 0.85m billiard table.
            _model.Scale = Vector3.One * 1.48f;
            AddChild(_model);
            foreach (var node in _model.FindChildren("*", "AnimationPlayer", true, false))
            {
                if (node is not AnimationPlayer ap) continue;
                _anim = ap;
                foreach (string name in ap.GetAnimationList())
                {
                    if (_idleAnim == null && name.Contains("idle", StringComparison.OrdinalIgnoreCase)) _idleAnim = name;
                    if (_walkAnim == null && name.Contains("walk", StringComparison.OrdinalIgnoreCase)) _walkAnim = name;
                }
                if (_idleAnim != null)
                {
                    var clip = ap.GetAnimation(_idleAnim);
                    if (clip != null) clip.LoopMode = Animation.LoopModeEnum.Linear;
                    ap.Play(_idleAnim);
                }
                if (_walkAnim != null)
                {
                    var clip = ap.GetAnimation(_walkAnim);
                    if (clip != null) clip.LoopMode = Animation.LoopModeEnum.Linear;
                }
                break;
            }
        }
        else
        {
            _model = new Node3D { Name = "FallbackRival" };
            var mesh = new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = .24f, Height = 1.62f },
                Position = new Vector3(0, .81f, 0),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("c94c4c") }
            };
            _model.AddChild(mesh);
            AddChild(_model);
        }

        AddChild(new Label3D
        {
            Name = "RivalTag",
            Text = label,
            Position = new Vector3(0, 1.56f, 0),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 42,
            PixelSize = 0.0023f,
            Modulate = new Color("ffe4a8"),
            OutlineSize = 6
        });
    }

    public void MoveToShot(Vector2 whitePos, Vector2 shotDir)
    {
        var back = whitePos - shotDir.Normalized() * .85f;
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
            if (_anim != null && _walkAnim != null && _anim.CurrentAnimation != _walkAnim)
                _anim.Play(_walkAnim);
            else if (_anim == null)
            {
                _bobTime += dt * 9f;
                _model.Position = new Vector3(0, Mathf.Abs(Mathf.Sin(_bobTime)) * .032f, 0);
            }
            FaceDirection(dir, dt);
        }
        else
        {
            if (_anim != null && _idleAnim != null && _anim.CurrentAnimation != _idleAnim)
                _anim.Play(_idleAnim);
            _model.Position = _model.Position.Lerp(Vector3.Zero, Math.Min(1f, dt * 10f));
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
        // If segment crosses the billiard table footprint, route around the nearer corner.
        bool crossesX = Math.Sign(from.X) != Math.Sign(to.X) && Mathf.Abs(from.Z) < TableHalfZ && Mathf.Abs(to.Z) < TableHalfZ;
        bool crossesZ = Math.Sign(from.Z) != Math.Sign(to.Z) && Mathf.Abs(from.X) < TableHalfX && Mathf.Abs(to.X) < TableHalfX;
        if (!crossesX && !crossesZ) return to;
        float cornerZ = (from.Z + to.Z >= 0 ? 1 : -1) * (TableHalfZ + .18f);
        float cornerX = (from.X >= 0 ? 1 : -1) * (TableHalfX + .18f);
        return crossesX ? new Vector3(0, 0, cornerZ) : new Vector3(cornerX, 0, 0);
    }
}
