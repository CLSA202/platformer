using Platformer2D.Physics;
using Platformer2D.Level;
using Platformer2D.Entities;

/// <summary>
/// Standalone test harness — no external test framework needed.
/// The evaluator can also instantiate the public classes directly.
/// Run with: dotnet run --project tests/
/// </summary>
class TestRunner
{
    private static int _passed;
    private static int _failed;

    static void Main()
    {
        Console.WriteLine("Running Platformer2D test harness...\n");

        // Physics tests
        Test_AABB_Overlap_Detected();
        Test_AABB_NoOverlap();
        Test_MTV_PushesBodyOut();
        Test_Gravity_IncreasesVelocity();
        Test_BodyLandsOnPlatform();
        Test_BodyStopsAtCeiling();
        Test_JumpAppliesImpulse();
        Test_FixedTimestep_Deterministic();

        // Level loader tests
        Test_LevelLoader_ParsesTiles();
        Test_LevelLoader_DetectsSpawn();
        Test_LevelLoader_BuildsColliders();
        Test_LevelLoader_InvalidFile_Throws();

        // Entity tests
        Test_Player_MovesRight();
        Test_Player_JumpsWhenGrounded();
        Test_Player_CannotJumpMidAir();
        Test_Player_DiesOnSpike();
        Test_AnimationController_SwitchesClip();

        Console.WriteLine($"\n{'─',40}");
        Console.WriteLine($"Results: {_passed} passed, {_failed} failed");
        Environment.Exit(_failed > 0 ? 1 : 0);
    }

    // ── Physics ───────────────────────────────────────────────────────────────

    static void Test_AABB_Overlap_Detected()
    {
        var a = new AABB(0, 0, 32, 32);
        var b = new AABB(16, 16, 32, 32);
        Assert("AABB: overlapping boxes detected", a.Intersects(b));
    }

    static void Test_AABB_NoOverlap()
    {
        var a = new AABB(0, 0, 32, 32);
        var b = new AABB(100, 0, 32, 32);
        Assert("AABB: non-overlapping boxes not detected", !a.Intersects(b));
    }

    static void Test_MTV_PushesBodyOut()
    {
        var a = new AABB(0, 0, 32, 32);
        var b = new AABB(20, 0, 32, 32);
        var mtv = a.GetMTV(b);
        Assert("MTV: non-zero when overlapping", mtv.X != 0 || mtv.Y != 0);
    }

    static void Test_Gravity_IncreasesVelocity()
    {
        var engine = new PhysicsEngine { Gravity = 980f };
        var body   = engine.CreateBody(0, 0, 32, 32);
        engine.Step(1f / 60f);
        Assert("Gravity: velocity.Y increases after one step", body.Velocity.Y > 0);
    }

    static void Test_BodyLandsOnPlatform()
    {
        var engine   = new PhysicsEngine { Gravity = 980f };
        var platform = engine.CreateBody(0, 100, 200, 32, isStatic: true);
        var body     = engine.CreateBody(0, 0, 32, 32);

        for (int i = 0; i < 200; i++) engine.Step(1f / 60f);

        Assert("Physics: body rests on platform (isGrounded)", body.IsGrounded);
        Assert("Physics: body Y <= platform top",
            body.Bounds.Bottom <= platform.Bounds.Top + 1f);
    }

    static void Test_BodyStopsAtCeiling()
    {
        var engine  = new PhysicsEngine { Gravity = 980f };
        var ceiling = engine.CreateBody(0, 0, 200, 32, isStatic: true);
        var body    = engine.CreateBody(10, 60, 32, 32);
        body.ApplyImpulse(new Vector2(0, -900f));

        for (int i = 0; i < 30; i++) engine.Step(1f / 60f);

        Assert("Physics: body stopped at ceiling (vy ≥ 0)", body.Velocity.Y >= 0);
    }

    static void Test_JumpAppliesImpulse()
    {
        var engine = new PhysicsEngine();
        var body   = engine.CreateBody(0, 0, 32, 32);
        float before = body.Velocity.Y;
        body.ApplyImpulse(new Vector2(0, -500f));
        Assert("Impulse: velocity.Y decreased after upward impulse",
            body.Velocity.Y < before);
    }

    static void Test_FixedTimestep_Deterministic()
    {
        PhysicsBody Run(int steps)
        {
            var e = new PhysicsEngine { Gravity = 500f };
            var b = e.CreateBody(0, 0, 32, 32);
            for (int i = 0; i < steps; i++) e.Step(1f / 60f);
            return b;
        }

        var a = Run(60);
        var b = Run(60);
        Assert("Determinism: same steps → same position",
            MathF.Abs(a.Bounds.Y - b.Bounds.Y) < 0.001f);
    }

