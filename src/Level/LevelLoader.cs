using Platformer2D.Physics;

namespace Platformer2D.Level;

/// <summary>
/// Loads levels from plain-text tile maps.
///
/// Format:
///   Line 1:  name=My Level
///   Line 2:  tilesize=32
///   Line 3+: grid rows, one char per tile
///
/// Tile characters:
///   '.' = Empty
///   '#' = Solid
///   'T' = OneWay platform
///   'X' = Spike (hazard)
///   'P' = Player spawn
///   'E' = Exit
/// </summary>
public class LevelLoader
{
    private static readonly Dictionary<char, TileType> CharMap = new()
    {
        ['.'] = TileType.Empty,
        ['#'] = TileType.Solid,
        ['T'] = TileType.OneWay,
        ['X'] = TileType.Spike,
        ['P'] = TileType.Spawn,
        ['E'] = TileType.Exit,
    };

    /// <summary>Load a level from a file path.</summary>
    public LevelData LoadFromFile(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Level file not found: {path}");

        return LoadFromString(File.ReadAllText(path));
    }

    /// <summary>
    /// Load a level from raw text content.
    /// Public so the test harness can call it directly with inline strings.
    /// </summary>
    public LevelData LoadFromString(string content)
    {
        var lines = content
            .Split('\n')
            .Select(l => l.TrimEnd('\r'))
            .Where(l => l.Length > 0)
            .ToList();

        var level = new LevelData();
        var gridLines = new List<string>();

        foreach (var line in lines)
        {
            if (line.StartsWith("name="))
                level.Name = line[5..];
            else if (line.StartsWith("tilesize="))
                level.TileSize = int.Parse(line[9..]);
            else
                gridLines.Add(line);
        }

        if (gridLines.Count == 0)
            throw new InvalidDataException("Level has no tile grid.");

        level.Height = gridLines.Count;
        level.Width  = gridLines.Max(l => l.Length);
        level.Tiles  = new TileType[level.Height, level.Width];

        for (int row = 0; row < level.Height; row++)
        {
            var rowStr = gridLines[row];
            for (int col = 0; col < level.Width; col++)
            {
                char c = col < rowStr.Length ? rowStr[col] : '.';

                if (!CharMap.TryGetValue(c, out var tile))
                    tile = TileType.Empty;

                level.Tiles[row, col] = tile;

                float wx = col * level.TileSize;
                float wy = row * level.TileSize;

                if (tile == TileType.Spawn)
                    level.SpawnPoint = new Vector2(wx, wy);
                else if (tile == TileType.Exit)
                    level.ExitPoint = new Vector2(wx, wy);
            }
        }

        return level;
    }

    /// <summary>
    /// Convert a loaded level into static physics bodies.
    /// Returns the list so the engine can add them.
    /// </summary>
    public List<Physics.PhysicsBody> BuildColliders(LevelData level, Physics.PhysicsEngine engine)
    {
        var bodies = new List<Physics.PhysicsBody>();
        int ts = level.TileSize;

        for (int row = 0; row < level.Height; row++)
        {
            for (int col = 0; col < level.Width; col++)
            {
                var tile = level.GetTile(col, row);
                if (tile == TileType.Solid || tile == TileType.OneWay || tile == TileType.Spike)
                {
                    var body = engine.CreateBody(col * ts, row * ts, ts, ts, isStatic: true);
                    body.Tag      = tile.ToString();
                    body.UserData = tile;
                    bodies.Add(body);
                }
            }
        }

        return bodies;
    }
}
