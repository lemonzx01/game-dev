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
    public readonly record struct Alert(string Key, string Text, long Entity, int X, int Y, bool Danger);

    [Export] public NodePath BridgePath = "../../SimulationBridge";
    [Export] public NodePath ObserverPath = "../../Observer";
    [Export] public int MaxCards = 4;
    [Export] public float CardSeconds = 20f;

    private sealed class Card { public required Alert Alert; public required Button Button; public float Left; }

    private SimulationBridge bridge = null!;
    private ObserverController observer = null!;
    private readonly List<Card> cards = [];
    private int seenGeneration;

    public IEnumerable<Alert> Shown { get { foreach (var c in cards) yield return c.Alert; } }

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        observer = GetNode<ObserverController>(ObserverPath);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        if (seenGeneration != bridge.WorldGeneration) // a load: the cards belong to the old world
        {
            seenGeneration = bridge.WorldGeneration;
            while (cards.Count > 0) Remove(0);
        }
        for (int i = cards.Count - 1; i >= 0; i--)
            if ((cards[i].Left -= (float)delta) <= 0) Remove(i);
        foreach (var e in bridge.EventsThisFrame)
            if (AlertFor(e) is { } alert) Show(alert);
    }

    private void Show(Alert alert)
    {
        var card = cards.Find(c => c.Alert.Key == alert.Key);
        if (card is null)
        {
            if (cards.Count >= MaxCards) Remove(LeastUrgent());
            var button = UiStyle.Button("");
            button.Alignment = HorizontalAlignment.Left;
            button.TooltipText = "คลิกเพื่อไปดู";
            card = new Card { Alert = alert, Button = button };
            var made = card;
            button.Pressed += () => Open(made.Alert);
            AddChild(button);
            cards.Add(card);
        }
        card.Alert = alert;
        card.Left = CardSeconds;
        card.Button.Text = $"{alert.Text}  »";
        card.Button.AddThemeColorOverride("font_color", alert.Danger ? new Color("ff9c86") : new Color("ffe9a8"));
    }

    // The oldest calm card goes first; danger is dropped only when every card is danger.
    private int LeastUrgent()
    {
        int calm = cards.FindIndex(c => !c.Alert.Danger);
        return calm >= 0 ? calm : 0;
    }

    private void Remove(int index)
    {
        cards[index].Button.QueueFree();
        cards.RemoveAt(index);
    }

    /// <summary>Takes the view to what the alert is about.</summary>
    public void Open(Alert alert) => observer.GoTo(alert.Entity, alert.X, alert.Y);

    /// <summary>The alert an event deserves, or null. Animals' births, deaths and fevers are everyday and stay out.</summary>
    public Alert? AlertFor(in WorldEvent e)
    {
        switch (e.Kind)
        {
            case EventKinds.GuardAlert:
            case EventKinds.TownAlarm:
                return About($"danger{e.Reason}", $"{Names.Of(bridge, e.Target)}เข้าใกล้ {Names.Town(bridge, e.Reason)}!", e.Target, e, true);
            case EventKinds.EntityBorn when Person(e.Target):
                return About($"born{e.Target}", $"{Names.Of(bridge, e.Target)}เพิ่งเกิด", e.Target, e, false);
            case EventKinds.EntityDied when Person(e.Target):
                return About($"died{e.Target}", $"{Names.Of(bridge, e.Target)}เสียชีวิต ({Names.Of((DeathCause)e.Reason)})", e.Target, e, true);
            case EventKinds.FellIll when Person(e.Target):
                int home = bridge.Details(e.Target)!.SettlementId;
                return About($"ill{home}", home == 0 ? $"{Names.Of(bridge, e.Target)}เป็นไข้" : $"มีคนเป็นไข้ใน {Names.Town(bridge, home)}", e.Target, e, true);
            case EventKinds.AnimalTamed:
                return About($"tamed{e.Target}", $"{Names.Of(bridge, e.Target)}เชื่องกับ {Names.Town(bridge, e.Reason)} แล้ว", e.Target, e, false);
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

    private Alert? About(string key, string text, long entity, in WorldEvent e, bool danger)
    {
        var d = bridge.Details(entity);
        int x = d?.X ?? e.X, y = d?.Y ?? e.Y;
        return x < 0 || y < 0 ? null : new Alert(key, text, entity, x, y, danger);
    }
}