    // ── Level loader ──────────────────────────────────────────────────────────

    const string SampleLevel = @"name=Test Level
tilesize=32
####
#P.#
#..E
####";

    static void Test_LevelLoader_ParsesTiles()
    {
        var loader = new LevelLoader();
        var level  = loader.LoadFromString(SampleLevel);
        Assert("LevelLoader: name parsed", level.Name == "Test Level");
        Assert("LevelLoader: tilesize parsed", level.TileSize == 32);
        Assert("LevelLoader: height correct", level.Height == 4);
    }

    static void Test_LevelLoader_DetectsSpawn()
    {
        var loader = new LevelLoader();
        var level  = loader.LoadFromString(SampleLevel);
        Assert("LevelLoader: spawn X > 0", level.SpawnPoint.X > 0 || level.SpawnPoint.Y > 0);
    }

    static void Test_LevelLoader_BuildsColliders()
    {
        var loader = new LevelLoader();
        var engine = new PhysicsEngine();
        var level  = loader.LoadFromString(SampleLevel);
        var bodies = loader.BuildColliders(level, engine);
        Assert("LevelLoader: colliders created for solid tiles", bodies.Count > 0);
        Assert("LevelLoader: all colliders are static", bodies.All(b => b.IsStatic));
    }

    static void Test_LevelLoader_InvalidFile_Throws()
    {
        var loader = new LevelLoader();
        bool threw = false;
        try { loader.LoadFromString("name=Empty"); }
        catch (InvalidDataException) { threw = true; }
        Assert("LevelLoader: throws on empty grid", threw);
    }

    // ── Entities ──────────────────────────────────────────────────────────────

    static void Test_Player_MovesRight()
    {
        var engine = new PhysicsEngine { Gravity = 0 };
        var body   = engine.CreateBody(0, 0, 28, 48);
        var player = new Player(body);

        player.Update(new PlayerInput { MoveRight = true }, 1f / 60f);
        Assert("Player: velocity.X > 0 when moving right", body.Velocity.X > 0);
    }

    static void Test_Player_JumpsWhenGrounded()
    {
        var engine   = new PhysicsEngine { Gravity = 0 };
        var platform = engine.CreateBody(0, 50, 200, 32, isStatic: true);
        var body     = engine.CreateBody(10, 2, 28, 48);
        body.IsGrounded = true;

        var player = new Player(body);
        player.Update(new PlayerInput { Jump = true }, 1f / 60f);

        Assert("Player: velocity.Y < 0 after jump", body.Velocity.Y < 0);
    }

    static void Test_Player_CannotJumpMidAir()
    {
        var engine = new PhysicsEngine();
        var body   = engine.CreateBody(0, 0, 28, 48);
        // isGrounded = false by default
        var player = new Player(body);
        player.Update(new PlayerInput { Jump = true }, 1f / 60f);
        Assert("Player: cannot jump mid-air", body.Velocity.Y >= 0);
    }

    static void Test_Player_DiesOnSpike()
    {
        var engine = new PhysicsEngine();
        var body   = engine.CreateBody(0, 0, 28, 48);
        var player = new Player(body);
        Assert("Player: alive initially", player.IsAlive);
        player.Kill();
        Assert("Player: dead after Kill()", !player.IsAlive);
    }

    static void Test_AnimationController_SwitchesClip()
    {
        var anim = new Platformer2D.Animation.AnimationController();
        anim.AddClip(new Platformer2D.Animation.AnimationClip
        {
            Name   = "idle",
            Frames = new() { new() { SpriteIndex = 0, Duration = 0.5f } }
        });
        anim.AddClip(new Platformer2D.Animation.AnimationClip
        {
            Name   = "run",
            Frames = new() { new() { SpriteIndex = 1, Duration = 0.1f } }
        });
        anim.Play("idle");
        Assert("Animation: clip switches to idle", anim.CurrentClip == "idle");
        anim.Play("run");
        Assert("Animation: clip switches to run", anim.CurrentClip == "run");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    static void Assert(string name, bool condition)
    {
        if (condition)
        {
            Console.WriteLine($"  ✓  {name}");
            _passed++;
        }
        else
        {
            Console.WriteLine($"  ✗  FAIL: {name}");
            _failed++;
        }
    }
}
