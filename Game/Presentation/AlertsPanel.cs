using System.Collections.Generic;
using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// UX2: the few events worth looking up for, as buttons under the town panel. Clicking one takes the camera there and
// selects who it is about. An event of the same kind in the same place refreshes its card instead of adding another, so a
// long fight is one card. Presentation of real events only: it never pauses or changes the world.
public partial class AlertsPanel : VBoxContainer
{
    public readonly record struct Alert(string Key, string Text, long Entity, int X, int Y, bool Danger, int Town = 0); // Town: the one in danger, if any

    [Export] public NodePath BridgePath = "../../SimulationBridge";
    [Export] public NodePath ObserverPath = "../../Observer";
    [Export] public NodePath TownsPath = "../Towns";
    [Export] public int MaxCards = 4;
    [Export] public float CardSeconds = 20f;

    private sealed class Card
    {
        public required Alert Alert;
        public required Button Button;
        public float Left;
        public readonly List<Threat> Others = []; // threats to the same town that this card told of before
    }
    private sealed class Threat(Alert alert, float left) { public readonly Alert Alert = alert; public float Left = left; }

    private SimulationBridge bridge = null!;
    private ObserverController observer = null!;
    private Label? towns;
    private readonly List<Card> cards = [];
    private int seenGeneration;
    private bool hovered;

    /// <summary>Whether the mouse is on the cards; tests set it.</summary>
    public bool? HoverOverride { get; set; }

