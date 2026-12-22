using System;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Game.Presentation;
using Godot;

namespace Game.Tests;

// T015 display acceptance: the opening scene founds a human and a demon town with settlers; after a few thousand
// ticks their storage holds real production; the inspector shows town and job; the God tool can found a new town.
//   godot --headless --path Game res://Tests/SettlementAcceptance.tscn
public partial class SettlementAcceptance : Node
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
            AddChild(root);
            var bridge = root.GetNode<SimulationBridge>("SimulationBridge");
            var inspector = root.GetNode<InspectorPanel>("UI/Inspector");
            var god = root.GetNode<GodTools>("GodTools");
            var feed = root.GetNode<EventFeed>("UI/Feed");
            void Frame(double dt) { bridge._Process(dt); feed._Process(dt); }

            long openedAt = bridge.Snapshot.Tick;
            var firstNames = bridge.Snapshot.Chunks.SelectMany(c => c).Where(r => Names.IsPerson(r.VisualKey)).Select(r => Names.Of(bridge, r.Id.Value)).ToList();
            bool houseLine = false;
            Frame(0.1);
            var towns = bridge.Settlements();
            Check(towns.Count == 2 && towns[0].Faction == Faction.Human && towns[1].Faction == Faction.Demon, "human and demon towns founded");
            Check(towns.All(t => t.Population == bridge.StarterSettlers), $"settlers joined ({string.Join(",", towns.Select(t => t.Population))})");

            for (int i = 0; i < 300; i++)
            {
                Frame(1.0);
                houseLine |= feed.Lines.Any(l => l.Contains("สร้างบ้านหลังใหม่เสร็จ"));
            }
            towns = bridge.Settlements();
            foreach (var t in towns)
                Check(t.Food + t.Wood > 0 && t.Farmers + t.Gatherers + t.Woodcutters > 0, $"{t.Name} produced and stored ({t})");

            var settler = bridge.Snapshot.Chunks.SelectMany(c => c).First(r => r.VisualKey is SpeciesCatalog.Human or SpeciesCatalog.Demon);
            string text = inspector.Describe(settler.Id.Value);
            Check(text.Contains("อยู่เมือง") && text.Contains("งาน:"), "inspector shows town and job");

            // UX1: the game opens in the morning, people are named (the same name every time), and a new house makes the feed.
            Check(openedAt == bridge.WarmUpTicks && openedAt > bridge.TicksPerDay / 4, $"the opening is after sunrise (tick {openedAt})");
            Check(text.StartsWith(Names.Of(bridge, settler.Id.Value)) && !text.Contains('#'), $"inspector names the settler ({text.Split('\n')[0]})");
            Check(firstNames.Distinct().Count() == firstNames.Count, "no two settlers share a name");
            Check(houseLine, "the feed reports a finished house");

            // UX1 review: every name in a list is used once a round and never twice in all, near the end of the id range too.
            foreach (int species in new[] { SpeciesCatalog.Human, SpeciesCatalog.Demon })
                foreach (var sex in new[] { Sex.Female, Sex.Male })
                    foreach (ulong seed in new[] { 0UL, 1UL, ulong.MaxValue })
                    {
                        int total = Names.Pool(species, sex).Count;
                        var given = Enumerable.Range(0, total * 3).Select(rank => Names.Person(seed, rank, species, sex)).ToList();
                        Check(total >= 90 && given.Distinct().Count() == given.Count, $"names repeat ({species}, {sex}, {total})");
                        Check(!given.Any(n => new[] { "นิกกอร์", "เลีย", "เกลา", "เทริน", "เกริน", "ดิน" }.Any(n.Contains)), "a name that reads badly in Thai");
                    }
            // Births of animals in between do not use names up: the settlers are the first ten of their people.
            Check(bridge.Snapshot.Chunks.SelectMany(c => c).Where(r => Names.IsPerson(r.VisualKey)).All(r => bridge.BirthRank(r.Id.Value) < 10
                && Names.Of(bridge, r.Id.Value) == Names.Person(bridge.WorldSeed, bridge.BirthRank(r.Id.Value), r.VisualKey, bridge.Details(r.Id.Value)!.Sex)), "people are named by birth, not by id");

            // UX1 review: the feed names the towns in a payment and speaks plain Thai about healing and killing.
            string Say(int kind, long actor, long target, int reason = 0) => feed.Format(new WorldEvent(0, 10, kind, 0, actor, target, 0, 0, reason, 8))!;
            string paid = Say(EventKinds.TradePaid, 2, 1);
            Check(paid.Contains(towns[0].Name) && paid.Contains(towns[1].Name) && !paid.Contains(Names.Of(bridge, 1)), $"payment line: {paid}");
            long me = settler.Id.Value, animal = bridge.Snapshot.Chunks.SelectMany(c => c).First(r => !Names.IsPerson(r.VisualKey)).Id.Value;
            Check(Say(EventKinds.SpellCast, me, me, (int)Spell.Heal).Contains("รักษาตัวเอง"), "healing oneself");
            foreach (var cause in new[] { DeathCause.Predation, DeathCause.Combat })
                Check(!Say(EventKinds.EntityDied, me, animal, (int)cause).Contains("โดย"), "a killing in plain Thai");
            Check(Say(EventKinds.EntityDied, 0, animal, (int)DeathCause.OldAge).EndsWith("ตาย (ชราภาพ)"), "old age");

            var renderer = root.GetNode<MapRenderer>("MapRenderer");
            // UX2: an alert takes the view to a living person and follows them; a fight in one town stays one card.
            var alerts = root.GetNode<AlertsPanel>("UI/Alerts");
            var watcher = root.GetNode<ObserverController>("Observer");
            var eye = root.GetNode<CameraController>("Camera2D");
            var born = alerts.AlertFor(new WorldEvent(0, bridge.Snapshot.Tick, EventKinds.EntityBorn, 0, 0, settler.Id.Value));
            Check(born is { Danger: false } && born.Value.Text.StartsWith(Names.Of(bridge, settler.Id.Value)), "a birth is an alert, by name");
            alerts.Open(born!.Value);
            Check(watcher.SelectedId == settler.Id.Value && watcher.Following && eye.Position == renderer.DrawnFeet(watcher.SelectedRow()!.Value), "clicking an alert goes there");
            var danger1 = alerts.AlertFor(new WorldEvent(0, 1, EventKinds.GuardAlert, 0, 1, settler.Id.Value, 0, 0, 1));
            var danger2 = alerts.AlertFor(new WorldEvent(0, 9, EventKinds.TownAlarm, 0, 2, settler.Id.Value, 0, 0, 1));
            Check(danger1 is { Danger: true } && danger1.Value.Key == danger2!.Value.Key, "one card per town in danger");
            var sheep = bridge.Snapshot.Chunks.SelectMany(c => c).First(r => r.VisualKey == SpeciesCatalog.Sheep);
            Check(alerts.AlertFor(new WorldEvent(0, 1, EventKinds.EntityBorn, 0, 0, sheep.Id.Value)) is null, "a lamb is not an alert");
            // With every card a danger, a calm event does not push one out, and a new danger takes the place of the one longest
            // without news. Cards wait while the game is paused.
            var calm = born.Value;
            for (int k = 0; k < 4; k++) { alerts.Raise(calm with { Key = $"d{k}", Danger = true }); alerts._Process(1); }
            alerts.Raise(calm with { Key = "d0", Danger = true }); // news of the first again
            alerts.Raise(calm);
            Check(string.Join(",", alerts.Shown.Select(s => s.Key)) == "d0,d1,d2,d3", "calm does not replace danger");
            alerts.Raise(calm with { Key = "d4", Danger = true });
            Check(string.Join(",", alerts.Shown.Select(s => s.Key)) == "d0,d2,d3,d4", "the stalest danger goes first");
            bridge.Clock.Paused = true;
            alerts._Process(60);
            Check(alerts.Shown.Count() == 4, "cards wait while paused");
            bridge.Clock.Paused = false;
            alerts._Process(60);
            Check(!alerts.Shown.Any(), "cards run out");
            // A town's danger card stays as long as the threat is there, however long that is.
            var near = bridge.Snapshot.Chunks.SelectMany(c => c).First(r => r.LifeState == LifeStates.Alive && Math.Max(Math.Abs(r.X - towns[0].X), Math.Abs(r.Y - towns[0].Y)) <= towns[0].Radius);
            alerts.Raise(alerts.AlertFor(new WorldEvent(0, 1, EventKinds.TownAlarm, 0, 0, near.Id.Value, 0, 0, towns[0].Id))!.Value);
            alerts._Process(60);
            Check(alerts.Shown.Count() == 1, "the danger is still there, and so is its card");
            // Under the mouse nothing moves: a fifth card joins at the bottom, and the oldest goes once the mouse has left.
            alerts.HoverOverride = true;
            alerts._Process(0);
            for (int k = 0; k < 4; k++) alerts.Raise(calm with { Key = $"c{k}" });
            alerts._Process(60);
            Check(string.Join(",", alerts.Shown.Select(s => s.Key)) == $"danger{towns[0].Id},c0,c1,c2,c3", $"cards moved under the mouse: {string.Join(",", alerts.Shown.Select(s => s.Key))}");
            alerts.HoverOverride = false;
            alerts._Process(0);
            Check(string.Join(",", alerts.Shown.Select(s => s.Key)) == $"danger{towns[0].Id},c1,c2,c3", "the oldest calm card goes when the mouse leaves");
            // The cards start below the list of towns, however long it is.
            var list = root.GetNode<Label>("UI/Towns");
            list.Size = new Vector2(list.Size.X, 200);
            alerts._Process(0);
            Check(alerts.OffsetTop >= list.Position.Y + list.Size.Y, $"cards below the towns ({alerts.OffsetTop})");
            watcher.Select(0);

            // UX2: the house under the mouse turns thin, and no other place does.
            var hut = towns.SelectMany(t => bridge.Houses(t.Id)).First(h => h.Built);
            var foot = Iso.ToWorld(hut.X + 1, hut.Y + 1);
            renderer.PointerOverride = foot + new Vector2(0, -30);
            renderer._Process(0);
            Check(renderer.IsInTheWay("house_slate", foot), "the house under the mouse is thin");
            renderer.PointerOverride = foot + new Vector2(400, 0);
            renderer._Process(0);
            Check(!renderer.IsInTheWay("house_slate", foot), "a house away from the mouse is solid");
            renderer.PointerOverride = null;

            // ISO ground marks: dirt routes from each town centre over land only, never through a house (except the one
            // they lead to); a road joins the two towns; furrowed soil under every plot and fences round the fields; and none
            // of it touches the simulation.
            var map = bridge.Map;
            var hashBefore = bridge.StateHash();
            renderer._Process(0);
            var marks = renderer.Marks;
            Check(bridge.StateHash() == hashBefore, "ground marks leave the simulation alone");
            var centres = towns.Select(t => new Vector2I(t.X, t.Y)).ToHashSet();
            var houseCells = towns.SelectMany(t => bridge.Houses(t.Id)).Select(h => new Vector2I(h.X, h.Y)).ToHashSet();
            var plotCells = towns.SelectMany(t => bridge.FarmPlots(t.Id)).Select(p => new Vector2I(p.X, p.Y)).ToList();
            Check(marks.Routes.Any(r => centres.Contains(r[0]) && centres.Contains(r[^1])), "a road joins the towns");
            foreach (var route in marks.Routes)
            {
                Check(centres.Contains(route[0]) && (houseCells.Contains(route[^1]) || centres.Contains(route[^1])), $"route {route[0]}->{route[^1]} links a centre to a house or town");
                for (int k = 0; k < route.Count; k++)
                {
                    Check(map.At(route[k].X, route[k].Y) != Terrain.Water, $"route crosses water at {route[k]}");
                    Check(k == route.Count - 1 || !houseCells.Contains(route[k]), $"route walks through a house at {route[k]}");
                    if (k > 0) Check(Math.Max(Math.Abs(route[k].X - route[k - 1].X), Math.Abs(route[k].Y - route[k - 1].Y)) == 1, "route steps are adjacent");
                }
            }
            foreach (var p in plotCells)
                Check(marks.Mask.GetPixel(p.X * GroundMarks.Res + 1, p.Y * GroundMarks.Res + 1).G > 0.99f, $"soil under plot {p}");
            Check(houseCells.Count == 0 || marks.Routes.Any(r => houseCells.Contains(r[^1])), "dirt paths lead to houses");
            // Fences: exactly one piece on every plot edge that faces neither another plot, a house, its town centre nor
            // a gate (the first cell of a route out of that centre).
            int expectedFences = 0;
            var allPlots = plotCells.ToHashSet();
            foreach (var t in towns)
            {
                var centre = new Vector2I(t.X, t.Y);
                var gates = marks.Routes.Where(r => r[0] == centre && r.Count > 1).Select(r => r[1]).ToHashSet();
                foreach (var p in bridge.FarmPlots(t.Id))
                    foreach (var (dx, dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) })
                    {
                        var n = new Vector2I(p.X + dx, p.Y + dy);
                        bool inside = n.X >= 0 && n.Y >= 0 && n.X < map.Width && n.Y < map.Height;
                        if (!inside || !(allPlots.Contains(n) || houseCells.Contains(n) || n == centre || gates.Contains(n))) expectedFences++;
                    }
            }
            Check(marks.Fences.Count == expectedFences, $"fields are fenced ({marks.Fences.Count}/{expectedFences})");
            // Scenery keeps off paths, fields and the 3-cell clearing round each town centre.
            foreach (var (cell, _) in renderer.DecorItems)
            {
                int x = cell % map.Width, y = cell / map.Width;
                Check(!marks.PathCells.Contains(cell) && !marks.FieldCells.Contains(cell) && towns.All(t => Math.Max(Math.Abs(t.X - x), Math.Abs(t.Y - y)) > 3),
                    $"scenery on a path, field or clearing at ({x},{y})");
            }

            // Found a third town with the God tool on a grass tile far from both towns.
            int site = Enumerable.Range(0, map.Cells.Length).First(c =>
            {
                int x = c % map.Width, y = c / map.Width;
                return map.Cells[c] == Terrain.Grass && towns.All(t => Math.Max(Math.Abs(t.X - x), Math.Abs(t.Y - y)) >= 2 * t.Radius);
            });
            god.Toggle();
            god.Select(GodTools.Tool.Settlement);
            god.ApplyAt(site % map.Width, site / map.Width);
            Frame(0.1);
            Check(bridge.Settlements().Count == 3 && feed.Lines.Any(l => l.Contains("คุณก่อตั้งเมืองมนุษย์")), "God tool founded a town");

            // The town's own beast is no danger to it, and a second threat dealt with does not hide the first.
            var pet = bridge.Snapshot.Chunks.SelectMany(c => c).Where(r => r.LifeState == LifeStates.Alive).Select(r => (Id: r.Id.Value, Town: bridge.Adventure(r.Id.Value)?.TamedTo ?? 0)).FirstOrDefault(p => p.Town != 0);
            Check(pet.Town != 0, "some animal was tamed");
            AlertsPanel.Alert Threat(long id) => alerts.AlertFor(new WorldEvent(0, 1, EventKinds.TownAlarm, 0, 0, id, 0, 0, pet.Town))!.Value;
            alerts._Process(60);
            alerts.Raise(Threat(pet.Id));
            alerts._Process(0);
            Check(!alerts.Shown.Any(s => s.Key == $"danger{pet.Town}"), "a tamed animal is still announced as a danger");
            var lair = bridge.Settlements()[pet.Town - 1];
            // One that stepped out just before another was dealt with is still announced, for as long as a lone one would be.
            var away = bridge.Snapshot.Chunks.SelectMany(c => c).First(r => r.LifeState == LifeStates.Alive && !Names.IsPerson(r.VisualKey) && (bridge.Adventure(r.Id.Value)?.TamedTo ?? 0) == 0 && Math.Max(Math.Abs(r.X - lair.X), Math.Abs(r.Y - lair.Y)) > lair.Radius + 2);
            alerts.Raise(Threat(away.Id.Value));
            alerts.Raise(Threat(pet.Id));
            alerts._Process(1);
            Check(alerts.Shown.Single(s => s.Key == $"danger{pet.Town}").Entity == away.Id.Value, "the one that stepped out is forgotten");
            alerts._Process(60);
            Check(!alerts.Shown.Any(s => s.Key == $"danger{pet.Town}"), "a threat long gone keeps its card");
            var visitor = bridge.Snapshot.Chunks.SelectMany(c => c).First(r => r.LifeState == LifeStates.Alive && Names.IsPerson(r.VisualKey) && Math.Max(Math.Abs(r.X - lair.X), Math.Abs(r.Y - lair.Y)) <= lair.Radius);
            alerts.Raise(Threat(visitor.Id.Value));
            alerts.Raise(Threat(pet.Id));
            alerts._Process(0);
            Check(alerts.Shown.Single(s => s.Key == $"danger{pet.Town}").Entity == visitor.Id.Value, "the first threat is still there, and the card tells of it again");

            // Bedtime: the simulation has people asleep on the tick of their last step; on screen they walk in before they lie down.
            int bedtimes = 0;
            for (int i = 0; i < 2 * bridge.TicksPerDay && bedtimes < 5; i++)
            {
                var up = bridge.Snapshot.Chunks.SelectMany(c => c).ToDictionary(r => r.Id.Value, r => (r.X, r.Y));
                Frame(0.1);
                renderer._Process(0.02);
                foreach (var r in bridge.Snapshot.Chunks.SelectMany(c => c))
                    if (Names.IsPerson(r.VisualKey) && (ActionKind)r.Action == ActionKind.Sleep && up.TryGetValue(r.Id.Value, out var was) && was != (r.X, r.Y))
                    {
                        bedtimes++;
                        var body = renderer.DrawnBounds(r)!.Value.Size;
                        Check(renderer.SpriteOf(r)!.Value.Name.Contains("_walk_") && body.Y > body.X && renderer.DepthOf(r) <= renderer.DrawnFeet(r).Y,
                            $"#{r.Id.Value} is still on the way to bed ({renderer.SpriteOf(r)!.Value.Name}, {body})");
                    }
            }
            Check(bedtimes >= 5, $"people went to bed ({bedtimes})");

            // Whoever sleeps in a finished house is indoors: behind its wall, not lying across it, until the house is thinned.
            (EntityRow Row, HouseView House)? sleeper = null;
            for (int i = 0; i < 400 && sleeper is null; i++)
            {
                Frame(1.0);
                renderer._Process(1.0);
                foreach (var h in bridge.Settlements().SelectMany(t => bridge.Houses(t.Id)).Where(h => h.Built))
                    foreach (var r in bridge.Snapshot.Chunks.SelectMany(c => c))
                        if (r.X == h.X && r.Y == h.Y && Names.IsPerson(r.VisualKey) && (ActionKind)r.Action == ActionKind.Sleep) sleeper = (r, h);
            }
            Check(sleeper is not null, "someone sleeps at home");
            var (abed, home) = sleeper!.Value;
            Check(renderer.DepthOf(abed) < Iso.Feet(home.X, home.Y).Y - 0.01f, "the sleeper is behind the house");
            var homeFoot = Iso.ToWorld(home.X + 1, home.Y + 1);
            renderer.PointerOverride = homeFoot + new Vector2(5000, 0);
            watcher.Select(0);
            renderer._Process(0);
            Check(!renderer.IsInTheWay("house_slate", homeFoot), "the house is solid while nobody in it is selected");
            watcher.Select(abed.Id.Value);
            renderer._Process(0);
            Check(renderer.IsInTheWay("house_slate", homeFoot), "selecting the sleeper thins the house");
            // Whoever stands on a building's own cell is drawn in front of it, so it hides nobody and stays solid.
            (EntityRow Row, SettlementView Town)? front = null;
            for (int i = 0; i < 400 && front is null; i++)
            {
                Frame(1.0);
                renderer._Process(1.0);
                foreach (var t in bridge.Settlements())
                    foreach (var r in bridge.Snapshot.Chunks.SelectMany(c => c))
                        if (r.X == t.X && r.Y == t.Y && r.LifeState == LifeStates.Alive) front = (r, t);
            }
            Check(front is not null, "someone stands at a town's centre");
            watcher.Select(front!.Value.Row.Id.Value);
            renderer._Process(0);
            Check(!renderer.IsInTheWay("storehouse", Iso.ToWorld(front.Value.Town.X + 1, front.Value.Town.Y + 1)), "the storehouse stays solid behind who stands before it");

            // Those who share a house lie side by side behind its walls: nobody on top of another, no head outside.
            int pairs = 0;
            for (int i = 0; i < 480 && pairs < 60; i++)
            {
                Frame(1.0);
                renderer._Process(1.0);
                foreach (var h in bridge.Settlements().SelectMany(t => bridge.Houses(t.Id)).Where(h => h.Built))
                {
                    var beds = bridge.Snapshot.Chunks.SelectMany(c => c).Where(r => r.X == h.X && r.Y == h.Y && Names.IsPerson(r.VisualKey) && (ActionKind)r.Action == ActionKind.Sleep)
                        .Select(r => (Id: r.Id.Value, Slot: renderer.SlotOf(r.Id.Value), Body: renderer.DrawnBounds(r)!.Value)).ToArray();
                    foreach (var p in beds)
                        Check(Math.Abs(p.Body.GetCenter().X - Iso.Feet(h.X, h.Y).X) + p.Body.Size.X / 2 <= Iso.TileW / 2 + 2, $"#{p.Id} in place {p.Slot} sticks out of the house");
                    foreach (var p in beds)
                        foreach (var q in beds)
                            if (p.Id < q.Id)
                            {
                                pairs++;
                                float over = p.Body.Intersection(q.Body).Area / Math.Min(p.Body.Area, q.Body.Area);
                                Check(over < 0.3f, $"#{q.Id} (place {q.Slot}) lies on #{p.Id} (place {p.Slot}): {over:P0}");
                            }
                }
            }
            Check(pairs >= 60, $"people share houses ({pairs})");

            GD.Print($"SETTLEMENT_ACCEPTANCE_PASS tick={bridge.Snapshot.Tick} bedtimes={bedtimes} pairs={pairs} houses={houseCells.Count} routes={marks.Routes.Count} fences={marks.Fences.Count} " +
                string.Join(" ", towns.Select(t => $"{t.Name}:pop{t.Population}/food{t.Food}/wood{t.Wood}")));
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
