using System.Collections.Generic;
using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// Plays pixel-art effects (pixelfx sprite sheets, Assets/Effects, MIT) for real simulation events drained this frame:
// Firebolt (a fireball flying caster → target, then an impact), a guard's shot (an arrow or a crossbow bolt flying the same
// way), Heal (a green ring on the healed) and melee hits (claw
// marks when a wolf bites, a scorching hit when the dragon attacks, a blunt hit otherwise). Only things that physically
// happen in the world get an effect; the sheets have their faint glow trimmed (tools/art/trim_fx_glow.py) so they sit
// on the daylight map. Presentation only: it reads events and never changes the world. Lives in its own
// CanvasLayer following the camera so the night tint does not dim the glow.
public partial class EffectsLayer : Node2D
{
    [Export] public NodePath BridgePath = "../../SimulationBridge";
    [Export] public NodePath MapPath = "../../MapRenderer";
    [Export] public int MaxActive = 96; // fast-forwarded fights skip extra effects instead of piling up

    // Frame metadata from each sheet's JSON (meta.pixelfx: fps, frames, frameSize, pivot, columns), pixelfx 5294518.
    private sealed record Sheet(string Name, Texture2D Texture, int Frames, int Columns, Vector2 Size, Vector2 Pivot, float Fps, bool Loop);

    private sealed class Fx
    {
        public required Sheet Sheet;
        public Vector2 Pos, From, To;
        public float Age, Scale = 1f, Flight; // Flight > 0: a projectile travelling From → To in that many seconds
        public Color Tint = Colors.White;
        public float Length;                  // an arrow or bolt this many world px long, instead of a sheet
        public long Target;                   // whom a projectile follows while it is in the air (0: it flies to a place)
        public Vector2 Above;                 // from the target's feet to where it is hit
    }

    private SimulationBridge bridge = null!;
    private MapRenderer? map;
    private Sheet fireball = null!, hit = null!, heal = null!, claw = null!;
    private static readonly Sheet Arrow = new("arrow", null!, 1, 1, Vector2.Zero, Vector2.Zero, 1f, true); // drawn as a line
    private static readonly Color Scorch = new(1f, 0.72f, 0.45f); // fire-tinted impact: a landed Firebolt, a dragon's attack
    private readonly List<Fx> active = [];
    // Firebolts and shots whose matching Attacked record may arrive in a later drain (FIX-R2 #10): one use each, bounded,
    // expired by simulation tick and cleared when the world is replaced (#11).
    private readonly List<(long Tick, long Actor, long Target)> pendingBolts = [];
    private const int MaxPendingBolts = 64, BoltTicksToLive = 2;
    private int generation = -1;

    public int ActiveCount => active.Count;

    /// <summary>Names of the sheets currently playing (diagnostics and acceptance).</summary>
    public IEnumerable<string> Active { get { foreach (var fx in active) yield return fx.Sheet.Name; } }

