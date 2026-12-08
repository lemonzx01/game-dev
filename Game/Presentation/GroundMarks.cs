using System.Collections.Generic;
using FantasyWorld.Simulation;
using Godot;

namespace Game.Presentation;

/// <summary>One town as the ground marks see it: its centre, its houses and its farm plots (simulation read models).</summary>
public readonly record struct TownMarks(Vector2I Centre, IReadOnlyList<Vector2I> Houses, IReadOnlyList<Vector2I> Plots);

/// <summary>A fence piece on one cell edge: the edge midpoint, whether the sprite is mirrored (an edge running down-right)
/// and the world y it sorts at.</summary>
public readonly record struct FencePiece(Vector2 Mid, bool Mirrored, float SortY);

/// <summary>
/// Presentation-only marks on the ground (ISO), all derived from simulation read models and never fed back:
/// furrowed soil under every farm plot, a fence round each town's fields, a trampled yard round each town centre, a dirt
/// path from every house to its town centre and a road between neighbouring towns. Paths are a cheapest route over land
/// (never water) that prefers open grass and goes round fields and houses, so they branch naturally from one trunk.
/// The marks are baked into an RGBA8 mask with <see cref="Res"/> texels per cell (r path, g soil) that
/// Shaders/terrain.gdshader paints from.
/// </summary>
public sealed class GroundMarks
{
    public const int Res = 4;
    /// <summary>Plots sort this far after their top corner (MapRenderer), so a back fence fits between them and the cell
    /// behind.</summary>
    public const float PlotSortOffset = 0.01f;
    private const float HousePath = 0.22f, Road = 0.32f, Yard = 1.35f; // radii in cells

    public Image Mask { get; private set; } = Image.CreateEmpty(Res, Res, false, Image.Format.Rgba8);
    public List<List<Vector2I>> Routes { get; } = [];
    public HashSet<int> PathCells { get; } = [];
    public HashSet<int> FieldCells { get; } = [];
    public List<FencePiece> Fences { get; } = [];

    public void Build(MapView map, IReadOnlyList<TownMarks> towns)
    {
        int w = map.Width, h = map.Height;
        Routes.Clear(); PathCells.Clear(); FieldCells.Clear(); Fences.Clear();
        var path = new float[w * Res * h * Res];
        var soil = new byte[w * Res * h * Res];

        var blocked = new HashSet<int>();
        var fields = FieldCells;
        foreach (var town in towns)
        {
            foreach (var house in town.Houses) blocked.Add(house.Y * w + house.X);
            foreach (var plot in town.Plots) fields.Add(plot.Y * w + plot.X);
        }

        for (int t = 0; t < towns.Count; t++)
        {
            var town = towns[t];
            // A road to the nearest other town (each pair once).
            int nearest = NearestOf(towns, t);
            bool road = nearest >= 0 && (nearest > t || NearestOf(towns, nearest) != t);
            var targets = new HashSet<int>();
            foreach (var house in town.Houses) targets.Add(house.Y * w + house.X);
            if (road) targets.Add(towns[nearest].Centre.Y * w + towns[nearest].Centre.X);
            var parent = Search(map, town.Centre, blocked, fields, targets);
            int firstRoute = Routes.Count;
            foreach (var house in town.Houses) AddRoute(map, parent, town.Centre, house, path, HousePath);
            if (road) AddRoute(map, parent, town.Centre, towns[nearest].Centre, path, Road);
            Stamp(path, w, h, new Vector2(town.Centre.X + 0.5f, town.Centre.Y + 0.5f), Yard);

            // Gates: the first cell of every route out of the centre. Routes usually leave diagonally between two plots,
            // so the plot edges facing that cell stay open instead of closing the path off at a fence corner.
            var gates = new HashSet<int>();
            for (int r = firstRoute; r < Routes.Count; r++)
                if (Routes[r].Count > 1) gates.Add(Routes[r][1].Y * w + Routes[r][1].X);

            // Soil fills each plot cell exactly; fences go on every plot edge that does not face another plot, the town
            // centre, a house or a gate.
            foreach (var plot in town.Plots)
            {
                for (int sy = 0; sy < Res; sy++)
                    for (int sx = 0; sx < Res; sx++)
                        soil[(plot.Y * Res + sy) * w * Res + plot.X * Res + sx] = 255;
                foreach (var (dx, dy) in Sides)
                {
                    var n = new Vector2I(plot.X + dx, plot.Y + dy);
                    bool inside = n.X >= 0 && n.Y >= 0 && n.X < w && n.Y < h;
                    int ni = n.Y * w + n.X;
                    if (inside && (fields.Contains(ni) || blocked.Contains(ni) || gates.Contains(ni) || n == town.Centre)) continue;
                    Fences.Add(Fence(plot, dx, dy));
                }
            }
        }

        var bytes = new byte[path.Length * 4];
        for (int i = 0; i < path.Length; i++)
        {
            bytes[i * 4] = (byte)Mathf.RoundToInt(Mathf.Clamp(path[i], 0, 1) * 255);
            bytes[i * 4 + 1] = soil[i];
            bytes[i * 4 + 3] = 255;
        }
        Mask = Image.CreateFromData(w * Res, h * Res, false, Image.Format.Rgba8, bytes);
    }

    private static readonly (int Dx, int Dy)[] Sides = [(0, -1), (-1, 0), (1, 0), (0, 1)];

