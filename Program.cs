using Platformer2D.Physics;
using Platformer2D.Level;
using Platformer2D.Entities;

namespace Platformer2D;

/// <summary>
/// Main game simulation — runs headless (no window) so it can be tested and extended.
/// A rendering layer would sit on top and call Update() each frame.
/// </summary>
public class GameSimulation
{
    public PhysicsEngine PhysicsEngine { get; } = new();
    public LevelLoader   LevelLoader   { get; } = new();
    public LevelData?    CurrentLevel  { get; private set; }
    public Player?       Player        { get; private set; }

    public bool IsRunning  { get; private set; }
    public bool IsComplete { get; private set; }

    // ── Level management ──────────────────────────────────────────────────────
    public void LoadLevel(string levelText)
    {
        PhysicsEngine.Clear();
        CurrentLevel = LevelLoader.LoadFromString(levelText);
        LevelLoader.BuildColliders(CurrentLevel, PhysicsEngine);

        var playerBody = PhysicsEngine.CreateBody(
            CurrentLevel.SpawnPoint.X,
            CurrentLevel.SpawnPoint.Y,
            28, 48   // player hitbox
        );
        Player = new Player(playerBody);

        // Listen for spike collisions
        PhysicsEngine.OnCollision += OnCollision;

        IsRunning  = true;
        IsComplete = false;
    }

    // ── Game update ──────────────────────────────────────────────────────────
    public void Update(PlayerInput input, float deltaTime)
    {
        if (!IsRunning || Player == null || CurrentLevel == null) return;

        Player.Update(input, deltaTime);
        PhysicsEngine.Update(deltaTime);
        CheckExitReached();
    }

    private void CheckExitReached()
    {
        if (Player == null || CurrentLevel == null) return;

        float dx = Player.Body.Bounds.X - CurrentLevel.ExitPoint.X;
        float dy = Player.Body.Bounds.Y - CurrentLevel.ExitPoint.Y;
        float dist = MathF.Sqrt(dx * dx + dy * dy);

        if (dist < CurrentLevel.TileSize)
        {
            IsComplete = true;
            IsRunning  = false;
            Console.WriteLine($"Level '{CurrentLevel.Name}' completed!");
        }
    }

    private void OnCollision(CollisionEvent e)
    {
        if (Player == null) return;

        bool playerInvolved = e.A == Player.Body || e.B == Player.Body;
        if (!playerInvolved) return;

        var other = e.A == Player.Body ? e.B : e.A;
        if (other.UserData is Level.TileType.Spike)
            Player.Kill();
    }
}

// ── Console entry point ───────────────────────────────────────────────────────
class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("2D Physics Platformer Engine — Headless Demo");
        Console.WriteLine("=============================================\n");

        const string demoLevel = @"
name=Demo Level
tilesize=32
####################
#..................#
#..................#
#....P.............#
#...###.....T......#
#..........###.....#
#...X...X....X..E.#
####################
".TrimStart();

        var sim = new GameSimulation();
        sim.LoadLevel(demoLevel);

        Console.WriteLine($"Level loaded: {sim.CurrentLevel!.Name}");
        Console.WriteLine($"Player spawn: {sim.CurrentLevel.SpawnPoint}");
        Console.WriteLine($"Exit at:      {sim.CurrentLevel.ExitPoint}");
        Console.WriteLine($"Bodies:       {sim.PhysicsEngine.Bodies.Count}\n");

        // Simulate a few seconds: player walks right and jumps
        float totalTime  = 0;
        float dt         = 1f / 60f;
        int   frameCount = 0;

        while (sim.IsRunning && totalTime < 5f)
        {
            var input = new PlayerInput
            {
                MoveRight = true,
                Jump      = frameCount == 30   // jump once at 0.5s
            };

            sim.Update(input, dt);
            totalTime  += dt;
            frameCount++;

            if (frameCount % 60 == 0)
            {
                var p = sim.Player!;
                Console.WriteLine($"t={totalTime:F1}s  pos={p.Body.Bounds}  vel={p.Body.Velocity}  state={p.State}  grounded={p.Body.IsGrounded}");
            }
        }

        Console.WriteLine(sim.IsComplete ? "\nLevel complete!" : "\nSimulation ended.");
    }
}
