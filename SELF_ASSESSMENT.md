# Self-Assessment — 2D Physics Platformer Engine

## Architectural Decisions

The engine is split into four distinct layers: **Physics**, **Level**, **Entities**, and **Animation** — each with no circular dependencies.

The physics engine uses a **fixed-timestep accumulator pattern**: regardless of how fast the host machine runs, physics always advances in 1/60s increments. This guarantees deterministic simulation and makes the engine testable with reproducible results. The game loop accumulates real elapsed time and drains it in fixed steps; any leftover is carried to the next frame.

Collision detection is **AABB-only with MTV (minimum translation vector) resolution**. The MTV is computed by finding the overlap on both axes and resolving along the axis with the least penetration. This is fast, predictable, and sufficient for a tile-based platformer.

The `LevelLoader` uses a **plain text tile map format** — one character per tile, with a small header for metadata. This was chosen because it is human-readable, trivially diff-able in source control, and requires zero parsing dependencies. The loader is fully decoupled from the physics engine; it returns a `LevelData` struct, and the caller decides whether to build colliders.

`Player` accepts a plain `PlayerInput` struct rather than reading from a keyboard directly. This decouples the entity from any specific input library, making it straightforward to drive from a test harness or a replay system.

---

## Tradeoffs Considered

**AABB vs SAT/GJK**: Separating Axis Theorem would handle rotated or convex polygon shapes, but adds substantial complexity. Since all game tiles are axis-aligned rectangles, AABB is the right choice — simpler, faster, and easier to reason about in tests.

**Broad-phase O(n²) vs spatial hashing**: The current collision loop is O(n²) over all body pairs. For a level with hundreds of tiles plus a few entities, this is perfectly fast. A spatial hash or quadtree would be needed at ~500+ dynamic bodies, which is outside this project's scope.

**Headless simulation vs tightly coupled renderer**: The engine deliberately has no rendering dependency. It simulates a `PhysicsBody` moving through a level and exposes all state as plain data. A renderer (MonoGame, Raylib, a terminal ASCII view) sits on top. This also means the test harness can run the full simulation without a window.

**No ECS yet**: Entities are plain classes (`Player`) rather than an entity-component system. ECS would improve data locality and make the system more composable, but it's over-engineered for a single-player platformer at this stage. It is the natural next step (Milestone II).

---

## What I Would Change

1. **Spatial partitioning for collisions**: Replace the O(n²) loop with a simple grid-aligned spatial hash. At this tile size (32px) it maps naturally onto the level grid.

2. **One-way platform logic**: One-way platforms (`T` tile) are currently treated as solid from all directions. The correct behavior — pass through from below, land from above — requires comparing the body's previous-frame Y position to the platform top before resolving the collision.

3. **Sub-step tunnelling prevention**: Fast-moving objects (e.g., a bullet) can pass through thin walls in a single step. Adding a swept AABB (continuous collision detection) for high-velocity bodies would fix this.

4. **Configuration via environment variables**: The engine reads `GRAVITY`, `FIXED_TIMESTEP`, `PLAYER_SPEED`, and `PLAYER_JUMP_FORCE` from environment at startup. Currently this is documented but not fully wired in `Program.cs` — that plumbing should be completed.

5. **Animation data from files**: Clip definitions are currently hardcoded in `Player.cs`. They should be loaded from a JSON or CSV sprite-sheet definition so artists can adjust timings without recompiling.

---

## Security Considerations

- **Level file parsing**: The `LevelLoader` reads plain text files. It does not execute any embedded code, evaluate expressions, or deserialize binary data. Out-of-bounds tile indices are clamped. Malformed header lines (e.g., `tilesize=abc`) would throw a `FormatException` — in production this should be caught and surfaced as a user-friendly error.

- **No network surface**: The engine is entirely local. There is no server, no socket, no HTTP client. There is nothing to authenticate and no user data to protect.

- **No unsafe code**: The project uses only managed C#. There are no `unsafe` blocks, no pointer arithmetic, and no P/Invoke calls. Memory is fully managed by the CLR.

- **File path handling**: `LevelLoader.LoadFromFile` calls `File.Exists` and `File.ReadAllText` with the caller-supplied path. In a production game launcher this path should be validated against an allow-list of directories to prevent directory traversal if level paths ever come from user input or network sources.
