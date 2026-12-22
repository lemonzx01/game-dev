using System;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Game.Presentation;
using Godot;

namespace Game.Tests;

// T020 / P5 acceptance: spawn the dragon with the God tools, take it over with P, walk, attack, rest, leave with X;
// then play a ranged guard in the opening world and shoot with V (shot, feed, reload, refusals, non-ranged body).
//   godot --headless --path Game res://Tests/PossessionAcceptance.tscn
public partial class PossessionAcceptance : Node
{
    public override void _Ready() => CallDeferred(MethodName.Run);

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private void Run()
    {
        try
        {
            var root = GD.Load<PackedScene>("res://Presentation/Main.tscn").Instantiate();
            root.GetNode<SimulationBridge>("SimulationBridge").StarterAnimals = 0;
            AddChild(root);
            var bridge = root.GetNode<SimulationBridge>("SimulationBridge");
            var god = root.GetNode<GodTools>("GodTools");
            var feed = root.GetNode<EventFeed>("UI/Feed");
            var observer = root.GetNode<ObserverController>("Observer");
            var player = root.GetNode<PossessionController>("Possession");
            var label = root.GetNode<Label>("UI/PlayerLabel");
            void Frame(double dt) { bridge._Process(dt); feed._Process(dt); observer._Process(dt); player._Process(dt); }
            void Press(Key k) => player._UnhandledInput(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });
            EntityRow Row(long id) => bridge.Snapshot.Chunks.SelectMany(c => c).Single(r => r.Id.Value == id);
            Frame(0.1);

            var map = bridge.Map;
            bool Open(int c) => map.Cells[c] == Terrain.Grass && map.Cells[c + 1] == Terrain.Grass && map.Cells[c + 2] == Terrain.Grass;
            int cell = Enumerable.Range(map.Width * 2, map.Cells.Length - map.Width * 4).First(Open);
            int x = cell % map.Width, y = cell / map.Width;
            god.Toggle();
            god.Select(GodTools.Tool.Spawn);
            while (god.CurrentSpecies != SpeciesCatalog.Dragon) god.CycleOption();
            god.ApplyAt(x, y);
            Frame(0.1);
            long dragon = bridge.Snapshot.Chunks.SelectMany(c => c).Single(r => r.VisualKey == SpeciesCatalog.Dragon).Id.Value;

            Press(Key.P);
            Check(feed.Lines.Any(l => l.Contains("คลิกคนหรือสัตว์ก่อน")), "P without a selection explains itself");
            observer.Select(dragon);
            Press(Key.P);
            Frame(0.1);
            Frame(0.1);
            Check(bridge.PossessedId == dragon && label.Visible && label.Text.Contains("คุณคือมังกร"), "playing the dragon");
            Check(god.Locked && !god.Enabled && observer.Following && observer.SelectedId == dragon, "God tools off, camera follows");
            god.Toggle();
            Check(!god.Enabled, "G does nothing while playing");

            int startX = Row(dragon).X;
            player.Walk(1, 0);
            player.Walk(1, 0); // only one may wait
            Frame(0.1);
            Check(Row(dragon).X == startX + 1, "one step");

            // A sheep right beside the dragon, placed by a God command from the bridge.
            var here = Row(dragon);
            bridge.SpawnAt(here.X + 1, here.Y, SpeciesCatalog.Sheep);
            Frame(0.1);
            Press(Key.R);
            Frame(0.1);
            Check(feed.Lines.Any(l => l.Contains("มังกรโจมตี")), "the dragon attacks what is beside it");
            Press(Key.Z);
            Frame(0.1);
            Press(Key.T);
            Check(feed.Lines.Any(l => l.Contains("ยิงลูกไฟ: ไม่มีเป้าหมาย")), "a dragon has no spells");
            Check(!label.Text.Contains("V ยิง"), "shoot key hidden for a body without a bow");
            Press(Key.V);
            Check(feed.Lines.Last().Contains("ไม่มีธนูหรือหน้าไม้"), "a dragon has no bow or crossbow");

            Press(Key.X);
            Frame(0.1);
            Check(bridge.PossessedId == 0 && !label.Visible && !god.Locked, "left");
            for (int i = 0; i < 20; i++) Frame(1.0);
            Check(bridge.Details(dragon)!.LifeState == LifeStates.Alive, "the same dragon lives on");

            Check(!feed.Lines.Any(l => l.Contains("Move") || l.Contains("Interact")), "walking does not flood the feed");
            long passTick = bridge.Snapshot.Tick;
            RemoveChild(root);
            root.QueueFree();

            CheckRangedGuard();

            GD.Print($"POSSESSION_ACCEPTANCE_PASS tick={passTick}");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private void CheckRangedGuard()
    {
        var scene = GD.Load<PackedScene>("res://Presentation/Main.tscn");

        // Real opening world: try seeds until one starts with a living guard carrying a bow or crossbow.
        Node? opening = null;
        SimulationBridge bridge = null!;
        long guard = 0;
        for (ulong seed = 1; seed <= 20 && guard == 0; seed++)
        {
            var candidate = scene.Instantiate();
            var b = candidate.GetNode<SimulationBridge>("SimulationBridge");
            b.Seed = seed;
            AddChild(candidate);
            b._Process(0.1);
            guard = b.Snapshot.Chunks.SelectMany(c => c)
                .Where(r => r.LifeState == LifeStates.Alive)
                .Select(r => r.Id.Value)
                .FirstOrDefault(id => b.Details(id)?.Weapon is Weapon.Bow or Weapon.Crossbow);
            if (guard != 0) { opening = candidate; bridge = b; }
            else { RemoveChild(candidate); candidate.QueueFree(); }
        }
        Check(opening is not null && guard != 0, "an opening world has a ranged guard");

        var feed = opening!.GetNode<EventFeed>("UI/Feed");
        var observer = opening.GetNode<ObserverController>("Observer");
        var player = opening.GetNode<PossessionController>("Possession");
        var label = opening.GetNode<Label>("UI/PlayerLabel");
        void Frame(double dt) { bridge._Process(dt); feed._Process(dt); observer._Process(dt); player._Process(dt); }
        void Press(Key k) => player._UnhandledInput(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });

        var weapon = bridge.Details(guard)!.Weapon;
        string action = weapon == Weapon.Crossbow ? "ยิงหน้าไม้" : "ยิงธนู";
        observer.Select(guard);
        Press(Key.P);
        Frame(0.1);
        Frame(0.1);
        Check(bridge.PossessedId == guard && label.Visible && label.Text.Contains($"V {action}"),
            $"ranged guard label shows V {action}: {label.Text}");

        // Place a tough enemy at range (Manhattan >= 2, Chebyshev <= 5) so it survives the first shot for the reload check.
        var me = bridge.Details(guard)!;
        var map = bridge.Map;
        var spot = (from dx in Enumerable.Range(-4, 9)
                    from dy in Enumerable.Range(-4, 9)
                    let md = Math.Abs(dx) + Math.Abs(dy)
                    let cd = Math.Max(Math.Abs(dx), Math.Abs(dy))
                    let x = me.X + dx
                    let y = me.Y + dy
                    where md >= 2 && cd <= 4 && x >= 0 && y >= 0 && x < map.Width && y < map.Height
                          && map.At(x, y) is not (Terrain.Water or Terrain.Mountain)
                    orderby md, cd
                    select (x, y)).First();
        bridge.SpawnAt(spot.x, spot.y, SpeciesCatalog.Dragon);
        Frame(0.1);
        long foe = bridge.PlayerTarget(PlayerVerb.Shoot);
        Check(foe != 0, "enemy is in shot range");
        long hpBefore = bridge.Details(foe)!.Health;
        string shotLine = $"{Names.Of(bridge, guard)}{action}ใส่{Names.Of(bridge, foe)}";
        string meleeLine = $"{Names.Of(bridge, guard)}โจมตี{Names.Of(bridge, foe)}";

        // First shot: happens, target loses health, feed names who shot whom once (no extra Attacked line).
        Press(Key.V);
        Frame(0.1);
        Check(bridge.EventsThisFrame.Any(e => e.Kind == EventKinds.Shot && e.Actor == guard && e.Target == foe),
            "V fires a real Shot event");
        Check(bridge.Details(foe)!.Health < hpBefore, "shot reduced target health");
        Check(feed.Lines.Any(l => l.Contains(shotLine)), $"feed names the shot ({shotLine})");
        Check(!feed.Lines.Any(l => l.Contains(meleeLine)), "one shot does not also emit an Attacked line");

        // Second press immediately: still loading.
        if (bridge.PlayerTarget(PlayerVerb.Shoot) == 0)
        {
            bridge.SpawnAt(spot.x, spot.y, SpeciesCatalog.Dragon);
            Frame(0.1);
        }
        Press(Key.V);
        Frame(0.1);
        Check(!bridge.EventsThisFrame.Any(e => e.Kind == EventKinds.Shot && e.Actor == guard), "cannot shoot while reloading");
        Check(feed.Lines.Last().Contains($"{action}: กำลังขึ้นสาย"), $"reload refusal is clear Thai ({feed.Lines.Last()})");

        // Both bow and crossbow lines format clearly in Thai.
        Check(feed.Format(new WorldEvent(0, bridge.Snapshot.Tick, EventKinds.Shot, 0, guard, foe, spot.x, spot.y, (int)Weapon.Bow, 3))!
            .Contains($"{Names.Of(bridge, guard)}ยิงธนูใส่{Names.Of(bridge, foe)}"), "bow feed format");
        Check(feed.Format(new WorldEvent(0, bridge.Snapshot.Tick, EventKinds.Shot, 0, guard, foe, spot.x, spot.y, (int)Weapon.Crossbow, 3))!
            .Contains($"{Names.Of(bridge, guard)}ยิงหน้าไม้ใส่{Names.Of(bridge, foe)}"), "crossbow feed format");

        // Non-ranged townsperson: V is hidden from the help line and refused clearly even with foes nearby.
        long nonShooter = bridge.Snapshot.Chunks.SelectMany(c => c)
            .Where(r => r.LifeState == LifeStates.Alive && Names.IsPerson(r.VisualKey))
            .Select(r => r.Id.Value)
            .First(id => bridge.Details(id)?.Weapon is not (Weapon.Bow or Weapon.Crossbow));
        Press(Key.X);
        Frame(0.1);
        observer.Select(nonShooter);
        Press(Key.P);
        Frame(0.1);
        Frame(0.1);
        Check(!label.Text.Contains("V ยิง"), "shoot key hidden for a non-ranged townsperson");
        Press(Key.V);
        Check(feed.Lines.Last().Contains("ไม่มีธนูหรือหน้าไม้"), $"non-shooter refusal ({feed.Lines.Last()})");

        RemoveChild(opening);
        opening.QueueFree();

        // Clean world with no stray wildlife around the town: verify "no target in range", "target at arm's length",
        // and that repeated shots against the same foe across a reload stay one line in the feed (no flood).
        Node? quiet = null;
        SimulationBridge qb = null!;
        long qGuard = 0;
        for (ulong seed = 1; seed <= 20 && qGuard == 0; seed++)
        {
            var candidate = scene.Instantiate();
            var b = candidate.GetNode<SimulationBridge>("SimulationBridge");
            b.Seed = seed;
            b.StarterAnimals = 1;
            b.WarmUpTicks = 60;
            AddChild(candidate);
            b._Process(0.1);
            qGuard = b.Snapshot.Chunks.SelectMany(c => c)
                .Where(r => r.LifeState == LifeStates.Alive)
                .Select(r => r.Id.Value)
                .FirstOrDefault(id => b.Details(id)?.Weapon is Weapon.Bow or Weapon.Crossbow);
            if (qGuard != 0) { quiet = candidate; qb = b; }
            else { RemoveChild(candidate); candidate.QueueFree(); }
        }
        Check(quiet is not null && qGuard != 0, "found a ranged guard in a quiet world");
        var qFeed = quiet!.GetNode<EventFeed>("UI/Feed");
        var qObs = quiet.GetNode<ObserverController>("Observer");
        var qPlayer = quiet.GetNode<PossessionController>("Possession");
        void QFrame(double dt) { qb._Process(dt); qFeed._Process(dt); qObs._Process(dt); qPlayer._Process(dt); }
        void QPress(Key k) => qPlayer._UnhandledInput(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });

