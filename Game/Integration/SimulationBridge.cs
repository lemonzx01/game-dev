using System.Collections.Immutable;
using FantasyWorld.Simulation;
using Godot;

namespace Game.Integration;

// Owns the only access point to ISimulation on Godot's main thread (the
// owner thread per ARCHITECTURE.md §3/§8). Advances on a fixed simulation
// tick independent of render frame rate, exposes at most one WorldSnapshot
// per rendered frame, and drains WorldEvent via an exclusive cursor instead
// of reading events off the snapshot (N3; ARCHITECTURE.md §3 "Events and
// recovery"). Camera/UI code must read from here, never the reverse.
public partial class SimulationBridge : Node
{
    [Export] public double TicksPerSecond = 10.0;
    [Export] public int MaxTicksPerFrame = 10;
    [Export] public int EventPageLimit = 256;
    [Export] public int MaxEventPagesPerFrame = 8;

    private ISimulation simulation = null!;
    private double accumulator;
    private long eventCursor;

    public WorldSnapshot Snapshot { get; private set; } = null!;
    public ImmutableArray<WorldEvent> EventsThisFrame { get; private set; } = ImmutableArray<WorldEvent>.Empty;
    public long EventCursor => eventCursor;
    public int TicksRanThisFrame { get; private set; }
    public double BacklogSeconds => accumulator;
    public (long From, long Through)? LastGap { get; private set; }

    public override void _Ready()
    {
        // Placeholder bootstrap world: T003 has not yet defined real world
        // creation, so this starts an empty T002 foundation world. The same
        // ISimulation calls below carry over unchanged once T003 lands.
        simulation = new SimulationWorld(new WorldId(1), seed: 1);
        Snapshot = simulation.ReadSnapshot();
    }

    public override void _Process(double delta)
    {
        double secondsPerTick = 1.0 / TicksPerSecond;
        accumulator += delta;
        int ranTicks = 0;
        while (accumulator >= secondsPerTick && ranTicks < MaxTicksPerFrame)
        {
            simulation.Step();
            accumulator -= secondsPerTick;
            ranTicks++;
        }
        TicksRanThisFrame = ranTicks;
        if (ranTicks > 0)
            Snapshot = simulation.ReadSnapshot();

        DrainEvents();
    }

    private void DrainEvents()
    {
        var drained = ImmutableArray.CreateBuilder<WorldEvent>();
        LastGap = null;
        for (int page = 0; page < MaxEventPagesPerFrame; page++)
        {
            EventPage result = simulation.ReadEvents(eventCursor, EventPageLimit);
            if (result.Status == PageStatus.InvalidRequest)
                break;
            if (result.Status == PageStatus.Gap)
            {
                LastGap = (result.MissingFrom!.Value, result.MissingThrough!.Value);
                eventCursor = result.NextCursor;
                continue;
            }
            drained.AddRange(result.Records);
            bool advanced = result.NextCursor != eventCursor;
            eventCursor = result.NextCursor;
            if (!advanced)
                break;
        }
        EventsThisFrame = drained.ToImmutable();
    }
}