    /// <summary>Whom each arrow, bolt and fireball in the air flies to, and the place on the ground it is aimed at (acceptance).</summary>
    public IEnumerable<(long Target, Vector2 Ground)> InFlight { get { foreach (var fx in active) if (fx.Target != 0) yield return (fx.Target, fx.To - fx.Above); } }

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        map = GetNodeOrNull<MapRenderer>(MapPath);
        TextureFilter = TextureFilterEnum.Nearest;
        fireball = Load("fireball", 36, 4, 136, 56, 112, 28, true);
        hit = Load("blunt-hit", 28, 5, 128, 88, 64, 72, false);
        heal = Load("heal-aoe", 88, 7, 256, 136, 128, 104, false);
        claw = Load("claw-swipe", 28, 5, 128, 96, 36, 84, false);
    }

    /// <summary>Sheets whose texture failed to load (acceptance).</summary>
    public int MissingSheets { get; private set; }

    private Sheet Load(string name, int frames, int columns, int w, int h, int px, int py, bool loop)
    {
        var texture = GD.Load<Texture2D>($"res://Assets/Effects/{name}.png");
        if (texture == null) MissingSheets++;
        return new(name, texture!, frames, columns, new Vector2(w, h), new Vector2(px, py), 30f, loop);
    }

    private static Vector2 Feet(int x, int y) => Iso.Feet(x, y);

    // Where somebody is drawn, which is up to a step away from the cell the simulation has it on; the cell when that is far off.
    private Vector2 Standing(long id, Vector2 cell) => map?.DrawnFeet(id) is { } feet && feet.DistanceTo(cell) < 2 * Iso.TileW ? feet : cell;

    private bool HasRoom => active.Count < MaxActive;

    private void Spawn(Fx fx)
    {
        if (HasRoom) active.Add(fx);
    }

    /// <summary>Drops every effect and correlation (world replaced by load or a new game).</summary>
    public void Reset()
    {
        active.Clear();
        pendingBolts.Clear();
    }

    public override void _Process(double delta)
    {
        if (generation != bridge.WorldGeneration)
        {
            generation = bridge.WorldGeneration;
            Reset(); // effects from an abandoned timeline must not land on the loaded world (FIX-R2 #11)
        }
        Handle(bridge.EventsThisFrame);
        Advance((float)delta);
        QueueRedraw();
    }

    /// <summary>Starts effects for a batch of drained events.</summary>
    public void Handle(IEnumerable<WorldEvent> events)
    {
        // What flies first, so the impact it causes is drawn when it lands rather than at once. The suppression
        // entry is kept even when there is no room to draw the fireball, so the matching hit is never drawn early.
        long latest = long.MinValue;
        foreach (var e in events)
        {
            latest = System.Math.Max(latest, e.Tick);
            if (e.Kind == EventKinds.Shot) { Loose(e); continue; }
            if (e.Kind != EventKinds.SpellCast) continue;
            if (e.Reason == (int)Spell.Firebolt)
            {
                ExpectHit(e);
                if (!HasRoom) continue; // no allocation or caster lookup for an effect that would be dropped (FIX-R2 #12)
                var to = Standing(e.Target, Feet(e.X, e.Y)) - new Vector2(0, 10);
                var from = bridge.Details(e.Actor) is { } c ? Standing(e.Actor, Feet(c.X, c.Y)) - new Vector2(0, 12) : to;
                float flight = Mathf.Clamp(from.DistanceTo(to) / 160f, 0.12f, 0.5f);
                Spawn(new Fx { Sheet = fireball, Pos = from, From = from, To = to, Flight = flight, Scale = 0.6f, Target = e.Target, Above = new Vector2(0, -10) });
            }
            else if (e.Reason == (int)Spell.Heal && HasRoom)
                Spawn(new Fx { Sheet = heal, Pos = Standing(e.Target, Feet(e.X, e.Y)), Scale = 0.6f });
        }
        foreach (var e in events)
        {
            if (e.Kind == EventKinds.Attacked)
            {
                int bolt = pendingBolts.IndexOf((e.Tick, e.Actor, e.Target));
                if (bolt >= 0) pendingBolts.RemoveAt(bolt); // the fireball's landing draws this impact
                else if (HasRoom) Melee(e);
            }
        }
        if (latest != long.MinValue) pendingBolts.RemoveAll(b => b.Tick < latest - BoltTicksToLive);
    }

    public int PendingBoltCount => pendingBolts.Count;

    private void ExpectHit(WorldEvent e)
    {
        if (pendingBolts.Count == MaxPendingBolts) pendingBolts.RemoveAt(0);
        pendingBolts.Add((e.Tick, e.Actor, e.Target));
    }

    // An arrow is about 0.8 m long, a crossbow bolt half that. Every shot hits (RG), and Attacked reports it on the same tick.
    private void Loose(WorldEvent e)
    {
        ExpectHit(e);
        if (!HasRoom || bridge.Details(e.Actor) is not { } shooter) return;
        var from = Standing(e.Actor, Feet(shooter.X, shooter.Y)) - new Vector2(0, 13);
        var to = Standing(e.Target, Feet(e.X, e.Y)) - new Vector2(0, 7);
        float flight = Mathf.Clamp(from.DistanceTo(to) / 480f, 0.08f, 0.8f); // 45 m/s
        Spawn(new Fx { Sheet = Arrow, Pos = from, From = from, To = to, Flight = flight, Length = e.Reason == (int)Weapon.Crossbow ? 4.5f : 8.5f, Target = e.Target, Above = new Vector2(0, -7) });
    }

    // A wolf rakes its prey with claws; the dragon's attack scorches (its own attack frame draws the flame); any other
    // attacker lands a blunt blow.
    private void Melee(WorldEvent e)
    {
        var target = Standing(e.Target, Feet(e.X, e.Y));
        int species = bridge.Details(e.Actor)?.SpeciesKey ?? 0;
        if (species == SpeciesCatalog.Wolf)
            Spawn(new Fx { Sheet = claw, Pos = target + new Vector2(-4, 0), Scale = 0.3f });
        else if (species == SpeciesCatalog.Dragon)
            Spawn(new Fx { Sheet = hit, Pos = target, Scale = 0.55f, Tint = Scorch });
        else
            Spawn(new Fx { Sheet = hit, Pos = target, Scale = 0.45f });
    }

    /// <summary>Ages effects by real time: projectiles fly and land, one-shots end after their last frame.</summary>
    public void Advance(float dt)
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var fx = active[i];
            fx.Age += dt;
            if (fx.Flight > 0)
            {
                if (fx.Target != 0) fx.To = Standing(fx.Target, fx.To - fx.Above) + fx.Above;
                fx.Pos = fx.From.Lerp(fx.To, Mathf.Min(1f, fx.Age / fx.Flight));
                if (fx.Age >= fx.Flight)
                {
                    active.RemoveAt(i);
                    Spawn(fx.Length > 0
                        ? new Fx { Sheet = hit, Pos = fx.To + new Vector2(0, 7), Scale = 0.3f }
                        : new Fx { Sheet = hit, Pos = fx.To + new Vector2(0, 10), Scale = 0.5f, Tint = Scorch });
                }
            }
            else if (!fx.Sheet.Loop && (int)(fx.Age * fx.Sheet.Fps) >= fx.Sheet.Frames)
                active.RemoveAt(i);
        }
    }

    public override void _Draw()
    {
        foreach (var fx in active)
        {
            var s = fx.Sheet;
            if (fx.Length > 0)
            {
                var ahead = (fx.To - fx.From).Normalized();
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                var tail = fx.Pos - ahead * fx.Length;
                DrawLine(tail, fx.Pos, ShaftColor, 2 * Iso.ArtPixel);
                DrawLine(tail, tail + ahead * 1.6f, FletchColor, 3 * Iso.ArtPixel);
                DrawLine(fx.Pos - ahead, fx.Pos, HeadColor, 3 * Iso.ArtPixel);
                continue;
            }
            int frame = (int)(fx.Age * s.Fps) % s.Frames;
            var src = new Rect2(frame % s.Columns * s.Size.X, frame / s.Columns * s.Size.Y, s.Size.X, s.Size.Y);
            float angle = fx.Flight > 0 ? (fx.To - fx.From).Angle() : 0f; // the fireball sheet faces right
            DrawSetTransform(fx.Pos, angle, Vector2.One * fx.Scale);
            DrawTextureRectRegion(s.Texture, new Rect2(-s.Pivot, s.Size), src, fx.Tint);
        }
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static readonly Color ShaftColor = new("5a3f28"), FletchColor = new("d8d2c4"), HeadColor = new("a9b0b8");
}
