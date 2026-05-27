# 2D Physics Platformer Engine

A complete 2D platformer physics engine built in C# (.NET 8), with no external dependencies.
All physics, collision detection, animation, and level loading are implemented from scratch.

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Install & Run

```bash
# Clone the repo
git clone <your-repo-url>
cd platformer

# Run the headless demo
dotnet run

# Run the test harness
dotnet run --project tests/
```

## Architecture Overview

```
Platformer2D/
├── src/
│   ├── Physics/
│   │   ├── Vector2.cs          — Lightweight 2D vector math
│   │   ├── AABB.cs             — Axis-aligned bounding box + MTV
│   │   ├── PhysicsBody.cs      — Dynamic/static rigid body
│   │   └── PhysicsEngine.cs    — Fixed-timestep integrator + collision resolution
│   ├── Level/
│   │   ├── LevelData.cs        — Level data model (tile grid + metadata)
│   │   └── LevelLoader.cs      — Text-format level parser + collider builder
│   ├── Entities/
│   │   └── Player.cs           — Player entity with movement, jump, death
│   └── Animation/
│       └── AnimationController.cs — Frame-based animation state machine
├── tests/
│   └── TestHarness.cs          — Standalone test runner (no framework needed)
├── levels/
│   └── level1.txt              — Sample level in text format
└── Program.cs                  — Entry point + headless simulation demo
```

## Physics System

- **Fixed timestep** (default 60 Hz): game logic is decoupled from render frame rate
- **Gravity + terminal velocity**: configurable per-simulation
- **AABB collision detection**: O(n²) broad+narrow phase
- **MTV resolution**: minimum translation vector pushes bodies apart along the axis of least penetration
- **Grounded detection**: set automatically when a body is pushed upward by a static surface

## Level Format

Levels are plain `.txt` files:

```
name=My Level
tilesize=32
################
#P.............#
#..###...T.....#
#...........X.E#
################
```

| Char | Meaning        |
|------|----------------|
| `#`  | Solid tile     |
| `.`  | Empty          |
| `T`  | One-way platform |
| `X`  | Spike (kills player) |
| `P`  | Player spawn   |
| `E`  | Exit           |

## Test Harness

The test harness at `tests/TestHarness.cs` exercises:
- AABB overlap and MTV correctness
- Gravity integration and grounded detection
- Fixed-timestep determinism
- Level parsing (name, tilesize, tile grid, spawn/exit)
- Collider generation
- Player movement, jumping, mid-air jump prevention, death
- Animation clip switching

All public classes (`PhysicsEngine`, `PhysicsBody`, `AABB`, `LevelLoader`, `Player`, `AnimationController`) can be instantiated and called directly by an external test harness.

## Environment Variables

| Variable              | Default | Description                        |
|-----------------------|---------|------------------------------------|
| `GRAVITY`             | `980`   | Gravity acceleration (px/s²)       |
| `FIXED_TIMESTEP`      | `0.0167`| Physics step duration (seconds)    |
| `PLAYER_SPEED`        | `280`   | Horizontal move speed (px/s)       |
| `PLAYER_JUMP_FORCE`   | `560`   | Jump impulse magnitude (px/s)      |

(The engine reads these at startup if present; defaults are used otherwise.)
