using Godot;
using System;
using System.Collections.Generic;

namespace CueAndChaos;

// The table lives in the local XZ plane. Distances are metres, time is in seconds.
public sealed class TablePhysics
{
    public const float Radius = 0.028575f;
    public const float Diameter = 2 * Radius;
    public const float Bed = 0.795f;
    public const float CentreY = Bed + Radius;
    public const float StepTime = 1f / 480f;
    public const float SinkTime = 0.24f;
    public const float FootSpot = 0.55f;
    private const float StopSpeed = 0.014f;
    private const float Restitution = 0.961f;
    private const float CushionBounce = 0.79f;

    public sealed class Ball
    {
        public readonly int Id;
        public Vector2 Position, Velocity;
        internal Vector2 Travel;
        public Quaternion Spin = Quaternion.Identity;
        public bool InPlay = true;
        public float Falling;
        public Vector2 Pocket;
        public Ball(int id, Vector2 position) { Id = id; Position = position; }
    }

    public sealed class Shot
    {
        public int Target;
        public int FirstContact;
        public readonly List<int> Potted = new();
        public readonly HashSet<int> RailContacts = new();
        public readonly HashSet<int> CrossedHeadString = new();
        public bool RailAfterContact;
        public bool Scratch => Potted.Contains(0);
    }

    public readonly record struct Rail(Vector2 A, Vector2 B)
    {
        public Vector2 Closest(Vector2 point)
        {
            Vector2 ab = B - A;
            return A + ab * Mathf.Clamp((point - A).Dot(ab) / ab.LengthSquared(), 0f, 1f);
        }
    }

    // Match the inner profiles of the six cushions, including the angled jaws in meja_biliar.py.
    public static readonly Rail[] Cushions = BuildCushions();
    public static readonly Vector2[] Pockets = {
        new(-1.126f, -.576f), new(0, -.576f), new(1.126f, -.576f),
        new(-1.126f,  .576f), new(0,  .576f), new(1.126f,  .576f)
    };
    public readonly List<Ball> Balls = new(10);
    public Ball White => Balls[0];
    public bool FullRack { get; private set; }
    public bool Moving { get; private set; }
    public Shot Last { get; private set; } = new();
    public int Shots { get; private set; }
    public int Remaining
    {
        get
        {
            int count = 0;
            foreach (var ball in Balls) if (ball.InPlay && ball.Id > 0) count++;
            return count;
        }
    }
    public int Target
    {
        get
        {
            int smallest = 10;
            foreach (var ball in Balls)
                if (ball.Id > 0 && ball.InPlay && ball.Id < smallest) smallest = ball.Id;
            return smallest == 10 ? 0 : smallest;
        }
    }

    public enum Sound { Cue, Contact, Cushion, Drop }
    public event Action<Sound, float>? Impact;

    public TablePhysics() => Reset(false);

    private static Rail[] BuildCushions()
    {
        List<Rail> rails = new();
        foreach (int s in new[] { -1, 1 })
        {
            rails.Add(new(new(s * 1.1f, -.465f), new(s * 1.1f, .465f)));
            foreach (int t in new[] { -1, 1 })
            {
                rails.Add(new(new(s * 1.10f, t * .465f), new(s * 1.132f, t * .497f)));
                rails.Add(new(new(s * .066f, t * .55f), new(s * 1.015f, t * .55f)));
                rails.Add(new(new(s * .066f, t * .55f), new(s * .060f, t * .582f)));
                rails.Add(new(new(s * 1.015f, t * .55f), new(s * 1.047f, t * .582f)));
            }
        }
        return rails.ToArray();
    }

    public void Reset(bool full, int? seed = null)
    {
        FullRack = full;
        Moving = false;
        Shots = 0;
        Last = new();
        Balls.Clear();
        Balls.Add(new(0, new(-.66f, 0)));
        if (!full)
        {
            Balls.Add(new(1, new(-.222f, 0)));
            Balls.Add(new(2, new(.09f, -.274f)));
            Balls.Add(new(3, new(.355f, .277f)));
            Balls.Add(new(9, new(.67f, -.04f)));
            return;
        }

        int[] order = { 2, 3, 4, 5, 6, 7, 8 };
        var random = seed.HasValue ? new Random(seed.Value) : Random.Shared;
        random.Shuffle(order);
        int index = 0;
        for (int row = -2; row <= 2; row++)
        {
            int count = 3 - Math.Abs(row);
            for (int slot = 0; slot < count; slot++)
            {
                int id = row == -2 ? 1 : row == 0 && slot == 1 ? 9 : order[index++];
                Balls.Add(new(id, new(FootSpot + row * Diameter * 0.8660254f,
                    (slot - (count - 1) * .5f) * Diameter)));
            }
        }
    }

