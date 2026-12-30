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
    public const int StepsPerSecond = 480;
    public const float StepTime = 1f / StepsPerSecond;
    public const float SinkTime = 0.24f;
    public const float FootSpot = 0.55f;
    // Centre strike on a level cloth. Constants, assumptions and measurements in docs/fisika.md.
    public const float RollingDeceleration = .125f;  // m/s²
    public const float SlidingDeceleration = .20f * 9.81f;
    private const float Restitution = 0.961f;
    private const float CushionBounce = 0.70f;

    public sealed class Ball
    {
        public readonly int Id;
        public Vector2 Position, Velocity;
        // R * angular speed expressed in the table plane. Pure rolling iff Roll == Velocity.
        internal Vector2 Roll;
        internal Vector2 Travel;
        public Quaternion Spin = Quaternion.Identity;
        public float Mass = 1f;
        public float DragScale = 1f;
        public bool InPlay = true;
        public float Falling;
        public Vector2 Pocket;
        public Ball(int id, Vector2 position) { Id = id; Position = position; }
    }

    public sealed class Shot
    {
        public float InitialSpeed;
        public double WhiteDistance;
        internal int Steps, LastWhiteStep;
        public double Elapsed => Steps / (double)StepsPerSecond;
        public double WhiteTime => LastWhiteStep / (double)StepsPerSecond;
        public int Target;
        public int FirstContact;
        public readonly List<int> Potted = new();
        public readonly List<int> OffTable = new();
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
    public bool SquareWhite { get; private set; }
    public bool HeavyWhite => White.Mass > 1.05f;
    private float _squareTumble;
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
        SquareWhite = false;
        _squareTumble = 0;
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

    private bool IsFree(Vector2 point, int ignoreId)
    {
        if (!point.IsFinite() || Mathf.Abs(point.X) > 1.1f - Radius || Mathf.Abs(point.Y) > .55f - Radius)
            return false;
        foreach (var pocket in Pockets)
            if (pocket.DistanceTo(point) < .084f) return false;
        foreach (var other in Balls)
            if (other.InPlay && other.Id != ignoreId && point.DistanceTo(other.Position) < Diameter + .0005f)
                return false;
        return true;
    }

    public bool CanPlace(Vector2 point) => CanPlace(point, false);

    public bool CanPlace(Vector2 point, bool behindHeadString) =>
        (!behindHeadString || point.X <= -FootSpot) && IsFree(point, 0);

    public void LiftWhite()
    {
        if (Moving) return;
        White.InPlay = false;
        White.Falling = 0;
        White.Velocity = White.Roll = Vector2.Zero;
    }

    public bool PlaceWhite(Vector2 point) => PlaceWhite(point, false);

    public bool PlaceWhite(Vector2 point, bool behindHeadString)
    {
        if (Moving || White.InPlay || !CanPlace(point, behindHeadString)) return false;
        White.Position = point;
        White.InPlay = true;
        White.Falling = 0;
        White.Velocity = White.Roll = Vector2.Zero;
        return true;
    }

    public bool SpotNine()
    {
        if (Moving) return false;
        var nine = Balls.Find(b => b.Id == 9);
        if (nine == null) return false;
        nine.Position = FindSpot(new Vector2(FootSpot, 0), 9);
        nine.InPlay = true;
        nine.Falling = 0;
        nine.Velocity = nine.Roll = Vector2.Zero;
        return true;
    }

    private Vector2 FindSpot(Vector2 anchor, int ignoreId)
    {
        if (IsFree(anchor, ignoreId)) return anchor;
        float maxX = 1.1f - Radius - .001f;
        for (float x = anchor.X + .002f; x <= maxX; x += .002f)
        {
            var candidate = new Vector2(x, anchor.Y);
            if (IsFree(candidate, ignoreId)) return candidate;
        }
        float minX = -1.1f + Radius + .001f;
        for (float x = anchor.X - .002f; x >= minX; x -= .002f)
        {
            var candidate = new Vector2(x, anchor.Y);
            if (IsFree(candidate, ignoreId)) return candidate;
        }
        for (float radius = .008f; radius <= .45f; radius += .008f)
        {
            for (int step = 0; step < 24; step++)
            {
                var candidate = anchor + Vector2.FromAngle(step * Mathf.Tau / 24) * radius;
                if (IsFree(candidate, ignoreId)) return candidate;
            }
        }
        return anchor;
    }

    public bool CanActivateSquareWhite()
    {
        if (Moving || !White.InPlay) return false;
        float clearance = Radius * 1.44f;
        var pos = White.Position;
        if (Mathf.Abs(pos.X) > 1.1f - clearance || Mathf.Abs(pos.Y) > .55f - clearance)
            return false;
        foreach (var other in Balls)
            if (other.InPlay && other.Id != 0 && pos.DistanceTo(other.Position) < clearance + Radius + .001f)
                return false;
        return true;
    }

    public bool SetSquareWhite(bool enabled)
    {
        if (!enabled)
        {
            SquareWhite = false;
            _squareTumble = 0;
            if (!HeavyWhite) White.DragScale = 1f;
            return true;
        }
        if (!CanActivateSquareWhite()) return false;
        SquareWhite = true;
        _squareTumble = 0;
        White.DragScale = 2.15f;
        White.Spin = SnapCubeFlat(White.Spin, 1f);
        return true;
    }

    public void SetHeavyWhite(bool enabled)
    {
        if (enabled)
        {
            // Raising cue ball mass to 1.82x drops initial speed by ~45% at identical strike power.
            White.Mass = 1.82f;
            White.DragScale = 2.40f;
        }
        else
        {
            White.Mass = 1f;
            White.DragScale = SquareWhite ? 2.15f : 1f;
        }
    }

    public void ClearBallModifiers()
    {
        SquareWhite = false;
        White.Mass = 1f;
        White.DragScale = 1f;
    }

    public bool Strike(Vector2 direction, float power, float speedMultiplier = 1f)
    {
        if (Moving || !White.InPlay || Target == 0 || !direction.IsFinite() ||
            direction.IsZeroApprox() || !float.IsFinite(power)) return false;
        float level = Mathf.Clamp(power, 0, 1);
        float speed = (.44f + level * (2.35f + 2.56f * level)) * Math.Max(.1f, speedMultiplier) / White.Mass;
        White.Velocity = direction.Normalized() * speed;
        White.Roll = Vector2.Zero;
        _squareTumble = 0;
        Shots++;
        Last = new Shot { Target = Target, InitialSpeed = speed };
        Moving = true;
        Impact?.Invoke(Sound.Cue, speed);
        return true;
    }

    private static float CubeChaos(int step, Vector2 pos, float minRad, float maxRad)
    {
        unchecked
        {
            int h = step * 73856093 ^ (int)(pos.X * 10000) * 19349663 ^ (int)(pos.Y * 10000) * 83492791;
            int sign = (h & 1) == 0 ? 1 : -1;
            float unit = ((h >> 1) & 0x3FF) / 1023f;
            return sign * Mathf.Lerp(minRad, maxRad, unit);
        }
    }

    private static Quaternion SnapCubeFlat(Quaternion spin, float weight)
    {
        var basis = new Basis(spin);
        Vector3 best = basis.Y;
        float bestDot = basis.Y.Y;
        foreach (var candidate in new[] { basis.X, -basis.X, -basis.Y, basis.Z, -basis.Z })
        {
            if (candidate.Y > bestDot) { bestDot = candidate.Y; best = candidate; }
        }
        if (bestDot > .9999f) return spin;
        var axis = best.Cross(Vector3.Up);
        if (axis.LengthSquared() < 1e-8f) axis = Vector3.Right;
        float angle = Mathf.Acos(Mathf.Clamp(bestDot, -1f, 1f));
        var target = (new Quaternion(axis.Normalized(), angle) * spin).Normalized();
        return spin.Slerp(target, Mathf.Clamp(weight, 0f, 1f)).Normalized();
    }

    private void Advance(Ball ball)
    {
        float dt = StepTime;
        ball.Travel = Vector2.Zero;
        Vector2 rotation = Vector2.Zero;

        // Distinct cube physics: tumbles clumsily with sharp edge-slap deflections at speed,
        // then snaps flat onto a face and skids abruptly to a stop once below tipping speed.
        if (SquareWhite && ball.Id == 0)
        {
            float speed = ball.Velocity.Length();
            if (speed > 0.78f)
            {
                float decel = SlidingDeceleration * 1.05f;
                float nextSpeed = Math.Max(0f, speed - decel * dt);
                var v = ball.Velocity;
                ball.Velocity = nextSpeed > 0f ? v * (nextSpeed / speed) : Vector2.Zero;
                ball.Roll = Vector2.Zero;
                ball.Travel = (v + ball.Velocity) * (.5f * dt);
                ball.Position += ball.Travel;
                float stepDist = ball.Travel.Length();
                if (stepDist > 0f)
                {
                    var axis = new Vector3(ball.Travel.Y, 0, -ball.Travel.X) / stepDist;
                    ball.Spin = (new Quaternion(axis, stepDist / Radius * 1.15f) * ball.Spin).Normalized();
                    _squareTumble += stepDist;
                    if (_squareTumble >= 0.068f)
                    {
                        _squareTumble -= 0.068f;
                        float kick = CubeChaos(Last.Steps, ball.Position, 0.21f, 0.37f);
                        ball.Velocity = ball.Velocity.Rotated(kick) * 0.92f;
                        ball.Roll = Vector2.Zero;
                        ball.Spin = (new Quaternion(Vector3.Up, kick * 0.9f) * ball.Spin).Normalized();
                        Impact?.Invoke(Sound.Cushion, Math.Min(.42f, nextSpeed * .16f));
                    }
                }
            }
            else if (speed > 0f)
            {
                // Below edge-tipping speed: cube drops flat on one face and skids rapidly to a halt.
                float skidDecel = SlidingDeceleration * 3.4f;
                float stopTime = speed / skidDecel;
                float t = Math.Min(dt, stopTime);
                var v = ball.Velocity;
                ball.Velocity = t >= stopTime ? Vector2.Zero : v * (1f - t / stopTime);
                ball.Roll = Vector2.Zero;
                ball.Travel = (v + ball.Velocity) * (.5f * t);
                ball.Position += ball.Travel;
                ball.Spin = SnapCubeFlat(ball.Spin, t >= stopTime ? 1f : 0.24f);
            }
            else
            {
                ball.Roll = Vector2.Zero;
                ball.Spin = SnapCubeFlat(ball.Spin, 1f);
            }
            return;
        }

        float slideDecel = SlidingDeceleration * ball.DragScale;
        float rollDecel = RollingDeceleration * ball.DragScale;
        Vector2 slip = ball.Velocity - ball.Roll;
        if (slip != Vector2.Zero)
        {
            // Kinetic friction acts on the bottom point. I = 2/5 m R², so a change
            // dv at the centre changes Roll by -5/2 dv. Never overshoot zero slip.
            float slideTime = slip.Length() / (3.5f * slideDecel);
            float t = Math.Min(dt, slideTime);
            var v = ball.Velocity;
            var roll = ball.Roll;
            if (t == slideTime)
            {
                ball.Velocity = ball.Roll = (5 * v + 2 * roll) / 7;
            }
            else
            {
                Vector2 dv = -slip * (t / (3.5f * slideTime));
                ball.Velocity += dv;
                ball.Roll -= 2.5f * dv;
            }
            ball.Travel = (v + ball.Velocity) * (.5f * t);
            rotation = (roll + ball.Roll) * (.5f * t);
            dt -= t;
        }

        if (dt > 0 && ball.Velocity != Vector2.Zero)
        {
            // The transition to rolling and the final stop can both fall inside a step.
            var v = ball.Velocity;
            float stopTime = v.Length() / rollDecel;
            float t = Math.Min(dt, stopTime);
            ball.Velocity = ball.Roll = t >= stopTime ? Vector2.Zero : v * (1 - t / stopTime);
            Vector2 travel = (v + ball.Velocity) * (.5f * t);
            ball.Travel += travel;
            rotation += travel;
        }
        ball.Position += ball.Travel;
        float arc = rotation.Length();
        if (arc > 0)
        {
            var axis = new Vector3(rotation.Y, 0, -rotation.X) / arc;
            ball.Spin = (new Quaternion(axis, arc / Radius) * ball.Spin).Normalized();
        }
    }

    // A maximum strength shot travels 11.2 mm per step, less than one fifth of a ball.
    public void Step()
    {
        if (!Moving) return;
        var whiteStart = White.Position;
        Last.Steps++;
        var startX = new float[Balls.Count];
        for (int i = 0; i < Balls.Count; i++) startX[i] = Balls[i].Position.X;
        foreach (var ball in Balls)
        {
            if (!ball.InPlay)
            {
                ball.Falling = Math.Max(0, ball.Falling - StepTime);
                continue;
            }
            float beforeX = ball.Position.X;
            Advance(ball);
            if (ball.Id > 0 && beforeX >= -FootSpot && ball.Position.X < -FootSpot)
                Last.CrossedHeadString.Add(ball.Id);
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
        for (int i = 0; i < Balls.Count; i++)
        {
            var ball = Balls[i];
            if (ball.InPlay && ball.Id > 0 && startX[i] >= -FootSpot && ball.Position.X < -FootSpot)
                Last.CrossedHeadString.Add(ball.Id);
        }
        // Sample the centre after contact corrections. Do not count the pocket animation.
        float travel = whiteStart.DistanceTo(White.Position);
        Last.WhiteDistance += travel;
        if (travel > 0) Last.LastWhiteStep = Last.Steps;
        Moving = false;
        foreach (var ball in Balls)
        {
            if (ball.InPlay) CheckPocket(ball);
            if (ball.Falling > 0 || ball.Velocity != Vector2.Zero || ball.Roll != Vector2.Zero) Moving = true;
        }
    }

    private bool Collide(Ball a, Ball b)
    {
        var delta = b.Position - a.Position;
        float squared = delta.LengthSquared();
        if (squared > .10f * .10f) return false;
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
        float invA = 1f / a.Mass;
        float invB = 1f / b.Mass;
        float invSum = invA + invB;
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
            float overlap = (Diameter - length) + 0.0000002f;
            a.Position -= normal * (overlap * (invA / invSum));
            b.Position += normal * (overlap * (invB / invSum));
        }
        float closing = (a.Velocity - b.Velocity).Dot(normal);
        if (closing <= 0) return false;
        float scalar = (1 + Restitution) * closing / invSum;
        var dvA = normal * (scalar * invA);
        var dvB = normal * (scalar * invB);
        a.Velocity -= dvA;
        b.Velocity += dvB;
        if (SquareWhite && a.Id == 0 && a.Velocity.LengthSquared() > .01f)
        {
            float deflect = CubeChaos(Last.Steps + 17, a.Position, 0.14f, 0.28f);
            a.Velocity = a.Velocity.Rotated(deflect) * 0.90f;
            a.Roll *= 0.6f;
        }
        a.Position -= dvA * remainingTime;
        b.Position += dvB * remainingTime;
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
            float bounce = SquareWhite && ball.Id == 0 ? 0.45f : CushionBounce;
            ball.Velocity += normal * ((1 + bounce) * approach);
            if (SquareWhite && ball.Id == 0)
            {
                // Cube corner hits deflect unpredictably off cushions while losing extra energy.
                float kick = CubeChaos(Last.Steps + 31, ball.Position, 0.26f, 0.44f);
                var rotated = ball.Velocity.Rotated(kick);
                if (rotated.Dot(normal) <= 0.05f) rotated = ball.Velocity.Rotated(-kick);
                ball.Velocity = rotated * 0.92f;
                ball.Roll = Vector2.Zero;
            }
            else
            {
                // Stun approximation perpendicular to the cushion. The next slide
                // leaves a rolling ball with 5/7 * .70 = .50 of its incident normal speed.
                ball.Roll -= normal * ball.Roll.Dot(normal);
            }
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
        ball.Velocity = ball.Roll = Vector2.Zero;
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