        var qWeapon = qb.Details(qGuard)!.Weapon;
        string qAction = qWeapon == Weapon.Crossbow ? "ยิงหน้าไม้" : "ยิงธนู";
        qObs.Select(qGuard);
        QPress(Key.P);
        QFrame(0.1);
        QFrame(0.1);

        // No target in range.
        Check(qb.PlayerTarget(PlayerVerb.Shoot) == 0 && qb.PlayerTarget(PlayerVerb.Attack) == 0, "no foe nearby");
        QPress(Key.V);
        Check(qFeed.Lines.Last().Contains($"{qAction}: ไม่มีเป้าหมายในระยะยิง"), $"out of range refusal ({qFeed.Lines.Last()})");

        // Target at arm's length only.
        var gPos = qb.Details(qGuard)!;
        var qMap = qb.Map;
        var adj = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }
            .Select(d => (X: gPos.X + d.Item1, Y: gPos.Y + d.Item2))
            .First(p => p.X >= 0 && p.Y >= 0 && p.X < qMap.Width && p.Y < qMap.Height && qMap.At(p.X, p.Y) is not (Terrain.Water or Terrain.Mountain));
        qb.SpawnAt(adj.X, adj.Y, SpeciesCatalog.Sheep);
        QFrame(0.1);
        long sheep = qb.PlayerTarget(PlayerVerb.Attack);
        Check(qb.PlayerTarget(PlayerVerb.Shoot) == 0 && sheep != 0, "target only at arm's length");
        QPress(Key.V);
        Check(qFeed.Lines.Last().Contains("ประชิดตัว"), $"arm's length refusal ({qFeed.Lines.Last()})");

        // Step away so the same sheep enters shot range, shoot it twice across reload, and check the feed stays one line.
        void KeepInShotRange(long targetId)
        {
            var g = qb.Details(qGuard)!;
            var t = qb.Details(targetId)!;
            int dx = t.X - g.X, dy = t.Y - g.Y;
            int md = Math.Abs(dx) + Math.Abs(dy), cd = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (md <= 1)
            {
                int sx = dx != 0 ? -Math.Sign(dx) : 0, sy = dx == 0 ? -Math.Sign(dy) : 0;
                if (sx == 0 && sy == 0) sx = 1;
                if (g.X + sx < 0 || g.X + sx >= qMap.Width || g.Y + sy < 0 || g.Y + sy >= qMap.Height
                    || qMap.At(g.X + sx, g.Y + sy) is Terrain.Water or Terrain.Mountain) (sx, sy) = (sy, sx);
                qPlayer.Walk(sx, sy);
            }
            else if (cd >= 5)
            {
                if (Math.Abs(dx) >= Math.Abs(dy)) qPlayer.Walk(Math.Sign(dx), 0);
                else qPlayer.Walk(0, Math.Sign(dy));
            }
        }
        for (int i = 0; i < 12 && qb.PlayerTarget(PlayerVerb.Shoot) != sheep; i++) { KeepInShotRange(sheep); QFrame(0.1); }
        Check(qb.PlayerTarget(PlayerVerb.Shoot) == sheep, "sheep entered shot range");
        QPress(Key.V);
        QFrame(0.1);
        Check(qb.EventsThisFrame.Any(e => e.Kind == EventKinds.Shot && e.Actor == qGuard && e.Target == sheep), "first shot on sheep");
        int reloadTicks = qWeapon == Weapon.Crossbow ? 24 : 8;
        for (int i = 0; i < reloadTicks + 2; i++) { KeepInShotRange(sheep); QFrame(0.1); }
        Check(qb.PlayerTarget(PlayerVerb.Shoot) == sheep, "sheep still in shot range after reload");
        QPress(Key.V);
        QFrame(0.1);
        Check(qb.EventsThisFrame.Any(e => e.Kind == EventKinds.Shot && e.Actor == qGuard && e.Target == sheep), "second shot on sheep after reload");
        string qShotLine = $"{Names.Of(qb, qGuard)}{qAction}ใส่{Names.Of(qb, sheep)}";
        Check(qFeed.Lines.Count(l => l.Contains(qShotLine)) == 1,
            $"repeated shots against the same foe stay one line in the feed ({qFeed.Lines.Count(l => l.Contains(qShotLine))})");

        RemoveChild(quiet);
        quiet.QueueFree();
    }
}