    public bool CanPlace(Vector2 point)
    {
        if (!point.IsFinite() || Mathf.Abs(point.X) > 1.1f - Radius || Mathf.Abs(point.Y) > .55f - Radius)
            return false;
        foreach (var pocket in Pockets)
            if (pocket.DistanceTo(point) < .084f) return false;
        foreach (var other in Balls)
            if (other.InPlay && other.Id != 0 && point.DistanceTo(other.Position) < Diameter + .0005f)
                return false;
        return true;
    }

    public bool PlaceWhite(Vector2 point)
    {
        if (Moving || White.InPlay || !CanPlace(point)) return false;
        White.Position = point;
        White.InPlay = true;
        White.Falling = 0;
        White.Velocity = Vector2.Zero;
        return true;
    }

    public bool Strike(Vector2 direction, float power)
    {
        if (Moving || !White.InPlay || Target == 0 || !direction.IsFinite() ||
            direction.IsZeroApprox() || !float.IsFinite(power)) return false;
        float level = Mathf.Clamp(power, 0, 1);
        float speed = .44f + level * (2.35f + 2.56f * level);
        White.Velocity = direction.Normalized() * speed;
        Shots++;
        Last = new Shot { Target = Target };
        Moving = true;
        Impact?.Invoke(Sound.Cue, speed);
        return true;
    }

    // A maximum strength shot travels 11.2 mm per step, less than one fifth of a ball.
    public void Step()
    {
        if (!Moving) return;
        foreach (var ball in Balls)
        {
            if (!ball.InPlay)
            {
                ball.Falling = Math.Max(0, ball.Falling - StepTime);
                continue;
            }
            var velocity = ball.Velocity;
            ball.Travel = velocity * StepTime;
            float speed = velocity.Length();
            if (speed == 0) continue;
            var start = ball.Position;
            ball.Position += ball.Travel;
            var axis = new Vector3(velocity.Y, 0, -velocity.X) / speed;
            ball.Spin = (new Quaternion(axis, speed * StepTime / Radius) * ball.Spin).Normalized();
            if (ball.Id > 0 && start.X >= -FootSpot && ball.Position.X < -FootSpot)
                Last.CrossedHeadString.Add(ball.Id);
            float next = speed - (.335f + .20f * speed) * StepTime;
            ball.Velocity = next <= StopSpeed ? Vector2.Zero : velocity * (next / speed);
            CheckPocket(ball);
        }
        // Iterate the impulses to transmit momentum through a tightly packed diamond.
        for (int pass = 0; pass < 4; pass++)
        {
            bool collision = false;
            for (int i = 0; i < Balls.Count; i++)
            {
                var ball = Balls[i];
                if (!ball.InPlay) continue;
                for (int j = i + 1; j < Balls.Count; j++)
                    if (Balls[j].InPlay) collision |= Collide(ball, Balls[j]);
                if (Mathf.Abs(ball.Position.X) > 1.065f || Mathf.Abs(ball.Position.Y) > .515f)
                    collision |= Rebound(ball);
            }
            if (!collision) break;
        }
        Moving = false;
        foreach (var ball in Balls)
        {
            if (ball.InPlay) CheckPocket(ball);
            if (ball.Falling > 0 || ball.Velocity.LengthSquared() > 0) Moving = true;
        }
    }

