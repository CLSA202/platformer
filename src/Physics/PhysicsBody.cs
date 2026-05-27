namespace Platformer2D.Physics;

/// <summary>
/// A rigid body in the physics simulation.
/// </summary>
public class PhysicsBody
{
    public AABB     Bounds     { get; set; }
    public Vector2  Velocity   { get; set; } = Vector2.Zero;
    public bool     IsStatic   { get; }
    public bool     IsGrounded { get; set; }

    /// <summary>Optional tag for identifying the body (e.g., "player", "platform").</summary>
    public string   Tag        { get; set; } = string.Empty;

    /// <summary>Arbitrary user data (entity reference, etc.).</summary>
    public object?  UserData   { get; set; }

    public PhysicsBody(AABB bounds, bool isStatic)
    {
        Bounds   = bounds;
        IsStatic = isStatic;
    }

    /// <summary>Apply an instantaneous impulse (pixels/s).</summary>
    public void ApplyImpulse(Vector2 impulse)
    {
        if (!IsStatic)
            Velocity = Velocity + impulse;
    }

    public override string ToString() =>
        $"PhysicsBody[{Tag}] Pos={Bounds} Vel={Velocity} Grounded={IsGrounded}";
}
