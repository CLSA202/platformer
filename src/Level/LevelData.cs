namespace Platformer2D.Level;

public enum TileType
{
    Empty   = 0,
    Solid   = 1,
    OneWay  = 2,   // can jump through from below
    Spike   = 3,
    Spawn   = 4,
    Exit    = 5,
}

public class LevelData
{
    public string   Name      { get; set; } = "Unnamed Level";
    public int      Width     { get; set; }
    public int      Height    { get; set; }
    public int      TileSize  { get; set; } = 32;
    public TileType[,] Tiles  { get; set; } = new TileType[0, 0];

    /// <summary>Player spawn position in world pixels.</summary>
    public Physics.Vector2 SpawnPoint { get; set; }

    /// <summary>Exit position in world pixels.</summary>
    public Physics.Vector2 ExitPoint  { get; set; }

    public TileType GetTile(int col, int row)
    {
        if (col < 0 || col >= Width || row < 0 || row >= Height)
            return TileType.Solid;   // treat out-of-bounds as solid
        return Tiles[row, col];
    }
}