    private bool Collide(Ball a, Ball b)
    {
        var delta = b.Position - a.Position;
        float squared = delta.LengthSquared();
        if (squared > .08f * .08f) return false;
        // Compute the normal when the surfaces first touch. The end-of-step normal would
        // turn a fast thin cut into a much weaker, off-axis hit than the guide predicts.
        var travel = a.Travel - b.Travel;
        var start = delta + travel;
        float gap = start.LengthSquared() - Diameter * Diameter;
        float projection = start.Dot(travel);
        float travelSq = travel.LengthSquared();
        float discriminant = projection * projection - travelSq * gap;
        float remainingTime = 0;
        Vector2 normal;
        if (gap >= 0 && projection > 0 && travelSq > 1e-14f && discriminant >= 0)
        {
            float t = gap / (projection + Mathf.Sqrt(discriminant));
            if (t > 1) return false;
            normal = (start - travel * t).Normalized();
            remainingTime = (1 - t) * StepTime;
        }
        else
        {
            if (squared >= Diameter * Diameter) return false;
            float length = Mathf.Sqrt(squared);
            normal = length > 1e-7f ? delta / length : Vector2.Right;
            var correction = normal * ((Diameter - length) * .5f + 0.0000001f);
            a.Position -= correction;
            b.Position += correction;
        }
        float closing = (a.Velocity - b.Velocity).Dot(normal);
        if (closing <= 0) return false;
        var impulse = normal * ((1 + Restitution) * .5f * closing);
        a.Velocity -= impulse;
        b.Velocity += impulse;
        a.Position -= impulse * remainingTime;
        b.Position += impulse * remainingTime;
        a.Travel = b.Travel = Vector2.Zero;
        if (a.Id == 0 && Last.FirstContact == 0) Last.FirstContact = b.Id;
        if (closing > .12f) Impact?.Invoke(Sound.Contact, closing);
        return true;
    }

    private bool Rebound(Ball ball)
    {
        bool hit = false;
        foreach (var rail in Cushions)
        {
            Vector2 closest = rail.Closest(ball.Position);
            var delta = ball.Position - closest;
            if (delta.LengthSquared() >= Radius * Radius) continue;
            var normal = delta.Normalized();
            ball.Position = closest + normal * (Radius + 0.000001f);
            float approach = -ball.Velocity.Dot(normal);
            if (approach <= 0) continue;
            ball.Velocity += normal * ((1 + CushionBounce) * approach);
            ball.Travel = Vector2.Zero;
            Last.RailContacts.Add(ball.Id);
            if (Last.FirstContact > 0) Last.RailAfterContact = true;
            if (approach > .09f) Impact?.Invoke(Sound.Cushion, approach);
            hit = true;
        }
        return hit;
    }

    private static bool InPocket(Vector2 point, out Vector2 centre)
    {
        if (Mathf.Abs(point.Y) > .502f)
        {
            foreach (var p in Pockets)
            {
                float r = p.X == 0 ? .055f : .061f;
                if (point.DistanceSquaredTo(p) < r * r)
                {
                    centre = p;
                    return true;
                }
            }
        }
        centre = default;
        return false;
    }

    private void CheckPocket(Ball ball)
    {
        if (!InPocket(ball.Position, out var centre)) return;
        ball.InPlay = false;
        ball.Falling = SinkTime;
        ball.Pocket = centre;
        ball.Velocity = Vector2.Zero;
        Last.Potted.Add(ball.Id);
        Impact?.Invoke(Sound.Drop, 1f);
    }

    public (Vector2 Point, Ball? Hit) Trace(Vector2 direction)
    {
        var origin = White.Position;
        float distance = 3;
        Ball? first = null;
        foreach (var b in Balls)
        {
            if (b.Id == 0 || !b.InPlay) continue;
            Vector2 offset = b.Position - origin;
            float forward = direction.Dot(offset);
            float side = direction.Cross(offset);
            if (forward <= 0 || Mathf.Abs(side) >= Diameter) continue;
            float contact = Math.Max(0, forward - Mathf.Sqrt(Diameter * Diameter - side * side));
            if (contact >= distance) continue;
            distance = contact;
            first = b;
        }
        for (float d = .001f; d < distance; d += .002f)
        {
            var point = origin + direction * d;
            if (Mathf.Abs(point.Y) < .50f && Mathf.Abs(point.X) < 1.06f) continue;
            if (InPocket(point, out _)) return (point, null);
            foreach (var rail in Cushions)
                if (point.DistanceSquaredTo(rail.Closest(point)) < Radius * Radius)
                    return (point, null);
        }
        return (origin + direction * distance, first);
    }
}