    // The edge of cell `c` towards (dx, dy). Edges along the y axis run down-left like the fence art; edges along the x axis
    // run down-right, so the art is mirrored. Back edges sort between whatever stands on the cell behind them (at its
    // centre, the plot's top corner) and the plot itself (MapRenderer sorts plots at that corner + PlotSortOffset), so the
    // crop hides the fence foot; front edges sort at their midpoint, after the plot and in front of the crop.
    private static FencePiece Fence(Vector2I c, int dx, int dy)
    {
        Vector2 a, b;
        if (dx != 0) { float x = dx < 0 ? c.X : c.X + 1; a = Iso.ToWorld(x, c.Y); b = Iso.ToWorld(x, c.Y + 1); }
        else { float y = dy < 0 ? c.Y : c.Y + 1; a = Iso.ToWorld(c.X, y); b = Iso.ToWorld(c.X + 1, y); }
        var mid = (a + b) / 2;
        bool back = dx < 0 || dy < 0;
        return new FencePiece(mid, dy != 0, back ? Iso.ToWorld(c.X, c.Y).Y + PlotSortOffset / 2 : mid.Y);
    }

    private static int Dist2(Vector2I a, Vector2I b) => (a - b).LengthSquared();

    private static int NearestOf(IReadOnlyList<TownMarks> towns, int t)
    {
        int best = -1;
        for (int o = 0; o < towns.Count; o++)
            if (o != t && (best < 0 || Dist2(towns[o].Centre, towns[t].Centre) < Dist2(towns[best].Centre, towns[t].Centre))) best = o;
        return best;
    }

    private static float Cost(Terrain t) => t switch
    {
        Terrain.Grass => 1f,
        Terrain.Forest => 2.5f,
        Terrain.Snow => 4f,
        Terrain.Mountain => 5f,
        _ => -1f, // water: impassable
    };

    private static readonly (int Dx, int Dy, float Len)[] Steps =
        [(1, 0, 1f), (-1, 0, 1f), (0, 1, 1f), (0, -1, 1f), (1, 1, 1.4142f), (1, -1, 1.4142f), (-1, 1, 1.4142f), (-1, -1, 1.4142f)];

    // Dijkstra from a town centre over land: returns each cell's parent on its cheapest route (-1: unreachable).
    // Houses are walls (a route may only end on one), fields are costly to cross, diagonals never cut a water corner.
    // It stops once every target is settled (a settled cell's parent is final), so routes are the same as a full search.
    private static int[] Search(MapView map, Vector2I from, HashSet<int> blocked, HashSet<int> fields, HashSet<int> targets)
    {
        int w = map.Width, h = map.Height;
        var dist = new float[w * h];
        var parent = new int[w * h];
        System.Array.Fill(dist, float.MaxValue);
        System.Array.Fill(parent, -1);
        int start = from.Y * w + from.X;
        dist[start] = 0;
        var open = new PriorityQueue<int, float>();
        open.Enqueue(start, 0);
        while (open.TryDequeue(out int i, out float d))
        {
            if (d > dist[i]) continue;
            if (targets.Remove(i) && targets.Count == 0) break;
            if (i != start && blocked.Contains(i)) continue; // reached a house: do not walk through it
            int x = i % w, y = i / w;
            foreach (var (dx, dy, len) in Steps)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                float cost = Cost(map.At(nx, ny));
                if (cost < 0) continue;
                if (dx != 0 && dy != 0 && (Cost(map.At(nx, y)) < 0 || Cost(map.At(x, ny)) < 0)) continue;
                int ni = ny * w + nx;
                if (fields.Contains(ni)) cost += 12f;
                float nd = d + cost * len;
                if (nd < dist[ni]) { dist[ni] = nd; parent[ni] = i; open.Enqueue(ni, nd); }
            }
        }
        return parent;
    }

    private void AddRoute(MapView map, int[] parent, Vector2I from, Vector2I to, float[] path, float radius)
    {
        int w = map.Width, start = from.Y * w + from.X, i = to.Y * w + to.X;
        if (i == start || (parent[i] < 0)) return;
        var cells = new List<Vector2I>();
        for (; i >= 0; i = i == start ? -1 : parent[i]) cells.Add(new Vector2I(i % w, i / w));
        cells.Reverse();
        Routes.Add(cells);
        foreach (var c in cells) PathCells.Add(c.Y * w + c.X);

        // Chaikin smoothing twice turns the cell staircase into a gentle curve; then stamp along it.
        var pts = new List<Vector2>(cells.Count);
        foreach (var c in cells) pts.Add(new Vector2(c.X + 0.5f, c.Y + 0.5f));
        for (int round = 0; round < 2 && pts.Count > 2; round++)
        {
            var next = new List<Vector2>(pts.Count * 2) { pts[0] };
            for (int k = 0; k + 1 < pts.Count; k++)
            {
                next.Add(pts[k].Lerp(pts[k + 1], 0.25f));
                next.Add(pts[k].Lerp(pts[k + 1], 0.75f));
            }
            next.Add(pts[^1]);
            pts = next;
        }
        for (int k = 0; k + 1 < pts.Count; k++)
        {
            float len = pts[k].DistanceTo(pts[k + 1]);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.1f));
            for (int s = 0; s <= n; s++) Stamp(path, map.Width, map.Height, pts[k].Lerp(pts[k + 1], s / (float)n), radius);
        }
    }

    // Raises the mask to a soft disc (1 at the centre, 0 at `radius` cells).
    private static void Stamp(float[] path, int w, int h, Vector2 at, float radius)
    {
        int W = w * Res, H = h * Res;
        int x0 = Mathf.Max(0, (int)((at.X - radius) * Res)), x1 = Mathf.Min(W - 1, (int)((at.X + radius) * Res));
        int y0 = Mathf.Max(0, (int)((at.Y - radius) * Res)), y1 = Mathf.Min(H - 1, (int)((at.Y + radius) * Res));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = new Vector2((x + 0.5f) / Res, (y + 0.5f) / Res).DistanceTo(at);
                float v = 1f - d / radius;
                int i = y * W + x;
                if (v > path[i]) path[i] = v;
            }
    }
}
