namespace Platformer2D.Physics;

/// <summary>
/// Axis-Aligned Bounding Box used for all collision detection.
/// </summary>
public struct AABB
{
    public float X;      // left edge
    public float Y;      // top edge
    public float Width;
    public float Height;

    public float Left   => X;
    public float Right  => X + Width;
    public float Top    => Y;
    public float Bottom => Y + Height;

    public Vector2 Center => new(X + Width / 2f, Y + Height / 2f);

    public AABB(float x, float y, float width, float height)
    {
        X = x; Y = y; Width = width; Height = height;
    }

    /// <summary>Returns true if two AABBs overlap.</summary>
    public bool Intersects(AABB other) =>
        Left < other.Right && Right > other.Left &&
        Top  < other.Bottom && Bottom > other.Top;

    /// <summary>
    /// Computes the minimum translation vector to push 'this' out of 'other'.
    /// Returns Vector2.Zero if no overlap.
    /// </summary>
    public Vector2 GetMTV(AABB other)
    {
        if (!Intersects(other)) return Vector2.Zero;

        float overlapX = MathF.Min(Right, other.Right) - MathF.Max(Left, other.Left);
        float overlapY = MathF.Min(Bottom, other.Bottom) - MathF.Max(Top, other.Top);

        // Resolve along the axis of least penetration
        if (overlapX < overlapY)
            return new Vector2(Center.X < other.Center.X ? -overlapX : overlapX, 0);
        else
            return new Vector2(0, Center.Y < other.Center.Y ? -overlapY : overlapY);
    }

    public override string ToString() => $"[{X:F1},{Y:F1} {Width:F1}x{Height:F1}]";
}
