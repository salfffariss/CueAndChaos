using Godot;
using System;

namespace CueAndChaos;

// Driven by Main so the same pause and input gates apply to locomotion and the table.
public partial class Walker : CharacterBody3D
{
    public const float WalkSpeed = 4f, RunSpeed = 6.5f;
    private const float MaxPitch = 80 * Mathf.Pi / 180;
    private const float Gravity = 18, JumpSpeed = 4;
    public Camera3D Eyes { get; private set; } = null!;
    private Node3D _head = null!;
    private RayCast3D _reach = null!;
    private float _stepDistance;
    public event Action<bool>? Footstep;

    public override void _Ready()
    {
        _head = GetNode<Node3D>("Head");
        Eyes = _head.GetNode<Camera3D>("CameraFPS");
        _reach = Eyes.GetNode<RayCast3D>("Reach");
    }

    public bool AtTable()
    {
        if (!IsOnFloor()) return false;
        // Check the current view even when a mouse turn and E occur in the same frame.
        _reach.ForceRaycastUpdate();
        return _reach.GetCollider() is CollisionObject3D body && body.GetCollisionLayerValue(2);
    }

    public CollisionObject3D? FocusObject(out float distance)
    {
        distance = 0f;
        _reach.ForceRaycastUpdate();
        if (!_reach.IsColliding() || _reach.GetCollider() is not CollisionObject3D body) return null;
        distance = Eyes.GlobalPosition.DistanceTo(_reach.GetCollisionPoint());
        return body;
    }

    public void Teleport(Vector3 position, float yaw, float pitch = -0.08f)
    {
        Stop();
        GlobalPosition = position;
        Rotation = new Vector3(0, yaw, 0);
        _head.Rotation = new Vector3(Mathf.Clamp(pitch, -MaxPitch, MaxPitch), 0, 0);
    }

    public void Look(Vector2 pixels, float sensitivity)
    {
        var turn = pixels * (.0025f * sensitivity);
        Rotation = new(0, Mathf.Wrap(Rotation.Y - turn.X, -Mathf.Pi, Mathf.Pi), 0);
        _head.Rotation = new(Mathf.Clamp(_head.Rotation.X - turn.Y, -MaxPitch, MaxPitch), 0, 0);
    }

    public void Stop()
    {
        Velocity = Vector3.Zero;
        _stepDistance = 0;
    }

    public void Walk(float dt)
    {
        var input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        bool running = Input.IsActionPressed("sprint");
        float speed = running ? RunSpeed : WalkSpeed;
        var target = GlobalBasis * new Vector3(input.X, 0, input.Y) * speed;
        var horizontal = new Vector3(Velocity.X, 0, Velocity.Z);
        float acceleration = !IsOnFloor() ? 10 : input == Vector2.Zero ? 42 : 32;
        horizontal = horizontal.MoveToward(target, acceleration * dt);
        float vertical = IsOnFloor() ? 0 : Velocity.Y - Gravity * dt;
        if (IsOnFloor() && Input.IsActionJustPressed("jump")) vertical = JumpSpeed;
        Velocity = horizontal + Vector3.Up * vertical;
        var before = GlobalPosition;
        MoveAndSlide();

        var delta = GlobalPosition - before;
        float distance = new Vector2(delta.X, delta.Z).Length();
        if (!IsOnFloor() || distance < .0001f)
        {
            _stepDistance = 0;
            return;
        }
        _stepDistance += distance;
        float stride = running ? 1.64f : 1.32f;
        if (_stepDistance >= stride)
        {
            _stepDistance -= stride;
            Footstep?.Invoke(running);
        }
    }
}
