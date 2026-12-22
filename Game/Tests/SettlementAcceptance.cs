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
            Check(bridge.Snapshot.Chunks.SelectMany(c => c).Where(r => Names.IsPerson(r.VisualKey)).Max(r => bridge.BirthRank(r.Id.Value)) < 10, "people are counted by birth, not by id");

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

            GD.Print($"SETTLEMENT_ACCEPTANCE_PASS tick={bridge.Snapshot.Tick} houses={houseCells.Count} routes={marks.Routes.Count} fences={marks.Fences.Count} " +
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
