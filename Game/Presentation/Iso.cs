using Godot;

namespace Game.Presentation;

/// <summary>
/// The one isometric projection every presentation node uses (ADR A018). A map cell is a 64 x 32 px diamond in world
/// pixels, about 6 m across, so 1 m is about 10.7 px. The art is finer than that: see <see cref="ArtPixel"/>. Cell space has +x
/// running down-right on screen and +y down-left; cell (x, y) covers [x, x+1) x [y, y+1).
/// </summary>
public static class Iso
{
    public const float TileW = 64f, TileH = 32f;

    /// <summary>World pixels per art pixel. The art is cut at true size, 34 art px per metre: a person is 58 tall and a cell
    /// is 204 x 102 (tools/art/import_iso_art.py).</summary>
    public const float ArtPixel = TileW / 204f;

    /// <summary>The camera zoom at which one art pixel fills one screen pixel (3.19). The art is also crisp at half and at
    /// twice this; the wheel's steps land on all three.</summary>
    public const float FullZoom = 1 / ArtPixel;
    public const float TownZoom = FullZoom / 1.41421356f;

    /// <summary>World pixel of a point in cell space.</summary>
    public static Vector2 ToWorld(float cx, float cy) => new((cx - cy) * TileW / 2, (cx + cy) * TileH / 2);

    public static Vector2 ToWorld(Vector2 cell) => ToWorld(cell.X, cell.Y);

    /// <summary>Where something standing on a cell has its feet: the cell's centre.</summary>
    public static Vector2 Feet(float x, float y) => ToWorld(x + 0.5f, y + 0.5f);

    /// <summary>Cell-space point under a world pixel (inverse of <see cref="ToWorld(float, float)"/>).</summary>
    public static Vector2 ToCell(Vector2 world) => new(world.X / TileW + world.Y / TileH, world.Y / TileH - world.X / TileW);

    /// <summary>The cell containing a world pixel (may lie outside the map).</summary>
    public static Vector2I CellAt(Vector2 world)
    {
        var c = ToCell(world);
        return new Vector2I(Mathf.FloorToInt(c.X), Mathf.FloorToInt(c.Y));
    }

    /// <summary>A step in cell space as seen on screen: its sign gives facing (front when it goes down, mirrored when
    /// it goes left).</summary>
    public static Vector2 ScreenStep(float dx, float dy) => ToWorld(dx, dy);
}