    public IEnumerable<Alert> Shown { get { foreach (var c in cards) yield return c.Alert; } }

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        observer = GetNode<ObserverController>(ObserverPath);
        towns = GetNodeOrNull<Label>(TownsPath);
        MouseFilter = MouseFilterEnum.Stop; // a click between two cards must not reach the map
    }

    public override void _Process(double delta)
    {
        if (seenGeneration != bridge.WorldGeneration) // a load: the cards belong to the old world
        {
            seenGeneration = bridge.WorldGeneration;
            while (cards.Count > 0) Remove(0);
        }
        // While the mouse is on the cards no row moves or goes, so a click opens the card it was aimed at.
        hovered = HoverOverride ?? GetGlobalRect().HasPoint(GetGlobalMousePosition());
        if (!hovered) OffsetTop = OffsetBottom = (towns is { Visible: true } ? towns.Position.Y + towns.Size.Y : 12) + 12; // the list of towns grows
        bool waiting = hovered || bridge.Clock.Paused; // cards wait while the world does
        for (int i = cards.Count - 1; i >= 0; i--)
        {
            var card = cards[i];
            var danger = DangerOf(card.Alert);
            foreach (var o in card.Others)
            {
                if (DangerOf(o.Alert) == Danger.Near) o.Left = CardSeconds;
                else if (!waiting) o.Left -= (float)delta;
            }
            // This threat is dead or gone: another may still be there, or have stepped out only a moment ago.
            int next = danger == Danger.Near ? -1 : card.Others.FindLastIndex(o => DangerOf(o.Alert) == Danger.Near);
            if (next < 0 && danger == Danger.Over && !hovered) next = card.Others.FindLastIndex(o => o.Left > 0 && DangerOf(o.Alert) == Danger.None);
            if (next >= 0)
            {
                var other = card.Others[next];
                card.Others.RemoveAt(next);
                if (danger == Danger.None) card.Others.Add(new(card.Alert, card.Left)); // only away: it may come back
                Show(card, other.Alert);
                card.Left = other.Left;
            }
            else if (danger == Danger.Near) card.Left = CardSeconds;
            else if (danger == Danger.Over) { if (!hovered) Remove(i); }
            else if (!waiting && (card.Left -= (float)delta) <= 0) Remove(i);
        }
        foreach (var e in bridge.EventsThisFrame)
            if (AlertFor(e) is { } alert) Raise(alert);
        while (!hovered && cards.Count > MaxCards) Remove(LeastUrgent());
    }

    // A town's danger card follows the threat itself: events tell of its arrival, not that it is still there or dead.
    private enum Danger { None, Near, Over }
    private const int LeavingMargin = 2; // cells beyond the town's edge, as the simulation's own alarm

    private Danger DangerOf(Alert alert)
    {
        if (alert.Town == 0 || bridge.Details(alert.Entity) is not { } threat) return Danger.None;
        if (threat.LifeState == LifeStates.Dead || bridge.Adventure(alert.Entity)?.TamedTo == alert.Town) return Danger.Over; // or it is the town's own now
        var all = bridge.Settlements();
        if (alert.Town > all.Count || all[alert.Town - 1] is not { Abandoned: false } town) return Danger.None;
        return Mathf.Max(Mathf.Abs(threat.X - town.X), Mathf.Abs(threat.Y - town.Y)) <= town.Radius + LeavingMargin ? Danger.Near : Danger.None;
    }

    /// <summary>Shows an alert, or refreshes the card with its key.</summary>
    public void Raise(Alert alert)
    {
        var card = cards.Find(c => c.Alert.Key == alert.Key);
        if (card is null)
        {
            if (cards.Count >= MaxCards)
            {
                int least = LeastUrgent();
                if (cards[least].Alert.Danger && !alert.Danger) return;
                if (!hovered || cards.Count >= 2 * MaxCards) Remove(least); // else it joins at the bottom until the mouse leaves
            }
            var button = UiStyle.Button("");
            button.Alignment = HorizontalAlignment.Left;
            button.TooltipText = "คลิกเพื่อไปดู";
            card = new Card { Alert = alert, Button = button };
            var made = card;
            button.Pressed += () => Open(made.Alert);
            AddChild(button);
            cards.Add(card);
        }
        else if (alert.Town != 0 && alert.Entity != card.Alert.Entity)
        {
            card.Others.RemoveAll(o => o.Alert.Entity == alert.Entity);
            card.Others.Add(new(card.Alert, card.Left));
        }
        Show(card, alert);
    }

    private void Show(Card card, Alert alert)
    {
        card.Alert = alert;
        card.Left = CardSeconds;
        card.Button.Text = $"{alert.Text}  »";
        card.Button.AddThemeColorOverride("font_color", alert.Danger ? new Color("ff9c86") : new Color("ffe9a8"));
    }

    // The oldest calm card goes first; danger goes only for danger, the one longest without news.
    private int LeastUrgent()
    {
        int calm = cards.FindIndex(c => !c.Alert.Danger), stale = 0;
        for (int i = 1; i < cards.Count; i++) if (cards[i].Left < cards[stale].Left) stale = i;
        return calm >= 0 ? calm : stale;
    }

    private void Remove(int index)
    {
        cards[index].Button.QueueFree();
        cards.RemoveAt(index);
    }

    /// <summary>Takes the view to what the alert is about. Inside a creature the view stays with the body.</summary>
    public void Open(Alert alert)
    {
        if (bridge.PossessedId == 0) observer.GoTo(alert.Entity, alert.X, alert.Y);
    }

    /// <summary>The alert an event deserves, or null. Animals' births, deaths and fevers are everyday and stay out.</summary>
    public Alert? AlertFor(in WorldEvent e)
    {
        switch (e.Kind)
        {
            case EventKinds.GuardAlert:
            case EventKinds.TownAlarm:
                return About($"danger{e.Reason}", $"{Names.Of(bridge, e.Target)}เข้าใกล้ {Names.Town(bridge, e.Reason)}!", e.Target, e, true, e.Reason);
            case EventKinds.EntityBorn when Person(e.Target):
                return About($"born{e.Target}", $"{Names.Of(bridge, e.Target)}เพิ่งเกิด", e.Target, e, false);
            case EventKinds.EntityDied when Person(e.Target):
                return About($"died{e.Target}", $"{Names.Of(bridge, e.Target)}เสียชีวิต ({Names.Of((DeathCause)e.Reason)})", e.Target, e, true);
            case EventKinds.FellIll when Person(e.Target):
                int home = bridge.Details(e.Target)!.SettlementId;
                return About($"ill{home}", home == 0 ? $"{Names.Of(bridge, e.Target)}เป็นไข้" : $"มีคนเป็นไข้ใน {Names.Town(bridge, home)}", e.Target, e, true);
            case EventKinds.AnimalTamed:
                return About($"tamed{e.Target}", $"{Names.Of(bridge, e.Target)}เชื่องกับชาว {Names.Town(bridge, e.Reason)} แล้ว", e.Target, e, false);
            case EventKinds.Migrated:
                return About($"moved{e.Target}", $"{Names.Of(bridge, e.Actor)}ย้ายไปอยู่ {Names.Town(bridge, e.Target)}", e.Actor, e, false);
            case EventKinds.SettlementFounded:
            case EventKinds.SettlementAbandoned:
                bool founded = e.Kind == EventKinds.SettlementFounded;
                var towns = bridge.Settlements();
                if (e.Target < 1 || e.Target > towns.Count) return null;
                var town = towns[(int)e.Target - 1];
                return new Alert($"town{e.Target}", founded ? $"เมืองใหม่: {town.Name}" : $"{town.Name} กลายเป็นเมืองร้าง", 0, town.X, town.Y, !founded);
            default: return null;
        }
    }

    private bool Person(long id) => bridge.Details(id) is { } d && Names.IsPerson(d.SpeciesKey);

    private Alert? About(string key, string text, long entity, in WorldEvent e, bool danger, int town = 0)
    {
        var d = bridge.Details(entity);
        int x = d?.X ?? e.X, y = d?.Y ?? e.Y;
        return x < 0 || y < 0 ? null : new Alert(key, text, entity, x, y, danger, town);
    }
}
