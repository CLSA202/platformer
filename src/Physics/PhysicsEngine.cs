namespace Platformer2D.Physics;

/// <summary>
/// Collision event raised after resolution.
/// </summary>
public record CollisionEvent(PhysicsBody A, PhysicsBody B, Vector2 MTV);

/// <summary>
/// Central physics engine.
/// Runs on a fixed timestep (default 60 Hz) so game logic is deterministic.
/// </summary>
public class PhysicsEngine
{
    // ── Configuration ───────────────────────────────────────────────────────
    public float Gravity          { get; set; } = 980f;   // pixels/s²
    public float FixedTimestep    { get; set; } = 1f / 60f;
    public float MaxFallSpeed     { get; set; } = 1200f;
    public float TerminalVelocityX{ get; set; } = 800f;

    // ── State ────────────────────────────────────────────────────────────────
    private readonly List<PhysicsBody> _bodies = new();
    private float _accumulator;

    public IReadOnlyList<PhysicsBody> Bodies => _bodies;
    public event Action<CollisionEvent>? OnCollision;

    // ── Body management ──────────────────────────────────────────────────────
    public PhysicsBody CreateBody(float x, float y, float w, float h, bool isStatic = false)
    {
        var body = new PhysicsBody(new AABB(x, y, w, h), isStatic);
        _bodies.Add(body);
        return body;
    }

    public void RemoveBody(PhysicsBody body) => _bodies.Remove(body);
    public void Clear() => _bodies.Clear();

    // ── Main update (call every frame with real delta time) ──────────────────
    public void Update(float deltaTime)
    {
        _accumulator += deltaTime;

        while (_accumulator >= FixedTimestep)
        {
            Step(FixedTimestep);
            _accumulator -= FixedTimestep;
        }
    }

    /// <summary>
    /// Single fixed-timestep physics step. Public so test harnesses can call it directly.
    /// </summary>
    public void Step(float dt)
    {
        // 1. Integrate forces / velocity
        foreach (var body in _bodies)
        {
            if (body.IsStatic) continue;

            // Apply gravity
            body.Velocity = new Vector2(
                body.Velocity.X,
                Math.Min(body.Velocity.Y + Gravity * dt, MaxFallSpeed)
            );

            // Apply velocity to position
            body.Bounds = new AABB(
                body.Bounds.X + body.Velocity.X * dt,
                body.Bounds.Y + body.Velocity.Y * dt,
                body.Bounds.Width,
                body.Bounds.Height
            );

            body.IsGrounded = false;
        }

        // 2. Broad-phase + narrow-phase collision resolution
        ResolveCollisions();
    }

    // ── Collision resolution ─────────────────────────────────────────────────
    private void ResolveCollisions()
    {
        for (int i = 0; i < _bodies.Count; i++)
        {
            for (int j = i + 1; j < _bodies.Count; j++)
            {
                var a = _bodies[i];
                var b = _bodies[j];

                if (a.IsStatic && b.IsStatic) continue;

                Vector2 mtv = a.Bounds.GetMTV(b.Bounds);
                if (mtv.X == 0 && mtv.Y == 0) continue;

                ApplyResolution(a, b, mtv);
                OnCollision?.Invoke(new CollisionEvent(a, b, mtv));
            }
        }
    }

    private static void ApplyResolution(PhysicsBody a, PhysicsBody b, Vector2 mtv)
    {
        if (a.IsStatic)
        {
            // Push b out
            b.Bounds = new AABB(b.Bounds.X - mtv.X, b.Bounds.Y - mtv.Y, b.Bounds.Width, b.Bounds.Height);
            ApplyVelocityCorrection(b, mtv, negate: true);
        }
        else if (b.IsStatic)
        {
            // Push a out
            a.Bounds = new AABB(a.Bounds.X + mtv.X, a.Bounds.Y + mtv.Y, a.Bounds.Width, a.Bounds.Height);
            ApplyVelocityCorrection(a, mtv, negate: false);
        }
        else
        {
            // Both dynamic — split evenly
            Vector2 half = mtv * 0.5f;
            a.Bounds = new AABB(a.Bounds.X + half.X, a.Bounds.Y + half.Y, a.Bounds.Width, a.Bounds.Height);
            b.Bounds = new AABB(b.Bounds.X - half.X, b.Bounds.Y - half.Y, b.Bounds.Width, b.Bounds.Height);
        }
    }

    private static void ApplyVelocityCorrection(PhysicsBody body, Vector2 mtv, bool negate)
    {
        float sign = negate ? -1f : 1f;

        // Vertical resolution: landing on floor or hitting ceiling
        if (mtv.Y != 0)
        {
            float correction = sign * mtv.Y;
            if (correction > 0)
            {
                // Pushed upward → landed on top of something
                if (body.Velocity.Y > 0) body.Velocity = new Vector2(body.Velocity.X, 0);
                body.IsGrounded = true;
            }
            else
            {
                // Pushed downward → hit ceiling
                if (body.Velocity.Y < 0) body.Velocity = new Vector2(body.Velocity.X, 0);
            }
        }

        // Horizontal resolution: stop horizontal movement into a wall
        if (mtv.X != 0)
        {
            float correction = sign * mtv.X;
            if ((correction > 0 && body.Velocity.X < 0) || (correction < 0 && body.Velocity.X > 0))
                body.Velocity = new Vector2(0, body.Velocity.Y);
        }
    }
}
